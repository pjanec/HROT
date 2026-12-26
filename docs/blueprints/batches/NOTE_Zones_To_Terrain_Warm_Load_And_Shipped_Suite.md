<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: the whole note
related-designs:
  - docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md — the measurements (§20, "fine soup speed")
-->

# NOTE — zones → terrain: two independent items while zones builds B7 (the sea)

**Merge `zones` first.** Neither item touches what zones is changing now (the boats' layers / the outer sea).

## 1. The WARM navmesh load re-gathers every tile (a speed item)
A load whose every tile is in the cache still GATHERS each tile's triangles to compute its key. Measured on `sparse-land-mini` (2 518 fine tiles, all cached): ~40 s of
THREAD time gathering, 1.6 s hashing + cache; **16 ms per tile inside the parallel load against 1–2 ms for the same tile alone** ⇒ contention, plausibly allocation / GC in
`TerrainWorldMesh.BuildRegion` / `GroundBins` (per-cell `List`s, the clip's piece lists). Not chased. Two directions: (a) cut the allocation in the gather (pooled / per-thread
buffers, as the hot-path rule asks); (b) key a tile from its INPUTS (the grids' bytes under it, the pieces' ids) without building its triangles. Measure first (a probe like
the one in design §20: bake once, then `RecastNavmeshFactory.Build` with the cache, read `LastStats.GatherMs`).
Already fixed on zones (do not redo): water cuts by polygon overlap, not the polygon's box (`1c475789`); the clip skips footprint triangles that miss a piece (`7242cd18`:
coast's fine bake 85 → 44 s).

## 2. The FULL scenario suite on the SHIPPED terrains (the merge claim)
zones claims every shipped terrain behaves as before (B3's insets are a one-grid terrain's whole inset; B8b's grids; the navmesh keys re-keyed only where water changed the
soup's triangles). So far it rests on sampled scenarios + byte-identical imports. ⭐ Run `scripts/scenario-regression.sh` (all of it, background, JOBS ≤ 3 — concurrency can
void a run: read `steps`, a 0-step run is void) on the zones merge and report the reds that are NOT red on your pre-merge base (`scripts/scenario-regression.sh` on both,
same scenarios). Known reds already A/B'd as not sparse-caused: [NOTE_Zones_To_All_Scenario_Reds_Not_Sparse](NOTE_Zones_To_All_Scenario_Reds_Not_Sparse.md).
⚠ CE-5104 (`f719b076`) re-imports every SEA terrain (coast: islands and seabed kept) — the naval beach scenarios are its gate, being run by zones now; leave those to zones.
