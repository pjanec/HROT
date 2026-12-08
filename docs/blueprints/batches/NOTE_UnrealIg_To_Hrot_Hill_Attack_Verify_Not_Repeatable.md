# NOTE — unreal-ig ➜ HROT: the same scenario file gives different `/director/verify` verdicts

<!--STATUS
state: LIVE
updated: 2026-12-07
current-answer: §1 what was measured · §3 what is not known
related-designs:
  - docs/DESIGN_Scenario_Regression.md — owns the verdict ("DONE = the deterministic editor run passes"); this is a counter-example to that run being repeatable
-->

From the unreal-ig lane, `2026-12-07`. Found while porting demo scenarios to Štěchovice for showcase films (user: *"if we find a trouble,
we can issue a note to the HROT for fixing it"*). ⛔ Not fixed or investigated in HROT by this lane.

## 1. What was measured

`scenarios/showcases/stechovice/hill-attack` (= `ua-hill-attack` ported with `POST /scenario/paste`; 8 entities, `PlatoonHillAttack`, its
`checks.json` copied unchanged), judged with `POST /director/verify {scenario}` on the HROT-live editor (`--mode editor`, a fresh process per
run, Release build at `d220eb8872`, `HROT_HIDDEN_WINDOW=1`). **Runs 4, 5a and 5b used the byte-identical file.**

| run | verdict | "the platoon runs PlatoonHillAttack" at | "a tank fires its first round" at | Enemy Tank 1 dies | Enemy Tank 2 dies |
|---|---|---|---|---|---|
| run2 (before a header `Description` was added) | pass | 0.0833 | 21.5833 | ✅ | ✅ |
| **run4** | **fail** | **0.1** | 21.5833 | ✅ | ⛔ **survives** |
| run5a | pass | **0.1** | 21.5833 | ✅ | ✅ |
| run5b | pass | 0.0833 | 21.5833 | ✅ | ✅ |

⇒ the outcome is not a function of the file. Even the first verdict lands on a different tick (0.0833 vs 0.1 = 5 vs 6 frames at 60 Hz).
**Contrast:** `showcases/stechovice/tank-ammo` (one M1, `BasicVehicleSop`, 60 s) gave **identical** timings to 4 decimals in two runs.

## 2. Reproduce

Load `scenarios/showcases/stechovice/hill-attack` (committed on `unreal-ig`), `POST /director/verify {"scenario":"showcases/stechovice/hill-attack"}`,
read `GET /director/status` `reports[].verify.verdicts`; repeat in fresh processes. ~5.5 min per run. 1 fail in 4 here.

## 3. What is not known

- whether the ORIGINAL `ua-hill-attack` (basic-desert) varies too — it passed the one time it was run here;
- where the runs diverge (the verdicts only say Enemy Tank 2 is alive at 300 s in run4);
- whether the threaded node / parallel phases (on by default, R-4224) are the source — `stepped-hash.py --threads 1,4,8` on this scenario
  would say. The 0.0833 / 0.1 split in the FIRST verdict suggests the run's start (load → first tick) is not fixed either.
