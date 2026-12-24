"""Builds the sounds of the later weapons and units from ~/sound-sources/dl into ~/sound-sources/out, with the tools of battle.py.
   weapons.py            build all        weapons.py rifle blast2     build only names that start like this
The numbers are lines in index/orig.tsv, as in battle.py. Also writes weapons_sources.tsv."""
import sys,os
import battle as b
from battle import Mix,master,B,INDEX
S={}
def sound(n):
    def keep(f): S[f.__name__]=(n,f); return f
    return keep

@sound(5)
def rifle(k):
    """a short burst of an assault rifle, every round a different recorded shot, with a little of the field behind it"""
    m=Mix(.75); step=[.083,.09,.078,.088,.081][k]
    rounds=[[(849,.02),(849,1.04),(67,1.02)],[(67,6.48),(850,.30),(849,.02)],[(3035,1.0),(67,10.06),(849,1.04)],[(67,1.02),(849,1.04),(850,2.17)],[(3035,16.0),(849,.02),(67,6.48)]][k]
    for n,(i,t) in enumerate(rounds):
        m.add(i,t,.22,t=n*step,gain=-n*1.2,hp_=170,lp_=9500,hold=.03,tau=.03,shape=4,semi=[0,-1,1,-.5,.5][k])
        m.add([1619,5806,1619,5806,1619][(k+n)%5],0,.2,t=n*step,gain=-7-n,hp_=900,lp_=9000,hold=.015,tau=.03,semi=1)
    m.add(2608,.2,.7,t=.05,att=.03,gain=-15,hp_=200,lp_=3000,hold=.15,tau=.15)
    master(f'rifle{k}',m,-17,shape=3,thr=-11,ratio=2.5,att=4,rel=50,drive=3,low=90,tail=(.36,.09),fade=.1)

@sound(3)
def ping(k):
    """a bullet that hits armour or stone"""
    m=Mix(.4); a=[(1605,0),(1604,0),(2642,0)][k]
    m.add(*a,.35,gain=0,hp_=250,hold=.05,tau=.06,shape=3,semi=[2,0,1][k]); m.add([3673,3673,1605][k],[.02,3.2,.05][k],.3,gain=-5,hp_=700,hold=.03,tau=.05,semi=[0,2,5][k])
    master(f'ping{k}',m,-21,shape=3,thr=-12,ratio=2,att=4,rel=50,drive=2,low=150,tail=(.18,.07),fade=.08)

@sound(4)
def missile(k):
    """the kick of the launch charge, then the motor that burns away from the listener"""
    m=Mix([1.7,1.6,1.8,1.65][k])
    m.add(6970,[.28,.3,.3,.28][k],1.2,gain=0,hp_=90,hold=.12,tau=.25,shape=4,semi=[0,-3.5,-2,2][k])
    m.add([5806,1607,4390,1609][k],0,.6,gain=-5,lp_=900,hp_=60,hold=.05,tau=.08,semi=[3,2,4,2][k])
    m.add(461,[2.0,3.6,2.6,3.1][k],1.6,t=.05,att=.05,gain=-1,hp_=250,lp_=8500,hold=.25,tau=.42,align='start',glide=[(5,-4),(4,-5),(3,-5),(6,-3)][k])
    m.add([3864,3254,3864,3254][k],[56,5.5,57,6.1][k],1.5,t=.08,att=.1,gain=-6,hp_=400,hold=.3,tau=.4,align='start',glide=(2,-4))
    master(f'missile{k}',m,-14,shape=3,thr=-11,ratio=2,att=10,rel=110,drive=4,low=55,tail=([.95,.9,1.05,.92][k],.25),fade=.2)

@sound(3)
def rocket(k):
    """a heavy rocket leaves its tube: deeper and rougher than a missile"""
    m=Mix(2.1)
    m.add(6970,[.28,.3,.3][k],1.5,gain=0,hp_=60,hold=.16,tau=.3,shape=3,semi=[-5,-6,-4][k],drive=6)
    m.add([5458,4392,2477][k],[0,0,.02][k],1.2,gain=-3,lp_=500,hold=.12,tau=.18,semi=[-1,-3,-2][k])
    m.add(461,[2.2,3.4,2.8][k],2.0,t=.04,att=.05,gain=1,hp_=120,lp_=6000,hold=.4,tau=.5,align='start',glide=[(-1,-8),(-2,-9),(0,-7)][k])
    m.add(68,[1.0,1.6,2.2][k],1.8,t=.1,att=.2,gain=-11,lp_=1200,hold=.5,tau=.5,align='start')
    master(f'rocket{k}',m,-12.5,shape=2,thr=-10,ratio=2,att=14,rel=140,drive=5,low=38,tail=(1.2,.3),fade=.25)

@sound(4)
def blast(k):
    """a shell or missile bursts on the ground: sharp, with earth coming down, shorter than a tank that blows up"""
    m=Mix([1.7,1.6,1.8,1.7][k])
    m.add([4390,5806,6612,4390][k],0,1.6,gain=2,hold=.14,tau=.24,shape=4,hp_=50,semi=[-3,1,-1,1][k])
    m.add([1619,3923,1608,5806][k],[0,7.5,0,0][k],.4,gain=-4,hp_=900,hold=.02,tau=.05,shape=3,semi=[-2,-1,0,1][k],drive=6)
    m.add([5954,6362,5954,6284][k],0,1.2,gain=-2,lp_=140,hold=.12,tau=.18,semi=[2,4,0,3][k])
    m.add([4389,5778,716,4389][k],[.3,0,.4,.8][k],1.4,t=.28,att=.08,gain=-12,hp_=500,drive=8,hold=.4,tau=.25,align='start')
    m.add([2611,2610,2608,2610][k],.1,1.6,t=.12,att=.1,gain=-8,lp_=1400,hp_=60,hold=.4,tau=.3)
    master(f'blast{k}',m,-12,shape=3,thr=-10,ratio=2,att=12,rel=130,drive=4,low=38,tail=(1.0,.22),fade=.2)

@sound(3)
def fall(k):
    """a soldier in full gear drops onto sand"""
    m=Mix(.6); m.add([3919,3918,3919][k],0,.55,gain=0,hp_=70,lp_=6000,hold=.12,tau=.12,semi=[0,-1,-3][k]); m.add([3920,3920,3918][k],0,.5,t=.05,gain=-9,hp_=500,hold=.08,tau=.08,semi=[1,-2,2][k])
    master(f'fall{k}',m,-20,shape=2,thr=-12,ratio=2,att=8,rel=80,drive=2,low=55,tail=(.32,.1),fade=.1)

@sound(2)
def weld(k):
    """a welding torch strikes and a wrench turns"""
    m=Mix(1.5); m.add(3026,[15.3,19.7][k],1.3,gain=0,hp_=200,lp_=9000,hold=1.0,tau=.12,align='start',att=.01); m.add(2557,[2.0,5.0][k],1.2,t=.05,gain=-7,hp_=500,hold=.8,tau=.15,align='start'); m.add(543,.3,.8,t=.55,gain=-6,hp_=200,hold=.5,tau=.1,align='start',att=.05,semi=[0,3][k])
    master(f'weld{k}',m,-19,shape=2,thr=-12,ratio=2,att=6,rel=80,drive=2,low=120,tail=(1.1,.12),fade=.15)

@sound(1)
def capture(k):
    """a drill in a lock and a heavy door that gives way"""
    m=Mix(2.6); m.add(543,.2,1.4,gain=0,hp_=180,hold=1.1,tau=.1,align='start',att=.03); m.add(543,.5,1.0,t=1.05,gain=-1,hp_=180,hold=.6,tau=.08,align='start',semi=3,att=.03); m.add(764,.4,1.6,t=1.5,gain=2,hp_=50,hold=.7,tau=.25,align='start')
    master(f'capture{k}' if False else 'capture0',m,-17,shape=2,thr=-12,ratio=2,att=8,rel=100,drive=3,low=50,tail=(2.2,.15),fade=.2)

@sound(3)
def laser(k):
    """a beam of light: a dry snap when it strikes, a hum that dies away. No toy zap"""
    m=Mix(.9); m.add([2493,4300,4301][k],[0,0,0][k],.8,gain=-3,hp_=300,lp_=7000,hold=.08,tau=.14,semi=[-5,-4,-7][k])
    m.add([3242,2559,3242][k],[.3,1.0,1.2][k],.8,gain=-1,hp_=500,hold=.1,tau=.12,align='start'); m.add(5256,[.2,.6,1.0][k],.8,gain=-3,hp_=80,lp_=1500,hold=.1,tau=.16,align='start')
    m.add(1619,0,.2,gain=-8,hp_=2500,hold=.01,tau=.02)
    master(f'laser{k}',m,-17,shape=2,thr=-12,ratio=2,att=4,rel=70,drive=2,low=90,tail=(.45,.12),fade=.12)

@sound(2)
def zap(k):
    """a jammer or a pulse: electronics that choke"""
    m=Mix(1.6); m.add(5256,[0,1.6][k],1.5,gain=1,hp_=60,hold=.4,tau=.3,align='start',att=.005); m.add([778,780][k],[.3,.1][k],1.3,gain=-4,hp_=400,lp_=8000,hold=.6,tau=.2,align='start'); m.add(2559,[3.0,5.2][k],1.2,t=.1,gain=-6,hp_=900,hold=.3,tau=.3,align='start')
    master(f'zap{k}',m,-16,shape=2,thr=-12,ratio=2,att=5,rel=90,drive=3,low=55,tail=(.9,.25),fade=.2)

@sound(4)
def flak(k):
    """two rounds of a fast gun that fires into the air, and their burst high up"""
    m=Mix(1.0)
    for n in range(2): m.add([1066,728][n%2] if k%2 else [728,1066][n%2],[.1,4.4,.12,4.45][(k+n)%4] if (([1066,728][n%2] if k%2 else [728,1066][n%2])==1066) else [1.2,3.9,6.1,8.4][(k+n)%4],.3,t=n*.12,gain=-n,hp_=110,hold=.05,tau=.05,shape=4,semi=[-3,-2,-4,-2.5][k]); m.add([850,1012,66,6888][(k+n)%4],[.3,23.04,.98,9.0][(k+n)%4],.3,t=n*.12,gain=-3-n,hp_=140,hold=.04,tau=.04,semi=-4)
    m.add([1609,1608,5806,1609][k],0,.6,t=.42,gain=-10,hp_=250,lp_=2500,hold=.05,tau=.12,semi=3)
    master(f'flak{k}',m,-15,shape=3,thr=-11,ratio=2.3,att=5,rel=70,drive=3,low=70,tail=(.6,.14),fade=.15)

@sound(2)
def torpedo(k):
    """a tube is blown empty under water, and something runs away"""
    m=Mix(2.0); m.add([546,545][k],[.2,.1][k],1.8,gain=0,hp_=60,lp_=3500,hold=.7,tau=.4,align='start',att=.01,semi=-3); m.add(5954,0,.8,gain=1,lp_=180,hold=.1,tau=.15,semi=-3); m.add(2878,[2.4,3.4][k],1.8,t=.15,gain=-1,hp_=90,lp_=5000,hold=.8,tau=.4,align='start',att=.1)
    master(f'torpedo{k}',m,-15,shape=1,thr=-12,ratio=2,att=10,rel=120,drive=3,low=45,tail=(1.3,.3),fade=.25)

@sound(3)
def flame(k):
    """burning fuel under pressure"""
    m=Mix(1.1); m.add(461,[2.4,3.0,3.6][k],1.1,gain=0,hp_=90,lp_=5000,hold=.6,tau=.2,align='start',att=.06,semi=[-5,-6,-4][k]); m.add([3254,2241,3254][k],[7.0,4.0,8.0][k],1.0,gain=-4,hp_=200,lp_=4000,hold=.5,tau=.2,align='start',att=.08,semi=-4)
    master(f'flame{k}',m,-17,shape=0,thr=-12,ratio=2,att=12,rel=120,drive=4,low=70,tail=(.75,.12),fade=.15)

@sound(2)
def dive(k):
    """water closes over a hull, or runs off it"""
    m=Mix(2.4); m.add([4381,5868][k],[.95,.1][k],2.2,gain=0,hp_=80,lp_=4500,hold=1.2,tau=.5,align='start',att=.15,semi=-4,rev=k==1); m.add([545,546][k],.1,2.0,t=.3,gain=-3,lp_=2000,hold=1.0,tau=.4,align='start',att=.2,semi=-5)
    master(f'dive{k}',m,-19,shape=0,thr=-12,ratio=2,att=20,rel=150,drive=2,low=45,tail=(1.7,.3),fade=.3)

@sound(2)
def passby(k):
    """a jet pulls over the battlefield"""
    m=Mix(3.6); m.add([2156,3228][k],[2.2,6.0][k],3.5,gain=0,hp_=70,hold=1.6,tau=.8,align='start',att=.5); m.add(3254,[4.2,5.0][k],3.2,gain=-5,hp_=150,hold=1.2,tau=.8,align='start',att=.6,semi=-2)
    master(f'passby{k}',m,-17,shape=0,thr=-12,ratio=2,att=25,rel=200,drive=2,low=45,tail=(2.4,.5),fade=.5,start=.05)

@sound(1)
def promote(k):
    """a crew has earned a stripe: a stamp on paper and a small metal ring"""
    m=Mix(.9); m.add(1605,0,.4,gain=-4,hp_=700,hold=.05,tau=.1,semi=7); m.add(4368,.2,.8,t=.03,gain=0,hp_=400,lp_=6000,hold=.2,tau=.25,align='start',semi=5)
    master('promote0',m,-20,shape=1,thr=-12,ratio=2,att=5,rel=90,drive=1,low=200,tail=(.5,.15),fade=.2)

if __name__=='__main__':
    want=sys.argv[1:]
    for n,(count,f) in S.items():
        for k in range(count):
            b.NOW=f'{n}{k}'
            if want and not any(b.NOW.startswith(w) for w in want): continue
            f(k)
    T=f'{B}/recipes/weapons_sources.tsv'; old={}
    if os.path.exists(T):
        for l in open(T).read().splitlines()[1:]: old.setdefault(l.split('\t')[0],[]).append(l)
    for n,ids in b.used.items(): old[n]=[f"{n}\t{INDEX[i][0]}\t{INDEX[i][1]}\tSonniss GameAudioGDC bundle licence (royalty-free, commercial use, no attribution needed)" for i in ids]
    open(T,'w').write('sound\tsource year\tsource path\tlicence\n'+'\n'.join(l for n in sorted(old) for l in old[n])+'\n')
