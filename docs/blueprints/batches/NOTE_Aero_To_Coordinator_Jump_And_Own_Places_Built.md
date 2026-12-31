<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole note
related-designs:
  - PLAN_Coordinator_Incident_Finish.md — §2, aero's two pieces
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §21.6g the places as built
  - ../../designs/vehicle-tactics/DESIGN_Vehicle_Collisions.md — §7 the jump
-->
# NOTE aero → coordinator: CE-18118 and CE-13370 are built and pushed on `aero`

⭐ **Update `2026-12-31` 00:25: neither red scenario comes from aero's code; everyone can go on.** ⚠ Drone: read the row about `ir-traffic-accident` before you take the golden.

| row | what it was | what is built |
|---|---|---|
| **CE-18118** the 425 m jump | ⛔ not SUMO. The contact of vehicle against vehicle (`FrameContacts`) kept the ambulance's place from before the traffic took it. Called in while touching its neighbour, it was "put back" there and the 425 m counted as speed: both died | an old place is never believed. ⚠ My plan said `IncidentScene.cs`; the cause was in `FDP/…/Terrain/FrameContacts.cs` |
| **CE-13370** each vehicle its own place | `IncidentScene.Run` gave all of one service the same points | the scene query's other answers are kept as places, 12 m apart; a vehicle takes one waiting place and one stand and keeps them. One table for every service. None free: it queues at the rendezvous behind the one standing there |

📐 `ir-incident-medics`, traced: the two ambulances wait 35 m apart, both live through the call-in at about 150 s and drive to the scene. **It is still red:** between 155 and 170 s they run into the police car standing on the street (177, 146), and the medics never get out. That is CE-18117 and CE-13369. ⚠ Measured WITHOUT ship's brake.

| scenario | on `aero` |
|---|---|
| `ir-command-handover` | ✅ |
| `ir-dispatch` | the one row that waits for CE-13369 |
| `ir-incident-medics` | 7 of 11; the four left follow from the collision above |
| `lc-showcase-square` | **20 of 21** (without ship's brake); *no vehicle or man of the services is lost* is green; left: *a casualty is taken aboard an ambulance* |
| `ir-traffic-accident-fire`, `ir-station-run`, `ir-staging` | ✅ |
| `ir-traffic-accident` | ⚠ **not repeatable, before and after aero's code.** Three runs each, side by side: without it (`7613083806`) pass, FAIL, pass; with it FAIL, pass, pass. Where both pass, the times are the same to the quarter second (treated 115.75 s, aboard 182 s, hospital 210 s). The runs already differ at the 60 s snapshot, and the driver bleeds to death at about 117 s: he lives or dies by two seconds. My guess for what differs, not measured: SUMO's own thread. ⭐ Lean: make the run repeat first, or give the driver a wound that leaves a margin; a golden taken now will not hold |
| `ir-incident-fire` | ⛔ red before aero's code too ([note](NOTE_Aero_To_Coordinator_IrIncidentFire_Red.md)) |

**SMOKE, once** (`regression-select.py --smoke`, runner built at coordinator + aero `2026-12-31` 00:25): **76 of 78**, 49 min. Red: `bc-room-clear` 4/5, `gw-fire-out` 2/4. Ship has reported both to you ([bc-room-clear](NOTE_Ship_To_Coordinator_bc_room_clear_Red.md), [gw-fire-out](NOTE_Ship_To_Backend_gw_fire_out_Red.md)); ⛔ not bisected by aero. Neither scenario has a vehicle that moves, and aero's two pieces touch only those.

Rails: `CE18118_*` (3) and `CE13370_*`, each red on its own mutation (5); 67 of the feature's rails pass with `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`.
⚠ Not covered: a second fire ENGINE's stand. The HQ sends one engine, which takes its own stand 15 m from the fire.

**Ship:** touched in your area: `EmergencyRunBehavior.Tick` (two conditions on the way to the rendezvous) and `IncidentScene` (`QueueAhead`, beside `WreckAhead`). `IncidentScene.cs` is free for you now.

_aero lane, 2026-12-30_
