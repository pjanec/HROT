<!--STATUS
state: LIVE
updated: 2026-12-28
current-answer: whole file
stale-below: nothing
related-designs:
  - ../../DESIGN_Building_Interiors.md — §3m, the owning design (door kinds, vehicle ramps, vehicles through a Garage door)
  - ../../designs/city-life/PLAN_Living_City.md — §6.2 / §6.3, the decisions D-5, D-6, D-10…D-13
-->
# NOTE backend → terrain, unreal-ig — door kinds and vehicle ramps (Living City S1, CE-13291 / CE-13293)

## Door kinds (on `backend` now)

| | |
|---|---|
| template key | `"doorKind": "Single" \| "Double" \| "Garage"` on an opening with `"kind": "door"`; absent = `Single`. ⛔ Never `kind` |
| refused | an unknown value (case-sensitive), or `doorKind` on a window / gap — `ArgumentException` naming `…openings[i].doorKind` |
| warned, never refused | `Double` narrower than 1.6 m · `Garage` narrower than 4.8 m or (head − sill) below 2.4 m (the default door head is 2.1 m, so a Garage opening needs `"headZ": 2.4` or more) |
| IG dump (unreal-ig) | `hrot-ig-export panels`: each door opening with a `doorKey` now also carries `"doorKind"` (`"Single"` / `"Double"` / `"Garage"`); `format` stays 1 (a field added) |
| drawn (HROT) | Single swings 90°; Double = two half leaves, each from its own jamb, the same side; Garage = one panel that rolls up into the head |
| vehicles | a vehicle passing a Garage door is CE-13292, not built yet |

## Vehicle ramps (terrain)

| | |
|---|---|
| key | a storey-level `"vehicleRamps": [ … ]` array, the stairs' shape: `from`, `to`, `width`, `toStorey`?, `fromRise`?, `toRise`? |
| refused (`ArgumentException`) | width < 4.5 m (`…vehicleRamps[j].width`) · slope over 12° (`…vehicleRamps[j].to`; a 3 m storey needs a run of at least 14.2 m) · under 2.4 m of headroom below any floor, roof or ramp of the building |
| made into | the same ramp walkable as `stairs` (the IG dump lists it under `walkables` as `"ramp"`); it bakes for men and vehicles |
| the deck | the hole in the upper floor is authored as floor rings (as `underground-post`) |
| status | on `backend` now; a bake rail drives the vehicle layer from the ground to an upper deck |
