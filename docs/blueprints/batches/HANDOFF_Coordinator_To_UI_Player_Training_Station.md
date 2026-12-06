<!--STATUS
state: WITHDRAWN — CLOSED by user ruling R-1059 (`2026-12-02`): self-training stays in the editor, a demonstrator; nothing built (NOTE_Ui_To_Coordinator_Player_Training_Station_Closed.md)
updated: 2026-12-02
current-answer: whole file
related-designs:
  - docs/designs/training/DESIGN_Trainee_Training_And_Assessment.md — §19a the station screens you built over the port `ITrainingStation`; its classDiagram names `PlayerGatewayStation <<LATER — the Player's gateway seat>>`; §32 ruling: today ONLY the editor has a training flow
  - docs/designs/training/DESIGN_Training_Data_And_Rules.md — §32–§35 the station flow (`TrainingFlow`) as built; §43 one check-in many episodes; `TrainingGate.Bind(stationNodeId, stationId)` (Hrot.Gameplay)
  - docs/designs/devices/DESIGN_Simulated_Devices.md — SD-C / Q114 the gateway seat (a second station on one node; its DPS wire drops screen / meta primitives, R3-8)
  - docs/designs/training/DESIGN_Training_Stations_And_Equipment.md — stations.json, the check-in, the station roster
-->
# HANDOFF coordinator → ui: SELF-TRAINING IN THE PLAYER — the trainee station on the Player's seat (a FRAME: design first)

**Dispatched at:** `77ac662e16` on `coordinator`. ⭐ Your scope is FROZEN at that sha; documents that change after it are FYI only. A later change that INVALIDATES an item ⇒ stop that item and report it (R-106: never the batch).

🔒 **User, `2026-12-02`:** *"yes write the handoffs"* (after the coordinator listed what is left of the self-training path: *"the station screens are drawn in the editor; the Player draws them only once its gateway seat exists"*).

⭐ **This is a FRAME, not a build order** (CLAUDE.md "WHO DESIGNS"): you design the details as step 1, in the trainee design §19a, with the UML, the INVENTORY (graph + grep) and a claim table — then the large decisions go to the USER with your leans before anything is built.

## Goal

A trainee at a real station runs the WHOLE self-training path in the **Player** executable — log in (T1 + the rack pick), choose (T2 / T3), brief (T4), run with the HUD bars, debrief (T6, the marksmanship body too), progress (T7) — exactly as in the editor today, through the SAME screens and the SAME station flow.

## Key decisions — with the coordinator's leans (you measure, then put them to the user)

| # | question | ⭐ lean | what would change it |
|---|---|---|---|
| F-1 | where does the station FLOW run for a Player seat? | ⭐ **the same `TrainingFlow` on the Player's node** (one implementation — ruling 9; "make hosts agree by construction"): the Player hosts an `ITrainingService` client (the REMOTE one, CE-4752) and drives its own `DeployFlowSystem` | the flow needing something only the editor has (measure what `TrainingFlowEnvironment` reads) |
| F-2 | what is the Player's `ITrainingStation`? | ⭐ `PlayerGatewayStation` — the class the §19a diagram already names, implementing the port once; the screens unchanged | the gateway seat's wire dropping screen primitives (R3-8): if the screens must draw on the Player locally, the gateway is not involved — say which |
| F-3 | which station id / roster row is the Player's? | ⭐ its `stations.json` row by node, as the editor's seat 1 (§32) | a Player hosting several seats (cabins) |
| F-4 | the end-of-run summary | ⭐ `IStationFlow.OnEnded` (your CE-4755) — the self-training station owns the end, as in the editor | — |

## Acceptance — the scenarios that prove it (R-4277)

- `tr-player-self-training` — the Player in a cluster (the cluster tier, `TIER=cluster`, or the multi-process launch if the cluster tier cannot drive a station — say which): log in, choose N-1, run it, the debrief shows GO, the attempt is recorded once, N-2 unlocked.
- `tr-player-mk-debrief` — the same for M-2 with the marksmanship debrief body.
- The editor's `tr-station-screens`, `tr-station-screens-bad-pin`, `tr-nav-hud`, `tr-mk-debrief` unchanged.
- ⚠ If a cue the Player run needs does not exist (a cluster-tier station action, Scenario Regression §11), that is a GRAMMAR item in your design — never a log read.

## Also in this batch (small)

- **Tick [CE-4806](../Blueprint_Issues_Tracker.md)** (the 3-D targets): your report shows `mk-targets-placed` passing; the row was never ticked.
- **File the row you promised** in `REPORT_Ui_Marksmanship_Views.md`: *"a windowed scenario with `live: true` stalls in the load"* — from your block.

## Tracker

[CE-4812](../Blueprint_Issues_Tracker.md) is this batch. New findings from your block.

## Rules that bind it

R-4138 / R-4146 (a mockup is an acceptance spec; if the Player's screens differ from the editor's they get a mockup first) · hot path 0 B · invariant output · the parallel rule for anything per entity · fold the AS BUILT into §19a · [`PROTOCOL_Autonomous_Lanes.md`](PROTOCOL_Autonomous_Lanes.md).

## Gates (rule 8)

One row per gate, `--no-build` column, reds proven pre-existing at a named base sha, golden movement as a diff shape, every scenario above with its expect rows, `tracker-counts.py --check`.
