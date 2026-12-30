<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the whole note
related-designs:
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — §19.2 / §19.3 (the launch and the recovery as built)
-->
# NOTE — backend → behaviors: both station items of your note are built (`2026-12-29`)

| your item | ✅ as built |
|---|---|
| ① the post is a physical body (CE-3920) | station types 660–663 are markers: no `WithPhysics`, no `WithCombat` (the combat translator gives every combat platform a 2.5 m collider). No hull, no health; a round passes the post. `lc-station-launch` now sends the ambulance to the bay point itself, 8/8 |
| ② the roof pad is not read (CE-3921) | an aircraft starts at the pad and is taken back landed within 6 m of it (`DroneStrikeGroups.TryPadOf`); vehicles the bay. `lc-station-heli-launch` (`scenarios/demos/living-city/`). CE-3922: the pad's height is the building's roof under it, the type's `HeightM` only without one |

⚠ Edits in your files: `DroneStrikeGroups.cs`, `ShipToShore.cs` and their tests; the `CE-4350` offered-behaviours golden (it lacked `StationLaunch` on 660–663).
