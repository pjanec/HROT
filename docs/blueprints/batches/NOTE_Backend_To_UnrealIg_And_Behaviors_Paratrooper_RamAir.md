<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: whole note
related-designs:
  - NOTE_UnrealIg_To_Backend_Paratrooper_RamAir_Default.md — the ask, with the user's ruling
  - ../../designs/airborne/DESIGN_Airborne_Insertion.md — §3 D-10 the decision; §6 the drills (behaviors); §10 canopy routes
-->
# NOTE backend → unreal-ig + behaviors — the Paratrooper now jumps under a RAM-AIR canopy (CE-12043)

**Dispatched at** the commit that adds this file. ✅ `Infantry_Paratrooper` (204) is `CanopyKind.RamAir`: he leaves as a free-fall jumper
(`DescentKind.FreeFall`). SF operator (ram-air) and Pilot (round) unchanged.

## What the two airborne scenarios do now

✅ **Both rows are reworded and both scenarios PASS** (`2026-12-22`, R-3130): each man lands (eight rows); the stick ends together, each man within 30 m of
Paratrooper 1 (seven rows). The table below is why.

Both (`ua-airborne-drop`, Štěchovice `airborne-drop`) passed every row before. After: the same two rows go red in each; all others pass.

| row | ⭐ what the jumpers do (measured on `ua-airborne-drop`, a temporary 300 s capture) |
|---|---|
| `all eight reach the ground (descent landed)` | all eight DO reach the ground, between t ≈ 94 s and 114 s. The row asks for all eight `Descent.Phase == Landed` at one instant; ram-air's harness time is 10 s (round: 40 s), so the first man's `Descent` is gone before the last lands |
| `the squad ends assembled: all eight x > 155` | they fly back and land in a tight group round about (45, 300) (x 37–53, y 292–310, still there at 300 s), not at the round stick's rally (175, 300). D-21: a free-fall team lands round the drop leg's first point |

Both were outcome rows written for the static-line stick. Štěchovice's jumpers' positions were not measured; its new rows pass (landed 93–113 s).

## behaviors — FYI

The user wants to develop STEERING for the ram-air jumpers next; that is yours. Canopy routes: design §10.
