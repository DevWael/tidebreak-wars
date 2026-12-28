"""Measures the tempo of a piece of music, where its bars begin and where it gets louder: for the films, see src/Film/Score.cs.

  tools/sounds/beats.py music_fight0 music_fight1     it needs ffmpeg and numpy
"""
import subprocess, sys
from pathlib import Path

import numpy as np
from concurrent.futures import ProcessPoolExecutor

SOUNDS = Path(__file__).resolve().parents[2] / 'game/sounds'
R=22050;H=256
def one(f):
    a=np.frombuffer(subprocess.run(['ffmpeg','-v','error','-i',str(SOUNDS / f'{f}.ogg'),'-ac','1','-ar',str(R),'-f','f32le','-'],capture_output=True).stdout,np.float32)
    N=1024;w=np.hanning(N);n=(len(a)-N)//H
    S=np.array([np.abs(np.fft.rfft(a[i*H:i*H+N]*w)) for i in range(n)])
    L=np.log1p(50*S);fl=np.maximum(0,np.diff(L,axis=0)).sum(1)
    k=np.ones(43)/43;fl=np.maximum(0,fl-np.convolve(fl,k,'same'));fl/=fl.std()
    fps=R/H;best=None
    F=lambda p,ph:np.interp(np.arange(ph,len(fl)-1,p),np.arange(len(fl)),fl)
    # comb over whole track: constant tempo
    res=[]
    for bpm in np.arange(80,190,0.02):
        p=60/bpm*fps
        z=np.abs((fl*np.exp(-2j*np.pi*np.arange(len(fl))/p)).sum())/len(fl)
        res.append((z,bpm))
    res.sort(reverse=True);top=[]
    for z,b in res:
        if all(abs(b-t[1])>1 for t in top): top.append((z,b))
        if len(top)==5: break
    b=top[0][1];p=60/b*fps
    ph=-np.angle((fl*np.exp(-2j*np.pi*np.arange(len(fl))/p)).sum())/(2*np.pi)*p%p
    # downbeat by low-band energy flux
    lo=np.maximum(0,np.diff(L[:,1:8].sum(1)));beats=np.arange(ph,len(fl)-2,p)
    e=[np.interp(beats[i::4],np.arange(len(lo)),lo).mean() for i in range(4)]
    e2=[np.interp(beats[i::4],np.arange(len(fl)),fl).mean() for i in range(4)]
    rms=[float(np.sqrt((a[i*R:(i+1)*R]**2).mean())) for i in range(len(a)//R)]
    # local drift: phase per 20s
    dr=[]
    for s in range(0,len(fl)-int(20*fps),int(20*fps)):
        t=np.arange(s,s+int(20*fps));dr.append(round(float(((-np.angle((fl[t]*np.exp(-2j*np.pi*t/p)).sum())/(2*np.pi)-ph/p+.5)%1-.5)*p/fps*1000)))
    return f,[(round(z,3),round(x,2)) for z,x in top],round((ph*H+N/2)/R,3),[round(x,1) for x in e],[round(x,2) for x in e2],dr,[round(20*np.log10(x+1e-6)) for x in rms]
if __name__=='__main__':
    with ProcessPoolExecutor(4) as ex:
        for r in ex.map(one, sys.argv[1:]): print(*r,sep='\n   ')
