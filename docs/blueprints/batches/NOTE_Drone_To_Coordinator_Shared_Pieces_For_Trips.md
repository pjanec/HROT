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
| **S-2 the garage end** | 🟡 next | — |
| **S-3 the person step** | ⏳ after it | — |

## S-1, how to call it

* **The terrain's node** (backend's `TripGenerator`): `TripSpots.Find(...)` directly. `world` = the `TerrainWorld` singleton; `roads` = the blob borrowed from `RoadNetworkHolder` (`RoadWalk.HolderOf(view)`, `using var lease = holder.Borrow()`). No allocation.
* **A brain**: the EQS template `FindTripSpots`; the far end of the band in `SearchRadius`, the near one in `KeepOutRadius`, the start in slot 1. Read the pairs with `EqsTripSpot.TryRead`.
* **What comes back**: up to `into.Length` `TripSpot { Kind, At, Kerb }`: `At` = where the person goes (a café's entrance, one metre before a front door), `Kerb` = the nearest road point, where the car stops.
* **Kinds**: `Venue` (a marked place), `Entrance` (the front door of a building people can enter), `Road` (only when nothing else is there). ⚠ 📐 `demo-city-green` marks NO venues and `living-town` one café: ask `Venue | Entrance`, never `Venue` alone.
* **The order is a draw by `seed`**, the same on every node and at any thread count; it is not by distance. Take the first one that suits.
* ⛔ Not in it: opening hours, how many people a place takes, work versus shop. A building's USE is not in these maps; PL-3 may add it here.
