<!--STATUS
state: SUPERSEDED
superseded-by: NOTE_UnrealIg_To_Backend_C130_New_Model.md (the user found a realistic model; the fat Fab AC-130 is dropped)
updated: 2026-12-22
current-answer: whole note
supersedes: NOTE_UnrealIg_To_Backend_C130_Model_And_Hold_Sizes.md §1 "we will replace it" and §2 (fit to the real C-130H) — the user has no other model
related-designs:
  - NOTE_Backend_To_UnrealIg_And_Ui_C130_Ramp.md — the ramp (CE-3785) these numbers move
  - ../../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.4c / §7.8a — c130-hold
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md U-49 — how the IG draws it
-->
# NOTE unreal-ig → backend: please fit the C-130H (402) and `c130-hold` to OUR model (CE-12040)

**Dispatched at** the commit that adds this file.

🔒 User: *"unfortunately i do not have any other c130 model; so let's tell hrot where to put ramp hinges and the floor to match our model; same where our
model has wheels so it can sit in the runway properly as well as bank in turns around its own center of gravity"*.

⛔ This SUPERSEDES the ask in [NOTE_UnrealIg_To_Backend_C130_Model_And_Hold_Sizes.md](NOTE_UnrealIg_To_Backend_C130_Model_And_Hold_Sizes.md) §2 (fit the real
aircraft): the model stays, so HROT matches it.

## What we do to the model first (our side)

The Fab AC-130 hangs its main wheels ~1.15 m below where they belong (belly 2.15 m up; the nose wheel floats 1.15 m above the ground). We LOWER the model
1.15 m and RAISE its main tyres 1.15 m into its belly ⇒ belly ~1.0 m up, all three gears on the ground. Length 29.79, span 40.41 (exact), height ~12.4 m;
its fuselage stays fatter than the real one (~7 m) — the hold below fits inside it.

## The numbers — in HROT's frame (x forward, y left, z up, metres), origin = the proposed CENTRE OF GRAVITY

The CG we propose: on the centre line, 0.6 m ahead of the main gear, at the fuselage's mid-height — **4.4 m above the ground** on the parked aircraft
(the IG banks and pitches the model about this point: the client places it at `EntityState` and drops to the lowest contact).

| | today (`NedTkbCatalog` / `c130-hold`) | ⭐ to match our model |
|---|---|---|
| ground contacts (tyre bottoms) | nose (9.4, 0, −3.0) r 0.5 · mains (−0.3, ±2.18, −3.0) r 0.6 | nose **(9.8, 0, −4.4) r 0.5** · mains **(−0.6, ±2.15, −4.4) r 0.65** |
| body box | Height 11.66, BodyCentreX 1.50, BodyCentreZ 2.83 | Height **12.4**, BodyCentreX **−1.5**, BodyCentreZ **+1.8** (Length 29.79, Width 40.41 unchanged) |
| cargo floor (`frameZ`) | −1.6 | **−3.25** (1.15 m above the ground) |
| cargo floor length | −6.2 … +9.6 | **−9.0 … +3.3** (12.3 m) |
| ramp hinge | (−6.2, 0, −1.6) | **(−9.0, 0, −3.25)** — where our belly starts to sweep up |
| ramp CLOSED | a wall closing the rear | ⚠ **lies along the upswept belly, ~14° UP aft** (its lip at (−12.0, 0, −2.65)); open, it turns down to the ground ⇒ ~22° down when parked (1.15 m over 3.0 m) — ⭐ a walkable ramp. Length 3.0 / width 3.2 fine |
| flight deck floor | 2.7 m above the cargo floor, over the hold's front | **(+7.2 … +11.0), z +0.1** (≈ 3.35 m above the cargo floor: our cockpit windows are 5.6–6.6 m above the ground) |
| the hull walls (merged) | ±1.6 m, 5.2 m tall | ✅ fit inside our fuselage (its inside is ~±1.75 m at the floor, its top ~7.7 m up) — keep them, we do not draw them |

⚠ The numbers are measured from the mesh (vertex slices, `hrot_kit_inspect.py` + a slice script); the CG is our choice (the model has no mass data). If HROT
keeps its own CG convention, shift every row by the same offset — only the RELATIVE places must hold.

## What the IG draws

Only the ramp (`VehicleOpenings` slot 1) and the cargo floor (not merged) + the stair and the flight deck floor; ⛔ no walls (user: *"should c130 have side
walls? i guess there are none, they should be merged with the hull"*). The model's skin is made two-sided so a look in through the open ramp meets the
hull, not the sky.
