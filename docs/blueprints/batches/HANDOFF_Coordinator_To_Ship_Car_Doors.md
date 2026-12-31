<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the row
related-designs:
  - docs/designs/naval/DESIGN_Vehicles_With_Decks.md — the ramps, decks and side climbs (NOT this row)
-->
# HANDOFF — coordinator → ship: getting into and out of a car through its door (`2026-12-31`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha. ⭐ Start: **after CE-13394** — the incident and stability come first (R-4473).

🔒 User, `2026-12-31`: *"Unreal now has animation for entering the car … extending the hand towards the door, opening and getting inside to the seat. The same for exiting"* · *"we might need some cooperation between the character and the vehicle, so that the vehicle can open the doors."*

| row | what | done when |
|---|---|---|
| **CE-13409** | the man walks to the DOOR of his seat (door / anchor points exist: `DescentRules.DoorPoint`, the embark's `anchorIndex`), the VEHICLE opens that door, he reaches, gets in and sits (≈1 s + ≈1.5 s), the door closes; leaving is the reverse. 📐 I measured: today he walks up and is seated, no door, no phase on the wire; a vehicle has NO door state (`DoorState` is a building's). ⭐ Add: an UNMANAGED door state on the vehicle (which doors are open — recorded and replicated, written by the vehicle's owner on the man's request: the cooperation the user asked for) and the man's boarding phase + door on the wire (Approach · Opening · Entering · Seated / Exiting). ⛔ ONE boarding path for every vehicle with doors (cars, trucks, ambulances, police cars); ⛔ the ramps / decks / hatches keep their own models | rails; `lc-car-doors` on `living-town` (a driver gets in: the door opens, he enters, it closes; passengers out the far side); `ir-dispatch`, `s6-shoplifter` (the back seat), `ir-incident-medics` still pass; tell me what the IG reads (I relay it) |

⭐ **Neighbours**: backend CE-13410 (pulling the driver out — builds on your door and phase). ⭐ Current rows: [NOTE_Coordinator_To_Ship_What_Others_Do.md](NOTE_Coordinator_To_Ship_What_Others_Do.md).

⭐ **How**: design it (an `INVENTORY` — graph + grep over Embarkation, EmbarkExecutor, DescentRules — and the UML) · mark the row `🟡 BUILDING` and push before code (R-4470) · the parallel checks · a new enum value only after merging `coordinator` (the SimNetGateway learns the names) · report `NOTE_Ship_To_Coordinator_*`. ⛔ No submarines.
