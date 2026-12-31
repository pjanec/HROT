<!--STATUS
state: LIVE — ✅ APPROVED 2026-11-19 (R-3111); FL-0…FL-4 BUILT (§6, §7, §7a, §7b, §7c); FL-5 drills are the behaviors lane's
build-state: BUILT — FL-0…FL-4 (§7, §7a, §7b, §7c) · §9 v2 water + spread (CE-3900…CE-3904, as built §9.6)
updated: 2026-12-27 (§9.7 the water look, ui; §10 v3 any house burns, room by room, backend CE-3906) · 2026-12-27 (§9 v2: the water stream, dousing, fire spread — aero's handoff, backend) · 2026-12-11 (§7c CE-4870 no EQS place inside a fire, behaviors) · 2026-11-25 (§7b CE-11057 a napalm bomb bursts on the ground, backend) · 2026-11-19
current-answer: §0 the picture · §3 decisions (F-1…F-12, approved) · §5 slices · §7 / §7a / §7b as built (FL-1…FL-3) · §7c FL-4 (B-1 / B-4 SUPERSEDED by §10) · §9 v2 (water, dousing, spread) · §9.7 (the water LOOK) · §10 v3 (any house burns, room by room)
known-rot: §7c B-1 (one spot per building) and B-4 ("brick never burns") — SUPERSEDED by §10 (R-3135)
related-designs:
  - ../urban-incident/DESIGN_Urban_Incident_Response.md — a high-explosive blast that ignites burnable rooms through this design's building-fire rule
  - ../IG/DESIGN_Unreal_Ig_Models_To_Types.md — §3: 170 re-sized to the IG's fire truck and the hand line's muzzle (CE-3908)
  - ../../DESIGN_Building_Interiors.md — OWNS the rooms and portals (BuildingLayout) §10's room fire walks
  - ../../blueprints/batches/HANDOFF_Aero_To_Backend_Water_Jets_And_Fire.md — aero's proposal §9 answers (W4, the push, is NOT here: DESIGN_Piracy_And_Ship_Defence)
  - ../weather/DESIGN_Weather_And_Time.md — OWNS the wind at a point (WeatherField.WindAt) §9's spread leans on
  - ../sensor-view/DESIGN_Sensor_View.md — the sensor views show the same fires, jets and burning men (bloom in night vision, saturated in thermal)
  - ../audio/DESIGN_FPS_Audio.md — §10 how the mover loops (the flail, the flame roar) are held; §8 here owns the roar (CE-4635)
  - ../air-attack/DESIGN_Breath_Attack.md — how a FLYER delivers the flame on its own (a strafing pass, a hover for a wall); moves NeutralInFlame to the jet's origin (BA-6)
  - ../fun/DESIGN_Dragon.md — the F-11 carrier: the breath on a dragon's neck turret; moves the jet's origin to the muzzle (DR-5) and keeps a carrier's riders out of its own jet (DR-6)
  - ../thermal/DESIGN_Thermal_Drivers.md — OWNS how fire is STORED and SENT (§3b TD-16 the coupling to damage, §3c the three FireState holders, §4b the BurnedArea mark, §4g BurnSystem as built); this design adds what LIGHTS it
  - ../vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — §7 / §7a: Hrot.Look's effect rules and categories — the flame and the burning-ground look go through them
  - DESIGN_Weapon_Systems.md — mounts, stations and the TKB weapon rows a flamethrower is one more of
  - ../../DESIGN_Building_Interiors.md — §3k the area-effect laws (AreaEffect, AreaEffectSystem) the flame cone stands beside, and the building damage record a roof fire is held on
  - ../fun/BACKLOG_Fun_Ideas.md — F-11 the dragon's breath (CE-4634) is this flame on another carrier; S-1 / S-2 are CE-4635 / CE-4637
-->

# DESIGN — flame weapons: the flamethrower and napalm (CE-4635, CE-4637)

🔒 User, `2026-11-16`: *"I forgot about the flamethrower weapon. Good point, thank you. We should use it. It's unhuman, but unfortunately very military."* ·
*"Also some napalm bomb with adequate effect on the ground, both visual and damage."* · `2026-11-19`: *"the flamethrower (CE-4635) and napalm (CE-4637)
design … could be given to backend"*.


## 8. The sound — as ui builds it *(ui, `2026-11-19`; NOTE_Backend_To_Ui_Flamethrower_Sound_Answer; `build-state: BUILT`)*

A flame burst is ONE roar (`SoundSourceClass.Flame = 9`, the FlamethrowerSoldier's firing class at 200 m), never a gunshot sample per fuel shot (600 a minute). Built exactly as the flail's loop is (CE-4624; [`DESIGN_FPS_Audio.md` §10](../audio/DESIGN_FPS_Audio.md)): a lit flamer (`FlameJets.TryGet`, the same reader the picture uses) is HELD as a `SoundTkbCatalog.FlameRoar` (7357, `SoundSynth.FlameRoar`, id checked free on every lane's catalogue) loop under `SoundSources.FlameKey`, standing still too, gain by the Flame range, pitch 1 × Doppler; the loop ends with the jet. ⛔ The fuel shot queues no `SoundEvents.Shot` and makes no muzzle flash — ONE predicate, `EffectRules.IsFuelShot` (`Hrot.Look`), asked by both. ⚠ As built: "a type that has a Flamethrower mount" is read from its acoustic signature (`FiringClass == Flame`, its `FiringAudibleRange`) — the cached per-type read the movers already do, no TKB mount walk; they are the same type by backend's contract. Rails: `AudioTests.Flame` (a lit flamer held at 150 m standing still, unlit not; no Shot sound for a fuel shot, a rifle's still; the clip is a seamless non-silent loop; a held flamer costs no more allocation than a held engine, R-2084) and `EffectRulesTests.CE4635_…` — each red-proved.

## 0. The picture

```mermaid
graph LR
  subgraph lighters["what LIGHTS a fire (new)"]
    FT["flamethrower burst<br/>a CONE each tick"]
    NP["napalm bomb<br/>an ELLIPSE on impact"]
    DR["dragon breath (CE-4634)<br/>the same cone"]
  end
  IG["Ignition — ONE rule<br/>(exposure ≥ threshold)"]
  subgraph holders["where fire LIVES (exists — thermal §3c)"]
    V["FireState on a vehicle / wagon"]
    B["FireState on a building's damage record"]
    C["FireState on a terrain cell record"]
  end
  P["a burning MAN<br/>(person effect, new)"]
  BS["BurnSystem (exists)<br/>damage every second"]
  LK["Hrot.Look (exists)<br/>flames · smoke · scorch"]
  FT --> IG
  NP --> IG
  DR --> IG
  IG --> V & B & C & P
  V & B & C --> BS
  P --> BS
  V & B & C --> LK
  C -->|"goes out"| M["BurnedArea mark (exists, §4b)"]
```
*What the picture shows that prose hid:* the storage, the wire, the damage tick and the wreck flames are BUILT (thermal TD-S4) — the whole new
work is the LEFT column and one ignition rule; everything right of it is reused.

## 1. INVENTORY *(2026-11-19; graph `search_graph name_pattern=".*(Flame|Napalm|Incendiar|Burn).*"` ⇒ only `BurnSystem` + unrelated `Burn*`
methods; `".*Fire(State|Spot|Ignit|Spread).*" label=Class` ⇒ 8 (`FireState`, `FireSpot`, `EntityFireState` + its translators); `".*AreaEffect.*"
label=Class` ⇒ 12; grep for `Flammab|Combust|Ignit|Burnable` ⇒ nothing but `BurnSystem.Ignited`; ⚠ index coverage is not checkable through the CLI)*

| exists | where | used here as |
|---|---|---|
| `FireState` — 8 spots {x, y, z, radius, since, seconds, intensity}, ADDED at first ignition, replicated `dtFireState` 241, recorded | `Perception/Signatures/HeatSource.cs:82` | the ONE fire store, all holders |
| `BurnSystem` — ignites a fuelled hull at its death crossing; −10 % × intensity of max Health per whole second to a body inside a burning spot | `Combat/Systems/BurnSystem.cs`, `HealthApplication` capability (the Health owner) | the damage tick; gains a second igniter input |
| the three holders: vehicle · building damage record (`BuildingDamage`, one per building) · terrain cell record (`ICellRecord<T>`, `CellRecordSystem`) | thermal §3c | where cone and napalm put spots |
| `GroundHeatMarks` kind `BurnedArea` | thermal §4b | the scorch a ground fire leaves |
| `AreaEffect` (pure laws: fragments, blast, barrier transmission, shadow) · `AreaEffectSystem` | `Combat/AreaEffect.cs`, `DamageAssessmentModule` | the precedent for "pure law + one applying system"; the flame cone is a sibling law |
| `AreaEffectCloud` — a warhead's persistent cloud entity (tear gas, smoke, the smoke dischargers) | `Combat/AreaEffectClouds.cs` | the smoke of a big fire (napalm) |
| `WarheadKind` (Kinetic … Smoke = 7) · `WeaponCategory` (… SmokeDischarger = 15) | `Tkb/Domain/WarheadDto.cs`, `TurretSuiteDto.cs` | each gains ONE appended value |
| `TerrainMaterial.ThermalClass` (wood, grass, dense-vegetation …) | `Terrain/TerrainMaterials.cs:14` | what burns, by data that exists |
| `StressSystem` causes (near miss 0.08, hit 0.25, friend down 0.2) | `Brains/StressSystem.cs:26` | fear of fire = new causes, same machinery |
| the bomb release cue (`BombBallistics.ReleaseNow`) | `AimAndFireExecutor.cs:735` | napalm is a `Bomb` — released like any bomb |
| `EffectVisualDto` kinds incl. **Fire** and **Smoke**; `EffectRules` / `EffectSpec` (kind × size × surface, `MunitionDis`) | `EffectDtos.cs`, `Hrot.Look` §7a | the look, no new kind but one (the jet) |

## 2. The proven solution, and what we take

| the problem class | how it is solved (real weapons; simulators and games) | ⭐ we take / adapt / reject — because |
|---|---|---|
| a flame STREAM | real: thickened fuel thrown 20–70 m (man-portable; LPO-50, M2), ~100–150 m (vehicle); ~7–10 s of fuel in 1–3 s bursts; it splashes round corners and into openings. Sims/games: a CONE or capsule volume tested each tick with occlusion, plus burning patches where the fuel lands | ⭐ **adopt the cone-per-tick** — one test per burst tick against the frame grid; ⛔ reject droplet entities (thousands of short-lived rounds through the projectile machinery for a 2 s burst) |
| what catches fire | real: fuel + heat + time; sims: an ignition chance per tick | ⭐ **adapt: no dice** (R-212, "expected values"): an EXPOSURE accumulates (seconds × intensity) and ignites at a per-kind threshold — deterministic at any thread count |
| a burning ground area (napalm) | real: Mk 77 ≈ 75 gal ⇒ ~2 500 m² burning 5–10 min; sims: a set of fire patches | ⭐ **adopt patches = `FireState` spots on cell records** (thermal §3c decided the holder); ⛔ reject one big area entity (a fire must tie to the ground it burns, and go out piecewise) |
| spread (wind, materials) | real and good sims model it | ⛔ **not in v1** (thermal §3c fenced it here): a spot burns its time where it was lit; napalm's area is laid by the bomb, not grown. Spread = a later slice once v1 is seen |

## 3. Decisions — ✅ APPROVED `2026-11-19` (R-3111)

🔒 User, `2026-11-19`: *"F-9 lean approved, numbers fine."* ⇒ F-9 as leaned (incendiary allowed for military forces, off in a police / civil scenario; never released with a civilian in the cone or the ellipse) and F-3 / F-5's numbers stand; the other rows were engineering leans the user did not contest.


| # | question | ⭐ lean | what would change it |
|---|---|---|---|
| **F-1** | how a flamethrower burst works | a fire intent like any other (the dispatcher, ROE, ammo — fuel counts as rounds) ⇒ on SimHost `FireProcessingSystem` spawns **no round** for a `Flamethrower`. ⭐ **No component of its own** (user, `2026-11-19`: *"does this need any new component?"*): the jet IS the active mount's burst record — `WeaponPosture` (aim, `ActiveMount`) + `WeaponAmmo` (`LastShotAtOf`, `BurstStartedAtOf`) + the munition's `WarheadDto` — read by ONE reader, **`FlameJets.TryGet`** (built, §6); `FlameSystem` (Health owner side) applies the CONE each tick while it is lit | a scenario where a flame must arc over a wall (then: a short ballistic stream — v2) |
| **F-2** | the cone test | `FlameCone` pure law (the `AreaEffect` sibling): reach + half-angle; stopped by a wall / closed door / hull on the line (`LineOfFire` + `BarrierTransmission` = 0 for flame); ⭐ an OPENING passes it — the flame enters a room through a window or a door (its classic use) | — |
| **F-3** | what ignites, and when | ⭐ ONE `Ignition` rule: exposure (s × intensity) per target ≥ threshold — man 0.3 s · soft vehicle / wagon 1.5 s · building panel of a burning material (wood, thatch) 2 s · ground of grass / dense vegetation 1 s; ⭐ the stream's END always leaves a burning-fuel spot (~30 s) whatever the surface | armour: a heavy-armoured hull does NOT ignite (its crew is stressed; engine-deck fire = v2) |
| **F-4** | a burning MAN | not a `FireState` holder (thermal §3b rejected fire in person state for THINGS; a man is the opposite case): a person effect **Burning** until-time — ⭐ BUILT as `EffectState.BurningUntil` + `HitEffect.Burning` (appended; `dtEffectState` carries it) — (~6 s, rolling on the ground ends it early — v2) ⇒ `BurnSystem` burns him each second like a body in a spot; he panics (F-8) | — |
| **F-5** | napalm | `WarheadKind.Incendiary` (appended, 8); a `Bomb` released by the existing cue; on impact lays spots in an ELLIPSE along the flight line (TKB `AreaLengthM` × `AreaWidthM`, e.g. 80 × 25 m), each on its cell's record, `BurnSeconds` (e.g. 300 s), intensity 1; plus the impact's fireball = one exposure of 1 s to everything inside; a big fire's smoke = an `AreaEffectCloud` | — |
| **F-6** | the TKB | weapon: `WeaponCategory.Flamethrower` (appended, 16); munition: `FlameRangeM`, `FlameHalfAngleDeg`, `FlameIntensity`, `BurnSeconds`, and fuel as the magazine (seconds of flame); napalm: `Incendiary` warhead + `AreaLengthM` / `AreaWidthM` / `BurnSeconds` | — |
| **F-7** | materials | `TerrainMaterial` gains ONE optional `BurnSeconds` (materials.json); default from `ThermalClass` (wood 600 s, grass / dense-vegetation 120 s, others 0 = does not burn) | a terrain needing a burning class that has no thermal class |
| **F-8** | fear | `StressSystem` gains three causes: **in a flame** (= Hit, 0.25) · **a flame seen within 30 m** (per second, like *heard close*) · **a burning friend** (= friend down × 1.5) | — |
| **F-9** | the ROE | ⭐ a scenario / force rule **`IncendiaryAllowed`** (default ON for military forces, OFF in a police / civil scenario); and like Protocol III: a flame is never released when a civilian is inside the cone or a napalm ellipse would cover one (the dispatcher's hold, as `NoHarm`) | the user prefers it OFF by default |
| **F-10** | the look | `Hrot.Look` `EffectRules`: a jet effect (new `EffectKind.FlameJet`, the only new kind — built) drawn from `FlameJets.TryGet`; burning spots = the existing **Fire** + **Smoke** kinds (the wreck path); a dead ground fire = the `BurnedArea` scorch. DIS: the munition's DIS type says incendiary; ⚠ the SISO detonation-result code for a flame / incendiary burst is NOT pinned (`NED_DDS_Protocol` §Detonation result lists none) — v1 sends 5 *Detonation* with the munition type, to be checked against SISO-REF-010 | the SISO list names an incendiary result |
| **F-11** | who uses it | ⭐ behaviors: a squad's flamethrower man — "clear a bunker / room through its opening" (the obvious drill) and the vehicle flame tank; the AIR lane: napalm through its existing bomb attack; the FUN pack: a dragon's breath = a `Flamethrower` mount on the dragon carrier (CE-4634) | — |
| **F-12** | the parallel rule | cone and ignition run in a SERIAL pass on the Health owner (few jets a frame); writes go to each holder's owner as today (a spot ADDED with its final value, D-31); ⭐ exposure is NOT a component: `FlameSystem` keeps it in its own per-target buffer, cleared on a new world, not recorded — a seek or a branch in the middle of a burst restarts a count of ≤ 2 s (the fires and burning men it caused ARE recorded) | a measured cost (hundreds of jets) |

| rejected | the one fact that killed it |
|---|---|
| each droplet a projectile entity | ~60 rounds a second per thrower through the round machinery for an effect that is a volume |
| an ignition CHANCE per tick | dice break the any-thread-count determinism and R-212 |
| one area entity for a napalm strike | it cannot go out piecewise, and it ties to no ground / building it burns |
| fire spread in v1 | thermal §3c fenced it; nothing measured needs it yet |
| `FireState` on a person | a man moves, rolls, dies — his burning is an effect with an until-time, not a set of spots |

## 4. UML

### 4a. Classes

```mermaid
classDiagram
  direction LR
  class FireState { <<exists>> +Count +X Y Z Radius Since Seconds Intensity[8] }
  class BurnSystem { <<exists, Health owner>> +DeathCrossings() +BurnBodies() }
  class FireProcessingSystem { <<exists, SimHost>> +Flamethrower spends fuel, no round (new arm) }
  class WeaponPosture { <<exists, replicated>> +Kind +Target +Point +ActiveMount }
  class WeaponAmmo { <<exists, replicated>> +LastShotAtOf(m) +BurstStartedAtOf(m) +LoadedOf(m) }
  class FlameJets { <<built, pure reader>> +TryGet(world, unit, now) Jet }
  class FlameCone { <<new, pure law>> +Contains(target) +Reach(line) }
  class FlameSystem { <<new, Health owner, serial>> +ApplyJets() +ApplyNapalm() }
  class Ignition { <<new, pure rule>> +Exposure(kind) +Threshold(kind, material) }
  class EffectState { <<exists, replicated>> +BurningUntil (built, appended) }
  class AreaEffect { <<exists, pure law>> }
  class CellRecordSystem { <<exists>> }
  class BuildingDamage { <<exists>> }
  class TerrainMaterial { <<exists>> +BurnSeconds (new, optional) }
  class WarheadDto { <<exists>> +Incendiary kind, AreaLengthM, AreaWidthM, BurnSeconds (new) }
  class StressSystem { <<exists>> +InFlame, FlameSeen, BurningFriend (new) }
  FireProcessingSystem --> WeaponAmmo : a fuel shot
  FlameJets --> WeaponPosture : aim
  FlameJets --> WeaponAmmo : lit?
  FlameJets --> WarheadDto : reach, cone
  FlameSystem --> FlameJets : reads
  FlameSystem --> FlameCone : uses
  FlameSystem --> Ignition : uses
  FlameSystem --> FireState : adds spots
  FlameSystem --> EffectState : sets BurningUntil
  FlameCone ..> AreaEffect : sibling law
  Ignition --> TerrainMaterial : reads
  FireState --> CellRecordSystem : held on a cell record
  FireState --> BuildingDamage : held on a building record
  BurnSystem --> FireState : burns bodies in spots
  BurnSystem --> EffectState : burns a Burning man
  StressSystem --> FireState : sees
```
*What the picture shows that prose hid:* only three boxes are new (`FlameCone`, `Ignition`, `FlameSystem`) and one reader is built (`FlameJets`) —
none of them stores anything: the jet is read off the replicated weapon state, fire stays in `FireState` on its three existing holders, a burning
man in `EffectState`. ⭐ **No new component** (user, `2026-11-19`).

### 4b. Sequences — a flamethrower burst; a napalm strike

```mermaid
sequenceDiagram
  participant C as CGF brain (the flamethrower man)
  participant D as WeaponDispatcher (CGF)
  participant S as FireProcessingSystem (SimHost)
  participant F as FlameSystem (Health owner)
  participant H as holders (FireState)
  participant B as BurnSystem (Health owner)
  C->>D: fire at the room's window (ROE: IncendiaryAllowed, no civilian in the cone)
  D->>S: fire intent (ammo = fuel seconds)
  S->>S: Flamethrower ⇒ no round: a fuel shot (WeaponAmmo last shot, replicated)
  loop each tick while the jet lasts
    F->>F: FlameCone: men, hulls, panels, ground the jet reaches (through openings)
    F->>F: FlameJets.TryGet lit ⇒ the cone, then its own exposure buffer += dt × intensity, the Ignition threshold crossed?
    F->>H: ADD a spot (vehicle / building record / cell record), final value
    F->>F: a man crossed ⇒ Burning until now + 6 s
  end
  F->>H: the stream's end: a burning-fuel spot (30 s)
  loop every whole second
    B->>B: bodies in spots, Burning men: −10 % × intensity
  end
```

```mermaid
sequenceDiagram
  participant A as aircraft brain (air lane)
  participant X as AimAndFireExecutor (bomb cue)
  participant S as FireProcessingSystem (SimHost)
  participant F as FlameSystem (Health owner)
  participant R as cell records
  A->>X: attack the treeline with napalm
  X->>S: release at the cue (BombBallistics — exists)
  S-->>S: the bomb falls (the round machinery — exists)
  S->>F: impact of an Incendiary warhead (detonation event)
  F->>F: fireball: 1 s exposure to everything in the ellipse
  F->>R: spots along the ellipse, each on its cell's record (BurnSeconds)
  F->>S: a smoke AreaEffectCloud over it
  R-->>R: each spot goes out by itself ⇒ a BurnedArea mark
```
*What the two pictures show that prose hid:* the flamethrower never makes a round, the napalm bomb IS a round until it lands; both meet in the
same `FlameSystem` → `Ignition` → holder path, so a dragon, a flame tank and a bomb cannot burn things differently.

### 4c. Modules — who registers each system, on which node, who calls it each frame

```mermaid
graph TD
  subgraph CGF["CGF (brains)"]
    BR["BrainTick — the behaviours (behaviors' slice)"]
    WD["WeaponDispatcherSystem — exists"]
    ST["StressSystem — exists, +3 causes"]
  end
  subgraph SIM["SimHost"]
    FP["CombatModule → FireProcessingSystem — exists, +Flamethrower arm (a fuel shot, no round)"]
  end
  subgraph HO["the HEALTH OWNER of each entity (HealthApplication capability, any node — LiveSimulationPlan)"]
    FS["FlameSystem — NEW, after the damage, before BurnSystem"]
    BS["BurnSystem — exists"]
  end
  subgraph MAP["every map host"]
    LK["Hrot.Look EffectRules → the map — exists, + the FlameJet kind"]
  end
  BR --> WD --> FP
  FP -->|"WeaponAmmo + WeaponPosture / detonation (replicated)"| FS
  FS --> BS
  FS -->|"FireState (replicated)"| LK
  FS -->|"FireState (replicated)"| ST
```
*What the picture shows that prose hid:* `FlameSystem` must sit in the `HealthApplication` capability (declared only by `LiveSimulationPlan`, the
same place `BurnSystem` lives) — a system registered by a pack instead would never run on the node that owns a target's Health.

## 5. Slices — with their scenarios (R-4277)

| slice | what | scenarios (each with `checks.json` expect rows) |
|---|---|---|
| **FL-0** ✅ | the DATA the look reads (built `2026-11-19`, §6): `EffectState.BurningUntil` + `HitEffect.Burning` (and the wire), `WeaponCategory.Flamethrower`, `WarheadKind.Incendiary` + the warhead's flame fields, `EffectKind.FlameJet`, `TerrainMaterial.BurnSeconds`, the reader `FlameJets.TryGet` | rails only (`FlameJetsTests`, `BodyPartReplicationTests.CE3219_F3_*`, `TerrainWorldTests.CE4635_*`) |
| **FL-1** | `FlameCone`, `Ignition`, `FlameSystem` (its exposure buffer) — a TEST weapon only; rails per rule | `fl-cone-hits-what-it-reaches` (a man in the cone burns, one behind a wall does not, one at a window's line does) |
| **FL-2** | the flamethrower in the TKB (man-portable + a flame-tank mount), the ROE rule, the look (ui: the `FlameJet` kind, §6) | `fl-clear-the-bunker` (a squad burns a bunker through its opening; the defenders burn or break; no civilian hurt) |
| **FL-3** | napalm: the `Incendiary` warhead, the ellipse, cell-record spots, the smoke cloud, the scorch | `fl-napalm-treeline` (the strike burns the treeline's men and its vegetation for its time; a scorch is left; vehicles 50 m away untouched) |
| **FL-4** | buildings and materials: `BurnSeconds`, a roof / facade fire on the building record | `fl-thatched-village` (the fun-pack-shared roof fire; the stone house does not burn) |
| **FL-5** | fear (the three causes) + behaviors' drills (behaviors' slice, against FL-1…FL-3) | covered by FL-2 / FL-3 rows (breaks counted) |
| ⏳ later | spread by wind and material; an engine-deck fire on armour; rolling to put out a burning man; the dragon (CE-4634) | — |

⛔ **Nothing is built until the user approves.** The questions that need the user: **F-9** (the ROE default) and whether **F-3**'s thresholds and
**F-5**'s napalm footprint read right; the rest are engineering leans.

## 6. The look contract — what a renderer reads, by code name *(FL-0 built `2026-11-19`; for ui's handoff)*

| what to draw | read | where it is, on every node | ⭐ the rule |
|---|---|---|---|
| a **flame jet** | `Fdp.Toolkit.Combat.FlameJets.TryGet(world, unit, now, out Jet jet)` | `WeaponPosture` + `WeaponAmmo` (replicated) + the TKB | lit while it returns true (≤ `FlameJets.LitSeconds` 0.25 s after the last fuel shot); from the muzzle of mount `jet.Mount` toward `jet.AimPoint` (its `Target`'s position when it has one), `jet.RangeM` long, `jet.HalfAngleRad` wide, brightness `jet.Intensity`, ramp-up from `jet.BurstStartedAt`. ⚠ A wall shortens it in the SIMULATION (the cone law, FL-1); v1 draws the full reach |
| a **burning spot** (a vehicle, a wagon, a building, the ground) | `Fdp.Toolkit.Perception.Signatures.FireState` — `Count`, `Get(i)` → `FireSpot` {`X`,`Y`,`Z`, `Radius`, `Since`, `Seconds`, `Intensity`}, `IsBurning(now)` | on the holder entity (replicated `dtFireState`) | each spot burning at `now` = flames sized by `Radius`, brightness `Intensity`; ⭐ the frame: a VEHICLE's spots are in its own frame (they move with it); a building record's and a cell record's spots are in their record entity's frame (`SimTransform`). ⛔ Today's wreck rule (`EffectSystems.cs:422`: one Fire + Smoke at the hull centre, on a vehicle only) is replaced by this rule for every holder |
| a **burning man** | `Fdp.Toolkit.Combat.Effects.IsBurning(view, man, now)` (`EffectState.BurningUntil`) | on the person (replicated `dtEffectState`) | flames on the body while true; `PersonLook` (ui) should expose it beside its other states |
| a **big fire's smoke** (napalm) | the strike's `AreaEffectCloud` entity | exists, replicated, drawn today | nothing new — a single spot gets only a small smoke |
| **scorched ground** | `GroundHeatMarks` items of kind `BurnedArea` (thermal §4b) | the terrain cell's record entity | a dark ground decal sized by the mark's length × width; today the marks drive only the thermal picture |
| the **sound** of a burst *(added `2026-11-19`, answering ui's NOTE)* | `Fdp.Toolkit.Tkb.Domain.SoundSourceClass.Flame` (9) — the shooter's `AcousticEmitter.FiringClass` | the TKB (`FlamethrowerSoldier`: `FlameRoarRange` 200 m, no detonation) | ⭐ ONE ROAR, not N shots: `SoundEmissionSystem` puts a Flamethrower mount's fuel shot into the hearing ring at most once per `FlameRoarSeconds` (1 s, gate `AcousticEmitter.RoarTimeLeft` — a component, so a restore roars where the first run did); a rifle's shots stay one each. The AI treats it as weapon fire (`StressSystem.IsFireClass`, a civilian's fear at the heavy-weapon impulse). ui's audio plays a roar for this class, held while `FlameJets.TryGet` is lit |
| the effect's **data** | `Fdp.Toolkit.Tkb.Domain.EffectKind.FlameJet` (8) | the TKB effects (`EffectTkbCatalog`) | ui adds its default visual (colour, size, flicker) and the `EffectRules` row; a spot's size class from its radius |

⚠ Not for the look: `WeaponCategory.Flamethrower`, `WarheadKind.Incendiary`, the warhead's `FlameRangeM` / `FlameHalfAngleDeg` / `FlameIntensity` /
`AreaLengthM` / `AreaWidthM` / `BurnSeconds`, `TerrainMaterial.BurnSeconds` — the simulation's (FL-1…FL-4); `FlameJets` already reads the ones a
renderer needs.


## 7. As built — FL-1 the cone, ignition, `FlameSystem` *(backend, `2026-11-19`)*

| piece | as built |
|---|---|
| **`FlameCone.Contains`** (`Combat/FlameRules.cs`) | ahead of the muzzle, within the reach, within the cone — never thinner than `StreamRadiusM` 0.5 m (the stream near the muzzle) |
| **`Ignition`** (same file) | `Of(world, e)` ⇒ `Person` (pedestrian / quadruped) · `SoftVehicle` · `None` (aircraft, not a vehicle, or ⭐ an ARMOURED hull: side armour ≥ `ArmorModel.SoftSkinArmourMm` 40 — the ONE soft-skin line the blast already uses, instead of a second number); thresholds 0.3 s / 1.5 s; a burning man 6 s; a vehicle fire the munition's `BurnSeconds`, else 120 s; a stay broken > 1 s restarts |
| **`FlameSystem`** (`Combat/Systems/`, `HealthApplication` capability, just before `BurnSystem`) | for each unit whose `FlameJets.TryGet` is lit: from `ShotOrigin.Eye` along the aim, every live man / vehicle in the cone with a clear EQS sight line (`EqsTerrainSight.Sight` — walls and hulls stop, openings pass; a vehicle's line is judged to just short of its own box) gains exposure × the jet's intensity; at the threshold, on the Health owner: a man ⇒ `Effects.Apply(Burning)` (`EffectState` added with its final value when absent); a soft vehicle ⇒ a `FireState` spot (its own frame, half-length + 1.5 m, as a wreck's). Exposure lives in the system's own buffer (F-12) |
| **`BurnSystem`** | + a man with `BurningUntil` ahead burns at full intensity each whole second |
| **`FireProcessingSystem`** | a `Flamethrower` mount's intent spawns NO round: it answers a fired `WeaponFireNotification` (no `Round`, `Quantity` 1, its direction × `FlameStreamMps` 40) so the brain's ledger clears (Q94 A-1) |
| rails | `FlameSystemTests` (a man lit after 0.3 s not 0.2; outside the cone / beyond the reach never; a car lit after 1.5 s and hiding the man behind it — 🔴 red-proved by dropping the sight test; an armoured hull never; a burning man −10 % a whole second) · `FlameJetsTests` · `BurnSystemTests` |

| ⛔ deviation from §5 — and why | |
|---|---|
| ~~FL-1's scenario moved to FL-2~~ | ⛔ REVERSED (user, `2026-11-19`: *"the feature is not done until it has a testing scenario"*): FL-1 ships the man-portable flamethrower TYPE (`UrbanCombatTkbCatalog.TkbFlamethrowerSoldier` 2022, his fuel `MunitionTkbCatalog.TkbFlameFuel` 6069: 40 m, 6°, 60 s, 10 shots a second, 90 shots) and **`fl-flamethrower-cone`** — 7 / 7, golden captured and repeating, and 7 / 7 under the parallel checks (read check + world guard). The flame tank and the ROE rule stay FL-2 |
| ⭐ found BY the scenario, fixed | ① a mount with no loadout leaves `WeaponAmmo.Load0` 0 (the mount's own round) ⇒ `FlameJets` read no warhead — it now falls back to the mount's munition (rail `AMountWithNoLoadout_*`, red-proved); ② the barrel-heat model held the flamethrower "too hot" after 0.7 s (10 fuel shots a second) ⇒ `BarrelHeat`: a flamethrower has no barrel; ③ a man lit once burned 6 s and LIVED while the jet still played on him ⇒ each tick past the threshold extends his burning (the ignition counts once) |
| "the stream's END leaves a burning-fuel spot" (F-3) | ⏳ with **FL-3**: a ground spot needs the cell-record holder napalm builds |

## 7a. As built — FL-2 the ROE, the civilian hold, the flame tank *(backend, `2026-11-19`, CE-3486)*

```mermaid
sequenceDiagram
  participant B as brain (AimAndFire / FireAtPoint executor)
  participant F as ForceLevels
  participant L as LineOfFire
  participant M as muscle (FireProcessingSystem)
  B->>F: Permits (force level) then IncendiaryPermits(ammo, mount)
  F-->>B: RoeOf.Incendiary down the chain — Forbidden ⇒ HoldIncendiary, nothing spent
  B->>L: BlockedByNeutral (the bullet's line) or NeutralInFlame (the flame's reach and cone)
  L-->>B: a neutral in it ⇒ HoldNeutralOnLine, nothing spent
  B->>M: WeaponFireIntent — a fuel shot (the jet lights from the burst record)
```
*What the picture shows that the prose hid:* both F-9 holds are on the BRAIN, before a fuel shot is spent — the jet lights from the brain's own
round count (`WeaponAmmoMirrorSystem`), so a muscle refusal (where `Masked` lives) would have come after the flame was already lit.

| piece | as built |
|---|---|
| **`Roe.Incendiary`** (`RoeIncendiary`: `IncendiaryUnset` ⇒ allowed · `IncendiaryForbidden` · `IncendiaryAllowed`) | appended to `Roe`, `SetRoeEvent`, `SavedRoe` (so the scenario's `Roe` block and the replicated brain intent carry it — no IDL change), `RoeSystem`, `BrainHandOverSystem`, `BehaviorProfileDto.DefaultRoeIncendiary`, the operator wire (`RoeDirectiveJson` `"Incendiary"`), the editor and `/entities/{id}` brain view; read by `RoeOf.Incendiary` down the chain of command like every ROE field. ⭐ A police / civil force needs nothing new: an incendiary round is LETHAL (`Armament.IsLethal`), so its NonLethal cap holds it already |
| **`ForceLevels.IncendiaryPermits`** | an incendiary munition (warhead `Incendiary`, the loaded or the mount's own) is refused where the ROE forbids it — ⚠ self-defence does NOT lift it; asked at both places a round leaves (`AimAndFireExecutor.HoldOf` ⇒ `ActionReason.HoldIncendiary`, appended; `FireAtPointExecutor`) and by `AllowsMount`, so the weapon choice drops a forbidden flamethrower and a flame tank fights with its coax |
| **`LineOfFire.NeutralInFlame`** (Protocol III's rule) | ⭐ ONE rule with AW-20's neutral-on-the-line (`NeutralOnLine`, the shared per-frame body grid, 0 B): the line run to the jet's FULL REACH (a flame does not stop at its target) with the cone as the spread (tan of the half-angle); held as `HoldNeutralOnLine` at the three AW-20 sites |
| **the M67 flame tank** (`TkbEntityTypes.Tank_FlameM67` 117, DIS 1.1.225.1.20) | an M48 hull and turret: mount 0 a turret flamethrower (600 fuel shots, 10 a second), its fuel `MunitionTkbCatalog.TkbTankFlameFuel` 6070 (60 m, 5°, 60 s); the coax and smoke dischargers kept; side armour 76 mm ⇒ its own hull never catches fire; heard as `SoundSourceClass.Flame` |
| rails | `AimAndFireExecutorTests.CE3486_AFlamethrower_IsHeld_WhileANeutralIsAnywhereInItsFlame` (🔴 red-proved: the flame stopped at the target) · `CE3486_TheRoesIncendiaryRule_ForbidsAFlame_DownTheChain_AndTheWeaponChoiceDropsIt` (🔴 red-proved: the rule always true) · `TacticalIntentIngressTranslatorTests.CE3251_*` (the wire carries `Incendiary`) |
| scenarios | ✅ `fl-clear-the-bunker` (4 / 4): the tank flames a window of the CQB house; the man inside on its line is lit at 0.5 s and dies; the man just inside the wall, in the cone but behind brick, never burns · ✅ `fl-roe-holds` (9 / 9): each hold beside a CONTROL given the same order — the flamer with a civilian beyond his target never fires (his control does, and lights his target); the tank whose ROE forbids incendiaries never spends fuel (its control does) |

| 📐 learned by the scenarios — for the drills (FL-5, behaviors) | |
|---|---|
| ⭐ **a flame clears a building by being thrown INTO THE OPENING** (`FireAtPoint`, mount 0, at the window) — it does not need to see who is inside | 📌 `FireAtTarget` at a man inside never engaged: the tank must see him first, and a man 4 m inside reads "not seen" |
| ⚠ **the weapon choice prefers the coax to the flamethrower against a man** in the open (measured: 5 coax rounds, target dead at 0.7 s) | ⇒ when to burn is the DRILL's decision (FL-5), not the weapon scorer's; ⛔ not changed here |
| a window's opening `at` is its START edge along the wall from its first corner (`TerrainOpening.At`) | 📌 the first placement hit brick — `/perception/los` names the panel a line crosses |
| an unbroken GLASS pane passes sight (transmittance 1) and so the flame | a v2 question: should a flame break the pane (GW's shatter) |

## 7b. FL-3 napalm — plan and AS BUILT *(backend, `2026-11-19`, CE-3487; `build-state: BUILT` — as built in the table at the end of this section; where it differs, the as-built wins)*

```mermaid
classDiagram
  direction LR
  class DetonationNotification { <<exists, SimHost>> +Ammo +Hit +Travel }
  class NapalmSystem { <<new, DamageAssessmentModule>> +the ellipse along Travel }
  class DamageAssessedEvent { <<exists, crosses nodes>> +Effect Burning +EffectSeconds }
  class HealthApplicationSystem { <<exists, Health owner>> +Effects.Apply }
  class GroundFireEvent { <<new event>> +FireSpot in WORLD metres }
  class CellRecordSystem~TRecord,TItem~ { <<exists, CE-5000>> +IsRecord(e) (new hook) +AfterApply (new hook) }
  class GroundFireSystem { <<new>> CellRecordSystem~FireState,FireSpot~ +a spot gone out ⇒ BurnedArea }
  class FireState { <<exists>> +ICellRecord~FireSpot~ (new) +RecordCellX/Y (appended, owner-local) }
  class BurnSystem { <<exists, Health owner>> +bodies in any holder's spots }
  class AreaEffectClouds { <<exists>> +Request(smoke) }
  class GroundHeatMarkEvent { <<exists>> +BurnedArea }
  DetonationNotification --> NapalmSystem : an Incendiary warhead with an area
  NapalmSystem --> DamageAssessedEvent : the fireball — each man in the ellipse
  DamageAssessedEvent --> HealthApplicationSystem
  NapalmSystem --> GroundFireEvent : 3..n spots along the flight line
  NapalmSystem --> AreaEffectClouds : the smoke
  GroundFireEvent --> GroundFireSystem
  GroundFireSystem --|> CellRecordSystem~TRecord,TItem~
  GroundFireSystem --> FireState : on the cell's record entity (TKB 7210)
  GroundFireSystem --> GroundHeatMarkEvent : a spot gone out
  BurnSystem --> FireState : reads
```
*What the picture shows that the prose hid:* napalm adds ONE decider (`NapalmSystem`) and ONE writer (`GroundFireSystem`), and the writer is
the existing per-cell record writer (ruling 9 — CE-5000's one implementation), not a fourth copy; every other box exists. The fireball reaches a
man through the damage event that already crosses nodes, so it lands on whichever node owns his Health.

| decision | ⭐ lean (engineering — F-5's numbers stand) | why / what would change it |
|---|---|---|
| **N-1** the holder of ground fire | the CELL record (TD-6, 64 m cells, `GroundDamages.Anchor`), made by `CellRecordSystem` with `FireState` AS the record (`ICellRecord<FireSpot>`; the cell kept in two appended owner-local fields — not on the wire: only the owner writes) | ⛔ a new `GroundFire` component — a second fire component beside `FireState`, which `BurnSystem`, the look and the thermal sensor would each have to learn |
| **N-2** a burning vehicle is not a record | `CellRecordSystem` gains a `IsRecord(e)` hook; the fire writer accepts only its own TKB type (7210) | a vehicle's `FireState` would otherwise read as cell (0, 0) |
| **N-3** where it is decided | `DamageAssessmentModule` (SimHost), after `AreaEffectSystem`, beside the crater writer — the detonation's node | the effect on a man crosses nodes as a `DamageAssessedEvent` (`Effect = Burning`), exactly as a stun does |
| **N-4** the ellipse | along the round's `Travel` (the flight line), `AreaLengthM` × `AreaWidthM`; spots `n = round(L / W)` along the axis, radius `W/2 × 1.2`, each burning the warhead's `BurnSeconds` | — |
| **N-5** the fireball | every person inside the ellipse is set alight (F-3's one 1 s exposure crosses a man's 0.3 s, not a hull's 1.5 s — vehicles burn by standing in the spots) | — |
| **N-6** the scorch | a spot gone out ⇒ one `BurnedArea` heat mark at its place (the owner, once: the spot's seconds set to 0 after) | — |
| **N-7** the ROE | `IncendiaryPermits` holds a napalm release already (it asks the round's warhead); ⭐ the civilian hold = a neutral person inside the ellipse at the impact point (F-9) | — |
| **N-8** the delivery | a Mk 77 firebomb (TKB munition 6071) on an A-10 variant, released by the existing `AirPlatformStrike` | the air lane's own napalm aircraft, when it has one |

Scenario `fl-napalm-treeline`: the strike burns the treeline's men and leaves the ground burning for its time; a scorch is left; vehicles 50 m away untouched.

| ⭐ as built (`2026-11-19`) | |
|---|---|
| the plan above | ✅ built as drawn: `NapalmSystem` + `GroundFireSystem` in `DamageAssessmentModule`; `FireState : ICellRecord<FireSpot>` (`RecordCellX/Y` appended, owner-local); `CellRecordSystem` gained `IsRecord` and `AfterApply`; the record type `GroundFireTkb` 7210 (hidden from the palette; the 3-D body layer skips it — ui's file, one line); the event `GroundFireEvent` (id 5113) |
| ⭐ found by a rail | `GroundHeatMarkRules.Leaves` took only a vehicle STAND (≥ 60 s, engine on) — a 50 s fire left no scorch. ✅ a `BurnedArea` mark needs only a size (a fire scorches however briefly it burned); the stand rule stays a vehicle's |
| ⭐ added, found by the scenario | the burst is written into the combat report's `DetonationLog` (`Warhead` "Incendiary, 80 x 25 m ellipse") — `AreaEffectSystem` logs only bursts with blast or fragments, so the scenario's `blast` cue saw none |
| N-7 | `LineOfFire.NeutralInNapalm` at both release gates (`AimAndFireExecutor.HoldOf` after the release cue; `FireAtPointExecutor.ShootAtPoint`) ⇒ `HoldNeutralOnLine`; the shared body grid walks the axis padded by the half-width, the exact `NapalmSystem.InEllipse` judges |
| N-8 | the A-10 definition takes its bomb as a parameter: `Jet_AttackA10` (405, Mk 82) and `Jet_AttackA10Napalm` (**410** — the aircraft block; DIS specific 1) with the Mk 77 (`MunitionTkbCatalog.TkbMk77Firebomb` 6071: 80 × 25 m, 300 s, a 30 m smoke cloud, no blast) |
| ⛔ deviation from §5's scenario | **`fl-napalm-strike`** on basic-desert, not `fl-napalm-treeline`: a vegetation's own burn time is FL-4's materials; ⭐ the GROUND fire is proved by its effect on a man who walks into it after the fireball (a record entity has no name a check could hold) |
| ⭐⭐ **found live `2026-11-25` (`CE-11057`, backend)** | ⛔ a napalm bomb that met the GROUND never burst: `WarheadRound.BitsOf` set `Area` only for blast / fragments (`HasAreaEffect`) or a cloud, and the Mk 77 has neither ⇒ it burst only by striking a BODY. The fixed-step regression passed because its bomb happened to clip Line Man 2; live, released on time, it landed 1.2 m on and ended `StoppedByTerrain` — no fireball, no ground fire. ✅ `WarheadDto.HasFireArea` (an incendiary with an area) ⇒ `Area` — it bursts where it lands like a Mk 82 (the gas round's CE-3239 fix, same shape). ⛔ Kept OUT of `HasAreaEffect`, which its other readers take as blast / fragments. Rail `WarheadFlightTests.CE11057_ANapalmBomb_BurstsOnTheGround_WhereItLands` |
| rails | `NapalmSystemTests.CE3487_*` (the ellipse along the flight line, the spots) · `GroundFireTests.CE3487_*` (the record in the anchor's frame, never a burning car; one scorch per spot) · `AimAndFireExecutorTests.CE3487_ANapalmBomb_*` — each red-proved |
| scenario | ✅ `fl-napalm-strike`: the firebomb released (19.7 s) and bursting; the three line men lit (27.5 s) and dead (32 s); the Late Man — never in the fireball — burned by the ground fire (84 s); the Far Car 50 m off untouched |

## 7c. FL-4 buildings burn — plan and AS BUILT *(backend, `2026-11-19`, CE-3488; `build-state: BUILT` — as built in the table at the end of this section; where it differs, the as-built wins)*

```mermaid
classDiagram
  direction LR
  class FlameJets { <<built>> +TryGet }
  class StructureFlameSystem { <<new, DamageAssessmentModule>> +a burnable panel in the cone, clear line ⇒ exposure per building }
  class NapalmSystem { <<built>> +a burnable building in the ellipse (new) }
  class BuildingFireEvent { <<new event>> +Building +spot in WORLD metres }
  class BuildingDamageSystem { <<exists, CE-4391>> +ApplyFire (new, beside ApplyWindow) }
  class BuildingDamage { <<exists, record per building>> }
  class FireState { <<exists>> +on the building record (TD-6's second holder) }
  class TerrainWallPanel { <<exists>> +Material.BurnSeconds (FL-0) +Building }
  class BurnSystem { <<exists>> +bodies in any holder's spots }
  StructureFlameSystem --> FlameJets
  StructureFlameSystem --> TerrainWallPanel
  StructureFlameSystem --> BuildingFireEvent
  NapalmSystem --> BuildingFireEvent
  BuildingFireEvent --> BuildingDamageSystem
  BuildingDamageSystem --> BuildingDamage
  BuildingDamageSystem --> FireState : added on the building's record (final value)
  BurnSystem --> FireState
```
*What the picture shows that the prose hid:* the building record's writer already queues three kinds of item while its entity is being made
(breaches, a collapse, windows); a fire is the fourth, written the way a window is — no second building-record writer.

| decision | ⭐ lean | why |
|---|---|---|
| **B-1** the holder | `FireState` on the building's damage record (TD-6), added by `BuildingDamageSystem.ApplyFire` (or born with it); ONE spot per building in v1: the footprint's centre, radius to its farthest corner, its material's `BurnSeconds`, in the record's frame (`WallGroups.Anchor`) | the men inside burn by `BurnSystem`'s one rule; a room-by-room spread is v2 |
| **B-2** the flame igniter | `StructureFlameSystem` (SimHost's `DamageAssessmentModule`, beside the record writer — so the event never crosses nodes): a lit jet (`FlameJets`, replicated) whose cone holds a point of a BURNABLE panel (`Material.BurnSeconds > 0`) with a clear line to just short of it gains exposure on that building; ≥ `Ignition.BuildingSeconds` (2 s, F-3) ⇒ a `BuildingFireEvent`; its own buffer, cleared on a new world | ⛔ in `FlameSystem` (the Health owner, any node) the event would be lost where no record writer runs |
| **B-3** the napalm igniter | `NapalmSystem`: a building with a burnable panel whose footprint centre lies in the ellipse (grown by its radius) burns | — |
| **B-4** the materials | a `timber` wall material (thermal class `wood` ⇒ 600 s) and a `timber-house` template; brick, concrete and stone stay unburnable | no building in the repo burns today — every template is brick or concrete |
| **B-5** the scenario | `fl-timber-house` (⛔ not `fl-thatched-village`: no thatch material; the same test): on basic-desert, a placed timber house and a placed brick shed, a man in each, a flamer on each; the timber house burns and its man dies, the shed never burns and its man lives | the houses are placed by the scenario (`TerrainFeature.House`), so no terrain changes |

| ⭐ as built (`2026-11-19`) | |
|---|---|
| B-1 | ✅ as drawn: `BuildingFireEvent` (id 5114, `TerrainEventIds.BuildingFire`; the spot in WORLD metres) → `BuildingDamageSystem.ApplyFire`: an existing record gains ONE spot (in its frame, `WallGroups.Anchor`) unless it already burns; a record still being made queues it (`Pending.LaterFires`, the fourth queued kind); no record yet ⇒ the creation request is BORN holding the `FireState` and no breach. `Ignited` counts them |
| B-1 the one rule | `Terrain/BuildingFires.cs`: `BurnSecondsOf` (the most burnable wall's `BurnSeconds`) · `Extent` (footprint centre, radius to the farthest corner) · `TryOf` (the event; Z a metre above the floor) · `Burnable` / `BurnablePanels` (built once per world, per thread) — read by both igniters, so they cannot light a building differently |
| B-2 | ✅ `Combat/Systems/StructureFlameSystem.cs` in `DamageAssessmentModule` after `NapalmSystem`: per lit jet, each burnable panel's point nearest the jet's axis (`NearestToAxis`) in the `FlameCone`, sight line to 0.4 m short of it ⇒ exposure on its building (once per building per tick; the gap rule of `Ignition.ExposureGapSeconds`); `Ignition.BuildingSeconds` = 2 s ⇒ the event, exposure cleared |
| B-3 | ✅ `NapalmSystem.LightBuildings`: a burnable building whose footprint centre lies in the ellipse grown by its radius |
| B-4 | ✅ `materials.json` `timber` (thermal class `wood` ⇒ 600 s) · `assets/buildings/timber-house.building.json` (8 × 6 m). ⚠ the template is the terrain lane's area (assets/buildings) — named in the commit |
| B-5 | ✅ `scenarios/demos/weapons-and-fires/fl-timber-house`: the timber house's man burns (3 s) and dies (12 s), never caught by the jet itself (the walls stop it — the house's fire burns him); the brick shed's man is never hurt; both flamers spend fuel. Passes under the parallel checks (`HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`) with the same golden |
| rails | `BuildingFireTests.CE3488_*` (the burn time and the one spot; the record born holding the fire, once; 2 s on timber lights it, brick never) · `NapalmSystemTests.CE3488_*` (the burnable building in the ellipse, never brick, never one outside) — red-proved: the "already burning" test dropped (a second spot); the 2 s threshold cut (lit early); brick is guarded TWICE (the burnable-panel filter and `TryOf`'s 0 s refusal — each alone holds; both dropped ⇒ brick lit) |
| ⭐⭐ **found live `2026-12-11` (`CE-4870`, behaviors)** | ⛔ the Hut Flamer walked into the house he had lit and burned to death (58 s): once his `FireAtPoint` ended, the SOP's cover reaction (`FightFromCover`) asked the EQS for cover and got the timber house's west wall — (299.3, 301.1), 5.1 m from the B-1 spot (304, 303) r 5. Nothing kept any positional query out of a fire. ✅ `Combat/FireZones.cs` — every burning spot as a ground circle (`Centre` is the ONE formula; `BurnSystem` uses it); `EqsFilters.Run` (the one pipeline: the solver and the map's EQS verdict) rejects every POSITIONAL candidate within radius + `KeepOutM` (2 m), for every template, AFTER the keep-all fallback (no answer beats one into the flames); entity candidates untouched (a burning enemy is still a target). Rail `EqsFilterAndScoreTests.CE4870_APlaceInAFire_IsNeverAnAnswer_ForAnyPositionalQuery`; scenario row *the hut flamer is never hurt* |

## 8. The look — as ui builds it *(ui, `2026-11-19`; HANDOFF_Backend_To_Ui_Flame_Visuals; `build-state: BUILT` (ui, `2026-11-19`; as-built below, the design table under it is the plan and where they differ ⛔ the as-built wins); mockup [`UX/flame-visuals.svg`](../../UX/flame-visuals.svg), generated by `scripts/gen-flame-visuals-mockup.py`)*

### As built *(ui, `2026-11-19`; commits named in the report)* — ⭐ the five pictures are drawn; where the plan below says otherwise, THIS wins

| # | the plan said | as built — and why |
|---|---|---|
| 1 | `ResolveStateInto(List<Resolved>)` | ✅ as planned, but it **APPENDS** (does not clear): the draw passes call `ResolveInto(list)` (the effect entities) → `ResolveStateInto(list)` → sort. `EffectLayer.SortForDraw` is the one ordering (decals under, scorch under the impact decals, fire, smoke, the rest; in 2-D flames last) |
| 2 | a spot burns "forever when `Seconds` is 0" | ⛔ **SUPERSEDED.** `FireSpot.IsBurning` is `Seconds > 0 && Since ≤ now < Since + Seconds`, and `IsOut` is true for `Seconds ≤ 0` (the slot is free) — so a `Seconds` 0 spot is NOT burning and is not drawn; the renderer follows the simulation's rule, it does not invent one. A long fire is a long `Seconds` |
| 3 | size "by `EffectTkbCatalog` size class by radius" | the flames' size is **`0.7 × Radius`** (`EffectLayer.SpotSize`, clamped 0.3–8 m): a tank wreck (half-length 3.5 m + the burn's reach 1.5 m ⇒ radius 5 m) keeps the 3.5 m flames its old effect entity had; a napalm spot of radius 5–8 m burns 3.5–5.6 m high. Continuous, not a class: no table to keep in step. A spot's smoke is **0.3 × the flames**, 70 % opaque (a plume, not a column) |
| 4 | frames: a vehicle's spots rotated, a record's offset (two rules) | **ONE rule** (`EffectLayer.HolderPoint`): rotate by the holder's `SimTransform` rotation, then add its position — a building's / cell's record entity has an identity rotation, so for it that IS the offset. A holder with no transform: the point as stored. ⚠ A vehicle's spot **Z** is from the hull's origin (`SimTransform.Position`), as `BurnSystem` writes it (`z = 1`) — not from the top of the drawn box, which the old wreck rule used (`BodyTopOf`) |
| 5 | the wreck rule retires | ✅ `WreckSpawnSystem` is an **empty registered shell** (named by the map packs, the composition snapshots and the hosts' lists; deleting it is a separate pass over those names). Consequence: a wreck burns for its `FireState.Seconds` (a wheeled hull 10 min, a tracked one 30) and dies down over the last 30 %, no longer 60 s fire + 180 s smoke; its smoke is per spot and fades with it |
| 6 | the jet: `RangeM` long | the jet runs from the muzzle (`MuzzleOf(unit, jet.Mount)`) toward `AimPoint` and is **`min(distance to the aim point, RangeM)` long** (the full `RangeM` when the aim point is within 0.5 m of the muzzle): the stream ends at what it is aimed at instead of overshooting it. 64 puffs, each on a 0.35 s loop along the jet, offset round the axis inside the cone (`HalfAngleRad`), the head racing out over 0.2 s (`JetRampSeconds`); yellow → orange → soot. Presentation-only extras on `Resolved` (`Extent`, `HalfAngle`, `Rect`, `Heading`) — no sim field, no component |
| 7 | `EffectRules` row | **the row is a SUPPRESSION** (coordinator addition after backend's FL-1): `EffectRules.ForShot` returns nothing for a shot whose mount `Category == WeaponCategory.Flamethrower` — no muzzle flash, no firing blast; the fuel shot is a normal fired `WeaponFireNotification` (600 a minute, no round), so without it the soldier would flash like a rifle ten times a second under his own jet. Rail: `Hrot.Look.Tests/EffectRulesTests.CE4635_…` (a flamethrower's shot makes no spec, a rifle's still flashes; red-proved). The jet itself needs no event row — it is not an event and not an entity but state read every frame. `EffectKind.FlameJet` has its default look in the catalogue (`EffectTkbCatalog.FlameJet = 7175`: colour `#FF8A2A`, 1 m wide at the muzzle) |
| 8 | a burning man: one body-sized Fire | ✅ `PersonLook.IsBurning(world, man, now)` (→ `Effects.IsBurning`); ONE fire at the feet of his drawn box (`0.8 ×` its height, 0.6–2.4 m), seed `index × 8 + 7`; **no smoke** (the table said Fire only) and no fade — `BurningUntil` carries no start, so the fire is full until it is out |
| 9 | scorch: a dark draped rectangle | ✅ `Length × Width` at `Heading` (radians), draped on `GroundHeight` in an at-most 8 × 8 grid, `DecalLarge`'s dark colour at 80 % so the grain shows; in 2-D a flat rectangle. A mark has no end time, so it stays as long as the record holds it |
| 10 | — | ⚠ a cross-lane edit: **`SimClock.TotalTimeOf(world)`** (`FDP/Toolkits/Fdp.Toolkits/Time/SimClock.cs`) — `SimClock.Of(world)` returns the struct clock as an interface, a **24 B box per call**; the renderer asks the time every frame (R-2084), so it reads through this instead; `WorldSimClock.TotalTime` uses it too (one owner). It also removed the same 24 B from `ResolveInto` and the cloud pass |

**Rails** (feature suite `EffectTests`, partial `EffectTests.FlameVisuals.cs`; GL frames `Map3D/FlameVisualsFrameRail.cs`, `xvfb-run -a`): per picture — drawn where §6 says AND gone when out — the truck's three spots in the hull frame, a building record and a napalm cell, the jet (its puffs inside the cone, the stream's head racing out), the burning man, the scorch (darker than the ground it lies on, under the decals); A-2: 0 B for a steady frame of the state source (`ResolveStateInto` + sort + every item's puffs). The old W3 wreck rails (`EffectTests`, `Map3DFrameRail`, `AirCombatLooksRail`) now read the same flames from the state.

**INVENTORY** — `search_graph name_pattern=".*(Fire|Flame|Smoke|Effect|Scorch|Burn|Decal|PersonLook|GroundHeat).*" label=Class` + grep: fire is drawn in ONE place
today, `EffectLayer` (2-D `Draw` and 3-D `Draw3D`): effect ENTITIES are resolved to `Resolved` items each frame and a `Fire` / `Smoke` one becomes seeded puffs
(`PuffsInto` — from the effect's seed and age alone, no particle state: a replay, a pause, a second node draw the same). `EffectSpawnSystem` spawns a
wreck's one Fire + one Smoke entity when its `FireState` starts burning (`EffectSystems.cs:422`). `EffectRules` (`Hrot.Look`) maps EVENTS to effect
specs; `EffectTkbCatalog` holds each effect type's default visual. `PersonLook` (`Hrot.Look`) says how a person looks. Nothing draws `GroundHeatMarks`
in the normal views. Graph coverage could not be checked through the CLI.

| decision | why |
|---|---|
| ⭐ **`EffectLayer` gets a second SOURCE: the STATE** — each frame `ResolveStateInto` turns every burning `FireSpot`, every lit jet, every burning man and every `BurnedArea` mark into the same `Resolved` items the effect entities become; the existing Fire / Smoke / Decal drawing draws them, plus one new `FlameJet` case | one fire look and one drawing path for a wreck, a room, a field and a man (the shared-not-duplicated rule); ⛔ not effect ENTITIES spawned per spot: an entity per spot would need creating, ageing and removing as the state changes — a second copy of the state that can disagree with it |
| the wreck rule RETIRES (`EffectSpawnSystem`'s Fire + Smoke on a burning hull) | a vehicle's `FireState` spots are now drawn by the state source — two flames otherwise |
| a spot's seed = (holder entity index, slot); its age = `now − Since`; its fade over the last 30 % of `Seconds`; size from `Radius` (`EffectTkbCatalog` size class by radius) | the puffs stay deterministic per spot; a spot that burns forever (`Seconds` 0) never fades |
| frames: a holder with a vehicle body → the spot rotated by its `SimTransform` rotation, then offset; a record entity → offset by its `SimTransform` position | §6's rule, read where the spot is resolved |
| the jet: puffs streaming from the mount's muzzle (the muzzle-flash anchor's point, `CombatTkb.MountOf`) to `AimPoint`, `RangeM` long, widening to `HalfAngleRad`, flaring up over 0.2 s from `BurstStartedAt` | the same tongue ramp as fire, laid along the cone; v1 draws the full reach (the simulation shortens it) |
| a burning man: `PersonLook.IsBurning(world, man, now)` (→ `Effects.IsBurning`) and ONE body-sized spot at his body (seed: his index, a fixed slot) | the handoff's "exposed through PersonLook" |
| scorch: each `BurnedArea` item → a dark draped rectangle (`Length × Width` at `Heading`), a decal | drawn like the impact decals, under every effect |
| hot path: `ResolveStateInto` fills a reused list; queries cached per world | 0 B per steady frame (A-2) |

```mermaid
classDiagram
    direction LR
    class EffectLayer { <<exists: the ONE fire drawing>> Draw(ctx) 2-D; Draw3D(ctx); ResolveInto(effects) the entities; ResolveStateInto(list) NEW; PuffsInto(r, puffs) }
    class FireStateSource { <<NEW, in EffectLayer>> burning spots; lit jets; burning men; BurnedArea marks }
    class FireState { <<exists, replicated>> Count; Get(i) FireSpot; IsBurning(now) }
    class FlameJets { <<exists, backend FL-0>> TryGet(world, unit, now, out Jet) }
    class PersonLook { <<exists>> IsBurning(world, man, now) NEW }
    class GroundHeatMarks { <<exists, replicated>> HeatMark items, kind BurnedArea }
    class EffectTkbCatalog { <<exists>> FlameJet default visual NEW }
    class EffectSpawnSystem { <<exists>> the wreck rule RETIRED }
    EffectLayer --> FireStateSource
    FireStateSource ..> FireState
    FireStateSource ..> FlameJets
    FireStateSource ..> PersonLook
    FireStateSource ..> GroundHeatMarks
    FireStateSource ..> EffectTkbCatalog : looks
```

*What it shows that prose hid:* the new code is ONE source feeding the existing drawing — nothing new draws, and nothing new is stored; the wreck's
spawned flames go because the same state now draws them directly.

```mermaid
sequenceDiagram
    participant F as frame (every map node)
    participant L as EffectLayer
    participant S as the state (replicated)
    F->>L: Draw3D(ctx)
    L->>L: ResolveInto(effects) — shots, impacts, clouds (as today)
    L->>S: each holder with FireState: spots burning at now
    L->>S: each unit: FlameJets.TryGet(now)
    L->>S: each person: PersonLook.IsBurning(now)
    L->>S: each GroundHeatMarks: BurnedArea items
    L->>L: ResolveStateInto(state) → Resolved (Fire, Smoke, FlameJet, Decal)
    L->>F: decals first, fire last (the existing order)
```

| module | registers | runs on | ⚠ |
|---|---|---|---|
| `EffectLayer` | the map packs (unchanged; `MapInteractionPack`) | every map host, 2-D and 3-D | the state is replicated (`dtFireState`, `dtEffectState`, `dtGroundHeatMarks`, the weapon state `FlameJets` reads) ⇒ every node draws the same; replay reads the recorded state |
| `EffectSpawnSystem` | unchanged | every map host | its wreck rule removed (the state source draws the hull's spots) |

Acceptance (the handoff's): A-1 frame rails per picture (`Map3DFrameRail` family, `xvfb-run -a`), each drawn where §6 says and gone when out; A-2 0 B per
steady frame; A-3 `th-burning-wreck` passes; A-4 the FL scenarios when backend's FL-1…FL-3 land.

## 9. v2 — WATER and SPREAD: a stream that arcs, water that cools, fire that spreads *(backend, `2026-12-27`, CE-3900…CE-3904; aero's [HANDOFF](../../blueprints/batches/HANDOFF_Aero_To_Backend_Water_Jets_And_Fire.md); `build-state: BUILT` — §9.6)*

🔒 User, `2026-12-27`: *"You can also put handoff to backend for hose 'weapon' and water stream and reducing the fire"* · *"burning houses simulation with flames
spreading and extinguishing seems very interesting"*. ⛔ Aero's W4 (a stream that PUSHES a man) is not here: a general push mechanic, `DESIGN_Piracy_And_Ship_Defence`.

### 9.0 INVENTORY — what exists *(`2026-12-27`)*

📐 `search_graph name_pattern=".*(Flame|Napalm|Burn|GroundFire|FireState|FireSpot|FireZone).*" label=Class` ⇒ `BurnSystem · FireSpot · FireState · FireZones ·
FlameCone · FlameJets · FlameSystem · GroundFireEvent · GroundFireRules · GroundFireSystem · GroundFireTkb · NapalmSystem · StructureFlameSystem · TerrainBurn`
(+ the wire translators and the IG's Unreal classes) · `.*(Douse|Hose|Extingu|WaterJet|WaterCannon|FireSpread|Spread).*` ⇒ **0** · grep `douse|extinguish|hose`
over `FDP Hrot` ⇒ 0 real hits. ⚠ Index coverage could not be checked (CLI). ⇒ ⭐ nothing cools or spreads a fire today; everything that HOLDS fire exists.

| aero's two unmeasured questions | ⭐ answer, measured |
|---|---|
| does a BUILDING fire live in the same structure as a ground fire? | ⭐ **the same component, three writers.** `FireState` is ONE component on three holders (`HeatSource.cs` FireState summary, thermal §3c): a ground cell's record (`GroundFireSystem`), a building's damage record (`BuildingDamageSystem.ApplyFire`, `BuildingDamageSystem.cs:193`), a wreck (`BurnSystem` / `FlameSystem` on the Health owner). ⇒ W2 is ONE law applied by ONE consumer to every holder — ⛔ not three writes |
| what does a douse reduce — Seconds, Intensity, or both? | ⭐ **Intensity, by the litres per m²; out below 5 %.** A spot's remaining Seconds are its FUEL — water does not burn fuel, so it is untouched while the spot burns; the spot's life ends at once when it goes out. A cooler spot burns a man less (`BurnSystem` × intensity, `BurnSystem.cs:106`) and spreads slower (9.4) ⇒ ⭐ a thin jet slows a big fire, a full hose kills a small one — aero's goal, by one number |

### 9.1 The proven solution, and what we take

| problem class | how it is solved | ⭐ we take / adapt / reject — because |
|---|---|---|
| a fire hose stream | real: a hand line ~20 m/s at the nozzle, 5–10 L/s, reach 20–30 m; a vehicle's roof monitor ~30 m/s, 30–60 L/s, 50–70 m; the stream falls on a gravity arc. Sims/games: a particle stream, or a ballistic trace with a splash | ⭐ **adopt the ballistic trace**: ONE arc from the nozzle (gravity, no drag), stopped by the first wall; the water lands in a splash disc. ⛔ reject particles (thousands of droplets for a volume — the same reason the flame is a cone, §2) |
| extinguishing | real: cooling below ignition; fire-ground rule of thumb 2–6 L/min per m² over ~1 min. Sims: a fire "health" reduced by water | ⭐ **adopt "health" = the spot's intensity**: litres per m² over a demand (2 L/m² kills intensity 1) — deterministic, no dice (R-212) |
| fire spread | the literature: cellular automata on a fuel grid (each cell unburnt → burning → burnt), rate by fuel, wind, slope (Rothermel-based CA, FARSITE's raster cousins) | ⭐ **adapt the CA without its grid**: our cells are SPOTS (the holders exist); a burning spot lights the burnable ground ~8 m away in 8 directions when `age × intensity × wind ≥ delay` — stateless, deterministic at any thread count. ⭐ The burnt state is the spot left in its record (a ground record never reuses a slot). ⛔ reject an ignition CHANCE (R-212); ⛔ reject a new fuel grid (a second store of fire beside `FireState`); slope ⇒ later |

### 9.2 Decisions — engineering leans (the user approved the direction; numbers are starters)

| # | decision | ⭐ lean | why / what would change it |
|---|---|---|---|
| **W-1** | the weapon | `WeaponCategory.WaterCannon` (17, appended) + `WarheadKind.Water` (9, appended); ⭐ ONE "throws a stream, no round" predicate `WeaponCategories.IsStream` (flamethrower or water cannon) read by every place that tested `Flamethrower` for that reason (`FireProcessingSystem`, `BarrelHeat`, `SoundEmissionSystem`, `EffectRules.IsFuelShot`) | ⛔ a water mount as category `Flamethrower` — the flame's ROE (`NeutralInFlame`, `IncendiaryPermits`) would then hold a fire hose near a civilian |
| **W-2** | the reader | `FlameJets.TryGetStream` — the ONE jet reader, flame OR water (`Jet.Kind`); `TryGet` = flame only, so every flame reader is unchanged | ⛔ a second `WaterJets` reader (ruling 9) |
| **W-3** | the arc | `StreamArc`: the low solution of the ballistic equation that reaches the aim point at the munition's `StreamSpeedMps`; beyond reach the 45° arc falls short; sampled in 12 segments, a wall (the sight service) stops it there | a stream that must go over a roof (the high solution) — later |
| **W-4** | the flame on the arc (F-1's v2) | a flame munition with `StreamSpeedMps > 0` burns along the SAME arc: `FlameSystem` tests a man / hull against the arc's tube (radius = the cone's half-angle × distance) instead of the straight cone. ⭐ Every built flame munition keeps 0 ⇒ the cone, unchanged | — |
| **W-5** | where the water lands, and who cools | `WaterJetSystem` in SimHost's `DamageAssessmentModule` (beside the record writers) publishes `FireDouseEvent` (5117) at the landing — litres = flow × tick; ⭐ `FireDouseSystem` (ONE consumer) cools every holder this node writes (`FireDousing.WritesHere` = the `dtFireState` owner: the record writer, or a wreck's Health owner), the litres of one landing shared among the spots they reach | ⛔ the jet writing the records (the owner-local rule) |
| **W-6** | a burning MAN in the water | the splash puts out a burning man (`EffectState.BurningUntil` = now) on his Health owner (`HealthOwnership.AppliesHere`) | — |
| **W-7** | the carriers | a FIREMAN (TKB 1117, a civilian man with a hand line, munition 6081: 20 m/s, 8 L/s, splash 1.5 m) and a FIRE ENGINE (TKB 170, a civilian truck with a roof monitor, munition 6082: 32 m/s, 30 L/s, splash 2.5 m) — fired by the existing `FireAtPoint` order; water counts as rounds (10 a second) | a crew that lays a hose from the engine — later |
| **W-8** | what burns when it spreads | the GROUND under a point burns by its surface's thermal class (`materials.json surfaceThermalClasses` → `TerrainBurn.SecondsOf`: grass / dense vegetation 120 s, wood 600 s); ⭐ no surface polygon = bare ground (`ground` → soil, does not burn) — ⛔ never `SurfaceTypeAt`'s "Open by default", which would set every desert alight | — |
| **W-9** | the spread rule | every whole second, each burning spot this node writes lights ⭐ the burnable ground 8 m away in each of 8 directions (a 5 m spot, the ground's burn time, the parent's intensity) and a burnable building whose footprint it reaches, when `age × intensity × wind ≥ 20 s` and no spot — burning or burnt — already lies there; wind factor `clamp(1 + 0.15 · speed · cos θ, 0.25, 4)` (θ from the direction the wind blows TO) | ⭐ ~0.4 m/s in still grass, ~1 m/s with 10 m/s behind it (real grass fires: 0.1–1+ m/s) |
| **W-10** | the burnt memory | a GROUND record never reuses a slot (`ICellRecord.TryAdd` appends; full ⇒ the writer's second entity, as today) ⇒ a burnt spot stays in its record (Seconds 0, its place kept) and nothing relights it | ⛔ a separate "burnt" store |

### 9.3 UML

```mermaid
classDiagram
  direction LR
  class WeaponCategories { <<exists>> +IsSelfProtection +IsStream (new) }
  class WarheadDto { <<exists>> +Water kind (new) +StreamSpeedMps +StreamFlowLps +SplashRadiusM (new) }
  class FlameJets { <<exists>> +TryGet flame +TryGetStream flame or water (new) }
  class StreamArc { <<new, pure law>> +Launch +Landing +Tube contains }
  class FlameSystem { <<exists, Health owner>> +arc tube when the munition has a stream speed }
  class WaterJetSystem { <<new, DamageAssessmentModule>> +landing then douse event +a burning man put out }
  class FireDouseEvent { <<new local event 5117>> +X Y Z Radius Litres }
  class FireDousing { <<new, pure law>> +Douse +Reaches +WritesHere }
  class FireDouseSystem { <<new, DamageAssessmentModule>> +every holder written here }
  class GroundBurn { <<new, pure rule>> +SecondsAt surface thermal class }
  class FireSpreadSystem { <<new, DamageAssessmentModule>> +every whole second }
  class GroundFireEvent { <<exists>> }
  class BuildingFireEvent { <<exists>> }
  class GroundFireSystem { <<exists, cell-record writer>> +append-only slots (W-10) }
  class BuildingDamageSystem { <<exists>> }
  class FireState { <<exists, 3 holders>> }
  class FireZones { <<exists>> +Centre the one formula }
  FlameJets --> WarheadDto
  FlameJets --> WeaponCategories
  FlameSystem --> StreamArc
  WaterJetSystem --> FlameJets
  WaterJetSystem --> StreamArc
  WaterJetSystem --> FireDouseEvent
  FireDouseEvent --> FireDouseSystem
  FireDouseSystem --> FireDousing
  FireDouseSystem --> FireState : set whole
  FireDousing --> FireZones
  FireSpreadSystem --> FireState : reads
  FireSpreadSystem --> GroundBurn
  FireSpreadSystem --> GroundFireEvent : a new spot
  FireSpreadSystem --> BuildingFireEvent : a building reached
  GroundFireEvent --> GroundFireSystem
  BuildingFireEvent --> BuildingDamageSystem
  GroundFireSystem --> FireState
  BuildingDamageSystem --> FireState
```
*What the picture shows that prose hid:* water and spread add no store — every new box is a law or a system that READS `FireState` and WRITES it only
through the existing writers' events (spread) or as the `dtFireState` owner (douse); the jet reader stays one (`FlameJets`), and the flame's own v2 arc
is the same `StreamArc` the water uses.

```mermaid
sequenceDiagram
  participant B as Brain (CGF) FireAtPoint
  participant FP as FireProcessingSystem
  participant WJ as WaterJetSystem
  participant FD as FireDouseSystem
  participant SP as FireSpreadSystem
  participant GF as GroundFireSystem
  participant BD as BuildingDamageSystem
  B->>FP: fire request (water cannon mount)
  FP->>FP: IsStream: no round, the shot recorded (WeaponAmmo)
  Note over WJ: each tick, SimHost DamageAssessmentModule
  WJ->>WJ: TryGetStream lit, StreamArc landing (a wall stops it)
  WJ->>FD: FireDouseEvent landing, litres = flow x dt
  WJ->>WJ: a burning man in the splash put out (Health owner)
  FD->>FD: each holder this node writes, spots reached share the litres
  FD->>FD: Douse, intensity down, out below 5 percent
  Note over SP: every whole second
  SP->>SP: burning spots written here, 8 directions
  SP->>GF: GroundFireEvent where the ground burns and nothing lies
  SP->>BD: BuildingFireEvent where a burnable building is reached
  GF->>GF: appended to the cell record (never a reused slot)
```

```mermaid
graph TD
  subgraph CGF["CGF node"]
    BR["brain: FireAtPoint (exists)"]
  end
  subgraph SIM["SimHost: CombatModule then DamageAssessmentModule (in this order, each frame)"]
    FP["FireProcessingSystem (exists, IsStream arm)"]
    SF["StructureFlameSystem (exists)"]
    WJ["WaterJetSystem (new)"]
    SP["FireSpreadSystem (new)"]
    BD["BuildingDamageSystem (exists)"]
    GF["GroundFireSystem (exists)"]
    FD["FireDouseSystem (new, after the writers)"]
  end
  subgraph HO["each entity's Health owner (HealthApplication)"]
    FS["FlameSystem (exists, arc option)"]
    BS["BurnSystem (exists)"]
  end
  BR --> FP
  FP -->|"WeaponAmmo, WeaponPosture (replicated)"| WJ
  FP -->|"replicated"| FS
  SF --> WJ --> SP --> BD --> GF --> FD
  GF -->|"dtFireState (replicated)"| BS
```
*What the picture shows that prose hid:* all four new systems run in ONE module on ONE node — the node that owns the fire records — so the douse and
spread events never cross a node (the napalm precedent, N-3); the douse runs AFTER the writers, so a record born this tick is cooled from the next one.
⚠ A wreck whose `dtFireState` another node owns is cooled only there — the douse event does not cross (a known limit in a split cluster; the editor and
`--mode all` are one node).

### 9.4 Claim table — the leans rest on

| claim | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| one component holds every fire | ✅ `HeatSource.cs` `FireState` summary: "ONE component on three holders" | ✅ thermal §3c (TD-6) |
| a record is written only by its owner, via a local event | ✅ `GroundFire.cs:77` `ReadItems` ← `GroundFireEvent`; `NapalmSystem.cs:74` publishes | ✅ §7b N-1, N-3 |
| `dtFireState`'s owner is each holder's writer | ✅ `EntityThermalDriverTranslators.cs:71` ("the Health owner") · `BuildingDamageSystem.cs:418` `HasAuthority(DescriptorKey)` | ✅ thermal §3c |
| the flame reader is one and replicated | ✅ `FlameJets.cs:68` `TryGet` (posture + ammo + warhead) | ✅ F-1 |
| `BurnSystem` burns × intensity | ✅ `BurnSystem.cs:106` `Burn(repo, body, spot.Intensity)` | ✅ thermal §4g |
| `SurfaceTypeAt` says Open where no surface is | ✅ `TerrainWorld.cs:2111` (Open by default) | ✅ `materials.json` keeps `ground` and `open` apart ⇒ W-8 reads the polygon itself |
| wind exists at a point | ✅ `WeatherField.WindAt(world, point)` (`WeatherField.cs:317`) | ✅ DESIGN_Weather_And_Time W-3 |
| spread was fenced to "later" | ✅ nothing spreads (§9.0) | ✅ §2 "spread = a later slice once v1 is seen" — this is that slice |
| the proven solution for spread is a fuel-grid CA | — | ⭐ adapted without the grid (9.1): our cells are spots |

### 9.5 Slices and scenarios (R-4277)

| slice | id | scenarios |
|---|---|---|
| W2 douse | CE-3900 | rails (`FireDouseTests`) — water needs a stream to land, so its scenario is W1's |
| W1 stream + the fireman | CE-3901 (+ the fireman of CE-3902) | `fw-hose-douses-house` — a fireman's hose puts out a timber house a flamer lit; the house beside it, unhosed, burns on |
| W3 the fire engine | CE-3902 | `fw-fire-engine-monitor` — a fire engine's roof monitor puts out a burning house from 40 m |
| W5 spread | CE-3903 | `fw-fire-spreads-wood` — a fire at a wood's edge spreads into the wood, never over the bare street, and lights the houses in it; ⭐ the "held at a line" case is folded in: a firefighter's hose keeps the house at the wood's edge (one hose cannot hold a 120 m front — so the realistic hold is protecting the exposure) |
| the cue | CE-3904 | `fire` (DESIGN_Scenario_Regression §3): a burning spot within `within` of `point` |

### 9.6 As built *(backend, `2026-12-27`; where it differs from 9.2–9.5, THIS wins)*

| item | as built |
|---|---|
| W2 douse — CE-3900 | ✅ as drawn: `Combat/FireDousing.cs` (`FireDouseEvent` 5117 · `FireDousing.Douse / Reaches / WritesHere` · `FireDouseSystem`, registered in `DamageAssessmentModule` right after `GroundFireSystem`). Rails `FireDouseTests` (the law; one landing shared, every holder kind; a replica never cooled; 0 B) — red-proved: Seconds scaled by the cooling · the full litres to every spot · `WritesHere` true |
| W1 stream — CE-3901 | ✅ as drawn: `WeaponCategory.WaterCannon` 17 · `WarheadKind.Water` 9 · `WarheadDto.StreamSpeedMps / StreamFlowLps / SplashRadiusM` · `WeaponCategories.IsStream` (FireProcessingSystem, BarrelHeat, SoundEmissionSystem, ui's `EffectRules.IsFuelShot` — cross-lane, one line) · `FlameJets.TryGetStream` (+ `Jet.Kind / StreamSpeedMps / FlowLps / SplashRadiusM / Arcs`; `TryGet` = flame only) · `Combat/StreamArc.cs` · `WaterJetSystem` (after `StructureFlameSystem`). ⭐ **Deviation:** the water munitions are `Silent` (no report, no muzzle flash, no barrel heat, nothing for the AI's ears — a hose is no gunshot; the "every type that fires is heard" rail exempts a silent munition, BW-9's rule) — so the hiss is not a sound source yet (⏳ a `SoundSourceClass` for it is ui/audio's). Rails `WaterStreamTests` — red-proved: `TryGet` not narrowed · the high root · the litres not × the tick · `InTube` never |
| W3 carriers — CE-3902 | ✅ `Civilian_Firefighter` 1117 (`CivilianTkbCatalog.Firefighter`: a tactical BTree civilian, ONE WaterCannon mount on 6081 — `HoseShots` 6000 at 600 a minute; DIS `3.1.0.130.200.0.70`) · `Truck_FireEngine` 170 (`NedTkbCatalog`, after the police Defender: ⭐ CE-3908 the IG's Ural AC-40 — 7.27 × 2.64 × 2.89 m (⛔ was 9.5 × 2.5 × 3.3), 18 t, 25 m/s, a roof monitor on a turret — pivot on the cab-roof post (0.98, 0, 2.6) (⛔ was (0.5, 0, 3.4)), −15…75°, 60°/s — on 6082; 4 passengers then the driver, all at the IG's seats (driver (1.22, 0.49, 1.78), left-hand drive); DIS `1.1.0.7.210.0.0`) · ⭐ CE-3908 the hand line's muzzle at his hands (`MuzzleOffsetX` 0.6, `MuzzleOffsetZ` 1.05; ⛔ was none ⇒ his eye — ui's ask) · munitions 6081 / 6082 (DIS `2.9.0.2.210 / .211`, cost 1 per shot). Picker photos packed (`thumbnails.py --types 170 1117 --pack`) |
| the reach — CE-3915 | ✅ (user, `2026-12-28`: *"shorten the water reach to realistic distances"*) — the nozzle SPEEDS carry it: hose 6081 **15.7 m/s** (best 45° reach v²/g ≈ **25 m**, ⛔ was 20 m/s ⇒ 41 m), monitor 6082 **24.3 m/s** (≈ **60 m**, ⛔ was 32 m/s ⇒ 104 m); flow and splash unchanged (`MunitionTkbCatalog.HoseStreamMps / MonitorStreamMps`, the one place every carrier and warhead reads). ⛔ Rejected: a drag term in `StreamArc` — the drag-free arc `Origin + V t − ½·9.81 t²` is what `LiquidStream` sends and the IG draws (§9.8, R-3136); drag would make the sim's arc and the drawn one differ. Rail `NedTkbBuilderCombatTests.CE3915_*` |
| the cue — CE-3904 | ✅ `fire` (`ScenarioVerification.FireHolds`, `ScenarioChecks` kinds + the `point` check); the cluster tier reports it `skipped` |
| W5 spread — CE-3903 | ✅ as drawn (9.2 W-8…W-10): `Combat/Systems/FireSpreadSystem.cs` (+ `Terrain.GroundBurn`), registered after `WaterJetSystem`, before the record writers; `FireState`'s `ICellRecord.TryAdd` appends. ⭐ **Found by the scenario, fixed:** the building probe asked `BurnableAt(p, 5 m)`, so the burning house's own circle answered for the grass beside it and nothing ever spread from a building — it asks within 0 m now, and beside a footprint the ground decides. ⭐ The wind is read 2 m up (the log profile is 0 at the ground). Rails `FireSpreadTests` — red-proved: bare ground read as open · the delay dropped · the intensity left out · the wind's sign flipped · a ground record reusing a burnt slot |
| scenarios | ✅ `fw-hose-douses-house` (6/6: both houses alight at 2.25 s, the hosed one out by 35 s, the unhosed one burning at 90 s) · ✅ `fw-fire-engine-monitor` (6/6: the monitor's arc lands 40 m out, the house out by 20 s) · ✅ `fw-fire-spreads-wood` (8/8 on test-town: into North Wood at 23 s, the unhosed house alight at 143 s, the wood at the hosed house at 163 s, the hosed house alight at 183 s and out by the end, never on the bare street) |

### 9.7 The water look — as ui builds it *(ui, `2026-12-27`; [`NOTE_Backend_To_Ui_Water_Stream_And_Fire_Crew`](../../blueprints/batches/NOTE_Backend_To_Ui_Water_Stream_And_Fire_Crew.md); mockup [`UX/water-visuals.svg`](../../UX/water-visuals.svg), `scripts/gen-water-visuals-mockup.py`; `build-state: BUILT` — as built at the end; where it differs, the as-built wins)*

**INVENTORY** — graph `search_graph name_pattern=".*(Water|Hose|Stream|Splash|Steam|Extingui|Douse).*" label=Class` (54: `FireStreams` = tracer streams,
everything else water CROSSING / terrain) and `".*(FlameLook|FireStreamLook|StreamLook|EffectLayer|EffectRules|WaterLook).*"` (`EffectLayer`, `EffectRules`; no water
look) + grep `StreamArc|TryGetStream|WaterJetSystem|FlameLook|HeldLook|OutfitDto|CarBodyStyle`. ⚠ Index coverage could not be checked (CLI).

| exists | used as |
|---|---|
| `FlameLook.Resolve` (`Hrot.Look`, the ONE state → fire-spec rule) | gains the water stream and the steam: the SAME loop over the jets (now `TryGetStream`, one reader) |
| `WaterJetSystem` landing (private) + `StreamArc` | the trace made PUBLIC (`WaterJetSystem.Trace`, `StreamArc.Landing` + piece count) — the look calls it; ⛔ no second arc or wall test |
| `FireDousing.Reaches` | where steam rises |
| `EffectLayer` Resolved / puffs / draped disc | draws the stream, the splash, the steam (Smoke in white) |
| `EffectTkbCatalog` / `EffectKind` | one appended kind `WaterStream` + row `Effect_WaterStream` 7176 |
| `OutfitDto` (`OutfitCatalog`, stamped on the type) · `HeldLook` · `CarBodyStyle` kits (`CarKits`) | the firefighter's clothes and nozzle, the engine's own kit |
| `FlameSpec` consumers | only `EffectLayer` and `SoundSources` (the crackle, `Spot` mask) — an appended kind breaks neither |
| water / hose sound | ⛔ no recording and no model in `assets/audio/models` — filed, not built (CE-6681) |

| # | decision (lean, taken) | why / what would change it |
|---|---|---|
| **V-1** | the stream is a `FlameSpec` of kind `Water` (nozzle, landing, launch velocity, flight time, splash radius) in the SHARED rule | ⛔ a `WaterLook` class: a second state loop and reader (ruling 9) |
| **V-2** | the landing is cached per shooter and recomputed when the nozzle or aim moves 0.25 m, else at most every 1 s of sim time | the sim's sight service is built per tick (it allocates); a steady frame must not (R-2084). ⚠ a wall destroyed while nothing moves shows up to 1 s late |
| **V-3** | 3-D: a white translucent core along the 12 sim arc points + flowing droplets; a splash disc + spray; 2-D: the same, from above, over the flames | the mockup A / B / D |
| **V-4** | STEAM: yes (lean) — white puffs over each burning spot the landing reaches (`FireDousing.Reaches`), strength by the spot's intensity | cheap (no new kind of drawing); ⛔ without it the water looks as if it does nothing until the fire dims |
| **V-5** | a doused fire: **already fades** — `FlameLook` carries `FireSpot.Intensity`, the flame and smoke alpha follow it | measured; railed, not changed |
| **V-6** | firefighter: an `OutfitDto` (turnout coat and trousers, lime reflective vest, yellow cap as helmet) + `HeldLook.Hose` (a nozzle, hose trailing) and no marking band | ⛔ a new mesh/helmet: no art; the wardrobe is the existing mechanism |
| **V-7** | fire engine: `CarBodyStyle.FireEngine` kit on TKB 170 (a `WheeledUtility` keeps its type colour); the monitor is the TKB turret | ⛔ a new `VisualFamily`: it would move classification and picker groups |

```mermaid
classDiagram
  direction LR
  class FlameJets { <<exists>> +TryGetStream +Origin }
  class StreamArc { <<exists>> +Launch +Point +Landing(out pieces) }
  class WaterJetSystem { <<exists, sim>> +Trace() public }
  class FireDousing { <<exists>> +Reaches }
  class FlameLook { <<exists, Hrot.Look>> +Resolve() : Water, Steam kinds }
  class FlameSpec { <<exists>> +Velocity +FlightSeconds (new) }
  class EffectLayer { <<exists>> +WaterStream drawing, splash }
  class EffectTkbCatalog { <<exists>> +Effect_WaterStream (new row) }
  FlameLook --> FlameJets : the one reader
  FlameLook --> WaterJetSystem : the landing (cached)
  WaterJetSystem --> StreamArc
  FlameLook --> FireDousing : steam where reached
  FlameLook --> FlameSpec
  EffectLayer --> FlameLook
  EffectLayer --> StreamArc : Point() for the drawn arc
  EffectLayer --> EffectTkbCatalog
```
*What the picture shows that prose hid:* the look calls the simulation's own trace — the only new arrows from the renderer go INTO existing laws.

```mermaid
sequenceDiagram
  participant M as each map frame (EffectLayer.Draw / Draw3D)
  participant L as FlameLook
  participant J as FlameJets
  participant W as WaterJetSystem.Trace
  M->>L: ResolveStateInto -> Resolve(world, now)
  L->>J: TryGetStream(unit)  (flame or water)
  alt water, nozzle or aim moved, or 1 s passed
    L->>J: Origin(unit)
    L->>W: Trace(origin, aim, speed): velocity, flight time, landing
  end
  L->>L: Water spec, Steam specs where FireDousing.Reaches
  L-->>M: specs -> Resolved -> puffs, core tube, splash disc
```

```mermaid
graph TD
  subgraph SIM["SimHost DamageAssessmentModule (each tick, unchanged)"]
    WJ["WaterJetSystem: Execute() calls Trace()"]
  end
  subgraph MAP["every map node (editor, IG, player, replay) — MapInteractionPack"]
    EL["EffectLayer: Draw / Draw3D, each frame"]
    FL["FlameLook: cache per shooter"]
  end
  EL --> FL
  FL -->|"reads replicated WeaponPosture / WeaponAmmo / FireState"| EL
  FL -.->|"calls the same Trace (presentation side, never writes)"| WJ
```
*Who calls it:* nothing new is registered; the layer every map already draws each frame pulls the look, so no host can lack it.

#### 9.7 as built *(ui, `2026-12-27`)*

| item | as built |
|---|---|
| stream, splash, steam | `FlameLook` kinds `Water` / `Steam` (`FlameSpec.Velocity`, `.FlightSeconds`); `EffectLayer` draws `EffectKind.WaterStream` (`Effect_WaterStream` 7176): a translucent core over the 12 sim arc pieces, 56 flowing droplets, 24 spray drops, the splash disc (draped when on the ground); 2-D the same from above, over the flames |
| the sim seam | `WaterJetSystem.Trace` (public, returns origin, velocity, flight time, landing) + `StreamArc.Landing(…, out pieces)` — the sim's `Execute` calls the same `Trace`; no second arc or wall test (cross-lane edit in backend's file) |
| V-2 cache | per shooter; retaken on 0.25 m of nozzle / aim movement or after 1 s of sim time |
| ⚠ **deviation from the mockup** | a MAN's stream leaves at his EYE, not at the nozzle he holds: `FlameJets.Origin` = `ShotOrigin.From`, which uses the eye when the type places no muzzle (1117 places none). It is the sim's own arc, so the look does not move it — asked of backend (NOTE) to place a muzzle on the mount. The engine's monitor (a placed muzzle) is right |
| V-6 firefighter | `OutfitCatalog.Firefighter` (dark jacket and trousers, a new appended garment `OutfitOver.HiVisVest` — a lime reflective vest with a silver band, no pouches, yellow cap) on 1117; `HeldLook.Hose` — a nozzle held at the waist, brass tip, hose trailing; drawn although he is no soldier (`TypeLook.Hose`); no marking band |
| V-7 fire engine | `CarBodyStyle.FireEngine` on 170 (`MapVisualDef.BodyStyle` is new, carried by `NedTkbBuilder.WithVisual`): red body and cab, silver-white shutters and roof ladder, an amber light bar, the roof monitor as turret + barrel placed from the TKB (`KitFromTkb`), so it turns with `TurretPose` |
| V-5 doused fire | already fades — railed (`Water_V5`), nothing changed |
| sound | none — CE-6681 |

**Rails** (the flame suite): `EffectTests.WaterVisuals.cs` `Water_V1` (the landing equals the `FireDouseEvent`, droplets on the arc), `V2` (aim moved ⇒ traced again),
`V4` (steam only where reached), `V5` (fade), `A2` (0 B steady with a terrain and a ticking world), `V6` (both types' looks, the monitor, the nozzle) +
`FlameVisualsFrameRail.Water_AHose…` (GL, `DISPLAY`). Red-proved by mutation: straight to the aim (`V1`), reach test dropped (`V4`), intensity ignored (`V5`), style ignored for a
utility (`V6`), the stream not drawn (frame), trace every frame (`A2`, 640 B).

Gates (tree `329b8f0c2e`): `fw-hose-douses-house`, `fw-fire-engine-monitor`, `fw-fire-spreads-wood` 3 / 3; smoke 77 / 77, 0 VOID, 61 min.

### 9.8a ⛔⛔ THE SAME-SIDE RULE IS SUPERSEDED — water on the OUTSIDE of a burning building douses it, at half strength *(`CE-13350`, `R-4460`, `2026-12-29`, ship)*

> 🔒 **User, verbatim:** *"We are not building firefighting simulator … spraying water on the house should somehow suppress the fire, no matter where the
> water actually lands … Our goal is to show the rescue services in action and actually extinguishing the fire of the house."*

| | |
|---|---|
| ⛔ **WAS** (`CE-3909`) | `FireDousing.SameSide` returned a **bool that BLOCKED**: water reached only spots on its own side of the walls ⇒ a monitor playing on a wall douses NOTHING |
| ⭐ **IS** | `FireDousing.ShareOf` returns a **FACTOR**: `1` on the water's own side, `FireDousing.ExteriorShare` = **0.5** across them. ⛔ No second dousing model — it scales the litres the ONE `Douse` law (§9 W2) already consumes |
| ⭐ **how far along** (`CE-18120`, `2026-12-31`) | water on the OUTSIDE of a building reaches every burning room of the storey it hits (`FireDouseSystem.Reached`), its litres shared among them as before. ⛔ WAS the splash alone, against the ruling's *no matter where*: 📌 `ir-incident-fire`'s fire spread to the far room, 7.7 m behind the wall the jet hit, and burnt on for six minutes under water. A hose INSIDE keeps to its splash: the crews go in room by room |
| ⭐ **unchanged** | the STOREY rule (`VerticalReachM`): water does not fight a fire two floors up. Its rail `CE3909_Water_ReachesOnlyTheStoreyItLandedOn` is green |
| ⭐ **and the monitor now AIMS there** | `FirefightBehavior.OutsideFace` — the face of the burning room nearest the engine, so the stream visibly hits the house |

⭐ Rail: `FireDouseTests.CE13350_WaterOnTheOutsideOfABurningHouse_StillDousesIt_AtHalfStrength` (a real parsed footprint, bt-range House A), red-proved by
restoring the block. 📄 Also folded into Water Jets §6.2 and PLAN_Living_City SP-3.

### 9.8 ONE LIQUID STREAM — the arc and where it ENDS, computed once by the owner *(backend, `2026-12-27`, CE-3909; user ruling R-3136; `build-state: BUILT`)*

> 🔒 **User, `2026-12-27`:** *"HROT needs to calculate and send the point where the arc ends - it needs it for knowing where to extinguisg the flames. It is not somethign the
> gateway has to calculate onits own from terrain - no way, it must come precalculated from HROT. Maybe some value together with the arc parameters. it must be able to end
> up inside a room through a building window, door or a hole in the building."* · *"flamethrower is no straight line either, it is pretty much the same as water stream
> (burning liquid fuel stream) so it needs somethign very similar. the new component is needed for telling where the stream ends, and yes it can contain the whole arc
> parameters (derived from the weapon parameters)"*

**INVENTORY** *(`scripts/cbm.sh search_graph '{"name_pattern":".*(Stream|Jet|Arc).*","label":"Class"}'` + `search_code` `StreamArc|WaterJetSystem.Trace|FlameJets.TryGet`, limit 100; grep the same)*:
`StreamArc` (the arc law) · `WaterJetSystem.Trace` (traced per node per tick) · `FlameJets.TryGetStream` (the one reader of a lit stream) · `FlameSystem` (arc tube when a
flame munition has a stream speed — none had) · `StructureFlameSystem` (cone over panels + CE-3906 "aim inside + clear line") · ui `FlameLook.Water` (traced again, cached) ·
cone readers `LineOfFire`, `SoundSources`, the EQS fire rule, `AirAttackBehaviors`. ⛔ No component held a stream; the gateway's `FlameJet` carries no arc.

```mermaid
classDiagram
    class LiquidStream {
        <<unmanaged, recorded, Muscle group, dtLiquidStream 284>>
        byte Active, Kind, Mount, LandedOn
        WorldPoint Origin
        Vector3 Velocity
        float FlightSeconds
        WorldPoint Landing
        int Building, Room
        float FlowLps, SplashRadiusM, Intensity, BurnSeconds, HalfAngleRad
        At(t) Vector3
    }
    class LiquidStreams {
        <<static — THE stream law>>
        Trace(origin, aim, speed, sight)
        Classify(terrain, landing, stopped, beyond)
        Of(repo, thrower, jet, sight, terrain) LiquidStream
    }
    class StreamArc { <<existing>> Launch · Point · Landing }
    class FlameJets { <<existing>> TryGetStream }
    class BuildingFires { <<existing CE-3906>> RoomOf · TryOfRoom }
    class LiquidStreamSystem { <<new, MUSCLE: DamageAssessmentModule>> }
    class WaterJetSystem { <<existing — now a reader>> }
    class StructureFlameSystem { <<existing — now a reader>> }
    class FlameSystem { <<existing — reads it>> }
    class FlameLook { <<ui, existing — reads it>> }
    LiquidStreamSystem --> FlameJets : the lit stream
    LiquidStreamSystem --> LiquidStreams : traces once
    LiquidStreams --> StreamArc
    LiquidStreams --> BuildingFires : the room
    LiquidStreamSystem --> LiquidStream : self-write
    WaterJetSystem ..> LiquidStream : douse at Landing
    StructureFlameSystem ..> LiquidStream : light at Landing
    FlameSystem ..> LiquidStream : who the arc / splash reaches
    FlameLook ..> LiquidStream : draws the arc
```
*What the picture shows that prose hid: ONE trace, by ONE writer; every other box is a reader — before, four places traced (two per node per tick).*

```mermaid
graph TD
    BR["Brain: CGF behaviours (FireAtPoint / FireAtTarget)"] -->|INTENT only: WeaponPosture mount + aim, the shots in WeaponAmmo| W1[(dtWeaponPosture / dtWeaponAmmo)]
    W1 --> DAM["Muscle: SimHost DamageAssessmentModule, Simulation phase, ticked every frame by the SimHost kernel"]
    DAM -->|1st| LSS[LiquidStreamSystem]
    LSS -->|self-write, on the unit's dtLiquidStream owner| C[(LiquidStream)]
    DAM -->|then| SFS[StructureFlameSystem]
    DAM -->|then| WJS[WaterJetSystem]
    C --> SFS
    C --> WJS
    C -->|dtLiquidStream on the NED client wire| IG[Image generator: draws P t, computes nothing]
    C --> UI[ui FlameLook / EffectLayer]
```
*Who calls it each frame (user: "hose weapon = intent on brain, arc & landing point calculation is on muscle"): the brain writes only intent; the SimHost kernel ticks `DamageAssessmentModule`, whose FIRST stream system derives the arc and the end and whose next two read it in the same tick (the editor's single node runs the same module). ⛔ No behaviour computes stream geometry — measured: no brain-side reader of `StreamArc` / `LiquidStreams` exists.*

```mermaid
sequenceDiagram
    participant R as Brain (behaviour: intent)
    participant B as Muscle (LiquidStreamSystem)
    participant W as wire (dtLiquidStream)
    participant S as Muscle readers (Structure / Water / Flame systems)
    participant G as IG gateway
    R->>B: WeaponPosture aim and mount, shots in WeaponAmmo
    B->>B: FlameJets.TryGetStream, lit and arcing
    B->>B: LiquidStreams.Of traces pieces against EqsTerrainSight, bisects the stop, classifies
    B->>B: Set when changed, Active 1, off sets Active 0
    B->>W: sample when it changed
    W->>S: LiquidStream on every node
    S->>S: water douses at Landing, flame lights the room, wall or pool there
    W->>G: the same fields, FlameJet arc and end
```

| the lean rests on | code — how it IS | design basis — how it was MEANT to be |
|---|---|---|
| the brain owns only the INTENT (aim, mount, trigger); the MUSCLE derives the stream | ✅ `WeaponPosture` / `WeaponAmmo` are brain-group (`HrotOwnershipGroups.cs`); `LiquidStream` is muscle-group; `LiquidStreamSystem` in `DamageAssessmentModule` (SimHost), gated by `HasAuthority<SimTransform>` (the muscle group; a component not yet added carries no claim — `OwnershipApplier.cs:99`) | ✅ user, coordinator relay `2026-12-27`: *"hose weapon = intent on brain, arc & landing point calculation is on muscle"*; R-3136 "precalculated from HROT" |
| the sight line passes open doors / windows / breaches | ✅ `EqsTerrainSight.Sight` (live doors) — the §9 trace already used it | ✅ DESIGN_Building_Interiors (openings) · §10 W-15 |
| the room is the CE-3906 rule | ✅ `BuildingFires.RoomOf` (§10.5) | ✅ §10 / R-3135 |
| a flame stream falls on the same arc | ✅ the arc tube existed for any warhead with `StreamSpeedMps` (§9 W-4); the three incendiary munitions now carry √(reach·g) | ✅ R-3136 (the second quote) |
| cone readers keep working | ✅ `RangeM` / `HalfAngleRad` unchanged on the jet — `LineOfFire`, `SoundSources`, the EQS rule and the air attack read them as the stream's reach and width | ⛔ searched docs/: no design asks the cone itself to stay a law |
| proven solution: a projectile is traced once by its owner and its result replicated (never re-simulated per client) | ✅ the shot ledger / laser spot (dtLaserSpot) precedent | adopted: the stream is one projectile path; a per-client trace would disagree across nodes and the IG has no terrain sight |

**As built:** `LiquidStream` (`GlobalComponentIds.LiquidStream` 510, NoScenario — a scenario starts unlit) · `LiquidStreams` (the law: `Trace` + bisection of the
stopped piece to ~3 % so the end sits at the obstacle; `Classify` → Inside / Wall / Water / Ground / Aim) · `LiquidStreamSystem` (the MUSCLE — `DamageAssessmentModule`, before its readers; muscle-group `dtLiquidStream`; the first lit stream ADDS the
component with its value, later only `Set` when it changed; `SameAs`) · `WaterJetSystem` and `StructureFlameSystem` read it (SUPERSEDED: the per-node trace; the cone over
panels and CE-3906's "aim ≥ 0.5 m inside + clear line" — a flame now lights the room its stream ENTERS, the room behind a burnable wall it hits, or a fuel pool on the
ground: 1.5 m, 30 s, after 0.5 s) · `FlameSystem`: with a component, a man in the splash or within the arc's width burns, ⛔ no straight sight line (a stream drops over a low
wall); without one (an old recording) the §9 arc / cone law · the incendiary munitions' `StreamSpeedMps = √(reach·9.81)` (40 m ⇒ 19.8 m/s; 60 m ⇒ 24.3; the dragon 50 m ⇒ 22.1) ·
wire `EntityLiquidStream` (`dtLiquidStream` 284) · ui `FlameLook` water from the component (cross-lane, backend). · ⭐ a stream flies PAST its aim (to 1 m below it, `PastAimDropM`) until the world stops it — aimed at a window it goes in and comes down on the floor or the back
wall (no sight service ⇒ the aim) · in flight it stays a ROD: the tube is `tan(halfAngle)·along` but at most 1.5 m (`StreamRadiusMaxM`); burning fuel splashes 1 … 2 m
(`FlameSplashMaxM`) · a man is reached only with nothing solid between the stream point (the splash, or the arc's nearest point) and him · water reaches only the storey
it landed on (`FireDousing.VerticalReachM` 2 m) and only its side of the walls of the building it landed in or against (`FireDouseEvent.Footprint` / `Inside`).
**R-3130 rows reworded** (the stream now ends where it lands): `fl-flamethrower-cone` — the car 10 m beyond the target is not lit (was: catches in the cone) ·
`dr-dragon-breath` — Field Man 2, 3 m outside where the breath lands, is not burnt (was: burns in the 9° cone) · `fl-clear-the-bunker` — the man beside the window is not
reached by the stream; once the room is alight he burns in it (was: never burns). · `ah-flame-attack`, `dr-dragon-attack` — the breath takes the squad man it comes
down on (was: a second squad man burns in the cone; sweeping the breath across a group is the attack behaviour's — `CE-3911`, behaviors). ⭐ **Fixed with it:** CE-3906's
burn band (`BurnSystem.VerticalBandM`) now applies only to a building's spots — it had kept the man beside a burning wreck from burning (`th-burning-wreck`). Rails `RoomFireTests.CE3909_…` (window ⇒ Inside + room;
the solid wall ⇒ Wall, outside, at its face); scenarios `fw-hose-through-window`, `fw-hose-at-solid-wall`, `fw-monitor-upstairs-window`.

## 10. v3 — ANY HOUSE BURNS, ROOM BY ROOM *(backend, `2026-12-27`, CE-3906; user ruling R-3135; `build-state: BUILT` — §10.5)*

🔒 User, `2026-12-27` (R-3135): *"any house burns; it is of course not the brick what burns but what is inside rooms (and what we do not have there but we can
pretend it is there) so some spreading from room to room would be nice"*. ⇒ ⛔ SUPERSEDES §7c B-1 (one spot per building, only burnable walls) and B-4's
"brick, concrete and stone stay unburnable" for the CONTENTS (the walls still decide only whether the shell burns).

### 10.0 INVENTORY *(`2026-12-27`)*

📐 `search_graph name_pattern=".*(BuildingLayout|BuildingRoom|BuildingPortal|BuildingFire|RoomFire).*" label=Class` ⇒ `BuildingLayout · BuildingLayoutCache ·
BuildingFireEvent · BuildingFires` (+ `BuildingFireTests`); no room fire exists. ⚠ coverage could not be checked (CLI). What reads a building fire today:

| reader | reads | after §10 |
|---|---|---|
| `BurnSystem` | every holder's burning spots, planar circle | ⭐ + a vertical band (a room's fire burns its floor's men, not the floor above) — W-14 |
| `FireZones` (EQS keep-out, CE-4870; the `fire` cue) | every burning spot as a circle | unchanged — more, smaller circles |
| `FireDouseSystem` (§9) | every spot the water reaches | unchanged ⇒ ⭐ dousing is per room |
| `BuildingDamageSystem.ApplyFire` | "already burning ⇒ no second" | ⭐ per ROOM: a room that holds (or held) a fire is never lit again; append-only; full ⇒ the next record — W-12 |
| the look / IG (`dtFireState` spots) | spots | unchanged shape (a spot is a spot); a building now sends one per burning room ⇒ notes to ui / unreal-ig |
| wrecks (`BurnSystem` ①) | a vehicle's own spot | untouched |

### 10.1 The proven solution

| problem class | how it is solved | ⭐ we take / adapt — because |
|---|---|---|
| a house fire | fire-engineering zone models (CFAST): each ROOM a zone; a fire grows on its fuel load (~400–800 MJ/m² dwelling); it spreads through OPENINGS — an open door in minutes, a closed door holds 20–30 min (a fire door's rating), upward through a stair fastest; it vents out of windows and lights what is outside | ⭐ **adopt the zone graph, not the physics**: a room = a fire spot; the portals are the edges; each edge has a delay by its kind; `age × intensity ≥ delay` (§9's stateless rule, no dice). ⛔ reject heat / smoke transport (no measured need) |

### 10.2 Decisions — engineering leans under R-3135

| # | decision | ⭐ lean |
|---|---|---|
| **W-11** | a room's fuel | every INDOOR room of every building has an assumed contents load: it burns `ContentsSeconds` = 900 s (15 min, a dwelling room's fully developed fire), + the shell's own `BurnSeconds` when its walls burn (timber: +600). Intensity 1. Spot: the room's centre, `FloorZ + 1`, radius = half its corner diagonal |
| **W-12** | the holder | one spot per room on the building's damage record (B-1's holder, the owner rule unchanged); ⭐ append-only (a burnt room keeps its spot ⇒ never relit); a full record (8 rooms) ⇒ the next record of the building, else a new one (the breach precedent) |
| **W-13** | spread through portals | each burning room, every whole second, lights the room on the other side of each of its portals once `age × intensity ≥ delay`: an open door / a gap 60 s · a closed or locked door 600 s · a stair UP 30 s, down 180 s · a window never (it is the way OUT). Door state read live (`DoorStates`) |
| **W-14** | out of the house | a portal to OUTSIDE (a window, a gap, an open door) vents the fire: once `age × intensity ≥ 90 s` the ground 3 m out from it is lit through §9's ground spread (`GroundBurn` decides). The 8-direction ground probe never runs from a room's spot (a fire leaves a house through its openings) and never lights the ground over a footprint |
| **W-15** | what lights a room | a flame (`StructureFlameSystem`) aimed INTO a room through an opening (a clear line to its aim inside the footprint) exposes THAT room (2 s, F-3); a burnable wall still lights the room behind it; napalm and the ground spread light the room nearest where they reach |
| **W-16** | the vertical band | `BurnSystem` burns a body in a spot only within 1.8 m of the spot's height (a room's fire at floor + 1 m) |

### 10.3 UML

```mermaid
classDiagram
  direction LR
  class BuildingLayout { <<exists>> +Rooms +Portals +Faces +RoomAt +RoomNear +LevelAt }
  class BuildingFires { <<exists>> +TryOf at a point (room nearest) +TryOfRoom (new) +RoomSeconds (new) +Burnable every house with rooms }
  class StructureFlameSystem { <<exists>> +a flame aimed into a room (new) }
  class FireSpreadSystem { <<§9>> +the portal pass (new) +the 8-way ground pass skips room spots }
  class BuildingFireEvent { <<exists>> +one ROOM's spot }
  class BuildingDamageSystem { <<exists>> +ApplyFire per room, append-only, next record when full }
  class FireState { <<exists>> +TryAppend (new) }
  class BurnSystem { <<exists>> +vertical band (new) }
  class DoorStates { <<exists>> +door state live }
  StructureFlameSystem --> BuildingFires
  FireSpreadSystem --> BuildingLayout
  FireSpreadSystem --> DoorStates
  FireSpreadSystem --> BuildingFires
  BuildingFires --> BuildingLayout
  BuildingFires --> BuildingFireEvent
  BuildingFireEvent --> BuildingDamageSystem
  BuildingDamageSystem --> FireState
  BurnSystem --> FireState
```
*What the picture shows that prose hid:* no new store and no new writer — rooms are spots on the record the building already has, and the spread is one
more pass in §9's one spread system; the layout (rooms, portals, faces) already existed for movement and sight.

```mermaid
sequenceDiagram
  participant SF as StructureFlameSystem
  participant SP as FireSpreadSystem (each whole second)
  participant BF as BuildingFires
  participant BD as BuildingDamageSystem
  SF->>BF: TryOf(building, aim point) -> the room there
  BF-->>SF: BuildingFireEvent (room centre, contents seconds)
  SF->>BD: event
  BD->>BD: room already holds a spot? no -> append to the record
  SP->>SP: each burning room this node writes
  SP->>BF: portal to room B, age x intensity >= delay(kind, door live)
  BF->>BD: BuildingFireEvent for room B
  SP->>SP: portal to OUTSIDE (window, gap, open door) -> the ground 3 m out (GroundBurn)
```

```mermaid
graph TD
  subgraph SIM["SimHost DamageAssessmentModule, each frame, in order"]
    SF["StructureFlameSystem (room exposure)"]
    WJ["WaterJetSystem"]
    SP["FireSpreadSystem (ground pass + portal pass)"]
    BD["BuildingDamageSystem (ApplyFire per room)"]
    GF["GroundFireSystem"]
    FD["FireDouseSystem (per room)"]
  end
  HO["Health owner: BurnSystem (vertical band)"]
  SF --> WJ --> SP --> BD --> GF --> FD
  BD -->|"dtFireState"| HO
```
*What the picture shows that prose hid:* the room events are produced and consumed in the same module on the record owner's node — nothing crosses a
node; the douse after the writers works per room with no change.

### 10.4 Claim table

| claim | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| rooms and portals exist, door state is live | ✅ `BuildingLayout.cs:12–19` (`BuildingRoom`, `BuildingPortal.Door` "read LIVE"), `DoorStates[int]` (`TerrainObjects.cs:118`) | ✅ DESIGN_Building_Interiors §3a |
| one spot per building, one fire | ✅ `BuildingDamageSystem.cs:209` ("already alight (v1: one fire)") · `BuildingFires.TryOf` (footprint centre) | ✅ §7c B-1 "a room-by-room spread is v2" — this is that v2 |
| only burnable walls burn | ✅ `BuildingFires.Burnable` (a panel with `BurnSeconds > 0`) | ⛔ overturned by R-3135 |
| `BurnSystem` is planar | ✅ `BurnSystem.cs` (dx, dy only) | ⛔ searched, no record ⇒ W-16 |
| `FireState` holds 8 spots; full ⇒ a second holder | ✅ `HeatSource.cs` (`Capacity = 8`, "the building precedent") | ✅ thermal §3c |
| the proven solution is a zone model through openings | — | ⭐ adopted as a graph (10.1) |

### 10.5 As built *(backend, `2026-12-27`; where it differs from 10.2–10.4, THIS wins)*

| item | as built |
|---|---|
| W-11 the room's fuel | ✅ `BuildingFires.ContentsSeconds` 900 + `BurnSecondsOf` (the shell) = `RoomSeconds`; `TryOfRoom` (centre, `FloorZ + 1`, half the corner diagonal); `TryOf(…, at)` = the room nearest a point (`RoomOf`); `Burnable` = every building with an indoor room |
| W-12 the holder | ✅ `BuildingDamageSystem.ApplyFire`: a room whose spot (same centre) is on any of the building's records is never lit again; `FireState.TryAppend` (also the ground record's path); full ⇒ the next record, else one born holding it |
| W-13 / W-14 spread | ✅ `FireSpreadSystem.SpreadRooms` (`PortalDelay`: open door / gap 60 · shut or locked 600 · stair up 30, down 180 · window never; the vent 3 m out after 90 s through a window, a gap or an open door). ⭐ **Deviation, found by `fw-fire-spreads-wood`:** a house whose WALLS burn (timber) also burns through them — its rooms join the 8-way ground pass, so a timber house at a wood's edge still lights the wood (a brick one only through its openings) |
| W-15 lighting a room | ✅ `StructureFlameSystem`: a flame whose aim is ≥ 0.5 m inside a footprint (`InsideBy`; a solid wall's face is not "inside") with a clear line to just short of it exposes the room there or within 1 m (`RoomNear` — 📌 house-2f's stair right behind its back door belongs to no room); the burning-wall path lights the room behind the wall; napalm the room nearest the burst; the ground spread the room under its probe |
| W-16 the vertical band | ✅ `BurnSystem.VerticalBandM` 1.8 |
| the `fire` cue | ⭐ takes `[x, y, z]` + `dz` (`FireZones.CollectSpots`, with the height): a floor's rooms, or a house's fire rather than the wood beside it |
| readers checked | the wreck (`BurnSystem` ①) untouched · `FireZones` / the EQS keep-out read the rooms' circles unchanged · `FireDouseSystem` cools per room (`fw-hose-holds-at-door`) · the look / IG: one `dtFireState` spot per burning room (notes to ui / unreal-ig) · ⚠ behaviors' `AirAttackBehaviors` asks `BurnableAt` — any house now answers (R-3135) |
| `fl-timber-house` | ⚠ its red row ("the man in the timber house is never caught by the jet itself", the Hut Flamer engages him at 9.25 s) fails identically at `e56dfbddbf`, BEFORE §9/§10 — room fire does not change it (the house is one room; he dies at 11 s either way). Not this lane's to chase |
| rails | `RoomFireTests` (6: a brick room's contents; an open door at 60 s, the stair at 30 s; a doused room 4× later; one fire per room; a flame through the door lights that room; 0 B) · `BuildingFireTests.CE3906_*`, `NapalmSystemTests` (both houses now) — red-proved: `Burnable` back to walls · the delay ignored · the stair swapped · the intensity left out · the per-room test dropped · the into-room path dropped |
| scenarios | ✅ `fw-house-burns-room-by-room` (bt-range House A, brick: the east room at 2.25 s, up the stair at 33 s, through the open hall door at 63 s) · ✅ `fw-hose-holds-at-door` (the west room behind the hose never burns; the east room out by 60 s) · ✅ `fw-fire-spreads-wood` re-read with house rows at their height |

### 10.6 How a room fire looks from outside — as ui draws it *(ui, `2026-12-27`, CE-6682; mockup [`UX/room-fire-visuals.svg`](../../UX/room-fire-visuals.svg), `scripts/gen-room-fire-mockup.py`; `build-state: BUILT`)*

📐 Measured first, filming `fw-house-burns-room-by-room` from outside: the upstairs room's flames stood as a column **through the intact roof** at once, a ground-floor room showed
**nothing** outside its walls, and the only trace was a glow behind some glass. ⇒ the shared rule (`FlameLook`, so 2-D, 3-D and any renderer) now reads a building damage record's
spot as a ROOM fire.

| part | rule (starter numbers) |
|---|---|
| inside | the spot's flames, sized to stay under the room's ceiling; no smoke column (seen only through openings) |
| openings to outside | flames + thick smoke (`FlameKind.Vent`, smoke 0.7 × flames) just outside the wall, top half of the opening: an open door / gap from 8 s, a window from 25 s (its glass breaks), a shut or locked door never; grows over 20 s |
| roof | only a room with no indoor room above it, from 90 s, growing over 40 s |
| doused | the vents weaken with the spot's intensity and stop when it goes out |

```mermaid
classDiagram
  direction LR
  class FlameLook { <<exists>> +Resolve : room spots split (new Room) }
  class BuildingDamage { <<exists>> Building }
  class BuildingLayoutCache { <<exists>> +Of +Rooms +Portals +Faces }
  class BuildingFires { <<exists>> +RoomOf }
  class DoorStates { <<exists>> +Of : live door }
  class EffectLayer { <<exists>> +Vent drawn as a spot }
  FlameLook --> BuildingDamage
  FlameLook --> BuildingFires
  FlameLook --> BuildingLayoutCache
  FlameLook --> DoorStates
  EffectLayer --> FlameLook
```
*What it shows:* no new state — the look reads the same record, layout and doors the spread itself reads.

```mermaid
sequenceDiagram
  participant M as map frame
  participant L as FlameLook
  M->>L: Resolve
  L->>L: each burning spot on a BuildingDamage record: RoomOf
  L->>L: inside flame (under the ceiling), Vent per outside opening, roof if top storey and old
  L-->>M: specs
```

*Who calls it:* the same `EffectLayer` every map draws each frame; no new system. Rail `EffectTests.Flame_U6_ARoomFire…` (bt-range House A; under the ceiling, vents outside,
roof only for the top room, 0 B), red-proved by drawing room spots as plain spots. ⚠ A moving building's room fire is drawn as plain spots (no layout in its frame yet).

