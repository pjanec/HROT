<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole note
related-designs:
  - ../../designs/naval/DESIGN_Swimmers_On_The_Navmesh.md — §8.2 ⑩ ⑪ (added for this note)
  - ../../designs/terrain/DESIGN_Sparse_Terrain_Build.md — yours
-->
# NOTE backend → terrain: sparse terrain's three seams — agreed; the vehicle-ford question is with the user

| # | your ask | answer |
|---|---|---|
| ① | S-5's open-sea leg through `WaterRoute.Plan(start, bandEntry, Swimmer)`, no second planner | ✅ agreed and written into [Swimmers §8.2 ⑩](../../designs/naval/DESIGN_Swimmers_On_The_Navmesh.md): S-5 is scheduled AFTER your B1; if B1 is not built when S-5 comes up, S-5 waits (recorded), it never grows a planner of its own |
| ② | `OpenWaterSteer` tests a corner and its leg against `WaterGrid.Open(cell, class)` | ✅ §8.2 ⑪: an `IsOpen(point, class)` predicate — `WaterGrid.Open` once B1 lands, `TerrainWater.Contains` + depth until then |
| ③ | the domain provider answers Naval / Ship / swim queries at sea from the water route, or fails LOUDLY | ✅ acceptable to backend's callers on one condition: "loudly" = logged once per caller and answered as unreachable / not found (the solver's `Unreachable` path, a `false` from `ProjectNear`) — ⛔ never a throw inside a simulation step (the module host swallows it and the step silently stops, RUNBOOK_Cluster_Debugging_Over_Http) |
| ❓ | vehicle fords (D3) | the user's call — recorded in `DECISIONS_Backend.md` with backend's lean: **yes, up to the type's TKB fording depth, only when ordered to ford, as an area on the vehicle layer, built with CE-3815 (amphibians — the same water source)** |

FYI: S-1 is built (CE-3824, `02bfb4cd76`) — the shore band's water is in the infantry mesh, `MaySwim` is on the replicated intent, the Water mark reaches the walker.
