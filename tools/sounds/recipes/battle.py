"""Rebuilds the "battle" sound set of the game from ~/sound-sources/dl into ~/sound-sources/out.
   battle.py            build all        battle.py lance hit3     build only names that start like this
Every sound is a stack of layers cut from different recordings (number = line in index/orig.tsv).
Layers are levelled by the loudest 30 ms RMS, aligned by onset, and pushed through a bus: transient shaper, compressor,
soft clip, high-pass, tail shape, look-ahead limiter, dither. Also writes battle_sources.tsv."""
import sys,os,glob,functools,numpy as np,soundfile as sf,librosa,warnings
from scipy.signal import butter,sosfilt,sosfiltfilt,resample_poly,lfilter
from numba import njit
warnings.filterwarnings('ignore')
B=os.path.expanduser('~/sound-sources'); R=44100
INDEX=[l.rstrip('\n').split('\t') for l in open(B+'/index/orig.tsv')]
used={}; NOW=None
db=lambda v:20*np.log10(np.maximum(v,1e-9)); lin=lambda d:10**(d/20)

@functools.lru_cache(None)
def raw(i,start,dur,ch):
    f=[p for p in glob.glob(f'{B}/dl/{i}_*.flac')][0]
    with sf.SoundFile(f) as s:
        s.seek(int(start*s.samplerate)); x=s.read(int(dur*s.samplerate),dtype='float64',always_2d=True); r=s.samplerate
    if x.shape[1]>1:
        if ch=='m': # wide stereo loses body when summed: then use one side
            c=np.corrcoef(x[:,0],x[:,1])[0,1]; x=x[:,:2].mean(1) if c>.35 else x[:,0]
        else: x=x[:,'LR'.index(ch)]
    else: x=x[:,0]
    return librosa.resample(x,orig_sr=r,target_sr=R,res_type='soxr_hq')
def hp(x,f,o=2): return sosfilt(butter(o,f,'hp',fs=R,output='sos'),x)
def lp(x,f,o=2): return sosfilt(butter(o,f,'lp',fs=R,output='sos'),x)
def peq(x,f,g,q=1.):
    A=10**(g/40); w=2*np.pi*f/R; a=np.sin(w)/2/q; b=np.array([1+a*A,-2*np.cos(w),1-a*A]); c=np.array([1+a/A,-2*np.cos(w),1-a/A]); return lfilter(b/c[0],c/c[0],x)
def shelf(x,f,g,high=True):
    A=10**(g/40); w=2*np.pi*f/R; c=np.cos(w); a=np.sin(w)/2*np.sqrt(2); s=2*np.sqrt(A)*a; k=1 if high else -1
    b=[A*((A+1)+k*(A-1)*c+s),-2*k*A*((A-1)+k*(A+1)*c),A*((A+1)+k*(A-1)*c-s)]; d=[(A+1)-k*(A-1)*c+s,2*k*((A-1)-k*(A+1)*c),(A+1)-k*(A-1)*c-s]
    return lfilter(np.array(b)/d[0],np.array(d)/d[0],x)
def sat(x,drive):
    """soft clip at 4x rate, so that it adds warmth without harsh aliasing"""
    p=np.abs(x).max()+1e-12; k=lin(drive); y=np.tanh(resample_poly(x/p,4,1)*k)/np.tanh(k); return resample_poly(y,1,4)[:len(x)]*p
@njit(cache=False)
def follow(x,a,r):
    e=np.zeros_like(x); v=0.
    for i in range(len(x)):
        c=a if x[i]>v else r; v=c*v+(1-c)*x[i]; e[i]=v
    return e
tc=lambda ms:np.exp(-1/(ms/1000*R))
def comp(x,thr,ratio,att=8,rel=120):
    """thr is relative to the peak"""
    e=db(follow(np.abs(x),tc(att),tc(rel))); p=db(np.abs(x).max()); g=np.minimum(0,(p+thr-e)*(1-1/ratio)); return x*lin(g)
def snap(x,amount,fast=1.5,slow=25):
    """transient shaper: lifts (or softens, if negative) the first milliseconds of every attack"""
    a=np.abs(x); d=db(follow(a,tc(fast),tc(60))+1e-5)-db(follow(a,tc(slow),tc(60))+1e-5); return x*lin(np.clip(d/12,0,1)*amount)
def limit(x,ceil):
    from scipy.ndimage import minimum_filter1d,uniform_filter1d
    up=np.abs(resample_poly(x,4,1)); n=len(x); pk=up[:4*n].reshape(n,4).max(1); w=int(.0015*R)
    g=np.minimum(1,ceil/np.maximum(pk,1e-9)); g=minimum_filter1d(g,2*w+1); g=1-follow(1-g,0.,tc(45)); return x*uniform_filter1d(g,w)

class Mix:
    def __init__(s,dur): s.n=int(dur*R); s.x=np.zeros(s.n); s.dur=dur
    def add(s,i,start,dur,t=0.,gain=0.,hp_=None,lp_=None,eq=(),semi=0,att=0.,hold=None,tau=None,drive=None,shape=None,align='onset',ch='m',rev=False,order=2,fixed=False,lead=.0012,glide=None):
        used.setdefault(NOW,[]); used[NOW]+= [i] if i not in used[NOW] else []
        x=raw(i,start,round(dur*2**(max(semi,*(glide or (semi,)),semi)/12),4),ch).copy() # dur counts after the pitch change
        if rev: x=x[::-1].copy()
        if semi: x=librosa.resample(x,orig_sr=R*2**(semi/12),target_sr=R,res_type='soxr_hq')
        if glide: # speed bends from one pitch to another, like a motor running up or down
            n=int(dur*R); v=2**(np.linspace(glide[0],glide[1],n)/12); q=np.concatenate([[0],np.cumsum(v)[:-1]]); q=q[q<len(x)-1]; x=np.interp(q,np.arange(len(x)),x)
        x=x-x.mean()
        if align=='onset':
            a=np.abs(hp(x,60)); k=int(np.argmax(a>a.max()*.22)); k=max(0,k-int(lead*R)); x=x[k:]; f=int(.0006*R); x[:f]*=np.linspace(0,1,f)
        else: f=int(.004*R); x[:f]*=np.linspace(0,1,f)
        if hp_: x=hp(x,hp_,order)
        if lp_: x=lp(x,lp_,order)
        for e in eq: x=peq(x,*e)
        if shape is not None: x=snap(x,shape)
        if drive is not None: x=sat(x,drive)
        T=np.arange(len(x))/R
        if att: x*=np.clip(T/att,0,1)**2
        if hold is not None: x*=np.where(T>hold,np.exp(-(T-hold)/tau),1)
        w=int(.02*R); x[-w:]*=np.linspace(1,0,w)
        x/=np.sqrt(np.convolve(x**2,np.ones(1323)/1323,'same').max())+1e-12
        p=int(t*R); m=min(len(x),s.n-p); y=x[:m]*lin(gain-12)
        # keep the low end adding up: turn the layer over if it fights the lows already there
        q=min(m,int(.16*R)); lo=lambda v:lp(v,180); 
        if not fixed and q>100 and np.dot(lo(s.x[p:p+q]),lo(y[:q]))<0: y=-y
        s.x[p:p+m]+=y; return s
    def echo(s,delays,cut=900):
        """flat-water slap: single dark reflections"""
        d=lp(s.x,cut,2)
        for t,g in delays: k=int(t*R); s.x[k:]+=d[:s.n-k]*lin(g)
        return s

def kweight(x):
    x=shelf(x,1500,4.0); return hp(x,38,2)
def loud(x):
    """loudest 300 ms after ear weighting, as LUFS"""
    y=np.concatenate([np.zeros(R//5),kweight(x),np.zeros(R//5)])**2; w=int(.3*R); c=np.concatenate([[0],np.cumsum(y)]); return -.691+10*np.log10(((c[w:]-c[:-w])/w).max()+1e-12)
def master(name,m,goal,shape=3,thr=-14,ratio=2.2,att=12,rel=140,drive=3,low=30,tail=None,eq=(),ceil=-1.2,fade=.06,start=0.):
    x=hp(m.x,low,2)
    for e in eq: x=peq(x,*e)
    if shape: x=snap(x,shape)
    x=comp(x,thr,ratio,att,rel)
    if drive: x=sat(x,drive)
    x=hp(x,low,1); T=np.arange(len(x))/R
    if tail: x*=np.where(T>tail[0],np.exp(-(T-tail[0])/tail[1]),1)
    f=int(fade*R); x[-f:]*=np.cos(np.linspace(0,np.pi/2,f))**2
    if start: k=int(start*R); x[:k]*=np.sin(np.linspace(0,np.pi/2,k))**2
    else: x[:20]*=np.linspace(0,1,20)
    g=goal-loud(x)
    for _ in range(6): y=limit(x*lin(g),lin(ceil)); g+=goal-loud(y)
    y=limit(x*lin(g),lin(ceil)); y-=y[-64:].mean()*0
    rng=np.random.default_rng(sum(map(ord,name))); y=y+(rng.random(len(y))-rng.random(len(y)))/32768; y[0]=y[-1]=0
    sf.write(f'{B}/out/{name}.wav',np.round(np.clip(y,-.891,.891)*32767).astype(np.int16),R,subtype='PCM_16')
    print(f'{name:9} {len(y)/R:.2f}s loud {loud(y):6.1f} peak {db(np.abs(y).max()):5.1f} limiter took {db((np.abs(x*lin(g)).max()))-db(np.abs(y).max()):.1f} dB from {len(used[name])} recordings',flush=True)

GOAL=dict(explode=-10.5,naval=-11.7,lance=-12.8,hit=-14.3,splash=-16,bolt=-17.5,far=-19.5,lock=-18,boost=-17)
S={}
def sound(f): S[f.__name__]=f; return f
#--SOUNDS--
FH=[29.7,81.8,109.45,133.4,183.35,211.55,164.5]   # real 155 mm howitzer shots inside 6969

@sound
def lance(k):
    """hard crack (rifle muzzle blast, top only), body, chest thump (105 mm howitzers, tank gun), breech ring, short field tail.
    Each shot has its own lead body: 0 howitzer front, 1 real tank gun, 2 howitzer with 105 mm, 3 slow low cannon, 4 howitzer with tank gun"""
    m=Mix([1.6,1.5,1.7,1.55,1.65][k])
    crack=[(6888,9.0),(1619,0),(6888,27.04),(5806,0),(3923,15.8)][k]; m.add(crack[0],crack[1],.5,gain=[-5,-2,-3,-7,-4][k],hp_=[1000,1300,1000,800,1000][k],lp_=[9000,11000,9000,7000,9000][k],hold=.022,tau=.05,shape=6)
    m.add(6969,FH[k],1.6,gain=[-6,-15,-6,-14,-6][k],hp_=80,hold=.14,tau=.22,shape=5,semi=[-3,-2,-5.5,-1.5,-3][k],eq=[(3500,-3,.7),(400,-1,1)])
    th=[(3231,0,1.5),(4392,0,1.4),(3232,.02,1.5),(1841,29.9,1.5),(4392,0,1.2)][k]; m.add(*th,gain=[2,3,2,3,2][k],lp_=[1600,3500,1800,2200,900][k],hold=[.16,.1,.09,.2,.2][k],tau=[.22,.16,.13,.26,.26][k],drive=[5,6,5,8,5][k],semi=[0,3,0,-2,1][k],order=1,shape=[0,4,0,6,0][k])
    dn=[(2477,.02,1.2),(4390,0,1.3),(5800,0,1.4),(1607,0,1.3),(3230,0,1.2)][k]; m.add(*dn,gain=[0,0,-1,1,0][k],hp_=75,lp_=3500,hold=.16,tau=.2,shape=4,semi=[2,0,3,-3,3][k],order=1,drive=4)
    if k!=1: m.add([1064,0,5954,6362,1064][k],[.3,0,0,.0,.78][k],.7,gain=[-3,0,-3,0,-3][k],lp_=140,hp_=35,hold=.09,tau=.09,semi=[7,0,2,2,7][k])
    ring=[(3379,0,1.2,.03,3),(4341,0,1.2,.03,5),(1945,0,1.2,.03,0),(3381,0,1.2,.05,-2),(720,0,1.4,.03,5)][k]; m.add(*ring[:3],t=ring[3],semi=ring[4],gain=[-11,-17,-14,-11,-11][k],hp_=320,hold=.1,tau=.25)
    br=[(5047,.6,.5),(6826,22.75,.7),(3882,6.65,.7),(6826,44.55,.6),(5047,.9,.45)][k]; m.add(*br,t=[.42,.31,.46,.52,.37][k],gain=[-14,-12,-14,-13,-14][k],hp_=300,lp_=6500,hold=.14,tau=.14)
    tl=[(1841,2.95,1.9),(2610,.15,1.7),(1841,16.35,1.2),(2608,.2,1.6),(5459,.1,1.8)][k]; m.add(*tl,t=.07,att=.05,gain=[-5,-5,-3,-3,-5][k],hp_=80,lp_=[2600,2600,2600,1300,2600][k],hold=.5,tau=.35)
    t2=[None,None,(2611,.3,-1),None,(2899,5.0,2)][k]
    if t2: m.add(t2[0],t2[1],1.6,t=.12,att=.1,gain=-9,hp_=120,lp_=3200,hold=.3,tau=.4,semi=t2[2])
    master(f'lance{k}',m,GOAL['lance'],shape=3,thr=-13,ratio=2.5,att=9,rel=130,drive=5,low=34,tail=(1.05,.2),fade=.15)

# one row per round: body take, crack take, low thump take, time, level, pitch, colour at 320 Hz. No take is used twice inside a burst
BOLT=[
 [((850,.30),(453,0),(1064,.39),0,0,2,2),((850,2.17),(4970,4.0),(5806,0),.083,-1.5,2.5,3),((66,2.0),(1619,0),(1607,0),.161,-2.5,-2,1)],
 [((1012,23.04),(66,.95),(1607,0),0,0,-3,3),((1012,31.08),(4970,12.4),(1064,.80),.091,-1.5,-2.5,4)],
 [((66,.98),(2837,.33),(1064,.80),0,0,-3,4),((6888,18.03),(4970,16.86),(5806,0),.076,-1.5,-2,3),((66,1.98),(1036,.07),(4390,0),.147,-2.5,-3.5,3)],
 [((1064,.38),(1619,0),(5806,0),0,0,6,5),((1064,.80),(4970,7.85),(1607,0),.097,-1.5,6,4)],
 [((6888,9.0),(5806,0),(1064,.39),0,0,-1,2),((6888,27.04),(4970,21.29),(1607,0),.079,-1.5,-1.5,1),((6888,45.08),(1036,.07),(5806,0),.163,-2.5,-.5,3)]]
@sound
def bolt(k):
    """two or three quick rounds of a light automatic cannon, every round a different recorded shot; a thin energy layer from sci-fi guns only colours the end"""
    m=Mix([.62,.55,.66,.56,.6][k])
    for body,crack,low,t,g,s,c in BOLT[k]:
        m.add(*body,.3,t=t,gain=g,hp_=[130,130,130,170,130][k],hold=.04,tau=.035,semi=s,shape=4,eq=[(320,c,1)])
        m.add(*crack,.3,t=t,gain=g-[4,4,4,5,1][k],hp_=650,lp_=8000,hold=.02,tau=.035,semi=[1,1,0,2,1][k],shape=3)
        m.add(*low,.3,t=t,gain=g-8,hp_=80,lp_=260,hold=.03,tau=.04,semi=15 if low[0]==1064 else 7)
    e=[(451,0,.6),(5824,0,.7),(4815,0,.7),(1762,0,.7),(5781,.02,.7)][k]; m.add(*e,t=t,gain=[-6.5,-6.5,-6.5,-12,-6.5][k],hp_=500,lp_=7000,hold=.06,tau=.08)
    m.add(2743,[.95,5.7,9.65,14.0,18.1][k],.9,t=t+.01,att=.02,gain=-10,hp_=150,lp_=3000,hold=.1,tau=.12)
    master(f'bolt{k}',m,GOAL['bolt'],shape=2,thr=-12,ratio=2.5,att=4,rel=60,drive=3,low=70,eq=[(5500,-2,.8)],tail=([.4,.36,.42,.36,.4][k],.07),fade=.08)

@sound
def naval(k):
    """slower and an octave deeper than the tank: howitzer slowed down, designed heavy blasts, then a clearly lower gun roll over flat water"""
    m=Mix([2.8,2.6,3.0,2.7,2.9][k])
    m.add(6969,FH[(k+2)%7],2.2,gain=[-4,-9,-4,-12,-4][k],hp_=40,lp_=3500,hold=.16,tau=.2,semi=[-9,-8,-10,-8.5,-9.5][k],order=1)
    a=[(5458,0,2.5),(4392,0,2.2),(2477,.02,2.4),(5953,0,2.2),(1607,0,2.6)][k]; m.add(*a,gain=[2,3,2,4,2][k],lp_=[900,1600,900,2600,900][k],hold=.16,tau=.2,semi=[-2,-7,-5,-4,-6][k],drive=5)
    m.add([1064,5954,1064,6362,1064][k],[.3,0,.3,0,.8][k],1.,gain=[0,0,0,-1,0][k],lp_=110,hold=.13,tau=.13,semi=[2,-3,1,-2,2][k])
    m.add([6971,68,3923,5278,6970][k],[.8,.25,0,0,.28][k],1.2,gain=[-4,-4,-4,-2,-4][k],hp_=300,lp_=[5000,5000,5000,7500,5000][k],hold=.06,tau=.12,semi=-5,order=1,shape=4)
    m.echo([[(.42,-11),(.95,-15)],[(.36,-11),(.88,-18)],[(.5,-11),(1.1,-15)],[(.46,-12),(.8,-14)],[(.55,-16),(1.05,-15)]][k],520)
    m.add([2610,6971,2611,2609,2608][k],[.1,.9,.1,.1,.4][k],2.9,t=.12,att=.15,gain=[-10.5,-10,-11,-10,-11.5][k],hp_=40,lp_=1500,hold=.7,tau=.6,semi=[-2,-3,-4,-5,2][k])
    m.add([521,522,1841,519,5968][k],[1.0,2.8,2.95,8.2,12.][k],2.8,t=.2,att=.35,gain=[-13,-11,-13,-12,-13][k],hp_=60,lp_=1800,hold=1.2,tau=.6,align='start',semi=[0,-2,-3,-1,0][k])
    master(f'naval{k}',m,GOAL['naval'],shape=4,thr=-9,ratio=1.5,att=25,rel=160,drive=4,low=28,tail=([1.9,1.8,2.1,1.8,2.0][k],.32),fade=.3)

@sound
def hit(k):
    """steel plate struck by something heavy, small blast behind it, bits falling off"""
    m=Mix([.85,.8,.95,.75,.9,.85][k])
    a=[(4423,0,.9),(1815,0,.45),(762,2.33,.8),(3999,0,.7),(1816,0,.9),(4866,11.6,.8)][k]; m.add(*a,gain=0,hp_=150,hold=.08,tau=.12,shape=4,semi=[0,-1,-3,-2,-2,-3][k])
    b=[(1937,.02,.9),(3378,0,.9),(720,.09,.9),(3379,0,.9),(1945,.04,.9),(4341,0,.9)][k]; m.add(*b,gain=-2,hp_=90,hold=.12,tau=.15,semi=[0,2,0,2,-2,-2][k])
    r=[(6945,1.78,.8),(4341,0,.9),(6945,5.33,.8),(1605,.05,.7),(6945,10.28,.8),(4343,0,.9)][k]; m.add(*r,gain=[-7,-7,-8,-11,-7,-4][k],hp_=400,lp_=8000,hold=.07,tau=.2,semi=[-7,3,-9,-2,-5,4][k])
    c=[(5806,0,.6),(1608,0,.6),(4390,0,.7),(5806,.08,.6),(6612,0,.7),(1609,0,.6)][k]; m.add(*c,gain=[-6,-7,-6,-3,-5,-10][k],hp_=60,lp_=2500,hold=.07,tau=.08,semi=[0,0,2,-3,0,2][k],drive=4)
    d=[(4389,.45,1.),(5778,.15,.9),(266,.65,.9),(4389,1.0,.9),(1506,1.2,.8),(37,.45,.8)][k]; m.add(*d,t=.12,att=.03,gain=-13,hp_=900,drive=12,hold=.25,tau=.15,align='start')
    master(f'hit{k}',m,GOAL['hit'],shape=4,thr=-12,ratio=2.5,att=6,rel=80,drive=4,low=50,tail=([.55,.52,.62,.5,.6,.55][k],.12),fade=.1)

@sound
def splash(k):
    """shell bursting just under the surface, sheet of water going up, drops coming down"""
    m=Mix([1.35,1.25,1.5,1.2,1.45][k])
    m.add([5954,5806,5954,6612,2609][k],0,.9,gain=[-6,-7,-9,-5,-4][k],hp_=45,lp_=[320,420,280,420,300][k],hold=.08,tau=.1,semi=[0,3,-2,0,4][k])
    m.add(2877,.03,1.1,gain=[2.5,4,1.5,4,2][k],hp_=50,lp_=[1500,2200,1200,2500,1100][k],hold=[.12,.12,.18,.12,.22][k],tau=[.14,.12,.18,.14,.2][k],semi=[0,5,-4,-3,-5][k],order=1,shape=4)
    a=[(4382,0,1.6),(5955,0,1.6),(958,8.42,1.6),(877,5.35,1.4),(877,1.1,1.6)][k]; m.add(*a,gain=[1,0,3,0,2][k],hp_=110,hold=[.35,.2,.4,.22,.3][k],tau=[.25,.2,.28,.22,.25][k],shape=3,semi=[-1,0,-4,-1,0][k])
    c=[(1609,0),(2871,.05),(2871,.05),(1607,0),(5806,0)][k]; m.add(*c,.3,gain=-6,hp_=1000,hold=.05,tau=.05,semi=[2,1,-2,0,0][k])
    b=[(4381,.95,1.6),(5868,.1,1.4),(958,8.75,1.6),(5955,.02,1.2),(5868,.15,1.6)][k]; m.add(*b,t=[.05,.05,.07,.05,.06][k],att=.04,gain=[-2,-2,-7,-2,-2][k],hp_=300,hold=.4,tau=.25,align='start',semi=[1,2,-1,-2,-4][k])
    m.add(958,[9.2,9.5,19.0,9.8,9.35][k],1.1,t=[.35,.3,.4,.3,.4][k],att=.15,gain=-15,hp_=700,hold=.3,tau=.25,align='start',semi=[0,2,-2,3,1][k])
    master(f'splash{k}',m,GOAL['splash']+SPL[k],shape=3,thr=-12,ratio=2,att=10,rel=120,drive=2,low=45,eq=[(7000,-1.5,.7)],tail=([.65,.6,.75,.6,.7][k],.22),fade=.18)
SPL=[-.2,.2,-.2,.2,0] # trims so that the loudest 300 ms, the total energy and the integrated loudness all agree

@sound
def explode(k):
    """fuel and ammunition blast, plate and hull tearing open, scrap and earth raining down"""
    m=Mix([2.7,2.5,2.9,2.6,2.8][k])
    a=[(1607,0,2.6),(2477,.02,2.4),(5457,0,2.4),(1609,0,2.6),(1608,0,1.2)][k]; m.add(*a,gain=3,hold=.22,tau=.38,shape=3,semi=[0,0,1,0,-1][k])
    m.add([5806,1619,6888,1608,3923][k],[0,0,9.0,0,7.5][k],.5,gain=-3,hp_=900,lp_=10000,hold=.03,tau=.06,shape=3,semi=[-2,-4,-4,0,-1][k],drive=8)
    b=[(4390,0,3),(5807,0,2.8),(6612,0,2.3),(5806,0,2.4),(4390,.0,3)][k]; m.add(*b,t=[0,.012,0,0,.02][k],gain=0,hp_=140,hold=.18,tau=.35,semi=[0,-2,0,-1,-3][k])
    m.add([5458,6284,5458,6362,5954][k],0,2.2,gain=-1,lp_=130,hold=.2,tau=.3,semi=[0,2,-2,3,-2][k])
    c=[(6610,.45,2.4),(709,.1,2.8),(4866,3.0,2.4),(710,.35,2.4),(38,3.65,2.)][k]; m.add(*c,t=[.16,.12,.14,.18,.12][k],gain=[-7,-6,-3,-6,-1][k],hp_=350,hold=.6,tau=.4,shape=3,drive=6)
    d=[(1506,.9,1.3),(266,.62,1.6),(38,.85,1.6),(267,1.7,1.6),(37,3.65,1.6)][k]; m.add(*d,t=[.75,.7,.6,.72,.8][k],gain=[-13,-12,-11,-12,-9][k],hp_=350,hold=.7,tau=.45,drive=8,semi=[-3,-4,-2,-3,-2][k])
    e=[(4389,.3,2.1),(5778,0,1.7),(4389,.8,1.6),(716,.4,1.9),(5801,.05,2.)][k]; m.add(*e,t=[1.0,.9,1.1,.8,.95][k],att=.1,gain=-15,hp_=500,hold=.9,tau=.4,drive=10,align='start')
    m.add([2611,2610,2611,2610,2608][k],.1,2.6,t=.25,att=.2,gain=[-6,-6,-6,-6,-3][k],lp_=1200,hp_=50,hold=.9,tau=.5,semi=[0,2,-3,-1,3][k])
    master(f'explode{k}',m,GOAL['explode'],shape=3,thr=-9,ratio=1.8,att=20,rel=160,drive=4,low=30,tail=([2.1,1.95,2.3,2.05,2.2][k],.28),fade=.25)

@sound
def far(k):
    """guns and blasts from kilometres away: highs taken by the air, soft front, long roll; the 200-500 Hz body keeps it audible on small speakers"""
    m=Mix([3.0,2.7,3.3,2.9][k])
    a=[(2608,0,3.6),(1841,2.95,3.2),(2610,0,3.6),(6971,.8,4)][k]; m.add(*a,gain=0,lp_=1200,order=1,hp_=45,hold=.6,tau=.6,att=.012,drive=9,eq=[(300,[5,4,3,6][k],.6)])
    b=[(3230,0,2.8,.55),(1841,29.95,3,.3),(2611,0,4,.75),(3232,0,2.6,.42)][k]; m.add(*b[:3],t=b[3],gain=[-5,-3,-6,-4][k],lp_=900,order=1,att=.02,hold=.5,tau=.6,drive=8,eq=[(300,4,.6)])
    m.add([521,521,521,2899][k],[1.0,4.6,3.2,2.5][k],3.4,t=.1,att=.4,gain=-8,lp_=900,hold=1.3,tau=.7,align='start',eq=[(300,3,.6)])
    m.echo([[(.7,-12)],[(.9,-10)],[(1.2,-11)],[(.8,-10)]][k],450)
    master(f'far{k}',m,GOAL['far'],shape=-3,thr=-12,ratio=2,att=25,rel=250,drive=5,low=40,eq=[(75,-3,.8),([300,300,300,380][k],[2,2,-1,7][k],.6),(3000,-4,.6)],tail=([1.9,1.7,2.2,1.9][k],.42),fade=.5,start=.004)

@sound
def lock(k):
    """turret hydraulics and robot axis winding down onto a heavy hull clunk, then pressure let go"""
    m=Mix([1.35,1.45][k]); L=[.74,.82][k]
    m.add(762,[1.15,4.7][k],.6,t=0,gain=-9,hp_=120,hold=.08,tau=.06)
    m.add(2682,[36.6,9.5][k],L,gain=-3,hp_=120,att=.05,hold=L-.05,tau=.03,align='start',glide=[(1,-5),(3,-3)][k])
    m.add(6035,[20.0,45.0][k],L,gain=-6,hp_=120,lp_=5000,att=.12,hold=L-.05,tau=.03,align='start',glide=[(5,-2),(0,-6)][k],eq=[(700,-3,1)])
    m.add([471,5779][k],[.5,.1][k],L-.02,t=.05,gain=[-15,-10][k],hp_=[900,250][k],lp_=7000,att=.05,hold=.6,tau=.05,align='start',semi=[-7,-2][k])
    if k==0:
        m.add(466,.28,1.,t=L,gain=4,hold=.12,tau=.12,shape=4)
        m.add(3882,6.65,.9,t=L,gain=2,hp_=80,hold=.12,tau=.14,semi=-2,shape=3)
        m.add(3379,0,.9,t=L+.004,gain=-6,hp_=250,hold=.08,tau=.18,semi=-2)
    else:
        m.add(4869,16.75,.9,t=L,gain=5,hp_=60,hold=.05,tau=.1,semi=-3,shape=4)
        m.add(3867,1.1,.9,t=L,gain=0,hp_=50,lp_=2500,hold=.05,tau=.07,semi=-3,shape=4)
        m.add(3794,5.2,.9,t=L,gain=-4,hp_=400,hold=.05,tau=.1,shape=3)
        m.add(762,4.7,.6,t=L,gain=-3,hp_=60,lp_=1500,hold=.05,tau=.07,semi=-4)
    m.add([6034,5803][k],[2.62,0][k],.8,t=L+.07,gain=-15,hp_=900,lp_=8000,att=.02,hold=.12,tau=.12,align='start')
    master(f'lock{k}',m,GOAL['lock'],shape=3,thr=-10,ratio=2,att=12,rel=100,drive=3,low=42,tail=(L+.38,.09),fade=.12,start=.004)

@sound
def boost(k):
    """light-bike turbine climbing in pitch over a model jet burner opening up and a real fighter jet; the kick and the whoosh stay underneath"""
    m=Mix([1.5,1.4][k]); h=[.92,.82][k]
    m.add([4495,5797][k],[.22,0][k],.7,gain=-10,hp_=60,lp_=300,att=.025,hold=.08,tau=.12)
    m.add([3864,3865][k],[56,56.6][k],1.5,att=.04,gain=[1,2][k],hp_=[200,350][k],lp_=10000,hold=h,tau=.2,align='start',glide=[(0,4),(-2,2)][k])
    m.add(461,[2.0,3.6][k],1.45,att=.04,gain=[2,1][k],hp_=[160,90][k],lp_=9000,hold=h,tau=.2,align='start',glide=[(0,8),(-5,8)][k])
    m.add([3254,2241][k],[5.5,4.0][k],1.5,att=.15,gain=-2,hp_=140,hold=h,tau=.22,align='start',glide=(1,0))
    m.add([3589,2123][k],[.2,1.25][k],1.5,gain=-12,hp_=150,hold=.7,tau=.3,align='start',att=.1)
    master(f'boost{k}',m,GOAL['boost'],shape=0,thr=-9,ratio=1.7,att=15,rel=140,drive=2,low=60,tail=(h+.15,.13),fade=.2,start=.006)
#--MAIN--
COUNT=dict(lance=5,bolt=5,naval=5,hit=6,splash=5,explode=5,far=4,lock=2,boost=2)
if __name__=='__main__':
    want=sys.argv[1:]
    for n,f in S.items():
        for k in range(COUNT[n]):
            NOW=f'{n}{k}'
            if want and not any(NOW.startswith(w) for w in want): continue
            f(k)
    T=f'{B}/recipes/battle_sources.tsv'; old={}
    if os.path.exists(T):
        for l in open(T).read().splitlines()[1:]: old.setdefault(l.split('\t')[0],[]).append(l)
    for n,ids in used.items(): old[n]=[f"{n}\t{INDEX[i][0]}\t{INDEX[i][1]}\tSonniss GameAudioGDC bundle licence (royalty-free, commercial use, no attribution needed)" for i in ids]
    order=[f'{n}{k}' for n in COUNT for k in range(COUNT[n])]
    open(T,'w').write('sound\tsource year\tsource path\tlicence\n'+'\n'.join(l for n in order for l in old.get(n,[]))+'\n')
