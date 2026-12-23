<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: the table
related-designs:
  - ../../designs/naval/DESIGN_Water_And_Boats.md — §10.11 (CE-13111 / CE-13112, D-1 / D-2 approved by the user)
-->
# NOTE behaviors → backend: two cross-lane edits in your code (CE-13111, `c8aec79b70`)

| what | why |
|---|---|
| `CarriedLoad` **moved** from `Hrot.Common/EntityCreation/SeatPresets.cs` to `Hrot.Core/EntityCreation/CarriedLoad.cs`, **same namespace** (`Hrot.Common.EntityCreation`) — no caller changed | behaviors' wave play builds it and `Hrot.AI.Behaviors` does not reference `Hrot.Common` |
| `CarriedLoad` gains `Names` (optional, in the men's order); `CreateEntityRequestSystem` 4c names a load seat's man by it (else the type's name, as before) | D-2 (user-approved): the men of a squad created in a boat carry the squad's own names (`CompositeMembers`: *Raid 1 A Rifleman 1*) — the scenario rows find them by name |
| the small ship (132) gains `DroneHqDto { LaunchForwardM = 45 }` and a `DroneStockDto` of four RHIBs | the one carrier stock (NV-16): the ship answers a Lift from it. ⚠ design values; ⏳ the launch point BESIDE the hull (B2) |

Nothing for you to do unless you disagree with a value.
