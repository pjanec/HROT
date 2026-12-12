<!--STATUS
state: LIVE
updated: 2026-11-19 (§7.7 D-11 A — the break waits for his post) · 2026-11-19 (TS-6 CE-3462 D-6 — a cornered low-resolve man surrenders at once) · 2026-11-18
build-state: BUILT 2026-10-24 — TS-A (CE-2269; TS-2 re-based on a TRAINED standard, R-2076, §7.4), TS-B (CE-2270), TS-C (CE-2271, as MODIFIERS — R-2075) and TS-D (CE-2272) (§7); the §6 demos §7.5 (ts-aggression and ts-three-defenders pass; ts-house-defenders waits on BC-5) APPROVED 2026-10-18 (R-2034), TS-6 and TS-8 included; traits MERGED into the existing CombatTemperament the same day (see HISTORY)
current-answer: §1–§3 the diagrams · §4 decisions · §5 slices · §6 demos · ⭐ §7 AS BUILT (where it differs from §4, §7 wins) · ⭐ §7.8 fire is a RATE (CE-2470, supersedes TS-4's per-round near miss and D-1)
stale-below: ⛔ HISTORY — the first draft's NEW `Temperament` component with Aggression and Discipline; do not quote it.
known-rot: ⛔ §4 TS-2's formula pulls toward the population DEFAULT — superseded by a TRAINED standard (§7.4, R-2076). ⛔ §4 TS-6's sensor-change numbers 21 / 22 are TAKEN (CE-2283's ContactInEngagementArea / ContactOutsideSector, 21–24) ⇒ StressBreak / StressRecovered take 25 / 26 (§7.2). ⛔ §4 TS-5's "damping with a neutral of 1.0 leaves today's scores bit-identical" is FALSE for an ordinary consideration — the compensation counts them; ⭐ resolved by MODIFIER considerations (§7.3, R-2075). ⚠ §4 TS-4's "EnemyStrengthRatio > 1.5": the input is a SHARE 0–1, so it reads > 0.6 (§7.1).
known-conflict: none.
related-designs:
  - UX/DESIGN_Initial_State.md — §3a: bravery / obedience / nerve / resolve as Character rows written by attribute
  - docs/blueprints/Architect_Question_96_Movement_Under_Fire.md — ASKED 2026-10-20: the short per-move drop under fire that TS-4 would lengthen and TS-6's break replace
  - docs/blueprints/Architect_Question_89_Suppress_And_Close.md — OWNS the existing `CombatTemperament { RiskAcceptance, Obedience }` (R-269 (backend)), `TemperamentOf`, Willingness and the 0.6 closing threshold; this design ADDS Nerve and Resolve to that component and leaves AQ89's readers unchanged
  - docs/designs/utility-ai/Utility_AI_Design_v1_1.md — OWNS the scorer, inputs and curves; this design adds three inputs and damping considerations to the posture decision, nothing to the scorer
  - docs/DESIGN_Civilians_And_Crowd_Control.md — OWNS the civilians' own temperament (Attitude, RiotAt, PanicAt) and fear / anger; this design is for COMBATANTS only and does not touch civilians
  - docs/designs/group-maneuvers/DESIGN_Building_Clearing.md — CB-28's Resolve (an insurgent's willingness to surrender) lives here; the clearing demos give the defenders temperaments
  - docs/DESIGN_Sensors_And_Doctrine.md — OWNS the SOP and the near-miss / hit sensor edges that feed stress; §7.4's doctrine swap ("aggressive / defensive") stays the coarse, whole-unit lever
  - docs/designs/group-maneuvers/DESIGN_Squad_Tactics.md — OWNS the squad leader (succession) whose presence calms; ROE StayOnTask and the break (TS-6)
  - docs/OVERVIEW_Behaviour_Building_Blocks.md — the machinery map (§3 utility decisions)
  - docs/DESIGN_People_Display.md — §7e U20 DRAWS stress (with the breaking point as a tick) and a civilian's fear on the 3-D card (ui, `CE-1309`); the breaking-point arithmetic moved to `Stresses` (FDP, beside `Stress`) so the card and `StressModel` share one copy
  - docs/designs/group-maneuvers/DESIGN_Defend_And_Attack_Position.md — OWNS a man's ABILITY (CombatProficiency, the tiers, the commander's repertoire); kept apart from this design's will
-->

# Temperament and stress — brave, cautious or cowardly combatants *(behaviors, `2026-10-18`)*

🔒 User, `2026-10-18`: *"Do we have some bravery/catiousness/moral setting for combatants, usually non-military (order driven military
leaving less space for bravery driven autonomous decisions) so they might be taking risks or be cautious or cowardly?"* — then, on the
lean: *"Approved."* (R-2034).

**The decision in one line:** the EXISTING per-man **`CombatTemperament`** (AQ89 (suppress and close), R-269 (backend): `RiskAcceptance`
· `Obedience`) gains two traits, **`Nerve`** and **`Resolve`**; a type may carry defaults and a seeded spread; a live **`Stress`** is
added; the existing posture decision reads them through three new utility inputs that only ever DAMP options (1.0 with no temperament ⇒
every existing behaviour unchanged), plus one **break** when stress beats nerve. **`Obedience`** is how far orders override character: a
regular soldier behaves nearly by the book, an insurgent by temperament.

## 0. INVENTORY *(2026-10-18 — codebase-memory CLI `search_graph` (Morale / Courage / Bravery / Aggress / Caution / Personality / Temperament / Discipline / Resolve / Suppress / Fear / Risk), grep over `FDP/Toolkits`, `Hrot/Engine`, `Hrot.AI.Behaviors`, and the design corpus; `check_index_coverage` not run — CLI only. ⛔ The first pass MISSED `CombatTemperament`; a corpus sweep found it — see HISTORY)*

| need | exists | where | missing |
|---|---|---|---|
| a combatant's temperament | ✅ **`CombatTemperament { RiskAcceptance, Obedience, Set }`** (component id 355) read only through **`TemperamentOf`** (defaults 0.5 / 0.8, `Willingness`, `Willing` at ≥ 0.6); an unset field reads the default by its `Set` bit, never 0 | `FDP/Toolkits/Fdp.Toolkits/Behavior/Components/CombatTemperament.cs`; registered `HrotSharedComponentRegistry.cs:193`; read by `PostureNodes.cs:237` | Nerve, Resolve, type defaults, a spread |
| its scenario form | ✅ `"Temperament": { "riskAcceptance", "obedience" }`, only authored fields written back, extraction-safe | `Hrot/Engine/Hrot.EcsNode/Serializers/CombatTemperamentTranslator.cs`; `scenarios/demos/weapons-and-fires/ua-grenade-or-rifle/scenario.json:88` | `nerve`, `resolve` keys |
| a civilian's temperament | ✅ `Attitude`, `RiotAt`, `PanicAt` per person (params) + live `Fear` / `Anger` | `CivilianBehavior.cs` params; `CivilianState` | — (the precedent: per-person, authored, seeded) |
| the posture decision | ✅ `CombatPostureDecision`: AdvanceAndAttack · TakeCover · Suppress · Flee · HoldProne (WeightedProduct) · Hold (WeightedSum) over Health · Ammo · EnemyStrengthRatio · EQS scores · HaveLiveTarget | `Utility/StarterPack/CombatPostureDecision.cs:41-66` | inputs for temperament and stress |
| a utility input | ✅ `[UtilityInput("Name")] static float F(in UtilityInputCtx)`; ⚠ an UNREGISTERED reader yields raw **0** | `Utility/Inputs/StandardInputs.cs:72`; `UtilityScorer.cs:615` | — ⇒ the new inputs must be registered everywhere the decision runs |
| what stresses a man | ✅ `NearMissEvent` ⇒ `SensorChange.NearMiss`; `SensorChange.Hit`; `SquadMemberDown`; `EnemyStrengthRatio`; ⭐ and an `UnderFire { LastTime }` component the hit model reads — a shooter hit or near-missed within 5 s has his spread doubled (`HitModel.Sigma`, `UnderFireFactor`) | `Perception/Systems/NearMissSensingSystem.cs:15`; `SensorChangedEvent.cs`; `Combat/HitModel.cs` | an ACCUMULATOR — `UnderFire` is a 5 s window, not a level |
| what calms | ✅ the squad leader (`SquadLeadership` designation), cover (EQS cover score), time | `Squad/SquadLeadership.cs` | — |
| a coarse aggressive / defensive lever | ✅ swapping the unit's doctrine (SOP) | Sensors & Doctrine §7.4 | — (stays; this is the per-man layer under it) |
| seeded per-man variation | ✅ `SimRng.FromSim(seed, salt, time)` | `Determinism/SimRng.cs:35`; used by `CivilianBehavior.Routine` | — |
| refusing reactions under orders | ✅ ROE `StayOnTask` refuses every SOP reaction | `SopSlotTests.CE2078_StayOnTask_RefusesEveryReaction` | the break's exception (TS-6) |

## 1. Classes

```mermaid
classDiagram
  direction LR
  class CombatTemperament { <<EXISTING AQ89, + 2 fields + a type layer>> RiskAcceptance · Obedience · Nerve NEW · Resolve NEW · Set (bits 1 2 + 4 8, authored) · TypeRiskAcceptance · TypeObedience · TypeNerve · TypeResolve · TypeSet NEW }
  class TemperamentOf { <<EXISTING, + readers>> RiskAcceptance · Obedience · Willingness (unchanged) · Nerve NEW · Resolve NEW · Effective NEW }
  class CombatTemperamentTranslator { <<EXISTING, + nerve, resolve keys>> }
  class TemperamentDto { <<NEW TKB descriptor, optional on the type>> defaults for unset fields · Spread }
  class Stress { <<NEW component 421, brain node>> Level 0-1 · LastStimulusAt · LastStepAt · Broken · CalmSince }
  class StressModel { <<NEW>> Feels · Add · Step · FriendFell · Reach }
  class StressSystem { <<NEW>> stimuli up, calm down, the break edge }
  class TemperamentInputs { <<NEW UtilityInputs>> AggressionDamp · CautionDamp · StressDamp }
  class CombatPostureDecision { <<existing, + damping considerations>> }
  class SensorChangedEvent { <<existing, + StressBreak 21, StressRecovered 22>> }
  class BreakBehavior { <<NEW library>> Flee · GoToGround · Surrender by Resolve }
  class SurrenderDecision { <<Building Clearing CB-28>> reads Resolve }
  class CivilianState { <<existing, untouched>> civilians keep their own fear }
  CombatTemperamentTranslator ..> CombatTemperament : scenario override
  TemperamentDto ..> CombatTemperament : stamped at creation, only fields the type authors, seeded spread
  TemperamentOf ..> CombatTemperament
  StressSystem --> Stress
  StressSystem ..> StressModel
  StressSystem ..> TemperamentOf : effective Nerve
  StressSystem ..> SensorChangedEvent : NearMiss / Hit / SquadMemberDown in · StressBreak out
  TemperamentInputs ..> TemperamentOf : Effective
  TemperamentInputs ..> Stress
  CombatPostureDecision ..> TemperamentInputs
  SensorChangedEvent ..> BreakBehavior : the SOP row
  SurrenderDecision ..> TemperamentOf : effective Resolve
```
*What the picture shows that prose hid:* there is ONE temperament component and ONE reader — AQ89's — and this design only widens them;
nothing new decides anything on its own except the break, temperament reaches behaviour only through three inputs of the decision that
already chooses postures, and the civilians' model is a separate box that is not touched.

## 2. Sequences

```mermaid
sequenceDiagram
  participant P as perception (near miss, hit, friend down)
  participant S as StressSystem
  participant D as CombatPostureDecision
  participant U as the soldier's CombatPosture
  participant O as SOP
  P->>S: NearMiss / Hit / SquadMemberDown (sensor edges)
  S->>S: Level += stimulus x (1 - effective Nerve x 0.5), then decays toward 0 (faster in cover, near the leader)
  U->>D: score postures
  D->>D: AdvanceAndAttack x CautionDamp · TakeCover / HoldProne / Flee x AggressionDamp · AdvanceAndAttack / Suppress x StressDamp
  D-->>U: the posture (unchanged when he has no CombatTemperament)
  alt Level reaches effective Nerve
    S->>O: SensorChangedEvent StressBreak
    O->>U: Break (pauses the task) — Flee, go to ground, or Surrender if Resolve is low and he is covered
    S->>O: StressRecovered when Level is under 0.6 x Nerve for 10 s
    O->>U: the task resumes
  end
```
*What the picture shows that prose hid:* stress changes WHICH posture wins long before anything breaks — a stressed man stops
advancing and suppressing first; the break is the end of a slope, not a coin flip.

## 3. Modules — who runs it each frame

```mermaid
graph TD
  TKB[TKB type: TemperamentDto, optional] -->|creation, every node| TMP[CombatTemperament, existing component 355]
  SCN[scenario: CombatTemperamentTranslator, existing] --> TMP
  PER[NearMissSensingSystem, ThreatEvaluationSystem, SquadSensing] -->|sensor edges| STR[StressSystem, CGF brain node, after perception]
  STR --> SC[Stress component]
  BT[BrainTickSystem] --> CP[CombatPosture: CombatPostureDecision + TemperamentInputs]
  CP --> SC
  CP --> TMP
  AQ[PostureNodes Suppress-and-close, existing AQ89 reader] --> TMP
  STR -->|StressBreak / StressRecovered| SOP[the SOP: Break row]
  HTTP[GET /entities/id] -.->|reads| SC
  classDef new fill:#ffd,stroke:#aa0
  STR:::new
  SC:::new
```
*Caption:* one new system on the brain node, scheduled after perception so a near miss counts the same frame; the temperament is the
component AQ89 already saves, injects and extracts; `Stress` is brain-local like the civilians' state (visible over HTTP for debugging) —
no new wire in v1.

## 4. Decisions *(✅ approved 2026-10-18, R-2034 — all nine, TS-6 and TS-8 included; TS-1…TS-3 re-expressed on `CombatTemperament` the same day, same behaviour)*

| id | decision | ✅ ruled / ⭐ lean | rejected — one line each |
|---|---|---|---|
| **TS-1** | what temperament is | **four static traits on the existing `CombatTemperament`**: `RiskAcceptance` 0–1 (AQ89's bravery: the risk he takes on his own — high closes and assaults, low holds and peeks; 0.5 is neutral) · `Obedience` 0–1 (AQ89's: how far orders override the rest) · **NEW** `Nerve` 0–1 (how much danger before he goes to ground or breaks) · **NEW** `Resolve` 0–1 (willingness to give up; 1 = fanatic). New `Set` bits `NerveSet = 4`, `ResolveSet = 8`; defaults Nerve 0.5, Resolve 0.5 | one "morale" number: cannot tell a disciplined coward from a reckless volunteer · a second component: two producers for one man's character |
| **TS-2** | obedience | **`TemperamentOf.Effective(trait)` = default + (1 − Obedience) × (value − default)** for RiskAcceptance, Nerve, Resolve — read by the new inputs, the stress and the break. ⛔ **AQ89's `RiskAcceptance` / `Willingness` / `Willing` readers stay RAW and unchanged** — they already apply obedience their own way (Obedience when ordered to assault, else RiskAcceptance), and blending under them would drop an authored 0.8 to 0.56, under the 0.6 threshold (`scenarios/demos/weapons-and-fires/ua-grenade-or-rifle/scenario.json:88`). Type defaults for Obedience: regular soldier 0.8, police 0.8, militia 0.5, insurgent 0.3 | blend inside the AQ89 readers: silently changes the built grenade-or-rifle behaviour · obedience as a separate gate per behaviour: every behaviour would grow its own check |
| **TS-3** | where it lives | the existing component, filled in three layers: an **optional `TemperamentDto` on the TKB type** (defaults per field) + a **seeded spread** per man (`SimRng`, ± `Spread`, default 0.15, from the entity's own seed) stamped only for the fields the type authors (their `Set` bits on) + the **existing per-entity scenario override**, which wins and gains `nerve` / `resolve` keys. ⭐ A type with no `TemperamentDto` stamps nothing ⇒ today's soldiers read exactly today's defaults | per-behaviour params: a man's character is not the behaviour's · no spread: every insurgent a clone · spread on every soldier: would push some past AQ89's 0.6 and change built rails |
| **TS-4** | stress | a live **`Stress`** 0–1 on the brain node: **+** a near miss 0.08 · a hit 0.25 · a friend down within 15 m 0.2 · outnumbered (`EnemyStrengthRatio` > 1.5) 0.02 / s · alone (no friend within 20 m) 0.01 / s — each × (1 − 0.5 × effective Nerve); **−** 0.03 / s, × 2 in cover, × 2 with his squad leader within 20 m | stress from health alone: the decision already reads health |
| **TS-5** | how it shapes behaviour | **three inputs that only DAMP an option**, 1.0 exactly with no `CombatTemperament` ⇒ every existing score unchanged; with `a` = 2 × effective RiskAcceptance − 1 (−1…+1): `CautionDamp` = 1 − 0.5 × max(0, −a) on AdvanceAndAttack · `AggressionDamp` = 1 − 0.5 × max(0, a) on TakeCover / HoldProne / Flee · `StressDamp` = 1 − Stress on AdvanceAndAttack and Suppress. ⭐ Measured: an unregistered input reads 0 (`UtilityScorer.cs:615`) and five of the six options MULTIPLY their considerations ⇒ damping with a neutral of 1.0 is the only shape that leaves today's scores bit-identical; and the default RiskAcceptance 0.5 gives `a` = 0 ⇒ neutral too | boosting inputs: a product cannot boost past 1, and a neutral of 0.5 would rescale every demo |
| **TS-6** | the break | when Stress ≥ effective Nerve ⇒ `SensorChange.StressBreak` ⇒ the SOP's **Break** (pauses the task): Surrender if effective Resolve < 0.3 and he is covered by an enemy (`Covering.By`), else Flee if a retreat point exists, else go to ground (HoldProne, no fire). Recovered when Stress < 0.6 × Nerve for 10 s (`StressRecovered`). ✅ **ROE `StayOnTask` does NOT refuse the break** — men break whatever the order; obedience is what makes it rare ⭐ **AS BUILT `CE-3462` (D-6, user-approved, `2026-11-19`) — CORNERED:** a man with effective Resolve < 0.3 and an enemy rifle on him within **5 m** (`Covering.By(…, CorneredMetres)`) SURRENDERS at once, without waiting for his stress (a room entry is too fast for the near-miss stress — 📐 `ts-house-defenders`' Waverer peaked at 0.11 and was shot). The candidate test reads only him (parallel step); the rifle check runs in the serial apply (`StressModel.GiveUpIfCornered`). Rail `StressSystemTests.CE3462_*` | StayOnTask refuses it: a disciplined unit would never break even at stress 1 — but obedience already raises effective nerve |
| ⭐ **CE-3462** *(`2026-11-18`, behaviors — measured, as built)* | **InertSop has NO break** — it is the explicit none (R-2062), and the break is *"the SOP's Break"*; a man who must break while held on his spot runs his type's default SOP under ROE **StayOnTask** (refuses every reaction BUT the break) | 📐 tried and reverted the same day: letting InertSop men break made every fixed fire source (`ts-fire-discipline`'s gunners, `uf-squad-under-fire`'s hostiles) break within 10 s of being fired back at — even at nerve 1 (stress reaches 1.0; nerve cannot exceed it) — so the militia lost the fire that breaks them. `ts-house-defenders`' three insurgents were the ONLY InertSop men meant to break (the only ones with StayOnTask): re-authored to the default SOP — the Coward now breaks (30.75 s). Rail `StressSystemTests.CE4652_AnInertSop…` stands |
| **TS-7** | who has it | **combatants only** (soldiers, insurgents, police); civilians keep their own model | one model for both: the civilians' fear / anger / attitude is built, approved and tuned |
| **TS-8** | the wire | ✅ **brain-local in v1** for `Stress` (like `CivilianState`), visible over HTTP (`GET /entities/{id}` shows the components on the brain node); `CombatTemperament` stays what AQ89 made it (saved, extraction-safe); ui's G2 mood quantised later if wanted | replicate now: no reader on another node yet · ⭐ **AS-BUILT `2026-11-09` (CE-3420, X-5):** the `Temperament.*` attributes are `BrainLocal: true` in `AttributeVocabulary` — the vocabulary now SAYS this ruling, so `TheDescriptorMapIsWiredTests` no longer asks for a translator |
| **TS-9** | the coarse lever | the doctrine swap (aggressive / defensive SOP, Sensors §7.4) **stays**; temperament is the per-man layer beneath it | replace doctrine: a commander's choice and a man's character are different things |

## 5. Slices *(behaviors ids from `CE-2269`)*

| order | slice | what | needs |
|---|---|---|---|
| 1 | **TS-A** `CE-2269` | widen the existing `CombatTemperament` with `Nerve` / `Resolve` + their `Set` bits; `TemperamentOf.Nerve`, `.Resolve`, `.Effective`; the optional `TemperamentDto` + type defaults (soldier, police, militia, insurgent) + the seeded spread; the translator's `nerve` / `resolve` keys (TS-1…TS-3). ⚠ The component, its reader and the translator are in FDP Toolkits / `Hrot.EcsNode` — a cross-lane edit of AQ89's files, said in the commit and a note to backend. Rails: the formula, the spread is deterministic per entity, an override wins, a type without a dto stamps nothing; ⭐ **every AQ89 rail unchanged** (`CombatTemperamentTests`, `CombatTemperamentTranslatorTests`, `GrenadeOrRifleScenarioTests`) | — |
| 2 | **TS-B** `CE-2270` | `Stress` + `StressSystem` (TS-4); rails: each stimulus, the nerve scaling, the calming by cover and by the leader | TS-A |
| 3 | **TS-C** `CE-2271` | the three inputs + the damping considerations on `CombatPostureDecision` (TS-5); ⭐ **the neutral rail: with no `CombatTemperament` every option's score is bit-identical to today** (and every posture rail / golden unchanged) | TS-B |
| 4 | **TS-D** `CE-2272` | the break: the two sensor changes, the SOP row, `BreakBehavior`, recovery (TS-6); demos §6 | TS-C |
| — | CB-28 `CE-2267` | the insurgent's `SurrenderDecision` reads effective Resolve | TS-A |

## 6. Demos *(each with an HTTP live check and an in-process twin)*

| demo | cast | must end with |
|---|---|---|
| `ts-fire-discipline` | two fire teams of 4 under the same suppressive fire from a machine gun 150 m off: regulars (Obedience 0.8) and militia (Obedience 0.3, Nerve 0.3) | the regulars keep suppressing (posture trace); at least half the militia go to ground or flee (`StressBreak`); no regular breaks |
| `ts-aggression` | two identical riflemen vs one enemy, one RiskAcceptance 0.9, one 0.1 (Obedience 0.3, so character shows) | the bold one advances and assaults; the cautious one takes cover and suppresses — the same scores otherwise (utility trace) |
| `ts-house-defenders` | the CQB house (Building Clearing §8) with three insurgents: a fanatic (Resolve 1, Nerve 0.9), a coward (Nerve 0.1), a waverer (Resolve 0.2) | on the stun grenade the coward flees out of the back door; the waverer surrenders when challenged and covered; the fanatic fights from his corner |
| ⭐ `ts-three-defenders` *(added 2026-10-24, §7.5)* | the same three characters on open ground, each under an automatic rifle's over-the-head fire; the coward and the waverer each covered by a rifleman | the coward breaks and runs (no surrender); the waverer breaks and surrenders; the fanatic never breaks and fires back |

## 7. AS BUILT *(2026-10-24 — TS-A `CE-2269`, TS-B `CE-2270`; where this differs from §4, this wins)*

### 7.1 TS-A and TS-B

| | as built | why it differs from §4 |
|---|---|---|
| **the type layer** | `CombatTemperament` gains four `Type*` fields and a `TypeSet` byte (same bits as `Set`); `TemperamentOf`'s readers take **authored › type › default**. `TemperamentOf.StampType` writes only the type fields | ⭐ §4 put the type's values in the authored fields. ⛔ Then a scenario inject (which REPLACES the authored layer, AQ89) wiped them, and a save wrote them into the file. Two layers in two fields is `CombatProficiency`'s rule (`CombatProficiency.cs` `TypeDefault`) |
| **`TemperamentDto`** | `Fdp.Toolkit.Tkb.Domain.TemperamentDto`, descriptor `"AI.Temperament"`: `float?` per trait + `Spread` (0.15); presets `RegularSoldier` / `Police` (0.8) · `Militia` (0.5) · `Insurgent` (0.3). Stamped by `BehaviorTkbTranslator` on every node at creation | ⭐ only `Insurgent` (2003) carries one (`UrbanCombatTkbCatalog`) — the soldier and police defaults ARE today's 0.8, so they need none (TS-3: no spread on soldiers) |
| **the spread** | `SimRng.FromSim(entity.Index, salt + trait, 0)` — the same man the same value every run | ⚠ the entity INDEX, as every other per-man draw here (`FirePacing`, `Restless`): two nodes with different indices draw differently — harmless while temperament is read only on the brain node |
| **the scenario** | `"Temperament": { …, "nerve", "resolve" }`; an inject replaces only the authored layer, the type fields survive; the type's values are never extracted | — |
| **`Stress`** | component `421`, NoScenario, brain-local; `StressSystem` in `CgfLogicPack` after `GrenadeDangerSystem`, before the cognitive runtime; `StressModel` holds every rule | — |
| **the edges** | read with `ReadEvents` — LAST frame's edges (a frame later than §3 says) | the bus is double-buffered; a frame is immaterial to a level that calms at 0.03 / s |
| **friend down** | `SquadMemberDown` on the commander ⇒ every roster member in the fight within 15 m of the fallen man | ⚠ that edge fires for an INCAPACITATED man only (`SquadSensing.MemberDown`); a man killed outright raises no stress. Left so: one producer per fact (R-195) — widen the edge if it matters live |
| **outnumbered** | `EnemyShare > 0.6` — the same sum the `EnemyStrengthRatio` input reads | ⛔ the input is the enemy's SHARE (0–1), so §4's "> 1.5" can never be met; 0.6 is that ratio (1.5 ÷ 2.5) |
| **in cover** | a cover point within 1.5 m facing his nearest remembered threat — `UnderFire.CoverNear` with a minimum of 0 m (it was fixed at 1 m: somewhere to GO) | — |
| **his leader** | `SquadLeadership.Leader` of his commander, in the fight, within 20 m, not himself | — |
| **who** | `StressModel.Feels`: a brain, health, a stance (a person — a vehicle has none), not a `CivilianState`, `Armament.IsCombatant`, in the fight | TS-7 |

Rails: `CombatTemperamentTests` (CE2269 ×4 + AQ89's unchanged), `CombatProficiencyTests.CE2269_…StampedAtSpawn…`, `CombatTemperamentTranslatorTests.CE2269_…`, `StressSystemTests` (8). Mutants: TS-A 7/7 and TS-B in the report of the commit.

### 7.2 TS-D — the break *(`CE-2272`)*

| | as built | why it differs from §4 |
|---|---|---|
| **the numbers** | `SensorChange.StressBreak` = **25**, `StressRecovered` = **26**, published on the man, once per edge | ⛔ 21–24 belong to `CE-2283` (`ContactInEngagementArea`, `ContactOutsideSector`, `PositionUntenable`, `FiredOnFromStructure`) |
| **who starts it** | ⭐ `StressSystem` itself (`StressModel.Judge` → `StartBreak`), as a REACTION at the new **`ReactionUrgency.Break` = 6** — not an SOP row | ⭐ the grenade reflex's precedent (`GrenadeDangerSystem`, AQ102 I): every combatant breaks, with an SOP or without (the police types have none). The edges still reach the bus, so an SOP, an HSM or a blueprint may react to them too |
| **StayOnTask** | `BehaviorIngressSystem.AdmitsWithReactions` refuses every reaction under StayOnTask **but a break** | TS-6 as approved |
| **the order of reflexes** | a running grenade reflex is never replaced by a break; the break starts once it ends | the grenade is seconds; the break is minutes |
| **when** | breaks at `max(effective Nerve, 0.05)`; recovers under 0.6 × that for 10 s | ⚠ a man with no nerve at all would break at 0 — the floor means something must have happened first |
| **what he does** | surrenders (the existing `Surrender`, for good) when effective Resolve < 0.3 and a forces rifle covers him (`Covering.By`); else the new **`Break`** behaviour: no aimed fire (an AimAndFire on his weapon channel is ended every tick), runs upright at 4.5 m/s to a retreat point when he has one, then prone; with none, prone where he is; Success when he recovers ⇒ his task resumes | ⚠ `Covering.By` counts FRIEND-force rifles only (CV-13a), so in v1 only a man the blue side covers surrenders this way. A retreat point = a cover point within 30 m facing his nearest remembered threat and ≥ 3 m farther from it than he is (the EQS `FindSafeRetreatPoint` needs a sensor child the posture tree owns — a cover query is synchronous and reuses `UnderFire.CoverNear`) |
| ⚠ **to measure in the demo** | a near miss is one edge PER ROUND: an ordinary soldier (0.06 a round, breaks at 0.5) breaks after ~9 near misses inside a few seconds — machine-gun fire may break regulars, which `ts-fire-discipline` says must not happen | the numbers are §4's; ⛔ not re-tuned before a live measurement |

Rails: `StressSystemTests` — `CE2272_AtHisNerve_HeBreaks_EvenUnderStayOnTask_GoesToGround_AndRecovers` · `…TheBreakAndTheRecovery_AreEdges_OnTheMan` · `…HeBreaksAtHisEffectiveNerve_NeverUnderTheFloor` (3 rows) · `…LowResolve_AndCovered_HeSurrenders_ElseHeBreaks` · `…AWayOut_IsACoverPointFartherFromTheThreat`.

### 7.3 TS-C — a neutral consideration is NOT neutral, so the damping is a MODIFIER *(`CE-2271`, R-2075, built 2026-10-24)*

🔒 User, `2026-10-24`, on the modifier lean: *"Approved"* (R-2075). ⭐ **As built:** `ConsiderationFlags.Modifier` / `.Modify(…)` ([Utility AI §4.3a](designs/utility-ai/Utility_AI_Design_v1_1.md)); `CautionDamp` on AdvanceAndAttack, `AggressionDamp` on TakeCover / HoldProne / Flee, `StressDamp` on AdvanceAndAttack / Suppress, each `Modify(…, 1.0, Linear)`. Rails: `StarterPackIntegrationTests.CE2271_NoTemperamentNoStress_EveryPostureScore_IsBitIdenticalToBefore` (eight situations, bit for bit) · `…ACautiousMan_ABoldMan_AStressedMan_DampOnlyTheirOptions` · `UtilityScorerTests.CE2271_…`. The finding, as it was measured:

#### the finding

📐 `Aggregator.AggregateProduct` (`FDP/Toolkits/Fdp.Toolkits/Utility/Core/Aggregator.cs`) applies Dave Mark's compensation: `final = raw + (1 − raw) × (1 − 1/n) × raw`, with **n = the number of considerations**. ⇒ adding a consideration that reads exactly 1.0 leaves `raw` alone but raises `n`, and so raises the option's score (raw 0.5: n = 3 ⇒ 0.667, n = 4 ⇒ 0.688). The five product options have 3–5 considerations each and TS-5 adds different counts to each ⇒ **every posture choice shifts, with or without a temperament.** The neutral rail §5 promises cannot pass as designed. ⇒ **a question for the user** (the scorer is the Utility AI design's):

| | option | verdict |
|---|---|---|
| ⭐ **lean** | **a MODIFIER consideration**: a consideration flagged as a plain multiplier, applied AFTER the compensated product and NOT counted in `n` (`.Modify(In.StressDamp())` beside `.Consider(…)`) — a modifier reading 1.0 leaves every score bit-identical, which is exactly TS-5's promise | blast radius: the scorer's aggregate, the builder and the decision generator (the flag); no existing decision changes. ⭐ It is also the natural home of every future "only ever damp" input |
| rejected | add the three as ordinary considerations and accept the shift | every posture choice moves, with or without a temperament — TS-5 promised the opposite |
| rejected | fold the damping into an existing input (a temperament-aware `EnemyStrengthRatio`) | couples two meanings in one input and hides the damping from the utility trace |

What would change the lean: the Utility AI design ruling that compensation must count every factor.

### 7.4 TS-2 — discipline pulls toward a TRAINED standard *(✅ approved and built 2026-10-24, R-2076; measured live, `ts-fire-discipline`)*

🔒 User, `2026-10-24`, on the trained-standard lean: *"Lean approved"* (R-2076). ⭐ **As built:** `TemperamentOf.Effective` = `trained + (1 − Obedience) × (value − trained)` with `TemperamentOf.TrainedNerve` 0.75 · `TrainedResolve` 0.6 · `TrainedRiskAcceptance` = `DefaultRiskAcceptance` 0.5 (so TS-5's damping stays neutral). The RAW defaults (`DefaultNerve` / `DefaultResolve` 0.5) are unchanged — the average man; what changed is what discipline holds him to. ⇒ the default man (obedience 0.8) breaks at **0.70**, not 0.50; every reader (`StressModel`, `Stresses.BreakLevel` — the ui card's tick — the damping inputs) goes through `Effective`, so one change moves them all. The question as it was asked:

📐 Two fire teams of four under the SAME fire (one automatic rifle each, 120 m off, a round every 1.3 s passing 4 m over their heads —
near misses only): the regulars (the default temperament: obedience 0.8, nerve 0.5) broke at **25 s**, the militia (obedience 0.3,
nerve 0.3) at **22 s** — all eight. §6 asks for *"no regular breaks; at least half the militia do"*.

⭐ The cause is TS-2 as approved: `Effective = default + (1 − Obedience) × (value − default)` pulls every trait toward the POPULATION
default, so a disciplined man's nerve is the average man's (0.5) whatever his own — and the militia's 0.3 becomes 0.36. Break levels
0.50 vs 0.36, a stimulus's reach 0.75 vs 0.82 ⇒ under any fire that breaks the militia the regulars follow seconds later.

| | option | verdict |
|---|---|---|
| ⭐ **lean** | **discipline pulls toward a TRAINED norm per trait** — `Effective = norm + (1 − Obedience) × (value − norm)` with norms **Nerve 0.75 · Resolve 0.6 · RiskAcceptance 0.5** (the last as today, so TS-5's damping stays neutral) | regulars break at ~0.70 (reach 0.65), the militia at ~0.44 (reach 0.78) — about twice the fire; the coward stays a coward without discipline; a disciplined man is steadier than an average one, which is what drill is for |
| rejected | give the soldier TYPES a high nerve (`TemperamentDto`) | TS-2 pulls it straight back: nerve 0.8 at obedience 0.8 is 0.56 |
| rejected | tune the stimuli down | it slows everyone equally; the gap between regulars and militia stays a few seconds |

What would change the lean: a ruling that obedience is only about ORDERS and steadiness is a separate trained trait (then a fifth trait,
`Training`, would carry it). Blast radius: TS-2's formula and its rails; the stress rails' reach (0.75 ⇒ 0.65 for the default man); nobody
breaks sooner than today.

### 7.5 The demos *(`CE-2272`, 2026-10-24; scenarios from `scripts/gen-ts-scenarios.py`, checks `scripts/utility-demo-check.py --launch <id>`, twins `TemperamentScenarioTests`)*

| demo | live | twin | as built — where it differs from §6 |
|---|---|---|---|
| `ts-aggression` | ✅ PASS — Bold AdvanceAndAttack 96 %, ends 4.7 m from his enemy; Cautious Suppress 94 %, ends 88.6 m off | ✅ `CE2271_TsAggression_…` (4.6 m / 90.4 m) | two MIRRORED duels 300 m apart, not one shared enemy — ⛔ a shared enemy draws one man's fire onto the other |
| ⭐ `ts-three-defenders` *(⭐ `2026-12-12` CE-2536, R-2155: the Fanatic now posted AT his car — at (520, 300) in front of it he broke at ~40 s under the CE-2470 rate model, never in cover, out of ammo at 23 s)* | ✅ PASS — the Coward breaks at 2.4 s and runs (Break, no surrender); the Waverer breaks at 4.5 s and surrenders; the Fanatic peaks at 0.32 (broke then at 0.78; 0.86 since R-2076) and fires back | ✅ `CE2272_TsThreeDefenders_…` (Fanatic 0.32, never broke) | ⭐ NEW: `ts-house-defenders`' three characters on open ground. Obedience AUTHORED 0.3 (no type spread) so each threshold is the arithmetic. 📐 the covering rifleman must be POSTED watching his man — an InertSop rifleman never raises his rifle, and `Covering.By` then finds nobody. 📐 the columns sit at x 270 / 340 (the Coward, the Waverer) and 520 (the Fanatic): at x 200 the Fanatic got NO near miss in 40 rounds (his gunner 1.2 m higher; the ground takes the rounds); 100 m from the Coward's rifleman, that rifleman turned on the Fanatic once the Coward was down and he broke (0.85) — he now stands beyond the 150 m sight |
| `ts-fire-discipline` | ⭐ **AS NOW (`2026-11-18`, D-1 — user: keep the model, change the fire)**: the gunners fire **22 rounds** (was 40), one every 1.3 s — 📐 measured after CE-4652 (one near miss per man per pass; the regulars now fire back): a CENTRE regular rises ~0.021 / s to his 0.70 line (~33 s), the slowest militia man ~0.017 / s to his 0.43 (~25 s), so the fire lasts 28.6 s; ✅ 7 / 7 — no regular breaks, the regulars fire back, all four militia break (12–25 s) and recover. ⛔ SUPERSEDED below: the 40-round record (its regulars' 0.51–0.57 peaks were taken with the near-miss double-count and 0 rounds fired back) |
| `ts-fire-discipline` | ⭐ after R-2076: **no regular breaks** (peaks 0.51–0.57 under their 0.70), **all four militia break** (13.8–35.5 s) and every one recovers and is back on his post — ⛔ but the regulars fire **0 rounds back** (every run; cause being measured). ⛔ Before R-2076: every man of both teams broke, regulars at 22–25 s, militia at 22 s (two runs alone); ⚠ a run sharing the CPU with a twin broke nobody (militia peak 0.13) — the near-miss count per man moves with the host's load, cause not measured | — | rounds every 1.3 s from 120 m (inside the 150 m sight), the team 1.5 m apart (all inside the 3 m near-miss band) |
| `ts-house-defenders` | ⛔ FAIL — the Coward breaks; the Fanatic peaks at 0.06, the Waverer at 0.00 in 240 s | — | the pressure is the clearing, and the clearing stalls at the door ([Building Clearing](designs/group-maneuvers/DESIGN_Building_Clearing.md) BC-5 *"half there"*: Blue fired 1 round in 480 s). §6's stun grenade needs a burst to count as a near miss ([AQ101](blueprints/Architect_Question_101_Shelling_Fear_And_Shelled_Areas.md) C, unbuilt). ⇒ `ts-three-defenders` carries the claim until both land |

⭐ **One near miss per man per pass — AS BUILT `2026-12-05` (CE-3548, backend; supersedes CE-4652's mechanism, keeps its goal).** `BallisticsSystem.ReportNearMisses` tests a man against the tick's segment with the projection CLAMPED to it, and each round remembers the men it has already near-missed (`BallisticProjectile.NearMissed`, a ring of 8) ⇒ one report per man per round, at any frame rate. ⛔ CE-4652's unclamped test (report only the tick holding his closest approach) dropped a man whose closest approach lies past the round's LAST segment — a round that lands, or strikes the man beside him, has no next tick — 📐 `archer-ambush`'s patrol then never halted under the arrows (bisected to `ccd1d05cf`). `ts-fire-discipline` PASS with it.

⚠ **The checker's ammo is read on the CGF node** — the brain spends the rounds; 📐 SimHost's stayed full, so an earlier "fired 0" was the checker, not the men.

### 7.6 AQ104 C + F — hold or search, panic flees, the enemy heard behind the wall *(`CE-2376`, behaviors, 2026-10-25 — [AQ104](blueprints/Architect_Question_104_Area_And_Building_Combat.md) C, F ✅ R-2079; build-state: BUILDING)*

🔒 User, `2026-10-25`: *"cautious vs brave … by settings and skills"* · *"if frightened too much/panicking he should also try to flee"* ·
*"stress level might go high if enemy is walking around like behind a wall"*.

| the lean rests on | code — how it IS | design — how it was MEANT |
|---|---|---|
| an Attack order's hunt follows the target wherever memory puts him, whatever the man's character | ✅ `PostureNodes.AdvanceAndAttack` (`hunting` ⇒ `LastKnown`) | ✅ AQ104 C: hold or search by Willingness × tier |
| a defending squad's hunter goes out for every hidden enemy near the house | ✅ `SquadDefendPlay.Hunt` (CE-2359) | ✅ AQ102 H — AQ104 C adds "hold ambushes, search counter-clears" |
| a man with NO `CombatTemperament` must behave exactly as today | ✅ TS-5's neutral rule (§7.3, R-2075) | ✅ R-2034 TS-3: a type without a dto stamps nothing |
| the break runs to a cover point ≤ 30 m that gains ≥ 3 m on the threat, then goes prone | ✅ `StressModel.Retreat`, `BreakBehavior` | ✅ TS-6's Flee arm — AQ104 C: low Resolve flees OUT, away from the enemy |
| ⭐ **live**: a regular under two rifles reaches stress 1.0 in ~10 s and never recovers, even in a house | 📐 `ia-area-defend` probe (AQ104 §7.3): one near miss = 0.06, ~2 a second | ⚠ §7.2's own warning: *"machine-gun fire may break regulars … not re-tuned before a live measurement"* — this is that measurement |

```mermaid
classDiagram
  class Disposition { <<NEW, pure>> Of(man, assault) : Hold / Search / Unset · SearchesAfterQuiet(man, quietSeconds) }
  class StressModel { <<CHANGED>> + HeardCloseUnseen(man) · Step: + the heard-close term · NearMissIn(man): half in cover · Flee(man, out to) }
  class TemperamentOf { <<existing AQ89>> Willing(man, ordered assault) · Effective(trait) }
  class PostureNodes { <<CHANGED>> AdvanceAndAttack: a HOLDING hunter does not chase an unseen target }
  class SquadDefendPlay { <<CHANGED>> Hunt: only a SEARCHING man is sent }
  class StressSystem { <<CHANGED>> the near miss through NearMissIn }
  class BreakBehavior { <<existing>> runs to the point it is given }
  Disposition --> TemperamentOf
  Disposition --> StressModel : nervous ⇒ hold
  PostureNodes --> Disposition
  SquadDefendPlay --> Disposition
  StressSystem --> StressModel
  StressModel --> BreakBehavior : a far point when he flees
```
*What the picture shows that prose hid:* disposition is ONE reader both hunts ask — no behaviour gains its own bravery rule; and a man with
no temperament reads `Unset`, so both hunts run as today.

```mermaid
sequenceDiagram
  participant H as a hunt (attack order / the defenders' hunter)
  participant D as Disposition
  participant S as StressModel
  H->>D: Of(man, assault)
  D->>D: no CombatTemperament ⇒ Unset (as today)
  D->>S: nervous (above the band) ⇒ Hold
  D->>D: Willing (AQ89, ≥ 0.6) ⇒ Search, else Hold
  D-->>H: Hold ⇒ no chase of an unseen target (a Veteran+ searches after 60 s of quiet)
  Note over S: the break - low Resolve, not covered ⇒ FLEE: a cover point up to 60 m off gaining ≥ 15 m, else the near retreat
```

| id | decision | rejected — one line each |
|---|---|---|
| **DS-1** | **disposition = Willing (AQ89) ⇒ Search, else Hold**; nervous (stress above `NervousFrom`) ⇒ Hold; **no `CombatTemperament` ⇒ Unset = today's behaviour** (TS-5's neutral rule); a Veteran+ holding man searches after **60 s** with no fresh sighting | Hold for every default soldier: would switch off AQ102 H's hunter for every authored scenario |
| **DS-2** | the two readers: an **attack-order hunt** (assault = the order's) does not move toward a target it cannot see while Hold — he keeps his place and fights what shows; the **defenders' hunter** (CE-2359) is picked only among men not Hold | a new posture option: the decision is not where character lives (TS-5 damps, it does not choose) |
| **DS-3** | **panic flees** (AQ104 C): at the break, effective Resolve < **0.4** and not surrendering ⇒ the retreat is a cover point within **60 m** gaining **≥ 15 m** on the threat (out of the house / area), else the near one | a new flee behaviour: `Break` already runs to the point it is given |
| **DF-1** | **heard close, unseen** (AQ104 F): a memory slot heard (Acoustic) in the last **3 s** within **10 m**, anonymous or not in sight now, not neutral, ⭐ **and not weapon fire** (CE-4666, `2026-11-18`: a shot is heard FROM the last opening on its way — AQ106 F — so a rifle 189 m off was remembered at the house's window 7 m away and broke every defender of pc-defend-house; small arms, heavy weapons and explosions have their own stimuli) ⇒ **+0.03 / s × (1 − effective Nerve), and NO calming while he is heard** ⚠ *(the calming clause is a build deviation: the approved rise alone never beats the 0.03 / s calm — measured on the rail — so it would only slow the calming)* | a separate fear model: Stress is the one model (R-2034) |
| **DF-2** | ⭐ **measured re-tune — a near miss IN COVER counts half** (TS-4's 0.08 → 0.04 there): with cover's doubled calming a regular behind a wall under two rifles holds (≈ 0.06 / s in, 0.06 / s out) instead of breaking in ~10 s; in the open he still breaks | leaving TS-4 as is: every defender in a house breaks under any sustained fire (the live probe) · capping stress per second: hides how many rounds came |

### 7.6 A shell burst is a stress input *(`CE-4584`, showcase-brains, built 2026-11-14 — AQ101 §R C, R-4227)*

⭐ **A burst is FIRE to every person within 2 × its warhead's blast injury radius** (`AreaEffectSystem`, before the damage reach): the SAME
near miss a passing round gives — `HitModel.NearMiss`, the ONE helper both callers use (a `NearMissEvent` the brain's
`NearMissSensingSystem` turns into `SensorChange.NearMiss`, here or over DDS on a split cluster, and the `UnderFire` stamp that spoils his
aim). ⇒ the stress model's existing near-miss input (TS-4, 0.08 × (1 − 0.5 × Nerve)) takes it with no new code, as do suppression, the
squad's under-fire sense and a civilian's fear. ⚠ One edge per BURST per person (a round gives one per round). ⛔ The fragment radius is
NOT the ring: 2 × that reaches 40–70 m for a mortar bomb; 2 × the blast injury radius (`Z_injury · W^⅓`) is ~10–15 m. Every person in
the ring, either side (fire is fire); not the man the round struck (that is a hit), not a hull or equipment. Rail
`AreaEffectSystemTests.CE4584_ABurst_IsANearMiss_Within2xItsInjuryRadius_AndFrightensACivilianTheSameWay`.

### 7.7 D-11 A — a man moving to his ordered post breaks only there, or once his move stalls *(CE-4666, user-approved `2026-11-19`; behaviors, BUILT)*

```mermaid
stateDiagram-v2
  [*] --> Calm
  Calm --> HeadingToPost: level at his break line, a superior's CombatPosture move running and carrying him
  HeadingToPost --> Broken: arrived (the move answered) or stalled (under 0.3 m/s)
  Calm --> Broken: level at his break line, no post move
  HeadingToPost --> Calm: level back under the line
  Broken --> [*]
```
*What the picture shows that prose hid:* the break is DEFERRED, never cancelled — his level is untouched, so a man still over his line on
arrival breaks at his post, which is cover.

| piece | as built |
|---|---|
| the deferral | `StressModel.JudgeCompute`: at his line, `HeadingToPost` ⇒ not judged broken. His post = the destination of his move while he runs a SUPERIOR's `CombatPosture` (`OrderedPost` — the squad's post order is `SquadManeuverRunner.Hold`); still getting there = the move `Running` and his speed ≥ `StalledMps` (0.3 m/s). Own components only (the parallel step) |
| the retreat | `StressModel.PostRetreat`, tried before the cover search: a broken man's retreat point is first his ordered post when it is ≥ 3 m away and in cover (`InCover`) |
| ⛔ not | a reaction's or his own SOP's move (only a superior's post order); an assault's `AdvanceTo` (not a post) |
| rail | `StressSystemTests.D11A_AManMovingToHisOrderedPost_BreaksOnlyWhenThereOrStalled` (red-proved) |
| 📌 why | `pc-corridor-fight`: Red's men broke at 11–15 s under fire from 160 m, 4–8 m short of covered posts, and lay in the open grass the whole first minute |

### 7.8 Fire is a RATE, not a count — what breaks a trained soldier *(CE-2470, behaviors, `2026-11-21`; build-state: BUILT)*

🔒 User, `2026-11-21`: *"now the soldiers are pretty easy to break under stress maybe they might need a bit more stress resistance otherwise thouy would not be
able to complete anything"* · *"if every single bullet counts then machine gun burst could break the guy too early - not desired, better critera might be
needed"* · *"pls try to use soe common sense what leads to physical breakage in a battle … soldier are usually trained so they shoudl not break so easily"*.
⛔ **SUPERSEDES** D-1 (`2026-11-18`, *"the stress model stays (R-2076), the fire is what the Judge means"*): that ruling slowed `ts-fire-discipline`'s fire
instead of steadying the men.

**The proven solution** (combat psychology; the suppression / morale split of every serious wargame): incoming fire **suppresses** — a man gets down, aims
worse, fires less (here `UnderFire`'s aim spoil and the short drop under fire, AQ96); what **breaks** a trained man is fire that goes on with no way out,
together with a hit, a friend falling, his leader lost, being alone, outnumbered or flanked. ⭐ Adopted: fire is a **rate while it goes on**, every other
stimulus unchanged. ⛔ Rejected: a per-round stimulus with a lower number (a long burst still breaks; a slow rifle never does) · a per-burst count (needs a
burst detector, and a burst is not what matters — duration is).

| | as built | why |
|---|---|---|
| fire | a round passing him stamps `Stress.LastFireAt`; while one passed within `FireHoldsSeconds` 2 s his stress rises `FirePerSecond` 0.06 / s × his reach, half in cover; the calming runs as before | ⭐ a 30-round burst in one second = one round |
| ⇒ a regular (reach 0.65, breaks at 0.70) | in the open alone ~80 s of unbroken fire; in cover, or with his leader near, **never by fire alone** | the calm (0.03 / s, ×2 cover, ×2 leader) outruns 0.039 / s |
| ⇒ militia (reach 0.78, breaks at 0.435) | in the open ~26 s; in cover / with a leader, not by fire alone | `ts-fire-discipline`: no regular breaks, the militia do |
| unchanged | a hit 0.25 · a friend down 0.2 within 15 m · outnumbered 0.02 / s · alone 0.01 / s · heard close · a shell burst (§7.6) | ⭐ these are what tip a man |

Rails: `StressSystemTests.CE2470_Fire_IsARate_ABurstIsNoMoreThanARound_HalfInCover` (supersedes `CE2376_ANearMissInCover_CountsHalf`), `CE2270_AHit_RaisesHim…`,
`CE2270_TheSystem_ReadsTheEdges…`. Scenarios: `ts-fire-discipline` ✅, `ts-three-defenders` ✅, `ts-aggression` ✅, `ts-house-defenders` ✅ after its check followed D-6: 📐 probed, the Waverer is no longer broken through the walls (per-round fire broke him at 175 s before anyone reached him); the squad reaches his closet and he surrenders CALM at 150 s — CE-3462 D-6 (*"a cornered low-resolve man gives up at once, calm or not"*) ⇒ the row "breaks, then surrenders after the break" became "he gives up".

## ⛔ HISTORY

- **2026-10-18, first draft (SUPERSEDED the same day):** proposed a NEW `Temperament` component with `Nerve · Aggression (−1…+1) ·
  Resolve · Discipline`, a separate `Effective` class, and claimed *"no combatant temperament exists"*. ⛔ Wrong: AQ89's
  `CombatTemperament { RiskAcceptance, Obedience }` was BUILT (R-269 (backend)) and the symbol search missed it; the defend/attack corpus
  sweep found it. Merged: Aggression ⇒ `RiskAcceptance` (a = 2 × RiskAcceptance − 1), Discipline ⇒ `Obedience`, Nerve and Resolve added
  to the existing component; the approved behaviour (TS-1…TS-9) is unchanged.
