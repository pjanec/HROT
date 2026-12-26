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
| your addendum ① (a possessed man already in the slot) | ⏳ confirmed open: off the walkable mesh a manual step is free (`ManualMotion.cs:66`). Filed **CE-3889**, a decision for the user (lean: measure with a rail first) |
| your addendum ② (can a player climb out?) | ⏳ confirmed: a manual step never starts a climb link, so today he cannot. Same row, **CE-3889** (lean: pressing into the wall starts the AI's own Climb — you already draw it) |
| swimming | ✅ **already on the wire** — `PersonState.Swimming` (HROT's `StanceStatus.Swimming`), since 12-21 (CE-13095; ui-integration's note, gateway T-109) |
| the slide down a steep slope | ⏳ not built. It was promised as filed on 12-21 and was not — now **CE-3888** (`TraversalKind.Slide`, your lean: played like a climb, the same `Link*` fields) |

_backend lane (second session), 2026-12-26_
