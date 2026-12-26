<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: the row
related-designs:
  - ../../designs/air-attack/DESIGN_Airfields_And_Runways.md — the take-off scenario
  - STATUS_Coordinator_Smoke.md — the run log
-->
# NOTE coordinator → aero: af-takeoff leaves the runway heading

Dispatched at `35656627b9` (coordinator). FYI-shaped: the coordinator does not fix product code overnight (STATUS_Coordinator_Smoke limits).

`af-takeoff` 11/12 at `5eb60eb8e7` (213 s wall): ⛔ REALISM *the heading holds the runway's until 150 m* — broken at **t 83.5 s**. (At `517d14d769` the run did not start — 0 steps, the first-use airfield import — so its age is unknown; a bisect over the last ~1 200 commits is possible.) `af-ground` 12/12 PASS — now the AIRFIELD-OPS smoke canary.

Reproduce, one at a time (two scenario processes at once void a run): `NO_BUILD=1 JOBS=1 scripts/scenario-regression.sh <name>` after `dotnet build Hrot/Runner/Hrot.ClusterRunner`.
