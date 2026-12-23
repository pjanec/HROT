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
# HANDOFF coordinator → aero — parachute canopies fly routes, the landing pattern, HALO and the C-130 drop

**Dispatched at `ee4f4e4a73` + the commit that adds this file** (coordinator). A NEW batch, separate from any running one. Your scope is FROZEN at that sha; later
documents are FYI. A later document that invalidates an item ⇒ stop that item and report it; never the batch (R-106). **Merge first:** `coordinator`.

🔒 User, `2026-12-22`: *"input could be a route, trajectory with waypoints, including the landing one as we have for aircraft"* · *"Approved. Send."* (R-4432).

⭐ Scenarios FIRST (R-4277); DONE = `scripts/scenario-regression.sh <name>` passes; realism rows strict, outcome rows bands (R-3130). **Report**: the gate
contract (CLAUDE.md rule 8), the scenarios' results, the ids you allocated; fold the as-built into Airborne §10.

| # | item |
|---|---|
| 1 | **CE-13153** — FIRST: the scenarios S1–S7 and their cues |
| 2 | **CE-13154** — the canopy flies a route (AB-1, AB-2) |
| 3 | **CE-13155** — the ram-air landing pattern (AB-3) |
| 4 | **CE-13156** — HALO to the first waypoint (AB-6, AB-8) |
| ~~5~~ | ⛔ **WITHDRAWN AND REPLACED `2026-12-22` → CE-13163** ([STEER](STEER_Coordinator_To_Aero_Behaviors_CE13158_Absorbed.md)) — was: **CE-13158 (the plane half)** — the `Drop` hold for planes in `FixedWingModel` (AB-7) |
⭐ The motion code (`ParachuteModel`, `DescentModels.cs`; `FixedWingModel`) is backend's; you own it for this work as for the runways — say the cross-lane edits in the commits. Behaviors builds the team flight (CE-13157) and the stick over the C-130's ramp (CE-13158's other half) — [their handoff](HANDOFF_Coordinator_To_Behaviors_Canopy_Team.md); S4 and S6 need both halves.
