<!--STATUS
state: LIVE
build-state: ⭐ S3a DISPATCHED to backend 2026-11-02 (user: "ok lets delegate the scenario macros feature to the backend" — the hold is lifted; HANDOFF_Coordinator_To_Backend_Scenario_Macros_S3a.md) · §14 (SR-167…SR-176) ✅ accepted 2026-11-02 — READY-TO-BUILD after S0 + CE-4153 S9′ (accepted 2026-11-01: no reverse remap — authored refs are EntityLink, a rail, the migration writes GUIDs; DESIGN_Scenario_Entity_Keys.md S9′) — SR-146…SR-157 ✅ accepted 2026-11-01 (§9.y: the expander is the creation path's child branch) — slice S3 (§1); CE-4153 S9 (GUID file form) still a prerequisite
updated: 2026-11-01 (split out of docs/DESIGN_Scenario_Rules.md §8 / §9.1–§9.7 — a MOVE: every decision id, its wording, its approval and every user quote kept verbatim; no id renumbered)
current-answer: ⭐ §19.6 Repeat DROPPED (§19.4 withdrawn) · §19.5 the review of §19 — its revised decisions OVERRIDE §19.2 / §19.4 where they differ (crowds = a population area, ML-G3 with its men, SR-183 / SR-188 amended, ML-G5) · §19 the macro library · §19.4 the Repeat block — what to build next (ML-1…ML-10, LC-1…LC-5; ML-A…ML-D and ML-G1a…f APPROVED by the user 2026-12-28, then revised by §19.5 — the revisions await the user) · ⭐ §18 a macro's step args remap per instance (DESIGN 2026-11-30, CE-4769 — leans K-1…K-3 await the user) · ⭐ §17.1 the VariantForms holder (DESIGN 2026-11-07, CE-3374) · §15.4 the S3a debt as built (A1–A7) · §14 is fully ACCEPTED (2026-11-02): §14.4 preview SR-189, existing entities SR-190, transient look SR-191, member lines SR-192 · §14.3 placement as a solver query + many instances SR-184…SR-188 · §14.2 the user's answers (SR-177 withdrawn, SR-178 ✅, SR-179 superseded) + PLACEMENT (SR-180…SR-183 ✅) · §14.1 the four preconditions measured · §14 the critical review (SR-167…SR-176, ✅ accepted 2026-11-02) · §5.1 where a binding lives (SR-159…SR-166, ✅ accepted 2026-11-02 — §5.1.1 the example, §5.1.2 the generic binder + recording) · §10 relocation (SR-127, SR-131, SR-152…SR-157) · §9.y the gaps closed (SR-146…SR-151) · §0 what a macro is + SR-144 (the founding decision) · §1 the slice (S3) · §2 INVENTORY · §3 the model (class diagram) · §4 params,
  presets and their overrides (SR-27, SR-28, SR-32) · §5 the macro file, the instance, its bindings (SR-38…SR-43, SR-57, SR-69, SR-70) · §6 macro
  entities are full TRANSIENT entities (SR-42′, SR-44, SR-44a, SR-45) · §7 a macro is CLOSED (SR-58, SR-60) · §8 the three reference forms and
  RefKey (SR-63…SR-66, SR-68) · §9 expansion at load — the sequence, SR-80, GAP-1…GAP-5 · §10 relocation + the reference types (still in the
  rules doc §9.8) · §11 the rows that stayed in the rules doc · §12 retired ids · §13 where the old section numbers went
stale-below: §19.4 (the Repeat block — WITHDRAWN by §19.6) and §19.5's Repeat rows
known-rot: ⚠ the moved rows keep their ORIGINAL section references (§8.0, §9.3, §9.7 …) verbatim — those are DESIGN_Scenario_Rules.md's old
  numbers; §13 maps each to its section here (the rules doc's stubs forward them too). Every related design links back (2026-11-01).
known-conflict: none
related-designs:
  - docs/designs/city-life/DESIGN_City_Director.md — inserts the inject macros on its own (CE-13429); CE-13428 is the instructor's list of the same
  - designs/city-life/DESIGN_City_Pattern_Of_Life.md — population by zone and time; its crowds use §19.5's population area (ML-G4)
  - DESIGN_Civilians_And_Crowd_Control.md — OWNS CivilianHsm, the protest states and the crowd (by proximity) the protest population area uses
  - designs/animals/DESIGN_Animals.md — OWNS AnimalArea (AR-16, AB-9), the area population §19.5 generalises (ML-G4)
  - DESIGN_Add_Entity_Picker.md — §2k OWNS placing a unit with its men (CompositeMembers); ML-G3 brings it inside a macro
  - designs/city-life/PLAN_Living_City.md — OWNS when the Living City macros (§19.3 LC-1…LC-5) are built (its §5)
  - designs/urban-incident/DESIGN_Urban_Incident_Response.md — §19: the services/emergency-services macro (LC-1) and the incident injects (LC-2)
  - designs/training/DESIGN_Marksmanship_Training.md — §8: a shooting COURSE is a macro and the ShootingLane its instance (the same course on any lane); asks InsertMacro's heading to default to an @Key entity's heading (T-91)
  - docs/designs/group-maneuvers/DESIGN_City_Battle_Showcase.md — the ~1 000-man city battle: its M-1 adds company / platoon macros (the order of battle and the waves)
  - docs/UX/DESIGN_Entity_Copy_Paste.md — Copy / Paste SHARE the expander's core (SliceExpander): one extract + relocate + fresh ids for macros and paste
  - docs/UX/DESIGN_Scenario_Presets.md — OWNS scenario presets, CanSave and the preview with a preset; §17.1 here OWNS the variant holder it relies on
  - docs/DESIGN_Scenario_Rules.md — the RULES (objectives, triggers, the director, evaluation): the first USER of macros (`InsertMacro`, a director IS a macro — SR-99, a macro insertion reports its own completion — SR-96, bindings in a `do` entry — SR-94); still OWNS §9.8 relocation + the reference / place / orientation types until slice S0 lands, and the objective rows of its §8 / §9 (§11 here)
  - docs/DESIGN_Scenario_Entity_Keys.md — CE-4153 rev 2: STABLE entity GUIDs, derived for macro-made entities — the cross-scope reference (SR-62); its S9 (internal refs of saved components as GUIDs) is S3's prerequisite
  - docs/EXPLAINER_Scenario_Evaluation_And_Direction.md — §5 explains this design for a reader who does not know the code: how a macro works, is authored in the editor and is presented
  - docs/DESIGN_Node_Features.md — F-19: macro expansion is CORE, ⛔ never behind a feature switch (SR-144)
  - docs/DESIGN_Content_Layout.md — §2 OWNS the content folders (scenarios/, recipes/scenarios/) a macros/ folder joins (SR-38)
  - docs/DESIGN_Artifact_Staging.md — OWNS the prefetch (NAS → every node's staging) that SR-80 extends with the macros package
  - docs/DESIGN_Deterministic_Network_Ids.md — §11b OWNS network id allocation and the per-load re-allocation SR-45 / SR-50 rely on
  - docs/blueprints/Architect_Question_79_One_Ownership_Truth.md — §0.10 OWNS PartMetadata (the multi-instance part); §6 here explains why macro entities are NOT parts
  - docs/DESIGN_Entity_Hierarchy_Views.md — OWNS the tree views: the ORBAT stays the command tree (HV-1); a macro's entities are shown in its Scenario view (§14.2)
  - docs/DESIGN_Add_Entity_Picker.md — D6b OWNS SpawnHeight, the placement intent the creating node resolves; SR-180's PlacementResolver extends it to x, y
  - docs/DESIGN_Node_Roles_And_Policies.md — §7.3 OWNS IsTransient → ScenarioIgnoreTag (R-140) that macro entities reuse
  - docs/designs/training/DESIGN_Training_Data_And_Rules.md — §39 / §40 OWN the course macro navigation-level2 and episodes (several instances of one macro in one world); §18 here makes its triggers act on their OWN instance (CE-4769)
-->

# DESIGN — **scenario MACROS** *(a general mechanism: scenario-like files inserted as an entity and expanded on the creation path — forces, units, props, objectives, directors)*

> 🔒 **User, `2026-11-01`:** *"Scenario macros are definitely a separate feature."* — split out of `DESIGN_Scenario_Rules.md` (§8, §9.1–§9.7) the same day.

## 0. What a macro is

A **scenario macro** is a scenario-shaped file in `macros/` (`$meta` · `header` with its own `params` · `entities`) that a scenario — or another
macro, or a running trigger — inserts as ONE ordinary entity, the **macro instance** (`MacroInstance {macro, args}` + a `SimTransform` anchor).
Wherever that entity is created, the **Expander** on the entity creation path binds the macro's params into its entities, resolves their
references, relocates their literals to the anchor and creates them as ordinary TRANSIENT entities (own network id, own authority, never
saved); the file keeps only the instance and its args. A scenario with parameters IS a top-level macro — one principle at every level.

⭐ **Founding decision —**

⭐ **SR-144** ✅ `2026-11-01` — **macro expansion is CORE infrastructure, not part of the rules.** 🔒 user: *"Macro expansion is not part of scenario rules, is it? Isn't it a standalone feature which is usable in general, just being used by the rules system? So it should not be gated by scenario.rules. I think this is the core system feature."* ⭐ The `Expander` lives on the entity CREATION path (§9.7) and serves forces, units, props and events alike; the rules are one user of it (`InsertMacro`). ⇒ composed wherever entities are created, ⛔ never gated by `scenario.rules` (`DESIGN_Node_Features.md` F-19), and its slice (S3) does not depend on the rules' slices except for `InsertMacro`

> 🔒 **The quotes that introduced the mechanism** (were at the head of `DESIGN_Scenario_Rules.md` §9):
>
> 🔒 **User, `2026-10-31`:** *"Isn't that SOP name the name of the behavior that should evaluate the objective?"* · *"Could we generalize this
> package parameters into scenario parameters so we can get scenarios with parameters that looks like exactly the same principle as for
> packages."* · *"Scenario editor is now saving the whole scenario and i would keep it like that. Those packages might need to be a special type
> of assets, like scenario macros, stored likely in special folder. I would like to make this macros a general concept that is not used just
> for objective, because it might be used also for inserting whole parts of the scenarios."* · *"We need to store just the reference to the
> macro, which is itself living as an independent scenario-like assets in different folder."*

## 1. The slices — S3a (the core) and S3b (runtime, variants, director) *(split `2026-11-01`)*

| slice | builds | done when | prerequisites | build-state |
|---|---|---|---|---|
| **S3a — the macro CORE** *(split `2026-11-01`; §14 ✅ accepted `2026-11-02`; ⏸ ON HOLD `2026-11-02` — user: *"I think we are not yet ready for starting the Scenario macros implementation I will explain later. So please delete the handoff"*; the queued handoff was deleted)* | the `MacroInstance` TKB type (on the map, SR-70) · the macro FILE (`macros/`, header params SR-44 + the authored anchor SR-152 + `relocatable`) · the `Expander` = `CreateEntityRequestSystem`'s child branch with a second source (SR-146: bind · resolve · relocate · create, derived `macro:` GUIDs, fresh ids SR-151) · `ParamBindings` (SR-57) and `bind` maps (SR-129) · the validator in the prepare (SR-149) · `MacroExpansionStatus` (SR-96) · reconcile-by-GUID on an args / anchor edit (SR-150, SR-157) · RefKey's LEXICAL lookup in macro scope (SR-65) · the relocators (SR-154) · the macros package staged on EVERY node (SR-80, SR-148) · scenario-level params in the header (SR-41) + `--param` / HTTP | the same platoon macro placed twice, rotated, both expand and play on a cluster; a nested macro composes its transforms; a missing macro / wrong binding / cycle fails the load naming the path, nothing created; an args edit keeps ids and outside references; a pinned macro placed elsewhere is refused | S0 · CE-4153 S9′ | ⭐ **READY-TO-BUILD** — §14 fully accepted 2026-11-02 (⏸ on hold by the user until a go) |
| **S3b — macros at runtime, variants, the director** | `InsertMacro` (the trigger action, reads `MacroExpansionStatus`) · run variants (SR-101) + the run setup in the picker (AQ108 D24, ui) · `SetSkillAmplifier` (SR-100) · the counter-attack director as a macro (SR-99) | the director is a macro used by two scenarios with different params; variant 3 replays identically | S3a · rules S2 (the trigger runtime) | DESIGN-complete, after S2 |

⭐ The module picture — who registers the Expander and who calls it (the creation path, at load and at runtime `InsertMacro`) — is
`DESIGN_Scenario_Rules.md` §00.5; the Expander is composed wherever entities are created, ⛔ never behind any switch (there is no rules switch either — SR-145) (SR-144).

### 1.1 S3b — the instructor inserts an incident into the running exercise *(CE-13428, backend, `2027-01-01`; `build-state: BUILT` — as-built at the end of this section)*

🔒 User `2027-01-01`: *"best if some incidents could be human player induced … also those stuff should be triggerable at runtime from UI (by instructor)"*.

**INVENTORY** (graph + grep, `2027-01-01`): `search_graph` Class `.*(Inject|InsertMacro|MacroVerb|MacroPicker|Instructor).*` → 16 (none an instructor
inject; the relevant ones: `MacroVerbs` / `MacroInsertion` — the ONE insertion path, `MacroPickerEntries` — the macro listing, `InstructorEndControl`)
· Interface `.*(Inject|Macro|Instructor).*` → 2 (`IMacroLibrary`, `IInstructorService` — the training service, not this) · grep: ⭐ the
**Game master** window (CE-4243, `DESIGN_Rules_View_UI.md` §8 GM-1…GM-5) already runs ANY shared action by hand as a one-shot rule
(`GmOneShot` → a transient trigger through the host's creation path) — `InsertMacro` included, with its macro picker (CE-6637) and the point pick of
its `At` (the map-pick broker). ⇒ ⭐ the instructor's inject is an **`InsertMacro` one-shot through the Game master** — what is missing is the
shortcut (the incident list), an HTTP route and a `do` row. ⛔ No second insertion path.

```mermaid
classDiagram
    direction LR
    class GmOneShot { <<existing, Hrot.Presentation>> TriggerParamsJson(step) · +IncidentStep(macro, at, heading) NEW · +Create(creation, json) NEW (RulesBundle's body moved) }
    class GameMasterWindow { <<existing>> Run(step) · +Incidents row NEW: one button per inject macro ⇒ the form holds InsertMacro }
    class RulesBundle { <<existing>> CreateOneShot ⇒ GmOneShot.Create }
    class IncidentCatalog { NEW, Hrot.Editor.AiShared · Injects() ⇒ macros/inject/*, with the macro's What line }
    class DebugApiService { <<existing>> +InsertIncident(body) NEW · +Incidents() NEW }
    class EditorVerifyWorld { <<existing>> +InsertIncident(body) NEW ⇒ the service }
    class MacroVerbs { <<existing>> InsertMacro ⇒ MacroInsertion.Request }
    GameMasterWindow --> GmOneShot : Run ⇒ createOneShot
    RulesBundle --> GmOneShot : Create
    DebugApiService --> GmOneShot : IncidentStep + Create
    DebugApiService --> IncidentCatalog
    GameMasterWindow --> IncidentCatalog : the buttons
    EditorVerifyWorld --> DebugApiService : the do row
    GmOneShot ..> MacroVerbs : the one-shot rule runs InsertMacro
```
*What the picture shows: every way in — the button, `POST /incidents/insert`, a `checks.json` `incident` do row — ends in the SAME one-shot rule
(`GmOneShot.Create`), which runs the existing `InsertMacro` verb; the inserted incident expands through the creation path like any macro (SR-27).*

```mermaid
sequenceDiagram
    participant I as Instructor (Game master ▸ Incidents) / POST /incidents/insert / do row
    participant G as GmOneShot.Create
    participant C as EntityCreation (the host's one path)
    participant T as the one-shot trigger (Rules ▸ Game master (live))
    participant V as InsertMacro → MacroInsertion.Request
    participant X as the Expander (creation path)
    I->>G: IncidentStep("inject/incident-car-bomb", at, heading)
    G->>C: a TRANSIENT Trigger, when ScenarioTime ≥ 0, do [InsertMacro], maxFires 1
    C->>T: created, fires on its next tick
    T->>V: InsertMacro { Macro, At, Heading }
    V->>X: MacroInstanceRequest
    X-->>T: MacroExpansionStatus Done — the incident's own triggers run (the fuse, the emergency call)
```

**Mockup** (R-4143; scope: the new Incidents row only): [`docs/UX/instructor-injects-visual.svg`](UX/instructor-injects-visual.svg) — `scripts/gen-instructor-injects-mockup.py`.

| decision | why |
|---|---|
| the gate is the **run** (`InstructorEnd.RunRefusal`: Live and started), as the instructor's End | ⛔ not "an objective exists" (the Game master's own gate): a scenario with no rule would refuse a legal inject |
| `Incidents` lists `macros/inject/` only | the injects are the incident macros the instructor may drop in; any other macro stays in the full picker |
| the do row `{"incident": {"macro", "at", "heading"}}` needs `"$doOrdersAreOperatorInputs"` | the instructor's input IS the test (CE-2618) |

**AS BUILT** *(backend, `2027-01-01`)* — matches the diagrams; what they do not say:

| | |
|---|---|
| the one path | `GmOneShot.IncidentStep` (`InsertMacro { Macro, At, Heading, ArgsRef -1 }`) + `GmOneShot.Create` (the transient trigger — `RulesBundle.CreateOneShot`'s body moved there, so the Game master and `POST /incidents/insert` create it the same way) |
| the Game master | `Incidents` (from `IncidentCatalog`, the macro picker's own enumeration filtered to `inject/`) draws a row of `GlyphLabelButton`s (shared out of `DeviceForm`); a click `FillIncident`s the form; `RunRefusal` (set by `RulesBundle` = `InstructorEnd.RunRefusal`) replaces the "a rule exists" proxy where the host gives one |
| HTTP | `GET /incidents` · `POST /incidents/insert {macro, at, heading?}` (cluster-gated like every mutation route) |
| the do row | `{"incident": {…}}` → `IVerifyWorld.InsertIncident` → the service method (editor) / the route (cluster); the scenario must be `"live": true` — a Preview is refused, as an instructor's is |
| ⚠ **found on the way — CE-3944** | a car bomb inserted AT RUNTIME never made its emergency call: the blast's crater lowered the instance marker 0.7 m, `SameAnchor` read that as the author moving it (SR-157), the macro was re-placed and its WAITING Emergency call re-hosted (Armed again, the Fuse already Achieved ⇒ no edge ⇒ never fired). ⭐ `SameAnchor` now compares the ground plane + heading. ⚠ **Left open:** a reconcile that rewrites a trigger mid-wait still restarts it (an args edit during a run) — see CE-3944 |
| ⭐ **CE-15055** *(drone, `2027-01-01`, found walking tutorial T119)* | the click on an incident also ARMS the map: the next click on it is its `At` (`GameMasterWindow.TakePlace`, through the window's own pick context), the step stands open at its heading, and *Run now* waits for the place (`PlaceRefusal`) — SUPERSEDES "the form's own map pick" in the picture: the pick was inside a folded step, and Run now took an incident with no place to the map's origin. ⛔ Only for `inject/` macros: any other `InsertMacro` keeps the form's rules. The incident's *What* is read from the macro's `header` (it was read beside it, so every tooltip and `GET /incidents` `what` was empty); the list is read when the window opens, not every frame; the top line never disappears, so the buttons do not move under the pointer |
| scenario | `scenarios/tests/ii-instructor-car-bomb` (the instructor drops the car bomb at 3 s; bursts at 24 s, a civilian hurt, the calls reach the HQ at 39 s) |

## 2. INVENTORY

⭐ The measurements moved with their rows (dated as measured, `2026-10-31`); this split ran no new query — it moved text. ⚠ coverage unchecked —
`check_index_coverage` is not available through the CLI.

### 2.1 Templates and layered params *(was §8.1 — the macro rows; the objective rows stayed in the rules doc §8.1)*

⭐ Queries (as named in §8.1): *(four measurements, `2026-10-31`: graph `.*(Template|Prefab|Recipe|EntityClass|Archetype|Composition).*` Class (35) + `.*(Parent|Hierarchy|ChildOf).*` Class (13) + grep; a throwaway probe; ⚠ coverage unchecked)*

| what exists | where | for objectives |
|---|---|---|
| ⭐⭐ **the TKB type is the one template applied at BOTH scenario load and runtime spawn** — `BehaviorProfileDto.DefaultSop` + `DefaultSopParamsJson`, applied by `BehaviorTkbTranslator.Inject` | `Tkb/Domain/BehaviorProfileDto.cs:44-49`; `BehaviorTkbTranslator.cs:113-125` | ⭐ the carrier of a block's DEFAULTS |
| ⭐⭐ **layered params = the user's principle, built** — DTO initializers ▸ asset `ParamsDefaultJson` ▸ the scenario / order JSON (only the keys it sends); scenario wins by origin rank | `DESIGN_Orders_Params_Entity_Classes.md` §13.10a (R-3001); `InitialBrainMaterializationSystem.cs:16-50` | ⭐ a block inserted with `{area, deadline}` overrides only those |
| ⭐⭐ **per-TYPE child entities, deterministic, rebuilt on every node, not saved** — the sensor pattern (`SensorChildFactory.EnsureTkbChild`, part ids 1000+i) | `PerceptionTkbTranslator.cs:78-80`; `SensorChildFactory.cs:13-44`; Sensors & Doctrine §4, §5.1 | ⭐ the shape for "every member of type X gets its evaluator" AND for expanding a block's template children |
| ⛔ no include / fragment mechanism; recipes are one-time copies | `ContentLayout.cs:91-109`; `DESIGN_Content_Layout.md` §2 | the block TEMPLATE is a new asset kind |

### 2.2 The scenario file and its derived entities *(was §9.1 "Measured")*

| fact | where | so |
|---|---|---|
| a scenario entity = a GUID key → components by name: `SimTransform`, `NetworkIdentity`, **`TkbIdentity {TkbType: 305}`** (the type — ⛔ there is no `Type` attribute), `EntityInfo {Name, ForceId}`, brain slots **`Behavior`** (task) / **`Sop`** as `{Name, Params (a JSON string), Origin}`; the file = `$meta` · `header` · `entities` | `scenarios/demos/platoons-and-vehicles/uc-urban-battle/scenario.json` | the type is `TkbIdentity`; an objective's evaluator sits in the `Behavior` (task) slot (SR-51) |
| a `.params.json` asset = `{AssetId, Name, Fields: [{Name, TypeId, DefaultJson, Comment}]}` → a generated DTO, defaults as initialisers | `assets/behaviors/Params/Tests/T41Params.params.json`; §13.10a | ⭐ the package / macro params type |
| ⭐⭐ **derived entities are already kept out of saves**: `ScenarioIgnoreTag` (the serializer skips the whole entity; 22 users) + `PartMetadata {ParentEntity, InstanceId}` (the parent + part id, also the wire key) — the sensor children use both (CE-3045: *"rebuilt … on load, so saving it too duplicated it"*) | `Fdp.Toolkits/Scenario/ScenarioIgnoreTag.cs`; `Replication/Components/PartMetadata.cs:14`; `SensorChildFactory.cs` | ⭐⭐ the answer to *"how do we know what came from a macro"* — the save exclusion is BUILT; `PartMetadata` is the wrong carrier for macro entities (§9.3) |

⭐ More measured tables sit beside the decisions they carry: §6 (parts vs transient entities, network ids, `EntityRefRemap`), §7 (names in
scenario tooling), and — for relocation — `DESIGN_Scenario_Rules.md` §9.8.1.

## 3. The model *(was §9.2)*

```mermaid
classDiagram
    direction LR
    class ScenarioFile { <<existing, + header.params>> header · entities (top level) }
    class MacroAsset { <<new asset kind, macros/ folder>> the SAME shape · header.params · entities }
    class MacroInstanceEntity { <<new TKB type, SAVED>> SimTransform anchor · MacroInstance(macro, args) · MacroExpansionStatus }
    class ParamBindings { <<new component, saved in the macro>> Component.field to macro param }
    class ExpandedEntity { <<ordinary entity, TRANSIENT>> own network id · ScenarioIgnoreTag · derived EntityGuid }
    ScenarioFile *-- MacroInstanceEntity : a top-level entity
    MacroInstanceEntity ..> MacroAsset : by name
    MacroAsset *-- ParamBindings
    MacroInstanceEntity ..> ExpandedEntity : expands into
    ExpandedEntity ..> MacroInstanceEntity : nested macros recurse
```

*What the picture shows that prose hid:* ONE file shape serves a scenario and a macro — both have a params declaration and entities — so a
scenario with parameters IS a top-level macro. What is saved is only the top-level entities and the macro-instance entities; every expanded
entity is created TRANSIENT (SR-42′) and carries the tag the serializer already skips.

## 4. Params, presets and their overrides *(was §8)*

> 🔒 **User, `2026-10-31`:** *"What I would like to avoid is to define the entities per every scenario, because the evaluation criteria might be
> common across multiple scenarios, common across multiple team members … It needs to be simple and reusable."* · *"Such a block, probably at
> every level … should need to come with its own parameters, and those entities and their objective would need to read and use those
> parameters … What is baked in is good as a default, but it always needs to be replaceable when inserted into the final place … This very
> principle is used for using behaviors on entities that the scenario can override the default parameters."* · *"Ticking cost should be no
> issue."* · *"If there are some runtime catalogs missing, we will simply make them a shared code."*

### 4.0 Why the override surface is FLAT *(was §8.0)*

⭐ measured: the existing override layering is FLAT — `BehaviorParams.OverlayFlat` merges top-level keys only (`DESIGN_Orders_Params_Entity_Classes.md` §13.10a). Macro params keep every override at the top level, so the existing mechanism serves unchanged; a deep merge into a child's nested args would be new code and ambiguous (arrays by index).

### 4.1 Decisions *(was §8.3 — SR-31 stayed in the rules doc)*

| # | decision | ⭐ current answer |
|---|---|---|
| **SR-27** | WHO expands — the entity CREATION path, not the scenario loader (`2026-10-31`) | ⚠ **wording superseded by SR-146 + SR-174 (§14)** — the EXPANDER is `CreateEntityRequestSystem`'s child branch, which runs only where a creation REQUEST is processed, ⛔ NOT the translator list (that also runs at ghost promotion, which would expand a second time); the principle stands: one path for scenario load AND runtime spawn alike ⇒ a macro inserted at load, by the instructor mid-run or by a trigger expands the same way, through one path. What it creates: ordinary transient entities (SR-42′). ⛔ rejected: expansion in `ScenarioLoadStep` — a macro spawned at runtime would not expand (two paths) |
| **SR-28** | how a child takes a macro's value (user, `2026-10-31`: *"The objectives inside a package can carry the values on their own, but they should be able to reference a parameter of the whole package instead of hard coding the values inside."*) | a child's value is EITHER a literal (fixed in the macro) OR bound to the enclosing macro's param (SR-40 / SR-57 `ParamBindings`, SR-129 `bind`). ⭐ The OVERRIDE surface is the macro's FLAT param list — exactly the existing `BehaviorParams.OverlayFlat` (DTO default ▸ macro default ▸ instance args, top-level keys only, §8.0) — so overriding never needs a deep merge into a child. ⇒ to make an inner literal overridable, the macro author PROMOTES it to a param. Applied once at expansion; a nested macro receives its args the same way (a binding refers only to the IMMEDIATE macro) |
| **SR-32** | one mechanism for every kind of preset | missions, objective sets, evaluation criteria, triggers / directors are all scenario MACROS (SR-38); a preset of a preset (e.g. `SeizeVillageFast` = `SeizeArea` with `deadline: 30 min` fixed) is a macro containing one macro instance with some args fixed — no inheritance mechanism |

### 4.2 Rejected — one line each *(was §8 — the macro lines; SR-29 / SR-36 and SR-30 stayed in the rules doc)*

- *A block-template asset `*.objective.json` (SR-25) / a package fragment file (SR-34) / a package as its own named behaviour with a package runner* — one scenario-like MACRO file serves every preset (SR-38), opened in the scenario editor.
- *Inserting a block as a `Sop: {"Name": "ObjectiveBlock"}` entry (SR-26)* — a macro instance is an ordinary entity (SR-39a).
- *`"^param"` strings inside typed fields (SR-35's first form)* — a float field cannot hold a string; the binding sits BESIDE the value (SR-57, SR-94, SR-129).
- *Expanded children as sensor-pattern part entities (SR-27's first lean)* — parts have no authority, life or save identity of their own (§9.3).

## 5. The macro file, the instance, its bindings *(was §9.2's rows + SR-57 from §9.4; SR-37 and SR-71 stayed in the rules doc)*

| # | decision | ⭐ current answer |
|---|---|---|
| **SR-38** | a macro asset | `macros/<name>/macro.json` (its own folder in `ContentLayout`, like `scenarios/` and `recipes/scenarios/`) — the SAME shape as `scenario.json` (`$meta` · `header` · `entities`) + `header.params` naming its `.params.json`. Authored by opening it in the scenario editor, which saves the whole file as today |
| **SR-39** | inserting a macro | a top-level scenario entity with a `MacroInstance {macro: "SeizeArea", args: {"area": "@Village", "side": "Blue", "deadline": "10:00"}}` component; the args override the params DTO's defaults key by key (`OverlayFlat`). Editable in the inspector as a params form over the macro's params type |
| **SR-39a** | ✅ the INSTANCE is an ordinary entity (user, `2026-10-31`: *"Couldn't a scenario macro be saved as an entity that gets replaced by the macro? … that would avoid the need for special treatment like insert or delete as adding and deleting entities is handled already. picking the macro file would be an edit on the parameters of that entity, again in the details panel"*) | a "Scenario macro" entity type, placed / deleted / moved / copied like any entity; selecting it shows in Details: the MACRO picker (the scenario picker over `macros/`) + the ARGS form built from the picked macro's `header.params` (defaults shown, overridable). Changing the macro or an arg re-expands that instance; deleting it removes its expanded entities ⇒ ⛔ no special insert / delete command |
| **SR-69** ✅ CONFIRMED `2026-10-31` (user: *"Group A confirmed."*) | positions inside a macro | ⭐ lean: RELATIVE to the instance entity's transform — a macro's entities are authored around its origin and the instance's position + heading place them, so one platoon macro can be dropped anywhere; an objective macro with no geometry ignores it |
| **SR-70** | ✅ CONFIRMED `2026-11-01` (user: *"References and macros approved."*) · the instance entity is on the MAP (user, `2026-10-31`: *"the scenario macro entity needs to have the position component as well to be displayed on the map and clickable from the map"*) | ✅ it carries a `SimTransform` — the anchor SR-69's relative positions use — and a map symbol of its own (a "macro" marker), so it is selected by a click and dragged like any entity; dragging it moves everything it expanded. ⭐ ORBAT: shown (it is on the map), its expanded entities beneath it. ⛔ unmeasured: how a non-unit positioned entity gets its symbol today (the visual family / `EntityClassShapeLibrary` path) |
| **SR-40** | binding a part's field to a macro param | stored as SR-57's `ParamBindings` (typed components) and SR-129's `bind` maps (JSON) — e.g. `"Behavior.Params.area": "area"` = *this entity's task param `area` takes the macro's `area`*. Flat (both sides are top-level names, SR-37's typed DTOs), applied after the literals at expansion |
| **SR-41** | scenario parameters | the scenario `header.params` names a params type; its args live in the header (or are passed by whoever starts the run); top-level entities `Bind` to them exactly as macro parts do ⇒ ONE principle at every level |
| **SR-43** | editing an expanded part in the editor | ⭐ v1: shown under its instance, READ-ONLY, with *"from macro SeizeArea — edit the macro or its args"*. ⏭ later: per-instance overrides of a part's field |
| **SR-57** ✅ CONFIRMED `2026-10-31` (user: *"Group A confirmed."*) | where a macro entity's BINDINGS are saved — user, `2026-10-31`: *"we might need a new field on the behavior intention component for those bindings, correct? Otherwise, they would not be saved in the scenario."* | ⭐ yes, a new saved field — but ⭐ NOT on the brain intent alone: a general macro binds OTHER components too (a unit's `EntityInfo.ForceId` ← `side`, its `SimTransform` position ← `position`, a child's `Behavior` params ← `area`). ⇒ ONE generic per-entity component `ParamBindings {"<Component>.<field path>": "<macro param>"}` (e.g. `"Behavior.Params.area": "area"`, `"EntityInfo.ForceId": "side"`), saved and loaded by its own scenario translator, so it round-trips when a macro file is opened and saved in the scenario editor; the expander applies it when instantiating and does NOT copy it onto the created entities. The brain slot record (`SavedBrainSlot {Name, Params, Origin}`) stays as it is |

**Measured `2026-11-02`** (§14.1): ① opening / saving under `macros/` — one resolver arm · ② the tree — SR-177 · ③ the map symbol — SR-178.

### 5.1 Where a binding LIVES so no editor can drop it *(`2026-11-02` — ✅ SR-159 … SR-163 ACCEPTED — user: *"Approved."*; amends SR-129; ⚠ SR-165 amended by SR-168, §14)*

> 🔒 **User, `2026-11-02`:** *"how do we handle this during the macro expansion? How does the loader know that some parts use parameter binding?
> And also, how are we going to save these bindings back to the scenario? How the editor who manages this predicate definition knows to save the
> bindings? Because if it doesn't know, if it doesn't keep the binding information together with the predicate, the next write will lose it."*

| measured `2026-11-02` | where |
|---|---|
| ⛔ the ONE params form HYDRATES the JSON into the typed params object and writes it back FROM that object — and the shared options *"ignore an unknown key"* ⇒ a `bind` key inside params JSON (SR-129 as written) is **LOST on the first save** | `Hrot.Presentation/Behavior/BehaviorParamsForm.cs:43-85` (`Hydrate`, `ToJson`); `Fdp.Toolkits/Behavior/BehaviorParams.cs:121-130` |
| no params / predicate DTO has a catch-all (`[JsonExtensionData]`) | grep over `ReplayBrowser/Search`, `MapDefinitions/Behavior` — none |
| SR-57's `ParamBindings` component is designed, not built | grep — no type |
| ⭐ the authored types already carry HOW a value was written, inside the value, and round-trip through the typed form (the `Ref` forms) | S0 — `RefSpec` (`DESIGN_Scenario_Rules.md` §9.8.11) |

⭐ **The rule:** a binding must live where the TYPED round-trip carries it — inside a type the editor of that value serialises, never as a stray
key it does not know. That gives exactly THREE homes, one per kind of value:

```mermaid
classDiagram
    direction LR
    class RefSpec { <<existing, S0>> Form · Key / Exact — gains Form = Param }
    class EntityLink { <<existing>> }
    class PointLink { <<existing>> }
    class AreaLink { <<existing>> }
    class BindableNode { <<NEW base, managed DTO trees>> Bind: name → param (keys = THIS node's property names) }
    class SearchPredicateDto { <<existing tree, gains the base>> }
    class ActionEntry { <<the do entry, SR-94>> act · args · Bind }
    class ParamBindings { <<NEW component, saved — SR-57>> field path → param }
    class ParamsForm { <<existing, the ONE form>> reads + writes ParamBindings for its slot }
    class PredicateBuilder { <<existing>> edits Bind with its node }
    class Expander { <<SR-146>> step ① bind applies all three }
    EntityLink *-- RefSpec
    PointLink *-- RefSpec
    AreaLink *-- RefSpec
    SearchPredicateDto --|> BindableNode
    ActionEntry --|> BindableNode
    ParamsForm ..> ParamBindings
    PredicateBuilder ..> BindableNode
    Expander ..> RefSpec : Form Param
    Expander ..> BindableNode : Bind
    Expander ..> ParamBindings
```

*What the picture shows that prose hid:* every binding is inside something TYPED that its own editor already round-trips — so the editor cannot
lose it, the loader finds it by type, and save writes it with no extra step.

| # | decision | ⭐ lean |
|---|---|---|
| **SR-159** | ① a REFERENCE value (entity, point, area) | the binding is a FORM of the value: `RefSpec.Form = Param`, `Key` = the param's name — JSON `"^area"` (SR-55's shorthand, now real). The type round-trips it through every hydrate / write like `"@Key"`; the editor's leaf shows *"bound to ^area"* (CE-4206's form switch gains *Param*). ⭐ The commonest macro params — subject, area, position, target — are all this case |
| **SR-160** | ② a node in a MANAGED DTO tree — a predicate node, a `do` entry | a typed `Bind` property on a shared base (`BindableNode`), keys = THAT node's own property names (`{"Min": "minDelay"}`) — ⭐ moving or reordering a node moves its bindings (SR-94's reason); the predicate builder and the `do`-list editor show a chip on the bound property and write `Bind` with the node. Supersedes SR-129's *"any JSON object may carry `bind`"* (an untyped key is exactly what a typed editor drops) |
| **SR-161** | ③ a field of an UNMANAGED params struct or a typed COMPONENT (scalars, enums, strings) | the per-entity component `ParamBindings` (SR-57): `"<Component>.<field path>" → param` (`"Behavior.Params.Speed": "speed"`, `"EntityInfo.ForceId": "side"`), field paths by NAME (params structs carry no arrays of bound scalars — a rail refuses an index in a path). ⭐ The ONE params form and the component editor READ it to draw the chip on that field and WRITE it on *Bind / Unbind*; they never put a binding into the params JSON. ⛔ A `bind` key inside params JSON is refused at load (it would be dropped by the next save) |
| **SR-162** | how the loader knows | ⭐ by TYPE, in the expansion's step ① (§10.1): the walker applies `RefSpec.Form = Param` leaves; the JSON walk applies every `Bind` of a `BindableNode`; `ParamBindings` is read per child entity. ⭐ The validator (SR-149) checks first: every bound name is a declared param of the macro (or scenario, SR-41) and its type fits the target (a `PointLink` ← a point param, a `float` ← a number). A binding is applied ONCE at expansion (SR-44); the live copy holds values only |
| **SR-163** | how it is saved | ⭐ nothing extra: ① and ② are inside values the serializer already writes; ③ is a saved component with its own translator. The EXPANDED children are transient and never saved (SR-42′) — the bindings live in the macro FILE, whose entities are edited unexpanded (literal defaults + bindings). ⭐ A RAIL round-trips a macro with all three kinds through hydrate → edit an unrelated field → commit → save → load and asserts every binding survives |

#### 5.1.1 Example — a macro file with all three kinds *(illustrative names; ⚠ the trigger's definition component is named in rules S2 — SR-97's record)*

```jsonc
// macros/forces/RedQRF/scenario.json — the scenario name "macros/forces/RedQRF" (SR-173, §14.1 ①)
{
  "header": {
    "kind": "macro",
    "anchor": { "position": [0, 0, 0], "heading": 0 },                       // SR-152
    "params": [                                                                // SR-44 — declared here, never compiled
      { "Name": "area",     "TypeId": "AreaLink", "Default": "@RedStaging" },
      { "Name": "speed",    "TypeId": "float",    "Default": 4.0 },
      { "Name": "side",     "TypeId": "ForceId",  "Default": "Hostile" },
      { "Name": "minDelay", "TypeId": "float",    "Default": 30 }
    ]
  },
  "entities": {
    "7b1e…": {                                                                // the squad leader
      "EntityInfo":   { "Name": "QRF lead", "ForceId": "Hostile" },            // literal = the value when the macro is opened alone
      "SimTransform": { "Position": [0, 0, 0], "Rotation": [0, 0, 0, 1] },
      "Behavior":     { "Name": "ClearArea",
                        "Params": "{\"Area\": \"^area\", \"Speed\": 4.0}" },   // ① "^area" — a FORM of the AreaLink value (SR-159)
      "ParamBindings": { "Bindings": {                                         // ③ scalars / enums the value type cannot hold (SR-161)
                          "Behavior.Params.Speed": "speed",
                          "EntityInfo.ForceId":    "side" } }
    },
    "c40a…": {                                                                // a trigger inside the macro
      "TriggerDefinition": {                                                   // the managed record (SR-97), typed DTOs
        "When": { "$type": "Compound", "Operator": "And", "Conditions": [
                  { "$type": "ScenarioTime", "Clock": "Elapsed", "Min": 30,
                    "Bind": { "Min": "minDelay" } },                           // ② a typed property of the NODE (SR-160)
                  { "$type": "OnEntity", "Ref": "^area", "Predicate": { "$type": "…" } } ] },
        "Do":   [ { "Act": "Message", "Args": { "Text": "QRF moving", "Seconds": 8 } },
                  { "Act": "Order",   "Args": { "Speed": 4.0 },
                    "Bind": { "Speed": "speed" } } ]                           // ② on the ENTRY (SR-94), never inside Args
      }
    }
  }
}
```

| case | who EDITS it | where the editor finds the binding | why the next save keeps it |
|---|---|---|---|
| ① `"^area"` | the params form's `AreaLink` leaf | IN the value — the leaf reads `RefSpec.Form == Param` and shows *"⛓ area"* | the form writes the typed value back, form included |
| ② `Bind` on a node / entry | the predicate builder · the `do`-list editor | a typed property of the node it is drawing — a chip on `Min` / `Speed` | the node (with its `Bind`) is what that editor serialises |
| ③ `ParamBindings` | ⭐ the params form and the component editor READ it; *Bind / Unbind* WRITES it (an ordinary component edit — undoable) | the entity's `ParamBindings` component, looked up by the path of the field being drawn (`"Behavior.Params.Speed"`) — the same field path the component editor already uses | the params form only ever writes `Params`; `ParamBindings` is a separate saved component it never overwrites |

**Rejected — one line each:**
- *`bind` keys inside the JSON (SR-129 as written)* — measured: the typed params form drops unknown keys on the first save.
- *`[JsonExtensionData]` on every DTO* — the binding would survive but no editor would SEE it; editing the bound field silently diverges from it.
- *A `Bindable<T>` wrapper on every bindable field* — every params struct and blob layout changes, ~36 bytes per field, for a minority of fields.
- *Path-keyed bindings for predicate nodes* — reordering conditions would break the paths (the SR-94 objection); the node carries its own.

#### 5.1.2 Applying bindings generically, and what is recorded *(`2026-11-02` — ✅ SR-164 … SR-166 ACCEPTED — user: *"Approved."*; ⚠ SR-165 amended by SR-168, §14)*

> 🔒 **User, `2026-11-02`:** *"It's not yet clear to me how I, in the editor, can pick that the field will be fed from a scenario macro parameter. or
> maybe basically from any kind of parameter, because for example the predicate conditions, I guess they are used in many other places … are the
> parameter expansion implemented in a somewhat generic way, like that when the JSON is deserialized, we pass to the deserializer some interface
> that provides the actual values for the parameters? How the components keeping the bindings are saved to the recordings? Are they managed
> components? … any managed component means that during the replay we will need to reinstantiate it … which increases the garbage collection
> pressure, and it's in general undesired."*

| measured `2026-11-02` | where |
|---|---|
| S0's ONE walker has an operation per leaf TYPE (`LeafApplier`: `Ref`, `Link`, `Point`, `PointLink`, `Area`, `Rotation`, `Bearing`) — it visits typed reference / place leaves, ⛔ not scalars | `Fdp.Toolkits/Replication/EntityRefRemap.cs:455-470` (backend) |
| the flight recorder writes a managed component as a DELTA — only when it changed since the previous tick; playback re-creates the object on those frames and on a keyframe / seek | `Fdp.Core/FlightRecorder/RecorderSystem.cs:24-40, :96-140, :283` |
| `DataPolicy.NoReplay` keeps a component out of the recorder and checkpoints | `Fdp.Core/DataPolicyAttribute.cs:41` |
| the condition language is shared by data breakpoints, the timeline's indexed lanes, the Blueprint `When` node and the triggers (SR-95) | ⚠ the film director's cues were NOT measured for it |

| # | decision | ⭐ lean |
|---|---|---|
| **SR-164** | ONE generic binder, any parameter source | ⭐ `IParamSource { bool TryGet(string name, Type target, out object value) }` and ONE `ParamBinder.Apply(value, IParamSource)` that does all three kinds: a `ParamBind : LeafApplier` on the walker for the `Param` FORM (①), the type plan extended to visit a `BindableNode`'s `Bind` (②), and `ParamBindings` paths set by name (③). ⭐ It runs AFTER deserialising, on the typed value — ⛔ NOT inside the JSON converter: the EDITOR must deserialise WITHOUT applying (or it would lose the binding it is editing), the runtime with. ⭐ Any host passes its own source: the macro expander (the instance's args ▸ the header defaults), a scenario load (the scenario's params, SR-41), and later any other user of the shared languages (a film take, a blueprint asset with params) — ⛔ never a second binder |
| **SR-165** | is `ParamBindings` recorded? — ⛔ NO | it is an AUTHORING instruction, not runtime state: the binder applies it and the component is NOT put on the created / loaded entity (SR-57: *"does NOT copy it onto the created entities"*) — so a live or replayed world never holds one. ⭐ Declared `DataPolicy.NoReplay` as well, so even an edit world's checkpoint never carries it. ⇒ no managed allocation in replay from bindings. It may stay a managed component (a small path → name map) because it exists only in the authoring world |
| **SR-166** | the trigger's `When` / `Do` (a managed record, SR-97) IS recorded | ⚠ stated honestly: it is runtime state of the trigger entity (a branch to live from a checkpoint needs it), so it is recorded — but written once (it never changes after assignment), so the recorder's delta writes it at the keyframes only and playback allocates it on a seek, not per frame. ⭐ If that proves measurable, the lean is to keep it out of the recording (`NoReplay`) and re-derive it on a branch from the scenario's own trigger entity — a rules-S2 measurement, not a macro one · ⭐ **immutable by type** (user, `2026-11-02`): `TriggerDefinition` and its `When`/`Do` tree are `record`s with `init`-only members; a runtime change (if ever supported) builds a NEW record and `SetManagedComponent`s it — ⛔ never an in-place edit, which the chunk version (`ManagedComponentTable.cs:153-205`) would not see and the shallow snapshot copy (`:298-365`) would leak into earlier snapshots. CLAUDE.md *"NEW COMPONENTS"* carries the general rule |

#### 5.1.3 As-built — S3a item ① *(backend, `2026-11-02`)*

```mermaid
classDiagram
    direction LR
    class RefSpec { <<Fdp.Core, 36 B unchanged>> Form · Key / Exact · Bound (byte 33, Param only) · Effective }
    class LeafApplier { <<existing, S0 walker>> Ref · Link · Point · PointLink · Area · Rotation · Bearing · Node(BindableNode) · NodeJson(Type, JsonObject) }
    class ParamBind { <<NEW>> Param-form leaves · BindableNode.Bind }
    class BindableNode { <<NEW abstract class>> Bind : name → param }
    class SearchPredicateDto { <<existing tree>> }
    class IParamSource { <<NEW>> TryGet(name, Type, out value) · Describe }
    class JsonParamSource { <<NEW>> Overlay(defaults, args) · resolveOutside : LeafApplier }
    class ParamBinder { <<NEW static, the ONE entry>> Apply(value, src) · ApplyJson(type, json, src) · ApplyBindings(entity JSON, src) · BindingsOf }
    class ParamBindings { <<NEW sealed record, id 469, NoReplay>> Bindings : path → param }
    class ParamBindingsTranslator { <<NEW, IEntityScenarioTranslator>> }
    LeafApplier <|-- ParamBind
    BindableNode <|-- SearchPredicateDto
    ParamBinder ..> ParamBind : ① ②
    ParamBinder ..> ParamBindings : ③
    ParamBind ..> IParamSource
    IParamSource <|.. JsonParamSource
    ParamBindingsTranslator ..> ParamBindings
    ParamBind ..> RefSpec : keeps Form = Param, sets Bound
```

*What the picture shows that prose hid:* the binder is NOT a second walker — it is one more `LeafApplier` plus two hooks on the S0 walker,
and the three homes meet in one static entry point every host calls.

| as built | where | deviation from the rows above, and why |
|---|---|---|
| `RefForm.Param = 5`, text `"^name"`; `RefSpec.Bound` (byte 33 — formerly padding, size stays 36) records the form of the value the param was bound to; `Effective` = `Bound` for a param, else `Form` | `Fdp.Core/World/RefSpec.cs` | ⭐ NEW: an `AreaLink` bound to a CIRCLE must still act as a circle (`IsShape`, `Contains`) while keeping `Form = Param` (SR-168) — one form byte could not say both |
| `EntityLink` / `PointLink` / `AreaLink` `.BoundTo(value)`; `AreaLink.IsLiteralShape` (what relocation moves); the writer emits a bound shape as `{"circle": …, "Ref": "^zone"}` and reads it back | `Fdp.Toolkits/Replication/Links.cs` | `Relocation` moves only a LITERAL shape: a value that came through a param stays (SR-131) |
| the walker visits a member typed as a `BindableNode` (or a list of them) by its RUNTIME type — in JSON through the base's `[JsonDerivedType]` discriminator (`$type`) | `EntityRefRemap.cs` (`Kind.Poly`, `RuntimeTypeOf`) | ⭐ also closes a gap S0 left: a reference INSIDE a predicate tree was never reached (a `List<SearchPredicateDto>` element planned as the abstract base, which has no members) |
| `BindableNode` is an abstract CLASS; `SearchPredicateDto : BindableNode`; `Bind` is `{ get; set; }`, omitted from JSON when null | `Fdp.Toolkits/Scenario/ParamBinding.cs` | ⚠ a C# `record` cannot derive from a class ⇒ the rules lane's `do` entry is a CLASS with `init`-only members (CLAUDE.md *NEW COMPONENTS* allows *"a record / class with init-only fields"*); `Bind` stays settable because the predicate tree is a mutable class tree its builder edits in place |
| ③ runs on the AUTHORED entity JSON (component name → component JSON — the file's own shape); a path steps INTO a JSON string holding an object (`Behavior.Params.Speed`) and writes the string back | `ParamBinder.ApplyBindings` | the macro / scenario entities are JSON until extraction; a typed-component variant was not needed |
| `ParamBindings` = `sealed record`, `GlobalComponentIds.ParamBindings = 469`, registered on every Hrot host (`HrotSharedComponentRegistry`), saved by `ParamBindingsTranslator` (registered in `HrotScenarioSerializerFactory`) | as named | — |
| rails | `Fdp.Toolkits.Tests/Scenario/ParamBinderTests.cs` | ① form + JSON round trip · bound circle acts, round-trips, is not relocated · ② `Bind` at depth, object AND JSON · ③ paths, a params blob, bad paths loud · the JSON source overlay + outside resolution · the translator |
| ⏭ not in ① | — | a `bind` key inside params JSON refused at load (SR-161) → the validator (item ⑥); which hosts call the binder → items ④ / ⑦ |

**Rejected — one line each:**
- *Applying bindings inside the JSON converter* — the editor deserialises the same JSON and would lose the binding it is editing.
- *One binder per host (macro, scenario, film, blueprint)* — four copies of one mechanism.
- *Recording `ParamBindings`* — nothing at runtime reads it.

## 6. Macro entities are full, TRANSIENT entities, not parts *(was §9.3, `2026-10-31`; SR-47…SR-51 stayed in the rules doc)*

| measured | where | so |
|---|---|---|
| `PartMetadata` IS the ECS side of NED's MULTI-INSTANCE descriptors (turret pose / weapon task, EQS sensor config / results): the key is (parent network id, instance id); instance ids are RANGES agreed in code (mounts 1…N, behaviour sensors 1–999 allocated, TKB sensors 1000+i, turrets 2000+i), not a protocol enum | AQ79 §0.10 (`Architect_Question_79_One_Ownership_Truth.md:206-240`); `BDC_NED_SST_Descriptor_Rules.md:29,49-57`; `TurretParts.cs:15-45` | — |
| a part has NO `NetworkIdentity`; authority resolves to its PARENT (`AuthorityExtensions.cs:23`), ownership recompute skips it (`OwnershipRecomputeSystem.cs:251`), it dies with the parent (`SubEntityCleanupSystem.cs:24`), scenario extraction folds it into the parent (`StagingEntityExtractor.cs:292-310`) | as cited | ⛔⛔ a macro entity (a unit, an objective) built as a part would lose its own authority, life and save identity |
| ⭐⭐ **the save exclusion already works per FULL entity**: `EntityCreationRequest.IsTransient` → `SpawnEntityCommand.IsTransient` → every node stamps `ScenarioIgnoreTag`; TKB children inherit it; save ⇔ primary owner AND NOT `ScenarioIgnoreTag` | `EntityCreationRequest.cs:~95-125`; `NetworkSpawningSystem.cs:199`; `ScenarioSaveCore.cs:16`; Node Roles §7.3 (R-140) | ⭐ macro entities = ordinary entities created TRANSIENT, each with its own network id |
| network ids: ONE allocator per domain (orchestrator), blocks of 100, reset to 1000 per world; ⭐ **scenario load RE-ALLOCATES every id** (old → new map, `PreAllocatedNetworkId`) — the file's ids only look stable because of the reset | `DdsIdAllocatorServer.cs:119-136`; `StagingEntityExtractor.cs:~245-262`; `DESIGN_Deterministic_Network_Ids.md` §11b | a file id is a FILE-LOCAL key either way |
| `EntityRefRemap` rewrites every `EntityRef` (nested, lists) by the old → new map at load; an id not in the map is left as is | `EntityRefRemap.cs:25`; `DESIGN_Entity_Reference.md` | ⚠ a reference to a macro-made entity (never saved) would dangle — or, with ids reset to 1000, hit an unrelated entity |
| the scenario picker enumerates one root recursively | `ScenarioEnumeration.EnumerateRelPaths` | ⭐ macros = a second root |

| # | decision | ⭐ lean |
|---|---|---|
| **SR-42′** | who creates a macro's entities, and what is saved | ⭐ creating a `MacroInstance` entity issues ordinary `EntityCreationRequest`s for its entities with **`IsTransient = true`** (own network ids from the allocator, own authority, own replication, own brain); save writes top-level entities + the instances. ⛔ not `PartMetadata` (above) |
| **SR-44** | macro / scenario params | declared INLINE in the macro's or scenario's `header.params` (rows `{Name, TypeId, Default, Comment}`, the `.params.json` row shape) — ⛔ never compiled: only the expander reads them, copying values into the children's JSON params; each `Bind` is type-checked once against the child's compiled DTO field. the form: SR-44a |
| **SR-44a** | ✅ MEASURED `2026-10-31` — the inline params list IS editable with existing parts (user: *"not an issue if the editor doesn't support the editing without the C# DTO. We will teach the editor"*) | the variable editor already edits ONE value of a runtime-chosen type: `VariableEditModal` wraps it in a generic one-field `ScalarEditBox<T>` (because `CreateLeafBinding` needs a member), then draws only the wrapper's child, renamed, through the public `ComponentEditDrawer.DrawEditNode` (`Hrot.Editor.AiShared/Variables/VariableEditModal.cs:340-380`); `EditNode` / `EditDocument` have public constructors and every per-type editor (`EntityRef` / `PickableGeoPoint` map picking, `FixedString*`, `Guid`, `UtilityDecisionRef`) is a registered `ICustomFieldEditor` that takes ANY `IValueBinding` (`ComponentEditServices.cs:17-27`, `StructEdit.Core/Plugins/ICustomFieldEditor.cs`). ⇒ a macro's params form = one `ScalarEditBox<T>` row per declared param, `T` resolved from its `TypeId` — no generated type, no new editor kind |
| **SR-45** | ids inside a macro | a macro file's network ids are MACRO-LOCAL keys; each instance remaps them to fresh ids through the existing `EntityRefRemap` old → new map, so two instances never collide and refs between a macro's own entities stay right |

**Rejected — one line each:**
- *Macro entities as `PartMetadata` parts (SR-42)* — authority, life and save identity fold into the parent (the rows above).
- *Keying scenario entities by their network id (SR-50)* — the key stays a — now stable — GUID (`DESIGN_Scenario_Entity_Keys.md` rev 2); a network id is re-allocated on every load.

## 7. References across macro scopes — a macro is CLOSED *(was §9.5, `2026-10-31`; SR-61 stayed in the rules doc)*

> 🔒 **User, `2026-10-31`:** *"if in the exercise objective there is a reference to an entity in the scenario, but that entity comes from a
> scenario macro which is using its own internal IDs, and the exercise objective is also a scenario macro using its own scope of IDs. These two
> can never reference each other reliably. Would we use some names for referencing?"*

| measured | where |
|---|---|
| scenario tooling ALREADY names units: the checks verifier (*"no unit named 'X' in <scenario>"*), the film director's anchors and takes (*"no unit named 'X' (alike: …)"*) | `ScenarioVerification.cs:764`; `AnchorBook.cs:226`; `TakeStore.cs:289` |
| `EntityInfo.Name` is unique within 114 of 117 scenarios; duplicates in `hill-attack` / `hill-attack-close` (`M1 Abrams` ×2), `test-fire` (`M2 Bradley IFV` ×2) | measured `2026-10-31` |

| # | decision | ⭐ current answer |
|---|---|---|
| **SR-58** | ✅ CONFIRMED `2026-11-01` (user: *"References and macros approved."*) · a macro is CLOSED | inside a macro, references use its own local ids (remapped per instance, SR-45); ⛔ a macro never reaches OUT — anything outside it comes IN through its params (the exercise macro gets its `subject` / `area` as params) |
| **SR-60** | ✅ CONFIRMED `2026-11-01` (user: *"References and macros approved."*) · names unique per scope | a macro's entity names are unique within the macro; instance names unique within their parent scope; a duplicate that a path references is refused at load with the alike-names hint the director already gives. (Today 3 of 117 scenarios have duplicates — they only matter once a path names them) |

**Rejected — one line each:**
- *Name paths (`Blue Platoon/Squad 1/Rifleman 2`, resolved after expansion through a `MacroOrigin` index, SR-59)* — the user: an entity name is a label, not a stable identifier (SR-63).
- *A stable GUID as THE cross-scope reference (SR-62)* — a GUID is the EXACT form only; a reusable macro needs a key each scenario supplies (SR-63, SR-64).
- *A qualified `{instance, local id}` reference (SR-46)* — ids are file-local and change per load.

⭐ Rejected — **macro EXPORTS** (declared public aliases) for v1: the macro's entity names already are its interface; add exports only if renaming internals breaks references in practice.

## 8. Three reference forms; `RefKey` *(was §9.6 — ✅ user, `2026-10-31`: "ref key is fine. recorded."; SR-67 stayed in the rules doc)*

> 🔒 **User, `2026-10-31`:** *"Entity name is by no means a stable identifier during the authoring."* · *"sometimes the objectives might be written
> in a generic way referencing some subjects that are expected to be in the scenario, but every scenario might have different ones … So the
> entity would need some kind of extra key which is not the entity's label but is used for referencing it."*

| # | decision (✅ approved) |
|---|---|
| **SR-63** | ✅ CONFIRMED `2026-11-01` (user: *"References and macros approved."*) · three reference forms: **exact** (the entity's GUID — *this one entity*) · **key** (`RefKey` — *whatever entity this scenario gives that key*) · **query** (side, class, command chain, `TacticalDesignation` — *the squad leader of @Squad1*, *all members of @BluePlatoon*). ⇒ `EntityInfo.Name` is a LABEL only, never a reference; ⛔ SR-59 (name paths) and SR-62 (GUIDs for cross-scope refs) are superseded |
| **SR-64** | ✅ CONFIRMED `2026-11-01` (user: *"References and macros approved."*) · `RefKey` — an author-assigned attribute on an entity (`"RefKey": "BlueHQ"`), separate from the label, set deliberately, rarely changed, unique within its scope; most entities have none. Precedent: `TacticalDesignation` (`Fdp.Core/CommandHierarchy/TacticalDesignation.cs`) is a role key scoped to one command group, a fixed enum on the wire |
| **SR-65** | ✅ CONFIRMED `2026-11-01` (user: *"References and macros approved."*) · ⚠ **amended `2026-11-02` by SR-188 (§14.3): duplicate keys allowed, first match wins, ambiguity warns** · reusable macros reference keys THROUGH PARAMS — `subject` defaults to `"@BlueHQ"`, a scenario with another key overrides it at insertion; lookup is LEXICAL: inside the enclosing macro instance first, then outward to the scenario; from outside, a key inside an instance is qualified by keys only (`@BluePlatoon/SL`) |
| **SR-66** | ✅ CONFIRMED `2026-11-01` (user: *"References and macros approved."*) · ⚠ **amended `2026-11-02` by SR-188 (§14.3): duplicate keys allowed, first match wins, ambiguity warns** · a missing key fails LOUDLY: the objective stays inactive with *"no entity with key 'BlueHQ' here"* (the director's *"no unit named …"* shape); duplicate keys in one scope are refused at save and load |
| **SR-68** | ✅ CONFIRMED `2026-11-01` (user: *"References and macros approved."*) · where a macro's (and a scenario's) PARAMS DECLARATION is shown and stored — ⭐ rev `2026-10-31` b (user: *"I am not aware that a scenario has a world entity saved as such. What world entity carries is usually written in the scenario header, and I think the scenario macro parameters should be the same case."*) | measured: the World Environment IS saved as an ENTITY (`ua-weather-regions`, `ua-weather-sensing`, `ua-night-sensing` carry `{NetworkIdentity, ScenarioClock, TkbIdentity, WeatherConditions}`; the others get a default at load and save it next time — Weather W-0 / C-3); the header holds `subsystemType · schemaVersion · terrainName · description` (`ScenarioHeader.cs:33`, `ScenarioHeaderDto.cs`). ⭐ lean (user's model): the declaration is FILE metadata ⇒ `header.params` (rows `{Name, TypeId, Default, Comment}`), by extending `ScenarioHeader` / `ScenarioHeaderDto` — ⛔ not a component on the World Environment entity (a macro file's World Environment would be a never-instantiated oddity). Shown and edited in a **Parameters** map-background Details view (the `DetailsViews.Add` pattern beside *Scenario* / *Zones*, `EditorSubsystem.cs:3141-3200`) with SR-44a's `ScalarEditBox<T>` rows. ⚠ small new code: the header gains an edit path (no view edits the header today — unmeasured) |

⚠ The film director's takes keep naming units in a RECORDING by name for now — a GUID would need to exist at runtime and in the recording; a separate decision.

## 9. Expanding a scenario macro at LOAD — the sequence *(was §9.7, `2026-10-31`; the gaps are marked ⚠ GAP)*

> 🔒 **User, `2026-10-31`:** *"the scenario files are distributed by the orchestrator before the scenario load. And now we will need to distribute
> not just a single scenario file, but also the macros … we distribute all the macro scenarios, because we do not know upfront the whole dependency
> chain. So we might distribute a zipped package of all the macros together with the scenario."*

```mermaid
sequenceDiagram
    participant OR as Orchestrator (prefetch)
    participant ST as every node's staging dir
    participant B as Brain (scenario load)
    participant CP as entity creation path
    participant N as every node
    OR->>ST: copy the scenario dir AND the macros package (ALL of macros/, one zip)
    B->>CP: create the scenario's own entities (as today)
    CP->>CP: the MacroInstance entity is created: read its macro from staging
    CP->>CP: resolve params = header defaults overlaid by the instance args
    loop each entity of the macro
        CP->>CP: apply ParamBindings · position relative to the instance · GUID = uuidv5(instance, local) · remap its internal refs
        CP->>N: an ordinary TRANSIENT creation request (replicated, never saved), stamped with its origin
    end
    Note over CP: a created entity that is itself a MacroInstance repeats the loop (nesting)
    B->>B: after ALL expansion: resolve RefKey references (nearest scope outwards), a missing key fails loudly
    Note over B: save later writes the scenario's own entities + the MacroInstance (args), never the expanded ones
```

*Caption:* expansion is NOT a loader step — it happens where the instance entity is created, so a macro inserted at RUNTIME (a trigger's
`InsertMacro`, the instructor) expands by the same path (SR-27). The orchestrator only has to make the macro files present beforehand.

| # | decision / ⚠ GAP | lean — ✅ ACCEPTED by the user `2026-10-31` (*"Gap-X Leans accepted."*) |
|---|---|---|
| **SR-80** | ✅ CONFIRMED `2026-11-01` (user: *"References and macros approved."*) · distributing the macros | the existing prefetch (`StorageGatewayModule.PrefetchScenarioAsync:229`, `DESIGN_Artifact_Staging.md` — *"an artifact a scenario NAMES must arrive before the scenario LOADS"*) also stages the WHOLE `macros/` tree as ONE zip (the TKB already travels as a zip, cached on its timestamp) — ALL macros, because the dependency chain is not known without expanding (user) |
| ⚠ **GAP-1** → closed by **SR-147** (§9.y) | WHEN is expansion finished? | RefKey resolution (step "after ALL expansion") needs an end point, but creation is asynchronous across nodes — lean: hook the load gate that already waits for the scenario's entities to be constructed (CE-4087) and count the expanded entities into it |
| ⚠ **GAP-2** → closed by **SR-148** (§9.y) | which nodes READ the macro files | the Brain (it owns the instances) and the editor (it expands to show the parts read-only) — both are in the prefetch's node set; a node that only receives replicated entities never reads a macro |
| ⚠ **GAP-3** → closed by **SR-149** (§9.y) | a missing macro, a wrong `TypeId` in a binding, a cycle (macro A contains B contains A) | fail the LOAD loudly naming the instance — where the check lives (the creation path or a validation pass before load) is undecided; a cycle needs a depth guard |
| ⚠ **GAP-4** → closed by **SR-150** (§9.y) | editing an instance's args in the editor | re-expand: destroy its parts, create them again — their GUIDs stay the same (derived); undecided whether references from OUTSIDE into those parts survive the re-expansion within one session (they should, by GUID) |
| ⚠ **GAP-5** → closed by **SR-151** (§9.y) | ids | the expanded entities get fresh network ids from the allocator like any creation; a macro's internal ids are only its file-local keys (SR-45) |

### 9.x The completion of an expansion *(moved here from `DESIGN_Scenario_Rules.md` §10.13, `2026-11-01`)*

| # | decision | lean |
|---|---|---|
| **SR-96** | ✅ a macro insertion reports its OWN completion (user, `2026-11-01`: *"maybe this is a process that runs on the brain node and takes care about all its subparts like creating entities and so on, and it reports the completion on its own. So the action that triggers the macro expansion just monitors this final completion signal from the node that executed the macro expansion and doesn't care about the individual subparts inside."* → *"Yes write those two leans down."*) | ⭐ the macro INSTANCE entity (`MacroInstance{macro,args}`) carries a small replicated `MacroExpansionStatus {State: Expanding\|Done\|Failed, Reason}`. ⭐ ONE writer — the node that expands it; it alone tracks its child creation requests (each closed by an `EntityConstructionCompleted` naming its `RequestId`, `LifecycleEvents.cs:114`). ⭐ The `InsertMacro` action (SR-93) only creates the instance and reads that status: `Expanding` ⇒ `Running`, `Done` ⇒ `Success`, `Failed` ⇒ `Failure` with its reason — ⛔ it never counts the parts. ⭐ STATE, not an event: readable on every node, survives save / restore / replay — the objective pattern (*"nobody calls it, everyone reads its status"*). ⚠ amended `2026-11-01` by SR-148: the node that processes the instance's creation request expands — any ECS node may; the original reading (user: *"there is already a concept of finding the least loaded node of certain role … practically there will be just one brain node, that this is where the macro expansion should take place"*): the role's least-loaded node, the existing pick (`RoleGroupOwnershipStrategy.cs:56` → `IClusterStateCache.GetLeastLoadedNode(role)`); in practice ONE Brain node — CGF (+ SimHost split), the all-in-one editor or the server) still describes who USUALLY creates, not a rule |

### 9.y The gaps, closed — the expander IS the creation path's child branch *(✅ ACCEPTED `2026-11-01` — user: *"Approved"*, with the note in SR-148)*

> 🔒 **User, `2026-11-01`:** *"Macro gaps"* (close them before S3) · earlier: *"Gap-X Leans accepted."* (the direction) · *"Macro expansion is
> … a standalone feature … the core system feature."* (SR-144)

**INVENTORY** *(grep `class CreateEntityRequestSystem|GenesisMaterializationSystem|ScenarioLoadStep|EntityCreationPack`, read the bodies; ⚠ coverage unchecked)*

| what exists | where | for the gaps |
|---|---|---|
| ⭐⭐ the creation path ALREADY expands children: a TKB template's `ChildBlueprints` become child `SpawnEntityCommand`s in the SAME pass as the parent — each with per-child overrides (`ChildComponentOverrides` → `(PreAllocatedId, Components)`), a fresh id (`_idAllocator.AllocateId()`) unless pre-allocated, a DERIVED GUID (`WithDerivedGuid(parentGuid, "child:<InstanceId>")`, CE-4153), and the parent's owner, init type, transience and spawn height INHERITED; seat presets use the same pattern (`"seat:<n>"`) | `Hrot.Common/Systems/CreateEntityRequestSystem.cs:296-575` | ⭐ the macro expander is THIS branch with a second SOURCE (SR-146) |
| it processes requests targeted at the LOCAL node (the owner), on every ECS node | the same file's header (Q65: *"processes a request targeted at the LOCAL node regardless of that flag"*); composed by `EntityCreationPack` (`Hrot.Common/EntityCreation/EntityCreationPack.cs:71`) | who reads macro files (SR-148) |
| ⭐ the ONE readiness owner of a scenario load: ① request queue drained · ② nothing `Constructing` · ③ every `Initial*Intent` (passengers, vehicle, hierarchy, targets, route, subordinate) resolved · plus the awaited requested ids | `Hrot.Core/Services/LoadPhase/ScenarioLoadStep.cs:280-305` (`DESIGN_Cluster_Load_Phase.md` — it replaced three drifted handlers) | when expansion is finished (SR-147) |
| ⭐ cross-entity references are resolved AFTER creation by one system, through transient intent DTOs it removes when done | `Hrot.EcsNode/Systems/GenesisMaterializationSystem.cs:31`, registered by `GenesisTail.cs:20` | `@Key` / GUID resolution rides it (SR-147) |
| ⛔ the old GAP-1 lean's anchor | CE-4087 is the MANDATORY-ROLES wait before a load (`ClusterMaster.Bootstrap.cs`), not an entity-construction wait | corrected here |

| # | decision | ⭐ lean |
|---|---|---|
| **SR-146** ✅ `2026-11-01` | ⭐⭐ ONE child-spawn routine, two sources | the `Expander` is `CreateEntityRequestSystem`'s child branch GENERALISED: it takes child definitions from a TKB template's `ChildBlueprints` OR from a macro file's entities, and spawns each the same way — overrides, fresh id, derived GUID (`macro:<local GUID>` beside today's `child:<id>` / `seat:<n>`), owner / init type / transience inherited, plus the macro steps (bind · resolve · relocate, §10). ⛔ never a second spawning loop (one implementation per concept). A nested macro is a child that is itself an instance — the same branch recurses |
| **SR-147** ✅ `2026-11-01` | GAP-1 — when expansion is finished | ⭐ BY CONSTRUCTION: the children are ordinary creation requests issued in the parent's pass, so `ScenarioLoadStep` ①–② already wait for them, as for TKB children today. ⭐ `@Key` / GUID references are carried as one more transient intent (`InitialLinksIntent`) that `GenesisMaterializationSystem` resolves once every entity exists — so condition ③ waits for it too, and a missing key fails there loudly (SR-66). ⭐ A runtime `InsertMacro` reads `MacroExpansionStatus` (SR-96): `Done` when every child's `EntityConstructionCompleted` arrived and its links resolved. ⚠ The one thing to prove with a rail: no frame where the queue is empty and the children's commands are still in flight |
| **SR-148** ✅ `2026-11-01` · amended | GAP-2 — who reads the macro files | the node that PROCESSES the instance's creation request — ⭐ ANY ECS node can create entities, so ANY node may read and expand a macro; ⛔ nothing depends on it being the Brain (user: *"the scenario expansion should not be made dependent on the brain for no good reason"*); the Brain is merely who usually creates (scenario load, a trigger's `InsertMacro`), the editor's world when it creates locally. ⭐ The orchestrator therefore deploys the macros package to EVERY node (SR-80, one zip — user: *"we never know which one we'll need to load them"*); ⛔ a node that only receives ghosts never reads a macro |
| **SR-149** ✅ `2026-11-01` | GAP-3 — a missing macro, a wrong binding type, a cycle | ⭐ a VALIDATOR runs BEFORE anything is created: on a load, inside the creating node's PREPARE (the load is two-phase — a failed prepare aborts it on every node, nothing half-built); on a runtime `InsertMacro`, before the first child request. It walks the instance tree: the macro file exists · every `bind` names a declared param of the right type · no macro appears twice on one path (a cycle) · depth ≤ 8. The reason names the path (*"Blue Platoon / Squad 2: macro 'FireTeam' not found"*). A runtime failure sets `MacroExpansionStatus = Failed` with that reason and creates nothing |
| **SR-150** ✅ `2026-11-01` | GAP-4 — editing an instance's args | ⭐ RECONCILE by derived GUID, not destroy + recreate: a child whose GUID persists KEEPS its entity and network id and gets its components re-applied; a new GUID is created; a vanished one destroyed; a child whose TKB type changed is destroyed and created. ⇒ every reference from outside survives — an authored `EntityLink` by its GUID, an internal `EntityRef` by its unchanged id. The same path serves a live edit (SR-109, this run only) |
| **SR-151** ✅ `2026-11-01` | GAP-5 — ids | ⭐ as TKB children today: a fresh id from the allocator per child, or the override's pre-allocated id; a macro file's own ids are only file-local keys (SR-45); width per CE-4200 (`int32`) |

```mermaid
sequenceDiagram
    participant L as load PREPARE / InsertMacro (owner node)
    participant V as validator
    participant C as CreateEntityRequestSystem (owner node)
    participant G as GenesisMaterializationSystem
    participant S as ScenarioLoadStep
    L->>V: the instance tree (files, binds, cycles, depth)
    V-->>L: ok — or FAIL: the prepare aborts / status Failed, nothing created
    L->>C: the instance's creation request
    C->>C: child branch: TKB ChildBlueprints OR the macro's entities — bind · resolve literals · relocate · derived GUID · fresh id
    C->>C: one SpawnEntityCommand per child, same pass (a child instance recurses)
    G->>G: once all exist — resolve InitialLinksIntent (@Key / GUID), remove it
    S->>S: ① queue drained · ② none Constructing · ③ no Initial*Intent left ⇒ load done
    C-->>L: MacroExpansionStatus Done (runtime InsertMacro reads it)
```

*What the picture shows that prose hid:* nothing new waits for anything — the load step's existing three conditions cover macros because the
children travel the TKB children's road, and reference resolution is one more intent for the existing resolver.

```mermaid
graph TD
    subgraph every["every ECS node — EntityCreationPack (shared bootstrap)"]
        CERS["CreateEntityRequestSystem — child branch = the Expander (SR-146)"]
        GEN["GenesisMaterializationSystem (GenesisTail)"]
        LS["ScenarioLoadStep (the load part)"]
    end
    OWNER["the instance's OWNER node processes its request"] --> CERS
    CERS --> GEN --> LS
    GHOST["a node that only receives the instance as a ghost"]:::dead -. "never expands, never reads a macro" .-> CERS
    classDef dead fill:#fde2e2,stroke:#c33
```

*Caption:* every node composes the expander (it is the creation path), but only the instance's owner runs it — the red edge is the path that
must stay dead, or a macro would expand once per node.

**Rejected — one line each:**
- *A separate macro-expansion system beside the creation path* — a second spawning loop that would drift from the TKB children's (ids, GUIDs, ownership, transience).
- *A new "expansion finished" barrier* — `ScenarioLoadStep` already waits for exactly this, by construction.
- *Resolving `@Key` in a pass of the expander* — `GenesisMaterializationSystem` already resolves cross-entity references after creation.
- *Validating while creating* — a failure halfway leaves a half-built macro; the prepare / pre-flight leaves nothing.
- *Destroy + recreate on an args edit* — every outside reference would dangle.

## 10. Relocation — placing a macro anywhere *(moved here `2026-11-01`; ✅ SR-152…SR-157 ACCEPTED — user: *"Approved."*)*

🔒 **User, `2026-11-01`:** *"every node can potentially create entities, so it might mean that every node can potentially read and expand scenario macros if that happens to be performed by that node. It likely doesn't mean anything new for us, just that the scenario expansion should not be made dependent on the brain for no good reason. This is also the reason why the scenario macros should be deployed to every node by the orchestrator as we never know which one we'll need to load them. And the macro relocation should be made part of this design, I guess. Until then, I don't think it's buildable."*

⭐ The TYPES relocation moves (`WorldPoint`, `WorldRotation`, `Bearing`, `PointLink`, `AreaLink`, `EntityLink`) and the ONE walker that finds them are `DESIGN_Scenario_Rules.md` §9.8 (built by slice S0 — its as-built is §9.8.11: the walker is one type plan with three appliers, remap · resolve · **`Relocation`**). This section owns WHEN and HOW a macro is relocated.

### 10.1 The sequence *(moved from `DESIGN_Scenario_Rules.md` §9.8.2)*

```mermaid
sequenceDiagram
    participant X as Expander (one macro instance)
    participant J as each entity's JSON (components, params, when, do)
    participant P as TypePlan
    participant C as creation path
    X->>J: ① bind — every "bind" map and ParamBindings: copy the macro / scenario param values in
    X->>P: ② resolve — every EntityLink / PointLink / AreaLink written as GUID or @Key
    P-->>J: EntityLink to a network id · PointLink to that entity's position · AreaLink to its polygon
    X->>P: ③ relocate — every LITERAL point / area, every WorldPoint, WorldRotation and Bearing
    P-->>J: anchor transform applied · the few untyped vectors by their relocators
    X->>C: ④ create the entity (live form: ids and metres only)
```

*What the picture shows that prose hid:* RESOLVE runs BEFORE RELOCATE, so a point that came from a reference is never moved — that is the
"do not relocate this" switch the user asked for, with no flag. The FILE keeps `@Key` / GUID; only the live copy holds resolved numbers.

### 10.2 What is measured

| fact | where |
|---|---|
| ⭐ the `Relocation` applier is BUILT (S0): translate X / Y, turn about the anchor by the heading difference (compass clockwise), Z by the anchors' height difference, `WorldRotation` pre-multiplied, `Bearing` + turn; a link written as an entity is not moved | `DESIGN_Scenario_Rules.md` §9.8.11 (backend, `2026-11-01`), rails `S0WalkerTests.Relocate_*` |
| route waypoints are absolute world points (`RouteWaypoint.Position` `Vector3`) ⇒ a `WorldPoint` after S0 item 6 ⇒ moved by the walker by type | `Hrot.Core/Components/Map/RoutePlan.cs:14-20, :70-74` |
| ⭐ an area entity's outline is RELATIVE to its `SimTransform` position (`WeatherField` adds the origin, `:207`; S0 as-built: *"an area entity's outline is relative to its SimTransform"*) — but the outline is NOT rotated by `SimTransform.Rotation` | `Fdp.Toolkits/Weather/WeatherField.cs:201-243` |
| the creation path spawns children in the parent's pass and any ECS node can process a creation request targeted at it | `CreateEntityRequestSystem.cs:296-575`; its header (Q65) |

### 10.3 Decisions

| # | decision | ⭐ lean |
|---|---|---|
| **SR-127** *(moved)* | the relocation transform | the macro file records its AUTHORED ANCHOR (position + heading — where it was built, on real terrain); every entity keeps its authored coordinates; placing an instance applies *authored anchor → instance anchor* (translate X / Y, rotate by the heading difference, Z + the anchors' height difference). Heights ABOVE GROUND (`RoutePlan.HeightAgl`) unchanged. Vehicles settle through the existing ground clamp; ⚠ dismounted soldiers — measure with one rail before building. A macro whose plan needs particular buildings declares `relocatable: false`: its instance is pinned at the anchor and the editor refuses the drag, saying why |
| **SR-131** *(moved)* | not relocating a value | ⭐ the user's rule, by construction: a LITERAL point moves with the macro; a REFERENCE does not (resolved first — step ② of the sequence above). A point entity INSIDE the macro moves (it is one of the macro's entities); one OUTSIDE, passed in through a param, stays where it is. ⛔ no `relocate: false` flag per field |
| **SR-152** ✅ `2026-11-01` | where the anchors live | the AUTHORED anchor is in the macro file's header (`anchor: {position: [x,y,z], heading: deg}`, written when the macro is saved — the editor's *Save selection as macro* takes the selection's centre and heading 0); the INSTANCE anchor is the `MacroInstance` entity's `SimTransform` (position + `WorldRotation`'s heading). ⇒ the transform is computed ONCE per instance, at the start of its expansion |
| **SR-153** ✅ `2026-11-01` | when, and by whom | step ③ of the expansion (§10.1), inside the creation path's child branch (SR-146), per child, after bind and resolve — by WHICHEVER node processes the instance's creation request (SR-148 as amended: not the Brain by rule) |
| **SR-154** ✅ `2026-11-01` | what moves | ⭐ by TYPE through the walker: every `WorldPoint` / `WorldRotation` / `Bearing` in a child's components and params (after S0 item 6 that is `SimTransform`, `NavigationIntent.FinalDestination`, `RouteWaypoint.Position`, engagement bearings …) and every LITERAL `PointLink` / `AreaLink`. ⭐ Two relocators, for what the walker cannot see by type: **`EditablePolyline`** — its points are relative to the entity's position, so they only TURN by the heading difference (the position moves with `SimTransform`); **`SimVelocity.Linear`** — a direction, turned only. ⭐ Cleared: `NavState`'s road / trajectory ids (they name terrain features of the authoring place). ⇒ a rail fails on a saved component with a vector member that is neither a typed point nor one of these |
| **SR-155** ✅ `2026-11-01` | nesting | a child that is itself an instance is relocated like any child (its anchor moves with the parent); ITS children are then relocated from its OWN authored anchor to its now-moved instance anchor — the transforms COMPOSE, nothing special |
| **SR-156** ✅ `2026-11-01` | a pinned macro (`relocatable: false`) | the expansion uses the IDENTITY transform whatever the instance's `SimTransform` says, and a load whose instance stands elsewhere is REFUSED loudly by the validator (SR-149: *"macro 'VillageDefence' is pinned at its anchor"*); the editor draws the instance at the anchor and refuses the drag, saying why |
| **SR-157** ✅ `2026-11-01` | moving an instance | the editor's drag or a changed heading is an anchor change ⇒ RECONCILE (SR-150): every child keeps its entity and id and gets its relocated values re-applied. ⭐ A runtime `InsertMacro` names its anchor in its args — `at: PointLink` (coordinates or `@Key`) + `heading: Bearing` (or `facing: PointLink`) — the instance entity is created there and expands like any other. ⚠ Still open, one rail before the build: do dismounted soldiers settle on the ground after a Z change, as vehicles do through `GroundClampWhilePausedSystem` / `GroundClampingConfig`? |

**Rejected — one line each:**
- *Anchors at (0,0) — macros authored around an origin* — authors would build on empty ground or convert coordinates (SR-127).
- *Rotating area outlines by `SimTransform.Rotation` at draw time* — every outline reader would change; turning the stored points once at expansion keeps one frame.
- *A per-field `relocate: false`* — a reference already means the world, not the macro (SR-131).
- *Relocating on the Brain only* — any node that creates the instance expands it (user).

## 11. Rows that stayed in `DESIGN_Scenario_Rules.md` — macro-adjacent, owned by the rules

| id | where | why it stays (and what it says about macros) |
|---|---|---|
| SR-31 | rules §8.3 | the objective state and tree on the wire |
| SR-33 | rules §8.4 | an objective's params are edited by the existing form; a macro INSTANCE's args use SR-44a's rows (§6 here) |
| SR-37, SR-51 | rules §9.2, §9.3 | which brain slot runs an objective's evaluating behaviour |
| SR-47 … SR-49 | rules §9.3 | an objective's two links, replication, position |
| SR-52 … SR-56 | rules §9.4 | the ORBAT, `ObjectiveLinks`, `Parent` (② a macro's ROOT objective), `Subject` (a macro param by default), the Objectives view |
| SR-61 | rules §9.5 | groups by the command chain — a macro's roster can change without touching the objective |
| SR-67 | rules §9.6 | per-member thresholds — nearest enclosing macro instance's `memberArgs` wins, the `RefKey` lexical rule (SR-65) |
| SR-71 | rules §9.2 | the World Environment saved in the header |
| SR-94 | rules §10.13 | a `do` entry carries its OWN `bind` — now the typed `Bind` of a `BindableNode` (SR-160, which supersedes SR-129's *"any JSON object"*) |
| SR-96 | rules §10.13 | ⚠ a macro insertion reports its own completion — `MacroExpansionStatus`, ONE writer = the node that expands it (SR-148 — not the Brain by rule); macro MECHANISM, kept there for now (its context is `InsertMacro`) — a candidate to move here |
| SR-99 | rules §10.13 | a director IS a macro of objectives + triggers |
| SR-101 | rules §10.13 | run variants — `presence` on a macro instance, `InsertMacro` / a macro choosing ONE of N |
| SR-125 … SR-143 | rules §9.8 | relocation and the reference types (§10 here) |

## 12. Retired decision ids *(macro ids; each also stays listed in `DESIGN_Scenario_Rules.md` §12)*

| id | replaced by |
|---|---|
| SR-25 | SR-38 (the block template `*.objective.json` → a scenario macro) |
| SR-26 | SR-39 / SR-39a (inserting = an ordinary macro-instance entity) |
| SR-34 | SR-38 (the macro file) |
| SR-35 | SR-40 / SR-57 / SR-94 / SR-129 (bindings beside the value) |
| SR-36 | SR-37 (typed kinds; no runtime-typed sub-form) |
| SR-42 | SR-42′ (transient full entities, not `PartMetadata` parts) |
| SR-46 | SR-63 (references by RefKey/GUID, not instance-local ids) |
| SR-50 | `DESIGN_Scenario_Entity_Keys.md` rev 2 (the entity key stays a — now stable — GUID) |
| SR-59 | SR-63 (names are labels; reusable refs use `RefKey`) |
| SR-62 | SR-63 (a GUID is the exact form; cross-scope reuse goes through `RefKey` params) — `DESIGN_Scenario_Entity_Keys.md` rev 2 G1–G6; it was only ever an open question (user: *"It was a question, not a imperative"*) |

## 13. Where the old section numbers went *(the moved rows cite these verbatim)*

| was (`DESIGN_Scenario_Rules.md`) | now |
|---|---|
| §8 intro quote, §8.0 | §4, §4.0 |
| §8.1 (the template / layered-params / child-entity / include rows) | §2.1 |
| §8.3 SR-27, SR-28, SR-32 · §8 rejected (macro lines) | §4.1 · §4.2 |
| §9 intro quotes | §0 |
| §9.1 | §2.2 |
| §9.2 diagram · rows | §3 · §5 |
| §9.3 | §6 |
| §9.4 SR-57 | §5 |
| §9.5 | §7 |
| §9.6 | §8 |
| §9.7 | §9 |
| §9.8 | not moved — still `DESIGN_Scenario_Rules.md` §9.8 (§10 here) |

## 14. Critical review — what the design got wrong or left out *(`2026-11-02` — ✅ SR-167 … SR-176 ACCEPTED — user: *"Approved."*)*

> 🔒 **User, `2026-11-02`:** *"Approved. Please take a wider critical look at the scenario macro feature and find gaps and flaws."*

**INVENTORY** *(`2026-11-02`: read `CreateEntityRequestSystem.cs` :340-660 (the request + child branch); `ScenarioSaveCore.cs` :11-35;
`DESIGN_Distributed_Scenario_Persistence.md` §6 (I1); grep `OwnerAppInstanceId =` over `Hrot/Engine` + `Hrot/Subsystems`; grep `InsertMacro` /
`MacroOrigin` over the rules and macros docs; graph `.*(Rewind|Baseline|Revert).*` Class (17 — none is an authoring-vs-live split of the world);
⚠ coverage unchecked — `check_index_coverage` is not in the CLI)*

| measured | where | breaks |
|---|---|---|
| ⛔ **a TRANSIENT request gets NO GUID** — the GUID is minted only `if (!pending.Request.IsTransient)`, and `WithDerivedGuid` adds nothing when the parent GUID is empty | `CreateEntityRequestSystem.cs:352-366`, `:641-647` | macro children are transient (SR-42′) ⇒ no derived GUID ⇒ SR-150 reconcile, an Exact ref into a macro and nested derivation have nothing to key on |
| ⛔ **children INHERIT the parent's transience** (*"a sketch's auto-spawned TKB children are part of the same sketch"*) | `CreateEntityRequestSystem.cs:439`, `:544-546` | a SAVED instance would give SAVED children ⇒ the expansion is written into the file and expanded again on the next load |
| ⛔ **save writes the LIVE components** of every entity a node is primary owner of (`IsPrimaryOwner AND NOT ScenarioIgnoreTag`), from the editor or any node | `ScenarioSaveCore.cs:11-19`; persistence §6 I1 | a top-level entity is BOTH authored and live ⇒ a scenario-level binding (SR-41) applied at load is overwritten into a literal by the next save, and SR-165 has already removed its `ParamBindings` |
| ⛔ **nothing links a TKB child to its parent** except the command hierarchy (`InitialUnitSubordinateIntent`); `SubEntityCleanupSystem` serves PARTS only | `CreateEntityRequestSystem.cs:512-519`; §6 row 2 | SR-39a (*deleting the instance removes its entities*), SR-43 (shown under the instance) and the reconcile scope have no mechanism |
| ✅ **ownership is already right** — the child branch gives children the parent's owner + their own template's `DeferredTakeOwnership` grants, exactly what a top-level scenario entity gets (load requests are `Owner = 0`) | `CreateEntityRequestSystem.cs:407-460`, `:555-575`; `StagingEntityExtractor.cs:379` | nothing — split authority survives expansion |
| ⚠ a runtime-inserted instance has no transience rule; the game-master's live additions lean transient | `DESIGN_Scenario_Rules.md` SR-104 Z6 | an `InsertMacro` mid-run, then a save ⇒ the instance is saved and inserted again on the next run |

```mermaid
classDiagram
    direction LR
    class ChildBranch { <<existing, CreateEntityRequestSystem>> one spawn loop, two sources (SR-146) }
    class TkbSource { <<existing>> ChildBlueprints — transience INHERITED · GUID child:id }
    class MacroSource { <<NEW>> macro file entities — ALWAYS transient · GUID ALWAYS derived macro:local }
    class EntityGuid { <<existing, CE-4153>> IDENTITY — who it is }
    class ScenarioIgnoreTag { <<existing>> SAVE — whether the file holds it }
    class MacroOrigin { <<NEW, unmanaged, replicated>> EntityRef Instance · Guid Local }
    class MacroInstance { <<NEW, immutable record>> macro path · args }
    ChildBranch --> TkbSource
    ChildBranch --> MacroSource
    MacroSource ..> EntityGuid : always
    MacroSource ..> ScenarioIgnoreTag : always
    MacroSource ..> MacroOrigin : stamps on each child
    MacroOrigin --> MacroInstance : Instance
```

*What the picture shows that prose hid:* today ONE flag (`IsTransient`) decides two things — whether an entity has an identity and whether it is
saved. A macro child needs the identity WITHOUT the save, so the macro source must set them apart; and only an explicit `MacroOrigin` lets
anything find a macro's entities again.

| # | finding → decision | ⭐ lean |
|---|---|---|
| **SR-167** | ⛔ transient ⇒ no GUID (measured above) | ⭐ IDENTITY and SAVE are two axes: the macro source ALWAYS stamps `Derive(instanceGuid, "macro:<local GUID>")`, whatever the transience; a nested instance derives from its derived GUID. Sketches keep no GUID (unchanged). A runtime-inserted instance (SR-171) derives its GUID from the inserting trigger's GUID + its insertion count, so replay and a branch get the same ids. Rail: two instances of one macro ⇒ distinct, stable child GUIDs on every load and node |
| **SR-168** *(amends SR-164, SR-165)* | ⛔ a scenario-level binding is lost on the next save (measured above); the same holds for a macro FILE opened in the editor | ⭐ the binder is NON-DESTRUCTIVE — it fills the live value and KEEPS the binding: ① a `Param`-form `RefSpec` keeps `Form = Param` and gets its live answer from the param's resolved value (as `@Key` keeps its key); ② `Bind` stays on its node; ③ `ParamBindings` stays on the entity (`NoReplay`). ⭐ It is removed only from TRANSIENT macro children, which are never saved. ⇒ a save writes the current value as the literal PLUS the binding, and the binding wins on the next load. ⇒ the editor MAY apply bindings (SR-164's *"must deserialise without applying"* is relaxed — applying is now harmless). Rail: load a scenario with params → save → every binding still there |
| **SR-169** | ⛔ children inherit transience (measured above) | ⭐ the macro source sets `IsTransient = true` on every child; the TKB source keeps inheriting. Rail: load → save writes the instance and ⛔ none of its entities |
| **SR-170** | ⛔ no child → instance link (measured above) | ⭐ `MacroOrigin {EntityRef Instance; Guid Local}` on every expanded entity — unmanaged (CLAUDE.md *"NEW COMPONENTS"*), replicated, recorded. ⭐ It serves: destroying an instance destroys every entity naming it (recursively, each through its owner); SR-43's tree and read-only marking; SR-150's reconcile scope; SR-96's tracking. ⛔ not `PartMetadata` (§6) |
| **SR-171** | ⚠ a runtime-inserted instance gets saved (above) | ⭐ an instance created during a RUN (`InsertMacro`, the game-master's Z1) is TRANSIENT — it and its entities never reach the file; the trigger that inserted it is what is saved (consistent with SR-104 Z6) |
| **SR-172** | ⛔ a live args edit RESURRECTS destroyed children — SR-150 creates *"a new GUID"*, and in a run a child killed and removed looks exactly like a new one | ⭐ the reconcile compares the OLD args' child set with the NEW args' child set (both computed from the file), ⛔ not with what currently exists: a child is created only if its GUID is new to the new set; one that the run destroyed stays destroyed. No tombstones |
| **SR-173** | ⛔ the macro's id and layout disagree — SR-38 says `macros/<name>/macro.json`, §5.1.1 says `macros/forces/RedQRF.macro.json`, and `MacroInstance.macro` is a bare name although `macros/` is a tree | ⭐ the id is the RELATIVE PATH under `macros/` (`forces/RedQRF`), like scenarios' rel paths (`ScenarioEnumeration.EnumerateRelPaths`); one layout, `macros/<path>/scenario.json` (a folder per macro, as for scenarios, so it can carry assets — ⚠ amended by §14.1 ①: the file keeps the ONE name `scenario.json`); §5.1.1 is corrected to it |
| **SR-174** *(restates SR-27)* | ⚠ SR-27 named the translator list — which also runs at GHOST PROMOTION — as the expander | ⭐ expansion runs ONLY where a creation REQUEST is processed (SR-146); ⛔ never in a translator. Rail: a promoted ghost instance creates nothing |
| **SR-175** | ⚠ `MacroInstance` has no wire, recording or edit-routing design (only `MacroExpansionStatus` is called replicated) | ⭐ `MacroInstance` is an immutable record written once (keyframes only); replicated as a reliable descriptor (an internal type + its wire twin, R-134) so a UI on a non-owning node shows it and routes an args edit to the owner (`EntityWriteRouter`). `MacroExpansionStatus` is unmanaged (`State` + a `FixedString128` reason) |
| **SR-176** | ⚠ a run's scenario args are not recorded — the recording holds the entities, not which args produced them | ⭐ `RecordingMetadata.ScenarioArgs` beside `FeaturesAtLoad` (`DESIGN_Node_Features.md` §6) — an evaluation report and *"run it again with the same setup"* read it |

⭐ **The four preconditions** (the editor and `macros/`, the tree, the map symbol, soldiers' height) are MEASURED in §14.1 below.

⭐ **Editor work this adds** (ui, after S3a): *Save selection as macro* must turn every reference to an entity OUTSIDE the selection into a
param (a macro is closed, SR-58) — or refuse, naming them. Filed with CE-4210.

**Rejected — one line each:**
- *Keep one `IsTransient` flag and give transient entities GUIDs everywhere* — sketches and other throwaway entities would get identities nobody uses; only the macro source needs both.
- *Strip bindings at load and keep a side copy for the save* — a second store of one fact (R-132); the non-destructive binder needs none.
- *Find a macro's entities by recomputing their GUIDs* — works for reconcile, not for a destroyed instance on another node or for the tree; an explicit link is cheaper and visible.
- *Tombstones for destroyed children* — the old-vs-new args diff answers the question with no state.

### 14.1 The four preconditions, MEASURED *(`2026-11-02` — leans SR-177 … SR-179 await the user)*

> 🔒 **User, `2026-11-02`:** *"Pls make the missing measurements"*

**Queries:** grep `ResolveScenarioDirectory(` (5 callers) and `"scenario.json"` · graph `.*(EntityTree|Orbat|Hierarchy|Outliner).*(Panel|Window|View|Model|Builder)$`
Class (1: `SharedOrbatPanelWindow`) and `.*(EntityList|EntityBrowser|SceneTree|EntitiesPanel|EntityPicker)\w*$` Class (0) · grep `ScenarioIgnoreTag`
(22 files, ⛔ none a panel) · read `ScenarioOrbatAdapter.cs`, `NotAUnit.cs`, `EntityClassShapeLibrary.cs`, `DebugPrimitiveRenderer2D.cs:500-540`,
`SpawnHeight.cs`, `GroundClampWhilePausedSystem.cs`, `CarKinematicsSystem.cs:135-147`, `InfantryVehicleStateStripTkbTranslator.cs` · ⚠ coverage unchecked

| # | the question | measured | ⇒ |
|---|---|---|---|
| **①** | can the scenario editor open and save a file under `macros/`? | ⭐ every NAS reader resolves a scenario NAME through the ONE resolver `ContentLayout.ResolveScenarioDirectory` — the prefetch (`StorageGatewayModule.cs:327`), the load (`ClusterMaster.cs:1832`), the save merge (`StorageProcessManager.cs:217`), the inventory (`AssetInventoryProcessManager.cs:292, :375`). ⭐ Two non-`scenarios/` roots already work this way, by a NAME PREFIX: recipes (`recipes/scenarios/<seed>`) and opened copies (`opened/…`) (`ContentLayout.cs:128-140`). The file in the folder is always `scenario.json` — ⚠ spelled as a literal in FIVE places (`EditorScenarioSession.cs:55`, `HrotScenarioSaveHandler.cs:40`, `StorageProcessManager.cs:250`, `ScenarioEnumeration.cs:55`, `ScenarioNewAssetService.cs:171`) | ✅ **yes, with one arm in the resolver**: a macro is the scenario NAME `macros/<path>` ⇒ open, load, save and prefetch follow with no other change. ⇒ SR-173 amended: the file is `macros/<path>/scenario.json` (⛔ not `macro.json` — one file name), `header.kind = macro`. ⚠ The *Open* listing enumerates only `scenarios/` (`ContentLayout.cs:46-50`) ⇒ an *Open macro* listing over `macros/` (same `ScenarioEnumeration`) — ui, with CE-4210. The five literals → CE-4211 |
| **②** | does the entity tree show expanded entities under their instance? | the ONE entity tree is the ORBAT (`SharedOrbatPanelWindow` → `ScenarioOrbatAdapter`): every entity with `EntityInfo`, parent = `UnitSubordinate.Commander` ONLY (`ScenarioOrbatAdapter.cs:19, :61-75`); drag assigns a commander (`:230-260`). ⭐ No UI reads `ScenarioIgnoreTag` | ⚠ **shown, but not under the instance** — as roots, or under their commander. ⇒ SR-177 |
| **③** | does a non-unit positioned entity get a map symbol? | every positioned entity except the map camera, a round and a cloud is drawn, picked and labelled as a unit (`NotAUnit.cs`); its outline comes from its DIS class chain (`EntityClassShapeLibrary.ProfileOfClass`, R-280's one class table); an UNMAPPED class draws a fallback rectangle (`DebugPrimitiveRenderer2D.cs:519-540`) — still pickable and draggable | ✅ **SR-70 works as soon as the instance exists** (a rectangle). ⇒ SR-178 for a proper marker |
| **④** | do dismounted soldiers land on the ground after relocation? | ⭐ the CREATION path already chooses each entity's birth Z: `SpawnHeight` = `OnLevel(n)` (the n-th surface at its own x, y — 0 = the ground, also inside a building) or `AboveLevel(n, h)`, resolved by `NetworkSpawningSystem` through `TerrainWorld.ResolveLevel`; with no terrain resident the sent Z stands (`SpawnHeight.cs`); children inherit the request's (`CreateEntityRequestSystem.cs:547`). Afterwards persons stay on the surface: on the shared muscle they are movement-model bodies (they keep `VehicleState`; the paused clamp covers *"a vehicle or person"*, `GroundClampWhilePausedSystem.cs:6-12`), on the Stride muscle crowd agents (`InfantryVehicleStateStripTkbTranslator`) | ✅ **yes — at birth, by the existing mechanism**. ⇒ SR-179 replaces SR-127's *"Z + the anchors' height difference"* |

| # | decision | ⭐ lean |
|---|---|---|
| **SR-177** | the ORBAT and a macro | ⭐ the tree's parent = the commander if there is one, ELSE `MacroOrigin.Instance` (SR-170) — a macro's top units sit under the instance, their subordinates under them; the instance carries `EntityInfo` (its name). ⭐ Dragging a macro entity to a new commander is refused with SR-43's *"from macro X — edit the macro or its args"* |
| **SR-178** | the instance's map marker | ⭐ ONE class in `EntityClassTable` (`ScenarioMacro`) + ONE `ProfileOfClass` row — the R-280 table every display reads; until then the fallback rectangle (pickable, draggable) is enough to build S3a |
| **SR-179** *(amends SR-127)* | a relocated child's Z | ⭐ a relocated child of a GROUNDED type (its template clamps — `GroundClampingConfig.BaseRequiresClamping = 1`, persons and vehicles) is born with `SpawnHeight.OnGround` at its new x, y; a non-grounded one (an aircraft) keeps *authored Z + the anchors' height difference*. ⭐ A PINNED macro (SR-156) uses the authored Z as is. ⇒ uneven terrain, slopes and a soldier on open ground all land right, with no new mechanism. ⚠ A soldier authored on an upper FLOOR of a building lands on the ground at a new place — correct, the building is not there |

### 14.2 The user's answers to §14.1, and PLACEMENT at a new place *(`2026-11-02` — ✅ SR-180 … SR-183 ACCEPTED, SR-180 amended by SR-184 §14.3)*

> 🔒 **User, `2026-11-02`:** *"being created from macro doesn't change the commander hierarchy, so the current orbat panel has no need to somehow
> reflect the entity that are created by macros … I think we need some other hierarchy view"* · *"Yes, to a specific map marker for a macro
> entity."* · *"regarding how entities get created from the macro. This might not be trivial, because there might be specific rules how to create
> entities at places that are not prepared or ready or suitable for placing a new entity. Like if we create a platoon on the beach, half of the
> platoon would be standing in the water, which is not desired. The same to create entities inside the buildings. That needs some design."* ·
> *"scenario macros are not units, just scenario part. They shouldn't be movable under a commander, so the refusal is okay."*

| id | outcome |
|---|---|
| **SR-177** | ⛔ **WITHDRAWN** — the ORBAT stays the command tree; macro entities are shown by the Scenario view of `DESIGN_Entity_Hierarchy_Views.md` (HV-1 … HV-5). ✅ The refusal half stands: a macro entity cannot be dragged under a commander |
| **SR-178** | ✅ **ACCEPTED** — one `ScenarioMacro` class in `EntityClassTable` + one `ProfileOfClass` row, a dedicated marker |
| **SR-179** | ⛔ **SUPERSEDED by SR-180 … SR-183** — *"born on the ground"* is only the height half; WHERE on the ground is the real question |

**INVENTORY** *(`2026-11-02`: graph `.*(Water|Surface(Type|Kind|Class)|Terrain(Type|Material)|Passab|Walkab|Traversab).*` Class (6) and
`.*(Placement|Placeable|SpawnPoint|SpawnSpot|Snap|NearestValid|FindValid|Footprint).*` Class (~60, mostly snapshots); grep `ProjectToNavmesh`,
`SurfaceTypeAt`, `INavmeshProvider`; read `DESIGN_Add_Entity_Picker.md` D6b; ⚠ coverage unchecked)*

| what exists | where | so |
|---|---|---|
| ⭐ the creating node already resolves a PLACEMENT INTENT carried on the request — `SpawnHeight {Mode, Level}`, resolved from its own terrain, the sent Z ignored | `DESIGN_Add_Entity_Picker.md` D6b; `SpawnHeight.cs`; `NetworkSpawningSystem` | ⭐ the pattern to EXTEND — a horizontal intent beside the vertical one |
| ⭐ nearest valid point on the navmesh, per agent layer (infantry / vehicle): `INavmeshProvider.ProjectToNavmesh(pos, out snapped, layerMask)` — the navmesh already excludes water (*"water = unwalkable"*), walls and too-steep ground, and includes building floors | `Navigation/INavmeshProvider.cs:28`; `DESIGN_Terrain_World.md:90`; `NavmeshGizmo.cs:13` (Infantry / Vehicle) | ⭐ "is this spot fit for THIS entity" is already answered |
| the terrain without a navmesh still knows ground cover: `TerrainWorld.SurfaceTypeAt(x, y)` → `Open \| Forest \| Water` | `Terrain/TerrainWorld.cs:17, :749` | the fallback check where no navmesh is resident |
| a navmesh is held on the SimHost (`SimHostNodeBootstrapper.cs:60`), the editor (`EditorSubsystem.cs:213`) and the shared terrain residency (`Hrot.Core/Services/TerrainResidency.cs:50`) | as cited | ⚠ whether the BRAIN node (who usually creates) keeps one resident — not measured |
| an entity's footprint (length × width) | `Diagnostics/Gizmos/EntityFootprint.cs` | spacing between placed entities |

```mermaid
sequenceDiagram
    participant X as Expander (child branch)
    participant R as PlacementResolver (NEW, shared)
    participant N as INavmeshProvider (existing)
    participant T as TerrainWorld (existing)
    participant C as creation (SpawnEntityCommand)
    X->>X: relocate the child's authored point to the instance anchor (§10)
    X->>R: Resolve(point, layer of its template, MaxShift, already taken spots)
    alt a navmesh is resident
        R->>N: ProjectToNavmesh(point, layer)
        N-->>R: the nearest walkable spot (dry, not inside a wall, not too steep)
    else terrain only
        R->>T: SurfaceTypeAt(point) is not Water, else search outward in rings
    end
    R-->>X: Exact · Shifted(by d m) · Failed(why)
    alt every child placed
        X->>C: create each at its resolved spot (SpawnHeight gives Z)
    else any child Failed
        X-->>X: expansion FAILS — nothing created, the reason names the child
    end
```

*What the picture shows that prose hid:* the placement check is a step BETWEEN relocation and creation that the whole macro passes or fails
together — so a platoon is never half in the water and half missing; and the check itself is the navmesh's own answer, not a new rule set.

| # | decision | ⭐ lean |
|---|---|---|
| **SR-180** | ONE placement resolver, not a macro feature | ⭐ `PlacementResolver.Resolve(point, layer, maxShift, taken)` → `Exact \| Shifted \| Failed`, in the shared creation code beside `SpawnHeight`; used by the macro expander, ⭐ and offered to Add Entity, the game-master placement (SR-104 Z1) and a runtime `InsertMacro` — ⛔ never a second placement check per tool. The LAYER comes from the child's template mobility: infantry, vehicle, amphibious (water allowed), air (always Exact) |
| **SR-181** | what "suitable" means | ⭐ the spot projects onto the navmesh of its layer within `maxShift` — so dry land, not inside a building's walls, not too steep, for that kind of entity. ⭐ With no navmesh resident: terrain only — not `Water` (unless amphibious), searched outward in rings. ⭐ Entities already placed in this expansion count as taken, spaced by their footprints, so two never land on one spot |
| **SR-182** | when a spot cannot be found | ⭐ the WHOLE expansion fails — nothing created, `MacroExpansionStatus = Failed` (runtime) or the load refused (validator, SR-149), naming the child and why (*"Blue Platoon / Rifleman 3: no dry ground within 30 m"*) — ⛔ never a partly placed group. ⭐ `maxShift` is per macro (`header.placement.maxShift`, default 30 m); a macro that must stand exactly where authored is `relocatable: false` (SR-156) and skips the resolver |
| **SR-183** | buildings, and the author's view | ⭐ a RELOCATABLE macro places on the ground: an indoor-authored child projects to the nearest walkable spot at the new place (usually outside — the building is not there). ⭐ Occupying a building at the new place is a BEHAVIOUR, not placement: the building comes in as a param (`EntityLink`) and an *occupy* order moves the units in after spawn. ⭐ In the editor, dragging an instance shows every child's ghost — green (exact), yellow with an arrow (shifted), red (no spot) — from the SAME resolver; dropping with any red is refused, saying which |

**Rejected — one line each:**
- *Spawn as authored and let the movement model sort it out* — a soldier born in the sea or inside a wall stays there; the navmesh never sees it.
- *Per-macro placement rules written by the author* — every macro would re-encode what the navmesh already knows.
- *Drop the children that do not fit* — a platoon silently missing a section is worse than a loud refusal.
- *Placement inside the expander only* — Add Entity and the game master need the same answer (one implementation).

### 14.3 Placement is a QUERY the navigation solver answers · many instances of one macro *(`2026-11-02` — ✅ SR-184 … SR-188 ACCEPTED — user: *"Approved."*)*

> 🔒 **User, `2026-11-02`:** *"approved the switchable hierarchy view. approved the relocation of entities to suitable place. Just that cannot happen
> on the brain, because the brain doesn't have the navmesh. The navmesh is part of the muscle component, the sim host usually. So the whole
> placement needs to be a query that the muscle node answers."* · *"showing the outcome when we drag the macro instance entity in the editor on the
> map. This idea is nice, but not sure what would it take. As a macro can create nested macro entities that needs to be expanded as well."* ·
> *"how do we handle instantiation of the same macro multiple times in the scenario? Do the entities expanded from that macro get different,
> unique GUIDs? And what happens to their ref keys? … the upper level scenario might want to reference entities by ref keys. So I would not refuse
> it. I mean the duplication. And just find the first matching entity."* · *"Entities should find the place outside of the building."* · *"yes to
> refusing to instantiate macro where some entity fails to find a suitable place."*

✅ **Accepted:** SR-180 … SR-183 (placement — with SR-184's amendment: it runs where the navmesh is) · HV-1 … HV-5 (`DESIGN_Entity_Hierarchy_Views.md`).

| measured `2026-11-02` | where |
|---|---|
| ⭐ the precedent: a Brain request answered by the NAVIGATION SOLVER over DDS, batched, keyed by a request id, points as ENU offsets from a batch origin (AQ107 B) — `PathRequestBatch` → `PathResponseBatch`, four translators (Brain egress / Solver ingress / Solver egress / Brain ingress); in-process the same pair is the `PathfindingRequestEvent` / `PathfindingResultEvent` bus events | `Hrot.Network.NED/SimHost/PathfindingTranslators.cs:27, :127, :233, :313`; `Navigation/PathfindingEvents.cs:7-19`; `NavigationSolverModule` |
| the navmesh lives with the solver: the SimHost (`SimHostNodeBootstrapper.cs:60`) and the editor (`EditorSubsystem.cs:213`) | as cited |

```mermaid
sequenceDiagram
    participant X as Expander (the creating node, e.g. Brain)
    participant S as Navigation solver (SimHost / editor) — NavigationSolverModule
    participant G as ScenarioLoadStep
    X->>X: FLATTEN the whole instance tree from the files — nested macros, composed transforms, every child's relocated point + layer
    X->>X: the instance gets MacroExpansionStatus = Expanding and an InitialPlacementIntent (the load waits on it)
    X->>S: PlacementRequestBatch { RequestId, origin, slots[ point, layer, footprint ] , maxShift }
    S->>S: per slot in order: ProjectToNavmesh(point, layer) · ring search · spacing against the slots already placed
    S-->>X: PlacementResponseBatch { RequestId, per slot: Exact | Shifted(point) | Failed(reason) }
    alt every slot placed
        X->>X: create every child at its spot, nested instances included, in ONE pass · remove the intent
    else any slot Failed
        X->>X: create nothing · status Failed, reason names the child · a load's prepare is refused
    end
    G->>G: condition ③ (no Initial*Intent left) already waits for the intent
```

*What the picture shows that prose hid:* nesting costs nothing extra — the creating node works the whole tree out from the FILES before
anything exists, so ONE request carries every child of every level, and the load gate waits for it by the condition it already has.

| # | decision | ⭐ lean |
|---|---|---|
| **SR-184** *(amends SR-180)* | WHERE placement runs | ⭐ on the node that has the navmesh — the NAVIGATION SOLVER (`NavigationSolverModule`, usually the SimHost; in the editor its own) — as a request / response pair beside the path one: `PlacementRequestBatch` → `PlacementResponseBatch` (wire twins of internal events, R-134; ENU offsets from a batch origin like `PathRequestBatch`). The creating node only ASKS. ⭐ In one process (editor, `--mode all`) the same events go over the in-process bus — one solver code path. ⚠ No solver in the cluster ⇒ a terrain-only check on the creating node (not `Water`, SR-181), stated in the status |
| **SR-185** | nested macros, and timing | ⭐ the creating node FLATTENS the whole instance tree first (pure computation from the macro files — transforms composed, SR-155) and sends ONE batch for every grounded child at every level; on the answer it creates everything in one pass. ⭐ The wait is an `InitialPlacementIntent` on the instance, so `ScenarioLoadStep` ③ waits by construction (SR-147's pattern) and a runtime `InsertMacro` stays `Expanding` until the answer. ⇒ ONE round trip per expansion, whatever the depth |
| **SR-186** | the editor's drag preview | ⭐ NOT in v1: a drop is a real re-expansion (SR-157 reconcile), which places through the solver and shows the outcome — the entities at their spots, or a refusal naming the child that has no spot. ⏭ The live ghost while dragging is the SAME request (SR-185 makes it one call), added later if wanted — S3b |
| **SR-187** | many instances of one macro — GUIDs | ✅ already unique by construction: a child's GUID is `Derive(instance GUID, "macro:<local GUID>")` (SR-167) and every instance has its own GUID, so two instances never collide; a nested instance's children derive from ITS derived GUID, so the same macro twice inside another macro is unique too |
| **SR-188** *(amends SR-65, SR-66)* | many instances — `RefKey`s | ⭐ duplicates are ALLOWED (user). ⭐ `@Key` resolves to the FIRST match, searched deterministically: ① the referencing scope and outward (nearest scope wins, SR-65); ② if none, the entities of NESTED instances, breadth-first, instances in file order. ⭐ A qualified path `@PlatoonB/SL` names one exactly. ⭐ An ambiguous key is a WARNING, never a refusal — the editor and the load log say *"@SL matches 3 entities; using Platoon A's"*. ⛔ SR-66's *"duplicate keys in one scope are refused"* is withdrawn; a MISSING key still fails loudly |

**Rejected — one line each:**
- *Placement on the Brain* — the Brain holds no navmesh (user).
- *One request per nesting level* — N round trips and N waits; flattening from the files needs none.
- *A live drag ghost in v1* — real cost for a convenience; the drop already shows the outcome.
- *Refusing duplicate keys* — an upper scenario legitimately references "the squad leader" of whichever platoon comes first (user).

### 14.4 Previewing a runtime insertion · avoiding existing entities · telling transient from saved on the map *(`2026-11-02`)*

> 🔒 **User, `2026-11-02`:** *"I'm thinking about a use case where the macro expansion is triggered by a trigger or a behavior action and only the
> parameter … says where … So this is something which is not previewable in the scenario editor normally"* → *"Yes, to avoid existing entities
> fix. Yes to the preview button."* · *"how on the map to differentiate the entities that are transient, meaning they will not be saved to a
> scenario, from those they will … I need to see immediately what entities are what. So maybe by some visual indicator … maybe darkened color of
> the entity shape or something like that."*

| measured `2026-11-02` | where |
|---|---|
| an avatar's colour is its SIDE (`AffiliationColors.For`) | `EntityPresentationGizmo.cs:55, :71` |
| ⭐ a per-entity CONDITION bitmask already reaches the renderer — `Damaged` 1 · `Immobile` 2 · `Destroyed` 4 (an X through the shape) | `GizmoMap.Presentation/Shapes/EntityShapeCondition.cs`; set in `EntityPresentationGizmo.cs:40-45` |
| `ScenarioIgnoreTag` = *"never in the file"*: macro entities, live additions, sketches, traffic replicas (parts and terrain objects are not drawn as units) | `ScenarioSaveCore.cs:16`; §2.2 |

| # | decision | ⭐ lean |
|---|---|---|
| **SR-189** ✅ `2026-11-02` | previewing an `InsertMacro` (a trigger's or a behaviour's) | ⭐ a **Preview** button on the action in the trigger's `do`-list editor (and wherever a behaviour's insert action is edited): it creates a TRANSIENT instance (`IsTransient` ⇒ `ScenarioIgnoreTag`, never saved) at the action's own anchor (`at` + `heading`) with the action's own args — the same expansion, solver placement included. ⭐ When the anchor is a point entity (`at: "@RallyPoint"`), dragging that point re-runs it (reconcile, SR-157). ⭐ Cleared by *Clear preview*, by Play and by Save. ⭐ The most faithful check stays *Play → fire the trigger by hand (game master Z2) → rewind* — it meets the run's real state |
| **SR-190** ✅ `2026-11-02` *(amends SR-181)* | spots already occupied | ⭐ the solver also keeps clear of EXISTING entities near each slot (their footprints, `EntityFootprint`), not only of the slots placed in this expansion — the request carries no list; the solver reads the entities it already replicates. A slot that cannot get clear within `maxShift` fails like any other (SR-182) |
| **SR-191** ✅ `2026-11-02` | how a transient entity looks on the map | ⭐ one more CONDITION bit, `Transient = 8`, set from `ScenarioIgnoreTag` — drawn at **reduced opacity (≈ 55 %) of its normal side colour**, outline kept solid so the shape and side stay readable; ⭐ selecting a macro INSTANCE draws a line to every entity it expanded (SR-192 — supersedes the halo first proposed here). ⭐ Shown in the scenario EDITOR's authoring map only (in a run every entity is live — nobody needs the saved / not-saved split there); a map-layer toggle turns it off. ⭐ The same split is the ORBAT Scenario view's *Saved* / *Transient* groups (HV-3) |
| **SR-192** ✅ `2026-11-02` | lines from a selected instance to its members | ⭐ the SQUAD gizmo's pattern, measured: `SquadGizmo` (`ScenarioEditor/Gizmos/SquadGizmo.cs:23-53`) is a `[GizmoProjector(UnitRoster, SquadCognitiveState, SimTransform, Family = SquadAssignment)]` stateless gizmo that the map draws for the SELECTED and PINNED squads, a line from the commander to every member (`draw.DrawLine`, layer `SquadCommand`). ⭐ So: ONE `MacroMembersGizmo`, `[GizmoProjector(MacroExpansionStatus, SimTransform, Family = MacroMembers)]` (keyed on the instance's unmanaged status — `MacroInstance` is a managed record), a thin line in the macro MARKER's colour (SR-178) from the instance to every entity whose `MacroOrigin.Instance` is it — ⛔ not a side colour, so it never reads as a command line. ⭐ DIRECT members only: a nested instance is itself a member with its own marker; select it for its lines. ⭐ The family is one more bit in the gizmo family enum (`AiOverlayFlags`, a `ushort` with bits 0–8 used — `MacroMembers = 1 << 9`). ⭐ A failed expansion draws no lines and the status reason over the marker (SR-182). Rail: a selected instance with three members draws three lines; an unselected one draws none |

**As built `2026-11-03` (ui, W-M1; the lines below SUPERSEDE the matching lean wording above where they differ):**

| row | as built | deviation |
|---|---|---|
| **SR-191** transient look | `EntityShapeCondition.Transient = 8`, set in `EntityPresentationGizmo` when the entity has `ScenarioIgnoreTag` AND the setting `map.entity.dimTransient` (`TransientLookSetting`, default OFF) is on; only the scenario EDITOR's map starts it on (`MapInteractionContext.DimTransientEntities`, written before the user's `map-layers.json` loads so their own tick wins). The layer panel's Map group has the row *Dim transient entities* (`MapLayerGroup.DimTransientSetting`, read and written with the family scopes; a `…Setting` row is no per-view layer). Rails: bit set / absent (setting off, no registry) · the fill colour is 55 % of the side colour's alpha and the footprint is railed | ⚠ **every shape profile is OUTLINE-ONLY** (`IsFilled` is never read), so there was no fill to dim: `PerspectiveShapeRenderer` now draws a filled FOOTPRINT quad at 55 % under the outline (and `DebugPrimitiveRenderer2D`'s unmapped-class rectangle likewise); the outline keeps the full side colour |
| **SR-192** member lines | `MacroMembersGizmo` (`Hrot.Presentation/ScenarioEditor/Gizmos`), `AiOverlayFlags.MacroMembers = 1 << 9`: a thin line from the instance to every entity whose `MacroOrigin.Instance.Resolve(view)` is it (direct members), in `MacroMarker.LineColour` (violet 170,90,220 — ONE definition, `Hrot.Common.Diagnostics.Gizmos.MacroMarker`, also the marker's colour); `Failed` ⇒ no lines and `macro failed: <reason>` over the marker. Layer `SquadCommand`. Rails: three members ⇒ three lines (a stranger's not) · selected draws, unselected does not · Failed draws the reason only | ⚠ the family is NOT a brain family: `GizmoFamilies.IsBrainFamily` excludes it (since CE-1329 every brain family — SquadAssignment too — is pinned-only, which would have made *selecting* the instance draw nothing). It is not in `GizmoFamilies.All`, so it has no Brain-tab tick and no pin; **selecting the instance is the switch**. Layer: reused `SquadCommand` (a layer of its own would move `LayerControlDto.FirstUntoggledLayer` for four lines) |
| **SR-178** marker | `DefaultEntityShapeLibrary.ScenarioMacro` ("scenario_macro": a square frame and an M, solid lines only) · `EntityClassShapeLibrary.ProfileOfClass["ScenarioMacro"]` points at it · `EntityPresentationGizmo.ColourOf` gives a `MacroInstance` entity `MacroMarker.Colour`, every other entity its live side. Still pickable (its pick box is unchanged) | — |

**Rejected — one line each (SR-191):**
- *A darker shade of the side colour* — shades already separate sides and conditions; a dark-blue friend next to a dark-red enemy on a dark map stops reading.
- *A dashed outline* — MIL-STD-2525's dashed frame means *planned / anticipated / suspected*; a military user would read a real, present unit as not there.
- *A corner badge only* — precise, but unreadable at the zoom where a whole platoon is visible; ⏭ may be added beside the opacity.
- *Always on, every map* — the Player and the instructor see live entities; the split is an authoring question.
- *(SR-192) A halo on the members instead of lines* — a halo says "selected", not "from there"; the squad's lines already teach the user what a link line means.

## 15. S3a build design — the expander, placement, validator, staging *(backend, `2026-11-02` — the dispatch's items ④–⑦; ⭐ as-built folded back per item)*

**INVENTORY** *(`2026-11-02`: read `CreateEntityRequestSystem.cs` 1-651 · `ScenarioLoadStep.cs:260-320` · `StagingEntityExtractor.cs:180-260` (usings:
`Fdp.Toolkits`, `Hrot.Common`, `Hrot.Core` only) · `BusEntityCreationRequestSource.cs` · `EntityCreationPack.Build` callers (6 hosts: CGF, Editor,
SimHost, IG, Traffic, Stride) · `PathfindingEvents.cs` · grep `ScenarioBehaviorRemapper` (it is `Fdp.Toolkits`); ⚠ graph index pre-dates S0 (no
`RefSpec` node) — grep only for this sweep, coverage unchecked)*

| measured | where | so |
|---|---|---|
| the scenario extractor turns a scenario-shaped JSON into `EntityCreationRequest`s: staging repo through the ONE `ScenarioSerializer`, fresh network ids, the internal-ref remap (SR-45), the file key as `EntityGuid` | `StagingEntityExtractor.Extract` | ⭐ a macro file IS scenario-shaped ⇒ the expander READS it with the extractor — ⛔ no second JSON→components path |
| the extractor lives in `Hrot.CGF` but depends only on `Fdp.Toolkits` + `Hrot.Common` + `Hrot.Core` | its usings | it MOVES to `Hrot.Common` (the Q65 precedent that moved `CreateEntityRequestSystem`): every host composing `EntityCreationPack` can then expand (SR-148) |
| an in-process creation request = an `EntityCreationRequest` published on the bus, read by `CreateEntityRequestSystem` two ticks later | `BusEntityCreationRequestSource` | children re-enter the ONE request path (owner = this node) — ids, ACKs, ownership grants, TKB children, transience: all as today |
| the load gate waits on ① consumed requests ② nothing `Constructing` ③ no `Initial*Intent` left | `ScenarioLoadStep.cs:265-310` | a macro wait is one more intent on the instance, held until every child EXISTS (no window between the intent's removal and the children's construction) |

```mermaid
classDiagram
    direction LR
    class CreateEntityRequestSystem { <<existing, every ECS node>> request → SpawnEntityCommand · children }
    class IMacroExpander { <<NEW, Hrot.Common>> TryBegin(request, networkId, guid, owner) }
    class MacroExpander { <<NEW, Hrot.Common>> flatten · bind · resolve · relocate · derive GUIDs · ask placement · publish child requests }
    class StagingEntityExtractor { <<MOVED Hrot.CGF → Hrot.Common>> file JSON → requests (ids, remap, keys) }
    class IMacroLibrary { <<NEW>> TryRead(path, out json, out why) }
    class StagedMacroLibrary { <<NEW>> roots: node staging · content root }
    class ParamBinder { <<item ①>> }
    class MacroExpansionIntent { <<NEW, transient managed, on the instance>> awaited child ids · parked requests }
    class PlacementRequestBatch { <<NEW event + wire twin>> RequestId · Origin · Slots · MaxShift }
    class PlacementSolverSystem { <<NEW, navigation solver node>> ProjectToNavmesh · rings · footprints }
    class ScenarioLoadStep { <<existing>> ③ waits on MacroExpansionIntent }
    CreateEntityRequestSystem --> IMacroExpander : a MacroInstance request
    IMacroExpander <|.. MacroExpander
    MacroExpander --> IMacroLibrary
    IMacroLibrary <|.. StagedMacroLibrary
    MacroExpander --> StagingEntityExtractor
    MacroExpander --> ParamBinder
    MacroExpander ..> MacroExpansionIntent : stamps, then clears
    MacroExpander ..> PlacementRequestBatch : one per expansion (SR-185)
    PlacementSolverSystem ..> PlacementRequestBatch : answers
    ScenarioLoadStep ..> MacroExpansionIntent : waits
```

*What the picture shows that prose hid:* the expander adds no spawning — it turns FILES into ordinary creation requests and hands them back to
the one request path; its only state is one intent on the instance, which the load gate already knows how to wait for.

```mermaid
sequenceDiagram
    participant R as CreateEntityRequestSystem (owner node)
    participant X as MacroExpander
    participant L as IMacroLibrary
    participant S as PlacementSolver (navmesh node, bus or DDS)
    participant B as bus (EntityCreationRequest)
    R->>R: the instance's own SpawnEntityCommand (as any entity) + MacroExpansionStatus Expanding
    R->>X: TryBegin(instance request, its id, its GUID, owner)
    X->>L: read macros/PATH/scenario.json, recursively for nested instances (cycle or depth over 8 fails)
    X->>X: per entity: ParamBinder (args ▸ defaults, resolved outside) · RefResolve in the macro scope · Relocation (anchor → instance)
    X->>X: GUID = Derive(parent GUID, "macro:" + file key) · IsTransient · MacroOrigin · owner = the instance's
    X->>S: PlacementRequestBatch (every grounded child of every level)
    S-->>X: PlacementResponseBatch (Exact / Shifted / Failed per slot)
    alt every slot placed
        X->>B: one EntityCreationRequest per child (all levels), each at its spot
        X->>X: intent holds their ids until each EXISTS, then status Done and the intent goes
    else any slot Failed / file missing / binding wrong
        X->>X: status Failed + reason naming the child · nothing published
    end
```

*What the picture shows that prose hid:* nested macros are flattened from the FILES before anything is created, so one placement round trip
serves the whole tree, and a failure leaves nothing half-built.

| # | decision | why |
|---|---|---|
| E-1 | ⭐ the expander publishes child REQUESTS (not `SpawnEntityCommand`s) owned by this node | ONE spawn path: a child that is a TKB composite still gets its TKB children, its grants, its ACKs; SR-146's *"one child-spawn routine"* holds by construction |
| E-2 | ⭐ a nested instance is created as a child (transient, `MacroOrigin`, `MacroExpansionStatus = Done`) and is NOT expanded again — its children are already in the flattened set | SR-185's one pass; the `Done` status is the marker the request path reads |
| E-3 | the extractor MOVES to `Hrot.Common` (namespace `Hrot.Common.Scenario`) — a pure move | every host can expand (SR-148); ⛔ no second file reader |
| E-4 | ⭐ a host composing `EntityCreationPack` with no macro library refuses a `MacroInstance` request LOUDLY (status `Failed`, *"this node has no macros package"*) | the silent-default rule: never a quietly un-expanded instance |
| E-5 | the wait = `MacroExpansionIntent` (transient managed, NoScenario/NoReplay) on the instance; `ScenarioLoadStep` ③ gains one line | SR-147 / SR-185 by construction; the intent is cleared only when every child id exists (no gap before ②) |
| E-6 | ⏭ no solver reachable within the wait limit ⇒ the terrain-only check on the creating node (SR-184's fallback), stated in the status reason | SR-184 |

### 15.1 As-built — item ④, the expander *(backend, `2026-11-02`)*

| as built | where | deviation from the rows above, and why |
|---|---|---|
| ⚠ **E-3 SUPERSEDED — the extractor is NOT moved.** The expander takes the EXISTING seam `IScenarioEntityExtractor` (`Hrot.Core/Network`), which gained one overload with `ExtractionPasses(BeforeResolve, AfterResolve)`; `StagingEntityExtractor` (still `Hrot.CGF`) runs them over every component, brain-slot / mission-task params blob and route waypoint | `IScenarioEntityExtractor.cs`; `StagingEntityExtractor.ApplyPass` | ⭐ a rail forbids IG from wiring any extractor (`NodeRolePersistenceRails.IgCompositionRoot_WiresNoScenarioEntityExtractor`, Node Roles §7.1 / R-140). ⇒ SR-148's *"any node may expand"* holds for every node that may EXTRACT (CGF, the editor, `--mode all`); IG and a pure SimHost refuse loudly (E-4) |
| `MacroExpander.Expand` — pure: ③ `ParamBindings` on the file JSON → extract with bind → (remap + `@Key` resolve in the MACRO's own scope, SR-58) → relocate; each request: GUID `Derive(instance, "macro:" + file key)`, transient, `MacroOrigin`, owner = the instance's, `ParamBindings` dropped; a nested instance flattened recursively and created `Done` | `Hrot.Common/Macros/MacroExpander.cs` | refusals (each names the path): a missing file · not a macro (`header.Kind`) · an arg the macro does not declare · a cycle · depth > 8 · a pinned macro placed elsewhere (> 0.5 m or > 1°) · a file entity without a key |
| `MacroExpansionSystem` (Input, every frame, every pack) — drives an instance created HERE: expand → publish the child requests on the bus (the ONE request path) → hold `MacroExpansionIntent` until every child id is in the entity map → `Done`; failure ⇒ `Failed` + reason, nothing published; children not all present after 3000 ticks ⇒ `Failed` | `Hrot.Common/Macros/MacroExpansionSystem.cs`; `EntityCreation.RegisterOn` + its `Unserviceable` check | ⭐ `CreateEntityRequestSystem` stamps `Expanding` + the intent on an instance it creates (step 3.7) — a ghost / promotion never passes there (SR-174) |
| args resolve in `WorldRefScope` — the live world's `EntityGuid`s (and `RefKey`s **where the world registers one** — ⚠ the live world does NOT register `RefKey` today: only the staging repo does, so `@Key` args resolve only by GUID until that is fixed) | `MacroExpansionSystem.cs` | SR-188 first-match for duplicate keys |
| `ScenarioLoadStep` ③ waits while any `MacroExpansionIntent` exists | `ScenarioLoadStep.cs` | SR-147 by construction |
| `FileMacroLibrary.ForNode(stagingRoot)` = the node's staging root, then the content source tree; `InMemoryMacroLibrary` for tests | `Fdp.Toolkits/Scenario/Macros/MacroLibrary.cs` | item ⑦ stages the package into that root |
| CGF and the editor pass `Macros` | `CgfNodeBootstrapper.cs`, `EditorNodeBootstrapper.cs` | each with ITS OWN extractor instance — no BP-509 remap broadcast for a macro's file keys |
| ⚠ **measured while building:** an identity rotation faces EAST (compass 90°) — a macro authored with entities "unturned" faces east; the anchor's `Heading` 0 is north | `WorldRotation.ToHeadingDeg` | authors: an anchor heading and the entities' headings are in the same compass frame |
| rails `MacroExpanderTests` (6): transient / owned / derived / marked · two instances distinct, one instance stable · moved + turned · an arg overrides the default through the file's bindings · nested, transforms composed · five refusals + a pinned macro at its anchor | `Hrot.SimHost.Tests` | red-proved (children not transient ⇒ red) |
| ⏭ not in ④ | — | placement (⑤ — children are created at their relocated points), the validator in the PREPARE (⑥ — today a bad macro fails at expansion, after the load's prepare), reconcile on an args edit (⑥), staging of the package (⑦) |

### 15.2 As-built — items ⑤ placement and ⑥ validator, reconcile, cascade *(backend, `2026-11-02`)*

```mermaid
sequenceDiagram
    participant M as MacroExpansionSystem (creating node, EVERY frame)
    participant B as bus (+ Brain/Sim pathfinding packs over DDS)
    participant S as PlacementSolverSystem (every node with NavigationSolverModule, EVERY frame)
    M->>M: Expand (files → children) · BuildPlacement (one slot per body — a nested instance is a marker, not placed)
    M->>B: PlacementRequestBatch (RequestId, SourceNodeId, MaxShift = top macro's)
    M->>M: intent.Parked = children (nothing created yet)
    B->>S: request (in-process, or dtPlacementRequestBatch 180)
    S-->>B: PlacementResponseBatch (dt 172 back to SourceNodeId)
    alt an answer within 300 frames
        alt any slot Failed
            M->>M: status Failed "placement: 'Lead' — no walkable ground within 30 m" · nothing published
        else
            M->>B: each child at its answered point → the ONE request path
        end
    else no answer (no solver in reach — E-6)
        M->>M: the same solver code, on THIS node's terrain (or unchecked) · status says so
        M->>B: children
    end
```

*What the picture shows that prose hid:* the wait is counted in FRAMES on both sides — a scenario loads while the cluster is paused, so a
solver gated on sim time (as the path solver is) would never answer, and an expansion counting ticks would never time out.

| as built | where | deviation from §15 / the rows above, and why |
|---|---|---|
| ⭐ the solver answers **every frame on the main thread**: `NavigationSolverModule.RegisterSystems` registers `PlacementSolverSystem` as an ordinary `EveryFrame` system — ⛔ NOT through the module's `WhenTimeAdvances` manual tick the path solver uses | `NavigationSolverModule.cs`; `PlacementSolverSystem.cs` | ⚠ measured: the module is `[TickMode(WhenTimeAdvances)]` + `SlowBackground`; a paused load would park its children for good. On the live world the solver also reads the resident `TerrainWorld` (a snapshot view cannot) |
| the solver's existing-entity spacing (SR-190) **skips a macro instance** — a marker standing at the anchor its own children are placed around | `PlacementSolverSystem.ExistingEntities` | otherwise every child near the anchor is pushed off it |
| (⭐ §15.4 A6: the TKB template's mobility first, then) slot layer and radius from the child's DIS type: life form ⇒ infantry 0.5 m · land platform ⇒ vehicle 3 m · surface / subsurface ⇒ amphibious 5 m · air ⇒ air | `MacroExpansionSystem.BuildPlacement` | ⚠ a child whose TKB template sets the DIS type but whose file entity does not reaches here as 0 ⇒ infantry |
| no answer in `PlacementWaitFrames` (300) ⇒ the SAME `PlacementSolverSystem.Solve` on the creating node (navmesh none, its terrain if resident); the status reason says *"placed on terrain only"* / *"placed unchecked"* and stays on `Done` | `MacroExpansionSystem.AwaitPlacement` | E-6 / SR-184 — ⭐ one placement algorithm, two places it may run |
| ⛔ SUPERSEDED by §15.4 A2 — ~~two instances expanding in ONE frame are placed against the same world~~: the solver now reserves what it handed out | — | — |
| ⭐ ⑥ the VALIDATOR runs in the load's PREPARE, before extraction: `MacroValidator.Validate(json, library)` — files, kind, args, cycle, depth, pinned anchor, every `ParamBindings` path / `"^name"` / `Bind` naming a declared param, a `bind` key inside a params blob (SR-161); any problem throws, naming every problem with its path ⇒ the load aborts on every node with nothing created | `Fdp.Toolkits/Scenario/Macros/MacroValidator.cs`; `ScenarioLoadStep.PrepareAsync`; `NodeBootstrapper` passes `FileMacroLibrary.ForNode` | SR-149 / SR-162. ⚠ a value's TYPE against its target (SR-162's second half) is still reported by the binder at expansion |
| ⭐ SR-188 — a `@Key` two entities carry resolves to the FIRST, with a warning; the load goes on (was: refused) | `ScenarioRefScope.Add` / `TryKey` (`Ambiguous`) | — |
| ⭐ RECONCILE (SR-150 / SR-157 / SR-172): a `Done` instance keeps `MacroExpandedWith{Instance, Anchor}` (474, transient); an edit (a new immutable `MacroInstance` record) or a moved anchor ⇒ expand old and new from the files, compare by GUID: kept ⇒ `SimTransform` + `EntityInfo` re-applied · new ⇒ requested · made before but destroyed in the run ⇒ stays destroyed · no longer made ⇒ destroyed | `MacroExpansionSystem.MaybeReconcile` | ⚠ a changed behaviour param reaches NEW children only (S3b). ⛔ SUPERSEDED by §15.4 A3/A4: ~~a re-expansion is not re-placed; after a restore `MacroExpandedWith` is absent~~ |
| ⭐ CASCADE (SR-170): an entity whose `MacroOrigin.Instance` is no longer in the map is destroyed by its owner | `MacroExpansionSystem.Cascade` | a nested instance going takes its own men by the same rule |
| 📌 **LIVE RUN `2026-11-02`** (`--mode all`, `scenarios/tests/test-macro-two-teams`, `--param side=Friend`): 3 entities extracted → 2 instances `Done` (no fallback reason) → 8 transient men, each `MacroOrigin` its own instance, team East (identity rotation = east) turned 90° from the north-authored anchor, per-instance args `Friend` / `Hostile`; the observer bound to the scenario param carries `Friend`. Placement translators: CGF sent 2, SimHost received 2 and answered 2 | — | ⚠ two defects the unit rails could not see, both fixed here: ① the placement translators sat inside the POOL-GATED pathfinding packs and CGF composes that set with no trajectory pool ⇒ the Brain never sent ⇒ every expansion fell back (E-6). Now gated by ROLE alone (`NedSimHostPathfindingTranslators`). ② both placement topics were keep-last-1 ⇒ two requests in one frame, one dropped. Now `KeepAll` (the CE-3095 rule for events) |
| rails: `MacroValidatorTests` (4) · `MacroExpanderTests` + 3 placement rails driven through the system (asked once and parked · one Failed ⇒ nothing · no answer ⇒ placed here and said) · `PlacementSolverSystemTests` (9) · `PlacementTranslatorsTests` (3) | `Fdp.Toolkits.Tests`, `Hrot.SimHost.Tests`, `Hrot.Network.NED.Tests` | red-proofs in the report |

### 15.3 As-built — item ⑦: the macros package on every node · scenario args *(backend, `2026-11-02`)*

```mermaid
graph TD
    NAS["NAS: macros/ (whole tree)"] -->|"StorageGatewayModule.StageMacros (inside every prefetch)"| NODE["every node: {node root}/macros (beside TKB/)"]
    NODE --> LIB["FileMacroLibrary.ForNode(node root)"]
    REQ["POST /scenario/load/live {args} · --param k=v"] --> INT["ScenarioLoadSequence.LiveLoadIntent(.., args)"]
    INT -->|"TransitionStateIntent.ScenarioArgsJson → TransitionPayloadDto.ScenarioArgs"| MASTER[ClusterMaster]
    MASTER -->|"EditLoadHandlerPayload.ScenarioArgsJson → NodeTransitionPayloadDto.ScenarioArgs (load steps only)"| CTX["LoadPhaseContext.ScenarioArgsJson (every node)"]
    CTX --> STEP["ScenarioLoadStep: header.params ▸ args → ParamBinder on the TOP-LEVEL entities (SR-41)"]
    STEP --> RES["ScenarioDescriptionResident.Args"]
    RES -->|"RecorderTickSystem.StampWorld"| META["RecordingMetadata.ScenarioArgs (SR-176)"]
```

*What the picture shows that prose hid:* the args ride the SAME message every node already reads for the load (as `FeatureConfigsAtLoad`
does) and leave the run through the SAME resident singleton that already names the scenario in its recording — no second channel either way.

### 15.4 As-built — the S3a debt, A1–A7 *(backend, `2026-11-02` — `HANDOFF_Coordinator_To_Backend_Macros_Debt_And_S3b.md` Part A)*

```mermaid
sequenceDiagram
    participant U as editor / API (moves the instance)
    participant M as MacroExpansionSystem (instance owner)
    participant S as PlacementSolverSystem (reservations, 600 frames)
    U->>M: new MacroInstance record / anchor moved
    M->>M: MaybeReconcile — the SAME record and the SAME anchor? nothing to do
    M->>M: expand "now" from the files (children keep their GUIDs)
    alt anchor moved and the macro is Relocatable
        M->>S: PlacementRequestBatch, each slot's Self = the live child's network id (0 for a new child)
        M->>M: intent {Parked, ReconcileFrom = old, ReconcileTo = new}
        S->>S: the moving entities are no obstacle · its old reservations released · every other reservation is
        S-->>M: answer
        alt any slot Failed
            M->>M: status Failed "re-placement: 'Lead' — no walkable ground, old placement kept" · nothing moved · baseline = new (no retry loop)
        else
            M->>M: ApplyReconcile at the answered points (kept moved, asking the owner when not this node's · new requested · gone destroyed)
        end
    else args-only edit, or not relocatable
        M->>M: ApplyReconcile (no placement)
    end
```

*What the picture shows that prose hid:* a re-placement is the SAME placement query as the first expansion — the only new field is
`PlacementSlot.Self`, which tells the solver which existing bodies are the ones moving (so they are not in their own way); and the
solver remembers what it handed out, so two expansions answered in one frame — or a frame apart, before the children exist — do not
land on each other.

| item | as built | where | deviation, and why |
|---|---|---|---|
| A1 SR-65/188 | the live world registers `RefKey` (every world, beside `EntityGuid`) ⇒ a runtime `@Key` arg resolves against the LIVE world; two entities carrying one key ⇒ the FIRST, with a warning (the load's rule, SR-188) | `HrotSharedComponentRegistry`; `MacroExpansionSystem.WorldRefScope` | — |
| A2 SR-190 | the solver keeps every slot it handed out as TAKEN for `ReservedFrames` (600): the children are created a few ticks after the answer, so the world does not show them yet. A later batch — this tick's or the next — avoids them | `PlacementSolverSystem.SolveAndReserve` / `Reserve` | ⚠ reservations are per solver instance: two SimHosts answering one cluster do not share them (one solver answers today) |
| A3 SR-157/180 | a moved anchor on a relocatable instance re-runs placement for every child (above); a failed re-placement is LOUD (error log + `Failed` status naming the slot) and moves nothing | `MacroExpansionSystem.MaybeReconcile` / `AwaitPlacement` / `ApplyReconcile`; `PlacementSlot.Self` (+ `DdsPlacementSlot.Self`) | 🔴 found by the rail: the early return was `ReferenceEquals(record) \|\| SameAnchor` ⇒ a move with the record unchanged never reconciled. Now `record unchanged && anchor unchanged` |
| A3, found LIVE | ⭐⭐ a kept child's new pose is REQUESTED from its owner when this node does not hold its `SimTransform` (the engine's one "not mine, ask the owner" route, `EntityAttributeChangeRequests.TryPublishJsonPatch`: `Position.X/Y/Z` + `Heading`, applied by the owner's `JsonAttributeCompiler`); local when the component's authority bit is set (or the world is networkless) | `MacroExpansionSystem.MoveKept` | 🔴 the unit rails run ONE world. Live (`--mode all`): split authority gives the body to the simulation node, so the instance node's write landed in a REPLICA — "4 kept", and no man moved. Rail `A3_UnderSplitAuthority_…` |
| A4 SR-150 | every frame, a `Done` top instance this node owns with no baseline and no intent gets `MacroExpandedWith` rebuilt from its current record and anchor ⇒ restore → edit args → reconcile works | `MacroExpansionSystem.RebuildBaselines` | the baseline is the restored state, not the pre-restore one — correct: the children on the restored world are what was made from it |
| A5 SR-41 | an EDIT load takes scenario args too: `EditLoadIntent(scenario, argsJson)`; `POST /scenario/load/edit {args}`, `--param` with `--load edit` — the same route and the same `ScenarioParams.Prepare` as a live load | `ScenarioLoadSequence`; `DebugApiService.LoadScenarioEdit`; `StartupScenarioLoad` | — |
| A6 | a child's placement layer and radius come from its TKB template: `LocomotionDto.Class` (Pedestrian ⇒ infantry · Wheeled/Tracked ⇒ vehicle · Surface ⇒ amphibious · Rotorcraft/FixedWing ⇒ air), radius half of max(Length, Width) from `VehicleParametersDto`; no template ⇒ the DIS-type rule of §15.2 | `MacroExpansionSystem.LayerOf` (the pack passes `ctx.TkbDb`) | — |
| 📌 LIVE `2026-11-02` (`--mode all`, `test-macro-two-teams`) | Team East moved (60,100) → (100,60): the solver re-placed its four men through their owner (leader at the new anchor, riflemen around it) · checkpoint `macro-b` → restore (every node resumed) → both instances `Done` with a baseline → Team Turned moved (60,140) → (140,140): reconciled, its men followed · no error in the log | — | ⚠ found: `POST /entities/{id}/component` on `MacroInstance` with `{"Args":{…}}` answers `ok` and changes nothing (the dictionary is not reached by the StructEdit patch) — args are edited through the editor's own surface (ui, S3b) |
| A7 | `EveryEcsHostComposesTheLoadPhaseChainRails` ×2 were red because CE-1446 moved CGF's and the editor's node build into `CgfNodeBootstrapper` / `EditorNodeBootstrapper` (→ the shared `NodeBootstrapper`); four more source rails read the same stale files | `CompositionRootSource.ReadEffectiveRoot` — ONE follower of a root's delegation, used by the load-phase, cluster-handler, translator-set and live-plan rails | production was right; the rails were reading the wrong file |

## 16. S3b build design — `InsertMacro` at runtime *(backend, `2026-11-02` — `HANDOFF_Coordinator_To_Backend_Macros_Debt_And_S3b.md` Part B, released by `NOTE_Coordinator_To_Backend_Start_S3b.md`)*

**INVENTORY** *(graph + grep, `2026-11-02`)*: `search_graph name_pattern=".*(PointLink|Bearing|EntityLink)$"` → 1 (ImGui only; the structs are found by grep:
`Replication/Links.cs`, `World/Bearing.cs`) · runtime creation-request producers (grep `new EntityCreationRequest`, production): 8 — `OneManCommand` is the
behaviour-side precedent · the action machinery: `ActionCatalogue`, `StepRunner` (seeds params by `BehaviorParams.OverlayFlat`, resolves `"@Key"` links at step
start), `ActionList.ExtractParams` (a step's nested `"params"` → `ActionArgs.Items[ArgsRef]` — `Order` uses it), `ActionFailure` (the reason channel) ·
the creation path already expands any request carrying a `MacroInstance` (`CreateEntityRequestSystem` §3.7) · live-world ref scopes: **3** — see §16.3.

```mermaid
classDiagram
    direction LR
    class MacroVerbs { <<NEW, Hrot.AI.Behaviors>> InsertMacro(ref InsertMacroParams, ref InsertMacroState, self, world) NodeStatus }
    class InsertMacroParams { <<NEW, unmanaged>> FixedString64 Macro · PointLink At · Bearing Heading · int ArgsRef }
    class InsertMacroState { <<NEW, unmanaged>> Began · GuidLo/GuidHi · AskedAt }
    class ActionList { <<existing, behaviors>> ExtractParams: step "params" → ArgsRef }
    class ActionArgs { <<existing>> Items }
    class StepRunner { <<existing>> seeds params · resolves @Key }
    class EntityCreationRequest { <<existing>> }
    class CreateEntityRequestSystem { <<existing>> MacroInstance ⇒ Expanding + intent }
    class MacroExpansionSystem { <<existing>> expands, writes MacroExpansionStatus }
    class MacroExpansionStatus { <<existing, replicated dt 159>> State · Reason }
    StepRunner --> MacroVerbs : ticks the step
    ActionList ..> ActionArgs : lifts params
    MacroVerbs ..> ActionArgs : reads Items[ArgsRef]
    MacroVerbs ..> EntityCreationRequest : publishes ONE (transient, derived GUID)
    EntityCreationRequest --> CreateEntityRequestSystem
    CreateEntityRequestSystem --> MacroExpansionSystem
    MacroExpansionSystem --> MacroExpansionStatus : writes
    MacroVerbs ..> MacroExpansionStatus : reads only (SR-96)
```

```mermaid
sequenceDiagram
    participant T as Trigger (do list, any node with the brain)
    participant V as InsertMacro step
    participant C as creation path (the servicing node)
    participant X as MacroExpansionSystem
    T->>V: step starts (params seeded, at resolved if "@Key")
    V->>C: EntityCreationRequest (TkbType 8813, IsTransient, SimTransform at+heading, EntityGuid, MacroInstance{macro, params JSON})
    V-->>T: Running
    C->>X: instance born Expanding
    X->>X: expand · place · create the children
    X-->>V: MacroExpansionStatus (replicated) Done / Failed
    V-->>T: Success, or Failure with the expander's reason (ActionFailure)
```

*What the pictures show that prose hid:* the verb adds NO second creation or expansion path — it is one request and one status read, and every part of the
expansion (validation, placement, reconcile, cascade) is the load's own.

### 16.1 Decisions (B1, as built)

| | decision | why |
|---|---|---|
| ① | the macro's args travel as the step's nested **`"params"`** (⇒ `ArgsRef`), not a `macroArgs` key (SR-94's example) | ⭐ ONE mechanism: `ActionList.ExtractParams` lifts exactly `"params"` for every action with an `int ArgsRef` (`Order` takes a behaviour's params by it). A second key would need a second lift |
| ② | the instance GUID is `Derive(inserter's EntityGuid, "insert:<self index>:<sim tick>")` | SR-167: replay and a restore re-insert the SAME ids; the tick separates two inserts by one trigger |
| ③ | the instance is `IsTransient` | SR-171: the trigger is what is saved, never what it inserted |
| ④ | Success / Failure come only from `MacroExpansionStatus` (+ a 30 s "never appeared") | SR-96: the action never counts parts |
| ⑤ | the verb lives with the other scenario verbs (`Hrot.AI.Behaviors/.../Verbs/MacroVerbs.cs`) | ⭐ `ActionCatalogue` discovers it there like any `[SharedAiAction]` — any trigger, BTree or HSM can call it (SR-93) |

| 📌 LIVE `2026-11-02` (`--mode all`, `scenarios/tests/test-macro-insert`) | a trigger at sim 3 s inserted `test/fire-team` → instance `Done`, 4 transient men carrying the step's args (`Hostile`), the trigger ended `Done` after its `Message` · 🔴 **but the instance stood at (0,0,0), not at `@Drop`**: `StepRunner` resolved a step's links only when its params held a network id (`EntityRefRemap.HoldsRefs` — the LOAD's remap question), so a `PointLink` written as `"@Key"` was never resolved. ⇒ `HoldsLeaves` (resolution is an identity on a plain point). Rail `InsertMacro_AtAKey_StandsAtThatEntity`; a fix in behaviors' `StepRunner`, said in the commit and the note | — |

### 16.2 Not in B1 — **B1b: a step's own `Bind` (SR-94 / SR-160)**

⚠ A `do` entry's `Bind` is **not applied anywhere yet**: SR-160 makes a step a typed `BindableNode`, but the trigger's params contract carries `do` as a free-form
`JsonNode`, so `ParamBinder`'s walker never reaches a step. ⭐ Closing it = typing the step (`{Act, Args, Bind}` : `BindableNode`) in the trigger's contract —
**behaviors' type** — and the scenario load then binds it through the ONE binder with no new code. ⇒ filed for behaviors (`NOTE_Backend_To_Behaviors_Step_Bind.md`).

### 16.3 ⚠ Found — **three implementations of "the reference scope of a live world"**

`MacroExpansionSystem.WorldRefScope` (S3a A1) · `Fdp.Toolkit.ScenarioRules.Actions.WorldRefScope` (behaviors CE-4162) · `Fdp.Toolkit.Scenario.LiveRefScope`
(ui CE-4206 R1 — a cached index with the reverse maps an editor needs). ✅ The first is FOLDED into the second (`2d94b8fc6`). ⏭ The remaining two differ only in
caching and the reverse maps; `LiveRefScope` is the superset ⇒ the step runner can use it and `WorldRefScope` retire — two other lanes' files, so filed, not done.

## 17. S3b build design — run variants (B2), the skill amplifier and the director (B3) *(backend, `2026-11-02`)*

**INVENTORY** *(graph + grep, `2026-11-02`)*: a skill amplifier — grep `SkillAmplifier|SkillTier|ai.skill-amplifier` over `Hrot`/`FDP` → **0** (ruled by R-4106 /
P-5, never built) · the per-man level: `CombatProficiency` (presets, CE-2273) read in ONE place (`ProficiencyOf.Value`, 82 readers through it), filled by
`ProficiencyFillSystem` (every tick, writes on change), on the wire as `dtCombatProficiency` 150 · randomness: `SimRng` (deliberately the same every run —
the user's ruling) · the one params routine `ScenarioParams.Prepare` (load + expander) · the one stable hash `StableHash.Fnv1a32` · component ids:
backend's block full ⇒ **480** (coordinator/new-lane block, free on every lane by a census).

```mermaid
classDiagram
    direction LR
    class ScenarioVariants { <<NEW, Fdp.Toolkits>> ArgName "$variant" · VariantOf(args) · Apply(dom, variant, salt) · Roll · Choose · ChoicesOf · Uses }
    class ScenarioParams { <<existing>> Prepare(dom, header, args, outside, here, variant, salt) }
    class MacroValidator { <<existing>> checks EVERY choice of a one-of-N }
    class ScenarioDescriptionResident { <<existing>> Args — the applied args, "$variant" included }
    class SkillAmplifier { <<NEW 480, unmanaged, recorded>> sbyte Friend · Hostile · Neutral }
    class CombatProficiency { <<existing + SideTiers>> Authored · Unit · TypeDefault · Set · SideTiers }
    class ProficiencyFillSystem { <<existing + FillSideTiers>> }
    class ProficiencyOf { <<existing>> Value = Amplify(Own, SideTiers) }
    class SkillVerbs { <<NEW>> SetSkillAmplifier(side, tiers) }
    ScenarioParams --> ScenarioVariants : applies first
    ScenarioVariants ..> ScenarioDescriptionResident : "$variant" recorded with the run
    SkillVerbs --> SkillAmplifier : writes (World Environment)
    ProficiencyFillSystem ..> SkillAmplifier : reads
    ProficiencyFillSystem --> CombatProficiency : SideTiers by ForceId
    ProficiencyOf ..> CombatProficiency : reads own + tiers
```

```mermaid
sequenceDiagram
    participant R as run setup ("$variant": N in the load args)
    participant L as ScenarioLoadStep / MacroExpander (every node)
    participant P as ScenarioParams.Prepare
    participant T as a trigger (the director macro)
    participant F as ProficiencyFillSystem
    R->>L: load args {"$variant": N}
    L->>P: Prepare(dom, …, variant N, salt = instance GUID or none)
    P->>P: Presence rolls · one-of-N picks (variant 0 = as authored) · then the bindings
    P-->>L: effective args incl. "$variant" (recorded)
    T->>T: when scenario time ≥ delay (bound from the macro's param)
    T->>T: InsertMacro · SetSkillAmplifier(Hostile, +1) · Message
    F->>F: every man of that side: SideTiers = +1 (next tick, inserted men too)
```

*What the pictures show that prose hid:* a variant is ONE number that reaches every node by the args route the load already uses, and every choice it makes
happens in the one routine params already pass through; the amplifier never writes a man's level — it rides on him as an offset the one reader applies.

| | decision | why |
|---|---|---|
| B2 ① | the variant is the reserved arg **`"$variant"`** (`--param $variant=3`, `POST …/load/live {args:{"$variant":3}}`) | ⭐ the args route already reaches every node's load and is recorded (`RecordingMetadata.ScenarioArgs`) — no second channel. The run-setup picker (AQ108 D24) is ui's |
| B2 ② | `"Presence": p` on an entity (unit, prop, macro instance); `"Macro": [a, {macro, weight}]` on an instance — applied in `Prepare`, BEFORE the bindings | SR-101 ① ②. ⭐ in the ONE routine, so a scenario and a macro file behave alike |
| B2 ③ | variant 0 = AS AUTHORED (all present, the first choice) | SR-101's lean — the editor shows the authored layout |
| B2 ④ | roll = `Fnv1a32(variant │ salt │ entity key │ what)`; salt = the instance GUID inside a macro | SR-101: by the STABLE key, never an index; two instances of one macro roll apart |
| B3 ① | `SkillAmplifier` (480) on the World Environment, tiers ±2; `SetSkillAmplifier(side, tiers)` verb | SR-100 / P-5: per side, scenario-authored, changed live (trigger, director, game master) |
| B3 ② | the fill copies the side's tiers onto each man WITH A BRAIN (`CombatProficiency.SideTiers`, on the wire); `ProficiencyOf.Value` = `Amplify(own, tiers)` | SR-100's storage lean: the man stays self-sufficient for the hit model on another node (BR-6); by SIDE, so an inserted man or one with no commander is reached |
| B3 ③ | one tier = one preset step (fractions kept between presets), clamped Untrained … Elite; a raise never lowers, a cut never raises | R-4106 "never a leveller": 0 restores every man exactly — no own value is ever written |
| B3 ④ | the counter-attack DIRECTOR is `macros/control/counter-attack` — one trigger, its `delay` bound through `ParamBindings` into the trigger's params JSON; used by `scenarios/tests/test-director-early` (4 s) and `-late` (9 s) | SR-99: no director entity |

📌 **LIVE `2026-11-02` (`--mode all`)** — `scenarios/tests/test-director-early`: the director's trigger fired at **4.01 s** (its bound `delay`) → a hostile fire
team inserted at `@CounterAttackFrom`, the World Environment's `SkillAmplifier` Hostile **+1**, and every Hostile man — the pre-placed sentry AND the four
inserted men — read `CombatProficiency.SideTiers` 1 while the Friend defender stayed untouched · `scenarios/tests/test-director-late` (the SAME macro, `delay` 9):
fired at **9.02 s**. ⚠ The director's trigger entity itself has a brain and `ForceId` Hostile, so it carries `SideTiers` too — harmless.

⚠ **Open / not here:** a variant's `delay: {min, max}` on a trigger (SR-101 ③) is the trigger's params — behaviors' · `InsertMacro` choosing one of N at
RUNTIME needs the run's variant in the verb (it is readable from the resident args) — a follow-up · an EDIT load followed by a save keeps the chosen macro
and drops `Presence` (they are authoring forms the extracted world does not hold) — the run-setup / authoring slice needs a `NoReplay` holder for them ·
the amplifier is written on the node that runs the verb (the World Environment's owner, the Brain today — the other verbs' rule) · a step's own `Bind`
(§16.2) would let the director bind its `do` args too.

### 17.1 ⭐⭐ The variant forms survive an edit load — **the `VariantForms` holder** *(DESIGN `2026-11-07`, backend — CE-3374; user: *"we need to design and fix the gap first"*)*

🔒 User, `2026-11-07`, on the gap §17 names (*"an EDIT load followed by a save … drops `Presence`"*): *"Accept it, we need to design and fix the
gap first."* The consumer: [`docs/UX/DESIGN_Scenario_Presets.md`](UX/DESIGN_Scenario_Presets.md) — a world is saveable only when its variant forms survive.

**INVENTORY** *(`2026-11-07`: read `ScenarioVariants.Apply` `FDP/Toolkits/Fdp.Toolkits/Scenario/ScenarioVariants.cs:146-195` — it STRIPS
`Presence`, turns `Positions` into the chosen `SimTransform`, and a one-of-N `MacroInstance.Macro` into the chosen name, **at variant 0 too**;
`ScenarioLoadStep.cs:182-199` — it runs on every load that `Uses` variants, edit loads included; `ParamBindingsTranslator.cs` — the precedent:
a managed `NoReplay` authoring component saved by its own `IEntityScenarioTranslator`; grep `Presence|Positions` over `Fdp.Toolkits/Scenario`
— no other reader. Graph: `search_graph .*Variant.* Class` → **0** (⚠ the index also returned 0 for `.*RunSetup.*`, a class grep sees — the index is stale for these files; grep is the answer here); ⚠ coverage unchecked — `check_index_coverage` is not in the CLI)*

```mermaid
classDiagram
    direction LR
    class ScenarioVariants { <<existing>> Apply(dom, variant, salt) — strips the forms (unchanged) · NEW: first copies them into VariantForms }
    class VariantForms { <<NEW, managed record, NoReplay>> double? Presence · JsonArray? Positions · int PositionChosen · JsonArray? MacroChoices · int MacroChosen · int Variant }
    class VariantFormsTranslator { <<NEW, IEntityScenarioTranslator>> Extract — writes Presence / Positions / the Macro list back · Inject — reads the component }
    class ParamBindings { <<existing, SR-168>> the PRECEDENT: an authoring form kept on the entity }
    class ScenarioSaveCore { <<existing>> save = every translator's Extract }
    ScenarioVariants --> VariantForms : puts it on the entity JSON, once
    VariantFormsTranslator --> VariantForms
    ScenarioSaveCore --> VariantFormsTranslator
    VariantForms ..> ParamBindings : same rule (NoReplay, saved, never recorded)
```
*What the picture shows that prose hid: the forms are not re-derived at save — they are COPIED at the one place that strips them, so no second
reader of `Presence` / `Positions` appears.*

| ⭐ rule | |
|---|---|
| ⭐⭐ the holder is written by `Apply` on every load, any variant, before it strips | ⛔ one writer; ⭐ `Variant` records which variant built the world |
| ⭐⭐ a save writes the forms back as AUTHORED: `Presence` as is; `Positions` with the CHOSEN entry replaced by the entity's current place (a move in Edit moves the chosen place); the `Macro` list with the CHOSEN entry replaced by the current macro (a *Change…* changes the chosen one) | ⭐ variant 0 chooses the FIRST entry — so an edit at variant 0 edits the authored first place / first macro |
| ⭐⭐ **a world built with `Variant ≠ 0` is NOT saveable** — an entity whose `Presence` roll failed was never created, so the file would lose it | ⭐ the presets design's `CanSave` reads `VariantForms.Variant` (any entity) — ⛔ no second flag |
| ⭐ `NoReplay` (SR-165's rule) | never recorded, never in a checkpoint — it costs nothing in replay |

| measure before building | why |
|---|---|
| **M1** — the `MacroInstance` translator writes `Macro` as a string: the holder's list must win on save, in one translator order | two writers of one key otherwise |
| **M2** — the rail SR-168 names (*"load a scenario with params → save → every binding still there"*) — grep found no end-to-end rail | the presets design relies on it; write it with this item if it is missing |
| **M3** — a macro FILE opened in the editor goes through the same `Apply` | then it is covered by construction |

Rails (to write): edit-load a scenario with `Presence` / `Positions` / a one-of-N → save → the file holds all three as authored; move the
entity → the chosen place moves; load with `$variant: 3` → `CanSave` false, naming the variant.

**As built** *(backend, `2026-11-07`, CE-3374)*: `VariantForms` (id **449**, managed record, `NoReplay`: `Variant · Presence · PositionsJson · PositionChosen ·
MacroChoicesJson · MacroChosen`) — `ScenarioVariants.Apply` writes it onto the entity JSON (key `VariantForms`) before it strips, only on an entity that has a
form; `VariantFormsTranslator` (registered in `HrotScenarioSerializerFactory`) injects it and SAVES `Presence` and `Positions` (the chosen entry's place = the
entity's `SimTransform.Position`; heading / weight kept); ⭐ **M1 answered:** `MacroInstanceTranslator` stays the ONE writer of `MacroInstance` and writes the
list (`VariantForms.MacroListWith(current)`) when the holder exists. `ScenarioSaveGate.CanSave` reads `Variant`. Rails `VariantFormsTests` (4: the copy, the
save + a move, the macro list + a Change…, the gate at variants 0 / 3). ⚠ M2 (the SR-168 end-to-end binding rail) and M3 (a macro FILE through `Apply`) not
measured here — `Apply`'s one call site is `ScenarioParams.Prepare` (grep), so a macro file prepared there is covered by construction.

### 17.2 ⭐ `Pick` groups and `$between` — the run variant draws WHICH and WHEN *(DESIGN `2026-12-04`, behaviors — CE-2511, drone training DR-2)*

```mermaid
classDiagram
  class ScenarioVariants { <<EXISTING, grows>> Apply: + the Pick pre-pass + $between · Uses: + Pick / $between · + PickChosen(...) · + BetweenValue(...) }
  class VariantForms { <<EXISTING holder, grows>> + PickJson · + BetweenJson (path, a, b, wrote) }
  class VariantFormsTranslator { <<EXISTING>> Extract: + Pick (as authored) }
  class ScenarioSerializer { <<EXISTING>> Serialize (the SAVE loop): + VariantForms.RestoreBetweens(entityNode) }
  class PresetInPlace { <<EXISTING>> ApplyVariant: + the same Pick decision · $between through the serializer round trip }
  ScenarioVariants ..> VariantForms : writes the authored forms
  ScenarioSerializer ..> VariantForms : restores $between on save only
  PresetInPlace ..> ScenarioVariants : the same decisions (P1)
```
*What the picture shows that prose hid: no second variant mechanism — two new forms ride the holder, the save loop and the Preview writer that Presence / Positions / Macro already use.*

| ⭐ decision | why |
|---|---|
| `"Pick": {"group": "faults", "count": 2, "weight": 1}` on any entity: of the PRESENT members of a group, `count` are kept, drawn by weight without replacement — each member's score from its OWN key (`Roll(variant, salt, key, "pick")`, Efraimidis–Spirakis) ⇒ a reordered file draws the same | the SR-101 rule (never an index); `count` must agree across a group, else the load refuses |
| ⭐⭐ **variant 0 keeps EVERY member** — as authored (§17 B2 ③, SR-101), the editor's layout, and saveable (CE-3389) | ⛔ SUPERSEDES drone design DR-2's *"variant 0 = the first N"*: a first-N variant 0 would delete the other members from the edit world, so the file could never be saved whole. A live run never uses variant 0 by default (AQ108 D24) |
| `{"$between": [a, b]}` in place of ANY number in an entity's JSON (a trigger's `when.fromSeconds`, a `do` row's `args.duration`): `a` at variant 0, else `a + Roll(…, "between:" + path)·(b − a)`; whole bounds give a whole number | one roll per path ⇒ two ranges on one entity draw apart; ⛔ no other construct's randomness is consumed (each roll is keyed by its own `what`) |
| the authored forms survive an edit load + save: `Pick` through its translator; `$between` restored by the SAVE loop at its path, ⭐ only while the value is still the one the variant wrote (an edit in Edit replaces the range) | ⛔ never in the dump (`SerializeEntity`) — the checks read real numbers there |
| `Uses` is true for `Pick` and for any `$between` | the round-4 blocker: a scenario whose ONLY variant content is the faults was never prepared |

⭐ **AS-BUILT (CE-2511, `2026-12-04`)** — as drawn (`ScenarioVariants.PickChosen` / `BetweenValue` are the ONE decision both writers ask; `VariantForms.PickJson` /
`BetweenJson`; `ScenarioSerializer.Serialize` restores ranges on the save loop). Two things the build found: ① the load's behaviour-params check
(`ScenarioLoadStep`, CE-2377) runs on the AUTHORED file BEFORE this step, so it refused `{"$between": …}` where a number belongs — it now judges a validation copy
with every range at its lower bound (`ScenarioVariants.WithLowerBounds`); ② a verify run always loads AS AUTHORED (AQ108 D24), so a scenario proving a draw names its
variant: checks `"variant": N` with `"live": true` ([DESIGN_Scenario_Regression](DESIGN_Scenario_Regression.md) §3). Scenarios `dt-variant-pick` (variant 7: 2 of 4)
· `dt-variant-zero` (all 4 at the lower bound) · `dt-variant-only-faults` (a file whose only variant content is one range) PASS.

## 18. A macro's step args remap per instance (CE-4769) *(DESIGN `2026-11-30`, coordinator — build-state: BUILT `2026-12-01`, see AS BUILT at the end of this section)*

🔗 The defect: [`Blueprint_Issues_Tracker.md` CE-4769](blueprints/Blueprint_Issues_Tracker.md) (found building CE-4763, [`DESIGN_Training_Data_And_Rules.md` §39](designs/training/DESIGN_Training_Data_And_Rules.md) NV-2/NV-3).
⭐ The rule this realises is ALREADY ruled: **SR-58** (*"inside a macro, references use its own local ids (remapped per instance)"*) and **SR-65** (*"lookup is LEXICAL:
inside the enclosing macro instance first, then outward"*). A trigger's `do` step is the one place inside a macro where neither holds today.

**INVENTORY** *(`2026-11-30`; graph = `scripts/cbm.sh`, ⚠ coverage unchecked — `check_index_coverage` is not in the CLI)*

| query | total | what it found |
|---|---|---|
| `search_graph name_pattern=".*(Trigger\|DoEntry\|ActionStep\|StepDto\|ActionList).*" label=Class` | 35 | `ActionStep` (48 in-edges) · `ActionList` · `TriggerParamsJsonDto` — the step's type is `ActionStep {Act, Args: JsonObject, Bind}` |
| `search_graph name_pattern=".*(Remap\|Rebase\|RefScope\|Relocat\|ArgsContract\|SliceExpander).*" label=Class` | 19 | `EntityRefRemap`, `RefRemap`, `Relocation`, `ScenarioRefScope`, `LiveRefScope`, `SliceExpander`, `ScenarioBehaviorRemapper` — ⛔ **no rebase applier, no "args typed by a sibling key" walker entry** |
| `search_graph name_pattern=".*(RefScope\|ArgsContract\|LeafApplier\|Remap).*" label=Interface` | 1 | `IRefScope` |
| `search_code ": LeafApplier" limit=100` + grep | 8 C# (grep 8) | `RefRemap` · `RefResolve` · `Relocation` · `ParamBind` · `ParamUsage.Scan` / `.CountAllScan` · `SelectionMacro.Collector` · `ScenarioSaveCore.RebindApplier` — ⭐ none enters a step's args |
| `search_graph ".*Training(Header\|Indicator\|Root\|Binder).*"` → 0; grep `ind.Objective.TrimStart('@')` | 1 | ⭐ precedent: `TrainingFlow.ReadIndicators` already resolves a macro's `@Key` PER INSTANCE (key → local GUID → `MacroOrigin.Local` inside the member's subtree, `TrainingFlow.cs:592-604`) |
| content survey (python over `git ls-files macros`, every Trigger's `do[].args` string leaf) | 22 macro files · 4 with triggers · **5 refs** | 4 × **KEY-local** (`navigation-level2`: `SetObjectiveActive.target` `@Checkpoint2…5`) · 1 × **KEY-outside** (`control/counter-attack`: `InsertMacro.at` `@CounterAttackFrom`) · 0 GUID · 0 `bind` |

```mermaid
classDiagram
    direction LR
    class EntityRefRemap { <<existing, the ONE walker>> plan per type · WalkJson · WalkObject · NEW entry kind ArgsTyped }
    class ArgsTypedByAttribute { <<NEW>> on a JsonObject member — names its IArgsType }
    class IArgsType { <<NEW>> Type? Of(JsonObject owner) }
    class ActionStepArgsType { <<NEW, ScenarioRules.Actions>> act → ActionCatalogue.TryGet → ParamsType }
    class ActionStep { <<existing>> Act · Args (JsonObject, now ArgsTypedBy) · Bind }
    class ActionCatalogue { <<existing>> ActionEntry.ParamsType }
    class LeafApplier { <<existing>> NEW virtual EntersRunTimeArgs = false }
    class SliceRefRebase { <<NEW, Hrot.Common.Macros>> local GUID or local key → ByExact(child GUID) · EntersRunTimeArgs = true }
    class RefResolve { <<existing, strict>> never enters step args }
    class SliceExpander { <<existing, macro + paste>> NEW Options.LocalKeys · one rebase pass per slice }
    class ScenarioEntityWalk { <<existing>> Apply(comps, remapper, pass) }
    class StepRunner { <<existing, unchanged>> resolves the step's links at step start, LiveRefScope }
    EntityRefRemap ..> ArgsTypedByAttribute : reads when planning
    ArgsTypedByAttribute --> IArgsType
    IArgsType <|.. ActionStepArgsType
    ActionStepArgsType ..> ActionCatalogue
    ActionStep ..> ArgsTypedByAttribute : Args
    LeafApplier <|-- SliceRefRebase
    LeafApplier <|-- RefResolve
    SliceExpander --> ScenarioEntityWalk : the rebase pass
    ScenarioEntityWalk --> EntityRefRemap
    SliceExpander ..> SliceRefRebase : builds per slice
    StepRunner ..> RefResolve : at run time
```

*What the picture shows that prose hid:* the fix adds no second walker and no second resolver — ONE new entry kind in the one walker (the dynamic twin of
the `$type` discriminator it already follows), ONE applier that opts into it, and the runtime half (`StepRunner`) is untouched: it simply finds the
instance's own GUID where it used to find a file GUID that exists nowhere.

```mermaid
sequenceDiagram
    participant M as MacroExpander.Flatten (creating node, serial)
    participant S as SliceExpander.Expand
    participant X as extractor (bind · remap · resolve · relocate)
    participant W as ScenarioEntityWalk + EntityRefRemap
    participant R as StepRunner (trigger fires, run time)
    participant L as LiveRefScope
    M->>S: slice JSON, Options(GuidRoot = instance GUID, "macro:", LocalKeys = true)
    S->>X: Extract — step args NOT entered (RefResolve is strict)
    X-->>S: requests (Spec of a link inside a step still "@Checkpoint2")
    S->>S: map: local GUIDs + first local GUID per RefKey, from the requests
    S->>W: Apply(comps, remapper, SliceRefRebase) per request
    W->>W: Trigger params → do[i] → act "SetObjectiveActive" → SetObjectiveActiveParams plan → Target
    W-->>S: target = this instance's child GUID (Derive(root, "macro:" + local))
    S-->>M: requests with child GUIDs (as today)
    R->>L: resolve Target (Exact GUID)
    L-->>R: THIS instance's Checkpoint 2
```

*What the picture shows that prose hid:* the per-instance answer is fixed at EXPANSION, where the instance GUID is known, while resolution still
happens at RUN time — so a step naming something an earlier step creates (`Order @RedQRF` after `InsertMacro`) keeps working, and a key the macro
does not hold (`@CounterAttackFrom`) is left for the world.

**Claim table**

| the decision rests on | code — how it IS | design — how it was MEANT |
|---|---|---|
| step args are free JSON the walker cannot type | ✅ `ActionList.cs:22-26` (`Args : JsonObject`); `EntityRefRemap.cs:221-226` (`IsWalkable` skips `System.*`) | ✅ an OMISSION, not a decision: [`DESIGN_Macro_Authoring_Editor.md`](DESIGN_Macro_Authoring_Editor.md) §9 W-M6 records *"a trigger's `do`-list is NOT walked"* and expected it to close when the step was typed — the step WAS typed (SR-160, `ActionStep : BindableNode`) but its `Args` stayed JSON, so it did not close |
| the args' type is knowable at expansion | ✅ `ActionCatalogue.cs:18` (`ActionEntry.ParamsType`), `:155` (`TryGet`, lazy scan of loaded assemblies) | ✅ the catalogue is THE one runtime catalogue (rules S2-d, `DESIGN_Scenario_Rules.md` §00.9) |
| ⭐ walking + remapping alone would NOT fix it | ✅ `StepRunner.cs:103,128-132` re-resolves every link at step start; `EntityRefRemap.cs:635-636` `RefResolve.Link` always re-resolves the AUTHORED spec ⇒ a filled id under a file GUID is thrown away | ✅ §16.1 / CE-4162: resolution at step start is intended (a step may name what an earlier step made) |
| a child's GUID is derived per instance, never the file's | ✅ `SliceExpander.cs:95` (`ChildGuid(root, prefix, local)`), `MacroExpander.cs:130` (`"macro:"`) | ✅ SR-167 / CE-4153 (`DESIGN_Scenario_Entity_Keys.md`) |
| a key inside a macro is meant to resolve inside the instance | ⛔ run time: `LiveRefScope` is world-global (`LiveRefScope.cs:16`) — the defect | ✅ SR-65 (lexical) · SR-58 (closed) · precedent `TrainingFlow.cs:592-604` |
| scenario LOAD must not enter step args | ✅ `scenarios/tests/test-macro-insert-order`: `Order @RedQRF` after `InsertMacro` — a strict load resolve would refuse the load; `StepRunner.cs:28-33` (the grace exists for exactly this) | ✅ §39's finding: *"applier-aware so scenario LOAD still leaves them for runtime"* |
| expansion must not RESOLVE step args strictly | ✅ `control/counter-attack` names `@CounterAttackFrom` (outside the macro); a macro slice has no outside scope (`MacroExpander.cs:128`, `SliceExpander.cs:19-21`) ⇒ a strict resolve would refuse `test-director-early/late` | ⚠ SR-58 says a macro never reaches out — the content breaks it; left as is (it works through the world), not this item |
| expansion is serial and deterministic | ✅ `MacroExpansionSystem.cs:25-27` (`Input`, `EveryFrame`, an ordinary system — not a per-entity parallel phase); `MacroExpander` is pure; the derivation is uuidv5 | ✅ §15 E-1; the parallel rule (CLAUDE.md) covers per-entity phases only |
| production expands WITH the behaviour remapper (else blobs are skipped) | ✅ measured indirectly: `tr-nav-order` passes and its `when` names checkpoints by FILE GUID, resolved through the same `_behaviorRemapper` (`SliceExpander.cs:85`) | ✅ §15.1 (CGF and the editor pass `Macros`) |
| the proven solution | prefab / template instantiation (Unity `Instantiate`, Unreal actor duplication) rebases a template's INTERNAL references to the clone at instantiation; external ones are left | ✅ adopt: it is SR-45's id remap extended to the authored form — zero run-time cost, deterministic, one mechanism |

**Decision.** ⭐ The walker gains ONE entry kind — a `JsonObject` member typed by its owner (`[ArgsTypedBy(typeof(ActionStepArgsType))]` on
`ActionStep.Args`; the type = the `act`'s `ActionEntry.ParamsType`) — entered ONLY by an applier with `EntersRunTimeArgs` (default `false`, so
`RefResolve`, `RefRemap`, `ParamBind`, `Relocation` and every scan are byte-for-byte unchanged, at load and at expansion). ⭐ `SliceExpander` runs ONE
new pass, `SliceRefRebase`, over every request of the slice: a link whose spec is a slice-local **GUID** becomes `ByExact(child GUID)`; with
`Options.LocalKeys` (macro: `true`) a slice-local unqualified **`@Key`** does too (SR-65; the first entity carrying it, SR-188). Anything else (an
outside key, `^param`, a qualified key) is left for the run time. ⇒ `navigation-level2` is fixed **with no content change**.

**Rejected — one line each:**
- *The row's literal fix — walk args with remap/resolve at expansion, content to GUIDs* — the run time re-resolves the authored file GUID (`StepRunner.cs:131`) and fails exactly as measured; a strict resolve also refuses `counter-attack`.
- *An instance-scoped key namespace at run time (resolve inside `self`'s `MacroOrigin.Instance` first)* — a second mechanism for "macro-local reference" beside the expansion remap (ruling 9), a lookup per step start inside the parallel phase, and paste is not reached.
- *Stamp the instance onto step args* — a new arg form every action must learn, still a run-time lookup.
- *Enter step args at scenario LOAD too* — the load would refuse `Order @RedQRF` (`test-macro-insert-order`).
- *Type `ActionStep.Args` per action at deserialisation* — `ActionStep` is read without the act → type map, and `ExtractParams` / `CheckArgs` work on the JSON; a larger change for the same walk.

**Leans the user decides** *(each with its consequence)*

| # | lean | consequence |
|---|---|---|
| **K-1** | ⭐ rebase slice-local **keys** too (SR-65), not only GUIDs (the row) | navigation-level2 stays as authored (`@Checkpoint2`, readable, the same keys its `Training` header uses); a transient child's step shows a GUID in the read-only view |
| **K-2** | ⭐ a PASTE (`EntityClipboard.cs:98`) gets the GUID rebase by construction (the copy's step names the copy, as its network ids already do), ⛔ NOT the key rebase (`LocalKeys: false`) | a saved paste keeps the author's `@Key` text; keys in a paste are [`DESIGN_Entity_Copy_Paste.md`](UX/DESIGN_Entity_Copy_Paste.md)'s call |
| **K-3** | ⏭ `Relocation` into step args is a SEPARATE follow-up, not this item | 📐 measured: with it, `counter-attack`'s `InsertMacro.heading` 270 turns to 0 in `test-director-early/late` (their instance's identity rotation faces EAST, §15.1, authored anchor 0) — a visible change that deserves its own nod. Without it a macro trigger's literal `at: [x, y]` stays absolute (a latent defect, no shipped macro has one) |

**Design docs checked:**
- §7 SR-58 / §8 SR-65 here — APPLY: the rule realised (closed macro, lexical keys).
- §9.y SR-146 / §15 E-1 here — APPLY: the fix lives in the ONE slice expansion, nothing spawns differently.
- §16.1 / §16.2 here — APPLY: run-time resolution at step start stays (B1); §16.2's "B1b" typed the step's `Bind`, not its args' leaves.
- §16.3 here (three live scopes) — does NOT apply: no scope changes.
- [`DESIGN_Scenario_Rules.md`](DESIGN_Scenario_Rules.md) §9.8 (one walker, three appliers) — APPLIES: a fourth applier and one entry kind join it; §00.9 (steps) — unchanged.
- [`DESIGN_Macro_Authoring_Editor.md`](DESIGN_Macro_Authoring_Editor.md) §9 W-M6 — APPLIES: its "known gap" (a `do` step's reference is neither listed nor rebound) becomes closable by opting `SelectionMacro.Collector` / `ScenarioSaveCore.RebindApplier` into `EntersRunTimeArgs` — ui's, not built here.
- [`DESIGN_Training_Data_And_Rules.md`](designs/training/DESIGN_Training_Data_And_Rules.md) §39 — APPLIES (the finding, "applier-aware"); §40 episodes — the CONSUMER (two instances on one host), decides nothing here.
- [`DESIGN_Entity_Copy_Paste.md`](UX/DESIGN_Entity_Copy_Paste.md) §2.1 — APPLIES: shares `SliceExpander` (K-2).
- [`DESIGN_Scenario_Entity_Keys.md`](DESIGN_Scenario_Entity_Keys.md) — APPLIES: the derivation the rebase targets.

**Build rows** *(a Sonnet worker; one build at a time; T-1 suites first: `S0WalkerTests`, `StepRunnerTests`, `MacroExpanderTests`, `ScenarioRulesTests` InsertMacro)*

| # | change | seam | rail (red-proof) |
|---|---|---|---|
| **B-1** | `LeafApplier.EntersRunTimeArgs` (virtual, `false`); `IArgsType { Type? Of(JsonObject owner) }` + `[ArgsTypedBy(Type)]` (both `Fdp.Toolkit.Replication`); in `Add` detect the attribute FIRST (a `JsonObject` is otherwise unwalkable), `Kind.ArgsTyped`, `ids = false` (so `HoldsRefs` / `CompileJson` do not change); in the JSON `WalkObject` loop: `applier.EntersRunTimeArgs && node is JsonObject args && type.Of(obj) is {} t && PlanOf(t) is {} p` ⇒ `WalkObject(args, p, applier)`; the in-memory `Apply` path the same (the member value is a `JsonObject`) | `EntityRefRemap.cs:127-154`, `:304-349`, `:477-524`, `:569-593` | `S0WalkerTests`: ① an opt-in applier reaches a leaf in a step's args, typed by a test action's params · ② `RefResolve` / `RefRemap` / `ParamBind` / `Relocation` return the SAME string for a trigger whose step names `@Nobody` (load and expansion untouched) · ③ an unknown `act` ⇒ unchanged, no throw. 🔴 drop the attribute ⇒ ① red |
| **B-2** | `ActionStepArgsType : IArgsType` — `act` → `ActionCatalogue.TryGet` → `ParamsType`; an ambiguous short name (throws) or a miss ⇒ `null` (assignment's `Validate` names it); `[ArgsTypedBy(typeof(ActionStepArgsType))]` on `ActionStep.Args` | `ActionList.cs:25`; `ActionCatalogue.cs:155` | covered by B-1 ① with a real action |
| **B-3** | `SliceRefRebase : LeafApplier` (`Hrot.Common/Macros`, beside `SliceExpander`): `Link` / `PointLink` / `Area` — `Exact` in the local set ⇒ `ByExact(ChildGuid(root, prefix, g))`; `Key` (no `/`) in the key map and `LocalKeys` ⇒ the same; `Ref` / `Point` untouched; `EntersRunTimeArgs = true`. `SliceExpander.Options` gains `bool LocalKeys = false`; `Expand` builds the maps from the extracted requests' `EntityGuid` + `RefKey` BEFORE its loop removes the GUID, then per request `ScenarioEntityWalk.Apply(comps, _behaviorRemapper, rebase)`; `MacroExpander.cs:130` passes `LocalKeys: true`; `EntityClipboard.cs:98` unchanged | `SliceExpander.cs:79-112` | `MacroExpanderTests` (the `:899` real-file pattern, `CgfBehaviorSetup` registry + remapper): ① `CE4769_TwoInstancesOfNavigationLevel2_EachStepNamesItsOwnCheckpoint` — expand twice (two GUIDs); for each, `Checkpoint 2 opens`'s `do[0].args.target` == that instance's `Checkpoint 2` child GUID; the two differ · ② `CE4769_AnOutsideKey_StaysAKey` (`counter-attack`'s `at` stays `@CounterAttackFrom`) · ③ a paste slice rebases a GUID and keeps a key. 🔴 `EntersRunTimeArgs = false` on the rebase ⇒ ① red |
| **B-4** | the feature-test scenario `scenarios/tests/test-macro-two-courses` (below) | — | 🔴 the same mutation ⇒ row ① below red (≤ 1 `Checkpoint 2` Achieved) |
| **B-5** | fold the as-built into this section; the W-M6 known gap gets a pointer here (ui's doc — a cross-lane line, said in the commit); re-run `tr-nav-order`, `tr-nav-level2-go`, `tr-nav-forbidden-area`, `test-director-early`, `test-director-late`, `test-macro-insert-order`, `test-macro-two-teams` — report each golden's diff SHAPE (only a macro child's link spec text may move) | — | — |

**The two-instance scenario** — `scenarios/tests/test-macro-two-courses` (terrain `test-town`; the shipped two-trainee shape of
`nav-n4-five-checkpoints` with two pre-placed men instead of deployed trainees). *What:* two Friend riflemen `Walker A` (≈ (200, 300)) and `Walker B`
(≥ 70 m away, walkable — measure), both FACING NORTH (heading 0 — ⚠ not the identity rotation, which faces east); a `MemberEvaluation`
`{common.subject: "@WalkerA", library: "macros/evaluation/navigation-level2", members: "side", at: "self"}` ⇒ one course per man in his own frame
(⏭ fallback if `side` picks up more than the two men: two explicit `MacroInstance` entities with `Args {subject: "@WalkerA"}` / `"@WalkerB"`).
`do`: `order` `MoveToLocation` each man to his CP1 (own position + (0, 25)), then ~20 s later to his CP2 (own position + (−30, 25)) — the route keeps
clear of the forbidden circle at (−18, 8) r 6. *Judge:* each man's own checkpoint 2 opens and is reached, and each instance's checkpoint 3 opens.
⛔ With the defect both triggers open the SAME checkpoint 2 (the first `@Checkpoint2` in the world), so at most one is ever reached — whichever
instance the world lists first, so the rows are red either way.

```json
{ "runFor": 100, "later": ["evaluation/navigation-level2", "Checkpoint 2", "Checkpoint 3", "Checkpoint 4"],
  "expect": [
    { "name": "two courses expand", "on": "field", "who": "evaluation/navigation-level2", "path": "MacroExpansionStatus.State", "op": "==", "value": "Done", "quantifier": "atLeast:2", "before": 10 },
    { "name": "① each man reaches HIS checkpoint 2", "on": "field", "who": "Checkpoint 2", "path": "ObjectiveStatus.State", "op": "==", "value": "Achieved", "quantifier": "atLeast:2", "before": 90 },
    { "name": "② each instance's own checkpoint 3 opens", "on": "field", "who": "Checkpoint 3", "path": "ObjectiveStatus.State", "op": "==", "value": "Active", "quantifier": "atLeast:2", "before": 90 },
    { "name": "③ nobody opens a checkpoint 4", "on": "field", "who": "Checkpoint 4", "path": "ObjectiveStatus.State", "op": "==", "value": "Inactive", "quantifier": "atLeast:2", "before": 90 }
  ] }
```

⚠ The worker checks the cue spellings against `docs/DESIGN_Scenario_Regression.md` §3 (the `field` cue, `later`, `quantifier`) and the instance's
`EntityInfo.Name` (`MacroInstanceRequest.cs:24` — the macro path, cut at 60) before the first run; a golden is NOT kept (the walk timing jitters, as
`tr-nav-*`). **Done** = `scripts/scenario-regression.sh test-macro-two-courses` passes, the B-3 rail is green, both red-proofs reported.
⛔ Not here: a two-STATION training run (two trainees checked in at once) waits for group sessions / episodes on a shared host (CE-4764…).

**Residuals found, not this item** *(file as rows)*: ① `InsertMacro`'s nested `"params"` (the inserted macro's args) is untyped here — a macro step
passing `{"subject": "@LocalKey"}` would still resolve world-wide (no shipped macro does) · ② a key qualified into a nested instance (`@Platoon/SL`,
SR-65) is not rebased · ③ K-3's relocation of step-arg literals.

**AS BUILT (CE-4769, `f972366ca2`, coordinator `2026-12-01`).** Built as designed, K-1 (keys rebased too) and K-2 (a paste rebases GUIDs, keeps keys) as decided, K-3 out. **B-1:** `LeafApplier.EntersRunTimeArgs` (virtual, false), `IArgsType` (two entry points: the JSON owner and the in-memory owner) and `[ArgsTypedBy]` in `EntityRefRemap.cs`; `Kind.ArgsTyped`, detected first in `Add`, carries no ids; entered in the JSON `WalkObject` and the in-memory `Apply` only when the applier opts in. **B-2:** `ActionStepArgsType` (act → `ActionCatalogue.TryGet` → `ParamsType`; unknown or ambiguous ⇒ null) on `ActionStep.Args` (`ActionList.cs`). **B-3:** `Hrot.Common/Macros/SliceRefRebase.cs`; `SliceExpander.Options.LocalKeys`; `Expand` builds the local-GUID set and the first-GUID-per-key map from the extracted requests, then one `ScenarioEntityWalk.Apply(comps, behaviorRemapper, rebase)` per child; `MacroExpander` passes `LocalKeys: true`, `EntityClipboard` unchanged. Small additions: `WithSpec` on `EntityLink` / `PointLink` / `AreaLink` (`Links.cs`). ⚠ Deviation, none; one note: the rebase applies to EVERY leaf of a slice child, so a macro child's already-resolved typed links also carry the child GUID as their spec text (the answer is unchanged) — measured: no scenario golden moved for it. **Rails:** `S0WalkerTests` `CE4769_AnOptInApplier_ReachesALeafInAStepsArgs_TypedByItsAct` (red: attribute dropped), `…_EveryOtherApplier_LeavesAStepsArgsAlone` (red: base default `true`), `…_AnUnknownAct_IsLeftAlone_NoThrow` (red: unknown act throws); `MacroExpanderTests` `CE4769_TwoInstancesOfNavigationLevel2_EachStepNamesItsOwnCheckpoint` (red: `EntersRunTimeArgs = false`), `…_AnOutsideKey_StaysAKey` (red: every key rebased), `…_APasteSlice_RebasesAGuid_AndKeepsAKey` (red: keys not gated by `LocalKeys`). **Scenario** `scenarios/tests/test-macro-two-courses` (test-town; two men at (200, 300) and (280, 300) facing north, rotation z = w = 0.7071 — the identity faces east; a `MemberEvaluation` `members: side` over the shipped macro; orders to each man's CP1 then CP2): passes; with the rebase disabled `each man reaches HIS checkpoint 2` and `each instance's own checkpoint 3 opens` FAIL. The `nobody opens a checkpoint 4` row holds from the start (Inactive) — a guard, not a discriminator. **Regression:** `test-macro-insert-order`, `tr-nav-*` (go, level2-go, order, forbidden-area, give-up, guided, level-unlock, nogo-cooldown, proficiency-fade, spool), `showcase-crossfire`, `player-station` pass; `test-director-early/late` and `counter-attack`'s `@CounterAttackFrom` still resolve (pass; their goldens, and `test-macro-insert` / `test-macro-two-teams`, differ identically at the base — CE-4782). Residuals filed: CE-4779 (nested `params`), CE-4780 (qualified keys), CE-4781 (K-3).

## 19. The macro library — what to build next *(coordinator, `2026-12-28`; 🔒 user: "check what else can be implemented as macros, maybe there are other opportunities" · "yes, write the macro library and living city macros")*

⭐ **Why:** a scan of all 1 025 `scenarios/**/scenario.json` (2026-12-28, Python over the TKB types and behaviour names) found 13 entity groups rebuilt BY
HAND in many scenarios — the largest, a trainee station, in 144. A macro authored once removes the copies for NEW scenarios. ⛔ **Existing regression
scenarios are NOT rewritten onto these macros**: their goldens and pinned positions would move for no gain (R-3130's spirit — never disturb a passing
regression to tidy it); a scenario adopts a macro when it is next edited for its own reasons.

INVENTORY: `scripts/cbm.sh search_graph '{"name_pattern":".*Macro.*","label":"Class"}'` · grep of `macros/` and `data/shared/macros/` (a copy) · the
scenario scan above. ⚠ coverage not checkable through the CLI.

### 19.1 What a macro can carry today, and the two gaps

| ✅ built | where |
|---|---|
| any scenario entity — units with brains, mission plans and routes; Trigger (8861) and Objective (8860) entities; areas, routes, obstacles, courses (8870) — children are full transient entities with a GUID from the instance and a `MacroOrigin` link | `Hrot.Common/Macros/MacroExpander.cs:131-149`, `SliceExpander.cs:79-128` (§6) |
| typed parameters (`header.params`): EntityLink, PointLink, AreaLink, Bearing, WorldRotation, float, int, bool, string, double, Vector3, registered enums (`ForceId`) — bound by `"^name"`, a `Bind` map, or `ParamBindings` (469) on any scalar field | `Fdp.Toolkits/Scenario/ParamTypes.cs` (§5) |
| placement relative to the instance anchor (TKB 8813), the navmesh solver moving each child to a valid spot; `relocatable:false` pins it | §10, §15 |
| nesting to depth 8 with a cycle check | `MacroExpander.cs:99-102` |
| runtime insertion (`InsertMacro`), per-member evaluation macros, a training plan's course at a lane | §16; `MemberEvaluationBehavior.cs:28-30`; Training §40 |

| ⛔ gap | ⭐ lean |
|---|---|
| **no "repeat N times"** — a count varies only through run variants (`Presence`, `Pick{group,count}`, `$between`, one-of-N) | **ML-G1**: a `Repeat { Count: "^n", Spacing }` block on a child — the squads (ML-2) and crowds (LC-3, LC-4) need it; built in the expander, deterministic GUIDs per index |
| **a child's TYPE by parameter is unproven** (one macro per side today) | **ML-G2**: measure first — bind `TkbType` through `ParamBindings`; if it works, one squad macro serves both sides; if not, one macro per side (no code) |
| terrain features (8818 / 8817), the world environment, `TerrainObjects` / doors | ⛔ never in a macro — compiled into terrain / the header (§7, SR-68) |

### 19.2 The general library — ranked by the copies it removes

| # | macro | holds | parameters | evidence |
|---|---|---|---|---|
| **ML-1** | `training/station` | trainee role (DeployRole 8815) + start area (SpawnArea 8814) + member evaluation (library) + a time-limit trigger | person type, max count, evaluation library, time limit, facing | **144** scenarios (118 with the time limit) |
| **ML-2** | `forces/fire-team`, `forces/rifle-squad`, `forces/platoon` | the standard compositions (fire team 302 + 4 × 2002; US squad 302 + 9; UA squad with 2004; platoon 305 + 3 squads, nested) | side (ML-G2), mission / orders by `^`, count of squads (ML-G1) | fire team 31 (79 copies; `test/fire-team` exists, 2 users), US squad 28, UA squad 19, platoon 12 |
| **ML-3** | `forces/fire-support-cell` | support HQ + defending platoon + mortar battery (304, 2 × 610, crew) + observer (`SpotForFire`) | side, battery position, observer post | **7** identical, the battery alone **10** — the military twin of LC-1 |
| **ML-4** | `forces/checkpoint-team` + `inject/` attacks (car, motorbike, car bomb, suicide bomber, ram) | the team on its approach route; each attack a separate inject macro | approach route, ROE, the attack's start point | 6 `cp-*` |
| **ML-5** | `forces/ied-cell` | an IED (618) + its triggerman (`TriggerIed`) | the device's point, the trigger post | ~6 (any IED: 18) |
| **ML-6** | `forces/police-line`, `civilians/protest-crowd` | police (1201–1203) with stone sources; a crowd (1101–1104) with leaders | the line / area, size (ML-G1) | 4–6 each |
| **ML-7** | `forces/drone-team-post` | the post (8828) + its drone (407) — ⚠ with the stock (DW-27) the drone is stock, not an entity | side, stock counts | 8 `front-*` |
| **ML-8** | `forces/convoy`, `forces/boat-crew`, `naval/carrier-deck` | 4 vehicles on a convoy order; a boat with its crew; a carrier with deck crew and helicopters | route, side | 3–5 each |
| **ML-9** | `fields/minefield-and-squad` | ⚠ a minefield is a terrain object — the macro carries only the squad and its route; the field stays in the scenario | — | 5 `mf-*` |
| **ML-10** | designed, never built | `evaluation/PlatoonAttackEval` (SHOWCASE_Scenarios.md:98), `control/AdaptivePressure`, `forces/InsurgentCell`, `forces/ReinforcedPlatoon`, `missions/SeizeArea`, `evaluation/drone`, `evaluation/firecontrol-mclos`, `-lobl`, `evaluation/observer-fo`, `-jtac` | — | their own designs |

### 19.3 The Living City macros *(owned by [PLAN_Living_City](designs/city-life/PLAN_Living_City.md) §5 — built at the stage whose behaviours they need)*

| # | macro | holds | parameters | stage |
|---|---|---|---|---|
| **LC-1** | `services/emergency-services` | the dispatch HQ (a `SupportCommand` unit) with the emergency SOP; stations attach themselves at run start; patrols from police stock | service area, patrol cars at start, the SOP overrides | S3 (Urban Incident §19, IR-39…IR-41) |
| **LC-2** | `inject/incident-*` — bomb, car bomb, car ram then detonate, shooting | the attacker(s) and a Trigger that raises the emergency call when it happens (`RaiseRequest`) — placed anywhere, insertable live | the place (`at`), the charge, the time or condition | S3 |
| **LC-3** | `civilians/protest` | a crowd with leaders that marches and protests in an area (the built protest / riot states) | area, size (ML-G1), mood | S2 (the behaviours are built) |
| **LC-4** | `civilians/market-day` | stalls, vendors and shoppers in an area for opening hours | area, hours, size (ML-G1) | S5 (jobs) |
| **LC-5** | `evaluation/incident-response` | objectives that score a response: arrival times, cordon up, triage done, casualties saved | thresholds | S4 / S6 |

⛔ **Not macros, and why:** activity spots, bus stops, parking (found from the map, PL-1, PL-2, PL-5) · stations (terrain or OSM, IR-31 revised, IR-36) · the
HQ's roster (stations attach themselves, IR-40) · responders and patrol cars (station stock, IR-25…IR-27 — so no firefighting-crew macro in a city) · scene
commanders (roles, IR-41) · households (data on `Home`, PL-18) · weather and time (the header, presets).

```mermaid
graph TD
  LIB[macro library] --> TR[training/station ML-1]
  LIB --> FO[forces/ ML-2..ML-9]
  LIB --> SV[services/emergency-services LC-1]
  LIB --> IN[inject/ incidents LC-2, checkpoint attacks ML-4]
  LIB --> CV[civilians/ protest LC-3, market-day LC-4]
  LIB --> EV[evaluation/ incident-response LC-5, ML-10]
  EX[MacroExpander] -->|Repeat block NEW ML-G1| FO
  EX --> CV
```
*What the picture shows: the library grows by FOLDER of purpose (the existing `forces/`, `inject/`, `evaluation/`, `training/` plus new `services/` and
`civilians/`), and the one engine change — the `Repeat` block — sits in the expander every count-carrying macro shares.*

| # | decision | ⭐ lean | rejected — one line |
|---|---|---|---|
| **ML-A** | retrofit the existing scenarios | no — new scenarios use the macros; a scenario adopts one when next edited | rewrite 144 + 100 scenarios — goldens move for nothing |
| **ML-B** | a count parameter | ML-G1 `Repeat` in the expander | one macro per size — a duplicate per count |
| **ML-C** | one squad macro for both sides | only if ML-G2 measures `TkbType` bindable; else one per side | assume it works — unproven |
| **ML-D** | who builds the general library | backend: ML-G1 / ML-G2; the macros themselves by the lane whose feature they belong to (training ML-1, behaviors ML-2…ML-8) as new scenarios need them | one batch of all — macros nobody uses yet |

### 19.4 ML-G1 — the `Repeat` block: what repeats, how copies are placed, and how each copy gets its own values *(🔒 user, `2026-12-28`: "how a repeat block would work? what could be repeated? how the initial parameters of those entities created by 'repeated' would work?")*

⭐ **Prior art that narrows it:** a UNIT is already placed *with its men* from its TKB composition (`CompositeMembers`, `Hrot.Core/MapDefinitions/Tkb/CompositeMembers.cs`
— CE-4953 names and lays them out, CE-4980 nests a platoon's squads). ⇒ **squads and platoons do NOT need `Repeat`** (ML-2 shrinks to "place the unit with its
men" + its orders). `Repeat` is for what has no composition: **crowds** (a protest's followers, market shoppers, onlookers), **repeated groups** (3 copies of a
nested fire-team macro, 4 stalls), **repeated props** (roadblock barriers along a road). The existing placement solver (§10, §15, SR-180) and `ParamBindings`
(§5) do the rest — nothing new for them.

```mermaid
classDiagram
  class MacroChild { <<existing: an entity or a nested macro instance in the file>> components · ParamBindings }
  class Repeat { <<NEW on a child>> Count · Layout · Vary · Name }
  class Count { <<NEW>> an int, a "^param", or a range resolved per run variant }
  class Layout { <<NEW>> Scatter(area, minSpacing) · Line(spacing) · Ring(radius) · Grid(columns, spacing) · Around(radius) }
  class Vary { <<NEW>> per field: OneOf · Between · Index · Bind }
  class MacroExpander { <<existing>> expands one child into Count copies NEW }
  class PlacementResolver { <<existing SR-180>> moves each copy to a valid spot }
  class CopyGuid { <<existing GUID rule, extended>> instance + child + index }
  MacroChild --> Repeat : optional
  Repeat --> Count
  Repeat --> Layout
  Repeat --> Vary
  MacroExpander ..> Repeat
  MacroExpander ..> PlacementResolver : each copy
  MacroExpander ..> CopyGuid
```
*What the picture shows: `Repeat` is a small block on ONE child of a macro file; the expander makes the copies and hands each to the placement solver and the
GUID rule that already exist — the only new code is the block's reading and the per-copy `Vary`.*

**How a copy is made** — the expander, at load or at a live insert:

| step | what happens |
|---|---|
| ① **count** | `Count` resolves: a literal (`12`), a macro parameter (`"^size"`), or a range (`{"between": [8, 16]}`) drawn once per instance from the run variant's seed — the same run always gets the same count |
| ② **copy** | the child is copied `Count` times — every component, every `ParamBindings` binding (so `EntityInfo.ForceId: "^side"` applies to every copy, exactly as to one child) |
| ③ **vary** | each copy then gets its own values from `Vary`, per field: `OneOf` (a list — a person type from 1101…1104), `Between` (a number range — courage 0.2…0.8), `Index` (the copy's number — `"Protester {i}"`), `Bind` (a macro parameter); drawn from a seed of instance GUID + child + index, so deterministic at any thread count and in every replay |
| ④ **place** | `Layout` gives each copy its intended spot — `Scatter` inside an area parameter (`"^area"`) with a minimum spacing, `Line` / `Ring` / `Grid` around the child's own position, `Around` (the default) in a radius — then the existing placement solver moves it to a valid spot; a copy that finds none is dropped and the instance reports how many it made |
| ⑤ **identity** | each copy's GUID = the instance's + the child's + its index (the existing rule, one more term) — stable across save, load, replay and seek; its name from `Name` (`"{child} {i}"` by default); its key `@<child>` stays the child's, and each copy also answers `@<child>#<i>` |
| ⑥ **references** | a copy referring to a NON-repeated child (`UnitSubordinate.Commander: "@Leader"`) — every copy refers to it (all followers under one leader) · a reference TO a repeated child — allowed only where the field takes a SET (a group, an area's members); a single-entity field naming it is a validator error ("@Follower is repeated — name one copy as @Follower#0 or bind a set") |

**An example — the protest (LC-3):**

```json
"entities": {
  "leader-1":   { "TkbIdentity": {"TkbType": 1101}, "EntityInfo": {"Name": "Leader"}, "Civilian": {"Mode": "Protest"} },
  "follower":   { "TkbIdentity": {"TkbType": 1101}, "UnitSubordinate": {"Commander": "@leader-1"}, "Civilian": {"Mode": "Protest"},
                  "Repeat": { "Count": "^size",
                              "Layout": {"Scatter": {"Area": "^area", "MinSpacing": 1.2}},
                              "Vary": { "TkbIdentity.TkbType": {"OneOf": [1101, 1102, 1103, 1104]},
                                        "Civilian.Courage":    {"Between": [0.2, 0.8]},
                                        "EntityInfo.Name":     {"Index": "Protester {i}"} } } }
}
```
*Placed with `size = 40` and an area: one leader and 40 followers of four civilian types, each with his own courage, scattered in the area at least 1.2 m apart,
all under the leader; the same 40 every run of that variant.*

| # | decision | ⭐ lean | rejected — one line |
|---|---|---|---|
| **ML-G1a** | what may carry `Repeat` | any child: an entity, or a nested macro instance (each copy expands in turn) | entities only — 3 fire teams would need 3 authored instances |
| **ML-G1b** | per-copy values | `Vary` with `OneOf` / `Between` / `Index` / `Bind`, seeded by instance + child + index | random at run time — not deterministic, a replay would differ |
| **ML-G1c** | references to repeated copies | to a non-repeated child: all copies share it; to a repeated child: a SET field, or `@child#i`; anything else a validator error | silently the first copy — a hidden bug |
| **ML-G1d** | a cap | a validator warning above 200 copies in one instance (the civilian ceiling is ~300 per node, R-3029) | no cap — one typo makes 10 000 people |
| **ML-G1e** | squads | not `Repeat` — the unit placed with its men (`CompositeMembers`); ML-2 becomes "a unit + its orders" only where orders repeat across scenarios | a squad macro of N authored men — duplicates the composition |
| **ML-G1f** | saving | the scenario saves the INSTANCE (and its parameter values), never the copies — they are transient children, re-made at load as today (§6) | saving the copies — a crowd of 40 written into every scenario |

### 19.5 The independent review of §19 — and how the design changes *(coordinator, `2026-12-28`; 🔒 user: "first please run independent review on the macros idea")*

⭐ Spot-verified by the coordinator: macro children load with `IsScenarioLoad = true` (`SliceExpander.cs:123`) and a unit's men are made only when
`WithMembers && !IsScenarioLoad` (`CreateEntityRequestSystem.cs:581`) — **a macro cannot place a unit with its men today**; and `AnimalAreaSystem`
(`Hrot.Core/Systems/Animals/AnimalAreaSystem.cs`, CE-4623 AB-9) already POPULATES an area: count + seed + outline, the one creation path, transient, GUID from
the area's GUID + slot, cap 300. Both decide the revision below.

INVENTORY added: `search_graph .*(Populat|Spawn|Crowd|Herd|Scatter|Repeat).*` (Class, 118, both pages) · `.*(Populat|Population|AreaPopul).*` (59) · grep of
the expander, the extractor, `CreateEntityRequestSystem`, the scenarios. ⚠ coverage not checkable through the CLI.

| finding | resolution |
|---|---|
| ⛔ **B1** ML-G1e's premise is false — a macro cannot place a unit with its men; the platoon macros list all 43 men by hand; men made at expansion would carry no `MacroOrigin` and be orphaned by reconcile | ✅ **ML-G3 (new): "with its men" inside a macro** — a child may say `WithMembers`; the expander adds the composition's men as copies of the child's GUID + slot, WITH `MacroOrigin`, in the same placement batch (the `CompositeMembers` layout as their intended spots). Until ML-G3 is built, squads in macros stay hand-authored. ML-2 and PLAN §5 lose "count of squads" / "squads by size" |
| ⛔ **B2** "drop a copy that finds no spot" overrode SR-183 ("one slot fails ⇒ the whole expansion fails") unannounced | ✅ **SR-183 amended for repeated copies only**: a repeated child's copies are placed in index order; a copy with no valid spot is dropped, the instance reports `made / asked`; every other child keeps SR-183. At load the placement is deterministic, so the same copies drop every run; on a live insert it depends on the world, and the report says so |
| **M1** `Scatter` duplicates `AnimalAreaSystem`'s area population, and the pure expander has no area outline; the solver may shift a copy 30 m out of the area | ✅ ⭐ **crowds are a POPULATION AREA, not `Repeat`**: `AnimalArea` generalised into ONE population area (an area entity: who — civilian types or a species —, how many, the brain and its params, a seed), populated once at run start by the existing system; the outline is a hard constraint. `Repeat` keeps `Line` / `Ring` / `Grid` / `Around` (layouts around the child) and nested instances; ⛔ no `Scatter` in `Repeat`. The protest (LC-3) and the market shoppers (LC-4) are population areas inside their macros |
| **M2** seeding ignored the variant and `drawSalt`, suggesting a second RNG; `Count: {"between": …}` duplicated `$between` | ✅ `"Count": {"$between": [a, b]}` (the existing form; variant 0 = a); `Vary` draws through `ScenarioVariants.Roll` with the instance's `drawSalt` and a key `"vary:" + path + i` — one RNG |
| **M3** the order is load-bearing: the extractor reads `TkbType` BEFORE the bindings (`StagingEntityExtractor.cs:366` vs `:462`); `Count: "^size"` is no component leaf; ML-G2 via `ParamBindings` would leave `request.TkbType` stale | ✅ the order: variant forms (`Presence` / `Positions` / one-of-N) → **`Repeat` (a JSON pre-pass)** → **`Vary`** → extraction; `Count` gets its own binding and `ParamUsage` learns it. ✅ **ML-G2 answered:** a TYPE by parameter only through the pre-pass (`Vary` / a bound type field in the JSON), never through `ParamBindings` |
| **M4** the reference rules collide with SR-188 (duplicate keys: first match + a warning ⇒ N−1 warnings); `@child#i` is a new form; set fields map one key to one GUID; objective targets hold 8 (`TargetObjectives.cs:19`) | ✅ **SR-188 amended**: copies of ONE repeated child share its key without a warning; ✅ §8 gains `@child#i`; in a set field `@child` expands to all copies — the validator refuses it where the set would exceed the field's capacity (8 for objective targets); in a single-entity field `@child` is an error |
| **M5** `Repeat` / `Vary` are no components — the serializer throws or skips them; the macro editor would lose them | ✅ a `NoReplay` authoring holder + its translator, as `VariantForms` (§17.1); the editor shows the TEMPLATE with its count, never N copies |
| **M6** the example used a model that does not exist (keys must be GUIDs, `CommanderGuid`, no `Civilian` component; a protest is `CivilianHsm` with `{Protest, ProtestAt, Attitude, Instigator}`, a crowd forms by proximity) | ✅ the §19.4 example is SUPERSEDED — the protest is a population area of `CivilianHsm` civilians with `Protest`, plus one authored instigator (`Instigator: true`); no commander links |
| **M7** ML-1 clashes with the editor's Training block (CE-13216 edits the role in place — lost on a transient child); the count is 125 not 144; 99 use `macros/test/tr-flow-eval` | ✅ ML-1 revised: the Training block writes the INSTANCE's parameters; `tr-flow-eval` is promoted out of `test/`; the count corrected to 125 |
| **M8** shared macros tie goldens together — one macro edit moves every user's golden, and the smoke / group tiers (R-4443) do not cover it | ✅ a **"users of this macro" group**: `scenario-regression.sh --macro <name>` runs every scenario that uses it; required on any macro edit (DESIGN_Scenario_Regression gains the tier) |
| **M9** LC-1 / LC-2 rest on unbuilt or disallowed things: `RaiseRequest` (0 hits), `@HQ` across a closed macro (SR-58), literal points in do-steps not relocated (K-3 / CE-4781), nested params (CE-4779), qualified keys (CE-4780), "SOP overrides" has no parameter type, the HQ may appear late (300 frames) while stations attach at run start | ✅ **LC preconditions written** (PLAN §5): LC-2 waits on `RaiseRequest` (S3) and takes the HQ as an `EntityLink` parameter; places as local `@Key` markers, never literal points; the SOP lives on the HQ's TKB type (macro parameters stay scalars and links); stations attach whenever the HQ appears (a retry, not a one-shot) |
| minor: the cap is per instance but R-3029 is per node | ✅ one total: the validator sums all copies and population areas against the node ceiling |
| minor: copy 0 must not keep the template GUID; a nested macro's `drawSalt` must take the per-copy GUID | ✅ every copy (0 included) gets the derived GUID; nested `drawSalt` per copy |
| minor: `Presence` / `PresenceWith` / `Pick` / `Positions` on a repeated child undefined; `Positions` conflicts with `Layout` | ✅ `Presence` decides the whole set; `Positions` with `Repeat` is a validator error |
| minor: `Vary.Bind` duplicates `ParamBindings` | ✅ dropped — bindings on the template apply to every copy |
| minor: ML-9 is wrong — a minefield is an entity (TKB 8830) | ✅ ML-9 corrected: the minefield entity CAN be in the macro |
| minor: LC-3 "S2" yet "the behaviours are built" | ✅ S2 because it needs the population area, not new behaviours |
| minor: ML-G1's acceptance was a unit test only (R-4277 wants a scenario) | ✅ a `mc-repeat` scenario (a ring of barriers + 3 nested fire teams: counts, stable GUIDs across two runs) and a `mc-population` scenario (a protest population area: count inside the outline, all `CivilianHsm`) |
| obligations: INVENTORY totals, a sequence + module diagram, STATUS, links | ✅ below; STATUS and `related-designs` updated (Pattern of Life, Civilians, Animals, Add_Entity_Picker §2k — reciprocal) |

```mermaid
sequenceDiagram
  participant L as load / InsertMacro / MemberEvaluation
  participant P as ScenarioParams.Prepare (variant forms)
  participant R as Repeat pre-pass (JSON)
  participant V as Vary (Roll with drawSalt)
  participant X as StagingEntityExtractor
  participant S as placement batch (SR-180 / SR-183 as amended)
  participant C as the one creation path
  L->>P: the macro's JSON + the instance's parameter values
  P->>R: Presence, Positions, one-of-N resolved
  R->>V: N copies per repeated child, GUID = instance + child + index, MacroOrigin kept
  V->>X: per-copy values written into the JSON (TkbType safe here)
  X->>S: requests (network ids remapped per copy)
  S->>C: placed, a repeated copy with no spot dropped, the rest of SR-183 unchanged
```
*What the picture shows: `Repeat` and `Vary` are JSON passes BEFORE extraction — so the type a copy gets is read by the extractor like any authored type, the
per-copy network-id remap comes free, and every caller (load, `InsertMacro`, `MemberEvaluation`) gets it from the one `MacroExpander.Flatten` path.*

```mermaid
graph TD
  ME[MacroExpander.Flatten] --> RP[Repeat pre-pass + Vary]
  RP --> SE[SliceExpander / StagingEntityExtractor]
  LOAD[scenario load] --> ME
  INS[InsertMacro verb] --> ME
  MEV[MemberEvaluation] --> ME
  PRV[MacroPreview in the editor] --> ME
  REC[reconcile by GUID] --> ME
  PA[PopulationArea system — AnimalArea generalised, run start, the area's owner node] --> CP[the one creation path]
  SE --> CP
```
*What the picture shows: every caller of a macro passes through ONE flatten, so `Repeat` is built once; crowds go through the OTHER existing path — the area
population system — never a second scatter inside the expander.*

| # | revised decision | was |
|---|---|---|
| **ML-G1a** | any child repeats — an entity or a nested instance — with `Line` / `Ring` / `Grid` / `Around` | also `Scatter` |
| **ML-G1b** | `Vary` (`OneOf`, `Between`, `Index`) through `ScenarioVariants.Roll` with `drawSalt`; `Count` as `$between` | its own seed; `between` |
| **ML-G1c** | SR-188 and §8 amended: copies share a key silently, `@child#i`, `@child` = all copies in a set field within its capacity | rules that collided with SR-188 |
| **ML-G1d** | one total cap against the node ceiling | 200 per instance |
| **ML-G1e** | squads: ML-G3 "with its men" inside a macro; until then hand-authored | "CompositeMembers already works in a macro" (false) |
| **ML-G1f** | unchanged: the instance saves, never the copies; a `NoReplay` holder keeps `Repeat` / `Vary` for the editor | — |
| **ML-G3** *(new)* | a macro child may say `WithMembers`; the expander adds the men with `MacroOrigin` in the same batch | — |
| **ML-G4** *(new)* | crowds are a POPULATION AREA — `AnimalArea` generalised to civilians (types, count, brain + params, seed); LC-3 and LC-4 use it | `Repeat` + `Scatter` |
| **ML-G5** *(new)* | `scenario-regression.sh --macro <name>` runs every user of a macro; required on any macro edit. ✅ **BUILT `2026-12-28`** (CE-13301): `scripts/scenario-regression.sh --macro forces/red-qrf` (Scenario_Regression §23) | — |

### 19.6 ⛔ `Repeat` DROPPED *(🔒 user, `2026-12-28`: "ok, so do we need the repeat at all?" → "yes, drop repeat")*

⛔ **§19.4 and the `Repeat` rows of §19.5 are WITHDRAWN** (ML-G1a…ML-G1d; ML-G1f with them). After the review nothing needed it: crowds are the population
area (ML-G4), squads with their men are ML-G3, three groups are three authored instances (nesting is built), a few stalls or barriers are authored children
varied by `Presence` / one-of-N. ⇒ the SR-183 and SR-188 amendments, `@child#i` and the `NoReplay` holder for `Repeat` are WITHDRAWN too — SR-183 and SR-188
stand unchanged. **Revisit only when a macro needs a COUNTED, non-crowd child as a parameter.** What stays: **ML-G3** (backlog), **ML-G4** (the population
area — Living City S1), **ML-G5** (the `--macro` regression tier — Living City S1).


### 19.7 ML-G4 built — the population area *(backend, `2026-12-29`; CE-13300; build-state: BUILT — R-4453, PLAN_Living_City §6.5 D-24)*

⭐ `AnimalArea` (TKB 712) is extended IN PLACE — fields APPENDED, nothing reordered (D-17: no new component) — and `AnimalAreaSystem.Populate` stays the ONE
populating system: an animal area behaves exactly as today; a civilian area takes the second branch.

```mermaid
classDiagram
  class AnimalArea { <<existing, appended>> Species · Enclosed · Count · Seed · +Kind (Animal 0 / Civilian 1) · +Type0..Type3 (civilian TKB types, 0 = none) · +Behavior (FixedString32) · +Preset (FixedString32, the params preset) }
  class AnimalAreaSystem { <<existing, the one populater>> +Populate: animals as today · civilians: types round-robin, inside the outline, the behaviour + preset per man }
  class EditablePolyline { the outline (a HARD constraint for civilians) }
  class PopulationCap { node ceiling (R-3029): one total cap across every area }
  AnimalAreaSystem --> AnimalArea
  AnimalAreaSystem ..> EditablePolyline
  AnimalAreaSystem ..> PopulationCap
```
*What the picture shows: one component and one system for every area — a crowd is a population area whose kind is Civilian; nothing new to save, replay or draw.*

| | rule |
|---|---|
| placement | every man INSIDE the outline (rejection sampling in its bounds, as `Place` does for an enclosed pen) — a hard constraint, never the circle |
| stays inside | ⭐ `CE-3919` (`2026-12-29`, found by `lc-population`): placed ≥ 1.5 m inside the edge (when the outline has room) and given `WanderRadius` = his edge distance less the 1 m arrival radius (≤ 12) on `CivilianHsm` — his routine never takes him out; fear still does |
| types | up to 4, round-robin from the seed's order; `Count` men in total |
| brain | each man gets the area's `Behavior` (e.g. `CivilianHsm`) with its `Preset`'s params, the way a placed civilian gets its brain |
| cap | one total across all areas against the node ceiling (R-3029); the excess is not asked for, and the log says how many were dropped |
| names / ids | as the animals: "<area name> n", a GUID derived from the area's, `IsTransient` (the scenario keeps the AREA) |
| proof | `lc-population` (30 civilians of two types inside the area after load; never one outside in the first 10 s) + rails |

⭐ **As-built (`2026-12-29`, CE-13300):**

| | |
|---|---|
| fields | appended to `AnimalArea`: `Kind` (`AreaPopulationKind : byte`), `Type0..Type3` (`TkbTypeId`), `Behavior`, `Preset` (`FixedString32`). Not on the wire; a scenario saves them; files without them load as animal areas |
| brain | a named `Behavior` rides the creation request as a pending `UnitIntent` (params `{}`, Superior) — what a seat preset's `StartTask` does (`CreateEntityRequestSystem`); empty ⇒ nothing added, the type's default runs |
| ⚠ `Preset` | **no behaviour params preset exists in the engine**: a named one is logged and ignored (DECISIONS_Backend) |
| cap | `AnimalAreaSystem.MaxCivilians` = 300 (R-3029) across civilian areas only, counted from the areas already marked populated; animal areas neither count nor are capped by it |
| nobody | no civilian type, or an outline of fewer than 3 points ⇒ one log line, the area is marked populated; a man with no point inside after 1000 seeded tries is dropped and logged |
| editor | the area form still shows the animal rows only (no civilian authoring in the UI) |
| rails | `AnimalAreaTests.CE13300_*` (inside a concave L, types alternate, behaviour; one cap across two areas; save / load) |

## ⭐ `call: auto | none` on the LC-2 attack macros — a macro parameter that switches a Trigger OFF *(drone, `2026-12-30`; CE-13334 / WC-5, R-4463)*

🔒 **User:** *"go with the starts active switch on the trigger"*. ⭐ The three attack macros (`inject/incident-bomb`, `incident-car-bomb`,
`incident-ram-then-blast`) each script an emergency call ~15 s after the bomber's task ends. With the witness call (`CE-13333`) a scenario may want the
**bystanders** to raise the alarm instead — ⛔ never a second macro.

```
macro header   Params: [{ "Name": "call", "TypeId": "bool", "Default": true }]
the trigger    Behavior.Params.common.startActive : true          ← the literal the binder OVERWRITES
the entity     ParamBindings { "Behavior.Params.common.startActive": "call" }
a scenario     MacroInstance { Macro: "inject/incident-bomb", Args: { "call": false } }
```

| ⭐ the three things this cost, all measured — write them down so nobody pays again | |
|---|---|
| ⛔ **a `"^param"` leaf binds ONLY in a LINK slot** | `"startActive": "^call"` is refused LOUDLY at load: *"holds '^call' in a Boolean slot — only link slots (EntityLink / PointLink / AreaLink) bind a '^' value … bind it with ParamBindings (\"Behavior.Params.common.startActive\": \"call\")"*. ⭐ **The engine names its own remedy** — read the refusal, do not design around it |
| ⚠ **the binder FILLS a leaf; it does not CREATE one** | the literal `startActive: true` must be authored for the binding to overwrite |
| ⚠⚠ **`never` is an OBJECT, not a flag** | ⛔ `{"never": true, "on": "report", …}` silently never matches; ⭐ `{"never": {"on": "report", …}}` is the form. 📐 This cost two wrong conclusions, one of them published |

⭐ **Proved:** `ce13334-call-none` **2/2** (the bomb bursts; the HQ is never called) — **A/B: with the `call` arg removed the same row goes RED at 37.9 s.**
⭐ **Default unchanged:** `ir-bomb-macros` · `ir-dispatch` · `ir-blast-civilians` · `ir-command-handover` — **5/5 together.**
⚠ **The scenario carries NO bystanders on purpose:** with witnesses present a call to the HQ cannot be told apart from the macro's own. The witnesses' own
call is proved by `pl-witness` (8/8).

