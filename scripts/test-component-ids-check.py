#!/usr/bin/env python3
"""Hold the line on CE-16024: tests use PRODUCTION components, not fixtures of their own.

A test that declares [ComponentId(n)] mints a component id in the SAME process-wide
registry production uses (ComponentType.cs:101-103). Two types claiming one id throw
"Component ID collision" the moment both resolve in one process -- and resolution is
LAZY, so a fixture can sit on a production id for months and detonate as a flaky red
in an unrelated suite. Fixtures also consume a space that has ~38 slots left at a burn
of about five a week.

So: no new [ComponentId] under a test project. The exceptions are REAL and listed
below with the reason each one cannot use a production component -- every one is a
place where "an arbitrary component" IS the thing under test, and production has no
arbitrary component.

  docs/blueprints/DESIGN_Tests_Use_Production_Components.md  (the rule and the hazards)
  docs/blueprints/batches/STATUS_Ship_CE16024.md             (what is converted)

Usage:
    python3 scripts/test-component-ids-check.py            # fail if any file gained one
    python3 scripts/test-component-ids-check.py --baseline  # rewrite the recorded count

Exit 0 when no test file declares MORE than its recorded baseline, 1 otherwise.
Run it from the repo root.
"""
import json, os, re, subprocess, sys

BASELINE = "docs/blueprints/batches/.test-component-ids-baseline.json"
DECL = re.compile(r'^\s*\[ComponentId\(\d+\)', re.M)

def test_files():
    out = subprocess.run(
        ["bash", "-c",
         "find . -type d -name '*Tests*' -not -path '*/obj/*' -not -path '*/bin/*' "
         "| xargs -I{} grep -rl -E '^[[:space:]]*\\[ComponentId\\([0-9]+\\)' --include='*.cs' {} 2>/dev/null"],
        capture_output=True, text=True).stdout.split()
    return sorted(set(p[2:] if p.startswith("./") else p for p in out))

def counts():
    return {f: len(DECL.findall(open(f, encoding="utf-8", errors="replace").read()))
            for f in test_files()}

def main():
    now = counts()
    if "--baseline" in sys.argv:
        os.makedirs(os.path.dirname(BASELINE), exist_ok=True)
        json.dump(now, open(BASELINE, "w"), indent=1, sort_keys=True)
        print(f"baseline written: {len(now)} files, {sum(now.values())} declarations")
        return 0
    if not os.path.exists(BASELINE):
        print(f"no baseline at {BASELINE} -- run with --baseline once", file=sys.stderr)
        return 1
    old = json.load(open(BASELINE))
    bad = []
    for f, n in sorted(now.items()):
        was = old.get(f)
        if was is None:
            bad.append(f"NEW test file declares {n} component id(s): {f}")
        elif n > was:
            bad.append(f"{f}: {was} -> {n} (+{n - was})")
    if bad:
        print("FAIL -- a test gained a [ComponentId] declaration (CE-16024):\n")
        for b in bad:
            print("  " + b)
        print("\nUse a PRODUCTION component instead. Vet it first -- the hazards are measured:")
        print("  * the test must compose NO world with systems          (design 4a)")
        print("  * nothing may Register(typeof(T)) in a process-wide registry (4h)")
        print("  * not a scenario save/load round-trip                  (4b)")
        print("  * MAP the field initialiser, never drop it             (4e)")
        print("If the fixture is genuinely irreducible (a test OF the id machinery, a")
        print("sizeof/benchmark, a watched string path), say so in the design and")
        print("re-baseline: python3 scripts/test-component-ids-check.py --baseline")
        return 1
    total = sum(now.values())
    print(f"test component ids OK -- {len(now)} files, {total} declarations, none gained")
    return 0

if __name__ == "__main__":
    sys.exit(main())
