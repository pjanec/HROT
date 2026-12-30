<!--STATUS
state: LIVE
build-state: DESIGN — top-level, ✅ APPROVED Q1–Q9 by the user 2026-11-06 (R-4137); backend saves the state, ui builds the rows (R-4123)
updated: 2026-12-26 (§4.4 an aircraft's height and pilot — tutorial) · 2026-11-07 (Q4a: the current knowledge is Brain-tab monitoring on the brain's node only — user, R-4157) · 2026-11-06 (✅ Q1–Q9 approved — R-4137) · 2026-11-06 (§3a the AI character overrides — user: "overriding the AI brain setting like the skill level or aggressivity"; measured; Q8–Q9) · 2026-11-06 (first version — coordinator; editing-UX design queue 7b: E15)
current-answer: §2 the model · §3 the rows · §4 stages · §5 questions with leans
stale-below: nothing
known-rot: none
known-conflict: none
related-designs:
  - DESIGN_Editing_UX.md — §1.8 OWNS the user's topics and the first measurement; slice E15
  - DESIGN_Details_Forms.md — the forms these rows join (R-4136); the start-state pattern was first set there for posture (Q7)
  - DESIGN_Map_Interaction.md — placing: an aircraft is BORN at its type's flight height; the Unit form then changes it (§4.4 here, D16)
  - ../designs/air-attack/DESIGN_Air_Combat.md — AC-12 OWNS a fighter pilot's skill (Rookie / Veteran / Ace); its row is §4.4 here
  - DESIGN_Edit_Framework.md — every row commits through Edits.Submit (Write / Command)
  - ../DESIGN_Entity_Interactions.md — §7 OWNS embarkation (EmbarkEntityCommand, EmbarkationSystem) and §7.5 team carry
  - ../DESIGN_Civilians_And_Crowd_Control.md — §7.13 OWNS the carry stations (Hands / Back / Hidden) and HeldItem
  - ../DESIGN_Entity_Control.md — §8m OWNS taking and dropping lying weapons and stones at run time
  - ../DESIGN_Scenario_Rules.md — SR-130 / SR-131 OWN PointLink's "an entity's position, resolved once", which the Point type plugs into
  - ../designs/edit-1/DESIGN.md — SeedTargetCommand (EDIT1-E002) and the retired "Mark Target…" menu
  - ../DESIGN_Entity_Brain_View.md — §12a/§12b OWN the Brain tab's Settings (BV-38…BV-41, CE-1311, R-1036 / R-1037): the temperament and proficiency sliders; Q8 here asks to make them attribute writes
  - ../DESIGN_Temperament_And_Stress.md — OWNS CombatTemperament (TS-1…TS-3: bravery, obedience, nerve, resolve; the type layer and its spread)
  - ../designs/group-maneuvers/DESIGN_Defend_And_Attack_Position.md — §6 DA-1/DA-2 OWN CombatProficiency (authored on the man, on a unit for every man under it, the type default)
  - ../DESIGN_Sensors_And_Doctrine.md — §7.5 OWNS the AI snapshot (task, SOP, ROE saved when an order set them, CE-3042 / R-192)
  - ../DESIGN_Weapon_Layers.md — W-13 OWNS WeaponPosture (the weapon brain writes it)
-->

# DESIGN — initial state: where a unit sits, what it carries, how it holds its weapon, what it knows, and named points

## 0. Why, and what the user asked

🔒 *"What about placing [a unit] as a passenger in a car or to a driver's seat of a technical or being carried by another soldier. How can
we edit the things that can be mounted on a character? We will also need some kind of a named point entity, and it might be also oriented
point. How can we define initial weapon state, like being aimed or hidden or at ease? How can we edit a freely lying weapon entities or
stones or basically anything the player can pick up … Maybe there is some other … state of a character or entity that we might need to
define as initial state."* — and for posture: *"the first tick of a real behavior will override it, but who cares? Sometimes the idle is
the first one."* (user, `2026-11-06`)

## 1. INVENTORY *(2026-11-06)*

Queries:

- `search_graph ".*(Seat|Carried|Carry|Stretcher|Casualty|Mounted|Attachment|Holster|Readiness|WeaponPosture|Aim|Slung|LaidDown|Pickup|Pickable|Item|Loose|Inventory|Kit|Prop|Waypoint|NamedPoint|Marker|Anchor|Point)$" Class`: 77 results, with no point, item or loose-object type.
- A sweep of every `[DataPolicy]` declaration for state-like names: 23 results.
- grep and reads as cited below.

Coverage could not be checked.

| state | mechanism that exists | saved? (measured) | authored today? |
|---|---|---|---|
| **in a vehicle, in a seat** (driver, gunner, commander, passenger) | `EmbarkEntityCommand { Passenger, Vehicle, Role, Mode, Assistant }` (`Behavior/Events/EmbarkEntityCommand.cs:14-32`) → `EmbarkationSystem` on the vehicle's owner | ✅ vehicle and seat: `PassengerBufferTranslator` (`Hrot.EcsNode/Serializers/PassengerBufferTranslator.cs:64-100`), rail `WS4_TheSeats_SurviveASaveAndLoad` | the map menu's Embark, no seat choice |
| **carried / dragged / on a stretcher** | the same command, `Mode = Carried · Dragged · Stretcher`, `Assistant` = the rear handle | ⛔ **no**: `PassengerBuffer.Modes` and `.Assistant` are `[ScenarioIgnore]`, *"genesis boards seated"* (`InteractionComponents.cs:33-50`) | no |
| **what a man carries, and where** | a carried weapon sits in a slot of the MAN'S `PassengerBuffer`; the slot is a carry station: Hands (drawn), Back (slung), Hidden (concealed) (`CarryStations.cs:28-31`); a station takes a weapon, never a man (`Embarkation.cs:150`); `LaidDownWeapons` for built-in mounts | ✅ the slot is saved by the same translator as a seat | only through a behaviour (`StationWeapon`) at run time |
| **weapon posture and what is in his hand** | `WeaponPosture { Kind: AtEase · Ready · Aimed, Target, Point, ActiveMount, HeldItem: Weapon · Throwable · Phone · Binoculars, IdleSeconds }` (`Combat/Components/WeaponPosture.cs`), written only by the weapon brain; its idle branch lowers the weapon after `IdleSeconds` | ⛔ `NoScenario` | no |
| **body posture** | `StanceIntent` | ⛔ `NoScenario` — being fixed by E2 (R-4136, Q7) | no |
| **what a unit knows** | `TargetMemory` (saved, `TargetMemoryTranslator`; `tt-convoy-ambush` authors an empty one); `SeedTargetCommand { Perceiver, Target, ScoreBoost }` (EDIT1-E002) | ✅ | ✅ S3 — applied by `SeedTargetSystem` on the node that owns the perceiver's `TargetMemory` (was ⛔ the editor-only `EditorPerceptionSetupSystem`, retired); its *Mark Target…* menu went with ExCon |
| **alerted** | `Alerted`: up to four leases a TASK renews (AQ104 D, R-2079); brain-local | ⛔ `NoScenario`, by design | — |
| **airborne** | `FlightState { Airborne, VerticalSpeed }`; every flyer is born `Airborne = 1` (`Motion/Flight.cs:86`) | ⛔ `NoScenario` — and not needed: a saved aircraft reloads airborne at its saved height | E8 (placement height) |
| **damage** | `Health` (saved), `PartDamage`, `MobilityKill` (saved) | ✅ | raw editor only |
| **a named / oriented point** | ⛔ no point type (map graphics end at `DeployRole` 8815, `TkbEntityTypes.cs:142`); **`PointLink` already accepts "an entity's position", resolved once when assigned** (`Replication/Links.cs:77-92`, SR-130 / SR-131) | — | no |
| **a lying weapon** | weapon systems 600–608 are separable types *"a host's station, a soldier or the ground holds"* (`NedTkbCatalog.cs`); Add Entity has a **Weapon systems** group (`assets/thumbnails/groups.json:9`) | ✅ as any entity | ✅ placeable today |
| **lying stones and rounds** | a lying round is a `LightweightRound` (`NoScenario \| NoPreview`); the authored form is a **Stone Source** area (8812) | ⛔ a single round never | the Stone Source area |

### 1.1 Claim table

| claim | code | design basis |
|---|---|---|
| a seat and a carry station survive a save | ✅ `PassengerBufferTranslator` + the WS-4 rail; a station IS a slot of that list | ✅ Weapon Systems WS-4, Civilians §7.13 |
| a carry mode does not | ✅ `[ScenarioIgnore]` + the comment *"genesis boards seated"* | ⛔ no design says it must stay unsaved — it was left out when the seat was (the seat was added later, WS-4) |
| a point picked from a Point entity needs no new parameter type | ✅ `PointLink(local, RefSpec)` with an entity spec | ✅ SR-130 / SR-131 |
| knowledge can be seeded on any node | ✅ S3 — `SeedTargetSystem` (the `Interactions` capability) applies it where `HasAuthority<TargetMemory>`; a station that does not own the brain sends it as the `SeedTarget` interaction (was ⛔ editor-only) | R-4119 (gated by the entity, not the node) |

## 2. The model

### 2.1 One pattern for a start state

```mermaid
classDiagram
  class StartStateRule {
    <<★ the pattern, documented once — not a class hierarchy>>
    ① the component is SAVED
    ② at load the entity STARTS in it (no transition)
    ③ in a paused world an edit applies AT ONCE
    ④ at run time it is an ordinary request
    ⑤ the brain's first decision may change it
  }
  class StanceIntent { <<existing · E2 Q7>> body posture }
  class WeaponPosture { <<existing · NoScenario → saved ★>> Kind · HeldItem · ActiveMount · Point · Target }
  class PassengerBuffer { <<existing>> slots (saved) · +Modes, Assistant saved ★ }
  class TargetMemory { <<existing · saved>> }
  class SeedTargetCommand { <<existing · editor-only → every brain node ★>> }
  class EmbarkEntityCommand { <<existing>> Role · Mode · Assistant }
  class PointGraphic { <<★ new TKB type, next free 88xx (8816 today)>> EntityInfo name · SimTransform position + heading }
  class PointLink { <<existing · Links.cs:85>> coordinates or an entity's position }
  class UnitForm { <<E2>> +Aboard · Carried by · Carries · Weapon · In hand · Knows about ★ }

  StartStateRule <.. StanceIntent
  StartStateRule <.. WeaponPosture
  StartStateRule <.. PassengerBuffer
  UnitForm ..> EmbarkEntityCommand : Aboard / Carried by / Carries
  UnitForm ..> WeaponPosture : Weapon, In hand (attributes ★)
  UnitForm ..> SeedTargetCommand : Knows about
  SeedTargetCommand --> TargetMemory
  PointLink ..> PointGraphic : picked → its position, resolved once
```

*What the picture shows that the prose hid:* only three things are new. They are a save flag on two existing components, one new map-graphic
type, and moving one command off the editor. Everything else (seats, stations, carry modes, knowledge, point references) already has a
mechanism; it lacks only the save or the row. The five-step rule is the same one E2 set for posture, so each start state behaves the same.

### 2.2 A casualty carried at start — authored, saved, reloaded

```mermaid
sequenceDiagram
  actor A as author (Edit)
  participant F as Unit form (casualty)
  participant E as Edits
  participant V as EmbarkationSystem (carrier's owner)
  participant S as save
  participant G as genesis (load)
  A->>F: Carried by: [pick Sgt. B on the map] · as Stretcher · second man [pick Pvt. C]
  F->>E: Submit Command EmbarkEntityCommand - Passenger casualty, Vehicle Sgt. B, Mode Stretcher, Assistant Pvt. C
  E->>V: applied at once (one undo step)
  V-->>F: the casualty rides on the stretcher, the map shows it
  A->>S: Save
  S->>S: PassengerBufferTranslator writes the slot, the seat ★ and the MODE ★ and the ASSISTANT ★
  G->>G: reload: InitialPassengersIntent boards the casualty in that seat WITH that mode and assistant ★
```

*What the picture shows that the prose hid:* the authoring path exists end to end. The only break is in the save: the mode and the
assistant are dropped, so the reload boards the casualty seated. The fix sits in one translator and one genesis step.

## 3. The rows

| where | row | writes | new |
|---|---|---|---|
| **Unit form** | **Aboard**: [vehicle] · seat [Driver ▾ · Gunner · Commander · Passenger] — or *(none)* | `EmbarkEntityCommand { Role }` / `DisembarkEntityCommand` | — |
| **Unit form** | **Carried by**: [soldier] · as [Carried · Dragged · Stretcher] · second man [soldier] (stretcher only) | `EmbarkEntityCommand { Mode, Assistant }` | ★ saved mode and assistant |
| **Unit form** | **Carries**: one line per carried weapon — [weapon] in [Hands · Back · Hidden]; *Add…* picks a weapon from the map or Add Entity's Weapon systems | `EmbarkEntityCommand` into the station slot (`CarryStations.Hands / Back / Hidden`) | — |
| **Unit form** | **Weapon**: [At ease · Ready · Aimed] · aimed at [a point or a unit, picked] · **In hand**: [Weapon · Throwable · Phone · Binoculars] | attributes `Weapon.Posture`, `Weapon.AimPoint` / `Weapon.AimTarget`, `Weapon.HeldItem` (the brain's owner applies them) | ★ `WeaponPosture` saved (its `Target` through the entity-reference remap) |
| **Unit form** ⚙ | **Knows about**: units picked on the map (*Add…*, multi-select fans out) | `SeedTargetCommand` | ★ applied on every brain node, not only the editor |
| **Brain tab** (monitoring) | ✏ **what the unit knows NOW** (`TargetMemory`) — shown only on the node running its brain; elsewhere one line: *"available on the node running this unit's brain (<node>)"* (R-4157) | — | ⛔ never replicated; the Unit form's *Knows about* row only SEEDS and shows this station's own pending seeds (`EditJournal`) |
| **Unit form** ⚙ | **Damage**: strength per part (vehicles: `PartDamage`), mobility kill | attributes | ★ the attributes |
| **Crew & cargo** (vehicle) | each seat: role, who sits there (*Put aboard…* names the seat) | `EmbarkEntityCommand { Role }` | — |
| **Point** (new type) | name, position, **heading** (optional — *oriented*), on the map with the point tool; listed under *Areas & routes ▸ Point* | `Name`, `Position.*`, `Heading` (existing attributes) | ★ the type |
| every point picker (orders, rules, Go here) | also offers **named points**; picking one stores `PointLink` with the point's reference (resolved once — SR-130) | — | the picker lists Point entities |
| — | **alerted**: not a row — a task's lease (by design); **airborne**: not a row — from placement height (E8); **a single lying stone**: not offered — the Stone Source area is the authored form | — | — |

### 3a. The AI character — skill, bravery and the like *(user, `2026-11-06`: "overriding the AI brain setting like the skill level or aggressivity or something like that")*

Queries: `search_graph ".*(Skill|Aggress|Personality|Temperament|Character|Doctrine|Courage|Morale|Discipline|Experience|Training|Accuracy|Marksman|Traits|Profile|Bravery|Caution|Tuning|Override).*" Class` (65, filtered); grep for the components in the Presentation / Editor / DebugApi trees; reads as cited.

| setting | what exists (measured) | saved? | where a user sets it today |
|---|---|---|---|
| **skill** | `CombatProficiency` 0..1 in THREE layers — `Authored` (on the man), `Unit` (a unit entity's authored value, filled into every man under it by `ProficiencyFillSystem`), `TypeDefault` — each with its own set bit; plus the SIDE's tier amplifier −2…+2 as an overlay (SR-100 / R-4106) (`Behavior/Components/CombatProficiency.cs:9-33`) | ✅ authored layer only (`CombatProficiencyTranslator`) | the Brain tab's **Settings**: a slider with tier ticks and *Reset to type* (`BrainSettings.cs`, CE-1311) |
| **bravery (= aggressiveness), obedience, nerve, resolve** | `CombatTemperament`, the same layering: authored fields + the TYPE's fields with a per-man seeded spread (`Behavior/Components/CombatTemperament.cs:18-37`; TS-1…TS-3) | ✅ authored only (`CombatTemperamentTranslator`: *"a save never freezes today's default into the file"*) | the same Settings section, group *Temperament* |
| **rules of engagement** (weapons control, may reactions pause the task) | `Roe { Fire, Reactions, SetBy }`, changed only by `SetRoeEvent` and gated by origin | ✅ through the AI snapshot when an order set it (CE-3042) | the Brain tab's *Assign: … ROE* embed — editor only (programme §1.1) |
| **standing behaviour (SOP)** | the SOP slot | ✅ the AI snapshot | the same embed — editor only |

**The gap is not the model; it is where the write goes.** ⛔ R-1036: *"the tab is FULL only on the node that runs the brain; its settings
are LOCAL there (never replicated, never sent)"*. So an instructor on a CGF or Player station that does not run that unit's brain cannot
tune it. That conflicts with R-4119 (gated by the entity, not the node) and with R-4136 (every user-facing field is an attribute).

| row | where | writes |
|---|---|---|
| **Skill** (tier slider, *Reset to type*), **Bravery**, **Obedience**, **Nerve**, **Resolve** | Brain tab ▸ **Character** (the target's name for the Settings section, programme §3.3) — and on a **unit** entity (a platoon), the Skill row sets every man under it (the existing `Unit` layer) | ★ attributes `Proficiency`, `Temperament.RiskAcceptance / Obedience / Nerve / Resolve`, and their *reset* (clear the authored bit), applied on the brain's node |
| **Weapons control** (Hold fire · Return fire · Fire at will), **Reactions** | Brain tab ▸ **Behaviour** (programme §3.3: *"Assign: task, SOP, ROE becomes Behaviour with plain names"*) | the existing `SetRoeEvent` (the edit framework's `Command`), at the author's origin |
| **side-wide skill** | the Scenario form ▸ *Sides* (SR-100's tier amplifier) | existing |

### 3b. The graphical design *(R-4143 — the acceptance spec)*

![The Unit form's start-state rows and the Brain tab's Character section](initial-state-visual.svg)

*What the picture shows that the prose hid:* all the start state of one person sits on ONE form, in the order an author thinks: where he is, what he carries, how he holds it, what he knows. His character sits on the Brain tab, where an authored value differs from the type's by one visible arrow. Generated by `scripts/gen-initial-state-mockup.py`.

## 4. Stages

| stage | what | owner | rails |
|---|---|---|---|
| **S1** | save `PassengerBuffer.Modes` and `.Assistant`; genesis boards with them | backend | the WS-4 rail extended: a stretcher casualty and its assistant survive a save and load |
| **S2** | `WeaponPosture` saved and seeded (the E2 Q7 rule); the four `Weapon.*` attributes | backend | *Aimed at a point* and *Phone in hand* survive a reload; set in a paused world, shown at once |
| **S3** | `SeedTargetCommand` applied on every brain node (moved out of `EditorPerceptionSetupSystem`) | backend | seeded from a CGF station, the knowledge lands on the brain's node |
| **S4** | the Point map graphic (next free 88xx) + the point tool + pickers listing it | ui (+ backend for the type id) | a rule's point picked from *LZ Alpha* resolves to its position |
| **S6** | the Character settings become attribute writes (Proficiency, the four temperament fields, and their reset) applied on the brain's node; the Brain tab's Character section offered on every station that may edit the unit (R-4119); Weapons control / Reactions as plain choices through `SetRoeEvent` | backend (attributes) + ui | bravery set from a CGF station that does not run the brain reaches it; *Reset to type* restores the type's value with its spread |
| **S5** | the Unit form rows (Aboard, Carried by, Carries, Weapon, In hand, Knows about, Damage) and the Crew & cargo seat roles | ui | each from the form, Edit and Live, survives save and reload |

### 4.1 ⭐ AS-BUILT — S1, S2, S3, S5 (backend half) and S6 *(backend, `2026-11-07`, B-5)*

| stage | as built |
|---|---|
| **S1** | `PassengerBufferTranslator` writes each seat's carry mode (`"Modes"`, parallel to `"Seats"`) and the second man (`"Assistant"`, a link like a passenger); `InitialPassengersIntent.Modes` / `.Assistant`; genesis waits for the assistant too and boards through `Embarkation.TryEmbarkAt(…, seat, mode, assistant)` — on a person carrier the saved mode (a stretcher with no living second man ⇒ carried; seated ⇒ carried), on a vehicle always seated. ⚠ `PassengerBuffer.Modes` / `.Assistant` keep `[ScenarioIgnore]`: the translator owns the whole list, the attribute only keeps the generic serializer off the raw handle. An older save (no modes) loads as before |
| **S2** | `WeaponPosture` → `DataPolicy.Default` (saved; `Target` through the serializer's entity links). Attributes **70 `Weapon.Posture`** · **71 `Weapon.AimPoint.*`** (axis = `SubIndex1`) · **72 `Weapon.AimTarget`** (the unit's network id, resolved on the applying node; an unknown id refused; ⚠ a creation request cannot aim at a live unit — the JSON path is consumed and ignored) · **73 `Weapon.HeldItem`** (refused for a thing he does not have, `HeldItems.Has`). The writes go through the one writer: `WeaponPostureOf.Author` / `AuthorAimPoint` / `AuthorAimTarget`, `HeldItems.Set` — ⛔ an authored aim is not a hostile act (only the brain's `Report` commits one). The component is the state, so a paused world shows it at once; the brain's idle branch may lower it (rule ⑤) |
| **S3** | `SeedTargetCommand` gains `IsRemote` and `RequestId` (appended, as F4 did for `EmbarkEntityCommand`). **`SeedTargetSystem`** (`Fdp.Toolkits/Perception/Systems`) is the one applier, in the **`Interactions` capability** (`CoreInfrastructureCapabilities.cs` — every node, beside `EmbarkationSystem`; its own remark says a new interaction kind's owner-side system goes there), gated by `HasAuthority<TargetMemory>(perceiver)`, with the replay early-out; it answers `InteractionOutcomes` — Applied, or Refused *"it is not a unit that remembers targets"* / *"the target is gone, or has no position"*. `EditorPerceptionSetupSystem` and its registration are deleted (the editor tests moved to `SeedTargetSystemTests`). Interaction kind **`SeedTarget = 14`** + `SeedTargetInteractionPayload { ScoreBoost, RequestId }` (appended to the NED IDL) and `InteractionCodecs.SeedTarget` (target = perceiver, actor = the seeded unit, `ownsTarget` = `HasAuthority<TargetMemory>`). `Hrot.Common.Orders.KnowledgeOrders.SeedTarget` is the one way a person seeds (`Edits.Submit(EditOp.Interact …)`), used by both editor menu sites. ⚠ A perceiver that has no `TargetMemory` replica on the asking station is sent anyway and refused by its owner; a purely local one with none is refused at once. |
| **S6** | Attributes **80 `Proficiency`** · **81 `Temperament.RiskAcceptance`** (bravery) · **82 `Temperament.Obedience`** · **83 `Temperament.Nerve`** · **84 `Temperament.Resolve`**, all `Float64` on `CombatProficiency` / `CombatTemperament` (both already replicated, so the brain's node owns them): vocabulary rows, `FormAttributeInstaller` binary handlers, `AttributeCompilerFactory` JSON setters, `TheFourRoutingTablesAgreeTests` (list, all-in-one patch, owned components). **Reset = a NEGATIVE value** (the range is 0..1, so nothing real collides) that clears that field's authored bit — one id per authored fact instead of a second "reset" id per field in four routing tables; the unit then reads its type's value with the spread stamped at creation. The value logic is `FormAttributes.SetProficiency` / `SetTemperament` — ONE copy, called by the JSON setter, the binary handler AND the Brain tab. **The Brain tab's `CombatTemperamentSettings` / `CombatProficiencySettings` now write through `Edits.Submit(EditOp.Write)`** (a unit lacking the component first gets `EditOp.AddComponent`, as the Playable toggle does), so a station that does not run the brain reaches it and the journal answers. ⏭ Not done: *offering the Character section on every station that may edit the unit* (R-4119) and *Weapons control / Reactions as plain choices* (`SetRoeEvent`) — UI, with the lane that owns the Brain tab. |
| **S5 backend** | Attributes **85 `Damage.Part.<part>`** (`Float64`, the part id = `SubIndex1` 0..15, a level 0..255 clamped and rounded into `PartDamage.Levels[part]`) · **86 `Damage.MobilityKill`** (`Int32` 1 / 0) on `PartDamage` (replicated beside Health, Brain group). Vocabulary rows, ONE binary body `FormAttributes.WriteDamage` (both handlers; the value logic `SetPartLevel` / `SetMobilityKill` is shared with the JSON setter), `TheFourRoutingTablesAgreeTests` rows (the mobility row's owned entity is a TANK — the person body has no Mobility zone). **Refused** (nothing touched, so the router reports it unapplied and asks the owner): a part id out of range · a unit with no body (`BodyZones.Of` null) · the mobility switch on a type with no Mobility zone · a node that is not the owner. **Owner** = `CanWrite<PartDamage>` when the component exists; when it does not, `HealthOwnership.AppliesHere` (PartDamage is owned with Health), and the component is added with the body's plan like `HealthApplicationSystem` does (a component the edit framework added empty gets its plan filled). **MobilityKill** set raises every part of every Mobility zone to at least its `WoundedAt`, clear lowers them to 0. **Capabilities follow the write at once, also in a paused world:** `CombatLife.RestoreHitCapabilities` (new, ONE helper) runs on a write that LOWERED a level, then `ApplyHitCapabilities` strips what the damage now takes. Both share ONE predicate (`HitStopsMove`: Mobility compartment wounded, else the `MobilityKill` health fraction), so what strips and what gives back cannot disagree. Restore gives `CanMove` / `CanShoot` back only when alive, not incapacitated, **not aboard** (`IsEmbarkedTag`), **not assisting** (`IsAssistingTag`), the type grants the bit (`BehaviorProfileDto`; unknown type ⇒ granted), and — `CanShoot` only, as `Embarkation.Board` strips only that — not a person carrier with a casualty or team load in his list. ⚠ The carrying test duplicates `Embarkation.ReleaseCarrier`'s loop (`CombatLife.CarriesCasualty`); fold it into one when `Embarkation` is next touched. The JSON mobility path is consumed and ignored (a creation request has no type to judge). ⏭ The Unit form's Damage rows are the UI lane's. |

| **S4** (backend half) | `TkbEntityTypes.Point = 8816` (measured free on all four lanes) + its template "Point" (a `MapGraphicDef`, no body; the name and pose arrive with the creation request). ⏭ ui: the point tool (`PlacementToolRegistry`), the gallery group *Areas & routes ▸ Point*, pickers listing it |
| **S5** (backend: *Carried as*) | ⛔ SUPERSEDES *"the mode is set at boarding only"* (§4.2 ⏳). **The same embark re-carries**: `Embarkation.TryEmbark` / `CanEmbark` on a man ALREADY carried by that PERSON go through `Embarkation.Recarry` — no way named (`Seated`, no second man) = `AlreadyAboard`, nothing written (a repeat stays idempotent); `Carried` / `Dragged` take no second man (the stretcher's lets go, `DropAssistant`); `Stretcher` needs the current second man or a `FitAssistant`; a refusal is `Invalid` and leaves him as he was (`EmbarkationSystem`'s reason: *"he cannot be carried that way …"*). A carried weapon or a man in a vehicle is never re-carried. No new command, interaction kind or wire field (`Mode` + `Assistant` already ride). Rail `PersonCarrierTests.S5_AManAlreadyCarried_IsReCarried_InTheWayAsked_ByTheSameEmbark` |

Rails: `PassengerBufferTranslatorTests.S1_*`, `PersonCarrierTests.S1_*`, `WeaponPostureStartStateTests.S2_*`, `TheFourRoutingTablesAgreeTests` (the four rows), `InteractionTransportTests.S3_ASeedAskedAtAStationThatDoesNotOwnTheBrain_IsAppliedByTheOwner_AndAnswered`, `SeedTargetSystemTests`, `CharacterAttributesTests.S6_*`, `EditOutcomeOwnerTests.S6_BraverySetOnANonOwner_ReachesTheOwner_AndAResetClearsIt`, `DamageAttributesTests.S5_*` (7, each red-proven by a compiling mutation), `EditOutcomeOwnerTests.S5_DamageSetOnANonOwner_ReachesTheOwner`, `TheBrainViewTests.CE1311_*`.

### 4.2 ⭐ AS-BUILT — S5, first part *(ui, `2026-11-07`, U-24)*

| row | as built | ⏳ not yet |
|---|---|---|
| **Weapon** | `HrotForms.Unit` choice *At ease · Ready · Aimed* → attribute `Weapon.Posture` (70), read from the saved `WeaponPosture.Kind` | ✅ *Aimed at* a unit: ~~a `FormList`~~ **SUPERSEDED `2026-11-07` (part 4):** an INLINE `FieldKind.Pick` field on the *Weapon* row — *Weapon* [Aimed ▾] *at* [Enemy 1 / *Pick on map…*] *List…* *Clear* — `PickApply` → `Weapon.AimTarget` 72 with the network id; *Clear* writes 0; aiming at himself refused (the row's ✗). ⏳ aiming at a POINT (`Weapon.AimPoint.*`) |
| **In hand** | choice *Nothing · Weapon · Throwable · Phone · Binoculars* → `Weapon.HeldItem` (73; the owner refuses an item he does not have) | — |
| **Aboard** | a `FormList` (the Crew &amp; cargo shape, Details Forms §4.0a part 4): the seat's role + the vehicle; *Take off* / *Board…* → `EmbarkOrders` (the one embark path) | the seat chooser (*Board…* names the seat); **Carried by** / **Carries**, **Knows about**, **Damage**, the Brain tab's **Character** (S6) |

Rail `TheUnitFormDrawsTests.U24_S5_…` (a real frame).

⭐ **S6, the Unit form's Character section *(ui, `2026-11-07`, U-24)*:** five number rows under a *Character* caption — **Skill** (`Proficiency`, 80) · **Bravery** (`Temperament.RiskAcceptance`, 81) · **Obedience** (82) · **Nerve** (83) · **Resolve** (84) — each a 0..1 **slider** reading the EFFECTIVE value (`ProficiencyOf` / `TemperamentOf`). Skill is a number slider, not the mockup's tier word (the optional part). New generic seam on `FormField`: `TypeValue` (the type's value, null when nothing is authored over it) + `ResetValue` (−1, the Character attributes' "back to the type"). When an authored value differs from the type's the row shows `0.80  (type 0.50)` and the blue reset arrow in the status slot (`FormMark.DiffersFromType`, tooltip *type 0.5 — reset*); a click commits `ResetValue` through `ChangeFor` (never range-checked). Strings cached per change (0 B steady). ⏳ not yet: *Weapons control / Reactions* as plain choices (`SetRoeEvent`); the Character section on the Brain tab is still the old surface. Rail `TheUnitFormDrawsTests.U24_S6_…` (a real frame, red-proven).

⭐ **S5, *Knows about* — SEEDS ONLY *(ui, `2026-11-07`, U-24, R-4157)*:** ⛔ **SUPERSEDED: the first build listed the unit's `TargetMemory`** ("one row per remembered, identified target … known only where his brain runs"). **R-4157:** what a unit knows NOW is brain monitoring — the Brain tab, on the node that runs the brain, never replicated or fetched. **As built:** the list shows only the **seeds THIS station sent for him**, in the order sent (newest 8, then *+N more*): the row's role is the seed's outcome — *Pending* · *Applied* · *Refused* (· *Sent* when the edit journal no longer holds the request) — and the target's name; the row's item is the TARGET. The record is `KnowledgeOrders.SeedsOf(world)` (`Seeds`, a 64-entry per-world ring beside the ONE order: `SeedTarget` records `(perceiver, target, RequestId)` from the `Edits.Submit` ticket — a repeat of the same pair replaces the older entry, so the map menu's *Mark Target…* seeds show too); the outcome is the edit journal's (`EditJournal.Find(requestId)`, refreshed by the form once a frame). **Add…** unchanged (`KnowledgeOrders.SeedTarget`; himself refused). ⛔ No Remove. **Footer:** the last refusal's reason when a seed was refused, else *+N more*, else *what he knows now: the Brain tab, where his brain runs*. **Brain tab side:** it already drew the Knows section (`EntityBrainView.DrawContacts`) from `TargetMemory`; on a node WITHOUT the component it said *No contacts in his memory* — now `EntityBrainView.WhereMemoryIs` makes it one line *His memory is on the node that runs his brain - his contacts are shown there.* Rails `TheUnitFormDrawsTests.U24_S5_KnowsAbout_…` (a unit whose memory HOLDS the enemy lists no row until a seed is sent; pending → applied → refused with the reason in the footer), `TheBrainViewTests.U24_S5_TheKnowsSection_SaysWhereTheMemoryIs_…`.

⭐ **S5, *Carried by* *(ui, `2026-11-07`, U-24)*:** a fourth `FormList` on the Unit form (after *Knows about*): when a PERSON carries him, one row *Carried · Dragged · Stretcher* (the seat's `CarryMode`) + the carrier's name, and a passive *Second man* row for a stretcher's assistant; **Put down** → `EmbarkOrders.Disembark`; **Carried by…** picks a soldier → the new `EmbarkOrders.Embark(world, passenger, carrier, CarryMode, assistant)` (the 3-argument form calls it — one path; `EmbarkationSystem` already hands `Mode` / `Assistant` to `TryEmbark`). Refused with a reason: himself · not a soldier · already aboard · the carrier's `CanEmbark` (*he can only carry a man who is down, while he is himself in the fight* · *his arms are full*). The *Aboard* list skips person carriers (no double row). `FormListItem.Passive` = a row that names someone and offers no action. ⏳ **not yet:** changing HOW he is carried — measured: `Embarkation.TryEmbark` answers *AlreadyAboard* without touching the mode (set at boarding only), so a "Carried as" field (lean a) would need a backend op (a re-seat / set-mode command); and *Carries* (the carrier's side). Rail `TheUnitFormDrawsTests.U24_S5_CarriedBy_…` (red-proven).

⭐ **S5, *Carries* *(ui, `2026-11-07`, U-24)*:** a fifth `FormList` (after *Carried by*): one row per WEAPON in a station seat of HIS `PassengerBuffer` (`CarrierStations`): *Hands* (an open station) · *Back* (`IsStowed`) · *Hidden* (stowed + `IsConcealed`), the weapon's name; **Drop** → `EmbarkOrders.Disembark(weapon)`; **Add…** → the existing 3-argument `EmbarkOrders.Embark(weapon, man)` — NO new order: a weapon system's embark already takes the first free station that accepts it (`Embarkation.FreeStation`, mount kinds vs `Accepts`). Refused with a reason: not a weapon · no station · `CanEmbark` (*his hands and back are full* · *he cannot carry that — no station takes it, it is a fixed weapon, or he is not in the fight*). Measured: `EmbarkEntityCommand` names no seat, and none is needed here. ⏳ **not yet:** choosing WHICH station (Hands vs Back) — `CarryStations.Ask` / `RestationEvent` move a weapon already carried; offering it as a per-row choice is a form gap like the carry mode. Rail `TheUnitFormDrawsTests.U24_S5_Carries_…` (red-proven).

⭐ **S5, *Carried as* + *Second man* *(ui, `2026-11-07`, U-24 remainder)*:** the ⏳ above is DONE — backend's answer (`NOTE_Backend_To_Ui_Carry_Mode_And_Damage_Built.md` ①, no new order): `Embarkation.TryEmbark` on a man ALREADY carried by that soldier re-carries him in his seat when the request names a way (§4.1). **Carried as** is a Choice field (*Carried · Dragged · Stretcher*) on the Unit form, drawn only for a man a PERSON carries (`Has = IsCarried`); not an attribute — its `FormField.Apply` re-issues the ONE embark `EmbarkOrders.Embark(world, unit, carrier, mode, assistant)`, after `Embarkation.CanEmbark` predicts it (a refusal shows on the row: *a stretcher needs a fit second man — add the second man first* · *he cannot be carried that way …*). A stretcher keeps the second man he has. **Second man** is a sixth `FormList` (after *Carries*): the man at the other end (it replaces the passive row of *Carried by*); **Second man…** picks a soldier → the same embark as a stretcher with him (*only a soldier holds the other end* · the carrier's fitness rule); **Let go** → re-carried as *Carried* by one man. ⏳ greying a refused option inside the combo (`FormView` has no per-option disable; the refusal shows after the pick). Rail `TheUnitFormDrawsTests.U24_S5_CarriedAs_…` (red-proved).

⭐ **S5, *Damage* *(ui, `2026-11-07`, U-24 remainder)*:** expert rows on the Unit form (*Details for experts*), on backend's attributes **85 `Damage.Part.*`** (sub-index = the part id) and **86 `Damage.MobilityKill`**. One number row per part id 0..15 (`PartDamage.MaxParts`): the row key is *Damage N*, the label SHOWN is the part's name for THIS body's plan (`FormField.LabelFor`: a person's *ThighL … ForearmR*, a vehicle's *Hull · Turret · Gun …*, an aircraft's, a weapon system's), the value the 0..255 level (`Min 0 / Max 255`); a row is drawn when the body has that part (a zone's `PartMask`). **Mobility kill** is a Toggle, drawn only on a body with a Mobility zone (a person has none), reading "every Mobility-zone part at or past its `WoundedAt`", written as the Int32 1 / 0 the handler reads. **Has:** the unit has `Health` and a resolved body (`BodyZones.Of`), NOT merely `PartDamage` present — the owner adds the component on the first write, so keying on the component would offer no damage rows on a never-wounded unit, which is exactly the unit whose start state is being authored (a deviation from the request's "Has = PartDamage present"; the level reads 0 until the component exists). **New generic seams on `FormField`** (minimal): `SubIndex` (carried into `EntityAttributeChange.SubIndex1` by `ChangeFor`), `LabelFor` (the shown label from the entity; the declaration `Label` stays the key and the label column's width), and `ChangeFor` writes an Int32 *switch* attribute as 1 / 0 instead of a Bool. Rails `TheUnitFormDrawsTests.U24_S5_Damage_…` (part rows read the levels; a commit writes 85 with the right sub-index) and `…_MobilityKill_IsAToggleWrittenAsOneOrZero` (both red-proved).

⭐ **CE-6687 *(ui, `2026-12-28`)* — the Character rows show from placement.** SUPERSEDES *a row is offered only where the component is*: a row is offered to any unit with the component **or a `BehaviorState`** (the Brain tab's test), shows the effective value (the default) with no type mark, and the first write ADDS the component on its owner — now in the binary handlers themselves (`FormAttributes.WriteProficiency` / `WriteTemperament` over `Ensure`), not only in the Brain tab's `AddComponent`. Rails `TheUnitFormDrawsTests.CE6687_…`, `TheFourRoutingTablesAgreeTests.CE6687_…` (both red-proved).

### 4.3 ⭐ AS-BUILT — S4, the ui half: the Point on the map *(ui, `2026-11-07`, U-25)*

| piece | as built | ⏳ not yet |
|---|---|---|
| the gallery | `PlacementToolRegistry.Graphics` lists **Point** (8816, the point tool); `assets/thumbnails/groups.json` puts the point-tool graphics (Point, Deploy Role) under *Areas &amp; routes* (Deploy Role was in *Other* — the gallery had no group for a point graphic) | — |
| on the map | `NamedPointGizmo` (`Hrot.Presentation/ScenarioEditor/Gizmos`): a diamond, the name (cached per change — 0 B steady), a heading tick when ORIENTED (a rotation other than the identity — ⚠ there is no "oriented" flag; the identity reads as "no heading"), and the shared pick box (select / menu) — the `[GizmoProjector]` pattern of `TacticalAreaGizmo`, so every map host draws it | the name and heading in the Details (the Shape form) |
| pickers | ✅ `MapPickBroker.TryConsumeLocationPick` → `SnapToNamedPoint`: a location pick landing on a Point (`IMapPickService.NamedPointAt`, the canvas adapter: the topmost pick under the click, TKB 8816) stores `PointLink(the point's position, RefSpec.ByExact(its GUID))` — the chip's exact form, resolved once (SR-130); elsewhere, coordinates as before. ⭐ In the ONE broker every host's point pickers go through ⇒ all of them offer named points. **The acceptance *"a rule's point picked from LZ Alpha resolves"* is met** (rail `U25_ALocationPickOnANamedPoint_…`) | ✅ **a LIST** (U-25 part 5, below) |

Rails `NamedPointGizmoTests` (both red-proved), `EntityTypeCatalogTests` (the golden gains 8816; the group assertion moved).

⭐ **The Points LIST *(ui, `2026-11-07`, U-25 part 5)*:** every location pick (`ReferenceLeafDrawers.DrawLocationPickButton`, the one button of the `PointLink` and `WorldPoint` leaves) now shows **List…** beside *Pick Map* where the context `CanListEntities`, asking the list for the preset `IMapPickContext.NamedPointsPreset` (`"tkb:8816"`); `EntityListSource.Entries` reads a `tkb:<type>` preset as "only entities of that TKB type" (the rest are layer names, as before), so the list offers only the scenario's named Points. The choice completes as an entity pick for the path; `MapPickBroker.TryConsumeLocationPick` converts it with the SAME `PointOf(networkId)` that `SnapToNamedPoint` now calls — `PointLink(the point's position, RefSpec.ByExact(its GUID))` — so a list choice and a click on the point give an identical link (one conversion; a point with no GUID stores its position only). A choice that is not in the world is not consumed. Rail `NamedPointGizmoTests.U25_ChoosingANamedPointFromTheList_…` (red-proved).

### 4.4 ⭐ AS-BUILT — how an aircraft starts: height and pilot *(tutorial, `2026-12-26`, CE-18066 / CE-18067, found walking T52)*

Mockup: [`img/aircraft-start-rows.svg`](../blueprints/img/aircraft-start-rows.svg) (`scripts/gen-aircraft-start-mockup.py`). Scope: the two new rows; the rest is context, unchanged.

| row (*State*) | shown for | reads / writes |
|---|---|---|
| **Height above ground** (m) | anything that flies (`Locomotions.IsAircraft`; ⭐ CE-18082 `2026-12-27` and a bird, `AnimalSpeciesOf.IsBird`) | the unit's Z over the ground under it; writes `PositionZ` alone |
| **Pilot**: Rookie · Veteran · Ace | a fighter (`Fighters.Is`: fixed wing with an air-to-air mount) | attribute 515 `AirCombat.Skill` → `AirCombatState.Skill` (AC-12); a fighter that has never fought gets the state first, in the same undo step |

⚠ **Q6 below and D16 (`DESIGN_Editing_UX.md` §4.3, approved) read as if they disagreed; they do not.** Q6 refuses a row for the engine's *airborne flag* and it still has none. D16 asked for *"altitude + speed in the Unit form"* and the altitude was never built: every jet of every scenario made in the editor started 300 m up. **Speed** is still not a row: a placed plane starts at its type's cruise.

A pilot's skill is not the man's *Skill* slider (`Proficiency`, §3a): an aircraft type has no crew entity, and AC-12 keeps three named levels. Rails `AircraftStartTests`, `TheFourRoutingTablesAgreeTests`.

## 5. Questions — ✅ all nine APPROVED (R-4137, user `2026-11-06`: *"Approved."*)

| # | question | lean | rejected |
|---|---|---|---|
| **Q1** | one rule for every start state | **the five-step rule of §2.1** (saved · start in it · at once while paused · a request at run time · the brain may change it), as set for posture | a "start" copy of each component: two records of one state |
| **Q2** | carry mode and assistant | **save them** (S1) | keep them unsaved: a carried casualty reloads seated |
| **Q3** | weapon posture and held item | **save them**; aimed at a point or a unit | leave to behaviours: an idle unit could never start aimed or holding binoculars |
| **Q4** | "knows about" | **a Unit form row through the existing `SeedTargetCommand`, applied on every brain node** (as built, CE-6675 `2026-12-27`: a person's seed scores `KnowledgeOrders.LastingSeedScore` = 500, about 83 min of memory; the earlier default 1 was forgotten after 5 s) | a TargetMemory editor: its scores and freshness are engine detail |
| **Q4a** ✅ R-4157 | where the CURRENT knowledge is shown | ✏ **user: on the Brain tab, on the brain's node only** — *"monitoring only, kind of debug info, it is not even the 'public' report from subordinate"*; other nodes say where it is | read it on demand from the brain's node (backend's lean): a remote read for debug info |
| **Q5** | the named point | **a new map-graphic type *Point* (name, position, optional heading), referenced through the existing `PointLink` entity form** | a point list in the scenario header: not on the map, not pickable |
| **Q6** | alerted, airborne, single stones | **no rows**: alerted is a task's lease, airborne comes from placement height, stones come from a Stone Source | rows for each: state the engine owns elsewhere |
| **Q8** | who may tune a unit's character | **any station whose seat and level allow it** — the Character settings become attribute writes applied on the brain's node. ⚠ This **narrows R-1036's "settings are LOCAL there"**: the debugging half of the Brain tab (running behaviours, variables) stays full only on the brain's node, as R-1036 says; the Character settings travel | keep R-1036 as is: an instructor cannot make a unit braver or worse unless his station happens to run that brain |
| **Q9** | skill for a whole unit | **yes, through the existing `Unit` layer**: Skill set on a platoon reaches every man under it unless a man has his own; temperament stays per man (its type spread already varies the men) | a unit layer for temperament too: not asked, and the spread already does it |
| **Q7** | where these rows live | **the Unit form** (the person's view: where he is, what he carries, how he holds it) **and Crew & cargo** (the vehicle's view of the same seats) | a separate "Start state" tab: the same fields in two places |
