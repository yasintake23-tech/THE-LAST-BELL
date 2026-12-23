"""Render actual 3.5-second motion samples; not a still-image animation.
Invoke with a generated editable .blend: blender -b room.blend -P render_review.py -- --shot room --out review
Source timeline remains 30 fps. Render every second source frame at 15 fps for fast review.
"""
import argparse,sys
from pathlib import Path
import bpy
p=argparse.ArgumentParser();p.add_argument('--shot',choices=('room','drive'),required=True);p.add_argument('--out',type=Path,required=True)
p.add_argument('--resolution',type=int,default=480);p.add_argument('--samples',type=int,default=8);p.add_argument('--no-denoise',action='store_true')
a=p.parse_args(sys.argv[sys.argv.index('--')+1:])
s=bpy.context.scene;s.render.resolution_x=a.resolution;s.render.resolution_y=round(a.resolution*9/16)
s.render.resolution_percentage=100;s.render.use_persistent_data=True;s.cycles.samples=a.samples;s.cycles.use_denoising=not a.no_denoise
s.render.use_motion_blur=False # contact inspection at precise source frames
s.render.image_settings.file_format='PNG';a.out.mkdir(parents=True,exist_ok=True)
# 54 source poses over 3.6 seconds at 15 fps. The room section includes pickup
# start and receiver at ear, the driving section covers two full wiper sweeps.
start=67 if a.shot=='room' else 1
for i in range(54):
    f=start+i*2;s.frame_set(f);s.render.filepath=str(a.out/f'{a.shot}_{i:04d}.png')
    bpy.ops.render.render(write_still=True)
print(f'Review rendered {a.shot}: 54 actual timeline frames, 3.6 seconds at 15 fps',flush=True)
