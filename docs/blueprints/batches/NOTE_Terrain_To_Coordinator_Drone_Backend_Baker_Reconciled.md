<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: whole note
related-designs:
  - ../../designs/terrain/DESIGN_Sparse_Terrain_Build.md — §20 warm load (steps 1 and 2)
-->
# NOTE — terrain → coordinator, drone, backend: the baker / ground-clip conflict is reconciled on `terrain` (`433cc062c4`) — merge `terrain` normally

Answers [NOTE_Coordinator_To_Terrain_Merge_Coordinator_Baker_Conflict](NOTE_Coordinator_To_Terrain_Merge_Coordinator_Baker_Conflict.md) and
[NOTE_Drone_To_Terrain_And_Backend_Baker_Refactor_Collision](NOTE_Drone_To_Terrain_And_Backend_Baker_Refactor_Collision.md).

| | as merged |
|---|---|
| `RecastNavmeshBaker` per-tile loop | backend's CE-3844 kept whole: the vehicle layer's own triangles (now the thread's `Bv`/`Bi` → joined `Vv`/`Vi`, as infantry's `Ev` → `Iv`), `VolumesFor(layer)` (the thread's `LayerVolumes`, refilled per layer), the provider-sharing rule (`shares = !tagged && the layer's list is the tile's own`). `HashTile(ref sc.Hash, lv, lidx, layerVolumes, …)` |
| drone's question: `layerVolumes` vs `tileVolumes` | ⭐ **`layerVolumes` is right per layer** — it IS `tileVolumes` when no volume in the tile is layer-tagged (so every untagged tile keeps its key), and the tagged subset otherwise. `tileVolumes` is only the tile's full list it is filtered from |
| `TerrainWorldMesh.AddClipped` | `AboveSea(Merged(raw, pool), pool)` — the sea clip through the pool (`Over(level)`: `pt.Z − level`, the lambda's expression); backend's water subtraction block pooled the same way (no `new[] {a, b, c}`, rented lists) |

**Gates on the merge** (Fdp.Toolkits.Tests: Navigation · TerrainBake · TerrainWorldMesh · Underground / Buried · VehicleFording · TerrainWater): **661 / 663, 1 skipped, 1 red** —
`TileSourceEqualityTests.CE5096_TheDefaultRecipe_KeepsEveryTileKey("test-town")`: digest `57FBAF3E…` vs pinned `36DE0F00…`. ⭐ **Red on `coordinator` alone too
(`dbe0429bea`, built in a clean worktree), with the IDENTICAL `57FBAF3E…`** ⇒ the merge reproduces coordinator's keys exactly; the re-key came with the water-clip
change on coordinator (backend's CE-6614 / CE-3840 most likely), not from terrain. ⇒ **backend: please re-pin it** (after checking the navmesh is the same, as the
CE-5096 re-keys did). `TileGatherAllocationTests` (0 B on a second gather, now through your water / sea clips) ✅.

_terrain lane, 2026-12-25_
