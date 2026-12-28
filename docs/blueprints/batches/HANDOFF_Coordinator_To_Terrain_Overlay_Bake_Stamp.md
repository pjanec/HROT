<!--STATUS
state: LIVE
updated: 2026-12-28
current-answer: whole file
related-designs:
  - docs/DESIGN_Terrain_Import_UTM.md §14 — CE-5120, the stamped navmesh load (the design this handoff completes)
  - docs/DESIGN_Scale_Rig.md — the perf measurements that found it (perf-stress --scenario)
-->
# HANDOFF coordinator → terrain: a scenario with terrain edits re-gathers every navmesh tile on EVERY load

Dispatched at `70cf0c3ea8` on `coordinator`. ⭐ Your scope is FROZEN at that sha; documents that change after it are FYI only.
⭐ The ids are yours to allocate from the terrain block (rule 3); this handoff allocates none.

## 0. ⭐⭐ Step 1 — REVIEW THE DESIGN FIRST *(user, `2026-12-28`: "please let them review the design first so they get familiar with it")*

Before any code, read [`docs/DESIGN_Terrain_Import_UTM.md`](../../DESIGN_Terrain_Import_UTM.md) **§14 end to end** (CE-5120, built by zones
on `2026-12-25`): §14.1 what a prefilled load still does, §14.3 the design (the key, the "overlay" row), §14.4 the checks, §14.5 the as-built.
Then write back, in a short NOTE or as the first section of your report:

1. whether §14.3's "overlay" row (*"v1: an overlay makes the key differ ⇒ today's path, then stamped in the machine cache"*) is still the
   intent, against §14.5's as-built (*"a derived world is never stamped"*) — the two disagree and neither marks the other SUPERSEDED;
2. which derived worlds may NOT be stamped (obstacle / damage / breach worlds change during play) and which may (a scenario's authored
   edits are fixed for the whole load);
3. your design for the fix, as an edit to §14 (UML per CLAUDE.md: the key, who writes the stamp, the fallback), ⭐ before building it.

## 1. What was measured *(perf-stress `--scenario stechovice-battle`, Release, one process per node, Windows, `2026-12-28`)*

| | |
|---|---|
| load → every node ready to play | **196 s**; SimHost's load chain **154 s** (CGF 7 s, traffic 7 s) |
| SimHost navmesh | `bake (ms): land tiles 75438; boats' layers 50088` ⇒ **125 s** |
| …of which baking | `61902 tiles (7026 fine) - 39 baked, 61863 from the cache` · `thread-ms: gather 1138201, hash 10154, cache 36423, bake 1914` |
| inputs on top | `band volumes 10741; vehicle water 10274` (ms) — the stamped path reads these back (NavBakeInputs) |
| the same machinery, stamped | `ar-loads` (archipelago, 20 × 20 km): `stamped load - 101660 tiles taken by the bake stamp in 3612 ms` |

⇒ the tiles ARE cached; the 125 s is the per-tile GATHER + hash that only exists to find each tile's cache key — paid on **every** load,
not only the first.

## 2. Why — the scenario's terrain edits make a derived world

- `stechovice-battle/scenario.json` carries two `TerrainFeature`s: a 166 m **Bridge** (Kind 10) and an **Edit `remove`** of `w422408687`.
  The load merges them: `[Terrain] load: terrain 'Stechovice', overlay 04c4cd1b…` · `overlay hash 7 ms … merge 51 ms (CE-4852)`.
- The merged world has no `TerrainWorld.BakeSource` (`TerrainFolderWorld.cs:48` sets it only on the folder's own world) ⇒
  `NavBakeStamp.KeyFor` returns null (`NavBakeStamp.cs:50`) ⇒ `RecastNavmeshFactory.BakeMeshes` takes the ordinary bake (`:363`) and
  writes no stamp either (`:405`, `stampKey != null`) ⇒ the next load gathers again.
- Coarse / inset navmesh are not involved; live craters / trenches are the dirty-rebake path, also not involved.

## 3. Acceptance *(the lean — your design in §0.3 decides)*

| # | done when |
|---|---|
| 1 | a world whose only derivation is a scenario's authored terrain edits gets a stamp key = §14.3's key + the overlay's hash (and the variant's absent features) |
| 2 | its FIRST load bakes as today and writes the stamp to the machine cache; the SECOND load logs `stamped load` |
| 3 | ⭐ rail (§14.4 L3's shape): a stamped load and a gathered load of the same edited world give equal tile keys and byte-equal tiles; a changed edit ⇒ the fallback |
| 4 | obstacle / damage / breach worlds stay unstamped (or §0.2 says why not) |
| 5 | measured: a repeat `python scripts/perf-stress.py --scenario stechovice-battle --load-wait 2400` — SimHost's navmesh line, before/after |
| 6 | §14 updated to the as-built, the disagreeing row marked SUPERSEDED |

⚠ Open: the **39 tiles baked** on a repeat load — probably the tiles under the bridge and the removed object. Two loads in a row will say
whether they reach the cache; if they re-bake every time, that is a second defect.

## 4. FYI — found in the same run, not terrain's

- CGF died ~8 s into the Štěchovice run: `NetworkId 6442 already registered` at `TrafficReplicas.Create` (`TrafficReplicas.cs:287`) — a
  CGF-spawned entity and a traffic car got the same network id. Reported to the coordinator separately.
