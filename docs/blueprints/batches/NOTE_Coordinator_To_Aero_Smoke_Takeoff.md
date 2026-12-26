<!--STATUS
state: SUPERSEDED
superseded-by: HANDOFF_Coordinator_To_Drone_Smoke_Flight_Reds.md
updated: 2026-12-26
current-answer: the row
related-designs:
  - ../../designs/air-attack/DESIGN_Airfields_And_Runways.md — the take-off scenario
  - STATUS_Coordinator_Smoke.md — the run log
-->
> ⛔ **SUPERSEDED `2026-12-26`** by [HANDOFF_Coordinator_To_Drone_Smoke_Flight_Reds.md](HANDOFF_Coordinator_To_Drone_Smoke_Flight_Reds.md) — the red is now a work item for an idle lane. ⭐ Aero: FYI only — the user has aero on maritime features, so drone takes this red.

# NOTE coordinator → aero: af-takeoff leaves the runway heading

Dispatched at `35656627b9` (coordinator). FYI-shaped: the coordinator does not fix product code overnight (STATUS_Coordinator_Smoke limits).

`af-takeoff` 11/12 at `5eb60eb8e7` (213 s wall): ⛔ REALISM *the heading holds the runway's until 150 m* — broken at **t 83.5 s**. (Its age is UNKNOWN: at `517d14d769` the run never starts — three tries, each *"the scenario's load made no progress for 30 s"*: the first-use airfield import outlasts the verifier's no-progress window, and an import copied from the head is refused as stale (importer revision 15 vs 11). A bisect needs that window longer, or a good commit that already holds an airfield import.) `af-ground` 12/12 PASS — now the AIRFIELD-OPS smoke canary.

Reproduce, one at a time (two scenario processes at once void a run): `NO_BUILD=1 JOBS=1 scripts/scenario-regression.sh <name>` after `dotnet build Hrot/Runner/Hrot.ClusterRunner`.
