# REPORT (DRAFT — results pending) — aero: runways and planes on the ground *(`2026-12-22`; built CE-13131…CE-13138; scope frozen at `d1ac6323b0` + `f8f69490`; branch `aero`, base `660c272a`)*

Design and as-built: [DESIGN_Airfields_And_Runways §16](../../designs/air-attack/DESIGN_Airfields_And_Runways.md) (the deviations are its §16a / §16c tables). Ids allocated: none new (rows CE-13131…13138). Ruling ids: none.

## Gates

| suite | result | built? | note |
|---|---|---|---|
| `Fdp.Toolkits.Tests` (whole) | ⏳ PENDING — still running | built | 15 red so far, all 15 red at the base too (`BTreeHostsBTreeTests` ×8 — a component id collision, 498; `TransientMasterBuilderTests` ×5; `SolidCollapseTests` ×1; `S0WalkerTests` ×1) |
| — of which new: `RunwayProcedureTests` 20 · `TerrainRunwayTests` 7 · `RunwayQueryTests` 4 | green | | |
| `Hrot.SimHost.Tests` (EQS, wire contract, overlay bake, ids, TKB) | 135 / 0 | built | |
| `Hrot.Map.Common.Tests` | ⏳ PENDING — not run yet | built | the runway end crosses, also when named later |
| `Hrot.Terrain.Import.Tests` `AirfieldTerrainTests` | 1 / 0 | built | |
| `EqsFlatTerrainGoldenTests` | 19 / 3 | built | the 3 reds are red at the base (vehicle hide, vehicle firing point, four templates of other lanes without a golden). Goldens: 2 files ADDED, none changed |
| scenarios (deterministic editor run) | ⏳ `af-takeoff`, `af-landing` pass; the other four PENDING | built | |
| thread counts 1 / 4 / 8, cluster run | ⏳ PENDING — not run yet | | |

Red-proofs (each breaks one line, the named rail goes red): ⏳ PENDING — running

## Found on the way
- `EqsSolverSystem`: two askers whose questions differed only in the context POINT shared one answer. Fixed; rail `CE13134_TheContextPoint…`.
- `NavigationIntentEgressTranslator` re-sent an order only on a new id or flag, so a runway named later stayed on the brain's node. Fixed.

## Not done
- The scenarios were written before the motion code but not RUN before it, so no "red before" run is recorded.
- A cratered runway does not close yet (waits for the structure-damage slice); crosswind and an aborted take-off at speed are not modelled.
