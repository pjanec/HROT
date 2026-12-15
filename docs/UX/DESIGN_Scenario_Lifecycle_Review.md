<!--STATUS
state: LIVE
build-state: READY-TO-BUILD — ✅ Q1–Q13 APPROVED (R-4166; Q9 revised); dispatched in HANDOFF_Coordinator_To_Lanes_Lifecycle_Fixes.md
updated: 2026-12-13 (§2.11 the T1 walk on the merged build) (§2.10 the same walk in the 3-D MAP, prioritised P1/P2/P3: LC-34…LC-42, CE-4961…CE-4967) · 2026-12-13 (§2.9 the tutorial walk — a REAL walk of the editor, driven by injected input: LC-22…LC-33, CE-4950…CE-4959) · 2026-11-07 (first version — the user: "revise the whole process of creation a scenario … focus on the accessibility of user interface, on the practical stuff")
current-answer: §2 the walkthrough (findings by step) · ⭐ §2.9 the tutorial walk (2026-12-13, measured in the running editor) · ⭐ §2.10 the 3-D map walk with priorities · §3 the leans needing the user
stale-below: nothing
known-rot: none
known-conflict: AQ108 D20 ("no dirty indicator", on purpose) vs DESIGN_Edit_Mode_Undo U5 (a dirty flag) — LC-12 · R-4162 ("Save in Preview takes a checkpoint") vs a Preview is never recorded — LC-8
related-designs:
  - DESIGN_Bookmarks_And_Notes.md — LC-20 / E7: bookmarks and notes (a mark is the built checkpoint)
  - ../DESIGN_Recording_Storage.md — collecting the recordings at the end (archive / keep / discard), the picker listing archived runs too
  - docs/UX/DESIGN_Entity_Copy_Paste.md — the build design of LC-3 (Copy / Paste / Duplicate over the shared slice expansion)
  - docs/UX/DESIGN_Scenario_Presets.md — OWNS scenario presets and the preview with a preset: the answer to LC-11 (D8 re-scopes it)
  - DESIGN_Editing_UX.md — the programme this walks through end to end
  - DESIGN_New_Scenario_And_Recipe.md · ../DESIGN_Add_Entity_Picker.md · DESIGN_Map_Interaction.md — steps 1–2
  - DESIGN_Mission_Plan_Editor.md · DESIGN_Rule_Editor_UX.md · DESIGN_Initial_State.md · DESIGN_Details_Forms.md — steps 3–5
  - DESIGN_Edit_Mode_Undo.md · DESIGN_Edit_Framework.md · DESIGN_Action_Catalogue.md — steps 6–8
  - ../DESIGN_Replay_Time_Axis_And_Review.md — OWNS DAR / AAR (steps 9–12)
  - DESIGN_Seats_And_Hats.md — the window layout per seat (LC-15)
  - DESIGN_Replay_Browser_UX.md — LC-19
  - ../presentation/TUTORIAL_Editor_House_Defence.md — the video tutorial whose walk produced §2.9; each blocked take names its LC row
  - ../DESIGN_Unit_Intent.md — §10 P1 (a person's request becomes the intent on the brain's node) — the rule LC-24 breaks on the threaded editor
-->


# DESIGN — the scenario lifecycle, walked end to end for usability

## 0. Why

🔒 *"revise the whole process of creation a scenario, meaning starting from the empty scenario, then placing some entities, defining their
mission plans, defining the rules and objectives, setting initial conditions … saving … previewing it, going back, changing something, another
preview, then saving the final one, switching to live and running this live, doing DAR, back to live, end live, do AAR … focus on the
accessibility of user interface, on the practical stuff, if what we designed is actually practical and easy and intuitive to use."* (user, `2026-11-07`)

## 1. INVENTORY — how this was measured

Three read-only sweeps (authoring · rules / save / preview · live / DAR / AAR) over the designs above and the code, by grep and
`scripts/cbm.sh search_code` (the index answered for one sweep and was stale for another — those findings are grep-only). The surprising
claims were re-checked by hand: no entity copy / duplicate in code; `EntityAuthoring.cs:81` passes no name generator; `InstructorEnd.cs:16, :39`
disables *End* without an `instructor-end` rule; `RunNoteStatusBarSection.cs:23` vs `RunModeChoice.cs:370`. ⚠ Nothing was run (the MCP was
down); window layouts on screen are NOT verified.

Status column: **built** · **queued** (designed and in a running handoff) · **designed** (not dispatched) · **none** (no design).

## 2. The walkthrough

### 2.1 Start an empty scenario — mostly good

| # | finding | status | ⭐ lean |
|---|---|---|---|
| LC-1 | *New ▸ Blank, on a terrain* asks the name first, writes the file, fits the map to the terrain (`EditorSubsystem.cs:4051`, `TerrainFramingLayer`). ⚠ Then an empty map and an empty ORBAT with no hint what to do next | built | an empty-scenario hint on the map: *"Right-click the map ▸ Add Entity, or press A"* — gone after the first entity |

### 2.2 Place the force

| # | finding | status | ⭐ lean |
|---|---|---|---|
| LC-2 | ⭐ **every placed unit gets its type's name** — the placement takes a name generator, production passes none (`EntityAuthoring.cs:81`) ⇒ ten "Rifle squad"s; the ORBAT filter, conditions and `@Key` references become ambiguous | none | **numbered names by type and side** (*Rifle squad 1, 2 …*), unique in the scenario; renaming stays the Unit form's Name row |
| LC-3 | ⭐ **no Copy / Paste / Duplicate of an entity** (grep: none); the only substitute is *Save selection as macro* | ⏸ **ui, `2026-11-07` — design leaned, measured, awaiting a nod** (A5). ⭐ ONE path, every mode (user: *"why having two different ways?"*): **Copy** = `ScenarioSerializer.Serialize(…, onlyGuids)` in memory (`ScenarioSerializer.cs:167`; an outside reference is written as that entity's key). **Paste** = the MACRO EXPANDER's own route minus the file: `IScenarioEntityExtractor.Extract` (`MacroExpander.cs:120`) turns the slice into ordinary `EntityCreationRequest`s with the network ids PRE-ALLOCATED, so a reference BETWEEN copies (commander, embark, a plan's target) is remapped to the copy's new id before anything exists — multi-select by construction; a `Relocation` pass (`EntityRefRemap.cs:656`) moves EVERY positional leaf (transforms, waypoints, areas inside params) from the copy's anchor to the placed one, turned by the heading; each copy gets a fresh `EntityGuid` derived from the paste's id (as `EntityGuidDerivation` does for macro children), new mission task ids, and is NOT transient (saved with the scenario, unlike a macro child); each request goes through `Edits.Submit(EditOp.Create)` → `EntityCreation.RequestEntityCreation`, the tail every placement uses (R-145, `ScenarioSpawnAdapter.cs:477-508`) — so Edit and Live alike, one undo step in Edit (B-14), refused in Review by the gate. **Placement** — never on the originals: *Paste* / *Duplicate* (Ctrl+V / Ctrl+D) ARM a placement tool whose ghosts are the macro preview's own drawing (`MacroGhostDraw`): the group follows the cursor keeping its layout (anchor = the primary selected entity); ⭐ the SAME gesture as placing an entity (user, `2026-11-07`: *"Mouse wheel is reserved for map zoom … the same gesture as for placing the entities"*) — the one `PlacementSession` (V-5, CE-4309): PRESS places the anchor, DRAG turns the group about it with the ghosts still shown, RELEASE creates; a plain click keeps the group's own heading (⚠ a single entity's click faces north, CE-1017 — a pasted group keeps its layout instead); ⛔ no wheel (map zoom stays available while placing); Esc cancels; *Paste here* from the map menu places at the clicked point at once. ⛔ To measure while building: (a) how the extractor treats a reference to an entity OUTSIDE the slice (the expander resolves outside refs only for params) — it must resolve to the existing entity, never refuse; (b) whether the editor's own `INetworkIdAllocator` hands out ids a Live owner accepts as `PreAllocatedNetworkId` |
| LC-4 | side is chosen before placing (*Add Entity ▸ Friendly / Hostile / Neutral*) and changeable after — good. Repeat placement stays armed — good. ⚠ every unit faces north | built · heading drag queued (P3, behaviors) | — |
| LC-5 | ⭐ **the ORBAT cannot be built from loose units**: no *New group / HQ*, no commander field; groups come only from composite types. Dropping a unit on a NON-unit row silently means *embark* (`SharedOrbatPanel.cs:142-240`) | none (CAPABILITIES §14.2 ⏳) | ORBAT menu *New group here* (an empty HQ of a chosen echelon), a *Commander* row on the Unit form, and the drop says what it will do before release (*"Attach to 1st Platoon"* / *"Board Truck 2"*) |

### 2.3 Mission plans, rules, objectives, start state

| # | finding | status | ⭐ lean |
|---|---|---|---|
| LC-6 | ⭐ **a plan per unit, by hand** — no copy of a plan to other units, no apply-to-selection; only the group's commander plan (E6) | ✅ **built (L-14, CE-4314)**: *Copy plan* / *Paste plan* in the unit menu's Orders group (Edit and Live, orderable units), handled by `EntityDetailsBundle.RegisterPlanClipboard` over one `PlanClipboard` per host (every host with the mission facade, by construction); a paste on a unit inside the selection pastes onto the whole selection, else onto that unit; each gets `OrdersPlanEdits.CopyAsNew` (new task ids, all planned, the active task mapped) through `CommitMissionAsync` at its own base version. ⏳ the multi-selection Orders tab (*"3 units — same plan"*) not built | *Copy plan* / *Paste plan* as catalogue actions (onto a multi-selection: each gets its own copy); the Orders tab on a multi-selection shows *"3 units — same plan"* or *"different plans"* |
| LC-7 | creating an objective = *Rules ▸ + Add* → a flat menu of ENGINE names (Trigger, HoldArea, Count, HitRatio …) → a params form (`RuleAdd.cs:19`) | queued (RX5 / RX6 — behaviors: gallery, sentences, entry points) | the gallery is the first thing *+ Add* shows; the engine list moves under *More…* |
| — | start state rows (Aboard, Carries, Weapon, Knows about …) | built (U-23 / U-24) | — |

### 2.4 Save → Preview → back → change → Preview → save

| # | finding | status | ⭐ lean |
|---|---|---|---|
| LC-8 | ⭐ **Preview tells a lie**: the status bar says *"Running — edits are not saved unless you save"* (`RunNoteStatusBarSection.cs:23`) while Save is REFUSED in Preview (`RunModeChoice.cs:370`). And R-4162 says Save in Preview takes a checkpoint — but a Preview is never recorded, so there is nothing to checkpoint | built (wrong text) · ruling conflict | the note says **"Preview — changes are thrown away on Stop"**; Save in Preview stays refused with that reason; **amend R-4162: a checkpoint in Live only** |
| LC-9 | a fix made DURING Preview is lost on Stop, silently | none (AQ108 D11 allows edits) | keep the rule (Preview is throw-away) — LC-8's honest text is the fix; *"keep this change"* later only if asked for |
| LC-10 | ⭐ **testing minute 30 means watching minute 0–30 every iteration** — Preview always starts at the authored state, max 10× (`TransportIcons.cs:19`) | none | **"Run to …"** in Preview: as fast as the machine can until a time or an event (a phase begins, a rule fires), then pause |
| LC-11 | Preview takes no Run setup (variant / params) — only Live reuses the picker's | none | the Run setup lines on the mode indicator menu apply to Preview AND Live — ⭐ **SUPERSEDED `2026-11-07`** by [`DESIGN_Scenario_Presets.md`](DESIGN_Scenario_Presets.md) (presets; a preview loads its preset; D8: the split ▶ is the one picker) |
| LC-12 | ⭐ **no unsaved indicator, no autosave, and undo is never cleared** — `EditHistory` has no Clear (an undo after opening another scenario hits the wrong entities); AQ108 D20 rejected a dirty indicator, Undo U5 designs one; autosave D23 designed, CE-4099 open | undo clear + dirty flag queued (B-14) · autosave designed, not dispatched | **a dirty dot in the title** (U5 — supersede D20) and **autosave every 2 min with recovery** (D23) dispatched |
| LC-13 | ⭐ **no problems list** — a rule on a deleted unit, a unit with no brain or plan, an objective nobody can reach: found only when nothing happens in Preview (reason in the log) | none (old UXR-34 P0, AQ25 Q25-E never built) | **one Problems window** + a count on the toolbar: dangling references, rules whose subject is gone, units without side / brain, an objective on a side with no units; click = select the culprit. ⛔ never blocks Preview / Live |

### 2.5 Live → DAR → Live → End

| # | finding | status | ⭐ lean |
|---|---|---|---|
| LC-14 | going live = arm *Live* in the mode menu, then ▶; unsaved edits ⇒ *"Save and go live"* — good. ⚠ which mode ▶ starts is only in its tooltip | built | ▶ shows its mode in its own colour (green Live, violet Preview, amber DAR) |
| LC-15 | ⭐ **the instructor's windows start closed** — Rules, Mission summary, Game master, Game summary all `IsOpen = false` (`RulesBundle.cs:23-38`). ⚠ measured after the review: the end-of-exercise open (CE-4240, `EditorSubsystem.cs:314`, `:2638`) still exists but **only in the editor** — CGF / SimHost gained the windows through the bundle (T-1) but not this — and only on *Ended*, which ■ never reaches | built in part | ✏ **revised (R-4166):** ⛔ NOT by seat — 🔒 *"Window layouts are not controlled by seats. They are defined by the nodes and perspectives which is ok"*. The **RulesBundle** (every host that composes it) opens Mission summary ~~when Live starts and again~~ when the exercise ends; CE-4240's editor-only code moves into the bundle. ⛔ **SUPERSEDED `2026-12-12` (CE-6526)** — 🔒 user: *"the Mission Summary window after loading a scenario (which is a nonsense — must show only once when exercise ends)"*: Live STARTING opens nothing; Mission summary opens ONCE, when the exercise ends (`RulesBundle.WatchTheRun`, rail `TheRulesBundleTests.L2_MissionSummaryOpensOnlyWhenTheExerciseEnds_*`) |
| LC-16 | ⭐ **DAR is hidden and, for trainees, invisible**: entered only from the mode menu (*DAR — last 30 s / 2 min …*) or a timeline right-click; Player nodes replay it but show NO indicator (their time bar is suppressed, `PlayerApplication.cs:1563`) | none for the Player | a **⏪ Review** button beside ▶ (opens the same choices); Player HUD: a banner *"REVIEW — the exercise is paused"* for the whole DAR |
| LC-17 | ⭐ **two different "ends"**: *End exercise* is DISABLED unless the scenario has a rule keyed `instructor-end` (`InstructorEnd.cs:16`); ■ stops at once, with no result and no question | built (both) | *End exercise* ALWAYS works for an Instructor / Author: fires `instructor-end` when present, else ends with the result *"Ended by the instructor"*; ■ in Live asks *"End the exercise? / Keep running"* (one question, not two) |
| LC-18 | the debrief: Trainee debrief / Game summary appear only on Editor, CGF, Replay Browser — **not on the Player**; nothing opens them at the end | designed (Player HUD PH-6 / PH-7) | at the end: the instructor's layout opens Game summary; the Player opens its Trainee debrief |

### 2.6 AAR

| # | finding | status | ⭐ lean |
|---|---|---|---|
| LC-19 | in the editor, AAR is reachable five ways (the 8-s toast, the mode menu, ▶ on AAR, *File ▸ Open Exercise Recording…* with scenario / time / length rows) — good. ⛔ **the Replay Browser has no list**: only *Load .fdp…* over GUID-named per-node folders (`ReplayTimelinePanel.cs:618`) | none | the Replay Browser gets the SAME *Open Exercise Recording…* picker (`RecordingPickerLauncher`, one opener) |
| LC-20 | ⭐ **no bookmarks or notes during Live** (TE-4 not built) — the instructor's "remember this for the AAR" has nowhere to go | none (E7, not designed) | design E7: *Bookmark* (one key, a name optional) and *Note* on the timeline in Live, listed in DAR and AAR |
| LC-21 | recordings default to a TEMP folder (`$TMP/FDP_Temp`, `C:\FDP_Temp`, `OrchestrationConstants.cs:16-20`) | built | a fixed data folder by default (beside the scenarios); temp only when asked |

**LC-13 — the window, as built (L-6, CE-4318, behaviors):** `Hrot.Presentation/Windows/ProblemsWindow` over §2.7's `ScenarioProblems` — one row per
problem (`ScenarioProblems.Text`), a click selects the culprit through the host's one selection request (by network id); the checks run on a
1 s timer, never per frame, and the row strings are rebuilt only when the list CHANGED (a steady scan draws kept strings). `DrawToolbarCount`:
an amber ⚠ N on the main toolbar right after the time control (sort 15), nothing when there are none; a click opens the window. ⛔ Never blocks
Preview / Live (it only tells). Composed by the editor (authoring); ⏭ CGF and the Replay Browser do not compose it yet. Rails
`TheProblemsWindowTests` (rows, select, timer, a real frame).

**LC-16 as built (L-5, CE-4321, behaviors):** ⏪ **Review** — `MainToolbarTimeControlSection.ReviewChoices()` is the ONE list of a live run's DAR choices
(the mode menu's Live items now come from it); in Live the toolbar draws ⏪ (`TransportIcons.BtnShape.Rewind`, DAR amber) beside ▶ and its popup offers
those choices (greyed with the reason when the run is not recorded, D14). The Player's banner — `RunMode.ReviewBanner` — *"REVIEW — the exercise is
paused"*, amber, across the top on the foreground draw list whenever the node's run transport is in `TransportMode.Review`; drawn from
`PlayerApplication.DrawUI` (the Player's time bar stays suppressed). Rails: `MainToolbarTimeControlTests.CE4321_*`, `ColourIconsFrameRail.L5_*` (a real frame).

**LC-17 as built (L-3, CE-4322, behaviors):** `InstructorEnd.Of(world, blocked, withoutRule)` — with no `instructor-end` rule the End is AVAILABLE where the
station can create a one-shot and its seat may edit rules (`RuleEditorServicesFactory.SeatRefusal`: Instructor / Author); it runs `InstructorEnd.EndStep()`
(`EndExercise { reason: "Ended by the instructor" }`) through the Game master's one path (`GmOneShot.TriggerParamsJson` → the bundle's `CreateOneShot`). The
`RulesBundle` wires BOTH End controls (Rules toolbar, Mission summary) and hands the Rules window's End to the host's transport as its `IExerciseEnder`
(`ClusterTimeTransportAdapter.Ender`), by construction on every host that composes the bundle. ■ in Live then asks ONE question — *End the exercise?* — and
~~leaves Live once the end is in (the ender can no longer end), or after 180 frames~~ ⛔ **SUPERSEDED by R-2 (CE-3413, AQ108 §0 R2″)**: the world now STAYS in Live (*Live · ended*, derived), and
leaving is a second step, ⏏ *Close the session* (see below); no ender ⇒ today's ■ (leaves to editing). ⚠ **Deviation:** LC-17's second button *Keep
running* is the house confirmation's own Cancel (every run confirmation ends with it, `RunModeConfirmation.WithCancel`); the text says *"Cancel keeps it
running"*. Rails: `RunnableRulesTests.CE4322_*`, `TheOneTimeFacadeTests.CE4322_*`, `TheRulesBundleTests.CE4322_*`.

**LC-17 as built, step two (R-2, CE-3413, ui):** ■ → *End the exercise?* → `IExerciseEnder.End()` and **nothing else** — `_stopAfterEnd` / `StopLive` are gone from that path. **Live · ended** = `RunModeChoice.LiveEnded`
= `OperatingLive` + `IExerciseEnder.HasEnded` (`InstructorEndControl` → `ExerciseResult.PhaseOf(world) == Ended`), read once per frame in `Update`; no FSM state. There ▶ is greyed
(*"the exercise has ended — restart from a checkpoint to train again"*), ■ is ⏏ (`StopFaceNow`) → *Close the live session?* (*"This exercise of <scenario> is kept (mm:ss). Every station returns to the Start screen."*)
→ `ScenarioDoor.Leave(LeaveReason.Close)` (the master finalises the recording on the Idle unload) → *Keep this recording?* (CE-4100) and the *Exercise recorded* toast, both moved to this step.
The ▾ menu there (`EndedMenu`): Run again (`RunAgain`: raw `LoadForLive` of the same scenario → the briefing) · Restart from a checkpoint ▸ · DAR — look back… ▸ (`ReviewChoices`) · AAR — full replay of this exercise
(`ReplayEndedExercise`) · Close the session. ⏪ and ■ are greyed in the briefing (`LiveBriefing` = Live, paused, clock 0). ⚠ **Deviations:** the question's second sentence now says what happens (*"…the world stays paused at the end for the debrief"*) instead of *"returns to editing"*;
*"Exercise N"* is not shown (the inventory carries no exercise number); *Restart from a checkpoint ▸* is greyed — the live run's checkpoint list is not on the cluster view yet (hosts may set `RunModeChoice.CheckpointLabels` / `RestoreCheckpoint`).
Rails: `RunControlsSwitchNowTests.R2_*`, `TheOneTimeFacadeTests.CE4322_*`.

**LC-2 as built (L-4, CE-4312):** `EntityNames.Next(world, typeName, pending)` (Hrot.Common, beside `EntityCreation`) — `"<type> <n>"`, the lowest free `n` in the scenario; called by `ScenarioSpawnAdapter` after the side is applied, only for a unit still carrying its type's bare name. ⚠ One counter per name across sides (unique in the scenario, as LC-2 asks), not one per side.

### 2.7 LC-13 — the Problems checks, detailed *(backend, `2026-11-07`, L-6 / CE-4318)*

INVENTORY (`search_graph .*(Problem|Validator|Lint|ScenarioCheck|Issue).*` Class — 60 hits, every one an ASSET validator (BTree / HSM /
blueprint / animation); none walks a scenario's world; grep `ScenarioProblem` — none) ⇒ new, one class, read by every host.

```mermaid
classDiagram
  class ScenarioProblems { <<NEW · Fdp.Toolkits/Scenario>> Collect(world, List~ScenarioProblem~) int · Text(world, problem) }
  class ScenarioProblem { <<NEW struct>> Kind · Culprit : Entity · Other : int }
  class ObjectiveLinks { <<existing>> Subject · Parent }
  class ObjectiveStatus { <<existing>> DependsOn · ActsOn · VisibleSides · Role }
  class UnitRoster { <<existing>> SubordinateEntities }
  class EntityInfo { <<existing>> ForceId }
  class NetworkIdResolver { <<existing, the ONE resolver>> }
  ScenarioProblems ..> ObjectiveLinks
  ScenarioProblems ..> ObjectiveStatus
  ScenarioProblems ..> UnitRoster
  ScenarioProblems ..> EntityInfo
  ScenarioProblems ..> NetworkIdResolver
  ScenarioProblems --> ScenarioProblem : fills a reused list
```

```mermaid
sequenceDiagram
  participant W as the Problems window / toolbar count (ui)
  participant P as ScenarioProblems
  W->>P: Collect(world, list) - on a timer or an edit, never per frame
  P-->>W: the problems (kind, the culprit to select) into a reused list
  W->>P: Text(world, problem) - only for a row drawn
```

*What the picture shows: one pure reader over components that already exist; the window (ui) only draws the list and selects the culprit; nothing
gates Preview or Live.*

| check (`Kind`) | the problem | culprit (click selects) |
|---|---|---|
| `RuleSubjectGone` | a rule / objective's subject or parent (`ObjectiveLinks`) names an entity that is gone | the rule |
| `RuleLinkGone` | a rule it depends on / acts on (`ObjectiveStatus.DependsOn` / `ActsOn`) is gone | the rule |
| `RosterMemberGone` | a group's roster lists a member that is gone | the group |
| `MixedSides` | a group's members are not all on its side | the member |
| `ObjectiveSideEmpty` | an objective shown to one side (`VisibleSides`) that has no units | the objective |

| deviation from LC-13's list | why |
|---|---|
| *"a unit without side"* is checked as **MixedSides** | ⛔ undecidable as written: `ForceId.Neutral` is BOTH the default and a real side (civilians, armed civilians); the authoring error that IS detectable is a member on another side than its group |
| *"a unit without brain"* is NOT checked yet | whether a unit has a behaviour depends on its TKB template's default (`BehaviorTkbTranslator`), which a world-only reader cannot see; the Preview log already names a unit that starts nothing. ⏳ a later check with the TKB in hand |
| the Problems WINDOW and the toolbar count | ui's (the handoff: "ui window by whoever claims it"); backend ships the checks (`ScenarioProblems.Collect` / `Text`). ⏳ no HTTP route yet |

### 2.8 LC-10 — *Run to …*, as built *(backend, `2026-11-07`, L-7 / CE-4316 — the user approved option A)*

🔒 User, `2026-11-07`, on the question: *"A"* — the ACK-gated stepped run
with the frame cap lifted while it runs (B: several steps per barrier; C: a high time scale — rejected, it changes what happens).

⭐⭐ **SUPERSEDED IN PART, same day — A measured 0.3× (a step costs ~4 rendered frames).** 🔒 The user then ruled: on the NETWORKLESS editor node
a **TURBO** — many fixed steps per rendered frame, still deterministic, *"a documented exception… used only for these automatic fast skipping of
the beginning of the scenario"*; over the network the ACK-gated step stays, with a bigger quantum; and *"be able to set the frame size, the time
quantum, not to be limited to 1/60th"*. ⇒ `Start(at, until, stepSeconds)`: the step is a setting of each run, in (0, 1/6] s — default 1/60 on
turbo, 1/6 networked. 📄 The exception, its UML and its rule: [`DESIGN_Time_Architecture.md`](../blueprints/DESIGN_Time_Architecture.md) §20.
The diagrams below are the networked path (A), still the one any networked host takes.

```mermaid
classDiagram
  class RunToController { <<NEW · Hrot.Presentation/RunMode>> Start(atSeconds?, until?, stepSeconds?) · Tick() · Cancel() · IsRunning · Status · Step · IsTurbo }
  class FramePacing { <<NEW>> Register(setTargetFps, normal) · SetUnthrottled(on) }
  class ITimeTransportFacade { <<existing>> IsPaused · TotalTime · StepBy }
  class MasterSyncController { <<existing>> IsAwaitingStepAcks }
  class ConditionCache { <<existing>> Get(json) }
  class EditorSubsystem { <<existing>> Update ticks it · /sim/run-to }
  EditorSubsystem --> RunToController : turbo delegate TurboStep (networkless only, Time §20)
  RunToController --> ITimeTransportFacade : networked, one step per frame (default 1/6)
  RunToController --> MasterSyncController : the last step landed?
  RunToController --> FramePacing : cap lifted while running
  RunToController ..> ConditionCache : until (a phase begins, a rule fires)
```

```mermaid
sequenceDiagram
  participant U as the user / POST /sim/run-to
  participant R as RunToController
  participant T as the cluster transport
  participant M as MasterSyncController
  U->>R: Start(12:00 or a condition)
  R->>R: frame cap lifted
  loop every frame
    R->>M: acks pending? clock moved since the last step?
    alt landed and not reached
      R->>T: StepBy(step)
    else reached / the condition holds / left Preview
      R->>R: stop, paused, cap restored
    end
  end
```

*What the pictures show: nothing new runs on the nodes — the run is the same deterministic ACK-gated step a ▶ at 1× is made of; only how often
the editor draws a frame changes.* Entry points: `POST /sim/run-to {seconds | condition | cancel, step}` (tool `run_to`) and `GET /sim/state` `runTo {running, status, step, turbo}`.
Rails: `RunToControllerTests` (unit, red-proven), `PreviewLifecycleRails.Run_to_stops_the_preview_at_the_time_paused` (the real editor; prints the measured rate).
⛔ SUPERSEDED: *"the mode-menu item is ui's — it calls `EditorSubsystem.RunTo.Start(...)`"* — built by behaviors (W-4, below), through `Request`, so it also runs from Edit.

#### 2.8a W-4 — the mode menu's *Run to …*, as built *(behaviors, `2026-11-07`; mockup [`run-to-visual.svg`](run-to-visual.svg), `scripts/gen-run-to-mockup.py`)*

```mermaid
classDiagram
  class MainToolbarTimeControlSection { <<existing>> ModeMenu() + Run to … / status / Stop Run to · OpenRunTo() · RunToTime(text) · RunToChoice(c) }
  class RunToController { <<existing>> + Request(at?, until?, step?) · IsStarting · CanStartFromEdit · World }
  class RunToChoices { <<NEW, pure>> TryParseTime(text) · Collect(world, phases, rules) }
  class RunModeChoice { <<existing>> + EnterPreviewPaused() }
  class IProvidesRunControls { <<existing>> + RunTo (default null) }
  class ShellTimeControlToolbar { <<existing>> Register(..., runTo) }
  class PlanConditionCache { <<existing>> PhaseBegins(link) }
  IProvidesRunControls <|.. EditorSubsystem : RunTo = its controller
  ShellTimeControlToolbar --> MainToolbarTimeControlSection : runTo (LocalWindowController passes owner.RunTo)
  MainToolbarTimeControlSection --> RunToController : Request
  MainToolbarTimeControlSection ..> RunToChoices : on the popup's open only
  RunToChoices ..> PlanConditionCache : a phase / a rule = FireCount > 0
  RunToController --> RunModeChoice : enterPreview = EnterPreviewPaused (the editor wires it)
```
*What the picture shows that prose hid: the menu adds no second way into Preview or into the run — from Edit it is the run choice's own
dry run (paused, deterministic), and the run is backend's controller; the presets are the condition language's one "has fired" shape, read
once when the popup opens.*

```mermaid
sequenceDiagram
  participant U as the user (mode menu ▸ Run to … ▸ 10:00 ▸ Run)
  participant S as MainToolbarTimeControlSection
  participant R as RunToController
  participant C as RunModeChoice
  U->>S: RunToTime("10:00")
  S->>R: Request(600, null)
  R->>C: EnterPreviewPaused() (Edit only, armed mode unchanged)
  loop every frame (Tick)
    R->>R: waiting: the Preview up and paused? (gives up after 1800 frames)
  end
  R->>R: Start(600) — then the run as in §2.8, paused at 10:00
```

| decision | why |
|---|---|
| from Edit through `RunModeChoice.EnterPreviewPaused` (the dry run's deterministic entry), whatever is armed | Run to is a Preview by definition (R-4166); ⛔ the armed mode is not changed (R1) and never a Live load |
| the wait lives in `RunToController.Request` (one owner), not in the menu | the HTTP route can take the same path; the menu only asks |
| a bare number is MINUTES; `m:ss` / `h:mm:ss` as the clock shows | *"Run to 10:00"* reads as the clock; greyed with the reason when not ahead of the clock |
| *When a rule fires* lists triggers only (`ObjectiveStatus.Kind == Trigger`, phase 0); phases are listed by number | an objective does not fire; a phase IS a trigger (P-6) |
| ⚠ deviation from the mockup: the popup's title is a drawn strip, not a window title bar | an ImGui popup has none; it opens under the mode indicator as drawn |

Rails: `RunToControllerTests.W4_*` (from Edit: Preview asked once, nothing steps until it is up, then the same 6-step run; cancel while
starting; the refusals; give-up after `EnterPreviewFrames`; the time parse) · `MainToolbarTimeControlTests.W4_*` (offered in Edit / Preview
only, under a separator, the violet hourglass; from Edit the dry-run Enter is `Deterministic`, armed Live stays Live, no Live load; the
status + *Stop Run to*; the time checked against the clock; the presets; the menu and the popup on a real frame — `HROT_RAIL_SHOTS`).

### 2.9 The tutorial walk — measured in the RUNNING editor *(coordinator, `2026-12-13`; R-4390)*

🔒 User, `2026-12-13`: *"the scenarios were authored by AI agents only so there will be lots of stuff not exposed to human operator or implemented
in some user unfriendly way … the audit of how UI offers editing of stuff (especially the behavior editing) is advisable"*. ⭐ Unlike §2 (read from
code), this walk DROVE the editor: `--mode editor` under Xvfb, every gesture an injected mouse / key event (`POST /ui/input`), every claim a frame
or the saved file. Script: [`TUTORIAL_Editor_House_Defence.md`](../presentation/TUTORIAL_Editor_House_Defence.md) T1 on `demo-city-green`.
⚠ Injected input cannot DRAG (the ORBAT drop and the map's middle-drag were not walked).

| # | step | measured | tracker · lane |
|---|---|---|---|
| LC-22 | ⭐⭐ squad gets a member | ⛔ a squad placed from *Add Entity* (or *New group…*) comes with NO `UnitRoster` ⇒ *Commander…* refuses it *"only a unit commands"* (`HrotForms.cs:552`) and the ORBAT offers it as no drop target (`ScenarioOrbatAdapter.cs:174`) — **an empty squad can never take its first man**. `CmdAssignSubordinate` itself creates the roster (measured), so only the UI rule is wrong. The rail hand-adds a roster (`TheUnitFormDrawsTests.cs:845`) — blind | ✅ **FIXED `2026-12-13` (`9d0fd3cffc`)**: ONE predicate `UnitFacts.TakesMembers` (UnitRoster OR UnitEntity — a TKB composite is a unit with no roster until its first man) used by *Commander…* and the ORBAT drop target; rails `CE4950_*` replace the blind roster hand-add | CE-4950 · ui |
| LC-23 | ⭐⭐ a member's role | ✅ **FIXED `2026-12-13` (ui, CE-4951; [Details Forms §7.1](DESIGN_Details_Forms.md))** — ⛔ *was:* no UI sets leader / machine gunner / wingman: an attach wrote `Undefined` (`Edits.cs:230`); the Unit form had no role row. ⭐ *Now:* the role rides `EditOp.SetCommander`; an attach (Commander… AND an ORBAT drop) arrives with the role his kit gives him (the first man of an empty unit leads it); the Unit form's *Role* row (under Commander) changes it; the saved file holds it | CE-4951 · ui |
| LC-24 | ⭐⭐⭐ Brain tab ▸ Assign (task, SOP, ROE) | ⛔ *Apply* says *"Applied SquadDefend."*, the panel still says *Runs: (none)*, no pending marker, the picked position resets to 0, and the SAVED FILE has no task. The section edits the presentation world A (`EditorSubsystem.cs:2296`) by a direct `UnitIntents.Replace`, and nothing carries `UnitIntent` to S — against [Unit Intent §10 P1](../DESIGN_Unit_Intent.md) (*"becomes that unit's `UnitIntent` on the node that runs its brain"*). The threaded editor is the default (R-4224). ⚠ Not yet re-run with `HROT_THREADED_KERNEL=0` · ✅ **FIXED `2026-12-13` (backend, CE-4952)**: every person's intent write — the Brain tab's Assign and its undo, its blueprint params, the rule editor's apply, and the map / wheel orders' direct writes (`EntityOrders`) — runs on the world that runs the brain through the ONE UI→simulation path (`SimJobs.Run`, N-1; CE-11060's precedent); the undo's before / after are read on S | CE-4952 · backend |
| LC-25 | a squad with its men | ⛔ composite unit types are `AutoCreateChildren = false` (`NedTkbCatalog.cs:1789`) and no macro places a plain squad (picker ▸ Macros ▸ *squad*: only an evaluation `SquadLeader`) ⇒ a squad = ten placements and ten attaches. Add Entity §2's planned *with crew* is the hook | CE-4953 · backend + ui |
| LC-26 | ⭐⭐ choosing a task | ⛔ the Brain tab's task / SOP combo is a RAW tree — *Animals*, *Demos*, *Operator*, *Sop* folders, *Engineer* and *Engineers*, `[BTree]` / `[HSM]` tags, code names (`SquadDefend`), `CompanyDefend` offered to a lone rifleman — while the Orders tab's task picker (R-4184) filters by fit, hides demos, shows words, a description and the params. Two pickers for one concept (ruling 9); SOP drawn above the task; *"drive no channel"*, *"Set by: Unmarked"* | ✅ **FIXED `2026-12-13` (`15485c00b4`)**: the task row opens `TaskPicker.OpenFor` — the SAME entry as *+ Add task* (rail compares the two pickers row for row); section *What he does* above *Standing procedure (SOP)*; the two phrases gone. ⚠ the picker still shows extra root folders (*Civilian / Engineers / Insurgent*) → CE-6548; the SOP row keeps the folder tree | CE-4954 · ui |
| LC-27 | the params form | ⛔ unset numbers shown as `0` (Search radius, Speed, Arrival radius) with no unit and no help on hover; *Pick on map* clipped at the panel edge; *Lights* on a soldier's Move; Attack shows Target AND Position with no "one or the other"; *Hold the line*'s *Reach* / *Hold* unexplained | ✅ **FIXED `2026-12-13` (`a98af90df3`)**: units, hover help (DTO doc), *default* at 0, "A (or b)" labels, *Lights* hidden for a man, the place row wraps (no clipped Pick Map); ⚠ *Hold the line*'s *Reach* / *Hold* are explained only if their DTO has a doc summary | CE-4955 · ui |
| LC-28 | keys after a picker / menu | ✅ **FIXED `2026-12-13` (CE-4956, ui):** measured live — a click on a window (the picker's *Place on map*, a menu row) takes the keyboard from the map, and the tool it armed read nothing; an armed modal tool now asks for the keyboard (`ToolController` → `KeyboardFocus.RequestMap`, applied by the `KeyRouter` after that frame's click; `GET /ui/input` shows `imgui.mapHasKeyboard`). Injected keys DO reach the map. · was: ⚠ after *Place on map* PgUp did not change the level and Esc did not end the tool until the map was clicked (middle button); Esc did not cancel *Rotate* — right-click did. ⚠ Injected keys — confirm with a person before fixing | CE-4956 · ui |
| LC-29 | clicking near units | ⛔ labels of five entities within 50 m overlap; a click at one unit's point selects a NEIGHBOUR whose label covers it (a click at the squad's point selected the soldier) — the picks (Commander…, target) inherit it | ✅ **FIXED `2026-12-13` (`804039c8f0`)**: ONE pick rule — the nearest unit POINT wins, a label only when no point is near (tool / vertex handles keep layer priority); overlapping cards rise above each other (declutter). ⚠ not walked live; the production cover of the squad's point was modelled, not reproduced | CE-4957 · ui |
| LC-30 | polish (each small) | the empty-scenario hint draws `▸` as `?` (already `CE-5005`) and overlaps the placement tooltip · `(HROT)` in names and filter chips · animals under *Soldiers* · tiles reorder by recency inside a group · a refusal stays on the form after the selection changes · *Jump* on a task in Edit · *Crew & cargo: 8 seats free* on a rifleman · the open dialog titled *Open Asset* · the saved map view not restored on reopen · tooltip *Behavior: Idle (Tier 2)* · the squad's preview does not say it comes empty | ✅ **FIXED `2026-12-13` (`f2882c8de7`, 9 of 11)**: hint ASCII + aside while a tool is armed · `ShownName` (no `(HROT)`) · *Animals* group · stable tile order · list refusal cleared on selection change · *Jump* only Live · *Crew & cargo* not for a man who carries · no `(Tier N)` · squad preview *Men: none - it comes empty*. ⏳ the saved map view → `CE-6552` (nothing persists it); *Open Asset* → `CE-1028` | CE-4958 · ui |
| LC-31 | a lone defender | ⛔ the DESIGNED path is not reachable: a lone man's area order makes him a one-man squad (`CE-2375`, AQ104 A-1 R-2081, wired into `DefendAreaMapper`) — but his task picker offers no *Defend* (searched *defend*: nothing; `SquadDefend` / `CompanyDefend` only on the Brain tab's raw combo) ⇒ today the tutorial wraps him in a one-man squad by hand (as `bt-window-duel`) | ⛔ **STOPPED `2026-12-13` — behaviours' code:** Defend is fulfilled only by Unit-class plays (`SquadDefend`/`PlatoonDefend`/`CompanyDefend`); `OrderResolver` finds `<Class>Defend`, no `PersonDefend`; `DefendArea` is a mapper, not a picker brain. Needs a Person-class Defend behaviour (→ `OneManCommand`) | CE-4959 · ui (the offer) |
| LC-32 | orders in Edit | ✅ by design (Editing UX D15): the unit menu offers no Move / Attack in Edit; the Orders tab's *+ Add task* does — a plan of *Move* then *Attack* (target from a named list with side and distance) was saved and RAN: at 50 s the attacker had cleared the house | — |
| LC-33 | what works well | ✅ *New ▸ Blank, on a terrain* · the floor hint *level 1 of 2 · PgUp / PgDn* · the status bar's cursor x / y / lat-lon · the task picker's preview · the target list · Save | — |

### 2.10 The tutorial walk in the 3-D MAP — panels, menus, flow *(coordinator, `2026-12-13`; R-4391)*

🔒 User, `2026-12-13`: *"most users would use the HROT's 3d map for editing the scenario … focus the authoring on the 3d map mainly · 3d map
positioning and navigation are quite OK … focus on the UI panels, context menus and the overall flow · record the findings as tracked items …
prioritize the important stuff like ability to author the scenario at all — cosmetic stuff can wait"*. ⭐ Walked with the new drag (`CE-4960`).
**Priority:** **P1** = a step of authoring cannot be done · **P2** = it can, but a person stumbles or gets a wrong result · **P3** = looks / words.

| # | step | measured in 3-D | P | tracker · lane |
|---|---|---|---|---|
| LC-34 | ⭐⭐⭐ a man INSIDE a building | ⛔ in 3-D the placement takes the surface under the cursor — the ROOF (*Rifleman 3* placed at z 6.0 on a house-2f); PgUp / PgDn do nothing in 3-D and no *level n of m* hint shows ([Map Interaction](DESIGN_Map_Interaction.md) D16: *"in 3-D the click IS the level"*). ⇒ a defender at an upper window cannot be placed from the 3-D map. ⭐ Fix (R-4392): ✅ **FIXED `2026-12-13` (`7e18db6614`)** — PgUp / PgDn choose the floor while placing (hint worded *1st floor above ground (1 of 3)*, ghost + marker at that height) AND move a selected man a floor up / down (Add Entity D6c, one undo step), plus a *Level* row in his Details — ⛔ no cutaway, the renderer untouched. ⚠ the marker's lines are depth-tested: a man behind a SOLID wall shows only the hint text (CE-6551) | P1 | CE-4961 · ui |
| LC-35 | ⭐⭐ opening a scenario | ⛔ start screen ▸ *Recent ▸ Edit* (twice) and *Open scenario… ▸ Recent ▸ Open* loaded NOTHING; `POST /scenario/load/edit` loaded it at once — and only THEN a *"Recover unsaved changes from 10:07?"* modal appeared. ⚠ Likely the recovery question is asked where the Start screen does not draw it, so the open waits unseen — confirm | P1 | ✅ CE-4962 · ui — **FIXED by CE-6545 (`5409ecb940`), re-measured `2026-12-13`:** no longer reproduces; *Recent ▸ Edit* and *Open scenario… ▸ Open* show the *Recover* question at Start (`RunBusyView`), *Recover* opens the scenario; rail `CE4962_*` |
| LC-36 | ⭐⭐ the world after Recover + Undo | ⛔ after *Recover* and one Ctrl+Z, the squad and Rifleman 1 had LOST their `MissionPlanQueue` and `GET /entities` threw *"Entity(7) missing MissionPlanQueue"* on every call. Which of the two did it is not measured | P1 | CE-4963 · backend · ✅ **FIXED `2026-12-13` (backend, CE-4963, R-3127)**: not Recover — EVERY undo stripped every `NoScenario` component from every entity (the restore clears the world, the capture was authored-only); an undo step now captures every type, the ring 640 MiB |
| LC-37 | the ORBAT drop | ✅ **FIXED `2026-12-13` (CE-4964, ui):** `UnitFacts.SideRefusal` inside `ReparentRefusal` — the drop and *Commander…* refuse with *"Rifleman 2 is Hostile — Infantry Squad 2 is Friendly"* · was: ✅ the drag attaches (and Ctrl+Z undoes it) — ⛔ but a HOSTILE soldier was attached to a FRIENDLY squad with no question, role `Undefined` | P2 | CE-4964 · ui |
| LC-38 | a plan marker in 3-D | ✅ **FIXED `2026-12-13` (CE-4965, ui):** the 3-D pick ray stopped on the car; the handles are now also tested at the TERRAIN point under the pixel and win (`DebugGizmoLayer.FindTopmostWithHandles`) · was: ⛔ *Edit plan on the map* arms in 3-D, but a marker standing by an entity (a Move behind *Car 1*) cannot be grabbed: the hover is the car's (*"Car 1 · Health 150/150"*), the drag moves nothing | P2 | CE-4965 · ui |
| LC-39 | ⭐ the agent's map points in 3-D | ✅ **FIXED `2026-12-13` (CE-1998, ui):** `/view` and `/ui/map/menu {unit}` use `MapViewModeLayer.TryWorldToScreen` (2-D and 3-D; walked live) · was: ⛔ `GET /view`'s 3-D screen points (and so `POST /ui/map/menu {unit}`) are off by a constant (−102, −56) px — projected for the whole window, not the map's dock panel; the 2-D Y-flip is `CE-1998` | P2 | CE-1998 (extended) · ui |
| LC-40 | the debug API | ✅ **FIXED `2026-12-13` (CE-4966, backend):** ⛔ was: one entity missing a component makes `GET /entities` fail as a whole — it should list the rest and name the broken one | P2 | CE-4966 · backend · ✅ **FIXED `2026-12-13` (backend, CE-4966)**: the extraction guards each entity (`EntityStateExtractionService`): a translator that throws ⇒ that entity is listed with `error` and what reflection reads, the rest as usual |
| LC-41 | the picker's pictures | ⛔ **309 of 424** entity types have no atlas picture (pins, dashed boxes: aircraft, HMMWV variants, devices, units, …) · animals listed under *Soldiers* (rows in CE-4958) | P3 | CE-4967 · ui |
| LC-42 | what works in 3-D | ✅ the unit and ground menus are the 2-D ones · *Center View* from the ORBAT · *Edit plan on the map* arms · the ORBAT drag · Ctrl+Z · the ghost box and the status bar's x / y / z while placing | — | — |


### 2.11 The tutorial T1 walk on the merged build — after every gap fix *(coordinator, `2026-12-13`, at `8717714453`)*

Driven like a person (`POST /ui/input`, Xvfb, the editor's own windows): New scenario on `demo-city-green` → Ctrl+M (3-D) → right-click the house ▸
*Add Entity ▸ Friendly… ▸ Rifleman* ▸ PgDn to *"1st floor above ground (1 of 2)"* ▸ click (z = 3 m, 635.6, 69.8) → *Units ▸ Infantry Squad* with
*with its men* OFF ▸ the yard → ORBAT drag man ▸ squad (*SquadLeader* set by itself) → squad ▸ Orders ▸ *+ Add task* ▸ search *defend* ▸ *Squad defend*
▸ *Pick Map* the house ▸ Speed 2 ▸ Apply → *Hostile… ▸ Rifleman* in the street (652, 116) ▸ Orders ▸ *Attack* ▸ target *Rifleman 1* from the list ▸
Apply → Ctrl+S (the file holds all of it) → Preview.

| LC | ⭐ | finding | P | item |
|---|---|---|---|---|
| LC-43 | ⭐⭐⭐ | ⛔ **NO FIGHT** in the live Preview (the defender never fires; the attacker stands under him 100 s+). 📐 **MEASURED** (six variants, `scenario-regression.sh`, deterministic, 90 s, at `5d1b8b40e2`): the cause is the **search radius** — the UI-authored file (radius 0 = 30 m) ⇒ the defender never fires and loses; **radius 8 ⇒ he fires** and the fight is decided (with *Attack* the attacker wins; with window-duel's assault posture the window man wins). The rifleman type (200 vs 2002) and plan-task vs standing behaviour change nothing. ⇒ not a behaviour defect for the tutorial: set radius 8 (blocked by LC-44) | P1 | CE-4969 |
| LC-44 | ⭐⭐ | ⛔ *Squad defend*'s **Search radius** cannot be edited in the Orders tab: drawn greyed "0" (its doc: *0 = 30*), a click does not focus it, typing goes to the previously focused field — the radius `bt-window-duel` sets (8) is out of an author's reach | P1 | CE-4970 ✅ fixed `2026-12-14` (ui) |
| LC-45 | ⭐⭐ | ⛔ in 3-D, **Esc and right-click do not end the place tool** — its own hint says *"right-click or Esc: done"*; right-click opens the ground menu; only the Select arrow ends it | P2 | CE-4971 ✅ fixed `2026-12-14` (ui) |
| LC-46 | ⭐ | ⚠ a squad's *Orders — the unit's own* has no *Defend* (only by search, under *Combat*); *Company defend* / *Platoon defend* are offered to a squad; the task row reads the code name *"SquadDefend, then when done"* | P2 | CE-4972 ✅ fixed `2026-12-14` (ui) |
| LC-47 | | cosmetic: *"(HROT)"* still in the Attack target list; a man is offered himself as a target; a Hostile man's ORBAT icon is blue; every civilian lists *Weapons: Grenade*; a squad's Unit tab shows a soldier's rows (Weapon, In hand, Board…, Second man…) | P3 | CE-4973 ✅ fixed `2026-12-14` (ui) |

✅ **Works now, live:** the floor choice in 3-D (hint + PgUp / PgDn, the man at z 3) · every picker tile has a picture (units their NATO symbol, Hostile
the diamond) · *Animals* its own group · the *with its men* switch (remembered per session; the preview says *"comes empty"*) · the ORBAT drag
attaches and names the role · the task picker with plain words for a man · the target list (side, distance) · the plan saves and reloads into the
file · the hint text plain ASCII.

## 3. For the user — the decisions — ✅ ALL APPROVED (R-4166, user `2026-11-07`: *"Otherwise, all approved."*), Q9 as revised

| # | question | ⭐ lean |
|---|---|---|
| **Q1** | numbered names (LC-2) | yes, *type + number*, unique per scenario |
| **Q2** | Duplicate carries the plan and the start state (LC-3) | yes, everything authored |
| **Q3** | ORBAT building (LC-5) | *New group here* + a Commander row + the drop says what it does |
| **Q4** | Copy / Paste plan (LC-6) | yes, as catalogue actions on a multi-selection |
| **Q5** | Preview text + amend R-4162 (LC-8) | yes — a checkpoint is Live only |
| **Q6** | *Run to …* (LC-10) | yes — the biggest time-saver of the loop |
| **Q7** | a dirty dot + autosave (LC-12) — supersedes AQ108 D20 | yes |
| **Q8** | the Problems window (LC-13) | yes, never blocking |
| **Q9** ✏ | ~~Live opens the seat's windows~~ — the bundle opens Mission summary on Live and at the end on every host; the Player opens its Trainee debrief (LC-15, LC-18) | ✅ revised by the user |
| **Q10** | DAR: ⏪ Review button + the Player's banner (LC-16) | yes |
| **Q11** | *End exercise* always works; ■ asks once (LC-17) | yes |
| **Q12** | the Replay Browser's recording picker; recordings out of TEMP (LC-19, LC-21) | yes |
| **Q13** | bookmarks and notes (LC-20) — design E7 next | yes |

---
_coordinator lane, 2026-11-07_
