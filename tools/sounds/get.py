"""get.py "<search words>" ... lists matching recordings (all words must match). get.py --fetch <line numbers> downloads them as FLAC to ~/sound-sources/dl."""
import sys,os,re,urllib.parse,subprocess,concurrent.futures as cf
B=os.path.expanduser('~/sound-sources'); R=[l.rstrip('\n').split('\t') for l in open(B+'/index/orig.tsv')]
def path(i): return f"{B}/dl/{i}_{re.sub('[^A-Za-z0-9]+','_',os.path.splitext(os.path.basename(R[i][1]))[0])[:60]}.flac"
def fetch(i):
    o=path(i)
    if os.path.exists(o) and os.path.getsize(o)>1000: return o
    y,n,_=R[i]; base=f"https://archive.org/download/sonniss-gdc-{y}-game-audio-bundle-normalized/"
    for e in ('.flac',os.path.splitext(n)[1]):
        t=o+'.part'; r=subprocess.run(['curl','-sfL','--retry','3','-m','280','-o',t,base+urllib.parse.quote(os.path.splitext(n)[0]+e)])
        if r.returncode==0 and os.path.getsize(t)>1000:
            if e!='.flac': subprocess.run(['ffmpeg','-v','error','-y','-i',t,o]); os.remove(t)
            else: os.rename(t,o)
            return o
    return f'FAILED {i} {n}'
if sys.argv[1]=='--fetch':
    with cf.ThreadPoolExecutor(4) as p: print('\n'.join(p.map(fetch,map(int,sys.argv[2:]))))
else:
    for q in sys.argv[1:]:
        w=q.lower().split(); h=[(i,r) for i,r in enumerate(R) if all(k in r[1].lower() for k in w)]
        print(f'## {q}: {len(h)}'); [print(i,r[0],r[2]+'s',r[1][:170]) for i,r in h[:60]]
