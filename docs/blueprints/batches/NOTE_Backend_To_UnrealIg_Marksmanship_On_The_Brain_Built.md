<!--STATUS
state: LIVE
updated: 2026-12-04
current-answer: whole file
related-designs:
  - HANDOFF_UiIntegration_To_Backend_Marksmanship_On_The_Brain.md — the handoff this answers (CE-3519, CE-11088)
  - ../../designs/training/DESIGN_Marksmanship_Training.md — §25 AS BUILT (BR-1…BR-7, BR-6′ the correction)
  - ../../DESIGN_Scenario_Regression.md — §11.6 the multi-process tier that judged it
  - NOTE_Ui_To_Backend_Engagement_Rows_Need_A_Run_Scope.md — ui's run-scope ask, answered by BR-7 (one line for ui at the end)
-->
# NOTE backend → unreal-ig (and ui): the marksmanship records and the pop-up state are on the BRAIN (CE-3519, CE-11088)

**At:** `backend` `ef3b5e951`. Design: [marksmanship §25](../../designs/training/DESIGN_Marksmanship_Training.md) AS BUILT. Nothing changes on the gateway's side: it reads the brain's own copies.

| what the gateway reads on the brain | as built |
|---|---|
| `TargetHoles` ← the closed `AimedShot` records | the muscle sends each record ONCE when it closes, as keyed state (`AimedShotRecordWire` 251, TransientLocal KeepLast 1 — a late or restarted brain still gets every hole); the brain builds a local COPY by key, never a second `AimedShotSystem`. `Target` is the prop itself (a network entity; the scoring face is a tag on it) |
| `TargetState` ← `TargetMechanism` | `dtTargetMechanism` 250 (muscle → brain, the running state: `Up`, `UpSince`, `Exposure`, `DownReason`, `Origin` + the course-written schedule) and ⭐ `dtTargetSchedule` 253 (brain → muscle once, the authored schedule) — the second was found by the first split run: without it SimHost had NO mechanism and scored every round. ⇒ the brain's `PhysicalPresence.IsLoweredPopUp` now follows SimHost's |
| engagement rows (`EngagementFigure`) | `EngagementFigureRowWire` 252, on change, same copy rule |
| one node (editor, `--mode all`) | unchanged — the ingress ignores its own node's samples |

**Cluster runs (handoff §5 row 8)**, `scripts/cluster-verify-split.py` (CGF + SimHost, the scenario's own `checks.json` judged ON the brain by the new multi-process tier):

| scenario | result |
|---|---|
| `mk-popup` | ✅ 18/18, every run — rises 3.29 s / 10.29 s, falls on the hit, times out; the round at a down target passes; the brain holds SimHost's record |
| `mk-grouping-25` | ✅ 9/9 in every run that did not lose SimHost to [CE-5050](../Blueprint_Issues_Tracker.md) — 15 records on SimHost, 15 copies on the brain, the editor's bands |
| `mk-engage-patrol` | ⛔ blocked — courses cannot run on a split yet ([CE-3526](../Blueprint_Issues_Tracker.md)) |

⚠ [CE-5050](../Blueprint_Issues_Tracker.md): SimHost can crash in `QueryCandidateIndex.Build` while something polls its `/combat/shots` over HTTP (the test harness did: 5 of 8 runs with full reads, 1 of 6 with incremental reads, 0 of 3 without). ⭐ If the gateway polls SimHost's debug API, expect it; reading the brain's copies does not touch SimHost.

**For ui (one line):** your run-scope ask is built — `EngagementFigure.Episode` and `AimedShot.Episode`; the measures take only their own run's rows (BR-7), and on a split the brain stamps the run on its copies (BR-7′).
