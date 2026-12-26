"""Rebuild the independent extruded gate letters with Blender (no texture text)."""
import bpy
import json
from pathlib import Path

root = Path(__file__).resolve().parents[2]
bpy.ops.wm.read_factory_settings(use_empty=True)
font = bpy.data.fonts.load(str(root / "Assets/Resources/PremiumMenu/MenuSans.ttf"))
glyphs = []
for ch in dict.fromkeys("HARPUTAKADEMİ"):
    curve = bpy.data.curves.new(ch, "FONT")
    curve.body = ch
    curve.font = font
    curve.size = 1.0
    curve.align_x = 'CENTER'
    curve.align_y = 'BOTTOM_BASELINE'
    curve.extrude = .045
    curve.bevel_depth = .009
    curve.bevel_resolution = 1
    curve.resolution_u = 4
    obj = bpy.data.objects.new(ch, curve)
    bpy.context.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.convert(target='MESH')
    obj.select_set(False)
    mesh = obj.data
    mesh.calc_loop_triangles()
    coords = [v.co.copy() for v in mesh.vertices]
    minx, maxx = min(v.x for v in coords), max(v.x for v in coords)
    low, high = min(v.y for v in coords), max(v.y for v in coords)
    if ch == "H":
        cap = high-low
        baseline = low
    # Unity: front faces toward -Z, flip winding for reflected Z.
    verts = [{"x":round((v.x-(minx+maxx)/2)/cap,5),
              "y":round((v.y-baseline)/cap,5),"z":round(-v.z/cap,5)} for v in coords]
    tris = [index for t in mesh.loop_triangles for index in (t.vertices[0],t.vertices[2],t.vertices[1])]
    glyphs.append({"letter":ch,"vertices":verts,"triangles":tris})
    bpy.data.objects.remove(obj,do_unlink=True)
(root/"Tools/Cinematics/academy_glyphs.json").write_text(json.dumps({"glyphs":glyphs},ensure_ascii=False,separators=(',',':'))+"\n")
