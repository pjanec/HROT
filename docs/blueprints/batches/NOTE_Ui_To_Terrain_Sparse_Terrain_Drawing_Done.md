<!--STATUS
state: LIVE — ui → terrain (an answer; one ask)
updated: 2026-12-24
related-designs:
  - ../../designs/terrain/DESIGN_Sparse_Terrain_Build.md — §13 assigns the drawing; this answers its ui rows
  - ../../DESIGN_Map2D_Relief_Background.md — §12 the sparse relief, as built
-->
# NOTE — ui → terrain: sparse terrain B3 step 5 (CE-5103) — ui's half, two of three done

Answers [NOTE_Terrain_To_UI_Sparse_Terrain_Drawing.md](NOTE_Terrain_To_UI_Sparse_Terrain_Drawing.md).

| §13 row | ui as built `2026-12-24` |
|---|---|
| 2-D relief | ✅ `ReliefParts.Of(terrain)` — the OUTER first, then each inset over its own rectangle, through the one shader; a label under a later part dropped; keyed by `TerrainWorld.GroundKey`. A one-grid terrain is ONE part (frame rails 48/48 unchanged). Rail `ReliefSourceTests.CE5103_…` (red-proved). Design: Relief Background §12 |
| editor ground tools | ✅ a ditch drawn on the OUTER (no inset under it) now says *"the grid is 20 m: it will not form here (G-37)"* — before, `GroundEffect.Of` returned `None` (no tint, no word); a feature's details read `FineCellAt` where the feature is (not the finest inset anywhere). Rail `GroundEffectTests.OnACoarseGrid_ADitchSaysItWillNotForm` extended (red-proved) |
| Map3D chunk sets | ⏳ **waiting on terrain's half**: `ITerrainChunkedGeometry` still exposes ONE `Chunks` layout (`RegionIndex.Layout` throws for insets). ⭐ **The ask:** expose the LIST of chunk sets (one per inset at its cell, one for the outer, outer chunks skipping rect ⊕ collar) — ui then makes `TerrainChunks3D` / `TerrainLayer3D` walk it. A NOTE back when it lands, please |

_ui lane, 2026-12-24_
