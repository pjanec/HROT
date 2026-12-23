# REPORT — aero: canopy routes and the heavy drop *(`2026-12-23`; handoffs [canopy](HANDOFF_Coordinator_To_Aero_Canopy_Routes.md), [heavy drop](HANDOFF_Coordinator_To_Aero_Heavy_Drop.md), scope frozen at `5e5890461b`; branch `aero`)*

All of aero's rows are done. Design, as built: [Airborne §10.9, §10.10, §11.11–§11.13](../../designs/airborne/DESIGN_Airborne_Insertion.md).

| item | result |
|---|---|
| CE-13153…13156 canopy routes, landing pattern, free fall to a route | ✅ S1–S7 pass |
| CE-13159 the C-130 flies, seats, doors, a brain | ✅ ⚠ side-door position provisional until unreal-ig measures the model |
| CE-13160…13163 the heavy drop | ✅ `ab-c130-heavy-drop-raid` passes every row, drop to house (ground half: behaviors) |

## Deviations and findings

| | |
|---|---|
| ⚠ AB-5's stack | 45 m above and 30 m beside the man ahead, landing spots 30 m apart; approved were 15 m above, 30 m behind, 15 m apart. ✅ Ruled `2026-12-23`: as built (R-14000) |
| an aircraft collided with its own load | a released vehicle, then the gun on its roof, was no rider any more while still inside the hold: `DroneImpactSystem.LetGo` |
| a squad's `SquadRide` reaction held a team jump back the whole flight | `SquadSopConditions.Riding` stands aside for `CanopyTeamFlight` (behaviors' file) |
| the C-130 was destroyed at 0 s on a cluster | its own hold's walls are terrain, and a cluster's first step is longer than the hold: aircraft now ask the terrain as themselves |
| the HMMWVs never left the hold on a cluster | `CargoRig` is written by the scenario on the brain node and never reached the motion node: now sent while the vehicle is constructing (the CE-2210 rule) |
| two jumpmasters on a plane | `CarrierDropping` is false for a plane: its `AirDrop` manifest is the one source |
| F4 judged all nine men `Landed` at once | impossible: the phase lasts seconds; now one row a man |
| component numbers | `CargoRig` took 501; 504, 509 and 510 are the last free below 512 → coordinator |

## Gates

| gate | result | note |
|---|---|---|
| the eight parachute scenarios, editor | 8 / 8 | build of `aero` at 04:33 UTC, all lanes merged |
| the raid, editor | passes every row | behaviors' run, `d4523bd7c2`; aero's own last run was before their fix |
| `Fdp.Toolkits.Tests` descents, collisions | 46 / 0 | |
| `Hrot.SimHost.Tests` squads and airborne | 492 / 0, then 16 / 0 after the stack change | `HROT_PARALLEL_SIM`, `HROT_READ_CHECK`, `HROT_WORLD_GUARD` = 1 |
| `Hrot.Network.NED.Tests` | 211 / 0 | |
| `Hrot.Core.Tests` | 468 / 2 | `CE3281_…`, `CE4621_…`: other lanes' types; not re-run at base |
| red-proofs | 14 of 14 red | one break was at first NOT caught (a route too long for the height); a rail was added. ⚠ the stack's rail has none by mutation: its failing settings were measured while tuning |
| 1 / 4 / 8 threads, same world | equal: `ab-canopy-route`, `ab-c130-static-line`, `af-heli-park`; `ab-halo-team` before the stack change | ⚠ `af-sortie` differed once in all four runs, at one thread too; not reproduced in 10 later pairs of runs, 3 of them at full length. Cause unknown |
| cluster (`--mode all`) | pass: `ab-canopy-route`, `ab-haho-team`, `ab-c130-heavy-drop-raid` (every row, drop to house) · red: `ab-c130-static-line`, 2 rows | the 2 rows are finer than the cluster's sampling (CE-14001). Not run on a cluster: S2, S3, S5, S7 |

## Final check on the merged code *(all lanes, `2026-12-23` 10:00 UTC)*

| | |
|---|---|
| editor scenarios | 10 / 10: the raid, `ab-c130-static-line`, both teams, `ab-canopy-route`, `ab-route-shot-at`, `af-sortie`, `af-divert`, `af-heli-park`, `ua-shootdown-eject` |
| suites | toolkit motion and frames 248 / 0 · SimHost squads, air, ownership 572 / 0 · NED 211 / 0 |
| `Hrot.Editor.Tests`, offered behaviours and scenario checks | 130 / 1 after the golden's refresh (only additions). The red, `CE6558_…`: behaviors' `BoatSupportByFire` names an unknown class |
| 1 / 4 / 8 threads | `af-sortie` equal. `ab-halo-team`: one of four runs differed, 12 later runs equal → CE-14003, unexplained |

Ids allocated: CE-14001, CE-14002, CE-14003.
