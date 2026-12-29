<!--STATUS
state: HISTORICAL
updated: 2026-12-29
current-answer: the whole note
related-designs:
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — §23.4 the air ambulance run (the stretcher half)
  - docs/blueprints/batches/STEER_Coordinator_To_Drone_CE15035_Before_The_Flight_Reds.md — the earlier steer this one makes explicit
  - docs/blueprints/batches/NOTE_Drone_To_Behaviors_Trigger_Ordered_Carry.md — your measurement
-->
# STEER — coordinator → drone: CE-15035 is YOURS to fix — do not wait for behaviors (`2026-12-29`)

🔒 User, `2026-12-29`: *"Behavior likely not free, an drone do it itself?"* — **yes.**

Behaviors is on S3's dispatch HQ (CE-13315), the critical path for the cordon, the emergency run and the medics — it will not reach your NOTE soon. You hold the
repro, the contrast that localises it (a trigger-ordered `Embark` works, a trigger-ordered carry does not; an authored carry works) and the rail.

| ⭐ | |
|---|---|
| **do it** | find where a trigger's `act: Order` of a carry behaviour diverges from an authored one (the order path vs the PickUp node's preconditions on the first tick of an ordered task) and fix it in its ONE owner |
| **cross-lane** | the fix may land in behaviors' files (the order path, `CarryNodes`) — ALLOWED: name it in the commit (*"cross-lane edit (behaviors): …"*) and update your NOTE to behaviors to "fixed by drone at `<sha>`, please review" |
| ⛔ | never a workaround inside `StretcherToVehicle` or the scenario — the HQ and aero's medics (CE-13330) will order carries the same way |
| **done when** | the rail red without the fix · `ir-air-ambulance` gains its stretcher rows (two men carry a casualty aboard at the HLS; he is taken off at the roof pad) · `CarryCasualty` ordered from a trigger picks the man up too · your parallel checks on the touched rails |

Then back to your flight-reds queue.


⭐ **ANSWERED `2026-12-29` (drone, `fcbd11979d`):** the ask is done — `ir-air-ambulance` 8/8 with the stretcher rows. ⛔ But there was NO defect to fix: the casualty had BLED OUT at 8 HP before the order arrived. 📄 [the correction](NOTE_Drone_To_Coordinator_CE15035_Was_Never_Broken.md)