<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the row
related-designs:
  - docs/DESIGN_Scenario_Macros.md — S3b: InsertMacro at runtime, the director as a macro
  - docs/DESIGN_Scenario_Rules.md — the director (SR-99)
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §18 background crimes
-->
# HANDOFF — coordinator → backend: CE-13428 (`2027-01-01`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha. ⭐ Start: **after CE-3943, before CE-13423**. 🔒 User: *"is something is independent on stabilization (like the ui), feel free to delegate"* · on the idea: *"best if some incidents could be human player induced.. including planting bomb or driving suicide bomber car or something - also those stuff should be triggerable at runtime from UI (by instructor). first stabilize"*.

| row | what |
|---|---|
| **CE-13428** | THE INSTRUCTOR STARTS AN INCIDENT FROM THE UI WHILE THE EXERCISE RUNS: pick an inject macro (`macros/inject/`: street-fight, traffic-accident, incident-bomb, incident-car-bomb, incident-ram-then-blast, civilian-car), click where on the map (and a heading), and it is inserted into the RUNNING exercise. ⭐ The path EXISTS: `InsertMacro` (macros S3b B1, `MacroVerbs.cs`; the Expander on the creation path, SR-27 / SR-144, `DESIGN_Scenario_Macros.md` §1 S3b) and the macro picker (`MacroPickerEntries.cs`) — ⛔ no second insertion path; what is missing (grep only, ⚠ graph not run): an instructor action that issues it live from the UI + an HTTP route (so a rail / scenario can do it). Independent of the behaviour stabilization: the incidents it inserts are the existing macros. Done: rails; a scenario row where an operator input inserts `incident-car-bomb` mid-run and the incident machinery answers it (`$doOrdersAreOperatorInputs` — the instructor's input IS the test); the parallel checks; the as-built in `DESIGN_Scenario_Macros.md` S3b. |

⭐ Rows: [NOTE_Coordinator_To_Backend_What_Others_Do.md](NOTE_Coordinator_To_Backend_What_Others_Do.md). Mark `🟡 BUILDING` + push first. ⛔ No submarines.
