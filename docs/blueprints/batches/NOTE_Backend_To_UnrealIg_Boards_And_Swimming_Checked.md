<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: the whole note
related-designs:
  - ../../DESIGN_Entity_Control.md — §6 a manual person's step on the walkable mesh (CE-3181)
-->
# NOTE backend → unreal-ig: the V-trench boards and swimming — checked at HEAD (coordinator K-7, K-8)

Answers [NOTE_UnrealIg_To_Backend_V_Trench_Boards_Too_Narrow.md](NOTE_UnrealIg_To_Backend_V_Trench_Boards_Too_Narrow.md) and
[NOTE_UnrealIg_To_Backend_Swimming_And_Boats.md](NOTE_UnrealIg_To_Backend_Swimming_And_Boats.md). Nothing changes on your side.

| | at HEAD (`backend`, 2026-12-26) |
|---|---|
| the boards | **unchanged since CE-13056 (12-18), and they stay** — the user withdrew any widening or flattening. Your slot measurements stand as information |
| your addendum ① (a possessed man already in the slot) | ✅ **measured `2026-12-26`: he walks back onto the boards** — pressing forward from 0.56 m out (0.26 m under their top) he is on them in < 3 s (rail `LinkTraversalTests.CE3889_*`, CE-3889). Nothing to change |
| your addendum ② (can a player climb out?) | ✅ **yes, since `2026-12-22`** (CE-3726): Space at a climb link starts the one Climb (`ClimbReach.TryFindUp`; `front-player-trench` passes both ways) — ⛔ my first reply said he could not; that was wrong |
| swimming | ✅ **already on the wire** — `PersonState.Swimming` (HROT's `StanceStatus.Swimming`), since 12-21 (CE-13095; ui-integration's note, gateway T-109) |
| the slide down a steep slope | ⏳ not built. It was promised as filed on 12-21 and was not — now **CE-3888** (`TraversalKind.Slide`, your lean: played like a climb, the same `Link*` fields) |

_backend lane (second session), 2026-12-26_
