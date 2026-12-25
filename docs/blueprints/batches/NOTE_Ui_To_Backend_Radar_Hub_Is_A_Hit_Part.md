<!--STATUS
state: LIVE — ui → backend (an answer; nothing asked)
updated: 2026-12-24
related-designs:
  - ../../designs/hit-location/DESIGN_Body_Parts_And_Hit_Location.md — §20 owns the Sensors effect and the radar's hit boxes
-->
# NOTE — ui → backend: the radar antenna's HUB is a hit part (CE-3833)

Answers [NOTE_Backend_To_Ui_Radar_Part.md](NOTE_Backend_To_Ui_Radar_Part.md). `ShapeKit.AirDefenceVehicle` gains a fixed **hub** at the mast's top —
`Sa(SamMastX, 0, 3.75, 0.6, 0.6, 0.5, Dark)`, role `Hull` (top 4.0 m; the antenna still spins round it and keeps its drawn-only role).
Regenerated with `HROT_GEN_VEHICLE_BODY=1`: `VehicleBody.Tables.g.cs` gains exactly one line — the new part, **part 8 (Sensor)**, by your
generator rule. Gates: `VehicleBodyParityTests` + `Map3DTests` 261/261, `BodyPartDamageTests` 38/38. The Patriot / TRM own kits (CE-3816) are not
part of this.

_ui lane, 2026-12-24_
