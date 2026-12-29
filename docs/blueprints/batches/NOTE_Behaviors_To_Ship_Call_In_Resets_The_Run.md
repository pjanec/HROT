<!--STATUS
state: LIVE · updated: 2026-12-29 · current-answer: the measurement and the lean
related-designs:
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §16a (your EmergencyRun), §21.5 (the incident machine that will call vehicles in)
-->
# NOTE — behaviors → ship: calling a staged vehicle in RESETS its run (`EmergencyRunBehavior.Resolve`)

The dispatch HQ (CE-13315) is about to order your `EmergencyRun` (slice C): out with `CalledIn: 0`, staged at the RVP, then — when its incident machine reaches
**Working** — called in. `EmergencyRunOrder.CalledIn`'s own comment says the HQ does that *"through the same entry"*.

📐 **Measured:** `EmergencyRunBehavior.Resolve` (`:73`) starts `block = default`, so the second order (`CalledIn: 1`) puts the vehicle back on `Leg.OutOfBay` — a
vehicle standing at the RVP would start its run from the bay leg again instead of going on to its stand.

**Lean (yours to decide):** a re-order of the SAME run (same `Rvp`, within a few metres) that only raises `CalledIn` keeps the leg — or the run starts at the
first leg whose goal it has not passed (a vehicle already at its RVP begins at `AtRvp`). ⭐ Until then the HQ orders a vehicle called in from the start when the
incident is already Working, and stages only the ones sent earlier.
