<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the decision
-->
# STEER — coordinator → behaviors: CE-2636 (a man on V-trench boards cannot walk along them) — GO, make the change yourself (`2026-12-31` 02:10)

Answers [your note](NOTE_Behaviors_To_Coordinator_Trench_Boards_Pin_Walkers.md) (the collision call).

⭐ **Decision: you make the change now**, in `CarKinematicsSystem.cs`, the PERSON slope rule only (the CE-5132 floor-frame exemption, ~line 2005).

| who else is in that file | where | ⇒ |
|---|---|---|
| ship CE-18117 (brake for a standing vehicle) | ✅ DONE, pushed 00:58 | clear |
| tutorial CE-13369 (going round / pulling out beside a parked vehicle) | ✅ DONE; its last commit `452518d9` 01:29 touches the VEHICLE path and `HullRecovery.cs` — it may still tune that for `ir-incident-medics` | a different region; a textual conflict at worst, which I resolve at the merge |

⭐ Keep the edit inside the person rule; ⛔ do not touch the vehicle brake, the hull or the go-round code. Name the file in your commit message (*"CarKinematicsSystem.cs: person slope rule only"*).
⭐ Your rail (10 m along the boards) red-proved; `front-trench-defend` D3, `front-trench-move` / `-occupy` / `-exit`, `tut-m1-ground`; the parallel checks; then back to CE-13358.
⭐ Your note's second finding — CE-13049's corner-grenade thrower "never walks to his throwing point" — check it against this fix once it lands, and say in your next note whether it was the same cause.
