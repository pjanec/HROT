<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the design §8.3
related-designs:
  - docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md — §8.1 / §8.2 / §8.3: THE design (the user's car model), the order and the scenarios
  - docs/designs/city-life/DESIGN_Taxi_Service.md — §8: the pieces the taxi builds that this reuses
-->
# HANDOFF — coordinator → backend: household trips — CE-13445 (`2027-01-01`)

Dispatched at `3604fd25ae` (⭐ RE-DISPATCHED under rule 1a — the first stamp `069ab8c06d` was never merged by backend nor started, ancestry checked 13:00; the change is the ORDER section below). Your scope is FROZEN at that sha. ⭐ Start: **after CE-3936 and CE-13442**. 🔒 User: *"Sumo can drive the car in front of the garage, but I guess the HROT needs to take over, drive the car into the garage, and remove the car after the garage door has closed, so that removal is not visually distracting, and the reverse operation when we are creating the car."*

| row | what |
|---|---|
| **CE-13445** | HOUSEHOLD TRIPS, THE ENGINE HALF ([Pattern of Life §8.1–§8.3](../designs/city-life/DESIGN_City_Pattern_Of_Life.md); §8.3 the order): ① G2 — each house garage / car-park / underground entrance records its DRIVEWAY / ENTRANCE road point, and a trip to it ends there, not on the road nearest the destination · ② C-2 — the two switches keeping ONE network id: ours → a plain SUMO vehicle at the driveway road point, and SUMO → ours at the destination's road point through the ONE conversion path (AQ93's hit-car path, with CE-13442's type + paint kept) · ③ §8.2 — hidden places (house garages, underground levels, covered decks) and open lots with their bays derived at load; the open lot's bay table (C-4, unmanaged, recorded, written only by the muscle's serial step, grants in entity-id order) · ④ C-1 / C-5 — the `TripGenerator` on the muscle: PL-5's ONE hourly profile shared with SUMO's demand (no trip counted twice), seeded, the trip table by car id (unmanaged, recorded), a cap on cars ours at once; it asks for car + driver through the existing creation path. ⛔ None of the taxi's files (drone, CE-13444). Done: `pl-underground`, `pl-carpark-ramp`, `pl-rush-hour` green (§8.3 rows), `pl-house-garage` ④ ⑥ green with a stub trip brain, `pl-regression` green; the smoke. |

## ⭐⭐⭐ THE ORDER — the SHARED pieces first, one owner each *(the user: "keep the overlap, let backend run in parallel. Just make sure the shared parts are created first, of course.")*

Drone builds three pieces FIRST in its taxi (CE-13444, [the steer](STEER_Coordinator_To_Drone_Taxi_Shared_Pieces_First.md)) and pushes each with a note: **S-1 the spot query** (PL-1's first slice) · **S-2 the garage end** (made inside with the door shut / removed once shut; the shared close-behind helper, G5) · **S-3 the person step** (board / alight by the door, walk on to a spot). ⛔ **Do NOT build your own copy of any of them.**

| your order | | waits for |
|---|---|---|
| **①** G2 — the driveway / entrance road points | not shared | nothing |
| **②** C-2 — the two switches with ONE id (ours → SUMO; SUMO → ours through the one conversion path, with your CE-13442) | not shared | your CE-13442 |
| **③** the hidden places and the open lots' bay table (C-4) | not shared | nothing |
| **④** the `TripGenerator` (C-1 / C-5, PL-5's one profile) — its DESTINATION from S-1 and its car BIRTH / REMOVAL through S-2 | uses drone's S-1 and S-2 | ⭐ S-1 and S-2 pushed — check by ancestry (`git merge-base --is-ancestor <sha> origin/drone`, the sha from drone's note) and merge `origin/drone` when they are in; until then do ① ② ③, and if you reach ④ first, write the trip table and the profile with a stub for the two calls and say so |

## ⭐⭐ The feature-test scenarios and their success conditions *(copied from the design §8.3 — the durable home; fold any change back there)*

| scenario | the story | machine rows — ALL must pass |
|---|---|---|
| **`pl-house-garage`** | at 07:40 a household's car leaves its house garage for work; at 17:30 a car comes home | ① the car and its driver are made INSIDE the garage with the door SHUT (the birth frame reads the door closed) · ② the door opens, the car drives out on our own path to the driveway road point · ③ the door closes behind it · ④ it switches to SUMO there with the SAME network id (no second entity, no gap > 1 s with neither) · ⑤ SUMO drives it (in traffic, never priority) · ⑥ coming home it leaves SUMO at THIS garage's driveway road point (≤ 5 m), same id, same type and paint · ⑦ the door opens, it drives in, the door closes · ⑧ car and driver removed only AFTER the door is shut, never in view · ⑨ no contact with any vehicle or person |
| **`pl-underground`** | a car is made on an underground level, drives up the ramp and away; another comes in and is removed below | ① made and removed only on the underground level (never seen from the street) · ② up / down the ramp on our own path · ③ switches at the entrance road point, same id · ④ no contact |
| **`pl-carpark-ramp`** | a car drives into a car park, up the inner ramp to an upper deck (a covered level) and is removed there | ① up the ramp on our own path · ② removed only on a covered level · ③ never through a wall or a closed door |
| **`pl-open-lot`** | a shopper's car parks in a mall's open surface lot; later it leaves | ① a bay is RESERVED before the car sets off (the trip's lot and bay) and never given to a second car · ② the car stops IN its bay (≤ 0.5 m from the bay centre, heading along the bay axis ± 10°) · ③ the driver gets out by his door and walks to the mall's entrance · ④ the car stays (an entity, no brain running) until its departure time · ⑤ the driver walks back, gets in, the car leaves and the bay is freed · ⑥ a full lot sends the next car to the next lot with a free bay |
| **`pl-rush-hour`** | the town from 06:00 to 10:00 | ① the trips follow the hourly profile (the 07:00–09:00 count above the 06:00 count, in the authored ratio band) · ② SUMO's background demand and the household trips share ONE profile — no trip counted twice · ③ cars ours at once stay under the cap (off-net legs only) · ④ the same world at 1, 4 and 8 threads (parallel safety — not the verdict) |
| **`pl-regression`** | `lc-garage-drive`, `lc-underground`, `lc-carpark-ramp` and the taxi's `tx-go-home` | unchanged and green — the shared garage end, the switches and the bays change nothing they prove |

⭐ The two halves meet in these scenarios: **CE-13445 (backend, the engine)** and **CE-13446 (drone, the brain)**. Backend proves its rows with a stub trip brain where the brain is not built yet; drone's run makes `pl-house-garage` and `pl-open-lot` whole. ⭐ Each new rail red-proved by a compiling mutation; the parallel rule on every new step; `scripts/scenario-regression.sh --smoke` once before the hand-back. ⭐ Debug from the recording first (R-4475). ⭐ Rows: [NOTE_Coordinator_To_Backend_What_Others_Do.md](NOTE_Coordinator_To_Backend_What_Others_Do.md). Mark `🟡 BUILDING` + push first. ⛔ No submarines.
