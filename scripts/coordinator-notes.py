#!/usr/bin/env python3
"""Every NOTE_*_To_Coordinator_* note on any lane branch that the coordinator has not READ — no time window.

    python3 scripts/coordinator-notes.py                  # list the unread (exit 1 if any)
    python3 scripts/coordinator-notes.py --ack NOTE_X ... # mark notes read (after answering / routing them)
    python3 scripts/coordinator-notes.py --ack-all        # mark every listed note read (only after reading them all)

A note is READ when its name is in the ledger docs/blueprints/batches/STATUS_Coordinator_Notes_Read.md, or a
coordinator-WRITTEN artefact (coordinator notes / steers / handoffs, the status queue) names it. ⛔ NOT the tracker: lanes write
it too, and a lane's own row linking its note made a blocked note look answered (2027-01-02, behaviors' CE-13489).

Why no time window (user, 2027-01-02: "How to make you not missing notes?"): the hourly check read only the newest notes,
then a --since filter missed backend's 05:31 note that was pushed hours later. Presence on a branch is the only test that
cannot be outrun by a late push. Run `git fetch` first (this script does not fetch). The hourly check runs it and does not
finish while it lists anything.
"""
import argparse, os, re, subprocess, sys

LANES = "coordinator ui tutorial behaviors backend unreal-ig terrain aero drone ship windebug".split()
LEDGER = "docs/blueprints/batches/STATUS_Coordinator_Notes_Read.md"
GLOB = "docs/blueprints/batches/"
PAT = re.compile(r"^NOTE_.+_To_Coordinator_.+\.md$")


def sh(cmd):
    return subprocess.run(cmd, shell=True, capture_output=True, text=True).stdout


def notes_everywhere():
    found = {}
    for lane in LANES:
        for path in sh(f"git ls-tree --name-only origin/{lane} {GLOB}").splitlines():
            name = os.path.basename(path)
            if PAT.match(name) and "Coordinator_To_" not in name.split("_To_Coordinator_")[0]:
                found.setdefault(name, lane)
    for name in os.listdir(GLOB):
        if PAT.match(name):
            found.setdefault(name, "working tree")
    return found


def ledger():
    if not os.path.exists(LEDGER):
        return set()
    return set(re.findall(r"NOTE_[A-Za-z0-9_\-]+", open(LEDGER).read()))


def ack(names):
    have = ledger()
    new = [n[:-3] if n.endswith(".md") else n for n in names]
    new = [n for n in new if n not in have]
    if not os.path.exists(LEDGER):
        open(LEDGER, "w").write("<!--STATUS\nstate: LIVE\nupdated: 2027-01-02\ncurrent-answer: the list\n-->\n"
                                "# The notes to the coordinator that it has READ (scripts/coordinator-notes.py --ack)\n\n"
                                "One name per line; appended, never edited. A note not here and not named by a coordinator artefact is UNREAD.\n\n")
    with open(LEDGER, "a") as f:
        for n in sorted(new):
            f.write(f"- {n}\n")
    print(f"marked read: {len(new)}")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--ack", nargs="*")
    ap.add_argument("--ack-all", action="store_true")
    a = ap.parse_args()
    if a.ack:
        ack(a.ack); return 0
    read = ledger()
    corpus = sh(f"cat {GLOB}NOTE_Coordinator_To_* {GLOB}STEER_Coordinator_To_* "
                f"{GLOB}HANDOFF_Coordinator_To_* {GLOB}STATUS_Coordinator_Queue.md 2>/dev/null")
    unread = sorted((lane, n) for n, lane in notes_everywhere().items() if n[:-3] not in read and n[:-3] not in corpus)
    if a.ack_all:
        ack([n for _, n in unread]); return 0
    for lane, n in unread:
        print(f"? {lane:<12} {n}")
    print(f"{len(unread)} unread notes to the coordinator")
    return 1 if unread else 0


if __name__ == "__main__":
    sys.exit(main())
