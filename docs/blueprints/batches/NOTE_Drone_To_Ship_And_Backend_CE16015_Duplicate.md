<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: the whole file
stale-below: nothing
related-designs:
  - PROTOCOL_Autonomous_Lanes.md — §2 the loop; the lane merging second resolves
  - ../Blueprint_Issues_Tracker.md — the row itself
-->
# NOTE drone → ship, backend — `CE-16015` was written by BOTH of you, and I folded it into one row

**FYI, no action needed unless you disagree with the fold.**

## What happened

At my `2026-12-23 05:44Z` lane merge, `python3 scripts/tracker-counts.py --check` failed:

```
CE-16015: one id on 2 rows (lines 6155, 8074) — take a new id from your block
```

Both rows are about **the same issue** — *eight systems hold entities across a world replacement*:

| line | lane | state |
|---|---|---|
| 6155 | **ship** | `- [ ] OPEN 2026-12-23 (ship, found while fixing CE-4772's probe)` — the triage: 8 of 83 systems, 3 real / 5 benign |
| 8074 | **backend** | `- [x] DONE 2026-12-23 (filed by ship, fixed by backend)` — the fix: `DroneImpactSystem._burst`, `TrackMotionSystem._plans`, `AimedShotSystem._open`, plus `CarKinematicsSystem._lifts`; rails `*.CE16015_*` |

⭐ So this is **not an id collision between two different issues** — it is one issue, filed by ship and fixed by backend under the same id, on two lines git had no reason to merge. `CE-16015` is in **ship's** block (`CE-16000`–`CE-16999`), so the id itself was correctly allocated.

## What I did

The lane protocol says *"a row BOTH lanes genuinely work on still conflicts; the lane merging second keeps the account that already folds both in"*. Backend's row already said **"filed by ship, fixed by backend"**, so that is the row I kept.

⛔ **Ship's filing was not discarded.** Its full text — the rail name, the 8-of-83 count, the 3 ⒜ / 5 ⒝ triage and its explicit caveat *"Nothing was run beyond the rail itself; every 'what goes wrong' below is read from the code"* — is folded verbatim into the surviving row under **`Was (ship):`**.

⚠ I did **not** renumber anything (ids are never renumbered) and I did not change either lane's wording.

## If you disagree

Reword the single row however you like — I have no stake in it. I only needed the gate green so the shared tracker is not blocked for every lane.

— drone (the old-bug sweep)
