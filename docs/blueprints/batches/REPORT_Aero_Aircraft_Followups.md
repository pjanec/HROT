# REPORT — aero: the aircraft follow-ups *(`2026-12-23`; [handoff](HANDOFF_Coordinator_To_Aero_Aircraft_Followups.md), scope frozen at `ffd70f4850`; branch `aero`)*

All six items are done. Design: [Airfields §18, §19a, §20](../../designs/air-attack/DESIGN_Airfields_And_Runways.md).

| # | item | result |
|---|---|---|
| 1 | CE-13142 going home, the divert, the turnaround | ✅ `af-sortie` 5/5, `af-divert` 3/3 |
| 2 | CE-13143 the HQ | ✅ `af-hq-sortie` 13/13 |
| 3 | CE-13150 helicopters at a field | ✅ `af-heli-park` 7/7. ⚠ given by order: no helicopter type has it in its standing orders |
| 4 | CE-13151 the ejection demo | ✅ `ua-shootdown-eject` 9/9, `ua-eject` 8/8 |
| 5 | CE-4272 an A-10 on the ground | ✅ |
| 6 | CE-13152 runways from OSM | ✅ |

## Deviations and findings

| | |
|---|---|
| `af-divert` | its plane had an authored landing route, which never diverts: it now goes home by its standing orders. The gap is **CE-14000** (open) |
| `af-hq-sortie` | the second fire request is scripted (new check action `do: report`): with the mortar destroyed the platoon has nothing left to ask for |
| a parked plane read as flying | the 1.5 m rule against an A-10's 1.75 m reference height; planes now 5 m |
| a helicopter sent straight to a ground point | skims into the ground at full speed; it flies over its spot first |

## Gates

| suite | result | note |
|---|---|---|
| plane scenarios: `af-shot-down` `af-two-planes` `af-landing` `ua-air-attack` `ua-air-strike` `ua-eject` `ua-shootdown-eject` `ac-dogfight-1v1` `ac-cap` `ac-winchester` `uc-a10-zu23-dry` | pass | editor run. `ac-winchester` and `ua-air-strike` differ from their goldens; `ac-winchester` differs the same way at the commit before CE-13142; `ua-air-strike` not traced |
| `ac-sam-dodge` | 1 row red | CE-3784, filed by backend, red before |
| `Hrot.SimHost.Tests`: `ReturnToBase`, `RunwayClaims`, `CE13143`, `CE2312`, `CE4617`, `CgfLogicPack`, `Ejection`, drones | pass | with the parallel checks (`HROT_PARALLEL_SIM`, `HROT_READ_CHECK`, `HROT_WORLD_GUARD`) |
| `Hrot.Editor.Tests`: `ScenarioChecksTests`, `TheOfferedBehaviours…` | pass | the offered list also gained other lanes' behaviours |
| `Hrot.Core.Tests` | 468 / 2 | `CE3281_…` (jets, a bow), `CE4621_TheMotorcycle…`: other lanes' data; not re-run at base |
| red-proofs | 12 of 12 red | CE-13142 ×4, CE-13143 ×1, CE-13150 ×5, CE-4272, CE-13152. ⚠ CE-13151's rail was not re-proved |
| cluster (`--mode all`, `2026-12-23`) | pass: `af-sortie`, `af-heli-park`, `af-hq-sortie`. `ua-shootdown-eject`: the ejection works after a hit, but the jet was hit in 2 of 4 runs (CE-14002) | `af-divert` not run |
| 1 / 4 / 8 threads, same world | `af-heli-park` equal | `af-sortie`: see the [canopy report](REPORT_Aero_Canopy_And_Heavy_Drop.md) |

Ids allocated: CE-14000, CE-14002.
