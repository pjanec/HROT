#!/usr/bin/env python3
"""Pick scenarios for a regression run from the capability catalogue (DESIGN_Scenario_Regression §23, R-4441 / R-4442).

  python3 scripts/regression-select.py --smoke                    # one canary per feature  -> a comma list for scenario-regression.sh
  python3 scripts/regression-select.py --group BOAT-BOARDING ...  # every scenario of those features (the GROUP tier)
  python3 scripts/regression-select.py --macro forces/red-qrf ...     # every scenario that uses those macros (ML-G5, CE-13301)
  python3 scripts/regression-select.py --features-of nv-wade-ashore   # which features a scenario proves
  python3 scripts/regression-select.py --red <smoke summary.json> # the groups of a smoke run's red canaries

The canary of a feature is docs/smoke.json's choice when it names one, else the feature's smallest scenario
(fewest entities after shortest runFor) that is small (<= 30 entities, <= 180 s), else its smallest at all.
Big scenarios and showcases are never chosen when a small one exists (R-4442).
"""
import glob, json, os, sys
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
cat = json.load(open(os.path.join(ROOT, 'docs/capabilities.json'), encoding='utf-8'))
pins_path = os.path.join(ROOT, 'docs/smoke.json')
pins = json.load(open(pins_path, encoding='utf-8')).get('canaries', {}) if os.path.exists(pins_path) else {}

def size(d):
    try:
        s = json.load(open(os.path.join(ROOT, d, 'scenario.json'), encoding='utf-8'))
        c = json.load(open(os.path.join(ROOT, d, 'checks.json'), encoding='utf-8'))
    except (OSError, ValueError):
        return 10 ** 6, 10 ** 6
    return len(s.get('entities') or s.get('Entities') or {}), c.get('runFor') or 0

def scen(f): return sorted({p for c in f['capabilities'] for p in c['scenarios']})
def name(p): return os.path.basename(p)

def canary(f):
    if f['id'] in pins: return pins[f['id']]
    cands = sorted(scen(f), key=lambda p: (size(p)[1], size(p)[0]))
    small = [p for p in cands if size(p)[0] <= 30 and size(p)[1] <= 180 and '/showcases/' not in p]
    return name((small or cands)[0])

def macro_refs(path):
    """The macros a scenario.json names: a "Macro" key (an instance) or a "macro" one (an authored InsertMacro step). Parsed, never grepped."""
    with open(path, encoding='utf-8-sig') as h:
        todo, refs = [json.load(h)], set()
    while todo:
        o = todo.pop()
        if isinstance(o, dict):
            refs.update(v for k, v in o.items() if k.lower() == 'macro' and isinstance(v, str))
            todo.extend(o.values())
        elif isinstance(o, list):
            todo.extend(o)
    return refs

def macro_users(wanted):
    """Every checked scenario that uses a wanted macro, directly or through a macro that contains it."""
    def files(top):
        base = os.path.join(ROOT, top)
        for p in glob.glob(os.path.join(base, '**', 'scenario.json'), recursive=True):
            yield os.path.relpath(os.path.dirname(p), base).replace(os.sep, '/'), p
    macros = {n: macro_refs(p) for n, p in files('macros')}
    users = {d: macro_refs(p) for d, p in files('scenarios') if os.path.exists(os.path.join(os.path.dirname(p), 'checks.json'))}
    out = set()
    for m in wanted:
        closure = {m}
        while True:
            outer = {n for n, refs in macros.items() if refs & closure} - closure
            if not outer: break
            closure |= outer
        found = {name(d) for d, refs in users.items() if refs & closure}
        if not found:
            why = 'no checked scenario.json uses it' if m in macros else 'there is no such macro under macros/'
            print('macro ' + m + ': nothing to run - ' + why, file=sys.stderr)
            sys.exit(2)
        out |= found
    return sorted(out)

F = {f['id']: f for f in cat['features']}
a = sys.argv[1:]
if not a or a[0] in ('-h', '--help'): print(__doc__); sys.exit(0)
if a[0] == '--smoke':
    print(','.join(sorted({canary(f) for f in cat['features']})))
elif a[0] == '--group':
    bad = [x for x in a[1:] if x not in F]
    if bad: sys.exit('unknown feature: ' + ', '.join(bad))
    print(','.join(sorted({name(p) for x in a[1:] for p in scen(F[x])})))
elif a[0] == '--macro' and len(a) > 1:
    print(','.join(macro_users(a[1:])))
elif a[0] == '--features-of':
    for x in a[1:]:
        print(x + ': ' + ', '.join(f['id'] for f in cat['features'] if any(name(p) == x for p in scen(f))))
elif a[0] == '--red':
    s = json.load(open(a[1], encoding='utf-8'))
    red = {r['scenario'] for r in s.get('scenarios', []) if not r.get('ok') and not r.get('void')}
    feats = sorted(f['id'] for f in cat['features'] if canary(f) in red)
    print('red canaries: ' + (', '.join(sorted(red)) or 'none'), file=sys.stderr)
    print('groups: ' + (', '.join(feats) or 'none'), file=sys.stderr)
    print(','.join(sorted({name(p) for x in feats for p in scen(F[x])})))
else:
    sys.exit(__doc__)
