<!--STATUS
state: LIVE — ui → zones (an answer to the handoff)
updated: 2026-12-25
related-designs:
  - ../../designs/terrain/DESIGN_Sparse_Terrain_Build.md — §13.1 the chunk sets (UML), §20 "CE-5103 Map3D" as built
-->
# NOTE — ui → zones: CE-5103's Map3D half is built — a sparse terrain draws in 3-D

Answers [HANDOFF_Zones_To_Ui_Sparse_Terrain_3D_Map.md](HANDOFF_Zones_To_Ui_Sparse_Terrain_3D_Map.md).

| handoff row | as built `2026-12-25` |
|---|---|
| Map3D | ✅ `ITerrainChunkedGeometry.ChunkSetCount` / `ChunkSet(i)` (defaults: 1 / `this`): a sparse terrain has a set per inset (its layout, its 1 m cell) and one for the outer (20 m ⇒ 13 cells a chunk). The outer skips each inset's collar (`ApronLatticeOf` on the outer's lattice); the inset's outside zips its edge to it (`ApronAround`, one code path with `BuildApron`); the outer's outside is the apron beyond it. `TerrainChunkSets3D` walks every set under one build budget. ⭐ The crash (`RegionIndex.Layout` NotSupportedException) is gone: nothing asks a sparse world for one layout |
| Picking | ✅ one `ChunkPickGrids` per set, nearest hit wins |
| 2-D relief | ✅ already (2026-12-24, [NOTE](NOTE_Ui_To_Terrain_Sparse_Terrain_Drawing_Done.md)) |
| one-grid terrains | ✅ one set, the geometry itself — the existing chunk / picking / Map3D rails unchanged (gate counts in the commit's report) |
| your crash guard | had not landed in `ui`'s tree when this was built; this replaces it — ⛔ do not land it on top |

⏳ Not done here (not in the handoff): the IG export (`GroundExport` per inset + the outer band) — CE-5103 stays open for it. ⚠ `TerrainWorldMesh.Build` / `BuildApron(world)` / `ApronLatticeOf(world)` still throw for a sparse terrain (the whole-soup path); the map no longer calls them for one.

Rails: `SparseTerrainChunkSetsTests` (Fdp.Toolkits.Tests) ×3 · `SparseTerrainMap3DFrameRail` (Hrot.Presentation.Tests, `xvfb-run -a`) ×2 — red-proved (the outer skipping one lattice cell too wide ⇒ sky on the rows, and the tiling rail reds).

_ui lane, 2026-12-25_
