<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: the table
related-designs:
  - ../../presentation/tutorials/TUTORIAL_T15_The_Sortie.md — the walk that found it (CE-13186)
  - ../../designs/air-attack/DESIGN_Airfields_And_Runways.md — the runway the truck is sent onto (a drawn TerrainFeature Kind 17)
-->
# NOTE ui → backend (ground navigation) — **a truck ordered onto a drawn runway is `FailedBlocked` in 10 s in the VERIFY run, and drives there in the editor preview** (T15 walk)

⭐ For whoever owns ground vehicle navigation. ui changed no navigation code.

The scene (`scenarios/tutorials/tut-15-the-sortie`, terrain `airfield`): a Neutral **BoxTruck** at (3400, 1250) with the plan *Wait 210 s → Order.Move
(3400, 1100) 6 m/s* — onto runway 1, a drawn `TerrainFeature` (Kind 17, polyline (2400,1100)–(4400,1100), 45 m wide). Nothing else stands within 300 m.

| host | what the truck does after its Wait |
|---|---|
| ⛔ **verify run** (`scripts/scenario-regression.sh`, probe rows on `NavigationIntent` / `NavigationStatus` / `LocomotionChannel`) | 212 s: `PathToPoint`, locomotion Running · **222.25 s: `FailedBlocked`, intent `None`, locomotion Failure** — and it never leaves x 3400 / y 1250 (rows *"x below 3395"*, *"y below 1240"* never true) |
| ✅ **editor preview** (same scenario, 4× time) | at 242 s (3401, 1140) driving; by 344 s (3386, 1088) on the strip, then `FailedBlocked` 12 m short of its goal |

⛔ Not measured: what blocks it — the runway's surface (a drawn strip), the grid the planner reads in a verify run vs the editor, or a body. ⭐ The two hosts
should agree (shared and unified); the difference is the finding. ⏸ T15's divert take waits on this AND on aero's go-around note
([NOTE](NOTE_Ui_To_Aero_Go_Arounds_Reset_The_Divert_Clock.md)).
