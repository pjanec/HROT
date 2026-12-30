<!--STATUS
state: LIVE
updated: 2026-12-04 (MF-2 measured: §5a — the device kinds act in the one press reader and the one HUD rule) · 2026-12-04 (CE-2505 as-built: dtMalfunctions 260, the split proof — §3c) · 2026-12-04 (CE-2504 as-built: the grammar, the dump by name — §8b) · 2026-12-04 (CE-2503 as-built: the owner-numbered request ring, ids, the brain ownership group — §3a) · 2026-12-04 (§3c adapted to backend's split rule: the muscle never reads the registry) · 2026-12-04 (round 4: the independent review folded — requests ride the existing EditRequests path (the RuleCommands twin); only brains and devices carry malfunctions; the reaction is judged beside the registry, not by its exit; the multi-node map §3c) · 2026-12-04 (round 3: the entity owns its malfunctions; TKB declaration) · rounds 1–2 (how a malfunction ends)
build-state: READY-TO-BUILD for MF-1, MF-2, MF-5 (round 4 + the readiness pass §8a–§8c); MF-3 / MF-4 DESIGNED in the drone design §13, READY-TO-BUILD once its DT-0 lands (ATTI + wind, the RemoteControl / DroneLink / DroneBattery topics)
current-answer: the whole file (rounds 1–3 are superseded; they are in git: c05ec79a2c, 53d6d42c48, a2a6a89783)
stale-below: nothing
known-rot: round 3's MalfunctionEvent / MalfunctionIntake / MalfunctionRequests inbox (NodeLocal + Transient) — SUPERSEDED by MalfunctionControl through EditRequests (§3, review B1/B2) · round 3's "Generic: true" — SUPERSEDED: every type lists its kinds (M-5) · round 3's "any type may carry it" — SUPERSEDED: only an entity with a brain or a device (user, round 4) · round 3's instructor Isolate — SUPERSEDED: only the entity's own procedure isolates (M-4)
related-designs:
  - ../training/DESIGN_Drone_Operator_Training.md — the FIRST domain (drone kinds, their effects), the drone's reaction judge, the training use (variant draw, debrief)
  - ../devices/DESIGN_Simulated_Devices.md — OWNS the device entity and its tick (the default step rides it), its press reader, HUD scope and view (the device.* kinds act there), DeviceDefDto
  - ../weapons/DESIGN_Weapon_Malfunctions.md — OWNS the weapon kinds (CE-4644): `weapon.stoppage` is a DEVICE kind of the weapon device 649, handled wholly in its logic (R-2152); M-5 as written
  - ../weapons/DRAFT_Weapon_Malfunctions_And_Physical_Devices.md — OWNS weapon malfunctions (CE-4644): kinds, drills, the AI clearing them, natural occurrence; it builds ON this registry
  - ../../DESIGN_Scenario_Rules.md — OWNS triggers, verbs and RuleCommands (the EditRequests precedent this design reuses); Malfunction / EndMalfunction are verbs
  - ../hit-location/DESIGN_Body_Parts_And_Hit_Location.md — OWNS PartDamage (damage from hits); a malfunction is the no-damage system fault beside it
  - ../training/DESIGN_Trainee_Training_And_Assessment.md — OWNS assessment; MalfunctionReaction is one measure in it
-->
# DESIGN — malfunctions on devices and brains *(round 4, `2026-12-04`)*

🔒 User, `2026-12-04`:
- *"The malfunctions can be applied to basically any device. So it would be good to design them in a more generic manner."*
- *"Not all malfunctions come from outside, some can be healed, some can be deactivated by proper procedure done by the trainee. Some needs to be deactivated from the instructor."*
- *"The device which knows that the malfunction is active will on its own decide that the malfunction was healed … It's all inside the device logic."*
- *"A generic registry of what malfunctions are currently active per device … and the device logic decides about the requests for activation or deactivation."*
- *"Declare what kind of malfunctions are supported by what device. Maybe we can use the TKB records for that."* · *"that component is desired to be unmanaged."*
- Round 4, on the review: *"The entity without brain cannot have malfunctions because there is no brain to deal with them. The malfunctions were for devices
  primarily … The malfunctions can be replicated over the wire. But only if it makes sense for example, muscle node … We need to make sure that the system
  works in multi-node cluster with brain and muscle nodes separated. otherwise accept it."*

## 1. INVENTORY *(measured `2026-12-04`; independent review the same day)*

⭐ Graph (416 196 nodes): `search_graph` `.*(Fault|Failure|Malfunction|Degrad|Stoppage|Jam|Inop|Broken|Defect|Outage).*` and
`.*(Immobil|MobilityKill|Disabled|Damaged|PartDamage|Outage|Inoperative|SystemFault|Stuck).*` (`Class`, `Interface`); `search_code` `Malfunction` (limit 100).
⛔ No equipment-fault TYPE exists. Plus grep. Coverage cannot be checked (no `check_index_coverage` in the CLI).

| seam | as it is | where | used here |
|---|---|---|---|
| ⭐⭐ **asking an entity for something at run time** | `RuleCommands.Control`: attribute changes through `EditRequests.Write` → applied on the OWNER node to `RuleControl {Request, Origin, Seq, Done}`; the entity honours an unseen `Seq` once; the verdict (Pending → Applied / Refused + reason) in `EditOutcomeLog` | `RuleCommands.cs:9-41`, `RuleControl.cs:21-31`; the Rules window `RulesWindow.cs:190, 650` | ⭐ **the request path** (§3) — its twin `MalfunctionCommands` |
| a device's sequence-numbered inbox | `DeviceMessages.Ingest` → `DeviceInbox`, the device tick's pre-pass | `DeviceLink.cs:85-200`, `DeviceTickSystem.cs:140` | not used — it carries device MESSAGES between devices; a malfunction request is an instructor / rule command ⇒ the rules path |
| the device tick | `DeviceTickSystem : BrainTickSystem` — *"every device's logic, every frame, PAUSED OR NOT"* | `DeviceTickSystem.cs:10-21` | ⭐ the default step rides it |
| the brain tick | skips an entity with no running behaviour, a cadenced one not due, and paused frames (`WhenTimeAdvances`) | `BrainTickSystem.cs:59, 252-279, 355-366` | ⭐ the default step rides it (requests wait for the next tick, §3b) |
| a type's facts as data | a TKB descriptor + a translator that ensures components | `RemoteLinkDto.cs`, `Flight.cs:79-103`, `NedTkbBuilder.cs:504` | ⭐ `Gen.Malfunctions` |
| a stable id from a name | `BehaviorHash.FromName` — FNV-1a-32, 0 = none, golden-value rail | `Fdp.Toolkits/Behavior/BehaviorHash.cs` | ⭐ the kind id |
| what reaches the muscle node | a brain-group component with a wire descriptor (`FireControl`: *"the muscle that flies the round reads it"*) | `HrotOwnershipGroups.cs:136-137` | ⭐ `Malfunctions` gets a topic (§3c) |
| the drone's link | `DroneLink` (quality, lost, ack, telemetry) — written by the drone's brain; read by the ground station device and its HUD; ⛔ **no wire topic yet** | `HrotOwnershipGroups.cs:135`, `DroneStationBehavior.cs:20`, `DroneStationHudGizmo.cs:29` | ⚠ needed for the cluster (§3c) |
| another cause of link loss | `DroneJamming`, joined in `RemoteLinks.Of` | `DroneJamming.cs`, `DroneLink.cs:73` | `drone.link-loss` is ONE MORE input there |
| damage per part / mobility | `PartDamage` (the hit path, costs health) · `MobilityKill` | `HealthApplicationSystem.cs:130-146` | not used — damage, not a fault (M-7); `vehicle.engine-stall` must say how it differs from `MobilityKill` when it is designed |
| the parallel read check | a read of ANOTHER entity's component in the brain phase must be declared | `BrainReads.cs` (`DroneLink` declared at :69) | ⭐ `Malfunctions` declared (§3b) |

## 2. The proven solution

| | |
|---|---|
| **the problem class** | inject equipment failures for training — started by a scenario or an instructor, ended by time, by recovery, by the trainee's procedure or by the instructor |
| **how simulators do it** | ONE failure list keyed by a system id; each simulated system knows its own failures; each vehicle TYPE declares which it has; the instructor station shows that list per vehicle; the trainee's REACTION is scored by the training system, not by the failure |
| **adopted** | the system-id key · the type declares its failures (TKB) · the failing system owns how it fails · scoring separate from the failure |
| **adapted** | the request is the engine's existing run-time command to an entity (`EditRequests`, the `RuleCommands` shape) — one path, routed to the owner node, with a recorded verdict |
| **rejected** | a per-domain component (`DroneFaults` …) — N components for one concept · a central writer of the entity's state (rounds 1–2) · a new event + transport + inbox (round 3) — a second copy of `RuleCommands` (review B1) |

## 3. The model

```mermaid
classDiagram
  class MalfunctionsDto { <<NEW TKB descriptor Gen.Malfunctions>> Kinds — the full list; on a device type or a brain-hosted type only }
  class MalfunctionSupportDto { <<NEW>> Kind (name) · Severity [min, max] · Duration [min, max] · Expected (an exit, optional) · WithinSeconds · Label }
  class MalfunctionKinds { <<NEW code registry>> Register(name, layer, icon, label) — idempotent per name; a hash collision throws }
  class EditRequests { <<EXISTING>> Write(world, entity, changes) — applied on the owner node; a ticket with RequestId }
  class EditOutcomeLog { <<EXISTING>> Pending → Applied / Refused + reason, by RequestId }
  class RuleCommands { <<EXISTING, the precedent>> Control(world, entity, request, origin, ref lastSeq) }
  class MalfunctionCommands { <<NEW, the RuleCommands twin>> Start(world, entity, kind, severity, duration, expected, within, source) · End(world, entity, rowId or kind, source) }
  class MalfunctionControl { <<NEW unmanaged, the request slot, as RuleControl — BrainLocal>> Seq · Done · Op · Source · Kind · RowId · Severity · Duration · Expected · WithinSeconds }
  class Malfunctions { <<NEW unmanaged, recorded, replicated, NoScenario>> NextRowId · Count · Rows[8] }
  class MalfunctionStep { <<NEW, in the device tick and the brain tick>> the request (Seq > Done) · accept / refuse by the TKB · expiry · device.* kinds }
  class EntityLogic { <<a device's / a brain's own behaviour>> its own kinds · Heal / Clear / Isolate · Mistakes }
  class MalfunctionReactions { <<NEW unmanaged, optional, recorded, replicated>> Rows[8]: RowId · ReactedAt · Met }
  class ReactionJudge { <<per DOMAIN>> the drone's = DroneReactions, a step of its own pilot tick (drone design §13.4) — the command as the entity RECEIVED it }
  class MalfunctionVerb { <<NEW trigger verbs>> Malfunction · EndMalfunction }
  class MalfunctionsDetailsView { <<NEW Details tab, MF-5>> }
  class MalfunctionReaction { <<NEW measure>> }
  class MalfunctionCards { <<NEW shared debrief part>> }
  RuleCommands ..> EditRequests
  MalfunctionCommands ..> EditRequests : the same path
  MalfunctionCommands ..> MalfunctionControl : reads Seq
  EditRequests --> MalfunctionControl : applied on the owner
  MalfunctionVerb ..> MalfunctionCommands : Source Trigger
  MalfunctionsDetailsView ..> MalfunctionCommands : Source Instructor
  MalfunctionStep ..> MalfunctionControl : reads, sets Done (own entity, Seq ≠ Done)
  MalfunctionStep --> Malfunctions : writes (own entity)
  MalfunctionStep ..> EditOutcomeLog : Applied / Refused + reason (a follow-up)
  MalfunctionStep ..> MalfunctionsDto : accept or refuse
  EntityLogic --> Malfunctions : writes its own rows
  ReactionJudge --> MalfunctionReactions : the one writer
  ReactionJudge ..> Malfunctions : reads
  MalfunctionReaction ..> Malfunctions
  MalfunctionReaction ..> MalfunctionReactions : when the domain has a judge
  MalfunctionCards ..> Malfunctions
  MalfunctionsDto "1" *-- "*" MalfunctionSupportDto
  MalfunctionSupportDto ..> MalfunctionKinds : names an implemented kind
```
*What the picture shows that prose hid: nothing new carries a request — `MalfunctionCommands` is a second CALLER of `EditRequests`, beside `RuleCommands`, and the
answer lands in the same `EditOutcomeLog`. The registry records WHAT HAPPENED; how well the trainee reacted is a separate component, written by a domain's judge —
because for most kinds the trainee does not end the malfunction (a link loss passes, GPS reacquires), he reacts to it.*

```mermaid
graph TD
  TKB["TKB: Gen.Malfunctions on a device / brain type"] -->|at creation| TR["MalfunctionTkbTranslator: Malfunctions + MalfunctionControl (+ MalfunctionReactions when the domain judges)"]
  TRIG["a trigger's Malfunction verb (RuleAfterPhase)"] --> MC["MalfunctionCommands"]
  INSTR["the Details tab · the debug API"] --> MC
  MC -->|EditRequests: here if owner, else a change-request to the owner| CTRL["MalfunctionControl on the owner node"]
  DT["DeviceTickSystem — every device, every frame, pause too"] -->|per device, before its logic| STEP["MalfunctionStep"]
  BT["BrainTickSystem — every running brain, when due"] -->|per entity, before its logic| STEP
  CTRL --> STEP
  STEP --> REG["Malfunctions"]
  DT --> LOGIC["the entity's own logic"]
  BT --> LOGIC
  LOGIC --> REG
  JUDGE["a domain's ReactionJudge (serial, after the ticks)"] --> RX["MalfunctionReactions"]
  NOBRAIN["an entity with no brain and no device"] -.->|never carries Malfunctions — the TKB load refuses it| TR
  REPLAY["replay — the simulation group disabled"] -.->|nothing re-fires; the components play back| STEP
  classDef dead stroke:#E65555,stroke-dasharray:4 3
  class NOBRAIN,REPLAY dead
```
*What the picture shows that prose hid: the step rides the two ticks a malfunctioning entity already has — a device's (every frame, in pause too) or a brain's
(when it is due). An entity with neither has nothing to deal with a malfunction, so the TKB load refuses `Gen.Malfunctions` on it (user, round 4).*

```mermaid
sequenceDiagram
  participant Q as trigger / instructor (any node)
  participant E as EditRequests (owner node)
  participant S as MalfunctionStep (the entity's tick)
  participant L as the entity's own logic
  participant O as EditOutcomeLog
  Q->>E: MalfunctionCommands.Start(drone, drone.gps-loss, sev, 40 s) — Seq = Control.Seq + 1
  E->>E: applied to the drone's MalfunctionControl
  O-->>Q: Pending (RequestId)
  S->>S: Seq 7 ≠ Done 6 ⇒ the type lists drone.gps-loss?
  S->>S: yes ⇒ a row Active · Done 7 — no / registry full ⇒ Done 7, no row
  S->>O: Applied (row #4) / Refused ("not in this type's list" · "8 active")
  loop each tick
    L->>L: Active(self, drone.gps-loss) ⇒ ATTI, drift
    L->>L: GPS reacquired ⇒ the row Ended, Healed
  end
  S->>S: or now ≥ EndsAt ⇒ Ended, Passed
  Q->>E: MalfunctionCommands.End(drone, row #4) ⇒ Ended, Repaired — always honoured
```
*What the picture shows that prose hid: the requester gets a verdict through the log every live-command caller already reads — a refusal is never silent, and
it needs no row in the registry.*

### 3a. The layout — unmanaged, fixed size

```mermaid
classDiagram
  class Malfunctions { <<unmanaged · recorded · replicated · NoScenario · 392 B>> ushort NextRowId · byte Count · byte Reserved · uint Reserved2 · MalfunctionRowArray Rows }
  class MalfunctionRowArray { <<InlineArray 8>> MalfunctionRow }
  class MalfunctionRow { <<48 B>> int Kind · uint RequestSeq · ushort RowId · byte State · byte EndedBy · byte Source · byte Expected · byte Mistakes · byte Reserved · float Severity · float WithinSeconds · double StartedAt · double EndsAt · double EndedAt }
  class MalfunctionControl { <<unmanaged · BrainLocal · id 89>> staging: int StageKind · ushort StageRowId · byte StageOp · byte StageSource · byte StageExpected · float StageSeverity · float StageDuration · float StageWithin — committed: int Seq · int Done · MalfunctionRequestRing Ring }
  class MalfunctionRequestRing { <<InlineArray 4>> MalfunctionRequest }
  class MalfunctionRequest { <<28 B>> int Seq · int Kind · ushort RowId · byte Op · byte Source · byte Expected · 3 B · float Severity · float DurationSeconds · float WithinSeconds }
  MalfunctionControl *-- MalfunctionRequestRing
  MalfunctionRequestRing "1" *-- "4" MalfunctionRequest
  class MalfunctionReactions { <<unmanaged · 128 B>> MalfunctionReactionArray Rows }
  class MalfunctionReaction16 { <<40 B AS BUILT CE-2510>> ushort RowId · byte Met · byte Reserved · float Seconds · double ReactedAt · double Since · uint AnchorSeq · float AnchorX, AnchorY · float Within }
  Malfunctions *-- MalfunctionRowArray
  MalfunctionRowArray "1" *-- "8" MalfunctionRow
  MalfunctionReactions "1" *-- "8" MalfunctionReaction16
  MalfunctionControl ..> MalfunctionRow : Seq > Done ⇒ a row (RequestSeq = Seq)
  MalfunctionReaction16 ..> MalfunctionRow : by RowId
```
*What the picture shows that prose hid: every piece is a flat value type — no `string`, array, class or `Entity` — so the recorder copies bytes and replay
restores them without allocating. The request is a RING of four, committed by the owner (as-built CE-2503, below).*

**The row** *(no padding: 4-byte fields, bytes to 16, floats to 24, doubles at 24 / 32 / 40; sizes verified by the review)*

| offset | field | type | meaning |
|---|---|---|---|
| 0 | `Kind` | `int` | ⭐ **the kind's identity** — `BehaviorHash.FromName("drone.gps-loss")`; 0 = an empty row |
| 4 | `RequestSeq` | `uint` | the request that made it (0 = natural, `Source` Natural) |
| 8 | `RowId` | `ushort` | ⭐ **the row's identity on this entity** — from `NextRowId`, never reused in a run |
| 10 | `State` | `byte` | 0 None · 1 Active · 2 Isolated · 3 Ended |
| 11 | `EndedBy` | `byte` | 0 — · 1 Passed · 2 Healed · 3 Cleared · 4 Repaired |
| 12 | `Source` | `byte` | 1 Trigger · 2 Instructor · 3 Api · 4 Natural (the entity's own chance — the weapon draft's idea) |
| 13 | `Expected` | `byte` | the outcome that is the standard when the TRAINEE ends it: 3 Cleared · 5 Isolated; 0 = judged by reaction (`MalfunctionReactions`) or not judged |
| 14 | `Mistakes` | `byte` | reported by the entity's own drill |
| 16 | `Severity` | `float` | 0…1, or the kind's unit (a gust's m/s) |
| 20 | `WithinSeconds` | `float` | the standard's time limit (0 = none) |
| 24 / 32 / 40 | `StartedAt` / `EndsAt` / `EndedAt` | `double` | sim seconds (the `SimInstant` representation); `EndsAt` 0 = until something ends it |

| ⭐ identification | |
|---|---|
| ⭐⭐ **the KIND: a stable hash of its NAME** | the name is what TKB, scenarios, triggers and the API write; the int is stored. `MalfunctionKinds.Register` accepts the same name again (the behaviours assembly hot-reloads) and throws on a collision of two DIFFERENT names. Off-process readers (the replay browser, the training service) resolve the hash from the TKB's kind names |
| ⭐⭐ **the ROW: (entity, `RowId`)** | `End` names a row; a trigger's `EndMalfunction` names a kind ⇒ the newest Active / Isolated row of it |
| ⭐ **the REQUEST: `Seq` vs `Done`** *(⭐ AS-BUILT CE-2503 — the owner numbers it)* | ⭐ the nine attributes land in the STAGING fields; `Malfunction.Seq`, written LAST, makes the OWNER commit them: `Seq = Seq + 1`, copied into `Ring[Seq % 4]` (`MalfunctionCommands.Commit`, `MalfunctionControlAttributeInstaller`). The sender's Seq value is ignored ⇒ no sender counter, and no two senders can collide. A fifth un-handled request is Refused at once (*busy*). The entity's step handles every `Seq > Done` in order; `Done` is written only by the entity. Ids: `Malfunctions` 88, `MalfunctionControl` 89 (reserved 90–93: `MalfunctionReactions`, `AirframeCondition`, `FlightLog`, `FlightSegment`); attributes 340–348. Both components are in the BRAIN ownership group (`HrotOwnershipGroups`) — the authority bit is what lets a request apply directly on the brain node. ⛔ SUPERSEDED: *"`Seq` = the slot's last + 1 where the sender holds the slot, else the sender's OWN counter; the owner acts on `Seq ≠ Done`"* — the RuleControl rule, measured (`RuleCommands.cs:13-16`, `AttributeVocabulary.cs:74` `BrainLocal: true`): `Seq` = the slot's last + 1 where the sender holds the slot, else the sender's OWN counter; the owner acts on any `Seq` it has not seen (`Seq ≠ Done`), once; `Done` is written only by the entity, never through the attribute path ⇒ an ownership move or a checkpoint never strands a request (review B2) |

| ⭐ the choices | |
|---|---|
| eight rows; full ⇒ evict the oldest Ended | ⭐ nothing scored is lost: `MalfunctionReaction` tallies when a row ends (its measure state), and the debrief's cards read the RECORDING, where every row lived. A ninth ACTIVE request is Refused *"8 active"* in `EditOutcomeLog` |
| a ring of four requests *(AS-BUILT CE-2503)* | 📐 measured: `EditRequests` applies each write at the owner AT ONCE, so a single slot loses the first of two requests in one frame ⇒ the owner commits each into a 4-entry ring; a fifth un-handled one is Refused *busy*, never dropped. ⛔ SUPERSEDED: *one slot, and `MalfunctionCommands` holds a second request until the first is `Done`* |
| written in place by the entity | unmanaged ⇒ `GetComponentRW` bumps the chunk version ⇒ recorded; the managed in-place trap does not apply |

### 3b. Where it runs — the parallel rules

| ⭐ | |
|---|---|
| `MalfunctionStep` runs INSIDE the per-entity tick (device or brain), before the entity's logic, on its OWN entity | ⭐ writes only its own `Malfunctions` / `MalfunctionControl.Done`; the verdict to `EditOutcomeLog` is a follow-up (`BatchContext.Later`), as `TriggerBehavior` does |
| a brain on a cadence, or paused | ⭐ the request waits for its next tick (sim time is frozen in pause, so nothing expires); a device handles it at once, pause included |
| a brain that is not running (finished, faulted) | ⚠ handles nothing — ⭐ the instructor's tab shows the request Pending, never Applied |
| another entity's `Malfunctions` read in the brain phase (a measure, the station) | ⭐ declared in `BrainReads.cs` — served from the tick-start view |
| a per-type cache (which kinds a type lists) | ⭐ built in the serial pre-pass, never lazily in the phase |
| a domain's `ReactionJudge` | ⭐ preferably a step of the entity's OWN tick when its rules read only the entity (the drone's do — drone design §13.4); a serial system only when a rule needs another entity |
| the hook in `BrainTickSystem` | ⚠ a hot path: one branch per entity that carries `Malfunctions`, 0 B per steady frame |

### 3c. The cluster — brain and muscle on separate nodes *(🔒 user, round 4)*

```mermaid
graph TD
  subgraph BRAIN["brain node — owns the drone's brain group"]
    CTRL["MalfunctionControl"] --> STEP["MalfunctionStep + RemotePilot"]
    STEP --> REG["Malfunctions"]
    STEP --> DL["DroneLink (+ GpsSats, Alerts)"]
    STEP --> AC["AirframeCondition"]
    JUDGE["DroneReactions (in the pilot tick)"] --> RX["MalfunctionReactions"]
  end
  subgraph MUSCLE["muscle node — the drone's motion"]
    ROTOR["RotorcraftModel: applies AirframeCondition, ATTI, wind"]
  end
  subgraph STATION["the station's node (may be another brain node)"]
    ST["DroneStationBehavior · its HUD"]
  end
  subgraph INSTR["instructor / editor node"]
    TAB["the Malfunctions tab · measures · debrief"]
  end
  TAB -->|EditRequests change-request| CTRL
  REG -.->|⛔ never — §26| ROTOR
  AC -->|dtAirframeCondition| ROTOR
  ROTOR -->|dtFlightState — the Airborne flag| STEP
  REG -->|dtMalfunctions topic| TAB
  RX -->|dtMalfunctionReactions topic| TAB
  DL -->|dtDroneLink — NEW, CE-2502| ST
  ST -->|dtRemoteControl — NEW, CE-2502| STEP
```
*What the picture shows that prose hid: three consumers off the brain node need the registry — the muscle (the effect on motion), the instructor (the tab) and the
measures — so it replicates; and the station reaches faults ONLY through `DroneLink`, which has no topic today: without it the drone training works on one node
only.*

| ⭐ decision | why |
|---|---|
| ⭐⭐ `Malfunctions` is in the BRAIN ownership group with a flat wire topic `dtMalfunctions` (eight flat rows, the `dtPartDamage` shape) | the instructor and the measures may sit on any brain node. ⭐⭐ **The muscle NEVER reads it** (backend's marksmanship §26, 🔒 user: the muscle is "dumb"): an entity whose malfunction changes PHYSICS writes a physical condition the muscle applies (the drone: `AirframeCondition`, drone design §13.10). ⭐ It changes only when a row starts or ends ⇒ a few samples per run — ⛔ no per-kind "replicate only if needed" switch (a second mechanism for no measurable saving) |
| ⭐ `MalfunctionReactions` the same way (`dtMalfunctionReactions`) | the measures and the debrief read it |
| `MalfunctionControl` is `BrainLocal`, exactly as `RuleControl` (`AttributeVocabulary.cs:74`) | not replicated: a sender on another node keeps its own counter; the request travels as an `EditRequests` change-request |
| ⭐⭐ `DroneLink` (and `DroneBattery`) get their topic — the drone design's DT-0 | 📌 `HrotOwnershipGroups.cs:135`: *"No descriptor yet"*; the station and its HUD read it |
| ⭐⭐ **proved by a split-node rail**: brain and muscle on separate nodes, the instructor's Start from a third node ⇒ the verdict reaches the sender, the muscle's model sees the motor failure, the station's node sees `Alerts` | in the existing split-authority suite (`SplitAuthoritySpawnTests`), not a new class (T-1) — and the feature scenarios in the nightly cluster run |

⭐ **AS-BUILT (CE-2505, `2026-12-04`)** — `dtMalfunctions` = ordinal **260** (`EntityMalfunctions`: next row id, count, eight flat `DdsMalfunctionRow` rows, field for field the
registry's row), Brain group, on change — through the CE-2502 on-change base (`DroneStateEgressTranslator` / `DroneStateIngressTranslator`; the ingress replaces the copy's registry whole).
📐 Measured: a NON-owner needs no `MalfunctionControl` of its own — its write is refused by the authority gate and travels as the change-request; the owner's verdict and the registry
come back (`SplitAuthoritySpawnTests.CE2505_*`: SimHost asks, CGF applies, the Applied verdict and the row reach SimHost; red-proved by dropping the egress). ⛔ The muscle reads it
NOWHERE — the production readers are the step, the brain tick's declarations, the catalogue, the JSON form and the translators (grep, `2026-12-04`). The cluster tier's verify world
asks and reads outcomes over HTTP (`ClusterVerifyWorld.Malfunction` / `EditOutcome`). ⭐ AS BUILT CE-2510: `MalfunctionReactions` travels as `dtMalfunctionReactions` 262 (eight flat 40 B rows; drone design §13.12).

## 4. Declaring what a type supports — the TKB

```json
"Gen.Malfunctions": {
  "Kinds": [
    { "Kind": "drone.link-loss",     "Duration": [5, 30] },
    { "Kind": "drone.gps-loss",      "Duration": [30, 90] },
    { "Kind": "drone.fast-drain",    "Severity": [2, 4] },
    { "Kind": "drone.motor-failure" },
    { "Kind": "drone.wind-gust",     "Severity": [8, 12], "Duration": [3, 8] }
  ]
}
```
*The drone's kinds carry no `Expected`: the trainee never ends them — his REACTION is judged by the drone's judge (drone design §10.3). A rangefinder's
`{ "Kind": "device.power-loss", "Expected": "Cleared", "WithinSeconds": 30 }` is the case where the trainee's own procedure ends it.*

| rule | |
|---|---|
| ⭐⭐ **only a DEVICE type or a BRAIN-HOSTED type may carry it** — the load refuses it on any other | 🔒 user, round 4: no brain ⇒ nothing deals with it |
| ⭐⭐ **every kind is LISTED** — no `Generic` flag | explicit and per type; a `device.*` kind on a type that is not a device fails at load (review I-7) |
| ⭐ per-type numbers live here (severity, duration, `Expected`, `WithinSeconds`, label) | a scenario may narrow inside them, never widen |
| ⛔ a kind no code implements fails at load | `MalfunctionKinds` is the code registry |
| ⭐ the tab and the editor list a target's kinds FROM here | the Start menu offers exactly what the type has |

## 5. The kinds

| layer | kinds | implemented by |
|---|---|---|
| ⭐ **generic device kinds** — listed per device type | `device.power-loss` · `device.display-fault` · `device.input-fault` · `device.video-loss` | the step + the device framework (the press reader, the HUD scope, the view); `device.power-loss` is CLEARED by the device's own power-cycle |
| **the drone** (brain-hosted) | `drone.link-loss` (⭐ one more input to `RemoteLinks.Of`, beside `DroneJamming`) · `drone.gps-loss` · `drone.fast-drain` · `drone.motor-failure` · `drone.wind-gust` | the drone's own pilot tick (logic kinds) · `DroneBatterySystem` (drain) · `AirframeCondition` applied by the muscle's `RotorcraftModel` (physics) — drone design §13, §13.10 |
| **weapons** — owned by the weapon draft (CE-4644) | `rifle.stoppage` (next) · a gun jam (AC-12) | the weapon's device logic; the AI's drill and natural occurrence (`Source` Natural) are the draft's |
| **later** | `rangefinder.no-return` · `designator.laser-fault` · `vehicle.engine-stall` (vs `MobilityKill`) · `radio.comms-loss` | each device's / brain's own logic |

### 5a. MF-2 — the generic device kinds in the device framework *(`2026-12-04`, CE-2506; measured before building)*

```mermaid
classDiagram
  class DevicePressReader { <<EXISTING, the ONE press reader — 7 device types call it>> Read(w, self, ref DevicePressTracker, Span~int~ moved) }
  class DeviceHuds { <<EXISTING, the ONE HUD visibility rule — 8 device HUD projectors>> IsVisible(view, entity, behavior) }
  class NoSignalHudGizmo { <<EXISTING, the banner precedent>> NO SIGNAL while DeviceInputBinding.NoSignal }
  class DeviceMalfunctions { <<NEW static, 0 B>> FilterPresses(w, self, moved) · HidesHud(w, self) · VideoLost(w, self) }
  class DeviceVideoLossHudGizmo { <<NEW projector, Hud>> black frame + NO VIDEO while device.video-loss (and not power-loss) }
  class MalfunctionCatalog { <<EXISTING CE-2503>> + PowerChannelOf(tkbType) — the POWER button's index, from DeviceDefDto at load }
  class MalfunctionRow { <<EXISTING>> Progress (was Reserved) — the power cycle's presses }
  DevicePressReader ..> DeviceMalfunctions : after the counters, drops presses
  DeviceHuds ..> DeviceMalfunctions : HidesHud ⇒ not visible
  DeviceVideoLossHudGizmo ..> DeviceMalfunctions : VideoLost
  DeviceMalfunctions ..> MalfunctionCatalog : POWER index
  DeviceMalfunctions ..> MalfunctionRow : Progress, End(Cleared)
  DeviceVideoLossHudGizmo ..> NoSignalHudGizmo : the same banner style
```
*What the picture shows that prose hid: every device type already passes through ONE press reader and ONE HUD rule, so the four kinds act in two places and no
device type's own code changes — a new device type gets them by construction.*

| kind | presses (`DevicePressReader`) | HUD (`DeviceHuds`) | how it ends besides time / the instructor |
|---|---|---|---|
| `device.power-loss` | every press DROPPED except the type's POWER button (its index from `DeviceDefDto.Elements` at load) | dark — no primitive | ⭐ the trainee's power cycle: the second POWER press (off, on) ends it **Cleared** (`Progress` counts); a type with no POWER button has no cycle |
| `device.display-fault` | act | dark | — |
| `device.input-fault` | every press DROPPED — ⛔ never queued (the counters are re-based, as on an epoch change) | unchanged | — |
| `device.video-loss` | act | the device's own HUD hidden; a black frame and NO VIDEO (`DeviceVideoLossHudGizmo`, the NO SIGNAL banner's style) | — |

⭐ Precedence: power loss hides everything (no banner); video loss beats a display fault. ⭐ Only real behaviour: a dead device is dark, a lost feed says so — ⛔ no
"exercise" marker (M-6). ⭐ Mockup: [`mockups/malfunctions-device.svg`](mockups/malfunctions-device.svg) (`scripts/gen-malfunctions-device-mockup.py`), panels D1–D4.
⭐ The laser designator (TKB 643, it HAS a POWER button) lists the four kinds too — each kind on two device types (MF-2 ①).
⭐ **AS-BUILT (CE-2506, `2026-12-04`)** — as drawn: `DeviceMalfunctions` (Fdp.Toolkits) is called at the end of `DevicePressReader.Read` and from `DeviceHuds.IsVisible`;
`DeviceVideoLossHudGizmo` (Hrot.AI.Behaviors) draws D1; the NO SIGNAL banner also hides under a power loss. The POWER channel is cached per type at load
(`MalfunctionCatalog.SetPowerChannel` ← `DeviceDefDto.ButtonOf("POWER")`). `MalfunctionRow.Reserved` was RENAMED `Progress` (Roslyn, and the wire twin), carried on
`dtMalfunctions`. Scenarios `mf-power-cycle` (designator) · `mf-device-video-loss` · `mf-input-fault` (rangefinder) PASS.
📐 Correction to §8b (measured): the `view` cue reads a CABIN display's source label (`ScenarioVerification.ViewHolds` → `CabinViews`), not a device's video ⇒
`mf-device-video-loss` judges the HUD instead: `{"on": "hud", "source": "station:1", "text": ["==", "NO VIDEO"]}`. ⛔ SUPERSEDED: the §8b row's `view` cue.

## 6. How a malfunction ends

```mermaid
stateDiagram-v2
  [*] --> Active : a Start the entity accepted
  Active --> Isolated : the entity's procedure contains it
  Active --> Ended : its duration ran out (Passed)
  Isolated --> Ended : its duration ran out (Passed)
  Active --> Ended : the entity's logic — Healed / Cleared
  Active --> Ended : the instructor's End (Repaired — always honoured)
  Isolated --> Ended : the instructor's End (Repaired)
  Ended --> [*]
```
*What the picture shows that prose hid: a refusal is NOT a state — it never makes a row; it is the request's verdict in `EditOutcomeLog`.*

| outcome | who decides |
|---|---|
| **Passed** | the step (the drawn duration) |
| **Healed · Cleared · Isolated** | ⭐ the entity's OWN logic — its drill, its recovery; it keeps the drill state in its own memory and counts `Mistakes` |
| **Repaired** | the instructor's End — always honoured |

| ⭐ how it is SCORED — two kinds of standard | |
|---|---|
| **the trainee ENDS it** (`Expected` Cleared / Isolated) | met = the row reached `Expected` within `WithinSeconds`; `Mistakes` shown |
| **the trainee REACTS to it** (`Expected` 0, a domain judge exists) | met = the judge's `MalfunctionReactions` row (`Met`, `ReactedAt`); the drone's rules are drone design §10.3 |
| neither | shown on the debrief card, not scored |

## 7. Decisions

| # | decision | why |
|---|---|---|
| M-1 | ⭐⭐ the registry `Malfunctions` lives ON the entity and only the entity writes it (its step and its logic, in its own tick) | 🔒 user; the parallel rule |
| M-2 | ⭐⭐ **a request is an `EditRequests` command — `MalfunctionCommands`, the `RuleCommands` twin**, into the one-slot `MalfunctionControl`; the verdict in `EditOutcomeLog` | review B1/B2: one existing path, routed to the owner, a recorded answer; the Seq survives ownership moves and checkpoints |
| M-3 | ⭐⭐ **the step rides the device tick and the brain tick**; only entities with a device or a running brain carry malfunctions | 🔒 user, round 4 |
| M-4 | ⭐ the entity decides every request except the instructor's End; ⭐ only the entity's procedure ISOLATES (the instructor has End only) | review I-9 |
| M-5 | ⭐⭐ support is declared in the TKB `Gen.Malfunctions`, every kind listed; a scenario only narrows | review I-7 |
| M-6 | a kind is a NAME hashed to a stable id; registration idempotent; a TKB kind no code implements fails at load | |
| M-7 | not `PartDamage` / `MobilityKill` — no health, no kill | |
| M-8 | ⭐⭐ **what happened (`Malfunctions`) and how the trainee reacted (`MalfunctionReactions`, a domain's serial judge) are separate** | review B3: for most kinds the trainee reacts, he does not end it |
| M-9 | ⭐⭐ `Malfunctions` and `MalfunctionReactions` replicate (brain group, flat topics); `DroneLink` gets its topic; a split-node rail proves it | 🔒 user: "make sure that the system works in multi-node cluster with brain and muscle nodes separated" |

## 8. Slices

| slice | builds | rails | feature scenarios — `checks.json` expect rows |
|---|---|---|---|
| **MF-1** | `Gen.Malfunctions` + translator (the load refuses a type without device / brain) · `MalfunctionKinds` · `MalfunctionCommands` · `MalfunctionControl` · `Malfunctions` · the step in both ticks · the verbs · `BrainReads` declaration · the `dtMalfunctions` topic | Seq / Done once and in order; a refused kind ⇒ `EditOutcomeLog` Refused; full ⇒ Refused; ownership move keeps Seq; ⭐ the split-node rail (§3c); 0 B per steady frame; the parallel checks on | `mf-refused-kind` · `mf-passes` · `mf-instructor-repair` |
| **MF-2** | the `device.*` kinds in the device framework; the power-cycle clears `device.power-loss` | two device types per kind | `mf-power-cycle` · `mf-device-video-loss` |
| **MF-3** | the drone kinds — ⭐ designed in drone design §13 (`DroneMalfunctions` in the pilot's tick, fast drain in `DroneBatterySystem`, motor / gust in `RotorcraftModel` on the muscle) | drone design §13.8 | drone design §13.8 |
| **MF-4** | ⭐ designed in drone design §13 — `MalfunctionReactions` + topic · `MalfunctionReaction` · `MalfunctionCards` | each standard met / missed, both kinds of standard | the drone's `dt-reaction-*` · `mf-power-cycle` scored |
| **MF-5** | the instructor's **Malfunctions** tab in Details — a `DetailsViewDescriptor` (`Requires` `Malfunctions`, `Availability` by run state), sends through `MalfunctionCommands`, shows each request's verdict — ⭐ mockup: [`mockups/malfunctions-instructor.svg`](mockups/malfunctions-instructor.svg) (`scripts/gen-malfunctions-mockup.py`) | `Source Instructor` recorded; only the type's kinds offered; a Refused verdict shown | `mf-instructor-start` |
| **next** | `rifle.stoppage` — with the weapon draft | the drill | `mf-rifle-stoppage-drill` |

⭐ **AS BUILT in the threaded editor (ui, `2026-12-26`, tutorial T41, CE-6659 / CE-6660)** — the tab reads a type's kinds from its TKB record when the shown world's catalog has none (the catalog is filled in the sim world only), and `EditRequests.Write` on the UI's copy routes through `Edits.Submit` to the sim thread. ⛔ SUPERSEDED: the tab's Start / End wrote the presentation world.

⭐ **AS-BUILT MF-5 (CE-2507, `2026-12-04`)** — `MalfunctionsDetailsView` (`Hrot.Editor.AiShared/Shell`, registered in `EditorSubsystem` beside the air arena's; rank 32, `Requires` `Malfunctions`, every mode): live = the Start row, Active (End per row) / Ended tables, the Requests strip of what THIS window sent (`EditOutcomeLog`; a refusal on red) · replay = the tables, read-only · edit = *"Start / End need a live run"*. Icons `tab/malfunctions` + one per kind (`malfunction/<name after the dot>`) in the one icon map. ⚠ **Deviations from the mockup, argued:** ① the Start controls are FORM ROWS (Kind · Severity · For + until ended · Expected + Start), label-first like every Details form (`FormGrid`), not one line; ② the kind's icon sits BESIDE its combo (an ImGui combo draws text only); ③ the Ended table's *met (the judge)* column is not drawn until `MalfunctionReactions` exists (CE-2510); ④ the D5 pool (M4) is the drone training's — the tab shows the edit note only. Rails `MalfunctionsDetailsViewTests` (frames rendered under xvfb and read against the mockup, R-4146).

### 8a. MF-1's plumbing — the `RuleControl` registration points, measured `2026-12-04`

⭐ A new attribute-path request touches FIVE places, each with a `RuleControl` line to mirror — ⛔ missing one is a silent no-op (the request never applies):

| # | where | the `RuleControl` precedent |
|---|---|---|
| 1 | `AttributeIds` — one id per field (`Malfunction.Op`, `.Kind`, `.RowId`, `.Severity`, `.Duration`, `.Expected`, `.Within`, `.Source`, `.Seq`) | `AttributeIds.cs:145-151` |
| 2 | `AttributeCompilerFactory` — a value path per field | `AttributeCompilerFactory.cs:119-127` |
| 3 | `AttributeReaders` — a reader per field | `AttributeReaders.cs:192` |
| 4 | `AttributeVocabulary` — the names, `BrainLocal: true` | `AttributeVocabulary.cs:74` |
| 5 | an attribute installer (the handler on `Seq`) | `RuleControlAttributeInstaller.cs:17` |

⭐ The first rail of MF-1 is the forwarding rail: a request written on node A lands in `MalfunctionControl` on the owner node B, every field equal — 📌 the silent-default rule (CLAUDE.md).

### 8b. The feature scenarios — what each proves, and its `checks.json` expect rows *(R-4277: up front)*

⭐ The verifier reads `Malfunctions` from the entity dump; ⭐ MF-1 makes the dump print a row's `Kind` as its NAME (`drone.gps-loss`), so a check names the kind. ⭐ The `[*]` path form exists (R-8320: `elements` / `where`).
⚠ **Two grammar extensions, built in MF-1** (the rule: a cue the grammar cannot say ⇒ extend it): `do: {"malfunction": {"who", "op": "start" | "end", "kind", "severity"?, "for"?, "row"?}}` — the debug API's request (the instructor's path) · the `request` cue — `{"on": "request", "who", "is": "Applied" | "Refused", "reason"?: [op, text]}` over `EditOutcomeLog`.

| scenario | what happens · how to judge it | expect rows |
|---|---|---|
| `mf-passes` | a trigger starts `device.video-loss` on a rangefinder for 10 s; nothing ends it | `{"name": "active", "on": "field", "who": "Rangefinder", "path": "Malfunctions.Rows.*.State", "op": "==", "value": "Active", "where": {"Kind": ["==", "device.video-loss"]}, "before": 12}` · `{"name": "passed", "on": "field", "who": "Rangefinder", "path": "Malfunctions.Rows.*.EndedBy", "op": "==", "value": "Passed", "atEnd": true}` |
| `mf-refused-kind` | the API asks the rangefinder for `drone.gps-loss` | `{"name": "refused", "on": "request", "who": "Rangefinder", "is": "Refused", "reason": ["contains", "not in this type"]}` · `{"name": "no row", "never": {"on": "field", "who": "Rangefinder", "path": "Malfunctions.Count", "op": ">", "value": 0}}` |
| `mf-instructor-repair` | a trigger starts `device.power-loss` with no duration; the instructor (do `malfunction end`) ends it at 20 s | `{"name": "still dead", "on": "field", "who": "Rangefinder", "path": "Malfunctions.Rows.*.State", "op": "==", "value": "Active", "after": 15, "before": 19}` · `{"name": "repaired", "on": "field", "who": "Rangefinder", "path": "Malfunctions.Rows.*.EndedBy", "op": "==", "value": "Repaired", "after": 20, "before": 22}` · `{"name": "source", "on": "request", "who": "Rangefinder", "is": "Applied"}` |
| `mf-power-cycle` (MF-2) | power lost; the scripted trainee presses POWER off, then on | `{"name": "cleared", "on": "field", "who": "Rangefinder", "path": "Malfunctions.Rows.*.EndedBy", "op": "==", "value": "Cleared", "before": 40}` · `{"name": "dark while lost", "never": {"on": "hud", "source": "Rangefinder", "count": [">", 0]}, "after": "lost", "before": "cleared"}` |
| `mf-device-video-loss` (MF-2) | video lost on the viewed device | `{"name": "no video", "on": "view", "station": 1, "source": ["contains", "NO VIDEO"], "after": "lost"}` |
| `mf-instructor-start` (MF-5) | the tab's Start (the same debug-API request) on the rangefinder | `{"name": "applied", "on": "request", "who": "Rangefinder", "is": "Applied"}` · `{"name": "instructor", "on": "field", "who": "Rangefinder", "path": "Malfunctions.Rows.*.Source", "op": "==", "value": "Instructor"}` |

⭐ Every scenario also runs in the nightly CLUSTER tier (brain and muscle separated) — the same rows.
⭐ **AS-BUILT (CE-2504, `2026-12-04`)** — the spellings above are the built grammar ([DESIGN_Scenario_Regression](../../DESIGN_Scenario_Regression.md) §3 rows `do` *malfunction* and cue `request`):
`do: {"malfunction": {who, op, kind, severity?, for?, within?, expected?, row?}}` calls `POST /entities/{id}/malfunction` (Source **Instructor**); the `request` cue reads the
LATEST outcome of the requests those rows sent (`is` may be a list; `reason: [op, text]`). ⭐ The dump writes a row's `Kind` as its NAME (`MalfunctionKindJsonConverter`) and the
rows as an ARRAY (`MalfunctionRowArrayJsonConverter` — ⚠ a bare `[InlineArray]` serialises as `{}`, so without it no check could read a row). The rangefinder (TKB 640)
lists the four generic device kinds, registered by the device layer (`MalfunctionKinds.DeviceKinds`; their EFFECTS are MF-2). Scenarios in `scenarios/tests/`, generated by
`scripts/gen-malfunction-scenarios.py`; `mf-passes` starts by a TRIGGER (the `Malfunction` verb), the other two by the instructor's row. ⛔ SUPERSEDED: *"the exact cue spellings are proposals"*.

### 8d. Tracked items *(`2026-12-04`)*

| item | slice | needs |
|---|---|---|
| `CE-2503` | MF-1a — registry, request path, TKB, step (one world) | — |
| `CE-2504` | MF-1b — the grammar (`do malfunction`, the `request` cue) + `mf-passes`, `mf-refused-kind`, `mf-instructor-repair` | 2503 |
| `CE-2505` | MF-1c — `dtMalfunctions` + the split proof | 2503, the ordinal-256 proof (2502) |
| `CE-2506` | MF-2 — the `device.*` kinds | 2503, 2504 |
| `CE-2507` | MF-5 — the instructor tab | 2503, 2504 |
| `CE-2502` | DT-0b — the station ↔ drone topics + `FlightState.Airborne` on the wire (a defect of the built drone) | — |
| `CE-2508` | DT-0a — ATTI + wind | — |
| `CE-2509` | MF-3 — the drone kinds | 2505, 2508, 2502 |
| `CE-2510` | MF-4 — the judge, the measure, the cards | 2509 |

⭐ Each row carries its numbered SUCCESS conditions, its feature scenarios with their expect rows, and the common gates (tracker). ⭐ An item is DONE when its scenarios pass (`scripts/scenario-regression.sh`), not when its rails are green.

### 8c. Dependencies and lanes

| slice | needs first | lane |
|---|---|---|
| MF-1, MF-2, MF-5 | nothing outside this design | ⭐ behaviors (behaviour infra, devices) — the editor tab is UI-lane ground: a cross-lane edit, said in the commit |
| MF-3 | the drone design's DT-0: ATTI + wind in `RotorcraftModel` · the `RemoteControl` / `DroneLink` / `DroneBattery` topics (drone §13.5: the station and its drone fail across two brain nodes TODAY) | motion + cluster wiring — cross-lane |
| MF-4 | MF-3 (the drone's judge needs the drone kinds) | behaviors + the training measures |

## 9. The independent review, folded *(round 4, `2026-12-04`)*

| finding | where it went |
|---|---|
| B1 the request path duplicated `RuleCommands` / `EditRequests` | M-2, §3 |
| B2 the inbox's Seq reset on an ownership move or a checkpoint | §3a (the `RuleControl` Seq rule) |
| B3 the score had no reaction data | M-8, §6, `MalfunctionReactions`; drone design §10.3 |
| I-4 not every entity passes a tick | 🔒 user: only brains and devices carry it — M-3, §3b |
| I-5 replication is hand-written; `DroneLink` has no topic | §3c, M-9 |
| I-6 parallel read declarations | §3b |
| I-7 `device.*` reach / `Generic` | §4, §5 |
| I-8 the weapon draft, jamming, `MobilityKill` | related-designs, §1, §5 |
| I-9 who isolates | M-4, §6 |
| I-10 a full registry | §3a |
| minor — the mockup's standards and tab names, the UI precedent, `Refused` in two places, the Entity-buffer claim (now stale, CE-467-A), hot-reload registration, names off-process | the mockup; §3a; removed |
