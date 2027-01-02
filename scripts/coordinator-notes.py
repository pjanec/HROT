#!/usr/bin/env python3
"""List every NOTE_*_To_Coordinator_* note added on any lane branch since a time, and flag those no coordinator
artefact (tracker, coordinator notes / steers / handoffs, the status queue) references yet.

    python3 scripts/coordinator-notes.py                 # since 24 h ago
    python3 scripts/coordinator-notes.py --since '2027-01-02 00:00'

Why: the hourly check read only the newest few notes, and on 2027-01-02 the user found notes that had waited a day
(the sea animals, backend's B-1..B-4). Run it at every hourly check; every line marked '?' needs an answer.
Run `git fetch` first (this script does not fetch).
"""
import argparse, os, subprocess

LANES = "coordinator ui tutorial behaviors backend unreal-ig terrain aero drone ship windebug".split()


def sh(cmd):
    return subprocess.run(cmd, shell=True, capture_output=True, text=True).stdout


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--since", default="24 hours ago")
    a = ap.parse_args()
    notes = {}
    for lane in LANES:
        out = sh(f"git log origin/{lane} --since='{a.since}' --diff-filter=A --name-only --format='@%ad' "
                 f"--date=format:'%m-%d %H:%M' -- 'docs/blueprints/batches/NOTE_*_To_Coordinator_*'")
        ts = None
        for line in out.splitlines():
            if line.startswith("@"):
                ts = line[1:]
            elif line.strip():
                notes.setdefault(os.path.basename(line.strip()), (ts, lane))
    corpus = sh("cat docs/blueprints/Blueprint_Issues_Tracker.md docs/blueprints/batches/NOTE_Coordinator_To_* "
                "docs/blueprints/batches/STEER_Coordinator_To_* docs/blueprints/batches/HANDOFF_Coordinator_To_* "
                "docs/blueprints/batches/STATUS_Coordinator_Queue.md 2>/dev/null")
    unanswered = 0
    for name, (ts, lane) in sorted(notes.items(), key=lambda kv: kv[1][0] or ""):
        seen = name[:-3] in corpus
        unanswered += not seen
        print(("  " if seen else "? ") + f"{ts}  {lane:<10} {name}")
    print(f"{len(notes)} notes, {unanswered} not referenced by any coordinator artefact")


if __name__ == "__main__":
    main()
