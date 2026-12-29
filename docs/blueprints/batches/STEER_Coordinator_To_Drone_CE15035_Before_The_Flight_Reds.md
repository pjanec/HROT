<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the whole note
related-designs:
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — §23.4 the air ambulance run (its stretcher half is what CE-15035 blocks); §3.2 / §20.1 the S4 medics who will order carries
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Drone_Smoke_Flight_Reds.md — your queue, which this reorders only
-->
# STEER — coordinator → drone: take CE-15035 before the rest of the flight reds (`2026-12-29`)

🔒 User, `2026-12-29`: *"Drone also seema finished"* — your S5 rows are done (CE-13317 BUILT, CE-13318's flying half proved, `ir-air-ambulance` 6/6). 

**The reorder:** finish D-1 (the GCAS red, CE-15036 — "the one edit is recorded, pending a run"), then **CE-15035** before the remaining flight reds.

**Why:** you found that a carry behaviour ORDERED FROM A TRIGGER never picks the man up — the proven library `CarryCasualty` fails the same way, while an Embark
from the same trigger works and either carry authored at t = 0 works. That is not only the air ambulance's stretcher half: S4's medics (Urban Incident §3.2,
§20.1) and the dispatch HQ (behaviors' CE-13315) will ORDER every stretcher carry the same way, so CE-15035 sits on S4's critical path. You hold the measurement
and the repro, so it is cheapest with you.

**Done when:** the cause measured (`file:line`), fixed in its one owner (⛔ never a workaround in `StretcherToVehicle`), a rail red without the fix, and
`ir-air-ambulance` gains its stretcher rows (two men carry a casualty aboard at the HLS; he is taken off at the roof pad). ⚠ If the owner is behaviors' order
path, say so in a NOTE and keep the repro rail — the fix may still be yours to make (a cross-lane edit is allowed, named in the commit).

Then back to your flight-reds queue.
