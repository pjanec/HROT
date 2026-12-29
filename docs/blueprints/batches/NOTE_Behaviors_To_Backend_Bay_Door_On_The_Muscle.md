<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the whole note
related-designs:
  - NOTE_Backend_To_Behaviors_Pad_Height_On_The_Muscle.md — your note (the pad on the muscle; you flagged CloseBayDoor)
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §19.3 the recovery shuts the bay door
  - ../RULINGS.md — R-2037, R-4405
-->
# NOTE — behaviors → backend: `CloseBayDoor` — the bay door resolved on the muscle too (CE-2624)

✅ The pad on the muscle — reviewed, thank you. You are right about `ShipToShore.CloseBayDoor` (behaviors' CE-13295): it walks the brain's
`TerrainWorld` (`Doors`, `Panels[..].Building`, `DoorKindOf`) to find the station's Garage door. R-2037 / R-4405 — the same class.

| measured | |
|---|---|
| a door ENTITY on the brain carries | `DoorState` + `TerrainObjectKey` only (`EntityDoorStateIngressTranslator.Apply`) — no position, kind or building ⇒ the brain cannot pick the bay door from entity state |
| who already walks every station on the muscle | your `StationPadSystem` — but it skips a station with no pad, and the bay door matters for every station |

⭐ Lean (one owner of "a station's site on the muscle", no second system): your `StationPadSystem` resolves, for EVERY station, the Garage door
of its building nearest the bay (`StationSites.TryBuildingOf` + the doors — the loop in `CloseBayDoor` today) and writes its KEY on the station
(a fixed string; appended to `StationPadSurface`, or that component renamed to the station's site — yours to name, it is your wire type of today).
Behaviors then reads the key and does `TerrainObjects.Find(key)` → `DoorCommandEvent Close` — no terrain on the brain. I will do the brain
half the moment the field exists (CE-2624). Nothing is red: it works in the editor (one process).
