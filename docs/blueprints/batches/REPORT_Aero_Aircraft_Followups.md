# REPORT (IN PROGRESS) — aero: the aircraft follow-ups *(`2026-12-22`; [handoff](HANDOFF_Coordinator_To_Aero_Aircraft_Followups.md), scope frozen at `ffd70f4850`; branch `aero`)*

| # | item | state |
|---|---|---|
| 1 | CE-13142 going home | ⏳ waits for behaviors' CE-13141 (the claim's writer, the spot, the hold release — "in work here", their [note](https://github.com/pjanec/HROT/blob/behaviors/docs/blueprints/batches/NOTE_Behaviors_To_Aero_S8_And_The_Airfield_Scenarios.md)). Acceptance: their S6 `af-sortie`, S9 `af-divert` |
| 2 | CE-13143 the HQ | ⏳ S8 `af-hq-sortie` WRITTEN FIRST; the behaviour is not built. Found: `SupportCommand` sends a strike plane only against a reported air defence, never for a fire support request — S8 needs that too |
| 3 | CE-13150 helicopters at a field | ⏳ not started: claims a spot "like a plane", so it needs the same writer |
| 4 | CE-13151 the ejection demo | ✅ it existed; its checks could not name the pilot. New grammar `who: "type:<n>"` |
| 5 | CE-4272 an A-10 on the ground | ✅ was NOT fixed by the airfield model alone (it parked only beside a runway); fixed |
| 6 | CE-13152 OSM runways | ✅ |

## Gates

| suite | result | note |
|---|---|---|
| `Fdp.Toolkits.Tests` flight, runway and crash classes | 93 / 0 | |
| `Hrot.Editor.Tests` `ScenarioChecksTests`, `DirectorRunnerTests`, `LiveVerifyDriverTests` | 194 / 0 | new: `CE13151_ATypeSelector…` |
| `Hrot.Terrain.Osm.Tests` | 135 / 0 / 1 skipped | new: `Runways_AreJoined…` |
| `Hrot.Terrain.Import.Tests` `ImporterTests`, `AirfieldTerrainTests` | 60 / 1 | the red, `TheHeightStore_AtAFewPosts_EqualsTheInputGrid`, is red on `coordinator` too WHEN the road tool (SUMO) is installed, green on both without it: the net's roads re-level a compared post |
| `ua-shootdown-eject`, `ua-eject` (editor run) | 9 / 9, 8 / 8 | goldens re-captured; before, they differed only by the newly read fields and one shot row. Not run in a cluster |
| `af-hq-sortie` before its behaviour | RED as expected on 4 rows (no launch, no strike, no return, no second answer). ⚠ The scenario itself is NOT ready: its second fire support request is never raised in the 170 s probe, so S8 cannot pass yet even with the behaviour built | the first request does reach the HQ's chain (11.5 s) |

⚠ No red-proof mutation has been run yet for the three finished items. Ids allocated: none.
⚠ The merge raised the importer's revision: the first load of `airfield` re-imports it and the scenario runner's 30 s limit stops that. Import it once with `hrot-terrain-import --set assets/terrain-input/airfield --name airfield --replace`.
