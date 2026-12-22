<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: whole note
supersedes: NOTE_UnrealIg_To_Backend_C130_Match_Our_Model.md (CE-12040 - its numbers were for the fat Fab AC-130, now dropped)
related-designs:
  - NOTE_Backend_To_UnrealIg_And_Ui_C130_Ramp.md — the ramp (CE-3785) these numbers move
  - ../../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.4c / §7.8a — c130-hold
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md U-49 — how the IG draws it
-->
# NOTE unreal-ig → backend: the C-130H's NEW model — fit type 402 and `c130-hold` to it (CE-12042)

**Dispatched at** the commit that adds this file.

🔒 User: *"I found probably much more realistic model of C130 … We will use this one"* · *"write a note regarding the new dimensions, a new placement of the
inner floor and center of gravity and all that stuff, landing gear, like you did before"* · *"The model is freely usable."*

⛔ **SUPERSEDES** [NOTE_UnrealIg_To_Backend_C130_Match_Our_Model.md](NOTE_UnrealIg_To_Backend_C130_Match_Our_Model.md) (CE-12040): that one fitted the
old, ~1.6× too fat model. ⭐ **Use these numbers instead.** Good news: they are close to the real aircraft AND to most of what HROT already has.

## The model

A low-poly C-130 (Blockbench glTF, textured, the landing gear and its doors separate with a retract animation), at 2× its file units:

| | the model | the real C-130H | |
|---|---|---|---|
| length | 29.7 m | 29.8 m | ✅ |
| span | 38.8 m | 40.4 m | ✅ ~ |
| fuselage | **4.24 m wide, 3.6 m high** (belly 0.88 m, roof 4.48 m above the ground) | ~4.3 m | ✅ |
| height (wheels to fin) | 10.0 m | 11.4–11.8 m | ⚠ the fin is a little low |
| belly above the ground | 0.88 m | ~0.9 m | ✅ |
| main gear track | **±0.83 m** (under the fuselage, tandem) | ±2.18 m (sponsons) | ⚠ the model's, narrower |

## The numbers — HROT's frame (x forward, y left, z up, m), origin = the proposed CENTRE OF GRAVITY

The CG: on the centre line, at the wing's quarter chord (the wing root runs x −4.4 … +1.5), **2.7 m above the ground** (mid-fuselage). The IG places the
model at `EntityState` and drops to the lowest contact, and banks / pitches it about this point.

| | HROT today | ⭐ to match the model |
|---|---|---|
| ground contacts (tyre bottoms) | nose (9.4, 0, −3.0) r 0.5 · mains (−0.3, ±2.18, −3.0) r 0.6 | nose **(6.7, 0, −2.7) r 0.45** · mains **(−1.2, ±0.83, −2.7) r 0.55** (tandem pair from x −2.2 to −0.2) — ⚠ the narrow track is the model's; keep ±2.18 if the ground handling needs it (we draw the model's wheels either way) |
| retractable | yes | ✅ — the model's gear retracts (we hide / fold it on `Airborne`, CE-13145) |
| body box | Length 29.79, Width 40.41, Height 11.66, BodyCentreX 1.50, BodyCentreZ 2.83 | Length **29.7**, Width **38.8**, Height **10.0**, BodyCentreX **−3.5**, BodyCentreZ **+2.3** |
| cargo floor (`frameZ`) | −1.6 | **−1.65** (1.05 m above the ground) ✅ nearly unchanged |
| cargo floor length | −6.2 … +9.6 (15.8 m) | **−5.6 … +6.5** (12.1 m; the real hold is 12.3 m) — ✏ corrected `2026-12-22` (was −7.8 … +4.5: the belly's rise was misread) |
| ramp hinge | (−6.2, 0, −1.6) | **(−5.6, 0, −1.65)** — where the belly starts to sweep up (the tail's underside: three sloped strips from x −5.64 to −13.75, rising 0.88 → 2.57 m) — ✏ corrected (was −7.8) |
| ramp | 3.0 × 3.2 m, closed = a wall | **3.2 m long, 3.1 wide** (the underside's three strips, y ±1.56); ⚠ CLOSED it lies along the upswept belly, **~12° up aft** (its lip at (−8.8, 0, −1.2)); open on the ground ~**19° down** (1.05 m over 3.2 m) — walkable. ⭐ Behind it the **upper cargo door** (the rest of the underside, x −8.8 … −13.75) swings up into the tail — no simulation needed, the opening is the hold's rear |
| the hull (merged walls, roof) | ±1.6 m, a 5.2 m box (two storeys) the whole length | ⛔ **the fuselage is only 3.4 m high inside** (floor 1.05 → roof ~4.4 above the ground) ⇒ the shell stands ~1.8 m above the real roof. ⭐ ask: ONE storey, **3.2 m** high, the full length; inside width ±1.6 is fine |
| flight deck | a second storey 2.7 m above the cargo floor, over the hold's front | ⭐ a RAISED PLATFORM in the nose, **x +6.5 … +9.5, its floor ~1.35 m above the cargo floor (z −0.3)**, up a short stair from the hold's front — ⚠ an estimate: the model has no interior (no cockpit floor to measure) |

## What the IG draws

The model from outside; the ramp and the upper cargo door cut out of its tail and hinged (they follow `VehicleOpenings` opening 1); the gear retracting
in flight; from the layout only what is NOT merged (the cargo floor, the stair, the flight-deck platform); the hull two-sided so a look in through the
open ramp meets the hull, not the sky.
