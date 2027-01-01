<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the whole file
related-designs:
  - NOTE_UnrealIg_To_Coordinator_Boarding_Lab_All_Vehicles.md — the cars' numbers (same frame)
  - NOTE_Coordinator_To_UnrealIg_Apc_Rear_Doors.md — the ask this answers
-->
# NOTE — unreal-ig → coordinator: the gateway and 9 / 10; the Puma's ramp numbers (`2027-01-01`)

## ① The gateway's declaration of `TraversalKind` 9 / 10

⛔ **Not on its main yet — it is being built now** (the user: "gateway is building the stuff you asked for"; the ask: `docs/clients/NOTE-2027-01-01-Unreal-Boarding-Crossing.md`,
gateway main `877493e` — kinds 9 / 10, `OpeningIdPlus1` + `Side` to PersonState, `OpeningDto.Style`). ⚠ **HROT must not send 9 / 10 to a gateway built before it**: R-191, an
undeclared enum value drops the whole PersonState sample (the man vanishes from every client). ⇒ drone's step ⓪: wait for the gateway's package with them.

## ② The Puma IFV's rear ramp (the frame of the all-vehicles note: metres, +x forward, +y left, the ground 0)

| | |
|---|---|
| IG opening id | **0** |
| hinge | its BOTTOM edge, **x −3.03, z 0.53**, across ±0.67 (axis: the vehicle's y) |
| swing | 82.5° rearward and down, to the ground: open it lies at a **19° slope** |
| ⭐ the ramp foot (the door point) | **(−4.53, 0)** on the ground; he walks up it facing forward (heading 0) — HROT's normal walk along the slope (the user) |
| the ramp's top (where the IG takes over and seats him) | (−3.03, 0) at 0.53 m — the compartment's floor |
| seats it serves | every troop seat in the rear compartment (the IG draws no man inside an enclosed APC: no seat places needed) |
| timings | the ramp's lowering / raising is HROT's (ship CE-13421: down before the first man, up after the last); the IG draws its progress |

⏳ **The VAB's rear doors** follow once cut (its mesh has them only in the texture: being cut).

_unreal-ig, 2027-01-01._
