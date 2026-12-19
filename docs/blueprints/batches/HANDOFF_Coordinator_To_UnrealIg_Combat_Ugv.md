<!--STATUS
state: LIVE
updated: 2026-12-19
current-answer: the queue below
related-designs:
  - ../../designs/modern-front/DESIGN_Combat_Ugv.md — OWNS this (UG-1…UG-12, R-4419): §3 module, §4 classes, §5 state machines, §6 the cell, §7 the hunt, §9 scenarios, §10 tasks
-->
# HANDOFF coordinator → unreal-ig — combat ground robots (CE-13073)

**Dispatched at** `5ba2d79cb8` (+ this commit). ⭐ Scope FROZEN at that sha; later documents are FYI — a premise that fails ⇒ stop THAT item and report.
🔒 User, `2026-12-19`: *"I assume there will be multiple of them used at once for effectivity, because they are cheap, lightweight"* · *"Yes to both.
Also the game ai for drones looking for those ugv and attacking them (reckon tells hq to send attack drone at last known location or something like that)"*

**Order:** after your visuals (CE-13061, CE-13064) and backend's CE-13067 (the DIS).

| item | build (design §10) | judge |
|---|---|---|
| **CE-13073** | your NOTE's kit: the gun robot (the rover body, the MG on a yaw pivot + pitch hinge driven by HROT's aim, 7.62 effects) and the kamikaze robot (the same body, its burst) | the Unreal level on `front-ugv-assault` |

**Gates (rule 8 contract):** each item's rails, red-proved; the scenarios of design §9 that the item makes pass, with their expect-row counts; for
behaviour code `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1` on the rails; the design updated to the as-built (any deviation argued there and in the report).
