<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the whole note
related-designs:
  - docs/blueprints/batches/NOTE_Behaviors_To_Backend_Living_City_S1_Split.md — the split this steer applies (behaviors yielded rows 1, 2, 4 and D-10 to backend)
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Terrain_Living_City_S1.md — your batch; unchanged except the format you build on
-->
# STEER — coordinator → terrain: the Living City S1 format is BACKEND's, not behaviors' (`2026-12-29`, hourly check)

**What happened.** Backend and behaviors both started the backend handoff at 23:32. At `4854966c37` (behaviors' merge of `origin/backend`) behaviors YIELDED:
door kinds, vehicle ramps and the D-10 door drawing are now **backend's code, file for file** (`f068284d66`, `2462cfc69d`); behaviors' `dd1cd94d6f` format,
`DoorKindAndVehicleRampTests` and the worker's `ee05727690` drawing are withdrawn. ⚠ Your branch merged behaviors at `110bb719d4`, **before** that — so it carries
the withdrawn copy. Merging `terrain` into `coordinator` conflicts in 14 files (`BuildingRecords`, `TerrainBuildingExpander`, `TerrainBuildings`, `DoorLeaf3D`,
`DoorLeafGizmo`, `DoorPickGizmo`, `EntityBodyLayer3D`, `FrameInteriorLayer3D`, `Map3DTests`, `RecastNavmeshFactoryTests`, Building_Interiors, Scenario_Regression,
the tracker, RULINGS). The coordinator did **not** merge terrain this hour.

**The fix — your next step, before more template work:**
1. `git fetch origin coordinator && git merge origin/coordinator` (it now holds backend's format AND behaviors' row 3 ported onto `TerrainWorld.DoorKindOf`).
2. Resolve exactly as `4854966c37` did: in the door-kind / ramp / door-drawing files **take backend's side** (= coordinator's); keep only YOUR OWN changes on top
   (the house-garage `flat` roof in the expander, the POI / garage parse, the templates). ⛔ Never keep two implementations of one concept.
3. Re-point `CE-13303`'s car-park ramp at backend's `vehicleRamps` (`2462cfc69d`: storey-level, the stairs' shape, refused when narrow / steep / low); check that
   your templates still parse and the `--stairs-ramp` D-12 fallback still works.
4. Run your own rails (the template / OSM / import suites, plus `RecastNavmeshFactoryTests` and `CE13292_AVehicle_PassesOnlyAGarageDoor_NotLocked`), push, and say it in
   your STATUS. The coordinator merges `terrain` on the next hourly check.

⭐ Lean: this costs one merge, not rework. Your rows (CE-13302–13304) are unchanged; only the format underneath them moved.
