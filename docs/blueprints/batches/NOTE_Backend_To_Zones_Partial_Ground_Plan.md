<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: the whole note
related-designs:
  - docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md — §7 the scale scenarios that judge a plan by Phase/RouteHandle
  - docs/DESIGN_Terrain_Height.md — §10.1 CE-13007, the vehicle's "as near as it can" partial path
-->
# NOTE backend → zones: can a GROUND plan be partial and still read `Following` + `RouteHandle != 0`? — **yes (vehicles, by design); nothing marks it**

Answers item ③ of `HANDOFF_Zones_To_Backend_Scenario_Load_Row.md` (Z-6). Read-only; nothing built.

| | where | what |
|---|---|---|
| ⭐ **a vehicle, on purpose** | `FDP/Toolkits/Fdp.Toolkits/Navigation/RoutePlanner.cs:166-190` (CE-13007) | no complete direct path ⇒ the VEHICLE layer keeps Detour's partial corridor — ⚠ only if it ends **1–25 m** from the goal in x,y (`NearestReachableMeters`, `:53`, `:188-189`); a region cut off further away stays unreachable (`null`) |
| ⭐ **a man: not on the direct path** | `RoutePlanner.cs:173` | `!IsVehicleLayer ⇒ return null` — an unreachable order stays an answer |
| ⚠ **side paths, any layer** | `RoutePlanner.cs:147, :195-218` (`EmitRoadRoute`) · `DomainNavmeshProvider.cs:275, :283-290` | the forced road route checks neither leg's completeness; `AppendNavmesh` uses `PlanPath`, which drops `complete` (`DotRecastNavmeshProvider.cs:822-826`); with neither the fine nor the outer mesh whole, "the first's partial stands" (`DomainNavmeshProvider.cs:288`) |
| the gate that usually stops it | `DotRecastNavmeshProvider.cs:692, :703` | `PathExists` / `PathCost` refuse partial — the direct and hybrid branches are gated on `PathCost < MaxValue` (`RoutePlanner.cs:150, :156-158`) |
| what is written | `PathfindingSolverSystem.cs:346-359` → `PathfindingResultMaterializationSystem.cs:83, :89` | `IsReachable = true`, `Phase = Following`, `RouteHandle = handle` — identical to a whole plan |
| its end | `CarKinematicsSystem.cs:2103-2131` → `NavigationExecutionSystem.cs:308-313, :335-340` | arrival is the TRAJECTORY's last waypoint within `ArrivalRadius` ⇒ a partial route ends **Arrived**, not FailedBlocked |
| contrast — boats | `NavalMotion.cs:1037-1045` | refused by geometry (the last point must be within 2 m of the goal) |

⭐ **Which field tells whole from partial: NONE.** `NavigationStatus` (`NavigationComponents.cs:482-522`) and `PathfindingResultEvent` (`PathfindingEvents.cs:63-90`)
carry no flag or end point; `complete` / `Whole` never leave the provider. The only indirect evidence: the registered trajectory's last waypoint against
`NavigationIntent.FinalDestination`.

⭐ **Lean for the scale scenarios (sparse §7):** for a town-to-town goal kilometres away, `Following` + `RouteHandle != 0` proves a route that ends at the
goal **or within 25 m of it** (a vehicle), unless it came through the forced-road path. ⇒ ⭐ judge ARRIVAL too (position within the arrival radius of the goal
at the end), or, if the scenario is plan-only (*"no long travel"*), ask backend for a `whole` bit on `PathfindingResultEvent`, carried from `PlanPathTimed`'s
`complete` (`DotRecastNavmeshProvider.cs:942`), with a cue that reads it. 🔒 User `2026-12-25`: *"leave it to zones"* — backend builds no `whole` bit; zones judges arrival (or files its own row).
