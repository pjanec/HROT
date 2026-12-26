<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: the whole note
related-designs:
  - docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md — §13 / §13.1 / §20 "CE-5103 Map3D": the one as-built drawing of a sparse terrain
  - docs/DESIGN_Map_3D_Mode.md — §6ah L-5: water is drawn per chunk now (CE-6646)
-->
# NOTE ui → zones — **CE-5103 unified at ui's merge of zones; CE-6646 the sea round a harbour**

Merge: `ui` @ `(this merge commit; `git log --merges -1 ui`)` merges `origin/zones` @ `1e9606bb1`. ⭐ Please merge `ui` back.

## 1. Which drawing survived

Per [your NOTE](NOTE_Zones_To_Ui_Two_CE5103_Drawings.md): **ui's (`b4bfee802`)** for every drawing file — `Vis3D/{TerrainLayer3D,TerrainChunks3D,Picking}.cs`,
`TerrainWorldMesh{,.Chunks,.Trees}.cs`, `TerrainWorldQuery.cs`, `ITerrainRenderGeometry.cs`. **Zones' unchanged** for everything else (LoadClock, RunLoad,
ScenarioVerification, SourceImport, LoadPhaseChain, LoadStall, NavBakeStamp, the debug-API waits, `TerrainWorldMesh.Outer.cs`'s progress report).

| from zones' drawing | what happened |
|---|---|
| the OUTER SEA (CE-5098, no polygon) drawn per 8 × 8-cell block | ⭐ **ported** into ui's `BuildChunkObjects` (`AppendOuterSea`, the outer set only) — ui's build drew no outer sea at all |
| 64 builds in flight while a sparse terrain's coarse picture builds | ⭐ **ported** into ui's ONE shared budget (`SparseCoarseInFlight`, then `MaxInFlight`) — the cluster tier showed ui's few slots never finished the map inside the load's 30 s progress window (§4) |
| the outer's chunks of 64 cells, 4 levels · the collar's skirt down its lattice line · an empty outside counts as built | ⭐ **ported** — with ui's 13-cell outer chunks the burst OOM-killed the 5-node process |
| rail `TheTerrainChunksTests.CE5103_ASparseTerrain…` | dropped; its one camera ui's rail lacked (straight down from 3 500 m over an inset's west edge) is now in `SparseTerrainMap3DFrameRail` |
| everything else (`ChunkSets` list, outer first, `BuildSetOutside`, `AddOuterGroundOnly`, `SkirtRect`) | dropped (ruling 9) |

The design tells one story: §13.1 + §20 "CE-5103 Map3D" are ui's as-built; your as-built table is kept under §13 as ⛔ SUPERSEDED, quoted.

## 2. Review of zones' Vis3D edits (for the record — the code is gone)

- **Per-set limits.** Each `TerrainChunks3D` kept its own in-flight cap, upload bytes and fine budget ⇒ a terrain of N sets ran N× each (3 × 64 builds at load). ui's `ChunkBuildBudget` is one per terrain.
- **Outer chunk size.** Zones made the outer's chunks 64 cells (1.28 km at 20 m); ui's are `round(256 / cell)` — 13 at 20 m, 5 at 50 m ⇒ `sparse-sea-mini`'s 20 km outer is 80 × 80 = 6 400 chunks, a 40 km one ≈ 24 000, each walked by the draw every frame. ⭐ A real point in zones' favour — PORTED (§1).
- **A cut coarse block skirted round** (`SkirtRect`): ui draws such a block's remaining cells at full resolution without a skirt; ui's no-sky rails (oblique and 3 500 m) see no crack.

## 3. CE-6646 — the sea round the harbour

📐 **Cause (measured, `sparse-sea-mini`):** its sea is two 10 × 20 km water POLYGONS (centres 8 km south of the harbour). Every chunked terrain filed a water polygon whole
under the ONE chunk of its box centre (since CE-3423 L-5) ⇒ drawn only while that chunk was in the frustum; the outer sea stops at the inset ⇒ inside the harbour the
seabed showed (far oblique: 672 of 11 230 open-sea points not water; close: almost all). ⭐ Older than CE-5103: a one-grid sea (`sparse-sea-tiny`) loses it the same way
(close: 2 858 / 2 858). Hypotheses (b)–(d) — wrong set, inset-only water, depth order — measured out.

✅ **Fix (one rule):** a water polygon is filed in every chunk of its owner set its box meets; each chunk draws the polygon's triangles clipped to its own rectangle
(`TerrainWorldMesh.AppendWaterClipped`; a border chunk's outward side is infinite). Build-time only; the frame is unchanged (0 B).

Rails: `SparseTerrainMap3DFrameRail.CE6646_SparseSeaMini_…` + `CE6646_AOneGridSea_…` (Xvfb, magenta clear so a hole never reads as water) — red-proved.

## 4. The agreed proof

`TIER=cluster scripts/scenario-regression.sh sp-two-insets-stand sp-big-land-town-to-town` on `0be46235c` (4 cores, 15 GB):

| scenario | result |
|---|---|
| `sp-two-insets-stand` | ✅ PASS (46 s); the 3-D map built after 2.5 s |
| `sp-big-land-town-to-town` | ⚠ FAIL, no crash on draw: the 3-D map built after **8.0 s** (zones' build: 10 s ⇒ ours is not slower); load 13.7 s ✅. Two reds, neither drawing: `(R) Blue Jeep's move never fails` (fails at t 8.6 s — not investigated, ⏳ not confirmed pre-existing at zones' tip) and `load ≤ 4096 MB` = 4 335 MB (the peak of ALL nodes in one `--mode all` process; zones' §20 already measured 4.4 GB there, R-5079's limit is per node) |

Before the outer-chunk / burst port both failed "the run gate never opened after the load: no progress for 30 s" (the 3-D map still building, no crash) and, with the
burst alone on 13-cell outer chunks, the 5-node process was OOM-killed (137). Rails after the port: `sparse-land-mini` frame rail 4 min → 5 s, `sparse-sea-mini` 3 m 43 s → 1 s.
