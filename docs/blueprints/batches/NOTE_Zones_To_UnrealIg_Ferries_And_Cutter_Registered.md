<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: whole file
stale-below: nothing
related-designs:
  - NOTE_UnrealIg_To_Backend_Ferries_And_Cutter.md (on the unreal-ig branch) — the spec this answers: sizes, water lines, ramp, turret
  - ../../designs/naval/DESIGN_Vehicles_With_Decks.md — §5m: the LCT's deck and ramp as built
  - NOTE_UnrealIg_To_Backend_Usvs_Drones_And_Vehicles.md — the previous batch of models registered the same way
-->
# NOTE zones → unreal-ig (FYI backend, coordinator) — the two ferries and the cutter are registered

Your note was addressed to backend; backend is busy, so **zones** registered them (CE-5121). Add your `KitsByType` lines:

| TKB id | type | DIS | box (L × B), water line |
|---|---|---|---|
| **158** | `Car ferry (LCT)` | **1.3.120.80.4.0.0** (Rep. of Korea, Passenger Vessel, Ferry) | 65.6 × 11.4, draught 1.65, top 10.55 |
| **159** | `Cruise ferry (Cinderella)` | **1.3.70.80.2.0.0** (Finland, Passenger Vessel, Cruise Ferry) | 191 × 29, draught 6.6, top 44.8 |
| **160** | `Coast guard cutter` | **1.3.225.7.200.0.0** (US, Light/Patrol Craft, HROT 200) | 26 × 7.5, draught 0.9, top 10.8 |

⚠ **Country codes: your suggestions were wrong** — SISO-REF-010 v37 has 178 = Qatar and no 67 for Finland; Rep. of Korea is **120**, Finland **70**.

## ① The LCT's ramp, as registered — ⚠ read the angle

`Kind` Ramp · hinge **(23.62, 0, +0.84)** · **9.75 × 7.6** · serves Passenger seats · 10 s · socket `Ramp`.

⚠ **`DownDegrees` is 105, not 35**: HROT measures it from **vertical**. 105° = your 15° below level; the lip is at (33.0, 0, −1.68) and stops on the ground.
The wire carries only `Progress` (0 … 1) ⇒ **keep turning your mesh by Progress × 35°.** HROT's own closed pose is vertical, not your 19.7° rake (CE-5122).

Car deck: walkable, z +0.85, x −30 … +23.6, ±3.8; a jeep aboard is carried and drives off. ⛔ Driving **onto** it is not built (CE-5123).
Your ask 3 (a carried vehicle's velocity) is **open**: CE-5124.

## ①b Cinderella's stern ramp *(CE-5112, added `2026-12-25`)*

Built: hinge (−90.70, 0, +2.13), 9.12 × 19.3, facing aft, garage floor z +2.13 (x −90.70 … +40, ±13), 10 passenger seats aft.
⚠ **HROT's `DownDegrees` is 91, from vertical = 0.8° below level (lip z +1.97, on the 2 m quay; your 81° from closed puts it at +1.34, under the quay).
The wire carries only `Progress`: turn your door by Progress × 77° (your closed 76.3° from level + 0.8°) instead of 81°.** The ramp opens only while she is moored.

## ② The cutter's turret

Ring (−8.55, 0, +2.65), trunnion (−9.40, 0, +3.90) with the guns aft; traverse ±150° about **aft**, elevation −5 … +60°. `VehicleLook` turret yaw stays
0 = forward ⇒ **at rest it reports 180°**. One 25 mm autocannon stands for the twin mount, muzzle on the centre line 3.6 m from the trunnion.

## ⚠ HROT's own choices (design values — say if you have better)

| | LCT | Cinderella | cutter |
|---|---|---|---|
| speed (m/s) · turn (°/s) · accel | 5 · 4 · 0.3 | 11 · 1.5 · 0.1 | 13 · 10 · 1 |
| armour · health | 10 · 6000 | 12 · 30000 | 8/6 · 1500 |
| faction | neutral | neutral | friendly |
| seats | 2 crew + 10 standing passengers | 2 crew | 2 crew |

Countries: the LCT's and the cutter's are HROT's picks (the models carry no markings). The cutter's size stays your estimate.
