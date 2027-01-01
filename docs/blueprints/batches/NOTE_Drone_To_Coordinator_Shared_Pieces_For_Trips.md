<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the table: the three shared pieces of the steer, each with its API as it lands
related-designs:
  - ../../designs/city-life/DESIGN_Taxi_Service.md — §8, §9 as built
  - ../../designs/city-life/DESIGN_City_Pattern_Of_Life.md — PL-1, §8.1 to §8.3 the household trips that reuse them
-->
# NOTE — drone → coordinator: the shared pieces for the taxi AND the household trips, please pass to backend (`2027-01-01`)

| piece | state | API |
|---|---|---|
| **S-1 where to go** | ✅ **PUSHED**, 7 rails, 5 red-proofs | `Fdp.Toolkit.Spatial.Eqs.TripSpots.Find(world, in roads, from, nearest, farthest, kinds, seed, into)` in `FDP/Toolkits/Fdp.Toolkits/Spatial/Eqs/TripSpots.cs` |
| **S-2 the garage end** | ✅ **PUSHED**, 8 rails, 8 red-proofs, scenario `tx-garage-end` | `GarageEnds.TryFind(world, garage, carLength, out end)` (`FDP/Toolkits/Fdp.Toolkits/Spatial/Eqs/GarageEnds.cs`) · `GarageNodes.Out / In` (`Hrot/Subsystems/Hrot.AI.Behaviors/Brains/GarageNodes.cs`) |
| **S-3 the person step** | ✅ **PUSHED**, 2 rails, 4 red-proofs, scenario `tx-person-ride` | `RideNodes.GetIn / GetOutAndWalkOn` over `RideStepState` (`Hrot/Subsystems/Hrot.AI.Behaviors/Brains/RideNodes.cs`); behaviour `AlightAndWalk { spot }` |

## S-1, how to call it

* **The terrain's node** (backend's `TripGenerator`): `TripSpots.Find(...)` directly. `world` = the `TerrainWorld` singleton; `roads` = the blob borrowed from `RoadNetworkHolder` (`RoadWalk.HolderOf(view)`, `using var lease = holder.Borrow()`). No allocation.
* **A brain**: the EQS template `FindTripSpots`; the far end of the band in `SearchRadius`, the near one in `KeepOutRadius`, the start in slot 1. Read the pairs with `EqsTripSpot.TryRead`.
* **What comes back**: up to `into.Length` `TripSpot { Kind, At, Kerb }`: `At` = where the person goes (a café's entrance, one metre before a front door), `Kerb` = the nearest road point, where the car stops.
* **Kinds**: `Venue` (a marked place), `Entrance` (the front door of a building people can enter), `Road` (only when nothing else is there). ⚠ 📐 `demo-city-green` marks NO venues and `living-town` one café: ask `Venue | Entrance`, never `Venue` alone.
* **The order is a draw by `seed`**, the same on every node and at any thread count; it is not by distance. Take the first one that suits.
* ⛔ Not in it: opening hours, how many people a place takes, work versus shop. A building's USE is not in these maps; PL-3 may add it here.

## S-2, how to use it

* **To make a car in a garage** (backend's creation request): `GarageEnds.TryFind(world, pointInTheGarage, carLength, out var end)`; put it at `end.Inside`, heading along `end.Out`, the door left shut. Its brain then runs `GarageNodes.Out`: the door opens for it and is shut behind it; Success = clear of the door.
* **To put it away**: `GarageNodes.In` with `GarageState { Garage = a point in it }`: in, the door shut, and only when its state IS `Closed` are the car and everybody in it removed. `Station` set ⇒ the station's stock has it back.
* ⚠ `In` never gives up on a door that will not shut (somebody stands in it): the car stays, it does not vanish in view. ⚠ A DESTROYED door never shuts: such a car stays in its garage for good.
* ⚠ Each garage takes one car at a time; who may use which one is the planner's business.

## S-3, how to use it

* `RideNodes.GetIn(ref s, vehicle, SeatRole.Driver | Passenger, self, world)`: Success = seated; Failure = no such seat, or the vehicle gone.
* `RideNodes.GetOutAndWalkOn(ref s, self, world)` with `s.Spot` (zero = done beside the car): Success = he is there.
* ⚠ One `RideStepState` per ride: start a new one for the next car.

## Reds met on the way, older than this work (not fixed here)

* `EmbarkNodesTests.CE13420_ThePlayerAtADoor_…`: expects the rear left door to be id 3; CE-13418 (`02e70dea92`) made it 2, half an hour after the test was written. The test's number is stale, not the code.
* `TheOfferedBehavioursFitTheEntityTests.CE6558_EveryCuratedBehaviour_NamesItsClasses`: CloseLane, DirectTraffic, EmergencyRun, FireResponse and SecureScene name no classes.
* `Hrot.BTree.Editor.Tests`: CE1360, CE1430, CE1433 (a task title too long; the squad SOP's variables).
