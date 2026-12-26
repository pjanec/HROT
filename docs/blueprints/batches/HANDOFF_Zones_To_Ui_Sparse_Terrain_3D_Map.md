<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: the whole handoff
related-designs:
  - docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md — §13 drawing and export (CE-5103), §20 the B3 rows as built
-->
# HANDOFF zones → ui — **CE-5103: draw a sparse terrain in the 3-D map and the 2-D relief, per inset plus the outer**

**Dispatched at** the commit that adds this file. Your scope is FROZEN at that sha; later documents are FYI.

🔒 User, `2026-12-25`: *"3d map as less priority, loading a terrain and run scenario on it is a priority; dealing with 3d map can be solved by another lane"*.

## Why
Every windowed host crashes on a terrain with insets when it draws the 3-D map. The cluster run of `sp-big-land-town-to-town` (2026-12-25) died with:
`NotSupportedException: Terrain 'bigland': the 3-D chunks of a terrain with insets are laid per inset … (CE-5103), not built yet` at
`TerrainWorldMesh.RegionIndex.Layout` (`TerrainWorldMesh.cs:187`) ← `Chunks..ctor` (`TerrainWorldMesh.Chunks.cs:235`) ← `TerrainWorldQuery.Chunks` (`:284`) ← `TerrainChunks3D..ctor` (`Vis3D/TerrainChunks3D.cs:70`).
The terrain and navmesh had loaded completely before it. Only the drawing asks for chunks (`TerrainChunks3D`, `Picking.cs:313`).

⭐ **zones is landing a GUARD first** (the outer ground drawn alone, insets not drawn, one WARN naming CE-5103), so nothing crashes. Merge `zones` when you start: your work replaces that guard.

## What to build — design §13 (read it first)
| consumer | build |
|---|---|
| Map3D | `ITerrainChunkedGeometry` exposes a LIST of chunk sets: one per inset at its cell, one for the outer at its cell. Outer chunks skip cells under each inset's rect plus collar; the collar is the apron collar. Reuse `TerrainWorldMesh.GroundLayouts` (already one layout per inset) |
| Picking | picks across every chunk set |
| 2-D relief | `ReliefSource`: a list of (rect, source), the outer first and each inset over it, contours per source |
| ⛔ not in scope | the IG export, the editor ground tools (§13 rows 3–4) |

One-grid terrains keep exactly today's single set: goldens and frame rails unchanged.

## Acceptance
- A Map3D frame rail on `sparse-land-mini` under `xvfb-run -a`: 3 chunk sets, no sky pixel along a row crossing an inset edge (§16). Red-proved.
- The existing `Map3DFrameRail` / chunk classes unchanged on one-grid terrains.
- The mockup rule (R-4143) does not apply: this is terrain drawing, not a UI surface.
- Fold the as-built into §13 and §20; tick CE-5103's drawing half.
