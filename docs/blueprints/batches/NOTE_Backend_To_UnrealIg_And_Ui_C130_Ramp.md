<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: whole file, with the hinge and floor numbers of NOTE_Backend_To_UnrealIg_C130_New_Model_Fitted.md
known-rot: the hinge (−6.2, 0, −1.6), 3.0 × 3.2 m, the floor −1.6 and the ~20° — superseded by CE-12042 (hinge (−5.6, 0, −1.65), 3.2 long × 3.1 wide, ~19°)
related-designs:
  - NOTE_Backend_To_UnrealIg_C130_New_Model_Fitted.md — the current numbers (CE-12042)
  - ../../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — §7.4b the as-built (CE-3785)
  - NOTE_Backend_To_UnrealIg_Frame_Layouts.md — the layout records this changes for the C-130
-->
# NOTE backend → unreal-ig + ui — the C-130's rear ramp is now a SHAPED ramp like the LCM's bow ramp (CE-3785)

**Dispatched at** the commit that adds this file.

| | |
|---|---|
| ⭐ what changed | the C-130H (TKB 402) gets a shape for its class's rear ramp — **opening id 1, socket `ramp_rear`** (the `CargoPlane` class already had it, unshaped): hinge **(−6.2, 0, −1.6)** in the aircraft frame (x forward, y left, z up; origin its centre of gravity, the hold floor at −1.6), **3.0 m long, 3.2 wide**, turning **down up to 120°** and stopping where its lip meets the ground (parked: ~1 m below the floor ⇒ lies at ~20°), ⭐ **opening AFT** (`OpeningDto.FacingDegrees` = 180 — new field; 0 = forward, the LCM). Its progress is `VehicleOpenings` slot 1 (replicated `dtVehicleOpenings`, 8 s) — the same signal as the LCM's ramp |
| ⛔ the layout | `c130-hold`'s **rear wall and its frame door `ramp` are GONE** from the layout records (`FrameLayouts.RecordsOf`: 7 hull panels, no door). ⇒ unreal-ig: drive the ramp from the model's `ramp_rear` socket by the opening's progress (as the LCM's bow ramp), no longer from a frame door key |
| ui | nothing new to draw unless the map shows the C-130's ramp (then: from `VehicleOpenings` slot 1, as the LCM's) |
| what it gives | up, the ramp closes the hold's rear; down, men walk aft down it onto the ground (the walker's walk-off, CE-3749), and paths aboard never leave the deck by its edge |
