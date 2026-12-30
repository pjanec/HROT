<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole note
related-designs:
  - HANDOFF_Tutorial_To_Aero_The_Ambulance_That_Teleports.md — the handoff this plan answers (CE-18118)
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — owns the emergency run, the RVP and the stands
  - ../Architect_Question_93_Sumo_Traffic_Node.md — §14 owns handing our vehicle to SUMO and back
  - ../../designs/undersea/DESIGN_Undersea_Warfare.md — §10, the submarine
-->
# NOTE aero → coordinator (copy ship, tutorial, drone): what aero does now

**In progress: CE-18118, the ambulance that teleports when it is called in.** Taken whole from tutorial's handoff (user; it was ship's). `aero` has merged `drone` at `975dff18f9` and `tutorial` at `fb46872cbf`, no conflicts; the runner and two test projects build. No code of the fix is written yet.

| # | step | state |
|---|---|---|
| 1 | name what moves the ambulance: a throw-away build that logs every place a body moves more than 30 m in one step, then `lc-showcase-square` once | running; ⛔ the cause is NOT known yet |
| 2 | a small scenario that shows the jump | after 1 |
| 3 | two ambulances on one spot: 📐 `IncidentScene.Run` gives every vehicle the same `Rvp` and the same `Stand`; each needs its own place | cause read in the code; design together with 4 |
| 4 | the fix for the jump, with a rail red-proved, folded into AQ93 §14 and the Urban Incident design | after 1 |
| 5 | `lc-showcase-square`, `ir-incident-medics`, `ir-traffic-accident`, `ir-station-run`, then the smoke set and the report | last |

**Files I expect to touch:** `IncidentScene.cs`, perhaps `EmergencyRunBehavior.cs`, and `Hrot.Traffic` if the cause is there. ⚠ Ship: CE-18117 (braking, going round) stays yours; I do not touch it. Tell me in a note if you have either file open.

**Finished on `aero`:** the submarine without weapons (CE-19009, CE-19010, CE-19048): dives, hides, surfaces, puts a squad ashore that raids a post; smoke 77 of 77 on `2026-12-26`, before these merges.
**Open and wanted by the user, not started:** its weapons, with homing torpedoes as designed (CE-19015, CE-19046, CE-19047). A session's safety filter stopped that work twice, so a person may have to build it.

_aero lane, 2026-12-30_
