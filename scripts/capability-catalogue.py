#!/usr/bin/env python3
"""Render docs/capabilities.json as docs/CAPABILITY_CATALOGUE.md, and check it covers every scenario.

  python3 scripts/capability-catalogue.py           # write the markdown
  python3 scripts/capability-catalogue.py --check   # fail if a scenario is in no capability, or a listed one is gone
"""
import glob, json, os, sys
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
cat = json.load(open(os.path.join(ROOT, 'docs/capabilities.json'), encoding='utf-8'))

def size(d):
    try:
        s = json.load(open(os.path.join(ROOT, d, 'scenario.json'), encoding='utf-8'))
        c = json.load(open(os.path.join(ROOT, d, 'checks.json'), encoding='utf-8'))
    except (OSError, ValueError):
        return None, 0
    return len(s.get('entities') or s.get('Entities') or {}), c.get('runFor') or 0

def small(d):
    e, t = size(d)
    return e is not None and e <= 30 and t <= 180

scen = {os.path.relpath(os.path.dirname(f), ROOT) for f in glob.glob(os.path.join(ROOT, 'scenarios/**/checks.json'), recursive=True)}
listed = {p for f in cat['features'] for c in f['capabilities'] for p in c['scenarios']}
if '--check' in sys.argv:
    missing, gone = sorted(scen - listed), sorted(listed - scen)
    for p in missing: print('NOT IN THE CATALOGUE:', p)
    for p in gone: print('LISTED BUT GONE:', p)
    print(f"{len(cat['features'])} features, {sum(len(f['capabilities']) for f in cat['features'])} capabilities, {len(listed & scen)}/{len(scen)} scenarios")
    sys.exit(1 if missing or gone else 0)

L = ['<!--STATUS', 'state: LIVE', 'doc-type: GENERATED from docs/capabilities.json by scripts/capability-catalogue.py — edit the JSON, not this file',
     'current-answer: the whole file', 'related-designs:',
     '  - CAPABILITIES.md — the readable feature list (the "sell"); this file is the complete, machine-checked set',
     '  - DESIGN_Scenario_Regression.md §23 — smoke is designed to cover every feature here', '-->',
     '# Capability catalogue — every feature, its capabilities, and the scenarios that prove them', '',
     'Derived from every scenario\'s description and check rows. ⚠ = no proving scenario is small (≤ 30 entities and ≤ 180 s) — smoke needs one written.', '',
     '| mechanism | feature | what | capabilities | small |', '|---|---|---|---|---|']
rows = []
for f in cat['features']:
    n = len(f['capabilities']); k = sum(1 for c in f['capabilities'] if any(small(p) for p in c['scenarios']))
    L.append(f"| {f['mechanism']} | {'⚠ ' if 2 * k < n else ''}`{f['id']}` | {f['feature']} | {n} | {k} |")
for f in cat['features']:
    L += ['', f"## `{f['id']}` — {f['feature']}", '', f['description'], '']
    for c in f['capabilities']:
        ok = any(small(p) for p in c['scenarios'])
        names = ', '.join('`' + os.path.basename(p) + '`' for p in c['scenarios'][:4]) + (' …' if len(c['scenarios']) > 4 else '')
        L.append(f"- {'' if ok else '⚠ '}`{c['id']}` — {c['capability']} · {names}")
open(os.path.join(ROOT, 'docs/CAPABILITY_CATALOGUE.md'), 'w', encoding='utf-8').write('\n'.join(L) + '\n')
print('wrote docs/CAPABILITY_CATALOGUE.md')
