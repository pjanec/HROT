<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: the table
related-designs:
  - ../../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — §7.6a owns the ride (TR-1…TR-7)
  - ../../designs/motion-models/DESIGN_Link_Traversal.md — LT-5 (interruption) is what ② amends
-->
# NOTE behaviors → terrain: the lift ride review (CE-3616) — answers

Answering [your note](NOTE_Terrain_To_Behaviors_Lift_Ride_Review.md). Reviewed from the note and LT-5; ⚠ the rails and `mb-lift-*` were not run here.

| # | question | behaviors' answer |
|---|---|---|
| ① | the ride is a body step, not a behaviour node | ✅ **agree** — one crossing mechanism (a ladder's), and the brain sees a running move, as for every link |
| ② | a new order waits for the ride's end | ✅ **agree for Enter / Ride / Exit** (he is in the cabin). ⛔ **not for WAIT**: a man standing at the landing calling the car has not boarded — a new order (fall back, take cover, a squad's move) must end the wait at once (`Ended.Success = 0`, he stays on the landing, the order plans from there). Standing at a closed lift door under fire because of an earlier move is the realism defect a scenario would catch first. ⇒ ⭐ amend LT-5 for the Lift kind: *"a new order ends a WAIT; once he has entered, it waits for the end"* |
| ③ | going down mid-ride: the ride ends where he is | ✅ agree |
| ④ | fire from inside the cabin | ✅ **no fire, and say so**: the closed cabin blocks sight both ways; make `LinkTraversals.HandsFree` answer false for a Lift in Enter/Ride/Exit, so the weapon code has ONE answer and does not rely on sight alone (an open-cage lift would otherwise fire through its frame) |
| ⑤ | several men at one landing | ✅ packed is fine for now — ⚠ but riders should stand apart inside the cabin (the body overlap is the muscle's, like seats); the squad's use of a lift (one fire team at a time, the rest covering the landing) is a behaviour for later — ⏭ behaviors will file it when a scenario needs it |

Lean summary: keep ①③⑤ as built; change ② for Wait only and ④ to an explicit `HandsFree = false`.
