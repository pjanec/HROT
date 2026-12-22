<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: the queue below, in order
stale-below: nothing
known-conflict: items 4–5 WITHDRAWN 2026-12-22 → aero (STEER_Coordinator_To_Behaviors_Airfields_Items_Moved.md)
related-designs:
  - docs/designs/air-attack/DESIGN_Airfields_And_Runways.md — §13 the runway a terrain feature + EQS, §14 the tasks with their done-when conditions, §15 the scenarios (regression set), §12 the review's corrections
  - docs/designs/air-attack/DESIGN_Air_Operations.md — §5b the helicopter's take-off / landing pattern to copy, §6a FixedWingModel
-->
# HANDOFF coordinator → behaviors — airfields: the claim, the plane's airfield use, going home and the HQ

**Dispatched at `d1ac6323b0` + the commit that adds this file** (coordinator). Your scope is FROZEN at that sha; later documents are FYI. A later document
that invalidates an item ⇒ stop that item and report it; never the batch (R-106). **Merge first:** `coordinator`.

🔒 User, `2026-12-22`: *"aircraft taking off and landing on a runway … a runway scenario where these maneuvers will be possible to demonstrate"* ·
*"allow also for simplified single-runway field … without the need for a tower"* · *"Keep the runway a terrain feature and have the brain find runways and
spots via EQS"* · *"break it into tasks with clear success conditions, include feature test scenarios with pass conditions for regression checking"*
(R-4430, R-4431).

⭐ **Depends on terrain** ([its handoff](HANDOFF_Coordinator_To_Terrain_Airfields.md)): items 3–5 need the EQS seam (CE-13134) and the procedures (CE-13136, CE-13137). Items 1–2 do not — start there. Run the claim rails with `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1` (the parallel rule).

⭐ **Each task's DONE-WHEN is in the design's §14 and its tracker row; the scenarios' pass conditions are §15.** Your scenarios FIRST (red until built);
an item is done when its rows pass (`scripts/scenario-regression.sh <name>`), realism rows strict, outcome rows a band (R-3130).

| # | item |
|---|---|
| 1 | **CE-13139** — FIRST: the brain scenarios S6–S10 (§15) |
| 2 | **CE-13140** — the claim: `CoverClaim` extended (Use, RunwaySince, the runway key), the rules, 1 / 4 / 8 threads |
| 3 | **CE-13141** — the plane's airfield use: EQS queries, the end, the spot, `HomeRunway`, the hold release |
| ~~4~~ | ⛔ **WITHDRAWN AND REPLACED `2026-12-22` → aero** ([STEER](STEER_Coordinator_To_Behaviors_Airfields_Items_Moved.md)) — was: **CE-13142** — going home: the drones' return home and endurance extended to planes; divert after 5 min |
| ~~5~~ | ⛔ **WITHDRAWN AND REPLACED `2026-12-22` → aero** ([STEER](STEER_Coordinator_To_Behaviors_Airfields_Items_Moved.md)) — was: **CE-13143** — the HQ: field stages busy, no ordnance not free, the turnaround |

**Report**: the gate contract (CLAUDE.md rule 8), the scenarios' results, the ids you allocated; fold the as-built into the design (§14 rows → as built).
