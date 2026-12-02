<!--STATUS
state: LIVE
updated: 2026-12-02
current-answer: whole file
related-designs:
  - docs/designs/training/DESIGN_Trainee_Training_And_Assessment.md — §19a the station screens; §19a.4 R-1059 (self-training stays in the editor) — REFINED by R-4310 here; its HISTORY keeps the first "flow on CGF" design
  - docs/designs/training/DESIGN_Training_Data_And_Rules.md — §32–§35 the station flow; §41 CL-1 / CL-3 the CGF node's training (`CgfTraining`, CE-4761 part 2)
  - docs/DESIGN_Node_Roles_And_Policies.md — the brain / muscle split
  - HANDOFF_Coordinator_To_UI_Self_Training_Start.md — CE-4814, the Start-surface button (in progress on ui); this batch puts the same button on the CGF node
-->
# HANDOFF coordinator → ui: SELF-TRAINING on the CGF BRAIN NODE with its UI, the muscle nodes separate (CE-4815 — a FRAME: design first)

**Dispatched at:** the `coordinator` commit that adds this file. ⭐ Your scope is FROZEN at that sha; documents that change after it are FYI only. A later change that INVALIDATES an item ⇒ stop that item and report it (R-106).

🔒 **User, `2026-12-02` (R-4310, refining R-1059):** *"It should work also in the situation when the brain node and muscle node are not all in one, but two separated processes. In such a case, the self-training is controlled from the brain node."* · *"What I meant was the cluster where CGF is not run headless but with full UI, and the brain is a separate node … brain separate from muscle nodes connected over the network."*

⭐ **This is a FRAME** (CLAUDE.md "WHO DESIGNS"): you design the details in the trainee design §19a (UML incl. the module diagram — who composes the station on which host, who ticks it), INVENTORY (graph + grep), a claim table; large decisions to the user with leans before building.

## Measured (`2026-12-02`)

| fact | where |
|---|---|
| the CGF node WITH UI composes a full window manager, the rules UI and the scenario / run menu | `CgfSubsystem.RegisterWindows` (`:1270`), `RulesBundle` (`:1341`), `IProvidesRunControls` (`:245`) |
| the CGF node already hosts the training SERVICE and the deploy server's trainee gate (+ the HTTP host / web app when `HROT_TRAINING_HTTP_PORT` is set) | `Hrot.CGF/CgfTraining.cs` (CE-4761 part 2, data-and-rules §41) |
| the trainee STATION (seats, `TrainingFlow`, the station port, the screens, the end-of-run owner, the training debug routes) is composed ONLY by the editor | `EditorSubsystem` (`TrainingStationOfSeat1` `:510`, `TrainingStationScreens.Register` `:6276`, `SelfTrainingStationFlow` `:508`); `DebugApiService.Training.cs` |
| the first §19a.4 design ("the flow on CGF, the Player a remote screen") had 3 blockers — all about a REMOTE station (a Player world without `DeployRole` / `SpawnArea` / `EpisodeTag` / `EvaluationClose`; no service client; the HTTP host on `localhost`) | §19a.4 HISTORY. ⭐ Here the screens are IN the brain process: none of the three applies — say so, measured, in the design |

## Goal and leans

| # | question | ⭐ lean |
|---|---|---|
| C-1 | where the station lives | ⭐ on the CGF brain node, in its own process: seat 1 = the CGF node's station, its flow driving the node's own deploy flow against the node's own deploy server and service |
| C-2 | ONE composition, not two | ⭐⭐ extract the editor's station composition (seats + flow + `ITrainingStation` port + `TrainingStationScreens` + `IStationFlow` end owner + the `Self-training…` command + the `/training/*` routes) into ONE composer BOTH hosts call — "make hosts agree by construction" (CLAUDE.md); ⛔ never a CGF copy |
| C-3 | what is NOT moved | the editor's all-in-one behaviour unchanged (R-1059 stands for it); no Player / remote station (R-1059 stands) |
| C-4 | the muscle | just network peers: the man's muscle runs on a muscle node as any unit's does — measure that a trainee's man spawned by the CGF deploy server moves, fires and is recorded with his muscle on another process |

## Acceptance — the proof (R-4277)

- ⭐ a MULTI-PROCESS run: one CGF brain node with UI (windowed under xvfb, or with its debug API) + one separate muscle node (`RUNBOOK_Cluster_Debugging_Over_Http.md` §1.2). Driven through the station's own routes (`POST /training/station` → `login` → `choose` → `start` → … on the CGF node) and judged by machine: the attempt is recorded ONCE with its verdict, the next step unlocked, the man's muscle on the OTHER process. ⚠ The scenario runner's cluster tier is one process (`--mode all`) and has no station actions (Feature Scenarios FS-8): either extend it (a grammar / runner item in your design) or ship the proof as a checked-in script whose verdict is machine-read — say which.
- ⭐ on the CGF node's idle Start surface the `Self-training…` button (CE-4814) appears too — by the shared composition, not a second registration.
- the editor's `tr-station-screens`, `tr-start-self-training` (CE-4814) and `tr-nav-go` unchanged.

## Order

After CE-4814 (the button) lands — it is the piece C-2 shares.

## Tracker

[CE-4815](../Blueprint_Issues_Tracker.md). Ruling [R-4310](../RULINGS.md). New findings from your block.

## Gates (rule 8)

One row per gate, `--no-build` column, reds proven pre-existing at a named base sha, display rails under `xvfb-run -a`, the multi-process proof's verdict, `tracker-counts.py --check`. Fold the as built into §19a.4 (R-4310 beside R-1059).
