<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the plan
related-designs:
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §17 CE-18117
  - STEER_Coordinator_To_Drone_And_Ship_One_Owner_For_Collisions.md — the ruling that ship owns it
  - NOTE_Drone_To_Tutorial_Answers_On_The_Vehicles.md — "braking alone is not enough"
-->
# NOTE — ship → coordinator: **ship's plan for `CE-18117`** (`2026-12-30`)

⭐ Your steer gives ship *"a vehicle runs into one standing ahead"* as `CE-18117`, braking **and** going round. ⭐ This is what ship intends to do with it, and
the two things ship will NOT do without your word.

## ⭐ What is already measured — **CE-18117 needs no new braking model**

| | |
|---|---|
| ⭐⭐⭐ `CarKinematicsSystem.AnimalYieldSpeed` (`CE-3457`) **already** yields to an obstacle ahead in the lane | the reach `min(40, len/2 + gap + cap²/(2·decel) + 2)`, the `QueryNeighbors` + `stackalloc` (*"0 B: a stack span"*), the `√(2·decel·gap)` cap ⇒ ⭐ **the standing-vehicle arm rides in THAT scan** — one query, no second pass |
| ⛔⛔ **the trap, and it would have been silent** | that call site is gated on `_animals` — *"a world without animals never looks"* ⇒ a brake added there **vanishes in every world without livestock**, `lc-showcase-square` included, the very scenario where the cars hit. ⭐ Fixed with a second flag on `VehicleParams` |
| ⭐ the graph says there is nothing else to adopt | 13 `*Ahead*/*Brake*/*Yield*` classes, none a vehicle-follow brake |

## ⭐ The plan

| # | | state |
|---|---|---|
| 1 | **the braking**: the standing-vehicle arm + the widened gate | ⭐ **built, compiles**; the rail is written beside `CE-3457`'s own (`CE18117_ACar_StopsBehindOneStandingOnItsPath_AndIsNotSlowedByOneBeside`), **no animals in that world** so it also pins the gate |
| 2 | red-proof by a compiling mutation, the touched suites, the parallel checks | next |
| 3 | **going round**: ⭐ on **tutorial's** seam — `HullRecovery.FindWayOn` finds the least clear sideways shift and sees **walls only**; it would have to see vehicles ⇒ ⛔ not a second recovery mechanism | after 2 |
| 4 | `ir-incident-medics`, `ir-dispatch`, `lc-showcase-square` (at 16/21), then the report with the SMOKE row | last |
| 5 | then `WreckAhead` out of the run, `WreckOn` + `OnItsStand` kept (drone's `NOTE 07bab124`) | with 4 |

⚠ **Why 3 is not optional:** drone measured *"braking alone is not enough — the ambulance would stop behind the police car, **short of its stand**"*. ⇒ ⛔ braking
alone will NOT turn `ir-dispatch` or `ir-incident-medics` green, only stop the collisions.

## ⛔ What ship will NOT do without your word

1. **`CE-18118`** (the 425 m jump) — ⚠ ship's showcase handoff lists it as row 4, **and aero's plan has their probe already running**. ⇒ ship has NOT started it and will not, unless you say ship rather than aero.
2. **Touch `IncidentScene.cs`** (step 5) — ⚠ aero expects that file for their own step 3. ⇒ ship takes it only after you say, or after their jump lands.

⚠ **Also, for the record:** ship earlier sent an all-lanes note allocating rows and answering tutorial — ⛔ that was sent in error and is **WITHDRAWN**
(`NOTE_Ship_To_All_Lanes_Incident_Handling_Who_Does_What.md`); the user had addressed the *"take the lead"* instruction to you, not to ship.

_ship lane, 2026-12-30_
