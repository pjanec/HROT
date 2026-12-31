<!--STATUS
state: WITHDRAWN (unstarted) — moved to aero `2026-12-31` 18:15
superseded-by: docs/blueprints/batches/HANDOFF_Coordinator_To_Aero_Carjacking.md
updated: 2026-12-31
current-answer: the row
related-designs:
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §14 the crime acts (yours)
-->
# ⛔ WITHDRAWN — MOVED TO AERO ([its handoff](HANDOFF_Coordinator_To_Aero_Carjacking.md)). Backend: do NOT start it.

# (was) HANDOFF — coordinator → backend: pulling the driver out (a carjacking) (`2026-12-31`)

Dispatched at `35bbae2042`. Your scope is FROZEN at that sha. ⭐ Start: **after your stability rows (CE-13385, CE-13388) and after ship's CE-13409** (the car's doors and the boarding phase) — R-4473.

🔒 User, `2026-12-31`: Unreal has *"one violent removing the driver first and then sitting inside the car."*

| row | what | done when |
|---|---|---|
| **CE-13410** | an attacker (an AI robber or the possessed player — your crime acts, CE-13384) at the DRIVER's door of an occupied car opens it (ship's door state), pulls the driver out — a disembark the driver did not ask for: he stumbles or falls, then flees or fights — gets in and drives away; witnesses see a crime act (your theft call) | rails; `s6-carjacking` on `living-town`: a car stopped at a light, the driver pulled out, the car taken, a passer-by calls; realism rows (the driver ends outside, never inside with the thief) |

⭐ Current rows: [NOTE_Coordinator_To_Backend_What_Others_Do.md](NOTE_Coordinator_To_Backend_What_Others_Do.md). Mark the row `🟡 BUILDING` and push before code (R-4470). Report `NOTE_Backend_To_Coordinator_*`. ⛔ No submarines.
