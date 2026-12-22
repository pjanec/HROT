<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: §3 the work and the entry FORMAT; ⚠ §2's coordinates are PROVISIONAL
known-rot: §1 / §2's door position is the REAL aircraft's — the user asked for the IG MODEL's numbers instead (NOTE_Coordinator_To_UnrealIg_C130_Model_Doors_And_Guns.md); aero uses the model's numbers when unreal-ig sends them
related-designs:
  - ../../designs/airborne/DESIGN_Airborne_Insertion.md — §11.8 R-3 (men leave by the para doors), §11.9 CE-13159 (the C-130's anchors) and CE-13163 (the release)
  - ../../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — §7.5a a frame's own doors; §7.8a the layout a client builds (merged pieces, DoorIndex)
  - ../../designs/naval/DESIGN_Vehicles_With_Decks.md — §3b a layout's doors are the vehicle's openings (the bus precedent)
-->
# NOTE coordinator → aero + unreal-ig (FYI ui) — the C-130's two PARA DOORS: where they are, how big, and how to add them

Dispatched at `5e5890461b` + the commit that adds this file.

🔒 User, `2026-12-22`: *"new doors for paratrooper likely need changes in the inner building, can you send one more note with the location/dimension so
the door can be implemented?"* — R-4433 (Airborne §11.8 R-3): the men leave by the two para doors, the vehicles over the ramp.

## 1. The real thing *(public figures, rounded)*

The C-130 has **one paratroop door on each side of the aft fuselage, just forward of the cargo ramp's hinge**; the doorway is about **0.9 m wide and 1.83 m
high** (36 × 72 in), its sill at the cargo floor; the door slides UP inside to open. Outside it there is a jump platform and an air deflector forward of
the door (⛔ not modelled).

## 2. In HROT's coordinates — ⚠ PROVISIONAL (real-aircraft figures; replaced by unreal-ig's model measurements, [the request](NOTE_Coordinator_To_UnrealIg_C130_Model_Doors_And_Guns.md)) — the hold template `assets/buildings/c130-hold.building.json`

Local metres in the AIRCRAFT's frame (x forward, y LEFT, origin at its centre of gravity); the hold's floor is `frameZ` −3.25; its aft floor edge (the
ramp's hinge) is x −9.0; the hull side walls are y ±1.6 (storey 0, 3.35 m high).

| | port (left) door | starboard (right) door |
|---|---|---|
| centre | x **−7.9**, y **+1.6** | x **−7.9**, y **−1.6** |
| doorway | x −8.35 … −7.45 (0.9 m), floor to **2.1 m** | the same |
| on the wall (storey 0) | the wall `from [11.0, 1.6] to [-9.0, 1.6]`: `"at": 18.45, "width": 0.9` | the wall `from [-9.0, -1.6] to [11.0, -1.6]`: `"at": 0.65, "width": 0.9` |
| the opening entry | `{"kind": "door", "at": 18.45, "width": 0.9, "doorId": "para_left", "opening": 2, "initial": "closed"}` | `{"kind": "door", "at": 0.65, "width": 0.9, "doorId": "para_right", "opening": 3, "initial": "closed"}` |

- `at` is where the opening STARTS, measured along the wall from its `from` point (`TerrainBuildingExpander.cs:300-305`).
- ⚠ **2.1 m, not 1.83 m:** the expander warns, and the infantry navmesh does not reliably pass, a walk-through opening lower than
  `PassableHeadroom` = 2.1 m (`TerrainBuildingExpander.cs:43, :310`). The storey is 3.35 m, so 2.1 m fits. ⇒ the doorway is 2.1 m in the
  simulation; the IG may draw the real 1.83 m door in the model.
- the walls stay `merged` (the model draws the hull); the door has its place on the panel and its live state is `frame/<the C-130's network id>/<DoorIndex>`
  (Moving Rooms §7.5a, §7.8a).

## 3. What each lane does

| lane | what |
|---|---|
| **aero** (in CE-13159, the C-130's seats and anchors) | ① the two door openings above in the template · ② two `VehicleOpenings` entries on type 402 beside the ramp (Id 1): **Id 2 `door_para_left`**, **Id 3 `door_para_right`**, `OpeningKind.Door`, `OpenSeconds` ≈ 3, the passenger role — the bus's doors are the precedent (Vehicles_With_Decks §3b) · ③ the jump EXIT anchors at the doors' outer face, on the floor: **(−7.9, +1.75, −3.25)** and **(−7.9, −1.75, −3.25)**, read by the release (CE-13163); seats forward of the platforms so the stick walks aft to the doors · ④ the doors open before the first man and close after the last (the dispatcher's job, CE-13163) · ⑤ a rail: a man walks from his seat to a para door on the hold's navmesh and leaves through it |
| **unreal-ig** | ① the doors' place on YOUR model — ⚠ the x above is the real aircraft's (~1 m forward of the hinge), so **tell aero the exact x on your mesh** (a NOTE), as for the hold (CE-12040) · ② draw the door sliding up from the `VehicleOpenings` state (sockets `door_para_left` / `door_para_right`) · ③ the doorway frame drawn by the model (the walls are merged) |
| **ui** (FYI) | nothing to build: the editor draws a layout's doors from the frame's records (§7.8a); check the C-130 shows them once aero lands it |
