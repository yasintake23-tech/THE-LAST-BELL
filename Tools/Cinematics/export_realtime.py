"""Blender -> Unity geometry/skin/animation bridge. No still/video rendering.
Loads the exact authored source .blend, exports spatially batched static FBX,
and one animated FBX with original skin, camera markers and rigid motion.
Only supported material inputs are translated; unsupported Cycles optics are
deliberately approximated by Unity's forward PBR material system.
"""
import argparse, hashlib, json, math, sys
from collections import defaultdict
from pathlib import Path
import bpy
from mathutils import Matrix, Vector

p=argparse.ArgumentParser()
p.add_argument('--shot',choices=('room','drive'),required=True)
p.add_argument('--out',type=Path,required=True)
a=p.parse_args(sys.argv[sys.argv.index('--')+1:])
out=a.out.resolve();out.mkdir(parents=True,exist_ok=True)
texdir=out/'textures';texdir.mkdir(exist_ok=True)
s=bpy.context.scene;s.frame_set(1)
bpy.context.view_layer.update()
duration=36 if a.shot=='room' else 30
geo_types={'MESH','CURVE','FONT','SURFACE'}
initial=[o for o in s.objects if o.type in geo_types and not o.hide_render]
rig=next(o for o in s.objects if o.type=='ARMATURE')
cam=s.camera
assert cam and cam.type=='CAMERA'
assert len(rig.pose.bones)>=60
camera_fov=math.degrees(2*math.atan(math.tan(cam.data.angle_x/2)*9/16))

def marker(name,world,parent=None):
    o=bpy.data.objects.new(name,None);s.collection.objects.link(o)
    if parent:o.parent=parent
    o.location=parent.matrix_world.inverted()@world if parent else world
    return o

def aim_markers(prefix,obj,parent=None):
    mat=obj.matrix_world
    return [marker(prefix+'_O',mat.translation,parent),
            marker(prefix+'_F',mat@Vector((0,0,-1)),parent),
            marker(prefix+'_U',mat@Vector((0,1,0)),parent)]

markers=aim_markers('TLB_CAM',cam,cam.parent)
lights=[]
for i,o in enumerate([x for x in s.objects if x.type=='LIGHT' and not x.hide_render]):
    prefix=f'TLB_L{i:02d}'
    markers.extend(aim_markers(prefix,o,o.parent))
    l=o.data;name=o.name
    # Built-in Unity light units differ from Cycles watts. Bounded artist
    # translation, deliberately no shadow on every street fixture.
    sun=l.type=='SUN'
    intensity=.72 if sun else min(2.6,max(.12,l.energy/80))
    if 'Desk lamp amber pool' in name:intensity=3.1
    if 'Cool storm bounce' in name:intensity=1.45
    spot=l.type=='AREA' and ('Desk lamp' in name or 'Cool storm' in name or 'Street practical' in name)
    rng=1000 if sun else (13 if 'Street' in name else 6 if a.shot=='room' else 2.4)
    lights.append(dict(prefix=prefix,name=name,directional=sun,
        color=list(l.color),intensity=intensity,range=rng,spot=spot,spotAngle=115 if 'Cool storm' in name else 100 if 'Desk lamp' in name else 78,
        shadow=sun or 'Desk lamp amber pool' in name or 'Cool storm bounce' in name,
        flash='Cool storm bounce' in name,street='Street practical' in name))
if a.shot=='room':
    recv=bpy.data.objects['Animated receiver']
    markers.extend([marker('TLB_CORD_START',Vector((-.23,-.27,.91))),
                    marker('TLB_CORD_END',recv.matrix_world.translation+Vector((-.065,0,-.035)),recv)])

def image_of(socket,seen=None):
    if socket is None or not socket.is_linked:return None
    seen=set() if seen is None else seen
    for link in socket.links:
        n=link.from_node
        if n in seen:continue
        seen.add(n)
        if n.type=='TEX_IMAGE' and n.image:return n
        # Avoid following coordinate inputs into unrelated paths.
        for inp in n.inputs:
            result=image_of(inp,seen)
            if result:return result
    return None

texture_cache={}
def texture(img):
    if not img:return ''
    if img.name in texture_cache:return texture_cache[img.name]
    path=Path(bpy.path.abspath(img.filepath));ext=path.suffix.lower()
    if img.packed_file: data=bytes(img.packed_file.data)
    elif path.is_file():data=path.read_bytes()
    else:return ''
    if ext not in ('.png','.jpg','.jpeg','.tga','.hdr','.exr','.bmp'):return ''
    name=hashlib.sha256(data).hexdigest()[:24]+ext
    dst=texdir/name
    if not dst.exists():dst.write_bytes(data)
    texture_cache[img.name]='textures/'+name
    return texture_cache[img.name]

# Record material mapping prior to replacing names so FBX material remapping
# cannot be confused by punctuation, duplicated names, Turkish glyph names etc.
used_materials={m for o in initial for m in o.data.materials if m}
fallback=bpy.data.materials.new('Runtime neutral surface')
fallback.diffuse_color=(.24,.24,.24,1)
materials=[];projection={}
for i,m in enumerate(list(bpy.data.materials)):
    old=m.name;ident=f'TLBMat{i:04d}'
    bs=next((n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED'),None) if m.use_nodes else None
    def value(key,default):
        return bs.inputs[key].default_value if bs and key in bs.inputs else default
    base=image_of(bs.inputs['Base Color']) if bs else None
    normal=image_of(bs.inputs['Normal']) if bs else None
    rough=image_of(bs.inputs['Roughness']) if bs else None
    metal=image_of(bs.inputs['Metallic']) if bs else None
    tint=list(value('Base Color',m.diffuse_color))
    if base:
        tint=[1,1,1,1]
        if bs.inputs['Base Color'].is_linked:
            src=bs.inputs['Base Color'].links[0].from_node
            if src.type=='MIX_RGB' and src.blend_type=='MULTIPLY' and not src.inputs[2].is_linked:tint=list(src.inputs[2].default_value)
        if 'leaves' in old.lower():tint=[.80,.80,.67,1]
    mode='opaque';alpha=1.;band=-1
    if 'automotive laminated' in old:mode='transparent';alpha=.09
    elif 'Condensation /' in old:mode='window';alpha=.40
    elif 'Clock protective glass' in old:mode='transparent';alpha=.055
    elif 'Clear beaded rainwater' in old:mode='transparent';alpha=.49;tint=[.30,.50,.72,1]
    elif 'Windshield water sweep sector' in old:
        mode='transparent';alpha=.55;band=int(old.split()[-1])
    elif bs and bs.inputs['Alpha'].is_linked:mode='cutout'
    elif 'leaves' in old.lower() or 'grass blade' in old.lower() or 'eyelashes' in old.lower():mode='cutout'
    emission=list(value('Emission Color',(0,0,0,1)));strength=float(value('Emission Strength',0))
    if 'Condensation /' in old:
        tint=[.23,.34,.43,1];emission=[0,0,0,1];strength=0
    if 'Clear beaded rainwater' in old:emission=[.08,.19,.38,1];strength=.3
    if mode=='window':projection[m]=(1,1,1)
    if base and base.projection=='BOX':
        scale=(1,1,1)
        if base.inputs['Vector'].is_linked:
            node=base.inputs['Vector'].links[0].from_node
            if node.type=='VECT_MATH' and node.operation=='MULTIPLY':scale=tuple(node.inputs[1].default_value)
        projection[m]=scale
    # Export real packed source maps and bake channel-packed smoothness/metallic
    # using image pixels, not an expensive scene render.
    packed=''
    if rough or metal:
        try:
            import numpy as np
            def read_channel(node,socket_name,default,w,h):
                if not node:return np.full(w*h,default,dtype=np.float32)
                im=node.image.copy()
                if tuple(im.size)!=(w,h):im.scale(w,h)
                pixels=np.empty(w*h*4,dtype=np.float32);im.pixels.foreach_get(pixels)
                channel=0
                factor=1.
                sock=bs.inputs[socket_name]
                while sock.is_linked:
                    link=sock.links[0];src=link.from_node
                    if src.type in ('SEPARATE_COLOR','SEPRGB'):
                        channel={'Red':0,'Green':1,'Blue':2,'R':0,'G':1,'B':2}.get(link.from_socket.name,0);break
                    if src.type=='MATH' and src.operation=='MULTIPLY':
                        factor*=float(src.inputs[1].default_value);sock=src.inputs[0];continue
                    break
                result=pixels.reshape(-1,4)[:,channel].copy()*factor
                bpy.data.images.remove(im)
                return result
            ori=(rough or metal).image
            w=min(1024,ori.size[0]);h=min(1024,ori.size[1])
            if w and h:
                arr=np.zeros((w*h,4),dtype=np.float32)
                arr[:,0]=read_channel(metal,'Metallic',float(value('Metallic',0)),w,h)
                arr[:,3]=1-np.clip(read_channel(rough,'Roughness',float(value('Roughness',.5)),w,h),0,1)
                arr[:,1]=1.
                if rough and ('_arm_' in rough.image.name.lower() or '_arm_' in rough.image.filepath.lower()):
                    im=rough.image.copy()
                    if tuple(im.size)!=(w,h):im.scale(w,h)
                    px=np.empty(w*h*4,dtype=np.float32);im.pixels.foreach_get(px);arr[:,1]=px.reshape(-1,4)[:,0]
                    bpy.data.images.remove(im)
                if 'outfit' in old.lower() or 'jacket' in old.lower():arr[:,3]=np.minimum(arr[:,3],.35)
                key=hashlib.sha256(arr.tobytes()).hexdigest()[:24]+'.png'
                path=texdir/key
                if not path.exists():
                    im=bpy.data.images.new(key,width=w,height=h,alpha=True)
                    im.colorspace_settings.name='Non-Color';im.pixels.foreach_set(arr.ravel());im.filepath_raw=str(path);im.file_format='PNG';im.save();bpy.data.images.remove(im)
                packed='textures/'+key
        except Exception as exc:raise RuntimeError(f'Cannot translate PBR maps for {old}') from exc
    base_path=texture(base.image) if base else ''
    # Poly Haven broadleaf has a separate opacity map; preserve it in the Unity
    # cutout texture instead of displaying opaque rectangular leaf cards.
    opacity=image_of(bs.inputs['Alpha']) if bs else None
    if mode=='cutout' and base and opacity and opacity.image!=base.image:
        import numpy as np
        w=min(2048,base.image.size[0]);h=min(2048,base.image.size[1])
        def pixels(image):
            copy=image.copy()
            if tuple(copy.size)!=(w,h):copy.scale(w,h)
            values=np.empty(w*h*4,dtype=np.float32);copy.pixels.foreach_get(values)
            bpy.data.images.remove(copy)
            return values.reshape(-1,4)
        rgba=pixels(base.image);mask=pixels(opacity.image)
        rgba[:,3]=mask[:,0]
        key=hashlib.sha256(rgba.tobytes()).hexdigest()[:24]+'.png'
        if not (texdir/key).exists():
            im=bpy.data.images.new(key,width=w,height=h,alpha=True)
            im.colorspace_settings.name='sRGB';im.pixels.foreach_set(rgba.ravel())
            im.filepath_raw=str(texdir/key);im.file_format='PNG';im.save();bpy.data.images.remove(im)
        base_path='textures/'+key
    materials.append(dict(id=ident,label=old,used=m in used_materials,base=base_path,
        normal=texture(normal.image) if normal else '',packed=packed,
        height=texture(m.node_tree.nodes['TLB Height'].image) if m.use_nodes and 'TLB Height' in m.node_tree.nodes else '',
        color=tint,metallic=float(value('Metallic',0)),smoothness=1-float(value('Roughness',.5)),
        emission=emission,emissionStrength=strength,mode=mode,alpha=alpha,rainBand=band))
    m.name=ident
sky=''
if a.shot=='drive':
    env=next((n for n in s.world.node_tree.nodes if n.type=='TEX_ENVIRONMENT'),None)
    if env and env.image:sky=texture(env.image)

def animated(o):return bool(o.animation_data and o.animation_data.action)
def inside(o,root):
    while o:
        if o==root:return True
        o=o.parent
    return False
actor_top=rig
while actor_top.parent and not animated(actor_top.parent):actor_top=actor_top.parent
# Avoid treating the entire vehicle as the armature's private hierarchy:
# only keep skinned meshes and their ancestors in the non-merged character.
def skin(o):return o.type=='MESH' and any(m.type=='ARMATURE' for m in o.modifiers)
def anchor(o):
    cur=o
    while cur:
        if animated(cur) or cur.type=='ARMATURE':return cur
        cur=cur.parent
    return None

# Exclude animated telephone curve geometry: it is rebuilt as a live coiled
# line in Unity using the two actual marker positions, never a frozen cable.
geometry=[o for o in initial if not o.name.startswith('Coiled flexible telephone cord')]
# One shared detailed source tree has 2M polygons; never duplicate it 34x.
# Apply one LOD reduction and retain the resulting genuine leaf/trunk mesh.
def source_tree_lod(o):
    # Select complete connected leaf islands, not arbitrary collapsed leaf
    # triangles. Retain original UVs and distribute larger intact leaves over
    # the original canopy. Decimate only the woody branch/trunk mesh.
    import numpy as np
    mesh=o.data
    n=len(mesh.polygons)
    material=np.empty(n,np.int32);mesh.polygons.foreach_get('material_index',material)
    start=np.empty(n,np.int32);mesh.polygons.foreach_get('loop_start',start)
    count=np.empty(n,np.int32);mesh.polygons.foreach_get('loop_total',count)
    if not np.all(count==3):raise RuntimeError('Expected triangulated source tree')
    loop=np.empty(len(mesh.loops),np.int32);mesh.loops.foreach_get('vertex_index',loop)
    coords=np.empty(len(mesh.vertices)*3,np.float32);mesh.vertices.foreach_get('co',coords);coords=coords.reshape(-1,3)
    leaf=np.flatnonzero(np.array([any(x['id']==m.name and 'leaves' in x['label'].lower() for x in materials) for m in mesh.materials])[material])
    triangles=loop[start[leaf,None]+np.arange(3)]
    labels=np.arange(len(coords),dtype=np.int32)
    for _ in range(30):
        old=labels.copy()
        for a,b in ((0,1),(1,2),(2,0)):
            np.minimum.at(labels,triangles[:,a],labels[triangles[:,b]])
            np.minimum.at(labels,triangles[:,b],labels[triangles[:,a]])
        labels=labels[labels]
        if np.array_equal(old,labels):break
    roots,sizes=np.unique(labels[triangles[:,0]],return_counts=True)
    rng=np.random.default_rng(706)
    small=roots[sizes<40];large=roots[sizes>=40]
    chosen=np.concatenate([rng.choice(small,min(2600,len(small)),replace=False),rng.choice(large,min(280,len(large)),replace=False)])
    leaf_faces=leaf[np.isin(labels[triangles[:,0]],chosen)]
    def subset(name,indices,enlarge=False):
        corners=start[indices,None]+np.arange(3)
        vertices,inv=np.unique(loop[corners].reshape(-1),return_inverse=True)
        points=coords[vertices].copy()
        if enlarge:
            _,groups=np.unique(labels[vertices],return_inverse=True)
            center=np.zeros((groups.max()+1,3),np.float32);np.add.at(center,groups,points)
            center/=np.bincount(groups)[:,None]
            points=center[groups]+(points-center[groups])*2.25
        result=bpy.data.meshes.new(name)
        result.from_pydata(points.tolist(),[],inv.reshape(-1,3).tolist())
        for m in mesh.materials:result.materials.append(m)
        result.polygons.foreach_set('material_index',material[indices].astype(np.int32))
        for src in mesh.uv_layers:
            uv=result.uv_layers.new(name=src.name)
            values=np.empty(len(mesh.loops)*2,np.float32);src.data.foreach_get('uv',values)
            uv.data.foreach_set('uv',values.reshape(-1,2)[corners.reshape(-1)].reshape(-1))
        result.polygons.foreach_set('use_smooth',np.ones(len(indices),dtype=np.bool_))
        result.update();return result
    leaves=subset('Intact source canopy islands',leaf_faces,True)
    woody=subset('Source branches and trunk',np.flatnonzero(~np.isin(material,np.unique(material[leaf]))))
    trunk=bpy.data.objects.new('Tree LOD woody core',woody);s.collection.objects.link(trunk)
    mod=trunk.modifiers.new('Woody core LOD','DECIMATE');mod.ratio=.15
    dg=bpy.context.evaluated_depsgraph_get()
    reduced=bpy.data.meshes.new_from_object(trunk.evaluated_get(dg),preserve_all_data_layers=True,depsgraph=dg)
    trunk.modifiers.clear();trunk.data=reduced
    foliage=bpy.data.objects.new('Tree LOD intact leaves',leaves);s.collection.objects.link(foliage)
    for obj in list(bpy.context.selected_objects):obj.select_set(False)
    trunk.select_set(True);foliage.select_set(True);bpy.context.view_layer.objects.active=trunk
    bpy.ops.object.join()
    result=trunk.data;bpy.data.objects.remove(trunk,do_unlink=True)
    if len(result.polygons)>140000:raise RuntimeError('Tree LOD exceeded budget')
    print('Source leaf islands retained:',len(chosen),'triangles:',len(result.polygons),flush=True)
    return result

shared={}
for o in geometry:
    if o.type=='MESH' and o.data.users>5 and len(o.data.polygons)>50000:
        key=o.data
        if key not in shared:
            if 'broadleaf' in o.name.lower():reduced=source_tree_lod(o)
            else:
                mod=o.modifiers.new('Realtime source LOD','DECIMATE')
                mod.ratio=min(1.,30000/max(1,len(key.polygons)))
                dg=bpy.context.evaluated_depsgraph_get()
                reduced=bpy.data.meshes.new_from_object(o.evaluated_get(dg),preserve_all_data_layers=True,depsgraph=dg)
                o.modifiers.remove(mod)
            shared[key]=reduced
            print('Shared LOD',key.name,len(key.polygons),'->',len(reduced.polygons),flush=True)
            if len(reduced.polygons)>140000:raise RuntimeError('Source tree LOD exceeds 100k faces')
        o.data=shared[key]

# Convert actual bevelled static geometry, engraved text and rigid curves to
# meshes once. Skinned source meshes stay untouched; FBX retains bone weights.
names=[o.name for o in geometry]
converted=[o for o in geometry if not skin(o) and (o.type!='MESH' or (o.modifiers and o.data.users==1))]
def select(objects):
    for o in list(bpy.context.selected_objects):o.select_set(False)
    for o in objects:o.hide_set(False);o.select_set(True)
    if objects:bpy.context.view_layer.objects.active=objects[0]
if converted:
    select(converted);bpy.ops.object.convert(target='MESH',keep_original=False)
geometry=[bpy.data.objects[n] for n in names if n in bpy.data.objects]
assert all(o.type=='MESH' for o in geometry)
bpy.context.view_layer.update()
print('Converted geometry',len(geometry),flush=True)

# Translate Blender object/box projection to per-face UVs before batching.
# Existing authored UVs (including scanned props, character and foliage) remain.
done=set()
for o in geometry:
    m=o.data
    if m in done:continue
    done.add(m)
    if not m.materials:m.materials.append(fallback)
    for i,mat in enumerate(m.materials):
        if mat is None:m.materials[i]=fallback
    if not any(mat in projection for mat in m.materials):continue
    uv=m.uv_layers.active or m.uv_layers.new(name='OpeningUV')
    for poly in m.polygons:
        scale=projection.get(m.materials[poly.material_index])
        if scale is None:continue
        axis=max(range(3),key=lambda i:abs(poly.normal[i]))
        pair=((1,2),(0,2),(0,1))[axis]
        for li in poly.loop_indices:
            v=m.vertices[m.loops[li].vertex_index].co
            uv.data[li].uv=(v[pair[0]]*scale[pair[0]],v[pair[1]]*scale[pair[1]])

# Preserve animation nodes and original skin, material-specific rain sectors,
# shared vegetation instances, and individually modeled entrance letters.
def preserved(o):
    return skin(o) or animated(o) or (o.data.users>5 and not o.name.startswith('Licensed facade')) or o.name.startswith(('Wiper sector rain','Mounted glyph','Fallen '))
def reparent(o,parent):
    w=o.matrix_world.copy();o.parent=parent;o.matrix_world=w

static=[];dynamic=[];batches=defaultdict(list)
transparent={m['id'] for m in materials if m['mode'] in ('transparent','window')}
def optical_group(o):return 'optical' if all(m.name in transparent for m in o.data.materials) else 'solid'
for o in geometry:
    parent=anchor(o)
    if preserved(o):
        (dynamic if parent or skin(o) else static).append(o)
        if not parent and not skin(o):reparent(o,None)
        continue
    if parent==o:
        dynamic.append(o);continue
    if parent:
        reparent(o,parent);batches[('motion',parent.name,optical_group(o))].append(o)
    else:
        pos=o.matrix_world.translation
        reparent(o,None)
        cell=(math.floor(pos.x/28),math.floor(pos.y/28)) if a.shot=='drive' else (0,0)
        batches[('static',*cell,optical_group(o))].append(o)
bpy.context.view_layer.update()
for i,(group,objects) in enumerate(batches.items()):
    # Limit single combined mesh sizes for upload and import memory.
    pieces=[];piece=[];verts=0
    for o in objects:
        n=len(o.data.vertices)
        if piece and verts+n>85000:pieces.append(piece);piece=[];verts=0
        piece.append(o);verts+=n
    if piece:pieces.append(piece)
    for j,piece in enumerate(pieces):
        active=piece[0]
        if len(piece)>1:
            select(piece);bpy.ops.object.join();active=bpy.context.view_layer.objects.active
        active.name=f'TLB_{"M" if group[0]=="motion" else "S"}_{i:03d}_{j:02d}'
        (dynamic if group[0]=='motion' else static).append(active)
print('Batched geometry',len(static),len(dynamic),flush=True)

# Animation FBX must include only real motion hierarchy, never the full static
# geometry; the three camera basis markers remain under the physical car root.
animset=set(dynamic+markers+[rig])
for o in list(animset):
    parent=o.parent
    while parent:
        animset.add(parent);parent=parent.parent
# Unweighted hidden meshes must not be exported as geometry.
assert not any(o.type=='MESH' and o.hide_render for o in animset)
def export(name,objects,anim):
    select(list(objects))
    bpy.ops.export_scene.fbx(filepath=str(out/name),use_selection=True,
        object_types={'EMPTY','ARMATURE','MESH'},axis_forward='-Z',axis_up='Y',
        apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',
        use_mesh_modifiers=True,use_mesh_modifiers_render=True,
        add_leaf_bones=False,use_armature_deform_only=False,
        bake_anim=anim,bake_anim_use_all_bones=True,bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=False,bake_anim_force_startend_keying=True,
        bake_anim_step=3.0,bake_anim_simplify_factor=.1,
        path_mode='STRIP',embed_textures=False)
export('environment.fbx',static,False)
# Remove static geometry from depsgraph during animation sampling, preserving
# only the authored moving hierarchy and motion markers.
for o in list(s.objects):
    if o not in animset:bpy.data.objects.remove(o,do_unlink=True)
export('motion.fbx',animset,True)
result=dict(version=1,shot=a.shot,duration=duration,fov=camera_fov,
    materialList=materials,lightList=lights,sky=sky,
    staticRenderers=len(static),dynamicRenderers=len(dynamic),bones=len(rig.pose.bones))
(out/'manifest.json').write_text(json.dumps(result,ensure_ascii=False,indent=2)+'\n')
print('Realtime export succeeded:',a.shot, 'static',len(static),'motion',len(dynamic),flush=True)
