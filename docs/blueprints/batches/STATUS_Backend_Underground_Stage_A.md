<!--STATUS
state: LIVE
updated: 2026-12-19
current-answer: whole file
related-designs:
  - ../RESUME_Backend_Underground_Stage_A.md — the handoff this reports on
  - ../../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — §4.1 AS BUILT (the model, the authoring form, the deviations)
  - ../../designs/underground/PLAN_Buried_And_Moving_Buildings.md — stage A's tasks and the scenario
-->
# STATUS — backend, underground stage A (branch `backend-underground`)

Stage A is **DONE** (`2026-12-19`): `ug-earth-rules` passes both rows from t = 0, and every task's rails are green and red-proved. CE-3702 FIXED (the paused clamp waits while the terrain settles). CE-3700 FIXED — not a buried-room defect: the bunker template's 1.9 m door was below the 2.1 m the navmesh needs at any height; the bunker is now 2.2 m with a 2.1 m door (user-approved), lower walk-through openings are warned, and A7 ① is proved at six pit depths. Scenarios `front-bunker`, `ug-earth-rules`, `front-side-dugout`: 3 of 3 pass after it.

| task | rails (feature suite) | red-proofs (compiling mutation) |
|---|---|---|
| CE-3593 A1 | `TerrainWorldQueryTests.CE3593_*` ×4 (earth blocks ground→room and above→room, doorway clear, wall beside blocked, world answers as before away from the volume, 0 B, minimum earth refused naming 0.49 m) | rule off · footprint shifted · no cover check · per-query allocation |
| CE-3594 A2 | `BallisticsSystemTests.CE3594_*` (flies into the mouth, stops at the earth ceiling, stops at the earth beside the pit), `DroneImpactSystemTests.CE3594_*` | old ground test · drone crashes at the mouth |
| CE-3595 A3 | `CarKinematicsSystemTests.CE3595_*` ×2 (walks in through the doorway at floor level, tunnel under a river) | ground a candidate in a volume · `Ahead` · river step (`OnGround` alone is defence in depth) |
| CE-3596 A4 | `CraterTests.CE3596_*` | height ignored · crater ignored at the boundary |
| CE-3597 A5 | `BuildingLayoutTests.CE3597_*` | height ignored |
| CE-3598 A6 | `GameplaySpawnPointsTests.CE3598_*`, `TerrainEqsTests.CE3598_*`, `UnderFireNavTests.CE3598_*` | spawn on the ground · window into earth · eye over the ground (the in-earth cover test is redundant with `HasFloor` here) |
| CE-3599 A7 | `GroundBinsEqualityTests.CE3599_*` ×2 (cut area vs footprint-in-band +3.4 %, nothing else moves; no way into the room or the pit from the surface) | no cut · whole cell dropped |
| CE-3600 A8 | `TerrainWorldMergeTests.CE3600_*` + `NOTE_Backend_To_UnrealIg_Buried_Volumes.md` | no buried parts |

**Ids allocated:** CE-3700 (no floor-level door passage over a pit mouth - FIXED: the bunker's door below the navmesh headroom), CE-3701 (sound through earth), CE-3702 (a scenario cannot start a man in a buried room - FIXED). No rulings.
**Design updated:** `DESIGN_Buried_Buildings_And_Moving_Rooms.md` §4.1 (authoring form, deviations, gaps).
**Not done / open:** the A5 sound rail could not be made (CE-3701, sound through earth - open, filed). No editor pick for `buried-room` (ui).

**CE-3701 fixed** (sound through earth): see design §4.1; ear in a buried room, source over it ⇒ route via the doorway, StraightDb 80 (rails `SoundPathsTests.CE3701_*`).
