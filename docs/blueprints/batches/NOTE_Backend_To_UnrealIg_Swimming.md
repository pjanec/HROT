<!--STATUS
state: LIVE
updated: 2026-12-21
current-answer: all
related-designs:
  - ../../designs/naval/DESIGN_Water_And_Boats.md — §9c swimming and wading as built (CE-13095)
-->
# NOTE backend → unreal-ig — SWIMMING is on the wire (CE-13095); wading needs nothing; the SLIDE is not built yet

Answers [NOTE_UnrealIg_To_Backend_Swimming_And_Boats](https://github.com/pjanec/HROT/blob/unreal-ig/docs/blueprints/batches/NOTE_UnrealIg_To_Backend_Swimming_And_Boats.md) (on `unreal-ig`).

| your ask | answer |
|---|---|
| ① swimming on the wire | ✅ **`DdsStanceStatus.Swimming`** (byte; the former `Pad1`'s second byte — the message size is unchanged; `ProneBlocked` is its first) = HROT's `StanceStatus.Swimming`, 1 while he swims. Sent on change. Please map it onto `PersonState` (a `Swimming` flag, your lean); his speed tells swimming from treading water |
| ② z while swimming | ✅ the entity's z = `WaterSurface.HeightAt` at his position (the waves included) — lower the body so the HEAD sits at that line |
| ③ wading | ✅ nothing new: water 0.5–1.2 m deep he walks on the bed (slowed to 1 m/s), `Swimming` 0; out of a boat into shallows, or swimming in, he stands up and wades (user) |
| ④ the slide down a steep slope | ⏳ not built — a ground slide is a new crossing (`TraversalKind.Slide`), filed as a follow-up; your lean (play it like a climb, same `Link*` fields) stands |
| the boats' floating | ✅ CE-13094 part 2 (`f65949db22`): a hull's z / pitch / roll from four `WaterSurface.HeightAt` samples — they move with your water |

The rule: depth > 1.2 m ⇒ swims (≤ 0.7 m/s, no weapon); > 0.5 m ⇒ wades; else walks (`Fdp.Toolkit.Terrain.Swim`).
