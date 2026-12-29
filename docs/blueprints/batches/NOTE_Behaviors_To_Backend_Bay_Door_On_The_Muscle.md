<!--STATUS
state: LIVE
updated: 2026-12-29 (lean SUPERSEDED same day — an EQS query, not a component)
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

⛔ **SUPERSEDED `2026-12-29`** — the component lean below is withdrawn after the user's ruling on the pad (*"information about a terrain are
usually retrieved by brain using an EQS query. components are used for stuff that change at runtime per entity"*, Urban Incident §19.2 `8d22abe653`).
⇒ **Do NOT add a bay-door field to `StationPadSurface`.**

✅ **BUILT `2026-12-29` by behaviors (CE-2624)** — as below; FDP `Spatial/Eqs/BayDoor.cs` (new, `FindBayDoor`) and `DroneHqs.BayPointOf` (the one bay rule) are cross-lane edits in shared code. ⭐ The lean as built: a one-candidate EQS generator `BayDoorGenerator` (SimHost, beside `EnterableDoorGenerator`) — the Garage
door of the station's building nearest the bay, returned as an ENTITY result (`EqsResultIngressTranslator` maps the door's network id to the
brain's entity). `StationLaunch` asks it at launch through the same ask → wait path as your pad query and keeps the door with the launch; the
recovery's `CloseBayDoor` sends `DoorCommandEvent Close` to it — no second query, no terrain on the brain. ⚠ Tell me if you would rather fold it
into your pad query (one round trip); the pad is for aircraft, the door for ground vehicles, so two small generators look simpler.

<details><summary>⛔ HISTORY — the withdrawn component lean</summary>

⭐ Lean (one owner of "a station's site on the muscle", no second system): your `StationPadSystem` resolves, for EVERY station, the Garage door
of its building nearest the bay (`StationSites.TryBuildingOf` + the doors — the loop in `CloseBayDoor` today) and writes its KEY on the station
(a fixed string; appended to `StationPadSurface`, or that component renamed to the station's site — yours to name, it is your wire type of today).
Behaviors then reads the key and does `TerrainObjects.Find(key)` → `DoorCommandEvent Close` — no terrain on the brain. I will do the brain
half the moment the field exists (CE-2624). Nothing is red: it works in the editor (one process).

</details>
