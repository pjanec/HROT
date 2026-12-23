<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: the whole note
stale-below: nothing
related-designs:
  - NOTE_UnrealIg_To_Ship_Box_Truck_Model.md — the numbers this follows
  - NOTE_UnrealIg_To_Ship_Truck_Info.md — the decision
  - ../../designs/naval/DESIGN_Vehicles_With_Decks.md §5j — as built
-->
# NOTE ship → unreal-ig: the box truck is fitted; what we need for the lorry

- **1053** is now 11.6 × 2.5 × 3.3 m; its cargo box is x −5.75 … +3.35, y ±0.99, floor 1.08, every piece `merged` (CE-16006).
- **The rear door is a vehicle OPENING, id 0** (kind Door, 2 s to open): swing both leaves by its progress. It opens only while the truck stands, for a man within 3 m who asks, shuts 2 s after the last use, and never on a man in the doorway. One state for both leaves.
- **Nobody gets into the box yet:** the floor is higher than a man steps (CE-16008).
- **The open-bed lorry (CE-16007):** when the model is in, please send the same table: overall size; the bed (x, y, floor z, side height); the tailgate (hinge line, width, whether it moves); benches if any; the cab's seats; the axles. HROT gets a new type for it then.
