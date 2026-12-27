"""python3 check_lang.py LANGUAGE   tests langs/LANGUAGE.txt, -accents.txt, -test.txt and -notes.md"""
import re,sys
from pathlib import Path
from collections import Counter
P=Path(__file__).parent; L=sys.argv[1]; bad=[]
rd=lambda f:[[x.strip() for x in l.split(' | ')] for l in f.read_text(encoding='utf-8').splitlines() if l.strip()]
src={r[0]:r[1] for r in rd(P/'source.txt')}; got=rd(P/f'langs/{L}.txt')
bad+=[f'not two columns: {r}' for r in got if len(r)!=2]; ids=[r[0] for r in got]; mine={r[0]:r[-1] for r in got}
bad+=[f'missing: {i}' for i in src if i not in mine]+[f'twice: {i}' for i,n in Counter(ids).items() if n>1]
bad+=[f'unknown: {i}' for i in ids if i not in src and not (re.match(r'a_[a-z-]+_',i) and 'a_*_'+re.sub(r'^a_(usa|france|germany|pakistan|ukraine|russia|china|egypt|north-korea|iran)_','',i) in src)]
bad+=[f'empty or still English: {i} {w}' for i,w in mine.items() if not w or (w==src.get(i) and len(w.split())>2)]
bad+=[f'sign that a voice cannot read: {i} {w}' for i,w in mine.items() if re.search(r'[—–;()\[\]{}*_#"/0-9]',w)]
bad+=[f'same words twice in one crew action: {k} {w}' for (k,w),n in Counter((re.sub(r'\d$','',i),w) for i,w in mine.items() if i[0]=='v').items() if n>1]
r=[(i,len(w)/max(1,len(src[i]))) for i,w in mine.items() if i in src]
print('longest compared with the English line:',[f'{i} x{x:.1f}: {mine[i]}' for i,x in sorted(r,key=lambda t:-t[1])[:12]])
want='usa france germany pakistan ukraine russia china egypt north-korea iran nato-shared soviet-shared'.split()
a=rd(P/f'langs/{L}-accents.txt'); bad+=[] if list(dict.fromkeys(re.sub('-(announcer|unit|commander)$','',x[0]) for x in a))==want and all(len(x)==2 for x in a) else [f'accents: need exactly these rows in this order: {want}']
t=rd(P/f'langs/{L}-test.txt'); bad+=[] if len(t)==10 and all(len(x)==2 and (x[0] in mine or 'a_*_'+x[0].split('_',2)[2] in mine) for x in t) else ['test: need 10 rows "id | what it proves" with real file names (a_russia_flood_soon0, not a_*)']
if not (P/f'langs/{L}-notes.md').read_text(encoding='utf-8').strip().startswith('- '): bad.append('notes: a list with "- "')
print('\n'.join(bad)); print(len(mine),'lines,',len(bad),'faults'); sys.exit(bool(bad))
