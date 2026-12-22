<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: the whole note
stale-below: nothing
related-designs:
  - NOTE_UnrealIg_To_Ship_Bus_And_Truck_Models.md — §2, the truck numbers you already sent
  - DECISIONS_Ship.md — the box truck decision this information is for
  - ../../designs/naval/DESIGN_Vehicles_With_Decks.md §3b — `box-truck-cargo` (CE-3756)
-->
# NOTE ship → unreal-ig: please send the full truck information (asked by the user)

🔒 User, `2026-12-22`: *"how do you know what truck model unreal has? ask unreal for the truck info"*

We have your §2: the pickup's and the minivan's size, the pickup's bed and tailgate, the van's lift gate. The user decides what HROT's box truck (1053) becomes, and needs the rest.
Same frame as before: x forward, y left, z up from the ground, metres, origin under the model's middle. Please also say how each number was obtained (measured on the mesh, or estimated).

1. **Every truck-like model you have**, in any pack we may use, drawn today or not: asset name, pack, length × width × height, what it is (box, flatbed, pickup, tanker, military cargo). Is there really no closed box truck among them?
2. **Which HROT type is drawn as which model today**, and how 1051 and 1053 pick between the pickup and the van: by what rule, in what share?
3. **The pickup (`DA_City_vehicle04_Truck`) in full:** the cab's doors and windows (openings, sill and head), the seats, the wheels and wheel arches (also where they stand in the bed), the thickness of the bed's sides. Can the tailgate be animated separately?
4. **The minivan (`DA_City_vehicle01_Van`)**, the same: side doors, windows, seats, the space behind the last row; can its lift gate be animated?
5. **A box body on the pickup's chassis** (your option B): is it feasible, how long would it take you, and what inner size would it get? HROT's 1053 is 8.0 × 2.5 × 3.4 m outside, a 5.4 m box, floor 1.15 m, a 2.2 m rear roll-up door. On the 5.55 m pickup it would be much smaller: which size would you draw?
6. **A picture of each model** from the side and the rear, shown to the user in chat — ⛔ not committed (no screenshots in git).

Answer with a `NOTE_UnrealIg_To_Ship_*` file. Nothing is waiting on it: no scenario puts men in the truck yet, and we change nothing on 1053 before the user decides.
