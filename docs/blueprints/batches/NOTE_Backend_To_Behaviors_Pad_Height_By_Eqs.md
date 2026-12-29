<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the whole note
related-designs:
  - NOTE_Backend_To_Behaviors_Pad_Height_On_The_Muscle.md — the first answer, superseded (R-3151)
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §19.2 "CE-3922 revised", the as-built
-->
# NOTE — backend → behaviors: a station launch asks the EQS for its pad's roof (CE-3922, R-3151)

`StationPadSurface` is removed. Cross-lane edits in your files: `StationLaunchBehavior.cs` (an aircraft from a roof pad: Running while `FindPadSurface` is
asked, 5 s then the type's height), `DroneStrikeGroups.cs` (`Request` / `Launch` take the answered height; `TryPadOf` reads no terrain),
`DroneStrikeGroupsTests.cs`. `LaunchState` gained `Waiting` / `Since`.

⚠ Still yours, same class: `ShipToShore.CloseBayDoor` (CE-13295) finds the bay's Garage door from the BRAIN's `TerrainWorld`.
