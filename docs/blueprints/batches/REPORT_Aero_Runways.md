# REPORT (DRAFT — results pending) — aero: runways and planes on the ground *(`2026-12-22`; built CE-13131…CE-13138; scope frozen at `d1ac6323b0` + `f8f69490`; branch `aero`, base `660c272a`)*

Design and as-built: [DESIGN_Airfields_And_Runways §16](../../designs/air-attack/DESIGN_Airfields_And_Runways.md) (the deviations are its §16a / §16c tables). Ids allocated: none new (rows CE-13131…13138). Ruling ids: none.

## Gates

| suite | result | built? | note |
|---|---|---|---|
| `Fdp.Toolkits.Tests` (whole) | 6378 / 29 / 2 skipped | built | matched by name: 28 of the 29 are red at the base too. The other, `G42_TheRifleSource_AllocatesNothing…`, was red once in the loaded full run and green 3 times alone. Two of my members had joined two already-red type rails (`FlightParams.RollAccel`, `FlightParamsDto.TurnaroundSeconds`); both are now declared, and a recheck names exactly the base's members |
| — of which new: `RunwayProcedureTests` 20 · `TerrainRunwayTests` 7 · `RunwayQueryTests` 4 | green | | |
| `Hrot.SimHost.Tests` (EQS, wire contract, overlay bake, ids, TKB) | 135 / 0 | built | |
| `Hrot.Map.Common.Tests` | 106 / 0 | built | the runway end crosses, also when named later |
| `Hrot.Terrain.Import.Tests` `AirfieldTerrainTests` | 1 / 0 | built | |
| `EqsFlatTerrainGoldenTests` | 19 / 3 | built | the 3 reds are red at the base (vehicle hide, vehicle firing point, four templates of other lanes without a golden). Goldens: 2 files ADDED, none changed |
| scenarios (deterministic editor run) | `af-takeoff`, `af-landing`, `af-wind-east`, `af-wind-west`, `af-ground` pass. `af-go-around`: first run RED (a scenario fault, below), the corrected one passes 12/12. After the merge: 6 of 6 pass, goldens captured, a second run reports `GOLDEN same` for all six | built | |
| flight and runway rails with `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1` | 92 / 0 | no (`--no-build`) | |
| `stepped-hash.py --verify af-landing --threads 1,1,4,8` | STATE EQUAL (0 types differ) | no | |
| `Hrot.Presentation.Tests` map `FrameRail` classes, under `xvfb-run` | 130 / 2 | built | both red at the base too, the second with the identical number: `CE4388_TheCachedWireSphere…` (a speed ratio), `E2b_V_ARandomTerrain…` (a road vertex 0.86712646 m off the ground) |
| after merging `origin/coordinator` (`cfa2ecc504`): `Fdp.Toolkits.Tests` whole | 6374 / 40 / 2 skipped | built | 21 of the 40 were red before the merge too. 19 are new: 18 in `EngagementFigureSystemTests` (component id collision 294, below) and `MissionDirector_DoesNotAdvance_WhenHealthAboveThreshold`. The 8 `BTreeHostsBTreeTests` reds went away. All three classes are green when run alone |
| after the merge: `Hrot.Map.Common.Tests` · `Hrot.SimHost.Tests` (same filter) | 106 / 0 · 137 / 0 | built | |
| cluster run (`TIER=cluster`) `af-takeoff` | first run 1 row RED: `F LIFT-OFF…` read `RunwayLog`, which lives only on the motion node (the plane itself flew: 150 m at 85.6 s). Fixed in the checker (below); rerun ⏳ PENDING, `af-landing` ⏳ PENDING | | |
| two nodes: `CE13134_TheRunwaysAndTheSpots_ReachTheBrainAcrossHosts` | ⏳ PENDING (first run red by a fault in the test's own message) | | |
| save and load: `T2_ATerrainFeature…` now also for a runway | ⏳ PENDING | | |

Red-proofs (each breaks one line, the named rail goes red): 9 of 9 — busy at 30 m · cleared always · waits ignored on taxi · wind sign · flare ignores the slope · body ahead ignored · re-task ignored · a route does not land · the crash exemption anywhere

## Found on the way
- `EqsSolverSystem`: two askers whose questions differed only in the context POINT shared one answer. Fixed; rail `CE13134_TheContextPoint…`.
- `NavigationIntentEgressTranslator` re-sent an order only on a new id or flag, so a runway named later stayed on the brain's node. Fixed.
- `af-go-around`, first run: the truck faces south; ordered back NORTH it drove forward off the strip (clear by ~89 s) and stopped between y 1050 and 1070 without turning round, so the row's window (truck at y 1250) never closed. The plane was right: go-around at 69.75 s, touchdown at 229.25 s on a clear strip. The scenario now sends the truck straight on south; no row was changed. ⚠ The truck that does not turn round is a ground-vehicle matter, not investigated here.
- ⚠ For the coordinator (no row filed: `aero` has no id block): two TEST structs sit on production component ids — `CachedSpeedComponent` on 294 (`TraineeOf`) and `ChangeCheckPos` on 498 (`RadarSignature`). The registry is process-wide, so whichever class runs first breaks the others: 8 reds before the merge, 18 different ones after it. Both pairs were there at the base. Not fixed here: the few ids still free belong to other lanes.
- Cross-lane edit: `ClusterVerifyWorld` / `ClusterVerifyRunner` (the scenario checker's cluster tier) answer a row that reads `RunwayLog` from the motion node, as they already do for combat rows; only for scenarios whose checks name it.
- ⚠ `EqsDistributedTests.CE13010…` is red: it expects a foxhole 1 m deep and gets 1.5 m. By reading, not by a base run: the preset is already 1.5 m at the base (CE-13036 reshaped it), and my ground change leaves every shape but a runway's alone.

## Not done
- The scenarios were written before the motion code but not RUN before it, so no "red before" run is recorded.
- A cratered runway does not close yet (waits for the structure-damage slice); crosswind and an aborted take-off at speed are not modelled.
