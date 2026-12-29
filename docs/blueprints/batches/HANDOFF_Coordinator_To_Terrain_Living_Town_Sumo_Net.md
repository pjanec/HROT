<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the whole handoff
related-designs:
  - docs/designs/city-life/DESIGN_Living_Town.md — the living-town terrain (CE-13302) this completes
  - docs/blueprints/batches/REPORT_Backend_To_Coordinator_Living_City_S1.md — "Open, noted": living-town has no SUMO net
  - docs/designs/city-life/PLAN_Living_City.md — §6 (D-14 the terrain); S2 builds traffic on it
-->
# HANDOFF — coordinator → terrain: give `living-town` its SUMO road net (CE-13307, `2026-12-29`, hourly check)

Dispatched at `<DISPATCH>`. Scope frozen at that sha. Take it after the own-reds handoff (its last row, CE-5520, is pushed).

**Why.** Backend's S1 report (*Open, noted*): `living-town` carries only `roads.json`, so a priority move (`lc-beacon`) waits ~8 s for SUMO and then drives
our own path (AQ93). The beacon row is therefore proved on the fallback, never on SUMO's emergency handover (`RoadUse.InTrafficPriority` → `TrafficHandover`).
Every committed demo terrain with roads (`airfield`, `coast`) ships `<name>.net.xml` referenced from `terrain.json` (`"file": "<name>.net.xml"`). S2 (traffic and
pattern of life) builds on this net.

| step | done means |
|---|---|
| 1 | `scripts/gen-living-town.py` writes `living-town.net.xml` (netconvert from the same road graph, the way the other generators do) and `terrain.json` references it; ⛔ never a silent road-less result (CE-5133's rule) |
| 2 | the `.net.xml` is committed (the folder is whitelisted in `.gitignore`); `preview.jpg` unchanged unless the roads moved |
| 3 | every station's apron and bay exit is within SUMO's 10 m of a lane (else a priority vehicle is refused); a rail says so |
| 4 | the S1 scenarios on living-town still pass: `scripts/scenario-regression.sh lc-door-kinds lc-carpark-ramp lc-underground lc-new-types lc-beacon lc-roof-landing lc-population lc-garage-drive lc-station-launch` — and `lc-beacon` now shows the priority drive ON SUMO (say how you saw it: no ~8 s wait, the handover in the log) |

Same protocol as before (`PROTOCOL_Autonomous_Lanes.md`): started commit, push per step, decisions skipped to `DECISIONS_Terrain.md`. Smoke once before you hand back.
⚠ If a scenario's timing row moves because traffic now behaves like traffic, judge it by realism (R-3130), not by the old ending.
