<!--STATUS
state: LIVE
build-state: PLAN — the training designs broken into stages and tracked items; nothing built
updated: 2026-12-01 (the rifle device dispatched to backend, R-4307: CE-4783…CE-4785; CE-4738 follows CE-4785) · 2026-11-29 (stage 4 also waits on backend's H-3 — the dashed edge in §1) · 2026-11-29 (lanes: stages 5, 6, 8 → backend ([handoff](../../blueprints/batches/HANDOFF_Coordinator_To_Backend_Training_Spawn_Devices_Cabin.md)); the rest coordinator, CE-4754/4755 ui; CE-4738 held — the rifle device it reads is not built) · 2026-11-29 (stage 8: the cabin's gunner seat OPERATES the built LASER TARGET DESIGNATOR, not the gun control unit — CE-4749 rewritten, R-4302) · 2026-11-29 (first draft: 9 stages, 40 items CE-4716…CE-4755, each with its success conditions)
current-answer: §2 the stages and items · §1 the stage graph
stale-below: nothing
known-rot: none
known-conflict: none
related-designs:
  - DESIGN_Training_Feature_Scenarios.md — OWNS the scenarios and rails every success condition here names
  - DESIGN_Trainee_Training_And_Assessment.md — OWNS the slices TR-S2a…TR-S5 (§23); stages 1, 2, 4 and 9 break them down
  - DESIGN_Training_Data_And_Rules.md — OWNS the formats, rules, API and the episode model (§18) that stages 1, 2 and 7 build
  - DESIGN_Training_Stations_And_Equipment.md — OWNS check-in, spawn, devices and the cabin (§19) that stages 5, 6 and 8 build
  - ../../DESIGN_Scenario_Regression.md — OWNS the grammar stage 3 extends
  - ../devices/DESIGN_Simulated_Devices.md — OWNS D-200 (stage 6) and the laser target designator S5c (TKB 643, BUILT) that stage 8 mounts in the cabin vehicle
-->

# PLAN — building the training system: stages and tracked items *(🔒 user, `2026-11-29`)*

> 🔒 **User:** *"break the designs into stages and trackable items please · each with clear success conditions"*

⭐ **Lanes** (user, `2026-11-29`: *"approved"*): **coordinator** — stages 1–4, 7 and the host + web app of 9 · **backend** — stages 5, 6, 8 ([handoff](../../blueprints/batches/HANDOFF_Coordinator_To_Backend_Training_Spawn_Devices_Cabin.md), with the three hand-over points H-1…H-3) · **ui** — CE-4754, CE-4755. ⏸ CE-4738 is held: the rifle device it reads (devices SD-S7) is not built. ⭐ Scope (R-4302, clarified): rifles and magazines are in; ⛔ no guided ammunition in any training item or scenario.

⭐ Every item is a row in [`Blueprint_Issues_Tracker.md`](../../blueprints/Blueprint_Issues_Tracker.md) (coordinator block). ⭐ **An item is DONE only when its
success conditions hold**: the named rails green and the named scenarios passing `scripts/scenario-regression.sh <name>` (R-4277). A green rail set alone
is not done. ⭐ Each item's design is the section its stage cites; an item that changes the design folds the as-built back into it.

## 1. The stages

```mermaid
graph TD
  S1[1 Records and rules] --> S2[2 The service]
  S2 --> S3[3 The test harness]
  S3 --> S4[4 Checkpoint navigation]
  S2 --> S5[5 Check-in, spawn, check-out]
  S3 --> S5
  S5 --> S6[6 Devices with parameters]
  S5 --> S7[7 Episodes and evaluation]
  S6 --> S8[8 The cabin]
  S7 --> S8
  S5 -.H-3: TraineeOf + the trainee spawn (CE-4731 / CE-4732).-> S4
  S2 --> S9[9 Web app and screens]
  S4 --> S9
  S6 --> S10[10 Marksmanship]
  S7 --> S10
```

*What the picture shows that prose hid: two tracks run in parallel after stage 3. Navigation (4) proves the management stack with no hardware and no episodes.
Check-in (5) opens the device, episode and cabin tracks. The cabin comes last because it needs a working check-in and the driver device, which is not built. Its gunner position uses the BUILT laser target designator (R-4302).
Stage 9 can start as soon as the service exists.*

⚠ **Found building stage 2 (`2026-11-29`): stage 4 also waits on backend's H-3** (the dashed edge). CE-4726's flow spawns the trainee through the deploy server with his check-in (CE-4731 / CE-4732), and the navigation verdict is the trainee's member root — `MemberEvaluation` `members: "trainees"` reads `TraineeOf` (data-and-rules §10 G-5b), which CE-4732 creates. ⇒ CE-4725's scenarios, header block and catalogue can be built first; its trainee-scoped evaluation, CE-4726 and CE-4727 follow H-3. Stage 7's CE-4739–CE-4742 need nothing from backend.

## 2. The items


### Stage 1 — Records and rules *(TR-S2a — the service's model and rules, no world)*

| id | lane | size | item | needs | ⭐ success conditions |
|---|---|---|---|---|---|
| **CE-4716** | coordinator | `RW-M` | the training STORE — trainees, plans, attempts, progress events as JSON through the store API (schemaVersion, UTC, invariant culture, PIN as a hash, trainees marked deleted, versioned writes) | — | rails `Pin_Never_Readable`, `Deleted_Trainee`, `Plan_Versioning`, `Formats_Invariant` (under cs-CZ) green; a stale write is refused; no code path outside the store API touches the files |
| **CE-4717** | coordinator | `RW-M` | the RULES ENGINE — the unlock grammar (always, levelHeld, stepPassed, proficiency, partComplete, released, allOf / anyOf) and the recommender policies (weakest-skill, in-order, guided) — design data-and-rules §20 | CE-4716, CE-4718 (its `levelHeld` / `proficiency` clauses call CE-4718's functions) | rails `UnlockGrammar_*` (one per form + a nested allOf(anyOf)) and `Recommender_Policies` (ties break by plan order) green |
| **CE-4718** | coordinator | `RW-L` | PROFICIENCY and the REHEARSAL GATE on an injectable clock — EWMA α 0.3, the time fade, the ready / nearly bands, the 24 h cool-down + 2 re-training runs | CE-4716 | rails `Proficiency_Ewma` (to 1e-9), `Proficiency_Fade` (+0 / +30 / +60 days, band edges exact) and `Rehearsal_Gate` (23:59 h refused, 24:00 h still needs re-training) green |

### Stage 2 — The service *(TR-S2b / TR-S2c — seed, embedded client, attempts)*

| id | lane | size | item | needs | ⭐ success conditions |
|---|---|---|---|---|---|
| **CE-4719** | coordinator | `RW-L` | the TRAINING SEED through `ContentSeed.SeedIntoNas` — the navigation plan, the dev trainees, the areas | CE-4716 | a fresh NAS after start holds the plan, `dev-trainee-1…3` and the areas; a second start keeps every attempt (rail) |
| **CE-4720** | coordinator | `RW-M` | `ITrainingService` + the EMBEDDED client — `Task<Result<T>>` with refusals as values, log-in and lockout, the check-in lifecycle, replica holding | CE-4717, CE-4718, CE-4719 | the contract suite green on the embedded client; rails `CheckIn_Lifecycle`, `Replica_Holding`; a wrong PIN N times locks the trainee out, the refusal names when it lifts |
| **CE-4721** | coordinator | `RW-M` | the ATTEMPT WRITER and the SPOOL — the station flow writes one attempt per participation, held while the service is unreachable, de-duplicated by `runKey` + attempt id | CE-4720 | rail `Spool_ExactlyOnce`; an attempt written offline appears once after reconnect |
| **CE-4722** | coordinator | `RW-S` | the DEBUG ROUTES (D-1) and the TEST CLOCK route (D-3) | CE-4720 | `GET /help` lists the `/training/*` routes; `POST /training/clock` moves the service clock and leaves sim time untouched (rail) |

### Stage 3 — The test harness *(Scenario Regression extensions FS-G1–G5, G8)*

| id | lane | size | item | needs | ⭐ success conditions |
|---|---|---|---|---|---|
| **CE-4723** | coordinator | `RW-M` | ⚠ split (Scenario Regression §13): ✅ part 1 BUILT `8e5ed887e1` (checkIn / checkOut, clock, the `training` cue, `who: trainee:` parsed); the flow rows land with CE-4726, the man's resolution with backend's CE-4732 — the training GRAMMAR — FS-G1 `training` do (login, choose, start, giveUp, closeDebrief, checkIn, checkOut), FS-G2 `on: training` cue, FS-G3 `clock` do, FS-G8 `who` by role (`trainee:` / `device:` / `cabin:`) | CE-4722 | a smoke scenario `tr-harness-smoke` logs in, reads `lastAttempt`, advances the clock and names the trainee's man; each new row kind red-proved by a mutation; Scenario Regression §3 updated to the as-built |
| **CE-4724** | coordinator | `RW-M` | STATIONS 2…N in the editor tier (FS-G5) — one `ScriptedStation` per station id; `possess` / `control` / `view` / `body` take `station: n` | — | a scenario with two scripted stations possesses two units and walks each to its own point (rows per station); the existing station-1 scenarios unchanged |

### Stage 4 — First type: checkpoint navigation *(the whole management stack proven on a type that already runs)*

| id | lane | size | item | needs | ⭐ success conditions |
|---|---|---|---|---|---|
| **CE-4725** | coordinator | `RW-M` | the four NAVIGATION SCENARIOS N-1…N-4 — the training block in the header, the checkpoint objectives, the forbidden area, the evaluation macro (training and rehearsal as separate scenarios); ⭐ the `training` header block in `ScenarioHeaderJson` and the `IStepCatalog` form that reads scenario headers + evaluation macros (data-and-rules §23 SV-7); ⛔ and REMOVES `TrainingHost.UseDevCatalogue()` (the temporary hard-coded nav-basic catalogue, Scenario Regression §13 as-built ②) | CE-4723 | each loads with no validator error; a scripted walk through the checkpoints gives a verdict from the trainee's member root |
| **CE-4726** | coordinator | `RW-M` | the SELF-TRAINING STATION FLOW and the GENERIC DEBRIEF in the editor tier — log in, choose, brief, run, debrief, attempt recorded | CE-4725, CE-4721 | `tr-nav-go` and `tr-nav-give-up` pass (`scripts/scenario-regression.sh`) |
| **CE-4727** | coordinator | `RW-M` | the MANAGEMENT RULES PROVEN END TO END on navigation | CE-4726 | `tr-nav-nogo-cooldown`, `tr-nav-retraining-gate`, `tr-nav-level-unlock`, `tr-nav-forbidden-area`, `tr-nav-guided`, `tr-nav-proficiency-fade`, `tr-nav-spool` pass |

### Stage 5 — Check-in, spawn and check-out *(stations §19 TST-1/2/4–8/15)*

| id | lane | size | item | needs | ⭐ success conditions |
|---|---|---|---|---|---|
| **CE-4728** | backend | `RW-M` | POINT SPAWN POINTS — `SpawnArea` gains Mode (Area · Point), Role and Site (EntityRefs); `SpawnPoints.Pick` exact-point branch; a point's clearance = no man spawned for it still on it | — | a rail picks the exact point and heading; `tr-checkin-two-sites` and `tr-checkin-point-taken` pass; the game's area spawn scenarios unchanged |
| **CE-4729** | backend | `RW-S` | AUTHORED `DeployRole` entities in training scenarios, and the station always sending a resolved spawn point | CE-4728 | `tr-checkin-authored-role` passes (the authored role's kit applied; a kit on an implicit role refused `NoSuchKit`) |
| **CE-4730** | backend | `RW-M` | the CHECK-IN command with `stations.json` and `replicas.json` — loading, validation, the refusals (busy, inactive, not seen) | CE-4720, CE-4723 | load-time validator rails on both files; `tr-checkin-replica-busy`, `tr-checkin-replica-inactive`, `tr-checkin-unseen-replica` pass |
| **CE-4731** | backend | `RW-M` | the DEPLOY WIRE fields — `[DdsManaged]` Trainee, CheckIn, Devices[] and the cabin fields on the request; device / vehicle ids on the status; all appended | — | an IDL-generation rail round-trips every new field; the existing game deploy scenarios pass unchanged |
| **CE-4732** | backend | `RW-M` | the SERVER stamps `TraineeOf` at creation, authenticates the check-in, de-duplicates on (station, RequestId); the training flow drives the one `DeployFlowSystem` | CE-4730, CE-4731, CE-4729 | `tr-checkin-spawn`, `tr-checkin-unauthenticated`, `tr-checkin-retry` pass |
| **CE-4733** | backend | `RW-M` | CHECK-OUT and STATION LOSS — a training Leave despawns his man and devices; the server closes his attempt and despawns on `NodeDeparted`; replicas freed after the server's report | CE-4732 | `tr-checkout-despawn`, `tr-game-leave-unchanged`, `tr-station-lost` pass |

### Stage 6 — Devices with parameters *(stations §8, §14–§16, §19 TST-3/12–14/16; devices D-200)*

| id | lane | size | item | needs | ⭐ success conditions |
|---|---|---|---|---|---|
| **CE-4734** | backend | `RW-M` | `DeviceEquip.EquipAtSpawn` — pre-allocated device ids, created in the man's batch with their final values (`PresetSeatIntent`, `ReplicaOf`, `DeviceParams`); the devices in `PendingSpawn` | CE-4732 | `tr-device-equip-at-spawn` passes (devices in his kit in the same status as the man, no undo-journal entry) |
| **CE-4735** | backend | `RW-M` | DEVICE PARAMETERS — the three JSON layers (type, scenario, check-in) validated by `BehaviorParamsValidation` in the service and on the server | CE-4734 | `tr-device-params-layers`, `tr-device-params-typo`, `tr-device-params-range` pass |
| **CE-4736** | backend | `RW-S` | the KIT picked BY WEAPON MOUNT on the server (`DeviceDefDto.WeaponMountType`) | CE-4734 | `tr-checkin-no-kit` passes; a rail picks the right kit among two kits carrying different mounts |
| **CE-4737** | backend | `RW-M` | the FAKE REPLICA (FS-G6) and the recorded `DeviceInputBinding {replicaId, sourceKind}`; a dropped feed shows *no signal* and reports `ReplicaLost` | CE-4734, CE-4723 | `tr-device-replica-input`, `tr-device-replica-drop`, `tr-device-linked-pair` pass |
| **CE-4738** | ⏸ held → ⭐ CE-4785 (backend, R-4307) | `RW-M` | D-200 — the rifle device's `Magazine` element, READ by the man's brain to reload his weapon | CE-4737, ⭐ the rifle device (devices SD-S7) is now DISPATCHED to backend (CE-4783…CE-4785, R-4307) — NOT BUILT | `tr-device-magazine` passes; the rail runs under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1` with no undeclared read |

### Stage 7 — Episodes and their evaluation *(data-and-rules §18 TDR-1–15)*

| id | lane | size | item | needs | ⭐ success conditions |
|---|---|---|---|---|---|
| **CE-4739** | coordinator | `RW-M` | ONE ID TABLE — `RunStamp.runId` for both kinds (`scn-` / `epi-`), the station mints the attempt id, the host's role in `runKey` | CE-4721 | `tr-run-ids` passes; the contract suite green after the change |
| **CE-4740** | coordinator | `RW-S` | `MacroInsertion` copies the inserter's `EpisodeTag` onto the instance and every entity it creates | — | a rail (an episode macro inserts an instance; every entity carries the episode id from its first tick); `tr-episode-macro-tag` passes |
| **CE-4741** | coordinator | `RW-M` | the EPISODE PAYLOAD grows (MacroPath, SiteGuid, ArgsJson); Stop is two steps (close, then despawn unless keep); the `episode` do-action (FS-G4) | CE-4740, CE-4723 | `tr-episode-stop-two-step`, `tr-episode-keep` pass |
| **CE-4742** | coordinator | `RW-M` | the PER-INSTANCE CLOSE — `EvaluationClose` on the instance, `RuleRequest.Close` targets an instance, `PhaseOf` resolves it; exercise end closes every instance | CE-4741 | `tr-episode-per-instance-close`, `tr-exercise-end` pass |
| **CE-4743** | coordinator | `RW-M` | PER-TRAINEE VERDICTS in an episode — `MemberEvaluation` args + `at: self`, the `trainees` / `site` subject modes; `EpisodeResult.Outcome` course-level only | CE-4742, CE-4724, CE-4732 | `tr-episode-scoped`, `tr-episode-verdict-per-trainee` pass |
| **CE-4744** | coordinator | `RW-M` | the LATE JOINER — evaluated over his own window; a step that ended before he joined is `NotObserved` and shown so in the debrief | CE-4743 | `tr-episode-late-join` passes |
| **CE-4745** | coordinator | `RW-M` | DEATH, RESPAWN and RE-CHECK-IN — `onDeath: fail | continue`; the server stamps the new man; a re-check-in is a new attempt | CE-4743, CE-4733 | `tr-episode-death-fail`, `tr-episode-death-continue`, `tr-episode-recheckin` pass |
| **CE-4746** | coordinator | `RW-M` | RESTORE and PARALLEL SAFETY — the trainee index rebuilt from `TraineeOf` on seek; `StartAttempt` idempotent; declared reads; resets by command | CE-4743 | `tr-episode-seek`, `tr-episode-parallel` pass; `stepped-hash.py --threads 1,4,8` equal on `tr-episode-verdict-per-trainee` |

### Stage 8 — The two-position cabin: a driver and a gunner with a laser designator *(stations §17, §19 TST-9–11, §20; devices §3v, §3.13d S5c)*

🔒 User, `2026-11-29` (R-4302): *"avoid working with the gun device … use another device instead for the gunner seat (laser target designator for example)"* ⇒ the gunner seat OPERATES the built laser target designator (TKB 643, `DesignatorBehavior`, `DesignatorHudGizmo`), mounted in a device station of the vehicle (`OperatedBy` the gunner seat). ⛔ The gun control unit (devices §3.13f SD-S4c) is no longer part of this plan.

| id | lane | size | item | needs | ⭐ success conditions |
|---|---|---|---|---|---|
| **CE-4747** | backend | `RW-S` | `ManualDrive` gains BRAKE and GEAR, read by the car kinematics when present | — | kinematics rails: full brake from 10 m/s stops within the model's distance; reverse gear moves backward; a vehicle with no brake input drives as before (existing rails) |
| **CE-4748** | backend | `RW-M` | the DRIVER DEVICE (`DriveControl`: Throttle, Steer, Brake, Gear) — writes on itself, the vehicle's brain reads it; its virtual panel and HUD (mockup first) | CE-4747 | `tr-cabin-drive`, `tr-cabin-reverse`, `tr-cabin-only-driver-drives` pass; the HUD frame matches its mockup (R-4146) |
| **CE-4749** | backend | `RW-M` | the DESIGNATOR POSITION — the built laser designator (TKB 643) MOUNTED in a crew station of the cabin vehicle type (`SeatDto.StartWith` + `OperatedBy` the gunner seat, as the observer HMMWV's rangefinder, `NedTkbCatalog.cs:263-275`); the position's handles (Traverse, Elevation rates) integrated by its adapter into the device's look (`DeviceControl.Orientation`, relative to the mount — `DeviceLooks.Follow`); POWER · LASE · CODE · RANGE on its buttons; its sight view and HUD (panels 16–19, built) on the gunner's own monitor. ⛔ No change to `DesignatorBehavior` | — | `tr-cabin-ltd-slew`, `tr-cabin-ltd-marks` pass; `dv-ltd-procedure`, `dv-ltd-linked` still pass with every golden SAME |
| **CE-4750** | backend | `RW-M` | the CABIN CHECK-IN — `CabinOf`, one vehicle per cabin, men spawned seated and NOT possessed as bodies, each position Operating its seat device; the last one out despawns the vehicle | CE-4732, CE-4724, CE-4748, CE-4749 | `tr-cabin-checkin`, `tr-cabin-second-finds-vehicle`, `tr-cabin-only-gunner-lases`, `tr-cabin-driver-alone`, `tr-cabin-fps-contrast`, `tr-cabin-checkout-one`, `tr-cabin-last-out` pass |
| **CE-4751** | backend | `RW-M` | the SHARED VEHICLE VIEW — a vehicle-eyepoint view source (devices §3v) on the cabin's display channels; the gunner's own monitor on the designator's sight; the `view` cue (FS-G7) | CE-4750 | `tr-cabin-shared-view`, `tr-cabin-own-monitor`, `tr-cabin-replay` pass |

### Stage 9 — Web app and station screens *(TR-S3 / TR-S4 / TR-S5)*

| id | lane | size | item | needs | ⭐ success conditions |
|---|---|---|---|---|---|
| **CE-4752** | coordinator | `RW-M` | the HTTP HOST and the REMOTE client | CE-4720 | the contract suite green on BOTH clients (embedded and remote) |
| **CE-4753** | coordinator | `RW-H` | the WEB APP W1–W4 (Blazor WebAssembly + MudBlazor) — browse progress, instructor forms (put a trainee on a plan, release a step) | CE-4752, CE-4727 | web-app rails per page; a trainee put on a plan in the app is visible to `ITrainingService` and to the station's choose |
| **CE-4754** | ui | `RW-M` | the STATION SCREENS T1–T8 and the HUD bars on `hud.own-evaluation` | CE-4726 | frame rails per mockup (R-4146); `tr-nav-hud` passes |
| **CE-4755** | ui | `RW-S` | the ENDED PHASE under every station flow (Q-35) | CE-4754 | the existing end-of-run summaries open as before (rails) |

### Stage 10 — Marksmanship *(🔒 user, `2026-12-02`: "i am lifting the block, we can implement it now" · "please turn these into tracked items"; design [DESIGN_Marksmanship_Training.md](DESIGN_Marksmanship_Training.md))*

⭐ Already built and NOT repeated here: the rifle device (CE-4783…CE-4785) and the replica weapon in his hands (stations §22, CE-3510…CE-3513). Not needed for slice 1: CE-4786 (the weapon sight as a view source).

⭐⭐ **Every item is proven by NAMED SCENARIOS** (🔒 user, `2026-12-02`: *"don't forget to specify scenarios that are proving that the stuff in the tracked items is working. It needs to be the success condition"*): each scenario carries its `description` (What · Judge · Fail) and its `checks.json` expect rows, and DONE = `scripts/scenario-regression.sh <name>` passes (R-4277). Rails support a scenario; they never replace it.

| id | lane | size | item | needs | ⭐ success conditions |
|---|---|---|---|---|---|
| **CE-4798** | backend | `RW-M` | the SCORING FACE — `ScoringFaceDto` as the one model of every paper target (zones, rings, the face's depth behind the prop's front); `ArcheryTargetDto` routed onto it; the five first target types (round 10-ring, silhouette, and the rest of T-19) (T-18, T-19, T-76 (TR-S1b)) | CE-4801 | ⭐ SCENARIO `mk-face-zones`: a scripted trainee (sway 0) fires one round at known face points of each of the five target types — the centre, just inside and just outside a ring line, the rim, off the face; expect rows: each shot's zone / ring == the authored one (the shot cue's `where`), the off-face round scores none. ⭐ `bw-archery-contest` passes UNCHANGED (golden unmoved). Rails per type for the point → zone mapping |
| **CE-4799** | backend | `RW-H` | the per-shot record `AimedShot` — one entity per shot at or striking a scoring face (shooter, target, zone, hit x / y in face mm, `Lane`, `String`, the 15-point int16 aim trace with the OffFace bit); the rifle device's `AimHistory` ring (last 1 s of bore); `AimedShotSystem` (ONE serial system); `DetonationNotification.Round` appended; the target of a miss = the face the bore line passes closest (T-21, T-31–T-34, T-74, T-77–T-79, T-84) | CE-4798, CE-4801 | ⭐ SCENARIO `mk-shot-record`: 5 aimed rounds at known offsets on a 25 m face + 1 deliberate miss; expect rows: 6 shot records; each hit's face x / y within 5 mm of the predicted impact; the miss names the closest face; every record carries a 15-point trace ending at the shot; a `review` run (seek back) re-reads the same 6 records. Also passes under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`. Rails: 0 B per steady frame |
| **CE-4800** | backend | `RW-M` | the MEASURES that read the `AimedShot`s — `TargetScore` (rings / zones), `Dispersion` (group size = extreme spread, mm and MOA), `MissBias` (mean offset), `ReactionTime`; usable as objective measures in an evaluation macro (T-35, T-85) | CE-4799, CE-4801 | ⭐ SCENARIO `mk-measures` (through the station flow): two strings of 5 at scripted offsets forming a known group (extreme spread 57 mm) shifted 30 mm right; expect rows (`on: training`, `lastAttempt.indicators.*`): group size 57 ± 2 mm, miss bias +30 ± 2 mm right / 0 ± 2 mm up, the score equal to the authored rings; numbers invariant (the run also under cs-CZ). Rails per measure |
| **CE-4801** | backend | `RW-S` | the scripted AIM SWAY — `ScriptedStation`'s `control` grammar gains a sway (amplitude, frequency) so a test can aim imperfectly and get a real group (T-82) | — | ⭐ the TEST AIM GRAMMAR — `control: {aim: {at, offsetMm: [x, y]}, sway: {amplitudeMil, hz}}` (Scenario Regression §3 updated); ⭐ SCENARIO `mk-sway`: the same 5-round string with sway 0 and with sway A; expect rows: the first group < 5 mm, the second within the band the sway predicts, every round of the first within 2 mm of its offset |
| **CE-4802** | backend | `RW-M` | POP-UP TARGETS — `TargetMechanism` (recorded, unmanaged: Static · PopUp), driven by ONE system: it rises for an exposure, falls when hit or when the exposure ends; `ReactionTime` measured from the rise (T-20, T-80 (TR-S1c)) | CE-4798 | ⭐ SCENARIO `mk-popup`: a pop-up at 100 m exposed for 5 s, twice; expect rows: never up before its rise; the first exposure hit 1.2 s after the rise ⇒ down within 0.2 s and reaction time 1.2 ± 0.05 s; the second not shot ⇒ down at 5 s, recorded as no reaction; a `review` run restores its pose. ⭐ `mk-field-fire` (M-4) passes |
| **CE-4803** | backend | `RW-H` | LANES and COURSES as MACROS run as EPISODES — a course macro authored around a firing point; `CourseDefinition` (managed, immutable) + its progress (unmanaged) on a course controller; its own evaluation scoped to the episode; a swap = StopEpisode + StartEpisode on the lane (T-87–T-90, T-101, T-105, T-113–T-118 (TR-S1c, TR-S1e)) | CE-4802, CE-4800, CE-4741 | ⭐ SCENARIOS: `mk-qualification` (M-6) passes on one lane; `mk-two-lanes` — two trainees on two lanes run the SAME course macro as two episodes: expect rows: each attempt counts only its own lane's shots and targets (no shot of B in A's score); `mk-course-swap` — course 1 stopped, course 2 started on the same lane: expect rows: course 1 closed with its shots only, course 2's attempt opens with 0 shots and counts only its own |
| **CE-4804** | backend | `RW-M` | the MARKSMANSHIP SCENARIOS M-1…M-6 (training and rehearsal folders) + the marksmanship plan and seed for levels 1–2 (§2.2, §2.3) | CE-4803, CE-4801 | ⭐ SCENARIOS: `mk-grouping-25` (M-1), `mk-kd-100` (M-2), `mk-basic-check` (M-3), `mk-field-fire` (M-4), `mk-positions` (M-5), `mk-qualification` (M-6) — each with a fast / good run (GO) and where it is a rehearsal a bad run (NO-GO); and `tr-mk-plan` through the station flow: expect rows: M-1 GO ⇒ M-2 unlocked; M-3 GO ⇒ level 2 unlocked; M-3 NO-GO ⇒ the rehearsal refused until the cool-down and the re-training (as `tr-nav-retraining-gate`) |
| **CE-4805** | ui | `RW-M` | the MARKSMANSHIP DEBRIEF — its controller (`IDebriefController`, states per §5a) and body (per target hits and points, groups, misses, the indicators) inside the station debrief ui built (CE-4754 T6); `Summary()` for the attempt (T-44, T-50, T-53, T-54) | CE-4800 | ⭐ SCENARIO `tr-mk-debrief` (station flow, windowed ui rows): run M-2, then expect rows reading the debrief's elements: per target points == the attempt's score, holes == rounds fired, group size shown == the indicator; NEXT and PREVIOUS step through the targets. Frame rails per the debrief mockups (side by side in the report, R-4146) |
| **CE-4806** | ui | `RW-M` | the TARGETS in 3-D — the paper targets' looks with the printed face texture (one picture for the 3-D target and the debrief), the Targets group in Add Entity, thumbnails; the debrief target view with numbered holes drawn from `AimedShot` x / y (T-22, T-42, T-43, T-75 (TR-S1d)) | CE-4798, CE-4799 | ⭐ SCENARIO `mk-targets-placed` (windowed ui rows): each target type placed from Add Entity ▸ Targets; expect rows: one entity per type, its face texture loaded; ⭐ `tr-mk-debrief-holes`: after M-1, the debrief's numbered holes element lists one hole per round at its shot's face x / y (± 2 px). Frame rails per mockup |
| **CE-4807** | ui | `RW-S` | the `AimedShotGizmo` — the aim traces and holes in 3-D, hidden from the trainee during a live run, shown in replay and the debrief (T-37, T-38) | CE-4799 | ⭐ SCENARIO `mk-gizmo-visibility`: a live run with a trainee station then a `review` run; expect rows: during the live run the trainee's view draws NO aim trace or hole; in the review the gizmo draws one trace per shot |
| **CE-4808** | ui | `RW-M` | WATCH REPLAY from the debrief — every replay from the debrief opens the cluster's During Action Review at that shot (T-45) | CE-4805 | ⭐ SCENARIO `tr-mk-watch-replay` (windowed ui rows): from the debrief of M-2, Watch replay on shot 3; expect rows: the review opens at shot 3's fire time ± 1 frame; closing it returns to the debrief |
| **CE-4809** | backend + ui (CE-4817) | `RW-H` | the ENGAGEMENT family — shooting at live figures (enemy soldiers, civilians); its debrief: a card per enemy with a standard standing figure and his hits; its indicators (hits per enemy, first-round hit ratio, time to first hit, rounds per hit) (§9, T-96–T-100 (mockups T11–T14)) | CE-4804, CE-4805 | ⭐ SCENARIOS: `mk-engage-patrol` — three enemies advancing and one civilian; expect rows: hits per enemy, first-round hit ratio, time to first hit as authored by the scripted shots, civilian hits == 0 ⇒ GO; `mk-engage-civilian-hit` — one civilian hit ⇒ NO-GO naming it; `tr-mk-engage-debrief` — one card per enemy, each card's hit count == his hits. Frame rails per mockups T11–T14 |
| **CE-4810** | coordinator | `RW-H` | LATER — movers, shoot / no-shoot, the stress course (M-7…M-11, `TrackingError`); wind (§2.3, D-191) | CE-4804 | ⭐ SCENARIOS: `mk-movers` (M-7, tracking error within band), `mk-shoot-noshoot` (M-8, a no-shoot hit ⇒ NO-GO), `mk-advanced-check` (M-9), `mk-stress` (M-10), `mk-combat-check` (M-11), `mk-wind` (a 300 m round in a 5 m/s crosswind drifts within ± 5 cm of the predicted drift) |

### Stage 11 — Fire-control guided-missile training *(user, `2026-12-06`, R-4315 lifts R-4302 / FQ-1; design [DESIGN_Fire_Control_Missile_Training.md](DESIGN_Fire_Control_Missile_Training.md), mockup `mockups/fire-control-missile-training.svg`)*

| id | lane | size | item | needs | success conditions |
|---|---|---|---|---|---|
| **CE-4830** | coordinator | `RW-H` | Programme umbrella: guided-missile extension of `firecontrol` (Levels 4-5, `fc-missiles.json`, cabin + dismounted tripods) | -- | Closes when `CE-4831`..`CE-4839` pass |
| **CE-4831** | backend / behaviors | `RW-M` | Flight-aware `AimedShot` (no 1.5 s premature miss), 32-sample `GuidedFlightTrace`, retarget + terrain-miss capture, topic 251 wire, SACLOS `SampleTracking`, collateral `NoShoot` blast (FCM-S1) | -- | `AimedShotMissileTests` (0 B steady, split wire); scenarios `fc-msl-flight-record`, `fc-msl-collateral-nofire` pass |
| **CE-4832** | behaviors / backend | `RW-M` | Cabin `123` (`RWS + ATGM`), uncrewed remote tripods `628`..`630` + pod `627` + console `652`, `replicas.json`, `cabin-fc-atgm`, `PK-1` multi-slot launcher pairing (FCM-S2) | CE-4827 | `TkbMissileTrainingTests`, `DeployPairingMissileTests`; scenarios `fc-msl-tripod-checkin`, `fc-msl-cabin-checkin` pass |
| **CE-4833** | behaviors | `RW-M` | MCLOS & SACLOS measures (`MissilesPerKill`, `GuidanceHoldError`, `SteerSmoothness`, `LaunchWindowMargin`) + extended `ProcedureOrder` (FCM-S3) | CE-4831, CE-4832 | `FireControlMissileMeasuresTests` (red-proved, 0 B); scenarios `fc-msl-mclos-smooth`, `fc-msl-saclos-window` pass |
| **CE-4834** | behaviors | `RW-M` | LOBL, MITL & Economy measures (`EnvelopeAndLock`, `MidFlightRecovery`, `AmmoEconomy`) (FCM-S4) | CE-4831, CE-4832 | `MissileEnvelopeAndEconomyTests` (red-proved, 0 B); scenarios `fc-msl-lobl-envelope`, `fc-msl-mitl-retarget`, `fc-msl-ammo-economy` pass |
| **CE-4835** | ui | `RW-M` | Self-training live HUD bars & `FireControlCoaching` over MCLOS/SACLOS/LOBL/MITL views (FCM-S5, mockup `M3`/`M4`) | CE-4831, CE-4833, CE-4834 | `PlayerHudFrameRail`, `FireControlCoachingTests` (0 B); scenario `fc-msl-hud-coaching` passes |
| **CE-4836** | ui | `RW-H` | Missile debrief `M1`/`M2` in `FireControlDebriefController` (2D trajectories, min-range arcs, flight timeline bars, 4-panel `F2` Flight Inspector, dual sight/missile replay) (FCM-S6) | CE-4831, CE-4833, CE-4834 | `FireControlDebriefTests`, `FireControlDebriefFrameRail` vs `fire-control-missile-training.svg` (R-4146, 0 B); scenario `tr-fc-msl-debrief` passes |
| **CE-4837** | behaviors | `RW-M` | Level 4 courses `FM-C1`..`FM-C3` (`Malyutka` MCLOS + `TOW` SACLOS) & evaluation macros (FCM-S7) | CE-4832, CE-4833 | Validator green; `tr-fm-c1-go`, `tr-fm-c2-go`, `tr-fm-c3-qual` pass (editor + parallel + split) |
| **CE-4838** | behaviors | `RW-M` | Level 5 courses `FM-C4`..`FM-C7` (`Javelin` LOBL, `Spike` MITL + abort, Combined Cabin RWS+ATGM) & `fc-missiles.json` plan (FCM-S8) | CE-4834..CE-4837 | Validator + plan rails green; `tr-fm-c4-go`, `tr-fm-c5-abort`, `tr-fm-c6-combined`, `tr-fm-c7-qual` pass |
| **CE-4839** | behaviors / coordinator | `RW-S` | End-to-end progression, 24 h NO-GO cooldown & retraining gate on `fc-missiles.json` (FCM-S9) | CE-4837, CE-4838 | Scenario `tr-fc-msl-plan-progression` passes |

### Stage 12 — Forward observer and JTAC training *(user, `2026-12-07`, `CE-4840`; design [DESIGN_Forward_Observer_And_Jtac_Training.md](DESIGN_Forward_Observer_And_Jtac_Training.md), mockup `mockups/forward-observer-jtac-training.svg`)*

| id | lane | size | item | needs | success conditions |
|---|---|---|---|---|---|
| **CE-4841** | coordinator | `RW-H` | Programme umbrella: `observer` skill area (Levels 1-3 FO indirect `fo-basic.json`, Levels 4-5 JTAC & Joint Fires `fo-jtac.json`, dismounted OP + `cabin-fo`) | CE-4840 | Closes when `CE-4842`..`CE-4850` pass |
| **CE-4842** | backend / behaviors | `RW-M` | JTAC `StrikeOrder` extensions (`RunInBearingDeg`, `LaserCode`, `HoldUntilCleared`), `LTD` (`643`) `SEND` button, `FireSupportCall` (`501`, `dt 275`) + `FireSupportDispatchSystem` (FOJ-S1) | -- | `StrikeOrderCasExtensionsTests`, `FireSupportDispatchTests`; scenarios `fo-cas-heading-code`, `fo-strike-abort` pass |
| **CE-4843** | behaviors / ui | `RW-M` | `Fires Terminal` (`653`), `FiresTerminalHudGizmo` (`O3`/`O4`), `cabin-fo` (`124`), `replicas.json` (`LD-V01`, `FT-V01`), `PK-1` multi-agency pairing (FOJ-S2) | CE-4842 | `FiresTerminalBehaviorTests`, `FiresTerminalHudGizmoTests` (0 B, `cs-CZ`); scenarios `fo-terminal-lrf-cff`, `fo-cabin-checkin` pass |
| **CE-4844** | backend / behaviors | `RW-M` | Mission & per-round impact recording (`FireMissionCallRecord` `502`, `StrikeImpactRecord` `503`, wire `276`/`277`) joining `FromBattery` + aircraft detonations + `LaserPointing` windows (FOJ-S3) | CE-4842 | `FireMissionRecordSystemTests`, `FireMissionWireTranslatorTests` (0 B, survives despawn); scenario `fo-impact-records` passes (editor + split) |
| **CE-4845** | behaviors | `RW-M` | FO indirect measures (`TargetLocationError`, `BracketingDiscipline`, `AdjustRoundsUsed`, `SheafCompliance`, `CallToEffectTime`, `DangerCloseCompliance`) (FOJ-S4) | CE-4843, CE-4844 | `ObserverIndirectMeasuresTests` (red-proved, 0 B); scenarios `fo-bracket-good-vs-creep`, `fo-danger-close-gate` pass |
| **CE-4846** | behaviors | `RW-M` | JTAC CAS & laser measures (`AttackConeSafety`, `LaserWindowDiscipline`, `AbortReactionTime`) (FOJ-S5) | CE-4843, CE-4844 | `ObserverJtacMeasuresTests` (red-proved, 0 B); scenarios `jtac-cone-and-lase`, `jtac-abort-incursion` pass |
| **CE-4847** | ui | `RW-M` | Self-training live HUD bars & `ObserverCoaching` (OT-bracket hints, Danger Close, cone conflict, `T-12 s` lase-on cue, abort warning) (FOJ-S6, mockup `O3`/`O4`) | CE-4845, CE-4846 | `ObserverCoachingTests`, `PlayerHudFrameRail` (0 B); scenario `fo-jtac-hud-coaching` passes |
| **CE-4848** | ui | `RW-H` | `ObserverDebriefController` (`O1` tactical fires map, mission cards, lase/TOF timeline; `O2-A` OT crosshair plot & `O2-B` CAS cone/laser inspector; OP/impact replay) (FOJ-S7) | CE-4844, CE-4845, CE-4846 | `ObserverDebriefTests`, `ObserverDebriefFrameRail` vs `forward-observer-jtac-training.svg` (R-4146, 0 B); scenario `tr-fo-jtac-debrief` passes |
| **CE-4849** | behaviors | `RW-M` | Level 1-3 FO courses `FO-C1`..`FO-C5` & `fo-basic.json` plan (`observer` area, evaluation macros) (FOJ-S8) | CE-4843, CE-4845, CE-4848 | Validator + plan unlock rails green; `tr-fo-c1-go`, `tr-fo-c2-bracket-go`, `tr-fo-c4-smoke-abort`, `tr-fo-c5-qual` pass |
| **CE-4850** | behaviors | `RW-M` | Level 4-5 JTAC & Joint Fires courses `JT-C1`..`JT-C4`, `fo-jtac.json` plan, SEAD+CAS capstone, & 24 h NO-GO retraining gate (FOJ-S9) | CE-4846..CE-4849 | Validator green; `tr-jt-c1-go`, `tr-jt-c2-cone-go`, `tr-jt-c3-abort-fault`, `tr-jt-c4-joint-qual`, `tr-observer-plan-progression` pass |

## 3. How an item closes

1. Its success conditions hold, and the report quotes each named rail's counts and each scenario's verdict (gate report contract, rule 8).
2. Any scenario it adds keeps its `description` and `checks.json` in step (R-4277).
3. The owning design section is updated to the as-built where the build deviated.
4. The tracker row is ticked with the commit.

