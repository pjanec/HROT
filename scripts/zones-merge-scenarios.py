#!/usr/bin/env python3
"""zones-merge-scenarios.py — the scenarios the zones -> other lanes merge is judged by (user 2026-12-25: "maybe we can simply take a risk").

R-2141: the changed features' own scenarios, not the whole set. zones changed water / naval, sparse terrain, turrets and the navmesh LOAD of every
imported terrain, so: every scenario on a water or sparse terrain, the naval / sparse / bridge families, anything with a turret in its name, and
TWO per other terrain (the navmesh load). Prints a comma-separated list for scripts/scenario-regression.sh.
"""
import collections, os, re, sys

WATER = ("coast", "opensea", "beach-yard")
FAMILIES = re.compile(r"(os|nv|gb|sp|nav|bl|br|am)-")
TURRETS = re.compile(r"tank|ifv|turret|apc|bmp|cutter|ferry")

chosen, others = set(), collections.defaultdict(list)
for root, _, files in os.walk("scenarios"):
    if "checks.json" not in files or "scenario.json" not in files:
        continue
    name = os.path.basename(root)
    m = re.search(r'"[Tt]errainName"\s*:\s*"([^"]*)"', open(os.path.join(root, "scenario.json"), encoding="utf-8").read())
    terrain = m.group(1) if m else "?"
    if terrain in WATER or terrain.startswith("sparse") or FAMILIES.match(name) or TURRETS.search(name):
        chosen.add(name)
    else:
        others[terrain].append(name)
for names in others.values():
    chosen.update(sorted(names)[:2])
print(",".join(sorted(chosen)))
print(f"{len(chosen)} scenarios", file=sys.stderr)
