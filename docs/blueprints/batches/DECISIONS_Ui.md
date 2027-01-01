<!--STATUS
state: LIVE — the ui lane's open questions for the coordinator / user (PROTOCOL_Autonomous_Lanes §3), newest at the top
updated: 2027-01-01
current-answer: the whole file
-->

# DECISIONS — ui

## CE-13406 — a person SITTING on a park bench: two appended GESTURES, or a real seated STANCE? *(ui, `2027-01-01`; non-blocking — built with the lean)*

**Question:** the IG needs to know a civilian sits ([pattern of life §11](../../designs/city-life/DESIGN_City_Pattern_Of_Life.md), PB-5). HROT sends a stance
(Standing · Crouched · Prone) and one gesture. **Lean: two appended gestures, `Sitting = 18` and `SittingTalking = 19`** — the same narrow path CE-13405 used for
Talking / Pointing / Yelling: no existing value moves, no golden moves, only the gateway names two values. The alternative, **`StanceId.Seated`**, is the more
correct concept (a posture, not an arm movement) but `StanceId` is read in 87 files — the muscle's stance transitions, the hit boxes, perception, the IG's stance
enum — a wide blast radius under R-4473. **Known cost of the lean:** a sitter's hit boxes and perceived height stay a standing man's (PB-12), and a seated man
cannot show a second gesture (no phone on a bench). **Why it needs you:** it fixes a wire contract the IG builds clips against. **What would change the lean:**
a need to shoot or spot seated people realistically, or more seated activities (café tables, bus-stop benches) — then the stance, in one change, with the
gateway and the IG. ⭐ Sub-question, same lean as CE-13405's talk: `benchShare` defaults to **0** (only a scenario that sets it gets sitters).

## CE-13405 — should every calm civilian TALK by default, or only where a scenario turns it on? *(ui, `2026-12-31`; non-blocking — built with the lean)*

**Question:** people talking ([pattern of life §10](../../designs/city-life/DESIGN_City_Pattern_Of_Life.md), TA-9) is gated by a per-civilian `talkShare`.
**Lean: default 0 now** — only a scenario (and later the pattern-of-life schedules, PL-3) that sets it gets conversations, so no existing scenario changes.
The alternative, a default share (say 0.2) for every `Routine` civilian, makes every town livelier at once but moves the goldens of every civilian scenario
(📐 `Demeanour` is in 123 of 369 goldens, 9 smoke canaries) and changes what people do in the incident scenarios R-4473 wants stable. **Why it needs you:** it
is a wide-blast-radius default under R-4473. **What would change the lean:** a smoke run with the share on that shows no realism red — then turn it on with
the PL-3 schedules (stage C), re-recording the goldens in that one change. ⭐ Sub-question, same lean (no): should a loud ARGUMENT (before any blow) draw
onlookers or a police call? Today only a fight (fists, `Brawl`) does.

## CE-13375 — at the police station, does the arrested man VANISH at the bay or WALK IN through the door? *(ui, `2026-12-31`; non-blocking — built with the lean)*

**Question:** the arrest ends at the police station ([S6 design, CE-13375 D5](../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md)). **Lean: (a)** "a police
station is `Home` with an unload" — when the car stands at the station he is taken out and leaves the world (in the station's care), counted in the station's
stock, exactly as the hospital admits a casualty (`HospitalAdmission`, R-4456). **(b)** he is walked from the car through the station door and disappears
inside — looks better from a UAV or the 3-D view, costs an indoor walk and a door per station type. **Why it needs you:** it is a look-vs-cost call only you
can weigh; nothing waits on it — (a) is built, (b) can be added later on top of it (the walk before the same hand-over). What would change the lean: if
trainees watch the station closely (a film, the IG at the station).

## CE-6668 — a scenario SAVED with a half-built rule cannot be opened again: admit it disabled on an EDIT load, or stop the save? *(ui, `2026-12-27`; found walking T59)*

**DECIDED `2026-12-28` (user: *"approve CE-6668 lean"*) — R-1071:** (a) an **Edit** load admits a rule whose params are refused, DISABLED, listed in Problems (the CE-6636 recovery path); **Live / exercise loads stay strict**; (b) Save warns, never refuses. Yours to build (R-4436). *Same message: "keep save on the active document" — CE-6694's current-document rule (the active document of the kind) stays for Save.*

**Question:** a *MemberEvaluation* rule added and saved without its *Library* — Ctrl+S accepts it, and every later load is refused (*'library' is required*);
*Recover* does not reach a saved file, so only a hand edit of `scenario.json` gets the author back. **Lean: (a)** an **Edit** load admits a rule whose params are
refused, DISABLED, and lists it in Problems (the recovery load's path) — the author is mid-edit; **Live / exercise loads stay strict**. Also (b) Save warns
(*"1 rule is incomplete — it will not run"*) but does not refuse. **Why it needs you:** (a) narrows your CE-6636 ruling *"a normal load stays strict"*
(`2026-12-26`) to *Live loads stay strict*. Blast radius: the scenario-load path's behaviour-problem gate (one switch on the load mode) + the Save warning;
no file format change. What would change the lean: if a refused rule must never be in an authored world at all — then (b) as a refusal instead.

## CE-6672 — how is a PLACED device's parameters block edited? *(ui, `2026-12-27`; found walking T78)*

**DECIDED `2026-12-27` (user: *"approve CE-6672 lean"*): the lean below — a *Parameters* section on the *Device* tab, drawn by `BehaviorParamsForm` over the device behaviour's params DTO, saved as `DeviceParams`, checked by the behaviour's validator; READ-ONLY in a live run (no behaviour restart). Mockup first (R-4143). Yours to build (R-4436), after tutorial batch 9.**

**Question:** a scenario-placed device keeps its own params (`"DeviceParams": {"zoom": 5}`, the top layer above the type) but no editor surface writes them. **Lean:** a
*Parameters* section on the *Device* tab, drawn by `BehaviorParamsForm` over the device behaviour's params DTO (binoculars: zoom, sensors; rifle: sight height), saved
as `DeviceParams`, checked by the behaviour's own validator; editor-only for now (in a live run the row is read-only, so no behaviour restart is needed). **The one call:**
should a live edit restart the device's behaviour (lean: no — read-only while running). Needs a mockup first (R-4143). Nothing waits on it: T78 shows the type layer.

## CE-6605 — a squad marching trench → trench through a tunnel climbs out over the top and is stranded *(asked 2026-12-23)*

**DECIDED `2026-12-23` (user, via coordinator: *"approve"* (to the lean put by the coordinator `2026-12-23` 23:10)): ui's lean — `SquadMarchBehavior.SendOut` sends the men over the lip ONLY when the march's
way leaves the works; when the objective stands in a trench / tunnel reached from the squad's trench without climbing (a path query with the climb
permission off), the squad stays in and marches in FILE along the works (Squad Tactics §6.1's trail fallback), else as today. R-4437; narrows
R-4406 / CE-13017. ⭐ `front-trench-exit` (objective in the open) must stay green; `tut-9-underground` F1 is the proof. Yours to build (R-4436).**

## CE-3451 ②③④ — three world-boundary guard rails have drifted far past a row fix: build them, or change the rule? *(asked 2026-11-18)*

**DECIDED `2026-11-18` (user, via coordinator: "approved"): ② BUILD it (CE-1980, one system at a time, a reset or a rail-backed exemption per field) · ③ CHANGE THE RULE — classification moves into the CODE: an attribute on the field (`[FrameScratch]`, `[WorldDerived]`, `[ProtocolCache]` …) the rail reads; the central hand ledger retires (R-4297; a cross-lane convention — announce it to every lane by a NOTE) · ④ BUILD it ONCE in the egress translators' shared shape (one reset on `WorldEpoch.Moved`; the wire unchanged; red-proved by removing the reset)**

**Measured** (`Hrot.ClusterRunner.Tests`, ui `ac7241d8e` + this row's fixes): the other six reds of CE-3451 are fixed (a retired row, 11 `[DataPolicy]`s, 10 bus reads, the
formation pair's registration, two stale expectations). These three are not a row each — they are an audit across every lane's code:

| rail | then (CE-3451, 11-14) | now | what fixing it means |
|---|---|---|---|
| ② `EverySystemForgetsTheLastWorld` | 6 systems | **21 systems, ~35 fields** (squad, staff, mines, herds, aggregate, rules, CGF, macros…) | per field: a per-frame scratch list ⇒ an exemption with its reason; a held entity ⇒ a reset on `WorldEpoch.Moved` (a real seek / load defect when missing) |
| ③ `EverySystemStateFieldIsClassified` | 277 | **480** unclassified fields vs `DESIGN_System_State_Inventory.md` | a K / A / B row each, by hand, in one central ledger |
| ④ `EveryProtocolField_IsReDerived` | 45 | 45 — **all egress translators' `_last` dedupe caches** in `Hrot.Network.NED` | a reset on `WorldEpoch.Moved` per translator (or once, in their shared shape) — network code |

**Lean:**
- **② build it (A)** as its own ui row (CE-1980), one system at a time, a rail-backed exemption or reset per field — it is the seek / load correctness the rail exists for, and ~35 fields is a day, not a week.
- **③ change the rule (B)** — a central hand ledger cannot keep up (+200 rows in 4 days, every lane adding systems); move the classification to the CODE: an attribute on the field (`[FrameScratch]`, `[WorldDerived]`, `[ProtocolCache]`…) the rail reads, so a new field is classified where it is written. Until then the rail stays red and is NOT a gate — ⚠ a design change across every lane: the user's call.
- **④ build it once, in the shared shape (A)** — the 45 caches are one pattern; ONE reset in the egress translators' common base (or helper), not 45 edits — under CE-1147's network fence (the wire unchanged; a rail red-proved by removing the reset).

What would change it: if ③'s attribute route is refused, ② and ③ merge into one hand audit (~2 days).

## CE-1147 (§7) — where does the shared stance pair live, given the network pack cannot see it? *(asked 2026-11-18)*

⏸ **PARKED `2026-11-18` (user: "park it") — do NOT build until a coordinator note un-parks it.** **DECIDED `2026-11-18` (user, via coordinator): B — ⛔ NOT A.** 🔒 User: *"keep in mind that network layer needs to be separated from hrot internals - even enums are duplicated"* (R-4295) ⇒ `Hrot.Network.NED` gains NO reference to the animation assemblies. The stance pair stays in `Hrot.Animation.Replication`; ONE identical pair (both egresses gated on ownership — they already are, `StanceIntentEgressTranslator.cs:68-69` — and both ingresses SKIPPING the node's own samples, `EntityPossessedByIngressTranslator.cs:58`'s pattern) is handed by every host to the node builder's existing seam (`HrotNodeBuilderWithReplication.WithTranslators`) — first measure which builder path each host (CGF, SimHost, Player/IG, Stride, editor) takes; `RegisterStanceOn`, `RegisterStanceViewerOn` and the role-split `StanceTranslators(role)` are deleted.
🔒 User: *"can you assure the system stays operable without needing to run 40+ scenarios? changes in network code has always been fragile, are you sure the change is small, is it also safe?"* ⇒ **the SAFETY FENCE (all binding):**
- ⛔ the WIRE does not change: same topics, ordinals 104 / 105, QoS, owner groups (`NedOwnershipGroupBinding`), IDL — if any must change, STOP and write it here;
- ⭐ the one NEW behaviour is the ingress skip-own (a node now receives its own stance samples back) — a rail per ingress, RED-PROVED by removing the skip (an echo must overwrite the local value without it);
- ⭐ a rail per node role (CGF, SimHost, Player/IG, + a second Brain): the BUILT node carries the pair (the forwarding-rail control, CLAUDE.md "silent default");
- ⭐ the feature's own suites (T-1): `StanceTranslatorTests`, `StanceWireTests` (18), and the INTEGRATION suite `Hrot.Animation.Network.Integration.Tests` (`NetworkedAnimationScenarios`, 8 Brain ⇄ Muscle loopback cases) — rule 8 row;
- ⭐ live, ONCE: `--mode all` `ua-posture` — a stance from either station reaches every node (the row's own check), + `bt-grenade-posture` (a stance under a scenario's own checks) — §6a: two scenarios, not forty; the wide set once at the end, in the background;
- ⭐ build it on `ui-wip-ce1147` and merge into `ui` only when all of the above are green.

**The question:** the accepted fix puts the stance egress + ingress pair into `SharedTranslatorPack` (every node). ⚠ Measured: that pack is in
`Hrot.Network.NED`, which references neither `Hrot.MuscleCharacter.Animation` (where `StanceIntent` / `StanceStatus` live) nor
`Hrot.Animation.Replication` (the stance translators) — today only SimHost and Player reference the replication assembly, and CGF reaches it through
`CgfNodeBootstrapper.cs:326`. A new dependency edge between the network and animation assemblies (or a seam) decides the shape.

| option | what it means | cost |
|---|---|---|
| **A (lean)** — `Hrot.Network.NED` references `Hrot.Animation.Replication` (+ `Hrot.MuscleCharacter.Animation`); `SharedTranslatorPack.Create` yields the stance pair (ingress skips the recorded owner of 104 / 105, like `EntityPossessedByIngressTranslator`); the components move into the shared component registry; `RegisterStanceOn` (CGF, SimHost), `RegisterStanceViewerOn` (IG) and the role-split `StanceTranslators` are deleted | ⭐ by construction on every node — the pattern every other one-owner datum uses; no cycle (measured: neither animation assembly references NED) | NED gains two project references; touches backend's pack and three bootstrappers (cross-lane); the look-at pair (`LookAtTranslators`, which rides beside stance in `RegisterStanceOn`) must stay or move with it |
| B — a contribution seam: `NedReplicationModule` takes extra "every node" translators from the host's node builder, and the shared node frame passes the stance pair | no new reference from the network assembly | one more seam; "every node" depends on every builder path passing it — the host-wired shape the row exists to remove |

**Claim table (lean A):** NED cannot see the stance types — ✅ `Hrot.Network.NED.csproj` references (Core, Common, Orchestration, Fdp.*) · no cycle — ✅ neither
animation csproj references NED · the pattern — ✅ `SharedTranslatorPack.cs` (owner egress / skip-own ingress pairs) · the design names the pack — ✅ the row,
`DESIGN_Decision_Layer.md` §3.3g (to be superseded) · the look-at pair's home — ⛔ not decided anywhere (searched the row and §3.3g).

**State:** SKIPPED — needs decision. Nothing built.

## CE-1286 (taken while the queue ran dry) — how does a C# behaviour's param / working-state field get into the Watch? *(asked 2026-11-18)*

**DECIDED `2026-11-18` (user, via coordinator): A — a new Watch row section `Occurrence` addressed by (behaviour hash, slot kind, field path), read through `OccurrenceSlotCatalog`, written through R-1041's one live-write path; the dump's row menu gains Add to Watch.**

**Where it stands:** the display half is DONE (CE-1315: the Brain tab and the inspector dump every running behaviour's params and variables, C#
ones included, through `OccurrenceSlotCatalog`). Left: the row menu *Add to Watch*. ⚠ The Watch's pinned row is an asset-variable identity
`(AssetId, Entity, Section, VariablePath)` (`AiWatchWindow`, `PinnedVariableRowSource`) — a C# behaviour has no asset id and its fields no section.

| option | what it means | cost |
|---|---|---|
| **A (lean)** — a new row SECTION `Occurrence` addressed by `(behaviour hash, slot kind task/SOP/hosted, field path)`, read through `OccurrenceSlotCatalog` (the one reader, R-1037) and written through R-1041's one live-write path | the Watch shows and edits a C# behaviour's fields like an asset variable; the dump's row menu gains *Add to Watch* | a new `VariableRow` kind + its persistence entry (DebugSessionPersistence) + rails; touches the Watch's identity, so it should be agreed first |
| B — *Add to Watch* only for asset-defined behaviours (the existing identity) | no new identity | the user's ask was precisely the C# ones — leaves them out |

**Claim table (lean A):** the display exists — ✅ `CE-1315` (`OccurrenceSlotView.Boxed`); the Watch identity is asset-only — ✅ `AiWatchWindow.cs` header
(`(AssetId, Entity, Section, VariablePath)`); a design rules the C# watch identity — ⛔ searched `docs/DESIGN_Entity_Brain_View.md` §12b (BV-42…45: *"edits through
Add to Watch / the Watch window"*, no identity named) and `docs/DESIGN_Behaviour_Debugging.md` DBG-5, none found.

**State:** SKIPPED — needs decision. Nothing built.

## CE-1067 — should a REMOTE terminal's panel reach another node's GLOBAL gizmo? *(asked 2026-11-18)*

**DECIDED `2026-11-18` (user, via coordinator): A — not a defect today; close the row (reopen when a feature needs a terminal to drive another node's global gizmo).**

**The question:** `GizmoInteractionIngressTranslator` drops a remote StructUpdate / InspectorClosed whose anchor is not an entity in its world. A
global gizmo (the layer control, picker tools — `GlobalGizmoManager.NewId()`, 8 call sites: `MapInteractionPack.cs:337/382/394`, `PickerToolHost.cs:240/354`,
`AreaAuthoringArm.cs:116`, `ScenarioToolRegistrations.cs:139`) has a per-run, per-node id, so a remote terminal cannot name it at all — fixing the drop
alone fixes nothing.

| option | what it means | cost |
|---|---|---|
| **A (lean)** — NOT A DEFECT TODAY: a global gizmo is a host's OWN UI (each map host draws and edits its own layer control; §5e made the layers per view, remembered locally) — close the row; reopen when a feature needs a terminal to drive ANOTHER node's global gizmo | nothing changes; the row stops sitting in the bug queue | none; the drop stays correct for picks and drags (behaviour ②) |
| B — a stable global-gizmo ADDRESS (a registered name per kind, e.g. `layer-control`, resolved per node) and the ingress admits StructUpdate / InspectorClosed for a registered name | a new addressing scheme in the gizmo wire + 8 registrations named | a design (DESIGN_Uniform_Gizmo_Membership) + the wire change; no current flow uses it |

**Claim table (lean A):** a local panel is unaffected — ✅ the row's own measurement (`:120` drops only remote batches); a shipped flow edits a REMOTE global gizmo —
⛔ searched `docs/DESIGN_Terrain_Combat_Tuning.md` §5d/§5e and `docs/DESIGN_Uniform_Gizmo_Membership.md`, none found; ⚠ graph not queried for this one (grep only).

**State:** SKIPPED — needs decision. Nothing built.

## CE-1954 — does a PRESS-AND-DRAG on an UNSELECTED unit move it? *(asked 2026-11-18)*

**DECIDED `2026-11-18` (user, via coordinator): A — a press on an unselected unit selects it and the same drag moves it, in BOTH the threaded and the serial editor.**

**The question:** the threaded editor moves it, the serial one does not (it only selects); the two must agree (R-4224). Which rule?

| option | what it means | cost |
|---|---|---|
| **A (lean)** — press on an unselected unit SELECTS it and the same drag MOVES it, in both modes | the common editor convention (a click-drag grabs what is under the cursor); `GroupTransformTests.P5_ADragOnAnUnselectedUnit_MovesOnlyThatUnit` already asserts the gizmo-level half | the serial host must emit a drag box for EVERY unit under the cursor (not only selected ones — `DataDrivenGizmoSystem.IsSelectedPredicate`), or select-then-drag on the press; a frame rail on both hosts |
| B — the press only SELECTS; a drag needs the unit selected first | what serial does today | the threaded host must stop answering a press with the previous frame's pick boxes; P5's unselected-drag rail is then wrong and changes |

**Claim table (lean A):** threaded drags it — ✅ measured live (the row, `tests/hill-attack-close`); serial selects only — ✅ the drag box is emitted for selected units only (`DataDrivenGizmoSystem` `IsSelectedPredicate`); the design rules it — ⛔ searched `docs/UX/DESIGN_Map_Interaction.md` (§2.5 table, P5 as-built), no rule for an unselected unit's drag.

**State:** SKIPPED — needs decision. Nothing built.

## CE-4815 (RV-2) — on a cluster with SEVERAL CGF brain nodes, which one may host the self-training station? *(asked 2026-12-02)*

**DECIDED `2026-12-03` (user): A — the station runs only on the ELECTED brain node** (R-1060). 🔒 User: *"Your lean is fine."* Already built that way (CE-4815 C-2b); nothing to change. Context: R-4310 puts self-training on a CGF brain node with its UI. A trainee seat talks to its node's in-process deploy server; only ONE CGF is the cluster's ELECTED deploy server (the lowest node id with the feature on). On a non-elected CGF the seat would wait forever (measured: `LocalSeat.cs:29-33`, `DeployProcessorSystem.cs:188`).

- **A (lean):** the station runs only on the ELECTED brain node; elsewhere `Self-training…` is greyed with the reason. Cheap, honest, and enough for R-4310's "brain separate from muscle" (one brain).
- **B:** any brain node, with the seat reaching the elected server over DDS like a Player (needs the DDS self-delivery measured, the station binding carried to the elected gate, and the "server exists" signal real).
- What would change the lean: a deployment with several brain nodes, each with a trainee at it.

## CE-6614 — a drawn river is cut from the infantry mesh by WHOLE CELLS, so men walk into it at the bank *(asked 2026-12-24)*

**The question:** the ground mesh drops a cell only when the cell's CENTRE is under water (`TerrainWorldMesh.AddGroundCell` → `GroundBins.Excluded`, `TerrainWorldMesh.cs:371-377`). With a height grid the cells ARE the grid's (basic-desert: 10 m). 📐 T13's 12 m river (y 60–72): the cell 55–65 (centre on the bank) is KEPT — men walk 5 m into the river (measured: a squad leader at y 61.9, a man at 63.9 for ~20 s); the cell 65–75 is DROPPED — 3 m of dry far bank (72–75) is lost. Any water narrower than a couple of cells is cut wrongly. Fixing it changes the infantry mesh of EVERY scenario with drawn water (large blast radius), so it is asked, not done.

| option | what it means | cost |
|---|---|---|
| **A (lean)** — clip the ground cell at the WATER POLYGON exactly, the way a buried volume already clips it (CE-3599: `CutsCell` + `AddClipped`, "a whole-cell drop would open a hole wider than the doorway") | the river is cut at its banks, no wider, no narrower; ONE cut mechanism for volumes and water | every water scenario's navmesh moves (re-run the water / bridge / naval suites); the clip allocates on cells a polygon touches (bake time, cold) |
| B — keep the centre test, close the water's cells to a move that may not swim with an AREA over the polygon (the band's `ShallowArea` stamp, extended to flat water) | the mesh stays; the bank strip becomes closed area | a second mechanism beside the cut (ruling 9); the lost dry bank (72–75) stays lost |

**Claim table (lean A):** whole-cell centre cut — ✅ `TerrainWorldMesh.cs:15, :371-377`; cells = the height grid — ✅ `:218-222` (basic-desert `cellsize 10`); men in the band at z 0 — ✅ probe of `tut-13-bridging` (CE-6614 row); the clip mechanism exists — ✅ `AddClipped` (CE-3599); the design wants nobody in the water on a plain move — ✅ `DESIGN_Swimmers_On_The_Navmesh` case `nv-unordered-no-swim`; what would change the lean: a measured bake-time cost the clip cannot afford.

**State:** SKIPPED — needs decision. Nothing built. `tut-13-bridging`'s realism row R1 stays red on it (correctly).

**DECIDED `2026-12-24` (user, via coordinator: *"approve the cutting the ground at water's edge. backend is busy, drone lane seems idle, it could take it."*): option A — R-4438. ⭐ Built by the DRONE lane ([handoff](HANDOFF_Coordinator_To_Drone_Bank_Cut.md)), not ui; T13's R1 stays red until drone's note says re-run it.**

**⛔ RETRACTED `2026-12-24` (ui) — the claim table's "basic-desert `cellsize 10`" was WRONG.** I read `assets/terrain/basic-desert/basic-desert.height.asc` (the 10 m SOURCE grid); the ground mesh is built from the imported `.heights` grid, which is **1.0 m** (drone measured its `HRTH` header: 601 × 601 posts — [NOTE](NOTE_Drone_To_Coordinator_And_Ui_CE6614_T13_Premise.md)). ⇒ the half-cell error is ≤ 0.5 m, and the T13 leader 1.9 m inside the water stands on a cell that was ALREADY dropped. The cut (R-4438, built by drone `848e94b2f9`) is still right for its own reason; ⛔ it is not the cause of R1. ui re-probes R1 (what is he standing on, may his move wade) — row CE-6614.

## CE-6636 — may a RECOVERY load admit a half-built rule? *(ui, `2026-12-25`; found walking T21)*

**DECIDED `2026-12-26` (user: *"approved, go with your leans"*): A + B's visible refusal** — a RECOVERY load (`RecoverAutosave = true` only) admits a rule with problems DISABLED and lists them in Problems; the normal load stays strict; the Start screen says why a load was refused (needs the orchestrator → editor "last load failed" channel — built by ui as a said cross-lane edit, backend told by note).

**Question:** an autosave holding a rule the author was still filling (no condition, a step with no macro) is refused whole by the scenario load
(`ScenarioLoadStep.cs:189`, *N behaviour problem(s) — the load is refused*), and *Recover* silently does nothing — the work since the last save is lost.
**Options:** A — a RECOVERY load (only `RecoverAutosave = true`) admits a rule with problems DISABLED and lists them in the Problems window; the normal
load stays strict · B — keep the load strict everywhere; only make the refusal VISIBLE (the Start screen says why) · C — never autosave a rule with problems.
**Lean: A + the visible refusal of B.** The author was mid-edit by definition; a strict normal load still guards every saved scenario. Blast radius: the
load step's behaviour check (shared, backend-owned) gains a recovery mode — hence asking. ⏸ Until decided, ui builds only B's visible refusal. ⚠ Measured since (tracker row): B is itself cross-lane — the refusal's reason never reaches the UI (only `EditorDirector` reads `ClusterOpCompletedEvent`; a failed load's error is cleared on reaching Idle) — so B needs a small orchestrator → editor "last load failed" channel (backend) before ui can show it.


## Batch of leans decided `2026-12-26` *(user: "approved, go with your leans")*

| id | decision |
|---|---|
| CE-6639 | ⭐ BUILD: attribute `Lights.Discipline` (vocabulary + id + compiler + handler, as `Weapon.HeldItem`) and a Unit-tab *Lights* choice shown for a vehicle whose type has light groups (cross-lane: Fdp.Toolkits, said) |
| CE-6656 | ⛔ NOT NOW: no browser step in `checks.json`; the bUnit rails (`Hrot.Training.Web.Tests`) guard the pages; reopen when a page regression slips past them |
| CE-6592 houses | ⭐ BUILD: the house picks join the Terrain strip's *Buildings* family — design search + mockup first (R-4143) |
| CE-6592 rename | ⭐ BUILD: renaming a squad renames the members whose name still starts with the old squad name; a man's Playable slot follows his rename |
| CE-6592 minefield | ⛔ KEEP: a drawn area is picked by its outline (units inside stay clickable) — not a defect |
| CE-6592 storey in a pick | ⭐ BUILD: PgUp / PgDn choose a level during a location pick, with placement's wording — design search first |
| CE-6592 stochastic task name | ⭐ BUILD: *Add a task* shows the logical task name for a stochastic unit |
