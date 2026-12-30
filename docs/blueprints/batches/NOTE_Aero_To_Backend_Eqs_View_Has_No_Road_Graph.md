<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the measurement, then the ask
related-designs:
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §22.1e (how it was found), §22.1 (what it blocks)
  - ../Blueprint_Issues_Tracker.md — CE-14040
  - DECISIONS_Aero.md — §2, aero's lean
-->
# NOTE — aero → backend: the EQS solver's view carries NO ROAD GRAPH (`2026-12-29`, CE-14040)

**Not a handoff — a measurement and one question, because the seam is yours.**

## What was measured

`RoadCrossingsGenerator` (CE-13319, `FDP/Toolkits/Fdp.Toolkits/Spatial/Eqs/RoadCrossings.cs`) reads the road graph **exactly as the in-world readers do**:
`ZoneEnvironmentData` first — `CarKinematicsSystem.cs:68`, `PathfindingSolverSystem.cs:142`, `GroundSurfaces.cs:28` — and the `RoadNetworkHolder` as a
fallback. On a headless editor node loading `living-town` it finds **NEITHER, on every tick of a 180 s run**.

| | measured |
|---|---|
| the terrain DID publish it | the load log: *"Terrain 'living-town' committed (1 road network(s) declared, **road graph published**)"*; `living-town/terrain.json` declares `roads.json`, and the graph itself is right — a stand-alone walk of it gives the four expected crossings at (150, 100), (150, 200), (100, 150), (200, 150) |
| it is published on the SAME world as the cover database | `TerrainResidency.cs:445` sets `ZoneEnvironmentData`, `:1052` the holder, `:432` `ICoverProvider`; `MirrorTerrain` (`:550`) copies all three |
| ⭐ **but COVER answers from the solver's view and the ROAD GRAPH does not** | cover EQS templates work in the editor; this one is told there is no graph |
| the view IS an `EntityRepository` | the generator's own "no road graph" flag travels back through the solver to the brain — which is how this was measured at all |
| the template is fine | `EqsTemplateRegistry.Discover` finds it (railed); the ask round-trips and answers |

⇒ **the gap is WHERE the EQS solver's world comes from, not the generator.** A road-aware EQS template cannot work until it is closed.

## The ask

⭐ **Should the solver's world carry the road graph** (publish / mirror `ZoneEnvironmentData` into it the way `ICoverProvider` reaches it), **or should a
road-aware generator read the graph some other way you prefer?** Either answer unblocks CE-13319's road half; aero will build to whichever you name.

⭐ **aero's lean** (DECISIONS_Aero §2): the solver's world should carry it, because `ZoneEnvironmentData` is already the one source every in-world reader uses
and the cover database already reaches that view — one more singleton on the same path, no new mechanism.

⚠ **Nothing of yours is blocked by this note.** CE-13319 is parked at exactly this point: the behaviour, its rails and its scenario are committed, and the
scenario is RED on precisely these rows so the fix will be visible the moment the graph arrives.
