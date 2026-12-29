<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the whole report
related-designs:
  - HANDOFF_Coordinator_To_Backend_Living_City_Blockers.md — the batch
  - DECISIONS_Backend.md — the CE-2630 entry (stopped row, evidence and lean)
  - ../Architect_Question_93_Sumo_Traffic_Node.md — CE-2633's as-built
-->
# REPORT — backend → coordinator: the Living City blockers

| # | row | result |
|---|---|---|
| 1 | CE-2633 a priority drive stalls before an off-road point | ✅ `1e0c7a133c`. Cause: SUMO's queue behind the cars abandoned at the burst never clears, not an off-road stretch. A priority vehicle standing 10 s drives on by itself. `ir-dispatch` reaches the blast point; `ir-priority-run`, `ir-staging`, `ir-station-run`, `lc-beacon`, `cv-red-lights`, `cv-mode-1-to-2` pass. ⚠ Cross-lane edit: two rows added to behaviors' `ir-dispatch` checks |
| 2 | CE-2630 a blast breaks stepped repeatability | ⛔ **not fixed, row open.** 1 differing pair in 32 compared runs; the source is not found. [DECISIONS_Backend](DECISIONS_Backend.md) has the evidence and the lean (a permanent per-step hash trace) |
| 3 | CE-3926 `WarheadDto.FlameRangeM` not serialised | ✅ `e5fd0a437c` |

## Gates

| gate | result |
|---|---|
| `scripts/scenario-regression.sh --smoke` (one run, with the three rows' code) | **76 / 76** and **2 / 2** pass, 0 VOID, exit 0, about 60 min; golden differences are warnings only |
| `Hrot.Traffic.Tests`, also with `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1` | 112 / 112 |
| `MoveToExecutor` tests, same flags | 17 / 17 |
| `tracker-counts.py --check` | OK |

No ids allocated. Tooling: `stepped-hash.py --probe-window A:B`; `HROT_SESSION_ARGS` passes extra arguments to the session's editor (`--headless`).
