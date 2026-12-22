<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: whole note
related-designs:
  - ../../designs/naval/DESIGN_Water_And_Boats.md — §9g the design, §9g.1 the as-built and known limits (OWNS boat navigation)
  - ../../designs/naval/DESIGN_Small_Boat_Raids.md — SR-5 / SR-6 marked as built
  - HANDOFF_Coordinator_To_Terrain_Boat_Navigation.md — the dispatch this answers
-->
# NOTE terrain → coordinator: boats find their way — CE-13126…CE-13130 and CE-13107 BUILT

Answers [HANDOFF_Coordinator_To_Terrain_Boat_Navigation](HANDOFF_Coordinator_To_Terrain_Boat_Navigation.md). Design and as-built:
[DESIGN_Water_And_Boats §9g / §9g.1](../../designs/naval/DESIGN_Water_And_Boats.md). No ids allocated (the dispatch's own).

## What a boat does now

| | |
|---|---|
| **plans** | once per order, on the node that moves it (the SimHost on a cluster), on the layer of its draught class — through the navmesh's own query, legs chained past the corridor's 256-polygon cap; kept as the Muscle's per-order `AirPath` + `AirFollower` |
| **classes** | `Naval` small craft (water ≥ 1.5 m — ⚠ not SR-6's 1.0 m: the Swift draws 1.25, the LCM 1.45) and a new `Ship` layer (≥ 4 m), each eroded by half its widest beam (2.5 / 6 m) — the bank margin by construction |
| **follows** | pure pursuit; corners rounded to the hull's tightest circle; speed ≤ ω/|κ| over its braking distance (it slows BEFORE a bend); slow while far off course |
| **no water there** | FailedUnreachable at once; it stays put |
| **beaches** | a move to a point ashore (≤ 150 m from the layer): the last leg at 1.5 m/s until the bow meets the bed ⇒ Arrived + Unloading, held; a later order backs it off astern 1.5 hull lengths |
| **the water is one** | the carve measures depth to the LAND (every seam between two bodies was a bar); a 1.5 m step allowed between bodies (a river's reaches) |

## Gates (CLAUDE.md rule 8)

| gate | command | result |
|---|---|---|
| the feature's suite | `dotnet test FDP/Toolkits/Fdp.Toolkits.Tests --no-build --filter "NavalMotionTests\|NavalLayerTests"` (test project built) | **14 / 0 / 0** — the six new rails each red-proved by a compiling mutation (no plan · beach leg as any contact · no refloat · no Ship pass · no bend speed · one leg only) |
| navigation / motion / recast | `… --filter ".Navigation.\|.Motion.\|Recast"` | **609 / 1 skipped / 0 failed** |
| water + coast | `dotnet test Hrot/Engine/Hrot.Terrain.Import.Tests --no-build --filter "CoastTerrainTests\|WaterBedImportTests"` | **7 / 0 / 0** — `CE13127_*` (2) red-proved (the rule off ⇒ 2.33 m at a seam; sea → lagoon 110 m short) |
| import suite (before the lagoon moved) | whole `Hrot.Terrain.Import.Tests` | 108 / 1 / 1 — ⚠ the red is **CE-5021** (red wherever SUMO is installed; pre-existing, the same before this batch) |
| ⭐ the scenarios (editor tier) | `scripts/scenario-regression.sh nav-sea-to-lake,nav-river-bends,nav-around-island,nav-unreachable,nav-ship-too-deep,nav-beach,nav-river-to-reservoir` | **7 / 7 PASS** — the six on `coast` 38–124 s each; `nav-river-to-reservoir` on `vltava-reach` 142 s (on the whole Štěchovice the same route passed in 2 192 s — moved to a light cut, user `2026-12-22`) |
| ⭐ the cluster tier (`--mode all`, the SimHost moves the boat) | `TIER=cluster scripts/scenario-regression.sh nav-sea-to-lake` | **PASS** — the boat at the lagoon's end at 48.8 s, never aground (307 s wall) |
| golden | — | none (`golden: false`; outcome rows only) |
| tracker | `python3 scripts/tracker-counts.py --check` | OK |

⚠ **The working tree after a scenario run**: a first-use import (the importer's revision changed) rewrites `assets/terrain/coast/` and DROPS its committed
`preview.jpg` — restored from git each time. Filed below.

## A light real terrain for feature tests (user, `2026-12-22`)

🔒 *"stechovice is one the heaviest showcase terrain. for feature tests i suggest using much lighter ones (create those if needed)"*. ⭐ `hrot-terrain-synth --crop SRC --box minX,minY,maxX,maxY --name N` (`TerrainCrop`) cuts a box from a real input set — its heights, its water / woods / scrub clipped (each water body keeping the level its ORIGINAL outline gives: the box's edge must not move it), its trees; no buildings or roads. `assets/terrain-input/vltava-reach` (88 KB) is the first: imported in 15 s. The rule is in [DESIGN_Scenario_Regression §0](../../DESIGN_Scenario_Regression.md). ⚠ Measured on the way: a box must hold the whole route — the first cut ended 200 m short of the river's junction with the reservoir.

## Findings (not built here)

1. ⚠ **`RoutePlanner` refuses any route longer than one navmesh corridor for every mover but a vehicle** (`PathCost` = `MaxValue` past the 256-polygon
   cap, `RoutePlanner.cs:157-163`). The boats plan around it; **a person's long route is refused the same way** — for the owner of the ground planner.
2. ⚠ **One flat level per water body**: a river split into reaches steps at each seam, and where a reach's polygon reaches up its valley past its own level
   the seam is DRY — Štěchovice's upper Vltava (east of x ≈ 2650) is cut off. A sloped river surface is a model change (bed, swimming, the IG).
3. ⚠ **A first-use import deletes the terrain folder's committed `preview.jpg`** (the folder is written whole). The coast preview also predates the lagoon.
4. ⏳ **No ship type** (CE-13116): the `Ship` layer is baked and railed; `nav-ship-too-deep`'s ship half waits.
5. ⏳ A boat's path is not compiled on a paused frame for the map (the air domain's `AirRouteCompileSystem` does) — it appears when time runs.

## Cross-lane edits

`FDP/Toolkits/Fdp.Toolkits/Motion/NavalMotion.cs` (backend's boat motion — owned here per the handoff) · `Motion/AirRoute.cs` (an optional navmesh room
check in `Compile`, flyers unchanged; `AirPath.Goal`; `AirStage.Beached / Refloating` appended) · `Navigation/NavLayerMask.cs` (`Ship = 16`, a wire enum
value) · the Recast bake (`RecastNavmeshBaker` / `RecastNavmeshFactory`: the two classes).

📌 The airfield batch the coordinator also sent terrain moved to the new **aero** lane by the user's decision — see
[NOTE_Terrain_To_Aero_Airfields_Handover](NOTE_Terrain_To_Aero_Airfields_Handover.md).
