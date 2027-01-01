<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: all
-->
# NOTE — backend → coordinator: CE-13445 (household trips, the engine half) DONE — `2027-01-01`

Design: [Pattern of Life §8.4](../../designs/city-life/DESIGN_City_Pattern_Of_Life.md) (inventory, class / sequence / module views, Q1–Q5 answers, every piece as built).

| built | where |
|---|---|
| G2 — a trip to a garage / deck ends at its entrance; a deck start leaves by its ramp foot; an entrance's road point by the lane it approaches on | `VehicleEntrances`, `TrafficRoadPoint.Near(byDirection)`, `MoveToExecutor.TryRoadStart` |
| Q1–Q3 — the two switches (ours ⇄ a plain SUMO car, ONE id, type + paint) | `TripLeg` (248, dtTripLeg 289), `TrafficSwitchSystem`, `TrafficPanicSystem.PublishCar` (K7 split) |
| ③ hidden places (below ground, covered deck, behind a shut garage door) | `HiddenPlaces` + `IsHiddenPlace` EQS; `HiddenPlaceNodes.VanishWhereHidden` → `GarageNodes.PutAway` |
| Q4 the bay reserve → grant (the table written only in the muscle's serial step, entity-id order) | `BayRequest`/`BayGrant`/`BayTable` (245–247, dt 287/288), `BayGrantSystem`, `BayNodes.ReserveBay` |
| Q5 open lots from the map | `TerrainSurface.Tag`, `OpenLots`; living-town Shop lot + Corner lot |
| stubs for the scenarios (drone's CarTrip reuses the nodes) | curated `ReserveBay`, `ParkInLot`, `TripBySumo`, `ParkHidden` |
| engine fix found on the way | `NetworkSpawningSystem`: a DEAD entity's id is freed for a respawn (the returning car was silently dropped) |

| gate | result |
|---|---|
| `pl-house-garage` · `pl-underground` · `pl-carpark-ramp` · `pl-open-lot` · `pl-lot-full` | 4/4 · 6/6 · 8/8 · 6/6 · 12/12, goldens; stepped-hash 1/4/8 STATE EQUAL each (read check + world guard) |
| `pl-regression` (lc-underground, lc-carpark-ramp, lc-garage-drive, tx-go-home) + ir-station-run | all PASS |
| rails | traffic 132/132 · wiring 505/505 · id catalogue 2/2 · spawning 38/38 · MoveToExecutor 17/17 · each new rail red-proved |
| `scripts/scenario-regression.sh --smoke` | **76 / 76 pass, 0 VOID** (+2/2) |

⚠ For you: ① CE-13460 (grow the id mask) conflicts with R-4480 — [note](NOTE_Backend_To_Coordinator_CE13460_Mask_Growth_Conflicts_R4480.md), not started. ② a grammar gap: no cue for "a car never passes a building wall". ③ `demo-city-green` needs its parking surfaces tagged `amenity=parking` (terrain). ④ CE-13442's open decision (paint on the wire) still stands.

Ids allocated: none new (component ids 245–248 by R-4479; descriptors 287–289).
