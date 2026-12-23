"""Check actual encoded files. Does not certify artistic quality.
Use --install only after reviewing all three complete films; no old video is changed.
"""
import argparse,json,subprocess,shutil,uuid
from pathlib import Path
P=argparse.ArgumentParser()
P.add_argument('media',type=Path);P.add_argument('--install',action='store_true')
A=P.parse_args()
names={'OpeningRoom.mp4':1080,'OpeningRoomReduced.mp4':1080,'OpeningDrive.mp4':900}
for name,frames in names.items():
    path=A.media/name
    data=json.loads(subprocess.check_output(['ffprobe','-v','error','-count_frames','-select_streams','v:0','-show_streams','-of','json',str(path)]))
    assert len(data['streams'])==1,(name,'missing video')
    v=data['streams'][0]
    assert (v['codec_name'],v['width'],v['height'],v['pix_fmt'],v['r_frame_rate'],int(v['nb_read_frames']))==('h264',1920,1080,'yuv420p','30/1',frames), (name,v)
    assert abs(float(v['duration'])-frames/30)<.05,(name,v['duration'])
    print(name,v['nb_read_frames'],v['duration'],'PASS')
if A.install:
    out=Path(__file__).resolve().parents[2]/'Assets/StreamingAssets/Cinematics';out.mkdir(exist_ok=True)
    def meta(path,folder=False):
        m=Path(str(path)+'.meta')
        if not m.exists():m.write_text('fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\n'+('folderAsset: yes\n' if folder else ''))
    meta(out,True)
    for name in names:
        shutil.copy2(A.media/name,out/name);meta(out/name)
    print('Installed all three. Commit through ordinary Git LFS; do not modify the old MP4.')
