<!--STATUS
state: LIVE
updated: 2026-12-16
build-state: BUILT 2026-12-16 (user: "DIS table approved, build") — as-built §10
current-answer: §10 AS-BUILT · §9 the table (approved) · §8.1 no DIS in scenarios, one DIS per type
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

## 3. ⛔ SUPERSEDED by §9 — the first proposal (Extra only)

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

## 9. The SISO table *(for approval — 241 physical types; the 215 non-physical ones keep "no DIS")*

**Source:** SISO-REF-010 v37 (§8). **240 types after the 2011 merge. Validated by script:** every proposed DIS is distinct; every ✅ row's code exists in SISO (people: the v37 life-form enums 472-531, which the entity rows do not list). **157 ✅ SISO · 84 🔧 HROT-local.**

| ⭐ convention | |
|---|---|
| ✅ a proper SISO code wherever SISO has the thing | vehicles, aircraft, most munitions, cultural features, every soldier by organisation + weapon, civilians by sex / age (+ country: Iraq 102 for the Middle-East set, Afghanistan 1) |
| 🔧 HROT-local only where SISO has nothing, and ONLY in a range SISO leaves free at that level | extra ≥ 200 for variants (SISO person extra = 0-190); subcategory / specific ≥ 200 where SISO numbers low; every 🔧 value is a named constant in `DisCodes` |
| ⛔ collisions resolved | HROT land **50 = weapon system** ⇒ SISO 50 is **Unmanned** ⇒ weapon systems → **42** fixed gun / **43** fixed launcher · engineer vehicles `1.1.*.9.1-3` ⇒ their SISO rows (D9R `3.22`, ABV `3.31`, AVLB `3.4.1`) · animals `3.1.*.200-209` per SPECIES ⇒ SISO **200 = mammal, species in the subcategory** (SISO 201 is reptile) · birds `3.2.*.205` ⇒ SISO **200 = bird**, flocks by the SISO flock variant · cultural features domain 0 ⇒ SISO **domain 1** · people category 1/2/3 (pre-v30) ⇒ v37 organisation categories · six munition codes that named ANOTHER round (R-73, R-77, GSh-30, RPG-7, M61, Spike-LR, GBU-12) |
| ⭐ merged `2026-12-16` | 🔒 user: *"if they are identical in TKB, then you can merge. TKB defines if they are really different or not."* — measured descriptor by descriptor: **2011 MiddleEastFighterRpg = 2003 Insurgent** in all 14 descriptors but the name ⇒ 2011 removed (no scenario / macro / recipe used it); **2009 AssaultRifleman ≠ 2002 InfantrySoldier** (weapon suite) ⇒ kept. 240 physical types |
| ✅ the *verify* rows, resolved in the build (`2026-12-16`) | measured against the TKB: Officer = rifle + binoculars ⇒ SISO equipment 150.30 binoculars · Grenadier = + M67 grenades ⇒ SISO 1.20 hand grenade · AssaultRifleman, the warrior (bow + tomahawk), the radar SAM (generic, 4 missiles / 8 km) stay HROT · AH-64 ⇒ the generic SISO AH-64 row (no variant named) · Malyutka ⇒ AT-3 Sagger · vehicle smoke ⇒ SISO M76 · the crate ⇒ boxes |
| ⭐ what the numbers move (build step) | `EntityClassTable` rows (weapon systems, engineer vehicles, animals, birds, people's Infantry / Civilian / SecurityForce masks, minefield / macro), `bodies.json`, `contact-breach.json`, the Unreal kit prefixes (jammer, dragon) and life-form family (category), `Armament` / `AnimalTkbTranslator` / `EntityClassShapeLibrary` branches — every one through `DisCodes` (§4) |

#### People (55)

| TKB | name | today | ⭐ proposed | basis |
|---|---|---|---|---|
| 2017 | TraineeBody | `3.1.0.1.0.0.0` | `3.1.0.10.0.0.0` | ✅ Conventional forces · no weapon (trainee body) |
| 2004 | Grenadier | `3.1.0.1.0.0.0` | `3.1.0.10.1.20.0` | ✅ Conventional forces · weapon non-specific · hand grenade (TKB: rifle + M67 grenades + pistol — measured) |
| 2028 | InfantryMachineGunner | `3.1.0.1.0.0.0` | `3.1.0.10.35.0.0` | ✅ Conventional forces · machine gun |
| 2002 | InfantrySoldier | `3.1.0.1.0.0.0` | `3.1.0.10.5.0.0` | ✅ Conventional forces · assault rifle |
| 2009 | AssaultRifleman | `3.1.0.1.0.0.0` | `3.1.0.10.5.0.200` | 🔧 Conventional forces · assault rifle + extra 200 = assault (TKB: + stun and M67 grenades, no pistol — measured) |
| 2006 | JavelinTeam | `3.1.0.1.0.0.0` | `3.1.0.10.50.60.0` | ✅ Conventional forces · AT missile · FGM-148 Javelin |
| 2007 | NlawGunner | `3.1.0.1.0.0.0` | `3.1.0.10.50.83.0` | ✅ Conventional forces · AT missile · RB-57 NLAW |
| 2022 | FlamethrowerSoldier | `3.1.0.1.0.0.0` | `3.1.0.10.65.0.0` | ✅ Conventional forces · flame thrower |
| 2005 | MortarTeam | `3.1.0.1.0.0.0` | `3.1.0.10.75.0.0` | ✅ Conventional forces · mortar |
| 2008 | UnarmedFighter | `3.1.0.1.0.0.0` | `3.1.0.100.0.0.0` | ✅ Irregular forces · no weapon |
| 2013 | Archer | `3.1.0.1.0.0.0` | `3.1.0.100.1.200.0` | 🔧 Irregular · weapon non-specific · specific 200 = bow (SISO 0-160 used) |
| 2014 | Crossbowman | `3.1.0.1.0.0.0` | `3.1.0.100.1.201.0` | 🔧 Irregular · weapon non-specific · specific 201 = crossbow |
| 2016 | Native American warrior | `3.1.0.1.0.0.0` | `3.1.0.100.1.202.0` | 🔧 Irregular · weapon non-specific · specific 202 = warrior (TKB: bow + tomahawk — measured) |
| 2012 | MiddleEastMachineGunner | `3.1.0.1.0.0.0` | `3.1.0.102.35.140.0` | ✅ Insurgent · machine gun · PK |
| 2003 | Insurgent | `3.1.0.1.0.0.0` | `3.1.0.102.45.110.0` | ✅ Insurgent · AT rocket · RPG-7 |
| 2010 | MiddleEastFighter | `3.1.0.1.0.0.0` | `3.1.0.102.5.112.0` | ✅ Insurgent · assault rifle · AK-47 |
| 1102 | CivilianAdultFemale | `3.1.0.2.0.0.0` | `3.1.0.130.0.0.170` | ✅ Civilian · adult female |
| 1103 | CivilianMinor | `3.1.0.2.0.0.0` | `3.1.0.130.0.0.30` | ✅ Civilian · child (male) — "minor" |
| 1101 | CivilianAdultMale | `3.1.0.2.0.0.0` | `3.1.0.130.0.0.70` | ✅ Civilian · adult male |
| 1104 | CivilianElderly | `3.1.0.2.0.0.0` | `3.1.0.130.0.0.90` | ✅ Civilian · elderly male |
| 1202 | SecurityBaton | `3.1.0.3.0.0.0` | `3.1.0.50.1.0.0` | ✅ Law enforcement · weapon non-specific (baton) |
| 1201 | SecurityShield | `3.1.0.3.0.0.0` | `3.1.0.50.150.0.0` | ✅ Law enforcement · equipment non-specific (shield) |
| 1203 | SecurityLauncher | `3.1.0.3.0.0.0` | `3.1.0.50.30.0.0` | ✅ Law enforcement · grenade launcher (40 mm baton / gas) |
| 2021 | AfghanMachineGunner | `3.1.0.1.0.0.0` | `3.1.1.101.35.140.0` | ✅ Afghanistan · terrorist combatant · PK |
| 2020 | AfghanFighterRpg | `3.1.0.1.0.0.0` | `3.1.1.101.45.110.0` | ✅ Afghanistan · terrorist combatant · RPG-7 |
| 2019 | AfghanFighter | `3.1.0.1.0.0.0` | `3.1.1.101.5.112.0` | ✅ Afghanistan · terrorist combatant · AK-47 |
| 1114 | CivilianAfghanGirl | `3.1.0.2.0.0.0` | `3.1.1.130.0.0.130` | ✅ Afghanistan · civilian · girl |
| 1112 | CivilianAfghanWoman | `3.1.0.2.0.0.0` | `3.1.1.130.0.0.170` | ✅ Afghanistan · civilian · adult female |
| 1116 | CivilianAfghanElderlyWoman | `3.1.0.2.0.0.0` | `3.1.1.130.0.0.190` | ✅ Afghanistan · civilian · elderly woman |
| 1113 | CivilianAfghanBoy | `3.1.0.2.0.0.0` | `3.1.1.130.0.0.30` | ✅ Afghanistan · civilian · boy |
| 1111 | CivilianAfghanMan | `3.1.0.2.0.0.0` | `3.1.1.130.0.0.70` | ✅ Afghanistan · civilian · adult male |
| 1115 | CivilianAfghanElderlyMan | `3.1.0.2.0.0.0` | `3.1.1.130.0.0.90` | ✅ Afghanistan · civilian · elderly man |
| 1108 | CivilianMiddleEastGirl | `3.1.0.2.0.0.0` | `3.1.102.130.0.0.130` | ✅ Iraq · civilian · girl |
| 1106 | CivilianMiddleEastWoman | `3.1.0.2.0.0.0` | `3.1.102.130.0.0.170` | ✅ Iraq · civilian · adult female |
| 1110 | CivilianMiddleEastElderlyWoman | `3.1.0.2.0.0.0` | `3.1.102.130.0.0.190` | ✅ Iraq · civilian · elderly woman |
| 1107 | CivilianMiddleEastBoy | `3.1.0.2.0.0.0` | `3.1.102.130.0.0.30` | ✅ Iraq · civilian · boy |
| 1105 | CivilianMiddleEastMan | `3.1.0.2.0.0.0` | `3.1.102.130.0.0.70` | ✅ Iraq · civilian · adult male |
| 1109 | CivilianMiddleEastElderlyMan | `3.1.0.2.0.0.0` | `3.1.102.130.0.0.90` | ✅ Iraq · civilian · elderly man |
| 211 | Marksman (SVD) | `3.1.222.1.0.0.0` | `3.1.222.11.15.40.0` | ✅ Army · sniper · SVD |
| 213 | Rifleman (anti-drone shotgun, red) | `3.1.222.1.0.0.0` | `3.1.222.11.25.41.0` | ✅ Army · shotgun · Mossberg 590 12 ga (anti-drone, red) |
| 208 | Machine gunner (PKM) | `3.1.222.1.0.0.0` | `3.1.222.11.35.140.0` | ✅ Army · machine gun · PK GPMG |
| 203 | Rifleman (Igla) | `3.1.222.1.0.0.0` | `3.1.222.11.85.22.0` | ✅ Army · MANPADS · 9K38 Igla |
| 209 | Sniper (M24) | `3.1.225.1.0.0.0` | `3.1.225.11.15.37.0` | ✅ Army · sniper · M24 |
| 210 | Marksman (M110) | `3.1.225.1.0.0.0` | `3.1.225.11.15.46.0` | ✅ Army · sniper · M110 SASS |
| 215 | Observer (thermal sight) | `3.1.225.1.0.0.0` | `3.1.225.11.151.0.0` | ✅ Army · sensors (thermal sight) |
| 212 | Rifleman (anti-drone shotgun) | `3.1.225.1.0.0.0` | `3.1.225.11.25.41.0` | ✅ Army · shotgun · Mossberg 590 12 ga (anti-drone) |
| 207 | Automatic rifleman (M249) | `3.1.225.1.0.0.0` | `3.1.225.11.35.20.0` | ✅ Army · machine gun · M249 |
| 200 | Rifleman | `3.1.225.1.0.0.0` | `3.1.225.11.5.42.0` | ✅ Army · assault rifle · Colt M4 |
| 204 | Paratrooper | `3.1.225.1.0.0.0` | `3.1.225.11.5.42.200` | 🔧 Army · assault rifle · M4 + extra 200 = airborne (SISO extra = personal data 0-190; 200+ free) |
| 201 | Officer | `3.1.225.1.0.0.0` | `3.1.225.11.150.30.0` | ✅ Army · equipment non-specific · binoculars (TKB: rifle + binoculars — measured) |
| 202 | Rifleman (Stinger) | `3.1.225.1.0.0.0` | `3.1.225.11.85.2.0` | ✅ Army · MANPADS · FIM-92 Stinger |
| 206 | Pilot | `3.1.225.1.0.0.0` | `3.1.225.13.80.31.0` | ✅ Air Force · handgun · M9 |
| 214 | Hunter (12-gauge) | `3.1.225.1.0.0.0` | `3.1.225.130.25.38.0` | ✅ Civilian · shotgun · Mossberg 500 12 ga (hunter) |
| 205 | SF operator | `3.1.225.1.0.0.0` | `3.1.225.30.5.43.0` | ✅ Special Forces · assault rifle · M4 SOPMOD |

#### Animals (16)

| TKB | name | today | ⭐ proposed | basis |
|---|---|---|---|---|
| 705 | Dog | `3.1.0.203.1.0.0` | `3.1.0.200.10.0.0` | ✅ Mammal · medium dog |
| 716 | HuntingDog | `3.1.0.203.2.0.0` | `3.1.0.200.20.0.0` | ✅ Mammal · large dog (hunting) |
| 706 | Cat | `3.1.0.204.1.0.0` | `3.1.0.200.220.0.0` | 🔧 Mammal · subcategory 220 = cat (SISO 1-200 used) |
| 715 | Rabbit | `3.1.0.209.1.0.0` | `3.1.0.200.221.0.0` | 🔧 Mammal · subcategory 221 = rabbit |
| 701 | Sheep | `3.1.0.201.1.0.0` | `3.1.0.200.40.0.0` | ✅ Mammal · sheep |
| 711 | Goat | `3.1.0.208.1.0.0` | `3.1.0.200.41.0.0` | ✅ Mammal · goat |
| 710 | Pig | `3.1.0.207.1.0.0` | `3.1.0.200.50.0.0` | ✅ Mammal · pig |
| 700 | Cattle | `3.1.0.200.1.0.0` | `3.1.0.200.60.0.0` | ✅ Mammal · cow |
| 702 | HorseHerd | `3.1.0.202.1.0.0` | `3.1.0.200.80.0.0` | ✅ Mammal · horse (herd) |
| 703 | HorseRiding | `3.1.0.202.2.0.0` | `3.1.0.200.90.0.0` | ✅ Mammal · horse with rider |
| 704 | HorseWar | `3.1.0.202.3.0.0` | `3.1.0.200.90.0.200` | 🔧 Mammal · horse with rider + extra 200 = war horse (SISO variants 1-6) |
| 708 | Bird | `3.2.0.205.1.0.0` | `3.2.0.200.0.0.0` | ✅ Bird · other |
| 707 | BirdFlock | `3.2.0.205.2.0.0` | `3.2.0.200.0.0.4` | ✅ Bird · other · irregular flock |
| 713 | Duck | `3.2.0.205.3.0.0` | `3.2.0.200.13.0.0` | ✅ Bird · duck |
| 714 | DuckFlock | `3.2.0.205.4.0.0` | `3.2.0.200.13.0.4` | ✅ Bird · duck · irregular flock |
| 709 | Hen | `3.1.0.206.1.0.0` | `3.2.0.200.22.0.0` | ✅ Bird · chicken (hen) |

#### Land vehicles (35)

| TKB | name | today | ⭐ proposed | basis |
|---|---|---|---|---|
| 2001 | MilitaryAPC | `1.1.0.2.0.0.0` | `1.1.0.2.0.0.0` (unchanged) | ✅ Armored fighting vehicle (generic APC) |
| 106 | Pickup (Toyota) | `1.1.0.6.0.0.0` | `1.1.0.6.4.0.0` | 🔧 Small wheeled · sub 4 · pickup |
| 104 | Technical (HMG) | `1.1.0.6.0.0.0` | `1.1.0.6.4.0.1` | 🔧 Small wheeled · sub 4 Toyota 4x4 class + extra 1 = technical HMG (SISO 1.1.110.6.4 is the Japanese Mega Cruiser — country 0 keeps it generic) |
| 105 | Technical (ATGM) | `1.1.0.6.0.0.0` | `1.1.0.6.4.0.2` | 🔧 … technical ATGM |
| 108 | Technical (DShK) | `1.1.0.6.0.0.0` | `1.1.0.6.4.0.3` | 🔧 … technical DShK |
| 109 | Technical (minigun) | `1.1.0.6.0.0.0` | `1.1.0.6.4.0.4` | 🔧 … technical minigun |
| 110 | Technical (ZU-23-2) | `1.1.0.6.0.0.0` | `1.1.0.6.4.0.5` | 🔧 … technical ZU-23-2 |
| 115 | Motorcycle | `1.1.0.80.1.0.0` | `1.1.0.80.0.0.0` | ✅ Motorcycle |
| 8806 | Car | `1.1.0.81.0.0.0` | `1.1.0.81.0.0.0` (unchanged) | ✅ Car |
| 8851 | SUMO car | `1.1.0.81.0.0.0` | `1.1.0.81.0.0.200` | 🔧 Car + extra 200 = SUMO traffic car |
| 1002 | CivilianCar | `1.1.0.81.10.0.0` | `1.1.0.81.10.0.0` (unchanged) | ✅ Car (sub 10 — as the traffic NOTE) |
| 1056 | Suv | `1.1.0.81.113.0.0` | `1.1.0.81.113.0.0` (unchanged) | ✅ Car · SUV |
| 1054 | Sedan | `1.1.0.81.43.0.0` | `1.1.0.81.43.0.0` (unchanged) | ✅ Car · sedan |
| 1050 | Hatchback | `1.1.0.81.52.0.0` | `1.1.0.81.52.0.0` (unchanged) | ✅ Car · hatchback |
| 1055 | Estate | `1.1.0.81.63.0.0` | `1.1.0.81.63.0.0` (unchanged) | ✅ Car · estate |
| 1052 | CityBus | `1.1.0.82.1.0.0` | `1.1.0.82.1.0.0` (unchanged) | ✅ Bus · commuter |
| 1053 | BoxTruck | `1.1.0.83.101.0.0` | `1.1.0.83.101.0.0` (unchanged) | ✅ Delivery truck, box |
| 1051 | DeliveryVan | `1.1.0.83.74.0.0` | `1.1.0.83.74.0.0` (unchanged) | ✅ Van, delivery |
| 103 | T-72 | `1.1.222.1.0.0.0` | `1.1.222.1.2.1.0` | ✅ T-72 |
| 114 | Radar SAM vehicle | `1.1.222.28.1.0.0` | `1.1.222.28.200.0.0` | 🔧 Air defence equipment · 200 = radar SAM vehicle (generic: 4 missiles, 8 km — no named SISO system) |
| 100 | M1 Abrams | `1.1.225.1.0.0.0` | `1.1.225.1.1.3.0` | ✅ M1A2 |
| 117 | M67 flame tank | `1.1.225.1.20.0.0` | `1.1.225.1.1.3.200` | 🔧 M1A2 hull + extra 200 = M67-style flame tank (no SISO entry; was 1.1.225.1.20) |
| 101 | M2 Bradley IFV | `1.1.225.2.0.0.0` | `1.1.225.2.1.1.0` | ✅ M2A2 Bradley IFV |
| 112 | Bulldozer (D9-class) | `1.1.225.9.1.0.0` | `1.1.225.3.22.0.0` | ✅ Armored Bulldozer, D9R (was 1.1.225.9.1 — HROT class row moves) |
| 116 | Mine Clearer (engineer tank) | `1.1.225.9.2.0.0` | `1.1.225.3.31.0.0` | ✅ M1150 Assault Breacher Vehicle (was 1.1.225.9.2) |
| 118 | Assault Bridge Layer | `1.1.225.9.3.0.0` | `1.1.225.3.4.1.0` | ✅ M1 AVLB bridge layer (was 1.1.225.9.3) |
| 107 | M109 155 mm self-propelled howitzer | `1.1.225.4.1.0.0` | `1.1.225.4.3.7.0` | ✅ M109A6 |
| 102 | HMMWV (M2, crewed) | `1.1.225.6.0.0.0` | `1.1.225.6.1.18.0` | ✅ M1025 Armament Carrier w/ M2 |
| 111 | HMMWV (M2, no crew) | `1.1.225.6.0.0.0` | `1.1.225.6.1.18.200` | 🔧 M1025 w/ M2 + extra 200 = no crew |
| 121 | HMMWV (RWS) | `1.1.225.6.0.0.0` | `1.1.225.6.1.32.0` | ✅ M1151 Enhanced Armament Carrier (RWS) |
| 123 | HMMWV (cabin, RWS) | `1.1.225.6.0.0.0` | `1.1.225.6.1.32.200` | 🔧 M1151 + extra 200 = cabin with RWS |
| 113 | HMMWV (drone jammer) | `1.1.225.6.9.0.0` | `1.1.225.6.1.34.200` | 🔧 M1165 Up-Armored HMMWV + extra 200 = drone jammer (no SISO C-UAS HMMWV; was 1.1.225.6.9, Unreal's jammer prefix moves with it) |
| 122 | HMMWV (cabin) | `1.1.225.6.0.0.0` | `1.1.225.6.1.7.0` | ✅ M1025 Armament Carrier (cabin) |
| 120 | HMMWV (observer, rangefinder) | `1.1.225.6.0.0.0` | `1.1.225.6.1.7.200` | 🔧 M1025 Armament Carrier + extra 200 = observer (rangefinder) |
| 119 | Floating Bridge Engineer | `1.1.225.7.1.0.0` | `1.1.225.7.200.0.0` | 🔧 Large wheeled · subcategory 200 = floating-bridge engineer (SISO has the M17 ribbon BRIDGE, a cultural feature, not its truck) |

#### Weapon systems, mortars, guns (27)

| TKB | name | today | ⭐ proposed | basis |
|---|---|---|---|---|
| 600 | M2 HMG | `1.1.0.50.1.0.0` | `1.1.0.42.1.1.0` | 🔧 Fixed gun · 1 HMG · 1 M2 |
| 601 | DShK HMG | `1.1.0.50.1.0.0` | `1.1.0.42.1.2.0` | 🔧 Fixed gun · 1 HMG · 2 DShK |
| 602 | M134 minigun | `1.1.0.50.2.0.0` | `1.1.0.42.2.0.0` | 🔧 Fixed gun · 2 minigun (M134) |
| 620 | RWS 7.62 mm MG | `1.1.0.50.5.0.0` | `1.1.0.42.3.0.0` | 🔧 Fixed gun · 3 RWS 7.62 MG |
| 608 | Sentry gun | `1.1.0.50.5.0.0` | `1.1.0.42.4.0.0` | 🔧 Fixed gun · 4 sentry gun |
| 615 | ZU-23-2 | `1.1.0.50.7.0.0` | `1.1.0.42.5.0.0` | 🔧 Fixed gun · 5 AA gun (ZU-23-2) |
| 616 | Rifle (pick-up) | `1.1.0.50.8.0.0` | `1.1.0.42.6.0.0` | 🔧 Fixed gun · 6 pick-up rifle |
| 625 | M4A1 | `1.1.0.50.8.0.0` | `1.1.0.42.6.1.0` | 🔧 Fixed gun · 6 pick-up rifle · 1 M4A1 |
| 617 | Pistol (pick-up) | `1.1.0.50.9.0.0` | `1.1.0.42.7.0.0` | 🔧 Fixed gun · 7 pick-up pistol |
| 626 | Glock 17 | `1.1.0.50.9.0.0` | `1.1.0.42.7.1.0` | 🔧 Fixed gun · 7 pick-up pistol · 1 Glock 17 |
| 603 | Javelin | `1.1.0.50.3.0.0` | `1.1.0.43.1.1.0` | 🔧 Fixed launcher · 1 ATGM · 1 Javelin |
| 623 | Javelin (tripod, lock unit) | `1.1.0.50.3.0.0` | `1.1.0.43.1.1.1` | 🔧 … Javelin (tripod, lock unit) |
| 606 | Kornet (tripod) | `1.1.0.50.3.0.0` | `1.1.0.43.1.2.0` | 🔧 … Kornet (tripod) |
| 607 | TOW (tripod) | `1.1.0.50.3.0.0` | `1.1.0.43.1.3.0` | 🔧 … TOW (tripod) |
| 619 | TOW (tripod, sight unit) | `1.1.0.50.3.0.0` | `1.1.0.43.1.3.1` | 🔧 … TOW (sight unit) |
| 621 | Malyutka (suitcase) | `1.1.0.50.3.0.0` | `1.1.0.43.1.4.0` | 🔧 … Malyutka |
| 622 | Spike-LR (tripod, lock unit) | `1.1.0.50.3.0.0` | `1.1.0.43.1.5.0` | 🔧 … Spike-LR (lock unit) |
| 624 | Spike-LR (tripod, auto-view) | `1.1.0.50.3.0.0` | `1.1.0.43.1.5.1` | 🔧 … Spike-LR (auto-view) |
| 604 | NLAW | `1.1.0.50.4.0.0` | `1.1.0.43.2.1.0` | 🔧 Fixed launcher · 2 AT rocket · 1 NLAW |
| 605 | M72 LAW | `1.1.0.50.4.0.0` | `1.1.0.43.2.2.0` | 🔧 … M72 LAW |
| 613 | Stinger (MANPADS) | `1.1.0.50.6.0.0` | `1.1.0.43.3.1.0` | 🔧 Fixed launcher · 3 MANPADS · 1 Stinger |
| 614 | Igla (MANPADS) | `1.1.0.50.6.0.0` | `1.1.0.43.3.2.0` | 🔧 … Igla |
| 618 | Explosive charge | `1.1.0.50.10.0.0` | `1.1.0.43.4.0.0` | 🔧 Fixed launcher · 4 explosive charge |
| 609 | 60 mm mortar | `1.1.0.10.1.0.0` | `1.1.225.10.2.0.0` | ✅ M224 60-mm light company mortar |
| 610 | 81 mm mortar | `1.1.0.10.2.0.0` | `1.1.225.10.8.0.0` | ✅ M252 81-mm |
| 611 | 120 mm mortar | `1.1.0.10.3.0.0` | `1.1.225.10.9.0.0` | ✅ M120 120-mm |
| 612 | 105 mm towed howitzer | `1.1.0.5.1.0.0` | `1.1.225.5.4.0.0` | ✅ M119 105-mm light howitzer |

#### Aircraft and drones (14)

| TKB | name | today | ⭐ proposed | basis |
|---|---|---|---|---|
| 411 | Dragon | `1.2.0.20.99.0.0` | `1.2.0.20.199.0.0` | 🔧 Attack helicopter class · subcategory 199 = dragon (fantasy; was 20.99) |
| 403 | FPV drone | `1.2.0.50.0.0.0` | `1.2.0.50.200.0.0` | 🔧 Unmanned · subcategory 200 = FPV drone (SISO 0.50 has only 1 Generic UAV) |
| 407 | Recon drone | `1.2.0.50.2.0.0` | `1.2.0.50.201.0.0` | 🔧 Unmanned · 201 = recon drone |
| 408 | Bomber drone | `1.2.0.50.3.0.0` | `1.2.0.50.202.0.0` | 🔧 Unmanned · 202 = bomber drone |
| 409 | MiG-29 Fulcrum | `1.2.222.1.200.0.0` | `1.2.222.1.2.0.0` | ✅ MiG-29 Fulcrum |
| 401 | F-16C Fighting Falcon | `1.2.225.1.0.0.0` | `1.2.225.1.3.3.0` | ✅ F-16C |
| 405 | A-10C Thunderbolt II | `1.2.225.2.0.0.0` | `1.2.225.2.4.3.0` | ✅ A-10C |
| 410 | A-10C (napalm) | `1.2.225.2.0.1.0` | `1.2.225.2.4.3.200` | 🔧 A-10C + extra 200 = napalm load |
| 413 | A-10C (GBU-12) | `1.2.225.2.0.2.0` | `1.2.225.2.4.3.201` | 🔧 A-10C + extra 201 = GBU-12 load |
| 406 | AH-64 Apache (attack helicopter) | `1.2.225.20.0.0.0` | `1.2.225.20.1.0.0` | ✅ McDonnell-Douglas AH-64 Apache (the TKB names no variant) |
| 412 | AH-64 (flame) | `1.2.225.20.0.1.0` | `1.2.225.20.1.0.200` | 🔧 AH-64 + extra 200 = flame chin |
| 400 | UH-60A Black Hawk | `1.2.225.21.0.0.0` | `1.2.225.21.2.1.0` | ✅ UH-60A Blackhawk |
| 404 | UH-60A Black Hawk (doors off) | `1.2.225.21.0.0.0` | `1.2.225.21.2.1.200` | 🔧 UH-60A + extra 200 = doors off |
| 402 | C-130H Hercules | `1.2.225.4.0.0.0` | `1.2.225.4.1.23.0` | ✅ C-130H |

#### Munitions and expendables (69)

| TKB | name | today | ⭐ proposed | basis |
|---|---|---|---|---|
| 6062 | R-73 class missile | `2.1.222.1.2.0.0` | `2.1.222.1.11.1.0` | ✅ R-73 (was 1.2 = AA-2 Atoll) |
| 6063 | R-77 class missile | `2.1.222.1.3.0.0` | `2.1.222.1.12.1.0` | ✅ R-77 (was 1.3 = AA-3 Anab) |
| 6050 | radar SAM missile | `2.1.222.1.0.0.0` | `2.1.222.1.200.0.0` | 🔧 Anti-air guided · 200 = the generic radar SAM's missile |
| 6031 | Igla missile | `2.1.222.1.30.0.0` | `2.1.222.1.30.0.0` (unchanged) | ✅ SA-18 Grouse (9M39) |
| 6033 | ZU-23 23mm API | `2.1.222.2.3.0.0` | `2.1.222.2.3.0.0` (unchanged) | ✅ 23 mm |
| 6032 | ZU-23 23mm HE-I | `2.1.222.2.3.5.0` | `2.1.222.2.3.5.0` (unchanged) | ✅ 23 mm ZSU AAA HEI OFZ |
| 6060 | AIM-9X class missile | `2.1.225.1.1.0.0` | `2.1.225.1.1.0.0` (unchanged) | ✅ AIM-9 Sidewinder |
| 6030 | Stinger missile | `2.1.225.1.15.0.0` | `2.1.225.1.15.0.0` (unchanged) | ✅ Stinger |
| 6061 | AIM-120 class missile | `2.1.225.1.2.0.0` | `2.1.225.1.2.0.0` (unchanged) | ✅ AIM-120 AMRAAM |
| 6016 | FPV warhead | `2.2.0.1.0.0.0` | `2.2.0.1.200.0.0` | 🔧 Anti-armor guided · 200 = FPV warhead |
| 6075 | Spike-LR missile | `2.2.225.1.9.0.0` | `2.2.105.1.3.2.0` | ✅ Spike-LR (Israel; was 225.1.9 = Stinger ATAS) |
| 6013 | NLAW missile | `2.2.205.1.2.0.0` | `2.2.205.1.2.0.0` (unchanged) | ✅ NLAW/MBT-LAW |
| 6015 | Kornet missile | `2.2.222.1.15.0.0` | `2.2.222.1.15.0.0` (unchanged) | ✅ AT-14 Kornet |
| 6073 | 9M14 Malyutka | `2.2.222.1.4.0.0` | `2.2.222.1.5.0.0` | ✅ AT-3 Sagger (9M14 Malyutka) |
| 6007 | 125mm APFSDS | `2.2.222.2.11.0.0` | `2.2.222.2.11.1.0` | ✅ 125 mm BM-9 APFSDS-T |
| 6065 | GSh-30-1 30mm HEI | `2.2.222.2.4.0.0` | `2.2.222.2.2.0.0` | ✅ 30 mm (was 2.4 = 73 mm) |
| 6011 | PG-7VR rocket | `2.2.222.2.23.5.0` | `2.2.222.2.23.5.0` (unchanged) | ✅ PG-7VR HEAT tandem |
| 6010 | PG-7VL rocket | `2.2.222.2.27.1.0` | `2.2.222.2.27.1.0` (unchanged) | ✅ PG-7VL HEAT |
| 6009 | RPG-7 rocket | `2.2.222.2.8.0.0` | `2.2.222.2.4.7.0` | ✅ PG-7VM HEAT (RPG-7; was 2.8 = 85 mm) |
| 6008 | TOW missile | `2.2.225.1.1.3.0` | `2.2.225.1.1.3.0` (unchanged) | ✅ BGM-71D TOW 2 |
| 6014 | Javelin missile | `2.2.225.1.8.0.0` | `2.2.225.1.8.0.0` (unchanged) | ✅ Javelin |
| 6017 | 120mm HEAT-MP round | `2.2.225.2.13.6.0` | `2.2.225.2.13.6.0` (unchanged) | ✅ M830A1 HEAT-MP-T |
| 6006 | 120mm APFSDS | `2.2.225.2.13.0.0` | `2.2.225.2.13.9.0` | ✅ M829A3 APFSDS-T |
| 6064 | M61 20mm HEI | `2.2.225.2.3.0.0` | `2.2.225.2.2.0.0` | ✅ 20 mm (M61; was 2.3 = 25 mm) |
| 6005 | 25mm APDS-T | `2.2.225.2.3.2.0` | `2.2.225.2.3.2.0` (unchanged) | ✅ M791 APDS-T |
| 6023 | GAU-8 30mm HEI | `2.2.225.2.4.0.0` | `2.2.225.2.4.2.0` | ✅ PGU-14/B API, PGU-13/B HEI 4:1 (the HEI-heavy GAU-8 belt) |
| 6024 | GAU-8 30mm API | `2.2.225.2.4.0.0` | `2.2.225.2.4.7.0` | ✅ PGU-14/B API, PGU-13/B HEI 1:1 (the API-heavy GAU-8 belt; SISO lists belts, not rounds) |
| 6012 | M72 LAW rocket | `2.2.225.2.5.0.0` | `2.2.225.2.5.0.0` (unchanged) | ✅ 66 mm M72 LAW |
| 6052 | anti-tank mine | `2.2.0.2.0.0.0` | `2.2.225.3.5.0.0` | ✅ M21 heavy anti-tank mine |
| 6036 | 40mm baton round | `2.8.0.2.0.0.0` | `2.8.0.2.200.0.0` | 🔧 Anti-personnel ballistic · 200 = 40 mm baton round |
| 6038 | thrown stone | `2.8.0.2.0.0.0` | `2.8.0.2.201.0.0` | 🔧 … 201 = thrown stone |
| 6044 | throwing hatchet | `2.8.0.2.0.0.0` | `2.8.0.2.202.0.0` | 🔧 … 202 = throwing hatchet |
| 6045 | throwing spear | `2.8.0.2.0.0.0` | `2.8.0.2.203.0.0` | 🔧 … 203 = throwing spear |
| 6046 | throwing star | `2.8.0.2.0.0.0` | `2.8.0.2.204.0.0` | 🔧 … 204 = throwing star |
| 6066 | arrow | `2.8.0.2.0.0.0` | `2.8.0.2.205.0.0` | 🔧 … 205 = arrow |
| 6067 | crossbow bolt | `2.8.0.2.0.0.0` | `2.8.0.2.206.0.0` | 🔧 … 206 = crossbow bolt |
| 6004 | 5.56x45 tracer | `2.8.225.2.1.0.0` | `2.8.225.2.1.2.0` | ✅ M193 tracer (5.56) |
| 6003 | 5.56x45 ball | `2.8.225.2.1.4.0` | `2.8.225.2.1.5.0` | ✅ M855 (5.56 ball; was 1.4) |
| 6021 | 7.62x51 tracer | `2.8.225.2.2.0.0` | `2.8.225.2.2.4.0` | ✅ 7.62x51 4 ball + 1 tracer |
| 6020 | 7.62x51 ball | `2.8.225.2.2.0.0` | `2.8.225.2.2.5.0` | ✅ 7.62x51 ball M80 |
| 6042 | 9x19 ball | `2.8.225.2.0.0.0` | `2.8.225.2.3.0.0` | ✅ 9.0 mm (was 2.0 = ballistic generic) |
| 6019 | 12.7mm AP round | `2.8.225.2.5.0.0` | `2.8.225.2.5.3.0` | ✅ .50 API M8 (12.7 AP) |
| 6051 | anti-personnel mine | `2.8.0.2.0.0.0` | `2.8.225.3.1.2.0` | ✅ M16A1 anti-personnel mine |
| 6069 | flamethrower fuel | `2.8.0.2.0.0.0` | `2.9.0.2.200.0.0` | 🔧 Battlefield support ballistic · 200 = flamethrower fuel |
| 6070 | flame tank fuel | `2.8.0.2.0.0.0` | `2.9.0.2.201.0.0` | 🔧 … 201 = flame tank fuel |
| 6072 | dragon fire | `2.8.0.2.0.0.0` | `2.9.0.2.202.0.0` | 🔧 … 202 = dragon fire |
| 6018 | tank HE-FRAG round | `2.9.0.2.0.0.0` | `2.9.0.2.203.0.0` | 🔧 Battlefield support · 203 = tank HE-FRAG (SISO lists no 120 mm tank HE-FRAG round) |
| 6074 | GBU-12 Paveway II | `2.9.225.1.1.0.0` | `2.9.225.1.14.1.0` | ✅ GBU-12 Mk 82 500-lb (was 1.1 = AGM-86) |
| 6028 | 105mm howitzer HE | `2.9.225.2.10.0.0` | `2.9.225.2.10.0.0` (unchanged) | ✅ 105 mm |
| 6027 | 120mm mortar HE | `2.9.225.2.11.0.0` | `2.9.225.2.11.1.0` | ✅ M933 120 mm HE |
| 6049 | 120mm mortar smoke | `2.9.225.2.11.0.0` | `2.9.225.2.11.5.0` | ✅ M929 120 mm WP |
| 6029 | 155mm howitzer HE | `2.9.225.2.14.0.0` | `2.9.225.2.14.0.0` (unchanged) | ✅ 155 mm |
| 6025 | Hydra-70 HE rocket | `2.9.225.2.21.0.0` | `2.9.225.2.21.0.0` (unchanged) | ✅ Hydra 70 |
| 6040 | 40mm tear gas canister | `2.8.0.2.0.0.0` | `2.9.225.2.4.14.0` | ✅ M651 tactical CS (40 mm) |
| 6026 | 60mm mortar HE | `2.9.225.2.5.0.0` | `2.9.225.2.5.5.0` | ✅ M720 60 mm HE |
| 6047 | 60mm mortar smoke | `2.9.225.2.5.0.0` | `2.9.225.2.5.8.0` | ✅ M722 60 mm smoke |
| 6022 | Mk-82 bomb | `2.9.225.2.73.0.0` | `2.9.225.2.73.0.0` (unchanged) | ✅ Mk-82 |
| 6071 | Mk-77 firebomb | `2.9.225.2.0.0.0` | `2.9.225.2.78.1.0` | ✅ MK-77 |
| 6048 | 81mm mortar smoke | `2.9.225.2.8.0.0` | `2.9.225.2.8.10.0` | ✅ M370 81 mm smoke |
| 6002 | 81mm mortar HE | `2.9.225.2.8.0.0` | `2.9.225.2.8.11.0` | ✅ M374 81 mm HE |
| 6001 | M67 grenade | `2.9.225.2.85.1.0` | `2.9.225.2.85.1.0` (unchanged) | ✅ Fragmentation M67 |
| 6039 | tear gas grenade | `2.8.0.2.0.0.0` | `2.9.225.2.85.10.0` | ✅ CS M7A3 (tear gas grenade) |
| 6041 | smoke grenade | `2.9.0.2.0.0.0` | `2.9.225.2.85.11.0` | ✅ Smoke AN-M8HC |
| 6068 | vehicle smoke grenade | `2.9.0.2.0.0.0` | `2.9.225.2.40.0.0` | ✅ M76 vehicle smoke grenade |
| 6037 | stun grenade | `2.8.0.2.0.0.0` | `2.9.225.2.85.7.0` | ✅ Stun M84 |
| 6043 | 8 kg demolition charge | `2.9.0.2.0.0.0` | `2.9.225.3.3.1.0` | ✅ COMP C-4 M112 (8 kg demolition charge) |
| 6053 | line charge | `2.9.0.2.0.0.0` | `2.9.225.3.3.12.0` | ✅ Demo flex linear (MICLIC) M58 |
| 6035 | chaff bundle | `8.2.0.1.0.0.0` | `8.2.225.1.0.0.0` | ✅ Chaff |
| 6034 | IR decoy flare | `8.2.0.2.0.0.0` | `8.2.225.2.0.0.0` | ✅ Flare |

#### Cultural features (19)

| TKB | name | today | ⭐ proposed | basis |
|---|---|---|---|---|
| 8813 | Scenario Macro | `5.0.0.90.0.0.0` | `5.0.0.90.0.0.0` (unchanged) | 🔧 Scenario macro (not a DIS entity on the wire; unchanged) |
| 8825 | Assault bridge | `5.0.0.0.0.0.0` | `5.1.0.1.11.0.0` | ✅ Bridge · AVLB |
| 8826 | Floating bridge | `5.0.0.0.0.0.0` | `5.1.0.1.12.0.0` | ✅ Bridge · ribbon bridge |
| 8822 | Guard booth | `5.0.0.0.0.0.0` | `5.1.0.30.0.0.0` | ✅ Temporary building structure (guard booth) |
| 8830 | Minefield | `5.0.0.91.0.0.0` | `5.1.0.5.11.0.0` | ✅ Minefield, prepared (was HROT 5.0.*.91) |
| 8808 | Concrete block | `5.0.0.0.0.0.0` | `5.1.0.5.15.0.0` | ✅ Barrier (concrete block) |
| 8821 | Jersey barrier | `5.0.0.0.0.0.0` | `5.1.0.5.15.0.1` | 🔧 Barrier + extra 1 = Jersey barrier |
| 8819 | Wreck | `5.0.0.0.0.0.0` | `5.1.0.5.200.0.0` | 🔧 Obstacle · 200 = vehicle wreck (SISO 31 is AIRCRAFT wreckage) |
| 8809 | Crate | `5.0.0.0.0.0.0` | `5.1.0.5.21.0.0` | ✅ Cardboard boxes (the crate) |
| 2015 | ArcheryTarget | `5.0.0.0.0.0.0` | `5.1.0.5.25.200.0` | 🔧 Target · specific 200 = archery target |
| 2023 | RoundTenRing | `5.0.0.0.0.0.0` | `5.1.0.5.25.201.0` | 🔧 Target · 201 = round ten-ring |
| 2024 | FullSilhouette | `5.0.0.0.0.0.0` | `5.1.0.5.25.202.0` | 🔧 Target · 202 = full silhouette |
| 2025 | HalfSilhouette | `5.0.0.0.0.0.0` | `5.1.0.5.25.203.0` | 🔧 Target · 203 = half silhouette |
| 2026 | HeadTarget | `5.0.0.0.0.0.0` | `5.1.0.5.25.204.0` | 🔧 Target · 204 = head target |
| 2027 | NoShootSilhouette | `5.0.0.0.0.0.0` | `5.1.0.5.25.205.0` | 🔧 Target · 205 = no-shoot silhouette |
| 8807 | Sandbag wall | `5.0.0.0.0.0.0` | `5.1.0.5.47.0.0` | ✅ Sandbags |
| 8820 | Barrel | `5.0.0.0.0.0.0` | `5.1.0.5.54.0.0` | ✅ Barrels, metal |
| 8823 | Barrel, water-filled | `5.0.0.0.0.0.0` | `5.1.0.5.54.0.1` | 🔧 Barrels + extra 1 = water-filled |
| 8824 | Barrel, sand-filled | `5.0.0.0.0.0.0` | `5.1.0.5.54.0.2` | 🔧 Barrels + extra 2 = sand-filled |

#### Units (HROT kind 11) (6)

| TKB | name | today | ⭐ proposed | basis |
|---|---|---|---|---|
| 302 | Infantry Squad | `11.1.225.1.2.1.0` | `11.1.225.1.2.1.0` (unchanged) | 🔧 unit K2 |
| 305 | Infantry Platoon | `11.1.225.1.4.1.0` | `11.1.225.1.4.1.0` (unchanged) | 🔧 unit K2 |
| 306 | Infantry Company | `11.1.225.1.5.1.0` | `11.1.225.1.5.1.0` (unchanged) | 🔧 unit K2 |
| 301 | Tank Platoon | `11.1.225.2.4.1.0` | `11.1.225.2.4.1.0` (unchanged) | 🔧 unit K2 |
| 303 | Tank Platoon (Auto Spawn) | `11.1.225.2.4.2.0` | `11.1.225.2.4.2.0` (unchanged) | 🔧 unit K2 |
| 304 | Artillery Battery | `11.1.225.4.5.1.0` | `11.1.225.4.5.1.0` (unchanged) | 🔧 unit K2 |


## 10. AS-BUILT *(`2026-12-16`, ui — user: "DIS table approved, build")*

```mermaid
classDiagram
  class DisCodes {
    <<NEW · Fdp.Core — every DIS code a branch names>>
    Kind · Domain · Country · LifeFormCategory · Equipment · LandCategory · WeaponSystem · Engineer · Hrot · Mammal · AirLifeForm · Cultural · Extra
  }
  class BuiltInDisTypes {
    <<NEW · Hrot.Core/Tkb — the §9 table, 234 rows>>
    +Of(tkbType) DISEntityType
    +Has(tkbType) bool
  }
  class Catalogues { <<EXISTING · Ned / UrbanCombat / Civilian / Animal / Fun / Munition>> every DIS site = BuiltInDisTypes.Of(type) }
  class UnitDis { <<EXISTING>> a unit's DIS (K2) — not in the table }
  class EntityClassTable { <<EXISTING>> masks moved; + the SISO level classes (Army, Insurgent, CivilianPeople, Mammal, FixedGun …) }
  class HrotDisCodes_g_h { <<NEW · generated for the Unreal IG>> }
  Catalogues ..> BuiltInDisTypes
  BuiltInDisTypes ..> DisCodes
  UnitDis ..> DisCodes
  EntityClassTable ..> DisCodes
  HrotDisCodes_g_h ..> DisCodes : generated (rail)
```

*What the picture shows:* a built-in type's DIS is written ONCE (`BuiltInDisTypes`), every number a branch reads is named ONCE (`DisCodes`), and the IG's
copy is generated from the same file — three rails hold it (below).

| ⭐ as built | |
|---|---|
| deviation from §4 | ⭐ TWO files, one role each: `DisCodes` (Fdp.Core — the codes branches name; FDP's branches need it) and `BuiltInDisTypes` (Hrot.Core — the per-type table: TKB data, the §9 table in code). ⛔ No DIS number literal elsewhere in production (rail) |
| units | keep `UnitDis` (K2) as their DIS owner — not in the table (6 rows dropped from §9: 234 rows) |
| catalogues | NedTkbCatalog (34 sites), UrbanCombat (`Master(t, name)` reads the table), Civilian, Animal (the row's DIS fields → one `Flies` flag: the hen is a SISO AIR bird that walks), Fun, Munition (69 sites); dead params removed (`WeaponSystemType` sub / category, `DefineAttackPlane` / `DefineAttackHelicopter` specific, `TrafficCar` category / sub, the obstacle helpers' DIS) |
| classes | masks per §9; NEW level classes so the picker names SISO levels: `ConventionalForces` 10 · `Army` 11 · `AirForcePersonnel` 13 · `SpecialForces` 30 · `LawEnforcement` 50 · `IrregularForces` 100 · `TerroristCombatant` 101 · `Insurgent` 102 · `CivilianPeople` 130 · `Mammal` 3.1.*.200 · `FixedGun` 42 · `FixedLauncher` 43 · `LandFeature` 5.1 · `FeatureBridge` · `FeatureObstacle` · `TemporaryBuilding`; countries + Afghanistan, Iraq, Israel, Sweden |
| data | `bodies.json` (Soldier = the combatant organisations; Tank profile + the ABV and AVLB — they matched NO row before; weapon systems 42 / 43; MiG-29), `contact-breach.json` (D9R) |
| branches (`DisCodes` names) | Armament (civilian = 120-139, police = 50-89 — ranges), Countermeasures, DroneBattery, AnimalTkbTranslator, BodyZones, ParameterResolver, StochasticUnitFill, PersonLook, EntityBodyLayer3D, ParamFieldNotes, StaticObstacleBake, UnitDis, UnitSymbolDeriver (+ the engineer vehicles stay tracked SUPPORT vehicles, not carriers), ScenarioOrbatAdapter (weapons 42 / 43), MapLayerRegistry (a cultural feature — land now — is not a ground unit), EntityClassShapeLibrary (the flock = SISO Extra 4; the duck flock was missed before) |
| ⚠ behaviour changes, accepted | the Hunter (214) is a CIVILIAN now (SISO 130 + shotgun): no helmet / vest, judged as a civilian · the ABV / AVLB get the Tank body profile (none before) · the picker's person folders read the SISO organisations (Army, Insurgent, Civilian …) and the animals sit under Mammal / Bird · the hen moves to the air-animal layer |
| ⭐ found by the gates and fixed at their source | ① the engineer vehicles, SISO ARMOURED utility (3), inherited every military-vehicle task through HROT's grouping "WheeledUtility" (3,6,7) ⇒ the grouping is 6,7 now; a generic 3 keeps the wheeled LOOK (`VisualFamily["ArmoredUtilityVehicle"]`) · ② the Hunter (SISO civilian) lost `Hunt` (AllMilitary) ⇒ `Hunt` declares `Classes = Infantry, SecurityForce, Civilian` (behaviors' file, attribute only) — a hunter is an armed person; vehicles are no longer offered it · ③ the gallery groups (`assets/thumbnails/groups.json`) keyed on the old codes ⇒ weapon systems 42,43, civilians 120-139, animals 200; the Animals chips are the species by a new chip level `class` (the most specific class — SISO keeps the species in the subcategory) |
| unchanged, measured | every built-in type's 3-D family and icon (the picker golden: only folders moved — to SISO's organisations, Fixed Gun / Fixed Missile Launcher, Cultural Feature › Land) |
| rails | `BuiltInDisTypesTests.R1067_NoTwoBuiltInTkbTypes_ShareADis` · `…_EveryBuiltInPhysicalType_TakesItsDisFromTheTable` · `…_NoDisNumberLiteral_OutsideTheOneFile` (source scan) · `DisCodesUnrealHeaderTests.R1067_TheUnrealHeader_IsGeneratedFromDisCodes` · the existing class / catalogue rails re-pinned to the SISO codes |
| IG | not edited (no Unreal build here) — [NOTE_Ui_To_UnrealIg_Dis_Renumber.md](blueprints/batches/NOTE_Ui_To_UnrealIg_Dis_Renumber.md) lists the five sites |
| scenario goldens (R-4277) | ⭐ 234 of 270 re-recorded (`f1bf485b`, `625b59ad`, `3a497e8e`); the 36 that fail are NOT recorded and fail identically at the base. ⚠ Old vs new could not judge it — the committed goldens predated a golden-format change (`scenario` name → path, `$doc`) and other lanes' drift — so every scenario was re-recorded at the pre-change commit `1c623e73` too, and base vs head compared with `DisEntityType` masked: **228 DIS only; 6 more**, each explained — `an-duck-hunt`, `rabbit-hunt` (the Hunter is a civilian: `Demeanour`, `CivilianState`), `farm-under-fire`, `ua-animal-village-fight` (hens are air birds: `MapDisplayComponent`), `plan-held-by-order`, `intent-order-while-paused` (only the order's `RequestId` GUID; name, params and instance id identical — measured with `golden.full`). Pass / fail per scenario: **0 flips** |
| the table's keys — ONE file of TKB ids (CE-6559, `2026-12-17`) | 🔒 user: *"we should not use magic numbers like that"* · *"Shouldn't it be one file for easier maintenance?"* ⭐ `BuiltInDisTypes` is keyed by named constants (`29bd356c`), and every built-in type id now lives in `TkbEntityTypes`: the 122 the catalogues declared (`Munition_*` 69 · `Urban_*` 33 · `Civilian_*` / `Security_*` 19 · `Fun_*` 1) moved there with their doc comments, and the presentation ids too (`Effect_*` 24 · `Sound_*` 64 · `MapCamera`), the voice lines named by their block's first id `Voice_First` (computed per line, `VoiceTkbCatalog.ClipOf`); references moved at Roslyn-located lines (+ the 24 in two never-restored test projects Roslyn could not load, fully qualified); `AuthoredRules.TkbObjective / TkbTrigger` (a duplicate of 8860 / 8861) retired. ⚠ The one exception, by layering: the FDP record types' `TkbType` (7202–7212, 8830) stay beside their records — FDP cannot see Hrot.Core. Rails `TkbEntityTypesTests.CE6559_*` |
| engineer vehicles' hit profile (CE-11115, `2026-12-17`) | ⛔ the renumber had put `1.1.*.3.31` / `1.1.*.3.4` on the `Tank` body profile and left `1.1.*.3` on `WheeledUtility` ⇒ the Mine Clearer and the Assault Bridge Layer were HIT as a tank (found by unreal-ig). Before the renumber they were category 9 and NO profile matched ⇒ restored: `Tank` = `1.1.*.1`, `WheeledUtility` = `1.1.*.6/7` (`e5c21d23`) |

## 11. Later rows *(`2026-12-23`, CE-3816)*

Ten types for unreal-ig's models, TKB 133–138 and 415–418, with SISO v37 rows (one HROT-local: the TRM radar truck `1.1.71.28.200`). The list is in [the reply to unreal-ig](blueprints/batches/NOTE_Backend_To_UnrealIg_New_Vehicle_Types.md); the source of truth is `BuiltInDisTypes`.

The carrier, TKB 139: `1.3.225.1.2.1.0` (SISO CVN 65 Enterprise), CE-3818.

Three small boats (`2026-12-24`, CE-13178; [unreal-ig's note](blueprints/batches/NOTE_UnrealIg_To_Backend_Small_Boats.md)): TKB 140 rescue inflatable `1.3.0.101.3.0.0` (SISO Life-Saving Equipment · Generic MOB Boat, a country-less SISO row), 141 CRRC `1.3.225.65.2.0.0` (SISO US Inflatable Boat · Zodiac F470), 142 fast RIB `1.3.225.65.200.0.0` (HROT: subcategory 200 = small fast RIB; SISO has only the 9 m / 11 m NSW RIBs). Classes added: `1.3.*.65`, `1.3.*.101`.

unreal-ig's second batch (`2026-12-24`, CE-13187): TKB 144–156 and 420–425, a HROT subcategory (≥ 200) under the SISO category for each, two new classes (`1.3.*.6` frigate, `1.3.*.50` unmanned surface vehicle), countries 45 (China) and 260 (Ukraine, ⚠ unverified). The table: [the reply note](blueprints/batches/NOTE_Backend_To_UnrealIg_Usvs_Drones_And_Vehicles.md).

The MB-339 PAN (`2026-12-24`, CE-19003; [the air show](designs/air-show/DESIGN_Air_Show.md)): TKB 419 `1.2.106.40.200.0.0` — Italy (106) · Trainer (40) · HROT-local 200; SISO v37 was not at hand to look for its own row.
