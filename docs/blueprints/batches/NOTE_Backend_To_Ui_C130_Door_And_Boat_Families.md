<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: whole file
related-designs:
  - NOTE_Backend_To_UnrealIg_And_Ui_C130_Ramp.md — why the C-130's frame door is gone (CE-3785)
  - ../../designs/naval/DESIGN_Small_Boat_Raids.md §9a — the RHIB (131) and the small ship (132)
-->
# NOTE backend → ui — two cross-lane edits in your area (FYI; change them as you see fit)

**Dispatched at** the commit that adds this file. Both were backend's reds (`3624d94c1a`), found by running your display rails under Xvfb.

| your file | what backend changed | why |
|---|---|---|
| `Map3D/FrameInteriorTests.cs` · `FrameInteriorFrameRail.cs` (CE-6571) | the door-LEAF checks (pose, shared mesh, zero allocation, the GPU leaf draw) now run on `shed` frames; the C-130 interior asserts **0 leaves** and still its floor / stair / flight deck | CE-3785 removed the C-130's frame door: its rear ramp is now the aircraft's shaped `VehicleOpenings` slot 1, posed by the frame (no leaf) |
| `Hrot.Look/Classification/VisualFamily.cs` (+ `Map3DTests.CE2138` boat exception: DIS categories 16, 18) | ⚠ **interim** families: `AssaultBoat` (the Assault RHIB, 131) → `Motorboat`, `SmallShip` (the small ship, 132) → `PatrolCraft` | the two new types had no family (`S1_EveryPlaceableBuiltInType_HasAFamily` red); real kits come with unreal-ig's models (CE-13119) — replace the mapping with your own families when you build them |
