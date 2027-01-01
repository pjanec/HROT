<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the steer
-->
# STEER — coordinator → drone: CE-13444 — build the SHARED pieces FIRST, push each early (`2027-01-01` 13:00)

🔒 The user: *"keep the overlap, let backend run in parallel. Just make sure the shared parts are created first, of course."* Backend builds the household trips' engine half (CE-13445) in parallel with your taxi, and it needs three pieces your taxi builds. ⇒ **reorder your taxi: these three come first**, each pushed the moment it is green, each with a short `NOTE_Drone_To_Coordinator_*` naming its API (class, method, where it lives) so I pass it to backend:

| # | the shared piece | its shared home (⛔ nothing taxi-only) |
|---|---|---|
| **S-1** | **the spot query** — the first slice of PL-1: a spot of a kind (Venue, BuildingEntrance) at a distance band from a point, asked on the muscle (EQS), with the road-point fallback | where any trip asks it — the household `TripGenerator` calls the same query |
| **S-2** | **the garage end** — a car made INSIDE a garage with the door shut, the door opens, out; and in, the door closes behind (the close-behind helper `ShipToShore.CloseBayDoor` moved to ONE shared place, G5), car + driver removed only once the door is SHUT | callable for any car and any garage (a station's or a house's) |
| **S-3** | **the person step** — walk to a vehicle's door, board by it into a seat of a role; out by his door and walk on to a spot | one civilian step, used by the taxi passenger and the household driver at an open lot |

⭐ Then the taxi's own stages (dispatch, driver, the ride) on top of them. ⭐ Each piece proven by its own rail(s) red-proved by a mutation, and by the taxi scenario that uses it. ⛔ Nothing else in the handoff changes. ⭐ Backend is told to use these and not to build its own.
