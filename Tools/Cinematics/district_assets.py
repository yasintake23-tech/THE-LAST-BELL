"""Prepare checked CC0 glTF meshes in isolation. No Unity import of raw source hierarchies."""
import bpy, sys, json, gc
from pathlib import Path
from mathutils import Vector

root = Path(__file__).resolve().parent
cache = root / '.asset-cache'

# Close surfaces and leaves keep extra detail.
DENSE = ('book_encyclopedia_set_01', 'round_spectacles', 'covered_car',
         'pine_sapling_small', 'searsia_lucida')


def memory(label):
    """Report resident and available memory so a runner kill stays diagnosable."""
    try:
        status = Path('/proc/self/status').read_text()
        rss = next(int(l.split()[1]) for l in status.splitlines() if l.startswith('VmRSS:'))
        info = Path('/proc/meminfo').read_text()
        avail = next(int(l.split()[1]) for l in info.splitlines() if l.startswith('MemAvailable:'))
        print('MEM %s rss_mb=%d avail_mb=%d' % (label, rss // 1024, avail // 1024), flush=True)
    except Exception:
        pass


def keep_specimen(objects):
    """Packages ship several specimens side by side; parts that overlap belong to one model.

    pine_tree_01 alone carries three 5.7M-triangle variants, so joining them all is what
    exhausted the runner's memory. One specimen keeps the silhouette and the polygon budget.
    """
    boxes = []
    for o in objects:
        corners = [o.matrix_world @ Vector(c) for c in o.bound_box]
        boxes.append((o, min(p.x for p in corners), max(p.x for p in corners),
                      min(p.y for p in corners), max(p.y for p in corners)))
    groups = []
    for o, x0, x1, y0, y1 in boxes:
        for group in groups:
            if x0 <= group['x1'] and x1 >= group['x0'] and y0 <= group['y1'] and y1 >= group['y0']:
                group['x0'] = min(group['x0'], x0)
                group['x1'] = max(group['x1'], x1)
                group['y0'] = min(group['y0'], y0)
                group['y1'] = max(group['y1'], y1)
                group['parts'].append(o)
                break
        else:
            groups.append(dict(x0=x0, x1=x1, y0=y0, y1=y1, parts=[o]))
    best = max(groups, key=lambda g: sum(len(part.data.polygons) for part in g['parts']))
    return best['parts']


def budget(objects, limit):
    """Reduce through the depsgraph: a dense scan is never duplicated at full size."""
    total = sum(len(o.data.polygons) for o in objects)
    if total <= limit:
        return
    ratio = limit / float(total)
    for o in objects:
        mod = o.modifiers.new('Runtime budget', 'DECIMATE')
        mod.decimate_type = 'COLLAPSE'
        mod.ratio = ratio
    bpy.context.view_layer.update()


def prepare(key):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    folder = cache / key
    path = folder / (key + '_1k.gltf')
    source = json.loads(path.read_text())
    if not source.get('images') or not source.get('meshes'):
        raise ValueError('Untextured ' + key)
    bpy.ops.import_scene.gltf(filepath=str(path), import_pack_images=False)
    bpy.context.view_layer.update()
    objects = [o for o in bpy.context.scene.objects if o.type == 'MESH' and len(o.data.polygons)]
    if not objects:
        raise ValueError('Missing geometry ' + key)
    objects = keep_specimen(objects)
    keep = set(objects)
    for o in list(bpy.context.scene.objects):
        if o not in keep:
            bpy.data.objects.remove(o, do_unlink=True)
    memory(key + ':imported')
    budget(objects, 22000 if key in DENSE else 12000)
    graph = bpy.context.evaluated_depsgraph_get()
    copies = []
    for o in objects:
        evaluated = o.evaluated_get(graph)
        mesh = bpy.data.meshes.new_from_object(evaluated, preserve_all_data_layers=True, depsgraph=graph)
        mesh.transform(evaluated.matrix_world)
        mesh.update()
        copy = bpy.data.objects.new('PH_' + key, mesh)
        bpy.context.scene.collection.objects.link(copy)
        copies.append(copy)
    # Drop the full-resolution sources before joining, so the merge never runs at scan size.
    for o in list(objects):
        data = o.data
        bpy.data.objects.remove(o, do_unlink=True)
        if data.users == 0:
            bpy.data.meshes.remove(data)
    memory(key + ':reduced')
    bpy.ops.object.select_all(action='DESELECT')
    for o in copies:
        o.select_set(True)
    bpy.context.view_layer.objects.active = copies[0]
    if len(copies) > 1:
        bpy.ops.object.join()
    model = copies[0]
    mesh = model.data
    if not mesh.uv_layers or not any(
            m and m.use_nodes and any(n.type == 'TEX_IMAGE' and n.image for n in m.node_tree.nodes)
            for m in mesh.materials):
        raise ValueError('Missing UV or texture ' + key)
    bounds = [Vector(p) for p in model.bound_box]
    lo = Vector([min(p[i] for p in bounds) for i in range(3)])
    hi = Vector([max(p[i] for p in bounds) for i in range(3)])
    center = (hi + lo) * .5
    center.z = lo.z
    for v in mesh.vertices:
        v.co -= center
    mesh.update()
    mesh.name = 'PH_' + key
    for i, m in enumerate(mesh.materials):
        if m:
            m.name = 'PH_' + key + '_' + str(i) + '_' + m.name[:18]
    temporary = folder / 'review.tmp.blend'
    bpy.data.libraries.write(str(temporary), {mesh}, path_remap='ABSOLUTE', compress=True)
    temporary.replace(folder / 'review.blend')
    print('READY', key, len(mesh.polygons), list(hi - lo), flush=True)
    memory(key + ':written')


if __name__ == '__main__':
    pinned = set()
    for extra in ('district.json', 'district_nature.json', 'district_street.json'):
        pinned.update(json.loads((root / extra).read_text()))
    selected = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    selected = selected or sorted(pinned)
    failures = []
    for key in selected:
        out = cache / key / 'review.blend'
        if out.exists() and out.stat().st_size:
            print('SKIP', key, flush=True)
            continue
        try:
            prepare(key)
        except Exception as error:
            failures.append(key)
            print('FAILED', key, type(error).__name__, error, flush=True)
        finally:
            gc.collect()
    if failures:
        print('INCOMPLETE', len(failures), ' '.join(failures), flush=True)
        sys.exit(3)
    print('ALL PREPARED', len(selected), flush=True)
