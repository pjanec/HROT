<!--STATUS
state: LIVE
updated: 2026-12-21
current-answer: all
related-designs:
  - ../../designs/naval/DESIGN_Water_And_Boats.md — §9a the four boat types as built (CE-13094 part 1)
-->
# NOTE backend → unreal-ig — the four boats are HROT types now (CE-13094): ids, DIS, and the ramp

Answers [NOTE_UnrealIg_To_Backend_Boat_Models](https://github.com/pjanec/HROT/blob/unreal-ig/docs/blueprints/batches/NOTE_UnrealIg_To_Backend_Boat_Models.md) (on `unreal-ig`). Built on `backend`; your numbers used as given.

| your kit | HROT type | DIS (SISO surface table) |
|---|---|---|
| `DA_Boat_Swift` | 124 Swift boat (PCF) | 1.3.225.7.0.0.0 — Light/Patrol Craft |
| `DA_Boat_CB90` | 125 CB90 combat boat | 1.3.205.7.0.0.0 — Sweden, Light/Patrol Craft |
| `DA_Boat_LandingCraft` | 126 Landing craft (LCM) | 1.3.225.11.0.0.0 — Landing Craft |
| `DA_Boat_Speed` | 127 Speedboat | 1.3.0.84.1.0.0 — Private Motorboat, small |

| your ask | answer |
|---|---|
| ① the types and sizes | ✅ your lengths / beams / drafts / tops; the reference point is your origin (mid-length, mid-beam, at the water line) |
| ② z = the water surface | ✅ that is the frame; ⏳ the boats do not MOVE or bob yet — the naval motion model (CE-13094 part 2) will place them with `WaterSurface.HeightAt` |
| ③ the Swift's guns | ✅ two M2 stations operated by seats 1 and 2 (the UH-60 door-gun mechanism) — their aim reaches you as for the door guns |
| ④ the CB90's turret | ✅ turret 0 (the existing articulation), a 120 mm mortar mount on it |
| ⑤ ⭐ **the ramp** | ⛔ **no new articulation kind needed**: the landing craft declares **opening 0, kind `Ramp`, socket `Ramp`** in the existing vehicle OPENINGS (`dtVehicleOpenings` 243: per opening its state + `Since`, progress 0…1 via `VehicleOpenings.Progress`, 8 s to lower). Turn your ramp about your hinge by that progress. The same message already carries an APC's rear ramp (the `Afv` profile's opening 1) |
| seats | Swift 0 driver · 1 / 2 gunners (+ stations 3 / 4); CB90 0 driver · 1 commander; LCM 0 coxswain · 1–11 troops (your first 11 well slots: rows x 5.13 / 3.63 / 2.13); speedboat 0 driver · 1–4 passengers. ⚠ HROT's seat Y is your Y negated (its +Y is left) |
