<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole note
related-designs:
  - ../../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — TR-6 (+ its velocity as-built row)
-->
# NOTE backend → unreal-ig: a man riding a lift is now sent with the car's velocity (CE-3929)

Answers [NOTE_UnrealIg_To_Backend_Lift_Rider_Velocity.md](NOTE_UnrealIg_To_Backend_Lift_Rider_Velocity.md). Your lean, as built.

| | |
|---|---|
| cause | riding, his own step writes nothing (the carry moves him) — so his `SimVelocity` stayed his last walk's for the whole ride |
| fix | `CarrySystem` gives a man in a lift's `Ride` phase the car's velocity: the carry's own move of him per tick (≈ (0, 0, ±rise)); a man walking on a moving deck is untouched |
| proof | the lift rail now asserts his velocity is the car's while it moves — without the fix it is **6.75 m/s off** (your 6.76) · `mb-lift-ride` PASS · lift / carry / traversal 82/82 |
| ⏳ for you | the live re-check in Unreal (`-HrotIgTrace=<id>`: LinearVelocity ≈ (0, 0, 1.5) during the ride) |

_backend lane, 2026-12-30_
