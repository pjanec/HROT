#!/usr/bin/env python3
"""Mark a tutorial done in its three places (PLAN row, tracker row, its own file's KEY<nn> mark).

    python3 scripts/tutorial-done.py R40 CE-13220 TUTORIAL_T50_Boarding_By_Sea.md "22 / 22" "KEY50" "what the key measured" ["extra words for the plan row"]
"""
import re, sys, datetime
row, ce, doc, score, mark, measured = sys.argv[1:7]; extra = sys.argv[7] if len(sys.argv) > 7 else ""
day = datetime.datetime.now(datetime.timezone.utc).strftime("%Y-%m-%d")
def edit(p, f):
    s = open(p, encoding="utf-8").read(); t = f(s)
    if s == t: sys.exit(f"nothing changed in {p}")
    open(p, "w", encoding="utf-8").write(t)
edit(f"docs/presentation/tutorials/{doc}", lambda s: s.replace(mark, f"⭐ **PASS {score}**, golden recorded (`{day}`): {measured}"))
def plan(s):
    i = s.index(f"| {row} |"); j = s.index("\n", i); r = s[i:j]; k = r.rindex("| 📮")
    return s[:i] + r[:k] + f"| ✅ **tutorial `{day}`** — walked UI-only, key **{score}** ({ce}){('; ' + extra) if extra else ''} — [takes](tutorials/{doc}) |" + s[j:]
edit("docs/presentation/PLAN_Tutorials.md", plan)
edit("docs/blueprints/Blueprint_Issues_Tracker.md", lambda s: re.sub(rf"- \[ \] \*\*{ce}\*\*", f"- [x] **{ce}** ✅ (`{day}`, tutorial: key {score})", s))
print("marked", row, ce, score)
