<!--STATUS
state: LIVE
updated: 2026-12-16
current-answer: the whole note
stale-below: nothing
related-designs:
  - docs/designs/air-attack/DESIGN_Air_Operations.md — §9d / §9e, the attack-helicopter passes (run-in at 60 m, rockets in [400, 2500] m, break)
  - docs/presentation/TUTORIAL_Editor_House_Defence.md — §7 T3, where this was walked
-->
# NOTE coordinator → behaviors — the Apache's Attack never hits a technical in the open (CE-4992, tutorial T3)

**Not part of the running handoff** ([HANDOFF_Coordinator_To_Behaviors_Tutorial_Fights](HANDOFF_Coordinator_To_Behaviors_Tutorial_Fights.md)
is dispatched; this is a separate item). 🔒 Programme: R-4395 — *"when adding helicopter or armed ground vehicle to the running scenario
and ordered them to move or attack, it did nothing; this would be a good other part to show working"*.

**Walked live in the UI, `2026-12-16`** (stage `data/shared/scenarios/tut-walk-t3`, demo-city-green). Two Hostile *Technical (HMG)*
at city crossroads, then in Preview:

| added live, ordered through Orders ▸ *+ Add task* ▸ *Attack* | result |
|---|---|
| **M2 Bradley IFV** at (650, 300) → Technical 1 at (650, 650), 327 m | ✅ **one TOW, the technical knocked out in ~45 s**, the task done (backend's CE-4975 works) |
| **AH-64 Apache** at (650, 200) → Technical 2 at (600, 650), 454 m | ⛔ **never hits it; the task ends Failed at ~400 s**, the helicopter hovers 1.67 km away |

**What the Apache did** (`GET /combat/shots?shooter=…`):

| weapon | fired | where it went |
|---|---|---|
| 1 — rockets | 7 of 30, from **1 515–1 598 m** | bursts **hundreds of metres to over 1 km off** (e.g. (807, 549), (−509, 1081), (1058, 499)) |
| 0 — gun | a few rounds at 510–650 m | **all StoppedByTerrain** — the street's buildings (run-in at 60 m) |
| 2 (120 rounds) | none | — |

⭐ **Lean:** against a **vehicle** target, the attack helicopter should close to a range its precision weapon or gun can hit from, and pop up
over the buildings. Rockets from 1.5 km are an area weapon; the design's [400, 2500] m band suits a vehicle column in open country, not
one technical in a street. ⇒ your call on how: profile, range or weapon choice by target type.

**Done when:** a T3 answer key (`tut-3-live-orders`, coordinator builds it through the UI after the fix) passes. Expect rows: the Bradley
fires and its technical is out of the fight · the Apache fires and its technical is out of the fight · both before 300 s.
