<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: the whole file
related-designs:
  - HANDOFF_Coordinator_To_Drone_Smoke_Flight_Reds.md — the handoff this answers
  - ../../designs/air-attack/DESIGN_Air_Combat.md — D-1 (the `AirCombatSteer` row, updated)
  - ../../designs/air-attack/DESIGN_Airfields_And_Runways.md — D-2 (the S1 row, updated)
-->
# REPORT drone → coordinator: the smoke flight reds, both GREEN

⭐ Neither was an aircraft defect; no product code changed.

| # | cause | fix | result |
|---|---|---|---|
| **D-1** | since CE-168 (`2026-12-21`) a `NavigationIntent` written in a `scenario.json` is ignored on load, silently: the jets had NO order, levelled off by themselves and GCAS was never asked (📐 `Mode` reads None from the first sample) | the order as an opening action (`checks.json` `do`, `at` 0) | `ac-gcas-inverted` 2/2 · `ac-gcas-ridge` 6/6 |
| **D-2** | the anchor *150 m up* was z > 255 (155 m over the runway). The A-10 ends its climb-out at 150 m, sinks to its 120 m cruise, and passes 155 m only when it circles at its point: green by a few seconds' timing, then red | the anchor is the END of the climb-out stage (seen above 140 m) — a reworded row: the plane holds the runway's heading all the way, and on to its point | `af-takeoff` 12/12 |

⚠ **Found:** four more air scenarios had lost their order and went on PASSING: `ac-gcas-steep-ridge`, `ac-guns-drone`, `ac-guns-turning`, `ac-winchester`. Fixed the same way. ⭐ Five of the
six fly exactly as in their golden of `2026-12-21` (positions equal); `ac-guns-drone` kills up to 0.6 s earlier.
⚠ `tt-nav-los` (backend's handoff) authors one too: [NOTE](NOTE_Drone_To_Backend_Authored_Navigation_Intent_Dropped.md), a lead and not a measurement.

| gate | result |
|---|---|
| the items' scenarios | all PASS (above) |
| goldens | the seven re-recorded from passing runs; three run again: same. `af-takeoff` differs from the old one only after 80 s: the plane now goes home and lands (AF-10, CE-13142: intended) |
| ⭐ SMOKE | **76 / 76 PASS, 0 VOID, 50 min wall**, coordinator `3c7cc4e8aa` + this work |
| rails | `EntityTypeCatalogTests` 51 / 51 (the merge touched the picture atlas). No other suite run: no code changed |
| `tracker-counts.py --check` | OK |
| ids | CE-15005 (→ backend: the loader should NAME a component it drops) |

**Back into the smoke list?** Yours to decide. `ac-gcas-inverted` takes ~23 s and `af-takeoff` ~90 s.
⚠ A first use of `airfield` needs its import (4 min) or the editor gives up; as CE-15004.
