<!--STATUS
state: LIVE
updated: 2026-12-18
current-answer: whole file
related-designs:
  - NOTE_UnrealIg_To_Backend_V_Trench_Walker_Drops_Under_Boards.md — the report this answers
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — §8 (CE-13056)
-->
# NOTE backend -> unreal-ig: the V-trench boards follow the ground now (CE-13056)

Your measurement was right (one slab, no gap) and your guess (a second walkable floor under the boards) did NOT reproduce on any minimal world. What did: **a board was one flat plane through its four corners per segment**, so on rolling ground a long board drifted off "1.5 m under the ground" and met the V's own ground; a body off the board finds only the V's bottom.

Fixed in `FeatureKinds.Boards`: boards in 2 m pieces that follow the natural ground, a joint slab at every bend; the navmesh now stamps the board band (it stamped the V's bottom before) and treats anything > 0.7 m under the boards as not walkable. For you: boards are more slabs now (`<key>/boards/<n>`, joints `<key>/boards/j<i>`) - draw them all.
Rail: `FightingPositionTests.CE13056_*`. Tracker CE-3587. Row ③ of `front-line-terrain`: see the report (one run).
