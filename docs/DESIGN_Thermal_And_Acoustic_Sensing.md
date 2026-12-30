<!--STATUS
state: LIVE
updated: 2026-12-16 (§8.8b CE-2588 — no Suppress at an unseen man within 8 m: a wall or a floor is between them) · 2026-12-15 (§8.8b CE-2583 — the 6th sense: an enemy in his room or one door / stair away is heard clearly; FaceHeard; no Suppress into a floor, behaviors) · 2026-12-15 (§7 CE-2564 — a near miss: the flat 3 m reach, a height band of his body, through clear air, behaviors) · 2026-12-11 (§8.8a CE-4871 — an animal's sound is a contact only when it is news, behaviors) · 2026-11-19 (§8.6c CE-4666 D-8 — a sound heard through an opening is no SPOT position) · 2026-10-25 (§8.8 AQ104 E ② ③ / AQ105 D — walls and slabs halve a high sound, door sounds and the voice from replicated state) · 2026-10-22 (§8.3a CE-3315 — cursors and seeds are timeline PLACES; the world carries the count, so a restored world goes on hearing) · 2026-10-22 (§8.3 CE-3301 — the ring is created with the solver, so a first load hears as a reload does) · 2026-10-22 (§8.7 CE-2349 — the M1 and the Bradley carry a thermal sight; listed eyes read the receptor) · 2026-10-21 (§8.4 CE-4039 — bit 15 is the solver's pending-ray flag; a Regular ear was deaf to rifles) · 2026-10-21 (§8.6a CE-2348 ③ — a heard burst is placed where it lands; lean awaits the user) · 2026-10-21 (§8.3 CE-3293 — a ring read is as of the reader's own time) · 2026-10-20 (§8.6 CE-3281 — the built-in catalogue is heard; jets as Rotor and silent SUMO cars confirmed by the user) · 2026-10-19 (§8.2 CE-3276, R-3023 — a loud sound carries past the ear range) · 2026-10-12 (CE-2107 built — §8)
build-state: BUILT — A–F approved with the user's three changes (R-205); build rows CE-3060 … CE-3064 (§7); behaviors ② / ③ §8.
current-answer: ⭐ §9 (CE-1987, the sensor on °C contrast — BUILT, as built §9.8); the whole file — §2 inventory, §3 module diagram, §4 classes, §5 sequences, §6 decisions, §7 build order; §8 the behaviors lane's ② / ③ (the AI readers, hiding from a heard point); §8.1 shipped units hear and make sound (CE-2106).
stale-below: nothing — new document.
known-rot: ⛔ 2026-10-27 (CE-1410, R-1042): the shipped trees named here as `*.btree.json` (Library/Sop · Library/Tactics · Demos/HillAttack) are C#-built since — `Hrot.AI.Behaviors/Brains/{BasicInfantrySop,BasicSquadSop,BasicPlatoonSop,BasicVehicleSop,CivilianInertPilotSops,LibraryTactics,DangerCrossing,HillAttackTrees}.cs`, same names, ids and AssetIds (blueprints/DESIGN_Behavior_Self_Registration.md §10d); `.btree.json` is what the EDITOR saves. Read those file paths as history. · §6 D's "position + radius, no identity" — the user (§6.1a K3, R-207) adds a coarse source CLASS to a heard contact; §5.1's SoundContactEvent gains it. §3's SoundEmissionBuffer box and §5.1's buffer participant — as built there is NO buffer; the sound state is on each emitter (§7 as-built CE-3062). §7's "every shipped unit is silent" — the urban types make sound and hear since CE-2106 (§8.1).
known-conflict:
  - docs/HROT-Engine-Guide/HROT-Engine-Guide.md §12.2 and docs/projects/FDP/Toolkits/Fdp.Toolkits.md:732 claim acoustic detection
    "with terrain occlusion" — never built; corrected when CE-3062 lands.
related-designs:
  - designs/undersea/DESIGN_Undersea_Warfare.md — OWNS sound in WATER: a medium per sound, sonar tracks with a bearing and no range (DESIGN, 2026-12-24)
  - designs/modern-front/DESIGN_Drone_War_Behaviours.md — the drone war's named behaviours (DroneRecon / DroneFpvHunt / DroneBomberRaid, ShelterFromAir revised, SkyWatch, the kill chain); adds the face and a thermal cloak to ContrastOf (DW-7)
  - blueprints/RESUME_Sixth_Sense_Room_Alert.md — the frame and measurements of §8.8b (CE-2583)
  - DESIGN_World_Survey_Sensor.md — OWNS BuildingLayout (rooms, portals, stairs) that §8.8b's RoomAlert reads on the muscle
  - designs/sensor-view/DESIGN_Sensor_View.md — the 3-D map's thermal debug view: outlines what the selected thermal observer sees; the sensor's move to °C contrast is CE-1987
  - designs/air-attack/DESIGN_Air_Combat.md — air combat: jets seen and heard; S0 measures the vision range at which a pilot sees a jet
  - designs/thermal/DESIGN_Thermal_Drivers.md — OWNS the thermal DRIVERS every node and an external infrared image generator compute heat from (CE-4646); re-bases this sensor's per-frame heat on them (TD-10)
  - docs/blueprints/Architect_Question_106_Sound_Paths.md — sound round corners / through openings (v2 of §8.8), R-3050
  - docs/DESIGN_Node_Roles_And_Policies.md §3.0a — who hears (Perception only), who makes sound (every 3-D-map node, from replicated state)
  - DESIGN_Checkpoint_And_Dry_Run_Restore.md — OWNS checkpoint restore and R1 (§1k), which found that a restored world stopped hearing; §8.3a here is the fix
  - docs/blueprints/DESIGN_Paused_And_Stepped_Execution.md — step-only systems, step windows and the reload probe (§7e) that measured the ring's thread race (§8.3)
  - docs/blueprints/Architect_Question_95_Sound_Signatures_And_Lossless_Hearing.md — a sound signature per weapon (A), hearing bounded by distance not terrain (B), a lossless emission ring (C) — OPEN, leans await the user
  - docs/DESIGN_Node_Roles_And_Policies.md — §3.5 (R-3015, CE-1148): the shot / detonation ingress moves to every node with an own-sample skip, replacing §3a's Perception && !MuscleGround branch and its named limit.
  - docs/designs/weather/DESIGN_Weather_And_Time.md — S2 gives thermal and hearing the weather and the time of day (row F's "not asked")
  - docs/designs/audio/DESIGN_FPS_Audio.md — PLAYS sound to the FPS operator; reuses this file's AcousticSignatureDto ranges and SoundSourceClass as its audible ranges and movement-sound classes (AU-4), so the operator hears what the AI hears
  - docs/designs/vehicle-tactics/DESIGN_FPV_Drone.md — the Rotor sound class (7) and an airborne flyer audible at any speed
  - docs/designs/vehicle-tactics/DESIGN_Urban_Armour_Tactics.md — adds a rotor sound class so a vehicle can hear an FPV drone (M7)
  - DESIGN_World_Query_Seam.md — hearing through walls and around corners (WQ-E): a loudness model reading the TKB ranges (⭐ §8.2 R-3023 — loud classes already carry past the ear: the first step of it)
    as threshold distances, then Building Interiors' B-6 behind IWorldQuery.Trace(Sound).
  - docs/blueprints/Architect_Question_85_Hit_Chance.md — OWNS hit chance; proposes that a near miss (§6 G) spoils the target's aim (suppression).
  - docs/DESIGN_Sensors_And_Doctrine.md — OWNS the sensor form, the memory stage, TargetMemory and G6; this file is its S7 (§9 row, §11.2 G6).
  - docs/blueprints/Architect_Question_82_One_Sensor_Form.md — rulings E (push stimuli feed the memory stage) and I (one pipeline per sense) this builds.
  - docs/designs/eqs-2/EQS_Design_v1.3_final.md — OWNS the template / generator / filter shape the two new templates follow.
  - docs/designs/brain-split/BS-1-DESIGN.md — OWNS the shot path (FireProcessingSystem) that now also makes heat and sound.
  - docs/designs/indirect-fire/DESIGN_Indirect_Fire.md — §3.8: a Brain-only node now reads detonations too (MunitionDetonationIngress), for a fire-mission observer who judges bursts with his OWN sight check — no heat or sound runs there.
  - docs/DESIGN_Decision_Layer.md — the behaviors lane's ROE (R-200): ReturnFire answers a Hit or a NearMiss (§6 G).
  - docs/designs/packs-1/DESIGN.md §7.B — introduced TargetHeardEvent; retired here (§6 A).
  - docs/DESIGN_Eqs_Consuming_Behaviours.md — OWNS TakeCover / FallBack; §8 here points their sensor at a heard contact's position.
  - docs/DESIGN_Decision_Layer.md §3.3b — OWNS CombatPosture, whose PostureSensors §8 points the same way.
  - docs/blueprints/Architect_Question_104_Area_And_Building_Combat.md — OWNS E (sound through walls / floors, door sounds); §8.8 here builds ② ③
  - docs/blueprints/Architect_Question_105_Squad_Callouts.md — OWNS D (a shout is a voice the enemy hears); §8.8 here builds it
  - DESIGN_Terrain_Combat_Tuning.md §5a — the hearing debug layer: emitter rings and heard estimates (HeardTraces), recorded for replay (CE-3117).
-->

# Thermal and acoustic sensing — S7 (`CE-3055`)

🔒 **User, `2026-10-05`** (R-205): *"Moving entity also makes sound. Hearability params to be added to to the tkb. I want Shot
from north realism. Hot when running or firing - pls implement some simple heat accumulation and cooldown. … Otherwise
approved."* — approving leans A–F of the S7 pass with three changes: movement is a sound source, hearing parameters live in
the TKB, and a heard contact is **anonymous** (G6), not the shooter.

## 1. In one paragraph

Two new perception templates on the existing sensor form, nothing beside it. **Thermal** is vision's chain plus a signature
filter; the signature is a per-type TKB base plus **heat** that builds while the entity runs or fires and cools when it stops.
**Acoustic** reads a short buffer of this tick's **sound emissions** (shots, detonations, moving entities, each with a TKB
audible range) and answers with **anonymous** estimates — a position off by an error that grows with distance, plus an
uncertainty radius. The Brain's memory keeps them as anonymous contacts that merge when a sense confirms what is there. The old
hearing pipeline, which nothing in production feeds or reads, is retired.

## 2. INVENTORY *(measured `2026-10-05`)*

`search_graph(name_pattern=".*(Audio|Acoustic|Thermal|Heat|Sound|Hearing|Heard).*", label="Class")` → **total 12**, `has_more:
false`: `AcousticSensorDto`, `ThermalSensorDto`, `AudioPerceptionSystem`, `AudioStimulusEvent`, `TargetHeardEvent`,
`AudioTargetDetected`, its egress and IG ingress translators, three test classes, two unrelated editor heatmap renderers.
⚠ `check_index_coverage` not run (CLI gap). Corroborated by two read-only sweeps (grep + reads) and spot-checks below.

| fact | where |
|---|---|
| nothing in production creates a sound (`new AudioStimulusEvent` only in tests) | grep, 0 non-test hits |
| `AudioPerceptionSystem` is registered only by the two FDP examples | `HeadlessDemoApp.cs:354`, `UrbanCombatNewScenario.cs:589` |
| its `TargetHeardEvent` has no consumer; the egress runs on every Muscle over an event nobody publishes | `SimHostAuxiliaryTranslatorPack.cs:86`; IG ingress `NedIgTranslators.cs:34` feeds nothing |
| `ThermalSensorDto.MinSignature` is read nowhere; no entity carries a heat signature | `SensorEntryDto.cs:79`; searched TKB DTOs, components, topics, scenarios |
| no loudness / audible field on weapons, detonations or vehicles; no engine data at all | `WeaponCapabilitiesDto.cs`, `DetonationNotification.cs`, `VehicleParametersDto` |
| `ThreatEvaluationSystem` stamps every contact `Visual` | `ThreatEvaluationSystem.cs:123` |
| utility's `HasLineOfSight` reads that Visual bit ⇒ any other sense would read as "in sight" | `StandardInputs.cs:185` |
| `SensorTrackStateEvent` / DDS `SensorTrackState` carry no modality | `PerceptionEvents.cs:91-109`, `SimDescriptors.cs:290-306` |
| Perception always runs in the same process as MuscleGround (where shots and movement happen) | `SimHostApp.cs:187,261`, `StrideNodeBootstrapper.cs:67` |
| `TargetMemory` is keyed by entity id; 7 production readers dereference the id | `ThreatEvaluationSystem`, `StandardInputs`, `UtilityScorer`, `ThreatMatrixAssignmentSystem`, `SquadPerceptionMergeSystem`, `CgfNodes`, `HillAttackTankNodes` |
| vision's reusable pieces | `VisionBroadphase.Select`, `StrategySightTest` / `ILosStrategy`, `DistanceScoreTest`, `SensorMemoryStage` (`VisualPerception.cs:33-40`) |

## 3. Who registers what, on which node, and who calls it each frame

```mermaid
graph TD
  subgraph SimHost["SimHost — MuscleGround + Perception (one process)"]
    FPS["FireProcessingSystem (existing, CombatModule)"]
    HRS["HitResolutionSystem (existing)"]
    HEAT["ThermalHeatSystem (NEW, Simulation)"]
    SND["SoundEmissionSystem (NEW, Simulation)"]
    BUF[("SoundEmissionBuffer singleton (NEW)")]
    EQS["EqsSolverSystem (existing, EqsModule 10 Hz)"]
    TT["ThermalPerception template (NEW)"]
    AT["AcousticPerception template (NEW)"]
    MEM["SensorMemoryStage (existing, grows)"]
    EG1["SensorTrackState egress (existing, + Modality)"]
    EG2["SoundContact egress (NEW, replaces AudioTargetDetected)"]
  end
  subgraph CGF["CGF — Brain"]
    IN1["SensorTrackState ingress (existing)"]
    IN2["SoundContact ingress (NEW)"]
    ASTU["ActiveSensorTracksUpdateSystem (existing)"]
    TES["ThreatEvaluationSystem (existing, grows)"]
    TM[("TargetMemory (grows: anonymous slots)")]
  end
  OLD["AudioPerceptionSystem + TargetHeardEvent + AudioTargetDetected (RETIRED)"]
  FPS -->|shot| HEAT
  FPS -->|shot| SND
  HRS -->|detonation| SND
  SND --> BUF
  EQS --> TT
  EQS --> AT
  TT -->|reads signature| HEAT
  AT -->|reads| BUF
  EQS --> MEM
  MEM --> EG1
  MEM --> EG2
  EG1 -.DDS.-> IN1
  EG2 -.DDS.-> IN2
  IN1 --> ASTU --> TES
  IN2 --> TES
  TES --> TM
  style OLD fill:#f99,stroke:#c00
```

*What the picture shows that prose hid:* every producer sits in the same process as the sensors that read it, so the only new
wire is the RESULT (`SoundContact`), never the stimulus. The red box has no edge in or out — it is retired, not rewired. The
editor (CGF == editor, one world) composes the same SimHost-side systems through its perception capability, so the picture
holds there with the DDS edges collapsed.

## 3a. Perception on ANOTHER node *(🔒 user, `2026-10-05`: "may be distributed in the future (like perception on different node) so pls count with some kind of distribution of the inputs for the sensors from their producers")*

⭐ **Rule: heat and sound are DERIVED where the sensor solves, from inputs that are already published — nothing new is
published for them.** `ThermalHeatSystem` and `SoundEmissionSystem` are composed by the PERCEPTION capability
(`EqsSolverStartup.PopulateSystems`), not by the Muscle, so they follow the solver to whichever node it runs on.

| input | on a Perception-only node | code | design |
|---|---|---|---|
| positions (→ measured speed for running heat and movement sound) | ✅ every entity replicates, and remote entities are dead-reckoned EVERY tick on every node, so the per-tick distance is smooth | `NedReplicationModule.cs:469` | ✅ `docs/DESIGN_Dead_Reckoning.md` R1 / §5.1 |
| shots (→ firing heat, shot sound) | ⛔ **GAP**: the Muscle publishes `WeaponFire`, but only the IG ingests it back into `WeaponFireNotification` | `NedIgTranslators.cs:36`; Perception group adds only EQS translators (`SimHostAuxiliaryTranslatorPack.cs`) | ⛔ searched, none found ⇒ `CE-3065` |
| detonations (→ detonation sound) | ⛔ **GAP**: `MunitionDetonation` ingress is on the IG and on MuscleGround only | `SimHostAuxiliaryTranslatorPack.cs:90`, `NedIgTranslators.cs:38` | ⛔ ⇒ `CE-3065` |
| TKB signatures (heat / audible ranges) | ✅ stamped by `SignatureTkbTranslator` on every node that registers the components | `TkbTranslatorSet.Base()` | — |

⇒ `CE-3065`: add the `WeaponFire` and `MunitionDetonation` ingress for a node that is Perception WITHOUT MuscleGround (with it, the
local events already exist — ingesting them too would count each shot twice). ⭐ Both arrive `IsRemote = true`; heat and sound
accept remote events (only `DamageCalculationSystem` skips them).

⛔ **SUPERSEDED `2026-10-17` by [Node Roles §3.5](DESIGN_Node_Roles_And_Policies.md) (CE-1148 S2, R-3015):** the shot / burst / mark pairs are in the shared pack on EVERY node and the ingress drops the node's own samples by `SourceNodeId`; no role branch or exclusion remains. The text below is the prior as-built.

⭐ **As-built `CE-3065` (`2026-10-05`)** — `SimHostAuxiliaryTranslatorPack`: Perception && !MuscleGround ⇒ `WeaponFireIngressTranslator`
+ `MunitionDetonationIngressTranslator`; ⚠ **one correction found while building it:** the heard-contact EGRESS
(`AudioTargetDetectedEgressTranslator`) sat behind the MuscleGround gate, but its producer is the memory stage, which runs with the
SOLVER — it now sits beside `EqsResultEventEgressTranslator` (Perception || MuscleGround). Detonations need no extra rule: they exist
only for a hit on an entity (`HitResolutionSystem`), and the ingress keeps exactly those. Rail: `SimHostAuxiliaryTranslatorPackTests`.
⚠ **Known limit:** a node that is Perception AND MuscleGround reads no `WeaponFire`, so it does not hear shots of units simulated on
ANOTHER MuscleGround node (two SimHosts). ⛔ Not built: no such topology exists, and reading its own samples back would heat each
local shooter twice. **What would change it:** a second MuscleGround node — then the ingress skips shooters this node fires for
(an authority check, as `EqsResultIngressTranslator`'s echo rule does) instead of keying on the role.

⛔ **Rejected: publishing `ThermalState` from the Muscle.** A continuous per-entity topic for a value every node can compute from
what it already receives. ⚠ **What would change it:** a heat source that is NOT observable from published data — engine load,
a running generator, a weapon's barrel temperature beyond shots fired. Then that one input gets published (or folded into an
existing state topic), and the rest stays derived.

## 4. Classes

```mermaid
classDiagram
  direction LR
  class ThermalSignatureDto { <<NEW TKB>> BaseSignature RunningHeatPerSecond FiringHeatPerShot CooldownPerSecond }
  class AcousticSignatureDto { <<NEW TKB>> MovingAudibleRange ReferenceSpeed FiringAudibleRange DetonationAudibleRange }
  class SignaturesDto { <<NEW TKB descriptor "Perception.Signatures">> Thermal Acoustic }
  class SignatureTkbTranslator { <<NEW>> stamps ThermalState + AcousticEmitter }
  class ThermalState { <<NEW component, NoScenario>> Base Heat RunningRate FiringPerShot Cooldown +Signature() }
  class AcousticEmitter { <<NEW component, NoScenario>> MovingRange ReferenceSpeed FiringRange DetonationRange }
  class ThermalHeatSystem { <<NEW>> heat += running + shots; heat -= heat x cooldown x dt }
  class SoundEmissionSystem { <<NEW>> shots, detonations, movers into the buffer }
  class SoundEmission { <<NEW value>> Serial Source Position AudibleRange Kind Tick }
  class SoundEmissionBuffer { <<NEW singleton>> last 0.5 s of emissions }
  class ThermalPerception { <<NEW template>> VisionBroadphase + StrategySightTest + SignatureFilterTest }
  class SignatureFilterTest { <<NEW filter>> signature >= sensor MinSignature }
  class AcousticPerception { <<NEW template>> AcousticGenerator + DistanceScoreTest }
  class AcousticGenerator { <<NEW>> emissions in range, other force, estimate + radius }
  class AcousticSensorDto { <<existing, grows>> Range +UncertaintyPerMeter }
  class ThermalSensorDto { <<existing>> Range FieldOfViewDegrees MinSignature }
  class SensorMemoryStage { <<existing, grows>> acoustic answers -> SoundContactEvent }
  class SoundContactEvent { <<NEW>> Observer X Y Z Radius Kind Tick }
  class SensorTrackStateEvent { <<existing, grows>> +Modality }
  class TargetMemory { <<existing, grows>> +Radius[] +IsAnonymous(i) }
  class ThreatEvaluationSystem { <<existing, grows>> modality from the track; anonymous merge }
  class VisionBroadphase { <<existing>> }
  class StrategySightTest { <<existing>> }
  SignaturesDto *-- ThermalSignatureDto
  SignaturesDto *-- AcousticSignatureDto
  SignatureTkbTranslator ..> SignaturesDto
  SignatureTkbTranslator ..> ThermalState
  SignatureTkbTranslator ..> AcousticEmitter
  ThermalHeatSystem ..> ThermalState
  SoundEmissionSystem ..> AcousticEmitter
  SoundEmissionSystem ..> SoundEmissionBuffer
  SoundEmissionBuffer o-- SoundEmission
  ThermalPerception ..> VisionBroadphase
  ThermalPerception ..> StrategySightTest
  ThermalPerception ..> SignatureFilterTest
  SignatureFilterTest ..> ThermalState
  SignatureFilterTest ..> ThermalSensorDto
  AcousticPerception ..> AcousticGenerator
  AcousticGenerator ..> SoundEmissionBuffer
  AcousticGenerator ..> AcousticSensorDto
  SensorMemoryStage ..> SoundContactEvent
  SensorMemoryStage ..> SensorTrackStateEvent
  ThreatEvaluationSystem ..> TargetMemory
  ThreatEvaluationSystem ..> SoundContactEvent
```

*What the picture shows that prose hid:* the only existing types that change are the memory stage, the track event, the
threat system and `TargetMemory` — the sensor child, its factory, the solver and the reader API are untouched.

## 5. Sequences

### 5.1 A shot is heard from the north, then the shooter is seen

```mermaid
sequenceDiagram
  participant F as FireProcessingSystem (SimHost)
  participant S as SoundEmissionSystem
  participant B as SoundEmissionBuffer
  participant E as EqsSolverSystem (acoustic sensor)
  participant M as SensorMemoryStage
  participant W as DDS SoundContact
  participant T as ThreatEvaluationSystem (CGF)
  participant TM as TargetMemory
  F->>S: WeaponFireNotification (shooter)
  S->>B: emission {serial, shooter pos, FiringAudibleRange, Shot}
  E->>B: emissions since my last serial
  E->>E: in range (emitter range and sensor range), other force
  E->>E: estimate = true pos + deterministic error, radius = k x distance
  E->>M: positional answer (no entity id)
  M->>W: SoundContactEvent {observer, estimate, radius, Shot}
  W->>T: SoundContactEvent on the Brain
  T->>TM: known contact within radius? refresh it, add Acoustic
  T->>TM: else anonymous contact within radius? fuse (shrink radius)
  T->>TM: else new anonymous slot
  Note over T,TM: later a visual track is acquired inside the radius
  T->>TM: the anonymous slot becomes that entity (freshness kept)
```

*What the picture shows that prose hid:* the identity never crosses the wire — the Brain learns only "something at about
here". Merging is spatial on the Brain, so it is honest: a second shooter nearby merges into the same contact, exactly as a
listener would hear it.

### 5.2 Heat

```mermaid
sequenceDiagram
  participant H as ThermalHeatSystem (each tick)
  participant TS as ThermalState
  participant E as EqsSolverSystem (thermal sensor)
  participant G as SignatureFilterTest
  H->>TS: heat += RunningHeatPerSecond x min(1, speed / ReferenceSpeed) x dt
  H->>TS: heat += FiringHeatPerShot per shot this tick
  H->>TS: heat -= heat x CooldownPerSecond x dt, clamp 0..1
  E->>G: candidate passed range, FOV and sight
  G->>TS: Signature = Base + max(Heat, BarrelHeat) x (1 - Base)
  G-->>E: keep if Signature >= sensor MinSignature
```

⭐ **`CE-1358` (`2026-10-25`) — the BARREL is a second heat source.** `ThermalHeatSystem` also writes `ThermalState.BarrelHeat`: the
hottest barrel of the unit (`WeaponState.Heat`, its own mounts and the station weapons it carries), single-shot guns included. The
rule that heats and cools a barrel is `BarrelHeat` — 📄 [`DESIGN_Weapon_Layers.md` §5k](DESIGN_Weapon_Layers.md).
`FiringHeatPerShot` stays the BODY's share.

## 6. Decisions — why

| # | decision | why | rejected |
|---|---|---|---|
| **A** | retire `AudioPerceptionSystem`, `AudioStimulusEvent`, `TargetHeardEvent`, the `AudioTargetDetected` translators; the descriptor id 84 is reused for `SoundContact` | nothing in production feeds or reads them (§2); AQ82 ruling I: one pipeline per sense | keeping it beside the sensor form — two hearing pipelines |
| **B** | hearing is a TEMPLATE whose generator reads a 0.5 s emission buffer, each sensor remembering the last serial it heard | AQ82 ruling E (push stimuli feed the memory stage) inside the one solver; the window covers a sensor the budget defers by a tick or more (§5.3 of the sensors design) | a push system writing memory directly — a second path around the budget and the memory stage |
| **C** | sources: shots, detonations, and every entity moving faster than 0.5 m/s, range scaled by `speed / ReferenceSpeed`; audible ranges in the TKB (`AcousticSignatureDto`) | 🔒 user: *"Moving entity also makes sound. Hearability params to be added to the tkb."* | engine sound — no engine data exists; movement speed stands in for it |
| **D** | ⚠ *amended by §6.1a K3 (R-207): it also carries a coarse source class* — a heard contact is ANONYMOUS: position estimate + uncertainty radius; error and radius grow with distance; deterministic (hash of emission serial and listener), so replay is exact | 🔒 user: *"I want Shot from north realism."* (G6) | the shooter's id — "omniscient hearing"; random noise — breaks determinism |
| **D′** | the Brain merges spatially: refresh a known contact inside the radius, else fuse with an anonymous one (radius shrinks), else a new slot; a sighting inside the radius absorbs it | the identity never crosses the wire, so only position can merge it | a hidden true id carried for merging — the AI would act on knowledge it does not have |
| **D″** | anonymous slots live in `TargetMemory` (a reserved id range + a new `Radius[]`); the readers that need an ENTITY (aim, fire, entity reads) skip them, the ones that need a POSITION (face, move, flee, squad share) use them | one memory, one freshness rule (R-194); the 7 readers in §2 split cleanly into those two kinds | a second "anonymous memory" component — two memories for every reader to merge |
| **E** | heat: `heat += running + shots`, `heat -= heat × cooldown × dt`, `Signature = Base + Heat × (1 − Base)`; parameters in the TKB (`ThermalSignatureDto`) | 🔒 user: *"Hot when running or firing - pls implement some simple heat accumulation and cooldown."* | a temperature simulation — no heat model to feed it |
| **F** | thermal = vision's broadphase + sight + the signature filter, its own template reading the thermal sensor's range and FOV | reuse; the only difference from sight is what makes a target detectable | weather / night attenuation — not asked |
| **G** | the track carries its MODALITY (event + IDL); memory ORs the real one in; ROE `ReturnFire` answers a Hit or a **NearMiss** (a bullet passing within 3 m of a unit of ANOTHER SIDE than the shooter, from the ballistics step — ⚠ corrected `2026-10-05`: the first wording said "a unit it was not aimed at", which wrongly excluded the missed target itself) — this is `CE-2096`, approved as R-206 | without modality a thermal or heard contact reads as "in sight" (§2); a near miss is the "shot at" a unit can actually tell | ReturnFire on any heard shot — a unit would return fire at a distant firefight |

⚠ **What would change it:** if heard contacts must ALSO carry a direction-only form (bearing, no range), D grows a bearing
field; the radius already covers "about here", which is what "from the north" needs for movement and facing.

### 6.1 Behaviors-lane review of D″ and the `CE-3063` frame *(`2026-10-05`, behaviors; answered by the user in §6.1a)*

⭐ **The reader inventory is larger than the frame's seven.** Measured: grep of `EntityIds[` over production, plus every
production file naming `TargetMemory` (54 files). ⚠ The list comes from grep: the graph's `search_code` returned 0 hits for this pattern on a fresh index, and
`check_index_coverage` is not reachable through the CLI.

| reader | kind | what D″ asks of it |
|---|---|---|
| `UtilityScorer.cs:243` (candidate gather) — feeds `ThreatRankingDecision`, the `RankCandidates` node and `EqsTacticsNodes.TopThreat` | ENTITY | skip anonymous slots |
| `ThreatMatrixAssignmentSystem.cs:84,108` | ENTITY | skip anonymous slots (`:122` is an id match, safe) |
| `TargetMemoryTranslator.cs:52` (scenario save: `new Entity((ulong)id)` + remap) | ENTITY | ⚠ **missing from the frame.** Backend ① decides: lean is to **not save** anonymous slots (a heard sound is transient) |
| `InsurgentNodes.cs:84`, `UrbanCombatNewScenario.cs:769` (examples, `EntityIds[0]`) | ENTITY | skip anonymous slots |
| `StandardInputs.cs:161,183`, `CgfNodes.cs:437`, `HillAttackTankNodes.cs:145,234`, `EqsTacticsNodes.cs:176` | id match | safe by construction (a negative id never equals a real target) |
| `SquadPerceptionMergeSystem.cs:76` | POSITION | copy anonymous slots, merging them by position (frame ②) |
| `Accurate/CheapLineOfSightTest.cs` (`ThreatScores[0]` gate), `MissionDirectorSystem.cs:176`, `TrafficBrainSystem.cs:57`, `LineOfSightGizmo`, `TargetMemoryOverlaySource`, `PerceptionMapLayer` | POSITION / score | may use anonymous slots unchanged (the overlays should draw the radius) |

⛔ **Two gaps the frame does not cover:**

1. **K3 needs the sound KIND in memory.** ① adds `Radius[]` only, and `Modalities[]` says "acoustic", not shot / detonation /
   movement. ⇒ a danger table per `SoundKind` cannot be read at read time (R-201). Lean: ① also stores one byte per slot
   (`SoundKinds[]`, 0 on identified slots; a fused slot keeps the loudest kind).
2. **③ needs EQS to take a POSITION as its threat.** The SOP's contact rows fire on `SensedFresh(FirstThreat)`
   (`BasicInfantrySop.btree.json`) and run `TakeCover` / `FallBack` (`DESIGN_Eqs_Consuming_Behaviours.md` §2), which point the
   sensor's `ContextSlot1` at the top threat's ENTITY. The cover tests read that entity's `SimTransform`
   (`AccurateLineOfSightTest.cs:87`). With K2 = yes, a unit that only HEARD a shot gets `FirstThreat`, the ranking finds no entity,
   and `TakeCover` returns Success at once, so the unit does nothing. Lean: `EqsSensor` gains a context POINT used when slot 1 is
   null, the cover / exposure tests read it, and `TopThreat` falls back to the freshest anonymous slot's position. The behaviors
   lane builds this as part of ③, as a named cross-lane edit to EQS.

⛔ SUPERSEDED (same day, by the user's answers below): *"K1 agree (negative ids) · K2 agree with gap 2 · K3 agree with gap 1
(a fixed danger per `SoundKind`) · K4 agree."*

#### 6.1a The user's answers *(`2026-10-05`, R-207)*

| # | 🔒 user | ⇒ what it means |
|---|---|---|
| **K1** | *"would a new flag hurt? why encoding a property into id?"* | ✅ **A FLAG — approved** (🔒 user, follow-up: *"K1 flag approved"*). It costs 16 bytes (`MaxTrackedTargets` = 16). `TargetMemory` is not replicated (no reference under `Hrot/Network`), and the only serializer is `TargetMemoryTranslator`. The id field still holds a stable synthetic serial per heard contact, because a behaviour follows ONE contact across ticks (`EqsTacticsState.Threat`) and `TopChanged` compares ids. A negative serial is kept only as a backstop, so a reader that forgets the flag still never matches a real entity. `IsAnonymous` reads the flag |
| **K2** | *"yes hide from a point is OK. we could also think about switching the entity state to 'alerted'."* | ✅ K2 = yes, with gap 2 (an EQS context point) approved. ⭐ "Alerted" is filed as `CE-2104`; its design home already exists: `DESIGN_Decision_Layer.md` §4 level ② (an HSM SOP with relaxed / alert / engaged modes) and the reaction urgency `Alert` (§4, `CE-2078`). 🔒 **User, follow-up:** *"i think alerted is more an AI-internal flag, not published as unit state to others"* ⇒ AI-private: it lives in the Brain's behaviour state, with no network or IG field. ⭐ **Measured `2026-10-05`: it needs no new flag** — it is the `Alert` state of an HSM SOP, entered on `Sensor.FirstThreat` (a heard contact raises it, `ThreatEvaluationSystem.cs:177`) and left on `Sensor.AllClear` (`:179`), delivered by `CE-3040` |
| **K3** | *"no, the vehicle engine or human steps or shot sounds usually carry at least some kind-like identification, it is almost never a completely anonymous - and allows to estimate danger level"* | ⛔ **overturns D's "position + radius only"** (§6 D). A heard contact carries a COARSE SOURCE CLASS (e.g. footsteps · wheeled engine · tracked engine · small arms · heavy weapon · explosion), never an identity. ⇒ ① the TKB authors the class (`AcousticSignatureDto` for movement, the weapon for its shot), the estimate and `SoundContactEvent` carry it, memory keeps one byte per slot. Danger is read per class at read time (R-201). ⭐ The class also guards merging: footsteps never fuse with a tank engine, and a sighting absorbs only a compatible class. Gap 1 grows from "store the kind" into this |
| **K4** | *"your choice"* | ✅ `CE-3054` B–D first (behaviors), then ① (backend) and ②③ (behaviors) |

## 7. Build order *(backend unless noted)*

⭐ **As-built `CE-3060` (`2026-10-05`):** the memory stage keeps, per target, the OR of the KINDS of the unit's sensors holding it
and re-publishes an Acquired when that set changes on a target still held (no Lost); `SensorTrackStateEvent.Modality`, DDS
`SensorTrackState.Modality` (byte), `ActiveSensorTracks.Modalities[]`, and `ThreatEvaluationSystem` writes the real kinds into
memory. A 0 kind (an older writer) reads as Visual. Rails: `EqsModuleTests.S7_TheTrackCarriesTheKindsHoldingIt_AndAKindChangeIsRepublished_CE3060`,
`SensorChangedEventTests.TheTrackKeepsItsKinds_AndTheMemoryTakesThem_CE3060`; the S4 union rail now also asserts the kind.

⭐ **As-built `CE-3061` (`2026-10-05`)**, matching §4 / §5.2 with three precisions:
- **speed is MEASURED** as distance moved per tick (`ThermalState.LastX/Y/Z`), not read from `SimVelocity` — not every kinematics
  path writes it, distance moved counts every mover. `ReferenceSpeed` lives on `ThermalSignatureDto` too (0 ⇒ 5 m/s).
- **vision's generator is shared, not copied**: `VisualSensorGenerator` takes an optional optics function; thermal passes
  `ThermalPerception.Optics` (the thermal sensor's own range / FOV). The template is `SignatureFilterTest` + `StrategySightTest`
  + `DistanceScoreTest`; a target with no `ThermalState` is cold (never seen).
- **one composition point**: `EqsSolverStartup.PopulateSystems` adds `ThermalHeatSystem` to the main loop and every perception
  capability calls it (SimHost, editor, Stride); `EqsSolverStartup.Register` registers `ThermalState` (Stride's mode 2 registers
  only a muscle subset); `ThermalPerception` is registered beside `VisualPerception` in `EqsModule.ForTerrainHost`;
  `SignatureTkbTranslator` is in `TkbTranslatorSet.Base()`. Component ids 330 / 331 (a gap after 317 — no lane blocks in that table).
Rails: `ThermalHeatSystemTests` (3: at rest = base · running builds heat then it cools · each shot heats the shooter only),
`EqsModuleTests.S7_TheThermalSensor_SeesATargetOnlyOnceItIsHotEnough_CE3061`.

⭐ **As-built `CE-3062` (`2026-10-05`) — ⚠ ONE DEVIATION from §3–§5.1: there is NO `SoundEmissionBuffer`.** The solver runs on a
background SNAPSHOT (`EqsModule`, `SlowBackground(10)`), so a shared managed list written by the main loop and read by the solver
would be a data race. ⇒ the sound state lives ON EACH EMITTER (`AcousticEmitter`, unmanaged, id 331): `CurrentMovingRange`
(from measured speed), `ShotTimeLeft` + where it was fired, `DetonationTimeLeft` + where it burst — `SoundEmissionSystem`
writes them on the main loop, the 0.5 s linger replaces the buffer window. The generator (`AcousticSensorGenerator`) walks the
other-force entities near the unit with `VisionBroadphase` (all round, no line of sight) and answers one POSITIONAL estimate per
audible sound (entity id 0, kind in flag bits 8–9, the uncertainty radius carried exactly in `Score` — the template has no score
test). The memory stage turns an acoustic sensor's answers into `SoundContactEvent`s (no `SensorContactList`, no track — the
identity never leaves the solver). On the wire, `AudioTargetDetected` (id 84 kept) lost `SourceEntityIndex` and gained `Radius` +
`Kind`; the IG ingress (unread) is retired and the Brain gets `SimHost/AudioTargetDetectedIngressTranslator`. Retired:
`AudioPerceptionSystem`, `AudioStimulusEvent` (4001), `TargetHeardEvent` (4004) — ids reserved, not reused. The stale "terrain
occlusion" claims (Engine Guide §12.2, `Fdp.Toolkits.md`) and the NED / network-stack tables are corrected.
⚠ So §3's `BUF` box and §5.1's `B` participant read "the emitter's own sound state". Rails: `SoundEmissionSystemTests` (3),
`EqsModuleTests.S7_TheAcousticSensor_HearsAnonymousEstimates_NotIdentities_CE3062`, `AudioTargetDetectedEgressTranslatorTests` (3, new shape).

⭐ **As-built `CE-3063` SENSOR HALF (`2026-10-05`, backend; the memory half waits for `CE-3054` B–D per K4)** — the coarse
source class of §6.1a K3, end to end up to the Brain:
- **TKB:** `SoundSourceClass` (`Unknown 0 · Footsteps · WheeledEngine · TrackedEngine · SmallArms · HeavyWeapon · Explosion`, in
  `SignaturesDto.cs`); `AcousticSignatureDto` gains `MovingClass`, `FiringClass`, `DetonationClass` (unset ⇒ `Explosion`).
  ⚠ **Deviation from K3's "the weapon for its shot":** the firing class is per ENTITY TYPE, not per weapon mount — a tank's coax
  reads as its main gun. ⇒ follow-up when a mixed-weapon platform needs it (a per-mount class on `WeaponMountDto`, looked up by
  `WeaponFireNotification.WeaponIndex`).
- **Emitter → answer → event → wire:** `AcousticEmitter.{Moving,Firing,Detonation}Class` (stamped by `SignatureTkbTranslator`);
  the generator writes the class in answer flag bits 10–12 (`AcousticPerception.ClassShift/ClassMask`); the memory stage copies it
  into `SoundContactEvent.SourceClass`; DDS `AudioTargetDetected.SourceClass`, both translators carry it. `Unknown` is compatible
  with every class when the memory merges (the memory half's rule).
- Rails: `SoundEmissionSystemTests.TheTkbAuthorsTheSourceClass_AndADetonationDefaultsToAnExplosion_CE3063`; the S7 acoustic rail
  asserts the class; `AudioTargetDetectedEgressTranslatorTests` asserts it crosses the wire.
- ⚠ **Finding:** no shipped TKB data authors `SignaturesDto` yet (searched the repo for `AcousticSignatureDto` / `MovingAudibleRange`:
  code and tests only) ⇒ in every shipped scenario units are silent and cold until their types get signatures.
⭐ **As-built `CE-3063` MEMORY HALF (`2026-10-05`, backend, after `CE-3054` B–D landed — K4)** — ① of the frame, matching §5.1 /
§6 D′–D″ / §6.1a:
- **Storage (`TargetMemory`):** per slot `Anonymous` (the K1 flag), `Radius`, `SourceClass`; `AnonymousSerial` gives each heard
  contact a stable synthetic NEGATIVE id (a behaviour follows ONE contact across ticks; a reader that forgets the flag still never
  matches a real entity). ⭐ `TargetMemory.IsAnonymous(in mem, i)` is THE rule every reader calls. `Sort` / `Forget` carry the new
  fields (sort extracted into one `Sort`).
- **Merge (`TargetMemory.HearContact`, called by `ThreatEvaluationSystem` for each `SoundContactEvent` of the unit):** an
  identified contact inside the radius is refreshed (nearest, Acoustic kind added) · else a compatible-class anonymous contact
  whose circle meets the estimate is FUSED (inverse-variance mean, `1/r² = 1/r₁² + 1/r₂²` — the radius shrinks) · else a new slot.
  Boost per heard contact `PerceptionConstants.HeardBoostPerContact` = 50 × 0.1 s (continuous hearing = continuous sight; one
  shot ≈ 40 s of "something there").
- **Absorb (`TargetMemory.AbsorbBySighting`, before each track's refresh):** a sighting inside a compatible anonymous circle
  BECOMES that contact (id replaced, flag cleared, class kept; if the entity already had a slot, the anonymous one merges in).
  Compatibility = the slot's class matches one of the target's `AcousticEmitter` classes, or either is unknown.
- **Forget:** an anonymous slot is never "dead" — it fades by freshness only. **K2:** a first heard contact raises `FirstThreat`
  (it is a memory entry like any other).
- **Danger (K3, R-201):** `ThreatDanger.OfSlot(view, self, mem, i)` — identified → `Of(entity)`; anonymous → `OfClass(class)`
  (first cut: unknown 1, footsteps / wheeled 0.6, small arms 0.8, tracked / heavy / explosion 1). ⚠ `Of` on an anonymous slot's
  synthetic id reads "unknown = armed" (1) — safe, but readers iterating memory should move to `OfSlot` (behaviors ②).
- **Save:** anonymous slots are not saved (`TargetMemoryTranslator`; §6.1 lean — a heard sound is transient).
Rails (`ThreatEvaluationSystemTests`, the feature suite): `AHeardShot_IsOneAnonymousContact_AndRepeatsShrinkIt_CE3063` (acceptance
1), `ASightingInsideTheCircle_AbsorbsTheHeardContact_CE3063` (acceptance 2), `IncompatibleClasses_DoNotFuse_CE3063`,
`AHeardContact_FadesButIsNotDead_AndIsAFirstThreat_CE3063`, `TheDangerOfAHeardSlot_ComesFromItsClass_CE3063`.
⏳ **Left for the behaviors lane (② / ③, unchanged):** entity readers skip `IsAnonymous` slots and call `OfSlot`; the squad
share copies anonymous slots merging by position (`HearContact` is the merge to reuse); the EQS context POINT for TakeCover /
FallBack from a heard contact.

| row | slice | depends on |
|---|---|---|
| `CE-3060` | modality on the track (event + `SensorTrackState` IDL + ingress + `ThreatEvaluationSystem` stops stamping Visual) | — |
| `CE-3061` | heat: `ThermalSignatureDto` / `SignaturesDto` / `SignatureTkbTranslator`, `ThermalState`, `ThermalHeatSystem`, `ThermalPerception` + `SignatureFilterTest` | `CE-3060` |
| `CE-3062` | sound: `AcousticSignatureDto`, `AcousticEmitter`, `SoundEmissionSystem` + buffer, `AcousticPerception`, `SoundContactEvent` + DDS `SoundContact`; retire the old pipeline | `CE-3060` |
| `CE-3063` | anonymous contacts in `TargetMemory` (`Radius[]`, reserved ids, spatial merge, sighting absorbs) + the readers split (⚠ **cross-lane**: the AI readers are the behaviors lane's and `CE-3054` B–D is rewriting them — agree the `IsAnonymous` rule with them first) | `CE-3062` |
| `CE-3064` | NearMiss from the ballistics step + `SensorChange.NearMiss`; the ROE guard answers Hit or NearMiss (closes `CE-2096`) | `CE-3060` |

⭐ **As-built `CE-3064` (`2026-10-05`, R-206):** `BallisticsSystem` checks each round's swept segment against the unit grid the
raycast solver already uses (`SpatialGridData`): every unit within `CombatConstants.NearMissRadius` (3 m) of the segment, other than
the shooter and the shooter's own force, gets ONE `NearMissEvent { Unit, closest point }` per pass (`BallisticProjectile.LastNearMiss`);
no shooter is carried (⭐ `CE-3262`, 2026-10-19: the round's ORIGIN — its muzzle — is, for DA-14's counter-sniper bearing; still no
shooter identity). Egress `NearMissEgressTranslator` (MuscleGround) → DDS `NearMiss` (descriptor 85, BestEffort) →
`NearMissIngressTranslator` (Brain) → the same event, remote. On the Brain `NearMissSensingSystem` (registered in `CgfLogicPack`
beside the threat system) turns it into `SensorChange.NearMiss` (= 7); `RecentSenses` records it, the HSM built-in event
`Sensor.NearMiss` (id 0xFF07) exists, and `AimAndFireExecutor.RoePermitsFire` lets `ReturnFire` fire within the 5 s window after a
Hit OR a NearMiss. ⚠ A round that HITS a unit also near-misses it — both mean "fired upon". ⚠ Cross-lane (behaviors) files touched:
`RecentSenses.cs`, `BuiltInHsmEvents.cs`, `AimAndFireExecutor.cs`. Rails: `BallisticsSystemTests.ARoundPassingClose_ReportsOneNearMiss_ForAnotherSideOnly_CE3064`,
`SensorChangedEventTests.ANearMiss_IsTheUnitsNearMissEdge_CE3064`, `AimAndFireExecutorTests.AimAndFire_ReturnFire_AnswersANearMiss_CE3064`;
`BrainTickSystemHsmArmTests.CE3040_TheBuiltInNames_MatchTheRuntimeEnum` pins the new name.

⭐⭐ **As-built `CE-2564` (`2026-12-14`, corrected `2026-12-15`, R-2169) — a near miss is what flies AROUND the man: the flat 3 m reach, at a height of his body, through clear air.**
🔒 User: *"near miss is everything that actually flies around you … the guys are pinned by the bullets hitting the other side of the
wall."* 📐 Measured before: the test was FLAT (x, y only) and checked nothing between the round and the man ⇒ a round stopped on the
OUTSIDE of a house wall near-missed every man within 3 m inside it, and a round 6 m below a man on the roof near-missed him; in
`pc-defend-house` Red Squad 1's machine gunner stayed down ~940 of the ticks he would have come up. ⭐ Now `ReportNearMisses` keeps the
flat 3 m test as the REACH (R-206 — and the scenarios built on it: rounds 2 m beside a man and ~1.5–2 m over his head), then
`HeardPassing` at the round's point beside him: its height is between 3 m (`NearMissRadius`) below his feet and 3 m over a STANDING
man's eye — whatever his stance, a crack over a man lying down is the same crack — AND the line from that point to his eye (by his
stance) is carried by the ONE penetration rule (`TerrainPenetration.Carry`, the round's own front penetration) without stopping. ⇒ a
round through his window, or one that can pierce his wall, still counts; one that struck the far side of his wall, or passed a floor
away, does not. ⭐ Allocation-free (the carry's thread-static crossing list); it runs only for a man inside the flat 3 m. Rail
`BallisticsSystemTests.CE2564_ARoundStoppedByTheWallHeIsBehind_IsNoNearMiss_NorOneFarBelowHim_OneBesideHimInTheOpenOrOverHisHeadIs`
(red-proved: the flat test alone ⇒ red; the band 1 m over his eye ⇒ the overhead case red).
⭐⭐ **As-built `CE-5068` B (`2026-12-20`, user, R-2178) — a round on the cover he is behind tells him he is FIRED ON; it is still no near miss.** The same pass (`BallisticsSystem.Passing`): within the flat 3 m and the height band, a round whose way to his eye the penetration rule STOPS has struck his cover (or the wall beside him) ⇒ `SensorChange.FiredOn` on the man, once per round (`RecentSenses.FiredOn`, HSM `Sensor.FiredOn`). It puts his squad under fire (`SquadSensing.UnderFire` ⇒ the CONTACT report, CE-5068 A), opens a ReturnFire man's window (`AimAndFireExecutor`) and the self-defence exception (`EngagementAreas.SelfDefence`); ⛔ no `NearMissEvent`, no under-fire stamp, no stress — it does not pin him (R-2169 stands). 📐 tut-4b: a grenadier took 63 rounds on his wall and his squad never knew it was under fire. Rail `BallisticsSystemTests.CE5068_ARoundOnTheCoverHeIsBehind_*`.
⛔ **SUPERSEDED `2026-12-15` — the first cut judged a 3-D SPHERE of 3 m at his eye.** 📐 The wide gate measured it: `ts-fire-discipline`'s
rounds pass 3.7 m up, 3.0–6.7 m from a prone eye and 3.1–3.2 m from the end men's standing eyes ⇒ two of four militia never broke;
five more scenarios changed their outcome. The sphere shrank R-206's reach, which nobody asked for.


## 8. `CE-3063` ② / ③ — the AI readers, and hiding from a heard shot *(behaviors, `2026-10-05`; build-state: BUILT)*

⭐ **Design basis:** §6.1 (the reader table and gap 2), §6.1a K2 (🔒 *"hide from a point is OK"*), K3 (danger per class), and
backend ①'s as-built (`IsAnonymous`, `OfSlot`, `HearContact`, §7). ⚠ **Cross-lane, named:** the EQS context point touches
`EqsSensor`, the `EqsSensorConfig` DDS topic and both NED translators (engine / backend files), as §6.1 gap 2 planned.

**INVENTORY** *(`2026-10-05`)*: grep `EntityIds[` and `ContextSlot1` over production, cross-checked with the graph's
`search_code` (`ContextSlot1`: 93 results, 19 production files, same set as grep; `EntityIds`: the same memory readers, and the
graph misses `TargetMemoryTranslator.cs:54`, a pointer read already handled by ①). ⚠ `check_index_coverage` is not reachable
through the CLI. The readers and what each one does with a heard slot:

| reader | as built | why |
|---|---|---|
| `UtilityScorer.cs:243` candidate gather (feeds `ThreatRankingDecision`, `RankCandidates`, `TopThreat`) | skips anonymous slots | a candidate is an ENTITY the readers read components from |
| `ThreatMatrixAssignmentSystem.cs:84,108` | skips anonymous targets (score 0, never assigned) | an assignment names an entity to fire at |
| `StandardInputs.EnemyStrengthRatio` · `SensorNodes.ThreatsAtLeast` | danger from `ThreatDanger.OfSlot` | a heard tank counts (K3) |
| `StandardInputs.HaveLiveTarget` | identified slots only | it gates Advance / Suppress, which FIRE at an entity |
| `SquadPerceptionMergeSystem` | anonymous slots are pooled and FUSED by position (circles that meet), flagged `SquadContact.AnonymousFlag` (bit 15 of `Flags`) | two members hearing one shot are one contact; the 32-byte `SquadContact` keeps its layout — radii live on the stack during the merge |
| `EqsTacticsNodes.TopThreat` (TakeCover, FallBack, CombatPosture) | the ranking's top entity, else the FRESHEST anonymous slot's position | K2: hide from a point |
| examples `InsurgentNodes.cs:84`, `UrbanCombatNewScenario.cs:769` | the first IDENTIFIED slot | they read `EntityIds[0]` as an entity |
| id matches (`StandardInputs.cs:184,200`, `CgfNodes.cs:437`, `HillAttackTankNodes.cs:145,234`, `SquadInputs`) | unchanged | a synthetic negative id never equals a real target |

```mermaid
classDiagram
  class TargetMemory { <<existing, CE-3063 ①>> IsAnonymous(mem, i) · Radius[] · SourceClass[] · HearContact }
  class ThreatDanger { <<existing>> OfSlot(view, self, mem, i) }
  class ThreatAim {
    <<NEW, Hrot.AI.Behaviors>>
    +Entity Entity
    +Vector3 Point
    +long Id
    +bool IsPoint
  }
  class EqsTacticsNodes { <<existing, grows>> TopThreat (entity, unchanged — firing) · TopAim → ThreatAim NEW · Point · Moved · PointsAt }
  class PostureNodes { <<existing, CE-2073>> PostureSensors points at a ThreatAim }
  class EqsSensor {
    <<existing, grows>>
    +Entity ContextSlot1
    +Vector3 ContextPoint1 NEW
    +byte ContextPointMask NEW
  }
  class EqsContext { <<existing, grows>> AnchorPosition: slot entity, else the slot's point · TryPoint NEW }
  class CheapLineOfSightTest { <<existing>> reads AnchorPosition, not the slot's SimTransform }
  class EqsSensorConfig { <<existing DDS, grows>> ContextPoint1X/Y/Z · ContextPointMask }
  class SquadPerceptionMergeSystem { <<existing>> MergeAnonymous by position · AbsorbHeardBySightings (CE-2107) }
  EqsTacticsNodes --> ThreatAim
  PostureNodes --> ThreatAim
  EqsTacticsNodes ..> TargetMemory
  EqsTacticsNodes ..> EqsSensor : writes slot 1 or point 1
  EqsSensor --> EqsSensorConfig : egress / ingress (NED)
  CheapLineOfSightTest ..> EqsContext
  EqsContext ..> EqsSensor
```

*What the picture shows that prose hid:* the point travels in the SAME sensor the entity did — one config, one wire sample,
one resolver (`EqsContext`) — so every test that already asks `AnchorPosition` hides from a heard shot without knowing it; only
the line-of-sight test, which reached past the resolver for the slot's transform, changes.

```mermaid
sequenceDiagram
  participant Mem as TargetMemory (CGF)
  participant SOP as BasicInfantrySop
  participant TC as TakeCover (EqsTacticsNodes)
  participant S as EqsSensor (child)
  participant Net as EqsSensorConfig (DDS)
  participant Q as EQS solver (SimHost)
  Mem->>Mem: HearContact ⇒ anonymous slot (FirstThreat)
  SOP->>TC: React TakeCover (Urgency Contact)
  TC->>TC: TopThreat: ranking has no entity ⇒ freshest heard slot ⇒ ThreatAim{point, id}
  TC->>S: ContextSlot1 = null, ContextPoint1 = point, mask bit 1
  S->>Net: egress carries the point
  Net->>Q: ingress restores it
  Q->>Q: CoverPoints · CheapLineOfSight (eye = point + standing height) · DistanceScore (AnchorPosition)
  Q-->>TC: answer ⇒ MoveTo the best cover
  Note over TC: one heard contact (its id) is followed across ticks, the sensor re-pointed when the fused point moves over 2 m
```

```mermaid
graph TD
  CGF["CgfLogicPack (CGF)"] -->|registers| TES["ThreatEvaluationSystem — HearContact"]
  CGF --> BTS["BrainTickSystem — TakeCover / FallBack / CombatPosture"]
  BTS -->|writes| CHILD["EqsSensor child (point 1)"]
  CHILD -->|EqsSensorConfigEgressTranslator| WIRE["DDS EqsSensorConfig"]
  WIRE -->|EqsSensorConfigIngressTranslator| SIM["SimHost EQS solver"]
  SQ["Squad pack — SquadPerceptionMergeSystem"] -->|each merge| POOL["SquadContactPool"]
```

| decision | why | rejected |
|---|---|---|
| a point BESIDE the slot (`ContextPoint1` + a mask bit), used only when slot 1 is null | the slot stays an entity everywhere it is read; one optional field | a synthetic "point entity" (a fake placed entity per heard contact: lifecycle, replication, cleanup) |
| `TopThreat` returns `ThreatAim` (entity or point + the memory id) | one call site for three behaviours; the id keeps ONE contact across ticks | a second "TopHeardThreat" call in each behaviour |
| `HaveLiveTarget` stays identified-only | it gates firing postures; a point cannot be shot (the weapon channel takes an entity) | counting heard contacts (Advance would then aim at nothing) |
| squad fusion with stack-held radii | the pool is rebuilt each merge; `SquadContact` stays 32 bytes | growing `SquadContact` (a 512-byte layout documented as such) |
| the BTree / blueprint `SpawnEqsSensor` nodes get no point pin now | no authored behaviour hides from a point yet | — (round-out when one does) |

⭐ **AS-BUILT (`2026-10-05`)** — the diagrams above are the as-built (two boxes corrected in place, below). Where the build differs:

| as built | where | differs because |
|---|---|---|
| `TopThreat` keeps its entity-only signature; a new `TopAim` returns the `ThreatAim` | `EqsTacticsNodes.cs` | `PostureNodes.Engage` / `AdvanceAndAttack` FIRE at `TopThreat`'s entity — only the sensor pointers (TakeCover, FallBack, PostureSensors) take a point. ⛔ The design drew one call |
| no `AnchorEye`: `CheapLineOfSightTest` reads `AnchorPosition`, and `EqsTerrainSight.Mount(view, Entity.Null)` already gives the default mount | `CheapLineOfSightTest.cs`, `EqsContext.TryPoint` | the eye height needed no new seam |
| `TargetMemory.FirstIdentified(mem)` | `PerceptionComponents.cs` (cross-lane, one helper beside `IsAnonymous`) | the two examples' "first entity" reads |
| the node states keep `Threat` and gain `HeardId` + `HeardPoint`; the point stored is the one the sensor was POINTED at | `EqsTacticsState`, `PostureSensorsState` | a slowly drifting heard contact re-points once it has moved `RepointMetres` (2 m) in all; ⛔ no field rename (a Roslyn-only operation here) |
| the generated goldens do not move | `*.Registrar.g.cs.txt` take `Unsafe.SizeOf<…State>()` | — |

✅ **CE-2107 BUILT `2026-10-12` (was "not built"):** a member's HEARD contact IS absorbed by another member's SIGHTING in the squad pool — `SquadPerceptionMergeSystem.AbsorbHeardBySightings`, after the members are merged and before the sort, the squad twin of `TargetMemory.AbsorbBySighting` (①): a pooled heard contact whose circle holds an identified pooled contact that can sound like it (`ThreatEvaluationSystem.ClassesOf`, now `internal` and shared — no copy; an unknown class on either side matches) folds into it (higher score, both members' bits, the heard modalities; the sighting keeps its position; the nearest wins). ⭐ Demand: S2's `SquadEnemyStrengthRatio` counts a heard pooled contact as one armed enemy, so the duplicate counted one enemy twice. Rails `SquadPerceptionMergeSystemTests.CE2107_AShotOneMemberHears_AndAnotherSees_IsOnePooledContact` (red-proved: the pass removed ⇒ 2 contacts) · `CE2107_AHeardContactStays_WhenTheSightingCannotMakeIt_OrLiesOutsideTheCircle`. ⚠ **Still recorded:** the live acceptance (a rifleman on `test-town` hiding from a heard shot) waits for shipped TKB data to author acoustic signatures (§7 finding — today every shipped unit is silent) → `CE-2106`.

Rails (each feature's own suite; each red-proved by removing its mechanism): `CoverGeneratorAndLosTests.CE3063_CheapLineOfSight_JudgesFromTheContextPoint_WhenSlotOneIsEmpty` ·
`StandardInputReaderTests.CE3063_AHeardContact_CountsAsStrength_ButIsNotALiveTarget` · `SensorNodesTests.CE3063_ThreatsAtLeast_CountsAHeardContactByItsClass` ·
`SquadPerceptionMergeSystemTests.CE3063_TwoMembersHearingOneShot_AreOnePooledContact` · `TacticsTreesTests.CE3063_TakeCover_FromAHeardShot_PointsTheSensorAtThePoint_AndMoves` ·
the wire: `EqsTranslatorTests.EqsTranslators_T8_ConfigReplicatesBrainToMuscle` now asserts the point crosses CGF → SimHost.

### 8.1 `CE-2106` — shipped units hear and make sound *(behaviors, `2026-10-05`; 🔒 user: "feel free to extend the sound data")*

📐 **The gap, measured:** no shipped TKB template authored a `SignaturesDto` (every unit silent, §7 finding), and no unit had
EARS: an acoustic sensor exists only as a `SensorEntryDto` in a template's sensor list, the shipped templates list none, and
`SensorCapabilitiesDto.HearingRange` — authored on every hearing type (soldier 200 m, civilian 100 m, BDC `SensorRange × 1.5`) —
was read by nothing since `CE-3062` retired the old audio pipeline.

```mermaid
graph TD
  TKB["TKB template (no sensor list)"] -->|VisionRange > 0| VIS["implicit VISUAL sensor (part 1000, CE-3038)"]
  TKB -->|"HearingRange > 0 — NEW"| EAR["implicit ACOUSTIC sensor (part 1001), ears = HearingRange"]
  TKB -->|"SignaturesDto.Acoustic — NEW on the urban types"| EM["AcousticEmitter (SignatureTkbTranslator)"]
  EM -->|SoundEmissionSystem, SimHost| SOUND["moving / shot / burst ranges"]
  EAR -->|"EQS solver: heard if within BOTH ranges"| SC["SoundContactEvent → CGF memory (heard slot)"]
```

*What the picture shows that prose hid:* the two implicit sensors are one rule applied twice — a template that lists no sensors
gets one sensor per sense it authors a range for; a template that lists sensors gets exactly its list.

⭐ **`2026-10-19` (backend, `CE-3273`):** a WEAPON SYSTEM's shot is stamped on the weapon's own emitter (the round's shooter, WS-3), so
every weapon type now authors its report (~~mortars 1.5–2.5 km, guns 4–5 km~~ ⛔ SUPERSEDED `2026-10-20` by §8.5's real carries; `HeavyWeapon`; HMG 1 km; hand weapons `SmallArms`). ⭐ The
"heard if within BOTH ranges" rule above now holds for QUIET classes only — a loud one carries past the ear (§8.2, R-3023).

| decision | why | rejected |
|---|---|---|
| an implicit acoustic sensor, the twin of `CE-3038`'s implicit visual one | `HearingRange` already says how far each type hears; the rule needs no new authoring | listing explicit sensors on the shipped soldiers (⛔ a listed visual entry reads the TKB, not the live receptor a Brain retunes — it would change how their vision is tuned) |
| first-cut sound ranges on `UrbanCombatTkbCatalog` (footsteps 25 m, car 80 m, APC 300 m, rifle shot 400 m, RPG shot 500 m / burst 800 m) and classes per type | the types the test-town recipes use | — (tuning is data; BDC / FDP-example catalogs stay silent until authored) |
| ⚠ every hearing unit now listens (one more sensor per unit) | it is what `HearingRange` always claimed | — |

**As built (`2026-10-05`, build-state: BUILT).** `AcousticPerception.ImplicitEntry` + `PerceptionTkbTranslator` (part 1001,
`Implicit = 1`; a unit that only hears gets `TargetMemory` too); `UrbanCombatTkbCatalog.Sounds(…)` on the five urban types;
recipe `tt-heard-shot` (a rifleman south of the Tower, a hostile north of it firing at a decoy it can see).

🔴 **Finding — the wire dropped what the rifleman heard (cross-lane, NED, named).** `AudioTargetDetected` was
`KeepLast 1` with no `[DdsKey]`, so it was ONE instance: one acoustic solve writes a sample per heard sound for every
listener in the same frame, and each overwrote the one before. 📐 Measured live: SimHost raised the rifleman's
`SoundContactEvent`s, but CGF received only the decoy's (written last). ⇒ `HistoryDepth = 64`, bounded because the topic
is Volatile / BestEffort and only one solve's burst has to fit. Same failure as `CE-3023`'s `SysOpStatus`. ⚠ The other
unkeyed event topics with depth 1 were not audited here (`NearMiss` is depth 8).

| rail | proves | red-proof |
|---|---|---|
| `AudioTargetDetectedWireTests.SameFrameBurst_ForTwoListeners_AllReachTheReader_CE2106` | three sounds for two listeners, written in one burst, all arrive | depth 1 ⇒ *"only 1 of 3 heard sounds arrived"* |
| `EqsModuleTests.CE2106_TheImplicitAcousticSensor_IsBuiltOnlyForAHearingUnitWithNoSensorList` | the implicit-ears rule (built, ears = `HearingRange`; none when deaf or the TKB lists sensors) | implicit acoustic block disabled ⇒ red |
| `HeardShotScenarioTests.CE2106_ARiflemanHearsAHiddenShooter_AndTakesCoverFromWhereTheShotsCameFrom` | live on `test-town`: the shooter fires, the rifleman gets a HEARD slot, its SOP takes cover with the sensor pointed at a point within 40 m of the shooter, and it moves while staying hidden | red before the QoS fix (never heard) |

### 8.2 `CE-3276` — a LOUD sound carries past the listener's ear range *(backend, `2026-10-19`; R-3023; build-state: BUILT)*

🔒 **User, `2026-10-19`:** *"go with your lean on the hearing cap"* — the lean of [`CE-3276`](blueprints/Blueprint_Issues_Tracker.md).

📐 **The gap:** §8.1's rule hears a sound only *"within BOTH ranges"* (`AcousticPerception.Hear`: `d > carries || d > range`), and the
ear range is also the broadphase radius ⇒ a soldier (200 m urban, 750 m BDC) never hears an 81 mm launch (2 km, `CE-3273`) at 1.2 km.

| rule | a QUIET class (footsteps, engines, small arms, rotor) | a LOUD class (`HeavyWeapon`, `Explosion`) |
|---|---|---|
| heard when | `d ≤ carries` **and** `d ≤ ear range` *(unchanged)* | `d ≤ carries × weather` — the ear range does not cap it |
| found by | the broadphase within the ear range | ⭐ the broadphase within the ear range **plus** the tick's LOUD list beyond it |

```mermaid
sequenceDiagram
  participant G as AcousticSensorGenerator
  participant L as LoudSounds (per thread, per tick)
  participant B as Broadphase
  G->>B: Select(listener, ear range)
  B-->>G: sources inside the ear range
  G->>G: Hear each sound (both caps, a loud one by carry only)
  G->>L: For(view) — rebuilt once per tick
  L-->>G: emitters with a live LOUD shot or burst
  G->>G: Hear each one beyond the ear range (carry × weather only)
```

*What the picture shows that prose hid:* the loud list is built ONCE per tick and per thread (the `BroadphaseCache` pattern), so a
thousand listeners scan one short list — never a wider broadphase each.

| decision | why | rejected |
|---|---|---|
| ⭐ **the rule (Q95 B, approved `2026-10-20`):** a loud sound is heard by **distance × weather wherever its source stands — on the terrain or off it** (never by the high-resolution terrain's size); a quiet one within its carry and the ear | 🔒 user: *"The hearing should not be limited by inner (high resolution) terrain size, but by the distance."* — the ring (§8.3) reads every source, no grid | ⛔ a terrain big enough to hold the guns |
| loud = `HeavyWeapon` and `Explosion` | the two classes a doctrine expects heard kilometres away (a tube, a gun, a burst) | ⛔ every class past the ear — a footstep at 25 m would ignore a deaf listener's range |
| the weather scales the loud carry | the ear's own weather factor (R-3017) would otherwise drop out for exactly these sounds | ⛔ unscaled — a storm would not mask a distant gun |
| a per-tick list, not a wider broadphase | cost: one pass over emitters per tick, then O(loud) per listener | ⛔ raise every ear range — the broadphase radius grows for every listener every tick |

⚠ **The step toward [`DESIGN_World_Query_Seam.md`](DESIGN_World_Query_Seam.md) WQ-E** (approved, not built): its loudness model reads every
TKB range as *"the distance where the sound falls to the hearing threshold"* — the source's carry governs, walls subtract dB. Under it the
ear range becomes a SENSITIVITY, and this loud-class exception folds into the general rule.

⭐ **`2026-10-20` — measured live (uc-request-chain, behaviors' note):** a BURST is stamped on its shooter's emitter, so a weapon whose
round bursts must state `DetonationAudibleRange` — BR-14 had left it 0 (fixed, `CE-3278`). ⚠ Open: the EQS module times out
intermittently on a 541-entity scene (`CE-3279`); a sound that lingers 0.5 s is lost with a skipped solve — §6 B's *"last serial it
heard"* (not built) is the robust form.

⭐ **`2026-12-29` — a CHARGE's burst was silent (`CE-2628`, behaviors; found by Living City's `ir-blast-civilians`).** A charge never fires, so
`Charges.Detonate` names its carrier (or whoever set it off) as the shooter — a man whose emitter states no burst — and the charge type
itself carries no report (BR-14). ⇒ no listener ever heard a bomb. ⭐ **As built:** a munition that bursts with no launcher's report states its
OWN carry in its type's `SignaturesDto.Acoustic.DetonationAudibleRange` (`MunitionTkbCatalog.OwnBurstCarries`: the 8 kg charge 6 km, the
250 kg sea-drone charge 10 km — STARTER values); `SoundEmissionSystem` falls back to it (`MunitionBurstCarry`) only when the shooter's emitter
states no burst, as an Explosion where it burst. ⛔ A shooter that states a burst keeps it (CE-3278) — never a second sound.

⭐ **`2026-12-29` — and the crowd still heard nothing (`CE-2629`, behaviors).** The ring's own-side rule (*"not his own side's sound"*) dropped
the blast for every Neutral civilian, because the bomber is Neutral too. ⭐ **As built:** ONE rule, `AcousticPerception.HisOwnSide` — the sensor's
ring read and `HearingExplain` both call it (they had a copy each): a sound of the listener's force is no contact, except to an ANIMAL (every
force, CE-4623 AR-4) and, for a BLAST, to a CIVILIAN — a bomb frightens him whoever set it off. ⛔ A soldier still drops his own side's blast; a
civilian still drops his own side's steps AND shots. ⚠ **Narrowed the same day** (first built as every `IsLoud` class): backend's smoke run found
`ua-armed-celebration` red — the guests heard the Celebrant's shots into the air, panicked, and their fear reached him through the crowd. A Neutral
man shooting AT people still frightens them through the near misses and hits (`CivilianFearSystem`).

⭐ **`2026-12-29` — a burst that is NO BLAST (`CE-2631`, behaviors; found by backend's smoke run, `ua-armed-gas-throwback`).** A launcher's emitter
states one burst for all its rounds (CE-3278), so a tear-gas canister landing was an Explosion in the ring; since the blast DROP (CE-13312) the rioter
fell flat at it and never picked the canister up. ⭐ **As built:** `SoundEmissionSystem.NoBlast` — a round whose warhead is Blunt, Irritant, Smoke or
Water puts no Explosion in the ring (the emitter's linger is still stamped).

### 8.3 `CE-3282` — the LOSSLESS RING: a short sound is never missed *(backend, `2026-10-20`; Q95 C, approved; build-state: BUILT)*

🔒 **User, `2026-10-20`:** *"Short loud sounds might need different hear sensor machinery (hearing module might need to buffer sound related
events — it is not acceptable to miss those)."* — [Q95](blueprints/Architect_Question_95_Sound_Signatures_And_Lossless_Hearing.md) C, §6 B's
buffer built after all. ⛔ The 0.5 s linger stops feeding HEARING (it stays on the emitter for the map's hearing gizmo only).

```mermaid
classDiagram
  class SoundEmissionSystem { <<existing, SimHost main thread>> Execute() appends every shot / burst }
  class SoundEmissionRing { <<NEW managed singleton, id 438>> SoundEmission[] slots (4096) ; long Head ; double Now ; long Overflow ; Append() ; ReadAfter() }
  class SoundEmission { <<NEW struct>> long Serial ; ulong Source ; byte Force ; byte Kind ; byte Class ; Vector3 At ; float Carry ; double Time ; long Signature }
  class AcousticCursor { <<NEW component on the sensor, id 439>> long LastPlace (CE-3315, was LastSerial) }
  class AcousticSensorGenerator { <<existing>> movement via the grid ; shots / bursts via the ring }
  class EntityRepository_SyncFrom { <<existing, FDP>> borrows allow-listed singletons BY REFERENCE }
  SoundEmissionSystem --> SoundEmissionRing : Append (single writer)
  SoundEmissionRing "1" *-- "4096" SoundEmission
  AcousticSensorGenerator --> SoundEmissionRing : ReadAfter(cursor)
  AcousticSensorGenerator --> AcousticCursor : SetComponent via the solver's command buffer
  EntityRepository_SyncFrom --> SoundEmissionRing : allow-list += 438
```
*What the picture shows that prose hid:* the snapshot does NOT copy the ring — `SyncSingletonById` hands the background solver the LIVE
table by reference (`EntityRepository.Sync.cs`). So the race Q95 C expected the snapshot to remove is still there; a per-slot sequence
number (the writer blanks it, writes the slot, then stamps it) lets a reader detect a slot torn or overwritten under it, and count it.

> ⚠ **As-built correction `2026-10-22` (CE-3301, backend):** the ring is created WITH THE SOLVER (`EqsSolverStartup.Register`), not lazily on
> `SoundEmissionSystem`'s first step. 📐 Measured: a solve that ran before the ring existed planted no `AcousticCursor`, so a FIRST load's hearing
> sensors got their cursor a solver slot late (steps 6–10) while a reload — the ring outlives a load — planted it at step 2: two loads of one
> scenario, two timelines (`DeterminismRails.A_reload_rebuilds_the_same_authored_world`, red until then).

```mermaid
sequenceDiagram
  participant F as FireProcessing / ingress (main)
  participant E as SoundEmissionSystem (main)
  participant R as SoundEmissionRing (live, shared)
  participant G as AcousticSensorGenerator (background solve)
  participant C as the solver's command buffer
  F->>E: WeaponFireNotification / DetonationNotification
  E->>R: Append {serial n, source, force, at, carry, kind, class, time}
  Note over R: slot n mod 4096 — Serial blanked, fields written, Serial = n, Head = n
  G->>R: ReadAfter(my cursor, before = the snapshot's own time)
  Note over G: a slot whose Serial is not n was overwritten — counted in Overflow. A sound made at or after the snapshot's time stops the read (CE-3293)
  G->>G: hear each by distance (loud: carry x weather, quiet: carry and ear)
  G->>C: AcousticCursor = last serial read
  Note over C: a timed-out run is DISCARDED with its cursor, so the next run reads the same sounds again
```
*What the picture shows that prose hid:* the cursor travels with the solve's own output — the ModuleHost discards a timed-out run's buffer,
and with it the cursor, so a skipped or discarded solve re-reads instead of losing.

| decision | why | rejected |
|---|---|---|
| a managed singleton holding a preallocated array | the table is borrowed by reference either way (managed or unmanaged); an array avoids copying a 256 KB struct | ⛔ an unmanaged InlineArray singleton — every `SetSingletonUnmanaged` / default would copy 256 KB on a stack |
| a seqlock per slot, ONE writer (the main thread) | lock-free, no allocation per shot; the reader detects a torn read | ⛔ a lock — the solver would block the main loop |
| the cursor is a component written through the command buffer | a discarded solve loses its cursor too ⇒ lossless | ⛔ a cursor table inside the ring — a discarded run would still advance it |
| a new sensor starts at the current Head | it does not "hear" the minutes before it existed | ⛔ from 0 |
| ⭐ **a read is AS OF the reader's own time** *(`CE-3293`, `2026-10-21`)*: only sounds made before the snapshot's clock are read, and the cursor stops at the first that is not | 📐 the writer goes on appending the DISPATCHING step's sounds while the background solve runs, so whether those were heard depended on the threads — measured live, four loads of `ua-tank-ammo` 15 Hz stepped: one run heard a burst at 18.40 s, the other three at 18.53 s (one solve later). Every sound before the snapshot's own time was written before the snapshot was taken ⇒ fixed. Cost: a sound is heard by the solve AFTER the step that made it (≤ one step). A view with no clock reads everything, as before | ⛔ copying the ring into the snapshot — 256 KB per dispatch · ⛔ a head captured at sync time — Fdp.Core would have to know the ring's type |
| N = 4096 entries, T = 30 s | 4096 / 10 s (the circuit's worst skip) ≈ 400 shots / s sustained; T stops a long-silent sensor hearing old news | — the overflow counter tells when N is too small |

#### 8.3a `CE-3315` / `CE-3316` — a restored world goes on hearing *(backend, `2026-10-22`; build-state: BUILT)* — ⛔ SUPERSEDES "the cursor is a serial" above

📐 **Found by R1** ([restore design §1k](DESIGN_Checkpoint_And_Dry_Run_Restore.md)): restored from a checkpoint in a FRESH process, `ua-civ-routine-alarm`'s
near civilians never heard the 3.1 s shot. The ring is a node object no keyframe carries; the cursors are recorded components holding
RING SERIALS, so the fresh ring's serials sat below every restored cursor. And the mishearing seed (place = serial − first + 1) restarted
at the fresh ring's own count. (A restore in the SAME process was already safe from re-hearing: a clock going back starts a new timeline, CE-3292.)

```mermaid
classDiagram
  class SoundEmissionRing { <<existing>> PlaceOf(serial) NEW ; Places NEW ; TailBefore(t) NEW ; Resume(places, tail, now) NEW ; ReadAfter(afterPlace) — PLACES in and out }
  class SoundTimeline { <<NEW unmanaged singleton, id 455, recorded>> long Places ; double At ; SoundEmission Tail[64] (CE-3316) }
  class SoundEmissionSystem { <<existing>> keeps SoundTimeline = count + newest 64 ; on WorldEpoch.RestoresOf moving — ring.Resume(carried, or the ring's own before now) }
  class AcousticCursor { <<existing>> long LastPlace }
  class AcousticPerception { <<existing>> cursor and seed are places }
  SoundEmissionSystem --> SoundTimeline : writes when the count moves
  SoundEmissionSystem --> SoundEmissionRing : Restart after a restore
  AcousticPerception --> SoundEmissionRing : ReadAfter(LastPlace)
  AcousticPerception --> AcousticCursor
```
*What the picture shows that prose hid:* the WORLD owns the count (a recorded singleton a checkpoint carries); the ring only maps its own
serials onto the world's places — so a cursor and a seed mean the same in the straight run, a restore in this process and a fresh one.

| decision | why | rejected — one line |
|---|---|---|
| readers see PLACES (`serial − first + 1 + offset`); the cursor and the seed are places | a place is the world's number; in a fresh process place = serial, so nothing recorded so far changes (goldens hold) | keep serials and remap cursors at a restore — every recorded cursor would still be a ring number |
| the count is a recorded singleton, `SoundTimeline {Places, At}` | the ring cannot be carried cheaply (a managed singleton has no table version; 256 KB a frame in deltas) | carry the ring — size, and its unread sounds are in flight anyway |
| on a restore the ring starts a new timeline at the carried count; if the carried count is NEWER than the restored clock (a dry run puts no singleton back) it uses its own count of the sounds before that clock | one rule for a checkpoint restore here, in a fresh process, and a dry-run exit | trust the singleton always — after a dry run it is the abandoned future's |
| ⭐ **`CE-3316`: the world also carries the 64 NEWEST sounds**; a restore re-appends them at their own places (`Resume`) | 📐 R1 run down step by step: on the first step after 3 s the straight run's Policeman heard a sound made before the checkpoint that his sensor had not read yet; restored, he did not, and his threat freshness kept the gap (decaying). A sensor reads at least every solver slot, so an unread sound is among the last few; ~4 KB | ⛔ *(the first version, `CE-3315`)* accept it as in flight (R-3041) — R1 showed it changes behaviour · carry the whole ring — 256 KB |

### 8.4 `CE-3283` — a SIGNATURE per weapon, and what the ear can tell *(backend, `2026-10-20`; Q95 A, approved; build-state: BUILT)*

⭐ **CE-15044 (drone, `2026-12-30`)** — an answer's class now has FOUR bits (10–12 and 6): three cut an animal, a flame, a roar and a car crash down to another class (`AcousticPerception.ClassBits` / `ClassOf`).

🔒 **User, `2026-10-20`:** *"Basically each gun type could have its own sound signature, not just artillery."* — the class stays (R-207);
a heard sound ALSO carries what made it, as far as the listener's ear can tell.

```mermaid
classDiagram
  class AcousticSignatureDto { <<TKB, existing>> FiringAudibleRange ; FiringClass ; Family NEW ; MovingBand FiringBand DetonationBand NEW (S6) }
  class SoundFamily { <<NEW enum, 3 bits>> Untold ; Mortar ; Gun ; HeavyMg ; AaGun ; Launcher ; Rifle }
  class SoundEmissionRing { <<8.3>> TokenOf(type) NEW, private, at Append ; TypeOf(token) NEW }
  class SoundEmission { <<ring entry, 8.3>> Signature (TKB type) ; Token NEW ; Family NEW }
  class EqsResult { <<existing, 32 bytes, unchanged>> SignatureToken NEW (former padding) ; Flags bits 13-15 = family }
  class SoundContactEvent { <<existing>> SourceClass ; Family NEW ; Signature NEW }
  class AudioTargetDetected { <<wire, existing>> SourceClass ; Family NEW ; Signature NEW }
  class ProficiencyOf { <<existing, CE-2273>> Tier(view, man) }
  AcousticSignatureDto --> SoundEmission : Family and Signature stamped
  SoundEmission --> EqsResult : the generator answers, per ear
  ProficiencyOf --> EqsResult : what this ear can tell
  EqsResult --> SoundContactEvent : the memory stage
  SoundContactEvent --> AudioTargetDetected : to the brain
```
*What the picture shows that prose hid:* identification is decided ONCE, at the ear (the generator knows the listener), so everything
downstream carries only what that man could tell — the anonymity rule (§6 D) holds by construction.

| decision | why | rejected |
|---|---|---|
| the signature rides a new `ushort EqsResult.SignatureToken` in the struct's LAST two padding bytes; the ring maps token ↔ TKB type (append-only, per node), and the memory stage turns it back into the 64-bit type in the same solve | a field (the handoff), and the struct stays **32 bytes** — two rails pin that (`EqsComponentLayoutTests`, `EqsFlagsMeaningfulTests`: *"a jump to 40 … is the regression this guards"*) and recordings hold it (CE-3135 put `Stance` / `Kind` in padding for the same reason) | ⛔ a 64-bit `Tag` (32 → 40: both pins, the recordings); ⛔ a negative `EntityId` — the egress reads non-zero as an entity |
| the family rides `Flags` bits 13–15 | bits 0–7 are the tests', 8–9 the kind, 10–12 the class: 13–15 ~~are FREE~~ ⛔ **bit 15 was NOT free** — it is the SOLVER's `AccurateLineOfSightTest.FlagPendingRay`, read on every template ⇒ a family ≥ 4 (AA gun, launcher, **rifle**) parked the hearing solve as awaiting raycasts and nothing was heard (`CE-4039`, below) | — |
| what the ear tells, by `ProficiencyOf.Tier` | below Regular: the class only · Regular: + the family · Veteran / Elite: + the type (Q95 A) | ⛔ everyone the type — omniscient |
| the family is TKB data (`AcousticSignatureDto.Family`) | a ZU-23 is a 23 mm machine gun by category and an AA gun by role: only data says which | ⛔ derived from `WeaponCategory` |
| ⚠ the family's members are `Untold` and `Rifle`, never `Unknown` / `SmallArms` | the TKB DTOs are generated to DDS IDL, where every enumerator shares ONE scope: `SoundSourceClass` already owns `Unknown` and `SmallArms` (📐 the codegen refused: *"Declaration 'Unknown' collides"*) | — |
| the token table is append-only, 4096 types per node, `0` = none | a node meets a few dozen weapon types; a full table answers `0` (the class and family still travel) | ⛔ a token per emission — the answer would need the ring slot, which may be overwritten by then |

**As built (`2026-10-20`).** `SoundEmissionRing.Append` stamps the token (`TokenOf`), `AcousticPerception.Sound` puts the family in the
flags when the ear `Identifies ≥ 1` and the token when `≥ 2` (`IdentificationOf(ProficiencyOf.Tier)`), `SensorMemoryStage.HearAll`
fills `SoundContactEvent.Family` / `.Signature`, and `AudioTargetDetected` carries both to the brain. The catalogues author `Family` and
the three bands on every firing weapon (`NedTkbCatalog`, `UrbanCombatTkbCatalog`; a hand weapon defaults to `Rifle`).

| rail | proves | red-proof |
|---|---|---|
| `EqsModuleTests.CE3283_TheEar_TellsTheClass_TheFamily_OrTheType_ByItsProficiency` (Militia / Regular / Veteran) | the class always; the family from Regular; the TKB type from Veteran | ✅ measured: `IdentificationOf` returning 2 for every tier ⇒ the Militia AND Regular rows red, Veteran green |
| `AudioTargetDetectedEgressTranslatorTests` | family and signature cross the wire | — (field mapping) |
| `NedTkbBuilderCombatTests` (BR-14 rail) | every firing weapon has a family and a firing band; the ZU-23 is an `AaGun` | — (data) |

**`CE-4039` (`2026-10-21`) — a Regular ear went DEAF to small arms.** 📐 `SoundFamily.Rifle = 6` sets `Flags` bits 14–15; bit 15 is
`FlagPendingRay`, and `EqsSolverSystem` checked it on EVERY template's answers, so a hearing solve with a rifle (or AA gun, or launcher)
in it returned "awaiting raycasts": never observed, never published — and the generator had already moved the ring cursor past the
sound. Every civilian (no proficiency ⇒ Regular) stopped fearing gunfire (`PostureScenarioTests` CE2235/2236/2237 red), and every
Regular+ soldier stopped hearing rifles. ⭐ **Fix: the solver reads `FlagPendingRay` only on a template that runs an
`AccurateLineOfSightTest`** — a flag bit means something only to the test that writes it. ⛔ Rejected: moving the family to another
field — the struct is pinned at 32 bytes, and any other high bit would meet the same reader. Rail:
`EqsModuleTests.CE4039_ARegularEar_HearsEveryFamily_ThroughTheSolver` (all six families through the real solver).

### 8.5 `CE-3284` / `CE-3285` — the REAL carries, and a band per sound *(backend, `2026-10-20`; Q95 B1 / B3, approved; build-state: BUILT)*

🔒 Q95 B1 (R-3024): *"each signature's carry is its real one. A 155 mm can carry 15–20 km."* Nothing in the hearing changes — only the
data (`NedTkbCatalog` reports); a loud sound is heard by distance × weather (§8.2) and the estimate's radius grows with distance as before.

| weapon | carry (shot = burst) | was (`CE-3273`) | source |
|---|---|---|---|
| 60 mm mortar | **4 km** | 1.5 km | 1B19 sound-ranging kit: mortars ≤ 81 mm detected at 4–5 km ([valka.cz](https://en.valka.cz/topic/view/71991) — ⚠ a hobby archive, approximate) |
| 81 mm mortar | **5 km** | 2 km | same, top of the band — ⭐ and the urban `MortarTeam` (an 81 mm crew; it reused the RPG's 500 m) |
| 120 mm mortar | **7 km** | 2.5 km | 1B19: mortars ≤ 120 mm 6–8 km |
| 105 mm howitzer | **12 km** | 4 km | 1B19: guns ≤ 90 mm and howitzers ≤ 105 mm 12–15 km |
| 155 mm (M109) | **18 km** | 5 km | the handoff's 15–20 km; 1B19 gives 20–25 km above 155 mm; Adams MSRA detects artillery at 20 km, mortars 12 km ([adamsengg.com](https://adamsengg.com/msra-2/)) |

| decision | why | rejected |
|---|---|---|
| the low end of each instrument's band | the sources are SOUND-RANGING kits (microphone arrays, a quiet post); a man in a firefight hears less — the weather factor still scales it | ⛔ the top of each band — a 120 mm heard at 8 km by every rifleman |
| the burst carries as far as the shot | the shell is the same charge order of magnitude as the gun's report; one figure per weapon keeps the data honest until WQ-E's dB model | ⛔ a separate burst table with no source |
| the band is three fields (`MovingBand` / `FiringBand` / `DetonationBand`), from the class by `SoundBands.Of` unless authored | one signature makes three sounds (engine, report, burst) and they differ (an M109's tracks are `Mid`, its report and burst `Low`) | ⛔ one `Band` per type — the M109 would need two answers |
| ⛔ nothing reads the band yet | WQ-E Q3's wall loss reads it (Q95 B3); until then every band is heard alike | — |

⚠ **The demo terrains are 0.8–1 km across, so every soldier on them now hears every tube and gun.** That is the ruling (distance, not
terrain) and the reason Q95 asked for it; a scenario that wanted a launch NOT heard must stand its guns past the carry.

| rail | proves |
|---|---|
| `NedTkbBuilderCombatTests` (BR-14 rail) | each carry inside its sourced band, ordered 60 < 81 < 120 < 105 < 155; every firing weapon has a family and a band |
| `EqsModuleTests.BR14_…` / `CE3276_…` | an 81 mm launch heard at 1.2 km and not at 6 km (past its 5 km) — by a post and by a soldier |


### 8.6a `CE-2348` ③ — a heard BURST is placed where it LANDS *(backend, `2026-10-21`; measured; build-state: RULED (R-2071), design of the build next)*

📐 **Measured live** (`uc-urban-battle`, `--mode all`, behaviors note ③ — *"own-side shots become enemy contacts 33 m off"*): ⛔ **no
own-side sound was heard.** The ear's own-force filter (`e.Force == ourForce`, in the ring read and in the movement broadphase) dropped
every friendly shot, burst and footstep. ⭐ **The phantom contacts were the ENEMY's bursts**, heard where they landed — the RPG impacts
at (643, 161), 2–24 m from the convoy's own men. Row **C** makes a detonation a source and **K3** gives it the `Explosion` class, so an
enemy round bursting among us places an "enemy, about here" contact ON us, and it stays in memory for the decay time after the ambush.

| | lean | why | rejected |
|---|---|---|---|
| ⭐ **lean** | a heard **burst** is a DANGER POINT, not an enemy position: memory keeps it (K2 *"hide from a point is OK"*), but the readers that ask *"is an enemy here?"* (contact in range, strength ratio, keep-in-contact) skip `Explosion`-class anonymous slots; the shooter is placed by his **shot's** report, which K3 already carries | a burst says where the round landed, never where the shooter is — the convoy's only true contact is the RPG's firing point | ⛔ dropping bursts from hearing — loses "hide from a burst" (§8 ③) · ⛔ dropping bursts near the listener — a burst 30 m off is just as much not-an-enemy |
| ⚠ what would change it | a doctrine that wants "explosions near us" to keep a unit in contact on its own | | |

⇒ ✅ **RULED `2026-10-22` (R-2071)** — the lean, and more. 🔒 **User, verbatim:** *"i think such an nearby explosion should somehow alert the soldiers if they were calm before, it could also make them beight freightened (under heavy bombardment -> some of them with lower discipline can panic or collapse psychically maybe) - but it should definitely not be an enemy position (this is still unknown and can not be told from a detonation). I think it does not need to create a new dangerous area unless the explosions are repeated there as that might be blocking them in movements"*

| # | ruled | what it means here |
|---|---|---|
| E-1 | a heard burst is **never an enemy position** | the "is an enemy here?" readers skip `Explosion`-class anonymous slots (behaviors' half) |
| E-2 | a burst nearby **alerts** a calm soldier | Calm → Alert, the way a heard shot does |
| E-3 | it **frightens**; under heavy bombardment a man of low discipline can **panic or collapse** | fear rises with each near burst; past a threshold, discipline decides |
| E-4 | **no danger area** from one burst — only where bursts **repeat** | a repeatedly shelled spot becomes an area movement avoids |

⏭ E-3 and E-4 need machinery that does not exist (no soldier fear value; no area cost in navigation) ⇒ [Architect Question 101](blueprints/Architect_Question_101_Shelling_Fear_And_Shelled_Areas.md),
leans awaiting the user. E-1 and E-2 are designed below and built.

#### 8.6b E-1 / E-2 — the build (behaviors, `2026-10-22`; build-state: BUILT, live check pending)

**INVENTORY** (`grep -rn "IsAnonymous"` and the readers of `ThreatDanger.OfSlot` and the squad pool, over `FDP/Toolkits/Fdp.Toolkits`
and `Hrot/Subsystems/Hrot.AI.Behaviors`, tests excluded; ⚠ graph coverage not checkable through the CLI). 📐 What made a burst an enemy:
`ThreatDanger.OfClass(Explosion) = 1` (a tank's danger) · `TargetMemory.HearContact` refreshes an IDENTIFIED contact within the burst's
circle (a shell near a known enemy keeps him live) · `AbsorbBySighting` lets a seen unit inside the circle take the burst over (every
emitter's `DetonationClass` defaults to Explosion) · the squad pool merges heard slots without their class · `EqsTacticsNodes.TopAim`
makes the freshest heard slot "the threat" of PeekAndFire / VehicleFightFromCover · `PeekAndFireNodes.FreshestEvidence` puts the blind
burst on it · `Condition_HasTarget` and `RoomKnowledge.Of` count it.

```mermaid
classDiagram
  class TargetMemory { <<existing, grows>> +IsBurst(mem, slot) «anonymous AND class Explosion» · HearContact «a burst: no refresh of a known contact, fuses only with bursts» · AbsorbBySighting «never takes a burst» }
  class ThreatDanger { <<existing>> OfSlot «a burst ⇒ 0: no enemy» }
  class SquadPerceptionMergeSystem { <<existing>> a burst is not merged into the pool }
  class EqsTacticsNodes { <<existing>> TopAim(…, bursts) «only TakeCover / Flee pass true: hide from a point» }
  class PeekAndFireNodes { <<existing>> FreshestEvidence «skips bursts» }
  class EqsCombatNodes { <<existing>> Condition_HasTarget «skips bursts» }
  class RoomGrenade { <<existing>> RoomKnowledge.Of «skips bursts» }
  class AlertReaders { <<existing, unchanged — E-2>> SopConditions.InContact · ThreatCount ⇒ FirstThreat · TacticalGait.Threatened · LookNodes · MissionDirector UnderAttack }
  ThreatDanger ..> TargetMemory
  SquadPerceptionMergeSystem ..> TargetMemory
  EqsTacticsNodes ..> TargetMemory
  PeekAndFireNodes ..> TargetMemory
  EqsCombatNodes ..> TargetMemory
  RoomGrenade ..> TargetMemory
  AlertReaders ..> TargetMemory
```

*What the picture shows: one predicate, `IsBurst`, and every "is an enemy here?" reader asks it; the alert readers do not, so a burst still
wakes a calm man (E-2). Hide-from-a-point (TakeCover, Flee) keeps it — K2.*

```mermaid
sequenceDiagram
  participant S as Sound (burst at the impact)
  participant M as TargetMemory (listener)
  participant Q as Squad pool
  participant R as readers
  S->>M: HearContact(class Explosion)
  M->>M: no known contact refreshed · fuse only with a burst · else a new burst slot
  M-->>R: InContact / FirstThreat / threatened gait — alert (E-2)
  M--xQ: not merged (no enemy for the squad)
  R->>M: OfSlot / TopAim / FreshestEvidence / HasTarget
  M-->>R: a burst is no enemy (danger 0, no target, no blind burst)
  R->>M: TakeCover / Flee TopAim(bursts: true)
  M-->>R: the burst's point — hide from it
```

| rule | why |
|---|---|
| a burst never refreshes an identified contact, and fuses only with another burst | a round landing near a known enemy says nothing new about him |
| a sighting never absorbs a burst | the man seen there did not make the bang |
| `OfSlot` = 0 for a burst | enemy strength, "N threats near", a danger area's rating count enemies |
| the squad pool takes no burst | every squad reader (strength, contact in the engagement area, "nothing to fight") counts enemies; the pool keeps no class to tell |
| TakeCover / Flee still hide from a burst | K2, and §8 ③: hiding from where rounds land is right |

⭐ **As built `2026-10-22`, as drawn:** `TargetMemory.IsBurst` + `BurstClass` (the HearContact and AbsorbBySighting rules in the same file) · `ThreatDanger.OfSlot` · `SquadPerceptionMergeSystem` · `EqsTacticsNodes.TopAim(…, bursts)` (TakeCover / FallBack pass true) · `PeekAndFireNodes.FreshestEvidence` · `EqsCombatNodes.Condition_HasTarget`. `RoomKnowledge.Of` reads the pool, so the merge covers it. Rails, red-proved: `SquadPerceptionMergeSystemTests.CE2348_*` (memory, danger, pool — drop the merge skip ⇒ red) · `PeekAndFireNodesTests.CE2348_*` (a lone burst is nothing to fight — drop the TopAim skip ⇒ red). Fdp.Toolkits 4023/4024 (the one red, `GhostProtocolTests.Execute_RespectsTimeBudget`, came with CE-4044's count budget), SimHost 1853/1853.

**Rejected:** dropping bursts from hearing (loses E-2's alert and the hide) · a class check in each of the ~10 readers without one
predicate (ten copies of one rule) · `OfClass(Explosion) = 0` (it is also the class value a heard ENTITY can carry; the predicate is the slot's).

#### 8.6c `CE-4666` (D-8) — a sound heard THROUGH AN OPENING says where to LOOK, not where the enemy IS *(behaviors, `2026-11-19`; user-approved D-8; build-state: BUILT)*

📐 **The defect, measured in `pc-defend-house`.** AQ106 F places a heard sound at the last opening on its way. Blue's rifles 125 m off were
therefore heard AT each Red man's own window. Anonymous counts as an enemy (`SquadContacts.IsEnemy`), so the reserve SPOTted an Individual at its
own post. The platoon read that point as a flank (DA-60) and turned its line squads to face north, while the attack came from the south.

| ⭐ the rule (the burst's shape, §8.6b) | where |
|---|---|
| the ear marks an answer heard FROM an opening or a corner (`SoundRoute.Via != Straight`) | `AcousticPerception` `ViaMask` = `Flags` bit 7, scoped to the acoustic template (it runs no tests; on a line-of-sight template bit 7 is `FireClearBit`, so it is never marked meaningful) |
| the event and the wire carry it | `SoundContactEvent.Via`, DDS `AudioTargetDetected.Via` (egress / ingress translators) |
| the memory keeps it in `Anonymous` (1 heard straight · 2 heard only through an opening — no new field); one straight hearing fused in makes it 1 | `TargetMemory.HearContact(…, via)`, `IsHeardThroughAnOpening` |
| the squad pool carries `HeardThroughFlag` (0x4000); one straight hearing fused in clears it | `SquadPerceptionMergeSystem.MergeHeard` |
| ⭐ the SPOT leaves it out of an element's position | `StaffComposerSystem.ComposeSpot` |
| ⛔ unchanged: the man's own reactions (look, take cover, a hunter's last-known point) | — |

Rails: `AcousticHearingTests.AQ106_ASoundRoundTheCorner_IsHeard_FromTheDoorway` (the bit) + `CE4666_ASoundHeardStraight_HasNoViaBit`,
`SquadPerceptionMergeSystemTests.CE4666_AShotHeardThroughAnOpening_IsMarkedSo_UntilHeardStraight`,
`SquadManeuverTests.CE4666_AContactHeardOnlyThroughAnOpening_IsNoElement_HeardStraightItIs`.

#### 8.6d `CE-2474` — ONE sound is ONE contact, and a shot from a man you SEE is HIM *(behaviors, `2026-11-22`; 🔒 user: "Can't we consider the same sound heard by multiple people as one single enemy?" · "Can't we somehow assign the sound position to the seen position of the enemy?" · "yes, go ahead with both parts"; build-state: BUILT)*

📐 **Measured** (`uf-corner-assault`, deterministic, 16 s): ONE shot of Red Rifleman 1 (seen at (628, 387)) heard by four Blue men became FOUR pooled
contacts — estimates at (631, 379), (642, 379), (642, 378) and, heard round a corner (D-8), (659, 334) beside the listener himself; each missed by more than
its circle, so the circle rule (CE-2107 `AbsorbHeardBySightings`) folded none of them. 6 v 2 read as 6 v 4–5 and the attack was paused.

**The proven solution** (sound ranging; a fire team's "that shot came from him"): hearings of ONE report are fused as one event — the listeners know it was one
bang, not who fired; and a report heard from the bearing of a man you SEE firing is attributed to him. ⭐ Adopted both; the anonymity rule (§6 D) holds:
the sound's id is a TOKEN of the emission (the ring's serial), never its source.

```mermaid
classDiagram
  class SoundEmissionRing { <<existing>> SoundEmission.Serial «one per sound» }
  class AcousticPerception { <<existing, grows>> Answer «EntityId = TokenOf(serial) = −(serial+1)» · SoundOf(id) }
  class SensorMemoryStage { <<existing, grows>> HearAll «EntityId ≤ 0 ⇒ heard; Sound = SoundOf(EntityId)» }
  class SoundContactEvent { <<existing, grows>> +long Sound }
  class AudioTargetDetected { <<existing DDS, grows>> +long Sound }
  class TargetMemory { <<existing, grows>> +fixed long SoundIds «per slot, the last sound heard into it» · HearContact(…, sound) · AttributeToSeen(…) }
  class ThreatEvaluationSystem { <<existing>> heard loop: AttributeToSeen first, else HearContact }
  class SquadContact { <<existing, unchanged — 32 bytes>> }
  class SquadPerceptionMergeSystem { <<existing, grows>> heardSound[16] «merge-only, beside heardRadius / heardClass» · MergeHeard: same token ⇒ same contact · AbsorbHeardBySound }
  SoundEmissionRing --> AcousticPerception : the serial
  AcousticPerception --> SensorMemoryStage
  SensorMemoryStage --> SoundContactEvent
  SoundContactEvent --> AudioTargetDetected : another node
  SoundContactEvent --> ThreatEvaluationSystem
  ThreatEvaluationSystem --> TargetMemory
  TargetMemory --> SquadPerceptionMergeSystem : members' slots
  SquadPerceptionMergeSystem --> SquadContact
```
*What the picture shows that prose hid:* the token rides an EXISTING field on the sensor hop (the answer's `EntityId`), and only ONE wire message
(`AudioTargetDetected`) and ONE stored struct (`TargetMemory`) grow — the pool keeps it beside the radius and class it already holds for the merge only.

| ⭐ as built — deviations from the first draft | why |
|---|---|
| the token is `−(serial + 1)`, never `−serial` | 📐 `−1` is the EQS solver's rejection mark (`EqsSolverSystem.CompactRejected`): the first sound of a timeline (place 1) would have vanished |
| the pool keeps the token in a merge-only `heardSound[16]`, NOT a `SquadContact.SoundId` | `SquadContact` is deliberately 32 bytes (the merge's own comment); the token is needed only while merging, exactly like the radius and class already kept there |
| ⚠ the token is a place in the HEARING node's ring | members heard on two different sensor nodes number one bang differently ⇒ no same-sound fusion across nodes (the circle rule still applies); a false match needs the same place AND a compatible class. Single-node runs (the editor, the scenario suite) are exact |

| rule | as built |
|---|---|
| ① one sound, one contact | `MergeHeard` fuses a member's heard slot into the pooled HEARD contact with the same token whatever the distance — a straight hearing's point replaces a corner one, two of a kind fuse by inverse variance, a straight one clears `HeardThroughFlag` (D-8); then `AbsorbHeardBySound` folds a heard contact into the SEEN contact carrying its token (the sighting keeps its position). ✅ `SquadPerceptionMergeSystemTests.CE2474_*` |
| ② a shot from a man you see is him | `TargetMemory.AttributeToSeen`, called by `ThreatEvaluationSystem`'s heard loop before `HearContact`: a heard SHOT (`Kind` Shot, not a burst — R-2071, not heard via an opening — D-8, its estimate ≥ 1 m from him) within `AttributeDegrees` 12° of the bearing of an identified contact he sees THIS tick (a Visual track) refreshes that contact (Acoustic added, the token stamped) instead of a new anonymous slot; the nearest bearing wins. ✅ `ThreatEvaluationSystemTests.CE2474_AShotFromTheBearingOfAManHeSees_IsThatMan` |
| ③ the half weight (CE-2474, `52df639bb`) | ⛔ WITHDRAWN (user: "Why are we halving?") — after ① and ② a heard contact left over is a genuinely unknown enemy and counts whole |
| ⭐ CE-2486 — hearing a man he KNOWS | a sound within its circle + `KnownMoveSlackMetres` 3 m of a known man refreshes him (the memory holds where he was last SEEN). 📐 pe-house-shot: 2.7 m off a 1.1 m circle, held twice before |
| ⭐ CE-2487 — seeing a man he HEARD | the mirror: a heard contact whose circle + 3 m holds the man now seen is him — per man (`AbsorbBySighting`) and in the squad pool (`AbsorbHeardBySightings`). 📐 pe-house-shot: heard 0.9 m off a 0.7 m circle, seen a moment later; heard round an opening 3.1 m off — both held as extra enemies |
| ⭐ CE-2488 — where the known man IS now | a straight hearing that refreshes a known man (CE-2486) from OUTSIDE its circle of his old spot moves him to the heard point; a point heard round an opening only refreshes him (D-8). 📐 ia-house-hunt: the stale spot was a room away and the hunt went there |
| ⭐ CE-2489 — the way to him is not him | CE-2486's slack is for a STRAIGHT hearing only: a point heard round an opening (D-8) is the route to the known man and stays its own contact unless it lies inside his circle. 📐 ia-house-hunt: the stairwell point, 3.9 m from the man seen upstairs, was folded into him and the attacker never climbed |
| ⭐ CE-2485 — the SIGHTING absorbs a heard-through point (any class) | when the seen man stands beyond the point within 45° of its bearing from the listener (as CE-2484) — not only inside its circle. 📐 uf-corner-assault: corner steps heard first, the man seen behind the corner: 4 enemies for 2 before |
| ⭐ CE-2484 — a shot heard THROUGH AN OPENING | its point is the way in, so it is the seen man's only when he stands BEYOND it (farther than the point) and within `AttributeThroughDegrees` 45° of its bearing. 📐 pe-house-shot: seen through the hall door, heard via the stairwell 17° off — held as two before |
| unchanged | bursts (R-2071), a sound heard only through an opening (D-8) for the SPOT, anonymity (§6 D) |

#### 8.6e `CE-2476` / `CE-2475` — PROVING perception: belief against truth, a scenario suite, and the first wavefront *(behaviors, `2026-11-22`; 🔒 user: "wrong perception breaks many behaviors so i think it deserves extra effort to get it right" · "in reality the sound propagates through walls as well as around them and the human aggregates those" · "yes, go ahead in that order"; build-state: the cue and P1–P5 BUILT; CE-2475 STOPPED on a measured premise — see its claim table)*

📐 **Why** — measured `2026-11-22`: ~95 unit rails test one perception function each with hand-made input; ONE live rail (`HeardShotScenarioTests`) runs a hearing end to end and judges the reaction, not the belief; the sensing scenarios judge only slot 0 of a SEEN contact. ⛔ **No check can see a heard contact** (the memory's dump skips them, `TargetMemoryTranslator.cs:53`) and **none compares belief with truth** ⇒ U2b's "four enemies for one shot" (§8.6d) was invisible to every check; a debug probe found it.

**The proven solution** (multi-target tracking evaluation — association of tracks to ground truth, scored as misses, false tracks, duplicates and position error): ⭐ adopted — those four errors are exactly what breaks a behaviour (a duplicate pauses an attack, a phantom draws fire or cover, a miss means no reaction); ⛔ a single OSPA-style number rejected — a check must say WHICH error.

```mermaid
classDiagram
  class ScenarioChecks { <<existing, grows>> Kinds += perceives · parse: truth, metric, op, value, squad, m, through }
  class CheckCue { <<existing, grows>> Truth · Metric · Squad · Through }
  class ScenarioVerification { <<existing, grows>> PerceivesHolds(c) }
  class PerceptionScore { <<NEW, Hrot.Editor.Director>> Of(world, holder, truth, squad, m, through) → (contacts, matched, missed, phantom, duplicate) }
  class TargetMemory { <<existing>> slots: identified + heard (Radius, Anonymous) }
  class SquadCognitiveState { <<existing>> Contacts pool }
  ScenarioChecks --> CheckCue
  ScenarioVerification --> PerceptionScore : each sample, per unit judged
  PerceptionScore --> TargetMemory : a man's beliefs
  PerceptionScore --> SquadCognitiveState : a squad's beliefs, squad true
```
*What the picture shows that prose hid:* the score reads the LIVE world (editor tier), the same components the brains read — never the dump, which hides heard contacts.

| `perceives` — the cue | |
|---|---|
| `{"on":"perceives","who":"<men or squads>","truth":"<the real enemies>","metric":"contacts·matched·missed·phantom·duplicate","op":"==","value":1}` | holds per unit `who` names, counted by `quantifier` (`any` · `all` · `atLeast:n`); `for`, `never`, `atEnd` as every cue |
| association | an IDENTIFIED contact of a truth entity is matched to it; a HEARD one to the nearest live truth within its radius + `m` (default 5; a squad's pooled heard contact has no stored radius ⇒ `m` alone, default 10); each truth: 0 contacts = `missed`, n ≥ 2 = n − 1 `duplicate`; a heard contact matched to none = `phantom`; an identified contact of a non-truth entity is ignored (a civilian is not an error) |
| skipped | bursts (R-2071 — never an enemy claim); with `"through": false` also a contact heard only through an opening (D-8 — "look there") |
| `squad: true` | `who` names commanders; the beliefs are their `SquadCognitiveState` pool |
| ⚠ the editor tier only | the cluster tier's dump hides heard contacts — P8 needs the dump to carry them first |

| # | scenario `pe-…` | situation — the listeners only HOLD (`InertSop`, `HoldFire`): perception is judged, never tactics | must hold |
|---|---|---|---|
| P1 | `pe-one-shot-four-ears` | one hidden rifleman fires at a target; four listeners 60–120 m off in the open | each man `contacts == 1` and `phantom == 0`; the squad `matched == 1`, `duplicate == 0` |
| P3 | `pe-seen-shooter` | the same, the shooter in plain view of two listeners | each seeing man: the shooter identified, `phantom == 0` (his shot is his — §8.6d ②) |
| P4 | ⭐ `pe-two-shooters` | two riflemen 8 m apart firing in turn | the squad `matched == 2` — ⛔ never one (over-merging is the opposite error to U2b's) |
| P5 | `pe-shelled` | rounds landing among the listeners, no enemy near | every man and the squad `contacts == 0` (R-2071) |
| P2 | `pe-house-shot` | a shooter in a room; listeners in the corridor, another room, outside a window | squad `matched == 1`, `duplicate == 0`; after CE-2475 `phantom == 0` |
| P2b | `pe-wall-and-door` | a shooter just inside the north wall of a TIMBER HOUSE (`timber-house`, placed on basic-desert at (300,300)); two listeners 7 m north; the ways round (the open south door, the east / west windows) 4.5–5 m from him | both listeners `matched == 1` within `m` 2 (5 s); never a `phantom` beyond 2 m (no estimate at the door or a window); the squad never `duplicate` (CE-2475, CE-2492) |
| P6 | `pe-steps-round-corner` | a man JOGGING (2.5 m/s) along House A's north wall, stopping short of its NE corner; two listeners just east of the house, 8–12 m round that corner — the house always between (📐 a walker's steps carry ~6 m at 1.2 m/s) | an ear hears him (`contacts ≥ 1`, any); `through: false` ⇒ `contacts == 0` always (no straight hearing, no sighting) |
| P7 | `pe-seen-then-hidden` | a man crosses open ground 20 m in front of two listeners, then stops behind House A | both identify him while crossing (`matched == 1`, 2 s, before `hidden`); never `matched == 0` in the 20 s after `hidden`; `contacts == 0` at the end (130 s: the ~70 s fade, `ThreatScoreDecayPerSecond` 0.1 to `ForgetThreatScore` 0.5) |
| P8 | P1, listeners on two nodes (cluster, nightly) | ⚠ the per-node token (§8.6d): 1 or 2 — needs the dump to carry heard contacts |

##### What the suite found first (`2026-11-22`)

| ⭐ **`CE-2492` — found by P2b (`2026-11-22`)** | |
|---|---|
| ⛔ first reading — WRONG, reverted (`1bb02ce0a`) | "a smeared hearing's circle does not cover its pull" ⇒ the pull added to the radius: P2b still failed at 8.25 s and `ia-house-hunt` broke (the attacker never hit). 📐 the route probe then showed EVERY shot heard straight (lead 10 dB — no smear at all) |
| ⭐ the measured cause | the SHOOTER WALKS while firing (to his target): heard 1.6 m apart a second apart, two 0.7 m circles never meet ⇒ two slots. CE-2486's 3 m slack is for a man once SEEN; a man only HEARD had none. ⭐ `HearContact` fuses two STRAIGHT hearings within their circles + how far he could have walked since last heard (`WalkMetresPerSecond` 1.5 × the elapsed time, capped at 3 m); never a burst, never a point round an opening (CE-2489). Rail `SquadPerceptionMergeSystemTests.CE2492_*` |

| ⚠ **suite setup, found writing P6 / P7 (`2026-11-22`)** | |
|---|---|
| the LISTENERS were not passive | each man had `InertSop` + `HoldFire`, but the squad entity did not — its standing behaviour MOVED them (📐 P7: an ear walked 25 m to the corner and kept SEEING the hidden man; `pe-house-shot`'s ears wandered the corridor). ⭐ the squad gets the same passive settings |
| `pe-house-shot`'s shooter never fired at his target | seeing the listeners he went to `FightFromCover`; his shots were at an ear that had wandered into his room. ⭐ the shooter's reactions `StayOnTask` — he fires from 1.1 s. ✅ all seven `pe-*` pass with both fixed |


| run | found | outcome |
|---|---|---|
| P1 with ears at 250 m | nobody heard a thing: a rifle is not a LOUD class, so it is heard within the 200 m ear (`/perception/hearing` → `BeyondHisEar`) | the layout moved inside 200 m; ⚠ `bw-unheard` rests on the same mistake (CE-2478) |
| P3 | a man who heard a shooter 146 times was sure to 2.15 m at 177 m; seeing him 2.76 m off, he held TWO contacts | ✅ CE-2477 — `TargetMemory.FusedRadius`, floored at ⅓ of one hearing's circle |
| P4, P5 | the squad's pooled heard contacts were judged against a bare 10 m gate | the score's fault: a pooled contact now takes the widest circle of the ears that heard it (`PerceptionScore.EarsRadius`) |
| P1 (corrected), P4 "holds both" | ✅ one shot is one contact for every man and the squad; two shooters 30 m apart are two | — |

##### CE-2475 — the FIRST WAVEFRONT: where a sound seems to come from when it arrives by two ways

📐 **How it is** (`SoundPaths.Route`, `:76-101`): both ways are solved — the straight line through the walls (`StraightDb`) and the way through openings / round corners (`PathDb`) — and the LOUDER WINS outright (AQ106 B), heard from the last opening (AQ106 F). ⛔ A man 15 m from a shooter behind one thin wall, a door to his left, hears the shot "from the door".

**The proven solution** (the precedence effect — Wallach 1949, Haas 1951): the ear takes its DIRECTION from the first arrival — the straight path, the shortest — even when a later one is up to ~10 dB louder; much louder later arrivals take over, and in between the image smears (less sure). ⭐ Adopted for DIRECTION only; AQ106 B stays the rule for WHETHER it is heard. ⛔ Rejected: a weighted mix of every reflection (no echo model; one extra path is what we solve).

```mermaid
sequenceDiagram
  participant G as AcousticSensorGenerator
  participant R as SoundPaths.Route
  G->>R: ear, source
  R-->>G: SoundRoute (Factor = the louder · HeardFrom · Via · StraightDb · PathDb)
  Note over G: Δ = StraightDb − PathDb (how much quieter the wall way is)
  alt Δ ≤ 10 dB — the first wavefront holds
    G->>G: heard FROM the source's direction, Via = Straight
  else 10 < Δ < 20 dB — smeared
    G->>G: between the two bearings, radius grows with the blend, Via = Openings only past the midpoint
  else Δ ≥ 20 dB
    G->>G: heard from the last opening, as now
  end
```
*What the picture shows that prose hid:* no new trace or path search — both numbers are already in `SoundRoute`; only `HeardFrom`, the radius and `Via` change, so every reader (D-8's SPOT rule, §8.6d's attribution) follows by construction.

| the lean rests on | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| both ways' losses are solved | ✅ `SoundPaths.cs:92`, `:100` | ✅ AQ106 B |
| only one is kept as a direction | ✅ `SoundPaths.cs:100`, `:235` | ✅ AQ106 F — no mixing considered |
| 10 / 20 dB | ⛔⛔ **MEASURED `2026-11-22` — WRONG FOR THIS MODEL**: a wall costs at most ONE halving (`AcousticPerception.WallCapDb` = 6.02 dB) and a corner 0.5–3 dB (`SoundPaths.CornerDb*`), so the way round is almost never ≥ 10 dB louder. Built as specified, it flipped 6 of 87 hearing rails to "heard straight" — ⛔ including the street corner round a SOLID 20 × 20 m block (two faces = 12 dB) and the stair under a slab | ⛔ the literature's thresholds assume REAL transmission loss (an inner wall ~30 dB, a concrete one ~45 dB). ⏸ **STOPPED (R-106), not committed** — the code is kept as a patch; the choice is the user's: make walls realistic (blast radius: every hearing indoors), or put the thresholds on the model's own scale |
| the readers follow `Via` | ✅ `IsHeardThroughAnOpening`, `AttributeToSeen` (via ⇒ no) | 📄 §8.6c, §8.6d |

INVENTORY (`2026-11-22`): `search_graph name_pattern ".*(Perception|Hearing|Acoustic|Visual|Thermal|Sensor|TargetMemory|SquadPerception|Detection|Sound).*Tests?" label Class` → total 53, has_more false (⚠ it MISSED `AcousticHearingTests`, `SoundPathsTests`, `ThreatEvaluationSystemTests` — found by `ls FDP/Toolkits/Fdp.Toolkits.Tests/Perception`, 30 files); check-grammar cues: `ScenarioChecks.Kinds` (`field`, `knowledge`, `far`, `close`, `between`, `window`, `cover`, `bunched`, `still`, `exposed` + the anchor kinds) — none reads a belief; scenarios: `find scenarios -name checks.json` (261) filtered by sensing words → 20, none judges a heard contact or a count. ⛔ Coverage could not be checked (`check_index_coverage` is not in the CLI).

#### 8.6f `CE-2479` / `CE-2480` — walls at their real loss, and a gunshot is LOUD *(behaviors, `2026-11-22`; R-2143; 🔒 user: "Yes, use realistic attenuation through walls, and of course 200 meters for a rifle shot is very small, we need extension"; build-state: BUILT)*

```mermaid
graph TD
  S["a sound: class, carry"] --> L{"IsLoud? heavy weapon, explosion, ⭐ small arms"}
  L -->|"loud"| C1["heard within carry × weather (§8.2), past the ear range"]
  L -->|"quiet: steps, engines, rotors"| C2["heard within min(carry, ear range)"]
  C1 --> R["SoundPaths.Route: straight = Σ material dB × band ⭐ no cap; round = openings, corners"]
  C2 --> R
  R --> F["the LOUDER way decides WHETHER (AQ106 B); the first wavefront decides FROM WHERE (CE-2475)"]
```
*What the picture shows that prose hid:* the two changes meet in one verdict — a gunshot now reaches far (C1), and once walls cost their real dB the way round can win by enough for the first-wavefront rule to mean something.

| ⭐ as built | was | why |
|---|---|---|
| each wall / slab / closed door / intact pane: its `materials.json` soundDb × band (concrete 40, brick 35, glass 20, a wooden door 15; a rifle ×0.6, steps ×1, a blast ×0.2) | `min(dB, 6.02)` — one halving (AQ104 E ②'s v1, `WallCapDb`, removed) | a concrete wall and a hedge were alike; the way round never won by more than a few dB (§8.6e, CE-2475's stopped premise) |
| small arms are a LOUD class | quiet — capped by the 200 m soldier's ear | 📐 `pe-one-shot-four-ears` at 250 m heard nothing (`/perception/hearing`: `BeyondHisEar`) |
| carries at a human's audibility, low end: pistol 0.8 · rifle 1.5 · 7.62 MG 2 · 12.7 HMG 2.5 · 23 mm 3 · a shoulder launch / ATGM 1.5 km | 0.2 · 0.4 · 0.6 · 1 · 1.5 · 0.5 / 0.8 km | ⚠ approximate — no sound-ranging source as the tubes have (§8.5); ordered by loudness |

| ⚠ blast radius, measured on the build | |
|---|---|
| footsteps through a brick wall now stop at ~0.4 m (25 m × 10^(−35/20)) | ⇒ indoor scenarios that relied on hearing steps through walls change |
| every soldier hears every rifle shot within ~1.5 km × weather | ⇒ more heard contacts (CE-2474's fusion carries them) and a longer LOUD list each tick (§8.2) |
| ⛔ found re-running `ia-house-hunt` (✅ before, ❌ after): steps upstairs now come down the STAIRWELL, placed at the opening the attacker stood on — a heard enemy at his feet | ⭐ CE-2483: an opening or corner within 1.5 m of the ear (`StandingInOpeningM`) is skipped — the sound came from beyond it |

#### 8.6g `CE-2490` — the MUZZLE FLASH binds the bang: a shot from a man you SEE is his, whatever way its sound came *(behaviors, `2026-11-22`; R-2144; 🔒 user: "Yes, go with A, seeing the muzzle flash" · "its the timing that binds the visual muzzle flash with the sound from side doors, so it should be perceived as single guys"; build-state: BUILT)*

```mermaid
sequenceDiagram
    participant G as AcousticPerception (solve)
    participant S as SensorMemoryStage
    participant T as ThreatEvaluationSystem (per listener)
    participant R as SoundEmissionRing
    participant M as TargetMemory
    G->>S: heard answer · token = the bang's PLACE
    S->>T: SoundContactEvent { Sound = place, Via }
    T->>T: seenNow = his VISUAL tracks this tick
    T->>R: TryGetAtPlace(place) → Source, Time
    alt Source ∈ seenNow and now − Time ≤ FlashBindSeconds
        T->>M: AttributeBySeenFlash → credit HIS slot (no new contact)
    else
        T->>M: AttributeToSeen (bearing, CE-2474/2484) → else HearContact
    end
```
*What the picture shows that prose hid:* the binding needs no geometry — it is the bang's identity (its place in the ring) joined to WHO HE SEES at that instant; the bearing rules stay for a shooter not in sight.

```mermaid
classDiagram
    class SoundEmissionRing { +TryGetAtPlace(place, out SoundEmission) bool }
    class SoundEmission { +long Serial; +ulong Source; +SimInstant Time; +byte Kind }
    class TargetMemory { +AttributeBySeenFlash(ref mem, shooter, kind, cls, seenNow, boost, tick, sound) bool$ ; +AttributeToSeen(...) bool$ ; +FlashBindSeconds = 1.0$ }
    class ThreatEvaluationSystem { -SoundEmissionRing _ring }
    ThreatEvaluationSystem --> SoundEmissionRing : reads once per tick (serial)
    ThreatEvaluationSystem --> TargetMemory : per listener (parallel phase)
    SoundEmissionRing o-- SoundEmission
```
*Existing:* the ring, its `Source`/`Time` (CE-3299), `seenNow` (CE-2474) and the token = the bang's place (CE-2474). *New:* only `TryGetAtPlace`, `AttributeBySeenFlash` and the ring reference.

| why | |
|---|---|
| 📐 `pe-house-shot` at 26.4 s | Ear 3 sees the shooter 2.9 m away (a window) and hears his shot ONLY round two doors (45 dB straight, 4 dB via the doors), arriving from a door 1 m to his EAST — the shooter is WEST. No bearing rule can join them without undoing CE-2489 (the stairwell is the way TO a man, not him) |
| ⭐ the rule | the flash and the bang are ONE instant: a heard shot whose bang was fired by a man he sees now (within `FlashBindSeconds` 1 s — the engine's solve and sighting lag) is that man's |
| ⛔ anonymity (§6 D) holds | the source is reached only THROUGH SIGHT; a shooter he does not see stays an anonymous estimate. Not for a burst (where a round LANDED, R-2071) |
| ⚠ rejected | (B) let the squad's "counts him twice" check skip through-opening points — it hides the doubled contact instead of removing it |

Rail `ThreatEvaluationSystemTests.CE2490_*` (red without the binding).

##### `CE-2491` — the SQUAD binds it too: a bang a squadmate saw fired

| | |
|---|---|
| 📐 measured after CE-2490, `pe-house-shot` 26.1 s | the two ears that held the door point did NOT see the shooter then (last seen ticks 1370 / 1556, the bang heard at 1574) — CE-2490 rightly did not fire; for them the door is where to LOOK (D-8). Ears 1 and 2 DID see him fire — but the pool's same-bang fusion (CE-2474 ①) missed it: each pool slot keeps ONE token, and the members' last tokens differed by a shot (149 / 150) |
| ⭐ the rule | `AbsorbHeardBySound`: a pooled heard contact whose bang (the ring, on its token) was fired by an IDENTIFIED pooled enemy that a member SAW at the bang (Visual in its modalities, last seen no earlier than `FlashBindSeconds` before the bang) is that enemy — the squadmate saw the flash. ⭐ The pool is rebuilt each merge, so the test is TIME-INVARIANT: 📐 a first build tested "bang within 1 s of now" and the door point came back into the pool 1 s after the last shot (27.3 s) |
| ⛔ what stays | a member's own memory keeps the door point (he saw nothing); only the squad's pool — what every member shares — joins them |

Rail `SquadPerceptionMergeSystemTests.CE2491_*` (red without the ring lookup).

### 8.7 `CE-2349` — the M1 and the Bradley carry a THERMAL sight *(behaviors, `2026-10-22`; cross-lane: `Hrot.Core`'s TKB catalog; build-state: MACHINERY BUILT, CARRIAGE WITHDRAWN)*

⭐ **`2026-11-18`, CE-4658 (backend):** every body now HAS a heat signature — `ThermalDefaults` by its locomotion class, stamped by `SignatureTkbTranslator` where a type authors none — and the sensor computes the heat from the replicated drivers (`HeatSource`); a dedicated **thermal observer (TKB 215)** carries the sight, the M1 / Bradley carriage stays withdrawn. 📄 [DESIGN_Thermal_Drivers.md §4e](designs/thermal/DESIGN_Thermal_Drivers.md).

⛔ **`2026-10-22`, later the same day — the catalogue no longer gives the M1 / Bradley a `ThermalRange`.** 📐 A/B live on `ua-hill-attack`
(same build, only the two ranges changed): with the sight **4 tanks on the slope at once, 4 checks red**; without it **2 at once, all green**
— twice deterministic. The sight saw nothing (no `ThermalState` exists without `SignaturesDto.Thermal`), so the change came from carrying
the extra sensor child, not from a detection. ⚠ **Mechanism NOT found**: the listed eyes and ears are identical to the implicit ones
(same entries, eyes tagged `Implicit`, `SearchRadius`, index 0/1) and thermal registers vision's LOS strategy — the one structural
difference is the third sensor child. ⇒ the builder path, `FromReceptor` and the translator tag below stay; the rail now builds its own
test vehicles. ⏭ Re-carry with the signatures slice, after the hill-attack difference is understood. Everything below describes the
withdrawn carriage as built.

📐 **Measured:** `ThermalPerception` (CE-3061) and its weather cap were built, but no TKB template listed a sensor, so every unit ran
the implicit visual + acoustic pair (§8.1) and no demo could show a thermal sight (CE-4035 G-10). ⭐ The open question — does listing a
`Thermal` entry drop the implicit pair? — **yes**: `PerceptionTkbTranslator` builds both only for a TKB that lists NO sensors.

```mermaid
graph LR
  BDC["SimCombatDef: SensorRange, ThermalRange"] -->|"ThermalRange = 0"| IMP["no list ⇒ implicit eyes + ears (§8.1)"]
  BDC -->|"ThermalRange > 0 (M1 3000 m, Bradley 2500 m)"| LIST["listed: Visual (FromReceptor) · Acoustic (1.5 × SensorRange) · Thermal"]
  LIST --> TAG["the translator tags a FromReceptor entry Implicit = 1 ⇒ its eyes read the LIVE receptor"]
```

*What the picture shows that prose hid:* a listed visual entry would read the TEMPLATE's range — §8.1's rejected alternative ("it would
change how their vision is tuned"). 📐 Measured: `hill-attack`, `hill-attack-close`, `mission-demo-bp` and `tt-nav-los` narrow their M1s'
`PerceptionReceptor` (100 m, 180°); listed plainly, those tanks would have seen 8000 m. ⇒ `SensorEntryDto.FromReceptor` keeps the listed
eyes on the receptor, as the implicit ones are.

| ⭐ as built | why | rejected |
|---|---|---|
| `SimCombatDef.ThermalRange` (0 = none); `NedTkbBuilder` lists Visual + Acoustic + Thermal when it is set | a listed TKB gets no implicit sensors | a translator rule "add the implicit pair beside a list" — it flips CE-3038's "listed means exactly these" for every listed unit (radar sites, test rigs) |
| `SensorEntryDto.FromReceptor` → `SensorTag.Implicit = 1` | the listed eyes keep reading the live receptor | listing the eyes plainly — the measured 8000 m regression above |
| thermal FOV 360° | the commander's independent viewer turns with the turret; one sensor stands for the gunner's and the commander's sights | a 40° gunner's sight — one cone would need the turret's bearing, which perception does not read |

✅ Rail `EqsModuleTests.CE2349_TheM1AndBradley_CarryAThermalSight_AndStillSeeAndHear` (all three sensors, the ranges, the listed eyes on
the receptor), red with the builder ignoring `ThermalRange` and with the translator not tagging `FromReceptor`; SimHost suite 1840/1840.
⛔ **Measured after the build: no catalogue template carries a heat signature** (`SignaturesDto.Thermal` is never set), so the sight has nothing to see yet. ⏳ Next: `ThermalSignatureDto` values per type (lean: a person ~0.5 base, a vehicle ~0.2 base + running heat), then G-10's thermal half.

### 8.6 `CE-3281` — the BUILT-IN catalogue is heard: tanks, the Bradley, the HMMWV, every aircraft, every BDC person *(backend, `2026-10-20`; 🔒 user: "CE-3281 approved"; build-state: BUILT)*

📐 Measured (rail `NedTkbBuilderCombatTests.CE3281_EveryBuiltInTypeThatMovesOrFires_IsHeard`, red first — it IS the inventory): 41 silences in
`HrotEnvironment.CreateTkb()` — the M1, T-72, Bradley, HMMWV; persons 200–211 (moving and firing); the UH-60 (both), F-16, C-130, A-10 (and its
Mk-82 bursts), AH-64; the security men's stun grenades and baton launcher (CE-3223); plus three FALSE positives the rail now names (the hands
mount, the FPV drone's warhead, a static obstacle car) and SUMO traffic, kept silent (user, `2026-10-20`).

| type | moving | firing (burst = the firing figure unless stated) | why this figure | source |
|---|---|---|---|---|
| M1, T-72 | tracked, 300 m | main gun **12 km**, burst 12 km, family Gun | a gun over 90 mm is at least the 1B19 band's floor for guns ≤ 90 mm / howitzers ≤ 105 mm (12–15 km, §8.5) | §8.5's 1B19 table; an M1 main gun recorded at 5 km ([AWM](https://www.awm.gov.au/collection/C1426361)); Fort Knox tank fire heard ~48 km away ([WDRB](https://www.wdrb.com/news/boom-fort-knox-tank-training-can-be-heard-miles-away/article_c63f374c-36b4-11e9-83f0-bb5a828e4e09.html)) — ⚠ anecdote, the upper end |
| Bradley | tracked, 300 m | 25 mm: the ZU-23's 1.5 km, burst 600 m, family AaGun (an autocannon) | the catalogue's own autocannon figure (BR-14) | — |
| HMMWV | wheeled, 100 m | — (its M2 is a weapon system with its own report, BR-14) | the technicals' figure | — |
| UH-60, AH-64 | **Rotor, 3 km** | AH-64: its Hydra-70 as the ATGM's (800 m, burst 800 m, Launcher) | below the detector figure for heavy military helicopters | Sandia passive detector: ~1 km small civil → ~5 km heavy military ([INMM](https://resources.inmm.org/node/37016)) |
| F-16, A-10, C-130 | **Rotor class, 15 km** ⚠ | A-10: the GAU-8 as the autocannon figure (1.5 km); its burst **10 km** (a Mk-82) | the low end of a jet's 15–25 km; the larger of its two bursts | ⚠ a non-authoritative guide ([sky-lens](https://sky-lens.com/guide/sound-propagation)); a 1 000 kg bomb heard ~10 km, a 250 kg one 2.5 km ([Times of Israel](https://www.timesofisrael.com/unexploded-1000-kilogram-wwii-bomb-is-detonated-in-england/)) — ⚠ news reports |
| F-16, MiG-29 *(`CE-3481`)* | as the jets above | guns and missile launches **3 km**, HeavyWeapon, family HeavyMg; burst **3 km** (the missiles' proximity warheads, the HE-I rounds) | STARTER: above a 7.62 RWS (2 km), far below a tank gun (12 km); a rotary 20 mm reads as a heavy automatic | ⚠ no source |
| persons 200–211 | footsteps, 25 m | the rifle's 400 m; an LMG (M249, PKM) 600 m | the urban catalogue's CE-2106 figures | CE-2106 |
| security (CE-3223) | footsteps (as before) | baton launcher 200 m (the pistol's); a stun / gas grenade's burst **400 m** | a flash-bang is as loud as a rifle shot or louder | ⚠ an estimate, no source |

| decision | why | rejected |
|---|---|---|
| ⚠ a fixed-wing engine is heard as class **`Rotor`** ("an aircraft overhead") — ✅ 🔒 user, `2026-10-20`: *"Jets ok"* | the 3-bit class is full (`Rotor` = 7, the last value); `OfClass(Rotor)` = 1 is the right danger for an unknown aircraft; data only, cheap to change | ⛔ a new class — a wire and `Flags` layout change (bits 13–15 hold the family, CE-3283) for one label |
| one figure per type: the loudest weapon's report, the largest burst | a signature has ONE firing and ONE detonation range (§8.4) | ⛔ per-mount signatures — a schema change no reader needs yet |
| the hands mount (Grenade, no round), a static obstacle, a warhead whose burst is heard (the FPV drone) are NOT silences | a throw makes no report (CE-3248); an obstacle never moves; a drone IS its warhead | — |
| ✅ **SUMO traffic (`TrafficCar` 8851) stays silent** | hundreds of background cars as sound sources is load and noise the AI ears never had; the traffic programme (R-4040) owns that call | 🔒 user, `2026-10-20`: *"sumo not heard ok"* |

⚠ **Behaviour changes in every scenario using these types**: BDC soldiers' shots, tanks' guns and aircraft are now heard — a soldier who hears a
shot reacts (CE-2106). Told behaviors (note).

### 8.8 AQ104 E ② ③ / AQ105 D — through walls and floors, door sounds, the voice *(backend, `2026-10-25`; R-2079, R-2080; behaviors' handoff items 2–4; build-state: BUILT)*

```mermaid
classDiagram
  class IWorldQuery { <<exists>> Trace(from, to, purpose, into) }
  class TerrainWorldQuery { <<changed>> Trace(Sound): the fire trace's pieces less the ground, Loss = material soundDb }
  class AcousticPerception { <<changed>> WallFactor(world, ear, source, class) · BandFactor · WallCapDb 6.02 · BodyHeight 1.2 · VoiceRange 40 }
  class AcousticSensorGenerator { <<changed>> Generate: + the voice of a live shouted Utterance · Hear: + the wall share }
  class SoundEmissionSystem { <<changed>> HearDoors: a DoorState change ⇒ one ring sound at the doorway }
  class DoorHeard { <<NEW component 448>> Last : TerrainDoorState }
  class DoorSounds { <<NEW>> Carry(from, to): lock 5 · swing 15 · breach 40 m }
  class Utterances { <<changed>> IsShouted(kind): all but Talk }
  class Utterance { <<exists, replicated dtUtterance>> }
  class DoorState { <<exists, replicated dtDoorState>> }
  IWorldQuery <|.. TerrainWorldQuery
  AcousticSensorGenerator --> AcousticPerception : WallFactor
  AcousticPerception --> IWorldQuery : Trace(Sound)
  AcousticSensorGenerator ..> Utterance : reads the replica
  AcousticSensorGenerator ..> Utterances : IsShouted
  SoundEmissionSystem ..> DoorState : reads the replica
  SoundEmissionSystem --> DoorHeard : remembers
  SoundEmissionSystem --> DoorSounds
```

*What the picture shows that prose hid:* every new input is a REPLICATED component (`DoorState`, `Utterance`) read on the node that hears —
never the actor's door command nor the brain's `Callouts.Say`, which live on other nodes (🔒 user, `2026-10-25`: *"sounds sensors are calculated
on simhost (perception) node only, not on brain"*; *"every node with 3d map has a sound system"*, clarified: *"the sound output anywhere where 3d map is, sound calculation on percpetion
node"* — Node Roles §3.0a). The brain gains no reader: it hears only the
anonymous `SoundContact` as before, and never touches the terrain (*"brain should use map only for rendering, no direct access"*).

```mermaid
sequenceDiagram
  participant B as Brain node
  participant N as any node with a sound system
  participant R as its SoundEmissionRing
  participant G as AcousticSensorGenerator (Perception)
  B-->>N: dtDoorState (Closed→Open) · dtUtterance (Challenge)
  N->>N: SoundEmissionSystem.HearDoors — DoorHeard.Last ≠ state
  N->>R: Append(Movement, Footsteps, 15 m, at the doorway, the force of the man at it)
  G->>R: ReadAfter(cursor)
  G->>G: Hear: d ≤ carry × WallFactor(Trace(Sound) ear↔source)
  G->>G: a live shouted Utterance on a broadphase target ⇒ a 40 m voice, the same wall share
```

| decision | why | rejected |
|---|---|---|
| ⭐ **a wall or slab HALVES the carry of a high sound** — per crossing `min(material dB, 6.02 dB) × band` (Low ×0.2, Mid ×0.6, High ×1, Q95 B3), `carry × 10^(−Σ/20)` | AQ104 E ②'s approved v1 (R-2079). The cap keeps what the user approved while a material stopping less still stops less (chain-link 0, hedge 5) | ⛔ the full material dB (WQ-E's loudness model): concrete's 40 dB takes a 40 m voice to 0.4 m and every stand-in wall is concrete (M7) — the house would be deaf until v2's paths through open doors exist |
| `Trace(Sound)` on the seam returns the material's TRUE dB | the seam's contract (`TracePurpose.Sound`: Loss in dB) stays true for v2; the v1 cap is the hearing's rule, not the world's | a seam that answers the capped number — it would lie to v2 |
| ⛔ the ground is no sound crossing | Q95 B: over terrain hearing is distance only; bass bends round hills | — |
| the line runs at **1.2 m** over both feet | two men on one floor cross its walls, never its slab; a man upstairs crosses the slab | feet to feet — it grazes the ground floor's own slab |
| ⭐ a door sound is made by EVERY sound node from the replicated `DoorState` | the hearing node is not the actor's node | ⛔ from `DoorCommandEvent` — it exists on the actor's and the owner's nodes only |
| its side: the man nearest the doorway within reach (DoorRules, one storey); nobody ⇒ the door's own, no side | the listener's "not my own side" rule needs a force, and the replicated state carries no actor | an actor field on `DoorState` — a wire change for a guess the geometry already makes |
| `DoorHeard` component (448) holds the last heard state; the first sight only records | R-3039 (a system's memory is ECS state — a checkpoint carries it, no false bang on restore); a load / late join makes no sound | a dictionary on the system |
| ⚠ a voice is heard as **kind Movement, class Footsteps** | the answer's kind (2 bits) and class (3 bits) are full — the same trade as jets heard as `Rotor` (§8.6, user: *"Jets ok"*); both say "a man there" | widening the flags — every reader and recording |
| a shout = every kind but `Talk` (`Utterances.IsShouted`), heard 40 m while it lasts | AQ105 D; behaviors' squad calls (`CE-2372`) are shouted by default when appended | a per-kind table — nothing distinguishes them yet |

| ⛔ not built | |
|---|---|
| v2 — round corners, through the open door (WQ-E) | the shortest open path room to room; the heard direction the last opening |
| the TKB's per-signature band (`MovingBand` …) | still read by nothing: v1 takes the band from the class (`SoundBands.Of`) |
| the hearing gizmo | draws no wall share, no door sound, no voice |

✅ Rails: `AcousticHearingTests` (a wall halves 20 m steps 13 m off: heard in the open, not through it, a 30 m carry still heard · the slab · a low
sound passes · a shout heard 30 m, talk not, 50 m not, own side not · the shouted kinds); `SoundEmissionSystemTests.AQ104E_ADoorOpened_ShutAndBroken_…`
(first sight silent; open 15 m at the doorway of the hostile at it; shut, lock 5, breach 40). Red-proofs: each production line removed in turn
(the wall share · the voice · the door call) ⇒ red.



### 8.8a `CE-4871` — an animal's sound is a contact only when it is NEWS *(behaviors, `2026-12-11`; build-state: BUILT)*

| the sound | to a man | why |
|---|---|---|
| a CALM animal's movement or routine call (fear band < 2) | ⛔ no contact | a routine call is a quiet Footsteps-class sound — 📌 a farm's animals were five anonymous "men" and stopped an M1 (`farm-under-fire`) |
| a FRIGHTENED animal's movement / call (band ≥ 2) | ✅ heard | it betrays what frightened it (`ua-animal-flock-flush`) |
| an ALARM or a BARK | ✅ heard | a dog wakes a sentry (AN-5) |
| any of these when HE frightened it (`Fear.FrightFrom` within 15 m) | ⛔ no contact | 📌 the M1 stopped for the alarm of the herd it had just spooked |
| anything, to an ANIMAL listener | ✅ heard | the herd's own fright |

⭐ ONE predicate (`AcousticPerception.IsCalmAnimalMovement` / `IsCalmAnimalNoise` / `FrightenedByHim`) for the generator's two paths and the explain route (reason `ACalmAnimal`). Owner of the animal side: [DESIGN_Animals §6.2](designs/animals/DESIGN_Animals.md) (the CE-3453 sight rule it extends).

### 8.8b `CE-2583` — the "6th sense": an enemy COMING INTO his room, or the room one door or stair away, is heard CLEARLY *(behaviors, `2026-12-15`; build-state: BUILT)*

🔒 User: *"either we do it simple way (some kind of cheating) or not at all"* · *"the hearing sense will be extended by detecting special event of enemy
incoming to the room and sent as normal hearing events, no new topics"* · *"enemy entering the room is quite high priority item"* · *"it was never
meant for attackers"* · *"simply any man inside a building gets hearing info that someone (whoever) enters the floor/room. It does not need any new
component"* (a standing-still limit on the listener was rejected: men in a room in combat seldom stand still). Frame and measurements: [RESUME_Sixth_Sense_Room_Alert](blueprints/RESUME_Sixth_Sense_Room_Alert.md).

```mermaid
sequenceDiagram
    participant G as AcousticSensorGenerator (muscle)
    participant R as RoomAlert (BuildingLayout)
    participant M as SensorMemoryStage → TargetMemory
    participant W as WeaponDispatcher idle step (brain)
    participant P as CombatPosture · Suppress
    G->>R: At(terrain, his ear): his building + room (margin 1 m)
    loop each non-friendly unit in ear range (the broadphase)
        G->>R: Alerts(enemy's TRUE position, his velocity)?
        R-->>G: in his room or one WALKABLE portal from it (door shut or open, gap, stair) NOW, and not 2 s back along his velocity
        G->>M: ONE answer at the true position, radius 2 m, no error, no via bit
    end
    W->>W: FaceHeard: no fight of his own, and an anonymous straight hearing ≤ 8 m, ≤ 1 s old, radius ≤ 3 m ⇒ weapon AIMED at it (the gait turns him)
    P->>P: HaveSuppressibleTarget: an unseen engaged man ≥ 2 m above/below him within 10 m does not count ⇒ he goes to him, not into the slab
```

*What the picture shows that prose hid:* the cheat is entirely on the muscle (the brain reads no geometry, R-2037) and rides the existing hearing
wire; the two brain changes read only the brain's own memory and status — one reacts (the defender), one stops a pointless reaction (the clearer).

| part | as built | why — measured on `tut-1-house-duel` |
|---|---|---|
| the room rule | `RoomAlert` (`Perception/Sensors/RoomAlert.cs`), in the generator's movement loop; a clear answer replaces that man's steps and voice (the ring's shots still come) | ⭐ it EXISTED in the muscle: `BuildingLayout.RoomAt` / `RoomNear` / `Portals` (the sound router's own `Locate`) |
| ⭐ COMING IN, read from his velocity | in the set now, not 2 s back along `SimVelocity` (≥ 0.3 m/s) — no state, no new component | the man already there is alerted, the one walking in is not: ⛔ SUPERSEDED the first build's "in the set at all", which was symmetric — 📐 the clearer heard the defender above the stair, his old named memory of him was refreshed, and his approach changed (out to a firing point); `ia-house-hunt` went red |
| the defender raises his weapon | `WeaponPostureOf.FaceHeard`, in the dispatcher's idle branch, before `Idle`; ⛔ not while `Fighting` (an identified enemy still his engagement, CE-2528's peek-cycle hold) | 📐 with the clear contact 3 m below (radius 0.7 m) he stood `AtEase` at his window: no behaviour turns a weapon on a HEARD point · 📐 without the `Fighting` limit Red window men in `pc-defend-house` turned to Blue heard below between peeks and fired fewer rounds |
| Suppress never fires into a floor | `StandardInputs.HaveSuppressibleTarget` replaces `HaveEngagedTarget` in Suppress only | 📐 the clearer heard the defender above, Suppress won on "engaged" (0.94 vs 0.74), and he stood at the stair foot (`hold: masked` / `not seen`) for 20 s |
| ⭐ `CE-2586` — nor through a wall on his floor | `HaveSuppressibleTarget` also leaves out an UNSEEN man whose last round at him was refused `Masked` (the weapon row's reason AND target, ≤ 1.5 s) | 📐 `tut-1b-house-duel-plan`: 4 m apart either side of a wall, every round `Masked` for 50 s, the attacker never moved; now he goes for a line and fires. A man he SEES keeps Suppress (the sill-masked window man, CE-2218) |
| ⭐ `CE-2588` — nor an unseen man close by | `HaveSuppressibleTarget` also leaves out an UNSEEN man remembered within `CloseUnseenMetres` (8 m, 3-D): so near and unseen, a wall or a floor is between them (🔒 user: *"why does the defender want to suppress anyone inside the house? Does it make sense?"*). He keeps his weapon up toward the sound (`FaceHeard`) and fires when he sees him; an attacker goes for a line. From remembered positions only (R-2037) | 📐 `bd-sixth-sense-clear`: the posted defender upstairs fired two blind rounds at the attacker heard 5.4 m off on the stair, 1.9 m below his floor (under `OtherFloorMetres`); the slab stopped both 3.6 m out — past CE-3571's near half, so the muscle flew them — and the attacker came up and saw him first. ⚠ Those rounds were the PEEK's blind burst (probed), not Suppress — the same test (`StandardInputs.CloseUnseen`) stops it ([Peek and Fire §12.8](DESIGN_Peek_And_Fire.md)). ⛔ rejected: a brain-side wall trace (R-2037); widening the muscle's blind hold (backend's, CE-2584 open) |
| ⛔ rejected: `FireMasked` (Suppress zeroed on ANY masked refusal) | built, measured, removed — ⇒ ⭐ narrowed and REBUILT as CE-2586 (above): the refusal must be AT that man and the man unseen | 📐 the clearer's row read `hold: not seen`, not `masked` — it never fired; and a window man's sill-masked muzzle would have lost Suppress |

Feature scenarios (R-4277): `bd-sixth-sense-clear` (T1's house, the attacker a one-man squad clearing it UNAWARE: the alerted defender fires first and wins) ·
`bd-sixth-sense-clear-known` (the same, the order `Suspected`: the drill's grenade before entry, the attacker fires). Rails: `AcousticHearingTests.CE2583_*` (comes in · shut door · stair · two portals · outdoors · standing · walking about · the wall's band),
`AimAndFireExecutorTests.CE2583_*` (close / through / far / old / vague / fighting), `StandardInputReaderTests.CE2583_*` — each red-proved by a mutation.

## 9. `CE-1987` — the thermal sensor on °C CONTRAST *(ui — the lane owns all of thermal, user `2026-11-19`; build-state: BUILT `2026-11-19` — C-1…C-5 APPROVED, user `2026-11-19`: "Approved" (R-1058); as built §9.8)*

> 🔒 **User, `2026-11-19`:** *"You are the only one doing thermal."* — ⭐ the sensor and the 3-D map's view must not keep two heat models
> (ruling 9; DESIGN_Sensor_View D-9 named this duplicate when the view was built).

### 9.1 INVENTORY *(measured `2026-11-19`)*

Queries: `search_graph name_pattern=".*(SurfaceClass|SurfaceType|ThermalClass|Background|Contrast).*" label=Class` → 2 (`SurfaceClassGrid`, a mesh class) ·
`search_code "ThermalDriversOps.Signature"` → 6 (all tests) · grep `BaseSignature|SignatureOf(|MinSignature` (9 files outside tests). ⚠ Index coverage cannot be
checked through the CLI.

| piece | exists as | today |
|---|---|---|
| the detection rule | `ThermalPerception.SignatureOf` / `Reaches` (extracted `2026-11-19`, called by `SignatureFilterTest` and the view's outlines) | `BaseSignature × crossover + heat × (1 − BaseSignature) ≥ MinSignature` — 0..1, no temperature |
| the crossover | `PerceptionWeather.BaseContrast` = \|DiurnalPhase\| (floor 0.25) | a cos of the solar hour: dips at 08:30 and 20:30 for EVERY target |
| the °C model | `ThermalScene` (`ClassTemperatures`, `Apparent`, `SkyC`, `Unit`) — Fdp.Toolkits, pure, 0 B | read by the view only |
| the ground under a target | `SurfaceClassGrid.ClassAt(x, y)` (Open · Road · Scrub · Forest, 5 m cells) | ⚠ owned PRIVATELY by `CarKinematicsSystem` (`_surface`) |
| surface → thermal class | `materials.json` `surfaceThermalClasses` (ground soil-dry · open grass · forest dense-vegetation · water · scrub grass), `TerrainMaterialLibrary.SurfaceThermalClass` | read by the terrain export only |
| the threshold | `ThermalSensorDto.MinSignature` (TKB 215: 0.3) | 0..1 |

### 9.2 What the two models say — measured, 50°N midsummer, clear, a 2 m/s wind *(°C apparent; signature = today's 0..1)*

| UTC | soil-dry | grass | cold parked hull | idling tank: body / hot end | man | today's man signature (sight needs ≥ 0.3) |
|---|---|---|---|---|---|---|
| 00:30 | 6.8 | 7.5 | 4.9 | 4.9 / 28.9 | 29.2 | 0.58 |
| 04:30 | 11.2 | 10.8 | 14.2 | 14.2 / 38.2 | 29.2 | 0.46 |
| 08:30 | 25.7 | 18.0 | 30.1 | 30.1 / 54.1 | 29.2 | ⛔ **0.22 — not seen** |
| 12:30 | 35.4 | 22.8 | 36.7 | 36.7 / 60.7 | 29.2 | 0.58 |
| 16:30 | 30.7 | 20.4 | 27.4 | 27.4 / 51.4 | 29.2 | 0.46 |
| 20:30 | 14.3 | 12.0 | 9.6 | 9.6 / 33.6 | 29.2 | ⛔ **0.22 — not seen** |

*What the table shows that the rule hid:* the crossover is a property of a PAIR (a surface against its background), never of a target alone. Today's rule dims every
target at the same two hours — so a 29 °C man against 18 °C grass, the easiest thermal target there is, vanishes at 08:30 — while a sun-heated hull on grass at noon
(+14 K) is never seen. The °C model gives each pair its own crossover (the hull against soil: ~03:30 and ~13:30).

### 9.3 The proven solution, and what we take

| proven practice | we take | because |
|---|---|---|
| detection by the APPARENT TEMPERATURE DIFFERENCE ΔT of a target against its background, against the sensor's minimum resolvable ΔT (MRTD) — how every FLIR model scores a target | ✅ adopt | it is what a thermal imager measures; our view already computes both temperatures |
| ΔT shrinks with range (atmospheric transmission) and the required ΔT grows as the target covers fewer pixels (Johnson criteria) | ⚠ adapt: the existing weather range cap only (fog ⇒ 2 × visibility), a flat ΔT threshold inside it | the sensor's range is authored per type today; a range-dependent MRTD needs per-sensor optics data we do not have |
| the target's hottest part decides detection (an exhaust, a barrel) | ✅ adopt | an idling tank is seen by its engine deck, not its hull |

### 9.4 Claim table — what the leans rest on

| the lean rests on | code — how it IS | design basis — how it was MEANT to be |
|---|---|---|
| the sensor's only production reader of the 0..1 rule is the filter (+ the view's readout) | ✅ grep above; `ThermalPerception.cs` | ✅ Thermal Drivers TD-10: ONE calculator |
| the ground under a target is knowable on the sim side, 0 B | ✅ `SurfaceClassGrid.ClassAt` (one index) | ✅ R-5065 `surfaceThermalClasses` (built for the image generator) |
| the °C model is pure and 0 B, so a parallel EQS filter may call it | ✅ `ThermalSceneTests.SV2_TheModel_AllocatesNothing` | ✅ CLAUDE.md parallel rule (no shared mutable state) |
| `th-idling-tank` keeps its verdict at a 4 K threshold | ✅ 00:30: hot end +22 K, cold hull −1.9 K against soil-dry | ⛔ its expect rows assume the 0..1 rule — re-judged by a run |
| no other scenario's verdict moves | ⛔ **not measured** — `th-*`, `sv-night-and-heat`, the air and urban scenarios with thermal observers are re-run as part of the build | ⛔ — |

### 9.5 Decisions — ⭐ leans, for the user

| # | question | ⭐ lean | rejected (one line each) |
|---|---|---|---|
| **C-1** | what decides detection | ⭐ \|ΔT\| = \|T_target − T_background\| (apparent °C, `ThermalScene`) ≥ the sensor's `MinContrastK`; T_target = the HOTTEST of the unit's body, hot end, barrel and fire (`ThermalScene.Unit`); a negative ΔT (a cold hull on warm ground) counts the same | the 0..1 signature kept beside °C — two heat models (ruling 9) · positive ΔT only — a thermal imager sees a cold object as well |
| **C-2** | the background | ⭐ the apparent °C of the surface's thermal class at the TARGET's point: `SurfaceClassGrid.ClassAt` → `surfaceThermalClasses` (Open → soil-dry, Road → asphalt, Scrub → grass, Forest → dense-vegetation); the grid moved from `CarKinematicsSystem`'s private field to ONE world service both read | the sky as background — only for a target above the horizon (a flyer: background = `SkyC`, ⭐ included) · one ground class for the whole map — loses the road / field difference the table shows |
| **C-3** | the threshold's unit and value | ⭐ `ThermalSensorDto.MinContrastK` replaces `MinSignature`; TKB 215's hand-held sight **4 K** (keeps `th-idling-tank`: hot end +22 K seen, cold hull −1.9 K not); the TKB field renamed, old JSON's `MinSignature` read once as `4 K` | a ΔT per range band (Johnson) — §9.3 |
| **C-4** | what retires | ⭐ `PerceptionWeather.BaseContrast` (the crossover proxy) and `ThermalState.BaseSignature` (the passive base: the surface model now gives every unit its passive temperature); `ThermalDriversOps.Signature` stays only as the drivers' 0..1 heat SUMMARY for external generators (TD-1), never as detection | keeping `BaseSignature` for the AI — it is exactly the duplicate |
| **C-5** | where the per-frame class temperatures come from (the sensor runs in the parallel EQS phase) | ⭐ computed in the perception phase's SERIAL pre-pass once per frame at the world's global weather sample (14 classes, 0 B), held read-only for the parallel filters; the day forcing once per sim day | per observer, inside the filter — 14 × observers per frame for one answer · a static cache — shared mutable state in a parallel phase |

### 9.6 UML

```mermaid
classDiagram
  direction LR
  class SignatureFilterTest { <<existing, EQS filter>> ExecuteBatch() }
  class ThermalPerception { <<existing>> TryEyeOf() Reaches() +ContrastOf() }
  class ThermalBackground { <<NEW, Fdp.Toolkits Perception>> per-frame class °C (read-only) · BackgroundC(x, y, z) }
  class ThermalScene { <<existing, pure>> ClassTemperatures() Apparent() SkyC() Unit() }
  class SurfaceClassGrid { <<existing>> ClassAt(x, y) }
  class GroundSurfaces { <<NEW: the one world service>> Grid }
  class CarKinematicsSystem { <<existing>> reads GroundSurfaces (was its private _surface) }
  class SensorView { <<existing, ui>> outlines + readout call ContrastOf }
  SignatureFilterTest --> ThermalPerception : ContrastOf ≥ MinContrastK
  SensorView --> ThermalPerception : the same rule
  ThermalPerception --> ThermalBackground
  ThermalPerception --> ThermalScene : the target's hottest part
  ThermalBackground --> ThermalScene : class °C once per frame
  ThermalBackground --> GroundSurfaces
  GroundSurfaces --> SurfaceClassGrid
  CarKinematicsSystem --> GroundSurfaces
```
*What the picture shows that prose hid:* the AI sensor and the view meet in ONE function (`ContrastOf`) on ONE background, and the surface grid stops being one system's
private field — the sensor, the cars and the view read the same cells.

```mermaid
sequenceDiagram
  participant Pre as perception pre-pass (serial)
  participant BG as ThermalBackground
  participant F as SignatureFilterTest (parallel, per observer)
  participant TP as ThermalPerception
  Pre->>BG: Prepare(world sample, day forcing) — 14 class °C, read-only for the frame
  F->>TP: ContrastOf(target, eye)
  TP->>BG: BackgroundC(target point) — the surface class, or the sky for a flyer
  TP->>TP: T_target = max(body, hot end, barrel, fire) (ThermalScene.Unit)
  TP-->>F: |ΔT| ≥ MinContrastK ?
```

```mermaid
graph TD
  PM["Perception module (the node with Perception)"] -->|registers, serial pre-pass, every frame| BG2["ThermalBackground.Prepare"]
  EQS["EQS solve (parallel phase)"] -->|calls per candidate| F2["SignatureFilterTest"]
  F2 --> TP2["ThermalPerception.ContrastOf"]
  MAP["3-D map host (every map node)"] -->|draws per frame| SV3["SensorView outlines / readout"]
  SV3 --> TP2
  TERR["terrain load (once)"] -->|builds| GS["GroundSurfaces (SurfaceClassGrid)"]
  CK["CarKinematicsSystem"] -.->|was: its own private grid| GS
```
*What the picture shows that prose hid:* the pre-pass must run on every node that runs the filter (Perception) AND the map hosts read the same function — a map host
with no Perception module prepares its own background from the view's weather sample (the view already computes the class °C every frame).

### 9.7 How it is judged *(R-4277)*

| scenario | expect |
|---|---|
| `th-idling-tank` (re-judged) | the idling tank a contact, the cold parked one never — at 4 K |
| ⭐ NEW `th-man-at-dawn` | at 08:30 a standing man on grass IS a contact (today's rule misses him: 0.22 < 0.3) |
| ⭐ NEW `th-hull-in-the-sun` | at 12:30 a parked cold-engined tank on GRASS is a contact (+14 K); the same tank on bare soil is not (+1.3 K) |
| rails | `ThermalPerceptionTests`: ContrastOf over the §9.2 table; 0 B; the parallel read-check (`HROT_READ_CHECK=1`) over the filter |

### 9.8 As built *(CE-1987, ui, `2026-11-19`)*

| piece | as built |
|---|---|
| the rule | `ThermalPerception.ContrastOf` = \|hottest part − background\| (K); `UnitC` (the hottest part: `ThermalScene.Unit` over `UnitThermalDrivers`, ONE function — the view's drawing calls its hull/air overload); `Reaches(contrastK, minK)`; `TryEyeOf(view, sensor, unit, out minK, out range)`. `SignatureFilterTest` calls them; the old `SignatureOf` / `HeatOf` deleted |
| the background | `Perception/Signatures/ThermalBackground.cs` — `Prepare(world)` once per sim time (14 class °C at the global weather sample at the origin, the day forcing once per sim day and place, the grid, the ground query), `Of(view)`, `BackgroundC(point)` (the sky above `FlyerHeightM` = 20 m over the ground), `GroundClassAt`; a world with no scenario clock is lit at a fixed noon (rails) |
| the pre-pass (C-5) | `EqsSolverSystem.Execute` prepares it at its serial start, before the parallel solves (SimHost, cross-lane); the filter prepares it itself only when called directly (a rail); the 3-D view prepares its own world's (presentation thread) |
| the grid (C-2) | `Terrain/GroundSurfaces.cs` — ONE grid per world (terrain + roads, rebuilt on a change), read by `CarKinematicsSystem` (⛔ its private build retired) and the background. `GroundClass` gained `Field` (an Open surface — grass) and `Water`; cars drive both as Open (unchanged factors) |
| the threshold (C-3) | `ThermalSensorDto.MinContrastK` (K), renamed by Roslyn from `MinSignature` (6 refs) with `SimCombatDef(Builder).ThermalMinContrastK` (2 + 2); TKB 215 → **4 K**. No data file carried the old name |
| retired (C-4) | `PerceptionWeather.BaseContrast` and `CrossoverFloor`. ⚠ **Deviation:** `ThermalState.BaseSignature` STAYS — it is a parameter of `ThermalDriversOps.Signature`, the 0..1 summary C-4 keeps for external generators, and a recorded field; detection no longer reads it |
| rails | `ThermalBackgroundTests` (a field reads grass, soil beside it, the sky above; once per sim time; 0 B) · `PerceptionWeatherTests.S2_3_…AndContrastNotTheHourDecides` (at the old crossover a man and an idling engine are seen; at night a cold hull is not; ⚠ measured: at 08:30 at 0°N a sun-lit cold hull IS 5.8 K above the soil — seen, rightly) · `EqsModuleTests.S7_TheThermalSensor_…` (through the whole solve: a cold engine not seen, the same idling seen) · `SensorViewFrameRail` outlines + readout (the readout's third line: *"contrast 22 K vs background 7 C >= observer 4 K: SEEN"*) |
| parallel safety | `HROT_PARALLEL_SIM=1 scripts/stepped-hash.py --threads 1,4,8` (and `1,1`) — **STATE EQUAL** on `th-hull-in-the-sun` and `sv-night-and-heat` (thermal contacts made in the parallel EQS phase), equal on the base commit too. ⚠ **A trap, measured:** a first run read *"STATE DIFFERS"* with 53 entities and sim time 4 where the clean run has 97 and 2 — the script's default port (8131) was still held by a hand-started debug editor, so it measured THAT process. ⇒ shut every editor on 8131 (or pass `--port`) before hashing; ⚠ and pass `--dll …/Debug/…` — the default is the Release runner, which is not built here ("the editor did not answer") |
| scenarios | `th-idling-tank` (golden same) · NEW `th-man-at-dawn` (a man on grass at the old crossover hour: the thermal bit) · NEW `th-hull-in-the-sun` (a sun-heated parked hull on the grass street of wide-corridor: the thermal bit) · NEW `th-hull-on-hot-soil` (the same hull on basic-desert's bare ground: never the thermal bit) — the planned single `th-hull-in-the-sun` SPLIT in two: wide-corridor's only bare soil lies behind its houses (📐 measured: the observer's eyes and sensor both missed a tank there) · `sv-night-and-heat`, `th-vehicle-left-warm-spot`, `th-burning-wreck` unchanged (golden same) |

