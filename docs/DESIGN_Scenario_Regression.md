<!--STATUS
state: LIVE
build-state: BUILT (slice 1, 2026-10-22, §8) — the ENGINE verifier (§2, §8): a Verify mode of the film director's runner, /director/verify routes, and --verify on the command line. ⛔ The Python proof of concept is SUPERSEDED (user, 2026-10-22: "not as a Python … supported by the engine")
updated: 2027-01-02 (ship — CE-13487 / CE-13490) · 2026-12-28 (§3 a scenario's story never lives in `do` orders — the Trigger + the catalogue rail, CE-2618) · 2026-12-28 (§24 a dry run's exit is a counted world reset, CE-6686) · 2026-12-26 (§24 the run's time across a mid-run world load, CE-6655) · 2026-12-25 (§23 regression at scale — smoke canaries, mechanism groups, bisection, history; R-4441) · 2026-12-25 (a terrain import inside a run is progress; a void run is reported VOID — CE-3876) · 2026-12-23 (a flaky row is judged on the CLUSTER tier — repeating the bit-deterministic editor tier is ONE sample; drone, CE-2341) · 2026-12-05 (§3 the scripted aim looks from the weapon sight head for a WeaponSight console, CE-8333) · 2026-12-03 (§10-3b an episode run under H5 — RuleEdit recorded, the trainee's identity derived, every verify child staged privately; CE-4792, CE-4819) · 2026-11-29 (§13 the training grammar part 1 — check-in, clock, the training cue; CE-4723) · 2026-11-29 (§12 stations 2…N in the editor tier — FS-G5, CE-4724) · 2026-10-27 (§10-3a / §10-4 re-run after backend's fixes — H5 and H1b green on ua-civ-melee) · 2026-10-27 (§7 the run after the 10-25/26 merges — a layout change at t = 0 hides later drift) · 2026-10-26 (§10-3a H5 built and measured live — the review shows the live run; CE-4056, CE-4057 found) · 2026-10-26 (§4 a per-run request id by meaning — CE-3334, R-4090) · 2026-10-26 (§10-2 the harness after DAR — RH-3 superseded, H1b on the sim axis after P1, H5 the review phase, H2 the wire — R-4086) · 2026-10-26 (§10-1 H1 split: H1a the recording's data now, H1b the control after CE-4051…4053 — R-4085) · 2026-10-26 (§10-0 step 0 measured: RH-3's premise false — CE-4051…CE-4054; H1 stopped pending the user) · 2026-10-26 (§10 approved, R-4084) · 2026-10-26 (§10 — the replay harness H1–H4, CE-4045: the product's replay through the master, a stepped LIVE run as the reference, leans RH-1…RH-10) · 2026-10-25 (§9 approved, R-4077: the gaps land in the shared predicate model) · 2026-10-22 (second pass — the engine owns it: Verify mode, HTTP, command line; R-4066) · 2026-10-22 (first version, coordinator, CE-4042, R-4065)
current-answer: ⭐ §25 Living City S0 cues (CE-13290, READY-TO-BUILD) · ⭐ §24 the run's time across a mid-run load (CE-6655, BUILT) · ⭐ §23 regression at scale (R-4441, DESIGN) · ⭐ §7a is a verdict repeatable (CE-4853, measured) · ⭐ §19 the gunner's handles in a scripted station (CE-4777, READY-TO-BUILD) · ⭐ §18 the episode do-row and cue (CE-4767, READY-TO-BUILD) · ⭐ §17 the heading cue + the after-the-end refusal (CE-4774/4775, READY-TO-BUILD) · ⭐ §16 a body-less station operates its own station's devices (cabins, READY-TO-BUILD) · ⭐ §15 `"live": true` (CE-4759, READY-TO-BUILD) · ⭐ §14 the fake-replica do-row (FS-G6, BUILT — see its AS BUILT) · ⭐ §13 the training grammar part 1 (CE-4723, BUILT — see its AS BUILT) · ⭐ §12 stations 2…N (FS-G5, CE-4724, BUILT — see its AS BUILT) · ⭐ §11 the two-tier suite (BUILT §11.5; RT-7 partial → CE-3466) · §0 the user's rulings · §1 the picture · §2 classes · §2a one run · §3 the checks grammar · §4 the golden · §5 which scenarios get what · §6 inventory · §7 measured · §8 the build · §9 the grammar's gaps (approved) · §10 the replay harness H1–H4 (APPROVED R-4084, building) · ⭐ §10-2 the re-cut after DAR (R-4086) — read it before §10's RH rows
stale-below: none
known-rot: §10 RH-3 (replay seconds = sim seconds) — SUPERSEDED by R-3056 / R-4086 (the replay clock stays wall; a sim seek is atSimSeconds) · §10-1 "H1b after CE-4051…4053" — those are fixed / ruled; H1b now waits for DAR P1 (§10-2) · §10 RH-1's "EnterReplay through Idle" is no longer the only product path — a REVIEW replays the run in place (H5, §10-2)
known-conflict: blueprints/DESIGN_Smoke_Suite.md says "do not build a DSL" — written for a different shape (one entity, one behaviour, panel checks; the JSON TestScript kept for cluster/DDS/replay). checks.json EXTENDS the film takes' anchor grammar, which is already built and read by the engine (AnchorBook); it is not a new language. Not reconciled with the Smoke Suite's author — named here so a reader sees both.
related-designs:
  - designs/urban-incident/DESIGN_Urban_Incident_Response.md — its §5 rows marked (G) need new grammar: share of units within a radius, distance change, inside a building, facing, SUMO edge state, a wire bit
  - designs/group-maneuvers/DESIGN_Combat_Realism_Pack.md — OWNS the `realism` / `realismOff` keys (rows merged by ScenarioChecks.Parse) and the `flicker` / `slow` cues
  - designs/training/DESIGN_Marksmanship_Training.md — §25 is the first feature judged by §11.6's multi-process tier (the brain's records and the muscle's pop-up state across CGF + SimHost)
  - DESIGN_Simulated_User_Input.md — OWNS driving the REAL UI (injected input, HUD / ImGui by name); its §8 moves the scripted station's and the fake replica's input into the presentation world A (TI-1) and adds the `ui:` do-row (TI-4)
  - designs/training/DESIGN_Training_Feature_Scenarios.md — the training feature-test catalogue; §3 asks THIS grammar for training / clock / episode do-actions, the training and view cues, stations 2…N and a fake replica (FS-G1–FS-G8)
  - designs/training/DESIGN_Training_Data_And_Rules.md — §7 D-2 asks for a `training` do-action and a `training` expect row (the flow's state, the training store), so training scenarios are machine-judged
  - designs/devices/DESIGN_Simulated_Devices.md — OWNS the scripted-trainee grammar's purpose (§5a: possess / view / control / pause, atPausedFrame, memory, hud — S1e-2) and the SD-S1 scenarios that use it
  - designs/group-maneuvers/DESIGN_Urban_Fight_Suite.md — OWNS the urban fight suite (squad v squad in a town) and its realism rubric; CE-2455 added still / for / fighting for it
  - designs/air-attack/DESIGN_Air_Combat.md — air combat: adds the `Defeated` outcome, the shot row's range and a `far` cue (§6)
  - docs/UX/DESIGN_Editing_UX.md — §3.9: plain-language condition templates for non-technical authors COMPILE to this one condition model (R-4121, R-4077)
  - docs/DESIGN_Scenario_Rules.md — SR-11: the checks grammar and evaluator are SHARED with scenario rules (an expect = a rule recording pass / fail); ConditionBook's editor-only path retires
  - DESIGN_Film_Production.md — §4: the overnight documentation drafts stills from this design's verdicts and the verify runs' recordings
  - DESIGN_Replay_Time_Axis_And_Review.md — OWNS the sim axis (atSimSeconds, ReplayTimeMap) H1b needs, the review (DAR) H5 tests, and §12 the wire H2 checks
  - DESIGN_Http_Control_Through_The_Cluster_Master.md — OWNS replay through the master (R-3053…R-3055: previews never record; the ordinary world replays; the sandbox retired from HTTP) — the path §10's harness tests
  - DESIGN_Replay_Census_H0.md — H0 of the replay harness (CE-4045): which types a recording must / must not hold; the replay mode this verifier grows (H1–H4) reads its verdicts
  - DESIGN_Director_Timeline_Editor.md — OWNS still keys (TE-10): a take's key captured as a PNG artefact by the Verify run; and the anchor kinds cross / enter / leave this design's checks.json may reuse
  - DESIGN_Checkpoint_And_Dry_Run_Restore.md — OWNS R1, the restore-equivalence oracle (§1k): this verifier run twice around a checkpoint written at T1 and restored in a second fresh process
  - DESIGN_Regression_Net.md — OWNS the golden-vs-assertion decision (D7: both, paired), "capture on a FIRST load in a FRESH process" (§6 ④) and "never normalise to hide non-determinism" (N1). This design applies those three rules to whole scenarios
  - TESTING_Harness_And_Goldens.md — OWNS the golden workflow (where goldens live, the <FAMILY>_GOLDEN_CAPTURE switch, "a regenerated golden is a DIFF you must read"); this design's switch is SCENARIO_GOLDEN_CAPTURE
  - DESIGN_Film_Director.md — OWNS the take files, their anchor grammar and AnchorBook (the in-engine per-step cue reader) and the DirectorRunner (load, step once per frame, report); checks.json reuses the grammar, phase 2 reuses both classes
  - blueprints/DESIGN_Paused_And_Stepped_Execution.md — OWNS why a stepped run repeats (CE-3293, R-3036, R-3038; §7e: HTTP-paced = batched stepping) and the open reload leak (CE-3294) that forces a fresh process per scenario
  - DESIGN_Deterministic_Network_Ids.md — OWNS why network ids repeat across runs (§11: the authority resets to 1000 per world), so a golden may name entities by id without masking
  - DESIGN_Utility_AI_Demo_Scenarios.md — OWNS the per-scenario live checks (scripts/utility-demo-check.py, against the --mode all cluster) and their in-process twins; checks.json is where their conditions move as data
-->

# DESIGN — scenario regression: does every scenario still run as it used to?

### ✅ A TERRAIN IMPORT NO LONGER VOIDS A RUN; A VOID RUN SAYS SO *(CE-3876, backend, `2026-12-25`; aero's `NOTE_Aero_To_All_Terrain_Reimport_Blocks_The_Harness.md`)*

| | as built |
|---|---|
| 📐 the cause | a first-use terrain import (~170–220 s; any importer-revision bump re-imports every terrain) runs in the master's STAGING, while the load transition is PARKED (L8) — before any node loads. Its stage reports (`LoadProgress.ReportDetail`, CE-11040) reached nothing there, so the cluster's load text stayed empty and the director's 30 s stall clock voided the run; each retry restarted the import |
| ⭐ ① the import is progress | `AssetPrefetchProcessManager` runs the staging under the master's `StagingProgress` (one per master, keyed on its bus); `ClusterMaster.Readiness` publishes *"staging the scenario: import navmesh 412/1000"* while parked, and the cluster is not play-ready while it stages ⇒ the one load text every watcher reads moves. ⛔ No longer window: a hung import still reports nothing and is still caught at 30 s. Rail `ClusterMasterFanOutTests.CE3876_*`. 📐 Proved live: `airfield` deleted, `tut-15-the-sortie` imported it in 182 s inside the run and passed |
| ⭐ ② VOID is reported | the child already marks its item `void` (CE-15004); the parent now lists it under `"void"` in `summary.json` (not `"failed"`), prints `VOID`, writes a JUnit `<error type="void">` (not a `<failure>`), and the `JOBS` merge does the same. ⚠ The exit code stays non-zero: a void run is never a pass. Rail `VerifyCommandScenariosTests.CE3876_*` |
| ⭐ the litter | the next import of a terrain, under its machine-wide lock, removes `<name>.import-*` folders untouched for 2 min (`SourceImport.SweepAbandoned`). Rail `SourceImportTests.CE3876_*` |

### ⛔⛔ CONCURRENCY VOIDS A RUN — **on the EDITOR tier too, not only the cluster** *(drone, measured `2026-12-24`)*

📌 Two scenario processes at once on this VM ⇒ one of them comes back **`status: failed`, `steps: 0`, `sim 0 s`** after a long wall time, with `runProblems: "the preview did not start"`. 📐 Measured: `nv-wade-ashore` ran beside the 41-scenario naval sweep and returned **0 / 0 after 243.5 s wall**; the three run beside it that did start were healthy (`nv-quay-climb` 3/3 at 7201 steps, `nv-swim-round-the-hull` 4/4 at 9001, `nv-unordered-no-swim` 3/3 at 12001).

⚠ **An earlier note recorded this for the CLUSTER tier only** (`JOBS=2` ⇒ *"never reached OperatingLive"*). ⇒ ⭐ it is the harness, not the tier: **run scenarios one at a time**, and when wall-clock matters, split the LIST across runs that do not overlap in time rather than running two at once.

| ⭐ the checkable habit | |
|---|---|
| ⭐⭐⭐ **read `steps` before reading the verdicts** | a real run has thousands (7 k–12 k above); **`steps: 0` is a VOID run, never a failing scenario** — ⛔ reporting it as a red is the mistake this guards |
| ⭐⭐ **a void run is DISCARDED and re-run, not reported** | ⛔ and never counted in a gate table |
| ⚠ `0 / 0 verdicts` has the same shape as a scenario whose checks did not load | ⭐ `steps` tells them apart |


## 0. The user's rulings (R-4065, R-4066)

🔒 **User, `2026-10-22`:** *"a system that checks whether the scenarios are still running as they used to run before … based on
reproducibility, determinism of stepped scenario execution, and checking that the scenario ends up in the same state as it was recorded
before … define for each scenario what the success conditions are, not just as text, but also as some fixed rule that are automatically
verifiable"* · *"running a new process per scenario is actually a good idea until we fix it. Checking in editor is sufficient for now.
We should make a proof of concept, not on all 94 scenarios, but just a few"* · *"Not all scenario needs one [a golden], because not all
scenarios are checking a concrete feature. Some are just plain demos that mix too many things together."* · **R-4066:** *"this regression
test support is written not as a Python, but it is supported by the engine and can be controlled from AI debug HTTP. As well as started
from a command line."*

| ⭐ decided | |
|---|---|
| **two halves, paired** (Regression_Net D7) | **conditions** say *is it right?* (intent, they survive a re-record); the **golden** says *did anything change?* (behaviour) |
| **the engine runs it** (R-4066) | a **Verify** mode of the film director's `DirectorRunner` — the one place that loads a scenario, enters the preview and steps it once per frame. Three remotes: `POST /director/verify` (AI debug HTTP), `--verify` (command line), and the panel later |
| **the editor's stepped preview** | the run that repeats (R-3035/R-3038). ⛔ The cluster is not judged here — its live checks stay its acceptance |
| **a fresh process per scenario** | until CE-3294 (a system's per-entity state outlives a reload) is fixed. `--verify a,b,c` runs each scenario in a child process of its own |
| **a golden only where a scenario shows ONE feature** | a demo that mixes many things carries conditions only (§5) |
| ⭐ **a feature test runs on a LIGHT terrain** *(user, `2026-12-22`: "stechovice is one the heaviest showcase terrain. for feature tests i suggest using much lighter ones (create those if needed) to speed up all the tests")* | ⭐ the smallest terrain that has the feature's ground: a synthesized one (`coast`, `te-osm-bridge`) or a CUT of a real one (`hrot-terrain-synth --crop SRC --box … --name …`, `TerrainCrop`: its heights, water, woods and trees in the box; no buildings or roads). ⛔ a showcase terrain (Štěchovice: 4 × 4.3 km, 4 822 buildings) only for a showcase. 📐 the same boat route: 2 192 s on Štěchovice — `nav-river-to-reservoir` on `vltava-reach` (a 1.53 km cut) instead |

## 1. The picture

```mermaid
graph TD
  subgraph data["per scenario, in git — beside scenario.json"]
    CK["scenarios/&lt;s&gt;/checks.json<br/>(conditions, actions)"]
    GD["scenarios/&lt;s&gt;/golden.json<br/>(only where §5 says)"]
  end
  CLI["Hrot.ClusterRunner --mode editor --headless<br/>--verify a,b [--verify-capture] [--verify-report f]"]
  HTTP["POST /director/verify · GET /director/status<br/>GET/PUT /director/checks/{scenario}"]
  subgraph editor["the editor (one process per scenario from the CLI)"]
    ES["EditorSubsystem<br/>(starts the verify run when Idle; exits with its verdict)"]
    DR["DirectorRunner — Verify mode<br/>load → preview paused → ONE step per frame"]
    SV["ScenarioVerification<br/>(one per scenario)"]
    CB["ConditionBook"]
    AB["AnchorBook (existing) — the shared cues"]
    GL["ScenarioGolden"]
    DS["DebugApiService (existing)<br/>DumpEntity · EditEntityComponent · CombatReport"]
    DIFF["ComponentDiffService (existing)"]
  end
  CLI -->|"parent: one child per scenario"| CLI
  CLI -->|"HROT_VERIFY + a debug port"| ES
  HTTP --> DR
  ES -->|"Play(Verify)"| DR
  DR -->|"every step: Observe, due actions"| SV
  SV --> CB
  CB -->|"near task side health embark gesture hit"| AB
  CB -->|"shots, blasts, field values"| DS
  SV -->|"do: set a component"| DS
  SV --> GL
  GL -->|"snapshots"| DS
  GL --> DIFF
  SV --> CK
  GL --> GD
```

*What the picture shows that prose would hide:* the verifier adds **no second way** to load, step, dump or edit — every arrow into the
world ends in a class that already exists (`DirectorRunner`'s loop, `AnchorBook`'s cues, `DebugApiService`'s dump and edit, `CombatReport`'s
shot rows, `ComponentDiffService`). ⚠ The dump and the edit live in `DebugApiService`, which the editor builds only when a debug port is set
⇒ `--verify` **sets one** (a free port) so the command line needs nothing else, and an HTTP client can watch the run.

## 2. Classes

```mermaid
classDiagram
  class DirectorRunner {
    <<existing — gains Verify>>
    Play(PlayRequest)
    Tick()
    Status()
  }
  class PlayRequest {
    <<existing — gains Verify>>
    Verify : VerifyOptions?
  }
  class VerifyOptions {
    Capture : bool
  }
  class IVerifyWorld {
    <<interface>>
    Units() name→networkId
    Components(networkId) JsonNode
    Shots() JsonArray
    Blasts() JsonArray
    SetComponent(networkId, type, patch) error?
  }
  class ScenarioVerification {
    Observe(world, units, rel)
    ApplyDue(rel)
    Finish(rel) VerifyReport
  }
  class ConditionBook {
    Observe(rel)
    Times : name→t
    Verdicts(rel)
  }
  class ScenarioGolden {
    Snapshot(rel)
    Compare(golden) differences
    ToJson()
  }
  class ScenarioChecks {
    RunFor
    GoldenEvery
    Anchors : name→CheckCue
    Do : CheckAction[]
    Expect : Expectation[]
  }
  class CheckCue {
    Spec : AnchorSpec
    Where : field→(op, value)
    Path, Op, Value, Quantifier
  }
  class Expectation {
    Name
    Cue | Never
    AtEnd
    After, Before : AtExpr
  }
  class CheckAction {
    Name
    At : AtExpr
    Who, Component, Patch
  }
  class AnchorBook {
    <<existing — Film Director>>
    HoldsFor(spec, world, units, names)$
  }
  class ComponentDiffService {
    <<existing — ReplayBrowser>>
    ComputeTreeDiff(before, after, epsilon)
  }
  class TakeStore {
    <<existing — gains checks and goldens>>
    LoadChecks(scenario)
    LoadGolden(scenario)
    SaveGolden(scenario, json)
  }
  DirectorRunner --> PlayRequest
  PlayRequest --> VerifyOptions
  DirectorRunner "1" --> "0..1" ScenarioVerification : the item playing
  ScenarioVerification --> ConditionBook
  ScenarioVerification --> ScenarioGolden
  ScenarioVerification --> IVerifyWorld
  ScenarioVerification --> ScenarioChecks
  ScenarioChecks *-- CheckCue
  ScenarioChecks *-- Expectation
  ScenarioChecks *-- CheckAction
  ConditionBook ..> AnchorBook : the take's cues
  ConditionBook ..> IVerifyWorld
  ScenarioGolden ..> ComponentDiffService
  ScenarioGolden ..> IVerifyWorld
  DirectorRunner ..> TakeStore
```

*What the class picture shows:* `CheckCue` WRAPS the take's `AnchorSpec` — the seven state cues (`near task side health embark gesture
hit`) are judged by `AnchorBook`'s own code (made callable as `HoldsFor`), and the verifier adds only what a take never needed: `field`
(any component value by path), `where` on a shot or blast row, the windows, `never` and `atEnd`. `IVerifyWorld` is the seam the rails fake
(no editor), as `IDirectorHost` is for the runner.

## 2a. One run

```mermaid
sequenceDiagram
  participant C as CLI parent (--verify a,b)
  participant P as editor process (one scenario)
  participant E as EditorSubsystem
  participant R as DirectorRunner (Verify)
  participant V as ScenarioVerification
  participant W as IVerifyWorld (DebugApiService)
  C->>P: spawn --mode editor --headless --verify a (HROT_VERIFY=a)
  E->>R: Play(Reel a, Verify) once the cluster is Idle
  R->>R: load a from its file, wait ready, enter preview PAUSED
  R->>V: new(checks of a, golden of a)
  loop one step per frame until runFor
    R->>V: Observe(rel) — anchors, expectations, never, snapshot when due
    V->>W: shots / blasts / components it needs
    R->>V: ApplyDue(rel)
    V->>W: SetComponent (an action due at this step)
    R->>R: StepOnce()
  end
  R->>V: Finish(rel) — atEnd, verdicts, golden compare or capture
  E->>E: print the report, write --verify-report, ExitCode = 0 or 1
  E->>P: RequestAppExit (ordered teardown)
  P-->>C: exit code + report
  C->>C: next scenario … then the summary and the overall exit code
```

*What the sequence shows:* an action lands on its **exact step** (the runner steps once per frame, so every frame is a step boundary), and
the verdict leaves the process **by its exit code** — the command line and a CI job need nothing but the binary.

## 3. The checks grammar (`scenarios/<s>/checks.json`)

| key | meaning |
|---|---|
| `runFor` | seconds of sim time from the load — ⭐ CE-6655 (§24): monotonic across a mid-run world load |
| `golden` | `{"every": s}` — a snapshot every s seconds and at the end; `false` — conditions only (§5) |
| `anchors` | named cues whose first time other entries refer to (`"after": "riot"`, `"at": "contact+2"`) — the take's anchors |
| `do` | `{"name"?, "at": t, "set": {"who", "component", "patch"}}` — what the old live checks did by hand (17 of 81 wound a man or set an attribute); a named action's time is a name too · ⭐ CE-3494 F3: `"order": {"who", "kind", …}` — an operator order, the item `POST /orders` takes (the same service); `"resume": "<who>"` — resume a held mission plan (`POST /missions/{id}/resume`). ⭐ CE-11061: `"revive": "<who>"` — revive the unit (the Unit form's Revive, `POST /entities/{id}/revive`). Exactly one of `set` / `order` / `resume` / `revive`. ⭐ CE-13146 (ship, `2026-12-22`): in an order's `params` a unit is named `"unit:<name>"` (`"vehicle": "unit:Blue Bus"`) — a scenario GUID is resolved only at a load and named nobody in an order. ⭐ The verifier applies an action between steps — a paused frame — so an order takes effect at the next step (Unit Intent R1). 📌 `intent-order-while-paused`, `plan-held-by-order` · ⭐ CE-13143 (aero, `2026-12-22`): `"report": {"who", "kind", "subtype"?, "at"?: [x, y, z], …}` — the unit reports to its superior as its staff would (the body of `POST /entities/{id}/reports`), 📌 `af-hq-sortie`: a platoon asks for fire support again at a set time |
| ⭐ `$doOrdersAreOperatorInputs` | ⛔⛔ **CE-2618 (`2026-12-28`, user: *"triggers are fine, convert the rest and add the check"*) — a scenario's STORY never lives in `do` rows.** A `do` row plays only under `--verify`; a live run (editor, cluster, Unreal) reads only scenario.json, so a demo whose boats are sent by timed `do` orders stood idle there (📌 12 of the 13 the user watched in Unreal). ⭐ A timed order to a unit (`order` kind `behavior` / `move`, numeric `at`, no `after`) belongs in a scenario **Trigger** ([DESIGN_Scenario_Rules](DESIGN_Scenario_Rules.md) §10: `when` ScenarioTime ≥ t, `do` Order) — `scripts/do-orders-to-triggers.py` moves them (a `move` becomes `Order.Move`). ⭐ `"$doOrdersAreOperatorInputs": "<why>"` is the opt-out for a scenario whose orders ARE the test (an operator's order between steps, an order holding a plan). ⭐ Enforced: `ChecksJson.StoryOrderRows` (the one definition) + rail `ScenarioChecksTests.CE2618_NoScenarioCarriesItsStory_InTimedDoOrders` over every checks.json |
| `expect` | `{"name", <cue>, "after"?, "before"?}` holds once in the window · `{"name", "never": <cue>, …}` never holds in it · `{"name", <cue>, "atEnd": true}` holds when the run ends |
| `listener` | ⭐ R-4277: `[x, y, z]` — where an `audio` cue listens from (required by one; with `"windowed": true`) |
| `variant` | ⭐ CE-2511 (`2026-12-04`, [DESIGN_Scenario_Macros](DESIGN_Scenario_Macros.md) §17.2): with `"live": true`, the RUN VARIANT the live load uses (`$variant`; a whole number ≥ 0) — a scenario that proves a variant's draw names the variant it proves, so the run is the same every time. Absent = 0 (as authored, AQ108 D24); a preview run is always as authored (refused without `live`). ⭐ Both tiers load it: the editor's live load and the cluster tier (`ClusterVerifyRunner` now sends `variant` too — before, the cluster tier's live load DREW one, so the two tiers judged different runs). 📌 `dt-variant-pick`, `dt-variant-only-faults` |
| `later` | ⭐ `[names]` (backend, `255920b93`) — units a trigger inserts DURING the run (a QRF macro, a respawned bot). The start-of-run cast check does not refuse them (nor a `*part` one of them carries); a cue that names one resolves it when it appears (`WorldUnits` re-indexes on a miss). Rail `Later_UnitsInsertedDuringTheRun_PassTheStartCastCheck` |
| ⭐ `load` | ⭐ CE-3880 (backend, `2026-12-25`; zones handoff ①, R-5079): `{"maxSeconds": s, "maxMb": mb}` (either, or both) — the LOAD's bounds, judged ONCE (`RunLoad.Judge`) at the moment the scenario starts running, one verdict per bound, kind `load`, its measure in `value`: **seconds** = the time from the LOAD's start (`Fdp.Core.LoadClock`, the world-boundary load; ⚠ zones CE-5103, 2026-12-25, cross-lane) to running, LESS the terrain import inside it; **MB** (⚠ CE-5136: not judged in the cluster tier, whose one process holds every node — a `skipped` row; the editor tier judges it) = the process's PEAK working set — and NOT judged (a `skipped` row with the reason) when an import ran in the process (user: a first import may need far more). The editor tier measures in its own fresh child; the cluster tier reads the node's `/diagnostics/architecture` `process` block once the run gate opens (`--mode all` = all nodes in one process). ⛔ No measure ⇒ red (`not measured`); ⛔ never in the golden (a load is the machine's); a scenario without the key is judged as before. Rails: `ScenarioChecksTests.CE3880_*` |
| ⭐ generate-if-missing (no key — a RECIPE beside the input sets) | ⭐ CE-3881 (backend, `2026-12-25`; zones handoff ②): before any tier runs, a scenario whose `terrainName` has NO input set (`assets/terrain-input/<t>/manifest.json`) but a committed recipe `assets/terrain-input/<t>.synth.json` — `{"preset": "<designed preset>", "args": ["--sparse"]}` — gets it generated through the ONE preset list (`SynthPresets`, also the `hrot-terrain-synth --preset` tool's), into a temporary folder moved into place under a lock; the run then imports it on first use (R-5079: not limited; CE-3876: it is progress). ⛔ The set is never committed (`.gitignore`: `assets/terrain-input/*` but the recipes). Rails: `ScenarioTerrainsTests` |
| `elements` / `where` (on a `field` cue whose `path` has ONE `*` part — `UnitSlotTable.Slots.*.Health`) | ⭐ (agg-behaviors, R-8320, `2026-11-16`) — the cue holds for a unit when at least `elements` (default 1) elements of that array satisfy the comparison; `where` (`{"CompositeSlot": [">", 0]}`, the `shot` cue's row filter) keeps only the elements it passes first — a fixed array's unused slots are all zeros. Rail `ScenarioChecksTests.R8320_AFieldPathWithAStar_CountsTheElementsThatHold` |
| `who` = a network id (`"who": "1007"`) on a `field` cue | ⭐ (agg-behaviors, R-8335, `2026-11-16`) — as the `near` / `task` cues already read one (`WorldUnits.Resolve`): an UNNAMED entity — a stochastic unit's split children carry no name — is judged by its number. ⚠ A number follows creation order: deterministic in a fresh run (the goldens repeat), but an entity added before it renumbers it — say which ids the scenario measured. Rail `ScenarioChecksTests.R8335_AFieldCueNamesAnUnnamedEntityByItsNetworkId` (red-proved: the id branch dropped) |
| `if` (on an `expect` row) | ⭐ `"<anchor / action / expectation name>"` (backend, `2026-11-03`) — the row is judged ONLY when that name happened in the run; else its verdict is **`skipped`** (ok, no time, printed `SKIP`). For a line about an event the run need not produce: 📌 Bridgehead's *"a civilian harmed fails the whole tree"* relied on an ACCIDENTAL harm that behaviors' fire-discipline fix (CE-2379) removed. ⛔ Not a way to silence a row the run SHOULD produce — that row keeps no `if`. Rail `If_ARowAboutAnEventThatDidNotHappen_IsSkipped_AndJudgedWhenItDid` |
| `close` / `far` on the CLUSTER tier | ⭐ CE-19004 (acro, cross-lane, `2026-12-24`) — every position comes from ONE `GET /entities` answer (its rows carry `position`), so the distance is of one frame. ⛔ Before, each unit was asked for by itself while they moved: jets 32 m apart in line at 150 m/s read as closer than 9 m. ⚠ The tier still samples only about once a second: two units passing each other fast need a wide `m` |
| ⭐ `do` — a scripted TRAINEE (S1e-2, `2026-11-28`) | ⭐ simulated devices ([DESIGN_Simulated_Devices](designs/devices/DESIGN_Simulated_Devices.md) §5a): `"possess": {"who", "station": 1}` — this node's station possesses the unit through the HTTP possess (`POST /entities/{id}/possess`) · `"view": {"station": 1, "source": "<device>" \| "none"}` — binds the station's view to a device the man operates (`OperatedDevices`) · `"control": {"station": 1, "press": "<button>" \| [buttons], "axis": {"0": v}, "aim": "<unit>" \| [x, y, z] \| {"at": <unit or point>, "offsetMm": [x, y]}, "sway": {"amplitudeMil": m, "hz": f, "seed": n} \| null, "hold": "<button>" \| [buttons], "release": "<button>" \| [buttons], "for": s}` — presses the VIEWED device's buttons by its TKB channel NAME (`DeviceDefDto.Channels`), holds axes, aims the look at a unit's centre or a point — ⭐ CE-8333 (`2026-12-05`): FROM where the trainee's camera is, so a console viewing through its weapon's sight (`DeviceViewMode.WeaponSight`) looks from the sight head (`FpsCameraDriver.WeaponSightPose`, the one function the view uses), never from the console box (in the fire-control cabin it sits 1 m under the roof gun, and that parallax laid every scripted line over the target); ⭐ B-1 (CE-4801, [DESIGN_Marksmanship_Training](designs/training/DESIGN_Marksmanship_Training.md) §14) the TEST AIM: the aim's object form adds `offsetMm` — a point on the plane facing the shooter at the aim point, x to HIS right, y up, in mm (an aim row resets it to its own, default 0); `sway` adds a seeded oscillation to the look, `yaw = A·sin(2π·hz·t + φ1)`, `pitch = A·sin(2π·1.37·hz·t + φ2)` (A in milliradians = A mm per metre of range, t = the scenario's relative SIM time, φ from `seed`, default 1), a row without `sway` keeps the previous one, `sway: null` or amplitude 0 stops it; refused at load: an unknown key, a negative amplitude, hz <= 0, an offset that is not two numbers; proof `scenarios/tests/mk-sway`; ⭐ SD-S4c `hold` keeps a button held DOWN (a trigger: the level a pad's held button sends) for `for` seconds (0 = until a `release` names it) and `release` lets go - a held FIRE crosses a pause · `"pause": {"frames": n}` — holds the sim time n frames while the frames go on. ⭐ `"atPausedFrame": k` instead of `at` lands a station action on the k-th paused frame. The station (`ScriptedStation`) sends one `DeviceFrameEvent` per operated device EVERY frame through `DeviceFrameSender` — the keyboard station's own sender. Only station 1 (the editor tier's own); a second station is SD-C's. Rails `ScenarioChecksTests.S1e2_*` |
| ⭐ `do` — a MALFUNCTION request (CE-2504, `2026-12-04`) | ⭐ [DESIGN_Malfunctions](designs/malfunctions/DESIGN_Malfunctions.md) §8b: `{"name"?, "at": t, "malfunction": {"who", "op": "start" \| "end", "kind", "severity"?, "for"?, "within"?, "expected"?, "row"?}}` — the INSTRUCTOR's request (`POST /entities/{id}/malfunction`, the same service; Source Instructor). A start names its kind; an end its kind (the newest live row) or its row. The request id is kept for the `request` cue. ⭐ `who` takes the trainee forms the cues take (CE-4644, `2026-12-08`): `trainee:<row>/device:<n>` is the check-in's n-th device (before, a trainee ref resolved to the MAN only, so a malfunction row could not reach a replica's device). 📌 `mf-refused-kind`, `mf-instructor-repair`, `wm-replica-no-banner` |
| ⭐ `after` + `frames` (on a `do` row, any kind) | a do-row lands on the N-th RENDERED frame after an EARLIER named do-row landed, instead of at a time: `{"name": "back", "after": "watch replay", "frames": 120, "ui": {…}}`. ⭐ Why: a product review (the trainee station's Watch replay, `DESIGN_Marksmanship_Training.md` §5c) freezes the live sim time and the verify run's `rel` then reads the REVIEW's own clock (measured ≈ 0.8 s, the recording's axis), so no `at` can follow it; `atPausedFrame` counts only inside a `do: pause`. Errors are named (`after` without `frames`, `frames` without `after`, either with `at` / `atPausedFrame`, `after` naming no earlier row). ⭐ One sampling rule rides with it: **a frame whose sim time does not advance (stands, or goes back as a review does) is sampled** — measured: without it the review is never seen by the expect book. A review the product starts mid-run is judged TIME-FREE: the `training` cue's `flow(n).review` (the editor time facade's Mode) and `flow(n).review.state` (the flow's state while a review is up) | |
| ⭐ `atPausedFrame` (on an `expect` row) | S1e-2: the row is judged ONLY on that paused frame of a `do: pause` (the sim time stands still there; its verdict kind is `pausedFrame:k`). ⭐ Inside a pause the book samples EVERY frame, so a `never` row with `"after": "<pause>", "before": "<pause>"` (the paused instant) is judged on every paused frame |

| cue `on` | holds when | judged by |
|---|---|---|
| `shot` | the n-th round `by` a unit (⭐ `CE-4805`: a NAME, or the trainee forms the field cues take — `trainee:<row>/weapon`, `trainee:flow(n)/weapon`; the shooter of a fire intent is his carried weapon, so `/weapon`), `at` a target, that `hit` one, `where` its row matches (`"penetration": [">", 400]`) — at its firing time; ⭐ `CE-4809` E-1 — a round at a FIGURE (a man) also carries `zone` (`head` · `torso` · `limb`) and `score` (FigureScoring), `hitPart` / `hitX` / `hitY` / `hitZ` (his `HitMarks` entry COPIED onto the record — §24 EO-1, so it reads after he is gone; the part id and the point inside its unit box), `markPart` (the part that names: `Head`, `Torso`, `ThighL` …), `figureRange` (m, Start → his torso centre at the shot) and, for a miss, `closest` = the man | `CombatReport.Shots` rows (the `/combat/shots` route's) |
| `figure` | ⭐ §24 EO-3 (CE-4809, backend `2026-12-03`) — a STATE cue on the ENGAGEMENT ROWS (`EngagementFigure`, one per figure of a trainee's lane; they outlive the figure and the course's removal): `{"on": "figure", "who": "<name>" \| "*part", "path": …, "op", "value"}` holds when ANY row whose name matches has `path` comparing true; `path` ∈ `name` · `site` · `noShoot` (0 / 1) · `seen` / `down` (bool) · `seenAt` / `downAt` (sim s, null when it has not happened) · `alive` (the figure's entity still stands) · `figure` (its network id while alive) · `count` (how many rows the name matches). 📌 `mk-engage-patrol` reads its rows after `episode.stop` has removed the men. A unit named here is listed under `later` like any inserted one | `CombatReport.FigureRows` (the `figures` array of the `/combat/shots` reply) · `IVerifyWorld.Figures` — ⭐ FC-S1 (CE-4824, `2026-12-05`) more row paths: `windows` (exposure windows, ≤ 4) · `windowOpen` · `window1From` / `window1To` (null while open) · `window2From` · `windowGap` (window 2's start − window 1's end, s) · `trackSamples` · `trackMeanMrad` (the tracking ring, mrad) |
| `report` | ⭐ `CE-4676` (backend, `2026-11-22`; the LLM commander): the n-th report the brain node's inbox SAW (`SquadReportLog`) — sent `by` a unit (the sender), `target` the addressee, `is` its kind or kinds (`Contact` · `Spot` · `Sitrep` · `Lace` · `Progress` · `Request`) — at the time the inbox took it. 📌 `"anchors": {"spotted": {"on": "report", "target": "Platoon", "is": ["Spot", "Contact"]}}` — the first SPOT into the platoon. ⚠ the editor tier only (a live repository; a cluster node's log is not served) | `ScenarioVerification.ReadReports` over `SquadReportLog` |
| `request` | ⭐ CE-2504 (`2026-12-04`, [DESIGN_Malfunctions](designs/malfunctions/DESIGN_Malfunctions.md) §8b): the LATEST outcome of a `malfunction` request a do-row sent to `who` has a status in `is` (`Applied` · `Refused` · `Pending`, or a list) and, with `reason: [op, text]`, a matching reason — `{"on": "request", "who": "Rangefinder", "is": "Refused", "reason": ["contains", "not in this type"]}` | the world's outcome log (`GET /edits/{requestId}`) |
| `blast` | the n-th burst `by` a unit, `where` it matches (`"warheadSource": ["contains", "M67"]`) | `CombatReport.Detonations` rows |
| `field` … `sinceEach` | ⭐ CE-13049 (the trench realism steer, row 2): `"sinceEach": {field cue}` — each unit is judged only FROM the first sample at which the inner field cue held FOR HIM, and from then on whatever it does (sticky per unit); `never {field z > 1.4, sinceEach {FightingPositionOccupant.Depth > 0.5}}` = "an attacker who got in never stands on top again". ⛔ Not `since` — that key names a TIME on `heading` / `grows` (CE-4774, CE-13290) | `ConditionBook.SinceOpen` |
| `blast` … `victims` | ⭐ CE-13049 (the trench realism steer): `"victims": {"who": names, "within": m}` — only the bursts with a LIVE unit of that name within `m` (0…15) of the burst point when it was first seen, hurt or not; `never {blast by Squad 2, victims Squad 2 within 5}` = "no friend in its radius" | the verifier records the live units within 15 m of each burst as it reads it (`ConditionBook.NearBurst`) |
| `field` | `who`'s component value at `path` (`Health.Current`, `CivilianState.Mode`) compares by `op` (`== != < <= > >= in contains`; value `"$now"` = the sim time) — for `any` (default), `all`, `atLeast:n` or ⭐ CE-13290 `atLeast:P%` of the units named (one parser, every cue that takes a `quantifier`) | the `/entities/{id}` dump |
| `near` `task` `side` `health` `embark` `gesture` `hit` | as in a take (Film Director §4) | `AnchorBook.HoldsFor` |
| ⭐ `near` with a HEIGHT — `"point": [x, y, z]`, optional `"dz"` | ⭐ (terrain, CE-3712, `2026-12-20`) — a row that gives a third coordinate is judged in 3-D: within `within` in plan AND within `dz` (default 1.5 m) of z; `[x, y]` stays 2-D. 📐 `ug-underground-post` F1 once "passed" with the man on the ground over the room (the cue was 2-D though the row wrote −3.8). ⚠ R-3150: z = 0 is a real height — a row that means "this spot on the ground" writes `[x, y]` (the 24 rows that wrote `[x, y, 0]` were made 2-D, their generators too: `gen-agg-scenarios.py`, `gen-front-line-terrain-scenario.py`). ONE test, `AnchorSpec.NearHolds` (the verifier, the live director, the recording's explanation). Rail `ScenarioChecksTests.CE3712_*` |
| `far` / `close` | ⭐ CE-13290: `quantifier` counts the units (`any` default · `all` · `atLeast:n` · `atLeast:P%`; the counted forms skip the dead), `for` is per unit; `from` may be `"@Key"`. With `any`: some unit `who` names is more than / within `m` metres of the unit `from` names (3-D, the nearest) or of `point` (horizontal) — CE-10002 (air lane) | ⭐ CE-9009: one position reader for both tiers (`ConditionBook.PositionOf`) — ⛔ before, these read only a live repository and never held in the cluster tier |
| `between` | ⭐ CE-9009 (convoy lane, cross-lane): some unit `who` names lies in the CORRIDOR from the unit `from` names to the unit `to` names — strictly between them along the line joining them (`margin` m at each end left to their own bodies, default 3) and within `m` m of it (horizontal). 📌 `"never": {"on": "between", "who": "*SUMO ", "from": "Escort 1", "to": "Escort 2", "m": 1.6}` — no traffic car in a convoy's gap; a car in the next lane (≈3.2 m aside) is outside a half-lane corridor | `ConditionBook.BetweenHolds` over `PositionOf` — the same reading in both tiers |
| `cover` | ⭐ CE-4672 (terrain, the street fight): for the LIVE units `who` names, `is: "in"` holds for a unit with a point of the terrain's cover database (the world's `ICoverProvider`, what the EQS cover search reads) within `m` (horizontal, within 2 m in height), `is: "open"` for one with none; `quantifier` counts them (`any` · `all` · `atLeast:n`). 📌 `"never": {"on": "cover", "who": "*Red Squad 1 ", "is": "open", "m": 3, "quantifier": "atLeast:2"}, "after": 60` — the line is in cover within its first minute. ⭐ `CE-8316` `"upright": true` — a unit lying PRONE uses the ground: it counts as in cover, never as standing in the open (📌 pc-corridor-fight's "never STANDS wholly in the open": a fire-and-movement half lies prone to suppress while the other bounds). ⚠ editor tier only (the cluster tier has no cover database: false there) | `ConditionBook.CoverHolds` |
| `fire` | ⭐ `CE-3904` (📄 [DESIGN_Flame_Weapons §9](designs/weapons/DESIGN_Flame_Weapons.md)): some fire spot burns within `within` (default 3) of `point` — its disc reaches that far; every `FireState` holder counts (a ground record, a building record, a wreck), through `FireZones.Collect` (the one formula). Under `never` it reads "no fire there". 📌 `{"on": "fire", "point": [304, 303], "within": 1, "before": 15}` — the house caught fire; `"never": {"on": "fire", "point": [304, 303], "within": 1}, "after": 60` — put out. ⚠ editor tier only (the cluster tier reports it `skipped`) | `ScenarioVerification.FireHolds` · ⭐ `CE-13495`: `strength: [op, value]` — the STRONGEST burning spot's intensity there (0 when none burns) compares: `["<=", 0.6]` it is down to six tenths; in a `never`, `[">", 0.95]` it never burns near full again |
| `exists` | ⭐ `CE-13113` (Water & Boats §10.6a rows 1 / 7): the LIVE entities `who` names — one with no health (a boat, a squad) counts while it exists, a dead man does not; `quantifier` counts them (`any` · `atLeast:n`); under `never` it reads "gone". 📌 `{"on": "exists", "who": "*W1 LCM", "quantifier": "atLeast:2"}` — two landing craft created; `"never": {"on": "exists", "who": "*W1 LCM"}, "after": …` — both gone. Both tiers | `ScenarioVerification.ExistsHolds` |
| `land` | ⭐ `CE-13113` (§10.6a row 5): for the LIVE units `who` names, `is: "dry"` holds for a unit whose position is NOT in the terrain's water (`BridgeLaying.InWater` — `TerrainWater`, the one water rule), `is: "water"` for one that is; `quantifier`, `for` per unit. 📌 `{"on": "land", "who": "*Alpha 1 ", "is": "dry", "quantifier": "all"}` — the squad is ashore. ⚠ editor tier only (the terrain) | `ScenarioVerification.LandHolds` |
| `touch` | ⭐ CE-18128: the hulls of two LIVE vehicles `who` names stand at least `m` metres inside each other (their footprints, turned as they are, on one level); people and groups the name matches do not count. 📌 `never` + `"who": "* strike "` = no two service vehicles run into each other | `ConditionBook.TouchHolds` — the editor tier (it reads the live world) |
| `inhull` | ⭐ CE-13490 (ship, `2027-01-02`): `{"on": "inhull", "who", "m", "for"?, "quantifier"?}` — a LIVE man on his own feet (no seat, no deck, in no doorway) stands at least `m` metres inside a vehicle's hull, on its level. 📌 `never {inhull, who: "*", m: 0.2}` = nobody stands in the middle of a car | `ConditionBook.InHullHolds` — editor tier only |
| `flicker` `"what": "heading"` + `max` | ⭐ CE-13461: a swing larger than `max` degrees is a turn (a street corner) and is not counted — 📌 no weaving: `never {flicker, what: heading, who: "* strike ", deg: 25, max: 70, changes: 3, over: 20}`; one dodge round a man is two swings | `ScenarioChecksTests.CE13461_Flicker_Heading_Max_*` |
| `flicker` `"what": "turn"` + `deg` + `m` | ⭐ CE-13461 (the user: *"270 left turn around the center of the same crossroad"*): a unit turned ONE way through more than `deg` without leaving the `m` metres it began to turn in — a circle inside a junction; a corner (90°), the way round a block and two turns with a stand between (into a yard and out of it) do not hold. 📌 `never {flicker, what: turn, who: "* strike ", deg: 200, m: 15}` | `ScenarioChecksTests.CE13461_*` |
| `flicker` `"what": "field"` + `path` · `close` … `"around": n`, `"gesturing"` | ⭐ CE-13436 (the user, watching `lc-showcase-square`): `flicker` counts the changes of ANY value that should be steady (`"path": "VehicleLights.Emergency"`, `changes`, `over`; `"mask": 1` = only that bit of it), beside `stance` and `heading`; `close` with `around` holds when at least n of the live units `who` names stand within `m` of the SAME `from` unit, and with `gesturing` only those making that gesture count. 📌 `never {close, who: Paramedic, gesturing: Treating, from: "*Market crowd", m: 2, around: 2, for: 3}` = one medic treats a casualty | `ScenarioChecksTests.CE13436_*` |
| `bunched` | ⭐ CE-4672: at least two LIVE units `who` names, and every one within `m` of their centre (horizontal) — a squad standing in a knot. ⭐ `men: N` (CE-2466, default 2): fewer than N live units is no knot — 📐 U2: the last two Red sharing one corner 2.8 m apart is a buddy pair, not a squad collapsed | `ConditionBook.BunchedHolds` over `PositionOf` — both tiers |
| `field` on a VECTOR | ⭐ CE-13472: a path that ends at 2 or 3 numbers, compared with one number, is its LENGTH: `"path": "SimVelocity.Linear", "op": ">=", "value": 0.9` is a speed |
| `still` | ⭐ `CE-2455` (the urban fight suite): for the LIVE units `who` names, a unit holds once he has stayed within `m` (horizontal) of where he settled for `for` s — moving further settles him again and restarts his time; `quantifier` counts them. 📌 `"never": {"on": "still", "who": "*Blue", "m": 1, "for": 20, "fighting": true}, "after": "contact"` — nobody in the fight stands frozen 20 s | `ConditionBook.StillHolds` over `PositionOf` — both tiers |
| `for` (any STATE cue) | ⭐ `CE-2455`: the cue holds only once it has held at every sample for `for` s; on a cue over units (`cover`, `still`, `field`) EACH unit counts only once IT has held that long — "a man stood in the open 15 s", never "the squad was open for 15 s, a different man each sample". ⛔ Not on an event (`shot` / `blast` / `hit`) | `ConditionBook.Lasted` |
| `fighting: true` (`cover` · `still` · `field` · `bunched` · ⭐ `far` / `close`, CE-2466) | ⭐ `CE-2455`: judge only units still IN THE FIGHT — alive and not incapacitated (`Injury.IsInTheFight`; on dumped components the same rule from `Health` + `InjuryThresholds`). 📌 A downed man lies still in the open: without it he reads as idle — the stair "stand-off" of `2026-11-20` was a dead man | `ConditionBook.InTheFight` |
| `exposed` | ⭐ `CE-2456` (the urban fight suite U1): for the LIVE units `who` names, a unit holds when some live enemy `by` names, still in the fight, SEES him now — the AI's own rule (`SightNow.Sees`, what the weapon fires on); `upright`: a prone man is not counted, ⭐ nor a man in a fighting position (CE-13206, user `2026-12-26`: *"firing over the trench lip counts as a firing position"* — his `FightingPositionOccupant`, written only while he stands in a bay or hole, feet below the ground); `quantifier`, `for` per unit, `fighting`. 📌 Why not `cover` in a town: a man inside or behind a building is safe with no cover point near — exposure is the doctrine's sin. ⭐ `CE-2459` `m`: only a man with NO cover point within `m` counts (terrain or a standing vehicle — the `cover` cue's own test, `NearCover`): firing over a car is seen, and is a firing position, not the sin. ⚠ The editor tier only (live sensor tracks) | `ConditionBook.ExposedHolds` |
| `by` in a broken `never` verdict | ⭐ `CE-2458`: a `never` row over units (`cover` · `still` · `exposed` · `field`) that breaks NAMES the unit that broke it — the report prints `← broken by <name>`, the JSON carries `by`. A realism row is only actionable when it says WHO | `ConditionBook.Lasted` → `Verdict.By` |
| `dead: true` (on a `field` cue) | ⭐ CE-4672: judge only the DEAD units the name matches (`Health.Current` ≤ 0) — 📌 `"never": {"on": "field", "who": "*", "dead": true, "path": "BehaviorState.ActiveBehaviorHash", "op": "!=", "value": 0}`: a dead man runs no behaviour | `ConditionBook` field case |
| `also` (on a `field` cue) | ⭐ CE-2443 (terrain, `mf-clear-lane-and-cross`): more conditions the SAME unit must meet too — `"also": [{"path", "op", "value"}, …]`. 📌 `"never": {"on": "field", "who": "*Man", "path": "SimTransform.Position.1", "op": ">", "value": 83, "also": [{"path": "SimTransform.Position.0", "op": ">", "value": 120}, …]}` — no man in the field AND outside the lane | `ConditionBook` field case |
| `knowledge` | ⭐ CE-4624 (terrain): what a SIDE knows of a named minefield, as its own readers do (`PlaceKnowledgeTable`) — `{"on": "knowledge", "who": "<field>", "side": "<ForceId>", "is": …}`: `Marked` (known in full), a cell state (`Suspected` · `KnownClear` · `KnownMined` · `Unknown` — the COUNT of the grid's cells in it, default `>= 1`), ⭐ CE-2443 `Lane` — the COUNT of cleared lanes the side holds (its lane records, MF-10). ⚠ a marked field reads every cell `KnownMined`, the lane's included: assert a lane with `Lane`, never `KnownClear`. Rails `ScenarioChecksTests.CE4624_TheKnowledgeCue_*`, `CE2443_TheKnowledgeCue_Lane_*` |
| `window` | ⭐ CE-5033 (glass windows, terrain lane, cross-lane): a glazed window of `building` (its terrain key `"bt-range/House A"` or label) — the one whose pane is nearest `point` (horizontal, within `within` m, default 3), else any of the building's — is `"is": "intact"` (never hit), `"cracked"` (at least `n` hits, default 1, not broken) or `"broken"`. 📌 `gw-shoot-the-window`, `gw-fire-out` (📄 DESIGN_Glass_Windows.md §7) | `ScenarioVerification.WindowHolds` over the world's `DoorStates.Windows` — the same view every trace reads. ⚠ the editor tier only (a live repository) |
| `perceives` | ⭐ `CE-2476` (behaviors, `2026-11-22`; 🔒 user: "wrong perception breaks many behaviors"): what a man (or with `squad: true` a squad's contact pool) BELIEVES against the real enemies `truth` names — `metric` `contacts` · `matched` · `missed` · `phantom` · `duplicate`, compared by `op`/`value`, per unit (`quantifier`, `for`). An identified contact matches its entity; a heard one the nearest live truth within its radius + `m` (default 5; squad 10); bursts skipped (R-2071); `through: false` skips a contact heard only through an opening (D-8). 📌 `"never": {"on": "perceives", "who": "Blue Squad", "squad": true, "truth": "*Red", "metric": "duplicate", "op": ">", "value": 0}` — one shot is never two enemies. ⚠ the editor tier only (the cluster dump hides heard contacts). 📄 [Sensing §8.6e](DESIGN_Thermal_And_Acoustic_Sensing.md) | `ScenarioVerification.PerceivesHolds` over `PerceptionScore` (the live memory) |
| `field` + `memory` | ⭐ S1e-2: `{"on": "field", "who": "<device>", "memory": "RangefinderState", "field": "LastRange", "op", "value", "also"?}` — the unit's `[UnitMemory]` struct BY NAME (enums by name, an entity as the NAME of the unit it holds) instead of its dump; `also` reads the same struct | `UnitMemoryJson`, on the BRAIN world (⛔ not the threaded editor's UI mirror) |
| `training` paths `flow(n).debrief.*` | ⭐ U-2 (§5e U2-8): the debrief CONTROLLER's summary (the station adapter's, the one the T6 body draws from; null outside Debriefing / Saving): `.state` (`overview` · `targetView` · `shotCard`) · `.targets` · `.rounds` · `.hits` · `.points` · `.target(<i>).points` / `.holes` (rounds, i.e. holes drawn) / `.hits` / `.group` (mm, 1 d.p.), `<i>` 1-based. ⭐ `CE-4805` (task 18): `.target(<i>).holeError` (px — the largest distance between a hole as drawn and where the face's own rectangle puts its x / y; null until the target view was drawn) · `.target(<i>).zoomed` (the view is the fit on the group) · `.indicator(<id>).value` / `.text` (the overview's indicator table as shown) · `flow(<n>).review.at` (the sim time the review was asked to open at — a Seek is the shot's `FiredAt` − 2 s). 📌 `tr-mk-debrief` · `tr-mk-debrief-holes` · `tr-mk-watch-replay` (✅ built; the SELF path: the rack tick `##ts_rack_R-V01`, `Train##ts_train1`, the step `##ts_steps/##ts_step_MK-2`, Open briefing, Start). ⭐ A T3 row's ImGui id is `##ts_step_<stepId>`, inside the child `##ts_steps`; the debrief controller's items (`##mk_row0`, `##mk_hole<k>`, `Overview##mk_ovw`, `Whole face##mk_whole`, the card's buttons) are in `##ts_debrief_body`. ⚠ the verify book reads NO event rows while a review is up (`ReadRows`): they accumulate over the live run and a review restores past records, so they would count twice ⭐ CE-4817 E9-5 (the ENGAGEMENT debrief, §9a): `flow(<n>).debrief.figure(<i>).name` · `.noShoot` · `.outcome` (`down` · `hit` · `unhurt`) · `.rounds` · `.hits` · `.marks` (the hit marks drawn) · `.markError` (px — the largest distance between a mark as drawn and where `StandardFigure.Place` puts it through the figure's draw transform; null until the figure was drawn), `<i>` 1-based; `.state` is `overview` · `figure`. ⭐ `flow(<n>).debrief.kind` (`engagement` — which body was chosen; null for the others) · `flow(<n>).debrief.openFigure` (the figure view's figure, 1-based; null in the overview). ⛔ the marksmanship `.target(<i>)` paths stay null for it. | `TrainingPath` `flowDebrief` / `flowDebriefTarget` · `IVerifyWorld.DebriefOf` · ⭐ CE-4817 `flowDebriefFigure` |
| `training` paths `flow(n).debrief.figure(i).bursts` · `.trackMeanMrad` · `.windows` · `.exposureUsed` | ⭐ CE-4825 (FC-S2): the FIRE-CONTROL debrief's per-target series (`FireControlDebriefController.Summary`): the number of bursts (`FireControlRules` grouping), the tracking ring's mean in mrad, the number of exposure windows, the mean share of the closed windows used before the first hit (0…1); null for any other debrief or when the target has none. `flow(n).debrief.kind` reads `firecontrol`. |
| `training` paths `flow(n).runId` · `flow(n).episode(i).entities` | ⭐ CE-6510 (§47): the run id the flow shows (`epi-…` once a SELF episode step has started its course) and the count of the i-th episode attempt's course entities still in the WORLD (read like `episode(<name>).entities`, but the flow's list says which episode — the flow mints its own id, so no scenario name can). `scenarios/tests/tr-station-episode-step` judges the stop-before-start order with it (`episode(1).entities == 0` `after` the second course has entities). |
| `training` do `deploy` / `stationLost`, paths `deploy(n).state` / `.refusal` | ⭐ backend `2026-12-02` (§21): a request through station n's own deploy client (game join · trainee with a check-in row or a literal id · a kit · `twice` · `leave`), the station's node departing, and the client's answer (`contains` on the refusal sentence) | `ScenarioVerification.ApplyDeploy` · `TrainingPath` |
| `view` (`station`, `display`: `shared` \| `own`, `source`, `yawOf`, `tol`, `op`) | ⭐ backend CE-4751 (devices §3v-C SV-6): what a cabin position's display shows — its source LABEL (`vehicleSeat:Commander/hatch`, `LASER DESIGNATOR`) and, with `yawOf` (a unit / `cabin:<id>` / `trainee:<row>/…`), the display yaw's difference from that heading compared with `tol` degrees by `op` (default `<=`; `">"` in a `never` row = "stays on it"). The SAME `CabinViews` the station's camera calls | `ScenarioVerification.ViewHolds` · `CabinViews` |
| `grade` (`who`, `metric`: `ground` \| `pitch` \| `tilt` \| `excess`, `op`, `value`, `speed`?, `quantifier`) | ⭐ backend CE-13004 (MF-1 B-2 / B-2a; 📄 [DESIGN_Terrain_Height.md](DESIGN_Terrain_Height.md) §10.1): per LIVE unit, in degrees — `ground` \|the ground's grade under it along its heading\| (a hull: the plane of its four corners, `BodyGeometry.HullPose`; a man: `GroundGrade.Along` — the movement model's OWN readings) · `pitch` its rotation's pitch (nose up +) · `tilt` \|pitch − the ground's signed grade\| · `excess` \|ground\| − its type's grade (`VehicleGrade.ClimbOf`; a man 45°). `speed` > 0 ⇒ only units moving faster (m/s) count. 📌 `"never": {"on": "grade", "who": "*Hill", "metric": "ground", "op": ">", "value": 15, "speed": 7}` — never near full speed on 15°+. ⚠ editor tier (the live world query) | `ScenarioVerification.GradeHolds` |
| `quantifier` — WHO counts *(CE-13383, terrain `2026-12-31`)* | ⭐ the unit cues COUNT their units: `near` · `task` · `side` · `health` · `embark` · `gesture` (each unit judged by the same test as "any"; `for` per unit) and `field` `far` `close` `grows` `indoors` `cover` `exists` `land` `heading` `grade` `still` `exposed` `flicker` `slow` `perceives` `aboard` `crossing` `throughwall` `bearing` `route` (`ScenarioChecks.CheckCue.Counts`). ⛔ A `quantifier` on any OTHER cue is REFUSED at load. 📌 Before, `near`/`embark` parsed it and read "any" — 29 rows in 22 scenarios said `all`/`atLeast` and held with one unit; made true, 4 went red (S6 note) | `ScenarioChecksTests.CE13383_*` |
| `near` … `in` | ⭐ CE-13146 (ship, `2026-12-22`; covers CE-3612's frame cue): `{"on": "near", "who", "in": "<vehicle>", "point": [x, y] \| [x, y, z], "within"?, "dz"?}` — `point` is in the VEHICLE's own frame (x forward, y left, z up; origin its `SimTransform`); the test is `AnchorSpec.NearHolds` on the unit's position taken into that frame. Any vehicle, layout or not; `quantifier`, `for`, `fighting` | `ConditionBook.NearInHolds` — editor tier only |
| `pops` | ⭐ CE-13447 (ship, `2027-01-01`): `{"on": "pops", "who", "is"?: "in" \| "out" \| "moving"}` — ⭐ `moving` (CE-13470): he is getting in or out while the vehicle covers ground faster than 0.3 m/s. Else: a man on his feet changed between a seat and the ground in one frame with no crossing begun, though the vehicle has a door or a ramp for him; holds for 0.6 s after it. Use it as `never`. A man carried or down, and a type without doors, never pop | `SeatPops`, every frame; editor tier only |
| `aboard` | ⭐ CE-13146 (ship, `2026-12-22`; covers CE-3612's aboard cue): `{"on": "aboard", "who", "of": "<vehicle>", "how"?: "standing" \| "seated" \| "any"}` — `standing` = his `Aboard.Frame` is it; `seated` = `IsEmbarkedTag` on it | `ConditionBook.AboardHolds` — editor tier only |
| `throughwall` | ⭐ CE-13146 (ship, `2026-12-22`): `{"on": "throughwall", "who", "of": "<vehicle>"}` — the straight segment from his place the frame before to his place now, both in the vehicle's frame and 0.4 m above his feet, meets a wall or a shut door of its layout, or its raised ramp (floors, open doors and gaps do not count). Tracked every FRAME; seated at either end skipped; a unit's first frame never holds. 📌 `{"never": {"on": "throughwall", "who": "*Rider", "of": "Bus"}}` ⭐ CE-13469: WITHOUT `of` — the terrain's own buildings: a wall panel, a shut door or an UNBROKEN PANE between the two places, 0.9 m above his feet; persons and animals; skipped seated or on a link (a ladder, a car's door). | `ConditionBook.TrackFrame` / `CrossesWall` (the terrain's `QueryFire` + `IsClosedBarrier`) — editor tier only |
| `window` … `of` | ⭐ CE-13146 (ship, `2026-12-22`): `window` with `"of": "<vehicle>"` instead of `building` (exactly one) — a pane of the vehicle's layout, `point` in its frame. ⚠ The frame has no window table yet (CE-3754): every pane reads `intact` | `ConditionBook.FrameWindowHolds` (the one pane test `AnyPane`) over `FramePose.Doors.Windows` — editor tier only |
| `bearing` | ⭐ CE-13146 (ship, `2026-12-22`): `{"on": "bearing", "who": "<boat>", "of": "<enemy>", "min", "max", "within"?, "beyond"?}` — the absolute angle (0..180°) between its heading and the horizontal direction to the nearest live unit `of` names is in [min, max] | `ConditionBook.BearingHolds` — editor tier only |
| `route` | ⭐ zones CE-5130 (cross-lane row; 📄 [Sparse Terrain §7a](designs/terrain/DESIGN_Sparse_Terrain_Build.md)): the SHAPE of the path the unit's mover holds for its CURRENT order, without travel. `{"on": "route", "who", "planned"?: true, "length"?: [op, m], "ends"?: [x, y], "passes"?: [x, y], "avoids"?: [x, y], "within"?: m, "quantifier"?}` — every key given must hold; `ends` / `passes` / `avoids` need `within`. `planned` = the path's end is at the order's point: within max(arrival radius, 5 m) for a ground mover (a vehicle's plan may be partial and read the same), max(arrival radius, 250 m) for a boat's or aircraft's `AirPath`. Never a second plan | `ScenarioVerification.RouteHolds` — editor tier only; a host with no world (the cluster tier) reports the row `skipped` (CE-5103) |
| `share` | ⭐ CE-13146 (ship, `2026-12-22`): `{"on": "share", "cue": {state cue}, "while"?: {state cue}, "op": ">=", "value": 0.5, "atLeast"?: s, "atEnd": true}` — the share of the row's `after`/`before` window (weighted by the sim time between samples) in which `cue` held, among the time `while` held; with less than `atLeast` s of it (default 5) it reads false. `atEnd` only | `ConditionBook.SampleShares` / `ShareHolds` |
| `"@Key"` (in `point`, `from`, `to`, `of`) | ⭐ CE-13290 (§25): the entity carrying that `RefKey`, resolved each sample — as `point` a horizontal point (`near`, `close`, `bearing`, `grows`, `fire`, `window`), in `from` / `to` / `of` that entity (3-D, as any unit). A key no entity carries is a LOAD problem (`no entity with RefKey '@X'`) | `ConditionBook.PointOf` / `UnitsNamed` · `IVerifyWorld.KeyedUnit` |
| `grows` | ⭐ CE-13290: `{"on": "grows", "who", "from": [x, y] \| "@Key" \| unit (or `point`), "since": "<name>", "by": m, "quantifier"?}` — a unit holds when its distance now minus its distance at `since` is at least `by` (from a unit 3-D, from a place horizontal); `for` per unit | `ConditionBook.GrowsHolds` |
| `indoors` | ⭐ CE-13290: `{"on": "indoors", "who", "building"?: "<label>", "quantifier"?}` — the LIVE unit is inside a non-solid building (the named one, else any). Editor tier | `ConditionBook.IndoorsHolds` · `BuildingLayoutCache.BuildingAt` |
| `bearing` + `point` | ⭐ CE-13290: `point` (pair or `"@Key"`) instead of `of` (exactly one) — `min` 90…180 reads "facing away from it" | `ConditionBook.BearingHolds` |
| `edge` | ⭐ CE-13290: `{"on": "edge", "edge": "<sumo edge id>", "is": "closed" \| "open"}` — the traffic runtime's closed set. Holds nothing on a host with no traffic. ⚠ An unknown id reads `open`. ⛔ No "has vehicles" | `ConditionBook.EdgeHolds` · `IVerifyWorld.ClosedEdges` |
| `door` | ⭐ CE-13290: `{"on": "door", "building": "<label>", "door": "<doorId>", "is": "Closed" \| "Open" \| "Locked" \| "Destroyed"}` — the live `DoorState` of the door entity. Editor tier. ⚠ A mistyped door holds nothing (a `never` row then passes) | `ConditionBook.DoorHolds` |
| ordering ("all A before any B") | ⭐ CE-13290: no cue — row A a state cue with `"quantifier": "all"`, row B `{"never": {…}, "before": "A"}` | rail `CE13290_AllABeforeAnyB_*` |
| `while` (any row) | ⭐ CE-13146 (ship, `2026-12-22`): `"while": {state cue}` beside a cue (or a `never`) — a state cue holds only at a sample where the inner one holds too (its `for` starts again when it does not); an event (`shot` `hit` `blast` `report`) counts only when its time falls in a sample interval in which the inner one held, and `n` counts only those. The inner cue is a state cue with no `while` of its own | `ConditionBook.When` / `RecordSpan` / `InWhile` |
| `shot` … `through` / `notThrough` | ⭐ CE-13146 (ship, `2026-12-22`): a PASSED crossing of the round's row has (has not) this text in its `kind` or `material` — `"through": "glass"`. ⚠ a host whose rows carry no `crossings` reads `through` false. The golden's shot rows are unchanged | `ConditionBook.ThroughOk` over the `/combat/shots` rows' `crossings` |
| `gizmo` | ⭐ U-3: `{"on": "gizmo", "path": "<layer>[.<shape>\|.active]", "count": [op, n], "inReview"?: true\|false}` — how many primitives of a debug LAYER (`DebugTraceLayers` name or number, e.g. `TrainingAim`), optionally of one SHAPE (`Sphere`, `Line` …), the host's PUBLISHED gizmo frame holds — the frame the layer mask has already filtered, so it is "what this view draws"; `.active` reads the layer's bit in the mask that frame carries (1 / 0: a gate that hides a layer shows there even when nothing would be drawn). `inReview` ties the row to the review frames (a product review freezes the sim time and `rel` reads the recording's axis, so no `after` row can name them): the same read as the `training` cue's `flow(n).review`. One source: `DebugApiService.GizmoCount` (the `hud` cue's feed, `HudRun`); `GizmoCue` only parses the path. Windowed editor. 📌 `mk-gizmo-visibility` | `ScenarioVerification` `case "gizmo"` · `GizmoCue` |
| `audio` | ⭐ R-4277 (ui, `2026-12-12`): `{"on": "audio", "path": "<sound type id \| catalogue name>", "source"?: "model" \| "synth", "count": [op, n]}` — how many times that SOUND has STARTED so far in the run (a one-shot played, a loop begun — the mixer's own log, `SoundVerifyLog`), by the source of its clip: `model` = a measured procedural model (`DESIGN_Procedural_Sound_Models`), `synth` = the generated placeholder; no `source` counts either. `path` is the sound type (`7313`) or its name (`shot large`, `Sound: crash`; an animal `Animal s5 l2`). ⚠ **PRESENTATION state**: the checks must say `"windowed": true` (the map's `AudioLayer` exists only in a window — xvfb, hidden) and `"listener": [x, y, z]` (where it listens from: the run hears the scene with no held unit and no sound device, into a recording output); a headless run refuses the row. The run's log prints the totals (`[audio-log] sound 7384 model loop: 3 start(s)`) so an author reads what played. ⛔ A second source of "what was heard" is never added: this is the ONE read, as `face` is for the target pictures | `SoundVerifyLog` (written by `SoundMixer`) |
| `face` | ⭐ U-1c: `{"on": "face", "path": "loaded(<TKB type id>)", "op": "==", "value": true}` — whether the map has uploaded that target type's FACE PICTURE (`TargetFacePictures.Loaded`: the texture the body layer draws on the stand; it exists only once a target of that type was drawn in a window). The ONE source is `TargetFacePictures`; `FaceCue` only parses the path. Windowed run only (a headless host has no map: reads false) | `ScenarioVerification` `case "face"` · `FaceCue` |
| `hud` | ⭐ S1e-2: `{"on": "hud", "source": "<device or unit>" \| "station:1", "text": [op, v] , "count": [op, n]}` — the frame's PUBLISHED gizmo primitives as a view bound to the source draws them (`HudScopes.Keep`): some text compares, and / or the source's run size; `"station:1"` = whatever the station's view is bound to NOW (the eye ⇒ no run). Editor tier only (the local gizmo feed; touches the headless gizmo gate, CE-11045). ⭐ **CE-4754 `"element": "hud.own-evaluation"`**: reads the PLAYER HUD's element instead — `PlayerHudLayer.Compose` for the man the source drives (`station:n` ⇒ the station's body): `count` = its rows, `text` = a row's `"<name> <value>"`; a station driving no man reads 0 rows | `HudRuns.Read` · `ScenarioVerification.HudElementHolds` |

A unit is a name or `*part` (any whose name contains it) — the take anchors' rule.

## 3a. ⛔⛔⛔ THE ONCE-ROW TRAP — **a row true at t 0 passes FOR EVER** *(aero, `2026-12-27`, after backend's `CE-3905`)*

⚠ **Measured THREE times in one day, by one lane, in three different scenarios.** ⭐ It is written here, in the grammar's own design, because it is a property of
the grammar and not of any one feature.

| ⭐ the two shapes, and they are NOT interchangeable | |
|---|---|
| ⭐ **a ONCE row** — a bare cue — asks *"did this EVER hold?"* | ✅ right for **"it reached 25 m/s"**, *"it got aboard"*, *"a ladder crossing happened"* |
| ⭐⭐ **a `never` cue** — `{"name": …, "never": { …cue… }, "after": N}` — asks *"did this NEVER hold?"* | ✅ right for **"it never exceeds its top speed"**, *"it never swings more than 20 m"*, *"it never leaves the deck"* |

⛔⛔ **Write the first where you mean the second and the row measures NOTHING**, because the condition is true in the opening instant — before the craft moves,
before the order is given — ⭐ and the report prints a cheerful **`(t 0 s)`** next to it.

### 📌 The three, all the same shape

| the row I wrote | what I believed | what it did |
|---|---|---|
| `SimVelocity.Linear.1 > -10` as *"never above 10 m/s"* | a craft was capped | ⛔ true while it stood still ⇒ **a 10 m/s "cap" that did not exist**; backend measured the craft at 29.98 m/s |
| `Position.0 < 10000+W` as *"never swings more than W"* | a 1.07 g turn | ⛔ same ⇒ **a g-figure that was never measured** |
| `on: near … within: R` with no `atEnd` | *"it got within R of the spot"* | ⛔ passed at SPAWN, when it was parked there |

### ⭐⭐ The checkable habit

| | |
|---|---|
| ⭐⭐⭐ **read the `t` in the report** | 🔒 **a row that passes at `t 0 s` and was meant to describe something that happens LATER is a defect, not a pass** |
| ⭐⭐ **add `after: N`** to a `never` cue that should ignore the run-in | 📌 the carve rows take `after: 28` so they see the reversal, not the approach |
| ⭐ **`atEnd: true`** when you mean *"at the end"*, not *"at any time"* | |
| ⚠ **a suspiciously clean sweep of rows is the tell** | ⭐ six brackets that ALL pass usually means none of them measured anything |

## 4. The golden

| ⭐ rule | why |
|---|---|
| **where** — `scenarios/<s>/golden.json`, beside `checks.json` and `takes/` | it belongs to the scenario (a Save As copies it); ⭐ a capture writes it to the editor's working copy **and** to the source tree when there is one (`CuratedScenarios.TryFindSourceScenariosDirectory`) — ⛔ never only the working copy, which the next launch overwrites (the take-bake trap, PLAN_Feature_Films §6) |
| **what** — the steps taken, every anchor's, action's and expectation's time, every round and burst row, and every named unit every `every` s and at the end: position and health in full, each component as a 64-bit FNV-1a hash (in full under `golden.full`) | the components are what a regression changes first; the rows are the story in one page; the hashes keep it 35–224 KB (§7) |
| ⭐ **a held entity is hashed by MEANING** — every `"[index, vGen]"` the dump writes for an `Entity` field is rewritten to `"@<unit name>"` (`"@?"` unnamed) before hashing; two units with one name are `Name`, `Name #2`, … | ⛔ an index follows allocation order: one entity more renumbers every later holder (`IsEmbarkedTag.VehicleEntity`, passenger slots) and the golden goes red on a change that moved nothing (backend's lean, reply §2). Rail `CE4042_AHeldHandle_HashesAsTheUnitItMeans`. ⚠ A network id held as a plain NUMBER still follows allocation order — those goldens are re-recorded with the change that adds an entity |
| ⛔ **REMOVED `2026-11-05` with its only subject (CE-4266)** — ~~a per-run id is hashed by MEANING~~ *(CE-3334, R-4090)* — a `CreationRequestId` (a fresh `Guid` per run, CE-3323) is rewritten wherever it appears to `"@request:<the first unit, in name order, that carries it>"`; the golden records `"meaning": 2`; a golden captured before (no `"meaning"`) compares with `CreationRequestId` left out until it is re-captured | 📐 measured by backend: every golden failed at t = 0 on the request id alone, whatever the behaviour (CE-3334). ⭐ Not masking (N1): what the id MEANS — which units one request made — is still compared; only the per-run number is not. ⛔ Rejected: a deterministic `Guid` (it must stay unique across a cluster) · skipping `NoScenario` components (that would also drop mission and brain state a regression must see) |
| **compare** — `ComponentDiffService.ComputeTreeDiff` with 0.001 (`/diff/compare`'s tolerance); **nothing masked** | Regression_Net N1. Network ids repeat (Deterministic Network Ids §11) and every run is a first load in a fresh process |
| **the report names the FIRST difference** — times, then rows, then the EARLIEST differing snapshot with its units and values | a red golden must answer *when did it start to differ, and in whom* — that is where the bisect starts |
| **re-record** — `--verify-capture` (or `{"capture": true}`); ⛔ refused when a condition fails | a golden of a failing run would bless the failure; the regenerated file is a diff you READ and ship with the change that moved it (TESTING_Harness_And_Goldens §4) |
| **one platform** | ⛔ not measured whether Linux and Windows runs agree bit for bit. Goldens are recorded and compared on the Linux CI/cloud host; conditions run anywhere |

## 5. Which scenarios get what

**Every scenario can carry conditions; only a feature scenario carries a golden.**

| kind | conditions | golden | why |
|---|---|---|---|
| ⭐ **feature** — one capability, a small cast (`ua-tank-ammo`, `bt-grenade-posture`, `ua-civ-melee`, `ua-posture`) | ✅ | ✅ | a change to its state is a change to that feature, so the golden's red means something |
| **demo** — many systems at once (`pc-defend-house`, `uc-urban-battle`, `demo-city`) | ✅ the chain it must show (*"Red fires, Blue sets a base of fire, Blue assaults or breaks off"*) | ⛔ | nearly every change in any lane moves some of its 40 men, so a golden would be red on every merge and get re-recorded blind — Regression_Net D7's failure mode |
| **a scenario that does not repeat yet** | ✅ | ⛔ until it does | a golden of a run that differs from itself is noise. Proven per scenario: two fresh-process runs must give the same golden (§7) before one is committed |

*Why a scenario might not repeat* (each is a defect, not a property): state that outlives a reload (CE-3294 — avoided by a fresh process),
work still on the wall clock rather than sim time (R-3035 covers perception and slow modules; others may remain), and the first load after
boot differing from a reload (the animation handle and `StanceStatus`, Paused & Stepped §7e) — avoided, every run is a first load.

## 6. INVENTORY (`2026-10-22`)

| query | result |
|---|---|
| keys of every `scenarios/*/scenario.json` | 94 files; keys `$meta`, `header`, `entities`, `TerrainObjects` — ⛔ no checks section anywhere |
| `Judge:` / `Fail:` in the header descriptions | 92 / 91 — the conditions exist, as prose |
| `SCENARIOS` in `scripts/utility-demo-check.py` | 81 scenarios with a live check (cluster, real time); 17 change the world mid-run |
| `search_graph` `.*(Anchor|Take|Director|ShotEvaluator).*` Class | ⚠ 19, none of the director's — the graph predates ui's director merge; grep found `AnchorBook`, `TakeStore`, `ShotEvaluator` (`Hrot.Presentation/Map3D/Director/`), `DirectorRunner`, `ScenarioReadyProbe` (`Hrot.Editor/Director/`) |
| world-state diff | `DebugApiService.CaptureBaseline` / `CompareBaseline` (`/diff/capture`, `/diff/compare`) → `ComponentDiffService.ComputeTreeDiff(…, 0.001)`; the replay browser uses the same service |
| entity dump / component edit / shot rows | `DebugApiService.DumpEntity` (`/entities/{id}`), `EditEntityComponent` (`/entities/{id}/component`), `CombatReport.Shots` / `Detonations` |
| ⛔⛔ **A FLAKY ROW CANNOT BE JUDGED ON THE EDITOR TIER — REPEATING IT IS ONE SAMPLE** *(drone, `2026-12-23`, CE-2341)* | ⭐ The editor tier's bit-for-bit repeatability (the row below, and §7) has a consequence worth stating outright: **running an editor-tier scenario N times gives N COPIES of one run, not N samples.** 📐 Measured on `bc-room-clear`: 6 fresh processes, all PASS 5 / 5, identical to the millisecond (`stacks 2.25 · round 6.7667 · both down 60 · bangs out 28.75`). ⇒ ⛔ a row of the form *"fails about 1 run in 4"* (CE-2341) or *"red 3 / 8"* (CE-13105) can be neither CLOSED nor CONFIRMED there at any repeat count — and "green twice" is a FALSE CLOSE waiting to happen. ⭐ **Judge it on the CLUSTER tier** (`TIER=cluster`: `--mode all`, real threads and replication, no golden), which is not bit-deterministic: 📐 the same scenario ×4 ⇒ **PASS · FAIL · PASS · PASS**, the failing run failing the row's own check, with the stack time spread 3.1596–3.5784 s where the editor tier gives 2.25 s every time. ⚠ This does NOT weaken the determinism requirement below — the two tiers answer different questions: the editor tier asks *"did the behaviour change?"*, the cluster tier asks *"how often does it hold?"*. ⛔⛔ **AMENDED `2026-12-23` (drone, CE-3514) — the "repeating is one sample" rule is TRUE OF HEADLESS RUNS ONLY.** A **WINDOWED** scenario (a hidden window under `xvfb`; the regression puts it in `<shard>/windowed/`) is **NOT** bit-deterministic: 📐 `dv-rifle-window` ×5 ⇒ **FAIL · PASS · PASS · PASS · PASS**, with the first verdict at **2.75 / 2.75 / 2.5167 / 2.5333 s** and the second at **4.5 / 4.75 / 4.5 / 4.5 s** — the windowed UI path carries wall-clock into the run. ⇒ ⭐ **for a windowed scenario, repeats DO carry information and a single green proves nothing**; judge it like the cluster tier, not like the headless editor tier. ⚠ My own earlier wording here implied every editor-tier run repeats — that is false for the windowed ones. |
| run-to-run identity | `DirectorIdentityRails` (3 scenarios × 3 runs, a gate), `DeterminismRails`, `scripts/determinism-probe.py` |
| existing goldens | `Hrot.SystemTests/Goldens/` (`GoldenStore`, `GoldenCaptureFixture`, `PanelNormalizer`) — panel dumps, `PANEL_GOLDEN_CAPTURE=1` |
| a command-line scenario run | ⚠ `--mode ci --scenario X` exists — it runs a C# `IScenario` (`MinimalCIScenario`) in a bare orchestrator, ⛔ not a `scenario.json` through the editor's load and preview ⇒ does not apply; `--verify` is new |

⚠ Coverage of the graph could not be checked through the CLI (`check_index_coverage` is not available); the lists above are by graph +
grep and are not proof of completeness.

## 7. Measured (`2026-10-22`, the cloud VM, `--mode editor --headless`)

| what | result |
|---|---|
| the pilot from the command line — five scenarios, five fresh processes | ⭐ **4 min 30 s** in all; one process each **7–33 s** wall for the feature scenarios (`bt-grenade-posture` 12 s of sim in 7 s, `ua-tank-ammo` 60 s in 33 s — ⭐ headless verifies FASTER than real time), `pc-defend-house` (40 men) 90 s of sim in 175 s |
| the verdicts | ✅ `ua-tank-ammo` 7/7 (kinetic round at the T-72 8.53 s · the T-72 dead 28 s · soft rounds at the technical 38.7 s and a rifleman 47.9 s · never a kinetic round at a soft target) · ✅ `bt-grenade-posture` 4/4 (the M67 on the ground at 4.75 s · the standing man hurt · the prone man never) · ✅ `ua-civ-melee` 4/4 (riot 0.25 s · knocked down 4.25 s · Hostile 4.25 s) · ✅ `ua-civ-routine-alarm` 5/5 (first shot 1.1 s · near civilians alarmed 1.25 s · far ones never · the wound action at 25 s ⇒ a Casualty at 25.25 s) |
| ⛔ `pc-defend-house` — "Red opens fire before 40 s" FAILED | a REAL finding: in today's build Red holds fire past 25 s (22 rounds, all Blue); the film take's 11.2 s was baked before today's behaviors merges (R-2066, the base of fire). The 40 s was MY window, not the scenario's — its header gives none ⇒ removed. ⭐ It produced the `heldOutsideItsWindowAt` field: a failed expectation now says when its cue did hold |
| ⭐⭐ **do the goldens repeat?** — captured, then compared in fresh processes | ✅ `ua-tank-ammo`, `bt-grenade-posture`, `ua-civ-melee` **SAME** at the first comparison. ⛔ `ua-civ-routine-alarm` **DIFFERENT** at 5 s, one value in the Rifleman — a `golden.full` run named it: `MissionAdapterState.LastPlanVersion` 83239098 · 2673561298 · 1681038897 in three processes ⇒ ⭐ **CE-4043**: it folded `string.GetHashCode()`, which .NET randomises per process. Fixed (the engine's one string hash); re-recorded ⇒ **SAME in two more fresh runs**. ⭐ So the golden found a real determinism defect on its first day, and all four feature scenarios now repeat bit for bit |
| ⭐⭐ **does it catch a regression?** — a mutation: civilians deaf to rifle fire (`CivilianFear.Impulse(SmallArms)` → 0, a CE-4039 look-alike; reverted) | ✅ **both halves red**: the condition *"both near civilians are alarmed within 2.5 s of the first shot"* FAILS, and the golden is DIFFERENT — *"FIRST differing snapshot at t=5 s — 44 values in Hostile, Near Civilian 1, Near Civilian 2, Rifleman"*, naming `CivilianState` and a near civilian 3.6 m from where he stood. ⚠ The other four conditions still passed — the condition says WHAT broke, the golden says WHERE it started |
| `pc-defend-house` with Red's window removed | ✅ 7/7 — Red opens fire at **86.9 s** (Blue's base of fire at 19.5 s, Blue's first round 4.0 s), 120 s of sim in 251 s |
| golden size | a FULL component dump of `ua-tank-ammo` was **1.7 MB** a minute (7 units × 7 snapshots × ~60 components) ⇒ ⭐ positions and health in full, every component a 16-hex hash: **35–224 KB** per scenario |
| the action's step | rail: a `do` at 1.5 s lands on step 90 exactly (the runner steps once per frame, so every frame is a step boundary) |
| `golden.full` | ⭐ added for the run-down above: every component in full instead of its hash (large — for running a difference down, not for git) |
| ⚠ a numeric read trap | `JsonValue.TryGetValue<double>` is false for a value built from a `long` or a `float` (a shot's `seq`, a position) — every row was skipped until `ConditionBook.Num` read every numeric type |
| ⛔ **CE-4044** — `bt-grenade-posture` differs between two fresh runs on a LOADED machine | `MapDisplayComponent` present in one, absent in the other at 2 s: `MapLayerAssignmentSystem` attaches it on a stopwatch budget and rescan (wall clock). Handed to backend (determinism); ⛔ not exempted — the golden stays red until fixed |
| ⚠ HTTP-stepped windowed vs one-step-per-frame headless | the Python proof of concept (HTTP, 15 steps a request, a window under Xvfb) had the M1's first kinetic round at **8.42 s**; the engine verifier (headless, one step per frame) at **8.53 s**. ⛔ Not run down. ⇒ a golden is recorded and compared with the SAME command (`--mode editor --headless --verify`), never across hosts or modes |
| ⭐⭐ **the full run after the lanes' merges** (`2026-10-22`, handles hashed by meaning §4, every scenario a fresh process, two streams in parallel, `--verify-capture`) | **86 pass / 16 fail of 102** (+ `uc-urban-battle`, below) · goldens **68 captured** (61 changed, 7 byte-identical) · 18 passing scenarios carry none (demos, `golden: false`). ⭐ Every red is a behaviour red already handed over: 10 in the findings note, 5 CE-2351, and ONE new — `ua-casualty-care-heavy` (the Medic ordered to carry, never carries; note 2), after its checks were moved to the care DRILL and the embark cue (behaviors put the squad on `SquadHold`). ⚠ A failing scenario keeps its OLDER golden (a capture of a failing run is refused) ⇒ its handle-holding components differ from it once the behaviour is fixed — the fixing commit re-records it (TESTING_Harness_And_Goldens §4) |
| ⛔ the first capture attempt threw on every scenario | *"The node already has a parent"* — the handle rewrite assigned every node back to its own slot; the rail's component held ONLY a handle, so it never met a plain field. Fixed (assign back only a replaced node); the rail now carries a plain field and an array |
| ⚠ a child's wall-clock limit | `uc-urban-battle` (200 s of sim, ~40 men) steps **~9× slower than real time**: 1751 s once, past the 1800 s limit the next ⇒ `--verify-timeout <min>` (default **60**); the CI template's job limit 75 |
| ⭐⭐ **the run on the MERGED tree** (`behaviors@3eb2580fa`, `backend@6e5723798`; three streams) | **88 pass / 15 fail of 103.** Goldens: **only 9 files changed** — the scenarios behaviors' merge moved (CE-2232 vehicle hide: `ua-tank-corner`, `ua-ifv-standoff`, `uc-convoy-hit-ifv`, `ua-javelin-lock`; the surrender demos' rifleman off the roof) + `ua-posture`'s first; ⭐ the other 61 were **byte-identical** to the run before ⇒ a golden repeats across fresh processes AND survives a merge that does not touch it. ⭐⭐ **The first regression caught ACROSS a merge:** `uc-reinforce-dry` — the reserve sent at 40.5 s before, never after (note). The other 14 reds are behaviors' CE-2351/CE-2352 |
| ⭐ **the run after the 10-25/26 merges** (`coordinator@341da1eec`, one stream, `2026-10-26`) | ⚠ 98 of 103 in the 7000 s limit. **77 pass their own checks / 21 fail** (14 known, 7 new). Goldens: 1 same, 62 different with checks passing. ⭐⭐ **Every different golden differs first at t = 0, on a component's LAYOUT** (`WeaponState` 66 — CE-1358's `Heat`; `SopState` 17 — CE-4046 A; new `CombatTemperament`, `CommandOrderHistory`) ⇒ ⛔ the "first differing snapshot" then names the layout change and HIDES any later snapshot drift; the times / shots / blasts rows are what still show behaviour (33 scenarios moved, e.g. the first round ~0.3 s later). ⇒ a layout change re-captures its goldens in the same commit, or the next behaviour change is masked. Note to behaviors |
| ⛔ parallel processes collided on the working copy | every editor boot seeds the curated scenarios into `FDP_Temp/shared`; a sibling capturing a golden there made one boot throw *"used by another process"* (`bc-house-defended`) ⇒ each verify child gets a PRIVATE `FDP_STAGING_ROOT` (deleted after). Rail: 2 parent streams × 5 scenarios in parallel, all pass, goldens same |
| a utility decision's winner | ⛔ not readable as component state — it lives in the behaviour's blackboard bytes, and `UtilityDecisionLog` exists only while `/trace/observe` is on ⇒ `ua-posture` (whose live check reads the winner) is not in the pilot; a `decision` cue needs that log attached at load for the units a check names |

## 7a. Is a verdict repeatable? — CE-4853 measured (`2026-12-10`, backend, cloud VM, Release, `--headless`)

| run | result |
|---|---|
| ⭐ a fresh `--verify` process (`stepped-hash.py --verify hill-attack --threads 1,1` · `1,4,8`) | **the same verdict every time** — task `0.25`, first shot `21.5833`, both tanks dead at `300`; STATE EQUAL at 1/1 and 1/4/8 |
| ⭐ the FIRST `/director/verify` of an editor session (4 editors) | the same verdict as the fresh runs |
| ⛔ the SECOND `/director/verify` in the same editor (3/3) | **refused** after 30 s: *"a run is in progress (a dry run)"* — the editor's node was EJECTED during the first run (CE-3564, ✅ fixed below) |

⭐ **Why the second one is refused:** a destroyed tank is baked into the terrain mid-run (5.1–6.3 s here); in Deterministic mode the step waits for it
on the frame (`StepLanding`, [Time Architecture §17.y.1](blueprints/DESIGN_Time_Architecture.md)), no heartbeat leaves, the master's 5 s rule ejects the
node ([Cluster Load Phase §12](DESIGN_Cluster_Load_Phase.md)), and the node is left `OperatingPreview` outside the in-sync set. ⚠ The run's OWN verdict
is unchanged (a run with the limit raised: no ejection, the same times). ⇒ ⭐ the regression verdict stays the FRESH process (⑬); an in-session verify
after a run that baked obstacles is refused until CE-3564 is fixed. ⚠ unreal-ig's first verdict at frame 5/6 did NOT reproduce here — open under CE-4853.

⭐ **AS BUILT `2026-12-10` (CE-3564, `1cd7fa66f1`):** the master no longer counts its own stall against its nodes, so the editor's node is not ejected; a
second in-session verify now runs and **passes** (measured: two back to back, both pass). ⚠ Its times can still differ from the first (first shot
`19.4833` vs `21.5833`) — it is a reload (`reload: true`, CE-3294) ⇒ ⭐ the regression verdict stays the fresh process (⑬).

## 8. The build

⭐ **As built `2026-10-22`: ①–⑨ BUILT** (rails: `ScenarioChecksTests` 4, `DirectorRunnerTests.CE4042_*` 1 — all 11 director rails green). Deviations from §2: `Verdict` carries `Outside` (when a failed cue held outside its window — measured need, §7); `golden.full` (§7); ⛔ no `decision` cue (§7). The panel button and the `Hrot.SystemTests` theory are still "later".

| step | what | where |
|---|---|---|
| ① | `ScenarioChecks` + `ChecksJson` (parse, validate names against the cast) | `Hrot.Editor/Director/` |
| ② | `AnchorBook.HoldsFor` — the existing state-cue code made callable (no behaviour change) | `Hrot.Presentation/Map3D/Director/AnchorBook.cs` (ui lane's file, one method) |
| ③ | `ConditionBook`, `ScenarioGolden`, `ScenarioVerification`, `IVerifyWorld` | `Hrot.Editor/Director/` |
| ④ | `DirectorRunner` Verify mode: no cinema, no camera, one step per frame; the verification per item; the report | `DirectorRunner.cs` |
| ⑤ | `TakeStore` loads checks and goldens and saves a golden to the working copy and the source tree | `TakeStore.cs` |
| ⑥ | routes: `POST /director/verify`, `GET/PUT /director/checks/{scenario}`; the verdicts in `/director/status` | `DebugApiHost.Director.cs` |
| ⑦ | `--verify`, `--verify-capture`, `--verify-report`: a parent that runs each scenario in a child; the child sets a debug port and `HROT_VERIFY`, the editor starts the run when Idle and exits with the verdict | `Program.cs`, `EditorSubsystem.cs` |
| ⑧ | rails: grammar, condition windows, the golden compare, the Verify mode on the runner's fake host | `Hrot.Editor.Tests/Director/` |
| ⑨ | the pilot: checks for five scenarios, goldens for the four feature ones, each run twice in fresh processes | `scenarios/*/` |
| ⑩ ✅ | **the Director panel's Verify** (user: *"Verify button ok, per scenario"*) — View › Director › Verify: a scenario with checks · Verify · Re-record golden; each row pass/fail, its verdicts in the tooltip | `DirectorWindow.cs`, `TakeStore.ScenariosWith` |
| ⑪ ✅ | **the nightly** (user: *"Nightly test over every scenario with logging and startable from command line (imagine github running this)"*) — `scripts/scenario-regression.sh [a,b|all]` → `--verify … --verify-out <dir> [--verify-timeout <min>]`: one fresh process per scenario, `<s>.log` + `<s>.json` each, `summary.json`, ⭐ `junit.xml` (the test list a CI server shows). ⭐ A GitHub Actions workflow TEMPLATE runs one scenario per matrix job: [`docs/ci/scenario-regression.workflow.yml`](ci/scenario-regression.workflow.yml) — ⛔ not switched on (it spends runner minutes: the user's call) | `VerifyCommand.cs`, `scripts/`, `docs/ci/` |
| ⑬ ✅ | **verify and re-record over HTTP in a FRESH process** (user: *"Verify and re-record golden must be accessible from ai debug http as well as from command line"*) — `POST /director/verify {scenario, capture?, fresh: true}` starts the command line as a child (`FreshVerifyJobs`), `GET /director/verify/jobs[/{job}]` reads its report. ⛔ **Without `fresh`, a run after the first in one editor is a RELOAD**: it is labelled (`reload: true`) and **refuses to capture** — 📐 measured: an HTTP re-record after a verify in the same editor differed from a first load in `SopState` and `CharacterAnimationDefRuntime` (CE-3294) | `FreshVerifyJobs.cs`, `DebugApiHost.Director.cs`, `IDirectorHost.HasLoadedAScenario` |
| ⑫ | **who writes what** (user: *"You are the lane to write checks"*): the coordinator writes and owns every `checks.json`; behaviors fixes the behaviour on a red and re-records a golden in the same commit as a deliberate change — NOTE_Coordinator_To_Behaviors_Scenario_Checks §2 | — |
| later | a `Hrot.SystemTests` theory is NOT needed — the nightly IS the test (JUnit); a `decision` cue needs `UtilityDecisionLog` attached at load | — |

## 9. What the grammar cannot say yet — found writing checks for all 103 scenarios (`2026-10-22`)

| gap | where it bit | ⭐ lean |
|---|---|---|
| **a report or an order injected mid-run** (the live checks `POST /entities/{id}/reports` a SPOT, `/attribute`, `/sector`) | the `*-dry` scenarios (`uc-a10-zu23-dry`, `uc-reinforce-dry`, `uc-request-chain-dry`, `pc-attack-dry`, `pc-defend-dry`), `sq-defend-house`, `ld-sentry-surprise`, `cc-platoon-bound` | ⭐ a `do` that calls ANY AI-debug write route in-process: `{"at", "route": "POST /entities/{who}/reports", "body": {…}}` — one mechanism, the routes the live checks already use; ⛔ not one `do` kind per route · ⚠ AS BUILT for orders (CE-3494 F3, `2026-11-23`): `order` and `resume` call the routes' SERVICES directly (§3), not a generic `route` — the route handlers marshal onto the main thread the verifier already runs on, and the cluster tier posts the same routes. Reports / attribute / sector still want the generic form |
| **a utility decision's winner / ranking** | `ua-posture`, `ua-threat-ranking`, `ua-attack-approach`, `ua-three-hosts`, `ua-casualty-care` (Rescue) | ⭐ attach `UtilityDecisionLog` at load for the units a check's `decision` cue names (the `/trace/observe` component) — then a `decision` cue is a field cue |
| ~~a squad's drill~~ ✅ **CLOSED by measurement** (triage, `2026-10-22`) | — | ⭐ `SquadDrillTrace` (`Active`, `Kind`, `Phase`, `Care.Stage`) IS in the dump: `{"on": "field", "who": "Squad", "path": "SquadDrillTrace.Kind", "value": 11}` (7 SquadHold · 11 CasualtyCare · 12 FireAndMovement); squad contact: `SquadCognitiveState.Contacts.Count` |
| **a squad's report log** (`/squad` reports) | the platoon scenarios | ⭐ the component that holds it, measured first |
| ⚠ **paths that are NOT in the entity dump** (measured) | `IsEmbarkedTag.Mode`, `TargetMemory.Count` | ⭐ use `embark` cues / `IsEmbarkedTag.Seat`, and `TargetMemory.Entries.N.Score` — ⛔ a path missing from the dump reads as null, so a `field` cue on it never holds; probe it in a scratch copy first |
| ~~a unit spawned at run time has no name~~ ✅ **built** (CE-13151, aero) (an ejected pilot, a gas cloud, a door) | `ua-eject`, `ua-shootdown-eject`, `ua-armed-gas-throwback`, `bt-doors` | ⭐ `"who": "type:206"` — every unit of a TKB type, named or not, read at each sample (`TypeRef`, `IVerifyWorld.OfType`; both tiers). Used by `ua-eject`, `ua-shootdown-eject`; the gas and door scenarios can adopt it |
| ~~two units with one name~~ ✅ **built** | `hill-attack` (two "M1 Abrams"), `test-fire` | ⭐ a name in a cue matches EVERY unit carrying it (`all` / `any` / `atLeast` decide); the golden keys them `Name`, `Name #2` |
| **a distance from a point known only at run time** (the burst, a landing point) | `ua-armed-bomber`, `ua-airborne-drop` | ⭐ a `near` whose `point` is an anchor's position (`"point": "burst"`) |
| **naming a group of units** ("the rioters") | `ua-civ-*` — `*s` also matched "Police rifle" and "Stone source"; the triage used `*st` (Instigator, Protester 1–4), which is fragile | ⭐ a cue on units by SIDE or KIND (`"who": {"side": "Neutral", "type": "Civilian"}`) — the same addition as the spawned-unit row |
| **a building breach or collapse, and "can see"** *(CE-4391 S-5, `2026-11-10`)* | `bd-destruction` | the demo's checks approximate by POSITIONS and traces: *a man inside a sealed room* stands for "walked through the breach"; *the Observer remembers a second hostile* (`TargetMemory.Entries.1.Score`) for "can see through the hole"; *the Occupant is dead* for "the building collapsed". ⭐ A cue `{"on": "breach", "building": "bt-range/House A", "kind": "passage"}` / `"collapse"` reading the `BuildingDamageTable` (or the detonation record's `BuildingBreaches`, which the debug route does not carry) and a `sees` cue (line of sight by the world query) would say them directly |
| **"or" across two cues** (stunned OR down) | `ua-armed-self-defence`, `ua-civ-escalation`, `df-civilian-ordered` | ⭐ `"any": [cue, cue]` — one combinator, no more |

⭐ **Approved `2026-10-25` (R-4077) — and they land in the ONE predicate model, not in `AnchorBook`.** 🔒 User: *"predicates, we should share and unify (this is a generic rule everywhere), not duplicate"*. Every condition gap above that is a condition (by side / kind, `any`, a run-time point, a `decision` cue) is built as a `SearchPredicateDto` + `PredicateCompiler` extension ([Predicate-Infrastructure-Capabilities](Predicate-Infrastructure-Capabilities.md)), and `ConditionBook` lowers its cues to predicates — the same lowering TE-3b (R-4074) asks of the film anchors. The injected `do` is an ACTION, not a condition, and stays in the verifier.

⚠ Until these exist, a check encodes only the expressible part and its `$doc` says what was left out — ⛔ never a weaker condition dressed as the Judge point.

## 10. The replay harness — H1–H4 *(CE-4045; coordinator, `2026-10-26`; build-state: READY-TO-BUILD — RH-1…RH-10 APPROVED, R-4084)*

🔒 **User, `2026-10-26`:** *"Harness leans approved."*

🔒 **User, `2026-10-25`** (the census, H0): *"it relies on that snapshots really save what should be saved … are we saving what needs to be
saved to recording? aren't we saving what should not be?"* · on the harness: *"approved"*, *"yes run H0 first"* (CE-4045).

⭐ **The question:** does a recording REPLAY what the live run did — at real scale, scenario by scenario? Nothing answers it today except
`ParallelEpisodes_ReplayMatchesLiveAtTick25` (one vehicle, an FDP example). H0 (the [census](DESIGN_Replay_Census_H0.md)) asked it of every
TYPE; H1–H4 ask it of whole RUNS, with this verifier.

⚠ **What moved since CE-4045 was written (`2026-10-25`), and why the plan changes:** backend ruled the same day that ⛔ a preview is never
recorded (**R-3053**) and that replay is the ORDINARY world, entered and sought through the cluster master on every host — the editor is a
one-node cluster — with the Replay Browser's sandbox retired from HTTP (**R-3054, R-3055**,
[HTTP through the master](DESIGN_Http_Control_Through_The_Cluster_Master.md) §3). ⇒ the run H1 replays must be a **LIVE** run, and the
replay it checks is the **product's** — read by the SAME `IVerifyWorld` the verifier already has. CE-4045's *"an `IVerifyWorld` over
`ReplayBrowserContext.SandboxRepo`"* is superseded by RH-1.

```mermaid
graph TD
  CLI["Hrot.ClusterRunner --verify a,b --verify-replay playback,seek,branch"]:::grown --> CH["one child editor per scenario (as today)"]
  HTTP["POST /director/verify {scenario, replay: [...]}"]:::grown --> DR
  CH --> DR["DirectorRunner — Verify(Replay) (EditorSubsystem.Update → Tick, once per frame)"]:::grown
  DR --> H["EditorDirectorHost — LoadLive · EnterReplay · SeekReplay · BranchLive (NEW members)"]:::grown
  H --> MC["IClusterMasterControl (exists, R-3054): Transition · SeekReplay"]
  MC --> CM["ClusterMaster in the editor (OrchestratorCore): planner · ReplayMasterModule · ReplaySeekProcessManager · LiveBranchProcessManager (exist)"]
  CM --> W["the editor's ONE world: live → recorded → replayed → branched"]
  DR --> SV["ScenarioVerification + ScenarioGolden (exist): Snapshot · Compare · CompareFrom · CompareNotCarried"]
  SV --> VW["EditorVerifyWorld (exists, unchanged) — DumpEntity reads whatever the world is now"]
  VW --> W
  DR --> TS["RecordingTimelineSource (exists, ui): the recording's Shot / Hit / Blast lanes"]
  DR --> RC["ReplayCarried (NEW, data): DataPolicy + the census's LOSSY / OVER rows"]
  SB["ReplayBrowserContext sandbox"]:::dead -.->|"not used: a second reader of the file (RH-1)"| SV
  classDef grown fill:#fff2cc,stroke:#a68a00
  classDef dead stroke:#c33,stroke-dasharray:4 3,color:#c33
```
*What the picture shows that prose hid: the harness adds NO world reader and NO replay path. Every arrow into the world goes through the
master the product uses, and every snapshot through the reader the goldens already use — so a difference is the product's, never the test's.
The yellow boxes grow members; the only new types are data (`ReplayCarried`) and the report.*

```mermaid
classDiagram
  class VerifyOptions { <<exists, grown>> +ReplayChecks Replay (Playback | Seek | Branch flags) }
  class IDirectorHost { <<exists, grown>> +LoadLive(scenario) +EnterReplay(exerciseId, atSeconds) +SeekReplay(atSeconds) +BranchLive() +string? ExerciseId +ClusterState State }
  class EditorDirectorHost { <<exists, grown>> members via IClusterMasterControl + the cluster state }
  class IClusterMasterControl { <<exists>> Transition(TransitionStateIntent) · SeekReplay(SeekReplayIntent) }
  class DirectorRunner { <<exists, grown>> Verify(Replay): live phase → replay phases → report }
  class ScenarioGolden { <<exists>> Snapshot(rel) · Compare · CompareFrom(a, b, t1, carried) · CompareNotCarried }
  class ReplayCarried { <<NEW, data>> +Carries(component, path) bool — DataPolicy (NoReplay, Transient) + census LOSSY/OVER }
  class ReplayReport { <<NEW>> per phase: first difference, explained differences, shots/blasts by lane }
  class RecordingTimelineSource { <<exists, ui>> Index · lanes by id }
  class EditorVerifyWorld { <<exists, unchanged>> }
  VerifyOptions --> DirectorRunner
  DirectorRunner --> IDirectorHost
  EditorDirectorHost ..|> IDirectorHost
  EditorDirectorHost --> IClusterMasterControl
  DirectorRunner --> ScenarioGolden : live · playback · seek · branch snapshots
  ScenarioGolden --> EditorVerifyWorld
  DirectorRunner --> ReplayCarried
  DirectorRunner --> RecordingTimelineSource : combat lanes of the recording
  DirectorRunner --> ReplayReport
```

```mermaid
sequenceDiagram
  participant R as DirectorRunner (Verify, Replay)
  participant H as EditorDirectorHost → ClusterMaster
  participant G as ScenarioGolden (EditorVerifyWorld)
  R->>H: LoadLive(s) — OperatingLive, paused (it records: R-4000, R-3053)
  loop one step per frame until runFor (the existing loop)
    R->>G: at each reference time t: Snapshot → LIVE[t]
    R->>H: StepBy(1/tickHz)
  end
  R->>H: EnterReplay(this exercise, 0) — the planner: Live → Idle → LoadingReplay → OperatingReplay (R-3055)
  Note over R,H: H1 PLAYBACK — the replay clock stepped once per frame, the same step
  loop until runFor
    R->>G: at each t: Snapshot → PLAY[t], then Compare(LIVE[t], PLAY[t]) with ReplayCarried
    R->>H: StepBy(1/tickHz) — drives the replay clock (route table: /sim/step in a replay)
  end
  Note over R,H: H2 SEEK — the reference times, shuffled (seeded)
  loop each t
    R->>H: SeekReplay(t) → ReplaySeekProcessManager
    R->>G: Snapshot → SEEK[t], then Compare(PLAY[t], SEEK[t])
  end
  Note over R,H: H3 BRANCH — at a chosen T
  R->>H: SeekReplay(T), BranchLive() → LiveBranchProcessManager
  loop until runFor
    R->>G: Snapshot → BRANCH[t]
    R->>H: StepBy
  end
  R->>G: CompareFrom(LIVE, BRANCH, T, carried) + CompareNotCarried
  R->>R: report: per phase the FIRST difference, explained ones apart, shots/blasts LIVE rows vs the recording's lanes
```
*What the sequence shows: each phase compares against the phase that isolates it — playback against LIVE (does the recording hold the
world?), seek against PLAYBACK (does a seek land where playing gets?), branch against LIVE (does a world rebuilt from the recording run on
as the original did?).*

| # | ⭐ lean | rejected — one line each |
|---|---|---|
| **RH-1** | **test the PRODUCT's replay**: the editor's own world, entered and sought through `IClusterMasterControl` (R-3054), read by the existing `EditorVerifyWorld` | an `IVerifyWorld` over `ReplayBrowserContext.SandboxRepo` (CE-4045's first plan) — a second world reader of a path HTTP no longer serves |
| **RH-2** | **the run is a STEPPED LIVE run** — the runner's loop unchanged (one step per frame), only the load differs (`OperatingLive` instead of the preview); its own snapshots are the reference, no `golden.json` needed. ⭐ Free measurement, not a gate: LIVE vs `golden.json` answers *"does a stepped live run equal the preview?"* | replaying the preview — never recorded (R-3053) |
| **RH-3** | **H1 = playback**: enter the replay paused at 0 and step the replay clock once per frame by the run's step; snapshot at the same sim times. ⭐ A stepped run's recording advances its frame ticks by the fixed step (`SteppingTimeController.cs:60`, `MasterSyncController.cs:357`) ⇒ replay seconds = sim seconds — ⛔ **measured first** (H1 step 0) | seeking in H1 — it would mix two questions (H2 isolates the seek) |
| **RH-4** | **explained differences are DATA, listed apart, never masked** (N1): `ReplayCarried` = the component's `DataPolicy` (`NoReplay`, `Transient` ⇒ not carried) + the census's LOSSY / OVER rows (CE-4046's mutated-in-place types until converted, `SelectionState`, `DebugState` pins, `TerrainAssetLoadState`); the report lists them in `CompareNotCarried`'s shape | an allow-list in the harness — the census is the record; a second list rots apart from it |
| **RH-5** | **shots and blasts from the recording's Combat lanes** — the timeline index (`RecordingTimelineSource`, R-4079) built on THIS recording, compared per lane (count, frame, subject) with the live run's `CombatReport` rows | reading `ShotLog` / `DetonationLog` in replay — they live beside the live world and are not recorded (census, Timeline R0 ②) |
| **RH-6** | **H2 = seek**: the reference times in a shuffled, seeded order through `SeekReplayIntent`, each compared with H1's PLAYBACK snapshot | comparing seeks with LIVE — a playback difference would be blamed on the seek |
| **RH-7** | **H3 = branch from replay**: seek to T, go live through the product's `LiveBranchProcessManager`, run on; `CompareFrom` + `CompareNotCarried` — R1's comparison ([Checkpoint](DESIGN_Checkpoint_And_Dry_Run_Restore.md) §1k) on the replay path. ⚠ It needs a stepped LIVE run to repeat from a rebuilt world — measured for the preview only (§7, R1); a red is a work-list row, as R1's are | a new comparator — R1's exists and already separates what a keyframe does not carry |
| **RH-8** | **H4 = the cluster, designed when H1–H3 are green**: the same phases on a `--mode all` / multi-process cluster through the same master routes (R-3054 — the editor is a one-node cluster, so H1–H3 already run the cluster's path), each node read through its own perspective; reads backend's open findings first (the replay span is `null` on non-master hosts) | designing it now — H1–H3 decide what H4 must still prove |
| **RH-9** | **one replay host for the verifier AND the director**: the `IDirectorHost` members RH-1 adds are what a take needs to play on a recording in the editor's replay. ⇒ the timeline design's `ReplayDirectorHost` (TE-5, over the Replay Browser) and these are ONE implementation over `IClusterMasterControl` — ⛔ to be reconciled with the ui lane before either is built | two replay hosts (R-4078: unify and share) |
| **RH-10** | **entry points**: `--verify-replay playback,seek,branch` on the command line (one child per scenario, as today), `{"replay": [...]}` on `POST /director/verify`; the report gains a section per phase; the CI template unchanged (a flag) | a separate command — the verifier is the harness (CE-4045: *"reuse the verifier, never a second harness"*) |

⭐ **CE-4050 is not a blocker here**: the process that recorded the run replays it, so every component's assembly is loaded. It becomes one
when a recording is replayed by another process (H4, the Replay Browser).

### 10-0. ⭐ Step 0 MEASURED (`2026-10-26`) — ⛔ RH-3's premise is FALSE; H1 is STOPPED pending the user (R-106)

`--mode editor --headless`, `ua-tank-ammo`: load live (paused, recording on) → `/sim/step` ×600 → `/replay {atSeconds: 0}` → `/sim/step` ×60 → `/replay/seek 5`.

| # | question | measured | verdict |
|---|---|---|---|
| ① | a stepped LIVE run records | `recording: true`; 600 steps ⇒ sim clock **10.0 s** (14.6 s wall) | ✅ RH-2 holds |
| ② | the recording's frame ticks advance by the step | **2 230 frames for 600 steps**, gaps **2–19 ms**, span **25.16 s** for 10 s of sim — every rendered frame, paused ones too, on the WALL clock | ⛔ **CE-4053** |
| ③ | `/sim/step` steps the replay clock | ⛔ never landed (*"the master never entered the step barrier"*) | ⛔ **CE-4051** |
| ④ | the replay enters at 0 | ⛔ entered at **3.18 s**; a seek to 5 s landed at **1.20 s** | ⛔ **CE-4052** |
| — | also | `GET /exercises` empty while the run records; `inPreview: true` in live and replay (**CE-4054**); the dumper fails on the recording (**CE-4050**) | — |

⇒ the harness did its job before H1 was written: the product's replay clock is not yet usable for a time-for-time comparison. ⭐ **Lean (for the user):**
**H1 seeks by FRAME, mapped through the recording's OWN sim time per frame** (`GlobalTime.TotalTime` read as the index builder plays — the
same table the timeline needs, Timeline §9b ①) via `/replay/seek {frame}` (Replay Browser design RB-2, resolved for every host) — so H1
runs even before CE-4051…4053 are fixed, and asserts them once they are. ⛔ Rejected: waiting for the fixes — H1 would find nothing until
then; mapping by wall time — CE-4053 says it is not the run's time.

### 10-1. ⭐ H1 split — H1a (the recording's DATA, now) · H1b (the product's replay CONTROL, after CE-4051…4053) *(R-4085)*

🔒 **User, `2026-10-26`:** *"note passed to backend. try doing whatever you can without them before they imple,ment that"*.

📐 **Measured first** (a probe over the step-0 recording, every Hrot/Fdp assembly loaded, `ReplayBrowserContext`): every recorded frame
carries the run's `GlobalTime` — **601 distinct sim frames (0…600)**, 1 629 paused duplicates, `TotalTime` 10.0000 at sim frame 600. ⇒ a
recorded frame can be matched to the live snapshot by its OWN sim frame number, whatever the wall clock says (CE-4053).

| | H1a — NOW | H1b — after the fixes |
|---|---|---|
| asks | does the RECORDING hold the world, applied by the product's player? | does the product's replay CONTROL (enter, seek, step through the master) show it? |
| reads the recording with | `ReplayBrowserContext` → `PlaybackController` / `PlaybackSystem.ApplyFrame` — ⭐ the SAME player the product's `ReplayModule` drives | `POST /replay`, `/replay/seek {frame}`, `/sim/step` (RH-1 as approved) |
| aligned by | the recorded `GlobalTime.FrameNumber` (first frame of each live snapshot's sim frame) | the same, once CE-4052/4053 make time mean sim time |
| where | the verify process itself, after the live run is stopped (the recording is closed) — every assembly is loaded, so CE-4050 cannot bite | the same process |
| compares | `ScenarioGolden.CompareFrom(LIVE, RECORDED, 0, carried)` + `CompareNotCarried` — R1's comparator; `carried` = the recording's OWN schema manifest (`<file>.meta.json`, the reader R1 uses) | the same |

⚠ **RH-1 is not reversed:** RH-1 rejected a sandbox AS the replay under test. H1a tests the recording's data through the product's own
player; H1b still tests the product's control path — the two halves the step-0 findings separate.

```mermaid
classDiagram
  direction LR
  class VerifyOptions { <<exists, grown>> +bool Replay }
  class IDirectorHost { <<exists, grown>> +LoadLive(scenario) +IsOperatingLive +StopLive() +IsIdle +LiveRecordingPath +OpenRecording(path) RecordedRun }
  class EditorDirectorHost { <<exists, grown>> live load / stop through the editor's master (IClusterMasterControl) · the recorder's file path }
  class RecordedRun { <<NEW>> +bool AdvanceToSimFrame(long) +IVerifyWorld World +Dispose() }
  class RecordedRunWorld { <<NEW>> IVerifyWorld over the playback world — the same entity dump as the HTTP route, serializer-backed }
  class VerifyWorldNames { <<NEW, extracted>> Named(repo) · NameOfEntityIndex(repo, i) — shared with EditorVerifyWorld (no copy) }
  class ReplayBrowserContext { <<exists>> LoadRecording · StepForward · SandboxRepo }
  class ScenarioGolden { <<exists, grown>> Snapshot · CompareFrom · CompareNotCarried · +CarriedBy(recording) (moved from VerifyCommand.Carried) }
  class DirectorRunner { <<exists, grown>> Verify(Replay): load LIVE → steps + snapshots → StopLive → OpenRecording → advance + snapshot → compare }
  class EditorVerifyWorld { <<exists>> }
  DirectorRunner --> VerifyOptions
  DirectorRunner --> IDirectorHost
  EditorDirectorHost ..|> IDirectorHost
  IDirectorHost ..> RecordedRun : OpenRecording
  RecordedRun --> ReplayBrowserContext
  RecordedRun --> RecordedRunWorld
  RecordedRunWorld --> VerifyWorldNames
  EditorVerifyWorld --> VerifyWorldNames
  DirectorRunner --> ScenarioGolden : LIVE and RECORDED snapshots
```

```mermaid
sequenceDiagram
  participant R as DirectorRunner (Verify, Replay)
  participant H as EditorDirectorHost
  participant G as ScenarioGolden
  participant P as RecordedRun (ReplayBrowserContext)
  R->>H: LoadLive(s) — the master: OperatingLive, paused, recording
  loop one step per frame until runFor
    R->>G: LIVE snapshot every s (full components), with its sim frame
    R->>H: StepBy(1/60)
  end
  R->>H: StopLive() — Idle, the recorder closes the file
  R->>H: OpenRecording(LiveRecordingPath)
  loop each LIVE snapshot
    R->>P: AdvanceToSimFrame(f)
    R->>G: RECORDED snapshot through RecordedRunWorld
  end
  R->>R: CompareFrom(LIVE, RECORDED, 0, CarriedBy(recording)) + CompareNotCarried → the report's replay section
```
*What it shows: H1a needs NOTHING from the master after the live run — no replay transition, no replay seek, no replay step — so CE-4051…4053
cannot mask a data defect, and a data defect cannot be blamed on them.*

#### 10-1a. As built (`2026-10-26`, coordinator) — where it deviates from the two diagrams above

| diagram says | built | why |
|---|---|---|
| `OpenRecording(path) RecordedRun` | returns **`IRecordedRun`** (`AdvanceToSimFrame`, `SimFrame`, `World`, `Dispose`); `RecordedRun` is its one implementation | the rails compare with no recording file — the same reason `IDirectorHost` and `IVerifyWorld` are interfaces |
| `EditorDirectorHost` grows members | five REQUIRED constructor arguments (`loadLive`, `stopLive`, `state`, `recordingPath`, `openRecording`), wired in `EditorSubsystem` §8a | the silent-default rule: one production caller, and it holds every one |
| `LoadLive` through the master | `DebugApiService.LoadScenarioLive(name, startPaused: true)` — the SAME load as `POST /scenario/load/live` (late-bound, as the verify world is); `StopLive` = an `Idle` transition on `OrchestrationBusMasterControl`; the file = `RecordReplayController.ActiveRecordingModule.FilePath` (read while it records — the recorder forgets it on close) | no second load path |
| `DirectorRunner` Verify(Replay) | a new phase **`Checking`** (after `Playing`): waits for `Idle` and the file to close, then matches ONE live snapshot per frame (the editor stays responsive), then compares | a whole recording in one frame would freeze a windowed editor |
| — | a replay check compares NO `golden.json` (`golden: none`): its reference is the run itself, every component in full, every second at least (finer when `golden.every` is) | RH-2 — a live run is not the preview a golden was recorded from |
| — | the result: `VerifyResult.Replay` (`same` · `different` · `failed`), `ReplayDiff` (the first difference, or why it failed), `ReplayNotCarried` (by the manifest — never the verdict), `ReplaySnapshots`; `Passed` needs `Replay` null or `same` | the report's replay section (RH-10) |
| — | entry points: `--verify-replay` (a switch — H1a is one phase; RH-10's phase list comes with H1b), `POST /director/verify {replay: true}` (also with `fresh`) | RH-10 |
| `ScenarioGolden.CarriedBy` | moved from `VerifyCommand.Carried`, returns null when the file has no manifest (then every component is compared, and the report says so) | one reader for R1's checkpoint and H1a's recording — a checkpoint IS a one-frame recording |
| `VerifyWorldNames` | extracted from `EditorVerifyWorld`; `RecordedRunWorld` dumps through `EntityStateExtractionService(repo, null, serializer)` + `DebugApiService.DumpToJsonNode` (now `internal`) | the recorded snapshot is written exactly as `GET /entities/{id}` writes the live one |

Rail: `DirectorRunnerTests.CE4045_H1a_TheLiveRun_IsComparedWithItsOwnRecording_FrameBySimFrame` (a faithful recording ⇒ same; a recorder
that loses `Health` ⇒ different from t=2 s, naming the unit and the component; a component outside the manifest ⇒ listed apart).
🔴 Red-proof: a snapshot mapped one sim frame late ⇒ `different`.

#### 10-1b. ⭐ H1a MEASURED on the four feature scenarios (`2026-10-26`, `coordinator@3cb5d8889`, fresh process each, `--verify-replay`)

| scenario | replay (snapshots, every 1 s) | listed apart (not in the manifest) | the run's own checks |
|---|---|---|---|
| `ua-tank-ammo` | ✅ **same** (61) | `PendingNetworkAck` on every unit at t=0 | ⛔ 1 red — CE-4055 (also red in the preview, same times) |
| `bt-grenade-posture` | ✅ **same** (13) | `PendingNetworkAck` at t=0 | ⛔ *"the standing man … is hurt"* — see CE-4055 |
| `ua-civ-melee` | ✅ **same** (41) | `PendingNetworkAck` at t=0 | ✅ |
| `ua-posture` | ✅ **same** (61) | `PendingNetworkAck` at t=0 | ✅ |

⇒ ⭐ **the recording HOLDS the run** on all four: every unit, every recorded component in full, at every second, played back by the
product's player — the half of the replay question CE-4051…4053 cannot reach. ⭐ **RH-2's free measurement:** a stepped LIVE run gives
the SAME verdict times as the preview (`ua-tank-ammo`: 8.93 · 28.5 · 39.12 · 51.07 s in both). ⚠ What this does NOT cover yet: the product's
replay CONTROL (H1b, after CE-4051…4053), seek (H2), branch (H3), and shots / blasts (RH-5 — the recording's Combat lanes).
⚠ The not-carried lines print the live side as "golden" and the recorded side as "run" (the comparator's words, shared with R1).

### 10-2. ⭐ The harness after During Action Review *(R-4086, `2026-10-26`)*

🔒 **User, `2026-10-26`:** *"yes write the addendum note, and approved"* — on the re-cut below, after backend's
[DAR design](DESIGN_Replay_Time_Axis_And_Review.md) (R-3056…R-3063). Backend: NOTE_Coordinator_To_Backend_Review_Harness.

```mermaid
sequenceDiagram
  participant R as DirectorRunner (Verify, review)
  participant H as EditorDirectorHost → ClusterMaster
  participant G as ScenarioGolden
  R->>H: LoadLive(s) — paused, recording
  loop one step per frame until T
    R->>G: LIVE snapshot every second
    R->>H: StepBy(1/60)
  end
  R->>G: LIVE[T] full (the world the review must give back)
  R->>H: EnterReview(atSimSeconds t < T) — LoadingReview → OperatingReview (DAR §3c)
  loop sim-axis steps from t to T
    R->>G: REVIEW snapshot, then Compare with LIVE at the same sim time
    R->>H: step on the Sim axis
  end
  R->>H: ExitReview — UnloadingReview → OperatingLive, paused at L = T
  R->>G: AFTER[T], then CompareFrom(LIVE[T], AFTER[T]) — the return is exact
  loop until runFor
    R->>G: LIVE2 snapshot every second
    R->>H: StepBy(1/60)
  end
  R->>R: CompareFrom(straight run, LIVE2, T, carried) — R1's comparator, the next N steps = the straight run
```
*What the picture shows that prose hid: ONE run answers both of DAR's acceptance questions — does the review show what live was, and does
live come back exact — and the second half is R1's comparator unchanged, so the review is judged by the same rule as a checkpoint restore.*

| # | ⭐ ruled | was | why |
|---|---|---|---|
| ① | **RH-3 SUPERSEDED** — replay seconds are wall seconds for good (R-3056); a sim address is `atSimSeconds` through DAR's `ReplayTimeMap` | RH-3: a stepped run's replay seconds = sim seconds | step 0 measured wall gaps of 2–19 ms per step (CE-4053) |
| ② | ✅ *(BUILT, §10-4)* **H1b waits for DAR P1** (`atSimSeconds`, the Sim-axis step — DAR §8 rows 9, 10, 12), not for CE-4051…4053 (fixed / ruled) | §10-1: H1b after CE-4051…4053 | `/sim/step` in a replay advances wall time, which lands between a stepped run's sim frames |
| ③ | ⭐ **H5 — the review phase** (the picture): live to T, review back to t, compare, return, compare, run on, compare with a straight run. Built by the coordinator once DAR **P3** lands; ⭐ it IS DAR P3's scenario-scale acceptance — backend keeps its unit rails and points P3's report at H5 (one oracle) | — | DAR P3's acceptance is *"R1's oracle reused"* — the verifier already owns that oracle |
| ④ | **H2 gains a WIRE check** once DAR **PW** lands: after each seek the DDS instances alive on a test reader equal the world's owned ids (DAR §12e at scenario scale; CE-3331). ⛔ **AMENDED `2026-10-26` — it lives in H4, not in the editor's verifier:** 📐 the editor builds with `OfflineNetworkFactory` (`OfflineNetworkFactory.cs:16-23` — "no DDS is allocated", a `NullReplicationModule`), so a `--mode editor` run puts nothing on the wire to check; the unit half is backend's `CycloneNetworkCleanupSystemTests` (CE-3331) | H2: world only | R-3062: every world swap disposes its potential zombies on the wire |
| ⑤ | **H1a unchanged**; once v7 lands its `RecordedRun` reads the sim frame from the frame index instead of decoding each frame's `GlobalTime` | — | DAR P0 rows 1–3 |
| ⑥ | **H1 also asserts live lanes = recorded lanes** once ui builds `LiveTimelineSource`: the run's live index equals the index rebuilt from its recording, lane by lane | — | the timeline addendum's item 6 (R-4087) |

Rejected: a review-only harness — cluster replay (H1b) and the branch (H3) are different product paths and keep their phases · waiting for
P3 before re-cutting — ①, ② and ④ do not depend on it · a second scenario oracle in backend — two oracles drift apart (R-4078: unify).

### 10-3. ⭐ H5 — the review check *(coordinator, `2026-10-26`; build-state: BUILT — R-4086 ③; as built §10-3a)*

```mermaid
sequenceDiagram
  participant P as VerifyCommand (parent, --verify-review-at T)
  participant A as child A — straight LIVE run
  participant B as child B — LIVE run with a review at T
  participant M as the editor's master (ReplaySessionIntents)
  P->>A: --verify s, HROT_VERIFY_REVIEW {at: T, straight: true}
  A->>A: LoadLive · a full snapshot every second to runFor → A.json
  P->>B: --verify s, HROT_VERIFY_REVIEW {at: T, straight: false}
  B->>B: LoadLive · a full snapshot every second to T (LIVE)
  B->>M: EnterReview(atSimSeconds 0) — OperatingReview
  loop each LIVE snapshot time t ≤ T
    B->>M: Seek(atSimSeconds t)
    B->>B: wait until the clock stands at t · REVIEW[t] · compare with LIVE[t] (carried = the recording's manifest)
  end
  B->>M: ExitReview — OperatingLive, paused at T
  B->>B: wait until the clock stands at T · AFTER[T] · compare with LIVE[T], every component
  B->>B: step on to runFor (the same snapshots) → B.json
  P->>P: CompareFrom(A, B, T) — the run after a review is the straight run
```
*What the picture shows that the prose hid: three comparisons, three questions — REVIEW vs LIVE (does the review show what live was), AFTER vs
LIVE[T] (does live come back exact), B vs A from T (does live RUN ON as if nothing happened) — and only the third needs a second process,
exactly as R1's restore oracle did, which is why the parent is R1's shape.*

```mermaid
classDiagram
  direction LR
  class VerifyOptions { <<exists, grown>> +ReviewCheck? Review }
  class ReviewCheck { <<NEW record>> +double At +bool Straight +string RunOut +double Every }
  class IDirectorHost { <<exists, grown>> +EnterReview(simSeconds) +SeekReview(simSeconds) +ExitReview() +IsOperatingReview }
  class EditorDirectorHost { <<exists, grown>> one IClusterMasterControl for StopLive and the review }
  class ReplaySessionIntents { <<exists, backend>> EnterReview · Seek · ExitReview — the ONE construction }
  class DirectorRunner { <<exists, grown>> phases Reviewing · Returning between two Playing stretches }
  class VerifyResult { <<exists, grown>> +Review +ReviewDiff +ReviewNotCarried +ReturnDiff +ReviewSnapshots }
  class VerifyCommand { <<exists, grown>> +RunReviewChecks — R1's two-children shape }
  VerifyOptions --> ReviewCheck
  DirectorRunner --> IDirectorHost
  EditorDirectorHost ..|> IDirectorHost
  EditorDirectorHost --> ReplaySessionIntents
  DirectorRunner --> VerifyResult
  VerifyCommand ..> DirectorRunner : two children
```
*What the picture shows: no new replay path — the review goes through backend's one intent construction (the same as `/review` and the
facade), and the oracle is the existing `ScenarioGolden.CompareFrom`.*

| rule | why |
|---|---|
| both children run LIVE (`LoadLive`) | the straight run must be the same kind of run as the reviewed one; a preview is never recorded (R-3053) |
| a seek "lands" when the world's clock stands at the target (±½ step) for 3 frames; a miss past the timeout is reported with the landed time, never compared silently | backend measured a review seek landing at 9.895 s for 10 s (§12k of DAR) — the harness says how far it missed |
| REVIEW vs LIVE uses the recording's manifest as `carried`; AFTER vs LIVE[T] compares EVERY component | the review shows the recording; the return is the FULL checkpoint (R-3063) — anything it drops is a finding |
| the runner's checks keep judging the whole live run; the review's frames are not observed | the review is a look back, not part of the run |

#### 10-3a. ✅ As built and MEASURED (`2026-10-26`, `coordinator@cabbffe0a`)

| deviation from the two diagrams | why |
|---|---|
| the review's outcome is kept in the runner and copied into the result at the end of the run | the result exists only at `FinishItem` |
| the review is compared only with the live snapshots at the times it actually STOOD at | ⚠ the comparator pairs snapshots by index — 📐 measured: a review that missed 0 s shifted every later pair by one second |
| the review's entry waits for the step in flight (`retired >= issued`) and snapshots the world it leaves (`atLive`) itself | with the master a frame behind, the live point is one step past the review time |
| `EditorDirectorHost` takes one `IClusterMasterControl` for `StopLive` and the review (the `stopLive` argument is gone) | one master path |

Rail: `DirectorRunnerTests.CE4045_H5_*` (fake editor: review 0/1/2 s, return, run on = straight; a return that drops the health caught
twice) — red-proved (the return compared against the review's last snapshot ⇒ red).

📐 **Live, `ua-civ-melee`, `--verify-review-at 10`** (two fresh processes, 168 s):

| question | measured | verdict |
|---|---|---|
| does the review show the live run? | at 1 … 10 s: **every recorded component equal** (no difference); `PendingNetworkAck` listed apart (not in the manifest) | ✅ |
| does a review enter at 0 s? | ⛔ it never stands at 0: the clock read 4.92, 4.6 and 4.0 s in three runs, though the entry lands on recorded frame 4 (sim 0) | ⛔ **CE-4056** (backend) |
| does live come back exact? | every component equal at L = 10.017 s **except `PendingNetworkAck`** (present at L, gone after the return) | ⛔ **CE-4057** (backend) |
| does live run on as if straight? | first difference at 11 s: `PendingNetworkAck` only (the straight run keeps it) | ⛔ CE-4057 |
| ⭐ **re-run `2026-10-27`** after backend's fixes (`coordinator@290a6ef69`, backend `bad9aa626`) | the review stands at 0 s; **review same, return exact, after same** (51 s) — `PendingNetworkAck` is recorded now and comes back | ✅ CE-4056, CE-4057 fixed |

#### 10-3b. ✅ An EPISODE run under H5 *(coordinator, `2026-12-03`, CE-4792 / CE-4819)*

| what the episode scenarios found | the fix |
|---|---|
| the RETURN lost `RuleEdit` on every rule — it was `NoReplay`, and the return is the full checkpoint of RECORDED types (R-3063) | ⭐ `RuleEdit` is recorded (`RuleControl.cs`) — the third such case after `PendingNetworkAck` (CE-4057) and `WeaponDeviceAim`: ⛔ a component a live run keeps must never be `NoReplay` |
| the RUN AFTER differed in the trainee's man: his `EntityGuid` (and every macro arg naming him) was `Guid.NewGuid` at the one creation point, so two processes never agree | ⭐ the deploy derives it from his check-in — `Derive(nil, "trainee-man:<check-in>:<n>")`, his devices / weapon / cabin vehicle from his (`DeployProcessorSystem`; ED-2's rule). ⚠ other run-time creations (a player's role deploy) still mint at random — none is in an H5 scenario |
| ⛔ the review's two children wrote the REPO's `data/nodes` — `RunChild` set no private staging root — so two review checks in parallel collided in the macro sync and one load was abandoned | ⭐ `VerifyCommand.PrivateStaging` — the ONE rule for every verify child (the per-scenario loop and `RunChild`) |

📐 Measured `2026-12-03`, the three run in PARALLEL (JOBS=3): `tr-episode-seek`, `tr-cabin-replay`, `tr-episode-late-join` (review at 16 s, the key added) — review same, return exact, after same; no child wrote the checkout's `data/nodes`.

### 10-4. ✅ H1b as built `2026-10-26` — the product's replay, sought by recorded sim time *(R-4086 ②)*

```mermaid
sequenceDiagram
  participant R as DirectorRunner (Verify, replay)
  participant H as EditorDirectorHost
  participant M as the master (ReplaySessionIntents)
  R->>R: H1a — the stopped run's recording in a sandbox (§10-1)
  R->>H: wait for Idle
  R->>M: EnterReplay(the newest finished exercise, atSimSeconds first t)
  loop each LIVE snapshot time t
    R->>R: wait until the clock STANDS at t · PLAYBACK[t]
    R->>M: Seek(atSimSeconds next t)
  end
  R->>M: Idle
  R->>R: CompareLookBack — PLAYBACK vs LIVE at the times it stood at (carried = the manifest)
```
*What the picture shows: H1b is H5's look-back loop with another way in (a replay from Idle) and another way out (Idle) — ONE loop, one
result shape (`LookBackResult`: verdict, snapshots, diff, not-carried, problems), one intent construction.*

| as built | why |
|---|---|
| `--verify-replay` runs H1a THEN H1b in the same child; the JSON gains `"playback"` beside H5's `"review"` (both `LookBackResult`) | one command, two halves of the replay question |
| `ReplaySessionIntents.EnterReplay` added; `DebugApiService.Master` (`POST /replay`, `/replay/seek`, `/review`) now builds through `ReplaySessionIntents` — they had their own inline copies (⚠ cross-lane edit, backend's file) | R-3059: a click, a request and the verifier are the same request |
| a replay is sought with the same `SeekReplayIntent` as a review (`SeekReview` on the host) | one seek path |
| ⚠ not built: leaving a review / replay when the runner is STOPPED or throws | the host would stay in the review / replay — a known gap |

Rail: `DirectorRunnerTests.CE4045_H1b_*` (one entry, one seek per later snapshot by sim time, Idle at the end; a replay that loses the
health ⇒ different from t = 2 s naming Runner / Health) — red-proved (the replay's seeks skipped ⇒ the loop times out).

📐 **Live, `ua-civ-melee`, `--verify-replay`** (`coordinator@b97d9bcec`): H1a ✅ same (41 snapshots); H1b — ✅ **the product's replay
shows the live run at 1 … 40 s, every recorded component equal** (`PendingNetworkAck` listed apart, not recorded); ⛔ the ENTRY at 0 s
never stands there (clock 26.6 s) — ⇒ **CE-4056 is the entry path for a replay as well as a review** (a `TransitionState` with a sim
target), while every `SeekReplay` lands. ⭐ **Re-run `2026-10-27`** after backend's CE-4056 fix (a seek BACK stood one seek behind — the entry was not the cause): H1a and H1b **same**, 41 snapshots, no problem listed.

### 10-5. ✅ H2 as built `2026-10-27` — the replay sought again, shuffled *(RH-6)*

⭐ Part of the replay check (`--verify-replay`): after H1b's in-order look-back, the SAME replay is sought to the same moments in a shuffled
order (seed `ScenarioVerifyRun.SeekShuffleSeed` = 4045, never the in-order walk), and each moment is compared with what **H1b** showed there —
not with live, so a difference can only be the seek's. Backward seeks are the point: 📌 CE-4056 (a seek BACK stood one seek behind) was found
live and only live, because in-order seeks never go back. `VerifyResult.Seek` (`"seek"` in the report, `SEEK` in the print); `Passed` needs it
same. The comparison sorts the visited snapshots by time first (the comparator pairs by index). Rails: `CE4045_H1b_*` (the seeks after H1b are
a shuffled permutation of the four moments; SEEK same) · `CE4045_H2_ShuffledSeeks_CatchASeekBackThatStandsOneSeekBehind` (a fake replay
whose backward seek shows the last seek's world under the new clock: H1a same, H1b same, **H2 different**, the item fails).

### 10-6. H3 step 0 — the branch, measured `2026-10-27` *(RH-7; before building H3)*

📐 `--mode editor --headless`, `ua-civ-melee`: live to 10 s → Idle → `OperatingReplay` → seek `atSimSeconds: 5` (lands) →
`POST /cluster/transition {target: "OperatingLive"}` (the D18 branch, `LiveBranchProcessManager`).

| question | measured | verdict |
|---|---|---|
| does the branch come live? | ✅ OperatingLive in < 1 s; the node: *"Live-from-Replay branch complete (branchedExerciseId=…, history 1465 frame(s))"*; steps run (+1.0 s per 60) | ✅ |
| does it come live at the branch point's SIM time? | ⛔ the clock reads **12.71 s** for a branch at sim 5 s — the WALL seconds of that point (the run was stepped over HTTP: 23.7 s of wall for 10 s of sim) | ⛔ **CE-4065** (backend) |
| `target: "LoadingLive"` | ⚠ accepted, and the cluster PARKS in `LoadingLive` (30 s, clock frozen) — an intermediate state as a target | ⚠ in CE-4065 |

⇒ H3's intent is `TransitionStateIntent(OperatingLive)` from a replay. ⭐ H3 will run its comparison from T on the BRANCH's own run time
(`t0 = clock at the branch − T`), so the offset does not shift the comparison grid — what it measures is whether the WORLD goes on as the straight run did.
⛔ **Corrected by the live run (§10-7):** the offset is NOT harmless to the world — the world keeps its timers as absolute sim times, so a clock
that jumps forward changes what happens (a second blow lands). H3 cannot be green until CE-4065 is fixed.

### 10-7. ✅ H3 as built `2026-10-27` — the replay, branched live at T, runs on as the straight run *(RH-7)*

```mermaid
sequenceDiagram
  participant V as ScenarioVerifyRun (H3)
  participant R as DirectorRunner
  participant H as EditorDirectorHost
  participant M as the master
  Note over V: the straight live run passed T: the actions applied by then are kept (as R1's sidecar keeps them)
  Note over V,M: … H1a, H1b, H2 as before — still in the replay
  V->>M: Seek(atSimSeconds T) — SeekReplayIntent
  V->>V: wait until the clock STANDS at T (±½ step, 3 frames)
  V->>H: BranchLive() → ReplaySessionIntents.BranchLive() — TransitionState(OperatingLive), D18
  V->>V: wait for OperatingLive, paused, its clock standing (3 frames) — that clock is C
  V->>V: a new ScenarioVerification from T (t0 = C − T), the kept actions marked done
  V->>R: ResumePlaying(t0) — the run time counts from the branch's clock, the stepping bookkeeping rebased
  loop one step per frame until runFor
    R->>V: OnFrame — snapshot every second · BeforeStep — actions due after T
  end
  R->>V: Finish → CompareFrom(LIVE, BRANCH, T, carried) + CompareNotCarried
  V->>M: Idle — then the item is judged (Branch, BranchAt, BranchClock)
```
*What the picture shows that prose hid: the branch runs through the RUNNER's own loop again (one step per frame, the same stepping rule) —
the only new seam member is `ResumePlaying(t0)`, because a branch's clock is its own (CE-4065), not the straight run's.*

| as built | why |
|---|---|
| `VerifyOptions.BranchAt` (with `Replay`), `--verify-branch-at T` (implies `--verify-replay`); T snapped UP to the snapshot grid | the branch starts from a live snapshot's world, so T must be one |
| `ReplaySessionIntents.BranchLive()` — one `GoLive()` shared with `ExitReview()`; `POST /review/exit` now builds through it (it had an inline copy — ⚠ cross-lane edit, backend's file) | one construction per intent (R-3059) |
| `IRunContext.ResumePlaying(double? t0)` — ⚠ cross-lane edit (ui's runner, `Hrot.Presentation`) | the run time must count from the branch's clock; without it `masterBehind` holds every step |
| H3 compares on what the recording CARRIES (its manifest), as H1b — not every component | the branch's world is rebuilt from the recording; what it does not carry cannot come back (listed in `notCarried`) |
| `BranchClock` is reported, never compared | 📐 CE-4065 — the clock comes up on wall seconds; H3 measures the WORLD, and the offset going to 0 will show backend's fix |
| ⚠ a check action anchored on a moment BEFORE T is not re-anchored in the branch (its book starts at T) — it shows as an `H3 run:` problem | R1 has the same limit; no scenario measured with one yet |

Rail: `DirectorRunnerTests.CE4045_H3_TheReplay_BranchedLiveAtT_RunsOnAsTheStraightRun` (fake: the branch comes up 7.71 s off; ① same at
2 and 3 s, the 1.5 s action applied once, the clock reported, Idle at the end; ② a branch that drops the health ⇒ different from t = 2 s
naming `Health`, while H1a / H1b / H2 stay same; a branch outside the replay check is refused).

📐 **Live, `ua-civ-melee`, `--verify-branch-at 5`** (`coordinator@ed5f3d2a0`, one fresh process, 78 s of wall for the item):

| phase | measured | verdict |
|---|---|---|
| H1a — the recording | 41 snapshots, same | ✅ |
| H1b — the replay in order | 40 of 41 moments same; ⛔ the seek to **20 s stood at 19.983 s** (one frame short, past ±½ step) for 30 s | ⛔ **CE-4066** (backend) — seen once; H1b was green on two earlier runs |
| H2 — shuffled seeks | 40 moments, same | ✅ |
| H3 — does the branch come live? | ✅ *"Live-from-Replay branch complete … history 303 frame(s)"*, paused, the run went on to 40 s (36 snapshots) | ✅ the harness works end to end |
| H3 — the branch's clock | **9.29 s** at T = 5 s (+4.29 s) | ⛔ CE-4065 |
| H3 — does the world go on as the straight run? | ⛔ from **t = 6 s**: the policeman is hit a SECOND time (health 90 vs 95, `ResolvedStyle.DamageLevel` 10 vs 5, `RecentSenses.Hit` at branch clock 9.56 = run 5.27 s); every time-stamped field (`KnockedDownUntil`, `Restless.NextAt`, …) is on the shifted clock | ⛔ **CE-4065 is behavioural**, not cosmetic — ⚠ the mechanism (timers due at once on a clock 4.29 s ahead) is inferred: the rioter's strike timer sits in `BrainDiagnostics`, which the recording does not carry. The proof is H3 again after the fix |
| ⭐ **re-run** after backend's CE-4065 fix (`coordinator@be7dcd3a6`, 48 s) | H1a / H1b / H2 **same** (41 each — CE-4066 did not recur); the branch came live on clock **5 s** ✅; the second blow is GONE ✅; ⛔ BRANCH still different from 6 s — snapshot at **6.0215**, the rioter 0.1 m on, `Restless.NextAt` fired one sample early: 📐 **every step after the branch advances 0.023 s** — the master logs `STEP #1 … TargetSimTime 5.023, StepSize 0.0167s`, `#2 5.046`, `#3 5.069` …; 35 s of branch took 1509 steps (2100 expected) | ⛔ **CE-4067** (backend) — the step is 1.39× its size after a branch. ⭐ Not H3's alignment: the branch STARTS on 5 s exactly; it drifts per step |

### 10a. Claim table — what the leans rest on

| claim | code — how it IS | design — how it was MEANT |
|---|---|---|
| a preview is never recorded; a live run records on every node | `/recording/start` retired (HTTP-through-master §3 as built) | ✅ R-3053, R-4000 |
| in a replay the ordinary readers read the replayed world | `DebugApiService.Master.cs:94` `EnterReplay` publishes the master's transition; `/entities` reads the host's world | ✅ HTTP-through-master §3 ("reading a replay") |
| the master can enter, seek and branch a replay in the editor | `IClusterMasterControl.Transition` / `SeekReplay` (`IClusterMasterControl.cs:21-24`); `OrchestratorCore.cs:146` builds `LiveBranchProcessManager`; the editor runs that core | ✅ HTTP-through-master §1 (known-conflict: AQ86 measured false) |
| a stepped run's recording ticks advance by the step | ✅ `SteppingTimeController.cs:60` (`TotalWallTicks` = unscaled total time) · `MasterSyncController.cs:357` (`+= fixedDelta`) · `RecorderTickSystem.cs:88` stamps `GlobalTime.TotalWallTicks` | ⚠ mgmt-1 (~l.1300-1430) designs `TotalWallTicks` for continuous play (the PLL); silent on stepping ⇒ RH-3's mapping is MEASURED in H1 step 0 |
| the replay clock steps with `/sim/step` | ⛔ not measured in code here | ✅ HTTP-through-master §3: *"during a replay they drive the replay clock"* |
| the golden's snapshot and compare exist | ✅ `ScenarioGolden.Snapshot` / `Compare` / `CompareFrom` / `CompareNotCarried` (`ScenarioVerification.cs:333-520`) | ✅ §4, Checkpoint §1k |
| shots / blasts are not in a replay as `CombatReport` rows | ✅ `ShotLog.cs:68` per-world side store; the timeline's Combat lanes read the recorded events (`CombatTimelineLanes`) | ✅ census §2; Timeline §9 TL-5, §9d |
| a stepped LIVE run repeats from a rebuilt world | ⛔ not measured — R1 measured the PREVIEW only | ⛔ R-3035 says stepped mode is deterministic; ⚠ load-bearing for H3 only, and H3 measures it |

### 10b. INVENTORY

```
scripts/cbm.sh search_graph name_pattern=".*(Verify|Golden|Replay|Recording|Playback|Sandbox).*" label=Interface
   → 5: IRecordReplayController, IRecordingExportService, IRecordingSearchService, IReplayRestoreGated, IVerifyWorld
scripts/cbm.sh search_graph name_pattern=".*(Verify|Golden|ReplayExtraction|ReplayContext|Sandbox|RecordingStart|RecordingSession|RecordingControl).*" label=Class
   → CommandLineVerify, EditorVerifyWorld, FreshVerifyJobs, ScenarioGolden, VerifyCommand, VerifyOptions, VerifyResult (+ AiGoldenSnapshot,
     EqsGolden* — unrelated goldens)
grep: IClusterMasterControl (+ OrchestrationBusMasterControl), DebugApiService.Master.cs (EnterPreview, EnterReplay, SeekReplayTo, StopReplay,
   GetReplayStatus), ReplayMasterModule, LiveBranchProcessManager, ReplaySeekProcessManager; "ReplayMatchesLive" → only
   ParallelEpisodes_ReplayMatchesLiveAtTick25 (FDP example) and .dev/_DONE/demos-1 (the batch that built it)
docs: DESIGN_Replay_Census_H0.md · DESIGN_Http_Control_Through_The_Cluster_Master.md §3-§4 · DESIGN_Checkpoint_And_Dry_Run_Restore.md §1k ·
   DESIGN_Director_Timeline_Editor.md §9c-§9d · designs/mgmt-1/DESIGN.md (TotalWallTicks) — searched docs/ + .dev/ for "replay fidelity",
   "verify-replay", "replay equals live": none
check_index_coverage is not available through the CLI ⇒ these totals are not proof of completeness
```

### 10c. Build order and acceptance

| step | builds | accepted when |
|---|---|---|
| **0** | measure on one feature scenario (`ua-tank-ammo`): a stepped LIVE run in the editor records; the recording's frame ticks advance by the step; `/sim/step` steps the replay clock by the same step; replay enters at 0 | four numbers in §10a's ⛔ rows, each with its file:line |
| **H1** | `IDirectorHost` live + replay members over `IClusterMasterControl` · Verify(Replay) playback phase · `ReplayCarried` from DataPolicy + the census · the Combat lanes compare · the report | the four feature scenarios: PLAY = LIVE at every reference time except the listed explained differences; shots / blasts per lane equal; a mutation (a component made `NoReplay` that a reader needs) turns it red |
| **H2** | the seek phase | shuffled seeks equal playback on the four |
| **H3** | the branch phase (R1's comparator) | equal, or a work list like R1's |
| **H4** | §10 RH-8, written then | — |

## 11. ✅ The two-tier suite — deterministic editor + nightly cluster *(coordinator, `2026-11-16`; build-state: BUILT (`backend`, `2026-11-17`; as built §11.5) — RT-3, RT-5, RT-6, RT-8 and the unchecked scenarios BUILT; ⚠ RT-7 PARTIAL — 407 conditions wait for grammar cues (CE-3466); RT-8's first manual run waits for the default branch — RT-1…RT-3, RT-5…RT-8 APPROVED (R-4279), RT-4 and RT-9 WITHDRAWN)*

🔒 User, `2026-11-16`, verbatim: *"i guess the truly trustworthy and reproducible and usable for overnight regression runs is only the fully
deterministic run; the networkless editor where everything is easier and faster (networkless) could be used for quicker tests and overnight
(slow and long) we migh need to test also the replication (clusterruneer -m all or something like that) as that can reveal lots of issues not
seen in the editor."* · *"then we can remove 1/4/8 thread test which is other kind of test"* · *"i am happy with a nightly scheduled task to run
the cluster tier."* · R-4277 (a feature works only when its scenarios pass, judged by the machine).

### 11.1 INVENTORY *(graph: `search_graph name_pattern=".*(Verify|Regression|Golden|AnchorBook|DirectorRunner|CheckBook|Expect).*" label=Class`
⇒ 15 production classes; grep for `checks.json`, `--verify`, `utility-demo-check`, `.github/workflows`; ⚠ index coverage cannot be checked through the CLI)*

| piece | where | state |
|---|---|---|
| the verify run (editor, stepped, deterministic) | `DirectorRunner` (`Hrot.Presentation/Map3D/Director/DirectorRunner.cs:142`) Verify mode; `ScenarioVerification` / `ConditionBook` / `ScenarioGolden` (`Hrot.Editor/Director/ScenarioVerification.cs:65, :321, :670`) | ✅ built (§8) |
| the world seam it reads | `IVerifyWorld` (`ScenarioVerification.cs:18-48`): `Named`, `Components`, `Shots`, `Blasts`, `SetComponent` — implemented by `EditorVerifyWorld` (the debug service) and `RecordedRunWorld` (a recording) | ✅ — ⭐ the cluster tier is a THIRD implementation |
| fresh process per scenario | `FreshVerifyJobs`, `VerifyCommand` (`Hrot.ClusterRunner/VerifyCommand.cs`) | ✅ |
| the command line | `scripts/scenario-regression.sh` → `--mode editor --headless --verify a,b` (junit + summary) | ✅ — ⛔ `--verify` REFUSES any mode but editor (`Program.cs:143`) |
| the scenarios | 142 `scenario.json`; 101 with a `checks.json` | ⚠ 41 without |
| the cluster's own checks | `scripts/utility-demo-check.py` — 81 scenarios, conditions in PYTHON, real time, `--mode all` | ⛔ a SECOND condition set beside `checks.json` (ruling 9) |
| CI | `docs/ci/scenario-regression.workflow.yml` (a TEMPLATE: nightly cron, one matrix job per scenario); `.github/workflows/system-tests.yml` (manual only) | ⛔ nothing runs on a schedule |
| determinism | `scripts/stepped-hash.py` (1 / 4 / 8 threads) | ✅ — ⭐ NOT part of a scenario's verdict (user, `2026-11-16`); the parallel rule's own gate |

📐 **Measured `2026-11-16`** (`farm-under-fire`, `ua-drone-shelter`, this VM): 54 s and 29 s wall each; every expectation PASSED (8 / 8, 11 / 11);
both FAILED on the golden — every difference an internal hash (`BlueprintBlackboard1024`, `BrainDiagnostics`, `BehaviorStartRecord`) or a
component added since the capture (`RadarSignature`), none a visible state. ⭐ And the FIRST attempt crashed at start-up on a component-id clash
(`PlacementGroup` / `Fear` both 500) that a 0-error full-solution build had passed — a running scenario is the only gate that sees it.

### 11.2 The tiers

| | ⭐ FAST tier — the editor, deterministic | ⭐ NIGHTLY tier — the cluster, with replication |
|---|---|---|
| question | does the feature work, and did anything change? | does it still work when the nodes talk over the wire? |
| run | the editor's stepped preview, a fresh process per scenario (built) | `--mode all` (every node in one process, real DDS), and a multi-process cluster for a named handful |
| verdict | the `checks.json` expectations (pass / fail) + the golden (RT-3) | the SAME `checks.json` expectations, judged in sim time with the time windows they already carry; ⛔ no golden (a real-time networked run does not repeat); + the replication sanity (RT-6) |
| who / when | a lane on its feature's scenarios, as it sees fit (how a lane proves its work is its own business — user); all of them nightly | nightly only |

⭐⭐ **R-2141 — per change, ONLY the changed features' own scenarios; the whole set OVERNIGHT, several at once** *(user, `2026-11-21`)*. 🔒 *"Don't the
features have their test scenario, because we cannot run even 30 scenarios after every change?"* · 
*"Running scenarios overnight, Multiply in parallel, that's okay. but only overnight, not after every little change in every behavior"*. 📐 Why: the full set is 260 scenarios at ~85 s each (21 in 30 min
measured `2026-11-21`) ⇒ ~6 h serial. ⭐ After a change: the scenarios `docs/CAPABILITIES.md` names for each feature the change touched (📌 CE-2466:
eight). ⭐ Overnight: `JOBS=2 scripts/scenario-regression.sh` (shards in separate runner processes — every verify child already has a private staging
root, so they cannot collide; this VM has 4 cores). ⛔ Not from a separate scheduled session — the user declined one (`2026-11-21`); nothing starts it on its own today. ⛔ Never the whole set, nor a "family" sweep, after a change.

### 11.3 UML

```mermaid
classDiagram
  class IVerifyWorld {
    <<existing, ScenarioVerification.cs 18>>
    Named()
    Components()
    Shots()
    Blasts()
    SetComponent()
  }
  class EditorVerifyWorld {
    <<existing - the debug service>>
  }
  class RecordedRunWorld {
    <<existing - a recording>>
  }
  class ClusterVerifyWorld {
    <<built RT-5 - one node's debug HTTP; also the IShotWorld>>
  }
  class ConditionBook {
    <<existing - grows StateHolds: state cues on DUMPED components, R-3094>>
  }
  class ScenarioGolden {
    <<existing - grows a VISIBLE-state mode, RT-3>>
  }
  class DirectorRunner {
    <<existing - Verify mode, stepped>>
  }
  class ClusterVerifyRunner {
    <<built RT-5 - boot, load live, play, sample in sim time, stop>>
  }
  class ReplicationSanity {
    <<built RT-6 - sent vs received per topic, swallowed exceptions>>
  }
  class VerifyCommand {
    <<existing - its JUnit and PrintItem are shared; Program routes mode all>>
  }
  IVerifyWorld <|.. EditorVerifyWorld
  IVerifyWorld <|.. RecordedRunWorld
  IVerifyWorld <|.. ClusterVerifyWorld
  DirectorRunner ..> ConditionBook
  DirectorRunner ..> ScenarioGolden
  ClusterVerifyRunner ..> ConditionBook : the SAME checks
  ClusterVerifyRunner ..> ClusterVerifyWorld
  ClusterVerifyRunner ..> ReplicationSanity
  VerifyCommand ..> DirectorRunner : mode editor
  VerifyCommand ..> ClusterVerifyRunner : mode all
  ClusterVerifyRunner ..> VerifyCommand : JUnit, PrintItem
```
*What it shows that prose hid: the cluster tier needs NO second evaluator — `ConditionBook` already reads the world only through `IVerifyWorld`,
so the cluster is one more implementation of that seam; the 81 Python conditions retire into the same `checks.json` (RT-7).*

```mermaid
sequenceDiagram
  participant GH as nightly job
  participant V as VerifyCommand
  participant C as cluster mode all
  participant W as ClusterVerifyWorld
  participant B as ConditionBook
  participant R as ReplicationSanity
  GH->>V: --mode all --verify a
  V->>C: start a fresh cluster, load scenario a
  C-->>V: idle, paused
  V->>C: unpause
  loop every sample, in SIM time
    V->>W: components, shots, blasts
    W->>C: debug HTTP on the owning node
    V->>B: judge the expectations
  end
  V->>R: per-translator sent and received, exceptions
  V-->>GH: verdicts + replication report, junit
```
*What it shows: the cluster run is judged by the same expectations at the same sim times as the editor; only the world behind the seam changes.*

```mermaid
graph TD
  CRON[nightly schedule] --> BUILD[one build job - the binaries as an artifact]
  BUILD --> FAST[editor tier - every checks.json scenario, a matrix job each]
  BUILD --> CL[cluster tier - every checks.json scenario under mode all]
  BUILD --> MP[multi-process cluster - a named handful]
  FAST --> SUM[one summary - junit and STATUS_Nightly_Regression.md]
  CL --> SUM
  MP --> SUM
  SUM --> CAP[CAPABILITIES marks from the last run]
```
*What it shows: everything runs on GitHub's runners (free for a public repository, RT-8) — one build, then one job per scenario, each on its own
fresh virtual machine, up to 20 at a time; the result is the Actions view and its junit. Nothing here is a foreground blocker for a lane.*

### 11.4 ⭐ RT-1…RT-9 — ✅ APPROVED `2026-11-16` (R-4279; user: *"approved. pls write handoffs"*), RT-4 and RT-9 withdrawn

| # | question | ⭐ lean | why |
|---|---|---|---|
| RT-1 | what decides pass / fail | the `checks.json` expectations, in BOTH tiers | they state intent and survive any correct change; measured: 19 / 19 passed while the golden failed on internals |
| RT-2 | the thread test | ⛔ out of the scenario verdict; stays the parallel rule's own gate (`stepped-hash.py`) | user, `2026-11-16` |
| RT-3 | the golden | ONLY in the editor tier, comparing VISIBLE state (position, health, modes, the fields the checks read); a difference is a WARNING with a one-command re-capture; internal blackboards and diagnostics left out | today it fails on every correct change ⇒ a suite that is always red |
| ~~RT-4~~ | ⛔ WITHDRAWN `2026-11-16` — no merge smoke | 🔒 user: *"RT-4 not necessary, would slow everything down, its the responsibility of each lane to provide working stuff, and how they achieve that is their business"* |
| RT-5 | the cluster tier | `--verify` accepts `--mode all`: a `ClusterVerifyRunner` + `ClusterVerifyWorld` over the cluster's debug HTTP, the same `ConditionBook` | no second evaluator (ruling 9) |
| RT-6 | replication sanity | per run: every translator's sent vs received samples (`/diagnostics/architecture`), and any exception the module host swallowed ⇒ FAIL | the runbook's traps: a control plane threw every frame while the API answered `ok:true` |
| RT-7 | the 81 Python live checks | move their conditions into `checks.json`; `utility-demo-check.py` keeps only the launch helpers | one condition set per scenario |
| RT-8 | where it runs | ⭐ GitHub Actions: free for a public repository on standard runners, 20 jobs in parallel; build ONCE and share the binaries; a matrix job per scenario (each < 75 min) | the template exists; a Claude session would only wait on builds |
| ~~RT-9~~ | ⛔ WITHDRAWN `2026-11-16` — no nightly Claude task | 🔒 user: *"no nightly claude task"* — the night's result is GitHub's own Actions view (one red / green per scenario, junit) |
| — | the 41 scenarios with no checks | each gets a `checks.json`, or moves to `scenarios/showcases/` marked "demo, not a test" | §0: "not all scenarios are checking a concrete feature" |

⚠ **Unverified, to measure on the first night:** a standard runner's cores / memory against `--mode all` + Xvfb; a scheduled workflow's
behaviour when the repository is quiet for weeks; DDS multicast on a GitHub runner (the multi-process row may need loopback-only settings).

### 11.5 As built — backend *(R-4279; `STATUS_Backend_Regression_Suite.md`)*

| item | as built | deviation / note |
|---|---|---|
| **RT-5** the cluster tier | `--verify <s> --mode all` (`Program.cs` routes it to `ClusterVerifyRunner.Run`): per scenario ONE fresh `--mode all` child (its own debug port, `FDP_STAGING_ROOT`, DDS domain `120 + i`; under `xvfb-run -a` when Linux has no `DISPLAY`) → `/status canOperate` → `POST /scenario/load/live` → `OperatingLive` → `POST /perspective Scenario` → `POST /sim/play` → a poll loop: `simTime` from `/status`, `ApplyDue` + `Observe` at that SIM time, until `runFor` (wall limit 240 s + 6 s per sim second) → `Finish` → RT-6 → kill. The checks are read from the source tree; `GoldenEvery` is nulled (no golden in this tier). `ClusterVerifyWorld`: `/entities` (the cast, re-read each sample: `later` units appear), `/entities/{id}` (components; the running behaviour's hash → its start record's name for a `task` cue), `/combat/shots` · `/combat/detonations`, `POST /entities/{id}/component` for `do`. Report: `<s>.json` (the editor tier's item shape + `tier`, `replicationNotes`), `summary.json`, `junit.xml` (`scenario-regression-cluster`) | ⭐ **found building it:** `near / task / side / health / embark / gesture` cues were judged ONLY on an `EntityRepository` — a world without one read them all false. `ConditionBook.StateHolds` now judges them on the dumped components through AnchorBook's own value comparisons (R-3094; rail `ScenarioChecksTests.RT5_StateCues_HoldOnDumpedComponents_WhenTheWorldHasNoRepository`). ⚠ `NameOfEntityIndex` is null over HTTP (only a golden's `@index` used it). 📐 First run: `farm-under-fire` 8/8 and `ua-drone-shelter` 11/11 PASS in the cluster tier (105 s / 62 s wall) |
| ⭐ **combat rows from the node that RESOLVES combat** (CE-9016, convoy lane, cross-lane) | `ClusterVerifyWorld.Shots/Blasts` read each world node's `/combat/…` log and take the one holding rows (the larger; a tie keeps Scenario) — ⛔ not a merge, a row's `seq` is per node | 📐 measured on `--mode all`: the IED's detonation logged on SimHost (1), Scenario none ⇒ every shot / blast row of the cluster tier read nothing (`uc-convoy-hit-ifv` "the charge goes off" FAIL while it went off) |
| ⭐ **a component only the MUSCLE holds** (CE-13137, aero lane, cross-lane) | `ClusterVerifyWorld.OwnerOnlyComponents` (`RunwayLog`) is read through the owner's perspective, only when the scenario's checks name it | 📐 measured on `--mode all`: the A-10 lifted off and the lift-off row read nothing |
| ⭐ **`do` reaches the OWNER** (CE-9021, convoy lane, cross-lane) | `ClusterVerifyWorld.SetComponent`: an edit the Scenario node refuses as "owned by another node" (a body's pose is the Muscle's) is applied through the owner's perspective (`SimHost`), then the run returns to Scenario | 📌 before, the refusal was only a `problems` line and the run went on unchanged — `cv-blocked-road`'s cleared truck never moved on the cluster |
| ⚠ **found by the convoy lane** (`2026-11-17`): the cluster tier's OWN READS load the run | 📐 the verifier polls with a 50 ms sleep and reads `/status`, `/entities`, `/combat/shots?last=100000`, `/combat/detonations?last=100000` and each unit every sample — on `cv-offroad-join-leave` that load reproduced a follower's 40 m lag at a road kink (3 of 3 verifier runs) which a light probe (0.3 s, positions only) never saw (0 of 4). ⇒ a cluster verdict is judged under the verifier's own load; ⭐ thresholds should come from the design's tolerances, not from an editor-tier trace | `scenarios/demos/convoy/cv-offroad-join-leave/checks.json` |
| ⚠ **found by the convoy lane** (`2026-11-17`, cross-lane note) | 📐 the cluster tier SAMPLES about once a second (`cv-offroad-join-leave`: 99 samples over 121 sim s), the editor every step — so a `near` row with a small `within` on a MOVING unit is stepped over: a tail at 8 m/s moves ~10 m between samples and missed a 3 m circle its column drove through. ⭐ The robust form, and a stricter one: two `field` rows that name when the unit passes two points (`SimTransform.Position.0 >= 300`, `>= 400`) and a `never` row on the band between them (`Position.1 < 538.3` / `> 545.3`, `after` / `before` the two names) — EVERY sample in the stretch is judged | `scenarios/demos/convoy/cv-offroad-join-leave/checks.json` |
| **RT-6** replication sanity | `ReplicationSanity.Judge` on the cluster's `/diagnostics/architecture` (every subsystem of the `--mode all` process): a topic some `Egress` / `Bidirectional` translator SENT that an `Ingress` / `Bidirectional` translator in the cluster subscribes to, with none RECEIVED ⇒ FAIL, named with both sides; a system with `errors > 0` or a module with `failureCount > 0` ⇒ FAIL; a topic no ingress in this cluster subscribes to ⇒ a NOTE (`replicationNotes`), never a fail; no architecture at all ⇒ FAIL. A child that exits mid-run (`FDP_FAIL_FAST` makes a module exception fatal) ⇒ FAIL with the log named | rail `ReplicationSanityTests.RT6_…` (a dropped ingress, an unsubscribed topic, a swallowed exception). 📐 First run: one note (`PathResponseBatch`: 98 sent, no ingress in the cluster), no problem |
| **RT-3** the visible golden | each snapshot keeps `visible`: `VisibleState.Paths` (`EntityInfo.ForceId`, `IsEmbarkedTag`, `NavigationStatus.Phase`, `WeaponPosture`, `CivilianState.Mode`, `Demeanour`, `Custody`, `AnimalState`, `FlockState`) + every path the scenario's checks read (`ScenarioChecks.Paths()`). The verdict's comparison is `ScenarioGolden.CompareVisible`: anchor / expectation times, rounds, bursts, and per snapshot position, health, visible state. A difference or a missing golden is a WARNING (`VerifyResult.Warnings`, exit 0, `summary.json` `warned`, junit `system-out`); ONE command re-captures (`--verify-capture`). An old golden (no `visible`) is compared on what it has and says to re-capture. `ScenarioGolden.Compare` stays the FULL comparison the replay harness (H1–H5, R1) uses, now without the `visible` map | the components are still hashed into the golden (the harness and `golden.full` need them) — only the VERDICT reads the visible part |
| **RT-8** where it runs | `.github/workflows/scenario-regression.yml`: one `build` job (the runner's bin uploaded as an artifact) → `list` → an editor-tier and a cluster-tier matrix job per scenario (the cluster job installs xvfb + mesa); nightly cron `17 2 * * *` + `workflow_dispatch` (`scenarios`, `tiers`); each job writes `nproc` / `free` to the step summary and the junit through `scripts/junit-summary.py`; `scripts/scenario-regression.sh` gains `TIER=cluster` | ⏳ the first manual run (cores, memory, DDS on a runner) needs the workflow on the default branch |
| **RT-7** one condition set | all 107 scenarios of `utility-demo-check.py` audited (not 81); ~270 conditions an `expect` row already states retired (6226 → 5905 lines); a condition that drives the run's timing kept as a bare evaluation | ⚠ **partial (R-106):** 407 conditions stay — the grammar has no cue for them (decision winners, time shares / counts, paths, run-spawned units, all three hosts, door states at load, an OR across effects, mid-run injections) — **CE-3466**, with the lean to extend the grammar in that order of reach |
| **the scenarios with no checks** | 23 new `checks.json` (9 with goldens): 17 PASS, 6 FAIL on the feature (CE-3460…CE-3465); 4 left without (two perf rigs judged by budget scripts, two morale barrages that need a mid-run order); none moved to `showcases/` | the failing rows stay as the descriptions demand |


### 11.6 ⭐ The MULTI-PROCESS tier — `LiveVerifyDriver` on the brain *(backend, `2026-12-03`, CE-3525; marksmanship [§25](designs/training/DESIGN_Marksmanship_Training.md); build-state: BUILT — as built below)*

§11.2 plans "a multi-process cluster for a named handful". The two tiers built so far cannot judge a feature that runs on the brain while the muscle runs elsewhere:
`--mode all` is ONE process (no real split, and `ClusterVerifyWorld` has no station, CE-3524 — it cannot even drive `training` / `control` rows), and the film director
(`/director/verify`) exists only on the editor and the Replay Browser (measured: a CGF brain answers *"This host has no film director"*). ⭐ The missing piece is the SAME
`ScenarioVerification` judging the SAME `checks.json`, run ON THE BRAIN NODE over its live world — the muscle on another process.

```mermaid
classDiagram
  class LiveVerifyDriver {
    +Start(scenario) string?
    +Tick()
    +Status() JsonObject
    -ScenarioVerification run
    -Func~double~ simTime
  }
  class ScenarioVerification
  class IVerifyWorld {
    <<interface>>
  }
  class EditorVerifyWorld
  class DebugApiService
  class EditorSubsystem
  LiveVerifyDriver --> ScenarioVerification : ApplyDue / Observe / Finish
  LiveVerifyDriver --> IVerifyWorld
  IVerifyWorld <|.. EditorVerifyWorld : existing (the debug service, scripted stations, training seats)
  DebugApiService o-- LiveVerifyDriver : POST and GET /verify/live
  EditorSubsystem ..> LiveVerifyDriver : Attach(...) + Tick() — the editor host
  class ClusterRunnerProgram
  ClusterRunnerProgram ..> LiveVerifyDriver : Attach(...) + Tick() at the 3 job-drain sites — the CGF brain host
  class ClusterVerifyWorld
  LiveVerifyDriver --> ClusterVerifyWorld : the MUSCLE's combat log (Incremental, PollEvery 4)
```
*What it shows that prose hid: nothing new is invented — the driver is a ticker around EXISTING classes (`ScenarioVerification`, `EditorVerifyWorld`, `ClusterVerifyWorld`); both hosts reach it through ONE `Attach`, so no host can lack it or differ.*

```mermaid
sequenceDiagram
  participant H as harness (script)
  participant A as brain A (CGF + editor frame)
  participant B as muscle B (SimHost)
  H->>A: POST /scenario/load/live (waitForReady)
  H->>A: POST /verify/live {scenario}
  A->>A: Start: checks.json, t0 = simTime, fresh training host
  H->>A: POST /sim/play
  loop every Update on A
    A->>A: Tick: rel = simTime - t0, ApplyDue(rel), Observe(rel)
    A->>B: control rows reach B as the station's device input / orders (DDS)
    B-->>A: records, rows, TargetMechanism (DDS)
  end
  A->>A: rel >= runFor: Finish, EndTrainingRun, keep the result
  H->>A: GET /verify/live (state done, verdicts)
  H->>B: GET /combat/shots (B made the rounds)
  H->>A: GET /combat/shots (copies carry OriginNode = B)
```

| rule | |
|---|---|
| ⭐ the verdict is the SAME `checks.json` in SIM time, no golden (§11.2) | ⛔ no second condition set |
| ⚠ the time rows behave as in the WINDOWED editor tier — expect CE-3522-type load sensitivity | a row that fails only under load is reported with evidence, not chased |
| `POST /verify/live` answers `{started}` and the run ticks inside `Update`; `GET /verify/live` is `{state: idle \| running \| done, scenario, rel, runFor, passed, verdicts[], problems[]}` | a wall limit (`runFor` × 6 + 120 s) ends a stalled clock with a problem |
| harness | `scripts/cluster-verify-split.py <scenario>` (beside `tr-cgf-self-training.py`) |

**AS BUILT (`2026-12-03`, `fc3948448` … `670fa4691`)** — deviations from the drawing above, and what the first runs found:

| | |
|---|---|
| ⚠ the brain does NOT run `EditorSubsystem` | ⛔ the first split run answered *"this host has no live verify driver"*: a `-m orchestrator,cgf` node composes its own `DebugApiService` in `ClusterRunner/Program.cs`. ⭐ `LiveVerifyDriver.Attach(service, world, training, features, …)` is the ONE entry point; the editor and `Program.cs` both call it, and `Program` ticks it where the API's jobs drain (sim worker, windowed loop, headless loop). Rail `DebugApiCompositionTests` (source-checked; the split run is the constructed proof) |
| ⭐ pause-on-end is held OFF for the run | the editor tier steps every frame itself (`DirectorRunner.cs:1048` `StepOnce`), past the exercise's end; a live clock STOPS at `exercise.pause-on-end` (on by default), so a row timed after the end never got its sim time. The driver sets a node override `{"Enabled":false}` at `Start` and clears it at the end or on failure (`NodeFeatures.ClearNodeOverrides`), on BOTH hosts (the `features:` argument). Rail `ARun_HoldsPauseOnEndOff_AndPutsItBack` |
| ⭐ the muscle's combat log | shot / blast rows live where combat resolves ⇒ `POST /verify/live {scenario, muscle: <port>}` reads them through `ClusterVerifyWorld` (one router), **incrementally** (the count first, then the newest rows with a 64-row overlap replaced by `seq` — a round read while its record was open has no zone yet), at most every 4th call |
| ⭐ a verify run never kills its node | `Tick` / `Finish` are guarded: an exception ends the run FAILED with the cause named (rail `AWorldThatThrows_…`, red-proved by a compiling mutation). `ClusterVerifyWorld.Get` treats an empty or half-written answer as "nothing yet" — that empty-answer throw was **CE-3524** (the `--mode all` tier's pre-load crash; done) |
| ⚠ **CE-5050** — the muscle crashes while it is polled | SimHost dies in `QueryCandidateIndex.Build` (egress) only while the brain polls `/combat/shots`: full reads 5 of 8 runs, incremental 1 of 6, no polling 0 of 3. Cause unproven; the polling sets it off, the race is the muscle's |
| results | `mk-popup` 18/18 every run; `mk-grouping-25` 9/9 (all runs that did not lose the muscle to CE-5050); a headless editor through the same driver: `mk-grouping-25` done, passed. ⛔ Courses cannot run on a split yet (**CE-3526**) ⇒ `mk-engage-patrol` blocked |
| ⭐ **a `do: pause` PAUSES THE CLUSTER** *(CE-3536, `2026-12-04`, as built)* | the editor tier holds its own step (`ScenarioVerifyRun.HoldsStep` → `HoldStep`); the live driver steps no clock, so `LiveVerifyDriver` asks the node's ONE pause path (`DebugApiService.Pause` → `PauseTimeIntent`, as ⏸ and `/sim/pause`; the commander's think-pause CE-4679 is the precedent) when a pause begins, counts paused frames only once the brain's sim time has STOOD `StandingFrames` (3) frames — the pause lands on the cluster's barrier a few frames late, and `ScenarioVerification.PauseHeld` keeps an `atPausedFrame` action from landing while the world still runs — spends them with `HoldStep`, and resumes ONLY a pause it made (a user's pause outlives the run; a run that ends mid-pause resumes it). Rails `LiveVerifyDriverTests.ADoPause_*`. ⛔ Before: the frames counted while the time ran and were never spent — `dv-drone-paused` 6 / 9 on the split, loaded, unloaded and with the pre-anchor checks alike |
| ⭐ **the paused instant is the one the CLUSTER holds** *(CE-3546, `2026-12-04`, as built)* | 📐 measured (`dv-ltd-procedure`, split, a probe in the driver): the master freezes its clock when it HANDLES the pause (`MasterSyncController.SwitchToDeterministic`: `SimTimeSnapshot = _totalTime`, sim frozen through the barrier window) while each node runs on until the event arrives and then snaps BACK to that instant (`SlaveSyncController.ApplyTimeSnap`) — the brain went 96.297 (asked) → 96.547 (overrun) → **96.373** (held). ⛔ The CE-6513 clamp (the run's axis never goes back — written for a review) then held `rel` at 96.547 through the pause AND through the ~0.17 s the node re-lived after the resume, and the standing-frame rule sampled those LIVE frames as the paused instant: `nothing is designated on any paused frame` or the post-pause window failed, run by run. ⭐ `LiveVerifyDriver` sees the drop while a pause it asked is in flight and calls `ScenarioVerification.ClusterPauseSnappedBack` — the axis follows the cluster to its held instant (as the editor tier's held step is), and the frames after the resume are live time after it. ⛔ A review's jump back is still clamped. Rail `LiveVerifyDriverTests.AClusterPauseThatSnapsBack_*` (red-proved). ⚠ The snap back itself is the time protocol's (nodes re-live up to their event latency of sim time after every cluster pause) — filed, not changed here |
| ⭐ **a review the run did not ask for is RESUMED after it** *(CE-3545, `2026-12-05`, as built)* | 📐 measured (`mk-gizmo-visibility`, split): the review opens and returns cleanly (`[Review] entered` → `returned to the live point`), and the cluster comes back **live, PAUSED at L** — the design ([Replay Time Axis](DESIGN_Replay_Time_Axis_And_Review.md) §3c: *"Live, paused"*; the H5 picture above). The editor tier steps its own clock past that; the live driver steps nothing, so `rel` stood at 28.45 of 51 until the wall limit. ⭐ `LiveVerifyDriver.FollowTheReview`: when a review that opened from a RUNNING clock (it moved within `ReviewFromRunningWithin`, 3 s — the barrier pause precedes the mode turning Review) returns, the driver resumes through the node's one pause path, re-asked every `ResumeEveryFrames` (15) frames until the sim time is `ResumeSettleSeconds` (0.5 s) past L (the snap to L lands ~0.1 s after `OperatingLive`, measured, and pauses again — the rail's first version stopped at the first move and was red on exactly that); ⛔ a clock the user had paused stays paused; ⛔ the product's return stays paused. ⭐ The brain's driver now gets the CGF's time transport as its `inReview` (it had none: the gizmo cue's `inReview` read false on the split). Rails `LiveVerifyDriverTests.AReviewFrom*` (red-proved). ⭐ **And the run ends at an UNLOAD:** 📐 with the resume in, the split then stood at 45.37 of 51 — `close` (operated+42.75) ends the episode and the cluster unloads to `Idle` (0 entities, paused); the editor tier steps its own clock on through the empty world to `runFor`, a live cluster has nothing to advance. `ClusterIdle` (`DebugApiService.ShowsIdle`): a run that saw the cluster loaded ends once it has been Idle `UnloadedAfter` (5 s wall) — ⛔ not a few frames: a training step's own reload passes through Idle (📐 ~0.4 s on the split; the first version, 3 frames, ended the run at 14.2 s on the Start) — judging its end rows then, and says so (`unloadedAt` in the result). Idle from the start ends nothing. Rails `AClusterThatUnloads_*` (red-proved), `AClusterIdleFromTheStart_*`. ⛔ The handoff's lean (count the RUN's frames while the review is up) was not needed: the row inside the review counts frames (`after: watch replay, frames: 240`), and the split's live time stands through the review while the editor's runs on — so `close` (operated+42.75) lands later in wall time on the split, not at a different place in the flow |
| ⭐ **a timed stick hold lasts EXACTLY its `for`, at any frame rate** *(CE-3539, `2026-12-04`, as built)* | 📐 measured (`dv-rws-point`, split, probes on the console and the muscle's trace): the brain runs ~18 Hz (dt 50–70 ms); a hold ends at the first frame with rel ≥ until, and the device integrates the axis set on frame k over frame k+1's dt ⇒ a 0.09 s `nose down` integrated over ONE ~60 ms frame or TWO (~120 ms), the cross landed ±0.002 rad off by run, and the muscle ranged the wrong point — the 600 m row failed 1–2 runs in 3. ⭐ `ScriptedStation.HoldScale(rel, until, dt)` — the ONE rule, used by the editor station and `ReplicaFeeds` alike — scales the hold's LAST frame by the time it has left (left / dt), so the integral is the authored duration whatever the frame rate; a hold of whole frames is unchanged (the 0.999 snap). ⭐ Editor: the 23 scenarios with timed holds pass, goldens same but `dv-rws-point` (0.09 s is not whole 1/60 frames; re-captured). Rail `ScenarioChecksTests.CE3539_*` (red-proved). ⭐ The split's ranged-burst row was a different cause — a round's lifetime counted in frames (devices §3.8 "CE-3539 AS BUILT") |
| ⭐ **a `never` on a SHOT row is judged on the row's FINAL state** *(CE-3541, `2026-12-04`, as built)* | 📐 measured (`mk-engage-record`, split, `--dump-shots`): a round is logged when FIRED and its row completed IN PLACE (the end point while it flies, the outcome when it lands, and on a split the brain's record joined a round trip later) — `figureRange` was null in the row at the shot and 24.006 m in the same row at the end, and the never broke at 4.39 on the unfinished row. ⭐ `ConditionBook.SettlesLate` (`shot` / `hit`): such a never is judged in `Finish`, on the rows as they ended, its break time the row's own `firedAt` as before; a `once` row needed nothing (it already latches when a later sample matches). Rail `ScenarioChecksTests.CE3541_*` (red-proved). ⛔ Not a wider window and not a check edit: the row was right, the judging was early |
| ⭐ **a `once` SHOT row whose `where` asks for null states the row's `outcome` too** *(CE-3542, `2026-12-04`)* | 📐 measured (`mk-face-zones`, `--dump-shots` on the split and on one editor): a round in flight has `zone`, `score`, `ring` all null, so a row asking *"zone null"* is met BEFORE the strike. The editor tier samples every frame and latched it there (a false pass); a live run's first sample is already the strike, where an off-face hit on an archery prop reads `ring` 0. ⭐ The off-face rows now say `outcome: Hit` (and `ring` 0). ⚠ The verdict cannot tell *not yet* from *never* on a null — the check must name the state it means |
| ⭐ **a press after a possess waits on the possession** *(E-3, `2026-12-04`)* | the split under load lands a possess later than the 0.5 s scenarios assumed, and a `view` / `body` row before it fails *("not operated by this station's man")*. `scripts/scenario_anchoring.py` `anchor_on_possession`: anchor `is operated` (the man's `PossessedBy.Mode != None`), the first row after the possess at `is operated+0.25`, every later fixed time (do `at`, expect `after` / `before`) kept at its spacing relative to it, `runFor` + 1 s. Applied by `gen-devices-scenarios.py` at write time (40 dv-*) and ONCE to the 8 hand-authored mk-* (no generator). The drone's own START (CE-2516) also waits on LINKED / ARMED / HOVER. ⭐⭐ **TWO CLOCKS** (measured `2026-12-04`): a row that meets the WORLD's own sim-time schedule (a pop-up's exposures, and the windows judging them) stays on sim time — `anchor_on_possession(checks, until=s)` anchors only the set-up rows before `s` (mk-popup / -review: `until=3.0`). ⭐ **The split, measured**: unloaded every E-3 scenario passes except reds the pre-E-3 checks also show (CE-3538 laser wire, CE-3539–CE-3543); under one busy loop per core 20 of 49 pass and the timing-sensitive rows of 13 more fail at the pre-E-3 checks as well (CE-3544) — those rows still wait on a fixed time where they could wait on the state they judge. ⛔ A live run STALLS once a review starts on the split (CE-3545): its clock is the live sim time, which stands in a review |
| ⭐ **loaded timing rows wait on STATE** *(CE-3544, `2026-12-05`, as built — 📐 measured: one busy loop per core, `cluster-verify-split.py`, brain frame 100–130 ms, replica / command lag ~1.1 sim s)* | (1) ⭐ **in-flight presses are timed from the LAUNCH** (a `shot` anchor, `launched`), never from the FIRE press: the round leaves the muscle 0.5–1.1 s later (`dv-steer-manual`, `-view-toggle`, `dv-retarget-in-flight` + twin). (2) ⭐ **a press waits on the muscle's own readback** (`dv-rws-lock`: TRACK on `SightHit`; `dv-rws-mg` / `-paused`: FIRE and the pause on `on lay` = OnTarget + AimAz + LayAz + MeasuredRange). (3) ⭐ **a row that judges what ONE press caused ends at the NEXT press**, not at `press+0.45` (`scripts/scenario_anchoring.py` `bound_rows_by_next_press`: `mk-shot-record` ×2, `mk-face-zones`); the pop-up pair's state rows end at the world's next exposure (`popup_state_waits`); the per-round rows no longer also demand `trace: 15` (`decouple_trace_from_records`). (4) 🔴 **two timed stick rows must not overlap**: `ScriptedStation` keeps ONE `_axesUntil`, so a stick row landing inside an earlier hold replaces its end and keeps its axes — the 0.4 s nose-down nudge lasted through the yaw hold and laid the RWS line 5° into the ground (WeaponPosture.Point z −89 at 1 000 m); the yaw row now waits on the nudge's release (`nudging` → `the nose-down nudge is released`). (5) a "never shows the OTHER device's HUD" window ends STRICTLY before the re-bind (`-0.01`): the live driver applies the row and samples in the same frame. (6) ⛔ the product is NOT changed to fit a loaded run (`AimedShotSystem.TraceSeconds` stays 1.5 — it is also the miss deadline). ⛔ **Still red under artificial load only (pass unloaded split + editor), named:** `dv-steer-in-flight`, `dv-steer-manual` Shot 2, `dv-steer-view-toggle` flight 1 (the brain aims at the tank's REPLICA, measured 9.7 m behind = 1.1 s × 8.5 m/s; the MCLOS stick reaches the muscle 1.1 s late — physics, not a wait) · `mk-popup` / `-review` "reaction ≤ 1.25 s" (the press lands a frame late AND the target rises a frame late: measured 1.35–1.48 s vs 1.2 ± 0.05) · `mk-shot-record` ×2 "every round has a full trace of 15 points" (the aim is sampled only ON a frame; a loaded brain ~8 Hz closes records with 13–14 points) and its first round ~9 mm low on some loaded runs — all filed as the loaded-only tracker row [CE-3550](blueprints/Blueprint_Issues_Tracker.md). Report: [REPORT_Backend_Split_Reds](blueprints/batches/REPORT_Backend_Split_Reds.md) |
| ⭐ **an aim-and-press SERIES waits on state: `press k` on `aim k` SENT, `aim k+1` on `round k` LEFT** *(CE-3522, `2026-12-05`, as built — `scripts/scenario_anchoring.py` `sequence_rounds_on_state`: `tr-mk-debrief`, `-holes`, `tr-mk-watch-replay`)* | 📐 measured (`tr-mk-debrief`, windowed, probes at the fire and the strike): a human-aimed round has **no dispersion** (`sigma` 0) — its hole is the aim the device holds when it leaves; across 1 plain + 3 two-/three-shard runs with four busy loops the ten holes were IDENTICAL (start line `0,81 · 20,101 · -30,91 …`), the group read **294.1 ± 0.06 mm** (window 291-297) and the strike's Y moved ≤ 0.3 mm with the sim step (flight 0.35 s at dt 0.06, 0.6-0.7 s at dt 0.15; the ring edges sit 2.8 mm away) — so the step is NOT what moves a hole. What moves with load is WHEN: the round left up to **0.94 s later** than unloaded (round 2 at 24.53 s vs 23.59 s) against a margin of ~0.4 s to the next `aim` row; a windowed editor draws on a software rasteriser, a UI frame spans 0.2-0.7 s of sim time and every row due inside it runs in the same pass ⇒ `press k` and `aim k+1` land together and the round leaves with the NEXT aim (a hole moves by that aim's offset: 20-100 mm ⇒ the score and the group leave their band — the only mechanism that fits the two measured reds, never reproduced in 6 loaded sets). ⇒ `press k` is `aim k+1.05`, `aim k+1` is `round k+0.25` (a `shot` anchor; a deliberate pause between strings is kept on top), the rows after the last press keep their spacing to it, `runFor` + 6 s. ⛔ Not a wider band; the bands are unchanged |


## 12. STATIONS 2…N in the editor tier — FS-G5 *(coordinator, `2026-11-29`; CE-4724; build-state: BUILT)*

⭐ The training feature scenarios need two scripted trainees in one editor run (`DESIGN_Training_Feature_Scenarios.md` §3 FS-G5: §4.4's two-trainee rows,
all of §4.5's cabin). Today the grammar refuses any `station` but 1 (*"a second station is the cluster tier's, SD-C"*).

**INVENTORY (§12):** `Hrot.Editor/Director/ScenarioChecks.cs:392-399` (`StationActionOf` — `station` parsed, only 1 accepted) · `:107` `CheckCue.StationView =
"station:1"` · `ScenarioVerification.cs:67` `IVerifyWorld.Station` (one), `:638` (the hud/view cue's source), `:1433` (one `Frame` per run frame), `:1474` /
`:1504` (`ApplyStation`) · `EditorVerifyWorld.cs:72` (`Station => service.ScriptedStation`) · `DebugApiService.Panels.cs:160` (the one `ScriptedStation`,
possessing through `PostPossess` → `EntityOrders.Possess`, and marking `HttpControlledUnits` so the map's own station follows) · ⭐
`Hrot.Common/Orders/EntityOrders.cs:204` **`int? Station { get; set; }`** + `:296` `StationFor` = `StationBody.StationOf(world, entity, Station)` — ⭐ the
ONE station rule already takes an explicit station id · `StationId.Of(node, seat)` (`node | seat << 16`) · Coverage could not be checked.

```mermaid
classDiagram
  direction LR
  class IVerifyWorld { Station (= StationAt 1, kept) · StationAt(n) → IVerifyStation or null }
  class EditorVerifyWorld { StationAt(n) → service.ScriptedStationAt(n) }
  class DebugApiService { ScriptedStation (= ScriptedStationAt 1, unchanged) · ScriptedStationAt(n): station 1 as today; n ≥ 2 a ScriptedStation over an EntityOrders with Station = StationId.Of(node, n − 1) }
  class EntityOrders { <<existing>> Station override · StationFor — the one station rule }
  class ScriptedStation { <<existing, unchanged>> }
  IVerifyWorld <|.. EditorVerifyWorld
  EditorVerifyWorld ..> DebugApiService
  DebugApiService --> ScriptedStation : one per station n
  ScriptedStation ..> EntityOrders : possess / control as station n
```

*What the picture shows that prose hid: nothing new decides WHICH station acts — the order service already asks the one station rule with an explicit id, so
station n is just another `EntityOrders` view with `Station = StationId.Of(node, n − 1)`; the scripted station itself does not change.*

| # | decision | why |
|---|---|---|
| ST2-1 | ⭐⭐⭐ **`station` accepts 1…8** (`MaxScriptedStations`); 0, negative or > 8 is a parse problem naming the range. Station 1 behaves exactly as today | FS-G5; the existing station-1 scenarios unchanged |
| ST2-2 | ⭐⭐ **`IVerifyWorld.StationAt(n)`** (default: `n == 1 ? Station : null`); every station action and `Frame` goes through it; `Frame` is called on every CREATED station each run frame | one dispatch, no special case per n |
| ST2-3 | ⭐⭐ **station n ≥ 2 is a `ScriptedStation` over an `EntityOrders` view with `Station = StationId.Of(localNode, n − 1)`** (grammar station 1 = the node's own station, index 0 — `StationId.Of(node)` = `Of(node, 0)`, `StationId.cs:42`) — possess and control frames carry station n; ⛔ no `HttpControlledUnits.Mark` (that makes the MAP's own station 1 follow) | the C3 one station rule; station 1's follow behaviour untouched |
| ST2-4 | ⭐ **the view/hud cue's source is `station:n`** (`CheckCue.StationView` becomes the `station:` prefix + n); `station:1` reads as today | FS-G7 needs `station: 2` |
| ST2-5 | ⭐ **editor tier only** — the cluster tier (a station per node, SD-C) is unchanged | FS-G5 |

**The rails:** `StationsTwoToEight_Parse` (2 and 8 accepted, 0 and 9 refused with the range) · a scenario **`sr-two-stations`** (two riflemen; `do: possess`
A at station 1 and B at station 2, `do: body walk` each to its own point; expect: each `near` its point, `PossessedBy.StationNodeId` differs between them,
station 1's man is still held by station 1 after station 2 possesses) passing `scripts/scenario-regression.sh sr-two-stations` · the existing station-1
scenarios unchanged (`dv-device-pickup`, `dv-ltd-procedure`, `dv-rws-unlocked` pass).

⭐ **§12 AS BUILT (`2026-11-29`, `6444040bce`)** — `ScenarioChecks.MaxScriptedStations = 8`, `CheckCue.StationViewOf` (`station:<n>`); `IVerifyWorld.StationAt(n)`
+ ⭐ `IVerifyWorld.Stations` (the created ones — `Frame` must tick every one, which `StationAt` alone cannot enumerate); `DebugApiService.ScriptedStationAt(n)` /
`ScriptedStationsCreated()` / `OrdersAsStation(n, id)` — station n's `EntityOrders` is the existing `Orders()` view with `Station = StationId.Of(node, n − 1)`,
the node read from the unit's `NetworkAuthority.LocalNodeId` (the node station 1's null override resolves to). Rails: `StationsTwoToEight_Parse` (+
`ScenarioChecksTests` 39 / 0; the old parse rail's bad value moved 2 → 9) · **`scenarios/tests/sr-two-stations`** PASS 6 / 6, golden captured and SAME on a
re-run · T-1: `dv-device-pickup`, `dv-ltd-procedure`, `dv-rws-unlocked` PASS, goldens SAME. Red-proved: the parser back to 1 only · n ≥ 2 on index 0 (station
2's possess RELEASED station 1's man — the collision ST2-3 prevents). ⚠ The scenario's rows assert the editor's station values (node 1: station 1 = `1`,
station 2 = `65537`).


## 13. The TRAINING grammar, part 1 — check-in, the clock, the training cue *(coordinator, `2026-11-29`; CE-4723 part 1, hand-over H-2; build-state: BUILT)*

⭐ FS-G1 / FS-G2 / FS-G3 / FS-G8 (`DESIGN_Training_Feature_Scenarios.md` §3), the part that exists to test TODAY. ⚠ Three parts of the plan's CE-4723 depend on
items not built yet and land WITH them, never as stubs that pretend: the FLOW rows (`login`, `choose`, `start`, `giveUp`, `closeDebrief` — they drive
`ITrainingFlow`, CE-4726) · `who: "trainee:<name>"` RESOLVING to a man (needs `TraineeOf`, backend's CE-4732) · a check-in ACCEPTED in a scenario (needs the
`stations.json` loader behind `IStationCatalog`, backend's CE-4730).

**INVENTORY (§13):** `ScenarioChecks.cs:510` (`ParseCue`: `on` ∈ `CheckCue.Kinds`, then `path` / `op` / `value`; `Ops` `== != < <= > >= in contains`) · the
do-row kinds (`possess` / `body` / … `StationActionOf`) · `ScenarioVerification.cs` (the cue evaluators `case "field"`, `case "hud"`) · the editor's
`TrainingHost` (§24 of data-and-rules: the service, its `AdjustableTrainingClock`, the in-memory catalogues) · `ITrainingService` + the core's `PhaseOf`,
`ProgressOf` (data-and-rules §21, §23, §24) · Coverage could not be checked.

| # | decision | why |
|---|---|---|
| TG-1 | ⭐⭐⭐ **`training` do-row, part 1**: `{"training": {"checkIn": {"station", "trainee": {"militaryId"}, "position"?, "replicas"?: […], "links"?: [["<replica>", "<replica>"], …], "params"?: {…}, "mode"?}}, "name": "<n>"}` (⭐ CE-4737 stations §23 LK-1: `links` = pairs of this check-in's own replicas whose devices are linked from their first frame; the service refuses a bad pair `InvalidInput` naming it; proof `tr-device-linked-pair`) → `ITrainingService.CheckInAsync` on the editor's host (the SCRIPTED check-in source, stations §10); `{"training": {"checkOut": "<n>", "reason"?}}` → `CheckOutAsync`. The answer (the `CheckInInfo` or the refusal) is kept under the row's `name`. ⛔ `login` / `choose` / `start` / `giveUp` / `closeDebrief` are a parse problem *"lands with CE-4726 (the station flow)"* | FS-G1; one source of check-ins, the service |
| TG-2 | ⭐⭐ **`clock` do-row**: `{"clock": {"advance": "P1D"}}` (an ISO-8601 duration) or `{"clock": {"set": "2026-01-02T00:00:00Z"}}` → the host's `AdjustableTrainingClock` ONLY — sim time untouched | FS-G3, D-3 |
| TG-3 | ⭐⭐⭐ **`on: "training"` cue** with `path` / `op` / `value`, every value READ THROUGH THE SERVICE (core) — ⛔ never the files: `clock.utc` · `checkIn(<n>).state` (`ready` · `playing` · `checkedOut` · `refused`) · `refusal(<n>).code` (the named do-row's refusal, camelCase as `TrainingJson` writes it, e.g. `unknownStation`) · `replica(<id>).heldBy` (a check-in id, or null) · `trainee(<key>).attempts` (count) · `trainee(<key>).lastAttempt.outcome` · `trainee(<key>).step(<id>).state` (`open` · `locked` · `gated`) · ⭐ `trainee(<key>).lastAttempt.indicator(<id>).score` · `.value` (the measure's Value — mm, points, s: a group of 57 mm cannot be read from a ratio) · `.state` (camelCase, `active` …) — CH-1 (CE-4800, CH1-7) | FS-G2; *"all data access needs to go via API"* |
| TG-4 | ⭐⭐ **`who: "trainee:<n>"` parses now** and resolves through a seam `IVerifyWorld.TraineeMan(string checkIn)` (default: none ⇒ the row says *"no man for check-in <n> yet"*); backend's CE-4732 implements it from `TraineeOf.checkIn` | FS-G8; no fake resolution |
| TG-5 | ⭐⭐⭐ **every verify run gets a FRESH training host**: a temp copy of the NAS `training/` tree (definitions + the dev roster, never attempts), a fresh service, the clock SET to `2026-01-01T00:00:00Z`; the editor's `TrainingHost` property points at it for the run's life | runs must not inherit check-ins, attempts or a moved clock (D-5); stable expect values |

**The rails:** `TrainingGrammar_Parses` (each row kind and cue path; the flow rows refused with the CE-4726 sentence; a bad path / duration named) ·
`TrainingDo_CheckIn_AgainstASeededCatalog` (the executor against a host whose `InMemoryStationCatalog` holds a station: accepted, then `checkIn(n).state ==
ready`, `replica(id).heldBy` = its id, check-out frees it) · `TrainingRun_StartsFresh` (a second run sees no check-in of the first; the clock reads the fixed
start) · a smoke scenario **`tr-harness-smoke`** (`scenarios/tests/`): `clock advance P1D` ⇒ `clock.utc == 2026-01-02T00:00:00Z`; a check-in at
`no-such-station` ⇒ `refusal(ci-x).code == unknownStation`; `trainee(dev-trainee-1).attempts == 0`; `trainee(dev-trainee-1).step(N-1).state == open` — passing
`scripts/scenario-regression.sh tr-harness-smoke`. ⭐ Its *"names the trainee's man"* row is added by backend with CE-4732 (TG-4).

⭐ **§13 AS BUILT (`2026-11-29`, `8e5ed887e1`)** — parser: `TrainingAction`, `ClockAction`, the `training` cue kind (paths checked at load), `who: "trainee:<n>"`;
executor: `IVerifyWorld.Training` / `TraineeMan` / `BeginTrainingRun` / `EndTrainingRun`, `ApplyTraining`, `ApplyClock`; `Director/TrainingCue.cs` (`TraineeRef`,
`TrainingAnswers`, `TrainingPath`, ⭐ `TrainingHostSlot` — the editor's `TrainingHost` and the debug routes read `slot.Current`); core queries `ReplicaHolder`,
`OfferOf` (sharing `GetOffer`'s `OfferCore`), `AttemptsOf`; `ContentSeed.SeedTrainingTree` (public — the run's temp tree is copied by the seed's own dev-only rule).
Do-rows await the embedded task synchronously (it completes on the pool, never needs the main thread). Rails `TrainingGrammar_Parses`,
`TrainingDo_CheckIn_AgainstASeededCatalog`, `TrainingRun_StartsFresh` (+ `ScenarioChecksTests` 42 / 0, route + conformance 52 / 0, Training 53 / 0) ·
**`scenarios/tests/tr-harness-smoke`** PASS 5 / 5, golden SAME · `sr-two-stations`, `dv-device-pickup` PASS, goldens SAME. Red-proved: the clock advance
ignored · the run reusing the editor's host. ⚠ **Deviations:** ① the run's clock is FROZEN (`AdjustableTrainingClock.Freeze`), not merely set — a running
clock never equals an exact instant; the debug-route clock stays live ② ⛔ **`TrainingHost.UseDevCatalogue()` — a TEMPORARY hard-coded step catalogue
(`nav-basic`'s four steps)** so offers work before CE-4725's header catalogue; ⭐ CE-4725 REMOVES it ③ a fifth smoke row ("every run starts on the fixed clock")
④ a `checkIn` row must carry a `name`.


## 14. The FAKE REPLICA do-row — FS-G6 *(coordinator, `2026-11-30`; promised to backend in `NOTE_Coordinator_To_Backend_Training_H3_Reply.md`; build-state: BUILT, 2026-11-30 — see the AS BUILT below)*

⭐ A scenario feeds a replica-served device as if the trainee's physical replica sent the events — through the SAME encoder a real replica adapter fills, with
`DeviceInputSource.Replica` (never `Virtual`), so the binding (`DeviceInputBinding`, backend CE-4737) and its source priority are what is tested.

**INVENTORY (§14):** backend's `NOTE_Backend_To_Coordinator_Training_Replica_Binding.md` (the engine side ready: `DeviceInputEncoder(DeviceInputSource.Replica)`;
`drop` = stop flushing; `SignalSeconds` 2 s; the `NoSignalHudGizmo`) · `ReplicaOf` (the device ⇄ replica id) · `ScriptedStation`'s encoder use (SD-S5v — the
`control` row's buttons / axes by element NAME) · `DESIGN_Training_Feature_Scenarios.md` §3 FS-G6 + §4.3 (`tr-device-replica-input`, `tr-device-replica-drop`) ·
Coverage could not be checked.

| # | decision | why |
|---|---|---|
| FR-1 | ⭐⭐⭐ **`{"replica": {"id": "R-0417", "press": "Trigger"}}`** · **`{"replica": {"id", "axis": {"Throttle": 0.6}, "for": 3}}`** · **`{"replica": {"id", "drop": true}}`** (and `"drop": false` resumes): the executor finds the device whose `ReplicaOf.ReplicaId == id` and drives ONE `DeviceInputEncoder(DeviceInputSource.Replica)` for it, per replica, flushed every run frame like the scripted station's; element names resolve through the device type as `control` does | FS-G6; the binding sees a Replica source |
| FR-2 | ⭐⭐ **`drop: true` stops flushing** (the feed goes silent — no "zero" frame), so `DeviceInputBinding.Signal` falls to `NoSignal` after `SignalSeconds` (2 s, backend's as-built) | the real failure mode is silence |
| FR-3 | ⭐ **the catalogue's 0.5 s "hold expiry" is corrected to 2 s** (backend's measured heal) in `DESIGN_Training_Feature_Scenarios.md` §4.3 | backend's NOTE |
| FR-4 | ⭐⭐ **`ITrainingService.ReportReplicaAsync(string checkIn, string replicaId, bool lost)`** (accepted in the H-3 reply): the service records the replica lost / back on the check-in (`CheckInInfo` replicas carry `Lost`); the fake, the embedded service, the spool (forward), the HTTP client + route `POST /api/v1/checkins/{id}/replicas/{replicaId}` {lost}; the cue `replica(<id>).lost` | backend wires the station-side watcher |
| FR-5 | ⭐⭐ **`{"replica": {"id": "RF-H01", "heartbeat": true}}`** *(CE-4730, stations §23 RS-2, E-28)*: the feed starts BEFORE any device serves the replica — no press, no axis (⛔ those need the device a check-in makes, still *"no device serves replica"*), and `heartbeat` goes alone; from then on every run frame marks the replica HEARD by the run's training host's `ReplicaSightings` (on the feed's own clock = the device clock), so a check-in of a HARDWARE replica (`driver.type` other than `virtual`) is accepted; `drop: true` silences it again — after `SignalSeconds` the station no longer sees it. Proof `scenarios/tests/tr-checkin-unseen-replica` | a hardware replica must be heard before it can be held; no device exists at check-in |

**AS BUILT (2026-11-30):** `ReplicaFeeds` (`Hrot.Editor/Director/ReplicaFeeds.cs`) = ONE `DeviceInputEncoder(Replica, 1)` per replica id, found by `ReplicaOf.ReplicaId`, flushed every run
frame from `ScenarioVerification.Frame` by the station that HOLDS the device (`PossessedBy`, the deploy gate's own test); `press` goes through `DevicePanelClick.Press` by element NAME, `axis` by name
(held for `for` s, then 0). The row parses beside `training` / `clock` (`ReplicaAction`; `drop` true/false, no zero frame). FR-4: `ReportReplicaAsync` on the contract, the core (`TrainingService.ReportReplica`
+ `ReplicaLost`), embedded, fake, spool (forwarded), `OfflineSwitch`, the HTTP client and route `POST /api/v1/checkins/{id}/replicas/{replicaId}` `{lost}`; `ReplicaInfo.Lost` (last, default false); the cue
`replica(<id>).lost`; one extra do-row `training: {reportReplica: {checkIn: <row>, replica, lost}}` so the cue is testable. ⚠ **Clock, measured:** both the encoder's heal and `DeviceInputMerge.SignalSeconds` are WALL
seconds — the verifier cannot reach the device tick's `Merge.Clock` (an instance inside the kernel), so the TIME at which *no signal* shows follows the run's wall pace; the OUTCOME is deterministic (a long enough
`after <drop>` window). The unit rail injects both clocks and is exact. `ScriptedStation` does not set the encoder clock either (the brief said it does) — nothing mirrored.

⭐ **AS BUILT, backend (2026-11-30) — two fixes and the watcher, judged by `tr-device-replica-drop` (6/6, live):** ① the feed flushes into `IVerifyWorld.InputWorld` — the node's world, the one the scripted stations write into — ⛔ not `World`: on a threaded node that is the presentation MIRROR, whose bus no device tick reads, so every replica row was silently never heard; ② a `replica` do-row names no unit (`ScenarioChecks.Names`) — ⛔ before, each gave `''` and the load refused *"no unit named ''"*; ③ FR-4's station-side watcher: `TrainingFlow.WatchReplicas` (in `Running`) reports a device's `DeviceInputBinding.Signal` heard → silent as `ReportReplicaAsync(…, lost: true)` and silent → heard as `false`; a replica never heard is not "lost".

**The rails:** `ReplicaRow_Parses` · `ReplicaRow_DrivesTheDeviceAsReplica` (the device's `DeviceInputBinding.Source` reads Replica) · `ReplicaRow_Drop_GoesNoSignal` ·
`ReportReplica_RoundTrips` (embedded + HTTP, the contract suite).


## 15. A LIVE verify run on the scenario's own request — `"live": true` *(coordinator, `2026-11-30`; CE-4759; answers backend's `NOTE_Backend_To_Coordinator_Training_Verify_Is_Preview.md`; build-state: BUILT, 2026-11-30 - see the AS BUILT below)*

⭐ A scripted check-in cannot spawn its man in a verify run: the run loads a PREVIEW (`ScenarioVerifyRun.LoadsLive` is true only for a replay / review plan),
and both the station flow (`WaitingLive`) and the seat's `DeployFlowSystem` (CE-4156) wait for `OperatingLive` — the game's join rule.

**Decision:** the scenario OPTS IN — `checks.json` `"live": true` ⇒ the verify run loads it LIVE, exactly as a replay / review item already does.
**Rejected:** letting the flow / deploy flow accept a Preview — it changes the join rule of every host (backend measured, CE-4156). · A per-run CLI flag —
the need is a property of the scenario, not of the caller, and `scenario-regression.sh` must not know which scenarios are training ones.
**Design docs checked:** §10 RH-2 *(applies: a live run is stepped, one step per frame, so `do` / `expect` timing is unchanged)* · §10's capture rule
*(applies: "a live run is not the preview a golden was recorded from" ⇒ a live scenario records NO golden in slice 1)* · CE-4156 *(the join rule — untouched)*.

| # | decision | why |
|---|---|---|
| LV-1 | ⭐⭐⭐ `ScenarioChecks.Live` (bool, default false), parsed from `"live"`; `LoadsLive(request)` ⇒ `… \|\| checks.Live` for a verify plan | the existing live path, one more trigger |
| LV-2 | ⭐⭐ **`live` + `golden` is REFUSED when the checks load** (*"a live run records no golden (§15 LV-2) — drop `golden`"*), and a capture plan on a live scenario is refused like a replay's | ⛔ never a silently-ignored golden. ⚠ The expect rows are the whole verdict (R-4277's machine half); a live golden is CE-4759's follow-up measurement, not slice 1 |
| LV-3 | ⭐ the device of a trainee — `trainee:<row>/device:<n>` — is BACKEND's to build in `ScenarioVerification` (offered in the NOTE; accepted) | it resolves through `DeployFlowSystem.DeviceNetIds`, backend's — ✅ **BUILT** (backend, 2026-11-30): `TrainingFlow.DeviceNetIds` keeps the answer; `ScenarioVerification.DeviceOfMan` finds the flow that ran the man; n is 1-based in the check-in's order; judged by `tr-checkin-spawn` ④ |

**AS BUILT (2026-11-30):** `ScenarioChecks.Live` (`"live"`, default false; a non-boolean is a named problem). `ScenarioVerifyRun.LoadsLive` = `Replay || Review || ScenarioAsksLive()`: the checks are parsed by the run's own
`LoadChecks` (the same `Takes.LoadScenarioJson` read `Validate` and `BeginVerify` already use) for the CURRENT item BEFORE its load — `LoadsLive` is asked every frame, so the answer is read ONCE per scenario and cached
(`_asksLive`); nothing moved or duplicated beyond that cache. LV-2: `live` + `golden` (an object or `true`; `golden: false` is none) is refused when the checks load, *"a live run records no golden (§15 LV-2) - drop `golden`"*;
`Validate` refuses a capture plan naming a live scenario with the same sentence. `scripts/scenario-regression.sh` never passes `--capture`, and a checks file with no `golden` key reports `GOLDEN none`, so a live scenario
without a golden needs nothing there. `tr-checkin-spawn` now has `"live": true` and no golden: it loads LIVE (`loadState=LoadingLive`) and its check-in is accepted; its man still does not spawn (below, not chased).

**The rails:** `Checks_Live_Parses` · `Checks_LiveWithGolden_IsRefused` · `LoadsLive_ForALiveScenario` · ⭐ `tr-checkin-spawn` (backend's, committed red) runs with
`"live": true` and no golden — its result is reported, ⛔ not chased here if the remaining red is backend's spawn.

**⭐ AS BUILT (ui, `2026-12-10`, CE-6508) — a WINDOWED live item loads.** 📐 A `live` + `windowed` item stopped at 0 steps (*"the scenario's load made no progress for 30 s"*); headless the same file passed. Cause: the live load's door (`DebugApiService.LoadScenarioLive` → `HttpDoor.Admit`) REFUSED it with *"no cluster state has reached this node yet"* — the windowed editor's first frames run before the cluster's first state — and `EditorDirectorHost.LoadLive` dropped the answer, so the load never went. Now the live load reports its answer as the load's outcome (`IDirectorLoadOutcome`: `LoadWent` / `LoadRefusal` / `LoadMayRetry`), and `DirectorRunner`'s ONE door loop (CE-4267's ask-again every `LoadRetrySeconds` up to `LoadTimeoutSeconds`, failing with the reason) runs for the live load too — ⛔ no second retry path. Rail `DirectorRunnerTests.CE6508_ALiveLoadTheDoorRefusesAtFirst_IsAskedAgain_AndTheItemPasses` (red-proved); the product run: a `live` + `windowed` copy of `dt-pick-none` passes windowed (4/4 rows).


**⭐ AS BUILT (coordinator, `2026-12-01`, CE-4746 B-6; DESIGN_Training_Data_And_Rules.md §46) — `"review": {"at": s}`, the review check on the scenario's own request.** The same opt-in as `"live": true`, for H5 (§10-3): `ScenarioChecks.Review` (seconds, default null; `review` without `live` is refused with *"a review is of a LIVE run"*; any other key inside it is named). `--verify` routes such a scenario through the H5 check by itself: `VerifyCommand.RunChildren` asks `ReviewAtOf(scenario)` (the source tree's `checks.json`, the parent boots no editor) and runs it through `ReviewOne` — the body of `RunReviewChecks`' loop, extracted so there is ONE review driver — and `Program.cs` sends a lone review scenario through `RunChildren` too (a child carries its half in the environment and is never re-routed). ⇒ `scripts/scenario-regression.sh` needs no change. The scenario's item in `summary.json` is the H5 item (`review`, `returnDiff`, `after`), its expect rows are judged in run B. Rails: `Checks_Review_Parses` · `Checks_ReviewWithoutLive_IsRefused` · `VerifyCommandScenariosTests.AScenarioAskingForAReview_RunsTheReviewCheck`.

**⭐ Measured (coordinator, `2026-12-01`, CE-4794) — a live verify run steps with the SAME fixed dt as a preview run** (RH-2 holds): one `StepOnce` per frame (`DirectorRunner.cs:1048`) for every mode. The loaded state (`LoadsLive`) changes nothing about the step. Two identical verify runs do NOT yet hash alike at one thread, live or preview (`ua-tank-ammo`, `test-macro-insert`, `tr-episode-late-join`): see data-and-rules §46 and CE-4794 — so a `stepped-hash.py --verify` comparison is not yet a gate.

**⭐ CE-4794 — why a verify run is not bit-repeatable (measured, coordinator, `2026-12-01`).** The full write-up is in [`blueprints/DESIGN_Time_Architecture.md`](blueprints/DESIGN_Time_Architecture.md) §17.y. It lives there because the rule that is broken, R-3035's *"a background job is applied at the next step"*, is that section's. In short, a per-frame hash probe found that in every scenario the first differing step is a result that landed at a step the wall clock chose:
- the obstacle bake's commit (`ua-tank-ammo`, step 1884);
- the training check-in poll (`tr-episode-late-join`, step 726);
- a runtime macro GUID keyed on the frame counter (`test-macro-insert`, step 180).

The verify run's stepping itself is sound: no paused frame falls between steps, and the kernel's async modules (EQS, the navigation solver) are already pinned. The lean is to extend that step-pinned landing to the three sites (Deterministic mode only). Until then, the `--verify` comparison cannot gate a scenario that has damage, a late joiner or a runtime insert.

## 16. A station WITHOUT A BODY operates the devices of ITS OWN STATION — cabins *(coordinator, `2026-11-30`; user-approved; answers backend's `NOTE_Backend_To_Coordinator_Training_Cabin_Input.md`; build-state: BUILT — part ① backend `3a20140543`, part ② ui `1619dc4f4b` (option A))*

**INVENTORY (§16):**
- `rg "OperatedDevices.Of("` → TWO callers, both body-keyed:
  - `ScriptedStation.Sources` (`ScriptedStation.cs:291-299`, the station id read from the possessed body's `PossessedBy`; every `control` row refuses without a body at :93, :157, :211, :222; `Frame` returns at :266);
  - `PossessionStation.RefreshSources` (`PossessionStation.cs:356-358`, only while `_driver != null`).
- `OperatedDevices.Of` (`CarriedDevices.cs:55-66`) matches a device's OWN `Operated` row on the station id.
- Training stations TST-10: a cabin position OPERATES its seat device; nobody possesses its man.
- Coverage could not be checked.

**Decision:** a station's devices are those whose `Operated` row names the station's OWN id. That is `StationId.Of(node, n − 1)` for scripted station n (`TrainingSeats.StationOf`), and the station's own id for the interactive one.
- With a body, this is the SAME id: the body's row names the station that possesses it (`PossessionStation.cs:350`). So the body path is unchanged.
- Without a body, the station still reaches the devices it operates. That is a cabin position.
- `Frame` / `control` refuse only when the station operates NOTHING. The look comes from the device (`LookFrom` on the bound device or the first source); the body frames are sent only with a body.
- ⭐ Both stations take the id from one helper, so the two hosts cannot differ by construction.

**Rejected:**
- Possessing the cabin man: TST-10 says a cabin is not Riding.
- A cabin-only input path: a second way to send device frames.

**Design docs checked:**
- TST-10 / §21 (the driver device) *applies*.
- S1e-2 (the scripted trainee) *applies*: the body rows unchanged.
- §12 stations 2…N *applies*: the station id per seat.

| part | who | rails |
|---|---|---|
| ① `ScriptedStation` keyed on its own station id | ⭐ backend (cross-lane, said in its commit): it owns the cabin scenarios this unblocks | `Scripted_NoBody_OperatesItsStationsDevice` · `Scripted_NoBody_CannotReachAnotherStationsDevice` · `tr-cabin-drive`, `-reverse`, `-only-driver-drives`, `-only-gunner-lases`, `-driver-alone` |
| ② the interactive station — ⛔ ~~the same rule in `RefreshSources` alone~~ (SUPERSEDED `2026-11-30`: ui measured that the keys, the panel frames and the device camera all hang off the EMBODIED driver, so a listed device is never driven) ⇒ ⭐ **option A (user-approved): an OPERATE-ONLY mode of the existing driver**, entered for the man `CabinSeats.HeldBy` this station; the seat's eye (`SeatSwitch.TryEye`), bound to the seat device; the same key / panel / frame code; never a body frame or a possess; the station's own id through `MapInteractionContext` into `OperatedDevices.StationOf` | ⭐ ui (CE-4771) | listed + bound + frames out with no body · another station's device not listed · the FPS suites unchanged · a frame rail of the seat's view |

**AS BUILT (backend, 2026-11-30):** the ONE rule is `OperatedDevices.StationOf(w, body, own)` (`Fdp.Toolkits/Behavior/Devices/CarriedDevices.cs`): the station of the body held (body-mode `PossessedBy`), else the station's own id — ⭐ ui's `PossessionStation.RefreshSources` (part ②, CE-4771) calls the same. `ScriptedStation` takes `ownStation` (the debug service passes `TrainingSeats.StationOf(n)` for every n); `Sources` goes through the rule; `view` / `control` / `click` refuse only when the station holds no body AND operates nothing; `Frame` runs without a body (body frames only with one). ⭐ A scenario names a cabin seat's device as `trainee:<row>/seat` (the deploy answer's `SeatDeviceNetId`, kept by the flow); the station's local `IdOf` resolves `trainee:` / `cabin:` through the condition book's `UnitsNamed`. Rails: `Scripted_NoBody_OperatesItsStationsDevice`, `Scripted_NoBody_CannotReachAnotherStationsDevice` (both red-proved: the fallback removed ⇒ red). Scenario: `tr-cabin-drive`.


**AS BUILT (ui, part ②, CE-4771, 2026-11-30 — option A):**
- **Mode.** `PossessionStation` takes its host's OWN station (`OwnStation`, a `Func<StationId?>`). `MapInteractionPack.AttachMapLayers(…, ownStation)` passes it, and every live host gives `HrotNodeContext.OwnStation` = `StationId.Of(NodeId)`: the editor, Player, CGF and SimHost.
- **The Player's id, measured.** It is the station its own deploy flow plays as: `GameplayClientPack` makes the flow with `station = nodeId`.
- **Replay host.** ⛔ The Replay Browser passes none: a replay has no live station, so its map station stays body-only.
- **Sources.** `RefreshSources` calls `OperatedDevices.StationOf(w, body, own)`, the one rule; the device frames are sent as that station (`SourcesStation`). With a body it is the body's station, so nothing changes there.
- **Entering.** With no body held and a man whose seat names this station (`CabinSeats.HeldBy`), the station enters an OPERATE-ONLY `FpsCameraDriver`: the camera at his seat (`SeatSwitch.TryEye`), bound at once to the first device it operates.
- **Input.** `OperateInput` is the device half of the driver's `HandleInput`: B / Shift+B, the virtual panel, the look and `SendDeviceFrames`. ⛔ No body frame, possess, seat or squad switch, map peek or weapons.
- **Exit.** Esc goes back to the map, and the seat is not re-entered until it stops naming the station. The mode ends when the seat names another station, or when this station takes a body.
- **Defect found while building.** The body path's "released" branch caught the operate driver and left and re-entered it every frame; the rail now asserts one driver kept frame to frame.
- **Race check.** The headless verify editor builds no map station (`EditorSubsystem.cs:2067`), so scripted cabin runs cannot race it.
  - ⚠ A WINDOWED editor running a scripted cabin seat 1 would operate the same device from both stations (they share `StationId.Of(node, 0)`); not guarded.
- **Rails.**
  - `PossessionStationTests.CE4771_NoBody_…`: listed, bound, frames out, no body frame, another station's device not listed, the B cycle, Esc, hand-over, no own station ⇒ nothing. Red-proved: the own id dropped from the rule ⇒ red.
  - `CE4771_WithABody_…`: the body path unchanged.
  - `DevicesViewFrameRail.CE4771_TheRealFrame_AtACabinSeat_…` (xvfb): through the seat device's HUD with no body.
  - The FPS suite: 93 / 93.

## 17. The `heading` cue, and refusing a check-in after the end *(coordinator, `2026-11-30`; R-4304; CE-4774 + CE-4775; build-state: BUILT, 2026-11-30 — see the AS BUILT below)*

**INVENTORY (§17):**
- `CheckCue.Kinds` (`ScenarioChecks.cs:89`) has NO heading or yaw kind. `rg -i "heading|yaw"` over `ScenarioChecks.cs` gives 0 hits, and `tr-cabin-drive` therefore judges only distance and standing still.
- `DevicePose.Orientation` is "relative to the mount's frame" (`DevicePose.cs`).
- A device's world pose comes from `DevicePoses.TryWorld`.
- The cues keep their own anchors (`since` / `after` already name a do-row or an anchor).
- The station flow takes a check-in in `TrainingFlow.OnWait` / `TickSpawning`.
- The exercise phase is `ExerciseResult.PhaseOf(world)`.
- Coverage could not be checked.

| # | decision | why |
|---|---|---|
| HC-1 | ⭐⭐ **`{"on": "heading", "who": X, "frame": "mount" \| "world", "since": <do-row or anchor>, "op", "value"}`**. Its value is the absolute yaw change, in degrees (0…180, the shorter way round), between the sample at `since` and now. **mount**: X's `DevicePose.Orientation` yaw (a device's look relative to what carries it). **world**: X's world yaw (a unit's `SimTransform`, a device's `DevicePoses.TryWorld`). `frame` defaults to world | one generic cue serves `tr-cabin-ltd-slew` ①②③ and `tr-cabin-drive`'s turn row |
| HC-2 | ⭐ the yaw is the rotation about the up axis (Z), taken from the quaternion through the ONE existing heading helper. Find it (`SimTransformBridgeSystem` / `Bearing`) and do not write a second formula. The value is invariant-formatted | ruling 9, R-4221 |
| HC-3 | ⭐⭐ **a scenario check-in after the exercise has ENDED is refused** in the station flow: the flow does not spawn him, and the check-in is answered with the refusal *"the exercise has ended"* (a new `RefusalCode.ExerciseEnded` if none fits). ⛔ No debrief of nothing. The episode path does not use this rule (E-68) | R-4304 ② |

**The rails:**
- `Heading_World_FollowsTheUnitsTurn`, `Heading_Mount_IsRelativeToTheCarrier` (the carrier turns while the device holds still ⇒ mount 0, world > 0) and `Heading_Parses` (frame, since).
- `CheckIn_AfterTheExerciseEnded_IsRefused`, plus a scenario: check in after `EndExercise` ⇒ refused, nothing spawned.

**AS BUILT — CE-4774 `heading` (coordinator lane, 2026-11-30):** `heading` is in `CheckCue.Kinds`; `ParseCue` reads `frame` (`mount` | `world`, default world) and `since`, and refuses at load a missing `since`, a `since` that names no anchor / action / expectation (checked with the other time names), a bad frame, a value outside 0..180, and `frame` / `since` on any other cue. `ScenarioVerification.HeadingHolds` judges per unit: yaw through `SimTransformBridgeSystem.RotationToHeadingDeg` (no second formula; HC-2) — mount = the device's `DevicePose.Orientation`, world = `DevicePoses.TryWorld` for a device else `SimTransform.Rotation` — and the shorter-way-round absolute change from the reference, compared by `op` / `value`. ⚠ **Deviation from the plain reading:** the reference yaw is captured by `CaptureHeading` EVERY sample for every heading cue (once per cue and unit, the first sample after `since` exists; a `Dictionary` write once, nothing allocated after), not inside the row's own evaluation — an `atEnd` row is judged only once, at the end, so a reference taken there would always read 0. `who` goes through `UnitsNamed`, so `trainee:<row>`, `trainee:<row>/seat` and `trainee:<row>/device:<n>` resolve as for every cue. ⚠ Editor tier only (the live repository); the cluster tier's dumped components are not read. Rails (`ScenarioChecksTests`): `Heading_Parses`, `Heading_World_FollowsTheUnitsTurn` (350° → 80° is 90°, not 270° — red-proved by dropping the short-way fold), `Heading_Mount_IsRelativeToTheCarrier`.

**AS BUILT — CE-4775 refuse a check-in after the end (coordinator lane, 2026-11-30):** measured: the SERVICE cannot refuse it — it does not know the exercise's phase and has already ACCEPTED the check-in (`refusal(ci).code` is null) before the flow sees it. So the answer is the flow's: in `TrainingFlow.OnWait`, a check-in arriving while `ExerciseResult.PhaseOf(world) == Ended` is not taken (no `_checkIn`, no spawn, state stays Idle, the poll goes on), `LastRefusal` = *"the exercise has ended"* (`TrainingFlow.ExerciseEndedSentence`), `LastRefusalCode` = new `RefusalCode.ExerciseEnded` (appended to the enum; no existing code fit), and the check-in is CHECKED OUT through `CheckOutAsync` with that sentence as the reason. The rule lives only in the station flow's scenario path; the episode path does not pass it (E-68). A scenario reads it as `flow(1).refusal.code == "exerciseEnded"` / `flow(1).refusal.reason`. Rails: `CheckIn_AfterTheExerciseEnded_IsRefused` (`TheTrainingFlowTests`) and scenario `tests/tr-checkin-after-end` (trigger ends the exercise at 0.5 s, check-in at 2 s; flow refuses, stays idle, no man ever stands for it).


## 18. The `episode` do-row and cue *(coordinator, `2026-11-30`; CE-4767; training data-and-rules §40 / §42; build-state: BUILT, 2026-11-30 (tr-run-ids waits for CE-4739) - see the AS BUILT below)*

**INVENTORY (§18):**
- `IClusterMasterControl` (`Hrot.Presentation/DebugApi/IClusterMasterControl.cs:18`) has no episode member. Its one implementation, `OrchestrationBusMasterControl` (:56), publishes each intent onto the host's orchestration bus.
- `ManageEpisodeIntent {TransactionId, Spec}` is read by `ClusterMaster.ProcessManageEpisodeIntents` (`ClusterMaster.cs:847`) and planned by `TransitionPlanner.PlanManageEpisode` (:194).
- The only issuer today is the cluster panel (§29).
- `EpisodeSpec` (§40 / §42: course, at, args, keep).
- The do-row kinds are parsed in `ScenarioChecks.cs:~381-389` (`replica`, `training`, `clock`).
- The test doubles of the interface are `RecordingMasterControl`, `RefusingMaster`, `FakeMaster`, `CancelRecorder` and `ReplayBrowserMasterControl`.
- Coverage could not be checked.

| # | decision | why |
|---|---|---|
| ED-1 | ⭐⭐ **`IClusterMasterControl.ManageEpisode(ManageEpisodeIntent)`**: `OrchestrationBusMasterControl` publishes it like every other intent, and every test double implements it | §29 item ④: one issuer path |
| ED-2 | ⭐⭐ **the do-row**: `{"episode": {"start": {"name": "c1", "course": "<macro path>", "at": "<RefKey>", "args": {…}}}}` and `{"episode": {"stop": {"name": "c1", "keep": false}}}`. The scenario NAMES an episode; its `EpisodeId` is derived deterministically from the run and the name (the same name in a re-run ⇒ the same id). `start` with a `scenario` instead of `course` is a scenario episode | readable rows, replay-stable ids |
| ED-3 | ⭐⭐ **the cue**: `{"on": "training"…}` style paths on a new `episode` source: `episode(c1).phase` (`Running` / `Closing` / `Ended`, read from the course instance's `EvaluationClose`, absent = Running), `episode(c1).root.state` / `.score` (the course root's `ObjectiveStatus`, §42 EP-20) and `episode(c1).entities` (the count of live tagged entities, so the removal is judgeable) | §42: the result is the instance + its root |
| ED-4 | ⭐ the executor refuses an unknown name on `stop`, and a second `start` of a running name, as named problems | |

**The rails:**
- `Episode_Parses`, `ManageEpisode_PublishesTheIntent` and `EpisodeId_IsStableForAName`.
- Scenarios: `tr-episode-course` (start a small course at a `RefKey` ⇒ its entities appear tagged ⇒ stop ⇒ `phase` reads Ended before `entities` reads 0), `tr-episode-keep` (stop with keep ⇒ Ended and the entities stay), and `tr-run-ids` (unblocked here; data-and-rules CE-4739).

**AS BUILT — CE-4767 (coordinator lane, 2026-11-30):**
- **ED-1:** `IClusterMasterControl.ManageEpisode(ManageEpisodeIntent)`; `OrchestrationBusMasterControl` publishes it like the rest; the doubles are `RecordingMasterControl` (records it), `Master` (`TheDirectorsStopIsTheOneIdleIntentTests`, ignores), `RefusingMaster` (throws), `FakeMaster` (`StartupScenarioLoadTests`, records), `CancelRecorder` (ignores) and `ReplayBrowserMasterControl` (offline). The verifier reaches the master through a new default member `IVerifyWorld.Master` (null on the cluster-tier world), which `EditorVerifyWorld` serves from the editor's own `ClusterMasterControl`; a row on a host with none says so as a problem.
- **ED-2:** `{"episode": {"start": {"name", "course" | "scenario", "at", "args"}}}` / `{"episode": {"stop": {"name", "keep"}}}` (`EpisodeAction`, parsed beside replica / training / clock; no unit named, so out of `Names()`). The course is the macro path as an `InsertMacro` writes it (`test/tr-episode-course`, NOT `macros/…`). The id is `EpisodeAction.EpisodeIdOf(scenario, name)` = `EntityGuidDerivation.Derive(Derive(Guid.Empty, "episode-run:" + scenario), name)`: a function of the scenario and the name, so a re-run gets the same id. The intent's `TransactionId` is derived from the id and the kind.
- **ED-3:** the paths are on the `training` cue: `episode(<name>).phase` · `.root.state` · `.root.score` · `.entities`, parsed by `TrainingPath` (one grammar) and read from the WORLD by `EpisodeCue` (not the training service, so no host is needed). The instance is found by `CgfEpisodeLoadHandler.FindCourseInstance` (made public: the ONE finder the stop uses); `phase` is its `EvaluationClose` (absent = Running); the root is the objective of that instance (`MacroOrigin`) whose parent is not another entity of the same instance; `entities` counts every tagged entity incl. Constructing. Values are the enum names (`Running` / `Closing` / `Ended`, `Active` / `Achieved`).
- **ED-4:** the executor keeps the names it started: a stop of an unknown name and a second start of a running name are `ActionProblems`.
- ⚠ **Found by the first real run: `EpisodeTag` was registered by NO host** (only by tests that register it by hand), so the very first episode spawn on the editor node threw "Component EpisodeTag is not registered" and killed the process (exit 134). It is now registered in `HrotSharedComponentRegistry` beside `MacroOrigin`. CE-4764 / CE-4766's rails never saw it because they build their own repository.
- Scenarios (`live: true`: an episode op needs an OperatingLive cluster): `tr-episode-course` (the entities appear at 1.15 s, the root is Active, the stop reads Ended at 6.1167 s with the entities STILL standing, removed at 6.1667 s: the order is proven because the 'still stand' row is judged from the Ended sample on) and `tr-episode-keep` (Ended, the root readable, the entities stand to the end). The course is `macros/test/tr-episode-course` (root `Course` over one unreachable `ReachArea` `Hold`). **`tr-run-ids` is NOT writable yet**: it needs CE-4739 (OPEN: `RunStamp.runId` `scn-` / `epi-` for both kinds, the station minting the attempt id, `@<role>` in `runKey`), and no `epi-` id exists in the code; its rows ① ② ③ cannot be judged until it is built.
- Rails: `Episode_Parses`, `ManageEpisode_PublishesTheIntent` (also ED-4 and the no-master problem; red-proved by making the row not publish), `EpisodeId_IsStableForAName`.


## 19. The cabin gunner's HANDLES in a scripted station — `control: {handles}` *(coordinator, `2026-11-30`; user: "i want it solved now"; CE-4777; build-state: BUILT, 2026-11-30 - see the AS BUILT below)*

**INVENTORY (§19):**
- `HandlesLookAdapter` (`Fdp.Toolkits/Behavior/Devices/HandlesLookAdapter.cs`, CE-4749) integrates two rate handles (TRAVERSE, ELEVATION, −1…1, 30°/s full) into the device's look RELATIVE TO ITS MOUNT. It is an `IDevicePanelIo` with `Source = Replica` and `OwnsLook = true`.
- ⚠ `rg HandlesLookAdapter` → NO production caller: it is built and dormant (no host feeds a gunner's handles yet).
- The scripted station sends a WORLD look (`ScriptedStation.Frame`: `LookFrom` then `SetWorldLook`), so a device it drives always points at a world direction. ⇒ `tr-cabin-ltd-slew` ③ (*"handles still ⇒ the designator turns WITH the hull"*) cannot be judged (backend, `STATUS_Backend_Training` 11:08).
- The `control` row (`StationAction`, `ScenarioChecks.cs:150`, parsed :922) carries `press` / `axes` / `aim` / `hold` / `for`.
- Coverage could not be checked.

**Decision:** the `control` row gains **`handles: {"traverse": t, "elevation": e}`** (each −1…1) with the existing `for`.
- For the BOUND device, the scripted station drives ONE `HandlesLookAdapter` (per device, created on first use).
- From that row on, the adapter OWNS that device's look: the station stops sending its world look for it (the adapter's `OwnsLook`, D-126) and calls `Handles(device, t, e, dt)` every run frame. That is 0 / 0 once `for` ends, so the look rests relative to the mount.
- `handles: null` (or `aim`) gives the look back to the station.

**Rejected:**
- A scenario-only rate integrator: a second copy of the adapter's integration (ruling 9).
- Judging ③ with a unit rail only: the scenario is the acceptance (R-4277). ⭐ This also gives the dormant adapter its first caller, so it is exercised end to end.

**Design docs checked:**
- Training stations §20 E-59 / §21 (CE-4749, the handles) *applies*.
- Devices D-126 / D-130 (the panel-IO seam; a source that owns the look) *applies*.
- §17 HC-1 *applies*: the `heading` cue judges it.

**The rails:**
- `Control_Handles_Parses`.
- `Handles_Still_DeviceTurnsWithTheCarrier`: mount heading ≈ 0 while the carrier turns, world heading ≈ the carrier's.
- `Handles_Traverse_TurnsRelativeToTheMount`.
- ⭐ **`tr-cabin-ltd-slew` ③ written and passing** (traverse right 2 s, then still while the driver turns about 90°: mount change < 3°, world change > 60°).

**AS BUILT — CE-4777 (coordinator lane, 2026-11-30):**
- **The row:** `StationAction.Handles` / `HandlesSet`; `control: {handles: {traverse, elevation}}` (each −1…1, either may be omitted = 0), `for` as before (0 = until changed); `handles: null` is a valid row that gives the look back. Refused at load: a value outside −1…1, an unknown key, a non-object.
- **`ScriptedStation`:** one `HandlesLookAdapter` per bound device, created on the first handles row (`_handles`, by the device's network id; cleared by possess / adopt). While `Owns`, `Frame` sends NO world look for that device (the adapter's `OwnsLook`, D-126) and calls `adapter.Handles(device, t, e, dt)` every run frame, `dt` = the sim time since the previous `Frame` (0 on a paused frame); the rates are `t` / `e` until `for` ends (the frame interval that BEGAN before the end still integrates), then 0 / 0, so the look rests relative to the mount. The adapter's own Replica-source `Encoder` is flushed right after the station's. A later `aim` (at a unit or a point) or `handles: null` gives the look back.
- ⚠ **Replica vs Script coexistence — a real conflict, found by the scenario:** the merge holds a field against a LOWER-priority source for `HoldSeconds` = 0.5 s (wall) after the higher one's last write, and an idle Replica source writes only on its heal (`HealSeconds` = 1 s), so there is a gap every second in which the Script source may write. Merely not calling `SetWorldLook` was NOT enough: the Script encoder re-sends its LAST staged look on every heal, and that stale world-derived look landed in the gap — the designator's mount heading moved 20-45° while the hull turned (measured in the first scenario run). Minimal correct fix: `DeviceInputEncoder.ReleaseLook(device)` (drops the staged look, so neither a change nor a heal sends it), called by the station every frame for a device whose adapter owns the look. The merge's priority rule itself is unchanged. Giving the look back (`aim` / `handles: null`) therefore takes effect after the Replica's last write has aged out (≤ 0.5 s wall) — the merge's own rule, left alone.
- **Rails (`ScenarioChecksTests`):** `Control_Handles_Parses`; `Handles_Traverse_TurnsRelativeToTheMount` (1 s of full traverse = 30° of mount-relative heading, resting after `for`); `Handles_Still_DeviceTurnsWithTheCarrier` (the carrier turns 90° while the handles rest: mount heading unchanged, world heading follows, and NO Script-source orientation event after the row; the test clock advances with the run so a heal falls due). 🔴 Red-proved two ways: the world look sent anyway ⇒ red; the world look skipped but not released (the stale heal) ⇒ red.
- **The scenario (cross-lane edit of backend's `tr-cabin-ltd-slew`, `checks.json` + its `description`):** ③ as rows — `handles` at 6 s (traverse right for 2 s), `still` at 8.5 s (handles 0 / 0), `turn` at 9 s (the driver steers for 4 s ≈ 85-90° of hull heading, measured). Judged by `heading` (§17) `since` those rows: the handles slew the designator > 30° in the mount frame; while still, its mount-relative heading changes < 3° and its WORLD heading > 60°. Row ② ("the hull does not turn") became a `never` row ended by `before: "turn"`, since the hull now turns later in the run; `runFor` 8 → 20.


## 20. The `ui` do-row and `"windowed": true` *(ui, `2026-11-30`; CE-1996 / CE-1997; the coordinator's handoff TI-4 / TI-5; build-state: BUILT — owned by `DESIGN_Simulated_User_Input.md` §11)*

⭐ A `ui` row drives the REAL UI (the `/ui` service: the window's input, the station's HUD, the map menu, ImGui), so a found UI bug is kept as a regression:
`{"ui": {"hud": "POWER"}}` · `{"ui": {"hudKey": "POWER"}}` · `{"ui": {"key": "B"}}` · `{"ui": {"click": {"x": 10, "y": 20}}}` · `{"ui": {"menu": {"who": "Observer", "item": "Possess (FPS)"}}}` ·
`{"ui": {"command": "scenario.close"}}` (⭐ CE-4814: runs a registered SHELL command by id — the `POST /editor/commands/{id}/invoke` method, so a disabled command answers with its reason and an unknown id is refused with the id named; the row records either as a problem; it takes a windowed run back to Idle so the Start surface draws) · `{"ui": {"imgui": "Window/Label"}}` (⭐ add `"type": "text"` and optionally `"enter": true` to TYPE into that field — the `/ui/imgui/type` route's code, so a log-in goes through the real T1 fields; `type` / `enter` are allowed only with `imgui`) ·
⭐ **U-1c `{"ui": {"mapClick": {"at": [x, y], "button": "left" \| "right"}}}`** — a click at a WORLD point: `at` is world metres (a third number is the height; omitted ⇒ the camera's look-at height, i.e. the ground), `button` defaults to `left`. The pixel comes from the map camera the canvas draws with — `MapViewModeLayer.TryWorldToScreen`, which calls the 3-D camera's (`MapCamera3D.WorldToScreen`) or the 2-D camera's (`MapCamera.WorldToScreen`) OWN projection, never a second one — and the click is then the one the `click` row queues. ⛔ Refused with the reason (a problem in the verdict) when the point is behind the camera, off the map's view, or covered by a panel (the click would land on the panel). Code: `DebugApiService.MapClickAt`. Rails: `ScenarioChecksTests.U1c_AMapClickUiRow_*`. ⭐ **U-1c `{"ui": {"mapView": "3d" \| "2d"}}`** — View ▸ 2-D / 3-D Map as a request (`MapViewModeLayer.ShowThreeD`: a 3-D map not built yet is built first, then the camera swaps; the answer is "queued" — the next rows land frames later). Object form `{"mapView": {"lookAt": [x, y(, z)], "distance": m, "pitchDeg"?: -35, "yawDeg"?: north up}}` shows a 3-D camera pose at once (`MapViewModeLayer.ShowPose`; refused with 409 when the map is not yet in 3-D — give the `"3d"` row a few seconds). 📌 Why it exists: the body layer hides a body below a few screen pixels (CE-4557), so at the default 300 m view no target face is ever uploaded — `mk-targets-placed` closes in to 45 m. No `/ui` route: only the scenario row asks for it (a menu-bar item cannot be addressed by an `imgui` path — `ActivateItemByID` does not open a `BeginMenu`, and a label with a `/` in it splits the path). ⭐ **U-1c stable picker ids:** a picker tile / row's ImGui id scope is the ENTRY's id (`PickerEntry.Id`; for Add Entity the TKB type id), not its filtered index, so `"Add Friendly Entity##picker/##picker_split_left/##gallery_right/##gallery_tiles/2024/##tile"` names type 2024 whatever the filter, group or search shows (`PickerTileIdFrameRail`). ⭐ A scenario with one says `"windowed": true` (refused otherwise); `scripts/scenario-regression.sh` runs those in a windowed
editor (a hidden window under xvfb), the rest headless as before. ⛔ A headless host REFUSES a `ui` row (a problem in the verdict, never a skip).
⚠ The scripted station stays the semantic, layout-free input of every other scenario (§8 of the owning design, R-4305). First scenario: `dv-hud-click`.
⚠ Found building it: station 1 was framed in EVERY verify run and repaired CE-1993 by itself — now framed only once a row creates it.

## 21. The `training` `deploy` and `stationLost` rows, and the `deploy(n)` cue *(backend, `2026-12-02`; CE-4728 / CE-4729 / CE-4732 / CE-4733 proof scenarios; build-state: BUILT — see the AS BUILT)*

⭐ The check-in scenarios of `DESIGN_Training_Feature_Scenarios.md` §4.2 need three things the flow rows cannot say: a deploy request the station flow would NOT send (a game player's join, a kit the flow never asks, a
request with no open check-in, the same request twice), a station that is LOST, and the deploy client's own answer. ⛔ None is a log read: the rows use the SAME seat and wire the flow does.

| # | decision | why |
|---|---|---|
| DR-1 | ⭐⭐ **`{"training": {"deploy": {…}}}`** — a request through station `station`'s ONE deploy client (`LocalSeat.Flow`, default station 1). Keys: `role` (a Deploy Role's NAME) **or** `implicit` (a person TKB type — the implicit role `-type`), `point` (a spawn point's `RefKey`), `kit` (0–255), `side` (default the role's, else Friend), `stationId` (binds the station to that `stations.json` id on the training gate — ⛔ and makes NO training flow, so nothing else deploys for the check-in), `trainee` + `checkIn` (a checkIn ROW's name → its real check-in id) **or** `checkInId` (a literal id the service never issued). No `trainee` ⇒ a GAME request (a player joins). `twice: true` sends the same request again with the SAME `RequestId` (`DeployFlowSystem.Resend`, only while Requesting). `{"deploy": {"station": n, "leave": true}}` leaves | the flow cannot send these; the row is the flow's own client (`DeployFlowSystem.Request` / `RequestTraining` / `Leave`), so nothing is faked |
| DR-2 | ⭐⭐ **`{"training": {"stationLost": n}}`** — publishes `NodeDeparted` for station n's node on the node's world, the event `ClusterCapabilityIngestSystem` raises when a node's heartbeat dies and `DeployProcessorSystem.ReadDepartures` reads. ⚠ In the editor every scripted station shares ONE node, so the row departs them all | the cluster's departure path, exercised without a second process |
| DR-3 | ⭐ **`on: "training"` paths `deploy(<n>).state`** (the seat's deploy client: `choosing` · `requesting` · `takingControl` · `playing` …) **and `deploy(<n>).refusal`** (the server's refusal sentence, its code first — `"NoCheckIn: …"`, `"NoSuchKit"`; null while none; ⭐ judge with `contains`) | the flow cue (`flow(n).refusal.*`) is the TRAINING flow's; a raw row has none |

⭐ **AS BUILT `2026-12-02`:** `ScenarioChecks.DeployActionOf` / `DeployAction`, `ScenarioVerification.ApplyDeploy` + the `stationLost` branch of `ApplyTraining`, `TrainingPath` kinds `deployState` / `deployRefusal`, `DeployFlowSystem.Resend` (the one production seam). Rail `ScenarioChecksTests.DeployRows_Parse`.
Scenarios: `tr-checkin-authored-role` · `tr-checkin-unauthenticated` · `tr-checkin-retry` · `tr-game-leave-unchanged` · `tr-station-lost` (the rest of §4.2 need no new row).

## 22. A product REVIEW opened inside a run — the run's time HOLDS *(ui, `2026-12-03`; CE-6513; build-state: BUILT `fa1c20e800`)*

| the rule rests on | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| the run's axis `rel` is the director host's `SimTime` = the clock of the PRESENTATION world A | ✅ `EditorDirector.cs:244`, `EditorSubsystem.cs:1810` / `:2276` | — |
| a During Action Review shows the RECORDING in A ⇒ A's clock goes BACK to the reviewed moment | ✅ (DAR restores the world to its `at`) | — |
| the verifier already assumes a review STANDS: *"a frame whose sim time STANDS is sampled (a product review freezes the sim time)"* | ✅ `ScenarioVerification.cs:1737` | ⛔ the assumption is false ⇒ a row windowed `after: <the click>` never sees a sample inside the review (it sees the rewound past) — `tr-mk-engage-watch`'s Seek rows (CE-6513) |
| the verifier already knows a review is up | ✅ `IVerifyWorld.InReview` (the editor's time facade), used by `ReadRows` (`:1114`) and the gizmo / training cues | — |

| # | decision | why |
|---|---|---|
| RV-1 | ⭐⭐ **the run's axis NEVER GOES BACK: `ScenarioVerification.Observe` uses `max(rel, the largest rel seen)`** for everything it does that frame (the frame-relative actions, the sample, the snapshot gate). A review — and the lag before its flag flips — can only make the axis STAND, so every review frame is a standing frame and is sampled (the `:1737` rule, now true). ⛔ SUPERSEDED (task 35 `fed2f6a993`): *"while `_w.InReview`, hold the last live `rel`"* — measured (task 36): the shown world's clock jumps back ~1 s BEFORE the review flag flips (the master enters review ~1 s before the node's view hears it), so the hold latched the reviewed moment (56.5 s) instead of the live point (89.06 s) | one rule makes the comment's assumption hold, with no dependence on WHEN the flag arrives; a row `after` the click is judged inside the review |
| RV-2 | ⭐ timed actions (`at`) do not land inside a review (the held time does not advance); frame-counted ones (`after` + `frames`) still do — that is how a scenario clicks Back | a review must not advance the scenario's script |
| RV-3 | ⭐ H5 (§10-3) is unaffected: its review compares SNAPSHOTS taken only when `rel` passes the next snapshot time, which a held `rel` (like a rewound one) never does | measured in `ScenarioVerification.cs:1739` |

**Measured (task 36, CE-6513):** the 2nd review IS reported as Review (the master `OperatingReview` at +0.0 s, the node's view at +1.0 s; one facade object); the failure was the hold latching during that lag.

**The proof:** `tr-mk-engage-watch` green (its three Seek rows); `tr-mk-watch-replay`, `tr-mk-debrief`, `tr-watch-replay`, `mk-gizmo-visibility` unchanged; a rail on `ScenarioVerification` with a fake world whose clock goes back while `InReview`.

**✅ AS BUILT `2026-12-03` (`fa1c20e800`):** `ScenarioVerification.Observe`: `if (rel < _liveRel) rel = _liveRel; else _liveRel = rel;` · rails `ScenarioChecksTests.CE6513_*` (the measured shape: back to 56.5 for 3 frames with the flag still false, then the review) — red against task 35's flag-keyed hold · `tr-mk-engage-watch` every row; `tr-mk-engage-debrief`, `tr-mk-watch-replay`, `tr-mk-debrief`, `tr-watch-replay`, `mk-gizmo-visibility`, `tr-episode-seek` (H5), `mk-shot-record-review` (H5) unchanged. ⚠ NOT exercised: a checkpoint restore INSIDE one verify run (no scenario does one; R1's restored half is its own run starting at `At`) — the rule would hold such a run's axis at the live point; a future in-run restore must re-anchor `_liveRel`.

## 23. ⭐ Regression at scale — smoke canaries, mechanism groups, automatic bisection *(coordinator, `2026-12-25`; R-4441; build-state: DESIGN, approved direction — tasks not yet filed)*

🔒 **User, `2026-12-25`:** *"we certainly cannot run more than 700 test scenarios quickly enough, not even overnight"* · *"Every scenario exercises
almost every system, so it's almost impossible to just measure it … I would rather combine the features that are likely to use similar mechanisms"* ·
*"checking versus the goldens means that we need to run a stepped deterministic run, which is itself very long"* · *"How do really big projects like
game engines … handle this?"* · *"yes, write it into the regression design"*.

### 23.1 Measured *(`2026-12-25`, the coordinator, from the 777 `checks.json` + this design's §7)*

| | |
|---|---|
| scenarios | **777** — naval 65 · air 59 · devices 51 · modern-front 37 · weapons-and-fires 34 · drone training 31 · infantry 28 · platoons-and-vehicles 26 · aggregates 26 · civilians 25 · … |
| simulated time | **112 742 s ≈ 31 h** (mean 145 s, max 2 800 s) ⇒ **~20 h+ serial** at the measured 0.6–0.7 × wall per sim second plus ~12 s load |
| short ones | **376 (48 %) run ≤ 60 s** |
| where the cost is (sim time × entity count, a proxy) | **the top 50 carry ~66 %**, the top 100 **78 %** — the showcases, the platoon battles, `city-battle` (320 entities), `bl-river-crossing`, `ab-c130-heavy-drop-raid` …; a big cast steps up to ~9 × slower than real time (§7) |
| ⛔ in parallel on one VM | two scenario processes at once VOID a run (`steps: 0`, the note at the top of this file) — one at a time per machine |
| goldens | recorded IN the verdict run (no extra run, §7) — ⛔ but noisy: after one merge round **61 of 68 changed with every check passing** (§7) |

### 23.2 The proven solution *(large engines and monorepos, from public material — approximate)*

Unreal (functional-test levels driven by Gauntlet on a Horde build farm: a per-change smoke set incl. a **boot test**, the heavy passes
continuous / nightly, **many machines**) · Unity (tests by **category**, quick per change, heavy on a schedule) · Google (selection by the **build
dependency graph**, never runtime coverage; the heavy set on a **batch** of changes, an automatic **culprit finder that bisects**) · Mozilla SETA
(**history decides frequency**: never-failing tests run every Nth push; a red is **back-filled** to its culprit) · Chromium / Meta (sharding, automatic
**flake quarantine**). ⭐ **Adopted:** tiers · coarse selection by category · rare full runs + automatic bisection · history-based demotion · a boot smoke ·
flake quarantine (`FlakyFact`, exists). ⛔ **Not adopted:** a measured coverage map (every scenario touches nearly every system — the user) · goldens in
the routine lanes (§23.1) · a farm (we have a handful of cloud sessions — so the smoke tier stays small and bisection does the heavy lifting) · a learned
predictor.

### 23.3 Decisions *(R-4441)*

| # | decision | why | rejected |
|---|---|---|---|
| **SC-1** | ⭐ **three tiers**: **SMOKE** on every merge into a shared branch (~30–40 short canaries, ~20–30 min) · **GROUP** when a canary or a change points at a mechanism (that group only) · **FULL** weekly, split across several cloud sessions run at the same time, each one scenario at a time | the industry's shape, fitted to a handful of machines | the full set nightly (it does not fit) · one long multi-feature cascade (slow, unattributable) |
| **SC-2** | ⭐ **MECHANISM GROUPS — a hand-written table** (`scenarios/mechanism-groups.json`): each group names its scenarios and the code paths that belong to it; ~12–15 groups (§23.4) | coarse categories are what works at scale; the user: *"combine the features that are likely to use similar mechanisms"* | a measured coverage map |
| **SC-3** | ⭐ **every check row carries its mechanism** (`"mechanism": "perception"`; the scenario's `checks.json` may set a default) — a red names the mechanism that broke, and only that group runs | the user: *"change in any of those will break the scenario, and we don't know why"* — the failing ROW says which | guessing from the scenario's name |
| **SC-4** | **canaries**: 2–3 per group, chosen by hand from the 376 short ones — ≤ 60 s sim, a small cast, a small terrain, rows tagged with that group | fast and attributable | the showcases as smoke |
| **SC-5** | **a change's lane runs SMOKE + the groups its changed paths map to** (the table's path rules, e.g. `Perception/**` → `perception`) — R-2141 made automatic | R-2141's intent | running everything "to be sure" |
| **SC-6** | ⭐ **AUTOMATIC BISECTION**: a red in GROUP or FULL ⇒ `scripts/scenario-bisect.sh <scenario>` runs `git bisect` between the scenario's last green commit and now with that one scenario as the test, and names the culprit commit and its lane in a NOTE — *when* replaces *why* | Google's culprit finder, Mozilla's back-fill | attributing a red by reading code first |
| **SC-7** | ⭐ **history decides the tier** (`scenarios/regression-history.json`, written by the weekly run): per scenario its last pass, last red, and the reds that were REAL regressions; a scenario that has caught nothing for N weeks drops to FULL only; one that catches often is promoted to SMOKE | Mozilla SETA; this repo's own tally — new rails find bugs, old ones rarely (CLAUDE.md, batches 94–101) | a fixed list forever |
| **SC-8** | **a BOOT SMOKE**: a scenario loads and runs ~5 s with no error — for the scenarios whose files or terrain a change touched (all 777 would still take hours) | catches broken files and setups cheaply (Unreal's boot test) | booting all of them per change |
| **SC-9** | **goldens leave the routine lanes**; they stay for the determinism and replay checks (§10, `stepped-hash.py`) | noisy (§23.1) | a golden diff as the smoke warning |
| **SC-10** | **cheaper scenarios over time**: ① trim `runFor` to the last decided row + a margin (measure per scenario first) · ② **test boards** — scenarios sharing a terrain and a setup become ONE scenario with several independent mini-tests placed beyond each other's sensor and hearing range, each with its own tagged rows · ③ duplicates found by the history move to FULL | one load, one run, still attributable | chaining features into one storyline |

### 23.4 The first mechanism groups *(a starting table; each lane extends it for its own area)*

| group | e.g. paths | e.g. scenario families |
|---|---|---|
| perception and memory | `Fdp.Toolkits/Perception/**`, `*Sensor*`, `TargetMemory` | `pe-*`, `front-still-vs-recon` |
| fire and ballistics | `Combat/**`, `Ballistics*`, `WeaponSystems/**` | `bt-*`, `ua-tank-ammo`, `weapons-and-fires/*` |
| movement and navigation | `Navigation/**`, `CarKinem/**`, `Motion/**` (ground) | `navigation-and-terrain/*`, `traversal/*` |
| vehicles and riding | `Behavior/Embarkation*`, `CarrySystem`, frames | `vehicles/*`, `bus-*`, `nv-deck-ride` |
| buildings, doors, breaching | `Terrain/*Door*`, `BuildingDamage*`, the expander | `buildings-and-doors/*`, `bc-*` |
| terrain change | `Terrain/**` (dynamic), craters, bridges | `bl-*`, `br-*`, `engineering/*` |
| water and boats | `NavalMotion*`, `WaterSurface*`, swimming | `nv-*`, `nav-*`, `gb-*`, `sr-*` |
| air | `AirMotion*`, `FixedWing*`, `Rotorcraft*`, airfields, descent | `ua-air-*`, `af-*`, `ab-*`, `ac-*` |
| drones | `Drone*`, `RadioLink*`, jammers | `front-drone-*`, `front-fpv-*`, `dv-drone-*` |
| infantry tactics and squads | `Brains/Squad*`, `PeekAndFire*`, `FightFromCover*` | `infantry-and-squads/*`, `open-field/*` |
| command and orders | `Command*`, `Orders/**`, `MissionDirector*`, `SupportCommand*` | `platoons-and-vehicles/*`, `cc-*` |
| civilians and crowds | `Civilian*`, `Crowd*` | `civilians-and-crowd/*` |
| devices and training | `Devices/**`, `Training/**` | `devices/*`, `training/*`, `rehearsal/*` |
| aggregates | `Aggregate/**` | `aggregates/*` |

### 23.5 The picture

```mermaid
graph TD
  CH["a change merged into a shared branch"] --> PT["path rules - mechanism-groups.json"]
  CH --> SM["SMOKE - 30 to 40 canaries"]
  PT --> GR["GROUP - the mapped groups"]
  SM -->|a red row names its mechanism| GR
  GR -->|red| BI["scenario-bisect.sh - the culprit commit"]
  WK["FULL - weekly, split across cloud sessions"] -->|red| BI
  WK --> HI["regression-history.json"]
  HI -->|never red for N weeks| DEM["demote to FULL only"]
  HI -->|catches often| PRO["promote to SMOKE"]
  BI --> NO["NOTE to the culprit's lane"]
```

*Caption:* nothing runs everything on one machine; a red is attributed twice — by its row's mechanism (which group) and by bisection (which commit).

```mermaid
sequenceDiagram
  participant L as a lane
  participant S as SMOKE
  participant G as GROUP
  participant B as scenario-bisect
  L->>S: merge, run the canaries
  S-->>L: a red row tagged perception
  L->>G: run the perception group
  G-->>L: three reds
  L->>B: bisect each red scenario, last green to now
  B-->>L: culprit commit and lane
  L->>L: fix if theirs, else a NOTE to the culprit's lane
```

### 23.5a The capability catalogue — what smoke must cover *(`2026-12-25`, R-4442)*

🔒 User: *"what about re-designing the smoke test scenarios from a known set of capabilities?"* · *"every feature was developed with a testing scenario so that way it is almost impossible to miss something"* · *"we won't use the big showcase scenarios for regressions; for the tests anything that is big is the wrong one"*.

⭐ [`docs/capabilities.json`](capabilities.json) → [`CAPABILITY_CATALOGUE.md`](CAPABILITY_CATALOGUE.md): **77 features · 611 capabilities · 777 / 777 scenarios**, derived from every scenario's description and check rows. ⭐ **Smoke is DESIGNED from it** — small purpose-built scenarios (≤ 30 entities, ≤ 180 s, a small or sparse terrain), each one mechanism group with independent stations, every row tagged with a capability id; a feature with no smoke row fails the check. ⛔ Showcases and big scenarios are never regression tests. ⚠ 7 features have small proof for under half their capabilities (airfield ops 0/10, parachuting 1/13, platoon attack, terrain scale, bridging, house clearing, defend area) — mostly long because of TIME, so the smoke version needs shorter distances. ⚠ The mapping SC-2 / §23.4 sketched by code path is SUPERSEDED by the catalogue's feature ids.

### 23.5b Smoke v0 measured — and what SC-10's boards would buy *(`2026-12-26`, the coordinator)*

📐 v0 (the smallest scenario per feature, 76, one at a time, `5eb60eb8e7`): **66 PASS · 10 FAIL · 0 VOID in 3 274 s (55 min)**. 9 of the 10 fail
identically at `517d14d769` (12-24, the oldest commit a cloud clone holds) — older reds, never in a smoke run before. Each red canary is replaced
by its feature's smallest PASSING scenario (`docs/smoke.json` pins) and its red goes to the owning lane; the pinned list measures **3 022 s**.
Log and table: [`STATUS_Coordinator_Smoke.md`](blueprints/batches/STATUS_Coordinator_Smoke.md) §2.

| where the wall time goes *(100 measured runs)* | |
|---|---|
| ⭐ a small scenario runs FASTER than real time headless — wall − runFor is negative on 14 of 18 terrains | ⛔ "big" is not `runFor`: judge by measured wall time |
| the fixed cost of one process (boot, load, verify) ≈ **9 s** (the floor: 11 s wall for 5 s of sim) | 76 × 9 s ≈ 11 min of a 50 min run |
| ⚠ the real cost is a few LONG runs at about real time: `front-line-terrain` 444 s (one man walking 930 m of trench), the three red trench scenarios 662–789 s, `city-battle` (~56 s over its `runFor`), `front-line` | ⭐ ⇒ SC-10 ① (a shorter run of the same rows) pays far more than ② |

⭐ **Lean on SC-10 ② (test boards): do NOT build them yet.** A board saves at most the ~9 s fixed cost per merged scenario (a 5-scenario board
≈ 36 s; all of smoke ≈ 10 min if every canary went onto a board), and it costs isolation — one board red hides which mechanism, and stations on
one map can interact (sound, sight, the traffic node). ⚠ This is an ESTIMATE from the per-run floor, not a measured pilot; ⛔ the decision is the
user's. ⭐ SC-10 ① instead, case by case: `front-line-terrain-short` (`scripts/gen-front-line-terrain-scenario.py --short`) keeps every row and
walks 30 % of the trench — 194 s of sim instead of 480.

⭐ **R-4443 (`2026-12-26`) — what a LANE runs:** the scenarios it added or changed while building; `scripts/scenario-regression.sh --smoke`
once before handing back or merging; `--group <FEATURE>` for a red canary; the full set only with `ALL=1` (no names now prints these tiers and
stops). The report's gate table carries a SMOKE row (CLAUDE.md gate contract row 9).

⭐ **CI (`2026-12-26`, user: *"run the small set (canaries) and not those more than 700 scenarios"*):** `.github/workflows/scenario-regression.yml`'s NIGHTLY run is the smoke list, editor tier only, on `coordinator`; the full set (`scenarios=all`), a group (`group:FEATURE`) and the cluster tier run only on a manual dispatch. ⚠ A schedule runs the DEFAULT branch's copy of the file (`main`).

⭐ **`--macro <name>…` (ML-G5, CE-13301, built `2026-12-28`) — run it after editing a macro.**

| tier | when | selects |
|---|---|---|
| `scripts/scenario-regression.sh --macro forces/red-qrf` | on any macro edit | every checked `scenario.json` that names the macro (a `Macro` / `macro` key: an instance or an `InsertMacro` step), directly or through a macro under `macros/` that contains it; no user ⇒ exit 2. ⚠ a macro named only by a `checks.json` row (the `course` of an episode) is not selected |

### 23.6 Tasks *(to file when the user names the lane)*

| # | task | done when |
|---|---|---|
| S1 | the `mechanism` field on a check row (+ a scenario default) in the grammar and the verify report; every red lists its mechanism | a rail; the report shows it |
| S2 | `scenarios/mechanism-groups.json` (§23.4 to start) + `scripts/regression-select.py <changed files>` → smoke + groups | a dry run on three real recent merges names sensible groups |
| S3 | the canaries: 2–3 per group from the short ones, rows tagged | SMOKE runs ≤ 40 min on the cloud VM, all green on `coordinator` |
| S4 | `scripts/scenario-bisect.sh <scenario> [good] [bad]` — `git bisect run` with one verify, the culprit's lane from its commit | proven on a known historical regression |
| S5 | `regression-history.json` written by the FULL run; the demote / promote rule | the first weekly run fills it |
| S6 | the boot smoke (load + 5 s, no error) for changed scenarios / terrains | a broken scenario file is caught |
| S7 | the weekly FULL split across N cloud sessions (each one at a time), results merged | one weekly run completes in ≤ 4 h |
| S8 | later: `runFor` trims and the first test boards (SC-10) | measured savings per board |

## ⛔ HISTORY

- **First version (2026-10-22, R-4065):** a Python runner over HTTP (`scripts/scenario-check.py`) as phase 1, the engine as phase 2. ⛔
  SUPERSEDED the same day by R-4066 — the engine is the product; the Python runner was deleted once the engine verifier ran (it measured
  the HTTP-stepped pace — ~10 steps a second in a windowed editor — and nothing else of note).

## 24. The run's time across a mid-run world load *(ui, `2026-12-26`; CE-6655 / CE-3892; build-state: BUILT — editor tier)*

A training course's `CommitLoad` resets the clock (`OrchestratorCore`, `clock reset to SimTime=…`). The course's own time rules count from that load (right for a
trainee); ⛔ the KEY's time must not: its `at` / `after` / `before` / `runFor` are session time. Before: `rel = SimTime − t0` with `t0` taken once, so `rel` jumped back and the
takes fired late.

```mermaid
sequenceDiagram
  participant O as OrchestratorCore
  participant R as DirectorRunner
  participant X as ScenarioVerifyRun
  participant B as ConditionBook
  O->>O: scenario load committed: ScenarioLoads++ , SnapTo(loaded clock)
  R->>R: each playing frame: loads changed -> load pending
  R->>R: SimTime < highest seen -> shift = high - SimTime, t0 -= shift
  R->>X: ClockRebased(shift)
  X->>B: ClockRebased(shift): rows stamped by the new world (firedAt, $now) map onto the same line
```
*What the picture shows: the rebase is driven by the COUNTED load, never by the clock dropping alone — a review's jump back counts no load and stays with the §22 clamp.*

| piece | where |
|---|---|
| `OrchestratorCore.ScenarioLoads` (count of committed loads) | the editor director reads it as `IDirectorHost.WorldLoads` (default 0) |
| `DirectorRunner.RebaseAfterLoad` (non-seeking hosts) | `IRunExtension.ClockRebased` → `ScenarioVerifyRun`, `ConditionBook` |
| ⚠ NOT the multi-process tier | `LiveVerifyDriver` runs on a brain node that does not hold the master's count; its `rel` still rebases only by the §22 rules (no training key runs there today) |

Rail `DirectorRunnerTests.CE6655_AMidRunLoad_KeepsTheRunsTimeMonotonic_TakesStayInSessionTime`.

⭐ **CE-6686 (backend, `2026-12-28`) — a DRY RUN'S EXIT is counted too.** A verify run without `"live"` is a dry run (§15); `scenario.close` from it leaves through
UnloadingPreview, and `ClusterMaster` → `PreviewClockProcessManager.OnExitAccepted` puts the clock back to the editing time — a world rewind, like a load. ⛔ Uncounted,
`tr-start-self-training` hung at simTime 0.0167: the director held ~60 issued steps as unanswered (`masterBehind`) and never stepped again. ⭐ `OrchestratorCore` now
increments `ScenarioLoads` in its `DryRunExitAccepted` hook, so the same rebase applies. A review's jump back still counts nothing (the §22 clamp). Rail
`OrchestratorCoreWiringTests.CE6686_ADryRunsExit_IsCountedLikeALoad`.

⭐ **CE-6686 backstop (ui, `2026-12-28`):** whatever the cause, a director whose asked steps stay untaken (`masterBehind`) with none retired for `DirectorRunner.StepStallSeconds` (60 wall s)
fails the item by name (*"the master took no step for 60 s: N asked, M taken…"*); a pause or a taken step restarts the count. Rail `DirectorRunnerTests.CE6686_AMasterThatStopsSteppingFailsTheItemByName`.

## 25. Living City S0 — the new cues *(backend, `2026-12-28`; CE-13290; build-state: BUILT `2026-12-29` — R-4453, [PLAN_Living_City §2 S0](designs/city-life/PLAN_Living_City.md))*

⭐ Measured first (graph + grep over `ScenarioChecks` / `ScenarioVerification`, `2026-12-28`): three of the eight asked-for sentences can already be said, five need a cue.
Every new cue is an EDITOR-tier cue judged by `ConditionBook` (`ScenarioVerification.cs`), parsed in `ScenarioChecks.cs` beside its nearest sibling.

| sentence | already says it? | the row |
|---|---|---|
| near a NAMED entity | ⛔ a cue's `point` is a number pair only | ⭐ **`"@Key"` wherever a point is taken** (`point`, `from`, `of`): resolved through the entity's `RefKey` (as the training deploy row does) to its position each sample; an unknown key is a load problem |
| a SHARE of units within R of a point / `@Key` | ⛔ `share` is a share of TIME; `close` / `far` ignore `quantifier` | ⭐ **`close` / `far` honour `quantifier`** (`any` default · `all` · `atLeast:N` · ⭐ new `atLeast:P%`), counted per unit like `land` |
| a distance GROWING between two times | ⛔ | ⭐ **`{"on":"grows","who":X,"from":P|"@Key"|unit,"since":"<time>","by":d}`** — the distance now minus the distance captured at `since` ≥ `d` (the `heading` + `since` capture pattern) |
| INSIDE a building | ⛔ (`building` is a window / solid key) | ⭐ **`{"on":"indoors","who":X,"building":"<label>"?}`** — `BuildingLayout.BuildingAt`; no `building` ⇒ any |
| FACING AWAY from a point | ✅ from a unit / named entity (`bearing`, `min` 90…180) | ⭐ `bearing` also takes `point` (a pair or `"@Key"`) |
| a SUMO EDGE's state | ⛔ | ⭐ **`{"on":"edge","edge":"<sumo edge id>","is":"closed"|"open"}`** — the closed set `TrafficRuntime.ClosedEdges`, read through a new `IVerifyWorld` member. ⛔ "has vehicles" is not offered: a car's pose carries no edge id |
| an ORDERING ("all A before any B") | ✅ composable — row A a state cue with `quantifier: "all"`, row B `never` with `before: "A"` | ⭐ no new cue; a rail proves the pattern and the grammar table says it |
| a DOOR's state | ⛔ (door entities carry no unit name) | ⭐ **`{"on":"door","building":"<label>","door":"<doorId>","is":"Open"|"Closed"|"Locked"|"Destroyed"}`** — `TerrainObjects.Find` on the door key, `DoorState.State` |

```mermaid
classDiagram
  class ScenarioChecks { +Kinds += grows, indoors, edge, door  +ParseCue takes "@Key"  +IsQuantifier }
  class ConditionBook { +DistanceHolds per unit then Quantified  +GrowsHolds  +IndoorsHolds  +EdgeHolds  +DoorHolds  +BearingHolds point branch  +PointOf }
  class IVerifyWorld { +KeyedUnit(key)  +ClosedEdges() NEW }
  class RefKey { scenario @Key }
  class BuildingLayoutCache { +BuildingAt(world, p, z) }
  class TrafficRuntime { +ClosedEdges }
  class TerrainObjects { +Find(repo, key) }
  ScenarioChecks --> ConditionBook : rows
  ConditionBook --> IVerifyWorld
  IVerifyWorld ..> RefKey
  IVerifyWorld ..> TrafficRuntime
  ConditionBook ..> BuildingLayoutCache
  ConditionBook ..> TerrainObjects
```
*What the picture shows: every new cue is a judge method on the one `ConditionBook`, fed through the one `IVerifyWorld` seam — no second verifier. The two new
world reads are a key's entity and the closed-edge set.*

**As built** *(prior §25 lines that differ are superseded by these)*

| | |
|---|---|
| `"@Key"` | parsed in `ChecksJson.ParseCue` (`PointKey`), ⛔ not in `TakeJson.ParseAnchor` — the film's takes do not take keys. The seam is `IVerifyWorld.KeyedUnit(key)` → network id (not `PositionOfKey`): position then comes from the one `PositionOf`. Implemented by the editor, recorded-run and cluster worlds; the deploy row uses the same lookup (`VerifyWorldNames.Keyed`). ⚠ The cluster tier reads `RefKey` from the dump; not run on a live cluster |
| unknown key | a load problem: `ScenarioVerification.MissingNames(checks, units, keys)` + `ScenarioChecks.Keys()` |
| `close` / `far` | `for` is now per unit (no existing row uses `for` or `quantifier` there); `all` / `atLeast` skip the dead, `any` is unchanged |
| door key | `TerrainObjects.DoorKey` (public now; the expander calls it) |
| `edge` | `EditorVerifyWorld` gets the set from `TrafficPack.Runtime.ClosedEdges`; the cluster and recorded tiers answer null |
| parse / judge | `ScenarioChecks.cs:1452` `ParseCue` · `ScenarioVerification.cs` `ConditionBook`: `DistanceHolds:710` · `PointOf:737` · `GrowsHolds:768` · `IndoorsHolds:784` · `EdgeHolds:801` · `DoorHolds:810` · `BearingHolds:1478` |
| a reference that does not resolve | ⭐ an unknown `indoors` / `door` building label, door id or SUMO edge (or no traffic net) FAILS every row that reads it, the reason in the verdict's `note` — never a vacuous `never` pass (`ConditionBook.ResolveReferences` / `UnresolvedOf`; `IVerifyWorld.TrafficEdge`). Resolution is latched at the first sample that finds it |
| rails | `ScenarioChecksTests.CE13290_*` |

Rejected: a dedicated `order` cue — rows already name each other's times (`after` / `before`), and a state set's "all" says when A is done; a share-of-units
`share` variant — `share` keeps one meaning (time), the count lives in the quantifier every distance cue already parses.

## 26. ⛔⛔⛔ FOUR CUE TRAPS measured in ONE batch — **a cue row that cannot be RED-PROVED is not evidence** *(ship, `2026-12-30`; `CE-13348` / `CE-13332` / `CE-13350`)*

⚠ All four are ROW defects that produced a confident WRONG verdict. ⭐ **Only two were caught by the grammar gate; the other two ran and lied.**

| # | the row I wrote | what the cue actually does | caught by the gate? |
|---|---|---|---|
| ① | `{"on":"health","who":…,"is":"alive"}` | ⛔ the `health` cue takes **`below`** — a FRACTION of max (`ScenarioChecksTests:1157`). My man was staged at 45 / 100, so the row never meant what its name said | ⛔ **NO.** It ran, went red, and I reported a phantom regression and a false green from it |
| ② | `{"on":"aboard",…,"is":false}` to prove a man was UNLOADED | ⛔ the admission **destroys** him; `UnitsNamed` then resolves ZERO units and `Quantified` returns **false for an empty set** ⇒ it can express neither *aboard* nor *not aboard*. ⚠ `exists` and `health` never see a PASSENGER at all | ⛔ **NO.** It ran and stayed red while the admission demonstrably worked |
| ③ | `{"on":"close",…,"to":[…],"within":12}` | ⛔ a `close` cue needs **`point`** and **`m`**; `to`/`margin` belong to a `between` cue | ✅ yes — refused before the run |
| ④ | `{"never":{…},"atEnd":true}` | ⛔ `never` and `atEnd` cannot combine | ✅ yes — refused before the run |

| ⭐⭐ the habits that found them, worth copying | |
|---|---|
| ⭐⭐⭐ **RUN THE SCENARIO WITH THE CAUSE REMOVED** | 📌 ①'s row still failed with **no incendiary in the scenario at all** ⇒ the ROW was broken, not the world. ⛔ Nothing else had told me that in three hours |
| ⭐⭐ **instrument the code rather than reason about it** | 📌 ② was settled by one probe line: `before=3 admitted=1 after=2` — which ALSO exposed a real defect (the crew were being hospitalised) that six green rails had missed |
| ⭐⭐ **a row that passes while its subject cannot move is VACUOUS** | 📌 *"he ends near where he started"* passed because he never moved; *"he leaves the scene"* passed with no hospital in the scenario | 
| ⭐ **pick an observable that SURVIVES the thing you are testing** | ⭐ the carrier's `PassengerBuffer.Count`, not the man who is destroyed |

### ⛔⛔ `2026-12-30` — **A FIFTH TRAP, AND THE ONLY ONE THAT FAILS RATHER THAN PASSES: a TRANSIENT component is invisible**

| | |
|---|---|
| ⛔ **the row** | `{"on":"field","who":…,"path":"LinkTraversal.To.X","op":"<","value":240}` — **accepted by the gate**, then **always red**, while a live probe at the same instant reads `To = [234, 989.2, 0.85]`, which satisfies it |
| 🔒 **the cause** | `field` does not resolve a path into a component that exists only briefly (a crossing lives ~3 s). ⛔ And `ScenarioVerification.cs` mentions `LinkTraversal` **nowhere** — ⚠ the `route` cue reports a planned path's LENGTH, not an off-mesh crossing |
| ⚠ **why it is the worst shape** | the other four traps here were false PASSES, which hide a defect. ⭐ This one is a **false FAIL**, which MANUFACTURES one — the next reader chases a green simulation |
| ⭐⭐ **the cost, measured** | `pc-side-climb` stayed **4 / 4** across **five different boarding behaviours**, four of which changed nothing ⇒ 🔒 **four scenario runs, zero signal.** ⭐ A rail on the two constants settled the same question in **one second** |
| ⭐ **the habit** | ⛔ before using a cue on a component, check it is one the verifier can SEE — ⭐ and for anything transient, prefer a RAIL |
## ⚠⚠ A BACKGROUNDED SUITE THAT DIES ON A BUILD ERROR LOOKS EXACTLY LIKE ONE THAT PASSED *(drone, `2026-12-30`)*

📌 **Measured, and I reported the wrong thing from it before catching it.** `scripts/scenario-regression.sh --smoke` was backgrounded; it exited after
**45 s** with **exit code 0** because the BUILD failed (`TrenchAlert` referenced but not yet defined — a merge had brought the callers ahead of the file).
⛔ No scenario ran. ⚠ **Every signal a reader normally trusts was innocent:** the task reported *completed, exit code 0*; `artifacts/scenario-regression/`
held a fresh `summary.json`; and that summary said **`pass 5 of 5`** — ⛔ **from the PREVIOUS run**, because the newest directory by mtime was not the smoke's.

| ⭐ the checkable habit | |
|---|---|
| ⭐⭐⭐ **read the scenario COUNT, not the exit code** | smoke is **76**; a tier that reports 1 or 5 did not run. 📐 The count is what exposed this |
| ⭐⭐ **a suite that finishes far too fast is a build failure until proved otherwise** | ~45 s for a tier whose honest wall time is ~50 min. ⭐ `grep -c "Error(s)"` the output before reading any tally |
| ⚠ **do not take `summary.json` from the newest directory** | a dead run writes none, so the newest is an EARLIER run's — name the directory, or match the count you expect |
| ⭐ **after merging another lane, BUILD before launching a long suite** | this is the third stale-binary trap's sibling: there the dependency graph was stale, here the CODE was half-merged — the callers arrived before the file |



## ⭐⭐ `crossing` — **a cue that sees a LINK TRAVERSAL happen** *(ship, `2026-12-30`, `CE-13366`, coordinator steer)*

⭐ Boarding, a ladder, a shore link, a lift and the boat-side climb all cross by **`LinkTraversal`**, and until this cue **nothing in the grammar could see one**.

```json
{ "name": "he crosses the side", "on": "crossing", "who": "Swimmer Low", "is": "OverSide" }
{ "name": "someone goes up the ladder near the window", "on": "crossing", "who": "*Rifleman", "is": "Ladder", "point": [120, 300], "m": 3 }
```

| key | |
|---|---|
| `who` | the units, as every cue |
| `is` | the `TraversalKind` by name — `OverSide`, `Ladder`, `Climb`, `Door`, `Jump`, `Fly`, `Walk` (case-insensitive). Omit for any |
| `point` + `m` | ⭐ **either END** of the crossing within `m` (default 2 m). ⚠ The grammar has ONE point per cue and `to` is already a NAME elsewhere, so a row says *"he crossed near HERE"* — ⛔ it cannot pin both ends at once |

| ⛔ why it is LATCHED, and it matters | |
|---|---|
| ⭐⭐⭐ **a crossing is TRANSIENT (~3 s)** | the cue records every one **the tick it appears** and keeps it, so a row can ask about one long finished. ⭐ It is therefore true EVER AFTER — ⛔ it is not a "is he crossing now?" cue |
| 📌 **the trap it replaces** | a `field` row on `LinkTraversal.To.X` is accepted by the gate and then **ALWAYS RED** — a false FAIL, because the component is usually absent when the row is judged (§26's fifth trap) |
| ⚠ **keyed by NETWORK id** | 📌 measured: keying the latch by `Entity.Index` made it unfindable (`UnitsNamed` yields network ids, resolved with `new EntityRef(id).Resolve(world)`) and every row a silent false FAIL |

⭐ **Red-proved** on `pc-side-climb`: `is: OverSide` ⇒ 1/1 PASS at t 7 s · `is: Ladder` ⇒ 0/1 FAIL.
