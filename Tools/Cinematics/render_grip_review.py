"""Render an actual 3-second steering grip detail from the editable drive scene."""
import bpy,sys,argparse
from mathutils import Vector
from pathlib import Path
p=argparse.ArgumentParser();p.add_argument('--out',type=Path,required=True);p.add_argument('--samples',type=int,default=6);p.add_argument('--no-denoise',action='store_true');p.add_argument('--reverse',action='store_true',help='Inspect the fingers from the dashboard side');p.add_argument('--stills',action='store_true',help='Render frames 1 and 37 instead of a 3-second clip')
a=p.parse_args(sys.argv[sys.argv.index('--')+1:]);a.out.mkdir(parents=True,exist_ok=True)
s=bpy.context.scene;s.render.resolution_x=960;s.render.resolution_y=540;s.render.resolution_percentage=100;s.cycles.samples=a.samples;s.cycles.use_denoising=not a.no_denoise;s.render.use_persistent_data=True;s.render.use_motion_blur=False
# Camera crop, not a composited or animated still: show the fingers, knuckles,
# and wheel itself. Preserve the production camera/scene/animation.
s.render.use_border=True;s.render.use_crop_to_border=True;s.render.border_min_x=.12;s.render.border_max_x=.90;s.render.border_min_y=0;s.render.border_max_y=.48
if a.reverse:
    car=bpy.data.objects['Automated car path']
    camdata=bpy.data.cameras.new('Grip inspection camera');cam=bpy.data.objects.new('Grip inspection camera',camdata)
    s.collection.objects.link(cam);cam.parent=car;cam.location=(.38,-.67,1.19)
    cam.rotation_euler=(Vector((.38,-.43,.96))-cam.location).to_track_quat('-Z','Y').to_euler()
    camdata.lens=21;camdata.clip_start=.015;s.camera=cam
    s.render.use_border=False;s.render.use_crop_to_border=False
    if not a.stills:s.render.resolution_x=640;s.render.resolution_y=360
s.render.image_settings.file_format='PNG'
for i,f in enumerate((1,37) if a.stills else range(1,91,3)):
    s.frame_set(f);s.render.filepath=str(a.out/f'grip_{i:04d}.png');bpy.ops.render.render(write_still=True)
