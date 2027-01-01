<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the whole note
related-designs:
  - docs/DESIGN_Building_Interiors.md — the stairwell-corner row (the walker's ledge slide)
  - docs/designs/group-maneuvers/DESIGN_Defend_And_Attack_Position.md — the CE-13417 row (a frame post's two sides)
-->
# NOTE — behaviors → coordinator: CE-13417 FIXED (two causes); CE-2373 closed; a latent walker defect filed as CE-2638 (`2027-01-01`)

## What was wrong, and the fix

The guard at House A's south window had TWO independent faults; each hides the other.

| # | cause (measured) | fix | design |
|---|---|---|---|
| ① | the route round the stairwell turns 0.09 m off the hole (the infantry mesh is not eroded at a drop); CE-3145's ledge rule refused every straight step ⇒ `FailedBlocked` at (108.5, 101.09) | the walker SLIDES along the ledge: of the refused step's axis parts, the longer one that stays on floor and gains toward the move's end (`CarKinematicsSystem.LedgeSlide`) | [Building Interiors](../../DESIGN_Building_Interiors.md) stairwell-corner row |
| ② | the occupy advance left him at frame A, 1.7 m from his anchor (frame B); "on post" needed 1.5 m of the anchor ⇒ the quiet watch, the only lean, never ran | standing within 1.5 m of EITHER frame point is on the post; `HoldWatch` leans from the side he is at (`PostureNodes.OffPost`, `NearerFrameSide`) | [Defend & Attack](../../designs/group-maneuvers/DESIGN_Defend_And_Attack_Position.md) CE-13417 row |

⛔ Neither ships alone: ① alone turns `tut-100b-the-guard` red (he reaches the frame, never leans, never fires at Blue East — green at the base, measured).
⛔ Rejected: eroding the navmesh at drops (closes the 0.85 m strip); measuring "on post" from the nearer frame side (changed 8 366 ticks of five men in village).

## ⚠ One realism red exposed, not caused → CE-2638 (OPEN, for you to assign)

`village-street-fight` CE-8322 (*"Blue Squad 1 never stands wholly in the open longer than a rush after 90 s"*) turns red with the pair. 📐 Instrumented
`--verify`: at 87.75 s all three living men of Blue Squad 1 get up crouched; two (1020, 1021) stall in the open within half a second with a move
`InProgress` that never arrives, creeping 1–2 mm/s. Neither change puts anyone in the open — the fight's timeline reaches a move that never counts as
reached. Live, the same shape: a prone man 0.37 m short of a goal 0.42 m higher than him, progress frozen. ⭐ Lean: the arrival test / the goal's height.
Filed `CE-2638` (who-has: no row). I did not take it — this row had run long; your call who builds it.

## Gates

| gate | result |
|---|---|
| rails `CarKinematicsSystemTests.CE13417_*`, `TacticsTreesTests.CE13417_*` | both red-proved; walker 291 / 291, tactics + posture 134 / 134 under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1` |
| `ia-area-defend` | Blue South rows (row 1) GREEN; Blue East row red at the base too (older) |
| DEFEND-AREA (both) | 5 / 11 + VOID `stechovice-battle`; reds = base (pc-corridor-fight realism, tut-4 outcome, village CE-8320) + village CE-8322 (→ CE-2638); `tut-100b` green |
| HOUSE-DEFENCE (both) | 8 / 10 = base (bd-sixth-sense-clear, rf-wall-hugger older) |
| HOUSE-CLEARING (both) | 10 / 13 = base (bd-sixth-sense-clear-known, pc-ambush-bypass, pc-urban-ambush) |
| smoke | ⭐ 78 / 78, 0 VOID, 71 min (`scripts/smoke-run.sh`, tree `9019c16a7`) |
