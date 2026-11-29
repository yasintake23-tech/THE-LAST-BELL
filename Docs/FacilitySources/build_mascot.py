"""Build the Unity Generic mascot from the archived, user-supplied UniRig model."""
import bpy
from pathlib import Path
from mathutils import Vector

root = Path(__file__).resolve().parents[2]
destination = root / "Assets/Environment/Original/Facility/Mascot"
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(root / "Docs/FacilitySources/tifas-unirig.glb"))
arm = next(o for o in bpy.context.scene.objects if o.type == "ARMATURE")
skin = bpy.data.objects["geometry_0"]
for obj in list(bpy.context.scene.objects):
    if obj.type == "MESH" and obj != skin:
        bpy.data.objects.remove(obj, do_unlink=True)

bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode="EDIT")
bones = arm.data.edit_bones
def mechanical(name, head, tail, parent):
    bone = bones.new(name)
    bone.head = head
    bone.tail = tail
    bone.parent = bones[parent]
    return bone

mechanical("CabinetFixed", (0, 0, -.49), (0, 0, -.22), "bone_0")
mechanical("MascotNeck", (0, .019, .145), (0, .019, .179), "bone_3")
mechanical("MascotHead", (0, .032, .187), (0, .032, .310), "MascotNeck")
mechanical("MascotJaw", (0, -.018, .208), (0, -.110, .190), "MascotHead")
mechanical("EarA", (.047, .024, .356), (.112, .028, .476), "MascotHead")
mechanical("EarB", (-.047, .024, .356), (-.112, .028, .476), "MascotHead")
bpy.ops.object.mode_set(mode="OBJECT")

groups = skin.vertex_groups
for name in ("CabinetFixed", "MascotNeck", "MascotHead", "MascotJaw", "EarA", "EarB"):
    groups.new(name=name)
managed = tuple(g for g in groups if g.name not in {"CabinetFixed","MascotNeck","MascotHead","MascotJaw","EarA","EarB"})
regions = {}
for v in skin.data.vertices:
    x, y, z = skin.matrix_world @ v.co
    weights = [(groups[e.group].name, e.weight) for e in v.groups]
    target = None
    if z < -.204:
        target = "CabinetFixed"
    elif z >= .355 and abs(x) > .027:
        target = "EarA" if x > 0 else "EarB"
    elif z > .158 and abs(x) < .133:
        target = "MascotJaw" if z < .213 and y < -.047 else "MascotHead"
    elif abs(x) < .104 and z >= .117:
        target = "MascotNeck"
    elif sum(w for n,w in weights if n in {"bone_0", "bone_44", "bone_45", "bone_46", "bone_47",
                                        "bone_48", "bone_49", "bone_50", "bone_51"}) > .36:
        target = "bone_1"
    if target:
        regions.setdefault(target, []).append(v.index)

for target, indices in regions.items():
    for group in managed:
        group.remove(indices)
    groups[target].add(indices, 1, 'REPLACE')

for i in list(range(44,52)) + [4,5]:
    g=groups.get(f"bone_{i}")
    if g:
        for v in skin.data.vertices:
            if any(e.group == g.index for e in v.groups):
                regions.setdefault("cleanup",[]).append(v.index)
        if regions.get("cleanup"):
            indices=regions.pop("cleanup")
            groups["bone_1"].add(indices,1,'ADD')
        groups.remove(g)

bpy.context.view_layer.objects.active=arm
bpy.ops.object.mode_set(mode='EDIT')
for i in list(range(51,43,-1))+[5,4]:
    bones=arm.data.edit_bones
    bones.remove(bones[f"bone_{i}"])
bpy.ops.object.mode_set(mode='OBJECT')
mapping={1:"TorsoLift",6:"ShoulderA",7:"UpperA",8:"ElbowA",9:"WristA",
         25:"ShoulderB",26:"UpperB",27:"ElbowB",28:"WristB"}
for key,name in mapping.items():
    arm.data.bones[f"bone_{key}"].name=name

bpy.context.view_layer.objects.active=skin
mod=skin.modifiers.new("Mobile LOD0", "DECIMATE")
mod.ratio=.199
bpy.ops.object.modifier_apply(modifier=mod.name)
# The collapse modifier blends neighbouring weights around cut edges.
# Reassert the rigid base on the optimized skin, including the mechanical seam.
rigid = groups["CabinetFixed"]
fixed_indices = [
    v.index for v in skin.data.vertices
    if ((skin.matrix_world @ v.co).z < -.204 or
        any(g.group == rigid.index and g.weight >= .5 for g in v.groups))
]
for group in groups:
    if group != rigid:
        group.remove(fixed_indices)
rigid.add(fixed_indices, 1.0, 'REPLACE')
skin.data.calc_loop_triangles()
print("PRODUCTION",len(skin.data.loop_triangles),len(arm.data.bones), {k:len(v) for k,v in regions.items()})

for mat in skin.data.materials:
    shader=next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
    for link in shader.inputs["Base Color"].links:
        if link.from_node.type=='TEX_IMAGE':
            image=link.from_node.image
            image.filepath_raw=str(destination / "Mascot_Albedo.png")
            image.file_format='PNG'
            if image.size[0]>2048: image.scale(2048,2048)
            image.save()
    for link in shader.inputs["Normal"].links:
        node=link.from_node
        if node.type=="NORMAL_MAP" and node.inputs["Color"].links:
            image=node.inputs["Color"].links[0].from_node.image
            image.filepath_raw=str(destination / "Mascot_Normal.png")
            image.file_format='PNG'
            if image.size[0]>2048: image.scale(2048,2048)
            image.save()

bpy.ops.object.select_all(action='DESELECT')
skin.select_set(True)
arm.select_set(True)
bpy.context.view_layer.objects.active=arm
bpy.ops.export_scene.fbx(filepath=str(destination/"Tifas_Mascot.fbx"),use_selection=True,
    add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y',use_mesh_modifiers=False)
