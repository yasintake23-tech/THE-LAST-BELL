"""Independent FBX reimport checks. Run in a fresh background Blender."""
import json,sys
from pathlib import Path
import bpy
import numpy as np
from mathutils import Vector
root=Path(sys.argv[sys.argv.index('--')+1])
data=json.loads((root/'manifest.json').read_text())
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(root/'environment.fbx'))
bpy.context.view_layer.update()
def pos(n):return bpy.data.objects['TLB_STATIC_'+n].matrix_world.translation
o=pos('O');axes=[pos(i)-o for i in 'XYZ']
assert all(abs(v.length-1)<.005 for v in axes)
meshes={m.name:m for m in bpy.context.scene.objects if m.type=='MESH'}
assert len(meshes)==len(data['staticChecks'])
worst=0
checked_topology=set()
for c in data['staticChecks']:
    m=meshes[c['name']]
    assert all(len(p.vertices)==3 for p in m.data.polygons), (m.name,"non-triangulated static FBX")
    m.data.calc_loop_triangles()
    assert len(m.data.loop_triangles)==c['triangles'], (m.name,len(m.data.loop_triangles),c['triangles'])
    if m.data not in checked_topology:
        checked_topology.add(m.data)
        verts=np.empty((len(m.data.vertices),3),np.float32);m.data.vertices.foreach_get('co',verts.ravel())
        tri=np.empty((len(m.data.loop_triangles),3),np.int32);m.data.loop_triangles.foreach_get('vertices',tri.ravel())
        points=verts[tri].astype(np.float64)
        twice_area=np.linalg.norm(np.cross(points[:,1]-points[:,0],points[:,2]-points[:,0]),axis=1)
        assert np.all(twice_area>0), (m.name,'zero-area triangles survived FBX reimport')

    expected=[o+sum((axes[i]*c['hi' if k&(1<<i) else 'lo'][i] for i in range(3)),Vector()) for k in range(8)]
    actual=[m.matrix_world@Vector(v) for v in m.bound_box]
    error=max(abs(f(v[i] for v in actual)-f(v[i] for v in expected)) for i in range(3) for f in [min,max])
    worst=max(worst,error)
    assert error<.04, (m.name,error)
print(f"{data['shot']}: validated {len(meshes)} independently reimported FBX meshes; maximum bounds error {worst:.6f}m")
