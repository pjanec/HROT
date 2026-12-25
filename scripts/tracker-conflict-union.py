#!/usr/bin/env python3
# Resolve merge-conflict hunks in the tracker by UNION: every row from both sides, one per CE id (the longest wins).
# Usage: python3 scripts/tracker-conflict-union.py docs/blueprints/Blueprint_Issues_Tracker.md  (then git add it)
# Used by the coordinator hourly merge (RESUME_Coordinator_Tutorial_Watch.md). Not for code files.
import re,sys
p=sys.argv[1]; L=open(p).read().split('\n'); out=[]; i=0
idre=re.compile(r'\*\*(CE-\d+)\*\*')
while i<len(L):
    if L[i].startswith('<<<<<<<'):
        j=L.index('=======',i); k=next(n for n in range(j,len(L)) if L[n].startswith('>>>>>>>'))
        rows={}; order=[]
        for l in L[i+1:j]+L[j+1:k]:
            m=idre.search(l); key=m.group(1) if m else l
            if key not in rows: order.append(key); rows[key]=l
            elif len(l)>len(rows[key]): rows[key]=l
        out+= [rows[x] for x in order]; i=k+1
    else: out.append(L[i]); i+=1
open(p,'w').write('\n'.join(out))
