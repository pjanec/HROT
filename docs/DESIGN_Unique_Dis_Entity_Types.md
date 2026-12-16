<!--STATUS
state: LIVE
updated: 2026-12-16
build-state: DESIGN — awaiting the user's approval of §3 (the numbering) and §4 (the one file); nothing built
current-answer: §8 (round 2, 2026-12-16) supersedes §2's "Extra only" and §5's "template wins"; §4 the one file stands
stale-below: §2 'Rejected: SISO' and §3 (Extra-only numbering) and §5 (template DIS overrides the scenario) — overturned by the user in §8
known-rot: none
related-designs:
  - docs/DESIGN_Orders_Params_Entity_Classes.md — owns rule K1 (an entity's class = the most specific DIS mask in EntityClassTable) and K2 (units' Kind 11 layout); this design must not collide with either
  - docs/DESIGN_Add_Entity_Picker.md — the picker types whose DIS this renumbers; owns the BuiltInGolden that prints each type's DIS
  - docs/DESIGN_Vehicle_Breaching.md — owns the 1.1.*.9.1 bulldozer row a renumber must not land on
  - docs/blueprints/batches/NOTE_Ui_To_UnrealIg_Traffic_Dis_Types.md — the traffic DIS (SISO-REF-010 subcategories; specific / extra 0) the Unreal kit table reads
-->
# Every entity type has its own DIS entity type (CE-6557, R-1067)

🔒 **User, `2026-12-16`:** *"We can not duplicate DIS entity types for different look of entitied, EVER. They need to differ in something, like Extra DIS entity type component etc. This is a serios issue."* ·
*"the HROT specific DIS entity types (or their parts) constants must be centrailized in one file. Those that are used to branch logic, like the MG vs other weapon"*

## 1. INVENTORY *(measured `2026-12-16`)*

⚠ **Graph not used:** `scripts/cbm.sh` indexed for 5+ min and never finished (0 projects). Everything below is grep (an `Explore` sweep, 81 searches) — coverage NOT checked.

| what | measured |
|---|---|
| duplicates | **74 picker types share 9 DIS values** (`OfferedBehaviours.golden.txt`; 20 on `3.1.0.1.0.0.0`, 16 civilians on `3.1.0.2.0.0.0`, 12 on `3.1.225.1.0.0.0`, the HMMWVs, technicals, targets …) — the munitions / non-picker types not yet counted (the §7 rail counts every built-in type) |
| where DIS is DEFINED | 8 catalogues, ~120 `new DISEntityType{…}` literals: `NedTkbCatalog.cs`, `UrbanCombatTkbCatalog.cs`, `CivilianTkbCatalog.cs:90,136`, `AnimalTkbCatalog.cs:30-74`, `FunTkbCatalog.cs:60`, `MunitionTkbCatalog.cs:280-490`, `UnitDis.cs:44`, `NedTkbBuilder.cs:74-98`. No data files |
| who finds a TYPE from a DIS | ⭐ **nobody in production** — the wire carries `TkbType` beside `DisTypeStruct` (`GenericDescriptors.cs:110,116`), every receiver picks the template by TKB id (`NetworkSpawningSystem.cs:128`). Unreal: TypeId first, DIS prefix second (`HrotDpsWorld.cpp:1604-1610`) |
| who matches DIS by PATTERN | `EntityClassTable` (most specific wins, `:116-122`); `bodies.json` (`BodyZones.cs:259`); `contact-breach.json` (`ContactBreach.cs:83`); the Unreal kit prefixes (`HrotDpsWorld.cpp:2357-2374`) |
| who BRANCHES on a DIS number | 17 production sites (§4 table) + 8 scattered constant groups |
| stored DIS | 30 of 599 `scenario.json` store `"DisEntityType"` (240 entities); **the stored value wins on load** (`DisEntityTypeTranslator.cs:62-80`; `CreateEntityRequestSystem.cs:231` re-stamps only UNITS, CE-2139) |

## 2. Decision

**Decision:** every built-in TKB type gets a DIS no other type has, by setting **Extra**: kind · domain · country · category · subcategory · specific stay as they are, and the types that share them today are numbered in Extra (the lowest TKB id keeps 0). A rail fails the build when two built-in types share a DIS. Every HROT-specific DIS value code branches on moves into ONE file (§4). On load, any entity with a TKB template takes the template's DIS (§5) — CE-2139's unit rule, widened.

**Rejected:**
- SISO-aligned subcategory / specific per type — collides with HROT-local rows (`1.1.*.9.1-3`, `1.1.*.50.1-10`, `1.1.*.7.1`, `1.2.*.1.200`, `1.2.*.20.99`) and the Unreal jammer prefix `1.1.225.6.9`; the SISO tables are not in the repo. A later step per type when an external peer needs a real code.
- A new HROT "variant" component beside DIS — an external DIS peer or IG still sees duplicates; the user named DIS itself.
- Rewriting the 30 scenario files only — leaves the stored-DIS-wins rule, so the next renumber breaks them again.

**Design docs checked:** `DESIGN_Orders_Params_Entity_Classes.md` K1/K2 — applies: the class table keys on masks that never name Extra, so Extra numbering changes no class (K1) and units (K2, Kind 11) are already unique per arm/echelon/variant · `NOTE_Ui_To_UnrealIg_Traffic_Dis_Types.md` — applies: traffic keeps "specific and extra 0" for the GENERIC car; the named cars get Extra · `DESIGN_Vehicle_Breaching.md` — does not apply beyond the mask it owns (untouched).

| the decision rests on | code — how it IS | design — how it was MEANT |
|---|---|---|
| no class / pattern table reads Extra | ✅ `EntityClassTable.cs` masks stop at specific (`1.2.*.1.200` the deepest); `bodies.json` same; Unreal prefixes stop at subcategory | ✅ K1 (masks) |
| no production code finds a type by DIS | ✅ `NetworkSpawningSystem.cs:128`, ingress `:217` by TKB id | ⛔ searched, none found |
| Unreal still picks the right kit | ✅ TypeId first (`HrotDpsWorld.cpp:1606`), prefix ≤ subcategory | ✅ the traffic NOTE |
| template DIS winning on load loses nothing a person set | ⛔ **assumed** — no editor control sets a per-instance DIS that I found; §7 step 1 measures it before the rule changes | ✅ CE-2139 made the same call for units |

## 3. The numbering *(for approval)*

Rule: within each shared DIS, ascending TKB id → Extra 0, 1, 2 … (generated from the catalogue, then frozen as literals — a new type takes the next free Extra, never renumbers the others).

| shared DIS today | TKB id · name → Extra |
|---|---|
| `3.1.0.1.0.0.0` (20) | 2002 InfantrySoldier 0 · 2003 Insurgent 1 · 2004 Grenadier 2 · 2005 MortarTeam 3 · 2006 JavelinTeam 4 · 2007 NlawGunner 5 · 2008 UnarmedFighter 6 · 2009 AssaultRifleman 7 · 2010 MiddleEastFighter 8 · 2011 MiddleEastFighterRpg 9 · 2012 MiddleEastMachineGunner 10 · 2013 Archer 11 · 2014 Crossbowman 12 · 2016 Native American warrior 13 · 2017 TraineeBody 14 · 2019 AfghanFighter 15 · 2020 AfghanFighterRpg 16 · 2021 AfghanMachineGunner 17 · 2022 FlamethrowerSoldier 18 · 2028 InfantryMachineGunner 19 |
| `3.1.0.2.0.0.0` (16) | 1101 … 1116, the civilians in id order → 0 … 15 |
| `3.1.225.1.0.0.0` (12) | 200 Rifleman 0 · 201 Officer 1 · 202 Rifleman (Stinger) 2 · 204 Paratrooper 3 · 205 SF operator 4 · 206 Pilot 5 · 207 Automatic rifleman (M249) 6 · 209 Sniper (M24) 7 · 210 Marksman (M110) 8 · 212 Rifleman (anti-drone shotgun) 9 · 214 Hunter (12-gauge) 10 · 215 Observer (thermal sight) 11 |
| `1.1.0.6.0.0.0` (6) | 104 Technical (HMG) 0 · 105 (ATGM) 1 · 106 Pickup (Toyota) 2 · 108 (DShK) 3 · 109 (minigun) 4 · 110 (ZU-23-2) 5 |
| `5.0.0.0.0.0.0` (6) | 2015 ArcheryTarget 0 · 2023 RoundTenRing 1 · 2024 FullSilhouette 2 · 2025 HalfSilhouette 3 · 2026 HeadTarget 4 · 2027 NoShootSilhouette 5 |
| `1.1.225.6.0.0.0` (6) | 102 HMMWV (M2, crewed) 0 · 111 (M2, no crew) 1 · 120 (observer) 2 · 121 (RWS) 3 · 122 (cabin) 4 · 123 (cabin, RWS) 5 |
| `3.1.222.1.0.0.0` (4) | 203 Rifleman (Igla) 0 · 208 Machine gunner (PKM) 1 · 211 Marksman (SVD) 2 · 213 Rifleman (anti-drone shotgun, red) 3 |
| `3.1.0.3.0.0.0` (3) | 1201 SecurityShield 0 · 1202 SecurityBaton 1 · 1203 SecurityLauncher 2 |
| `1.2.225.21.0.0.0` (2) | 400 UH-60A 0 · 404 UH-60A (doors off) 1 |

⚠ The groups NOT in the picker (munitions, weapon systems, macros) are numbered by the same rule once the rail lists them.

## 4. The one file *(for approval)*

`FDP/Engine/Fdp.Core/DisCodes.cs` — beside `DISEntityType` and `DisTypeMask`, so both FDP (`Armament`, `Countermeasures`, `DroneBattery`, `AnimalTkbTranslator`, `BodyZones`) and Hrot can name it. Nested static classes per meaning; a part is a `const byte`, a whole type a `static readonly DISEntityType`.

```mermaid
classDiagram
  class DisCodes {
    <<NEW · Fdp.Core — the ONE file>>
  }
  class Kind { <<nested>> Platform=1 · Munition=2 · LifeForm=3 · Expendable=8 · Unit=11 }
  class LifeFormCategory { <<nested>> Infantry=1 · Civilian=2 · SecurityForce=3 · AnimalFirst=200 · AnimalLast=209 }
  class LandCategory { <<nested>> Tank=1 · Afv=2 · ... · WeaponSystem=50 · Car=81 · Bus=82 · Truck=83 }
  class WeaponSystemSub { <<nested>> Hmg=1 · Minigun=2 · Atgm=3 · ... · ExplosiveCharge=10 }
  class EngineerSub { <<nested>> Bulldozer=9.1 · MineClearer=9.2 · BridgeLayer=9.3 · FloatingBridge=7.1 }
  class UnitDis { <<EXISTING · reads DisCodes.Kind.Unit>> }
  class EntityClassTable { <<EXISTING — masks built from DisCodes>> }
  class Catalogues { <<EXISTING · 8 files — literals → DisCodes names>> }
  class Branches { <<EXISTING · 17 sites — numbers → DisCodes names>> }
  class UnrealKitHeader { <<NEW · generated .h from DisCodes>> }
  DisCodes *-- Kind
  DisCodes *-- LifeFormCategory
  DisCodes *-- LandCategory
  DisCodes *-- WeaponSystemSub
  DisCodes *-- EngineerSub
  UnitDis ..> DisCodes
  EntityClassTable ..> DisCodes
  Catalogues ..> DisCodes
  Branches ..> DisCodes
  UnrealKitHeader ..> DisCodes : generated
```

*What the picture shows that the prose hid:* the one file sits in **Fdp.Core**, below both layers — in Hrot.Core it could not serve the five FDP branch sites, and a second copy there is the duplication R-1067 forbids. The Unreal C++ cannot reference C#, so its kit prefixes come from a header GENERATED from the same file (one source).

**The 17 branch sites that move** *(measured; each `number → DisCodes name`)*: `EntityClassShapeLibrary.cs:68` (sub 2 = flock) · `UnitSymbolDeriver.cs:61,91,130-138` · `CommanderFeedSystem.cs:494-499` · `ScenarioOrbatAdapter.cs:324-338` · `MapLayerRegistry.cs:31-45,86-98` · `Armament.cs:179-202` · `Countermeasures.cs:21-45` · `DroneBattery.cs:33` · `AnimalTkbTranslator.cs:115` · `StochasticUnitFill.cs:58` · `StaticObstacleBake.cs:492` · `PersonLook.cs:49` · `EntityBodyLayer3D.cs:2354` · `ParameterResolver.cs:102` · `BodyZones.cs:141` · `ParamFieldNotes.cs:28`. The 8 scattered constant groups (`CivilianTkbCatalog.cs:49,51`, `AnimalTkbCatalog.cs:20`, `FunTkbCatalog.cs:32`, `UnitDis.cs:41`, `MapLayerRegistry.cs:31-40`, `Armament.cs:179,189`, `Countermeasures.cs:21-25`, `EntityClassTable` `CountryTable`) fold into it.

⚠ Found on the way: `EntityClassShapeLibrary.cs:68` tests `Subcategory == 2` for a bird flock but DuckFlock is sub 4 — fixed by naming both in `DisCodes`.

## 5. The load rule — a TKB type's DIS comes from its template

```mermaid
sequenceDiagram
  participant S as scenario.json
  participant T as DisEntityTypeTranslator
  participant X as StagingEntityExtractor
  participant C as CreateEntityRequestSystem
  participant K as TkbDatabase
  S->>T: entity { TkbType 2003, DisEntityType 3.1.0.1.0.0.0 (stale) }
  T->>X: injects the stored DIS
  X->>C: CreateEntityRequest (TkbType, DisType = stored)
  C->>K: template of 2003
  K-->>C: DisType 3.1.0.1.0.0.1
  Note over C: TODAY: only a unit (composite) takes the template's DIS (CE-2139)
  Note over C: NEW: any request with a known template takes the template's DIS
  C-->>C: entity DIS = 3.1.0.1.0.0.1
```

*What the picture shows:* the ONE funnel (`UnitTakesItsTemplatesDisType`, `CreateEntityRequestSystem.cs:716`) already exists for units; widening its condition from "composite" to "has a template" fixes every stored scenario by construction — no file rewrite, and the next renumber cannot strand them. A stored DIS is kept only for an entity with no TKB template.

## 6. Modules — who reads a DIS, and how

```mermaid
graph TD
  DC[DisCodes · Fdp.Core]:::new
  CAT[8 TKB catalogues]
  TKB[TkbDatabase · by TKB id]
  WIRE[EntityMaster: TkbType + DIS]
  NSS[NetworkSpawningSystem · template by TKB id]
  CERS[CreateEntityRequestSystem · template DIS wins]:::changed
  ECT[EntityClassTable · masks ≤ specific]
  BZ[bodies.json / contact-breach.json · masks]
  UE[Unreal kit · TypeId, then prefix ≤ subcategory]
  BR[17 branch sites]:::changed
  DC --> CAT --> TKB
  DC --> ECT
  DC --> BR
  DC -. generated header .-> UE
  TKB --> NSS
  TKB --> CERS
  WIRE --> NSS
  WIRE --> UE
  ECT --> BR
  classDef new fill:#d8f5d0,stroke:#3a3
  classDef changed fill:#fff2c0,stroke:#b80
```

*What the picture shows:* nothing on the left of the TKB reads Extra; every reader of the DIS is a mask (class table, bodies, breach, Unreal prefix) that stops above Extra, or reads the TKB id. So Extra numbering cannot change a class, a body, a kit or a look.

## 7. Work items *(each its own commit; ui, cross-lane edits named)*

| # | item | rail |
|---|---|---|
| 1 | measure: does any editor path set a per-instance DIS? (the ⛔ claim row) — if yes, STOP and ask | — |
| 2 | `DisCodes.cs`; the 17 branch sites + 8 constant groups use it; `EntityClassTable` masks from it | a source scan: no DIS-field comparison against a number literal outside `DisCodes.cs` (production) |
| 3 | the §3 Extra numbers in the catalogues | `NoTwoBuiltInTypesShareADis` over every built-in TKB type (red today: lists the 9+ groups) |
| 4 | the §5 load rule (widen CE-2139) | a scenario storing a stale DIS loads with the template's |
| 5 | goldens: `BuiltInGolden` (185 lines), `OfferedBehaviours.golden.txt`; the 269 scenario `golden.json` hashes re-captured, each diff = DIS only | the regression suite |
| 6 | the Unreal header generated from `DisCodes` (tell unreal-ig: a NOTE) | the header matches the file |

Scenarios to run (R-4277): the scenario regression suite (`scripts/scenario-regression.sh`) — every scenario whose golden moves must differ ONLY in `DisEntityType`.


## 8. Round 2 — the user's corrections and what was measured *(`2026-12-16`)*

🔒 User: *"of course we want "proper" subcategory codes wherever possible … You are also well suited to resolve the collisions with existing HROT-defined categories."* · *"We can not override stuff loaded from scenarios with stuff from TKB. Either we remove the DIS types from scenario or we honor what is written there."*

**SISO source:** SISO-REF-010 **v37** (open-dis `open-dis7-source-generator/xml/SISO/SISO-REF-010.xml`, 27 366 entity rows parsed). Not committed (6.6 MB); the step that uses it generates the constants.

| area | SISO v37 | HROT today | fit |
|---|---|---|---|
| people (kind 3, land) | category = organisation (11 Army · 30 SOF · 50 law enforcement · 101 terrorist · 102 insurgent · 110 paramilitary · 130 civilian · 131-133 EMT / firefighter / press); subcategory = equipment class (5 assault rifle · 15 sniper · 25 shotgun · 35 MG · 45 AT rocket · 65 flamethrower · 75 mortar · 80 handgun · 85 MANPADS · 95 drone gun …); specific = the weapon (enums 474-531); extra = sex / age / ethnicity (enum 477) | category 1 infantry / 2 civilian / 3 security (the PRE-v30 scheme: category 1 + weapon subcategory per country) | ⭐ **the v37 scheme distinguishes almost every HROT person type properly** — the rifleman / sniper / MG / Stinger / shotgun by weapon, SF by category 30, the civilians by category 130 + extra (sex/age) + country (Afghanistan 1) |
| animals | 200-206 mammal … marsupial | 200-209 | ✅ already aligned |
| land vehicles | M1 Abrams `1.1.225.1.1.1`, M2A2 `1.1.225.2.1.1`, HMMWV M998 w/ M2HB `1.1.225.6.1.1.1`, T-72 `1.1.222.1.2.1`, M109 `1.1.225.4.3`, D9R `1.1.225.3.22`, M1 AVLB `1.1.225.3.4.1`, motorcycle `1.1.225.6.25` / category 80 | most at subcategory 0 | ✅ real codes exist for most named vehicles |
| ⛔ collisions | land 50 = **Unmanned**; 42 = fixed gun, 43 = fixed missile launcher; 18 = engineer equipment | **50 = HROT weapon system** (`1.1.*.50.1-10`); bulldozer / mine clearer / bridge layer at `1.1.*.9.1-3` | ⇒ move weapon systems to 42 / 43, the engineer vehicles to their SISO codes; `DisCodes` names them |
| air | UH-60A `1.2.225.21.2.1` | `1.2.225.21` | ✅ |

**Scenario DIS — measured:** the editor's save (`DisEntityTypeTranslator.Extract`, `:31-56`) writes every entity's DIS, falling back to its template's; 30 tracked + 32 `data/` scenarios carry it. Of 513 stored values checked against the template of the entity's own `TkbType`: **479 equal, 0 differ**, 34 belong to types outside the checked list (units / weapon systems). No design record says why it is stored (searched `docs/` + `.dev/` for `DisEntityTypeTranslator` / `"DisEntityType"`). No production path gives an entity a DIS other than its template's: `EntityCreation.Request(disType = 0)`, the composite / preset paths copy the template's (`CreateEntityRequestSystem.cs:445,578`); the only others are the wire copy (`EntityMasterIngressTranslator.cs:263`) and a Player test hook (`PlayerApplication.cs:1791`).

### 8.1 Decided *(user, `2026-12-16`)*

🔒 *"Agreed with your leans, remove DIS from scenarios and write the SISO table, give one TKB type exactly one DIS nad make it a rule that is checked"* (R-1068).

| ⭐ | as built |
|---|---|
| a scenario stores the TKB type only | `DisEntityTypeTranslator` writes nothing and still CLAIMS the retired key (the serializer throws on an unclaimed one), ignoring a stored value — so a pre-R-1068 file loads. The 30 committed scenarios stripped (245 entries; each file parses equal to the original minus the key). Untracked `data/` copies are left: the loader ignores the key |
| one TKB type, exactly one DIS — checked | `NetworkSpawningSystem` (the one funnel every spawned entity passes; a spawn without a template is skipped) stamps the TEMPLATE's DIS always; a command asking for another is logged and counted (`DisMismatches`), never honoured |
| rails | `DisEntityTypeTranslatorTests.R1068_*` (no DIS written · an old file's DIS claimed and ignored · no committed scenario stores one) · `SpawnSystemTests.R1068_ASpawnAskingForAnotherDis_GetsItsTypesDis_AndIsCounted` |
| next | the SISO table (§9) for approval, then the numbering + the rail "no two built-in types share a DIS" |

⛔ §5 (the template overriding a stored value) is SUPERSEDED: nothing is stored to override.
