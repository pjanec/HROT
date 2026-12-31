<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the row
related-designs:
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §16 the traffic stop (16.4 as built)
-->
# HANDOFF — coordinator → aero: the traffic-stop officer walks up from AHEAD — CE-13416, moved to you (`2026-12-31`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha. ⭐ Start: **now** (you are idle — thank you for the carjacking). Moved from backend (unstarted; backend is on CE-13415). Stability first (R-4473).

| row | what | done when |
|---|---|---|
| **CE-13416** | `s6-traffic-stop` row *"Officer B comes up from behind"* is RED (with and without the doors) at 46.75 s: the drunk driver is taken out and the officer stands AHEAD of him. Judge by realism (R-3130): an officer walks up to a stopped car from behind, on the driver's side; fix it, or reword the row if it asks for the wrong moment | the row green; the golden renewed with the cause named |

⭐ **Debug from the recording first (R-4475)** — one run with recording kept, then `/replay/search` for officer B's position relative to the car, seek, read his brain and journal ([runbook](../../RUNBOOK_Replay_Analysis_Over_Http.md)). ⚠ Neighbours: CE-3937 (the same officer sends `Arrest` 3× in 3 ticks — recorded for later by the user; note it if your fix touches it, do not chase it) · CE-3936 (the beacon flicker, later). ⭐ Rows now: [NOTE_Coordinator_To_Aero_What_Others_Do.md](NOTE_Coordinator_To_Aero_What_Others_Do.md). Mark `🟡 BUILDING` + push before code. ⛔ No submarines.
