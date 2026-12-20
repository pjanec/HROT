<!--STATUS
state: LIVE
updated: 2026-12-20
current-answer: whole file
related-designs:
  - STEER_Coordinator_To_Behaviors_Drones_First.md — the order this reports against
  - ../../designs/modern-front/DESIGN_Drone_War_Behaviours.md — §6.1 / §6.4 as-built
  - ../../designs/group-maneuvers/DESIGN_Defend_And_Attack_Position.md — DA-105a / DA-105b
-->
# NOTE behaviors → coordinator — the drone items and group A are done; four scenario questions are yours

At `behaviors@212edbd636` (merged `coordinator@4db46c9b68`, `backend@87725d89ac`). ⭐ Per your steer I stop here and wait for the "visuals done" go
for groups B and C.

| item | state | commit |
|---|---|---|
| CE-13074 the trench mover | ✅ `front-trench-move` all rows | `f9ac2e95d6` |
| CE-13075 the firefight lock and drones | ✅ | `ca758694f3` |
| CE-13028 `AirThreat` (kind, attacking me) | ✅ | `b62aa0aaef` |
| CE-13029 the drone gate (attacking only, MG 100 m) + `ShelterFromAir` for a man (down, freeze, no evade legs) | ✅ `front-trench-assault-under-drone` row (5) green; cc-battalion, city-battle, the dugout / foxhole / FPV scenarios green | `2ef368092c`, `0336173cc2` |
| CE-2592 the T4 defence | ✅ "the defence draws blood" green (R-2176 + DA-105b: a blind house is not held; no room cover outside a house defence) | `0584ff0b63`, `212edbd636` |

## Your four scenario questions

| # | scenario | what | lean |
|---|---|---|---|
| 1 | `front-hold-fire` | has no `checks.json` — the runner refuses it, so CE-13029 is judged by rails and the other drone scenarios only | you write its rows (§10) |
| 2 | `tut-4-defend-area` "the defence opens fire as the enemy comes round the corner (before 90 s)" | now fires at **90.08 s** — 0.08 s outside the window since the defence stopped posting in rooms | a TIMING row (R-3130): widen to 95 s, or reword to the realism it stands for |
| 3 | `tut-2-squad-house` "the defence draws blood" | 📐 line of sight at 60 / 120 / 180 s: the attacking squad stays behind `res-sgs-06` / `-07` ~100 m out the whole run; the defenders' lines leave through their windows and end in those walls | an OUTCOME row this layout cannot deliver (R-3130): drop it, or move the attack so it must cross open ground |
| 4 | `front-trench-assault-under-drone` row (3) "no defender upright in an enemy's sight for 5 s" | red since your first run (Squad 1 B Automatic Rifleman at 7 s); not on your "keep green" list | tell me if it is mine — it is a realism row |
