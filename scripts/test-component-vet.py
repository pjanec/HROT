import re,os,sys
PROJ=sys.argv[1] if len(sys.argv)>1 else 'FDP/Engine/Fdp.Core.Tests'
ALL={}
for dp,dn,fn in os.walk('.'):
    if '/obj/' in dp or '/bin/' in dp or '/.git' in dp: continue
    for f in fn:
        if f.endswith('.cs'):
            p=os.path.join(dp,f); ALL[p]=open(p,errors='ignore').read()
# index: word -> set(files)   and   alias targets  "X.Name"
WORDS={}
QUAL={}
for p,t in ALL.items():
    for w in set(re.findall(r'\b\w+\b',t)): WORDS.setdefault(w,set()).add(p)
    for m in re.finditer(r'\b(\w+)\.(\w+)\b',t): QUAL.setdefault(m.group(2),set()).add(p)
def strip(t):
    t=re.sub(r'//[^\n]*','',t); t=re.sub(r'/\*[\s\S]*?\*/','',t)
    return set(re.findall(r'"([^"\\\n]{2,})"',t))
rows=[]
for p,t in sorted(ALL.items()):
    if PROJ not in p: continue
    lits=strip(t)
    for m in re.finditer(r'\[ComponentId\((\d+)\)\]\s*(?:\[[^\]]*\]\s*)*(?:public|private|internal)?\s*(?:sealed\s+|unsafe\s+|partial\s+|readonly\s+)*(struct|record|class)\s+(\w+)',t):
        idv,kind,name=int(m.group(1)),m.group(2),m.group(3)
        others=sorted({q.split('/')[-1] for q in (WORDS.get(name,set())|QUAL.get(name,set())) if q!=p})
        rows.append(dict(file=p.split('/')[-1],id=idv,kind=kind,name=name,others=others,
            reg=bool(re.search(r'Register\w*\(\s*typeof\(\s*'+name,t)),
            scen=bool(re.search(r'Scenario|SaveHandler|JsonSerializer',t)),
            lit=name in lits,
            sz=bool(re.search(r'(sizeof|SizeOf)\s*<?\s*\(?\s*'+name,t)),
            subj=bool(re.search(r'ComponentType<'+name+r'>\.ID|GetId\(typeof\('+name,t))))
clean=[r for r in rows if not(r['others'] or r['reg'] or r['scen'] or r['lit'] or r['sz'] or r['subj'])]
dirty=[r for r in rows if r['others'] or r['reg'] or r['scen'] or r['lit'] or r['sz'] or r['subj']]
print(f"{len(rows)} declarations — {len(clean)} pass all six, {len(dirty)} need judgement\n")
print("── CLEAN (mechanical candidates) ──");cur=None
for r in sorted(clean,key=lambda x:(x['file'],x['id'])):
    if r['file']!=cur: cur=r['file']; print(f"\n {cur}")
    print(f"   {r['id']:>4} {r['kind']:<7} {r['name']}")
print("\n── NEEDS JUDGEMENT ──");cur=None
for r in sorted(dirty,key=lambda x:(x['file'],x['id'])):
    if r['file']!=cur: cur=r['file']; print(f"\n {cur}")
    why=[k for k in ('reg','scen','lit','sz','subj') if r[k]]
    if r['others']: why.append('also in '+','.join(r['others'][:2])+('…' if len(r['others'])>2 else ''))
    print(f"   {r['id']:>4} {r['name']:<26} {'; '.join(why)}")
