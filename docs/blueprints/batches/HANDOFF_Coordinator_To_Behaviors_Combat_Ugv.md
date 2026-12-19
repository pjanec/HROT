<!--STATUS
state: LIVE
updated: 2026-12-19
current-answer: the queue below
related-designs:
  - ../../designs/modern-front/DESIGN_Combat_Ugv.md — OWNS this (UG-1…UG-12, R-4419): §3 module, §4 classes, §5 state machines, §6 the cell, §7 the hunt, §9 scenarios, §10 tasks
-->
# HANDOFF coordinator → behaviors — combat ground robots (CE-13069, CE-13070, CE-13071)

**Dispatched at** `5ba2d79cb8` (+ this commit). ⭐ Scope FROZEN at that sha; later documents are FYI — a premise that fails ⇒ stop THAT item and report.
🔒 User, `2026-12-19`: *"I assume there will be multiple of them used at once for effectivity, because they are cheap, lightweight"* · *"Yes to both.
Also the game ai for drones looking for those ugv and attacking them (reckon tells hq to send attack drone at last known location or something like that)"*

**Order:** after your modern-front queue's group C (the drone rules these reuse: AirThreat CE-13028, ShelterFromAir CE-13029) and backend's CE-13067 / CE-13068.

| item | build (design §10) | scenarios |
|---|---|---|
| **CE-13069** | `UgvPost` (§5.1: fires only at a CONFIRMED enemy — UG-3; the soldier's concealment rule — UG-7), `UgvSupportFire` (§5.2, the existing hull cover-to-cover move), `UgvKamikaze` (= `RamTarget` + `DetonateCharge`, UG-12); link loss in `RemotePilotBehavior` (§5.3) | `front-ugv-post`, `front-ugv-confirm`, `front-ugv-link` |
| **CE-13070** | the `RobotCell` play (§6: LINE and ASSAULT; night / fog, staggered routes — UG-8; the cell IS the drone team post — UG-9, CE-13027) | `front-ugv-assault`, `front-ugv-cell-fixed` |
| **CE-13071** | UG-10: the robot in `DroneTargets` (with the vehicles; a moving one above a still one) and in DroneRecon's Follow / Linger; the strike on its last known location by the existing kill chain (§7) | `front-ugv-hunted` |

**Gates (rule 8 contract):** each item's rails, red-proved; the scenarios of design §9 that the item makes pass, with their expect-row counts; for
behaviour code `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1` on the rails; the design updated to the as-built (any deviation argued there and in the report).
