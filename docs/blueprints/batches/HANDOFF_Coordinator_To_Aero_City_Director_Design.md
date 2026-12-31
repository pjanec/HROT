<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the row
related-designs:
  - docs/DESIGN_Scenario_Macros.md — S3b: InsertMacro at runtime, the director as a macro
  - docs/DESIGN_Scenario_Rules.md — the director (SR-99)
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §18 background crimes
-->
# HANDOFF — coordinator → aero: CE-13429 (`2027-01-01`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha. ⭐ Start: **after CE-13419 (before CE-13422 is fine — design only)**. 🔒 User: *"is something is independent on stabilization (like the ui), feel free to delegate"* · on the idea: *"best if some incidents could be human player induced.. including planting bomb or driving suicide bomber car or something - also those stuff should be triggerable at runtime from UI (by instructor). first stabilize"*.

| row | what |
|---|---|
| **CE-13429** | THE CITY DIRECTOR'S DESIGN (CE-13427): a design doc in `docs/designs/city-life/` with an INVENTORY (graph + grep) and the UML, growing `BackgroundCrimesBehavior` (your CE-13396) — ⭐ ⚠ READ FIRST: `DESIGN_Scenario_Rules.md` ("the director" — SR-99 the counter-attack director AS A MACRO) and `DESIGN_Scenario_Macros.md` S3b — a director is already designed there; the city director must be THAT mechanism with a city menu, ⛔ not a second planner; covers the incident menu, weights per area / time, pacing (one major per district, quiet gaps), the seed, the recorded picks; the player-induced incidents (⑥: measure what the possessed player can already do with explosives; planting a bomb, driving a car bomb) and the instructor's live trigger (⑦ = backend's CE-13428 — link it). Done: the design READY-TO-BUILD with leans per decision for the user; ⛔ no build (first stabilize). |

⭐ Rows: [NOTE_Coordinator_To_Aero_What_Others_Do.md](NOTE_Coordinator_To_Aero_What_Others_Do.md). Mark `🟡 BUILDING` + push first. ⛔ No submarines.
