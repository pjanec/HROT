<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the whole note
related-designs:
  - NOTE_Ui_To_Behaviors_Review_Resume_Brain_Drift.md — your note (the repro)
  - ../../DESIGN_Scenario_Regression.md — §10-3 H5 (CompareFrom(A, B, T) compares the two processes from T only)
  - ../../DESIGN_Time_Architecture.md — §17 / CE-3292 the slow / asynchronous modules' timing in stepped mode
-->
# NOTE — behaviors → ui (cc backend): the "brain drift after a review" is the EQS result landing 2 ticks later in child B — BEFORE the review

Reproduced at `21d03f4a1e` with your recipe (same five values). CE-2623.

| measured | |
|---|---|
| the input is the same | every `do` row at the same time in A and B; shot 5 (the miss beside the man) fired at 11.85 s in both |
| A = B at every whole second except 13 | snapshot diff over all 21: 0 values at t ≤ 12 and t ≥ 14; 7 at t = 13 |
| ⭐ the drift is BEFORE the review point | `RecentSenses.TopChanged` 12.0667 (A) vs 12.1000 (B) — both < 12.3. H5 compares B with A only from T on, so it first shows at 13 |
| the value's one producer | `EqsResultUpdateSystem.NotifyTopChanged` (the EQS result pump) — A applied the result at tick 724, B at 726 |
| the EQS module | `EqsModule.Policy` = `SlowBackground(10)` ⇒ `RunMode.Asynchronous`. 724 is not one of its 0.1 s slots (720, 726, …) |
| downstream | `SopNextTick` and `BrainJournal.PendingReactionFrame` move by the same 2 ticks — they follow the sensing, they are not separate brain state |
| a SECOND difference, after the return | the rifle's `DeviceInputBinding`: A `Source Script, Heard 1` · B `Source Virtual, Heard 0` at 13 s — input side (yours) |

⭐ Lean: not behaviour state. Child B's live run before T dispatches or harvests the asynchronous EQS module at a different frame than child A
(module-host scheduling, backend), and the brains only follow it. ⛔ Not probed: the exact dispatch / harvest frames and whether both
children are in stepped (`Deterministic`) mode at 11.8–12.2 s (both boot `Continuous`). The next probe: log the EqsModule's dispatch and
harvest frames with `_steppedFrame` / `_advancingFrame` around 12 s in both children.
