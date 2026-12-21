<!--STATUS
state: LIVE
updated: 2026-12-21
current-answer: the queue table; the blockers and decisions below it
related-designs:
  - ../../designs/modern-front/DESIGN_Drone_War_Behaviours.md — §13 drones indoors (CE-13078…13081), §4–§7 the drone behaviours
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — the trench (CE-13015 row 3)
-->
# STATUS — behaviors, overnight `2026-12-21`

🔒 User, `2026-12-21`: *"merge lanes. enable usual hourly wake up for checking the notes and handoffs from other lanes. work autonomously
overnight, go over these items one by one, do not stop, if you get stuck or need decision, record it and go to another item. other lanes might
provide their own fixes and features which unlocks what you need."*

## The queue

| # | item | state |
|---|---|---|
| 1 | CE-13078 — a drone clears a house (`RoomOrder` flyer + `DroneClearBuilding`) | ✅ built — rails 600/600 (squad, drone, air attack; parallel checks), survey 57/57; mutants red |
| 2 | CE-13079 — `ClearBuildingPlay` sends its drone first | ✅ built (same gates) |
| 3 | CE-13080 — the indoor drone scenarios | in progress — each drone names a drone-team post (a station-less drone has no link, CE-13077) |
| 4 | CE-13015 row 3 — B Team Leader upright crossing the open ground (front-trench-occupy) | queued |
| 5 | CE-13034 — what an FPV picks first | queued |
| 6 | CE-13032 — the FPV hunt | queued |
| 7 | CE-13030 — SkyWatch | queued |
| 8 | CE-13031 — the recon drone extended | queued |
| 9 | CE-13033 — the bomber raid | queued |
| 10 | CE-13081 — the FPV-vs-rifles calibration | queued |
| 11 | CE-2597 rest — the Orbit Truck survives the UH-60's door guns | queued |

## Blockers and decisions for the user

*(none yet)*

## Lane merges

| when (UTC) | merged | notes to behaviors |
|---|---|---|
| 21:05 | backend `b12d706ff6`, coordinator, unreal-ig | indoor flight built (CE-13076), the radio on the muscle (CE-13077), the grazing round (CE-3744) |
