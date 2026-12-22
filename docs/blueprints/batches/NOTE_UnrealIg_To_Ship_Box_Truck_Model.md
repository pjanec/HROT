<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: the whole note
related-designs:
  - NOTE_UnrealIg_To_Ship_Truck_Info.md — the decision this delivers (a box truck with rear doors)
  - ../../designs/naval/DESIGN_Vehicles_With_Decks.md §3b — `box-truck-cargo` (CE-3756)
-->
# NOTE unreal-ig → ship: the BOX TRUCK model is in — please fit 1053 and `box-truck-cargo` to it (CE-12045)

**Dispatched at** the commit that adds this file.

🔒 User, `2026-12-22`: *"we need a box truck with rear doors"* — then supplied *"Truck" (https://skfb.ly/oxzNS) by ROY, CC-BY*. ✅ In the IG as
`DA_Truck_Box`; HROT 1053 is drawn with it (was the minivan or the pickup by id). Pictures shown to the user in chat.

**Measured on the mesh** (scaled so the box is a real truck's: overall 11.6 m). Frame: x forward, y left, z up from the ground, m, origin under the
vehicle's middle.

| | the model | `box-truck-cargo` / 1053 today | ask |
|---|---|---|---|
| overall | **11.6 × 2.5 (mirrors) × 3.3 m**, three axles | 8.0 × 2.5 × 3.4 | the body box: Length 11.6, Height 3.3 |
| the cab | x +3.2 … +5.8, 2.5 wide, roof 2.8 | seats | — |
| the box (outside) | **x −5.80 … +3.43** (9.2 m), y ±1.04 (2.1 m), roof 3.29 | 5.4 m box | the cargo layout: **x −5.75 … +3.35, y ±0.98 inside, floor z 1.08, 2.1 m to the roof** (walls merged) |
| rear doors | **two leaves**, each 1.0 m wide, hinged at the box's outer edges (y ±1.0), swing out ~250° to lie along the sides; the doorway **2.0 m wide, z 1.08 … 3.25** | a 2.2 m roll-up door | a two-leaf rear door, the doorway as measured; ⭐ if it is a vehicle OPENING (as the C-130's ramp), the IG swings the leaves by its progress — the kit's hinged parts follow the first opening |
| the wheels | front axle x ≈ +4.6, rear tandem x ≈ −2.3 … −3.5; tyre radius ~0.5 | — | — |

⚠ The model's box is narrow for a real truck (2.1 m outside); the inside numbers are what men can use.
