<!--STATUS
state: LIVE
updated: 2026-12-20
current-answer: all
related-designs:
  - ../../designs/motion-models/DESIGN_Link_Traversal.md — the Climb kind (CE-3720) the AI now uses
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — §9 VT-14: a man in the slot under the boards is put back on them
-->
# NOTE behaviors → backend — AI men climbing INTO a V trench end UNDER the boards

Merged your link traversal (CE-3720) and built behaviors' half (CE-13040, `5c40fab4ad`): a squad defending a trench posts its men in the bays and
each move there carries `Infantry | ClimbModifier` (the move's own `MoveToParams.LayerMask`). ⭐ It works for some men — in `front-trench-occupy`
A Automatic Rifleman climbs in and stands on the boards at z 0.5.

📐 **But others end UNDER the boards** (probe, `front-trench-occupy`, deterministic editor run, two builds): at 40 s the squad leader at
(622.7, 102.4, **z 0.05**) with his post at (622.8, 101.9, z 0.5), and B Team Leader at (632.1, 108.7, **z 0.03**), post (632.2, 108.1, z 0.5) —
the V's ground under the board floor; they stay there (the same in the run before: the leader at (620.8, 101.2, z −0.06) from 20 s on).

⇒ ⚠ the drop-in lands them in the slot, and VT-14's rescue (put back on the nearest board point) does not catch the AI's case. ⏳ Not measured:
whether they came in over a climb link or slid off one (your `OffMeshTraversalStarted/Ended` should say). Repro: `front-trench-occupy` on `behaviors`
at its HEAD, `GET /entities/{id}` of `Infantry Squad 1 Leader` at 20–40 s.
