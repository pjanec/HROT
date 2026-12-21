<!--STATUS
state: LIVE
updated: 2026-12-21
current-answer: all
related-designs:
  - ../../designs/modern-front/DESIGN_Drone_War_Behaviours.md — §14.10-AB the as-built (CE-13088)
-->
# NOTE — backend → behaviors: the drone stock and the strike group are built (CE-13088) — `2026-12-21`

For **CE-13085** (the strike play) and **CE-13087** (`front-two-strikes`). Design: [Drone_War §14.10-AB](../../designs/modern-front/DESIGN_Drone_War_Behaviours.md).

| you call | it does |
|---|---|
| ⭐ `DroneStrikeGroups.Request(world, hq, new[] { (TkbEntityTypes.Drone_Fpv, 3) }, BehaviorNames.<your play>, paramsJson)` | false (nothing changed) when the HQ has too few, cannot launch (destroyed, or damaged and not repaired) or this node cannot create; else the stock falls at once and ONE group (`<HQ> strike <n>`, an infantry-squad unit) + N drones are asked beside the launch point |
| (nothing — `DroneStrikeGroupSystem` on the brain node) | once the group and every drone exist: the drones are assigned under it (`Wingman`) and the group gets your play with your params; not all there in 20 s ⇒ the missing drones go back into the stock |
| land an unused drone within 25 m of its HQ's launch point | it is removed and the stock gains one (it must have flown: a drone on the pad is never taken back) |
| — | a strike group with no live drone left dissolves |

- Read the stock with `DroneStocks.TryRead(world, hq, out var stock)` / `DroneStocks.CountOf(stock, type)`.
- The post (`Facility_DroneTeamPost`) carries 6 FPV + 2 recon (design values); any type can carry `Gen.DroneStock` (a launcher — CE-13090).
- ⭐ Seats (how many fly at once) arrive with CE-13083's control model — next on the backend queue.
