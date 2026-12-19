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

Stage A is **built except one proof**: the buried room's door path in the navmesh (CE-3700). CE-3702 is FIXED (the paused clamp waits while the terrain settles); `ug-earth-rules` passes, both rows, from t = 0. Every other rail of every task is green and red-proved.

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

**Ids allocated:** CE-3700 (no floor-level door passage over a pit mouth), CE-3701 (sound through earth), CE-3702 (a scenario cannot start a man in a buried room - FIXED). No rulings.
**Design updated:** `DESIGN_Buried_Buildings_And_Moving_Rooms.md` §4.1 (authoring form, deviations, gaps).
**Not done / open:** A7 condition 1 (CE-3700). The A5 sound rail could not be made (CE-3701).
