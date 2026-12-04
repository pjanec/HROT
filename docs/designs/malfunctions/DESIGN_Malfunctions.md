<!--STATUS
state: LIVE
updated: 2026-12-04 (round 3: the ENTITY owns its malfunctions and decides every request — an inbox + ack; a generic default step; support declared in the TKB, Gen.Malfunctions) · 2026-12-04 (round 2: how a malfunction ends) · 2026-12-04 (round 1)
build-state: DESIGN — round 3, for the user's review (MF-5's mockup drawn: mockups/malfunctions-instructor.svg; §3a the unmanaged layout)
current-answer: the whole file (rounds 1–2 are superseded; they are in git: c05ec79a2c, 53d6d42c48)
stale-below: nothing
known-rot: none — ⚠ rounds 1–2 had a separate MalfunctionSystem as the one writer and the entity only REPORTING; superseded by M-1 / M-3 (the entity writes)
related-designs:
  - ../training/DESIGN_Drone_Operator_Training.md — the FIRST domain (drone kinds), the training use (variant draw, reaction scoring, debrief)
  - ../devices/DESIGN_Simulated_Devices.md — OWNS the device entity, its tick (the default step rides it), its press reader, HUD scope and view (the device.* kinds act there), DeviceDefDto
  - ../../DESIGN_Scenario_Rules.md — OWNS triggers and verbs; Malfunction / EndMalfunction are verbs; the instructor fires triggers from the Rules window
  - ../hit-location/DESIGN_Body_Parts_And_Hit_Location.md — OWNS PartDamage (damage from hits); a malfunction is the no-damage system fault beside it
  - ../training/DESIGN_Trainee_Training_And_Assessment.md — OWNS assessment; MalfunctionReaction is one measure in it
-->
# DESIGN — malfunctions on any device or entity *(round 3, `2026-12-04`)*

🔒 User, `2026-12-04`:
- *"The malfunctions can be applied to basically any device. So it would be good to design them in a more generic manner."*
- *"Not all malfunctions come from outside, some can be healed, some can be deactivated by proper procedure done by the trainee. Some needs to be deactivated from the instructor."*
- *"The device which knows that the malfunction is active will on its own decide that the malfunction was healed … It's all inside the device logic."*
- *"We might need a generic registry of what malfunctions are currently active per device — like the malfunction component on device entity. And the device logic decides about the requests for activation or deactivation."*
- *"Also think how to declare what kind of malfunctions are supported by what device. Maybe we can use the TKB records for that."*
- *"Open questions accepted with your lines"*: the generic `device.*` kinds are in the first build; the rifle stoppage is the second domain after the drone.

## 1. INVENTORY *(measured `2026-12-04`)*

⭐ Graph (416 196 nodes) — `search_graph` `.*(Fault|Failure|Malfunction|Degrad|Stoppage|Jam|Inop|Broken|Defect|Outage).*` (`Class`, `Interface`): only `BehaviorFault*`
(behaviour-runtime faults), the BTree failure nodes and `ActionFailure` — ⛔ **no equipment fault type**. `.*(Instructor|Inject).*`: `InstructorEnd` /
`InstructorEndControl` (the Rules window), the training web service's instructor, `ReportInjection` (squad reports — unrelated). `.*(Device|Remote|Flight).*Dto`:
`DeviceDefDto`, `DeviceElementDto`, `FlightParamsDto`, `RemoteLinkDto`. Plus grep. Coverage cannot be checked (no `check_index_coverage` in the CLI).

| seam | as it is | where |
|---|---|---|
| a command and its acknowledgement between entities | the station's `RemoteControl.Seq` moves on every press; the drone echoes the one it acted on (`DroneLink.AckSeq`) | `RemoteControl.cs`, `RemotePilotBehavior.cs:137` |
| the device tick | `DeviceTickSystem : BrainTickSystem` — every device, every frame, the brain group's authority gate; per-device hooks | `DeviceTickSystem.cs`, `BrainTickSystem.cs:144-147` |
| a type's facts as data | a TKB DESCRIPTOR: `[TkbDescriptor("Gen.RemoteLink")] record RemoteLinkDto`; a translator creates components on entities whose type has it; the builder attaches it | `RemoteLinkDto.cs`, `Flight.cs:79-103`, `NedTkbBuilder.cs:504` |
| a device type's lists as data | `DeviceDefDto`: `Elements`, `Messages`, `Sensors`, `Magnifications` | `Tkb/Domain/DeviceDefDto.cs` |
| a stable id from a name | `BehaviorHash.FromName` | `BehaviorHash.cs:38` |
| a request reaching another node | the interaction transport (the lights / hatch requests) | `VehicleRequests.cs`, `InteractionTransport.cs` |
| damage per part | `PartDamage` — one writer, the hit path; costs health; a catastrophic aircraft zone kills | `HealthApplicationSystem.cs:130-146` |
| every device's HUD | one visibility rule + a HUD scope; one generic banner projector rides every scope (`NO SIGNAL`) | `DeviceHuds.cs`, `NoSignalHudGizmo.cs` |

## 2. The proven solution

| | |
|---|---|
| **the problem class** | inject equipment failures for training — started by a scenario or an instructor, ended by time, by recovery, by the trainee's procedure or by the instructor |
| **how simulators do it** | ONE failure list keyed by a system id; each simulated system knows its own failures and behaves accordingly; each aircraft / vehicle TYPE declares which failures it has; the instructor station shows that list per vehicle |
| **adopted** | the system-id key · the type declares its failures (here: the TKB) · the system that fails owns how it fails |
| **adapted** | a request reaches the entity as a COMMAND WITH A SEQUENCE NUMBER, and the entity acknowledges it — the engine's own station ↔ drone pattern — because the entity's logic runs in the parallel phase |
| **rejected** | a per-domain component (`DroneFaults` …) — N components for one concept · a central system writing the entity's state (rounds 1–2) — a second owner of state the entity knows best |

## 3. The model

```mermaid
classDiagram
  class MalfunctionsDto { <<NEW TKB descriptor Gen.Malfunctions, on ANY type>> Kinds · Generic (default true for a device) }
  class MalfunctionSupportDto { <<NEW>> Kind (name) · Severity [min, max] · Duration [min, max] · Standard (the expected exit) · WithinSeconds · Label }
  class MalfunctionKinds { <<NEW code registry>> Register(name, layer, icon) — the kinds some code IMPLEMENTS }
  class MalfunctionRequests { <<NEW unmanaged, on the entity>> Rows[4]: Seq · Op (Start / End / Isolate) · Kind · Severity · Duration · Source }
  class Malfunctions { <<NEW unmanaged, replicated brain group, recorded, NoScenario>> AckSeq · Rows[8]: Kind · State · Severity · StartedAt · EndsAt · EndedBy · EndedAt · Source · Mistakes · Refused }
  class MalfunctionIntake { <<NEW serial, Simulation, before the ticks, gated on authority>> event → the target's MalfunctionRequests (next Seq) }
  class MalfunctionEvent { <<NEW event>> Target · Op · Kind · RowId (0 = by kind) · Severity · Duration · Expected · Source (Trigger / Instructor / Api) · IsRemote }
  class MalfunctionStep { <<NEW, the generic default step>> Begin(world, self) : the requests newer than AckSeq · expiry · device.* kinds }
  class EntityLogic { <<a device's / drone's own behaviour>> its own kinds · Heal / Clear / Isolate · may refuse }
  class MalfunctionTkbTranslator { <<NEW>> creates Malfunctions + MalfunctionRequests on an entity whose type has Gen.Malfunctions }
  class MalfunctionVerb { <<NEW trigger verbs>> Malfunction · EndMalfunction }
  class EntityMalfunctionsSection { <<NEW editor Details section>> the rows · Start (the type's kinds) · End · Isolate }
  class MalfunctionReaction { <<NEW measure>> Value = rows ended by their standard ÷ rows started }
  class MalfunctionCards { <<NEW shared debrief part>> }
  MalfunctionsDto "1" *-- "*" MalfunctionSupportDto
  MalfunctionSupportDto ..> MalfunctionKinds : names an implemented kind
  MalfunctionTkbTranslator ..> MalfunctionsDto
  MalfunctionTkbTranslator --> Malfunctions : created with the entity
  MalfunctionTkbTranslator --> MalfunctionRequests : created with the entity
  MalfunctionVerb ..> MalfunctionEvent
  EntityMalfunctionsSection ..> MalfunctionEvent
  MalfunctionIntake ..> MalfunctionEvent : consumes
  MalfunctionIntake --> MalfunctionRequests : the one writer
  MalfunctionStep ..> MalfunctionRequests : reads (own entity)
  MalfunctionStep --> Malfunctions : writes (own entity)
  EntityLogic --> Malfunctions : writes (own entity)
  MalfunctionStep ..> MalfunctionsDto : accept or refuse
  MalfunctionReaction ..> Malfunctions
  MalfunctionCards ..> Malfunctions
```
*What the picture shows that prose hid: two components with ONE writer each — the inbox (`MalfunctionRequests`) is written only by the intake, the registry
(`Malfunctions`) only by the ENTITY ITSELF (its default step and its own logic, the same entity in the same tick). The TKB says what a type supports; code says
what a kind does.*

```mermaid
graph TD
  TKB["TKB: Gen.Malfunctions on a type"] -->|at creation| TR["MalfunctionTkbTranslator: the two components"]
  CGF["CgfLogicPack — every brain host"] -->|registers, serial, before the ticks| IN["MalfunctionIntake (NEW)"]
  CGF --> BT["BrainTick — drones, vehicles, men"]
  CGF --> DT["DeviceTick — every device"]
  TRIG["a trigger's Malfunction verb"] --> EV["MalfunctionEvent"]
  INSTR["instructor: Details section · Rules window · API"] --> EV
  EV -->|same node / the interaction transport| IN
  IN --> INBOX["MalfunctionRequests on the target"]
  BT -->|per entity, before its logic| STEP["MalfunctionStep (the default step)"]
  DT -->|per device, before its logic| STEP
  STEP --> REG["Malfunctions on the entity"]
  BT --> LOGIC["the entity's own logic"]
  DT --> LOGIC
  LOGIC --> REG
  REPLAY["replay — the simulation group disabled"] -.->|nothing re-fires; Malfunctions plays back| IN
  classDef dead stroke:#E65555,stroke-dasharray:4 3
  class REPLAY dead
```
*What the picture shows that prose hid: the default step rides the SAME per-entity tick every brain and every device already passes through, so an entity whose
logic never mentions malfunctions still takes requests, expires them and gets the `device.*` kinds — by construction, not by remembering to call something.*

```mermaid
sequenceDiagram
  participant Q as trigger / instructor / API
  participant I as MalfunctionIntake (serial, owner node)
  participant S as MalfunctionStep (the entity's tick)
  participant L as the entity's own logic
  participant M as MalfunctionReaction
  Q->>I: MalfunctionEvent {target, Start, drone.gps-loss, severity, 40 s}
  I->>I: the target's MalfunctionRequests: Seq 7
  S->>S: Seq 7 > AckSeq 6 ⇒ the type supports drone.gps-loss? (Gen.Malfunctions)
  S->>S: yes ⇒ a row Active (StartedAt, EndsAt) · AckSeq 7  — no ⇒ a row Refused · AckSeq 7
  loop each live frame
    L->>L: Active(self, drone.gps-loss) ⇒ ATTI forced, drifts
    L->>L: GPS reacquired? ⇒ Heal(self, drone.gps-loss) — its own row
  end
  S->>S: or: now ≥ EndsAt ⇒ Ended, Passed
  Q->>I: (the instructor) {target, End}
  S->>S: an instructor End ⇒ Ended, Repaired — always honoured
  M->>M: the row ended by its Standard within WithinSeconds?
```
*What the picture shows that prose hid: a request is handled ONE frame after it is made, by the entity, in its own tick — and every outcome (accepted, refused,
passed, healed, cleared, isolated, repaired) lands in the entity's own registry, where the score, the debrief and the station read it.*

### 3a. The layout — unmanaged, fixed size *(🔒 user, `2026-12-04`: "that component is desired to be unmanaged")*

```mermaid
classDiagram
  class Malfunctions { <<unmanaged · recorded · replicated brain group · NoScenario · 392 B>> uint AckSeq · ushort NextRowId · byte Count · byte Reserved · MalfunctionRowArray Rows }
  class MalfunctionRowArray { <<InlineArray 8>> MalfunctionRow }
  class MalfunctionRow { <<48 B>> int Kind · uint RequestSeq · ushort RowId · byte State · byte EndedBy · byte Source · byte Expected · byte Mistakes · byte Reserved · float Severity · float WithinSeconds · double StartedAt · double EndsAt · double EndedAt }
  class MalfunctionRequests { <<unmanaged · NodeLocal + Transient · 116 B>> uint NextSeq · MalfunctionRequestArray Rows }
  class MalfunctionRequestArray { <<InlineArray 4>> MalfunctionRequest }
  class MalfunctionRequest { <<28 B>> uint Seq · int Kind · ushort RowId · byte Op · byte Source · byte Expected · 3 B reserved · float Severity · float DurationSeconds · float WithinSeconds }
  Malfunctions *-- MalfunctionRowArray
  MalfunctionRowArray "1" *-- "8" MalfunctionRow
  MalfunctionRequests *-- MalfunctionRequestArray
  MalfunctionRequestArray "1" *-- "4" MalfunctionRequest
  MalfunctionRequest ..> MalfunctionRow : handled when Seq > AckSeq ⇒ a row (RequestSeq = Seq)
```
*What the picture shows that prose hid: both components are flat value types of a fixed size — no `string`, no array, no class, no `Entity` — so the recorder
copies them as bytes and replay restores them without allocating. A malfunction is a 48-byte row, at most eight per entity.*

**The row, field by field** *(ordered so nothing pads: 4-byte fields, then bytes to 16, floats to 24, doubles at 24 / 32 / 40)*

| offset | field | type | meaning |
|---|---|---|---|
| 0 | `Kind` | `int` | ⭐ **the kind's identity** — `BehaviorHash.FromName("drone.gps-loss")` (FNV-1a-32 over the name; 0 = an empty row) |
| 4 | `RequestSeq` | `uint` | the request that made the row — ties the row to its `MalfunctionEvent` in the record |
| 8 | `RowId` | `ushort` | ⭐ **the row's identity on this entity** — from `NextRowId`, never reused in a run; the instructor ends *this* row, not "a GPS loss" |
| 10 | `State` | `byte` | 0 None · 1 Active · 2 Isolated · 3 Ended · 4 Refused |
| 11 | `EndedBy` | `byte` | 0 — · 1 Passed · 2 Healed · 3 Cleared · 4 Repaired *(Isolated is a State, §6)* |
| 12 | `Source` | `byte` | 1 Trigger · 2 Instructor · 3 Api — who started it |
| 13 | `Expected` | `byte` | the exit that is the standard for THIS row (the kind's, or the scenario's for this instance) — an `EndedBy` value |
| 14 | `Mistakes` | `byte` | what the entity's own logic reported (a wrong step in its drill) |
| 15 | — | `byte` | reserved |
| 16 | `Severity` | `float` | 0…1, or the kind's unit (a wind gust's m/s) — the kind says which |
| 20 | `WithinSeconds` | `float` | the standard's time limit for this row (0 = none) |
| 24 | `StartedAt` | `double` | sim seconds (the `SimInstant` representation, `SimTime.cs`) |
| 32 | `EndsAt` | `double` | the drawn duration's end; 0 = until something ends it |
| 40 | `EndedAt` | `double` | 0 while active |

| ⭐ identification — three keys, each with one job | |
|---|---|
| ⭐⭐ **the KIND: a stable 32-bit hash of its NAME** | 📌 the `BehaviorHash.FromName` precedent (FNV-1a-32, 0 = none, golden-value rail). The name (`drone.gps-loss`) is what TKB, scenarios, triggers and the API write; the int is what is stored. ⭐ `MalfunctionKinds.Register(name, …)` throws on a hash collision, so a collision is a startup failure, never a silent mix-up |
| ⭐⭐ **the ROW: (entity, `RowId`)** | the instructor's End / Isolate name a `RowId`; a trigger's `EndMalfunction` names a kind (`RowId` 0 ⇒ the newest Active row of that kind) |
| ⭐ **the REQUEST: `Seq`** | per entity, rising; the entity handles `Seq > AckSeq` and sets `AckSeq` — the `RemoteControl.Seq` ↔ `DroneLink.AckSeq` handshake (`RemotePilotBehavior.cs:137`) |

| ⭐ the choices, measured against precedents | |
|---|---|
| `[InlineArray(8)]` of a row struct | 📌 `RuleLeaves` (replicated as `dtRuleLeaves`, `AllDescriptors.cs:179`) and `TargetMechanism`'s `ExposureTimes` |
| ⛔ no `Entity` in a row | the auto-serializer throws on a fixed buffer of `Entity`; a row needs none — the owner is the entity carrying the component |
| `double` sim times | 📌 `TargetMechanism.UpSince` / `Origin`; `SimInstant` wraps a `double` |
| eight rows | slice 1 draws one or two per run; a full registry evicts the oldest Ended / Refused row, and a ninth ACTIVE one is Refused (recorded on the request's `MalfunctionEvent` reply, never silently dropped) |
| `MalfunctionRequests` is `NodeLocal` + `Transient` | it lives only between the intake and the entity's next tick on the owner node; what HAPPENED is in `Malfunctions`, which is recorded. Four slots: more than four requests to one entity in one frame wait in the intake for the next frame |
| written in place by its owner | ⭐ unmanaged ⇒ `GetComponentRW` on the entity's own tick bumps the chunk version, so every change is recorded — ⛔ the managed-component in-place trap (CLAUDE.md "NEW COMPONENTS") does not apply |

## 4. Declaring what a type supports — the TKB

```json
"Gen.Malfunctions": {
  "Generic": true,
  "Kinds": [
    { "Kind": "drone.link-loss",     "Duration": [5, 30],  "Standard": "Passed",  "WithinSeconds": 15 },
    { "Kind": "drone.gps-loss",      "Duration": [30, 90], "Standard": "Healed",  "WithinSeconds": 60 },
    { "Kind": "drone.fast-drain",    "Severity": [2, 4],   "Standard": "Cleared", "WithinSeconds": 20 },
    { "Kind": "drone.motor-failure", "Standard": "Repaired", "WithinSeconds": 10 },
    { "Kind": "drone.wind-gust",     "Severity": [8, 12],  "Duration": [3, 8], "Standard": "Passed", "WithinSeconds": 5 }
  ]
}
```

| rule | |
|---|---|
| ⭐⭐ **any type may carry it** — a device type (beside its `Gen.Device`), a drone (beside `Gen.Flight` / `Gen.RemoteLink`), a vehicle, a radio | the `RemoteLinkDto` pattern: a descriptor of its own, not a field of one domain's descriptor |
| ⭐⭐ **`Generic: true` (the default on a device type) adds the `device.*` kinds** without listing them | every device gets power / display / input / video faults; a type opts out with `false` |
| ⭐ **a kind's per-type numbers live here** (severity, duration ranges, the expected exit, the time standard, a label) | the same kind tuned per type (a cheap drone's link drops longer) |
| ⭐ **a scenario may narrow, never widen** — its `Malfunction` verb may set a severity or duration inside the type's range, and the expected exit | a scenario cannot ask for a kind the type does not declare |
| ⛔ **a kind the TKB names but no code implements** is a load-time error (`MalfunctionKinds` is the code registry) | a typo is loud |
| ⭐ **the editor and the instructor list a target's kinds FROM the TKB** | the Start menu offers exactly what the type supports |

## 5. The kinds — two layers

| layer | kinds | implemented by |
|---|---|---|
| ⭐ **generic — every device** (`Generic: true`) | `device.power-loss` · `device.display-fault` · `device.input-fault` · `device.video-loss` | the default step + the device framework (the press reader ignores input, the HUD scope draws the dead / frozen display, the view shows NO VIDEO); `device.power-loss` is CLEARED by the device's own power-cycle (off, on) |
| **domain — the drone** | `drone.link-loss` · `drone.gps-loss` · `drone.fast-drain` · `drone.motor-failure` · `drone.wind-gust` | the drone's own logic (drone design §10) |
| **domain — later** | `rifle.stoppage` (next) · `rangefinder.no-return` · `designator.laser-fault` · `vehicle.engine-stall` · `radio.comms-loss` | each device's / entity's own logic |

## 6. How a malfunction ends

```mermaid
stateDiagram-v2
  [*] --> Active : a Start the entity accepted
  [*] --> Refused : a Start for a kind its type does not support
  Active --> Isolated : the entity's logic contains it
  Active --> Ended : its duration ran out (Passed — the default step)
  Active --> Ended : the entity's logic — Healed / Cleared
  Active --> Ended : the instructor's End (Repaired — always honoured)
  Isolated --> Ended : the instructor's End (Repaired)
  Refused --> [*]
  Ended --> [*]
```
*What the picture shows that prose hid: every outcome is a recorded state of the entity's own row — including a refusal, so a scenario that asks a rifle for GPS
loss shows up in the run, never as a silent no-op.*

| exit | who decides |
|---|---|
| **Passed** | the default step (its drawn duration) |
| **Healed · Cleared · Isolated** | ⭐ the entity's OWN logic — its own drill (the rifle's stoppage drill, the power-cycle), its own recovery (the GPS reacquires); it keeps its drill state in its own memory and records `Mistakes` if it counts them |
| **Repaired** | the instructor's End — ⭐ always honoured: the instructor keeps control of the exercise |

## 7. Decisions

| # | decision | why |
|---|---|---|
| M-1 | ⭐⭐ **the registry `Malfunctions` lives ON the entity and is written only BY the entity** — its default step and its own logic, in its own tick | 🔒 the user's direction; the entity knows its state best; the parallel rule (write your own entity) |
| M-2 | ⭐⭐ **requests reach the entity through an INBOX with a sequence number** (`MalfunctionRequests`, one writer: the serial intake); the entity handles those newer than its `AckSeq` | the engine's own command + acknowledgement (`RemoteControl.Seq` ↔ `DroneLink.AckSeq`); a shared event stream cannot be read in a reliable order in the parallel phase |
| M-3 | ⭐⭐ **a generic DEFAULT STEP runs in the shared per-entity tick before the entity's logic**: accept / refuse by the TKB, expire by duration, the `device.*` kinds | every entity behaves correctly by construction; no device re-implements timers |
| M-4 | ⭐ **the entity decides every request except an instructor's End**, which is always honoured | the entity owns its state; the instructor owns the exercise |
| M-5 | ⭐⭐ **support is declared in the TKB: `Gen.Malfunctions` on any type**; `Generic` adds the `device.*` kinds; per-type numbers live there; a scenario only narrows | the `RemoteLinkDto` pattern; the type is the authority on what it has |
| M-6 | **a kind is a NAME hashed to a stable id; code registers the kinds it implements; the TKB naming an unimplemented kind fails at load** | code = what a kind does, TKB = who has it |
| M-7 | **not `PartDamage`** — a malfunction costs no health and kills nothing | the two concepts differ (§1) |
| M-8 | the training side: the variant draws which and when at load; `MalfunctionReaction` reads each row's exit against its `Standard` and `WithinSeconds`; the debriefs share `MalfunctionCards` | one training mechanism for every equipment domain |

## 8. Slices

| slice | builds | rails | feature scenarios — `checks.json` expect rows |
|---|---|---|---|
| **MF-1** | `Gen.Malfunctions` + the translator · `MalfunctionKinds` · `MalfunctionEvent` + transport kind · `MalfunctionIntake` · the two components · the default step (accept / refuse / expire, the instructor's End) · the verbs · cluster wiring | a request crosses nodes; Seq / Ack: each request handled once, in order; a refused kind recorded; an unimplemented TKB kind fails the load; a steady frame allocates nothing; the parallel checks on | `mf-refused-kind` · `mf-passes` · `mf-instructor-repair` |
| **MF-2** | the `device.*` kinds in the device framework; `device.power-loss` cleared by the device's own power-cycle | two device types for each kind | `mf-power-cycle` (the rangefinder goes dead; POWER off–on clears it) · `mf-device-video-loss` |
| **MF-3** | the drone kinds in the drone's own logic (drone design DT-1) | drone design §9.5 | drone design §9.5 |
| **MF-4** | `MalfunctionReaction`, `MalfunctionCards` | each standard met / missed | the drone's `dt-reaction-*` |
| **MF-5** | the instructor's **Malfunctions** tab in Details (a `DetailsViewDescriptor` view, the `MinefieldDetailsView` precedent; the TKB's kinds for this target · Start · End · Isolate; read only in replay; the D5 pool while editing) — ⭐ mockup: [`mockups/malfunctions-instructor.svg`](mockups/malfunctions-instructor.svg) (M1–M4, `scripts/gen-malfunctions-mockup.py`) | `Source Instructor` recorded; only the type's kinds offered | `mf-instructor-start` |
| **next** | `rifle.stoppage` and its drill in the rifle device's logic | the drill | `mf-rifle-stoppage-drill` |
