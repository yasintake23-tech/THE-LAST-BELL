"""THE LAST BELL offline opening. Blender 4.3+, real repository FBXs and textures.
Run from the repository: blender -b -t 8 -P Tools/Cinematics/build_opening.py -- --shot room --out /tmp/tlb --frames 1,390,690
Use --animation for all frames; --reduced-flash produces the alternate room master.
The shot is a production candidate, not a claim of reference-equivalent art.
"""
import argparse, math, random, sys
from pathlib import Path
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
P.add_argument('--details',action='store_true',help='Render the two sign inspection cameras as well')
P.add_argument('--device',choices=['CPU','CUDA','OPTIX','HIP','METAL','ONEAPI'],default='CPU')
P.add_argument('--no-denoise',action='store_true',help='For Blender builds compiled without OpenImageDenoise')
A=P.parse_args(sys.argv[sys.argv.index('--')+1:])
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
    if not path.is_file() or path.stat().st_size<150 and path.read_bytes().startswith(b'version https://git-lfs'):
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
        b=o.modifiers.new('Worn edge radius','BEVEL'); b.width=bevel; b.segments=2; b.limit_method='ANGLE'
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
    before=set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=real(path),use_image_search=False)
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
    # Poly Haven models have their actual UVs and packed ARM maps.
    diff=next(path.glob('*_diff*.*'),None)
    if diff and diff.suffix=='.meta': diff=next((x for x in path.glob('*_diff*.*') if x.suffix!='.meta'),None)
    normal=next((x for x in path.glob('*_nor_gl*.*') if x.suffix!='.meta'),None)
    arm=next((x for x in path.glob('*_arm*.*') if x.suffix!='.meta'),None)
    m=scanned(n+' source PBR',diff,normal,arm=arm) if diff else None
    return fit(f,n,loc,dim,yaw,m)[0]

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

def fingers(rig,side,curl):
    for dig in ['Index','Middle','Ring','Pinky']:
        for j in (1,2,3):
            b=rig.pose.bones.get(side+'Hand'+dig+str(j))
            if b:
                b.rotation_mode='QUATERNION'; b.rotation_quaternion=Quaternion((1,0,0),(-1 if side=='Left' else 1)*curl*(.7 if j==1 else 1))

def marker(name,sec): S.timeline_markers.new(name,frame=round(sec*30)+1)

wood=mat('Aged walnut, grain and edge wear',(.19,.084,.036),.42,0,7,(.32,18,12))
woodDark=mat('Dark varnish',(.065,.033,.019),.36,0,9,(.25,12,7))
steel=mat('Oxidized dark steel',(.11,.13,.13),.48,.68,10)
brass=mat('Oxidized brass',(.36,.20,.065),.31,.83,14)
black=mat('Bakelite',(.022,.021,.018),.28,0,38)
leather=mat('Worn leather',(.046,.036,.029),.39,0,48)
paper=mat('Yellowed paper',(.62,.51,.34),.8,0,30)
ink=mat('Ivory lettering',(.76,.69,.52),.55)
cloth=mat('Coarse wool',(.052,.045,.038),.88,0,55)
plaster=scanned('Aged cracked plaster',OPEN/'Cracked_Wall_2k_Color.jpg',OPEN/'Cracked_Wall_2k_nor_gl.jpg',tile=(.65,.65,.65),roughness=.81)
lower=mat('Deteriorated blue-green lower wall',(.075,.12,.12),.84,0,4)
floor_mats=[mat('Walnut parquet tone '+str(i),(.12+i*.017,.068+i*.008,.038+i*.004),.33,0,8,(.18,18,12)) for i in range(5)]
glass=mat('Wet glass transmission',(.9,.95,1),.08)
gp=glass.node_tree.nodes.get('Principled BSDF'); gp.inputs['Transmission Weight'].default_value=1; gp.inputs['IOR'].default_value=1.45

def desk_room():
    # Reference coordinates: foreground desk at left, rear wall window at right, door to left, archive right.
    box('Floor structural slab',(0,0,-.112),(5.9,5.9,.20),woodDark,bevel=0)
    # True herringbone tessellation: grid cells alternate a run of four long boards
    # horizontally then vertically. A diagonal rotation gives the reference chevron.
    w=.13; n=4
    for j in range(-40,40):
        for i in range(-40,40):
            k=(i+j)%(2*n)
            if k not in (0,n): continue
            u=(i+(n/2 if k==0 else .5))*w; v=(j+(.5 if k==0 else n/2))*w
            x=(u-v)/math.sqrt(2); y=(u+v)/math.sqrt(2)
            if abs(x)>2.85 or abs(y)>2.85: continue
            ang=pi/4 if k==0 else 3*pi/4
            box('Parquet stave',(x,y,-.016),(n*w-.004,w-.004,.032),random.choice(floor_mats),bevel=.002,rot=(0,0,ang))
    box('Ceiling',(0,0,3.15),(6,6,.18),plaster,bevel=0)
    for x in (-2.95,2.95):
        box('Side plaster wall',(x,0,1.55),(.18,6,3.1),plaster,bevel=0)
        box('Lower painted wall',(x+(.097 if x<0 else -.097),0,.56),(.012,6,1.10),lower,bevel=0)
    box('Front enclosed wall',(0,-2.95,1.55),(6,.18,3.1),plaster,bevel=0)
    # Back wall physical aperture: window right two-thirds, exposed plaster and door left.
    box('Back wall left',(-1.93,2.95,1.55),(2.12,.18,3.1),plaster,bevel=0)
    box('Back wall window sill wall',(.97,2.95,.42),(3.84,.18,.84),plaster,bevel=0)
    box('Back wall header',(.97,2.95,2.97),(3.84,.18,.26),plaster,bevel=0)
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
    asset(MODELS,'wall_clock','Analog wall clock',(-1.42,2.74,2.28),(.35,.075,.35))
    # Four drawer filing cabinet plus independent handles and label plates.
    cabinet=(-.72,2.37); box('Filing enclosure',(cabinet[0],cabinet[1],.89),(.57,.61,1.78),steel)
    for i in range(4):
        z=.24+i*.43; box('Individual filing drawer',(cabinet[0],2.04,z),(.53,.055,.405),steel)
        box('Brass label frame',(cabinet[0],2.001,z+.10),(.115,.02,.058),brass); box('Paper label',(cabinet[0],1.989,z+.10),(.092,.014,.038),paper)
        tube('Drawer pull',[(cabinet[0]-.09,2.006,z),(cabinet[0]-.08,1.96,z),(cabinet[0]+.08,1.96,z),(cabinet[0]+.09,2.006,z)],.014,steel)
    cylinder('Plant pot',(-.73,2.37,1.92),.18,.26,mat('Wet terracotta',(.19,.09,.054),.72,0,15))
    asset(MODELS,'fern_02','Existing foliage',(-.73,2.37,2.04),(.61,.60,.52))
    # Wooden window frame, twelve distinct panes. Actual wet glass and modeled droplets.
    fr=woodDark; x0=-.37; x1=2.73; z0=.92; z1=2.81
    box('Deep stone sill',((x0+x1)/2,2.77,z0-.02),(x1-x0+.16,.36,.11),plaster)
    for x in [x0,x0+(x1-x0)/3,x0+2*(x1-x0)/3,x1]:
        box('Window mullion',(x,2.80,(z0+z1)/2),(.075,.17,z1-z0+.12),fr)
    for z in [z0,z0+.65,z0+1.3,z1]:
        box('Window transom',((x0+x1)/2,2.80,z),(x1-x0+.1,.17,.071),fr)
    frost=mat('Condensed window, uneven frosted wet glass',(.42,.54,.67),.43,0,32,(3,1,.22))
    fp=frost.node_tree.nodes.get('Principled BSDF'); fp.inputs['Transmission Weight'].default_value=0; fp.inputs['IOR'].default_value=1.45; fp.inputs['Coat Weight'].default_value=.35; fp.inputs['Coat Roughness'].default_value=.48; fp.inputs['Emission Color'].default_value=(.035,.095,.20,1); fp.inputs['Emission Strength'].default_value=.22
    # Thick condensation scatters nearly all exterior details. Radial glow suggests weather behind it.
    nt=frost.node_tree; geo=nt.nodes.new('ShaderNodeNewGeometry'); dist=nt.nodes.new('ShaderNodeVectorMath'); dist.operation='DISTANCE'; dist.inputs[1].default_value=(1.76,2.855,2.13); nt.links.new(geo.outputs['Position'],dist.inputs[0]); ramp=nt.nodes.new('ShaderNodeValToRGB'); ramp.color_ramp.elements[0].position=.02; ramp.color_ramp.elements[0].color=(.24,.44,.76,1); ramp.color_ramp.elements[1].position=.9; ramp.color_ramp.elements[1].color=(.016,.043,.086,1); nt.links.new(dist.outputs['Value'],ramp.inputs[0]); nt.links.new(ramp.outputs['Color'],fp.inputs['Emission Color'])
    for i in range(3):
        for j in range(3):
            xa=x0+i*(x1-x0)/3; xb=x0+(i+1)*(x1-x0)/3; za=[z0,z0+.65,z0+1.3,z1][j]; zb=[z0,z0+.65,z0+1.3,z1][j+1]
            box('Frosted glazing',((xa+xb)/2,2.855,(za+zb)/2),(xb-xa-.07,.012,zb-za-.067),frost,bevel=0)
    # Behind the frosted window are diffuse luminous surfaces, not a blue screen.
    outdoors=mat('Overcast exterior behind thick condensation',(.075,.17,.31),.85,0,7,emit=.24)
    box('Exterior occlusion backdrop',(1.18,3.53,1.92),(4.4,.14,3.2),outdoors,bevel=0)
    droplet=mat('Water droplets on glazing',(.47,.63,.82),.14,.15,14)
    # Merged ribbon mesh for 1,900 wet trails; varied width/length to mimic condensation.
    v=[]; f=[]
    for i in range(1900):
        x=random.uniform(x0+.05,x1-.05); z=random.uniform(z0+.04,z1-.04); w=random.uniform(.001,.004); h=random.uniform(.012,.13)
        if any(abs(x-q)<.045 for q in [x0+(x1-x0)/3,x0+2*(x1-x0)/3]) or any(abs(z-q)<.05 for q in [z0+.65,z0+1.3]):continue
        k=len(v); v.extend([(x-w,2.841,z),(x+w,2.841,z),(x+w*.35,2.841,max(z0+.035,z-h)),(x-w*.35,2.841,max(z0+.035,z-h))]); f.append((k,k+1,k+2,k+3))
    me=bpy.data.meshes.new('Condensation droplet film'); me.from_pydata(v,[],f); o=bpy.data.objects.new('Window rain runoff',me); S.collection.objects.link(o); me.materials.append(droplet)
    windowLight=light('Cool storm bounce','AREA',(1.2,2.62,1.95),115,(.39,.62,1),(-.15,-.4,.8),2.65)
    light('Exterior cold silhouette','AREA',(1.1,3.35,2.5),65,(.47,.68,1),(1.1,2.5,1.5),2.5)
    for t,e in [(0,115),(21,115),(21.8,172 if not A.reduced_flash else 115),(22.7,115),(36,115)]:
        windowLight.data.energy=e; windowLight.data.keyframe_insert('energy',frame=round(t*30)+1)
    assetpath=AS/'Environment/Original/Props/Radiator_CastIron.fbx'
    fit(assetpath,'Cast iron radiator under window',(1.15,2.61,.06),(1.55,.26,.64),0,steel)
    tube('Radiator copper pipe',[(1.85,2.52,.25),(2.19,2.52,.25),(2.19,2.75,.25),(2.76,2.75,.25)],.018,steel)
    # Right bookshelf with fitted shelf back, individual book spines and binder rings.
    shelf=empty('Archive shelving',(2.58,1.65,0)); shelf.rotation_euler.z=-pi/2
    box('Shelf back',(0,.20,1.40),(1.95,.055,2.78),woodDark,shelf)
    for x in (-.99,.99): box('Tall bookshelf side',(x,0,1.40),(.065,.49,2.78),woodDark,shelf)
    for z in (.07,.65,1.19,1.73,2.27,2.77): box('Shelf plank',(0,0,z),(2.0,.53,.055),wood,shelf)
    covers=[mat('Archive book cover '+str(i),c,.75,0,24) for i,c in enumerate([(.11,.12,.10),(.17,.06,.036),(.18,.15,.10),(.06,.10,.15),(.27,.23,.17)])]
    for z in (.68,1.22,1.76,2.30):
        x=-.92
        while x<.86:
            w=random.uniform(.055,.12); h=random.uniform(.25,.44); cm=random.choice(covers)
            box('Archival volume',(x+w/2,-.035,z+h/2),(w-.006,.36,h),cm,shelf,bevel=.006)
            box('Spine label',(x+w/2,-.221,z+h*.61),(w*.67,.007,.065),paper,shelf,bevel=.001)
            x+=w+.014
    for x in [-.5,.5]: box('Lower cupboard door',(x,-.28,.35),(.91,.047,.5),woodDark,shelf)
    desk=empty('Heavy desk',(-.88,.18,0))
    box('Solid walnut desktop',(0,0,.79),(2.16,1.16,.105),wood,desk,bevel=.034)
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
    for i in range(3): book('Stacked archival ledger',-1.72,.20,.85+i*.067,.39,.31,.065,covers[i])
    for i in range(3): book('Old documents',-1.38,.53,.85+i*.039,.34,.25,.036,covers[(i+2)%5])
    book('Notebook',-.62,-.21,.85,.34,.24,.035,covers[0])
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
    light('Desk lamp amber pool','AREA',(shadecenter[0],shadecenter[1],1.39),62,(1,.62,.26),(-1.0,.20,.83),.16)
    light('Warm desk bounce','AREA',(-1.30,-.25,1.05),11,(1,.64,.39),(-.4,.1,1.25),.58)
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
    # Chair with backrest, armrests, upholstery and support rail.
    chair=empty('Upholstered wooden armchair',(-.43,-.70,0));
    box('Leather seat cushion',(0,0,.47),(.54,.51,.12),leather,chair,bevel=.048)
    box('Seat timber frame',(0,0,.385),(.58,.55,.075),woodDark,chair)
    for x in (-.23,.23):
        for y in (-.21,.21):
            line('Tapered chair leg',(x*1.1,y*1.1,.02),(x,y,.41),.031,woodDark,chair)
        tube('Carved armrest',[(x,.18,.65),(x,-.12,.70),(x,-.28,.77),(x,-.23,1.03)],.033,woodDark,chair)
        line('Arm support',(x,.19,.42),(x,.18,.65),.025,woodDark,chair)
    box('Leather back cushion',(0,-.28,.84),(.51,.10,.48),leather,chair,bevel=.055,rot=(.11,0,0))
    tube('Curved wooden top rail',[(-.27,-.30,1.08),(-.12,-.32,1.12),(.12,-.32,1.12),(.27,-.30,1.08)],.036,woodDark,chair)
    # Actual character, 1.8m rig. Keyed body, two-bone hand/leg targets and finger curls.
    root,rig,objs=actor((-.43,-.66,-.42),pi)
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
        lean=.045*sin(t*.9)+(.055 if 19<t<28 else 0)
        for bname in ['Spine','Spine1','Spine2']:
            b=rig.pose.bones[bname]; b.rotation_mode='QUATERNION'; b.rotation_quaternion=Quaternion((1,0,0),.022*sin(t*1.7)+lean*.36)
        h=rig.pose.bones['Head']; h.rotation_mode='QUATERNION'; h.rotation_quaternion=Quaternion((1,0,0),.035*sin(t*1.2)+(.075 if 12<t<16 else 0))
        for side,sgn in [('Left',-1),('Right',1)]:
            limb(rig,side,'leg',(-.43+sgn*.15,-.19,.09),(-.43+sgn*.18,-.04,.43))
            aim(rig,side+'Foot',(-.43+sgn*.15,.01,.055))
        # Right hand reaches and carries the receiver, other hand supported on desk edge.
        grip=(rp.x+.045,rp.y-.04,rp.z+.015)
        if t<2 or t>31: grip=(-.21,-.18,.93)
        limb(rig,'Right','arm',grip,(-.08,-.57,.83))
        aim(rig,'RightHand',rp+Vector((-.015,.015,.055)) if 3<t<30 else (-.18,.03,.85))
        fingers(rig,'Right',.44 if 3<t<30 else .15)
        left=(-.70,-.29+.025*sin(t*.8),.87)
        limb(rig,'Left','arm',left,(-.83,-.61,.74)); aim(rig,'LeftHand',(-.68,-.13,.85)); fingers(rig,'Left',.18+(.11 if 20<t<27 else 0))
        pose_keys(rig,frame)
        # Cord from case side to receiver, drooping in centre.
        start=Vector((-.23,-.27,.91)); end=rp+Vector((-.065,0,-.035))
        for i,p in enumerate(cord.data.splines[0].points):
            u=i/240; v=start.lerp(end,u); v.z-=.12*sin(pi*u); v.x+=.014*cos(u*34*2*pi); v.y+=.014*sin(u*34*2*pi); p.co=(*v,1); p.keyframe_insert('co',frame=frame)
    for name,t in [('ROOM_START',0),('PHONE_REACH',2),('LINE_1_IN',8),('LINE_1_OUT',11),('LINE_2_IN',14),('LINE_2_OUT',18),('LINE_3_IN',22),('LINE_3_OUT',25),('RECEIVER_DOWN',30),('FADE_OUT',34)]: marker(name,t)
    # Source character performance is visible in an unmoving, diagonal rear camera.
    camera('Locked room camera',(1.05,-2.67,1.59),(.00,1.30,1.29),25)
    S.world.node_tree.nodes.get('Background').inputs[1].default_value=.10

def finish():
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
    asphalt=scanned('Wet asphalt scan',OPEN/'Asphalt025C_1K-JPG_Color.jpg',OPEN/'Asphalt025C_1K-JPG_NormalGL.jpg',OPEN/'Asphalt025C_1K-JPG_Roughness.jpg',tile=(.65,.65,.65))
    nt=asphalt.node_tree
    p=nt.nodes.get('Principled BSDF'); p.inputs['Coat Weight'].default_value=.55; p.inputs['Coat Roughness'].default_value=.16
    ground=mat('Wet grass and loam',(.11,.13,.065),.78,0,5)
    mud=mat('Waterlogged irregular mud',(.078,.052,.036),.24,0,12)
    stone=mat('Weathered retaining stone',(.25,.25,.22),.73,0,7)
    concrete=mat('Worn sidewalk concrete',(.37,.34,.29),.55,0,15)
    marking=mat('Worn road paint',(.67,.66,.56),.58,0,30)
    roofs=[mat('Roof tiles '+str(i),c,.75,0,15,(9,1,2)) for i,c in enumerate([(.20,.08,.053),(.14,.15,.15),(.27,.14,.10)])]
    walls=[mat('Weathered facade '+str(i),c,.78,0,7) for i,c in enumerate([(.40,.35,.28),(.48,.45,.38),(.33,.32,.28),(.40,.38,.33),(.34,.29,.23)])]
    window=mat('Smoky residential glass',(.07,.10,.12),.20,.34)
    lit=mat('Warm residential window',(.72,.40,.14),.4,0,emit=1.4)
    trim=mat('Window painted trim',(.30,.27,.22),.6,0,9)
    foliage=[mat('Autumn leaf '+str(i),c,.85) for i,c in enumerate([(.12,.21,.055),(.19,.25,.075),(.31,.25,.06),(.23,.16,.052)])]
    bark=mat('Tree bark',(.12,.084,.047),.89,0,18,(3,3,.3))
    def path_y(s): return -s
    def cx(s): return -24*(1-cos(min(s,210)/210*pi/2)) + 7*sin(min(s,250)/250*pi)
    def h(s): return 8.0-7.7*sin(min(s,255)/255*pi/2)
    def path(s,offset=0): return Vector((cx(s)+offset,path_y(s),h(s)))
    def tangent(s):
        v=path(s+.1)-path(s-.1); return v.normalized()
    def road_strip(name,a,b,matr,delta=.0,step=2):
        vertices=[]; faces=[]
        for i,s in enumerate(range(-35,301,step)):
            for x in (a,b): vertices.append((cx(s)+x,-s,h(s)+delta))
            if i: k=i*2; faces.append((k-2,k-1,k+1,k))
        mesh=bpy.data.meshes.new(name); mesh.from_pydata(vertices,[],faces); mesh.update(); ob=bpy.data.objects.new(name,mesh); S.collection.objects.link(ob); mesh.materials.append(matr); return ob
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
    remaining=set(bm.verts); remove=[]; count=0
    while remaining:
        seed=remaining.pop(); island=[seed]; todo=[seed]
        while todo:
            v=todo.pop()
            for edge in v.link_edges:
                n=edge.other_vert(v)
                if n in remaining: remaining.remove(n); island.append(n); todo.append(n)
        if len(island)<20: continue
        coords=[transform @ v.co for v in island]
        if all(.18<=v.x<=.62 and -1.05<=v.y<=-.68 and .82<=v.z<=1.15 for v in coords):
            remove.extend(island); count+=1
    if count!=2:
        bm.free(); raise RuntimeError(f'Expected two source steering islands, found {count}; inspect revised sedan asset')
    bmesh.ops.delete(bm,geom=remove,context='VERTS'); bm.to_mesh(old_wheel.data); bm.free()
    old_wheel.data.update()
    dash=mat('Textured black dashboard vinyl',(.033,.030,.026),.52,0,65)
    dash2=mat('Dashboard edge worn material',(.065,.060,.052),.46,0,38)
    # World camera forward -Y, driver sits on car's left (+X).
    box('Dashboard sculpted padded top',(0,-.92,.91),(1.43,.46,.13),dash,car,bevel=.055)
    box('Instrument panel housing',(.37,-.75,.84),(.58,.13,.30),dash2,car,bevel=.055)
    box('Instrument fascia',(.37,-.67,.84),(.54,.028,.255),black,car,bevel=.03)
    speed=empty('Analogue speedometer',(.38,-.638,.88),car)
    for name,x,r in [('Fuel',.60,.058),('Speedometer',.38,.101),('Clock',.16,.064)]:
        loc=(x,-.635,.875); cylinder(name+' gauge bezel',loc,r,.015,steel,car,rot=(pi/2,0,0))
        cylinder(name+' gauge dial',(x,-.623,.875),r*.90,.012,black,car,rot=(pi/2,0,0))
        for i in range(27 if name=='Speedometer' else 13):
            ang=(-140+i*(280/(26 if name=='Speedometer' else 12)))*pi/180
            v=Vector((sin(ang),0,cos(ang))); center=Vector((x,-.613,.875))
            line('Analogue tick',center+v*r*.73,center+v*r*.84,.0014,ink,car)
        if name=='Speedometer':
            for i in range(7):
                ang=(-120+i*40)*pi/180
                text('Speed numeral',str(i*30),(x+sin(ang)*r*.61,-.61,.875+cos(ang)*r*.61),.017,ink,car,(pi/2,0,pi),.0001)
    needle=empty('Speed needle pivot',(.38,-.603,.875),car)
    line('Speedometer red needle',(0,0,0),(0,0,.079),.0025,red,needle)
    cylinder('Speedometer spindle',(.38,-.594,.875),.009,.008,brass,car,rot=(pi/2,0,0))
    for x in (-.40,-.08,.70):
        box('Air vent housing',(x,-.66,.82),(.21,.045,.145),dash2,car)
        for z in [.77,.79,.81,.83,.85,.87]:box('Vent louvre',(x,-.63,z),(.184,.018,.008),black,car,bevel=.002)
    box('Radio unit',(-.20,-.65,.63),(.40,.085,.15),black,car,bevel=.016)
    box('Radio amber scale',(-.20,-.595,.66),(.22,.014,.025),mat('Radio display',(.58,.29,.08),emit=.6),car)
    for x in [-.34,-.06]:cylinder('Radio volume knob',(x,-.579,.63),.028,.04,black,car,rot=(pi/2,0,0))
    wheel=empty('Steering wheel pivot',(.38,-.45,.91),car)
    ring('Leather steering rim',(0,0,0),.195,.026,leather,wheel,'Y')
    box('Steering centre hub',(0,0,-.025),(.17,.075,.13),dash,wheel,bevel=.035)
    for x in (-1,1):
        box('Steering spoke',(x*.095,0,-.012),(.16,.056,.035),dash2,wheel,bevel=.010)
    # Interior mirrors use reflective metallic glass, real road behind in Cycles.
    mirror=mat('Reflective mirror glass',(.75,.78,.80),.035,1)
    box('Rearview housing',(-.02,-.42,1.39),(.33,.07,.105),dash,car,bevel=.035)
    box('Rearview reflective glass',(-.02,-.377,1.39),(.30,.01,.083),mirror,car,bevel=.016)
    box('Driver side mirror frame',(.90,-.64,.99),(.23,.12,.13),dash,car,bevel=.025)
    box('Driver side mirror glass',(.90,-.565,.99),(.19,.01,.103),mirror,car,bevel=.015)
    # Wipers mounted at windshield base with articulated sweep. Rain mesh remains in car space.
    wipers=[]
    for x in (-.43,.37):
        o=empty('Windshield wiper pivot',(x,-1.23,.97),car)
        tube('Wiper articulated arm',[(0,0,0),(.16,.01,.04),(.44,.03,.07)],.011,black,o)
        box('Wiper rubber blade',(.34,.037,.075),(.35,.018,.017),black,o,bevel=.003)
        wipers.append(o)
    rainmat=mat('Windshield water',(.56,.68,.76),.07,.05)
    rainmat.node_tree.nodes.get('Principled BSDF').inputs['Transmission Weight'].default_value=.75
    for band in range(4):
        vs=[];fs=[]
        for i in range(280):
            x=random.uniform(-.68,.68); z=random.uniform(.995,1.39); y=-1.30+(z-.995)*1.13
            w=random.uniform(.001,.0032); l=random.uniform(.004,.020); k=len(vs)
            vs.extend([(x-w,y,z),(x+w,y,z),(x+w*.35,y+.005,z+l),(x-w*.35,y+.005,z+l)])
            fs.append((k,k+1,k+2,k+3))
        mesh=bpy.data.meshes.new('Windshield beaded rain patch'); mesh.from_pydata(vs,[],fs);ob=bpy.data.objects.new('Rain accumulation layer '+str(band),mesh);S.collection.objects.link(ob);ob.parent=car;mesh.materials.append(rainmat)
        # Replenish layers in staggered cycles following clearing sweeps.
        for i in range(17):
            f=i*54+1+band*3; ob.hide_render=True;ob.keyframe_insert('hide_render',frame=f); ob.hide_render=False;ob.keyframe_insert('hide_render',frame=f+9+band*3)
    # Original rig, camera at seated eye; hide head/eyes only in this driver view to avoid near clip.
    actor_root,rig,objs=actor((.38,.06,-.48),0,car)
    for o in objs:
        if o.type=='MESH' and any(t in o.name for t in ['AvatarHead','Eyeball','Eyelashes','AvatarTeeth']):o.hide_render=True
    eye=camera('Fixed first-person driver eye',(.38,.19,1.235),(.38,-4.5,.66),24,car)
    light('Soft instrument reflected fill','AREA',(.40,-.25,1.37),9,(.54,.66,.80),(.38,-.55,.82),.43,car)
    # 30-second path, gradual acceleration and final braking to closed gate.
    # Distance is arclength-approximated, not scenery movement.
    def distance(t):
        if t<4: return 6.5*t+0.5*1.30*t*t
        if t<23: return 36.4+11.7*(t-4)
        if t<28.5:
            u=(t-23)/5.5
            return 258.7+11.7*5.5*(u-.5*u*u)
        return 290.875
    # End at s=268m, approximately 7m before the gate.
    def travelled(t):return distance(t)*(268/290.875)
    for f in range(1,901,3):
        t=(f-1)/30; s=travelled(t); q=path(s,-1.65)
        yaw=math.atan2(tangent(s).x,-tangent(s).y)
        speedm=(travelled(min(30,t+.05))-travelled(max(0,t-.05)))/(.1 if .05<t<29.95 else .05)
        vibration=0.003*sin(t*18)*min(1,speedm/5)
        key(car,f,q+Vector((0,0,vibration)),(math.atan2(tangent(s).z,-tangent(s).y),0,yaw))
        wheelturn=-.09*sin(s*.036)-.06*cos(s*.05); key(wheel,f,rot=(0,wheelturn,0))
        key(needle,f,rot=(0,math.radians(140-min(180,speedm*3.6)/180*280),0))
        for j,o in enumerate(wipers):
            phase=(t%1.8)/1.8
            angle=1.02*sin(pi*min(1,phase/.68)) if phase<.68 else 0
            key(o,f,rot=(0,angle*(.95 if j else 1),0))
        if (f-1)%9: continue
        S.frame_set(f); reset_pose(rig)
        for side,sgn in [('Left',1),('Right',-1)]:
            # hands grasp actual wheel at 10/2 o'clock, following steering rotation.
            wrist=wheel.matrix_world@Vector((sgn*.17,.105,.08))
            pole=car.matrix_world@Vector((.38+sgn*.27,.01,.69))
            limb(rig,side,'arm',wrist,pole); aim(rig,side+'Hand',wheel.matrix_world@Vector((sgn*.144,-.02,.13))); fingers(rig,side,.61)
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
    for s in range(-28,295,9):
        # Physically attached dashed strip follows slope and road tangent.
        pts=[path(s)+Vector((-.055,0,.014)),path(s)+Vector((.055,0,.014)),path(s+4.3)+Vector((.055,0,.014)),path(s+4.3)+Vector((-.055,0,.014))]
        mesh=bpy.data.meshes.new('Paint stripe'); mesh.from_pydata(pts,[],[(0,1,2,3)]); o=bpy.data.objects.new('Centerline weathered marking',mesh); S.collection.objects.link(o); mesh.materials.append(marking)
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
        q=path(s,6.5); box('Stone retaining wall',(q.x,q.y,q.z+.48),(.50,4.04,1.15),stone,bevel=.02)
        box('Retaining wall cap',(q.x,q.y,q.z+1.10),(.68,4.04,.12),stone)
        for z in [.19,.48,.77]:
            for j in range(4):
                box('Stone course',(q.x-.26,q.y-1.52+j*1.02+(z%0.4)*.2,q.z+z),(.035,.98,.24),random.choice([stone,concrete]),bevel=.009)
    # Terrain mesh under the complete road and distant city; actual hills, not backdrop scrolling.
    verts=[]; faces=[]; nx=65; ny=76
    for j in range(ny):
        y=30-j*10
        for i in range(nx):
            x=-320+i*10; s=-y; dist=x-cx(s)
            ridge=9*sin(x*.034)+5*cos(y*.023)+6*sin((x+y)*.016)
            if abs(dist)<19: z=h(s)-.48
            else:
                blend=min(1,(abs(dist)-19)/42); z=(h(s)-.48)*(1-blend)+(-4+ridge+(16 if dist>0 else 0))*blend
            verts.append((x,y,z))
            if i and j: k=j*nx+i; faces.append((k-nx-1,k-nx,k,k-1))
    mesh=bpy.data.meshes.new('Sculpted valley terrain'); mesh.from_pydata(verts,[],faces); o=bpy.data.objects.new('City valley and wooded hills',mesh); S.collection.objects.link(o); mesh.materials.append(ground)
    for p in mesh.polygons:p.use_smooth=True
    # Purposeful building types: masonry base, facade fields, cornice, real window frames, ledges and balconies.
    def house(n,loc,w,d,floors,style,detail=True):
        root=empty(n,loc); height=floors*2.8
        wm=walls[style%len(walls)]
        box('Masonry plinth',(0,0,.27),(w+.14,d+.14,.54),stone,root)
        box('Residential masonry',(0,0,height/2+.45),(w,d,height),wm,root,bevel=.025)
        for z in [.46, height+.45]:
            box('Cornice',(0,0,z),(w+.24,d+.24,.16),concrete,root)
        # Two different realistic roof profiles.
        if style%3==1:
            box('Parapet roof',(0,0,height+.60),(w+.35,d+.26,.22),roofs[style%3],root)
        else:
            ridge=.95 if detail else .65
            for sign in [-1,1]:
                length=math.sqrt((d/2+.24)**2+ridge**2)
                box('Sloping tiled roof',(0,sign*(d/4+.08),height+.53+ridge/2),(w+.4,length,.13),roofs[style%3],root,rot=(sign*-math.atan2(ridge,d/2+.24),0,0))
        nwin=max(2,round(w/2.45))
        for f in range(floors):
            z=1.65+f*2.8
            for i in range(nwin):
                x=(i+.5)*w/nwin-w/2; front=-d/2-.024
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
            if detail:
                for side in (-1,1):
                    for i in range(max(2,int(d/3))):
                        yy=(i+.5)*d/max(2,int(d/3))-d/2
                        box('Side window frame',(side*(w/2+.02),yy,z),(.05,1.02,1.40),trim,root)
                        box('Side dark glazing',(side*(w/2+.05),yy,z),(.025,.86,1.23),window,root)
        box('Entry door',(0,-d/2-.04,1.14),(1.12,.07,2.05),woodDark,root)
        return root
    # Near road inhabited buildings on left, further downslope on right, then city blocks behind.
    for i,(s,xoff,w,d,f,st) in enumerate([(12,12,8,7,3,0),(45,12,7,6,2,2),(78,14,11,8,3,1),(114,12,8,6,3,4),(155,13,10,8,4,0),(196,14,8,7,2,2),(65,-19,10,8,2,3),(105,-22,11,8,3,1),(155,-21,8,6,2,4),(194,-21,12,8,3,0)]):
        q=path(s,xoff); q.z+=1.05 if xoff>0 else -2.8
        ob=house('Street address '+str(i+1),q,w,d,f,st); ob.rotation_euler.z=pi/2 if xoff>0 else -pi/2
    for j in range(5):
        for i in range(8):
            x=-66-i*13+(j%2)*4; y=-88-j*29; z=-2.5+2*sin(x*.06)+1.8*cos(y*.05)
            house('Distant valley block',(x,y,z),random.uniform(6,10),random.uniform(6,9),2+(i+j)%3,(i+j)%5,False)
    # Shape-specific tree trunks and real quads for layered foliage, instanced as linked groups.
    def tree(n,loc,scale,seed):
        rng=random.Random(seed); root=empty(n,loc); root.scale=(scale,scale,scale)
        tube('Tree curving bark trunk',[(0,0,0),(.08,0,1.2),(-.08,.03,2.5),(.14,.03,4.1)],.115,bark,root)
        vs=[]; fs=[]; faceindices=[]
        for a in range(8):
            u=a*2*pi/8+rng.uniform(-.2,.2); end=Vector((1.35*cos(u),1.35*sin(u),2.6+rng.random()*1.7))
            tube('Branch',[(0,0,1.6+a*.15),(.5*end.x,.5*end.y,2.7),tuple(end)],.039,bark,root)
            for k in range(250):
                pos=end+Vector((rng.gauss(0,.49),rng.gauss(0,.49),rng.gauss(0,.65)))
                a1=rng.uniform(0,2*pi); w=rng.uniform(.055,.10); ln=rng.uniform(.13,.23)
                v=Vector((cos(a1)*w,sin(a1)*w,.01)); u2=Vector((-sin(a1)*ln*.3,cos(a1)*ln*.3,ln))
                p=len(vs); vs.extend([pos-u2,pos+v,pos+u2,pos-v]); fs.append((p,p+1,p+2,p+3)); faceindices.append(rng.randrange(len(foliage)))
        mesh=bpy.data.meshes.new('Branch leaf surfaces'); mesh.from_pydata(vs,[],fs); leaf=bpy.data.objects.new('Individual leaf geometry',mesh); S.collection.objects.link(leaf); leaf.parent=root
        for m in foliage:mesh.materials.append(m)
        for poly,idx in zip(mesh.polygons,faceindices):poly.material_index=idx
    for i,s in enumerate(range(-5,240,12)):
        q=path(s,random.uniform(8.3,10.5)); q.z+=.85; tree('Roadside tree left',q,random.uniform(.85,1.45),i+100)
        if i%2==0:
            q=path(s+4,-8); q.z-=.55; tree('Valley roadside tree right',q,random.uniform(.8,1.2),i+300)
    # Curved public street lamps and warning sign.
    bulb=mat('Sodium street lamp',(.95,.69,.35),.25,0,emit=4)
    for i,s in enumerate(range(-6,251,22)):
        q=path(s,-4.77); z=q.z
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
    # Closed Harput entry at end. Reuse real perimeter and entrance modules.
    gatepos=path(275,-1.65); gz=gatepos.z
    gate=empty('Harput closed facility gate',gatepos)
    for x in [-3.15,3.15]:
        box('Gate masonry pier',(x,0,1.65),(.68,.75,3.3),plaster,gate)
        box('Pier stone cap',(x,0,3.34),(.82,.9,.16),stone,gate)
    for side in (-1,1):
        for z in (.22,1.35,2.43): box('Closed gate horizontal rail',(side*1.47,0,z),(2.88,.085,.075),steel,gate)
        for i in range(14):
            x=side*(.12+i*.207)
            box('Vertical closed gate bars',(x,0,1.38),(.055,.07,2.62),steel,gate,bevel=.006)
            sphere('Pointed forged finial',(x,0,2.73),(.045,.045,.10),steel,gate)
    # Actual Unity entrance model behind gate, facade 30m wide, 3 windows each side.
    facade=Vector((gatepos.x,gatepos.y-12,gz))
    box('Facility facade',facade+Vector((0,-.8,3)),(30,1.6,6),plaster)
    fit(OPEN/'Facility/school_steel_entry/school_steel_entry.fbx','Existing facility steel entrance',facade+Vector((0,.13,0)),(2.04,.30,2.32),pi,steel)
    for x in [-12,-8,-4,4,8,12]:
        for z in [1.8,4.4]:
            box('Facility window stone surround',facade+Vector((x,.06,z)),(2.12,.22,1.62),stone)
            box('Facility dark glass',facade+Vector((x,.19,z)),(1.90,.03,1.40),window)
            for dx in [-.6,0,.6]: box('Facility glazing muntin',facade+Vector((x+dx,.22,z)),(.04,.08,1.4),woodDark,bevel=.004)
    for side in (-1,1):
        q=gatepos+Vector((side*5,0,0)); box('Facility boundary wall',q+Vector((0,0,1.5)),(3.4,.65,3),plaster)
    # Sign is on the gate's right support; each glyph becomes its own mesh.
    board=(-4.9,.42,2.28)
    box('Weathered sign backplate',board,(3.04,.095,1.02),steel,gate,bevel=.025)
    signmetal=mat('Oxidized raised sign lettering',(.53,.47,.34),.38,.74,18)
    for xx in (-1.39,1.39):
        for zz in (-.40,.40): cylinder('Original sign bracket bolt',(board[0]+xx,board[1]+.063,board[2]+zz),.032,.037,brass,gate,rot=(pi/2,0,0))
    mudpos=(board[0],.7,.06); box('Muddy sign footings',mudpos,(3.3,1.40,.08),mud,gate,bevel=.07)
    def letter_mesh(char,label,loc,rot,size=.35):
        o=text(label,char,loc,size,signmetal,gate,rot,.018)
        bpy.ops.object.select_all(action='DESELECT'); bpy.context.view_layer.objects.active=o; o.select_set(True); bpy.ops.object.convert(target='MESH'); o.select_set(False)
        return o
    for row,letters in enumerate(['HARPUT EĞİTİM','TESİSİ']):
        step=.202 if row==0 else .25; n=len(letters)
        for i,ch in enumerate(letters):
            if ch==' ':continue
            xx=board[0]-((i-(n-1)/2)*step); zz=board[2]+(.21 if row==0 else -.21)
            gone=(row==0 and i==7) or (row==1 and i==len(letters)-1)
            if gone:
                box('Broken letter attachment',(xx,board[1]+.058,zz),(.055,.033,.055),brass,gate)
                offset=-.40 if row==0 else .43
                letter_mesh(ch,'Fallen E' if row==0 else 'Fallen dotted İ',(board[0]+offset,.85+row*.2,.11),(0,0,.38 if row==0 else -.65),.34)
            else:letter_mesh(ch,'Mounted glyph '+str(row)+'_'+str(i)+'_'+ch,(xx,board[1]+.062,zz),(pi/2,0,pi),.34)
    cinematic_camera=S.camera
    detail=camera('QA sign close-up only',gatepos+Vector((-4.65,2.75,2.50)),gatepos+Vector((-4.9,.45,2.28)),22)
    detail2=camera('QA fallen letters only',gatepos+Vector((-4.8,2.3,1.24)),gatepos+Vector((-4.9,.85,.08)),55)
    S.camera=cinematic_camera
    # Procedural cloud field over sky lighting, with muted gold strip near horizon.
    world=S.world.node_tree; tc=world.nodes.new('ShaderNodeTexCoord'); noise=world.nodes.new('ShaderNodeTexNoise');noise.inputs['Scale'].default_value=6; noise.inputs['Detail'].default_value=4
    world.links.new(tc.outputs['Normal'],noise.inputs['Vector'])
    ramp=world.nodes.new('ShaderNodeValToRGB');ramp.color_ramp.elements[0].position=.32;ramp.color_ramp.elements[0].color=(.075,.09,.13,1);ramp.color_ramp.elements[1].position=.65;ramp.color_ramp.elements[1].color=(.60,.63,.69,1)
    world.links.new(noise.outputs['Fac'],ramp.inputs[0]);world.links.new(ramp.outputs[0],bg.inputs['Color']);bg.inputs[1].default_value=.62
    sun=light('Overcast late-afternoon directional light','SUN',(-15,-120,80),1.7,(1,.82,.62),(-30,-160,0),1)
    sun.data.angle=math.radians(16)

if __name__=='__main__':
    if A.shot=='room': desk_room()
    else: drive()
    finish()
