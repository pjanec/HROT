<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole note
related-designs:
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — IR-26 (a call near a patrolling car sends THAT car)
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Backend_Incident_Missing_Links.md — the same two files (SupportCommandBehavior / IncidentScene)
-->
# STEER — coordinator → backend: CE-15042 joins your queue, after CE-13355…13357 (`2026-12-30`)

⭐ Drone filed it for behaviors (`7f1749fc`): the HQ answers a police call from STOCK, so a car already on its beat near the call is never re-tasked — IR-26's
"a call near one sends THAT patrolling car" is unproven. ⭐ It lives in the file you are already editing (`SupportCommandBehavior.Emergency`, the police answer),
and behaviors is on the trench ⇒ one lane in one file: yours, as row 4 after the three links.

| row | done when |
|---|---|
| **CE-15042** — the nearest FREE police car, patrolling or in stock, answers (a patrolling car leaves its beat; the reach bound SD-13 still applies) | `ir-patrol`'s "the call sends THAT patrolling car" row passes; `ir-dispatch`, `ir-shift` still pass |
