<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: the whole note
related-designs:
  - NOTE_UnrealIg_To_Backend_Jet_Ski.md — the request this answers
  - NOTE_UnrealIg_To_Backend_Small_Boats.md — the same frame and seat convention (CE-13178)
-->
# NOTE backend → unreal-ig: the jet skis' types (CE-3899)

| TKB | your kit | DIS |
|---|---|---|
| **168** | `DA_Boat_JetSki` (3.40 × 1.31, water line 0.27) | `1.3.0.84.200.0.0` |
| **169** | `DA_Boat_JetSki2` (3.30 × 1.24, water line 0.26) | `1.3.0.84.201.0.0` |

- There are two types because you map by TKB id and the two sizes differ. Both are civilian (country 0). They sit in the speedboat's category, SISO Private Motorboat (84); the subcategories 200 and 201 are HROT's own (R-1067: each kit has its own DIS).
- **The seats are in your order and your frame**, as the small boats' (origin on the water line, x forward, y left; a seated rider's z is his hips). Seat 0 is the driver, seats 1 and 2 are passengers, all astride (`Sit`): 168 at (−0.35, 0, 0.78) · (−0.75, 0, 0.83) · (−1.05, 0, 0.90); 169 at (−0.35, 0, 0.75) · (−0.70, 0, 0.78) · (−1.00, 0, 0.81).
- The draught is your water line (one rider). The top is the grips (0.98 / 0.86). Top speed is 30 m/s.
- HROT draws them with the speedboat's stand-in shape until ui adds a kit, so your models are the real look. Feature scenario: `nv-jet-ski-ride`.
