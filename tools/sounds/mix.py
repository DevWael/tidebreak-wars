"""Measures a recorded match: overall loudness, peaks, loudness second by second, balance, and which speech can still be understood."""
import sys,numpy as np,soundfile as sf,pyloudnorm as p,warnings; warnings.filterwarnings('ignore')
x,r=sf.read(sys.argv[1]); m=p.Meter(r); print(f'{len(x)/r:.0f}s {r}Hz loudness {m.integrated_loudness(x):.1f} LUFS peak {20*np.log10(np.abs(x).max()):.1f} dB, samples at the ceiling {(np.abs(x)>.94).sum()} ({100*(np.abs(x)>.94).mean():.3f}%)')
s=[m.integrated_loudness(x[i*r:(i+3)*r]) for i in range(0,len(x)//r-3,3)]; print('every 3 s:',' '.join(f'{v:.0f}' for v in s))
S=np.abs(np.fft.rfft(x.mean(1)))**2; f=np.fft.rfftfreq(len(x),1/r); print('energy %:',{k:round(100*S[(f>=a)&(f<b)].sum()/S.sum()) for k,a,b in [('<80',0,80),('80-250',80,250),('250-1k',250,1000),('1-4k',1000,4000),('>4k',4000,9e9)]}, 'left/right dB %.1f'%(10*np.log10((x[:,0]**2).mean()/(x[:,1]**2).mean())))
import librosa; y=librosa.resample(x.mean(1),orig_sr=r,target_sr=16000).astype('float32')
from faster_whisper import WhisperModel
for g in WhisperModel('small.en',device='cpu',compute_type='int8',cpu_threads=3).transcribe(y,vad_filter=True)[0]: print(f'  {g.start:5.1f}s {g.text}')
