"""THE LAST BELL offline opening. Blender 4.3+, real repository FBXs and textures.
Run from the repository: blender -b -t 8 -P Tools/Cinematics/build_opening.py -- --shot room --out /tmp/tlb --frames 1,390,690
Use --animation for all frames; --reduced-flash produces the alternate room master.
The shot is a production candidate, not a claim of reference-equivalent art.
"""
import argparse, json, math, random, sys
from pathlib import Path

sys.path.insert(0,str(Path(__file__).resolve().parent))
import district_density as DD
import bpy, bmesh
from mathutils import Vector, Quaternion, Matrix
from math import sin, cos, pi

P=argparse.ArgumentParser()
P.add_argument('--shot',choices=['room','drive'],required=True)
P.add_argument('--out',type=Path,required=True)
P.add_argument('--frames',default='')
P.add_argument('--animation',action='store_true')
P.add_argument('--reduced-flash',action='store_true')
P.add_argument('--resolution',type=int,default=1920)
P.add_argument('--samples',type=int,default=48)
P.add_argument('--pack',action='store_true')
P.add_argument('--unity',action='store_true',help='Unity supplies the playable academy exterior')
P.add_argument('--details',action='store_true',help='Render the two sign inspection cameras as well')
P.add_argument('--device',choices=['CPU','CUDA','OPTIX','HIP','METAL','ONEAPI'],default='CPU')
P.add_argument('--no-denoise',action='store_true',help='For Blender builds compiled without OpenImageDenoise')
A=P.parse_args(sys.argv[sys.argv.index('--')+1:])
CACHE=Path(__file__).resolve().parent/'.asset-cache'
SURFACES=json.loads((Path(__file__).resolve().parent/'surfaces.json').read_text())
ROOT=Path(__file__).resolve().parents[2]; AS=ROOT/'Assets'; MODELS=AS/'Environment/External/Models'; FAC=AS/'Environment/External/Facility'; OPEN=AS/'Environment/External/Opening'; MAT=AS/'Characters/Protagonist/Materials'
A.out=A.out.resolve(); A.out.mkdir(parents=True,exist_ok=True)
random.seed(103)
bpy.ops.wm.read_factory_settings(use_empty=True)
S=bpy.context.scene
S.render.engine='CYCLES'; S.cycles.samples=A.samples; S.cycles.use_denoising=not A.no_denoise
if A.device!='CPU':
    prefs=bpy.context.preferences.addons['cycles'].preferences
    prefs.compute_device_type=A.device; prefs.get_devices()
    found=False
    for device in prefs.devices:
        device.use=device.type==A.device
        found |= device.use
    if not found:raise RuntimeError('Requested render device unavailable: '+A.device)
    S.cycles.device='GPU'
S.cycles.max_bounces=7; S.cycles.transmission_bounces=5; S.cycles.transparent_max_bounces=8
S.render.resolution_x=A.resolution; S.render.resolution_y=round(A.resolution*9/16); S.render.resolution_percentage=100
S.render.fps=30; S.render.image_settings.file_format='PNG'; S.render.image_settings.color_mode='RGB'
S.render.use_motion_blur=True; S.render.motion_blur_shutter=.25
S.view_settings.view_transform='AgX'
S.world=bpy.data.worlds.new('Weather'); S.world.use_nodes=True
bg=S.world.node_tree.nodes.get('Background'); bg.inputs[0].default_value=(.19,.25,.34,1); bg.inputs[1].default_value=.33
S.frame_start=1; S.frame_end=1080 if A.shot=='room' else 900

def real(path):
    path=Path(path)
    if not path.is_file() or path.stat().st_size<256 and path.read_bytes().startswith(b'version https://git-lfs'):
        raise RuntimeError('Missing hydrated asset: '+str(path))
    return str(path)

def mat(name,col,rough=.5,metal=0,noise=None,grain=None,emit=0):
    m=bpy.data.materials.new(name); m.use_nodes=True
    nt=m.node_tree; p=nt.nodes.get('Principled BSDF')
    p.inputs['Base Color'].default_value=(*col,1); p.inputs['Roughness'].default_value=rough; p.inputs['Metallic'].default_value=metal
    if emit: p.inputs['Emission Color'].default_value=(*col,1); p.inputs['Emission Strength'].default_value=emit
    if noise or grain:
        tc=nt.nodes.new('ShaderNodeTexCoord'); mapping=nt.nodes.new('ShaderNodeVectorMath'); mapping.operation='MULTIPLY'; mapping.inputs[1].default_value=grain or (1,1,1)
        nt.links.new(tc.outputs['Object'],mapping.inputs[0])
        n=nt.nodes.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value=noise or 7; n.inputs['Detail'].default_value=4; nt.links.new(mapping.outputs[0],n.inputs['Vector'])
        ramp=nt.nodes.new('ShaderNodeValToRGB'); ramp.color_ramp.elements[0].position=.19; ramp.color_ramp.elements[0].color=tuple(c*.48 for c in col)+(1,); ramp.color_ramp.elements[1].position=.8; ramp.color_ramp.elements[1].color=tuple(min(1,c*1.38) for c in col)+(1,)
        nt.links.new(n.outputs['Fac'],ramp.inputs[0]); nt.links.new(ramp.outputs[0],p.inputs['Base Color'])
        bump=nt.nodes.new('ShaderNodeBump'); bump.inputs['Strength'].default_value=.24; bump.inputs['Distance'].default_value=.012
        nt.links.new(n.outputs['Fac'],bump.inputs['Height']); nt.links.new(bump.outputs[0],p.inputs['Normal'])
        micro=nt.nodes.new('ShaderNodeTexNoise'); micro.inputs['Scale'].default_value=145; micro.inputs['Detail'].default_value=2; nt.links.new(tc.outputs['Object'],micro.inputs['Vector'])
        mr=nt.nodes.new('ShaderNodeMapRange'); mr.inputs['To Min'].default_value=max(.04,rough-.16); mr.inputs['To Max'].default_value=min(.96,rough+.14); nt.links.new(micro.outputs['Fac'],mr.inputs[0]); nt.links.new(mr.outputs[0],p.inputs['Roughness'])
    return m

def image_node(m,path,slot,noncolor=False):
    nt=m.node_tree; p=nt.nodes.get('Principled BSDF')
    n=nt.nodes.new('ShaderNodeTexImage'); n.image=bpy.data.images.load(real(path),check_existing=True)
    if noncolor: n.image.colorspace_settings.name='Non-Color'
    if slot=='Normal':
        bump=nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(n.outputs['Color'],bump.inputs['Color']); nt.links.new(bump.outputs[0],p.inputs['Normal'])
    elif slot=='ARM':
        sep=nt.nodes.new('ShaderNodeSeparateColor'); nt.links.new(n.outputs['Color'],sep.inputs[0]); nt.links.new(sep.outputs[1],p.inputs['Roughness']); nt.links.new(sep.outputs[2],p.inputs['Metallic'])
    else: nt.links.new(n.outputs['Color'],p.inputs[slot])
    return n

def scanned(name,base,normal=None,rough=None,arm=None,tile=None,roughness=.5):
    m=mat(name,(.4,.4,.4),roughness); nodes=[]
    nodes.append(image_node(m,base,'Base Color'))
    if normal: nodes.append(image_node(m,normal,'Normal',True))
    if rough: nodes.append(image_node(m,rough,'Roughness',True))
    if arm: nodes.append(image_node(m,arm,'ARM',True))
    if tile:
        nt=m.node_tree; tc=nt.nodes.new('ShaderNodeTexCoord'); mapping=nt.nodes.new('ShaderNodeVectorMath'); mapping.operation='MULTIPLY'; mapping.inputs[1].default_value=tile
        nt.links.new(tc.outputs['Object'],mapping.inputs[0])
        # Project planar UVs when provided; object coordinates via box projection otherwise.
        for node in nodes:
            node.projection='BOX'; node.projection_blend=.12; nt.links.new(mapping.outputs[0],node.inputs['Vector'])
    return m

def empty(n,loc=(0,0,0),parent=None):
    o=bpy.data.objects.new(n,None); S.collection.objects.link(o); o.parent=parent; o.location=loc; return o

def box(n,loc,dim,m,parent=None,bevel=.018,rot=None):
    x,y,z=[i/2 for i in dim]
    vs=[(i*x,j*y,k*z) for i,j,k in [(-1,-1,-1),(-1,1,-1),(1,1,-1),(1,-1,-1),(-1,-1,1),(-1,1,1),(1,1,1),(1,-1,1)]]
    fs=[(0,1,2,3),(4,7,6,5),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)]
    mesh=bpy.data.meshes.new(n); mesh.from_pydata(vs,[],fs); mesh.update()
    o=bpy.data.objects.new(n,mesh); S.collection.objects.link(o); o.parent=parent; o.location=loc
    if rot: o.rotation_euler=rot
    if m: mesh.materials.append(m)
    if bevel:
        b=o.modifiers.new('Worn edge radius','BEVEL'); b.width=min(bevel,min(dim)*.45); b.segments=2; b.limit_method='ANGLE'
        o.modifiers.new('Weighted normals','WEIGHTED_NORMAL')
    return o

def cylinder(n,loc,r,depth,m,parent=None,rot=None,verts=40):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts,radius=r,depth=depth)
    o=bpy.context.object; o.name=n; o.parent=parent; o.location=loc; o.rotation_euler=rot or (0,0,0); o.data.materials.append(m)
    b=o.modifiers.new('Rounded lip','BEVEL'); b.width=min(.008,depth*.08); b.segments=2
    for p in o.data.polygons: p.use_smooth=(len(p.vertices)==4)
    o.modifiers.new('Weighted normals','WEIGHTED_NORMAL'); return o

def sphere(n,loc,scale,m,parent=None):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24,ring_count=12)
    o=bpy.context.object; o.name=n; o.parent=parent; o.location=loc; o.scale=scale; o.data.materials.append(m)
    for p in o.data.polygons: p.use_smooth=True
    return o

def tube(n,points,r,m,parent=None,closed=False):
    c=bpy.data.curves.new(n,'CURVE'); c.dimensions='3D'; c.resolution_u=12; c.bevel_depth=r; c.bevel_resolution=3
    sp=c.splines.new('POLY'); sp.points.add(len(points)-1)
    for p,v in zip(sp.points,points): p.co=(*v,1)
    sp.use_cyclic_u=closed; o=bpy.data.objects.new(n,c); S.collection.objects.link(o); o.parent=parent; c.materials.append(m); return o

def line(n,a,b,r,m,parent=None):
    return tube(n,[a,b],r,m,parent)

def ring(n,loc,r,t,m,parent=None,axis='Z'):
    pts=[]
    for i in range(96):
        u=2*pi*i/96
        pts.append((loc[0]+r*cos(u),loc[1]+(0 if axis=='Y' else r*sin(u)),loc[2]+(r*sin(u) if axis=='Y' else 0)))
    return tube(n,pts,t,m,parent,True)

def text(n,body,loc,size,m,parent=None,rot=(pi/2,0,0),extr=.002):
    c=bpy.data.curves.new(n,'FONT'); c.body=body; c.font=bpy.data.fonts.load(real(AS/'Resources/PremiumMenu/MenuSans.ttf'),check_existing=True)
    c.size=size; c.align_x='CENTER'; c.align_y='CENTER'; c.extrude=extr; c.bevel_depth=.0006
    o=bpy.data.objects.new(n,c); S.collection.objects.link(o); o.parent=parent; o.location=loc; o.rotation_euler=rot; c.materials.append(m); return o

def light(n,typ,loc,power,color,target=None,size=1,parent=None):
    l=bpy.data.lights.new(n,typ); l.energy=power; l.color=color
    if typ=='AREA': l.shape='DISK'; l.size=size
    if typ=='POINT': l.shadow_soft_size=size
    o=bpy.data.objects.new(n,l); S.collection.objects.link(o); o.parent=parent; o.location=loc
    if target: o.rotation_euler=(Vector(target)-Vector(loc)).to_track_quat('-Z','Y').to_euler()
    return o

def camera(n,loc,target,lens,parent=None):
    d=bpy.data.cameras.new(n); d.lens=lens; d.clip_start=.035; d.clip_end=1200
    o=bpy.data.objects.new(n,d); S.collection.objects.link(o); o.parent=parent; o.location=loc; o.rotation_euler=(Vector(target)-Vector(loc)).to_track_quat('-Z','Y').to_euler(); S.camera=o; return o

def key(o,frame,loc=None,rot=None):
    if loc is not None: o.location=loc; o.keyframe_insert('location',frame=frame)
    if rot is not None: o.rotation_euler=rot; o.keyframe_insert('rotation_euler',frame=frame)

def import_fbx(path):
    before=set(bpy.data.objects)
    if Path(path).suffix.lower()=='.gltf':bpy.ops.import_scene.gltf(filepath=real(path))
    else:bpy.ops.import_scene.fbx(filepath=real(path),use_image_search=False)
    return list(set(bpy.data.objects)-before)

def bounds(objs):
    bpy.context.view_layer.update()
    pts=[o.matrix_world@Vector(v) for o in objs if o.type=='MESH' for v in o.bound_box]
    return Vector([min(p[i] for p in pts) for i in range(3)]),Vector([max(p[i] for p in pts) for i in range(3)])

def fit(path,n,loc,dim=None,yaw=0,material=None):
    objs=import_fbx(path); root=empty(n); lo,hi=bounds(objs); center=(lo+hi)/2; center.z=lo.z
    for o in objs:
        if not o.parent or o.parent not in objs:
            w=o.matrix_world.copy(); o.parent=root; o.matrix_world=w; o.location-=center
    if dim: root.scale=[dim[i]/max(.0001,(hi-lo)[i]) if dim[i] else 1 for i in range(3)]
    root.location=loc; root.rotation_euler.z=yaw
    if material:
        for o in objs:
            if o.type=='MESH':
                for i in range(len(o.data.materials)): o.data.materials[i]=material
    return root,objs

def asset(folder,id,n,loc,dim=None,yaw=0):
    path=folder/id; f=next(path.glob('*.fbx'))
    root,objs=fit(f,n,loc,dim,yaw)
    processed={}
    for o in objs:
        if o.type!='MESH': continue
        for i,source in enumerate(o.data.materials):
            key=source.name.split('.')[0]
            if key not in processed:
                if 'glass' in key:
                    m=mat('Clock protective glass',(.97,.98,1),.14)
                    nt=m.node_tree; p=nt.nodes.get('Principled BSDF'); p.inputs['Transmission Weight'].default_value=1
                    tr=nt.nodes.new('ShaderNodeBsdfTransparent'); mix=nt.nodes.new('ShaderNodeMixShader');mix.inputs[0].default_value=.86
                    nt.links.new(p.outputs[0],mix.inputs[1]);nt.links.new(tr.outputs[0],mix.inputs[2]);nt.links.new(mix.outputs[0],nt.nodes.get('Material Output').inputs['Surface'])
                else:
                    def choose(kind):
                        files=sorted(x for x in path.glob('*_'+kind+'*') if x.suffix.lower() in ('.jpg','.png','.exr'))
                        return next((x for x in files if x.name.startswith(key+'_')),files[0] if len(files)==1 else None)
                    diff=choose('diff');normal=choose('nor_gl');arm=choose('arm')
                    m=scanned(n+' '+key,diff,normal,arm=arm,roughness=.57) if diff else source
                processed[key]=m
            if processed[key]:o.data.materials[i]=processed[key]
    return root

def texture_set(name,folder,rough=.5,tile=(1,1,1),tone=None):
    path=AS/'Environment/External/Textures'/folder
    def get(suffix):return next(p for p in path.glob('*_'+suffix+'.jpg') if p.is_file())
    m=scanned(name,get('Color'),get('NormalGL'),get('Roughness'),tile=tile,roughness=rough)
    if tone:
        nt=m.node_tree;p=nt.nodes.get('Principled BSDF');link=p.inputs['Base Color'].links[0];src=link.from_socket;nt.links.remove(link)
        tint=nt.nodes.new('ShaderNodeMixRGB');tint.blend_type='MULTIPLY';tint.inputs[0].default_value=1;tint.inputs[2].default_value=(*tone,1)
        nt.links.new(src,tint.inputs[1]);nt.links.new(tint.outputs[0],p.inputs['Base Color'])
    return m

def poly_scan(name,asset_id,tile=(1,1,1),tone=None):
    folder=CACHE/asset_id
    def f(channel): return folder/(asset_id+'_'+channel+'_1k.jpg')
    m=scanned(name,f('diff') if f('diff').exists() else f('albedo'),f('nor_gl'),arm=f('arm'),tile=tile)
    if f('disp').exists():
        node=m.node_tree.nodes.new('ShaderNodeTexImage');node.name='TLB Height';node.image=bpy.data.images.load(real(f('disp')),check_existing=True);node.image.colorspace_settings.name='Non-Color'
    if tone:
        nt=m.node_tree; p=nt.nodes.get('Principled BSDF')
        src=p.inputs['Base Color'].links[0].from_socket
        tint=nt.nodes.new('ShaderNodeMixRGB');tint.blend_type='MULTIPLY';tint.inputs[0].default_value=1;tint.inputs[2].default_value=(*tone,1)
        nt.links.new(src,tint.inputs[1]);nt.links.new(tint.outputs[0],p.inputs['Base Color'])
    return m

def downloaded_model(asset_id,name,loc,dim,yaw=0):
    p=CACHE/asset_id/(asset_id+'_1k.gltf')
    if p.exists():
        return fit(p,name,loc,dim,yaw)
    if asset_id not in ('mid_century_lounge_chair','tree_small_02'):raise RuntimeError('Required production asset missing: '+asset_id)
    # Reproducible fallback keeps the offline scene renderable when optional cache assets
    # are unavailable. Materials and silhouette remain authored, and no flat billboard is used.
    if asset_id=='mid_century_lounge_chair':
        fallback=AS/'Environment/External/Models/painted_wooden_chair_01/painted_wooden_chair_01.fbx'
        return fit(fallback,name,loc,dim,yaw)
    root=empty(name,loc);root.rotation_euler.z=yaw;objs=[]
    bark=mat(name+' bark',(.10,.065,.035),.92,0,noise=3,grain=(3,3,2))
    leaves=mat(name+' leaves',(.075,.16,.085),.88,0,noise=2,grain=(4,4,4))
    trunk=box(name+' fallback trunk',(0,0,dim[2]*.35),(dim[0]*.10,dim[1]*.10,dim[2]*.70),bark,root,bevel=.02);objs.append(trunk)
    for idx,(x,z,sc) in enumerate([(-.22,.63,.33),(.18,.70,.38),(0,.86,.34),(-.10,1.03,.26)]):
        leaf=sphere(name+' fallback canopy '+str(idx),(x*dim[0],0,z*dim[2]),(sc*dim[0],sc*dim[1]*.55,sc*dim[2]),leaves,root);objs.append(leaf)
    return root,objs

# Project's actual gameplay FBX (scene prefab GUID 43465f72df4933449a78e9c85a3b656c).
def actor(loc,yaw,parent=None):
    objs=import_fbx(AS/'Characters/Protagonist/exported-model.fbx')
    rig=next(o for o in objs if o.type=='ARMATURE'); root=empty('Protagonist_placement',loc,parent); root.rotation_euler.z=yaw
    for o in objs:
        o.animation_data_clear()
        if not o.parent or o.parent not in objs:
            w=o.matrix_world.copy(); o.parent=root; o.matrix_parent_inverse=Matrix.Identity(4); o.matrix_basis=w
    maps={
       'outfit_top':('jacket_Ergates','Color','Normal','Roughness'),
       'outfit_bottom':('pants_Ergates','Color','Normal','Roughness'),
       'outfit_shoes':('SEVAN','Color','Normal','Roughness'),
       'AvatarBody':('AvatarBodyMale','Color','Normal1','Roughness'),
       'AvatarHead':('AvatarHeadMale','Color','Normal1','Roughness'),
       'AvatarLeftEyeball':('AvatarEyes','Color','Normal','Roughness'),
       'AvatarRightEyeball':('AvatarEyes','Color','Normal','Roughness'),
       'AvatarTeethUpper':('AvatarTeeth','Color','Normal1','Roughness'),
       'AvatarTeethLower':('AvatarTeeth','Color','Normal1','Roughness')}
    def tex(prefix,kind): return next((p for p in MAT.glob(prefix+'_'+kind+'_*') if p.suffix.lower()=='.jpg'),None)
    for o in objs:
        if o.type!='MESH': continue
        if o.name in maps:
            prefix,c,n,r=maps[o.name]; base=tex(prefix,c)
            # Original gameplay filenames use jacket/pants color variations.
            if base:
                m=scanned(o.name+' original skin/cloth',base,tex(prefix,n),tex(prefix,r),roughness=.5)
                o.data.materials.clear(); o.data.materials.append(m)
        elif o.name=='AvatarEyelashes':
            # The original lashes use an alpha map; use original imported material if present.
            pass
    bpy.context.view_layer.update()
    return root,rig,objs

def world_head(rig,name):
    bpy.context.view_layer.update(); return rig.matrix_world@rig.pose.bones[name].head

def aim(rig,name,target,child=None):
    """World-space FK orientation preserving bone length, parent chain and rest roll."""
    bpy.context.view_layer.update(); b=rig.pose.bones[name]; mat0=b.matrix.copy()
    inv=rig.matrix_world.inverted(); target=inv@Vector(target); old=(rig.pose.bones[child].head-b.head) if child else b.tail-b.head; new=target-b.head
    if old.length<1e-5 or new.length<1e-5: return
    delta=old.normalized().rotation_difference(new.normalized()); b.matrix=Matrix.Translation(b.head)@delta.to_matrix().to_4x4()@Matrix.Translation(-b.head)@mat0
    bpy.context.view_layer.update()

def limb(rig,side,kind,wrist,pole):
    if kind=='arm': upper,lower,end=side+'Arm',side+'ForeArm',side+'Hand'
    else: upper,lower,end=side+'UpLeg',side+'Leg',side+'Foot'
    a=world_head(rig,upper); b=world_head(rig,lower); c=world_head(rig,end)
    l1=(b-a).length; l2=(c-b).length; delta=Vector(wrist)-a; d=min(l1+l2-.002,max(abs(l1-l2)+.002,delta.length)); u=delta.normalized()
    p=Vector(pole)-a; p=(p-u*p.dot(u)).normalized()
    if p.length<.01: p=Vector((0,0,-1))
    along=(l1*l1+d*d-l2*l2)/(2*d); bend=math.sqrt(max(0,l1*l1-along*along)); elbow=a+u*along+p*bend
    aim(rig,upper,elbow,lower); aim(rig,lower,wrist,end)

def pose_keys(rig,frame):
    for b in rig.pose.bones:
        b.rotation_mode='QUATERNION'; b.keyframe_insert('rotation_quaternion',frame=frame); b.keyframe_insert('location',frame=frame)

def reset_pose(rig):
    for b in rig.pose.bones: b.matrix_basis=Matrix.Identity(4)
    bpy.context.view_layer.update()

def orient_hand(rig,side,forward,palm):
    """Full wrist basis: Y along fingers, Z towards palm, X perpendicular.
    Avoid shortest-arc roll flips and incorrect mirrored flexion axes."""
    b=rig.pose.bones[side+'Hand']; inv=rig.matrix_world.inverted().to_3x3()
    y=(inv@Vector(forward)).normalized(); z=inv@Vector(palm);z=(z-y*z.dot(y)).normalized()
    if z.length<.01:raise ValueError('Degenerate hand basis')
    x=y.cross(z).normalized();z=x.cross(y).normalized()
    m=Matrix((x,y,z)).transposed().to_4x4();m.translation=b.head
    b.matrix=m;bpy.context.view_layer.update()

def fingers(rig,side,curl,thumb=.6):
    # Both imported palms have positive local Z pointing toward the palm.
    # Flexing about +X is correct on BOTH sides; the previous left-hand
    # sign produced an extended/splayed hand despite the requested curl.
    for digit,offset in [('Index',.90),('Middle',1.02),('Ring',1.08),('Pinky',1.12)]:
        for j,factor in ((1,.82),(2,1.18),(3,.84)):
            b=rig.pose.bones.get(side+'Hand'+digit+str(j))
            if b:
                b.rotation_mode='QUATERNION';b.rotation_quaternion=Quaternion((1,0,0),curl*factor*offset)
    for j,factor in ((1,.44),(2,.76),(3,.62)):
        b=rig.pose.bones.get(side+'HandThumb'+str(j))
        if b:
            b.rotation_mode='QUATERNION';b.rotation_quaternion=Quaternion((1,0,0),thumb*factor)
    bpy.context.view_layer.update()

def fit_steering_digits(rig,side,wheel):
    """Solve the three phalanges around the actual leather torus cross-section.
    Each segment must clear the tube; fingertips alone are not a valid grip."""
    inv=wheel.matrix_world.inverted(); arm=rig.matrix_world
    def point(b): return inv@arm@b.head
    def target(p):return wheel.matrix_world@p
    result={}
    for digit in ('Index','Middle','Ring','Pinky'):
        names=[side+'Hand'+digit+str(j) for j in (1,2,3)]
        bones=[rig.pose.bones[n] for n in names]
        q=point(bones[0]); radial=Vector((q.x,0,q.z)).normalized(); tangent=Vector((-radial.z,0,radial.x))
        center=radial*.205
        start=(q-center).dot(radial),q.y
        lengths=[(point(bones[j+1])-point(bones[j])).length for j in range(2)]+[(inv@arm@bones[-1].tail-point(bones[-1])).length]
        # Beam search through three flexion angles, score the complete chain.
        # Positive U is outside the wheel, positive V faces the driver.
        # Travel from the outside toward the far side, then curl inwards.
        def clearance(a,b):
            return min(math.hypot(a[0]+(b[0]-a[0])*i/8,a[1]+(b[1]-a[1])*i/8) for i in range(9))
        beam=[(0,start,[],None)]
        for j,length in enumerate(lengths):
            nxt=[]
            for cost,p,path,prev in beam:
                angles=([-1.05-.10*k for k in range(16)] if prev is None else [prev-.12-.10*k for k in range(15)])
                for angle in angles:
                    v=(p[0]+length*math.cos(angle),p[1]+length*math.sin(angle))
                    d=clearance(p,v); end=math.hypot(*v)
                    desired=(.032,.030,.029)[j]
                    # Skin thickness differs along the digit. Clearance is more
                    # important than endpoint contact. Penalize floating tips.
                    score=cost+120000*max(0,(.030,.029,.027)[j]-d)**2+1100*(end-desired)**2
                    if j==0:score+=.045*(angle+1.55)**2
                    else:score+=.025*(prev-angle-.90)**2
                    if j==2:score+=.075*max(0,v[0]+.01)**2*100
                    nxt.append((score,v,path+[v],angle))
            beam=sorted(nxt,key=lambda a:a[0])[:100]
        solution=beam[0][2]
        for j,b in enumerate(bones):
            u,v=solution[j]
            aim(rig,b.name,target(center+radial*u+Vector((0,v,0))),names[j+1] if j<2 else None)
            result[b.name]=b.rotation_quaternion.copy()
    # The thumb opposes the digits on the near/inner face. Its natural base
    # points across the palm, so preserve the thumb's existing rest roll.
    names=[side+'HandThumb'+str(j) for j in (1,2,3)]
    bones=[rig.pose.bones[n] for n in names]
    q=point(bones[0]);radial=Vector((q.x,0,q.z)).normalized()
    # Set the thumb tip slightly inside the hoop, and not underneath it.
    target_tip=arm.inverted()@wheel.matrix_world@(radial*.188+Vector((0,.030,0)))
    initial=[b.rotation_quaternion.copy() for b in bones]
    for step in range(14):
        for j in (2,1,0):
            b=bones[j];end=bones[-1].tail-b.head;desired=target_tip-b.head
            if min(end.length,desired.length)<1e-5:continue
            dq=end.normalized().rotation_difference(desired.normalized())
            if dq.angle>.20:dq=Quaternion(dq.axis,.20)
            b.matrix=Matrix.Translation(b.head)@dq.to_matrix().to_4x4()@Matrix.Translation(-b.head)@b.matrix
            diff=initial[j].rotation_difference(b.rotation_quaternion)
            if diff.angle>(1.15,.90,.75)[j]:b.rotation_quaternion=initial[j]@Quaternion(diff.axis,(1.15,.90,.75)[j])
            bpy.context.view_layer.update()
    for b in bones:result[b.name]=b.rotation_quaternion.copy()
    return result

def steering_hand_pose(rig,side,sgn,wheel,car,t,cache):
    """Knuckles outside the hoop, thumb forwards, no flat palm or hanging hook."""
    radial=Vector((sgn*.81,0,.586)).normalized();contact=radial*.205
    tangent=Vector((-radial.z,0,radial.x))*sgn
    wrist=wheel.matrix_world@(contact+radial*.057-tangent*.038+Vector((0,.085,0)))
    direction=(-radial*.25+tangent*.42+Vector((0,-.87,0))).normalized()
    palm=(-radial*.97+Vector((0,.25,0))).normalized()
    pole=car.matrix_world@Vector((.38+sgn*.27,-.04,.68))
    limb(rig,side,'arm',wrist,pole)
    orient_hand(rig,side,wheel.matrix_world.to_3x3()@direction,wheel.matrix_world.to_3x3()@palm)
    fingers(rig,side,0,.45)
    if side not in cache:cache[side]=fit_steering_digits(rig,side,wheel)
    apply_steering_digits(rig,side,sgn,t,cache[side])

def apply_steering_digits(rig,side,sgn,t,solved,update=True):
    # The driver starts with slightly loose fingers, closes them over the rim
    # during the first second, then occasionally relaxes ONE hand while the
    # other holds the wheel. Thumb remains opposed and wrist stays planted.
    def ease(v):
        v=max(0,min(1,v));return v*v*(3-2*v)
    initial=(1-ease((t-(.10 if side=='Left' else .24))/.94))*.96
    def pulse(center):return max(0,1-abs(t-center)/.75)**2
    relax=max(initial,.28*pulse(8.4 if side=='Left' else 17.6))
    for name,closed in solved.items():
        b=rig.pose.bones[name];joint=int(name[-1])
        if 'Thumb' in name:
            b.rotation_quaternion=closed@Quaternion((1,0,0),-.035*relax)
        else:
            # Uncurl the proximal/intermediate portions first, leave fingertips
            # curved. Mild spread on the pinky/index gives a visible opening.
            amount=(.10,.20,.27)[joint-1]*relax
            spread=(.04 if 'Pinky' in name else -.035 if 'Index' in name else .012)
            b.rotation_quaternion=closed@Quaternion((1,0,0),-amount)
            if joint==1:b.rotation_quaternion=b.rotation_quaternion@Quaternion((0,0,1),sgn*spread*relax)
    if update:bpy.context.view_layer.update()

def marker(name,sec): S.timeline_markers.new(name,frame=round(sec*30)+1)

wood=texture_set('Scanned worn walnut','Wood035',.42,(.65,1.8,1.3),(.72,.53,.40))
woodDark=texture_set('Scanned dark wood varnish','Wood035',.36,(.65,1.8,1.3),(.29,.21,.17))
steel=mat('Oxidized dark steel',(.11,.13,.13),.48,.68,10)
brass=mat('Oxidized brass',(.36,.20,.065),.31,.83,14)
black=mat('Bakelite',(.022,.021,.018),.28,0,38)
leather=poly_scan('Scanned worn leather','brown_leather',(3,3,3),(.45,.36,.30))
paper=mat('Yellowed paper',(.62,.51,.34),.8,0,30)
ink=mat('Ivory lettering',(.76,.69,.52),.55)
cloth=mat('Coarse wool',(.052,.045,.038),.88,0,55)
plaster=scanned('Aged cracked plaster',OPEN/'Cracked_Wall_2k_Color.jpg',OPEN/'Cracked_Wall_2k_nor_gl.jpg',tile=(.65,.65,.65),roughness=.81)
lower=texture_set('Weathered blue-green painted plaster','Plaster007',.84,(.75,.75,.75),(.16,.26,.26))
floor_mats=[texture_set('Scanned oak parquet '+str(i),'Wood035',.38,(1.15,3.6,1.6),(.41+i*.035,.35+i*.025,.31+i*.018)) for i in range(5)]
room_plaster=poly_scan('Scanned damaged aged plaster','damaged_plaster',(.29,.29,.29),(.72,.68,.61))
glass=mat('Wet glass transmission',(.9,.95,1),.08)
gp=glass.node_tree.nodes.get('Principled BSDF'); gp.inputs['Transmission Weight'].default_value=1; gp.inputs['IOR'].default_value=1.45

catalog_meshes={}
placed_skus=set()
def place_scan(k,loc,limits,yaw=0,parent=None):
    placed_skus.add(k)
    if k not in catalog_meshes:
        with bpy.data.libraries.load(str(CACHE/k/'review.blend'),link=False) as (src,dst):
            dst.meshes=list(src.meshes)
        mesh,=dst.meshes
        catalog_meshes[k]=mesh
    obj=bpy.data.objects.new('PH_'+k,catalog_meshes[k])
    S.collection.objects.link(obj)
    obj['tlb_sku']=k
    obj.parent=parent
    obj.location=loc
    obj.rotation_euler.z=yaw
    scale=min([1.0]+[limit/max(.001,extent) for limit,extent in zip(limits,obj.dimensions)])
    obj.scale=(scale,)*3
    return obj

def desk_room():
    if A.unity:
        place_scan('round_spectacles',(-1.83,-.08,1.0555),(.20,.17,.07),-.24)
        place_scan('vintage_stapler',(-1.42,.12,.8425),(.21,.09,.11),.16)
        place_scan('clipboard',(-1.87,.43,.8425),(.25,.36,.05),-.08)
        place_scan('office_notepads',(-.52,.36,.8425),(.34,.25,.05),-.12)
        place_scan('book_encyclopedia_set_01',(2.405,1.06,1.28*2.78/2.063),(.70,.24,.30),-pi/2)

    # Reference coordinates: foreground desk at left, rear wall window at right, door to left, archive right.
    box('Floor structural slab',(0,0,-.112),(5.9,5.9,.20),woodDark,bevel=0)
    floor=poly_scan('Scanned herringbone parquet','herringbone_parquet',(.55,.55,.55),(.53,.45,.39))
    box('Continuous scanned herringbone oak',(0,0,-.018),(5.89,5.89,.036),floor,bevel=0)
    box('Ceiling',(0,0,3.15),(6,6,.18),mat('Darker aged ceiling plaster',(.12,.12,.11),.86,0,6),bevel=0)
    for x in (-2.95,2.95):
        box('Side plaster wall',(x,0,1.55),(.18,6,3.1),room_plaster,bevel=0)
        box('Lower painted wall',(x+(.097 if x<0 else -.097),0,.56),(.012,6,1.10),lower,bevel=0)
    box('Front enclosed wall',(0,-2.95,1.55),(6,.18,3.1),room_plaster,bevel=0)
    # Back wall physical aperture: window right two-thirds, exposed plaster and door left.
    box('Back wall left',(-1.93,2.95,1.55),(2.12,.18,3.1),room_plaster,bevel=0)
    box('Back wall window sill wall',(.97,2.95,.42),(3.84,.18,.84),room_plaster,bevel=0)
    box('Back wall header',(.97,2.95,2.97),(3.84,.18,.26),room_plaster,bevel=0)
    box('Window left masonry jamb',(-.62,2.95,1.84),(.50,.18,2.02),plaster,bevel=0)
    box('Window right masonry jamb',(2.82,2.95,1.84),(.18,.18,2.02),plaster,bevel=0)
    for x,w in [(-1.93,2.12),(.97,3.84)]: box('Back lower paint',(x,2.847,.50),(w,.014,1.0),lower,bevel=0)
    for x in (-2.83,2.83): box('Skirting board',(x,0,.075),(.05,5.75,.15),woodDark,bevel=.008)
    # Paneled timber door, hardware, coat and hooks.
    box('Door frame',(-2.28,2.79,1.16),(1.02,.20,2.32),woodDark)
    box('Door leaf',(-2.28,2.66,1.10),(.86,.10,2.18),wood)
    for z,h in [(1.65,.75),(.55,.65)]:
        box('Recessed door panel',(-2.28,2.598,z),(.68,.03,h),woodDark)
        for dx in (-.35,.35): box('Panel moulding',(-2.28+dx,2.56,z),(.035,.047,h+.05),wood)
        for dz in (-h/2,h/2): box('Panel moulding',(-2.28,2.56,z+dz),(.72,.047,.035),wood)
    cylinder('Door escutcheon',(-1.96,2.53,1.02),.045,.018,brass,rot=(pi/2,0,0))
    tube('Door lever',[(-1.96,2.51,1.05),(-1.96,2.46,1.05),(-2.10,2.46,1.05)],.018,steel)
    box('Coat hook rail',(-1.35,2.77,1.83),(.65,.09,.13),woodDark)
    for x in [-1.62,-1.40,-1.18]:
        tube('Forged hook',[(x,2.70,1.78),(x,2.61,1.77),(x,2.55,1.85),(x,2.53,1.93)],.014,steel)
    # Folded cloth mesh drapes from the middle hook; it is not a flat silhouette.
    v=[]; f=[]; nx=25; nz=35
    for j in range(nz):
        t=j/(nz-1); w=.065+.25*sin(min(1,t*2)*pi/2)
        for i in range(nx):
            u=i/(nx-1)*2-1
            v.append((-1.40+u*w,2.54-.10*sin(t*pi)-.048*cos(u*11+t*2),1.83-t*1.22+.035*sin(u*5)*t))
            if i and j: k=len(v)-1; f.append((k,k-1,k-1-nx,k-nx))
    me=bpy.data.meshes.new('Cloth drape'); me.from_pydata(v,[],f); coat=bpy.data.objects.new('Hanging wool coat',me); S.collection.objects.link(coat); me.materials.append(cloth)
    coat.modifiers.new('Cloth thickness','SOLIDIFY').thickness=.012
    for p in me.polygons:p.use_smooth=True
    # Clock intentionally uses existing actual mesh.
    clock=(-1.57,2.745,2.56)
    cylinder('Clock dark timber case',clock,.205,.065,woodDark,rot=(pi/2,0,0),verts=64)
    cylinder('Clock aged ivory dial',(-1.57,2.682,2.56),.181,.012,paper,rot=(pi/2,0,0),verts=64)
    ring('Clock rounded brass bezel',(-1.57,2.666,2.56),.19,.009,steel,axis='Y')
    for i in range(12):
        a=i*2*pi/12
        text('Clock printed hour',str(i or 12),(-1.57+.144*sin(a),2.668,2.56+.144*cos(a)),.033,black,extr=.0001)
        line('Clock minute tick',(-1.57+.161*sin(a),2.667,2.56+.161*cos(a)),(-1.57+.172*sin(a),2.667,2.56+.172*cos(a)),.0018,black)
    line('Clock hour hand',(-1.57,2.657,2.56),(-1.60,2.657,2.66),.0045,black)
    line('Clock minute hand',(-1.57,2.653,2.56),(-1.58,2.653,2.71),.003,black)
    sphere('Clock spindle',(-1.57,2.649,2.56),(.009,.006,.009),brass)
    # Four drawer filing cabinet plus independent handles and label plates.
    cabinet=(-.72,2.37); box('Filing enclosure',(cabinet[0],cabinet[1],.89),(.57,.61,1.78),steel)
    for i in range(4):
        z=.24+i*.43; box('Individual filing drawer',(cabinet[0],2.04,z),(.53,.055,.405),steel)
        box('Brass label frame',(cabinet[0],2.001,z+.10),(.115,.02,.058),brass); box('Paper label',(cabinet[0],1.989,z+.10),(.092,.014,.038),paper)
        tube('Drawer pull',[(cabinet[0]-.09,2.006,z),(cabinet[0]-.08,1.96,z),(cabinet[0]+.08,1.96,z),(cabinet[0]+.09,2.006,z)],.014,steel)
    downloaded_model('potted_plant_02','Scanned archive potted plant',(-.73,2.37,1.78),(.62,.56,.69))
    # Wooden window frame, twelve distinct panes. Actual wet glass and modeled droplets.
    fr=woodDark; x0=-.37; x1=2.73; z0=.92; z1=2.81
    box('Deep stone sill',((x0+x1)/2,2.77,z0-.02),(x1-x0+.16,.36,.11),plaster)
    for x in [x0,x0+(x1-x0)/3,x0+2*(x1-x0)/3,x1]:
        box('Window mullion',(x,2.80,(z0+z1)/2),(.075,.17,z1-z0+.12),fr)
    for z in [z0,z0+.65,z0+1.3,z1]:
        box('Window transom',((x0+x1)/2,2.80,z),(x1-x0+.1,.17,.071),fr)
    frost=mat('Condensation / translucent rain glass',(.14,.20,.25),.52)
    nt=frost.node_tree; fp=nt.nodes.get('Principled BSDF')
    fp.inputs['Transmission Weight'].default_value=0
    fp.inputs['Specular IOR Level'].default_value=0
    fp.inputs['IOR'].default_value=1.45
    tr=nt.nodes.new('ShaderNodeBsdfTransparent'); mix=nt.nodes.new('ShaderNodeMixShader');mix.inputs[0].default_value=.58
    diff=nt.nodes.new('ShaderNodeBsdfDiffuse');diff.inputs['Color'].default_value=(.14,.20,.25,1);diff.inputs['Roughness'].default_value=.8
    nt.links.new(diff.outputs[0],mix.inputs[1]);nt.links.new(tr.outputs[0],mix.inputs[2]);nt.links.new(mix.outputs[0],nt.nodes.get('Material Output').inputs['Surface'])
    for i in range(3):
        for j in range(3):
            xa=x0+i*(x1-x0)/3;xb=x0+(i+1)*(x1-x0)/3;za=[z0,z0+.65,z0+1.3,z1][j];zb=[z0,z0+.65,z0+1.3,z1][j+1]
            box('Translucent condensation-coated pane',((xa+xb)/2,2.855,(za+zb)/2),(xb-xa-.07,.012,zb-za-.067),frost,bevel=0)
    outdoors=mat('Distant overcast exterior',(.16,.27,.42),.94,0,emit=.48)
    box('Distant night sky backing',(1.18,12,3.2),(17,.14,8),outdoors,bevel=0)
    box('Wet exterior courtyard',(1.0,6.5,.02),(12,8,.12),poly_scan('Wet exterior courtyard loam','brown_mud_leaves_01'),bevel=0)
    distant_wall=mat('Distant wet masonry',(.12,.145,.16),.88,0,noise=2.4,grain=(5,5,4))
    distant_roof=mat('Distant roof slate',(.055,.07,.078),.76,0,noise=3.1,grain=(4,4,7))
    distant_window=mat('Distant warm window',(.44,.24,.10),.46,0,emit=.65)
    # Enclosed exterior world visible only as softened silhouettes through the rain glass.
    for bi,(bx,bz,bw,bh) in enumerate([(-.15,.55,.75,.95),(.72,.30,.62,.62),(1.48,.72,.88,1.26),(2.34,.42,.66,.82)]):
        box('Distant building mass '+str(bi),(bx*2,6.60,bz+bh*.8),(bw*1.8,1.4,bh*1.6),distant_wall,bevel=.012)
        box('Distant roof '+str(bi),(bx*2,6.58,bz+bh*1.6+.035),(bw*1.8+.12,1.5,.08),distant_roof,bevel=.01)
        for wi in range(max(1,int(bw*2))):
            wx=bx-bw*.32+wi*.29
            for wz in [bz+.22,bz+.53,bz+.84]:
                if wz<bz+bh-.08: box('Distant warm window',(wx*2,5.89,wz*1.55),(.17,.018,.25),distant_window,bevel=.006)
    if A.unity:
        # Distinct silhouettes beyond the window, with clearance behind the glass.
        for x,y,yaw in [(-.54,4.46,.27),(2.52,4.70,2.32)]:
            place_scan('searsia_lucida',(x,y,0),(2.10,2.12,2.55),yaw)
    for ti,tx in enumerate([] if A.unity else [-.55,.15,1.12,2.62]):
        trunk=mat('Wet distant tree bark',(.055,.045,.035),.95,0)
        box('Distant tree trunk '+str(ti),(tx,3.47,.88),(.055,.05,1.42),trunk,bevel=.01)
        leaf=mat('Distant rain foliage '+str(ti),(.055,.105,.09),.92,0,noise=2.2,grain=(4,4,4))
        sphere('Distant tree canopy '+str(ti),(tx,3.48,1.72),(.30,.14,.48),leaf)
        sphere('Distant tree canopy upper '+str(ti),(tx+.11,3.47,2.02),(.22,.12,.35),leaf)
    droplet=mat('Clear beaded rainwater',(.65,.72,.84),.1,0)
    dp=droplet.node_tree.nodes.get('Principled BSDF');dp.inputs['Transmission Weight'].default_value=.42;dp.inputs['IOR'].default_value=1.333;dp.inputs['Coat Weight'].default_value=0;dp.inputs['Specular IOR Level'].default_value=.04;dp.inputs['Emission Color'].default_value=(.12,.26,.51,1);dp.inputs['Emission Strength'].default_value=.20
    # Isolate broad light rectangles from the drop layer as well. Rounded droplet
    # surfaces use view-angle highlights over a translucent optical frost response.
    dnt=droplet.node_tree;lw=dnt.nodes.new('ShaderNodeLayerWeight');col=dnt.nodes.new('ShaderNodeValToRGB');col.color_ramp.elements[0].color=(.025,.060,.12,1);col.color_ramp.elements[1].color=(.42,.61,.86,1)
    dnt.links.new(lw.outputs['Facing'],col.inputs[0]);em=dnt.nodes.new('ShaderNodeEmission');em.inputs['Strength'].default_value=.51;dnt.links.new(col.outputs[0],em.inputs['Color'])
    tr=dnt.nodes.new('ShaderNodeBsdfTransparent');mx=dnt.nodes.new('ShaderNodeMixShader');mx.inputs[0].default_value=.62;dnt.links.new(tr.outputs[0],mx.inputs[1]);dnt.links.new(em.outputs[0],mx.inputs[2]);dnt.links.new(mx.outputs[0],dnt.nodes.get('Material Output').inputs['Surface'])
    # Rounded independent beads and streak cross sections across each pane, not ribbons.
    # Animate periodic falling streak strands by moving the highlights in world space.
    rng=random.Random(936)
    v=[];f=[]
    for i in range(3400):
        ci=rng.randrange(3);ri=rng.randrange(3);xa=x0+ci*(x1-x0)/3;xb=xa+(x1-x0)/3
        za=[z0,z0+.65,z0+1.3][ri];zb=[z0+.65,z0+1.3,z1][ri]
        x=rng.uniform(xa+.045,xb-.045);z=rng.uniform(za+.045,zb-.045)
        w=rng.uniform(.0008,.0034);h=min(z-za-.03,rng.uniform(.009,.105) if i%5==0 else rng.uniform(.003,.017))
        if h<=.001:continue
        # shallow hemi-ellipsoid protruding into the room
        k=len(v)
        for angle in (0,pi/3,2*pi/3,pi):
            for zc in (z-h,z):
                v.append((x+w*cos(angle),2.845-w*sin(angle)*.83,zc))
        for seg in range(3):f.append((k+seg*2,k+seg*2+1,k+(seg+1)*2+1,k+(seg+1)*2))
    me=bpy.data.meshes.new('Submillimetre rounded glass runoff');me.from_pydata(v,[],f);me.update();o=bpy.data.objects.new('Glass condensed beads',me);S.collection.objects.link(o);me.materials.append(droplet)
    for poly in me.polygons:poly.use_smooth=True
    # visible-moving streak highlights, clamped to the height of each pane
    for j in range(28):
        ci=j%3;ri=(j//3)%3;xa=x0+ci*(x1-x0)/3;xb=xa+(x1-x0)/3;lo=[z0,z0+.65,z0+1.3][ri]+.085;hi=[z0+.65,z0+1.3,z1][ri]-.07
        x=rng.uniform(xa+.06,xb-.06);q=tube('Falling raindrop on pane',[(0,0,0),(0,-.001,.025),(0,0,.065)],.0017,droplet)
        phase=rng.random();period=rng.uniform(3.9,7.5)
        for k in range(12):
            t=(k-phase)*period;a=max(0,t);b=min(36,t+period-.08)
            if a>b:continue
            key(q,round(a*30)+1,(x,2.836,hi-(hi-lo)*(a-t)/period))
            key(q,round(b*30)+1,(x,2.836,hi-(hi-lo)*(b-t)/period))
    # Volumetric exterior rain is made of independent streak meshes with irregular speed,
    # wind drift and staggered birth times. It keeps moving behind the window rather than reading as a static texture.
    rainmat=mat('Exterior rain silver streaks',(.42,.55,.72),.18,0,emit=.12)
    rain_world=[]; rr=random.Random(441)
    for i in range(96):
        x=rr.uniform(-1.1,3.2); y=rr.uniform(2.98,4.05); z=rr.uniform(.74,2.94)
        length=rr.uniform(.035,.18); drift=rr.uniform(-.035,.035); period=rr.uniform(.8,2.8); phase=rr.uniform(0,period)
        q=tube('Exterior rain streak',[(0,0,0),(drift,-.012,-length)],rr.uniform(.0008,.0018),rainmat)
        for frame in range(1,1081,3):
            t=frame/30; u=(t+phase)%period/period
            key(q,frame,(x+drift*u,y,z+1.1-2.6*u))
    windowLight=light('Cool storm bounce','AREA',(1.20,2.65,1.95),92,(.52,.70,.93),(-.15,-.4,.75),2.8)
    windowLight.visible_glossy=False
    light('Soft exterior light','AREA',(1.5,3.34,2.3),48,(.50,.58,.66),(1.1,2.6,1.5),2.8)
    for t,e in [(0,155),(8.35,155),(8.55,235 if not A.reduced_flash else 175),(8.72,165),(21,155),(21.8,225 if not A.reduced_flash else 155),(22.7,155),(29.15,155),(29.35,205 if not A.reduced_flash else 165),(29.52,155),(36,155)]:
        windowLight.data.energy=e;windowLight.data.keyframe_insert('energy',frame=round(t*30)+1)
    assetpath=AS/'Environment/Original/Props/Radiator_CastIron.fbx'
    fit(assetpath,'Cast iron radiator under window',(1.15,2.61,.06),(1.55,.26,.64),0,steel)
    tube('Radiator copper pipe',[(1.85,2.52,.25),(2.19,2.52,.25),(2.19,2.75,.25),(2.76,2.75,.25)],.018,steel)
    # Original commercial-use bookshelf using its real UVs and geometry.
    # Shelf elevations measured from source upward polygons, not guessed spacings.
    shelf=asset(MODELS,'wooden_bookshelf_worn','Worn oak archival bookshelf',(2.60,1.48,0),(1.92,.51,2.78),-pi/2)
    covers=[mat('Archive book cover '+str(i),c,.70,0,24) for i,c in enumerate([(.08,.09,.07),(.12,.045,.03),(.19,.15,.1),(.05,.09,.14),(.19,.18,.15)])]
    for i,z0s in enumerate([.39,.67,.96,1.28,1.66]):
        z=z0s*2.78/2.063
        rngb=random.Random(711+i)
        yy=.71
        for j in range(0 if A.unity and i==3 else 10-i%3):
            thick=rngb.uniform(.045,.095); tall=rngb.uniform(.20,.29); depth=rngb.uniform(.19,.27)
            bmat=covers[(i+j*2)%len(covers)]
            box('Individual archival book pages',(2.40,yy,z+tall/2),(depth-.012,thick,tall-.012),paper,bevel=.002)
            box('Individual worn book spine',(2.40-depth/2,yy,z+tall/2),(.015,thick+.005,tall),bmat,bevel=.004)
            for zz in (.035,tall-.04):
                box('Gilt spine stripe',(2.39-depth/2,yy,z+zz),(.004,thick*.83,.006),brass,bevel=0)
            if j%3==0:box('Archive catalog label',(2.389-depth/2,yy,z+tall*.58),(.004,thick*.64,.034),paper,bevel=0)
            yy+=thick+.009
        # Individual dark catalog binders with fabric spines and metal eyelets.
        for j in range(3 if i%2 else 2):
            ys=1.78+j*.115
            if ys>2.30:continue
            box('Cloth archive binder',(2.40,ys,z+.17),(.31,.09,.34),covers[(i+j)%len(covers)],bevel=.009)
            box('Binder spine label',(2.236,ys,z+.23),(.009,.058,.10),paper,bevel=.002)
            ring('Binder finger pull',(2.229,ys,z+.06),.014,.003,steel,axis='X')
    # Lower closed cupboards to match the reference rather than endless identical books.
    for y in [1.06,1.93]:
        box('Recessed lower archive cabinet door',(2.322,y,.29),(.055,.84,.49),woodDark,bevel=.012)
        tube('Cupboard forged handle',[(2.29,y,.31),(2.25,y,.31),(2.25,y,.37),(2.29,y,.37)],.012,brass)
    desk=empty('Heavy desk',(-.88,.18,0))
    downloaded_model('wooden_table_02','Photogrammetry walnut tabletop and legs',(-.88,.18,0),(2.46,1.20,.8425))
    box('Desk apron',(0,.44,.65),(2.03,.10,.20),woodDark,desk)
    for x in [-.93,.93]:
        box('Desk panel',(x,0,.37),(.13,1.05,.70),woodDark,desk)
    for x in (-.74,.74):
        box('Desk drawer pedestal',(x,0,.37),(.40,.85,.70),wood,desk)
        for j in range(3):
            z=.19+j*.22
            box('Desk drawer front',(x,-.45,z),(.38,.07,.19),woodDark,desk)
            tube('Drawer brass pull',[(x-.067,-.505,z),(x-.055,-.54,z),(x+.055,-.54,z),(x+.067,-.505,z)],.011,brass,desk)
    # Authored desk objects, measured against tabletop z=.8425.
    def book(name,x,y,z,w,d,h,m):
        box(name+' pages',(x,y,z+h/2),(w-.018,d-.014,h*.81),paper,bevel=.004)
        for zz in (z+.008,z+h):box(name+' cover',(x,y,zz),(w,d,.013),m,bevel=.004)
        box(name+' spine',(x-w/2+.008,y,z+h/2),(.019,d,h),m,bevel=.004)
    for i in range(3): book('Stacked archival ledger',-1.84,-.08,.85+i*.067,.48,.37,.065,covers[i])
    for i in range(3): book('Old documents',-1.38,.53,.85+i*.039,.34,.25,.036,covers[(i+2)%5])
    asset(MODELS,'binder_notebook','Real closed and open notebook pair',(-.94,-.16,.853),(.41,.22,.035),.04)
    cylinder('Pen holder',(-.79,.50,.94),.064,.18,brass)
    for i in range(6):
        x=-.79+random.uniform(-.035,.035); y=.50+random.uniform(-.035,.035)
        line('Pencil',(x,y,.89),(x+.02,y+.03,1.10+random.uniform(-.025,.03)),.006,paper)
    # Brass lamp: lathed base, curved arm, hollow spun-metal shade, lit interior.
    lamp=(-1.16,.48)
    for z,r,d in [(.864,.14,.034),(.89,.115,.028),(.92,.07,.044),(.96,.035,.040)]:
        cylinder('Lamp stepped brass base',(*lamp,z),r,d,brass)
    tube('Lamp curved arm',[(lamp[0],lamp[1],.97),(lamp[0],lamp[1],1.31),(lamp[0]+.03,lamp[1],1.42),(lamp[0]+.14,lamp[1],1.48),(lamp[0]+.23,lamp[1],1.46)],.019,brass)
    shadecenter=(lamp[0]+.25,lamp[1],1.40)
    verts=[]; faces=[]
    for j in range(12):
        a=(pi/2)*j/11; r=.157*sin(a); z=.13*cos(a)
        for i in range(72):
            q=2*pi*i/72; verts.append((shadecenter[0]+r*cos(q),shadecenter[1]+r*sin(q),shadecenter[2]+z))
            if j: k=j*72+i; faces.append((k,j*72+(i+1)%72,(j-1)*72+(i+1)%72,k-72))
    mesh=bpy.data.meshes.new('Spun brass shade'); mesh.from_pydata(verts,[],faces); shade=bpy.data.objects.new('Curved brass desk shade',mesh); S.collection.objects.link(shade); mesh.materials.append(brass); shade.modifiers.new('Metal shell','SOLIDIFY').thickness=.003
    for f in mesh.polygons:f.use_smooth=True
    sphere('Lamp filament bulb',(shadecenter[0],shadecenter[1],1.41),(.045,.045,.055),mat('Warm bulb',(.95,.58,.16),.2,emit=4))
    light('Desk lamp amber pool','AREA',(shadecenter[0],shadecenter[1],1.39),44,(1,.70,.40),(-1.0,.20,.83),.16)
    light('Warm desk bounce','AREA',(-1.30,-.25,1.05),34,(1,.64,.39),(-.4,.1,1.25),.58)
    light('Subtle room bounce','AREA',(-2,-1.9,2.55),16,(.60,.67,.80),(0,1,1),2.1)
    # Bakelite rotary phone, 10 individual dial holes and number plate.
    phone=(-.10,-.28,.85)
    base=empty('Rotary telephone',phone)
    box('Bakelite base',(0,0,.042),(.31,.25,.084),black,base,bevel=.038)
    top=box('Inclined dial housing',(0,-.03,.087),(.25,.18,.075),black,base,bevel=.028,rot=(.24,0,0))
    dial=empty('Rotary dial',(0,-.055,.129),base); dial.rotation_euler.x=.24
    cylinder('Ivory dial plate',(0,0,0),.073,.010,ink,dial); ring('Finger wheel',(0,0,.009),.064,.009,black,dial)
    for i in range(10):
        u=2*pi*i/10; cylinder('Dial hole',(cos(u)*.052,sin(u)*.052,.009),.013,.013,black,dial,verts=20)
    cylinder('Dial label',(0,0,.012),.027,.012,paper,dial)
    for x in (-.105,.105): box('Cradle fork',(x,.08,.113),(.044,.055,.065),black,base)
    recv=empty('Animated receiver',(-.10,-.20,.995))
    tube('Sculpted telephone grip',[(-.112,0,0),(-.067,0,.022),(0,0,.033),(.067,0,.022),(.112,0,0)],.030,black,recv)
    for x in (-.112,.112):
        sphere('Receiver earpiece',(x,0,-.012),(.047,.045,.036),black,recv)
        cylinder('Perforated earpiece insert',(x,0,-.038),.030,.007,steel,recv)
    # Licensed actual upholstered timber seat, rest geometry close to reference.
    # Fitted to the established 1.8m player's hip/feet rather than replacing player.
    chair,_chair_objs=downloaded_model('mid_century_lounge_chair','Textured leather and timber chair',(-.43,-.72,0),(.64,.68,1.09),pi)
    # The chair's back remains a scanned timber shell; add a padded inset
    # and sewn welt physically supported by that shell.
    box('Dark leather rear upholstery inset',(-.43,-1.054,.85),(.48,.038,.32),leather,bevel=.028,rot=(.12,0,0))
    tube('Leather back upholstery welt',[(-.65,-1.082,.69),(-.65,-1.112,.96),(-.21,-1.112,.96),(-.21,-1.082,.69)],.005,leather,closed=True)
    # Actual character, 1.8m rig. Keyed body, two-bone hand/leg targets and finger curls.
    root,rig,objs=actor((-.43,-.69,-.41),pi)
    def receiver_pose(t):
        # Start on cradle, lift, listen, three lines, hang up. Positions are in room metres.
        knots=[(0,(-.10,-.20,.995),0),(3,(-.10,-.20,.995),0),(5.5,(-.30,-.67,1.15),pi/2),(11,(-.30,-.67,1.15),pi/2),(15,(-.30,-.665,1.14),pi/2+.08),(22,(-.305,-.65,1.17),pi/2-.06),(27,(-.30,-.66,1.15),pi/2),(30,(-.10,-.20,.995),0),(36,(-.10,-.20,.995),0)]
        for (a,pa,ra),(b,pb,rb) in zip(knots,knots[1:]):
            if t<=b:
                u=max(0,min(1,(t-a)/(b-a))); u=u*u*(3-2*u); return Vector(pa).lerp(Vector(pb),u),ra+(rb-ra)*u
        return Vector(knots[-1][1]),0
    # Curled handset cable with deformable keyed points (no static disconnected endpoint).
    cord=tube('Coiled flexible telephone cord',[(0,0,0)]*241,.006,black)
    for t in sorted(set([0,2,3,4,5,5.5,6,8,9,11,12,15,16,19,20,22,23,25,27,28,29,30,32,34,35.96]+[i*.5 for i in range(73)])):
        frame=min(1080,round(t*30)+1); S.frame_set(frame); reset_pose(rig)
        rp,ang=receiver_pose(t); key(recv,frame,rp,(0,ang,0))
        # hips sit at 0.51m; feet supported; spine subtly leans, head looks at telephone.
        lean=.045*sin(t*.9)+(.085 if 19<t<28 else .018)
        for bname in ['Spine','Spine1','Spine2']:
            b=rig.pose.bones[bname]; b.rotation_mode='QUATERNION'; b.rotation_quaternion=Quaternion((1,0,0),.022*sin(t*1.7)+lean*.36)
        h=rig.pose.bones['Head']; h.rotation_mode='QUATERNION'; h.rotation_quaternion=Quaternion((1,0,0),.035*sin(t*1.2)+(.075 if 12<t<16 else 0))
        for side,sgn in [('Left',-1),('Right',1)]:
            limb(rig,side,'leg',(-.43+sgn*.15,-.19,.09),(-.43+sgn*.18,-.04,.43))
            aim(rig,side+'Foot',(-.43+sgn*.15,.01,.055))
        # Right hand reaches and carries the receiver, other hand supported on desk edge.
        bpy.context.view_layer.update()
        contact=recv.matrix_world@Vector((0,0,.033))
        # Reach and release before/after the receiver itself moves. Smoothly
        # blend the hand orientation and flexion to avoid a contact-pose snap.
        reach=max(0,min(1,(t-1.7)/1.3,(31.3-t)/1.3)); reach=reach*reach*(3-2*reach)
        # On the cradle the wrist must be on the shoulder side of the receiver;
        # the fixed ear pose was too distant for the imported arm at pickup.
        toward=world_head(rig,'RightArm')-contact
        handle=recv.matrix_world.to_3x3()@Vector((1,0,0))
        toward=(toward-handle.normalized()*toward.dot(handle.normalized())).normalized()
        cradle_hold=contact+toward*.123
        lifted=max(0,min(1,(t-3)/2.5,(30-t)/3));lifted=lifted*lifted*(3-2*lifted)
        hold=cradle_hold.lerp(contact+Vector((.075,-.040,-.075)),lifted)
        grip=Vector((-.20,-.19,.91)).lerp(hold,reach)
        limb(rig,'Right','arm',grip,(-.11,-.54,.83))
        orient_hand(rig,'Right',Vector((0,.98,-.10)).lerp((contact-hold).normalized(),reach),Vector((0,0,-1)).lerp(Vector((-.30,.05,-.85)),reach))
        fingers(rig,'Right',.18+.68*reach,.18+.57*reach)
        left=(-.70,-.29+.025*sin(t*.8),.87)
        limb(rig,'Left','arm',left,(-.83,-.61,.74)); orient_hand(rig,'Left',Vector((.05,1,-.08)),Vector((0,0,-1))); fingers(rig,'Left',.23+(.12 if 20<t<27 else 0),.22)
        pose_keys(rig,frame)
        # Cord from case side to receiver, drooping in centre.
        start=Vector((-.23,-.27,.91)); end=rp+Vector((-.065,0,-.035))
        for i,p in enumerate(cord.data.splines[0].points):
            u=i/240; v=start.lerp(end,u); v.z-=.12*sin(pi*u); v.x+=.014*cos(u*34*2*pi); v.y+=.014*sin(u*34*2*pi); p.co=(*v,1); p.keyframe_insert('co',frame=frame)
    for name,t in [('ROOM_START',0),('PHONE_REACH',2),('LINE_1_IN',8),('LINE_1_OUT',11),('LINE_2_IN',14),('LINE_2_OUT',18),('LINE_3_IN',22),('LINE_3_OUT',25),('RECEIVER_DOWN',30),('FADE_OUT',34)]: marker(name,t)
    # Source character performance is visible in an unmoving, diagonal rear camera.
    camera('Locked room camera',(-1.02,-2.50,1.56),(.28,1.95,1.36),25.5)
    S.world.node_tree.nodes.get('Background').inputs[1].default_value=.10

def finish():
    audio_path=ROOT/'Assets/Audio/Chapter1/Cinematic/Academy_Rain_Ambience_30s.wav'
    if audio_path.exists():
        seq=S.sequence_editor_create()
        strip=seq.sequences.new_sound('Academy rain ambience',str(real(audio_path)),1,1)
        strip.volume=0.42; strip.frame_final_duration=900 if A.shot=='drive' else 1080
    S.frame_set(1)
    S.render.filepath=str(A.out/(A.shot+'_'))
    if A.pack:
        bpy.ops.outliner.orphans_purge(do_recursive=True)
        bpy.ops.file.pack_all()
        missing=[im.filepath for im in bpy.data.images if im.source=='FILE' and im.users and not im.packed_file]
        if missing:raise RuntimeError('Used source images could not be packed: '+str(missing))
    filename=A.shot+('_reduced' if A.reduced_flash else '')+'.blend'
    bpy.ops.wm.save_as_mainfile(filepath=str(A.out/filename))
    if A.animation:bpy.ops.render.render(animation=True)
    else:
        for f in [int(x) for x in A.frames.split(',') if x]:
            S.frame_set(f); S.render.filepath=str(A.out/f'{A.shot}_{f:04d}.png'); bpy.ops.render.render(write_still=True)
        if A.shot=='drive' and A.details:
            original=S.camera; S.frame_set(870)
            for name,filename in [('QA sign close-up only','drive_sign.png'),('QA fallen letters only','drive_fallen_letters.png')]:
                S.camera=bpy.data.objects[name]; S.render.filepath=str(A.out/filename); bpy.ops.render.render(write_still=True)
            S.camera=original



# Drive: physical path, descending road mesh, civic architecture, real sedan, camera on driver rig.
def drive():
    asphalt=poly_scan('Wet asphalt scan','asphalt_02',(.65,.65,.65),(.52,.50,.48))
    nt=asphalt.node_tree
    p=nt.nodes.get('Principled BSDF'); p.inputs['Coat Weight'].default_value=.78; p.inputs['Coat Roughness'].default_value=.09
    # Patchy wetness uses scanned base normal + spatial mask, not uniform shiny road.
    rough=p.inputs['Roughness'].links[0].from_socket;nt.links.remove(p.inputs['Roughness'].links[0]);wet=nt.nodes.new('ShaderNodeMath');wet.operation='MULTIPLY';wet.inputs[1].default_value=.39;nt.links.new(rough,wet.inputs[0]);nt.links.new(wet.outputs[0],p.inputs['Roughness'])
    ground=poly_scan('Scanned wet grass and loam','grass_ground',(.42,.42,.42),(.65,.66,.54))
    mud=poly_scan('Scanned waterlogged leaves and mud','brown_mud_leaves_01',(.8,.8,.8),(.62,.56,.48))
    stone=poly_scan('Scanned irregular old stone wall','old_stone_wall_02',(.65,.65,.65),(.73,.70,.67))
    concrete=texture_set('Wet sidewalk paving scan','PavingStones141',.50,(.75,.75,.75),(.64,.61,.55))
    marking=mat('Worn road paint',(.67,.66,.56),.58,0,30)
    roofs=[poly_scan('Scanned clay roof tiles '+str(i),'clay_roof_tiles_02',(.65,.65,.65),c) for i,c in enumerate([(.65,.49,.42),(.44,.48,.50),(.81,.66,.53)])]
    walls=[texture_set('Weathered residential plaster '+str(i),'Plaster007',.78,(.40,.45,.40),c) for i,c in enumerate([(.51,.47,.39),(.65,.58,.49),(.46,.49,.46),(.62,.55,.43),(.48,.39,.31)])]
    window=mat('Smoky residential glass',(.07,.10,.12),.20,.34)
    lit=mat('Warm residential window',(.72,.40,.14),.4,0,emit=1.4)
    trim=mat('Window painted trim',(.30,.27,.22),.6,0,9)
    foliage=[mat('Autumn leaf '+str(i),c,.85) for i,c in enumerate([(.12,.21,.055),(.19,.25,.075),(.31,.25,.06),(.23,.16,.052)])]
    bark=mat('Tree bark',(.12,.084,.047),.89,0,18,(3,3,.3))
    # One PBR set per authored surface, drawn from the pinned 116-set CC0 library.
    by_role=DD.surface_roles(SURFACES)
    surface_cache={}
    def surface(role,index=0,tile=(1,1,1),tone=None,label=None):
        pool=by_role.get(role) or []
        if not pool:raise RuntimeError('Surface role has no pinned CC0 set: '+role)
        asset=pool[index%len(pool)]
        ident=(asset,tile,tone,label)
        if ident in surface_cache:return surface_cache[ident]
        material=poly_scan(label or ('Surface '+role+' '+asset),asset,tile,tone)
        material['tlb_surface']=asset
        surface_cache[ident]=material
        return material
    def path_y(s): return -s
    def cx(s): return -24*(1-cos(min(s,215)/215*pi)) + 1.7*sin(min(s,255)/37)
    def h(s): return 18.0-17.7*sin(min(s,255)/255*pi/2)
    def path(s,offset=0): return Vector((cx(s)+offset,path_y(s),h(s)))
    def tangent(s):
        v=path(s+.1)-path(s-.1); return v.normalized()
    def road_strip(name,a,b,matr,delta=.0,step=2):
        vertices=[]; faces=[]
        # The shared approach starts at station 251.65. Taper both edges to the
        # gameplay road and leave a short underlap instead of a second road inside.
        for i,s in enumerate(range(-35,254 if A.unity else 301,step)):
            for x in (a,b):
                blend=max(0,min(1,(s-228)/23)) if A.unity else 0
                lateral=x+blend*(x*.055-1.65)
                vertices.append((cx(s)+lateral,-s,h(s)+delta-(.15 if A.unity and s>=253 else 0)))
            if i: k=i*2; faces.append((k,k+1,k-1,k-2))
        mesh=bpy.data.meshes.new(name); mesh.from_pydata(vertices,[],faces); mesh.update(); assert all(p.normal.z>0 for p in mesh.polygons),name; ob=bpy.data.objects.new(name,mesh); S.collection.objects.link(ob); mesh.materials.append(matr); return ob
    red=mat('Weathered road red',(.58,.065,.035),.5)
    # Actual existing car with original material maps. Add detailed dashboard inside.
    car=empty('Automated car path')
    imported=import_fbx(MODELS/'graphite_sedan/GraphiteSedan.fbx')
    # Original sedan exterior is retained; its merged low-detail cabin contains a
    # headrest ahead of the physical eye position. The separate authored dash replaces it.
    clear=mat('Clear automotive laminated glazing',(.97,.99,1),.055)
    nt=clear.node_tree; p=nt.nodes.get('Principled BSDF'); p.inputs['Transmission Weight'].default_value=1; tr=nt.nodes.new('ShaderNodeBsdfTransparent'); mix=nt.nodes.new('ShaderNodeMixShader'); mix.inputs[0].default_value=.88; nt.links.new(p.outputs[0],mix.inputs[1]); nt.links.new(tr.outputs[0],mix.inputs[2]); nt.links.new(mix.outputs[0],nt.nodes.get('Material Output').inputs['Surface'])
    for o in imported:
        if o.name=='Sedan_interior': o.hide_render=True
        if not o.parent or o.parent not in imported:
            w=o.matrix_world.copy();o.parent=car;o.matrix_basis=w
        if o.type=='MESH':
            for i,m in enumerate(o.data.materials):
                name=m.name.split('.')[0].lower()
                if name=='glass':
                    o.data.materials[i]=clear
                else:
                    img=MODELS/'graphite_sedan'/('Sedan_paint_weathered.png' if name=='paint' else 'Sedan_'+name+'_diff.png')
                    if img.exists():
                        cm=mat('Sedan source '+name,(.16,.16,.16),.35 if name in ['paint','chrome','steel'] else .64,.65 if name in ['chrome','steel'] else 0)
                        image_node(cm,img,'Base Color'); o.data.materials[i]=cm
    bpy.context.view_layer.update()
    # The mesh also contains the old steering wheel as two loose islands.
    # Remove only this verified local-space cabin geometry; keep exterior and other fittings.
    old_wheel=next(o for o in imported if o.name=='Sedan_black')
    transform=car.matrix_world.inverted() @ old_wheel.matrix_world
    bm=bmesh.new(); bm.from_mesh(old_wheel.data)
    remaining=set(bm.verts); remove=[]; count=0; original_wipers=0
    while remaining:
        seed=remaining.pop(); island=[seed]; todo=[seed]
        while todo:
            v=todo.pop()
            for edge in v.link_edges:
                n=edge.other_vert(v)
                if n in remaining: remaining.remove(n); island.append(n); todo.append(n)
        if len(island)<4: continue
        coords=[transform @ v.co for v in island]
        if len(island)>=20 and all(.18<=v.x<=.62 and -1.05<=v.y<=-.68 and .82<=v.z<=1.15 for v in coords):
            remove.extend(island); count+=1
        # Measured original FBX: two static wiper arms, blades and small endcaps.
        elif all(-.38<=v.x<=.38 and -1.314<=v.y<=-1.117 and 1.062<=v.z<=1.181 for v in coords):
            remove.extend(island);original_wipers+=1
    if count!=2 or original_wipers!=16:
        bm.free(); raise RuntimeError(f'Expected two steering and sixteen static wiper islands; found {count}/{original_wipers}; inspect revised sedan asset')
    bmesh.ops.delete(bm,geom=remove,context='VERTS'); bm.to_mesh(old_wheel.data); bm.free()
    old_wheel.data.update()
    dash=poly_scan('Scanned dashboard vinyl grain','fabric_leather_01',(8,8,8),(.24,.23,.22))
    dash2=poly_scan('Scanned scuffed charcoal fascia','fabric_leather_01',(8,8,8),(.36,.33,.30))
    rubber=mat('Worn steering rubber and gasket',(.027,.025,.023),.53,0,155)
    # Continuous molded dashboard cross-section, curved top without blocky silhouette.
    # Profile runs along rear-to-front; curved brow, stepped fascia, rounded lower trim.
    prof=[(-1.17,.945),(-1.08,.972),(-.94,.985),(-.80,.973),(-.71,.948),(-.66,.909),(-.655,.735),(-.72,.665),(-1.10,.65)]
    vs=[];faces=[]
    for x in (-.755,-.64,-.45,-.19,.07,.34,.58,.76):
        for y,z in prof:vs.append((x,y,z+.015*cos(x*2.2)))
    n=len(prof)
    for j in range(7):
        for i in range(n-1):k=j*n+i;faces.append((k,k+1,k+n+1,k+n))
    me=bpy.data.meshes.new('Continuous molded automotive dash');me.from_pydata(vs,[],faces);me.update();ob=bpy.data.objects.new('Molded dashboard shell',me);S.collection.objects.link(ob);ob.parent=car;me.materials.append(dash)
    ob.modifiers.new('Dash skin thickness','SOLIDIFY').thickness=.035
    mod=ob.modifiers.new('Rounded vinyl transitions','BEVEL');mod.width=.02;mod.segments=3
    for poly in me.polygons:poly.use_smooth=True
    # Sculpted instrument hood and individually recessed gauge apertures.
    box('Instrument housing',(.37,-.743,.852),(.585,.19,.27),dash2,car,bevel=.068)
    box('Black instrument face',(.37,-.631,.844),(.54,.016,.246),black,car,bevel=.022)
    tube('Instrument hood edge',[(.075,-.610,.92),(.10,-.607,.969),(.22,-.607,.994),(.52,-.607,.994),(.65,-.607,.963),(.665,-.607,.91)],.014,rubber,car)
    gaugehi=mat('Warm gauge tick pigment',(.70,.60,.43),.63,0,emit=.23)
    needle_red=mat('Instrument red-orange needles',(.66,.055,.021),.32,0,emit=.14)
    for name,x,z,r in [('Fuel',.615,.851,.045),('Temperature',.525,.851,.042),('Speedometer',.375,.856,.091),('Clock',.218,.856,.066)]:
        cylinder(name+' steel rim',(x,-.611,z),r,.012,dash2,car,rot=(pi/2,0,0))
        ring(name+' polished rim',(x,-.602,z),r*.94,.0025,steel,car,'Y')
        cylinder(name+' gauge backing',(x,-.604,z),r*.89,.009,black,car,rot=(pi/2,0,0))
        ticks=36 if name=='Speedometer' else (12 if name=='Clock' else 7)
        for i in range(ticks+1):
            ang=math.radians(135-i*270/ticks) if name!='Clock' else i*2*pi/ticks
            v=Vector((sin(ang),0,cos(ang)));c=Vector((x,-.597,z));long=(i%3==0)
            line(name+' tick',c+v*r*(.67 if long else .76),c+v*r*.85,.0013 if long else .0008,gaugehi,car)
        if name=='Speedometer':
            for i in range(10):
                ang=math.radians(135-i*270/9)
                text('km/h gauge numeral',str(i*20),(x+sin(ang)*r*.59,-.595,z+cos(ang)*r*.59),.013,gaugehi,car,(pi/2,0,pi),.0001)
            text('km/h','km/h',(x,-.594,z+.020),.009,gaugehi,car,(pi/2,0,pi),.00005)
            text('Odometer','148 627',(x,-.594,z-.032),.010,gaugehi,car,(pi/2,0,pi),.00004)
        else:
            for i,ang in enumerate((-.9,.72)):
                line(name+' needle',(x,-.592,z),(x+sin(ang)*r*.67,-.592,z+cos(ang)*r*.67),.0019,needle_red,car)
    needle=empty('Speed needle pivot',(.375,-.592,.856),car)
    line('Speedometer red needle',(0,0,0),(0,0,.073),.0022,needle_red,needle)
    cylinder('Speedometer spindle',(.375,-.585,.856),.007,.007,dash2,car,rot=(pi/2,0,0))
    # A real dash grille assembly with deep open cavities, individually oriented louvres and tabs.
    for x in (-.47,-.18,.697):
        box('Air vent perimeter bezel',(x,-.674,.832),(.249,.052,.15),dash2,car,bevel=.017)
        box('Air vent recess',(x,-.643,.832),(.224,.02,.124),black,car,bevel=.009)
        for z in [.784,.804,.824,.844,.864,.884]:
            box('Air vent movable horizontal vane',(x,-.623,z),(.213,.034,.006),dash2,car,bevel=.002,rot=(.16,0,0))
        for dx in [-.067,.067]:box('Air vent vertical ribs',(x+dx,-.611,.832),(.006,.014,.119),black,car,bevel=.001)
        box('Vent adjustment thumb tab',(x+.027,-.606,.834),(.033,.012,.022),rubber,car,bevel=.004)
    box('Climate radio surround',(-.329,-.688,.651),(.53,.10,.20),dash2,car,bevel=.015)
    box('Vintage radio fascia',(-.329,-.628,.679),(.48,.035,.115),black,car,bevel=.008)
    box('Radio frequency window',(-.33,-.603,.706),(.252,.014,.03),mat('Soft amber backlit radio',(.50,.26,.084),.46,emit=.3),car,bevel=.004)
    for i in range(6):
        box('Preset button',(-.443+i*.045,-.599,.668),(.038,.026,.020),dash2,car,bevel=.003)
    for x in [-.524,-.135]:
        cylinder('Radio grooved rotary control',(x,-.592,.683),.029,.034,rubber,car,rot=(pi/2,0,0))
        ring('Control metal collar',(x,-.573,.683),.022,.0015,steel,car,'Y')
    for x in [-.43,-.33,-.23]:
        cylinder('Climate control',(x,-.604,.587),.027,.026,rubber,car,rot=(pi/2,0,0))
    box('Glove compartment seam',(-.565,-.67,.75),(.31,.014,.09),rubber,car,bevel=.012)
    box('Glove compartment latch',(-.565,-.655,.75),(.08,.013,.023),dash2,car,bevel=.006)
    wheel=empty('Steering wheel pivot',(.38,-.45,.895),car)
    wheelmat=poly_scan('Scanned steering worn leather grain','brown_leather',(12,12,12),(.25,.22,.19))
    ring('Leather steering wheel rim',(0,0,0),.205,.023,wheelmat,wheel,'Y')
    # Fine hand-sewn seam around inner circumference.
    for i in range(48):
        a=2*pi*i/48;aa=a+.022
        p1=(.190*sin(a),.011,.190*cos(a));p2=(.190*sin(aa),.016,.190*cos(aa))
        line('Steering rim recessed stitch',p1,p2,.00065,dash2,wheel)
    box('Padded horn centre',(0,.008,-.025),(.19,.072,.13),dash,wheel,bevel=.035)
    for sign in (-1,1):
        box('Sculpted steering spoke',(sign*.101,0,-.037),(.164,.052,.058),dash2,wheel,bevel=.016,rot=(0,sign*.2,0))
    # Real Cycles mirror reflections; aim each face towards driver and rearward scene.
    mirror=mat('Reflective mirror glass',(.83,.86,.89),.065,1)
    rear=empty('Rearview housing pivot',(-.095,-.40,1.30),car);rear.rotation_euler.z=-.15
    box('Rearview rounded backing',(0,0,0),(.335,.06,.105),rubber,rear,bevel=.025)
    box('Rearview reflective surface',(0,.036,0),(.301,.012,.079),mirror,rear,bevel=.017)
    side=empty('Door mirror pivot',(.90,-.65,.982),car);side.rotation_euler.z=.13
    box('Driver side mirror housing',(0,0,0),(.234,.11,.144),dash,side,bevel=.035)
    box('Driver side mirror reflective glass',(0,.060,0),(.202,.012,.107),mirror,side,bevel=.022)
    # Wipers mounted at windshield base with articulated sweep. Rain mesh remains in car space.
    wipers=[]
    for x in (-.43,.37):
        mount=empty('Windshield wiper glass-aligned mount',(x,-1.343,.997),car)
        mount.rotation_euler.x=-math.atan(.694/.403)
        o=empty('Windshield wiper pivot',(0,0,0),mount)
        tube('Wiper articulated arm',[(0,0,0),(.16,.01,.04),(.44,.03,.07)],.011,black,o)
        box('Wiper rubber blade',(.34,.025,.075),(.35,.018,.017),black,o,bevel=.003)
        wipers.append(o)
    # Water beads have elliptical curved surfaces and are grouped by radial
    # wiper sectors. Individual swept regions clear in sequence, then regrow
    # through transparency, rather than blinking all droplets on/off.
    rng=random.Random(391)
    for band in range(12):
        rainmat=mat('Windshield water sweep sector '+str(band),(.69,.77,.86),.065,.0)
        nt=rainmat.node_tree;p=nt.nodes.get('Principled BSDF');p.inputs['Transmission Weight'].default_value=.70;p.inputs['IOR'].default_value=1.333
        tr=nt.nodes.new('ShaderNodeBsdfTransparent');mx=nt.nodes.new('ShaderNodeMixShader')
        nt.links.new(tr.outputs[0],mx.inputs[1]);nt.links.new(p.outputs[0],mx.inputs[2]);nt.links.new(mx.outputs[0],nt.nodes.get('Material Output').inputs['Surface'])
        vs=[];fs=[]
        for i in range(112):
            x=rng.uniform(-.68,.68);z=rng.uniform(.99,1.39);y=-1.350+(z-.988)*(.694/.403)
            # Actual sector angle measured relative to the closer wiper pivot.
            pivot=-.43 if x<-.03 else .37;theta=math.atan2(z-.97,abs(x-pivot)+.05)
            if int(min(11,max(0,theta/(pi/2)*12)))!=band:continue
            w=rng.uniform(.0011,.0033);l=rng.uniform(.002,.012);base=len(vs)
            vs.append((x,y+.0018,z))
            for j in range(8):
                a=j*2*pi/8;zz=z+sin(a)*l
                vs.append((x+cos(a)*w,-1.350+(zz-.988)*(.694/.403),zz))
            for j in range(8):fs.append((base,base+1+j,base+1+(j+1)%8))
        if not vs:continue
        mesh=bpy.data.meshes.new('Rounded windshield droplets');mesh.from_pydata(vs,[],fs);mesh.update();ob=bpy.data.objects.new('Wiper sector rain '+str(band),mesh);S.collection.objects.link(ob);ob.parent=car;mesh.materials.append(rainmat)
        for poly in mesh.polygons:poly.use_smooth=True
        for cycle in range(18):
            f=cycle*54+1+band*2
            for k,val in ((0,.95),(4,.07),(15,.29),(48,.95)):
                mx.inputs[0].default_value=val;mx.inputs[0].keyframe_insert('default_value',frame=f+k)
    # Original rig, camera at seated eye; hide head/eyes only in this driver view to avoid near clip.
    actor_root,rig,objs=actor((.38,-.045,-.48),0,car)
    for o in objs:
        if o.type=='MESH' and any(t in o.name for t in ['AvatarHead','Eyeball','Eyelashes','AvatarTeeth']):o.hide_render=True
    eye=camera('Fixed first-person driver eye',(.38,.035,1.19),(.38,-4.5,.92),20.5,car)
    light('Soft instrument reflected fill','AREA',(.40,-.25,1.34),5,(.54,.66,.80),(.38,-.55,.82),.43,car)
    # 30-second path, gradual acceleration and final braking to closed gate.
    # Distance is arclength-approximated, not scenery movement.
    def distance(t):
        if t<4: return 6.5*t+0.5*1.30*t*t
        if t<23: return 36.4+11.7*(t-4)
        if t<28.5:
            u=(t-23)/5.5
            return 258.7+11.7*5.5*(u-.5*u*u)
        return 290.875
    # End at the same 8.8 m stand-off as the playable Unity gate.
    def travelled(t):return distance(t)*(266.25/290.875)
    steering_digits={}
    for f in range(1,901,3):
        t=(f-1)/30; s=travelled(t); q=path(s,-1.65)
        yaw=math.atan2(tangent(s).x,-tangent(s).y)
        speedm=(travelled(min(30,t+.05))-travelled(max(0,t-.05)))/(.1 if .05<t<29.95 else .05)
        vibration=0.003*sin(t*18)*min(1,speedm/5)
        # Two axles cross each grounded glyph at the corresponding wheel track.
        # Separate left/right suspension, pitch over the front/rear axle and settle between hits.
        def contact(station,axle):
            return math.exp(-((s-(station-axle))/.52)**2)
        uf,ur=contact(258.75,1.40),contact(258.75,-1.40)
        df,dr=contact(262.25,1.40),contact(262.25,-1.40)
        vibration+=.13*min(1,uf+ur+df+dr)
        roll=.046*(uf+ur-df-dr)
        pitch=.029*(uf+df-ur-dr)
        key(car,f,q+Vector((0,0,vibration)),(-math.atan2(tangent(s).z,-tangent(s).y)+pitch,roll,yaw))
        wheelturn=-.09*sin(s*.036)-.06*cos(s*.05); key(wheel,f,rot=(0,wheelturn,0))
        key(needle,f,rot=(0,math.radians(135-min(180,speedm*3.6)/180*270),0))
        for j,o in enumerate(wipers):
            phase=(t%1.8)/1.8
            angle=1.02*sin(pi*min(1,phase/.68)) if phase<.68 else 0
            key(o,f,rot=(0,-angle*(.95 if j else 1),0))
        if (f-1)%9: continue
        S.frame_set(f); reset_pose(rig)
        for side,sgn in [('Left',1),('Right',-1)]:
            steering_hand_pose(rig,side,sgn,wheel,car,t,steering_digits)
            foot=car.matrix_world@Vector((.38+sgn*.12,-.57,.39)); knee=car.matrix_world@Vector((.38+sgn*.14,-.26,.60))
            limb(rig,side,'leg',foot,knee)
        pose_keys(rig,f)
    for name,t in [('DRIVER_EYE_START',0),('ACCELERATION_END',4),('CITY_DESCENT',14),('APPROACH_BRAKING',23),('GATE_STOP',28.5),('HANDOFF',30)]:marker(name,t)
    road_strip('Continuous road surface',-4.1,4.1,asphalt)
    road_strip('Left shoulder',4.1,5.5,ground,-.025); road_strip('Right sidewalk',-5.7,-4.1,concrete,.10)
    road_strip('Right curb',-4.25,-4.08,concrete,.125)
    road_strip('Roadway base left',4.1,15,ground,-.17); road_strip('Roadway base right',-20,-5.7,ground,-.18)
    road_strip('Left edge marking',3.85,3.93,marking,.008)
    road_strip('Right edge marking',-3.93,-3.85,marking,.008)
    for s in range(-28,245 if A.unity else 295,9):
        # Physically attached dashed strip follows slope and road tangent.
        pts=[path(s)+Vector((-.055,0,.014)),path(s)+Vector((.055,0,.014)),path(s+4.3)+Vector((.055,0,.014)),path(s+4.3)+Vector((-.055,0,.014))]
        mesh=bpy.data.meshes.new('Paint stripe'); mesh.from_pydata(pts,[],[(3,2,1,0)]); mesh.update(); o=bpy.data.objects.new('Centerline weathered marking',mesh); S.collection.objects.link(o); mesh.materials.append(marking)
    # Individual sidewalk slabs with joints and balustrade overlooking city valley.
    for s in range(-18,240,3):
        q=path(s,-5.1)
        box('Sidewalk paving joint',(q.x,q.y,q.z+.106),(1.12,.022,.013),stone,bevel=0)
        if s%6==0:
            box('Stone balustrade pier',(q.x-.63,q.y,q.z+.59),(.25,.30,1.0),stone,bevel=.026)
            box('Pier cap',(q.x-.63,q.y,q.z+1.1),(.35,.4,.10),stone)
        a=path(s,-5.76); b=path(s+3,-5.76)
        for z in (.30,1.02): line('Iron railing horizontal',a+Vector((0,0,z)),b+Vector((0,0,z)),.021,steel)
        for j in range(1,7):
            x=path(s+j*3/7,-5.76); line('Railing baluster',x+Vector((0,0,.28)),x+Vector((0,0,1.02)),.012,steel)
    # Left terraced retaining wall assembled from courses with coping.
    for s in range(-20,180,4):
        q=path(s,6.5); yaw=math.atan2(tangent(s).x,-tangent(s).y); box('Stone retaining wall',(q.x,q.y,q.z+.48),(.50,4.28,1.15),stone,bevel=.02,rot=(0,0,yaw))
        box('Retaining wall cap',(q.x,q.y,q.z+1.10),(.68,4.28,.12),stone,rot=(0,0,yaw))
        for z in [.19,.48,.77]:
            for j in range(4):
                box('Stone course',(q.x-.26,q.y-1.52+j*1.02+(z%0.4)*.2,q.z+z),(.035,.98,.24),random.choice([stone,concrete]),bevel=.009)
    # Terrain mesh under the complete road and distant city; actual hills, not backdrop scrolling.
    def terrain_height(x,y):
        st=-y; dist=x-cx(st)
        ridge=9*sin(x*.034)+5*cos(y*.023)+6*sin((x+y)*.016)+.45*sin(x*.41)*cos(y*.29)
        blend=min(1,max(0,(abs(dist)-19)/42))
        return (h(st)-.48)*(1-blend)+(-4+ridge+(16 if dist>0 else 0))*blend
    verts=[]; faces=[]; nx=161; ny=191
    for j in range(ny):
        y=30-j*4
        for i in range(nx):
            x=-320+i*4; z=terrain_height(x,y)
            verts.append((x,y,z))
            if i and j: k=j*nx+i; faces.append((k-1,k,k-nx,k-nx-1))
    mesh=bpy.data.meshes.new('Sculpted valley terrain'); mesh.from_pydata(verts,[],faces); mesh.update(); assert all(p.normal.z>0 for p in mesh.polygons); o=bpy.data.objects.new('City valley and wooded hills',mesh); S.collection.objects.link(o); mesh.materials.append(ground)
    for p in mesh.polygons:p.use_smooth=True
    # Purposeful building types: masonry base, facade fields, cornice, real window frames, ledges and balconies.
    facade_src=import_fbx(CACHE/'modular_urban_apartments_facade/modular_urban_apartments_facade_1k.gltf')
    facade={o.name:o.data for o in facade_src if o.type=='MESH'}
    for m in {m for mesh in facade.values() for m in mesh.materials}:
        if 'glass' in m.name.lower():
            bs=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
            for k in ('Alpha','Base Color'):
                for link in list(bs.inputs[k].links):m.node_tree.links.remove(link)
            bs.inputs['Alpha'].default_value=1;bs.inputs['Base Color'].default_value=(.055,.075,.081,1)
            bs.inputs['Roughness'].default_value=.23
    for o in facade_src:bpy.data.objects.remove(o,do_unlink=True)
    def face_module(root,kind,x,y,z,yaw,width):
        for name in ('wall_'+kind,kind):
            if name not in facade:raise RuntimeError('Missing licensed facade part '+name)
            ob=bpy.data.objects.new('Licensed facade '+name,facade[name]);S.collection.objects.link(ob);ob.parent=root
            ob.location=(x,y,z);ob.rotation_euler.z=yaw;ob.scale=(width/3,1,2.8/3)
    def house(n,loc,w,d,floors,style,detail=True,upper=False,wall=None,roof=None):
        root=empty(n,loc); height=floors*2.8
        embed=max(1.0,loc[2]-min(terrain_height(loc[0]+dx,loc[1]+dy) for dx in (-w/2,w/2) for dy in (-d/2,d/2))+.5)
        if not upper:box('Embedded masonry foundation',(0,0,-embed/2),(w,d,embed),stone,root,bevel=.02)
        wm=wall if wall is not None else walls[style%len(walls)]
        rf=roof if roof is not None else roofs[style%3]
        box('Masonry plinth',(0,0,.27),(w+.14,d+.14,.54),stone,root)
        box('Residential masonry core',(0,0,height/2+.45),(w-(.50 if detail else 0),d-(.50 if detail else 0),height),wm,root,bevel=.025)
        # Inter-storey plaster bands and stone base detail, exposed eaves.
        for f in range(1,floors):box('Storey shadow course',(0,0,f*2.8+.42),(w+.13,d+.13,.105),trim,root,bevel=.006)
        for z in [.46, height+.45]:
            box('Cornice',(0,0,z),(w+.24,d+.24,.16),concrete,root)
        # Two different realistic roof profiles.
        if style%3==1:
            box('Parapet roof',(0,0,height+.60),(w+.35,d+.26,.22),rf,root)
        else:
            ridge=.95 if detail else .65
            for sign in [-1,1]:
                length=math.sqrt((d/2+.24)**2+ridge**2)
                box('Sloping tiled roof',(0,sign*(d/4+.08),height+.53+ridge/2),(w+.4,length,.13),rf,root,rot=(sign*-math.atan2(ridge,d/2+.24),0,0))
        nwin=max(2,round(w/2.45))
        if detail:
            for yaw,spanw,depth in ((0,w,d),(pi,w,d),(pi/2,d,w),(-pi/2,d,w)):
                rot=Matrix.Rotation(yaw,3,'Z'); count=max(2,round(spanw/3))
                for f in range(floors):
                    for j in range(count):
                        kind=('window_centered_double_03','window_centered_large_03','window_centered_small_03')[(style+f+j)%3]
                        if f==0 and j==count//2 and yaw==0:kind='door_centered_small_01'
                        pos=rot@Vector((-spanw/2+(j+1)*spanw/count,-depth/2,.45+f*2.8))
                        face_module(root,kind,pos.x,pos.y,pos.z,yaw,spanw/count)
        for f in range(floors):
            z=1.65+f*2.8
            for i in range(nwin):
                x=(i+.5)*w/nwin-w/2; front=-d/2-.024
                if not detail:
                    box('Recessed window surround',(x,front,z),(1.05,.055,1.53),trim,root,bevel=.012)
                    box('Window glass',(x,front-.034,z),(.86,.025,1.34),lit if (i+style+f)%7==0 else window,root,bevel=.004)
                    box('Window mullion',(x,front-.056,z),(.035,.032,1.34),trim,root,bevel=0)
                    box('Weathered window sill',(x,front-.083,z-.74),(1.13,.17,.085),concrete,root)
                    back=d/2+.024
                    box('Rear window surround',(x,back,z),(1.05,.055,1.53),trim,root,bevel=.012)
                    box('Rear window glass',(x,back+.034,z),(.86,.025,1.34),lit if (i+style+f)%9==0 else window,root,bevel=.004)
                    box('Rear window mullion',(x,back+.056,z),(.035,.032,1.34),trim,root,bevel=0)
                if detail and f>0 and (i+f+style)%3==0:
                    box('Balcony slab',(x,front-.42,z-.87),(1.55,.86,.13),concrete,root)
                    for dx in (-.75,-.49,-.24,0,.24,.49,.75):
                        line('Balcony railing',(x+dx,front-.83,z-.79),(x+dx,front-.83,z+.04),.018,steel,root)
                    line('Balcony handrail',(x-.76,front-.83,z+.05),(x+.76,front-.83,z+.05),.027,steel,root)
        if not detail:box('Entry door',(0,-d/2-.04,1.14),(1.12,.07,2.05),woodDark,root)
        if detail:
            for dx in (-w*.42,w*.42):
                tube('Rainwater drainpipe',[(dx,-d/2-.12,.18),(dx,-d/2-.12,height+.40),(dx,-d/2-.20,height+.48)],.032,steel,root)
            for i in range(2 if style%2 else 1):
                x=-w*.25+i*w*.4
                box('Masonry chimney',(x,.2,height+1.16),(.43,.42,.85),stone,root)
                box('Chimney coping',(x,.2,height+1.64),(.51,.50,.105),concrete,root)
            if style%3==0:
                box('Overhanging corner bay window mass',(w*.33,-d/2-.37,4.2),(.98,.72,2.75),wm,root)
            if style%2==0:
                for zz in [2.2,5.0][:floors-1]:
                    box('Weathered external AC unit',(w*.32,-d/2-.14,zz),(.57,.31,.34),trim,root)
                    for j in range(5):box('AC vent',(w*.32,-d/2-.304,zz-.10+j*.045),(.45,.012,.009),black,root,bevel=0)
        return root
    # Near road inhabited buildings on left, further downslope on right, then city blocks behind.
    occupied=[]
    for i,(s,xoff,w,d,f,st) in enumerate([(24,14.5,8.8,7.2,3,0),(47,13,7.4,6.2,2,2),(83,14,11,8,3,1),(115,11.4,8.5,6.5,3,4),(155,13,10,8,4,0),(196,14,8,7,2,2),(75,-29,10,8,2,3),(121,-31,11,8,3,1),(155,-33,8,6,2,4),(199,-29,12,8,3,0)]):
        q=path(s,xoff); q.z=terrain_height(q.x,q.y)+.10
        wall=surface('brick' if i%3==1 else 'plaster-concrete',i,(.9,.9,.9),(.88,.86,.82),'Address %d masonry'%(i+1))
        roof=surface('roofing',i,(.8,.8,.8),None,'Address %d roof'%(i+1))
        ob=house('Street address '+str(i+1),q,w,d,f,st,wall=wall,roof=roof); ob.rotation_euler.z=-pi/2 if xoff>0 else pi/2
        occupied.append((q.x,q.y,max(w,d)*.78))
    for j in range(5):
        for i in range(8):
            x=-66-i*13+(j%2)*4; y=-88-j*29; z=terrain_height(x,y)+.10
            wide=random.uniform(6,10);deep=random.uniform(6,9)
            house('Distant valley block',(x,y,z),wide,deep,2+(i+j)%3,(i+j)%5,False,
                  wall=surface('plaster-concrete' if (i+j)%2==0 else 'brick',i+j*3,(1.2,1.2,1),(.86,.84,.80),'Valley block cladding %d'%(i+j)),
                  roof=surface('roofing',i+j,(1.3,1.3,1),None,'Valley block roofing %d'%(i+j)))
            occupied.append((x,y,max(wide,deep)*.80))
    rockroot,rockobjs=downloaded_model('rock_moss_set_01','Scanned moss rock template',(0,0,0),None)
    rockmeshes=[o.data for o in rockobjs if o.type=='MESH']
    for o in rockobjs:bpy.data.objects.remove(o,do_unlink=True)
    bpy.data.objects.remove(rockroot,do_unlink=True)
    for mesh in rockmeshes:
        if mesh.users:continue
        bpy.data.meshes.remove(mesh)
    # Commercially licensed detailed broadleaf mesh, shared (not per-tree copies).
    tree_root,tree_objs=downloaded_model('tree_small_02','Roadside broadleaf source',(0,0,0),(3.3,4.2,5.3))
    bpy.context.view_layer.update();tree_meshes=[o for o in tree_objs if o.type=='MESH']
    template=[(o.data,tree_root.matrix_world.inverted()@o.matrix_world) for o in tree_meshes]
    source_scale=tree_root.scale.copy()
    for matl in set(m for o in tree_meshes for m in o.data.materials):
        if 'leaves' in matl.name.lower() and matl.use_nodes:
            nt=matl.node_tree;bs=next((n for n in nt.nodes if n.type=='BSDF_PRINCIPLED'),None)
            if bs and bs.inputs['Base Color'].is_linked:
                link=bs.inputs['Base Color'].links[0];src=link.from_socket;nt.links.remove(link)
                hue=nt.nodes.new('ShaderNodeHueSaturation');hue.inputs['Hue'].default_value=.47;hue.inputs['Saturation'].default_value=.64;hue.inputs['Value'].default_value=.76
                nt.links.new(src,hue.inputs['Color']);nt.links.new(hue.outputs[0],bs.inputs['Base Color'])
    for o in tree_objs:bpy.data.objects.remove(o,do_unlink=True)
    bpy.data.objects.remove(tree_root,do_unlink=True)
    def tree(n,loc,scale,seed):
        rng=random.Random(seed);loc=Vector(loc);loc.z=terrain_height(loc.x,loc.y)-.10 if 900<=seed<1500 or -loc.y>=250 else h(-loc.y)-.24;root=empty(n,loc);root.rotation_euler.z=rng.uniform(0,2*pi);root.scale=(scale*rng.uniform(.82,1.16),scale*rng.uniform(.80,1.15),scale)
        for mesh,local in template:
            ob=bpy.data.objects.new(n+' linked mesh',mesh);S.collection.objects.link(ob);ob.parent=root
            # Restore actual source dimensions after mesh data instancing.
            ob.matrix_basis=Matrix.Diagonal((*source_scale,1))@local
    for i,(station,offset,scale) in enumerate([(5,6.7,1.35),(17,9.3,1.12),(28,-8.8,1.03)]):
        pos=path(station,offset);pos.z-=.20
        tree('Roadside broadleaf foreground',pos,scale,2400+i)
        occupied.append((pos.x,pos.y,2.6))
    # The licensed broadleaf assets frame the academy approach instead of bare triangular terrain.
    for i,(station,offset,scale) in enumerate([(246,10.5,1.2),(257,12.4,1.32),(267,11.6,1.13),
                                                (249,-10.8,1.17),(261,-13.6,1.30),(272,-10.5,1.05)]):
        pos=path(station,offset);pos.z-=.16
        tree('Academy approach mature broadleaf',pos,scale,1500+i)
        occupied.append((pos.x,pos.y,3.1))
    for i,(x,y) in enumerate([(-58,-90),(-73,-125),(-80,-154),(-110,-160),(-120,-190),(-138,-228),(-147,-230),(-165,-256)]):
        tree('Distant trees on slope',(x,y,-1.3),1.2,i+900)
    # Existing authored hillside vegetation, in measured clumps rather than flat green planes.
    weather=OPEN/'Weathering'
    grass_col=weather/'Opening_Grass_Color.png'
    if grass_col.stat().st_size>256:
        gm=scanned('Source grass blade atlas',grass_col,weather/'Opening_Grass_nor_gl.jpg')
        nt=gm.node_tree;bs=nt.nodes.get('Principled BSDF');tc=next(n for n in nt.nodes if n.type=='TEX_IMAGE' and n.image.filepath.endswith('Opening_Grass_Color.png'))
        nt.links.new(tc.outputs['Alpha'],bs.inputs['Alpha'])
        g,go=fit(weather/'Opening_Grass_tall_a.fbx','Existing grass prototype',(0,0,0),None,material=gm);bpy.context.view_layer.update()
        meshes=[(o.data,g.matrix_world.inverted()@o.matrix_world) for o in go if o.type=='MESH']
        for o in go:bpy.data.objects.remove(o,do_unlink=True)
        bpy.data.objects.remove(g,do_unlink=True)
        for j,s in enumerate(range(-8,276,3)):
            for offset in [6.3,7.1,-6.05,-7.8]:
                pos=path(s+random.uniform(-.3,.3),offset);pos.z-=.12
                for mesh,local in meshes:
                    ob=bpy.data.objects.new('Roadside grass clump linked',mesh);S.collection.objects.link(ob);ob.matrix_basis=Matrix.Translation(pos)@Matrix.Rotation(random.uniform(0,6.28),4,'Z')@Matrix.Scale(random.uniform(.7,1.08),4)@local
    # Curved public street lamps and warning sign.
    bulb=mat('Sodium street lamp',(.95,.69,.35),.25,0,emit=4)
    for i,s in enumerate(range(-6,251,22)):
        q=path(s,-4.77); z=q.z
        if i%3==1:
            downloaded_model('street_lamp_01','Licensed weathered street lantern',q,(.90,.55,5.4),pi/2)
            light('Street practical','AREA',(q.x,q.y,z+5.0),110,(1,.73,.40),(q.x,q.y,z),.5)
            continue
        tube('Street lamp curved post',[(q.x,q.y,z),(q.x,q.y,z+4.7),(q.x+.14,q.y,z+5.15),(q.x+.65,q.y,z+5.42),(q.x+1.05,q.y,z+5.45)],.052,steel)
        box('Luminaire body',(q.x+1.08,q.y,z+5.44),(.62,.20,.12),steel)
        box('Luminaire diffuser',(q.x+1.08,q.y,z+5.35),(.50,.16,.055),bulb)
        if i<9: light('Street practical','AREA',(q.x+1.08,q.y,z+5.28),110,(1,.73,.40),(q.x+1.08,q.y,z),.5)
    q=path(15,-4.75); line('Traffic warning pole',q,q+Vector((0,0,2.20)),.045,steel)
    sign=empty('Road warning triangle',q+Vector((0,.05,2.18)))
    red=mat('Weathered road red',(.58,.065,.035),.5)
    v=[(-.36,0,-.28),(.36,0,-.28),(0,0,.35)]
    me=bpy.data.meshes.new('Traffic warning sign'); me.from_pydata(v,[],[(0,1,2)]); o=bpy.data.objects.new('Traffic warning enamel',me); S.collection.objects.link(o); o.parent=sign; me.materials.append(ink); o.modifiers.new('Metal thickness','SOLIDIFY').thickness=.012
    tube('Triangle border',[(-.32,.014,-.25),(.32,.014,-.25),(0,.014,.30)],.023,red,sign,True)
    tube('Curve road pictogram',[(-.06,.021,-.14),(-.06,.021,-.005),(.08,.021,.09),(.08,.021,.18)],.024,black,sign)
    # Dense, believable street: eight-species tree line, understorey, deadwood, rocks,
    # drains, poles with catenary cables, benches/bins/signs and ten distinct vehicles.
    import environment_scene
    street_meshes={}
    def load_mesh(key):
        if key not in street_meshes:
            prepared=CACHE/key/'review.blend'
            if not prepared.exists():
                raise RuntimeError('Prepared district mesh missing from cache: '+key)
            with bpy.data.libraries.load(str(prepared),link=False) as (src,dst):
                dst.meshes=list(src.meshes)
            street_meshes[key]=dst.meshes[0]
        return street_meshes[key]
    def street_z(x,y):
        station=-y
        return h(station) if abs(x-cx(station))<=6.2 else terrain_height(x,y)
    def street_frame(station):
        t=tangent(station)
        return (tuple(path(station)),(-t.y,t.x,0.))
    density=environment_scene.build(dict(
        bpy=bpy,S=S,empty=empty,box=box,cylinder=cylinder,sphere=sphere,tube=tube,line=line,
        mat=mat,poly_scan=poly_scan,load_mesh=load_mesh,Vector=Vector,pi=pi,random=random,
        seed=103,frame=street_frame,ground=terrain_height,street_z=street_z,tangent=tangent,start=-35.0,
        end=300.0,road_half=5.9,occupied=occupied,surface=surface))
    S['tlb_density']=json.dumps(dict(density,surfaces=sorted(
        {m['tlb_surface'] for m in surface_cache.values() if m.get('tlb_surface')})))
    if A.unity:
        # Blue-hour hillside district. Keep overlooks between staggered shop terraces.
        # Local X follows the shopfront, -Y faces the road. Foundation absorbs grade.
        inventory=json.loads((CACHE.parent/'district.json').read_text())
        zones={}
        for k,data in inventory.items():
            zones.setdefault(data['zone'],[]).append(k)
        zones.pop('room')
        for i,k in enumerate(zones.pop('bahce')):
            # The short specimens used to sit behind the opaque retaining wall.
            # Keep them on the soil shoulder, clear of the asphalt and wall cap.
            station=23.4 if i==0 else 6+i*4.61
            verge=1 if i==0 else i%3
            q=path(station,[4.88,4.89,-7.31][verge])
            q.z-=[.045,.044,.21][verge]
            limit=[1.04,.94,1.86][verge]
            place_scan(k,q,(limit,limit,2.7),.21*sin(i)+pi/2)
        for i,k in enumerate(zones.pop('sokak')):
            if k=='covered_car':
                q=path(210,6.45);q.z-=.17
                place_scan(k,q,(2,4.6,1.6),.04)
            elif k=='water_manhole_cover':
                q=path(217,-2.9);q.z+=.004
                place_scan(k,q,(.69,.69,.055))
            else:
                q=path(9+i*11,-5.32);q.z+=.10
                place_scan(k,q,(1.46,.57,1.75),pi/2)
        names={'dekor':'KONAK  •  MOBİLYA','mefrusat':'AHŞAP ATÖLYESİ','antika':'ESKİCİ',
               'tamir':'TAMİR','oto':'OTO SERVİS','ziraat':'TARIM MARKET','elektronik':'RADYO  •  TV',
               'temizlik':'NALBUR','lokanta':'ÇAY EVİ','manav':'SEBZE  •  MEYVE','vitrin':'BİT PAZARI',
               'zanaat':'EL SANATLARI','hirdavat':'HIRDAVAT','kirtasiye':'KIRTASİYE','firin':'FIRIN'}
        paint=[mat('Faded canvas '+str(i),c,.83) for i,c in enumerate([(.18,.042,.032),(.046,.115,.095),(.09,.106,.15)])]
        for i,(zone,stock) in enumerate(zones.items()):
            station=34+190*i/max(1,len(zones)-1)
            q=path(station,-10.6-.54*sin(i*4.1))
            q.z+=.46
            unit=empty('Çarşı / '+zone,q)
            unit.rotation_euler.z=pi/2+math.atan2(tangent(station).x,-tangent(station).y)
            canvas=paint[i%3]
            width=(9.8,11.4,10.6)[i%3]
            box('Stepped masonry footing',(0,.5,-.89),(width,6.4,1.78),stone,unit)
            box('Worn paving terrace',(0,.5,-.08),(width+.09,6.46,.16),concrete,unit)
            shop_wall=surface('brick' if i%4==2 else 'plaster-concrete',i*2,(1.1,1.1,1),(.88,.86,.82),'Shopfront %d masonry'%i)
            box('Shop rear wall',(0,3.41,1.62),(width,.58,3.24),shop_wall,unit)
            for side in (-1,1):
                box('Shop party wall',(side*(width/2-.14),1,1.61),(.28,4.35,3.22),shop_wall,unit)
                cylinder('Arcade column',(side*(width/2-.25),-2.05,1.54),.068,3.08,steel,unit,verts=12)
                box('Painted jamb',(side*2,3.07,1.38),(3.4,.09,2.22),woodDark,unit)
                for n in range(3):
                    box('Window pane',(side*2+n-1,3,1.51),(.94,.07,1.65),lit if (i+n)%6==0 else window,unit)
            box('Deep eaves',(0,.65,3.26),(width+.16,6.13,.26),surface('roofing',i,(.9,.9,.9),None,'Shopfront %d eaves'%i),unit)
            box('Sloped fabric canopy',(0,-1.68,2.95),(width,2.06,.064),canvas,unit,rot=(.21,0,0))
            box('Canvas hem',(0,-2.675,2.63),(width,.05,.24),canvas,unit)
            box('Fascia',(0,-2.45,3.12),(width,.11,.58),woodDark,unit)
            text('Shop lettering',names[zone],(0,-2.516,3.14),.49,paper,unit)
            if i%3==1:
                home=house('Upper residence',q+Vector((0,0,3.4)),width-.12,5.5,2,i%5,upper=True)
                home.rotation_euler.z=unit.rotation_euler.z
            # Separate low counter objects from full-height furniture. Rows face the street.
            rows={}
            for k in stock:
                rows.setdefault(inventory[k]['display'],[]).append(k)
            row=0
            for display in ('counter','floor'):
                items=rows.get(display,[])
                capacity=17 if display=='counter' else 6
                count=math.ceil(len(items)/capacity)
                for j in range(count):
                    section=items[j::count]
                    depth=-1.94+row*1.33
                    span=width-1.30
                    height=.86 if display=='counter' else 0
                    if height:
                        span=min(span,max(1.4,len(section)*.57))
                        box('Market counter',(0,depth,.43),(span,.87,.86),wood,unit)
                    pitch=span/len(section)
                    for n,k in enumerate(section):
                        place_scan(k,((n+.5)*pitch-span*.5,depth,height),
                               (pitch*.89,.77 if height else 1.18,1.32 if height else 2.34),.023*sin(n+i),unit)
                    row+=1
            assert row<=4,zone
        stock_skus=set(inventory)-{k for k,v in inventory.items() if v['zone']=='room'}
        missing=sorted(stock_skus-placed_skus)
        if missing:
            raise ValueError('Incomplete district placement, %d unplaced: %s'
                             % (len(missing),' '.join(missing)))
    if not A.unity:
        # Monumental academy entrance. Match the actual gameplay portal proportions, not a small plaque.
        gatepos=path(275,-1.65); gz=gatepos.z
        gate=empty('Harput closed facility gate',gatepos)
        for side in (-1,1):
            for x,w,height in [(side*4.95,1.35,5.2),(side*12.55,1.04,4.96)]:
                box('Gate masonry pier',(x,0,height*.5),(w,1.25,height),plaster,gate,bevel=.025)
                box('Pier stone cap',(x,0,height+.12),(w+.37,1.55,.30),stone,gate,bevel=.018)
                box('Pier rusticated plinth',(x,0,.22),(w+.3,1.55,.44),stone,gate,bevel=.02)
                for i in range(1,6):box('Masonry pier joint',(x,.64,i*.78),(w,.03,.035),stone,gate)
            for z in (.21,1.20,2.77): box('Closed gate horizontal rail',(side*2.12,0,z),(4.19,.16,.16),steel,gate)
            for i in range(19):
                x=side*(.10+i*.224)
                box('Vertical closed gate bars',(x,0,1.65),(.065,.10,3.25),steel,gate,bevel=.006)
                diamond=box('Pointed forged finial',(x,0,3.31),(.15,.11,.15),steel,gate,bevel=.007)
                diamond.rotation_euler.y=pi/4
            box('Gate lower armor',(side*2.12,0,.53),(4.19,.11,.50),steel,gate,bevel=.012)
            box('Facility boundary wall',(side*9.73,0,1.71),(10.95,.50,3.42),plaster,gate)
        for side in (-1,1):
            for i in range(6):
                q=path(252+i*3.9,-1.65+side*15.35)
                box('Approach retaining masonry',q+Vector((0,0,1.05)),(.65,4.04,2.10),stone,bevel=.018)
                box('Approach retaining coping',q+Vector((0,0,2.14)),(.88,4.04,.14),stone,bevel=.014)
                box('Approach retaining buttress',q+Vector((-side*.32,0,.97)),(.45,.60,1.94),plaster,bevel=.015)
        box('Monumental weathered lintel',(0,0,5.37),(27.4,1.08,1.04),plaster,gate,bevel=.028)
        box('Letter mounting rail',(0,.62,5.85),(26.3,.18,.18),steel,gate,bevel=.012)
        signmetal=mat('Oxidized raised academy lettering',(.53,.47,.34),.43,.74,23)
        # Every glyph uses the very same actual beveled mesh and scale as Unity's interactive gate.
        catalog=json.loads((Path(__file__).resolve().parent/'academy_glyphs.json').read_text())
        glyphs={g['letter']:g for g in catalog['glyphs']}
        def academy_letter(ch,label,loc,rot,parent=None):
            g=glyphs[ch]
            vs=[(v['x']*1.86,v['y']*1.86,-v['z']*1.86) for v in g['vertices']]
            fs=[(g['triangles'][i],g['triangles'][i+2],g['triangles'][i+1]) for i in range(0,len(g['triangles']),3)]
            me=bpy.data.meshes.new(label);me.from_pydata(vs,[],fs);me.update()
            o=bpy.data.objects.new(label,me);S.collection.objects.link(o);o.parent=parent;o.location=loc;o.rotation_euler=rot;me.materials.append(signmetal)
            return o
        title='HARPUT AKADEMİ'
        for i,ch in enumerate(title):
            if ch==' ':continue
            xx=-(i-(len(title)-1)*.5)*1.96
            if i==4 or i==len(title)-1:
                box('Broken letter attachment',(xx,.8,5.94),(.30,.18,.20),steel,gate,bevel=.01)
                box('Sheared mounting bolt',(xx,.83,6.1),(.075,.14,.075),brass,gate)
            else:
                academy_letter(ch,'Mounted glyph '+str(i)+'_'+ch,(xx,.75,5.86),(pi/2,0,pi),gate)
        for ch,station,tire,spin in [('U',258.75,.96,.27),('İ',262.25,-.96,-.40)]:
            p=path(station,-1.65+tire)
            o=academy_letter(ch,'Fallen '+ch,p,(0,0,spin))
            bpy.context.view_layer.update()
            coords=[o.matrix_world@v.co for v in o.data.vertices]
            center_x=(min(v.x for v in coords)+max(v.x for v in coords))*.5
            center_y=(min(v.y for v in coords)+max(v.y for v in coords))*.5
            bottom=min(v.z for v in coords)
            o.location+=Vector((p.x-center_x,p.y-center_y,p.z+.013-bottom))
        # Wider detailed facade, actual existing steel entrance and deep window surrounds.
        facade=Vector((gatepos.x,gatepos.y-25,gz))
        box('Facility facade',facade+Vector((0,-.8,3.4)),(30,1.6,6.8),plaster)
        box('Facility stone plinth',facade+Vector((0,.10,.39)),(30,.26,.78),stone,bevel=.016)
        box('Facility upper cornice',facade+Vector((0,.02,6.66)),(30.6,.75,.28),stone,bevel=.02)
        box('Facility rain-darkened parapet',facade+Vector((0,-.40,7.12)),(30.45,.55,.66),plaster,bevel=.015)
        box('Facility entrance projecting lintel',facade+Vector((0,.48,2.77)),(4.7,1.20,.30),stone,bevel=.02)
        fit(OPEN/'Facility/school_steel_entry/school_steel_entry.fbx','Existing facility steel entrance',facade+Vector((0,.13,0)),(2.04,.30,2.32),pi,steel)
        for x in [-12,-8,-4,4,8,12]:
            for z in [1.85,4.65]:
                box('Facility window stone surround',facade+Vector((x,.06,z)),(2.12,.22,1.62),stone)
                box('Facility dark glass',facade+Vector((x,.19,z)),(1.90,.03,1.40),window)
                box('Facility weathered sill',facade+Vector((x,.29,z-.86)),(2.30,.47,.13),stone,bevel=.012)
                for dx in [-.6,0,.6]: box('Facility glazing muntin',facade+Vector((x+dx,.22,z)),(.04,.08,1.4),woodDark,bevel=.004)
                box('Facility horizontal window rail',facade+Vector((x,.23,z-.19)),(1.90,.06,.055),woodDark)
        for x in [-14,-10,-6,-2.2,2.2,6,10,14]:
            box('Facade projecting vertical pilaster',facade+Vector((x,.17,3.45)),(.30,.30,5.75),stone,bevel=.014)
        roof=box('Facility shallow flat roof',facade+Vector((0,-6.0,6.84)),(30.5,12,.28),stone,bevel=.014)
        # The wall electrical box is visible from the car and operates in the Unity scene.
        box('Gate electrical enclosure',(-6.24,.77,1.42),(.83,.22,.88),steel,gate,bevel=.025)
        box('Gate wall conduit',(-6.24,.69,2.63),(.12,.12,1.6),steel,gate,bevel=.012)
        cinematic_camera=S.camera
        detail=camera('QA sign close-up only',gatepos+Vector((0,24,5.1)),gatepos+Vector((0,0,4.5)),27)
        fallen_center=path(260.5,-1.65)
        detail2=camera('QA fallen letters only',fallen_center+Vector((.0,1.5,11.4)),fallen_center,29)
        S.camera=cinematic_camera
    # Real photographic overcast evening sky, verified CC0 source HDRI.
    world=S.world.node_tree;tc=world.nodes.new('ShaderNodeTexCoord');mapping=world.nodes.new('ShaderNodeMapping')
    world.links.new(tc.outputs['Normal'],mapping.inputs[0])
    mapping.inputs['Rotation'].default_value[2]=math.radians(118)
    env=world.nodes.new('ShaderNodeTexEnvironment');env.image=bpy.data.images.load(real(CACHE/'evening_road_01_puresky'/'evening_road_01_puresky_2k.hdr'),check_existing=True)
    world.links.new(mapping.outputs[0],env.inputs['Vector']);world.links.new(env.outputs['Color'],bg.inputs['Color']);bg.inputs[1].default_value=.78
    sun=light('Diffuse low evening direction','SUN',(-15,-120,80),.55,(1,.82,.64),(-30,-160,0),1);sun.data.angle=math.radians(19)

if __name__=='__main__':
    if A.shot=='room': desk_room()
    else: drive()
    finish()
