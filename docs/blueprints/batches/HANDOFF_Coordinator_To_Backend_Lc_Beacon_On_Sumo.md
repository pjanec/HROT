<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the whole handoff
related-designs:
  - docs/blueprints/batches/NOTE_Terrain_To_Backend_Lc_Beacon_Never_Handed_To_Sumo.md — terrain's measurement (CE-5524): the evidence, read it first
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — §16 SUMO priority (the emergency handover this proves)
  - docs/DESIGN_Vehicle_Appearance_State.md — §6g beacon and siren (CE-13297)
-->
# HANDOFF — coordinator → backend: `lc-beacon`'s priority drive reaches SUMO (CE-5524, `2026-12-29`, hourly check)

Dispatched at `<DISPATCH>`. Scope frozen at that sha.

**Why.** Your S1 report noted `living-town` had no SUMO net, so `lc-beacon` proved the priority drive only on our own path after the 8 s hold. Terrain gave it the
net (CE-13307, done). ⚠ The drive **still never reaches SUMO**: the net loads (176 edges), Police 2 is told to SUMO as a standing body, but neither
`SUMO took vehicle` nor `SUMO refused` is ever logged (`TrafficSession.cs:251` / `:259`); after `RefusedHoldSeconds` it drives our path and the golden is
unchanged. So beacon + siren on SUMO's emergency handover (`RoadUse.InTrafficPriority` → `TrafficHandover`, the priority twin) is still unproved.

| step | done means |
|---|---|
| 1 | the cause measured from terrain's NOTE (why the take is never asked or never answered), with `file:line` |
| 2 | fixed in its one owner; a rail red without the fix |
| 3 | `lc-beacon` shows the priority drive ON SUMO (the take logged, the vehicle on SUMO lanes with its emergency class) — add or reword an expect row so the scenario proves it by machine, not by a log read |
| 4 | the other `lc-*` scenarios still pass; smoke once before you hand back |

Same protocol (`PROTOCOL_Autonomous_Lanes.md`). If the cause is in a design choice rather than a bug (e.g. a standing body is never meant to be taken), STOP that
step, write it to `DECISIONS_Backend.md` with your lean, and say so in the STATUS — never guess.
