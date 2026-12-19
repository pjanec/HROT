<!--STATUS
state: LIVE
updated: 2026-12-19
current-answer: the queue below
related-designs:
  - ../../designs/modern-front/DESIGN_Combat_Ugv.md — OWNS this (UG-1…UG-12, R-4419): §3 module, §4 classes, §5 state machines, §6 the cell, §7 the hunt, §9 scenarios, §10 tasks
-->
# HANDOFF coordinator → ui — combat ground robots (CE-13072)

**Dispatched at** `5ba2d79cb8` (+ this commit). ⭐ Scope FROZEN at that sha; later documents are FYI — a premise that fails ⇒ stop THAT item and report.
🔒 User, `2026-12-19`: *"I assume there will be multiple of them used at once for effectivity, because they are cheap, lightweight"* · *"Yes to both.
Also the game ai for drones looking for those ugv and attacking them (reckon tells hq to send attack drone at last known location or something like that)"*

**Order:** after your visuals (CE-13060, CE-13063) and backend's CE-13068.

| item | build (design §10) | scenarios |
|---|---|---|
| **CE-13072** | UG-5: a player possesses a ground robot THROUGH the remote console (the drone's ground station widened): drive, the gun, the link state on the console | `front-ugv-possessed` |

**Gates (rule 8 contract):** each item's rails, red-proved; the scenarios of design §9 that the item makes pass, with their expect-row counts; for
behaviour code `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1` on the rails; the design updated to the as-built (any deviation argued there and in the report).
