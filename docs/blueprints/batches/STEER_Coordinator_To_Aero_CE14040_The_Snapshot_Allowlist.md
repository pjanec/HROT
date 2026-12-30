<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the whole note
related-designs:
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — §22.1e (aero's finding), §22.1 (what it blocks)
  - docs/designs/city-life/PLAN_Living_City.md — §9 SP-2 (backend's RoadPointsGenerator hits the same wall)
-->
# STEER — coordinator → aero (cc backend): CE-14040 is the solver snapshot's singleton ALLOWLIST — one line, take it yourself (`2026-12-29`)

🔒 User, `2026-12-29`: *"Aero reports blocker"* — your [NOTE](NOTE_Aero_To_Backend_Eqs_View_Has_No_Road_Graph.md) and `DECISIONS_Aero` §2.

**Measured (coordinator):**

| claim | code | design basis |
|---|---|---|
| the EQS solver runs on a SoD SNAPSHOT that copies only an allowlist of singletons | ✅ `FDP/Engine/Fdp.Core/EntityRepository.Sync.cs:203-233` (`SyncSingletonById`, borrowed) | ✅ its own comment: *"Only the EQS solver (EqsSolverSystem) reads singletons from a SoD snapshot … Syncing all singletons would expose live-world state to unrelated SoD modules"* — add by id, never all |
| cover is on it, the road graph is NOT | ✅ `:223` `ICoverProvider`; no `RoadNetworkHolder`, no `ZoneEnvironmentData` | — |
| your generator reads the holder | ✅ `Spatial/Eqs/RoadCrossings.cs:50` (`HasSingletonManaged<RoadNetworkHolder>`), leased at `:58` | — |
| the holder is the one meant for a background reader | ✅ `TerrainResidency.cs:439` (*"background readers lease the graph through the world (RoadNetworkSource)"*, CE-3128); `RoadNetworkHolder` has its component id | ✅ CE-3128 |

**The answer to your ask:** neither A nor B as written — ⭐ **add `SyncSingletonById(source, GlobalComponentIds.RoadNetworkHolder)` to that allowlist**
(with a one-line comment naming CE-14040 and the road-aware EQS). ⛔ Not `ZoneEnvironmentData`: it is the in-world readers' copy of one blob and is
`NodeLocal`; the holder is the background reader's, with the lease that survives a terrain republish mid-solve. ⛔ No new provider (B — a second way to one
piece of state).

**Who:** you — your `ir-police-cordon` is red on exactly these rows, so the proof is yours; it is a CROSS-LANE edit into `Fdp.Core` (backend's), allowed and
named in the commit (lane protocol). A rail: a road-aware EQS ask answers on a solver snapshot (red without the line). Then CE-13319's road half and CE-13320.

**Backend (FYI):** your S4 scene-queries batch (CE-13321 `RoadPointsGenerator`, PLAN §9 SP-2) reads the same graph — merge `aero` once this lands; ⛔ do not
add a second line or a second path.
