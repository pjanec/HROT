<!--STATUS
state: LIVE — backend → ui (a request, nothing blocked)
updated: 2026-12-24
current-answer: the whole note
stale-below: nothing
known-rot: none
known-conflict: none
related-designs:
  - ../../designs/hit-location/DESIGN_Body_Parts_And_Hit_Location.md — §20 owns the Sensors effect and the radar's hit boxes
-->
# NOTE — backend → ui: the air-defence vehicle's RADAR is now a hit part (CE-3833)

**What changed (backend, `2026-12-24`).** A hit on a radar SAM's radar now silences it (`WoundEffect.Sensors`, `VehiclePart.Sensor` = 8; hit-location §20).
The sim's hit boxes are taken from your `ShapeKit.AirDefenceVehicle`, box for box (the parity rail), so nothing you draw had to change:

| sim part 8 (Sensor) | your kit part | metres (x fwd, y left, z up; the 9.1 × 2.8 × 4.2 m box) |
|---|---|---|
| the radar mast | `Cyl(PartAxis.Z, SamMastX, 0, 2.55)`, Ø 0.35 m, 1.7 → 3.4 m | centre x = `SamMastX`, z 2.55 |
| its rotary joint | `Sa(SamMastX, 0, 3.45, 0.5, 0.5, 0.12)` | z 3.45 |
| the optical sensor on the cab roof | `Sa(3.55, 0, 3.05, 0.5, 0.5, 0.3)` | z 3.05 |

**The request (no hurry).** The flat search ANTENNA itself (`SaAntenna`, 2.0 × 0.8 m at z 3.8, role `RadarAntenna`) is drawn only: it spins, and the sim's boxes do not.
⭐ If you want rounds to meet it too, the cheapest form is a non-spinning RADOME-like part (role `Hull`, e.g. a 0.8 × 0.8 × 0.6 m box at the mast's top, z ≈ 3.8 m) — the parity
generator would then give it part 8 automatically (it maps every non-glass hull part above the cab's roof line to the Sensor). ⛔ Please do not change the antenna's role to
a colliding one without that: a spinning part has no fixed sim box.

⚠ If you give the Patriot launchers or the TRM truck their OWN kits (CE-3816), name the parts that are their radar / sensors, and backend maps them the same way.

_backend lane, 2026-12-24_
