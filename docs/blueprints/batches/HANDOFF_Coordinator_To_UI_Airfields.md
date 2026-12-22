<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: the queue below, in order
stale-below: nothing
related-designs:
  - docs/designs/air-attack/DESIGN_Airfields_And_Runways.md — §13 the runway a terrain feature + EQS, §14 the tasks with their done-when conditions, §15 the scenarios (regression set), §12 the review's corrections
  - docs/designs/air-attack/DESIGN_Air_Operations.md — §5b the helicopter's take-off / landing pattern to copy, §6a FixedWingModel
-->
# HANDOFF coordinator → ui — airfields: the runway in the editor

**Dispatched at `d1ac6323b0` + the commit that adds this file** (coordinator). Your scope is FROZEN at that sha; later documents are FYI. A later document
that invalidates an item ⇒ stop that item and report it; never the batch (R-106). **Merge first:** `coordinator`.

🔒 User, `2026-12-22`: *"aircraft taking off and landing on a runway … a runway scenario where these maneuvers will be possible to demonstrate"* ·
*"allow also for simplified single-runway field … without the need for a tower"* · *"Keep the runway a terrain feature and have the brain find runways and
spots via EQS"* · *"break it into tasks with clear success conditions, include feature test scenarios with pass conditions for regression checking"*
(R-4430, R-4431).

⭐ **Depends on terrain**: the runway feature (CE-13133) and the type numbers (CE-13138).

⭐ **Each task's DONE-WHEN is in the design's §14 and its tracker row; the scenarios' pass conditions are §15.** Your scenarios FIRST (red until built);
an item is done when its rows pass (`scripts/scenario-regression.sh <name>`), realism rows strict, outcome rows a band (R-3130).

| # | item |
|---|---|
| 1 | **CE-13144** — *Runway* in the terrain-feature palette (line + width), the length / obstacle warnings per placed type, planes placed on a pad, the `HomeRunway` field |

**Report**: the gate contract (CLAUDE.md rule 8), the scenarios' results, the ids you allocated; fold the as-built into the design (§14 rows → as built).
