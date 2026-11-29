from pathlib import Path
import numpy as np
import subprocess, wave
p=Path('Assets/Audio/Chapter2')
sr=16000
raw=np.frombuffer(subprocess.check_output(['ffmpeg','-v','error','-i',str(p/'Rabbit_Welcome.mp3'),'-af','highpass=f=300,lowpass=f=2800','-ac','1','-ar',str(sr),'-f','f32le','-']),dtype=np.float32)
step=sr//40
b=np.sqrt(np.mean(raw[:len(raw)//step*step].reshape(-1,step)**2,axis=1))
env=np.clip((b-np.percentile(b,18))/(np.percentile(b,91)-np.percentile(b,18)),0,1)
(p/'Rabbit_Vocal_Envelope.bytes').write_bytes((env*255).astype(np.uint8).tobytes())
sr=24000
dur=9
t=np.arange(dur*sr)/sr
rng=np.random.default_rng(7102)
noise=rng.normal(0,1,len(t)); band=np.convolve(noise,np.hanning(81)/40,mode='same')
out=(np.sin(t*2*np.pi*32)+.21*np.sin(t*2*np.pi*64)+.06*np.sin(t*2*np.pi*128))*.135
out+=band*(.47+.08*np.sin(t*2*np.pi*3.0))
for beat in [.42,1.83,3.20,4.97,5.80,7.20,8.17]:
    idx=t>=beat
    age=t[idx]-beat
    out[idx]+=np.sin(age*2*np.pi*106)*np.exp(-age*15)*.05
# Loop crossfade preserves the slow machinery vibration across audio wrap.
length=sr//4
curve=np.linspace(0,1,length)
out[:length]=out[-length:]*(1-curve)+out[:length]*curve
out=out[:-length]
with wave.open(str(p/'Freight_Motor.wav'),'wb') as f:
    f.setparams((1,2,sr,len(out),'NONE','not compressed'))
    f.writeframes((out*27000).astype('<i2').tobytes())
