<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the row
related-designs:
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — E18 (§3), the suspect description + search (§4), §12 the street robbery, §14 the crime acts
-->
# HANDOFF — coordinator → aero: Living City S6 — E18 background crimes (`2026-12-31`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha. ⭐ Start: **now** — CE-13391's gang half waits for the user's decision 3 (your DECISIONS §3, already listed for the user); do this meanwhile and go back to the gangs when the answer comes.

| row | what | done when |
|---|---|---|
| **CE-13396** | E18 BACKGROUND CRIMES: the pattern of life commits small crimes at a LOW RATE by place and hour — a street / ATM mugging (your `StreetRobbery`, started by the pattern of life instead of authored), a parked car or bike stolen (backend's CE-13384 crime acts, done by an AI man) — the police respond ONLY if a witness reports it (a quiet street ⇒ late or none), and the witness gives a DESCRIPTION the officer searches by (S6 §4: the suspect description + search at the last known position — your `Arrest` with `hunt` is its seed; extend it, ⛔ no second search). ⛔ Not the drunk driver: it waits for backend's traffic stop (CE-13385) | `s6-background-crime` on `living-town` with a fixed seed: a crime happens, a witness calls, the police search by the description; the same with no witness has no response; realism rows; 1 / 4 / 8 threads equal |

⭐ **Neighbours**: backend CE-13385 (the traffic stop, building) · drone CE-13393 (built: a drawn weapon is in his hand — use it) and CE-13395 (bags and pistols droppable, next). ⭐ Current rows: [NOTE_Coordinator_To_Aero_What_Others_Do.md](NOTE_Coordinator_To_Aero_What_Others_Do.md).

⭐ **How**: design in S6 (an `INVENTORY`, the UML) · mark the row `🟡 BUILDING` and push before code (R-4470) · realism rows · the parallel checks · report `NOTE_Aero_To_Coordinator_*`. ⛔ No submarines.
