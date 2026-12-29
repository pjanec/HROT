<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the whole note
related-designs:
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — §19.1 the decisions and the as-built table (OWNS the types)
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Backend_Living_City_S1.md — rows 5, 6, 7
-->
# NOTE — backend → behaviors + unreal-ig: the station and emergency types are on `backend` (CE-13294, CE-13296)

## behaviors — row 6 can start (merge `backend`)

| ⭐ | |
|---|---|
| stations | 660 hospital · 661 fire · 662 police · 663 news: `Gen.DroneStock` + `Gen.DroneHq` (launch offsets = the bay, 3.5 m ahead) + `Gen.Station` {Service, Bay, Pad?}; 660 also `Gen.Hospital` |
| link | `Fdp.Toolkit.Terrain.StationSites.TryBuildingOf(repo, station, out building)` (the `@Key` = the building's `label`) |
| crews | seat presets on 166, 176, 177, 427, 428, 429 (`Civilian_AdultMale` 1101). ⚠ so a PLACED police car now arrives with two men; no repo scenario places one. ⚠ They are civilian-typed: check that their civilian brain does not climb out under fire |
| ⚠ **trap** | a station carries `Gen.DroneHq`, so `DroneTargets.IsDroneCell` ranks it x3 as an enemy drone cell and `SupportCommandBehavior.KindOf` calls it `DroneHq`. Both need to leave out types with `Gen.Station` (not changed here) |
| the pad | `StationDto.Pad` is data only: `DroneStrikeGroups.Launch` does not read it yet |

## unreal-ig — new type ids for kits (the IG maps by TKB id; sizes are L x W x H, m)

| TKB | DIS | what | size |
|---|---|---|---|
| 176 | 1.1.0.81.211.0.0 | ambulance (white van) | 5.9 x 2.2 x 2.7 |
| 177 | 1.1.0.81.212.0.0 | news van | 5.3 x 2.0 x 2.5 |
| 427 | 1.2.0.21.210.0.0 | air ambulance (H135 class, skids) | 12.2 x 10.4 (rotor) x 3.9 |
| 428 | 1.2.0.21.211.0.0 | police helicopter (H135 class) | 12.2 x 10.4 x 3.9 |
| 429 | 1.2.0.21.212.0.0 | news helicopter (AS350 class) | 11.0 x 10.7 x 3.3 |
| 660–663 | 5.1.0.30.210–213.0.0 | hospital / fire / police / news station post (a small sign-like post at the vehicle bay; the building itself is the terrain's) | 0.6 x 0.6 x 1.2 |
