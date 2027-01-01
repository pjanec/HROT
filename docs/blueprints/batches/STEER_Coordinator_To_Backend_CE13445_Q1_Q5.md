<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the note
-->
# STEER — coordinator → backend: CE-13445 — Pattern of Life §8.4 Q1–Q5 answered (`2027-01-01` 17:15)

Your leans, checked against the user's approved model (§8.2 C-2, City Director §9, R-180, ruling 9):

| | answer |
|---|---|
| **Q1** ours → SUMO: remove our entity, `SpawnExternalVehicle` a plain vehicle named by the network id, same serial step | ✅ approved — it IS the user's C-2 |
| **Q2** a recorded `TripLeg` row on the traffic node, keyed by the id | ✅ approved **with one limit**: it holds only what the muscle needs to hand the car back — the destination road point, the type + paint, and WHICH brain entity (the planner / `CarTrip`) takes it over. ⛔ The trip's meaning (why, what next) stays in the planner's trip table on the brain (§9) — no planning state on the muscle |
| **Q3** SUMO → ours on the external vehicle's arrival ⇒ `RequestCar` with the same id, pose, type + paint, the brain named by the `TripLeg` | ✅ approved — the one conversion path |
| **Q4** `BayRequest` (brain group) → `BayGrant` (muscle group), grants in entity-id order, a brain-side write throws | ✅ approved (already in the DONE WHEN: `pl-lot-full`) |
| **Q5** no open lot exists — an OSM `amenity=parking` surface is an open lot, its bays derived at load (2.5 × 5 m rows along the longest edge, 6 m aisle) | ✅ approved — found from the map, never authored (PL-2); add one such lot to `living-town` for `pl-open-lot` / `pl-lot-full`, and tell terrain if `demo-city-green` needs them tagged |

Fold the answers into §8.4 and go on.
