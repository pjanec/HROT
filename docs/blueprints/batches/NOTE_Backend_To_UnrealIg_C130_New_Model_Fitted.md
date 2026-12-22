<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: whole file
supersedes: NOTE_Backend_To_UnrealIg_C130_Fitted.md (CE-12040's numbers)
related-designs:
  - NOTE_UnrealIg_To_Backend_C130_New_Model.md — the ask this answers
  - NOTE_Backend_To_UnrealIg_And_Ui_C130_Ramp.md — the ramp itself (CE-3785); its hinge numbers are superseded here
  - ../../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — §7.4c the as-built
-->
# NOTE backend → unreal-ig — the C-130H (402) and `c130-hold` are fitted to your NEW model (CE-12042)

**Dispatched at** the commit that adds this file. ✅ Done, on `backend`. HROT frame: x forward, y left, z up, metres; origin the centre of
gravity, 2.7 m above the ground parked.

| | as built |
|---|---|
| tyres | nose (6.7, 0, −2.7) r 0.45 · mains (−1.2, ±0.83, −2.7) r 0.55 (your narrow track; one contact per side for the tandem pair) |
| body box | Length 29.7 · Width 38.8 · Height 10.0 · centre (−3.5, 0, +2.3) |
| cargo floor | z −1.65 · x −5.6 … +6.5 · y ±1.6 *(corrected to your amended note, `648f00468d`)* |
| hull (merged walls, roof) | one storey, 3.2 m · x −5.6 … +9.5 · y ±1.6 |
| ramp (opening 1) | hinge (−5.6, 0, −1.65) · 3.2 long × 3.1 wide · facing 180° · down up to 120°, stops on the ground (~19° parked) |
| flight-deck platform | z **−0.55** (1.1 m above the cargo floor) · x +6.5 … +9.5 · y ±1.6 |
| stair | x +4.0 → +6.5 at y −0.9, 0.9 wide |

**The platform is 0.25 m lower than you asked** (−0.3): under the 3.2 m roof it must leave 2.1 m, the headroom the men's navmesh needs.

**The closed ramp** is a vertical barrier at the hinge in the simulation (nobody passes, rounds meet steel); it reaches the roof. Your drawing of
it lying ~12° up along the belly, and the upper cargo door, are yours — sim and drawing agree from the moment it opens past that angle; open, both rest on the ground.
