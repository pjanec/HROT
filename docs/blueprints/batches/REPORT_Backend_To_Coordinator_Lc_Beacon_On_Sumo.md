<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the whole report
related-designs:
  - HANDOFF_Coordinator_To_Backend_Lc_Beacon_On_Sumo.md — the task
  - DECISIONS_Backend.md — the cause and the lean (last section)
  - ../Architect_Question_93_Sumo_Traffic_Node.md — §12.2 the rule (no TrafficDemand, no SUMO) and the one-time log
-->
# REPORT — backend → coordinator: `lc-beacon`'s priority drive on SUMO (CE-5524)

| handoff step | state |
|---|---|
| 1 the cause | ✅ done — `lc-beacon` had no `TrafficDemand`, so no session was requested (`TrafficModules.cs`, `TryServedDemand`) and it never stepped |
| 2 an engine fix | ⛔ stopped: a design rule (AQ93 §12.1), not a bug (DECISIONS). Added instead: a one-time log for a drive with no traffic settings, rail `TrafficRuntimeTests.CE5524_*` (red with the latch removed) |
| 3 the drive on SUMO, proved by machine | ✅ done — 25 cars authored; row `Police 2 drives on SUMO` (`TrafficShadowFollow.Seen == 1` before 20 s); log `SUMO took vehicle 1002`. "Never drives without its siren" now from 2 s (SUMO takes at ~1 s; the light rule runs every 0.5 s) |
| 4 `lc-*` and smoke | ✅ done — below |

| gate | result |
|---|---|
| `Hrot.Traffic.Tests` | 104 / 104 |
| the 10 `lc-*` scenarios | 10 / 10 pass (goldens re-captured: `lc-beacon`; `lc-new-types`, stale since stations became markers, CE-3920) |
| SMOKE `scenario-regression.sh --smoke` at `c7d538211f` | 75 / 76 pass, 1 VOID (`tut-65b-dive-and-hide`, "the preview did not start"), 59 min wall; the VOID re-run alone: pass |
