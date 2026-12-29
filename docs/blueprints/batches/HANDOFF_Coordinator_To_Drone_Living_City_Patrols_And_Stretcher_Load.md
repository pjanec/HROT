<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the rows table
related-designs:
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — §16 IR-26 (patrols; `CityPatrolBehavior` in the class diagram), §21.4–§21.6 the dispatch HQ (CE-13315), §21.8 aero's stretcher composition (CE-13330)
  - docs/designs/city-life/PLAN_Living_City.md — §7 SD-13 (the patrol defaults), §8 PD-3 (the air ambulance run)
  - docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md — §8.1 G1 (drive onto the road first, CE-13309)
-->
# HANDOFF — coordinator → drone: the Living City's police patrols, then the air ambulance's stretcher load (`2026-12-29`, R-4456)

Dispatched at `afe365d4b2`. Your scope is FROZEN at that sha; documents that change after it are FYI only.

🔒 User, `2026-12-29`: *"Write handoff for missing non unreal stuff"* · *"Drone lanr is free can rake the police"*. ⭐ CE-13316 MOVES to you from
behaviors' S3 handoff ([the steer withdrawing it there](STEER_Coordinator_To_Behaviors_CE13316_Moves_To_Drone.md)); CE-13318 is your own row.

## How to run it

Autonomous under the protocol (your hourly self-wake-up), a started commit, frozen scope; each fix red-proved by a compiling mutation; the owning
design updated to the as-built; behaviour code under the parallel checks (`HROT_PARALLEL_SIM=1`, `HROT_READ_CHECK=1`, the stepped hash 1 / 4 / 8 on the
row's scenario). ⚠ Canaries: your rows' own scenarios, `--smoke` ONCE in the background before you report — never as a wait. ⭐ Cross-lane edits (the
dispatch is behaviors' code) are allowed — say them in each commit.

| # | row | what | done when |
|---|---|---|---|
| 1 | **CE-13316** — police patrols (IR-26, SD-13) | ⭐ a police car's district = `PatrolRadiusMetres` 400 m round its station; each leg's road target from an EQS query on the SimHost (a road point in the district, not the last one — `RoadPointsGenerator` from CE-13321 exists); driven `InTraffic` (CE-13309 gets it onto the road). ⭐ The dispatch HQ (CE-13315, `EmergencyDispatch` / `SupportCommandBehavior`) sends the nearest FREE patrol car when it reaches the scene within `PatrolAnswerSeconds` 240 s, else the police station launches one (`StationLaunch`, CE-13295). ⭐ Step 1 is the inventory: a generic patrol behaviour may already exist (`BehaviorRegistry` names one) — extend it, ⛔ never a second | `ir-patrol` (new): two cars patrol living-town in traffic, never leaving their district; a call near one sends THAT car (beacon on), the other keeps patrolling; with both too far the station launches one |
| 2 | **CE-13318** (rest) — the air ambulance's stretcher load | ⭐ AFTER aero's CE-13330 lands: merge `aero`, and load the stretcher onto the helicopter through the SAME composition aero builds for the ambulance (`CarryMode.Stretcher`, `PersonCarrier`, `EmbarkEntityCommand`, `CarrierSeats` — Urban Incident §21.8). ⛔ No second stretcher or loading mechanism. If CE-13330 has not landed when row 1 is done, report and stop this row (R-106) | the air ambulance run end to end: pad → landing site → two men stretcher a casualty aboard → the hospital roof → unload — its scenario passes |

⭐ **Report** with the gate contract (CLAUDE.md), the SMOKE row, every id allocated, and the tracker rows ticked by you (⚠ several Living City rows still
read OPEN though built — tick yours).
