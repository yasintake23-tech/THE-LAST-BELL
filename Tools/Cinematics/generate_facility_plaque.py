"""Extrude original Turkish facility plaque text, using DejaVu Sans Bold (Bitstream Vera license)."""
import bpy, json, sys
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2]
fontpath=Path(sys.argv[sys.argv.index('--')+1]) if '--' in sys.argv else Path('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf')
bpy.ops.wm.read_factory_settings(use_empty=True)
font=bpy.data.fonts.load(str(fontpath))
curve=bpy.data.curves.new('Facility lettering','FONT')
curve.body='HARPUT\nEĞİTİM TESİSİ'
curve.font=font;curve.align_x='CENTER';curve.align_y='CENTER';curve.space_line=.93
curve.extrude=.025;curve.bevel_depth=.004;curve.bevel_resolution=0;curve.resolution_u=2
obj=bpy.data.objects.new('Facility lettering',curve)
bpy.context.collection.objects.link(obj);bpy.context.view_layer.objects.active=obj;obj.select_set(True)
bpy.ops.object.convert(target='MESH')
mesh=obj.data;mesh.calc_loop_triangles()
v=[p.co.copy() for p in mesh.vertices]
lo=[min(p[i] for p in v) for i in range(3)];hi=[max(p[i] for p in v) for i in range(3)]
scale=min(2.75/(hi[0]-lo[0]),.62/(hi[1]-lo[1]))
verts=[dict(x=round((p.x-(lo[0]+hi[0])/2)*scale,5), y=round((p.y-(lo[1]+hi[1])/2)*scale,5), z=round(-(p.z-lo[2])*.25,5)) for p in v]
tri=[i for t in mesh.loop_triangles for i in (t.vertices[0],t.vertices[2],t.vertices[1])]
assert len(verts)>100 and len(tri)%3==0
(ROOT/'Tools/Cinematics/facility_plaque.json').write_text(json.dumps(dict(letter='HARPUT\nEĞİTİM TESİSİ',vertices=verts,triangles=tri),ensure_ascii=False,separators=(',',':'))+'\n')
print('PLAQUE_VERTICES',len(verts),'TRIANGLES',len(tri)//3)
