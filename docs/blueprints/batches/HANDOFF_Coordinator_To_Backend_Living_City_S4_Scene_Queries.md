<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the rows table
related-designs:
  - docs/designs/city-life/PLAN_Living_City.md — §9 the scene-plan query defaults SP-1…SP-6 (R-4456)
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — §9 the scene plan (the queries named), §18.2 IR-17 (the HQ plans), IR-37 (places are markers), §22 aero's cordon (its road-crossings query)
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Behaviors_Living_City_S3.md — the HQ (CE-13315) whose planner will compose these
-->
# HANDOFF — coordinator → backend: S4's scene-plan queries, ahead of the planner (`2026-12-29`, R-4456)

Dispatched at `7efbd178bf`. 🔒 User, `2026-12-29`: *"Backend seems.finished, what next"*. Your S3 rows are all in (CE-13308…CE-13311).

**What it is:** every place an incident scene needs — the rendezvous point, the casualty clearing station, the landing site, the vehicle and engine stands, the
hazard area — found by EQS queries solved on the SimHost (R-3151) from the incident point alone. Behaviors' planner (S4, after its HQ row CE-13315) composes them
and turns the answers into marker entities; this batch builds only the queries. ⭐ Reuse first — aero already built the road-crossings query (SP-1).

## How to run it

Same as your S3 batch ([HANDOFF_Coordinator_To_Backend_Living_City_S3](HANDOFF_Coordinator_To_Backend_Living_City_S3.md) "How to run it"): autonomous under
the protocol, frozen scope, a started commit, design first (Urban Incident §9 gets the as-built with its class diagram), rails red-proved, `living-town`, the
smoke row before you hand back. Defaults: [PLAN_Living_City §9](../../designs/city-life/PLAN_Living_City.md) SP-1…SP-6 — a premise that measures false ⇒
`DECISIONS_Backend.md`, skip that part, never guess.

## The rows — in this order

| # | row | what | done when |
|---|---|---|---|
| 1 | **CE-13321** | the new EQS pieces (SP-2): `RoadPointsGenerator`, `PeopleClearTest` (shared with `SpotClearTest`, not copied), `OffLaneTest`, `HazardTest` with the hazard radius and the secondary standoffs (SP-4) | a rail per piece, each red-proved |
| 2 | **CE-13322** | the templates (SP-3): `FindRendezvous`, `FindCasualtyClearingStation`, `FindVehicleStand(role)`, `FindEngineStand`, `FindLandingZone` + people-clear (closing CE-7016's people check); wind from the weather (SP-5) | a golden EQS scenario per template (SP-6) + `ir-scene-queries` |
| 3 | **CE-13323** | the EQS golden reds you measured pre-existing at `61c6424684`: `FindVehicleHide` / `FindVehicleFiringPoint` return fewer results, and 9 templates have no golden scenario — fix or explain each, and give the 9 their goldens | `EqsFlatTerrainGoldenTests` green, or each remaining red filed with its owner |

## The scenario

| scenario | expect rows (realism first) |
|---|---|
| `ir-scene-queries` | on `living-town`, an incident marker with a burning room and lying casualties: ⭐ the RVP is outside the outer ring on the approach side · the CCS is inside the outer ring, outside the hazard, within 30 m of a road, ⭐ never on a casualty · ⭐ no vehicle stand is over a lying man or on the access → CCS lane · the engine stand's stream reaches the fire · the landing site has no one on it |

## Gate report (rule 8) — rows 1–9 of the contract, plus

the reused pieces named (no second road-crossings, open-ground or spot-clear code) · the golden counts before and after row 3.
