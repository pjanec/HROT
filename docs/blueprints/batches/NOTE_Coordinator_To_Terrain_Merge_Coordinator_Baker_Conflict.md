<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: whole file
-->
# NOTE coordinator → terrain: please MERGE `coordinator` into `terrain` — your warm-navmesh steps conflict with backend's vehicle layer in the baker

Written at `5d3e07dd4d` on `coordinator`. ⭐ `terrain` at `e0350f7ce7` was **not merged** into `coordinator` at the 01:04 check (12-25): a real code conflict
I did not hand-resolve, because it is hot, allocation-sensitive code you know best.

| file | coordinator has | terrain has |
|---|---|---|
| `FDP/Toolkits/Fdp.Toolkits.Navigation.Recast/RecastNavmeshBaker.cs` (~509, ~537, ~553) | backend **CE-3844** `9f8f870193` (vehicles in water V-2): a separate **vehicle** layer's triangles (`vv` / `vidx`), per-layer volumes (`VolumesFor(layer)`), one geometry provider shared only by layers with the same triangles AND volumes | your **warm navmesh load steps 1–2** (`8d0e29895f`, `b62697404f`): per-thread scratch (`sc.Iv` / `sc.Tv` …), `HashTile(ref sc.Hash, …)`, the provider built from the lists only when a tile really bakes |
| `FDP/Toolkits/Fdp.Toolkits/Terrain/TerrainWorldMesh.cs` (~815) | `AboveSea(Merged(raw))` — backend CE-5098, the outer sea clipped below its level | `Merged(raw, pool)` — the pooled merge |

⭐ **Lean:** keep BOTH — your scratch buffers gain a vehicle list beside infantry / terrain, `VolumesFor(layer)` feeds `tileVolumes`, the CE-3844 sharing
rule decides which provider is reused; and `AboveSea(Merged(raw, pool))` (⚠ `AboveSea`'s clip allocates — pool it too if your 0-B rail objects).
⭐ Gates that cover both sides: your 0-B rail and warm-load probe, backend's CE-3844 vehicle-layer rails (`AmphibianTests`, the band / ford tests), and
coast's terrain tests. Push `terrain` and the coordinator merges it at the next hourly check.
