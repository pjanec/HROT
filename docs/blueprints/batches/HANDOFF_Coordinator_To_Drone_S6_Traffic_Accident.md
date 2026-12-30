<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the rows table
related-designs:
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — S6, E1 the traffic accident, §5 risk 3, §4 the small incident
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — the incident machine, HQ, cordon, medics, fire service reused at a small scale
  - docs/designs/vehicle-tactics/DESIGN_Vehicle_Collisions.md — a vehicle against a vehicle
  - docs/designs/vehicle-tactics/DESIGN_Road_Convoy.md — SUMO priority driving, cars pulling over
-->
# HANDOFF — coordinator → drone: Living City S6 E1 — the traffic accident (`2026-12-30`, R-4467)

Dispatched at `9b5a3aa725`. Your scope is FROZEN at that sha; documents that change after it are FYI only.

🔒 User, `2026-12-30`: *"I think the traffic accident with the ambulance coming or maybe even the firefighters coming is pretty realistic situation. Together with the
police, it's another kind of incident which is very similar to the bomb and can be reused almost as is, just in a smaller scale and probably without helicopters."*
→ *"Order is fine"* (E1 first).

| # | row | what | done when |
|---|---|---|---|
| 1 | **CE-13363** — measure risk 3 FIRST | can a scenario inject make two cars in SUMO traffic collide at a junction and leave the traffic as WRECKS (stopped, damaged, the occupants hurt by the existing collision rules), with the traffic flowing around or queuing behind? ⛔ no build before this is answered | the answer with the measurement (journal / debug API lines); if it cannot, STOP and report with a lean — ⛔ no stand-in |
| 2 | **CE-13364** — E1 the traffic accident | ⭐ an inject (a macro beside LC-2's incident injects) stages the crash; the witness calls (PL-8); the HQ answers with a SMALL incident — the same machine, ⛔ no helicopters: one police car closes the lane and waves traffic past, an ambulance (the medics / CCS chain), and the fire engine only when a car burns or a driver is trapped. ⭐ the HQ sizes the response from the call (a kind / size on it — Everyday Calls §4 "the small incident") | `ir-traffic-accident` on `living-town` (or a small road terrain): REALISM rows — the police car stops before the wrecks and traffic passes on the other side; the hurt driver is treated and taken; no helicopter launches; with a burning car, the engine comes and stands off; the scene clears (an outcome row); red-proved; the design E1 to the as-built |

⭐ Not in this handoff: the tow truck (its own row later) and "trapped in the car" beyond what the collision rules give — name what you find. Cross-lane edits into
backend's / behaviors' incident files are allowed — say them (backend is on the police first aid in the same HQ files: merge often). Report with the gate contract
(CLAUDE.md) and the SMOKE row.
