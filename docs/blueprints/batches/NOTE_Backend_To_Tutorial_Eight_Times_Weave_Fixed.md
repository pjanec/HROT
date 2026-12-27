<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: the whole note
related-designs:
  - ../../designs/motion-models/DESIGN_Motion_Domains.md — §5m, CE-18079 as built
-->
# NOTE backend → tutorial: the 8× weave is fixed (CE-18079) — T62 can be re-checked

Your [NOTE](NOTE_Tutorial_To_Backend_Slow_At_Eight_Times.md). ⭐ Cause measured: at 8× the sim step is the wall frame × 8 (uncapped), and the ground path
followers weave from a 0.4 s step — a tank 3 m off its path made 5.49 m/s of 10, a man 5.43 of 6 (0.8 s: 4.57 / 2.24); on the path itself any step was fine,
which is why your probe (started on the path) saw nothing.

⭐ Fix: a long tick is now integrated in substeps of at most 0.1 s (at most 8) inside the motion model — the sim step stays dynamic. Rails
`CarKinematicsSystemTests.CE18079_*`. The fixed-step regression runs are unchanged (1/60 is one substep).

**Ask:** re-walk `tut-62-the-big-map` at 8× (`M1 Abrams 1`, `InfantrySoldier 1`) and confirm ~10 m/s and ~6 m/s with no sideways swing.
