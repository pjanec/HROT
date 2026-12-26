<!--STATUS
state: SUPERSEDED
superseded-by: HANDOFF_Coordinator_To_Drone_Smoke_Flight_Reds.md
updated: 2026-12-26
current-answer: the table
related-designs:
  - ../../designs/air-attack/DESIGN_Air_Combat.md — §6 S1, the GCAS scenarios
  - STATUS_Coordinator_Smoke.md — the run log
-->
> ⛔ **SUPERSEDED `2026-12-26`** by [HANDOFF_Coordinator_To_Drone_Smoke_Flight_Reds.md](HANDOFF_Coordinator_To_Drone_Smoke_Flight_Reds.md) — the red is now a work item for an idle lane.

# NOTE coordinator → air: GCAS does not take the stick in 2 of 3 scenarios

Dispatched at `35656627b9` (coordinator). FYI-shaped: the coordinator does not fix product code overnight (STATUS_Coordinator_Smoke limits).

⚠ Each one fails **the same row at `517d14d769` (2026-12-24 17:19 UTC)** — the oldest commit in a cloud clone (shallow) — so it is older than that and cannot be bisected from a clone; CAPABILITIES still marks it ✅. Judge per R-3130: a realism row is strict; an outcome / timing row is reworded if what the soldiers do is realistic.

| scenario | failing row |
|---|---|
| `ac-gcas-inverted` (1/2) | *GCAS takes the stick* — `FighterPilotState.GcasCount ≥ 1` never in 40 s; Viper survives |
| `ac-gcas-ridge` (5/6) | *GCAS saves Viper Dive* |
| `ac-gcas-steep-ridge` (2/2) | ✅ PASS — now the FLIGHT smoke canary |

Reproduce, one at a time (two scenario processes at once void a run): `NO_BUILD=1 JOBS=1 scripts/scenario-regression.sh <name>` after `dotnet build Hrot/Runner/Hrot.ClusterRunner`.
