"""Render an actual 3-second steering grip detail from the editable drive scene."""
import bpy,sys,argparse
from pathlib import Path
p=argparse.ArgumentParser();p.add_argument('--out',type=Path,required=True);p.add_argument('--samples',type=int,default=6);p.add_argument('--no-denoise',action='store_true')
a=p.parse_args(sys.argv[sys.argv.index('--')+1:]);a.out.mkdir(parents=True,exist_ok=True)
s=bpy.context.scene;s.render.resolution_x=960;s.render.resolution_y=540;s.render.resolution_percentage=100;s.cycles.samples=a.samples;s.cycles.use_denoising=not a.no_denoise;s.render.use_persistent_data=True;s.render.use_motion_blur=False
# Camera crop, not a composited or animated still: show the fingers, knuckles,
# and wheel itself. Preserve the production camera/scene/animation.
s.render.use_border=True;s.render.use_crop_to_border=True;s.render.border_min_x=.12;s.render.border_max_x=.90;s.render.border_min_y=0;s.render.border_max_y=.48
s.render.image_settings.file_format='PNG'
for i in range(30):
    s.frame_set(1+3*i);s.render.filepath=str(a.out/f'grip_{i:04d}.png');bpy.ops.render.render(write_still=True)
