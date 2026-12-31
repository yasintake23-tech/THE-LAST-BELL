"""Prepare checked CC0 glTF meshes in isolation. No Unity import of raw source hierarchies."""
import bpy, sys, json, math, hashlib
from pathlib import Path
from mathutils import Vector
root=Path(__file__).resolve().parent
cache=root/'.asset-cache'
def prepare(k):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    folder=cache/k
    path=folder/(k+'_1k.gltf')
    source=json.loads(path.read_text())
    if not source.get('images') or not source.get('meshes'):raise ValueError('Untextured '+k)
    bpy.ops.import_scene.gltf(filepath=str(path),import_pack_images=False)
    bpy.context.view_layer.update()
    objects=[o for o in bpy.context.scene.objects if o.type=='MESH' and len(o.data.polygons)]
    # Collections of bushes use one full specimen rather than a nursery grid.
    if k in ('pine_sapling_small','searsia_lucida','nettle_plant','periwinkle_plant','weed_plant_02','shrub_sorrel_01','grass_medium_01','grass_medium_02','grass_bermuda_01','fern_02'):
        objects=[max(objects,key=lambda o:len(o.data.polygons))]
    if not objects:raise ValueError('Missing geometry '+k)
    dg=bpy.context.evaluated_depsgraph_get()
    copies=[]
    for o in objects:
        ev=o.evaluated_get(dg)
        mesh=bpy.data.meshes.new_from_object(ev,preserve_all_data_layers=True,depsgraph=dg)
        mesh.transform(ev.matrix_world);mesh.update()
        obj=bpy.data.objects.new('PH_'+k,mesh);bpy.context.scene.collection.objects.link(obj)
        copies.append(obj)
    bpy.ops.object.select_all(action='DESELECT')
    for o in copies:o.select_set(True)
    bpy.context.view_layer.objects.active=copies[0]
    if len(copies)>1:bpy.ops.object.join()
    model=copies[0]
    mesh=model.data
    if not mesh.uv_layers or not any(m and m.use_nodes and any(n.type=='TEX_IMAGE' and n.image for n in m.node_tree.nodes) for m in mesh.materials):
        raise ValueError('Missing UV or texture '+k)
    # Only reduce dense scans, with extra detail for close surfaces and leaves.
    limit=22000 if k in ('book_encyclopedia_set_01','round_spectacles','covered_car','pine_sapling_small','searsia_lucida') else 12000
    if len(mesh.polygons)>limit:
        mod=model.modifiers.new('Road distance budget','DECIMATE');mod.ratio=limit/len(mesh.polygons)
        bpy.ops.object.modifier_apply(modifier=mod.name);mesh=model.data
    bounds=[Vector(p) for p in model.bound_box]
    lo=Vector([min(p[i] for p in bounds) for i in range(3)])
    hi=Vector([max(p[i] for p in bounds) for i in range(3)])
    center=(hi+lo)*.5;center.z=lo.z
    for v in mesh.vertices:v.co-=center
    mesh.update();mesh.name='PH_'+k
    for i,m in enumerate(mesh.materials):
        if m:m.name='PH_'+k+'_'+str(i)+'_'+m.name[:18]
    out=folder/'review.blend'
    bpy.data.libraries.write(str(out),{mesh},path_remap='ABSOLUTE',compress=True)
    print('READY',k,len(mesh.polygons),list(hi-lo),flush=True)
if __name__=='__main__':
    pinned=set()
    for extra in ('district.json','district_nature.json','district_street.json'):
        pinned.update(json.loads((root/extra).read_text()))
    selected=sys.argv[sys.argv.index('--')+1:] or sorted(pinned)
    for k in selected:prepare(k)
