<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: the queue below, in order
stale-below: nothing
related-designs:
  - docs/designs/air-attack/DESIGN_Airfields_And_Runways.md — §13 the runway a terrain feature + EQS, §14 the tasks with their done-when conditions, §15 the scenarios (regression set), §12 the review's corrections
  - docs/designs/air-attack/DESIGN_Air_Operations.md — §5b the helicopter's take-off / landing pattern to copy, §6a FixedWingModel
-->
# HANDOFF coordinator → terrain — airfields: the runway feature, the EQS seam, and planes that taxi, take off and land

**Dispatched at `d1ac6323b0` + the commit that adds this file** (coordinator). Your scope is FROZEN at that sha; later documents are FYI. A later document
that invalidates an item ⇒ stop that item and report it; never the batch (R-106). **Merge first:** `coordinator`.

🔒 User, `2026-12-22`: *"aircraft taking off and landing on a runway … a runway scenario where these maneuvers will be possible to demonstrate"* ·
*"allow also for simplified single-runway field … without the need for a tower"* · *"Keep the runway a terrain feature and have the brain find runways and
spots via EQS"* · *"break it into tasks with clear success conditions, include feature test scenarios with pass conditions for regression checking"*
(R-4430, R-4431).

⭐ **The motion is backend's code (`FixedWingModel`, `DroneImpactSystem`, `AirMotionSystem`); you own it for this work** — the user moved it to you because backend is busy (as for the boats). Say the cross-lane edits in the commits. The review's code findings (§12a A1, A5–A10) are measured — start from them.

⭐ **Each task's DONE-WHEN is in the design's §14 and its tracker row; the scenarios' pass conditions are §15.** Your scenarios FIRST (red until built);
an item is done when its rows pass (`scripts/scenario-regression.sh <name>`), realism rows strict, outcome rows a band (R-3130).

| # | item |
|---|---|
| 1 | **CE-13131** — FIRST: the motion scenarios S1–S5 (§15) and their cues |
| 2 | **CE-13132** — the `airfield` test terrain |
| 3 | **CE-13133** — the runway feature compiled into the overlay (graded strip, pads, the runway table) |
| 4 | **CE-13138** — the type numbers (Vr, approach, glide, runs, braking, taxi, turnaround) |
| 5 | **CE-13134** — the EQS generators (runway ends, parking spots) and the runway-usable test |
| 6 | **CE-13135** — a plane on the ground (Airborne on gear, Taxiing, the collision exemption narrowed) |
| 7 | **CE-13136** — the departure |
| 8 | **CE-13137** — the landing and the go-around |

**Report**: the gate contract (CLAUDE.md rule 8), the scenarios' results, the ids you allocated; fold the as-built into the design (§14 rows → as built).
