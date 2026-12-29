<!--STATUS
state: HISTORICAL
updated: 2026-12-26
current-answer: DONE — see REPORT_Drone_Smoke_Flight_Reds.md
related-designs:
  - ../../DESIGN_Scenario_Regression.md — §23 (smoke), §23.5b (where these reds came from)
  - ../../designs/air-attack/DESIGN_Air_Combat.md — D-1
  - ../../designs/air-attack/DESIGN_Airfields_And_Runways.md — D-2
  - NOTE_Coordinator_To_Air_Smoke_Gcas.md · NOTE_Coordinator_To_Aero_Smoke_Takeoff.md — the FYIs this handoff replaces
  - STATUS_Coordinator_Smoke.md — the smoke log
-->
# ✅ DONE — see [REPORT_Drone_Smoke_Flight_Reds](REPORT_Drone_Smoke_Flight_Reds.md)

⭐ Both items green `2026-12-29`; NEITHER was an engine defect — D-1 was the scenario asking GCAS to fire where there was no danger, D-2 was already green with a golden stale since the CE-2618 sweep.

# HANDOFF coordinator → drone: the flight reds smoke found (GCAS, take-off)

🔒 User, `2026-12-26`: *"backend, behaviors, drone lanes are idle they might solve some reds"*.

Dispatched at `3c7cc4e8aa` (coordinator). ⭐ Your scope is FROZEN at `3c7cc4e8aa`; documents that change after it are FYI only — a later one that invalidates an item ⇒ STOP that item and report it.

⭐ **Start:** merge `origin/coordinator` (it carries `docs/smoke.json`, `scripts/regression-select.py`, the R-4443 `scenario-regression.sh` tiers), push an empty `chore: started` commit, then work the items in order. Per item: **R-3130** — a realism row is strict; an outcome / timing row that is wrong ⇒ look at what the soldiers do and reword it if they are realistic (say so in the scenario's design). **R-106** — a blocked item stops itself, never the batch.

**Origin:** smoke v0 (DESIGN_Scenario_Regression §23.5b, `5eb60eb8e7`). Every red below fails the SAME row at `517d14d769` (12-24 17:19, the oldest commit in a cloud clone) unless marked — so it is older than the clone and **cannot be bisected from one**: diagnose it, do not bisect. The smoke list now pins a PASSING scenario for each feature, so these reds are watched only by you.

## Gates (CLAUDE.md gate contract, rows 1–9)

| row | what |
|---|---|
| each item | `scripts/scenario-regression.sh <its scenarios>` — all PASS, or a reworded row argued in the report |
| the rails | the touched feature's OWN suite (T-1), each new rail red-proved |
| behaviour code | the parallel checks (`HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`, `HROT_WORLD_GUARD=1`) on the new rails |
| ⭐ row 9 | `scripts/scenario-regression.sh --smoke` ONCE before the hand-back: pass / total, VOID, wall time (76/76 in 47 min at `5eb60eb8e7`) |
| ids | from YOUR block; `tracker-counts.py --check`; CAPABILITIES ✅ marks corrected for what stays red |

When an item is green, say so in the report — the coordinator decides whether that scenario goes back into the smoke list.

## Items

⚠ **Cross-lane, said:** these belong to `air` (GCAS, CE-10000 block — the branch no longer exists) and `aero` (the runway, R-14001). The user (`2026-12-26`) says aero is preparing maritime features (submarines) and drone is idle ⇒ drone takes them; aero gets an FYI. Allocate from YOUR block.

| # | scenarios (score at `5eb60eb8e7`) | the failing row(s) | measured so far |
|---|---|---|---|
| **D-1** | `ac-gcas-inverted` 1/2 · `ac-gcas-ridge` 5/6 | *GCAS takes the stick* (`FighterPilotState.GcasCount ≥ 1` never in 40 s; Viper survives) · *GCAS saves Viper Dive* | `ac-gcas-steep-ridge` 2/2 PASS ⇒ GCAS works in one case of three. `docs/designs/air-attack/DESIGN_Air_Combat.md` §6 S1 |
| **D-2** ⛔ realism | `af-takeoff` 11/12 (213 s wall) | *the heading holds the runway's until 150 m* — broken at t 83.5 s | its age is UNKNOWN: at `517d14d769` the run never starts (the first-use airfield import outlasts the verifier's 30 s no-progress window; an import copied from the head is refused as stale, importer revision 15 vs 11). `af-ground` 12/12 PASS. `DESIGN_Airfields_And_Runways.md` |

