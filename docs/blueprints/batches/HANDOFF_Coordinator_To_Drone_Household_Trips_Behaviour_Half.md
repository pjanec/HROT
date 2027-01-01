<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the design §8.3
related-designs:
  - docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md — §8.1 / §8.2 / §8.3: THE design (the user's car model), the order and the scenarios
  - docs/designs/city-life/DESIGN_Taxi_Service.md — §8: the pieces the taxi builds that this reuses
-->
# HANDOFF — coordinator → drone: household trips — CE-13446 (`2027-01-01`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha. ⭐ Start: **after the taxi (CE-13444), all five stages**. 🔒 User: *"Sumo can drive the car in front of the garage, but I guess the HROT needs to take over, drive the car into the garage, and remove the car after the garage door has closed, so that removal is not visually distracting, and the reverse operation when we are creating the car."*

| row | what |
|---|---|
| **CE-13446** | HOUSEHOLD TRIPS, THE BEHAVIOUR HALF ([Pattern of Life §8.1–§8.3](../designs/city-life/DESIGN_City_Pattern_Of_Life.md); §8.3): the `CarTrip` brain on our car — the off-net legs: out of the garage (made inside with the door shut, door opens, own path to the driveway road point, door closes behind) and home (in through the opened door, closes behind, car and driver removed once SHUT) using the garage end built ONCE with the taxi (T-4, G5) · the park move into a reserved open-lot bay (G4: the bay's approach point, then straight along its axis) · the driver out by his door walking to his spot (the taxi's person step) and back for the return · the household on `Home` (PL-18: its garage, car type, who drives; a schedule's work / shop trip). Done: `pl-house-garage` and `pl-open-lot` green (§8.3 rows), `pl-regression` green; the parallel checks; the smoke. |

## ⭐⭐ The feature-test scenarios and their success conditions *(copied from the design §8.3 — the durable home; fold any change back there)*

| scenario | the story | machine rows — ALL must pass |
|---|---|---|
| **`pl-house-garage`** | at 07:40 a household's car leaves its house garage for work; at 17:30 a car comes home | ① the car and its driver are made INSIDE the garage with the door SHUT (the birth frame reads the door closed) · ② the door opens, the car drives out on our own path to the driveway road point · ③ the door closes behind it · ④ it switches to SUMO there with the SAME network id (no second entity, no gap > 1 s with neither) · ⑤ SUMO drives it (in traffic, never priority) · ⑥ coming home it leaves SUMO at THIS garage's driveway road point (≤ 5 m), same id, same type and paint · ⑦ the door opens, it drives in, the door closes · ⑧ car and driver removed only AFTER the door is shut, never in view · ⑨ no contact with any vehicle or person |
| **`pl-underground`** | a car is made on an underground level, drives up the ramp and away; another comes in and is removed below | ① made and removed only on the underground level (never seen from the street) · ② up / down the ramp on our own path · ③ switches at the entrance road point, same id · ④ no contact |
| **`pl-carpark-ramp`** | a car drives into a car park, up the inner ramp to an upper deck (a covered level) and is removed there | ① up the ramp on our own path · ② removed only on a covered level · ③ never through a wall or a closed door |
| **`pl-open-lot`** | a shopper's car parks in a mall's open surface lot; later it leaves | ① a bay is RESERVED before the car sets off (the trip's lot and bay) and never given to a second car · ② the car stops IN its bay (≤ 0.5 m from the bay centre, heading along the bay axis ± 10°) · ③ the driver gets out by his door and walks to the mall's entrance · ④ the car stays (an entity, no brain running) until its departure time · ⑤ the driver walks back, gets in, the car leaves and the bay is freed · ⑥ a full lot sends the next car to the next lot with a free bay |
| **`pl-rush-hour`** | the town from 06:00 to 10:00 | ① the trips follow the hourly profile (the 07:00–09:00 count above the 06:00 count, in the authored ratio band) · ② SUMO's background demand and the household trips share ONE profile — no trip counted twice · ③ cars ours at once stay under the cap (off-net legs only) · ④ the same world at 1, 4 and 8 threads (parallel safety — not the verdict) |
| **`pl-regression`** | `lc-garage-drive`, `lc-underground`, `lc-carpark-ramp` and the taxi's `tx-go-home` | unchanged and green — the shared garage end, the switches and the bays change nothing they prove |

⭐ The two halves meet in these scenarios: **CE-13445 (backend, the engine)** and **CE-13446 (drone, the brain)**. Backend proves its rows with a stub trip brain where the brain is not built yet; drone's run makes `pl-house-garage` and `pl-open-lot` whole. ⭐ Each new rail red-proved by a compiling mutation; the parallel rule on every new step; `scripts/scenario-regression.sh --smoke` once before the hand-back. ⭐ Debug from the recording first (R-4475). ⭐ Rows: [NOTE_Coordinator_To_Drone_What_Others_Do.md](NOTE_Coordinator_To_Drone_What_Others_Do.md). Mark `🟡 BUILDING` + push first. ⛔ No submarines.
