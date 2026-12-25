#!/usr/bin/env python3
"""rt.py TREE [filter-word]: builds and runs ALL rule tests of TREE as 4 balanced single-threaded shards side by side. A test that is not in the timing file runs in the last shard."""
import re,subprocess,sys,collections,os,glob,time
S='/tmp/claude-0/s/937132378725/scratchpad'; tree=sys.argv[1]; t0=time.time()
P=tree+'/tests/Rules.Tests'
b=subprocess.run(['dotnet','build','-c','Release','-v','q',P],capture_output=True,text=True)
if b.returncode: print('\n'.join(sorted({l.split(' [')[0] for l in b.stdout.splitlines() if ' error ' in l})[:40])); sys.exit(1)
c=collections.Counter()
for n,h,m,s in re.findall(r'testName="([^"]+)"[^>]*duration="(\d+):(\d+):([\d.]+)"',''.join(open(f).read() for f in glob.glob(S+'/timing/*.trx'))): c[n.split('(')[0]]+=int(h)*3600+int(m)*60+float(s)
bins=[[0,[]] for _ in range(4)]; bins[3][0]=sum(d for n,d in c.most_common()[90:])
for n,d in c.most_common(90): b=min(bins,key=lambda b:b[0]); b[0]+=d; b[1].append(n)
rest=sum(d for n,d in c.most_common()[90:]); 
f=['|'.join('FullyQualifiedName='+n for n in b[1]) for b in bins[:3]]
f.append('&'.join('FullyQualifiedName!='+n for b in bins[:3] for n in b[1]))
if len(sys.argv)>2: f=['FullyQualifiedName~'+sys.argv[2]]
out=S+'/rt-'+os.path.basename(tree); os.makedirs(out,exist_ok=True)
ps=[subprocess.Popen(['dotnet','test','--no-build','-c','Release',P,'--filter',x,'--logger',f'trx;LogFileName={out}/{i}.trx']+([] if len(f)==1 else ['--','xUnit.MaxParallelThreads=1']),stdout=open(f'{out}/{i}.txt','w'),stderr=subprocess.STDOUT) for i,x in enumerate(f)]
bad=0;total=0
for i,p in enumerate(ps):
    p.wait(); t=open(f'{out}/{i}.txt').read(); m=re.search(r'(Passed|Failed)!.*',t); print(m.group(0)[:110] if m else 'NO RESULT '+t[-500:]); bad|=p.returncode!=0
    m=re.search(r'Total:\s*(\d+)',t); total+=int(m.group(1)) if m else 0
    for l in re.findall(r'^\s+Failed .*(?:\n.*){0,8}',t,re.M): print(l[:900])
print('RULES','FAIL' if bad else 'PASS',total,'tests',f'{time.time()-t0:.0f}s'); sys.exit(bad)
