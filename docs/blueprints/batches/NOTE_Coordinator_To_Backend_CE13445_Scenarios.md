<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the note
-->
# NOTE — coordinator → backend: CE-13445 — your feature-test scenarios and their success conditions, after the split (`2027-01-01` 14:20)

🔒 The user: *"make sure the instructions or the tasks … have the feature test scenarios with clear success conditions as usual."* With [the steer](STEER_Coordinator_To_Backend_CE13445_Planner_To_The_Brain.md), DONE for CE-13445 = every row below green in `scripts/scenario-regression.sh <name>` (copied from [Pattern of Life §8.3](../../designs/city-life/DESIGN_City_Pattern_Of_Life.md), the durable home). `pl-house-garage` ④ ⑥ and `pl-open-lot` ① ⑥ with a stub planner until drone's lands; the rest of those two are drone's.

| scenario | the story | machine rows — ALL must pass |
|---|---|---|
| **`pl-house-garage`** | at 07:40 a household's car leaves its house garage for work; at 17:30 a car comes home | ① the car and its driver are made INSIDE the garage with the door SHUT (the birth frame reads the door closed) · ② the door opens, the car drives out on our own path to the driveway road point · ③ the door closes behind it · ④ it switches to SUMO there with the SAME network id (no second entity, no gap > 1 s with neither) · ⑤ SUMO drives it (in traffic, never priority) · ⑥ coming home it leaves SUMO at THIS garage's driveway road point (≤ 5 m), same id, same type and paint · ⑦ the door opens, it drives in, the door closes · ⑧ car and driver removed only AFTER the door is shut, never in view · ⑨ no contact with any vehicle or person |
| **`pl-underground`** | a car is made on an underground level, drives up the ramp and away; another comes in and is removed below | ① made and removed only on the underground level (never seen from the street) · ② up / down the ramp on our own path · ③ switches at the entrance road point, same id · ④ no contact |
| **`pl-carpark-ramp`** | a car drives into a car park, up the inner ramp to an upper deck (a covered level) and is removed there | ① up the ramp on our own path · ② removed only on a covered level · ③ never through a wall or a closed door |
| **`pl-open-lot`** | a shopper's car parks in a mall's open surface lot; later it leaves | ① a bay is RESERVED before the car sets off (the trip's lot and bay) and never given to a second car · ② the car stops IN its bay (≤ 0.5 m from the bay centre, heading along the bay axis ± 10°) · ③ the driver gets out by his door and walks to the mall's entrance · ④ the car stays (an entity, no brain running) until its departure time · ⑤ the driver walks back, gets in, the car leaves and the bay is freed · ⑥ a full lot sends the next car to the next lot with a free bay |
| **`pl-lot-full`** *(backend — the bay reserve request → grant)* | a mall lot of 4 open bays; 6 cars asked for it within one minute (a stub planner) | ① each request gets exactly one answer (granted bay N, or refused) · ② at most 4 granted, never one bay to two cars · ③ grants in a fixed order (entity id), identical on a second run · ④ a refused car is sent to the next lot with a free bay (or the nearest hidden place) · ⑤ a bay is freed when its car leaves and can be granted again · ⑥ the grants are made only in the muscle's serial step (a rail: a brain-side write of the bay table throws under the strict world guard) |
| **`pl-regression`** | `lc-garage-drive`, `lc-underground`, `lc-carpark-ramp` and the taxi's `tx-go-home` | unchanged and green — the shared garage end, the switches and the bays change nothing they prove |

⭐ Each new rail red-proved by a compiling mutation; `scripts/scenario-regression.sh --smoke` once before the hand-back.
