"""Blender -> Unity geometry/skin/animation bridge. No still/video rendering.
Loads the exact authored source .blend, exports spatially batched static FBX,
and one animated FBX with original skin, camera markers and rigid motion.
Only supported material inputs are translated; unsupported Cycles optics are
deliberately approximated by Unity's forward PBR material system.
"""
import argparse, hashlib, json, math, os, sys
from collections import defaultdict
from pathlib import Path
import bpy
import bmesh
import numpy as np
from mathutils import Matrix, Vector

def separate_leaf_backs(mesh):
    # Some scans model both sides of a leaf with the same three indices.
    # FBX import validates this as a duplicate even with opposite winding/UVs.
    # Detach each extra side before cleanup, preserving both textured faces.
    tri=np.empty((len(mesh.loop_triangles),3),np.int32)
    mesh.loop_triangles.foreach_get('vertices',tri.ravel())
    _,first=np.unique(np.sort(tri,axis=1).view('V12'),return_index=True)
    if len(first)==len(tri):return
    assert len(mesh.polygons)==len(tri)
    bm=bmesh.new();bm.from_mesh(mesh)
    original=len(bm.faces)
    for _ in range(8):
        seen=set();extra=[]
        bm.verts.index_update()
        for face in bm.faces:
            key=tuple(sorted(v.index for v in face.verts))
            if key in seen:extra.append(face)
            seen.add(key)
        if not extra:break
        bmesh.ops.split(bm,geom=extra)
    else:raise RuntimeError('Could not isolate two-sided leaves: '+mesh.name)
    assert len(bm.faces)==original==len(tri)
    bm.to_mesh(mesh);bm.free();mesh.update()
    print('Isolated leaf back faces',mesh.name,original-len(first),flush=True)

def fit_driver_skin(scene, body, wheel):
    """Fit only the exported driving skin to the closed grip, leaving rig keys intact."""
    scene.frame_set(37)
    rig=body.find_armature()
    pose=body.evaluated_get(bpy.context.evaluated_depsgraph_get())
    local=wheel.matrix_world.inverted()
    to_wheel=local@pose.matrix_world
    bind=rig.matrix_world.inverted()@body.matrix_world
    weights={}
    for group in body.vertex_groups:
        bone=rig.pose.bones.get(group.name)
        if bone and bone.bone.use_deform:
            weights[group.index]=(local@rig.matrix_world@bone.matrix@bone.bone.matrix_local.inverted()@bind).to_3x3()
    edits=[]
    for v in body.data.vertices:
        if not any('Hand' in body.vertex_groups[g.group].name and g.weight>.05 for g in v.groups):
            continue
        p=to_wheel@pose.data.vertices[v.index].co
        normal=p-Vector((p.x,0,p.z)).normalized()*.205
        gap=normal.length-.023
        if gap>.042: continue
        # Feather thumb opposition toward the pad and ease compression around
        # the rim. Transform each displacement through the blended skin basis.
        thumb=sum(g.weight for g in v.groups if 'HandThumb' in body.vertex_groups[g.group].name)
        approach=.0064 if any(body.vertex_groups[g.group].name.startswith("LeftHandThumb") for g in v.groups) else .0058
        shift=max(0,-gap-.00045)-thumb*approach*max(0,min(1,(.042-gap)/.023))
        shift=max(shift,-gap-.00045)
        if abs(shift)<.00001: continue
        basis=Matrix.Identity(3)*0
        total=0
        for g in v.groups:
            if g.group in weights:
                basis+=weights[g.group]*g.weight
                total+=g.weight
        if total:
            edits.append((v.index,basis.inverted()@(normal.normalized()*(shift*total))))
    for i,offset in edits:
        body.data.vertices[i].co+=offset
    body.data.update()
    scene.frame_set(1)
    print('Driver contact vertices',len(edits),flush=True)

p=argparse.ArgumentParser()
p.add_argument('--shot',choices=('room','drive'),required=True)
p.add_argument('--out',type=Path,required=True)
a=p.parse_args(sys.argv[sys.argv.index('--')+1:])
out=a.out.resolve();out.mkdir(parents=True,exist_ok=True)
texdir=out/'textures';texdir.mkdir(exist_ok=True)
s=bpy.context.scene;s.frame_set(1)
bpy.context.view_layer.update()
if a.shot=='drive':
    fit_driver_skin(s,bpy.data.objects['AvatarBody'],bpy.data.objects['Steering wheel pivot'])
duration=36 if a.shot=='room' else 30
geo_types={'MESH','CURVE','FONT','SURFACE'}
# The authored windscreen droplets are sub-millimetre Cycles transmissive
# spheres. The built-in Unity pipeline has no transmission, so they export as
# opaque glossy beads and rasterise into a field of white dots across the glass
# (visible in the 0cf3adf capture set). The master scene keeps them for offline
# rendering; the runtime pane owns its water in CinematicRainGlass instead.
for o in s.objects:
    if o.name.startswith('Wiper sector rain'):o.hide_render=True
initial=[o for o in s.objects if o.type in geo_types and not o.hide_render]
rig=next(o for o in s.objects if o.type=='ARMATURE')
cam=s.camera
assert cam and cam.type=='CAMERA'
assert len(rig.pose.bones)>=60
camera_fov=math.degrees(2*math.atan(math.tan(cam.data.angle_x/2)*9/16))

def write_manifest(path,payload):
    """All-or-nothing manifest write: a killed export must never leave a truncated
    manifest that Unity would parse into a silently incomplete scene."""
    path=Path(path)
    tmp=path.with_suffix(path.suffix+'.tmp')
    with tmp.open('w',encoding='utf-8') as out:
        out.write(json.dumps(payload,ensure_ascii=False,indent=2)+'\n')
        out.flush()
        os.fsync(out.fileno())
    os.replace(tmp,path)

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
    intensity=.46 if sun else min(2.2,max(.12,l.energy/95))
    if 'Desk lamp amber pool' in name:intensity=1.85
    if 'Cool storm bounce' in name:intensity=1.60
    if 'Warm desk bounce' in name:intensity=.64
    if 'Subtle room bounce' in name:intensity=1.36
    if 'Wall reflected soft fill' in name:intensity=.88
    if 'Ceiling reflected ambient fill' in name:intensity=.72
    spot=l.type=='AREA' and ('Desk lamp' in name or 'Cool storm' in name or 'Street practical' in name or 'Warm desk bounce' in name or 'Subtle room bounce' in name or 'Wall reflected soft fill' in name or 'Ceiling reflected ambient fill' in name)
    rng=1000 if sun else (13 if 'Street' in name else 6 if a.shot=='room' else 2.4)
    if a.shot=='room':
        rng=3.1 if 'Desk lamp amber pool' in name else 4.0 if 'Warm desk bounce' in name else 6.8 if 'Cool storm bounce' in name or 'Subtle room bounce' in name else 5.8
    lights.append(dict(prefix=prefix,name=name,directional=sun,
        color=list(l.color),intensity=intensity,range=rng,spot=spot,spotAngle=115 if 'Cool storm' in name else 110 if 'Desk lamp' in name else 140 if a.shot=='room' else 78,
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
    name=prefix+hashlib.sha256(data).hexdigest()[:24]+ext
    dst=texdir/name
    if not dst.exists():dst.write_bytes(data)
    texture_cache[img.name]='textures/'+name
    return texture_cache[img.name]

# Record material mapping prior to replacing names so FBX material remapping
# cannot be confused by punctuation, duplicated names, Turkish glyph names etc.
for instance in initial:
    if instance.get("tlb_sku"):
        separate_leaf_backs(instance.data)
used_materials={m for o in initial for m in o.data.materials if m}
fallback=bpy.data.materials.new('Runtime neutral surface')
fallback.diffuse_color=(.24,.24,.24,1)
materials=[];projection={}
for i,m in enumerate(list(bpy.data.materials)):
    # Runtime windshield timing still consumes the authored rain-band records.
    # Other unused drive materials cannot affect any visible mesh; don't bake
    # their maps or ship them in the generated Resources prefab.
    if a.shot=='drive' and m not in used_materials and m!=fallback and 'Windshield water sweep sector' not in m.name:
        continue
    old=m.name;ident=f'TLBMat{i:04d}'
    prefix="district-" if old.startswith("PH_") and a.shot=="drive" else ""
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
    elif 'Condensation /' in old:mode='window';alpha=.58
    elif 'Reflective mirror glass' in old:mode='mirror';alpha=1
    elif 'Clock protective glass' in old:mode='transparent';alpha=.055
    elif 'Clear beaded rainwater' in old:mode='transparent';alpha=.12;tint=[.24,.32,.39,1]
    elif 'Windshield water sweep sector' in old:
        mode='transparent';alpha=.55;band=int(old.split()[-1])
    elif bs and bs.inputs['Alpha'].is_linked:mode='cutout'
    elif 'leaves' in old.lower() or 'grass blade' in old.lower() or 'eyelashes' in old.lower():mode='cutout'
    emission=list(value('Emission Color',(0,0,0,1)));strength=float(value('Emission Strength',0))
    if 'Condensation /' in old:
        tint=[.24,.29,.34,1];emission=[0,0,0,1];strength=0
    if 'Clear beaded rainwater' in old:emission=[.08,.14,.20,1];strength=.06
    if mode=='window':projection[m]=(1,1,1)
    if mode=='mirror':projection[m]=(1,1,1)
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
            limit=512 if prefix else 2048
            w=min(limit,ori.size[0]);h=min(limit,ori.size[1])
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
                if 'original skin/cloth' in old.lower():
                    arr[:,0]=0;arr[:,3]=np.clip(arr[:,3],.12,.37)
                key=prefix+hashlib.sha256(arr.tobytes()).hexdigest()[:24]+'.png'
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
    if prefix:
        for node in (base,rough,normal,metal,opacity):
            if node:node.image.buffers_free()
prefix=''
district_checks={o['tlb_sku']:[m.name for m in o.data.materials if m] for o in initial if o.get('tlb_sku')}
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
    if o.type=='MESH' and (o.data in shared or (o.data.users>5 and len(o.data.polygons)>50000)):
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
mirror_ids={x['id'] for x in materials if x['mode']=='mirror'}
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
            if m.materials[poly.material_index].name in mirror_ids:
                # The optical plane is local XZ; normalize the actual modeled glass.
                bb=o.bound_box
                xmin,xmax=min(vv[0] for vv in bb),max(vv[0] for vv in bb)
                zmin,zmax=min(vv[2] for vv in bb),max(vv[2] for vv in bb)
                uv.data[li].uv=((v.x-xmin)/max(.001,xmax-xmin),(v.z-zmin)/max(.001,zmax-zmin))
            else:uv.data[li].uv=(v[pair[0]]*scale[pair[0]],v[pair[1]]*scale[pair[1]])

# Preserve animation nodes and original skin, material-specific rain sectors,
# shared vegetation instances, and individually modeled entrance letters.
def preserved(o):
    return skin(o) or animated(o) or (o.data.users>5 and not o.name.startswith('Licensed facade')) or o.name.startswith(('Mounted glyph','Fallen '))
# Snapshot evaluated matrices *before* changing hierarchy. A linked mesh may
# be referenced by hundreds of facade panels. Blender object.join mutates the
# active mesh datablock, even when unselected objects still reference it.
# Never operate destructively on shared data.
def bounds_for(o,world=None):
    v=np.empty(len(o.data.vertices)*3,dtype=np.float32)
    o.data.vertices.foreach_get('co',v)
    v=v.reshape(-1,3)
    mat=np.asarray(world if world is not None else o.matrix_world,dtype=np.float64)
    points=v@mat[:3,:3].T+mat[:3,3]
    return np.min(points,axis=0),np.max(points,axis=0)

def triangles(o):
    return sum(max(0,len(f.vertices)-2) for f in o.data.polygons)

def snapshot(o):
    lo,hi=bounds_for(o)
    return {'lo':lo.tolist(),'hi':hi.tolist(),'triangles':triangles(o)}

def assert_bounds(o,expected,context):
    lo,hi=bounds_for(o)
    err=max(np.max(np.abs(lo-expected['lo'])),np.max(np.abs(hi-expected['hi'])))
    if err>.012 or triangles(o)!=expected['triangles']:
        raise RuntimeError(f'{context}: {o.name} displaced {err:.4f}m or changed triangles {triangles(o)}/{expected["triangles"]}')
    return float(err)

print('UV translation complete',flush=True)
worlds={o:o.matrix_world.copy() for o in geometry}
anchors={o:anchor(o) for o in geometry}
before={o:snapshot(o) for o in geometry if not anchors[o] and not skin(o)}
print('Source bounds recorded',len(before),flush=True)
static=[];dynamic=[];batches=defaultdict(list);expected={}
transparent={m['id'] for m in materials if m['mode'] in ('transparent','window')}
def optical_group(o):return 'optical' if all(m.name in transparent for m in o.data.materials) else 'solid'
def detach_static(o,bake):
    w=worlds[o]
    o.parent=None;o.matrix_parent_inverse=Matrix.Identity(4)
    if bake:
        if o.data.users>1:o.data=o.data.copy()
        # World-space mesh; no scaled/rotated parent or lossy TRS conversion,
        # and Unity's bounding box exactly matches actual baked vertices.
        o.data.transform(w);o.data.update();o.matrix_basis=Matrix.Identity(4)
    else:o.matrix_basis=w

for o in geometry:
    parent=anchors[o]
    if preserved(o):
        (dynamic if parent or skin(o) else static).append(o)
        if not parent and not skin(o):detach_static(o,False);expected[o]=before[o]
        continue
    if parent==o:
        dynamic.append(o);continue
    if parent:
        w=worlds[o]
        o.parent=parent;o.matrix_parent_inverse=Matrix.Identity(4);o.matrix_basis=parent.matrix_world.inverted()@w
        batches[('motion',parent.name,optical_group(o))].append(o)
    else:
        pos=worlds[o].translation
        detach_static(o,True)
        cell=(math.floor(pos.x/28),math.floor(pos.y/28)) if a.shot=='drive' else (0,0)
        if a.shot=='drive' and o.get('tlb_sku'):
            cell=('district',math.floor(pos.x/9),math.floor(pos.y/9))
        batches[('static',*cell,optical_group(o))].append(o)

bpy.context.view_layer.update()
# Detect a shear from the original non-uniformly scaled parent. Retain the
# linked instance when decomposable; bake only exceptional transforms.
for o in static:
    if o not in before:continue
    lo,hi=bounds_for(o);e=before[o]
    if max(np.max(np.abs(lo-e['lo'])),np.max(np.abs(hi-e['hi'])))>.012:
        detach_static(o,True)
bpy.context.view_layer.update()
for o in before:assert_bounds(o,before[o],'Pre-batch transform')
print('World-transform checks passed',len(before),flush=True)
for i,(group,objects) in enumerate(batches.items()):
    pieces=[];piece=[];verts=0
    for o in objects:
        n=len(o.data.vertices)
        if piece and verts+n>85000:pieces.append(piece);piece=[];verts=0
        piece.append(o);verts+=n
    if piece:pieces.append(piece)
    for j,piece in enumerate(pieces):
        active=piece[0]
        if group[0]=='static':
            e={'lo':np.min([before[o]['lo'] for o in piece],axis=0).tolist(),
               'hi':np.max([before[o]['hi'] for o in piece],axis=0).tolist(),
               'triangles':sum(before[o]['triangles'] for o in piece)}
        if len(piece)>1:
            if active.data.users>1:active.data=active.data.copy()
            select(piece);bpy.ops.object.join();active=bpy.context.view_layer.objects.active
        active.name=f'TLB_{"M" if group[0]=="motion" else "S"}_{i:03d}_{j:02d}'
        if group[1]=='district':active.name='District_'+active.name
        (dynamic if group[0]=='motion' else static).append(active)
        if group[0]=='static':expected[active]=e
bpy.context.view_layer.update()
max_error=0.
for o,e in expected.items():max_error=max(max_error,assert_bounds(o,e,'Post-batch geometry'))
# Compare exact per-mesh actual vertices and triangles before sending FBX.
# Unity measures the imported surface itself, so record the same tight
# world-space surface extent. An object's local bounding box, once rotated,
# describes a larger volume than the surface it encloses and would disagree
# with the imported geometry for every rotated instance.
def surface_bounds(o):
    mesh=o.data
    v=np.empty((len(mesh.vertices),3),np.float32);mesh.vertices.foreach_get('co',v.ravel())
    t=np.empty((len(mesh.loop_triangles),3),np.int32);mesh.loop_triangles.foreach_get('vertices',t.ravel())
    points=v[t].reshape(-1,3).astype(np.float64)
    mat=np.asarray(o.matrix_world,dtype=np.float64)
    world=points@mat[:3,:3].T+mat[:3,3]
    return world.min(axis=0),world.max(axis=0)
# Unity's FBX importer may drop zero-area/sliver polygons (in particular
# bevels clamped to half a very thin box). Triangulate static exports in
# Blender, remove only measured sub-micrometre-altitude faces, and keep the
# exact remaining topology in the manifest. Do not relax the Unity gate.
def sliver_triangle_vertices(mesh):
    mesh.calc_loop_triangles()
    v=np.empty((len(mesh.vertices),3),np.float32);mesh.vertices.foreach_get('co',v.ravel())
    t=np.empty((len(mesh.loop_triangles),3),np.int32);mesh.loop_triangles.foreach_get('vertices',t.ravel())
    p=v[t].astype(np.float64)
    a=p[:,1]-p[:,0];b=p[:,2]-p[:,0];c=p[:,2]-p[:,1]
    longest=np.maximum.reduce([np.linalg.norm(a,axis=1),np.linalg.norm(b,axis=1),np.linalg.norm(c,axis=1)])
    altitude=np.linalg.norm(np.cross(a,b),axis=1)/np.maximum(longest,1e-30)
    return t[altitude<=1e-6]

def sliver_triangles(mesh):return len(sliver_triangle_vertices(mesh))

groups=defaultdict(list)
for o in static:groups[o.data].append(o)
removed=0
for mesh,objects in groups.items():
    bad=sliver_triangles(mesh)
    # Preserve shared meshes: FBX use_triangles would copy each instance.
    # Triangulate once per unique static mesh and keep existing triangle-only geometry.
    if not bad and all(len(f.vertices)==3 for f in mesh.polygons):continue
    # Operate on a separate datablock; keep any animated users untouched.
    if all(len(f.vertices)==3 for f in mesh.polygons):
        clean=mesh.copy()
    else:
        # Preserve authored split normal/UV data when triangulating valid faces.
        proxy=bpy.data.objects.new('Static triangulation temporary',mesh);s.collection.objects.link(proxy)
        modifier=proxy.modifiers.new('Explicit FBX triangles','TRIANGULATE')
        modifier.keep_custom_normals=True;modifier.quad_method='BEAUTY';modifier.ngon_method='BEAUTY'
        dg=bpy.context.evaluated_depsgraph_get()
        clean=bpy.data.meshes.new_from_object(proxy.evaluated_get(dg),preserve_all_data_layers=True,depsgraph=dg)
        bpy.data.objects.remove(proxy,do_unlink=True)
    count=0
    visible={}
    invalid=sliver_triangle_vertices(clean)
    if len(invalid):
        # Use exactly the same double-precision predicate for detection and
        # deletion. BMesh.calc_area() uses float arithmetic and can disagree
        # on near-collinear triangles in world-baked geometry.
        assert all(len(f.vertices)==3 for f in clean.polygons)
        bad_keys={tuple(sorted(row)) for row in invalid.tolist()}
        expected_valid=len(clean.polygons)-len(invalid)
        bm=bmesh.new();bm.from_mesh(clean);bm.verts.index_update()
        faces=[f for f in bm.faces if tuple(sorted(v.index for v in f.verts)) in bad_keys]
        # Bounds of the retained surface, independent of loose vertices or
        # isolated collapsed islands. Record every valid triangle before deletion.
        rejected=set(faces)
        def retained():
            return sorted((f.material_index,tuple(sorted(tuple(v.co) for v in f.verts)))
                          for f in bm.faces if f not in rejected)
        original=retained()
        if len(original)!=expected_valid:raise RuntimeError('Sliver selection mismatch: '+mesh.name)
        points=np.asarray([v for _,tri in original for v in tri],dtype=np.float64)
        for obj in objects:
            mat=np.asarray(obj.matrix_world,dtype=np.float64)
            world=points@mat[:3,:3].T+mat[:3,3]
            visible[obj]=(world.min(axis=0),world.max(axis=0))
        if faces:bmesh.ops.delete(bm,geom=faces,context='FACES')
        rejected.clear()
        loose=[v for v in bm.verts if not v.link_faces]
        if loose:bmesh.ops.delete(bm,geom=loose,context='VERTS')
        if retained()!=original:raise RuntimeError('Valid face geometry or material changed: '+mesh.name)
        del original,points,world
        bm.to_mesh(clean);bm.free();clean.update()
        if len(clean.polygons)!=expected_valid:
            raise RuntimeError(f'Static cleanup changed valid face count: {mesh.name}: {len(clean.polygons)} vs {expected_valid}')
        count=len(invalid)
    if sliver_triangles(clean):raise RuntimeError('Degenerate runtime geometry remains: '+mesh.name)
    if not clean.polygons:raise RuntimeError('Cleanup removed an entire static mesh: '+mesh.name)
    for o in objects:
        old_lo,old_hi=visible[o] if o in visible else bounds_for(o)
        o.data=clean
        new_lo,new_hi=bounds_for(o)
        if max(np.max(np.abs(old_lo-new_lo)),np.max(np.abs(old_hi-new_hi)))>.012:
            raise RuntimeError('Degenerate cleanup changed visible bounds: '+o.name)
    removed+=count
    if count:print('Cleaned static slivers',objects[0].name,count,'faces,',len(objects),'instances',flush=True)
bpy.context.view_layer.update()
static_checks=[]
for o in static:
    o.data.calc_loop_triangles()
    count=len(o.data.loop_triangles)
    if not 0<count<=350000:raise RuntimeError(f'Invalid static runtime mesh {o.name}: {count} triangles')
    lo,hi=surface_bounds(o)
    static_checks.append(dict(name=o.name,lo=lo.tolist(),hi=hi.tolist(),triangles=count))
print('Removed only sub-micrometre static triangle slivers:',removed,flush=True)
basis=[marker('TLB_STATIC_'+n,Vector(v)) for n,v in [('O',(0,0,0)),('X',(1,0,0)),('Y',(0,1,0)),('Z',(0,0,1))]]
print('Batched geometry',len(static),len(dynamic),'max world bounds delta',max_error,flush=True)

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
export('environment.fbx',static+basis,False)
# Remove static geometry from depsgraph during animation sampling, preserving
# only the authored moving hierarchy and motion markers.
for o in list(s.objects):
    if o not in animset:bpy.data.objects.remove(o,do_unlink=True)
export('motion.fbx',animset,True)
density=json.loads(s.get('tlb_density','{}') or '{}')
result=dict(version=2,shot=a.shot,duration=duration,fov=camera_fov,density=density,
    districtChecks=district_checks,materialList=materials,lightList=lights,sky=sky,staticChecks=static_checks,geometryMaxError=max_error,
    staticRenderers=len(static),dynamicRenderers=len(dynamic),bones=len(rig.pose.bones))
write_manifest(out/'manifest.json',result)
print('Realtime export succeeded:',a.shot, 'static',len(static),'motion',len(dynamic),flush=True)
