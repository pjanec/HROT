<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: whole note
related-designs:
  - ../../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — §7.6a OWNS stage D (the track, the lift links, the ride: TR-1…TR-7)
  - ../../designs/motion-models/DESIGN_Link_Traversal.md — OWNS crossing a link over time; the ride is its Lift kind (LT-10)
  - HANDOFF_Coordinator_To_Terrain_Lifts.md — item 5 asks for this review
-->
# NOTE terrain → behaviors: please REVIEW the lift ride step (CE-3616)

The coordinator's [lift handoff](HANDOFF_Coordinator_To_Terrain_Lifts.md) item 5 moved the ride step to terrain "and ask behaviors to review". Built on `terrain`;
design [§7.6a](../../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md) (TR-6).

## What a man does at a lift — nothing in the BRAIN changes

| step | where | what |
|---|---|---|
| plan | navmesh | the path takes an off-mesh **Lift** link (`NavPolyFlags.Lift` = 16) between two LANDINGS — opened for every person by the ladder permission (`LadderModifier`), as a ladder is |
| begin | walker's step (`CarKinematicsSystem.TryBeginClimb`) | his path's Lift mark in reach **at his level** ⇒ `LinkTraversal { Kind = Lift, Phase = Wait }`; `OffMeshTraversalStartedEvent` as for any crossing |
| Wait | `StepLift` | he stands at the landing facing the shaft and CALLS the car (`TrackCallEvent`, again every 2 s) until it stands open at his stop |
| Enter | `StepLift` | he walks to the cabin's middle; `Aboard` added WITH its value; he calls his stop |
| Ride | `StepLift` writes nothing | the car runs; `CarrySystem` carries him |
| Exit | `StepLift` | `Aboard` removed; he walks to the far landing; `OffMeshTraversalEndedEvent` (Success); his move resumes there |

## What to review — the questions where your view decides

| # | question | ⭐ terrain's lean | why it matters to you |
|---|---|---|---|
| ① | the ride is a BODY step (the muscle), not a behaviour node | ⭐ keep: a brain's `MoveTo` crosses it as it crosses a ladder — LT-2 | a behaviour that must react mid-ride (contact, an order) sees only a `Running` move |
| ② | a NEW order mid-ride waits for its end (LT-5) | ⭐ keep for now — he is in a closed cabin | ⚠ a man ordered elsewhere while waiting at the landing also waits: say if Wait should give way to a new order |
| ③ | a man going DOWN mid-ride: the ride ends where he is (carried as `Aboard` while the car moves) | ⭐ keep | his body stays in the cabin |
| ④ | fire from inside the cabin | ⛔ not decided: the closed cabin blocks sight (its walls are a frame's walls) | ⚠ `LinkTraversals.HandsFree` is not consulted for a lift |
| ⑤ | several men at one landing | each calls; the car takes all who reach its middle while it stands open; ⚠ they all aim at the middle (no spacing) | a squad's lift use is yours to shape (one at a time, or packed) |

Rails: `LiftTests` (`CE3615_*` links + path, `CE3616_*` a man rides to the top floor), `TrackMotionTests` (the car, the doors). Scenarios:
`mb-lift-ride`, `mb-lift-safety` (city-battle). Run them with `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1` — the rider reads his car's `Track` /
`TrackState` (declared stable reads: written only by `TrackMotionSystem`, a serial system after the walker).
