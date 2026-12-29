"""Gives every game sound the same measured loudness, so the volume set in the game is the only thing that decides how loud it is.
Loudness = the loudest 0.4 s as people hear it (K-weighted, like broadcast loudness). Usage: level.py [--write] [folder]
Speech, loops and music are levelled over their whole length instead. Peaks stay under -1 dB with a soft limiter."""
import sys,os,re,glob,numpy as np,soundfile as sf,pyloudnorm as pyln,warnings
from scipy.ndimage import minimum_filter1d,uniform_filter1d
warnings.filterwarnings('ignore'); W='--write' in sys.argv; A=[a for a in sys.argv[1:] if a!='--write']; D=A[0] if A else os.path.expanduser('~/sound-sources/out')
LOOPS='surf wind rush gulls tanks hovers ships'.split(); UI='select order attack deny click chalk chalkoff'.split()
def kind(n): return 'music' if n.startswith('music') else 'speech' if n[:2] in('v_','a_','e_') else 'loop' if n in LOOPS else 'button' if n in UI else 'effect'
GOAL={'effect':-15,'button':-20,'speech':-16,'loop':-23,'music':-18}
def kw(x,r):
    m=pyln.Meter(r); y=x.copy()
    for f in m._filters.values():
        for c in range(y.shape[1]): y[:,c]=f.apply_filter(y[:,c])
    return y
def loud(x,r,k):
    if k in('speech','loop','music') and len(x)>r*.45: return pyln.Meter(r).integrated_loudness(x)
    w=int(.4*r); z=np.pad(x,((w,w),(0,0))); e=(kw(z,r)**2).sum(1); c=np.cumsum(np.r_[0,e]); return -.691+10*np.log10((c[w:]-c[:-w]).max()/w+1e-12)
def limit(x,r,top=10**(-1.1/20)):
    p=np.abs(x).max(1); g=np.minimum(1,top/np.maximum(p,1e-9)); n=int(.003*r)|1; g=uniform_filter1d(minimum_filter1d(g,2*n+1),n); return np.clip(x*g[:,None],-top,top)
if __name__=='__main__':
    rows={}
    for f in sorted(glob.glob(D+'/*.wav')+glob.glob(D+'/*.ogg')):
        n=os.path.splitext(os.path.basename(f))[0]; k=kind(n); x,r=sf.read(f,always_2d=True); a=loud(x,r,k); y=x
        for _ in range(4): y=limit(y*10**((GOAL[k]-loud(y,r,k))/20),r)
        b=loud(y,r,k); fam=re.sub(r'\d+$','',n); fam=('v_'+fam.split('_')[1] if fam[:2]=='v_' else 'announcer' if fam[:2]=='a_' else fam); rows.setdefault((k,fam),[]).append((a,b,20*np.log10(np.abs(x).max()),20*np.log10(np.abs(y).max())))
        if W and k!='music' and abs(b-a)>.1: sf.write(f,y+np.random.default_rng(1).triangular(-1,0,1,y.shape)/32768,r,subtype='PCM_16')
    for (k,fam),v in sorted(rows.items()): v=np.array(v); print(f'{k:7}{fam:14} {len(v):2} files  now {v[:,0].min():6.1f} to {v[:,0].max():6.1f}   after {v[:,1].min():6.1f} to {v[:,1].max():6.1f}   peak {v[:,2].max():5.1f} -> {v[:,3].max():5.1f}')
