<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the rows table
related-designs:
  - docs/designs/city-life/PLAN_Living_City.md — §10 ER-1…ER-4 (R-4456)
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — §16, IR-28 / IR-29 (§18.2), §19 the stations and their recovery
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Aero_Living_City_S4_Cordon.md — the cordon whose closure keeps traffic out of the run's inner leg
-->
# HANDOFF — coordinator → ship: Living City S4's emergency run, in parallel (`2026-12-29`, R-4456)

Dispatched at `cc86b933b8`. 🔒 User, `2026-12-29`: *"Ship lane and terrain lane are gree they could help with something"*.

**What it is:** ONE shared `EmergencyRun` behaviour for the ambulance, the police car and the fire engine — out of its bay onto SUMO with beacon and siren, wait at
the rendezvous point, our own path in to its stand, back out, and home (with priority only when it carries a P1 / P2). Started by a Trigger with marker points
now; behaviors' dispatch HQ (CE-13315) orders it later through the same entry. Everything it stands on is built: the beacon on SUMO (CE-13297, CE-5524), the
drive onto the road (CE-13309), the station launch and recovery (CE-13295). ⚠ Your own rows stay yours — finish or park them first and say which.

## How to run it

As in [HANDOFF_Coordinator_To_Aero_Living_City_S4_Cordon](HANDOFF_Coordinator_To_Aero_Living_City_S4_Cordon.md) "How to run it" — autonomous under the
protocol, frozen scope, a started commit, design first (Urban Incident gets a new section with its class / sequence diagram), the parallel checks, `living-town`,
realism rows first, the smoke row before you hand back. Defaults: [PLAN_Living_City §10](../../designs/city-life/PLAN_Living_City.md) ER-1…ER-4.

## The rows

| # | row | what | done when |
|---|---|---|---|
| 1 | **CE-13324** | `EmergencyRun` (ER-1, ER-4): bay → SUMO priority → RVP wait → called in → own path to the stand → back to the exit road point | `ir-priority-run` · `ir-staging` |
| 2 | **CE-13325** | the way home (ER-2, ER-3): priority only with a P1 / P2 aboard, to its hospital; else in traffic, beacon off; into its own bay (the station recovery) | `ir-priority-run` (the home half) |

## The scenarios — on `living-town`

| scenario | expect rows (realism first) |
|---|---|
| `ir-priority-run` | the ambulance leaves its bay, SUMO takes it with beacon and siren · ⭐ it waits at `@RVP` until called in · it drives its own path to `@Stand` · ⭐ with a P1 aboard it runs to the hospital with priority; empty, it drives home in traffic, beacon off · it ends behind its own bay door |
| `ir-staging` | three services arrive at `@RVP` and wait there · none drives into the cordon before it is called in · each goes in on its own call |
