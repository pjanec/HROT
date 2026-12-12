<!--STATUS
state: LIVE
build-state: DESIGN — the feature-test catalogue for the training designs, written BEFORE they are built (R-4277: a feature works only when its scenarios pass); not built
updated: 2026-11-29 (§4.5 the cabin's gunner seat OPERATES the built laser designator, not the gun control unit; tr-cabin-only-gunner-lases, tr-cabin-ltd-slew, tr-cabin-ltd-marks replace the gun rows, 60 scenarios now, R-4302) · 2026-11-29 (first draft: 59 feature scenarios + 12 service rails across management, check-in / out, sites and spawn, devices with params, episodes and their evaluation, the two-position cabin; the grammar extensions they need; the gaps they expose)
current-answer: §4 the catalogue (one table per feature) · §3 the grammar extensions · §6 the gaps
stale-below: nothing
known-rot: none
known-conflict: none
related-designs:
  - PLAN_Training_Build.md — the BUILD PLAN: 9 stages, items CE-4716…CE-4755, each done when the scenarios / rails here that it names pass
  - DESIGN_Trainee_Training_And_Assessment.md — OWNS the management decisions (plans, unlocks, the rehearsal gate, proficiency, the recommender, the checkpoint-navigation plan N-1…N-4) that §4.1 tests
  - DESIGN_Training_Data_And_Rules.md — OWNS the formats, the rules, the API, the debug routes (D-1), the training grammar proposal (D-2), the clock (D-3), the three test layers (D-4) and the episode / id model (§15–§18) that §4.4 tests
  - DESIGN_Training_Stations_And_Equipment.md — OWNS check-in / out, stations.json, replicas.json, spawn points vs sites, outfitting, device params and cabins (§1–§19) that §4.2, §4.3 and §4.5 test
  - DESIGN_Marksmanship_Training.md — OWNS marksmanship; ⛔ its internals are OUT OF SCOPE here (only the generic machinery it shares is tested)
  - ../../DESIGN_Scenario_Regression.md — OWNS checks.json and the runner; §3 here asks it for the training / episode / replica / multi-station extensions
  - ../devices/DESIGN_Simulated_Devices.md — OWNS devices, the panel IO, the view-source mechanism (§3v) and the laser target designator (§3.13d S5c, BUILT) the cabin tests reuse
  - ../mgmt-1/DESIGN.md — OWNS episodes (§10 Stories) whose lifecycle §4.4 tests
-->

# DESIGN — the training FEATURE SCENARIOS: what proves each designed feature works *(🔒 user, `2026-11-29`)*

> 🔒 **User:** *"lets define feature test scenarios / test cases with success conditions covering the features we have designed (not the marksmanship
> implementation details — but the other things like training management, episodes, training site concept. Trainee check-in, check-out concept. Devices
> assignment to trainee devices with parameters. Evaluation of episodes, vehicle with a physical cabin and 2 devices, one for manual driving and the other for
> gunner operating the weapon system and sharing one view bound to the vehicle."*

⭐ The rule this serves (CLAUDE.md, R-4277): **a feature is done only when its scenarios pass**. Each scenario states its expectation twice:
- the `description` (*What* · *Judge* · *Fail*) for people;
- the `checks.json` `expect` rows for the machine.

⭐ Every success condition below is written as an expect row in the BUILT grammar (`DESIGN_Scenario_Regression.md` §3), or in an extension named in §3.

## 1. INVENTORY — what the tests stand on *(measured `2026-11-29`)*

**Queries run:**
- **`search_graph`:**
  - `.*(DriveControl|ManualDrive|DriverControl).*` returned 4 classes: `ManualDrive` and its NED descriptor / translators. No driver device exists.
  - `.*(GunControl|Turret|…).*` returned `TurretDto` / `TurretSuiteDto` only. The control unit is DESIGN only (devices §3.13f).
- **Corpus and code sweeps:**
  - the scenario grammar (`ScenarioChecks.cs`);
  - the device framework (`DeviceTickSystem`, `DevicePanelIoBinding`, `VirtualPanelAdapter`, `ScriptedStation`, `PossessionMode.Operated`);
  - the 17 `scenarios/demos/devices/dv-*` precedents.
- ⚠ Coverage could not be checked (`check_index_coverage` is not in the CLI).

| the tests stand on | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| a scenario is judged by `field` / `near` / `close` / `hud` rows in sim-time windows (`after` / `before` / `atEnd` / `never` / `for`) | ✅ `ScenarioChecks.cs:258-435` | ✅ Scenario Regression §3 |
| a scripted trainee can possess, walk, use, view, press and aim — **station 1 only** | ✅ `ScriptedStation.cs:29`; ⛔ no other station | ⚠ §3:235 leaves station 2+ to SD-C |
| a field row can read a device's memory (`memory: "RangefinderState", field: "LastRange"`) and `PossessedBy.Mode == "Operated"` | ✅ `dv-vehicle-station/checks.json` | devices §5a |
| the training `do` and expect rows | ⛔ not built | ✅ proposed: data-and-rules D-2, TDR-15 |
| the cluster tier runs `--mode all` over HTTP, with no station actions | ✅ `ClusterVerifyRunner.cs:12-17` | ✅ Scenario Regression §11.2 |
| the proven solution for this problem class | — | ⭐ acceptance tests written as executable specifications (Given / When / Then) against a real system with a fake clock and fake hardware. **Adopted as built here:** the scenario is the Given, `do` is the When, `expect` is the Then. The fake clock (D-3) and fake replicas (§3) are the two doubles the domain needs: the cool-down spans days and the hardware is absent in CI |

## 2. How a training scenario runs

```mermaid
graph TD
  SR[scripts/scenario-regression.sh] --> ED[editor, headless, --verify]
  ED --> SC[ScenarioChecks — do / expect]
  ED --> TS[TrainingService, EMBEDDED<br/>seeded store · test clock D-3]
  SC -->|training do: login · checkIn · choose · start · checkOut| TS
  SC -->|episode do: start · stop| EP[episode handler]
  SC -->|station 1..N do: possess · control · view| ST[ScriptedStation × N  NEW]
  SC -->|replica do: press · axis · drop| FR[FakeReplica — DeviceInputSource.Replica  NEW]
  FR --> DV[the trainee's devices]
  ST --> DV
  TS -->|deploy request| DS[DeployProcessorSystem — outfits · stamps TraineeOf]
  SC -->|expect on: training| TS
  SC -->|expect on: field / view / hud| W[(the world)]
  classDef new fill:#fff3cd,stroke:#c08a00
  class ST,FR new
```

*What the picture shows that prose hid: one headless editor plays the whole chain, service included (the embedded `ITrainingService`), so a scenario can judge the
service's answer and the world's state in the same run. The two yellow boxes are the only harness pieces that do not exist: N scripted stations and a fake replica.
Everything else is the product's own path, so a test that passes has exercised the real check-in → deploy → outfit → evaluate → record chain.*

## 3. The grammar extensions these scenarios need — **asked of `DESIGN_Scenario_Regression.md`**

| # | extension | shape | used by |
|---|---|---|---|
| FS-G1 | ⭐⭐ `training` do-action (D-2, TDR-15) | `{"training": {"login": {"militaryId", "pin"}}}` · `{"choose": "N-1"}` · `"start"` · `"giveUp"` · `"closeDebrief"` · `{"checkIn": {"station", "replicas": […], "params": {…}}}` · `{"checkOut": "<checkIn name>"}` — each `do` may carry `"name"`, so a later row refers to *that* check-in | §4.1–§4.5 |
| FS-G2 | ⭐⭐ `on: "training"` expect cue | `{"on": "training", "path": "lastAttempt.outcome", "op": "==", "value": "Go"}`. Paths: `lastAttempt.*` · `attempt(<name>).*` · `step(<id>).unlocked` · `step(<id>).proficiency` · `recommended` · `refusal.code` · `checkIn(<name>).state` · `replica(<id>).heldBy` | all |
| FS-G3 | ⭐ `clock` do-action (D-3) | `{"clock": {"advance": "P1D"}}` — moves the SERVICE clock only; sim time is untouched | §4.1 |
| FS-G4 | ⭐ `episode` do-action (TDR-15) | `{"episode": {"start": {"macro", "site", "args"}}}` · `{"episode": {"stop": "<name>", "keep": false}}` | §4.4 |
| FS-G5 | ⭐⭐ **stations 2…N** | `ScriptedStation` per station id; `possess` / `control` / `view` / `body` take `station: n`. ⭐ Editor tier only, as station 1 is today | §4.4, §4.5 |
| FS-G6 | ⭐⭐ **fake replica** | `{"replica": {"id": "R-0417", "press": "Trigger"}}` · `{"axis": {"Throttle": 0.6}, "for": 3}` · `{"drop": true}` (the feed stops) — events enter as `DeviceInputSource.Replica`, never as Virtual, so the binding and its priority are tested | §4.3, §4.5 |
| FS-G7 | ⭐ `on: "view"` expect cue | `{"on": "view", "station": 2, "display": "shared", "source": "vehicleSeat:Commander/hatch"}` and `yawDeg` against an entity's heading | §4.5 |
| FS-G8 | ⭐ `who` by role | `"who": "trainee:<checkIn name>"` (his man), ~~`"device:<checkIn name>/<seat>"`~~ ⛔ SUPERSEDED by LV-3 (`DESIGN_Scenario_Regression.md`): ✅ BUILT as `"trainee:<checkIn name>/device:<n>"` (the n-th device of the check-in, 1-based, from the deploy answer), `"cabin:<cabin id>"` (the vehicle — ✅ BUILT backend 2026-11-30: found by `CabinOf`, `tr-cabin-checkout-one` / `-last-out`) — the trainee's man has no authored name | all |

⛔ **Never a tolerant check:** FS-G2 reads the service through `ITrainingService`, the same call the station uses, and never the files on disk (user: *"all
data access needs to go via API"*).

## 4. The catalogue

⭐ Home folder: `scenarios/demos/training/` (judged in the editor tier). Each row is one scenario: its `do` (the When) and its expect rows (the Then). ⭐ Every
scenario's success = **every row holds**. A `Fail:` line names the most likely way it breaks. ⭐ Terrain: test-town (the checkpoint plan's), a flat range
for the lanes, and the existing vehicle test area for the cabin.

### 4.1 Training management — the checkpoint-navigation plan *(trainee design §26, T-109 – T-111; data-and-rules §5, §13, §14)*

| scenario | do | expect — all must hold |
|---|---|---|
| **tr-nav-go** | login seeded `dev-trainee-1` · choose N-1 · start · walk the 3 checkpoints fast · closeDebrief | ① `lastAttempt.outcome == "Go"` ② `lastAttempt.indicators.checkpointsReached == 3` ③ `step(N-2).unlocked == true` ④ `recommended == "N-2"` ⑤ the debrief shows (`hud` cue `debrief.verdict` = GO) before closeDebrief |
| **tr-nav-nogo-cooldown** | after tr-nav-go's state (seed `n2-open`): choose N-2 · walk too slowly · closeDebrief · choose N-2 again | ① `lastAttempt.outcome == "NoGo"` and the failing indicator is `timeLimit` ② the second choose is REFUSED: `refusal.code == "RehearsalCoolDown"`, and `refusal.nextOpensUtc` is 24 h after the attempt ③ no run starts (`never` a spawned trainee after the refusal) |
| **tr-nav-retraining-gate** | seed `n2-failed` · clock +25 h · choose N-2 · run N-1 once · choose N-2 · run N-1 again · choose N-2 | ① refused after the clock alone: `refusal.code == "RehearsalRetraining"`, `retrainingLeft == 2` ② refused after one re-run, `retrainingLeft == 1` ③ accepted after two |
| **tr-nav-level-unlock** | seed `n2-open` · run N-2 fast | ① `lastAttempt.outcome == "Go"` ② level 1 *Basic* held ③ `step(N-3).unlocked` ④ N-4 still locked |
| **tr-nav-forbidden-area** | seed `l1-held` · run N-3, crossing the forbidden area once | ① `lastAttempt.outcome == "NoGo"` ② the failing indicator names the area objective ③ all 5 checkpoints reached (it fails on the area, not the route) |
| **tr-nav-guided** | seed plan policy `guided` · choose N-3 while N-1 is recommended | ① refused: `refusal.code == "Guided"`, `recommended == "N-1"` ② choose N-1 accepted |
| **tr-nav-proficiency-fade** | seed `l1-held` · clock +60 days | ① `step(N-1).proficiency` drops below the *ready* band (0.8) ② `recommended == "N-1"` (weakest-skill policy) |
| **tr-nav-give-up** | start N-1 · walk 1 checkpoint · giveUp | ① `lastAttempt.outcome == "GaveUp"` ② the trainee's man is despawned ③ `step(N-2).unlocked == false` |
| **tr-nav-spool** | the service is made unreachable (`training do: {"offline": true}`) before the run ends · back online 10 s later | ① the attempt is not lost: `lastAttempt` appears after reconnect ② exactly ONE attempt for the run (the `runKey` dedup, data-and-rules §11) |
| **tr-nav-hud** | run N-1 | ① `hud` cue `hud.own-evaluation` shows *next checkpoint* and *time left* while running ② both clear at the end |
| **tr-plan-publish** *(CE-3567, training §50)* | `instructor` rows (dev-admin): saveDraft adding N-5 with a MISSING scenario · publish · (dev-instructor) saveDraft · station: bind, log in, choose N-1 · saveDraft the corrected N-5 · publish · (dev-instructor) releaseStep N-2 · start | ① the bad draft saves (`instructor(…).result == "ok"`) and `plan(nav-basic).errors == 1` ② an instructor may not save: `notAllowed` ③ publish of the bad draft: `invalidInput`, `plan(nav-basic).version` still 1, `step(N-5).state` null ④ the corrected draft publishes: `ok`, version 2, errors 0, N-5 `open` in the offer ⑤ the release opens N-2 (locked before) ⑥ the start of N-1 chosen before the publish is refused: `flow(1).refusal.code == "scenarioChanged"` |

### 4.2 Check-in, check-out, sites and spawn points *(stations §4–§7, §10, §19 TST-1 / 2 / 6 / 7 / 8 / 15)*

| scenario | do | expect — all must hold |
|---|---|---|
| **tr-checkin-spawn** | checkIn `ci` at lane-1's station (one replica) | ① his man exists at lane-1's POINT spawn point (`near` 0.1 m, heading ±1°) ② `TraineeOf.TraineeKey` = the trainee, `TraineeOf.Site` = lane-1 ③ `checkIn(ci).state == "Playing"` ④ man and device answered in ONE status (both net ids present at the same tick) |
| **tr-checkin-two-sites** | checkIn A at lane-1, B at lane-2 | ① each man at his own lane's point ② neither refused (`SpawnTaken` never) — two lanes do not refuse each other (TST-1) |
| **tr-checkin-point-taken** | checkIn A at lane-1 · checkIn B to the same point | ① B refused `SpawnTaken`, the reason names A ② A unaffected (still Playing) — a refusal hits only that trainee (E-35) |
| **tr-checkin-replica-busy** | checkIn A with R-0417 · checkIn B with R-0417 | ① B refused `ReplicaBusy` ② `replica(R-0417).heldBy == A` |
| **tr-checkin-replica-inactive** | checkIn with a replica marked `active: false` | ① refused `ReplicaInactive` ② no man spawned (`never`) |
| **tr-checkin-unseen-replica** | the station has a tracker hub that does not see R-0417 | ① refused `ReplicaNotSeen` (E-28) |
| **tr-checkin-no-kit** | checkIn a replica whose weapon mount no role kit carries | ① refused `NoMatchingKit`, the reason names the role and the mount (TST-12, E-38) |
| **tr-checkin-unauthenticated** | a deploy request carrying `Trainee` with no open check-in (sent raw over the debug route) | ① refused `NoCheckIn` ② no man (TST-8) |
| **tr-checkin-retry** | the same deploy request sent twice (same station, same `RequestId`) | ① exactly one man with this `TraineeOf` ② the second answer repeats the first (TST-7) |
| **tr-checkout-despawn** | checkIn · run 5 s · checkOut | ① his man and every device made for him are gone within 1 s *(✅ as built, backend 2026-11-30: within 4 SIM s — the station learns of the check-out by polling the service each WALL second, `TrainingFlow.CheckStillOpen`, and a headless run is ~2.4× real time; the devices half is held by `GameplayDeployServerTests` — no cue reaches "any entity bound to a replica")* ② `replica(R-0417).heldBy == null` ③ his open attempt closed `Aborted`, reason `checkedOut` |
| **tr-game-leave-unchanged** *(control)* | a game player (no Trainee) joins and leaves | ① his man is RELEASED to the AI, not despawned — today's behaviour kept (TST-6) |
| **tr-station-lost** | checkIn · the station's node departs (debug route) | ① the server closes his attempt `Aborted`, reason `stationLost` ② man and devices despawned ③ the replica is freed only after the server's report (`heldBy` stays set until then) (TST-15) |
| **tr-checkin-authored-role** | a scenario with authored `DeployRole` entities and one implicit role | ① the authored role's kit is applied ② a request for a kit on the implicit role is refused `NoSuchKit` (TST-2, `DeployProcessorSystem.cs:242`) |

### 4.3 Devices assigned to the trainee, with parameters *(stations §8, §14–§16, §19 TST-3 / 5 / 13 / 14 / 16)* — uses BUILT device types (binoculars 641, rangefinder 640)

| scenario | do | expect — all must hold |
|---|---|---|
| **tr-device-equip-at-spawn** | checkIn with replicas for a rangefinder and binoculars | ① both devices in HIS kit (seats per the kit), present in the same status as the man ② each carries `ReplicaOf` with its replica id ③ `never` an undo-journal entry for them (EquipAtSpawn is not an edit) |
| **tr-device-params-layers** | ⛔ ~~the scenario's preset 7× (per type)~~ — SUPERSEDED by the user 2026-11-30 (per concrete device; the check-in on top). ✅ AS BUILT: one check-in with B-V01 (no params), B-V02 (its replica's own 10×), B-V03 (replica 10×, the check-in's `{"zoom": 5}`); a placed Observer's binoculars with their own `"DeviceParams": {"zoom": 5}` | ① B-V01 at the type default 7× ② B-V02 at its replica's 10× ③ B-V03 at the check-in's 5× (over its replica) ④ the placed binoculars at their own 5× — judged by `DevicePose.FovDegrees` (50 / magnification) |
| **tr-device-params-typo** | checkIn `params: {"zooom": 10}` | ① refused `InvalidParams`, the reason names `zooom` ② no man spawned (strict validation, TST-14) |
| **tr-device-params-range** | checkIn `params: {"zoom": 99}` (outside the type's values) | ① refused `InvalidParams`, the reason names the allowed values |
| **tr-device-replica-input** | checkIn · FakeReplica R-0417 presses RANGE while aimed at a marker 450 m | ① the device's `LastRange` ≈ 450 m (±3 m) ② `DeviceInputBinding.ReplicaId == "R-0417"`, source `Replica` (TST-16) ③ a Virtual press on the same element in the same tick loses to the replica (priority) |
| **tr-device-replica-drop** | the replica feed drops for 5 s | ① the device HUD shows *no signal* within 2 s (`DeviceInputMerge.SignalSeconds`) ② the service records `ReplicaLost` for R-0417 ③ the feed returns ⇒ *no signal* clears |
| **tr-device-linked-pair** | checkIn the rangefinder and binoculars as a linked pair · RANGE · SEND | ① the binoculars hold the marker's point (±2 m) one tick after SEND (as `dv-linked-target`, now through a check-in rather than an authored kit) |
| **tr-device-magazine** *(the D-200 read)* | the replica reports magazine 0 | ① HIS man's weapon reloads (the `Magazine` rule) ② `never` a write to the weapon by the device (the weapon's version unchanged by the device's tick) |

### 4.4 Episodes, training sites and episode evaluation *(data-and-rules §15–§18 TDR-1 – TDR-15; mgmt-1 §10)*

> ⭐ **As built (CE-4746, `2026-12-01`; data-and-rules §46):** `tr-episode-parallel` is a RUN CONFIGURATION, not a folder (`HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1 scripts/scenario-regression.sh <scenario>`, plus `stepped-hash.py --verify <scenario> --threads 1,1` then `1,4,8`). `tr-episode-seek` opts into the review with `"review": {"at": s}` once its content exists (B-7, not built). The stepped-hash `1,1` is not repeatable today (`TraineeOf.CheckIn` is a random id), so `1,4,8` waits for CE-4791.

| scenario | do | expect — all must hold |
|---|---|---|
| **tr-episode-scoped** | two lanes · A checked in at lane-1, B at lane-2 · start an episode at lane-1's site | ① A's attempt opens with `run.kind == "episode"`, `runId == "epi-<id>"` ② B has NO attempt for it ③ the episode's entities carry `EpisodeTag`; B's man does not |
| **tr-episode-verdict-per-trainee** | two trainees at one site, one episode · A completes the course, B does not | ① A `Go`, B `NoGo` — each from HIS member root ② `EpisodeResult.Outcome == "Completed"` (the course's), stored on the run, never as either verdict (TDR-3) |
| **tr-episode-macro-tag** | an episode macro inserts an instance 10 s in | ① every entity it creates carries the episode's `EpisodeTag` from its first tick (TDR-2) ② the episode recording holds them |
| **tr-episode-late-join** | the course has 3 steps · B checks in after step 1 ended | ① B's step 1 is `NotObserved` (neither pass nor fail) ② steps 2 and 3 are judged as usual ③ his verdict is computed from steps 2–3 ④ the debrief shows step 1 as *not observed* (TDR-10) |
| **tr-episode-stop-two-step** | stop the episode with `keep: false` | ① close first: every attempt reported, `EvaluationClose.State == "Closed"` ② then despawn: the instance's entities gone, and NOT before ① (`after` the close row) |
| **tr-episode-keep** | stop with `keep: true` | ① closed as above ② the entities remain |
| **tr-episode-per-instance-close** | two episode instances at two sites · close one | ① only that instance's `EvaluationClose` set ② the other's attempts still open (TDR-4) |
| **tr-exercise-end** | two open instances · EndExercise | ① both instances closed ② every open attempt `Aborted`, reason `exerciseEnded` (TDR-9) |
| **tr-episode-death-fail** ✅ built `2026-12-01` (CE-4745) | course `onDeath: fail` · his man is killed | ① his attempt `NoGo`, reason `died` ② the other trainee's attempt continues |
| **tr-episode-death-continue** ✅ built `2026-12-01` (CE-4745) | course `onDeath: continue` · killed · respawn on the same check-in | ① the same attempt id stays open ② the new man carries `TraineeOf` for him (stamped by the server) ③ the dead man no longer counts (TDR-11) |
| **tr-episode-recheckin** ✅ built `2026-12-01` (CE-4745) | checkOut · checkIn again during the episode | ① a NEW attempt id ② the first closed `Aborted` |
| **tr-episode-seek** | run 20 s · seek back to 10 s · resume | ① no duplicate attempt (`StartAttempt` idempotent) ② the trainee index matches `TraineeOf` after the seek (TDR-12) |
| **tr-run-ids** | a scenario run and an episode run on the same host | ① `scn-<load>` and `epi-<id>` run ids ② each `runKey` ends `@<role>` ③ two trainees in one run share the `runId` and have distinct attempt ids minted by their stations (TDR-1) |
| **tr-episode-parallel** | tr-episode-verdict-per-trainee under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1` | ① same verdicts ② no undeclared read (TDR-13, the parallel rule) |

### 4.5 The two-position CABIN — a driver device and a designator device, one shared view *(stations §17, §19 TST-9 / 10 / 11, §20; devices §3v, §3.13d S5c)*

⭐ The test vehicle: an existing crewed vehicle type with a driver seat, a gunner seat and a device station that STARTS WITH the laser designator (TKB 643) OPERATED from the gunner seat (`OperatedBy`) — the observer HMMWV's rangefinder shape, no turret weapon. A driver-station device (`DriveControl`: Throttle, Steer, Brake, Gear) and the designator sit in its device stations. Stations 1 and 2 are the cabin's two positions (FS-G5); the hardware is two fake replicas (FS-G6), the second one the gunner's handles (Traverse, Elevation, and the designator's four buttons POWER · LASE · CODE · RANGE). A target marker stands 400 m ahead of the vehicle's start. 🔒 User (R-4302): the cabin uses no gun device.

| scenario | do | expect — all must hold |
|---|---|---|
| **tr-cabin-checkin** | checkIn driver (station 1) · checkIn gunner (station 2), same cabin | ① exactly ONE vehicle with `CabinOf.Cabin == "cabin-1"` ② both men seated (`IsEmbarkedTag.Seat` = driver / gunner seat) ③ the drive device is `PossessedBy.Mode == "Operated"` by station 1 and the designator by station 2 ④ **neither man is possessed as a body** (`never` `PossessedBy.Mode == "Fps"` or `"Riding"` on them) |
| **tr-cabin-second-finds-vehicle** | the gunner checks in 30 s after the driver | ① still one vehicle (found by `CabinOf`) ② the gunner's man embarks in the gunner seat of THAT vehicle |
| **tr-cabin-drive** | FakeReplica wheel: Throttle 0.6 for 5 s · Steer 0.5 for 3 s · Brake 1.0 | ① the vehicle moves forward > 10 m while throttled ② its heading changes by > 20° while steered ③ it stops (speed < 0.2 m/s) within 4 s of the brake *(✅ as built, backend 2026-11-30: ① judged as > 10 m from the spawn point; ② the heading delta has no cue yet; ③ as `still` under 0.5 m over 2 s after the brake. The driver's station holds no body — DESIGN_Scenario_Regression §16; ⚠ a fresh driver device's engine RUNS, ENGINE toggles it off)* |
| **tr-cabin-reverse** | Gear R · Throttle 0.4 for 4 s | ① the vehicle moves backward (body-frame velocity < 0) *(✅ as built: "backward" judged as > 13 m from a point 10 m ahead of the spawn — GEAR stepped once = R)* |
| **tr-cabin-only-driver-drives** | the gunner station sends movement keys | ① the vehicle does not move (`still` cue) |
| **tr-cabin-only-gunner-lases** | the driver station presses every key of its panel · then the designator: POWER · LASE | ① the designator's `memory` Phase stays OFF after the driver's presses ② Phase STANDBY after the gunner's POWER, LASING after his LASE |
| **tr-cabin-driver-alone** *(the user's distinction)* | only the driver is checked in · he presses every key | ① the vehicle drives ② **the designator stays OFF and its look does not move** — the driver cannot operate another position's device ③ the gunner position reads *unmanned* *(✅ as built: ② read on `cabin:cabin-1/station:7`, the designator in the cabin vehicle's station 7; ③ "unmanned" has no cue yet)* |
| **tr-cabin-fps-contrast** *(control)* | the same vehicle in a game scenario, possessed by one player | ① the player drives it as today's game does — `Fps` on the vehicle itself (⛔ ~~`Riding`~~: Riding is a possessed MAN inside a vehicle; corrected to backend's measurement, user `2026-11-30`) ② no `CabinOf` on the vehicle *(✅ as built, backend 2026-11-30: ⚠ measured — `do: possess` on a vehicle is `Fps` ON THE VEHICLE, not `Riding` (a possessed man inside); a `body` walk drives it; judged Fps + moves + never `CabinOf`)* |
| **tr-cabin-ltd-slew** | the gunner's handles: Traverse right for 2 s · then still while the driver turns the vehicle 90° | ① the designator's look yaw relative to the hull changes while traversed ② the hull heading does not ③ handles still ⇒ the designator turns WITH the hull (its look is relative to its mount) *(✅ as built, backend 2026-11-30: ① the gunner's station AIMS 90° right ⇒ > 45° in the MOUNT frame (the `heading` cue); ② the hull < 2°; ⚠ ③ not judged — a scripted station sends a WORLD look, which holds its aim as the hull turns; the handles' rates (`HandlesLookAdapter`) need a scenario row)* |
| **tr-cabin-ltd-marks** | the gunner traverses onto the marker · POWER · LASE for 5 s | ① `memory` Designating = 1 while lasing ② the designator's RANGE within 2 m of the marker's distance (as `dv-ltd-procedure`) ③ the gunner's HUD shows LASING (panel 17) |
| **tr-cabin-shared-view** | both stations bind the cabin's shared display | ① both stations' shared display has source `vehicleSeat:Commander/hatch` (FS-G7) ② when the vehicle turns 90°, the shared view's yaw follows the hull within 1° ③ a designator slew does NOT move the shared view |
| **tr-cabin-own-monitor** | the gunner's own monitor shows his device view | ① its source is the designator's sight (`LASER DESIGNATOR`, the built view source) ② it follows the designator's look, not the hull |
| **tr-cabin-checkout-one** | the driver checks out, the gunner stays | ① the vehicle stays ② the driver's man despawns ③ the drive device is no longer operated and the vehicle coasts to a stop (no input) |
| **tr-cabin-last-out** | the gunner checks out after the driver | ① the vehicle despawns with his man (TST-6, E-53) |
| **tr-cabin-replay** | record tr-cabin-drive · replay it | ① the vehicle's path replays within 0.01 m ② the shared view replays the same yaw (the eyepoint is derived from the recorded hull pose) |

## 5. Service rails — where a scenario is the wrong tool *(data-and-rules D-4, layer 1)*

⭐ These are cheap, sub-second unit rails in the service's own test project, never scenarios, because nothing in the world is involved.

| rail | success condition |
|---|---|
| `UnlockGrammar_*` | each unlock form (`always`, `levelHeld`, `stepPassed`, `proficiency`, `partComplete`, `released`, `allOf` / `anyOf`) evaluates as specified on fixtures, incl. nested `allOf(anyOf)` |
| `Proficiency_Ewma` | α 0.3: after Go, NoGo, Go from 0 the value matches the formula to 1e-9 |
| `Proficiency_Fade` | the time fade at +0 / +30 / +60 days matches the formula; *ready* ≥ 0.8, *nearly* ≥ 0.6 bands exact at the boundary |
| `Rehearsal_Gate` | cool-down and re-training counts across clock edges (23:59 h refused, 24:00 h needs re-training) |
| `Recommender_Policies` | `weakest-skill` and `in-order` pick per fixture; ties break by plan order |
| `Plan_Versioning` | a plan edited after attempts keeps old attempts on their version; a stale write is refused |
| `Pin_Never_Readable` | the store holds a hash only; a scan of every file finds no PIN |
| `Deleted_Trainee` | a deleted trainee cannot log in or check in, and his attempts remain readable to an instructor |
| `CheckIn_Lifecycle` | Open → Playing → CheckedOut and Open → Refused; an illegal transition refused |
| `Replica_Holding` | one holder at a time; freed on check-out or on the server's departure report only |
| `Spool_ExactlyOnce` | an attempt delivered twice (same `runKey` + attempt id) is stored once |
| `Formats_Invariant` | every stored number round-trips under `cs-CZ` (invariant culture) |

## 6. Gaps the catalogue exposes

| # | gap | blocks | owner |
|---|---|---|---|
| FS-1 | ⭐⭐ the scripted stations stop at station 1 | §4.4 two-trainee rows, all of §4.5 | Scenario Regression (FS-G5), editor tier first |
| FS-2 | ⭐⭐ no fake replica source | §4.3 replica rows, §4.5 | devices (FS-G6) |
| FS-3 | ⭐ a trainee's man has no authored name, so a row cannot name him | every row | FS-G8 |
| FS-4 | ⭐ the driver device (`DriveControl` + Brake / Gear in `ManualDrive`) is DESIGN only | §4.5 drive rows | devices / stations TST-10 |
| FS-5 | ⭐ the designator is BUILT (S5c); what is new is MOUNTING it in the cabin vehicle's crew station (`StartWith` + `OperatedBy`) and the handles adapter (rates → the device's look) | §4.5 gunner rows | training stage 8, CE-4749 |
| FS-6 | ⭐ the vehicle-eyepoint view source and the `view` cue | tr-cabin-shared-view | devices §3v (D-66) + FS-G7 |
| FS-7 | ⚠ `GaveUp` and `NotObserved` outcomes are named in rows but their store values need confirming against data-and-rules §4.5 when built | tr-nav-give-up, tr-episode-late-join | data-and-rules |
| FS-8 | ⚠ the cluster tier has no station actions, so this catalogue judges in the EDITOR tier only; a cluster run of §4.4 / §4.5 waits for SD-C | replication of TraineeOf / CabinOf / EvaluationClose (TDR-8) | Scenario Regression §11 |

⭐ **Build order the gaps imply:**
1. FS-G1/2/3/8 make §4.1 and most of §4.2 runnable on the slice TR-S2 already plans.
2. FS-G4 adds §4.4's single-trainee rows.
3. FS-G5/6 unlock the multi-trainee rows and the cabin.
4. The cabin rows go green last, with SD-S4c and the driver device.
