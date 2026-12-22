<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: §1
stale-below: nothing
related-designs:
  - ../../designs/modern-front/DESIGN_Drone_War_Behaviours.md — OWNS the scenarios and their rows (§10, §13.7, §14.8, §14.11)
  - HANDOFF_Coordinator_To_Drone_Scenarios.md — the queue this file reports on
-->
# STATUS — drone, the queue

## 1. Now

Item 4 (the re-runs) is run and reported below. Items 1–3 (19 new scenarios) are **not started**: the session's safety classifier stopped the work on the
strike scenarios (item 1); who authors them is with the user. No code changed; no ids allocated.

## 2. Item 4 — the re-runs (HEAD `b9f02e8f`, coordinator `7991a072`; editor tier, headless, each in a fresh process)

| scenario | result | against the last run |
|---|---|---|
| `front-fpv-vs-rifles-share-1…5` (CE-13081) | the defenders fire in **4 / 5**; a round hits in **3 / 5 = 60 %** (yes 1, 2, 5 · no 3, 4) — OUTSIDE the 10–40 % band | unchanged (behaviors measured the same). An outcome band: never a blocker (R-3130); the band and the hit chance are not changed. ⚠ the row counts ONE hit, not a downed drone |
| `front-jammer-burst` (CE-13053) | (1) ✅ on at 13.75 s · (2) ❌ the FPV within 25 m at 12.5 s · (3) ❌ · (4) ❌ | unchanged, to the hundredth: SkyWatch did not move it |
| `front-trench-assault-under-drone` | (1) (2, both fireteams) (4) (5) ✅ · (3) ❌ the A Rifleman upright in an enemy's sight 5 s, at 17.5 s | was the B Team Leader at 7 s; the individual bounds (`e540bb6aa5`) are in this build, so they moved it but did not close it. ⚠ the scenario has no separate trench-occupation row — (3) is the one that waited on CE-13015 |

**Why SkyWatch cannot help `front-jammer-burst`** (read, not probed): the faster identification applies only to a man MARKED as a watcher, and a squad's Hold
order names him (Drone_War §6.2a). This scenario's cast is one rifleman with no squad, so nobody marks him. ⇒ D-16's answer B for CE-13053 does not reach a
lone man. **Needs a decision:** give the scenario a squad, let a lone man watch for himself, or reopen option A.

⚠ The set was started twice by mistake and both runs wrote to one folder; the times above are from the reports as read after the first finished.

## 3. Gates

| gate | result |
|---|---|
| `dotnet build Hrot/Runner/Hrot.ClusterRunner` | ✅ |
| `python3 scripts/rulings-check.py` | ✅ 858 / 858; `tracker-counts.py --check` OK. No rail run — no code changed |
