"""Record real baked-pose measurements for review; these are bone distances,
not a replacement for visible skin/prop contact or artistic approval."""
import argparse,json,math,sys
from pathlib import Path
import bpy
from mathutils import Vector
p=argparse.ArgumentParser();p.add_argument('--shot',choices=('room','drive'),required=True);p.add_argument('--out',type=Path,required=True)
a=p.parse_args(sys.argv[sys.argv.index('--')+1:])
s=bpy.context.scene;r=next(o for o in bpy.data.objects if o.type=='ARMATURE')
def xyz(v):return [round(float(x),5) for x in v]
def finger_distances(side,measure):
    return {digit:round(measure(r.matrix_world@r.pose.bones[side+'Hand'+digit+'3'].tail),5)
        for digit in ('Thumb','Index','Middle','Ring','Pinky')}
def point_seg(q,a,b):
    d=b-a;return (q-a-d*max(0,min(1,(q-a).dot(d)/d.length_squared))).length
records=[]
if a.shot=='room':
    recv=bpy.data.objects['Animated receiver'];cam=bpy.data.objects['Locked room camera']
    for f in (1,67,91,121,166,390,655,900,1080):
        s.frame_set(f)
        grip=[Vector(v) for v in [(-.112,0,0),(-.067,0,.022),(0,0,.033),(.067,0,.022),(.112,0,0)]]
        inv=recv.matrix_world.inverted()
        def measure(q):
            q=inv@q;return min(point_seg(q,x,y) for x,y in zip(grip,grip[1:]))
        records.append({'frame':f,'camera_world_m':xyz(cam.matrix_world.translation),'receiver_world_m':xyz(recv.matrix_world.translation),
            'right_finger_tip_bone_to_receiver_centerline_m':finger_distances('Right',measure)})
else:
    car=bpy.data.objects['Automated car path'];wheel=bpy.data.objects['Steering wheel pivot']
    wipers=sorted((o for o in bpy.data.objects if o.name.startswith('Windshield wiper pivot')),key=lambda o:o.name)
    def bend_angles(side):
        return {digit:[round(math.degrees((r.pose.bones[side+'Hand'+digit+str(j)].tail-r.pose.bones[side+'Hand'+digit+str(j)].head).angle(
                    r.pose.bones[side+'Hand'+digit+str(j+1)].tail-r.pose.bones[side+'Hand'+digit+str(j+1)].head)),2)
                for j in (1,2)] for digit in ('Thumb','Index','Middle','Ring','Pinky')}
    def segment_clearances(side,measure):
        return {digit:[round(min(measure(r.matrix_world@(b.head+(b.tail-b.head)*i/16)) for i in range(17)),5)
                        for j in (1,2,3) for b in [r.pose.bones[side+'Hand'+digit+str(j)]]]
                for digit in ('Thumb','Index','Middle','Ring','Pinky')}
    for f in (1,19,37,67,109,250,450,529,870,900):
        s.frame_set(f);inv=wheel.matrix_world.inverted()
        def measure(q):
            q=inv@q;return math.hypot(math.hypot(q.x,q.z)-.205,q.y)
        records.append({'frame':f,'car_world_m':xyz(car.matrix_world.translation),'wiper_radians':[round(o.rotation_euler.y,5) for o in wipers],
            'left_finger_tip_bone_to_rim_centerline_m':finger_distances('Left',measure),'right_finger_tip_bone_to_rim_centerline_m':finger_distances('Right',measure),
            'left_phalanx_min_centerline_m':segment_clearances('Left',measure),'right_phalanx_min_centerline_m':segment_clearances('Right',measure),
            'left_digit_joint_bend_degrees':bend_angles('Left'),'right_digit_joint_bend_degrees':bend_angles('Right')})
a.out.parent.mkdir(parents=True,exist_ok=True)
a.out.write_text(json.dumps({'shot':a.shot,'note':'Bone-tip distance to grip centerline. Surface skin contact and exact finger placement are NOT proven. Phone grip radius 0.030m; wheel tube radius 0.023m.','records':records},indent=2)+'\n')
print('Baked pose inspection:',a.out)
