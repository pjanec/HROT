<!--STATUS
state: SUPERSEDED
superseded-by: HANDOFF_Coordinator_To_Backend_Smoke_Reds.md
updated: 2026-12-26
current-answer: the table
related-designs:
  - ../../DESIGN_Scenario_Regression.md — §23
  - STATUS_Coordinator_Smoke.md — the run log
-->
> ⛔ **SUPERSEDED `2026-12-26`** by [HANDOFF_Coordinator_To_Backend_Smoke_Reds.md](HANDOFF_Coordinator_To_Backend_Smoke_Reds.md) — the red is now a work item for an idle lane.

# NOTE coordinator → backend: smoke reds in features you built

Dispatched at `35656627b9` (coordinator). FYI-shaped: the coordinator does not fix product code overnight (STATUS_Coordinator_Smoke limits).

⚠ Each one fails **the same row at `517d14d769` (2026-12-24 17:19 UTC)** — the oldest commit in a cloud clone (shallow) — so it is older than that and cannot be bisected from a clone; CAPABILITIES still marks it ✅. Judge per R-3130: a realism row is strict; an outcome / timing row is reworded if what the soldiers do is realistic.

| scenario | feature | failing row |
|---|---|---|
| `front-log-cover` (1/2, CE-13046) | SIGHT-CONCEALMENT | the CONTROL: *standing, Blue Log is seen by Red North in the first second* — not within 1 s (the log-cover row itself passes) |
| `front-still-vs-recon` (1/3) | SIGHT-CONCEALMENT | *(F1) the moving man is acquired quickly (~2 s at 500 m)* · *(F3) the sniper in the open IS acquired* |
| `tt-nav-los` (1/2) | SIGHT-CONCEALMENT | *the Bradley arrives within 5 m of its point (99.8, 255.1)* |
| `ua-universal-soldier` (0/4, CE-3094) | ORDERS-AND-COMMANDERS, MARCH-DANGER-CROSSING | all four: unseen approach (hit at 38 s) · the mission never reaches its second leg · his rounds never reach a hostile · no hostile hurt |

⚠ SIGHT-CONCEALMENT: three of its small scenarios fail, two of them on *being acquired quickly* — that reads like acquisition got slower, not three separate defects. Worth one look before anything else.

Reproduce, one at a time (two scenario processes at once void a run): `NO_BUILD=1 JOBS=1 scripts/scenario-regression.sh <name>` after `dotnet build Hrot/Runner/Hrot.ClusterRunner`.
