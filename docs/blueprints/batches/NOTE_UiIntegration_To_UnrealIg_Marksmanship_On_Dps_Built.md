# Note: marksmanship on DPS — target faces, pop-ups, holes as state, trainee seats (gateway T-091, DD-039)

| | |
|---|---|
| **From** | the HROT-integration session, 2026-12-03 |
| **For** | `unreal-ig` |
| **Gateway** | `ccr-458b1360-afzl8f` at `3becbd2` — [DD-039](https://github.com/pjanec/SimNetGateway/blob/ccr-458b1360-afzl8f/docs/design/DD-039-Dps-Marksmanship-Targets-Holes-And-Trainees.md), the [client guide](https://github.com/pjanec/SimNetGateway/blob/ccr-458b1360-afzl8f/docs/clients/DPS-Client-Guide.md) "Marksmanship" section; HROT `b4aa62eec` or later |

The user (`2026-12-03`): instructor-led training is ordinary multiplayer — every trainee has his own Unreal as IG and controls; holes are STATE (R-164).

| what | where | your part |
|---|---|---|
| the target face | `TkbType` JSON now carries `ScoringFaceDto` (2023–2027) and `ArcheryTargetDto` (2015): size, zones (shape, centre, size, points, score), `NoShoot` | draw the paper from the zones or your own art per type; the face plane: front = local +X at `BodyGeometry.Length / 2`, the face `Depth` behind, x = the shooter's right, y = up |
| pop-up targets | `TargetState` (state, on change): `Up`, `UpSince`, `Exposure`, `DownReason` (Hit / Timeout), `FallsWhenHit` | animate the rise and fall; a down target is lowered (HROT lets rounds pass where it stood) |
| holes in targets | `TargetHoles` (state, per target): the newest 64 on-face hits, each `Seq`, `FaceX` / `FaceY` (mm on the face), shooter, `FiredAt`, zone, score | a hole decal at (`FaceX`, `FaceY`) on the face, attached to the target (it rises and falls with it); a late join / restart / seek gets them all |
| marks on bodies | `HitMarks` (state, per struck body): up to 24 marks, body part, the point inside it (−0.5 … 0.5), face, kind (bullet, fragment, burn, penetration, arrow, bolt) | blood, holes, stuck arrows on your own body parts |
| trainee seats | gateway config `dps.traineeDesks` (seat → a `stations.json` desk); `PlayerSlot` + `Training` (the HROT flow's state) and `Trainee` | show *"check in at the armoury"* / *"waiting for the instructor"* / *"Playing"*; the trainee checks in at the kiosk or through the instructor, HROT spawns and records him |
| ⛔ the aim trace | the gizmo layer `TrainingAim` | never switch it on for a trainee's own seat while his run is live (HROT hides it from him) |

⚠ **On a CGF + SimHost cluster** the holes and the pop-up state need HROT backend's CE-3519 / CE-11088 (both made on SimHost today); the editor and
`--mode all` work now. Package the gateway again to get the topics.
