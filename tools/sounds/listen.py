"""Checks sounds without ears. Usage: listen.py [--labels "a;b;c"] [--pic out.png] [--loop] files...
Prints per file: rate, channels, seconds, peak dB, loudness (LUFS or RMS), attack ms, brightness Hz, low/mid/high share,
silence at start/end, clipped samples, loop seam, and what a sound-recognition model (CLAP) thinks it is."""
import argparse, os, sys, numpy as np, soundfile as sf, warnings
warnings.filterwarnings('ignore'); os.environ['TRANSFORMERS_VERBOSITY']='error'; os.environ['HF_HUB_DISABLE_PROGRESS_BARS']='1'
p=argparse.ArgumentParser(); p.add_argument('files',nargs='+'); p.add_argument('--labels',default=''); p.add_argument('--pic'); p.add_argument('--loop',action='store_true'); p.add_argument('--threads',type=int,default=1)
a=p.parse_args(); import pyloudnorm as pyln, librosa
db=lambda v:20*np.log10(max(v,1e-9)); rows=[]; clips=[]
for f in a.files:
    try: x,r=sf.read(f,always_2d=True,dtype='float32')
    except Exception: x,r=librosa.load(f,sr=None,mono=False); x=np.atleast_2d(x).T
    m=x.mean(1); n=len(m); env=np.abs(m); pk=np.abs(x).max()
    try: lufs=pyln.Meter(r,block_size=min(.4,max(.05,n/r*.9))).integrated_loudness(x)
    except Exception: lufs=float('nan')
    on=np.argmax(env>pk*.05) if pk else 0; top=int(env.argmax()); end=n-np.argmax(env[::-1]>pk*.01) if pk else 0
    S=np.abs(np.fft.rfft(m*np.hanning(n)))**2; fr=np.fft.rfftfreq(n,1/r); T=S.sum()+1e-20
    s=lambda lo,hi:100*S[(fr>=lo)&(fr<hi)].sum()/T
    line=f"{os.path.basename(f)[:44]:44} {r//1000}k {x.shape[1]}ch {n/r:7.2f}s pk{db(pk):6.1f} L{lufs:6.1f} attack{(top-on)/r*1000:7.0f}ms centre{(S*fr).sum()/T:6.0f}Hz low/mid/high {s(0,250):.0f}/{s(250,2500):.0f}/{s(2500,1e6):.0f} lead{on/r*1000:.0f}ms tail{(n-end)/r*1000:.0f}ms clip{int((np.abs(x)>=.9995).sum())}"
    if a.loop:
        w=max(1,int(.05*r)); e=lambda y:db(np.sqrt((y**2).mean()));  d=np.abs(np.diff(m)); line+=f" seam jump{abs(m[0]-m[-1])/(np.percentile(d,99)+1e-9):.2f}x level{e(m[:w*4])-e(m[-w*4:]):+.1f}dB"
    rows.append(line); clips.append(librosa.resample(m[:r*20],orig_sr=r,target_sr=48000))
if a.labels:
    import torch; torch.set_num_threads(a.threads)
    from transformers import ClapModel, ClapProcessor
    k=os.path.expanduser('~/.local/opt/audio/clap'); M=ClapModel.from_pretrained(k).eval(); P=ClapProcessor.from_pretrained(k); L=[l.strip() for l in a.labels.split(';')]
    with torch.no_grad():
        for i,c in enumerate(clips):
            q=P(text=[f'This is a sound of {l}' for l in L],audio=c,sampling_rate=48000,return_tensors='pt',padding=True)
            v=M(**q).logits_per_audio.softmax(-1)[0].numpy(); o=v.argsort()[::-1][:3]; rows[i]+="\n    sounds like: "+", ".join(f"{L[j]} {v[j]*100:.0f}%" for j in o)
print("\n".join(rows))
if a.pic:
    import matplotlib; matplotlib.use('Agg'); import matplotlib.pyplot as plt
    n=len(clips); c=min(4,n); q=-(-n//c); fig,ax=plt.subplots(q*2,c,figsize=(4.2*c,3.4*q),squeeze=False,gridspec_kw={'height_ratios':[1,2]*q})
    for i in range(q*c):
        t,b=ax[i//c*2][i%c],ax[i//c*2+1][i%c]
        if i>=n: t.axis('off'); b.axis('off'); continue
        t.plot(np.arange(0,len(clips[i]),max(1,len(clips[i])//3000))/48000,clips[i][::max(1,len(clips[i])//3000)],lw=.5); t.set_ylim(-1,1); t.set_title(os.path.basename(a.files[i])[:40],fontsize=8)
        D=librosa.amplitude_to_db(np.abs(librosa.stft(clips[i],n_fft=2048,hop_length=512)),ref=np.max); b.imshow(D,origin='lower',aspect='auto',vmin=-80,vmax=0,extent=[0,len(clips[i])/48000,0,24]); b.set_ylabel('kHz',fontsize=7)
    plt.tight_layout(); plt.savefig(a.pic,dpi=70); print('picture',a.pic)
