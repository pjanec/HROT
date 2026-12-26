<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: the whole handoff
related-designs:
  - docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md — §6 test terrains, §7 `sp-big-land-town-to-town`, §20 B4 as built (the layout set)
-->
# HANDOFF zones → terrain: a 40 km sparse LAND preset (low-res land, a few high-res towns)

Dispatched at `3284831f32` (`zones`). Your scope is FROZEN there. ⚠ The sparse layout set exists only on `zones`: merge `origin/zones` first. The
user approved merging `zones` into `terrain` once zones' full scenario suite passes; zones will do that merge, and it has no conflict with this
item if you add files and touch only `Hrot.Terrain.Synth` / the synth CLI. Allocate ids from your own block.

**Why:** 🔒 user `2026-12-25`: *"a large terrain which is not a sea but a large low res land with few high res insets (cities) and that the
navigation from the city to another city across the low-res terrain is working as well, meaning that we can use the coarse navigation mesh"*.

| item | acceptance |
|---|---|
| ⭐ a synth preset (name it, e.g. `bigland --sparse`): a 40 km square outer at 20 m (rolling hills, one river with one road bridge, woods), 2–3 TOWN insets 2 × 2 km at 1 m with buildings and streets, ≈ 6 km apart, joined by roads across the outer. Reuse `SparseLandMiniSynth`'s town, road and river writers and `OpenSeaSynth`'s `--sparse` layout path, with no copies of them | it writes a layout set (schemaVersion 2) that imports with today's importer; deterministic (same seed ⇒ same bytes); generated, not committed |
| a measurement rail like `SparseTerrainFixtureTests` | reports import time, peak memory, tile counts; the land set does NOT gate on memory (R-5079) |
| ⭐ name the two town squares' coordinates in your report | zones writes `sp-big-land-town-to-town` against them |

Fences: no navmesh or load-path change (CE-5120 is zones'); no scenario.
