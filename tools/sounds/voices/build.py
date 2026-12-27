import re
R=lambda f:[l.rstrip('\n').split('|') for l in open(f,encoding='utf-8') if l.strip()]
narr,ends,cmd=R('narr.txt'),R('ends.txt'),R('cmd.txt')
crews=[];cur=None;turn={}
for l in open('crews.txt',encoding='utf-8'):
    l=l.rstrip('\n')
    if l[0]=='@': cur=l[1:]; continue
    a,*w=l.split('|'); turn.setdefault((cur,a),[]).append(w)
END={e[0]:e for e in ends}
def lines(lang):
    ar=lang=='arabic'; o=[]
    for k,_,_,_,en,std,eg in narr: o.append((f'a_*_{k}',std if ar else en))
    if ar: o+= [(f'a_egypt_{n[0]}',n[6]) for n in narr]
    for c,ve,va,de,da in ends: o+=[(f'a_{c}_victory0',va if ar else ve),(f'a_{c}_defeat0',da if ar else de)]
    for (c,a),(en,arl) in turn.items(): o+=[(f'v_{c}_{a}{i}',w) for i,w in enumerate(arl if ar else en)]
    for c,ge,ga,de,da,ve,va in cmd: o+=[(f'e_{c}_greeting0',ga if ar else ge),(f'e_{c}_defeat0',da if ar else de),(f'e_{c}_victory0',va if ar else ve)]
    return o
def group(o):
    s=[]
    titles=[('All announcers','a_*'),('Announcer of Egypt, in Egyptian','a_egypt_'),('Announcers, the end of a match','a_'),('Shared units','v_S'),('Country units','v_C'),('Enemy commanders','e_')]
    return '\n'.join(f'{k} | {w}' for k,w in o)
KIND={**dict.fromkeys(['power_ready','choose_target','launched'],'weapon'),**dict.fromkeys(['flood_soon', 'ebb_soon', 'tide_risk', 'ship_risk', 'ice_risk', 'ice_ship_risk', 'losing', 'vent_threat', 'attacked', 'base_attacked', 'hq_danger', 'air_raid', 'submarine', 'capturing', 'enemy_power', 'enemy_ready', 'strike','ship_aground','vent_lost','command_lost','hacked'],'danger'),**dict.fromkeys(['tank_drowned', 'sea_stopped', 'ice_broken', 'building_lost', 'unit_lost', 'ship_lost', 'air_lost', 'bridge_down', 'no_money', 'low_power', 'our_strike_stopped'],'loss'),**dict.fromkeys(['winning', 'vent_taken', 'captured', 'special_ready', 'strike_stopped'],'good news')}
moods='\n'.join(' | '.join([n[0],{'flood_soon0':'4.0','ebb_soon0':'4.0'}.get(n[0],n[1]),KIND.get(n[0][:-1],'routine'),n[2],n[3],n[4]]) for n in narr)+'\nvictory0 | 4.5 | good news | great joy, each in his or her own way | We have won the match | different for each country\ndefeat0 | 4.5 | loss | sad, but with dignity | We have lost the match | different for each country'
TEST={'english':[('a_usa_welcome0','the native voice, calm'),('a_russia_flood_soon0','a warning from somebody who never shouts'),('a_france_vent_lost1','French, alarmed'),('a_china_captured0','it was unclear in the last set'),('a_egypt_victory0','joy'),('v_redtank_select1','the bass, dry humour'),('v_germany_attack0','German, energy'),('v_iran_retreat0','Persian, quick and soft'),('v_tank_select1','shared unit without accent'),('e_egypt_greeting0','the longest kind of line, warm and fast')]}
import os
langs=[];ORDER=['english','arabic','german','spanish','french','portuguese','russian','ukrainian','turkish','chinese','korean','japanese','persian']
NAME={'spanish':'Spanish (Latin America)','portuguese':'Portuguese (Brazil)','chinese':'Chinese (Mandarin, simplified letters)','persian':'Persian (Iran)'}
rd=lambda f:open(f,encoding='utf-8').read().strip()
ready=[l for l in ORDER if l in TEST or os.path.exists(f'langs/{l}.ok')]
for i,lang in enumerate(ready,1):
    L=NAME.get(lang,lang.capitalize())
    if lang in TEST:
        o=lines(lang); note,acc,test=rd(f'note-{lang}.md'),rd(f'acc-{lang}.txt'),'\n'.join(' | '.join(t) for t in TEST[lang])
    else:
        o=[tuple(x.strip() for x in l.split(' | ')) for l in rd(f'langs/{lang}.txt').splitlines() if l.strip()]; note,acc,test=(rd(f'langs/{lang}-{x}') for x in('notes.md','accents.txt','test.txt'))
    X=lambda n:[[p.strip() for p in l.split(' | ')] for l in rd(f'extra/{lang}-{n}.txt').splitlines() if l.strip()] if os.path.exists(f'extra/{lang}-{n}.txt') else []
    new={r[0]:r[1] for r in X('lines')}; o=[(k,new.pop(k,w)) for k,w in o]; assert not new,new
    if os.path.exists(f'extra/{lang}-spelling.txt'): note+='\n'+rd(f'extra/{lang}-spelling.txt')
    keys=dict(o); assert len(keys)==len(o)
    jokes=[r[0] for r in X('jokes')]; own_colours=X('colours'); assert all(k in keys for k in jokes+[r[0] for r in own_colours]),lang
    tests=[t.split(' | ')[0] for t in test.splitlines()]; assert len(tests)==10 and all(t in keys or 'a_*_'+t.split('_',2)[2] in keys for t in tests)
    own=sorted({k.split('_')[1] for k in keys if k[0]=='a' and k[2]!='*' and not k.endswith(('victory0','defeat0'))})
    who=f"`a_*` is for all announcers{' except where '+' and '.join(x.capitalize() for x in own)+' has a line of its own' if own else ''}"
    langs.append(f"### 9.{i} {L}\n\nName for the script: `{lang}`\n\n**Notes for this language**\n\n{note}\n\n**Accents**\n\n```accents:{lang}\n{acc}\n```\n\n**Ten lines to try first, for yourself,** and what each one should show\n\n```first:{lang}\n{test}\n```\n\n**Jokes with the special timing of part 6,** and directions that are different in this language\n\n```jokes:{lang}\n{chr(10).join(jokes)}\n```\n\n```colours:{lang}\n{chr(10).join(' | '.join(r) for r in own_colours)}\n```\n\n**All lines,** as `file | words`. {who}.\n\n```lines:{lang}\n{group(o)}\n```")
READY=', '.join('**'+NAME.get(l,l.capitalize())+'**' for l in ready)
people=open('people.txt',encoding='utf-8').read().strip()
body=re.sub(r'^#.*\n','',people,flags=re.M); assert len(body.splitlines())==42
T=open('tpl.md',encoding='utf-8').read()
for k,v in {'PEOPLE':'```people\n'+body+'\n```','SCRIPT':open('voices.py',encoding='utf-8').read().rstrip(),'MOODS':moods,'DIRECTIONS':rd('directions.txt'),'TEMPERS':rd('tempers.txt'),'COLOURS':rd('colours.txt'),'READY':READY,'COUNT':str(len(ready)),'LANGS':'\n\n---\n\n'.join(langs)}.items(): T=T.replace(f'@@{k}@@',v)
assert '@@' not in T; assert '—' not in T
open('out/Tidebreak-Voices.md','w',encoding='utf-8').write(T); print(len(T),len(T.split()))
