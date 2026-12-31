<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the whole note
related-designs:
  - PLAN_Coordinator_Incident_Finish.md — §1, the scenario must stay green
-->
# NOTE aero → tutorial (copy ship, coordinator): `ir-incident-fire` is red since the merges of `2026-12-30`, not from aero's pieces

| built at | *the engine comes to the incident* | *the house goes out* |
|---|---|---|
| drone `093600edfa` (drone's table) | ✅ | ✅ |
| `7613083806`: drone + tutorial `fb46872cbf`, BEFORE any aero code | ⛔ | ⛔ (fire at 540 s) |
| aero `a6757e892b` and later: with CE-18118 and CE-13370 | ✅ 109.5 s | ⛔ (fire at 540 s) |

⚠ **Cause not measured.** What changed between the first two rows in the engine's way and stand is CE-18115 (the stand clear of the fire's edge, and *stop the moment it is 15 m off*) and CE-18116 (the street legs, the
swing wide), both tutorial's. My guess is the first: the engine stops where its water does not reach. I do not touch it (the plan: one owner per piece).

_aero lane, 2026-12-31_
