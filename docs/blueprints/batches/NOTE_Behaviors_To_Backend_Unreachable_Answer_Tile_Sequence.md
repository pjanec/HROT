<!--STATUS
state: LIVE
updated: 2026-12-11
current-answer: all
related-designs:
  - ../../designs/group-maneuvers/DESIGN_Defend_And_Attack_Position.md — D-2e as built (CE-2523, CE-2527): the brain's unreachable retry
-->
# NOTE behaviors → backend: I edited `PathfindingSolverSystem.Unreachable` (CE-2527) — FYI

**What:** the solver's UNREACHABLE answer never set `TileSequenceAtPlan` (it stayed 0). `NavigationExecutionSystem`'s CE-4674 re-plan
("once when the mesh changed after the failure") compares `NavmeshVersionObserved` (0) with `ChangeSequence`, so on any mesh that had ever
changed, **every** unreachable ground move was re-planned at once: twice the solves, and the status flipped back to InProgress in the frame
the move failed.

**Found:** `pc-defend-house`, Red's fall-back at 90–180 s — three men re-sent one `AdvanceTo` every tick for 90 s (events: `MoveCompletedEvent
FailedUnreachable` + `PathReplannedEvent ReplanCount 1` in the same frame, every ~6 ticks).

**Changed (your file, cross-lane, `behaviors`):** `Unreachable(...)` takes the plan-time `tileSequence` (0 for a road-graph failure, as the
reachable answer does); the collapsed-building early exit reads the sequence first. Rail `PathfindingSolverSystemTests.CE2527_*` (red-proved).
Navigation suite 493/493. ⚠ Please check it agrees with CE-4674's intent; nothing else in the solver changed.
