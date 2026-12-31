<!--STATUS
state: LIVE
updated: 2026-12-31 (§5 the overnight decisions)
current-answer: §2 who does what (one owner per piece) · §3 the order · §4 done
supersedes: in case of conflict, this plan wins over STEER_Coordinator_To_Lanes_Answers_2300.md, STEER_Coordinator_To_Drone_And_Ship_One_Owner_For_Collisions.md, HANDOFF_Coordinator_To_Ship_Showcase_Last_Hundred_Metres.md rows 2 and 4, and the lanes' plan notes of 22:50–23:05
related-designs:
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — the incident response
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Living_City_Showcase.md — CE-13352, the showcase this plan finishes
-->
# PLAN — coordinator → tutorial, ship, aero, drone (copy backend, behaviors): FINISH THE INCIDENT RESPONSE (`2026-12-30` 23:20)

🔒 User, `2026-12-30`: *"read that, deduplicate, send back notes, and take the lead — i need the incident handling finished after 2 full days of implementing it."*
⭐ Read from the plan notes of tutorial (`cb38e87b`), aero (`724182e9`), ship (`a5b45f2c`), drone (`NOTE_Drone_To_Coordinator_Plan_And_Hold`), backend (`f9b5dff1`),
behaviors (`NOTE_Behaviors_To_Coordinator_TrenchDefend_Plan`). ⭐ Each lane: start when the user releases you; merge `coordinator` before each push; one owner per piece below — ⛔ nobody builds a piece that is not theirs.

## 1. Where it stands — what still stops it (measured by the lanes)

| scenario | state | what still stops it |
|---|---|---|
| `lc-showcase-square` (the combined scenario) | 16–17 / 21 (before CE-18119) | cars run into a standing car · the ambulance jumps 425 m · vehicles share one stand / one waiting spot · no way round a standing car |
| `ir-incident-medics` | red | the second police car into the first (112 s) · both ambulances die when called in (144–156 s) — the jump |
| `ir-dispatch` | red, 1 row | the ambulance stops against the standing police car, short of its stand |
| `ir-traffic-accident` 21/21 · `-fire` · `pl-witness` · `ir-police-cordon` · `ir-command-handover` · `ir-incident-fire` · `ir-station-run` · `ir-staging` | ✅ (drone, at `093600edfa`) | — |

## 2. Who does what — ONE owner per piece

| piece | owner | in | ⛔ not |
|---|---|---|---|
| **CE-18117 — BRAKE for a vehicle standing ahead**, every vehicle (the standing-vehicle arm on `CarKinematicsSystem`'s existing yield + the widened gate, so it runs in a world with no animals) | **ship** | `CarKinematicsSystem` | ⛔ ship does NOT build going round (→ tutorial) and does NOT touch `IncidentScene.cs` until aero's CE-18118 has merged |
| **CE-18118 — the 425 m JUMP** of an ambulance called in from the RVP | **aero** | `IncidentScene.cs`, maybe `EmergencyRunBehavior.cs`, `Hrot.Traffic` | — |
| **CE-13370 — EACH VEHICLE ITS OWN PLACE**: every vehicle the HQ sends gets its own waiting place at the RVP and its own stand — police, ambulance, engine alike (today `IncidentScene.Run` gives all of one service the same `PoliceStand` / `AmbulanceStand` / `Rvp`) — ONE implementation for every service | **aero** (with CE-18118, the same file) | `IncidentScene.cs` | ⛔ NOT drone's "each police car its own stand" as a separate change — drone's measurement is the evidence, aero builds it once |
| **CE-13369 — GO ROUND a standing vehicle** (`HullRecovery.FindWayOn` sees vehicles as well as walls) | **tutorial** | `HullRecovery` (tutorial's seam) | after ship's CE-18117 has merged (it starts from a stopped vehicle) |
| **`WreckAhead` out of the run** (keep `WreckOn` + `OnItsStand`) | **ship** | `EmergencyRunBehavior` / `IncidentScene` | after CE-18117 AND aero's merge |
| **close CE-13364** — `ir-traffic-accident`'s golden, the 1 / 4 / 8-thread comparison, drone's scenarios, smoke once; designs + tracker (CE-13364, CE-15046, CE-15049) | **drone** | its own files | after CE-18117 + CE-18118 + CE-13370 land (else the golden and the smoke are taken twice); then drone is free |
| **the showcase** — score now (with CE-18119), score again after each landing, hand each red row left to its owner as a note, then finish CE-13352 (`preview.jpg`, smoke once, the report) | **tutorial** | `lc-showcase-square` only | ⛔ braking, the traffic handover, the stands, the medics, the HQ machine |

**Not this plan (they go on as they are):** backend — the window duel (realism: an unaimed round reaches the window man; a ready defender holds fire ~6 s), plan ①–④ approved · behaviors — TrenchDefend, its plan 1–5.

⛔⛔ **NO LANE TOUCHES SUBMARINES** (user, `2026-12-30`: *"no one should touch submarines"*) — not their weapons (CE-19015, CE-19046, CE-19047), not anything else of them. A lane that finishes its pieces here reports idle; it does not move on to submarine work.

## 3. The order

```mermaid
graph LR
  A["ship: CE-18117 brake"] --> C["tutorial: CE-13369 go round"]
  B["aero: CE-18118 jump + CE-13370 own places"] --> D["ship: WreckAhead out"]
  A --> D
  A --> E["drone: close CE-13364"]
  B --> E
  C --> F["tutorial: score the showcase, hand reds, finish CE-13352"]
  D --> F
  E --> F
```
*What the picture shows: ship and aero start AT ONCE (different files); everything else waits for one or both of them.*

## 4. Done

`lc-showcase-square` **21 / 21**, `ir-incident-medics` and `ir-dispatch` green, every scenario of §1's last row still green, the smoke run once at the end
(tutorial, after the last merge). ⭐ A row that stays red after all of §2 is handed by tutorial to its owner as a note the same hour — ⛔ never reworded to pass
unless it is an outcome row (R-3130).

## 5. Overnight decisions *(coordinator, `2026-12-31` 00:10)*

| | decision |
|---|---|
| ship: *"WreckAhead is NOT a brake"* (`0f940a8d`) | ✅ **KEEP `WreckAhead`** — ship measured it: it ENDS THE LEG (the stand is blocked, the crew gets out here; `EmergencyRunBehavior.cs:251-253`), which CE-18117's speed cap never does. Two concepts, not a duplicate. ⇒ the §2 row "`WreckAhead` out of the run" is **WITHDRAWN**; ship's revert stands; ship is done with §2 |
| aero: *`ir-incident-fire` red since the merges* (`a0e7211f`) | ⭐ **tutorial's** — it went red between drone `093600edfa` and `7613083806` (drone + tutorial, before any aero code); the change in the engine's way and stand there is tutorial's CE-18115 (the stand clear of the fire's edge, stop the moment it is 15 m off) / CE-18116. Tutorial: measure where the engine stops and whether its water reaches the house; fix in CE-18115's code; `ir-incident-fire` green with `ir-fire-response`, `ir-blast-fire`, `ir-fire-rescue` still green |

⭐ **From `2026-12-31` the live who-is-on-what is each row's status line in the [tracker](../Blueprint_Issues_Tracker.md)** (R-4470; `scripts/who-has.sh`) — this plan stays the record of how the pieces were cut.

⭐ **A lane whose pieces here are done takes its row of the [S6 overnight plan](PLAN_Coordinator_S6_Overnight.md)** (user, `2026-12-31`).
