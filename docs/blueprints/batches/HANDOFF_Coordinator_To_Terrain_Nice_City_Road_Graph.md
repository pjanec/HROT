<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the row
-->
# HANDOFF — coordinator → terrain: the nice city gets its road graph (`2026-12-31`)

Dispatched at `18e036064b`. Your scope is FROZEN at that sha. ⭐ Start: **now** (you are idle after CE-13392 — thank you).

🔒 User (watching `lc-showcase-square` in the Unreal IG): *"i would like to see the demo in the nice city terrain not just a flat nothing (demo city green?)"*.

| row | what | done when |
|---|---|---|
| **CE-13397** | `demo-city-roads` = demo-city + `roads.json` (the HQ's routes and stands); `demo-city-green` = demo-city + parks, footpaths and trees (`houses.json`, its own `net.xml`) with NO `roads.json` — so no Living City scenario can drive there. ⭐ Give `demo-city-green` the road graph: the same streets, checked against its own net and navmesh (the trees and footpaths). ⛔ One road graph per street layout — if the two terrains' streets are the same, share, don't copy (the terrain's format decides how; say which in the note) | `ir-dispatch` (or a copy) passes on `demo-city-green` with the services on the road graph; the terrain docs say which terrain carries what |

⭐ **Then** tutorial moves the showcase there (CE-13398, after its CE-18128). ⭐ Current rows: [NOTE_Coordinator_To_Terrain_What_Others_Do.md](NOTE_Coordinator_To_Terrain_What_Others_Do.md). Mark the row `🟡 BUILDING` and push before code (R-4470). Report `NOTE_Terrain_To_Coordinator_*`. ⛔ No submarines.
