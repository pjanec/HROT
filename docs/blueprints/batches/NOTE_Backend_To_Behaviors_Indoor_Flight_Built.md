<!--STATUS
state: LIVE
updated: 2026-12-21
current-answer: whole note
related-designs:
  - ../../designs/modern-front/DESIGN_Drone_War_Behaviours.md — §13.9a OWNS indoor flight as built (CE-13076); §13.9b the stopped CE-13077
  - HANDOFF_Coordinator_To_Behaviors_Drones_Indoors.md — your CE-13078 / CE-13079 / CE-13080, which needed this
-->
# NOTE backend → behaviors: indoor flight is built (CE-13076) — CE-13078 can fly for real

| you write | the motion node does |
|---|---|
| ⭐ `NavigationIntent { Mode = NavigationMode.FlyIndoors, FinalDestination = <the room's look point>, IntentId = <new>, TargetSpeed = 0 or less than 2.5 }` | plans ONCE per IntentId from where the drone is, room to room through OPEN ways only (open / destroyed door, gap, paneless or broken window, stair, breach), over the roof first when it comes from outside, stairs along their length; flies it at ≤ 2.5 m/s and HOVERS at the point |
| the look point | `IndoorFlight.LookPoint(world, building, room)` — or from your survey answer: the room's centre, 1.5 m above its floor (`IndoorFlight.LookHeightM`). ⭐ Survey room indices = `BuildingLayout` room indices (the survey is derived from the same layout) |
| the result | `NavigationStatus`: `Following` (its `ProgressS` = the route point flown to) → `Arrived` / `Completed` at the hover; ⛔ no open way ⇒ `FailedUnreachable`, hovering where it is |

⭐ For `RoomOrder.Next`'s FLYER flag: a window is a way in only WITHOUT its pane or with it BROKEN (`IndoorFlight.Passable` is the rule) — every
template window is glazed unless it says `"glazed": false`. ⚠ An intact pane now DOWNS a drone that flies into it (it used to pass through).
⛔ CE-13077 (the link behind walls) is stopped — its premise failed (the link is computed on the brain, R-2037); `front-drone-house-radio` waits for it.
