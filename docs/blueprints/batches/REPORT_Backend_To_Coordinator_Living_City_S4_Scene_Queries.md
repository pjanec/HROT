<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the rows table and the gates
related-designs:
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — §9.1, the as-built
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Backend_Living_City_S4_Scene_Queries.md — the dispatch
-->
# REPORT — backend to coordinator: Living City S4 scene-plan queries

| row | result |
|---|---|
| CE-13321 the new EQS pieces | ✅ `Spatial/Eqs/SceneQueries.cs`: `RoadPointsGenerator`, `PeopleClearTest`, `OffLaneTest`, `HazardTest`, `RoadNearTest`, upwind and near-casualties scores; `SceneHazard` + `SecondaryStandOffDto` on the police types; `EqsSensor.KeepOutRadius` (replicated) |
| CE-13322 the templates | ✅ `FindRendezvous`, `FindCasualtyClearingStation`, `FindVehicleStand`, `FindEngineStand`, `FindLandingZone` + people-clear (CE-7016 closed); `scenarios/tests/ir-scene-queries`. ⚠ the engine stand answers nothing on living-town ([DECISIONS_Backend](DECISIONS_Backend.md)) |
| CE-13323 the golden reds | ✅ both reds are CE-5048's deliberate change (user-approved, after the goldens were captured): re-captured. Goldens added for every template |
| found: CE-3927 | every EQS road query answered NOTHING on a live node (CE-13319's `FindRoadCrossings` too): the solver's snapshot did not carry the road graph. Fixed in `EntityRepository.SyncFrom` |

**Reused, no second copy:** `SpotClearTest`'s body loop (now `BodiesNear`, both call it) · `VehicleFootprint.FitsArriving` (the one hull check) · `FireZones` · `OpenGroundTest` · `StreamLandsInsideTest` · `DonutGenerator` · `DotProductTest` / `DistanceScoreTest` · `WeatherField` · `EqsContextPoints` (the lane). `RoadCrossingsGenerator` unchanged.

**The scenario's query observation:** the grammar had no EQS cue, so a do-row `ask` was added: it asks the production solver one query and puts the i-th answer on the i-th named marker (what the planner will do, IR-37); the existing `near` / `far` / `close` / `between` cues judge the markers. It is a probe, not story (`$doOrdersAreOperatorInputs`). Deviations from the handoff's rows: the engine-stand row is left out (DECISIONS); "within 30 m of a road" is judged as "within 32 m of the loading point", itself a road point.

## Gates

| gate | result |
|---|---|
| `dotnet test Fdp.Toolkits.Tests --no-build` | 6956 / 7002, 44 red, none in a touched area: S0 rails, `TransientMasterBuilder`, `EngagementFigure`, component-id collisions (rotate between runs; the same classes at the base sha `872778a902`: 38 red vs 18 to 37 here), `SolidCollapse` / `NavalLayer` (terrain folders absent on this VM). Red names filtered at both shas: none unique to this work |
| `Eqs` tests in Toolkits | 183 / 183 before the new class; `SceneQueryTests` 9 / 9 |
| `EqsFlatTerrainGoldenTests` | before 20 / 23 (2 vehicle reds, 12 templates without a golden); after 39 / 39 |
| `EqsTranslator\|EqsDistributed\|EqsRoundTrip\|EqsContextSlot` (integration, wire change) | 18 / 18 |
| `Hrot.SimHost.Tests` `Eqs` · `Hrot.Core.Tests` `Tkb` | 54 / 54 · 174 / 174 |
| `ScenarioChecksTests` | 164 / 165; the red `CE2618` is `osm-two-insets-drive`'s do order, not this batch's file |
| `scenario-regression.sh ir-scene-queries` | PASS, 13 / 13 rows |
| SMOKE (`b3e4e32503`) | ⚠ **74 / 76 + 2 / 2 windowed, 0 VOID**, about 55 min — red: `ua-armed-celebration`, `ua-armed-gas-throwback`, the same two canaries red before this batch ([NOTE to behaviors](NOTE_Backend_To_Behaviors_Two_Red_Canaries.md)); the 28 golden warnings are the same set as the previous smoke run |
| `tracker-counts.py --check` | OK |
| ids allocated | CE-3927 (tracker); no ruling ids |

**Red-proofs:** nine compiling mutations in the pieces (all nine rails red) · the `ask` parser rail · `PeopleClearTest` + `OffLaneTest` removed from the stand ⇒ the loading-point and stand rows red · the road graph absent from the snapshot ⇒ every road query unanswered (observed before the fix).
