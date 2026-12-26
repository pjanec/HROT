<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: §1 the items · §2 the gates
related-designs:
  - HANDOFF_Coordinator_To_Behaviors_Smoke_Reds.md — the handoff this answers (dispatched at `3c7cc4e8aa`)
  - ../../DESIGN_Scenario_Regression.md — §23 smoke
-->
# REPORT behaviors → coordinator: the behaviour smoke reds (B-1 … B-5)

Started at `5b6ab6d95` (merged `coordinator@3c7cc4e8aa`); scope frozen there. Handed back at `behaviors` HEAD after this file.

## 1. The items

| # | scenario | outcome | commit |
|---|---|---|---|
| B-1 | `uf-alone-under-fire` | ✅ **7/7 at HEAD — not reproduced** (no change; a guess about the CE-6595 bound was measured wrong and dropped) | — |
| B-1 | `df-lone-soldier-reflex` | ✅ 7/7 — **fixed**: idle life (CE-2368) stepped the `InertSop` man 1–2 m; `InertSop` now holds idle life (`RestlessHolds`, through `StressModel.IsInertSop`, CE-4652). AQ103 row B | `e855b1a42` |
| B-1 | `rf-pinned-in-open` | ✅ 4/4 — **row reworded (R-3130)**: the Gunman fires on the PLACE Pinned lies (aim z 0.14, a prone chest), the shot record names no target; the row now judges the aim | `03b57a4d8` |
| B-2 | `pe-steps-round-corner` | ✅ **3/3 at HEAD — not reproduced** | — |
| B-3 | `ua-civ-routine-alarm` | ✅ 8/8 — **row reworded (R-3130)**: "both calm" was impossible — Near Civilian 1 is still alarmed (15 s after the firefight, realistic) when the scenario wounds him at 25 s; the row judges the unhurt one | `ab5967fdf` |
| B-4 | `agg-split-keeps-order` · `agg-squad-holds-house` | ✅ PASS both — the squad is **9 men** since CE-4953 (12-13): the 10-man rows were stale (`6000d0b15`); and **CE-2610 fixed**: the handover's Defend lacked `InPlace`, so the play marched the posted men out of the house for 13 s (`97b01944b`, `OrderReissue.WithPlannedPosts`; DP3-D ②) | `6000d0b15` · `97b01944b` |
| B-5 | `front-trench-occupy` · `front-trench-assault-under-drone` · `front-trench-exit` | ⛔ **still red — diagnosed, a decision for the user** (CE-13206): a defender's cover search re-runs every 3–6 s and shuffles him 1–2 m along the trench, exposed each time (stood 0.6 s, a 3 m crouched move of 4 s). Lean ①: hysteresis on the cover search (keep cover unless clearly better and > a few metres off). Not built | `9b54285d1` (measurement) |

⭐ Back into the smoke list: the coordinator's call — every B-1 … B-4 scenario passes at HEAD.

## 2. The gates

| row | command | result |
|---|---|---|
| each item | `NO_BUILD=1 JOBS=1 scripts/scenario-regression.sh <name>` | as §1 |
| rails (T-1) | `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 dotnet test Hrot.SimHost.Tests --no-build --filter …` | idle life + stress 48/48 (B-1); SquadManeuverTests 505/505 (CE-2610) — each new rail red-proved by a compiling mutant |
| ⭐ row 9 | `NO_BUILD=1 JOBS=1 scripts/scenario-regression.sh --smoke` | **76 / 76 PASS** (74 + 2 windowed), 0 VOID, ~61 min wall, at `9b54285d1` |
| ids | `tracker-counts.py --check` | OK. Allocated: **CE-2610** (behaviors block). A duplicate CE-5103 row (a tracker merge artefact of mine) removed |
| CAPABILITIES | trench line already ⏳ (`front-trench-occupy`, `front-trench-exit`) | no ✅ to correct |
| merge | `coordinator` NOT merged at the end | its atlas page `entities-3.jpg` conflicts with ours (two lanes each added a picture) — a re-pack with both (`scripts/thumbnails.py`), not a hand merge |

## B-5 follow-up `2026-12-26` (after the user approved lean ①, R-4444)

| | |
|---|---|
| built | `bf834961e` — a man back in TakeCover keeps the hide he stands on against a point under `MinRelocateMetres` (and the memory keeps that hide through Choose); `fe843f952` — the same for a man in cover with no remembered hide. Rails `PeekAndFireNodesTests.CE13206_*`, red-proved; SimHost 703/703 and PeekAndFire + TacticsTrees + Stress 231/231 under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1` |
| ⛔ scenario | `front-trench-occupy` row 3 still red at the SAME 34.75 s, the A Rifleman (two runs, `20261226-115721`, `20261226-123128`) |
| 📐 why (live probe) | the 617 → 620 move still runs (no fighting position, no cover point at his spot ⇒ neither branch fires); the 5 s upright is a STANCE PEEK — standing at 620 from 21.6 to 25.9 s live — rise + `ExposeFor` + drop |
| open | ⏳ the two other trench scenarios not run; world-guard run, the map box and `--smoke` not done — waiting on the user's call (CE-13206 row) |

## B-5 evening `2026-12-26`

| scenario | result | what fixed it / what is open |
|---|---|---|
| `front-trench-occupy` | ✅ 4/4 | `d93b24116` bay hand-out posts the ninth man · `0d935ec15` the exposed cue passes over a man in a fighting position (user ruling) · `da1565a3b` a bound drops its blend early |
| `front-trench-assault-under-drone` | ✅ 6/6 | `cc2ad4b55` no kept spot off his post · `6e6d6a787` casualty care leaves a posted coverer on his post |
| `front-trench-exit` | ⛔ 2/4 | row 4 red as at dispatch; ⭐ row 3 newly red (6 out by 198.5 s, not 135 s). A/B: not the casualty-care Stay, not the bay hand-out alone — open, CE-13206 row |
| row 9 SMOKE (evening) | ✅ **77 / 77** (75 + 2 windowed), 0 VOID, ~63 min (20:42–21:45), at `f9e30a868` + the lanes merged since | after every B-5 fix of the day |
