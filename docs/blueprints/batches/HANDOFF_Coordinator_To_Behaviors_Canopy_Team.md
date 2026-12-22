<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: the queue below, in order
stale-below: nothing
known-conflict: CE-13158 WITHDRAWN 2026-12-22 → CE-13163 (STEER_Coordinator_To_Aero_Behaviors_CE13158_Absorbed.md)
related-designs:
  - docs/designs/airborne/DESIGN_Airborne_Insertion.md — ⭐ §10 OWNS this work: the decisions AB-1…AB-9, the diagrams, §10.7 the scenarios and their success conditions, §10.8 the tasks
  - docs/designs/air-attack/DESIGN_Air_Operations.md — §5 the route a canopy now flies; §6a the fixed-wing model the Drop hold extends
-->
# HANDOFF coordinator → behaviors — the canopy team flight and the stick over the C-130 ramp

**Dispatched at `ee4f4e4a73` + the commit that adds this file** (coordinator). A NEW batch, separate from any running one. Your scope is FROZEN at that sha; later
documents are FYI. A later document that invalidates an item ⇒ stop that item and report it; never the batch (R-106). **Merge first:** `coordinator`.

🔒 User, `2026-12-22`: *"input could be a route, trajectory with waypoints, including the landing one as we have for aircraft"* · *"Approved. Send."* (R-4432).

⭐ Scenarios FIRST (R-4277); DONE = `scripts/scenario-regression.sh <name>` passes; realism rows strict, outcome rows bands (R-3130). **Report**: the gate
contract (CLAUDE.md rule 8), the scenarios' results, the ids you allocated; fold the as-built into Airborne §10.

| # | item |
|---|---|
| 1 | **CE-13157** — `CanopyTeamFlight` (AB-5): the stack offsets, the landing spots, then `AssembleAfterDrop` |
| ~~2~~ | ⛔ **WITHDRAWN AND REPLACED `2026-12-22` → CE-13163** ([STEER](STEER_Coordinator_To_Aero_Behaviors_CE13158_Absorbed.md)) — was: **CE-13158 (the brain half)** — `SquadAirborneExit` sends the stick over the C-130's rear ramp, one man per second (AB-7) |
⭐ **Depends on aero** ([its handoff](HANDOFF_Coordinator_To_Aero_Canopy_Routes.md)): the canopy flies a route (CE-13154) and the plane's `Drop` hold (CE-13158's plane half). Aero writes the scenarios (CE-13153) — S4 (`ab-haho-team`) and S6 (`ab-c130-static-line`) are your acceptance. Queue it after your running airfield and raid work.
