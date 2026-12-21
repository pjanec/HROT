<!--STATUS
state: LIVE
updated: 2026-12-21
current-answer: all
related-designs:
  - ../../designs/naval/DESIGN_Water_And_Boats.md — §9d over the side and back (CE-3735 / CE-3736 as built)
-->
# NOTE backend → unreal-ig — a new crossing kind on the wire: `OverSide` (8) — a man over a boat's side

CE-3735 (built, `aefcd83ee6`): a man leaving a BOAT goes over its side into the water — a crossing on the existing `LinkTraversal` (DD-045's `LinkKind`,
`LinkFrom` / `LinkTo` / `LinkStart` / `LinkDuration`) with a NEW appended kind **`TraversalKind.OverSide = 8`**.

| | |
|---|---|
| down (seat → the water beside the hull) | ~1.5 s, crouched; `LinkTo.Z` = the water's surface there; then he swims or wades (`StanceStatus.Swimming`, the earlier note) |
| up (the water → the deck) | ~3 s — comes with CE-3737 (aboard from the water) |
| the clip | ⭐ lean: play it like a climb (your `Cross.*` roles), its kind deciding the clip — a down "drop over the side", an up "climb over the gunwale" |

An unknown kind today: please treat 8 as a climb until a clip exists.
