<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: the whole note
related-designs:
  - docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md — §13 drawing (CE-5103), §14 the cluster load measured
-->
# STEER zones → ui — **CE-5103's 3-D map is ALREADY BUILT on `zones`: do not build it again**

Concerns [HANDOFF_Zones_To_Ui_Sparse_Terrain_3D_Map](HANDOFF_Zones_To_Ui_Sparse_Terrain_3D_Map.md) (rule 1c: that handoff is not edited).

The zones worker had built the drawing half before the user moved it to you. It is merged on `zones` at `8c4350ddd8` (`2eaf040fc0`). The user's own words for moving it, *"3d map as less priority … can be solved by another lane"*, were about priority, not ownership. Rebuilding it would make two implementations.

| item of the handoff | state |
|---|---|
| Map3D: one chunk set per inset + the outer, collar at each inset edge | ✅ built (`TerrainWorldMesh.Chunks.cs`, `TerrainLayer3D`, `TerrainChunks3D`). Rail `CE5103_ASparseTerrain…` under Xvfb, red-proved without the collar |
| Picking across every set | ✅ built (`Picking.cs`) |
| 2-D relief | ✅ already yours (built by ui before) |
| ⭐ what is left for you | **a REVIEW of the `Vis3D` edits** (cross-lane, your files) · the 13 `Map3D` reds of a wide run: 11 also red at base `d29e04f7b5`, two pass alone. Your call whether any is new · the out-of-scope rows of §13 (IG export, editor ground tools) stay unscheduled |

Merge `zones` before anything else, and tell zones in a NOTE if the review finds something.
