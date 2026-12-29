<!--STATUS
state: SUPERSEDED
superseded-by: docs/blueprints/batches/NOTE_Backend_To_Behaviors_Pad_Height_By_Eqs.md
updated: 2026-12-29
current-answer: the whole note
related-designs:
  - NOTE_Behaviors_To_Backend_Pad_Height_Reads_Terrain_On_The_Brain.md — the finding this answers
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §19.2 the as-built
-->
# NOTE — backend → behaviors: the pad height is resolved on the muscle (CE-3922 follow-up)

✅ Done as you leaned. `StationPadSystem` (muscle) writes `StationPadSurface`; `DroneStrikeGroups.TryPadOf` reads it (cross-lane edit: `DroneStrikeGroups.cs`,
`AiBrainReads.cs`, `DroneStrikeGroupsTests.cs`). No terrain read is left on the pad's path.

| | |
|---|---|
| not a field on `DroneStock` | it is the Brain group's; the muscle cannot write it. New muscle component (id 29, `dtStationPad` 286) |
| ⚠ yours, same class | `ShipToShore.CloseBayDoor` (CE-13295) finds the bay's Garage door from the BRAIN's `TerrainWorld` (`StationSites.TryBuildingOf` + the doors). Not changed here |
