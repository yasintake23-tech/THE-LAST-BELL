"""Optional authoring check: blender -b drive.blend -P check_drive_visibility.py -- report.json

Sample lines of sight from the authored 16:9 camera. This is not a screenshot
or a Unity rendering test. Opaque mesh blockers include the cabin and driver.
Glazing, water beads, text and spline geometry are excluded. Static mesh BVHs
are shared across frames. Dynamic skin and cutout foliage are approximations.
"""
import json
import random
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

scene = bpy.context.scene
catalog = json.loads(Path(__file__).with_name("district.json").read_text())
models = {o["tlb_sku"]: o for o in scene.objects if o.get("tlb_sku")}
assert set(models) == {k for k, v in catalog.items() if v["zone"] != "room"}
rng = random.Random(42)
points = {k: [o.matrix_world @ v.co for v in rng.sample(list(o.data.vertices), min(36, len(o.data.vertices)))]
          for k, o in models.items()}
objects = [o for o in scene.objects if o.type == "MESH" and not o.hide_render
           and not any(m and "laminated glazing" in m.name for m in o.data.materials)
           and not o.name.startswith("Wiper sector")]
cache = {}
bounds = np.empty((len(objects), 2, 3))
inverses = []


def first_hit(start, direction, distance, graph):
    intervals = (bounds - np.array(start)) / (np.array(direction) + 1e-14)
    near = np.maximum(intervals.min(1).max(1), 0)
    far = np.minimum(intervals.max(1).min(1), distance)
    candidates = np.where(near <= far)[0]
    result = None
    for i in candidates[near[candidates].argsort()]:
        if near[i] > distance:
            break
        obj = objects[i]
        if obj.data not in cache:
            cache[obj.data] = BVHTree.FromObject(obj, graph)
        inv = inverses[i]
        p = cache[obj.data].ray_cast(inv @ start, inv.to_3x3() @ direction)[0]
        if p is not None:
            length = (obj.matrix_world @ p - start).length
            if length < distance:
                distance, result = length, obj
    return result


visible = {}
for frame in range(1, 895, 15):
    scene.frame_set(frame)
    inverses.clear()
    for i, obj in enumerate(objects):
        world = obj.matrix_world
        inverses.append(world.inverted_safe())
        corners = np.array([tuple(world @ Vector(v)) for v in obj.bound_box])
        bounds[i, 0], bounds[i, 1] = corners.min(0) - .001, corners.max(0) + .001
    graph = bpy.context.evaluated_depsgraph_get()
    camera = scene.camera
    projection = camera.calc_matrix_camera(graph, x=1920, y=1080) @ camera.matrix_world.inverted()
    eye = camera.matrix_world.translation
    for sku, targets in points.items():
        if sku in visible:
            continue
        for p in targets:
            ray = p - eye
            if ray.length > 38:
                continue
            clip = projection @ p.to_4d()
            if clip.w > 1 and max(abs(clip.x), abs(clip.y)) <= clip.w:
                if first_hit(eye, ray.normalized(), ray.length + .02, graph) == models[sku]:
                    visible[sku] = frame
                    break

report = dict(firstFrame=visible, missed=sorted(set(models) - set(visible)),
              newVisible=sum(not catalog[k]["existing"] for k in visible))
Path(sys.argv[sys.argv.index("--")+1]).write_text(json.dumps(report, indent=2))
print("Drive sight lines:", len(visible), "including", report["newVisible"], "new sources")
