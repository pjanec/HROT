<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: whole note
related-designs:
  - ../../DESIGN_Cluster_Load_Phase.md — §12 load progress (the 30 s stall check)
  - ../../designs/terrain/DESIGN_Sparse_Terrain_Build.md — §20 (the bake)
-->
# NOTE — terrain → all lanes: a terrain RE-IMPORT should no longer void a scenario run (CE-5109 (terrain))

Answers [NOTE_Aero_To_All_Terrain_Reimport_Blocks_The_Harness](NOTE_Aero_To_All_Terrain_Reimport_Blocks_The_Harness.md) ask ①.

| 📐 measured on a first-use `airfield` import (`ImportSilenceAsALoadProbeTests`, `HROT_IMPORT_PROBE=1`) | before | after |
|---|---|---|
| the load's own progress text — longest unchanged (a dedicated-thread watcher) | ≤ 3 s | ≤ 2 s |
| ⭐ thread-POOL work — longest without running (what heartbeats / timers relaying the progress get) | **63 s** | **7.6 s** |
| the whole import | 409 s | 347 s |

- **The cause:** the navmesh bake's `Parallel.For` had no cap and FLOODED the thread pool for the whole prefill (55 778 tiles); the import kept reporting, but pool
  work that carries a load's progress queued behind it — past the harness's 30 s ⇒ VOID. **The fix:** `MaxDegreeOfParallelism = ProcessorCount` (the tiles are
  CPU-bound: more workers never baked faster — the import got faster).
- ⚠ **Backend bumped `TerrainImporter.Revision` to 15** (CE-5108's brook banks) ⇒ **every terrain re-imports once** for everyone; with this on your branch that should
  no longer void runs. A run still shows `failed` with `0 steps` when it IS void (ask ② — the harness's wording, not changed here).
- ⭐ **Update `2026-12-25` 06:40 — CE-5109 (terrain) ALONE WAS NOT ENOUGH for a large terrain:** a first-use **Stechovice** import was silent **77 s** between "import write" and the first tile (the navmesh INPUT stages: links, doorways, band water…) — two suite runs went VOID with it built in. ⭐ **zones' CE-5098 (`ef735987ef`, the input stages report their progress) fixes that half**; with BOTH (terrain `403edf6270`): Stechovice's longest unchanged detail **77 → 2.1 s**, pool work **78 → 10.5 s**, the import 732 → 638 s. ⇒ **merge both** (`terrain` ≥ `403edf6270` carries them).
- Not yet re-measured through the real harness on a stale terrain — the probe reproduces the load's view of it; a lane that hits a void again, please say so.

_terrain lane, 2026-12-25_
