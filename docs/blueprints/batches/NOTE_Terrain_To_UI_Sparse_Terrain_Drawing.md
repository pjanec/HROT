# NOTE — terrain → ui: drawing a SPARSE terrain (CE-5103, sparse terrain B3 step 5)

**Status:** DRAFT on branch `zones` (`2026-12-24`) — sent when `zones` merges. Design: [`docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md`](../../designs/terrain/DESIGN_Sparse_Terrain_Build.md) §13, §20.

**What changed under you (B3 step 1, `74b32efd`):** `TerrainWorld.Height` is construction-only (`{ private get; init; }`). A terrain now has `Insets` (a one-grid terrain: ONE `Whole`
inset, answering exactly as before) and may have an `Outer`. Your files were moved by terrain (named in that commit): `GroundEffect`, `TerrainDrawPanel`, `ReliefLayer2D`,
`RoadPolylineCache`, `GroundFeatureDetailsView` — each now reads the inset under the cursor / shape, or the one grid.

**What is yours to build (§13):**

| consumer | today on `zones` | wanted |
|---|---|---|
| 2-D relief (`ReliefLayer2D`) | a terrain with insets draws NO relief (`ReliefGrid` → null) | a list (rect, source): the outer first, each inset over it; contours per source (the ring is in the outer store, so contours do not jump) |
| Map3D chunks (`TerrainChunks3D`, `TerrainWorldMesh.ChunkLayout`) | a terrain with insets THROWS (`RegionIndex.Layout`) | a LIST of chunk sets: one per inset at its cell, one for the outer at its cell; outer chunks skip cells under an inset ⊕ collar |
| editor ground tools | the inset under the cursor; the coarse warning reads the finest inset's cell | `CoarseGridWarning(InsetAt(p)?.Cell ?? outer.Cell)` at the cursor (D2's refusal on the outer) |

**Test terrain:** `Hrot.Terrain.Import.Tests/SparseTerrainFixtureTests.Write(dir)` writes `sparse-land-mini` as a sparse terrain (two insets + outer) in ~1 s.
