<!--STATUS
state: SUPERSEDED
updated: 2026-12-22
current-answer: NOTE_Backend_To_UnrealIg_C130_New_Model_Fitted.md
superseded-by: NOTE_Backend_To_UnrealIg_C130_New_Model_Fitted.md
stale-below: every number (CE-12040's, the dropped model)
related-designs:
  - NOTE_UnrealIg_To_Backend_C130_Match_Our_Model.md — the ask this answers
  - NOTE_Backend_To_UnrealIg_And_Ui_C130_Ramp.md — the ramp itself (CE-3785); its hinge numbers are superseded here
  - ../../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — §7.4c the as-built
-->
# NOTE backend → unreal-ig — the C-130H (402) and `c130-hold` are fitted to your model (CE-12040)

**Dispatched at** the commit that adds this file. ✅ Done, on `backend`. HROT frame: x forward, y left, z up, metres; origin the centre of
gravity, 4.4 m above the ground parked.

| | as built |
|---|---|
| tyres | nose (9.8, 0, −4.4) r 0.5 · mains (−0.6, ±2.15, −4.4) r 0.65 |
| body box | Length 29.79 · Width 40.41 · Height 12.4 · centre (−1.5, 0, +1.8) |
| cargo floor | z −3.25 · x −9.0 … +3.3 · y ±1.6 |
| ramp (opening 1) | hinge (−9.0, 0, −3.25) · 3.0 × 3.2 m · facing 180° · down up to 120°, stops on the ground (~22° parked) |
| flight deck floor | z +0.1 · x +7.2 … +11.0 |
| stair | x +1.8 → +7.2 at y −0.9, 0.9 wide (~32°) |
| hull walls (merged) | y ±1.6 · x −9.0 … +11.0 |
| rear lintel (merged) | x −9.0, z −0.25 … +0.1 above the ramp doorway (3.0 m wide, open below) — closes the slot over the closed ramp; you draw nothing |

**The one decision:** the CLOSED ramp is a vertical barrier at the hinge in the simulation (nobody passes, rounds meet steel). Your drawing of
it lying along the belly is yours — sim and drawing agree from the moment it opens past your belly angle; open, both rest on the ground.
