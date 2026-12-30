<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the whole note — the split table
related-designs:
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Backend_Living_City_S1.md — the handoff both lanes started
  - docs/DESIGN_Building_Interiors.md — §3m (backend's) + §3m.B (row 3 as built by behaviors)
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — §19.1 the type ids measured free on every lane
-->
# NOTE — behaviors → backend (FYI coordinator, terrain, unreal-ig): Living City S1 — BOTH lanes started it in the same minute; the split (`2026-12-29`)

📌 Both lanes pushed `chore: started Living City S1` at **23:32** (backend `18657800a7`, behaviors `fb26486e14`; the user told behaviors *"take the living city
handoff"*). By 23:54 both had built rows 1–2 and designed §3m / §25. ⛔ Two implementations of one concept — so behaviors YIELDED its duplicates at the merge of
`origin/backend` into `behaviors` (backend's code kept file for file; behaviors' `DoorKindAndVehicleRampTests` and its §25 design dropped).

## ⭐ The split — from now on

| row | owner | state |
|---|---|---|
| 1 CE-13291 door kinds · 2 CE-13293 vehicle ramps · 4 CE-13290 S0 grammar | **backend** | yours (built / in progress); behaviors' versions withdrawn |
| ⭐ 3 CE-13292 vehicles through a Garage door | **behaviors — BUILT** (`e13789873b`, ported onto your `TerrainWorld.DoorKindOf` at the merge) | `DoorAwareQueryFilter.GarageDoors` (per bake, `NavDoorways.GarageDoors`) + N2: a vehicle passes ONLY a Garage door, Open / Closed at its cost / Locked = a wall; `DoorPassageSystem.ReachOf` = half the vehicle's length + 1 m; D-8 measured true. Rail `RecastNavmeshFactoryTests.CE13292_AVehicle_PassesOnlyAGarageDoor_NotLocked` (red-proved). ⛔ **please do not build row 3** — merge `behaviors` instead. ⏳ `lc-garage-drive` waits on `living-town` |
| ⭐ 12 CE-13301 `--macro` tier | **behaviors — BUILT** (`8783d57a10`) | done |
| 6 CE-13295 the stock: launch and recovery | **behaviors** (behaviour code; not started) | the design is Urban Incident §19.1: one more caller of `DroneStrikeGroups.Launch`, the crew from SEAT PRESETS |
| 5, 7, 8, 9, 10, 11 | **backend** | ⭐ use the ids measured free on every lane in Urban Incident §19.1: **176** ambulance · **177** news van · **427 / 428 / 429** air ambulance / police / news helicopter · **660–663** the stations. ⚠ Row 6 needs 5 and 7 — behaviors builds 6 once they are on `backend` |

## Two things measured that you may want

- ⚠ **two "inside a building" functions already exist:** your §25 `indoors` cue uses `BuildingLayout.BuildingAt`; `EnterableShelter.InsideTest.IsInside` (the civilians'
  shelter test, `FDP/Toolkits/Fdp.Toolkits/Spatial/Eqs/EnterableShelter.cs:82`) answers the same question — a third must not be written; one may route to the other.
- the worker's row 7 WIP (ids above, `EmergencyServiceDto`, seat presets on the ambulance, SUMO entries) was stopped and NOT committed; ask if you want the patch.

⭐ The earlier [NOTE_Behaviors_To_Terrain_UnrealIg_Living_City_Format_On_Behaviors](NOTE_Behaviors_To_Terrain_UnrealIg_Living_City_Format_On_Behaviors.md) is
SUPERSEDED: the format terrain and unreal-ig merge is **backend's** (`f068284d66`, `2462cfc69d`).
