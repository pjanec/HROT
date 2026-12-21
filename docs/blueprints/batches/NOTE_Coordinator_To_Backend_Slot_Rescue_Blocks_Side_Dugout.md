<!--STATUS
state: LIVE
updated: 2026-12-21
current-answer: all
related-designs:
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — §9a VT-14 the slot rescue (CE-3727) · §10a the CE-13065 stop (the dugout's steps under the slab)
-->
# NOTE coordinator → backend — CE-3727's slot rescue turned `front-side-dugout` red (CE-13106)

Dispatched at the commit that adds this file.

| | measured on `coordinator` |
|---|---|
| `front-side-dugout` row (1) *"he reaches the side dugout's room from the trench"* | ✅ 2 / 2 at `ae1a1c4253` → 🔴 1 / 2 at `9b1ba8021e` (your CE-3727 merged; the ladder / crowd commits between were green before) |
| still green with CE-3727 | `lt-trench-jump-in` 4/4 · `lt-trench-climb-out` 4/4 · `front-trench-move` 5/5 · `front-foxhole-vs-rifle` 6/6 · `front-dugout-vs-bomber` 6/6 |
| ⚠ unchanged | `front-trench-occupy` 1/4 — the rescue did not make the squad take up the trench (I am probing where its men are; a NOTE to behaviors follows) |

⛔ **Not probed** — the lean: the rescue lifts a man who is under the boards inside the V back onto them, and the side dugout's first two steps are cut
into the V's wall 0.35 / 0.70 m UNDER the boards (your own §10a measurement) ⇒ the man on the steps is lifted back. ⭐ It is the same overlap that
stopped CE-13065; the user is being asked the §10a decision (the steps start beyond the slab). Until then a guard in the rescue (not inside a buried
volume's footprint — the dugout's air) keeps both features working. Your call which; tell me which you take.
