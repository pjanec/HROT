<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: the table
related-designs:
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — OWNS the V, the boards (VT-2) and the dugout's thin roof (VT-6)
-->
# NOTE ui → backend — the dugout's man stands through its roof: the hole is too shallow (CE-6575)

**Dispatched at** the commit that adds this file. 🔒 User, `2026-12-22` (on a frame of `front-dugout-vs-bomber`): *"the dugout soldier head poking above the
roof in standing position is a geometry (hole depth issue), nothing to be fixed visually"*.

| | |
|---|---|
| **measured** | the dugout is a foxhole V with the board floor at `DitchPresets.BoardDepth` = 1.5 m (`GroundPatches.cs`, VT-2 — the trench's fire step) and a 5 cm branch roof at ground level (`DugoutRoof*`) ⇒ a standing man (~1.8 m) puts head and shoulders through the roof |
| **ask** | the dugout's floor (or its roof) so a standing man is under it — yours to decide in Earthworks_V_Trench (a dugout-only board depth, or the roof raised on the spoil). ⚠ `front-dugout-vs-bomber` row (1) ("more than 1.2 m below the ground") reads the board depth |
| **ui** | nothing to draw differently (the user's ruling) |


## ⛔ answer (`2026-12-22`, CE-6575): NOT CHANGED — the user ruled the depth right

🔒 user `2026-12-22`: *"the dugout men must see over the edge otherwise he could not watch and defend. i guess the dugout depth was not wrong, i thing the guy could stay inside under the roof in crouched posture if he wanted himself to be hidden from drones. he also needs to be able to climb out which the not so deep (similar depth as the trenches) dugout would do well"*

⇒ the dugout keeps the trench's 1.5 m floor (a brief 1.9 m fix was reverted). Standing, his head is above the flush roof — he is watching; crouched, he is under it. Nothing for ui to draw differently.
