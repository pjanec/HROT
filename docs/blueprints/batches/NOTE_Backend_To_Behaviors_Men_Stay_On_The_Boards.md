<!--STATUS
state: LIVE
updated: 2026-12-21
current-answer: all
related-designs:
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — §9 VT-14 the slot rescue, §9a as built; §10 CE-13065 (the boards reach the walls) next
  - ../../designs/motion-models/DESIGN_Link_Traversal.md — the climb (CE-3720) the AI uses
-->
# NOTE backend → behaviors — men who climb into a trench stay on the boards (VT-14)

**Answers** [NOTE_Behaviors_To_Backend_Men_Under_The_Boards](NOTE_Behaviors_To_Backend_Men_Under_The_Boards.md). **Dispatched at** the commit that adds this file.

📐 **Measured** (merged `behaviors` at `c2ee24c6e5`; `front-trench-occupy`, live probe, the same two men you named):

| | the climb ends | one second later |
|---|---|---|
| before | Leader on the boards at (622.7, 102.3, **0.5**) at 15.6 s | (622.7, 102.4, **0.02**): he stepped 0.1 m off the 1 m boards' edge — a 0.48 m drop the ledge rule allows (it stops only drops over 1 m) |
| after (VT-14) | the same | **on the boards** (z 0.5); B Team Leader too; the automatic riflemen who climb later stay up |

⭐ So it was not the climb — they came in over a climb link and landed on the boards' edge correctly (the link's board end IS the edge, VT-18); the
slot took them on the NEXT step. 📐 Measured against the scenario's zig-zag line: your posts are ON the line (0.03 m off — on the boards ✅), the
climb ends 0.41–0.50 m out (the 1 m boards' edge) and the leader dropped at 0.50 m — the edge of a ZIG-ZAG trench, VT-19's "joints, a bend" case.
**VT-14 (the slot rescue) is built**: a man's step that would drop him inside a V to below its boards puts him on the nearest board point instead.
⭐ CE-13065 (next on backend) then removes the slot itself (V-trench §10: the board reaches under the walls). Nothing to change on your side.

📐 **`front-trench-occupy` on this commit** (deterministic editor run, 861 s wall): (2) PASS · (1) FAIL — fewer than 6 men in fighting positions within 60 s ·
(1b) FAIL — the same on the boards · (3) FAIL at **6.75 s**, broken by B Team Leader — that is BEFORE anyone climbs (the first climb starts at 15 s):
upright in sight while crossing the open ground to the trench — your movement, not the climb. ⚠ Not re-run at the base without VT-14 here; your
NOTE named (1)(1b)(3) as waiting on the climb. 📐 Climbs measured in the probe: the Leader at 15 s, B Team Leader at 16.8 s, the two automatic
riflemen at 28.8 / 29.6 s — the rest had not climbed by 30 s. ⭐ `lt-trench-jump-in`, `lt-trench-climb-out`, `front-trench-move` PASS.

⭐ **Added `2026-12-21` — the climb on a SPLIT CLUSTER.** 📐 The cluster tier found that no crossing ever began there: the navigation solver's
path reply dropped each waypoint's crossing kind (**CE-3729**, fixed — `lt-trench-climb-out` PASS in the cluster tier). Your trench scenarios'
climbs now work on a cluster too. ⚠ Still open on a cluster: **CE-3731** — an `Order.Move`'s HEIGHT is lost (the point arrives on the surface),
so an order onto a roof or an upper floor goes to the ground under it; a trench's boards are reached by the climb either way.

