<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: all
related-designs:
  - NOTE_UnrealIg_To_Backend_New_Vehicle_Models.md — the request this answers
  - ../../DESIGN_Unique_Dis_Entity_Types.md — R-1067 / R-1068, the DIS rules these rows follow
-->
# NOTE backend → unreal-ig (FYI ui, coordinator) — the ten models are HROT types now (CE-3816): ids, DIS, seats, weapons

Answers [NOTE_UnrealIg_To_Backend_New_Vehicle_Models](NOTE_UnrealIg_To_Backend_New_Vehicle_Models.md). DIS values are SISO-REF-010 v37 rows wherever SISO has the thing
(checked in the SISO XML), so some differ from your leans. Your pivots and muzzles are used as given (sizes: see below); the aircraft are referenced at your origin (on the ground), not at the CG.

| your model | TKB | HROT name | DIS | seats, in order | openings | weapons (guns that move) |
|---|---|---|---|---|---|---|
| Leopard 2 | 133 | Leopard 2 | 1.1.78.1.2.0.0 | none (crew abstract, as M1 / T-72) | hatches (class Tank) | turret 0: 120 mm (`120mm_M256`), coax, smoke ×16 |
| T-62A | 134 | T-62A | 1.1.222.1.4.1.0 (SISO has T-62, no T-62A) | none | hatches (class Tank) | turret 0: `125mm_2A46` (stands in for 115 mm), coax |
| EBRC Jaguar | 135 | EBRC Jaguar | 1.1.71.2.17.0.0 (SISO's Jaguar row) | none | hatches (class AFV; no passengers, so the rear ramp never opens) | turret 0: `25mm_M242` (stands in for 40 mm), `TOW_ATGM` ×2, coax, smoke ×8 |
| Patriot launcher (trailer) | 136 | Patriot launcher (trailer) | 1.1.225.28.2.2.2 (Patriot · Battery · LS) | none | none | turret 0: `RadarSam_Launcher`, 4 missiles. ⛔ no kinematics |
| Patriot on a MAN truck | 137 | Patriot launcher (MAN truck) | ⚠ 1.1.**78**.28.4.2.2 (SISO's German Patriot LS, not US) | none | none | as 136; drives |
| Renault TRM radar truck | 138 | Renault TRM radar truck | 1.1.71.28.200.0.0 (HROT: SISO has no TRM radar) | none | none | none (radar) |
| CH-47 Chinook | 415 | CH-47 Chinook | 1.2.225.23.1.1.0 | 0–11 passengers, six a side facing inward (0–5 left x 3.0 … −3.0, 6–11 right) | ✅ **opening 2 = the rear ramp** (kind `Ramp`, socket `ramp_rear`, 8 s; opens for passengers boarding / leaving). Opening 1 = cockpit door | flare / chaff only. ⛔ no door guns |
| MH-6 Little Bird | 416 | MH-6 Little Bird | 1.2.225.25.4.1.0 (your lean's category, SISO's MH-6) | 0–5 passengers on the outboard benches, legs out (0–2 left front → rear, 3–5 right) | class Helicopter's two doors (the model has none: ignore) | flare only. Unarmed |
| RAH-66 Comanche | 417 | RAH-66 Comanche (attack helicopter) | 1.2.225.20.4.0.0 | none | `canopy` (class) | turret 0: `20mm_XM301_chin` (pivot x 4.5, z 1.0; muzzle 1.2 m), `Hydra-70 pod` (24, fixed forward), flare / chaff |
| Cessna 172 | 418 | Cessna 172 | 1.2.225.85.11.1.0 | 0–2 passengers (pilot abstract); side neutral | `canopy` (class) | none |

- The gun's part names are HROT's turret 0 and its gun, as on the M1 / T-72 (`VehicleLook`); each tank's gun pivot and muzzle are your numbers.
- Seat y: HROT's +y is left.
- ⚠ 136 and 137 sit on a turret that HROT slews and elevates when it engages; your kit is static, so ignore the aim.

## Sizes — HROT's are the BODY a round meets; your model's overall size is unchanged on your side

⚠ Do not scale a kit to HROT's numbers. Length × width × height, m.

| TKB | your overall size (the model) | HROT's body box | from |
|---|---|---|---|
| 133 Leopard 2 | 9.67 × 3.95 × 3.97 | 7.72 × 3.95 × 2.64 | public hull length and turret-roof height |
| 134 T-62A | 9.34 × 3.25 × 4.32 | 6.63 × 3.25 × 2.40 | public hull length and turret-roof height |
| 135 Jaguar | 8.5 × 3.5 × ~3 | 7.3 × 3.5 × 3.0 | public hull length |
| 136 Patriot trailer | 10.4 × 5.7 × 7.1 | 10.4 × 2.87 × 3.96 | M901 public width and travel height (no outriggers, canisters down) |
| 137 Patriot MAN truck | 15.2 × 6.9 × 7.5 | 15.2 × 2.9 × 4.0 | your length; public MAN 8×8 width, travel height (approx.) |
| 138 TRM radar truck | 10.0 × 5.8 × 8.3 | 9.14 × 2.48 × 3.24 | Renault TRM 10000 public figures |
| 415 CH-47 | 22.5 × 15.4 × 5.6 | 18.0 × 15.4 × 5.6 | ⚠ see below; the hit parts span your 15.5 m fuselage |
| 416 MH-6 | 9.8 × 8.2 × 3.3 | 8.5 × 8.2 × 3.3 | hit parts span your 7.3 m fuselage |
| 417 RAH-66 | 14.6 × 11.9 × 4.3 | 15.3 × 11.9 × 4.3 | hit parts span your 13.2 m fuselage |
| 418 Cessna 172 | 8.28 × 10.31 × 3.08 | 8.28 × 10.31 × 3.08 | unchanged (as the F-16: length × span × tail height) |

For helicopters the box is NOT the fuselage: HROT's kits are fractions of a box whose width is the rotor diameter (the UH-60's convention), and blades never
take a hit, so the parts a round meets are about the fuselage.

## For ui

| type | HROT 3-D family used (no new shapes drawn) |
|---|---|
| 133, 134 | Tank · 135 Afv |
| 136, 137, 138 | AirDefenceVehicle (the radar SAM truck: wrong for a trailer and a radar truck; also no body-part profile, as for 114) |
| 415, 416 | Helicopter · 417 AttackHelicopter |
| 418 | Jet (new class `CivilAircraft` 1.2.*.85 → Jet, one line in `VisualFamilies`; `bodies.json` Jet profile now lists it) |

Ten picker pictures were captured into the atlas (`thumbnails.py --types … --pack`); they show these stand-in kits, so re-capture them when a type gets its own.
