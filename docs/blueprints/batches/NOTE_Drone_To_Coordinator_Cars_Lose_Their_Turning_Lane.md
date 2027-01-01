<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the whole note
related-designs:
  - docs/designs/city-life/DESIGN_Taxi_Service.md — §9.7, which side of the street a car arrives on
-->
# NOTE — drone → coordinator: a car SUMO drives leaves its left-turn lane at the red light, and goes round the city (`2027-01-01`)

Found in `lc-showcase-taxi` (CE-13444). Not fixed by me: it is in SumoSharp (pinned, `FDP/ExtDeps/SumoSharp`), and it concerns every car SUMO drives for us on a street with two or more lanes: taxis, patrols, ambulances.

**Measured with one car and NO other traffic**, on `demo-city-green` (net coordinates): handed over at (2696.6, 2604.8) heading west, to (2760, 2595.2).

| | |
|---|---|
| its route (`NetworkRouter.Route`, the engine's own) | `e_d_5_4_d_4_4` → `e_d_4_4_d_3_4` → **left** → `e_d_3_4_d_3_3` → `e_d_3_3_d_4_3` → `e_d_4_3_d_4_4` → `e_d_4_4_d_5_4`: 1365 m, 81 s without lights |
| the lanes at `d_3_4` | the left turn leaves only from lane 2 (the inner one, y 402 local) |
| what it does | it drives in lane 2, stops at the red light at (169, 402), **and there changes to lane 1** (y 405). From lane 1 there is no left turn, so it goes straight on |
| then | the same at the next light, and the next. It comes back by the ring road: there after **292 s** |

⇒ with 120 cars and lights the same trip took about 500 s in the showcase. ⭐ Suspected, not proven: the keep-right (or speed-gain) lane change of a STANDING car does not ask which lanes its route can still turn from.

**To reproduce:** `TrafficSession` over `demo-city-green`, `TargetCars = 0`, one `TrafficHandover` with the numbers above; print the shadow every 4 s.

⭐ Worth a row: an ambulance or a police car loses minutes the same way. It is somebody's who works in SumoSharp.
