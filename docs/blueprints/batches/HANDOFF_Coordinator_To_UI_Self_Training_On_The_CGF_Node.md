<!--STATUS
state: LIVE
updated: 2026-12-02
current-answer: whole file
related-designs:
  - docs/designs/training/DESIGN_Trainee_Training_And_Assessment.md — §19a the station screens; §19a.4 R-1059 (self-training stays in the editor) — REFINED by R-4310 here; its HISTORY keeps the first "flow on CGF" design
  - docs/designs/training/DESIGN_Training_Data_And_Rules.md — §32–§35 the station flow; §41 CL-1 / CL-3 the CGF node's training (`CgfTraining`, CE-4761 part 2)
  - docs/DESIGN_Node_Roles_And_Policies.md — the brain / muscle split
  - ../../DESIGN_Subsystem_Composition_Unification.md — OWNS host composition: the shared node bootstrap (§2), the UI bundles (§2.1, §3.2 the standing constraint, §3.3), the role table (§4.1ag)
  - HANDOFF_Coordinator_To_UI_Self_Training_Start.md — CE-4814, the Start-surface button (in progress on ui); this batch puts the same button on the CGF node
-->
# HANDOFF coordinator → ui: ONE training composition + ONE station bundle for the editor AND the CGF node; self-training on the CGF brain node with its UI (CE-4815)

**Dispatched at:** `8d4d13c474` on `coordinator` (re-dispatched; the first dispatch `1d62bb65fa` was unstarted — rule 1a). ⭐ Your scope is FROZEN at that sha; documents that change after it are FYI only. A later change that INVALIDATES an item ⇒ stop that item and report it (R-106).

🔒 **User, `2026-12-02` (R-4310, refining R-1059):** *"It should work also in the situation when the brain node and muscle node are not all in one, but two separated processes. In such a case, the self-training is controlled from the brain node."* · *"What I meant was the cluster where CGF is not run headless but with full UI, and the brain is a separate node … brain separate from muscle nodes connected over the network."*

⭐ **This is a FRAME** (CLAUDE.md "WHO DESIGNS"): you design the details in the trainee design §19a (UML incl. the module diagram — who composes the station on which host, who ticks it), INVENTORY (graph + grep), a claim table; large decisions to the user with leans before building.

## Measured (`2026-12-02`)

| fact | where |
|---|---|
| the CGF node WITH UI composes a full window manager, the rules UI and the scenario / run menu | `CgfSubsystem.RegisterWindows` (`:1270`), `RulesBundle` (`:1341`), `IProvidesRunControls` (`:245`) |
| the CGF node already hosts the training SERVICE and the deploy server's trainee gate (+ the HTTP host / web app when `HROT_TRAINING_HTTP_PORT` is set) | `Hrot.CGF/CgfTraining.cs` (CE-4761 part 2, data-and-rules §41) |
| the trainee STATION (seats, `TrainingFlow`, the station port, the screens, the end-of-run owner, the training debug routes) is composed ONLY by the editor | `EditorSubsystem` (`TrainingStationOfSeat1` `:510`, `TrainingStationScreens.Register` `:6276`, `SelfTrainingStationFlow` `:508`); `DebugApiService.Training.cs` |
| the first §19a.4 design ("the flow on CGF, the Player a remote screen") had 3 blockers — all about a REMOTE station (a Player world without `DeployRole` / `SpawnArea` / `EpisodeTag` / `EvaluationClose`; no service client; the HTTP host on `localhost`) | §19a.4 HISTORY. ⭐ Here the screens are IN the brain process: none of the three applies — say so, measured, in the design |

## ⛔ The divergence this batch fixes — measured `2026-12-02` (🔒 user: *"we always keep and try to maintain the direction that the bootstrap process is unified and shared … The CGF and the editor should largely share the bootstrap, including the registration of these two"*)

| claim | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| the NODE half is shared | ✅ both `EditorNodeBootstrapper` and `CgfNodeBootstrapper` derive from `SharedApplicationBootstrapper` and resolve through the ONE `RoleCapabilityTable.Plan`, the deploy-server slot included (the editor's no-election `local: true` is role-justified: networkless) | ✅ `DESIGN_Subsystem_Composition_Unification.md` §2, §4.1ag |
| ⛔ the training SERVICE composition is written TWICE | `CgfTraining.Compose` (`Hrot.CGF/CgfTraining.cs:26-36`, CE-4761 part 2) builds host + gate + HTTP + server pack; `EditorSubsystem.cs:1659-1668` and `:1923-1926` build the same inline — the gate's construction (the station-id lookup, `ValidateParams`, `CloseEvaluation`) is the same code twice. Only the editor's per-verify-run `TrainingHostSlot` differs | ⛔ ruling 9 / CLAUDE.md "SHARED AND UNIFIED": one place a thing is composed |
| ⛔ the trainee STATION is wired INLINE in the editor | seats, flow, port, `TrainingStationScreens.Register`, the end owner, the `/training/*` routes — `EditorSubsystem` (`:472`, `:508-515`, `:6276`), `DebugApiService.Training.cs`; the CGF node has none | ⛔ the UI half composes through BUNDLES (§2.1, §3.3: "a host composes a LIST"); the seam `IUiBundle` + `UiBundleHost.Compose` exists and both hosts use it — `RulesBundle` is the precedent (`CgfSubsystem.cs:1364`) |

## The items (user `2026-12-02`: *"yes, amend CE-4815 that way"* — these REPLACE the earlier frame's leans C-1…C-4)

| # | build | ⭐ done when |
|---|---|---|
| **C-1** | ⭐⭐ ONE `TrainingComposition` (host + gate + opt-in HTTP + the server pack), in a shared assembly both hosts reference — it REPLACES `CgfTraining` and the editor's inline copy; the editor's per-run `TrainingHostSlot` is an OPTION of it, the CGF its default; `HostRole` a parameter. Both bootstrappers get the gate / server pack from it — ⛔ no second construction left | a rail: `EditorNodeBootstrapper` and `CgfNodeBootstrapper` resolve the gameplay server with a gate from `TrainingComposition` (asserted on the CONSTRUCTED objects — the forwarding-rail pattern); `grep "new TrainingGate("` finds ONE production site; the existing training rails (`CgfTraining` / the editor's gate rails) moved, not lost |
| **C-2** | ⭐⭐ the trainee STATION as ONE `TrainingStationBundle : IUiBundle`, composed by BOTH the editor and the CGF node through `UiBundleHost.Compose` — it carries the seats, the flow, the station port, the screens (`TrainingStationScreens.Register`), the end owner (`IStationFlow`), the `Self-training…` command (CE-4814's — so it lands on BOTH Start surfaces by construction) and the `/training/*` routes. It registers NO module, global system, translator or participant (§3.2's standing constraint); the flow's needs (the deploy flow, the cluster view, the service) come in through the bundle's deps, each host passing its own — ⛔ no `if (host == …)` (ruling 58) | a rail in the "composed once" shape: both hosts compose the same bundle type (asserted on the constructed host); the editor's `EditorSubsystem` no longer constructs `TrainingSeats` / `EditorTrainingStation` / `TrainingStationScreens` itself |
| **C-3** | the self-training run on the CGF brain node with UI, the muscle on a separate process (R-4310) | the acceptance below |
| **C-4** | fold-back: both divergences and the fix into `DESIGN_Subsystem_Composition_Unification.md` (an as-built section beside §4.1ag) and the trainee design §19a | the sections exist and cite this batch |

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
