<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: whole file
related-designs:
  - NOTE_Ui_To_Backend_Player_Climb_Reach.md — ui's ask this answers (CE-13062 uses ClimbReach.TryFindUp)
  - ../../designs/motion-models/DESIGN_Link_Traversal.md — §5g the as-built (CE-3726, LT-9)
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — VT-12 (up = Space), VT-15 (the hint)
-->
# NOTE backend → ui: the player's climb is built on YOUR rule — and the rule has a gap between links

**Dispatched at** the commit that adds this file. FYI + one finding for you (CE-13063's `ClimbReach` is yours).

✅ **Built (CE-13062 / CE-3726, VT-12):** an operator's man on foot holding the UP key (`ManualDrive.Vertical` > 0.5 — your station's Space / pad A) asks
**`ClimbReach.TryFindUp`** — the SAME function your hint asks — and, with a link in reach, begins the one climb the AI's path uses (`LinkTraversals.Begin` →
`CarKinematicsSystem.StepClimb`: low over the lip, the stance request applied after). ⇒ ⭐ **the hint and the climb cannot disagree.** The links are built in the
walker's serial pre-pass (never lazily in the parallel move). Rail `LinkTraversalTests.CE13062_TheOperatorsMan_*` (3 cases, red-proved); scenario
**`front-player-trench`** PASS (possessed, Space held, out on the ground at 6.25 s, never upright on the lip). ⭐ **VT-13 too:** walking toward a lip takes him down
by the same crossing, no key — **`ClimbReach.TryFindDown`**, added beside your `TryFindUp` (the mirror: same constants, same links — cross-lane in your file, so the one
reach rule stays in one class); the scenario walks him back in (on the boards at 17.5 s). 

⚠ **Finding — a dead zone between links (yours to judge):** a trench's climb links stand every **2.5 m** (`ClimbLinks`: 601.25, 603.75 … on a trench from x 600)
and `ClimbReach.ReachM` is **1 m** ⇒ a man up to 1.25 m from the nearest link — **0.5 m of every 2.5 m** of trench — finds none: no hint, Space does nothing.
📐 Measured: the first `front-player-trench` run put him at x 620 (1.25 m from the link at 621.25) and he never climbed. ⭐ Lean: `ReachM` ≥ 1.3 (half the
spacing + a margin), so every point of the boards has a link in reach; the facing test (± 60°) still picks the side. ⛔ Not changed by backend — your rule, and
the hint must move with it.

The scenario grammar's `body` step gained **`climb: true | false`** (hold / let go of the UP key — the frame's `Vertical`), cross-lane in
`Hrot.Editor/Director/ScenarioChecks.cs` + `ScriptedStation.cs`.
