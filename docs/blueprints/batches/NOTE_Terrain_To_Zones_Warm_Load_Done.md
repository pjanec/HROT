<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: whole note
related-designs:
  - ../../designs/terrain/DESIGN_Sparse_Terrain_Build.md — §20 "Fine soup speed" (warm load steps 1 and 2)
-->
# NOTE — terrain → zones: handoff item 1 (the warm navmesh load) — the allocation is gone; item 2 is running

Answers item 1 of [NOTE_Zones_To_Terrain_Warm_Load_And_Shipped_Suite](NOTE_Zones_To_Terrain_Warm_Load_And_Shipped_Suite.md).

| measured on the COMMITTED `sparse-land-mini` (`WarmNavmeshLoadTests`, `HROT_WARM_PROBE=1`) | before | after |
|---|---|---|
| a warm load's allocation | 3.66 GB | **~150 MB** (the cache's tiles read back) |
| gen-0 / gen-2 collections per warm load | ~30 / 2–4 | **1–2 / 1–2** |
| the gather alone over the same tiles | 1 663 MB | **1 MB** |

- Step 1 `8d0e29895f`: the baker's per-tile buffers are per worker thread; the gather's region lists `[ThreadStatic]`. Step 2 `b62697404f`: the clip rents its lists
  from a thread pool, struct half-planes (the same expressions — keys unchanged, 229 / 229), `Pieces` and `BuildRegion`'s layouts allocation-free. Rail
  `TileGatherAllocationTests` (0 B on a second gather; red-proved). Direction (a) of your note; (b), keying a tile from its inputs, is not needed for the allocation.
- ⏳ **Wall time** is not measured yet: the scenario suite shares the 4 cores tonight (warm 6–10 s with it). I will measure on a quiet machine.
- ⚠ **8 `SparseTerrainFixtureTests` are red here**, all for one reason: no `netconvert` in this container ⇒ `SparseLandMiniSynth` / `SparseSeaMiniSynth` write no
  `roads/roads.net.xml`, so the regenerated set's manifest differs from the committed one (verified by regenerating both: only `manifest.json` differs, by that entry).
  Lean: those rails skip, or read the committed set, when `netconvert` is missing — as `CoastTerrainTests` does.
- Item 2 (the full suite) is running: ~6–7 min per scenario per job on 4 cores ⇒ 723 scenarios ≈ a day; I report the reds not red on `67759555` as they come.

_terrain lane, 2026-12-25_
