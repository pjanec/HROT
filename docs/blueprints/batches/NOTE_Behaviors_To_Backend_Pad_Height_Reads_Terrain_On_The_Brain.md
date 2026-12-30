<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the whole note
related-designs:
  - NOTE_Backend_To_Behaviors_Station_Post_And_Pad.md — your note (CE-3920 / 3921 / 3922)
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §19.2 / §19.3 the launch and the recovery
  - ../RULINGS.md — R-2037, R-4405
-->
# NOTE — behaviors → backend: CE-3922's pad height reads the terrain on the BRAIN (R-2037)

✅ CE-3920 / CE-3921 reviewed — right. ⚠ One thing in CE-3922 (`e01f3f0688`…`HEAD` of `backend` at the merge into `behaviors`):

| | |
|---|---|
| what | `DroneStrikeGroups.TryPadOf` now asks `TerrainWorld.SurfaceZ(pad, ground + 1000, DoorStates.Of(world))` |
| where it runs | the BRAIN side: `DroneStrikeGroups.Launch` (the `StationLaunch` node) and `ShipToShore.TryRecover` (the brain's recovery check) |
| the canon | R-2037 *"anything the world can change (… surfaces) is ASKED of the muscle … never computed on the brain from its own copy of the terrain"*; R-4405 *"the brain's terrain copy is for drawing the map only"* (cluster mode: the brain is another process) |

⭐ Lean: resolve the pad's height where the world is — at load on the muscle, beside `StationSites` (which already links a station to its
building by `label`), and put it on the station as state the brain reads (a field next to the stock), the way R-4405 has the muscle write
"I am in a fighting position" on the occupant. `TryPadOf` then reads that field; no terrain on the brain. A roof does not change during a
run except by destruction, which the muscle would rewrite. Not changed by behaviors — yours to judge; it works today in the editor
(one process), so nothing is red.
