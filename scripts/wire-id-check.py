#!/usr/bin/env python3
"""Find wire ids given twice - run after every merge (R-4448: no per-lane id blocks; a collision is resolved on merge).

    python3 scripts/wire-id-check.py            # this tree: exit 1 and the clashes when an id names two fields
    python3 scripts/wire-id-check.py --ref origin/ui origin/backend   # the union of other branches' tables (before a merge)

Checks the two tables whose numbers go on the wire and into recordings:
  FDP/Toolkits/Fdp.Toolkits/Replication/Patching/AttributeIds.cs   (attribute ids)
  FDP/Engine/Fdp.Core/GlobalComponentIds.cs                        (component ids)
Only `public const <int type> Name = <number>;` lines count (comments and examples are skipped). The same name with the same number on two branches is
not a clash; two names on one number, or one name on two numbers, is. The rule when one is found: the field that landed SECOND renumbers to the next
number free on every branch (the coordinator measures and NOTEs its owner).
"""
import re, subprocess, sys

TABLES = ["FDP/Toolkits/Fdp.Toolkits/Replication/Patching/AttributeIds.cs", "FDP/Engine/Fdp.Core/GlobalComponentIds.cs"]
LINE = re.compile(r"^\s*public\s+const\s+(?:ushort|short|int|uint|byte|long)\s+([A-Za-z_][A-Za-z0-9_]*)\s*=\s*(\d+)\s*;")


def read(path, ref):
    try:
        text = subprocess.check_output(["git", "show", f"{ref}:{path}"], text=True, stderr=subprocess.DEVNULL) if ref else open(path, encoding="utf-8").read()
    except (OSError, subprocess.CalledProcessError):
        return {}
    out = {}
    for line in text.splitlines():
        m = LINE.match(line)
        if m: out[m.group(1)] = int(m.group(2))
    return out


def main(argv):
    refs = argv[argv.index("--ref") + 1:] if "--ref" in argv else [None]
    bad = 0
    for path in TABLES:
        by_id, by_name = {}, {}
        for ref in refs:
            for name, num in read(path, ref).items():
                by_id.setdefault(num, {}).setdefault(name, set()).add(ref or "tree")
                by_name.setdefault(name, {}).setdefault(num, set()).add(ref or "tree")
        clash_ids = {n: names for n, names in by_id.items() if len(names) > 1}
        clash_names = {nm: nums for nm, nums in by_name.items() if len(nums) > 1}
        label = path.split("/")[-1]
        if not clash_ids and not clash_names:
            print(f"{label}: OK - {len(by_name)} names, {len(by_id)} ids, highest {max(by_id) if by_id else '-'}")
            continue
        bad = 1
        for n in sorted(clash_ids):
            print(f"{label}: id {n} names " + " · ".join(f"{nm} ({', '.join(sorted(w))})" for nm, w in sorted(clash_ids[n].items())))
        for nm in sorted(clash_names):
            print(f"{label}: {nm} has " + " · ".join(f"{n} ({', '.join(sorted(w))})" for n, w in sorted(clash_names[nm].items())))
    return bad


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
