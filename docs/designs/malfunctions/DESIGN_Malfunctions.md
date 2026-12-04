<!--STATUS
state: LIVE
updated: 2026-12-04 (round 2: §7 how a malfunction ends; MalfunctionRequestEvent → MalfunctionEvent with Op / EndedBy / Source) · 2026-12-04 (round 1)
build-state: DESIGN — round 2: how a malfunction ENDS (§7, the user's direction: the entity's own logic decides, one event reports); the graph re-check done (§1)
current-answer: §3 the model · §4 the two layers of kinds · §5 decisions · ⭐ §7 how a malfunction ends (its slices extend §6)
stale-below: nothing
known-rot: none
related-designs:
  - ../training/DESIGN_Drone_Operator_Training.md — the FIRST domain (link, GPS, drain, motor, gust), the training use (variant draw, reaction scoring, debrief)
  - ../devices/DESIGN_Simulated_Devices.md — OWNS the device entity, its tick, press reader and HUD scope, where the generic kinds act
  - ../../DESIGN_Scenario_Rules.md — OWNS triggers and verbs; a malfunction is fired by a trigger's Malfunction verb or an instructor's Fire
  - ../hit-location/DESIGN_Body_Parts_And_Hit_Location.md — OWNS PartDamage (damage from hits); a malfunction is the no-damage system fault beside it
  - ../training/DESIGN_Trainee_Training_And_Assessment.md — OWNS assessment; MalfunctionReaction is one measure in it
-->
# DESIGN — malfunctions on any entity *(round 1, `2026-12-04`)*

🔒 User, `2026-12-04`: *"Are the malfunctions something that can be generalized also to other devices so that the component is not named droneFaults but is
more generic. The malfunctions can be applied to basically any device. So it would be good to design them in a more generic manner."*

## 1. INVENTORY *(measured `2026-12-04`)*

⭐ **Graph-confirmed `2026-12-04`** (416 196 nodes): `search_graph` `.*(Fault|Failure|Malfunction|Degrad|Stoppage|Jam|Inop|Broken|Defect|Outage).*` (`Class`, `Interface`)
→ only `BehaviorFault*` (behaviour-runtime faults), the BTree failure nodes and `ActionFailure` (the rest match "De**fault**") — ⛔ no equipment fault type;
`.*(Instructor|Inject).*` → `InstructorEnd` / `InstructorEndControl` (the Rules window), the training web service's instructor, `ReportInjection` (squad reports —
unrelated). Plus grep. Coverage cannot be checked (no `check_index_coverage` in the CLI).

| need | as it is | where |
|---|---|---|
| a fault / malfunction state on any entity | ⛔ none found — the `*Fault*` types are behaviour-runtime faults (`BehaviorFault*`), not equipment | grep `(struct\|class\|enum) \w*(Fault\|Failure\|Malfunction\|Degrad\|Stoppage\|Jam\|Inop)\w*` |
| a weapon stoppage | ⛔ none found | grep `Stoppage\|Misfire\|WeaponJam` |
| damage per part | `PartDamage` — one writer, the hit path; costs health; a catastrophic aircraft zone kills | `HealthApplicationSystem.cs:130-146` |
| capability loss | `ActorCapabilities.CanMove` cleared by death, ground damage, an out-of-fight driver | `CombatLife.cs:54-61`, `GroundDamageSystem.cs:145`, `EmbarkedStateSystem.cs:238` |
| the device tick | `DeviceTickSystem : BrainTickSystem` — every device, every frame, the brain group's authority gate | `DeviceTickSystem.cs` |
| every device's input | ONE press reader | `DeviceControl.cs:49-53` (`DevicePressReader.Read`) |
| every device's HUD | ONE visibility rule + a HUD scope; ONE generic banner projector already rides every device's scope (`NO SIGNAL`) | `DeviceHuds.cs`, `NoSignalHudGizmo.cs` |
| the devices | binoculars · rangefinder · designator · driver controls · drone station · fire control unit · rifle | `Hrot.AI.Behaviors/Devices/*` |
| a stable id from a name | `BehaviorHash.FromName` (process-stable, 0 = none) | `BehaviorHash.cs:38` |
| a request reaching the owner | the lights / hatch pattern: an event → the owner's system → the replicated component; the interaction transport across nodes | `VehicleRequests.cs`, `InteractionTransport.cs` |

## 2. The proven solution

| | |
|---|---|
| **the problem class** | inject equipment failures into a simulator, for training |
| **how simulators do it** | ONE failure system keyed by a **system id** (a flight simulator's failure list: engine, pitot, GPS, radio …), armed per exercise by time / position / random, fired by the instructor or the scenario; each simulated system checks "am I failed?" and behaves accordingly; the failure list is the same for every aircraft, each aircraft offers the subset it has |
| **adopted** | the system-id key, one failure list per entity, the per-system check, the per-type subset |
| **adapted** | the id is a NAME hashed to a stable id (the engine's own `BehaviorHash` pattern), so a domain adds kinds without touching a central enum |
| **rejected** | a per-domain fault component (`DroneFaults`, `RifleFaults` …) — N components, N wires, N judges for one concept (the shared-and-unified rule) |

## 3. The model

```mermaid
classDiagram
  class Malfunctions { <<NEW unmanaged, replicated brain group, recorded, NoScenario, on ANY entity>> Rows[8]: Kind · Severity · StartedAt · EndsAt · ReactedAt · Met · Source }
  class MalfunctionKind { <<NEW, a stable id>> FromName("drone.link-loss") }
  class MalfunctionCatalogue { <<NEW registry>> Register(kind) · For(entity) — the kinds this entity offers }
  class MalfunctionKindDef { <<NEW record>> Name · AppliesTo(world, entity) · default severity / duration · Reaction rule · Label · Icon }
  class MalfunctionEvent { <<NEW event>> Target · Kind · Severity · Duration · Source (trigger / instructor / API) · IsRemote }
  class MalfunctionSystem { <<NEW serial, Simulation, before the brain and device ticks, gated on authority>> apply · end · judge }
  class MalfunctionVerb { <<NEW trigger verb>> Malfunction target kind severity duration }
  class MalfunctionReaction { <<NEW measure>> Value = faults met ÷ faults fired }
  class Malfunctions_Active { <<NEW static reader>> Active(world, self, kind) · Severity(world, self, kind) }
  class DeviceGenericEffects { <<grows: the device framework>> power · display · input · video }
  class DomainEffects { <<grows: each domain's own logic>> drone · rangefinder · designator · rifle · vehicle · radio }
  class MalfunctionCards { <<NEW shared debrief part>> one card per fired row }
  class InteractionTransport { <<existing, grows>> + kind MalfunctionRequest }
  class TriggerBehavior { <<existing>> }
  MalfunctionCatalogue "1" o-- "*" MalfunctionKindDef
  MalfunctionKindDef --> MalfunctionKind
  Malfunctions --> MalfunctionKind
  TriggerBehavior ..> MalfunctionVerb : do
  MalfunctionVerb ..> MalfunctionEvent : follow-up
  InteractionTransport ..> MalfunctionEvent : to the owner
  MalfunctionSystem ..> MalfunctionEvent : consumes
  MalfunctionSystem ..> MalfunctionCatalogue : AppliesTo · Reaction
  MalfunctionSystem --> Malfunctions : the one writer
  Malfunctions_Active ..> Malfunctions
  DeviceGenericEffects ..> Malfunctions_Active : self
  DomainEffects ..> Malfunctions_Active : self
  MalfunctionReaction ..> Malfunctions
  MalfunctionCards ..> Malfunctions
```
*What the picture shows that prose hid: ONE component, ONE writer, ONE request, ONE judge and ONE measure for every entity; a new kind is a `MalfunctionKindDef`
plus the `Active` check in the code that owns the behaviour it breaks — nothing else grows.*

```mermaid
graph TD
  CGF["CgfLogicPack — every brain host"] -->|registers, serial, before the ticks| SYS["MalfunctionSystem (NEW)"]
  CGF --> BRAIN["BrainTick — drones, vehicles, men"]
  CGF --> DEV["DeviceTick — every device"]
  TRIG["a trigger's Malfunction verb"] -->|follow-up| REQ["MalfunctionEvent"]
  INSTR["the instructor's Fire / the debug API"] --> REQ
  REQ -->|same node / the interaction transport| SYS
  SYS --> COMP["Malfunctions on the target"]
  DEV -->|generic layer| GEN["press reader · HUD scope · device view"]
  DEV -->|domain layer| DOM["each device's own logic"]
  BRAIN -->|domain layer| DOM2["the drone pilot · a vehicle · a radio"]
  REPLAY["replay — the simulation group disabled"] -.->|nothing re-fires; Malfunctions plays back| SYS
  classDef dead stroke:#E65555,stroke-dasharray:4 3
  class REPLAY dead
```
*What the picture shows that prose hid: the system sits where EVERY host that ticks brains and devices already passes (the CGF pack), so no host can lack it;
and the generic layer lives in the device framework every device passes through — a device that never mentions malfunctions still honours the generic kinds.*

```mermaid
sequenceDiagram
  participant T as trigger / instructor
  participant S as MalfunctionSystem (owner node)
  participant C as MalfunctionCatalogue
  participant E as the entity's logic (device / drone / vehicle)
  participant J as MalfunctionReaction
  T->>S: MalfunctionEvent {target, kind, severity, duration}
  S->>C: AppliesTo(target, kind)?
  C-->>S: yes ⇒ a free row: kind, severity, StartedAt, EndsAt — no ⇒ refused, logged
  loop each live frame
    E->>E: Malfunctions.Active(self, kind) ⇒ behave as broken
    S->>C: the kind's Reaction(target, row)
    S->>S: met ⇒ ReactedAt, Met · now ≥ EndsAt ⇒ the row ends
  end
  J->>J: Value = met ÷ fired (any subject's entities)
```
*What the picture shows that prose hid: a request for a kind the target does not offer is REFUSED at the owner (a rifle cannot lose GPS), so a scenario error is
loud, never a silent no-op.*

## 4. The kinds — two layers

| layer | kind (name) | applies to | the effect, and WHERE it is implemented | the standard reaction (default) |
|---|---|---|---|---|
| ⭐ **generic — the device framework, every device** | `device.power-loss` | any device | the press reader ignores presses; the HUD scope draws a dead display; the device's own logic sees `Active` and does nothing | report it / switch to a back-up |
| | `device.display-fault` | any device with a HUD | the HUD scope blanks or freezes the picture (the `NO SIGNAL` projector's pattern) | — |
| | `device.input-fault` | any device | one channel (severity = which) reads stuck or dead in the press reader | — |
| | `device.video-loss` | a device with a `DeviceView` | the view shows NO VIDEO | — |
| **domain — the drone** (slice 1) | `drone.link-loss` · `drone.gps-loss` · `drone.fast-drain` · `drone.motor-failure` · `drone.wind-gust` | a remotely piloted drone | `RemoteLinks.Of`, `RemotePilotBehavior`, `DroneBatterySystem`, `RotorcraftModel` (drone design §10) | drone design §10.3 |
| **domain — later** | `rangefinder.no-return` | a rangefinder | `RangefinderBehavior` returns no range | re-lase / report |
| | `designator.laser-fault` | a designator | `DesignatorBehavior` emits no spot | report, hand over |
| | `rifle.stoppage` | a rifle device | the rifle does not fire until the drill (the device's own presses) clears it | the immediate-action drill within N s |
| | `vehicle.engine-stall` | a vehicle | the drive model; `CanMove` cleared by its owner (a derived consequence, never a second writer) | restart, or dismount |
| | `radio.comms-loss` | a radio | the comms path drops this node's messages | switch net / report |

⚠ `drone.wind-gust` is an environmental disturbance, not equipment — it rides the same pipe because the training use is identical (an event to react to); named
in the `drone.` space so it never claims to be a generic weather tool.

## 5. Decisions

| # | decision | why |
|---|---|---|
| M-1 | ⭐⭐ **ONE component `Malfunctions` on any entity** (unmanaged, 8 rows, replicated in the brain group, recorded, `NoScenario`), **ONE writer `MalfunctionSystem`** (serial, before the brain and device ticks, gated on authority), ONE request event, ONE trigger verb, ONE measure | the shared-and-unified rule; one wire descriptor for every domain |
| M-2 | ⭐⭐ **a kind is a NAME hashed to a stable id** (`BehaviorHash.FromName`, `drone.link-loss`); its definition is REGISTERED by the domain that implements it (`MalfunctionCatalogue.Register`): applies-to, defaults, the reaction rule, label and icon | a domain adds kinds without a central enum; the recorded id survives a build |
| M-3 | ⭐⭐ **two layers**: the device framework implements the `device.*` kinds ONCE (press reader, HUD scope, device view) for every device; a domain implements its own kinds in the code that owns the behaviour, by `Malfunctions.Active(self, kind)` on its OWN entity | every device gets power / display / input / video faults for free; no second writer of anything |
| M-4 | **a request for a kind the target does not offer is REFUSED and logged** | a scenario error is loud |
| M-5 | **a consequence that another state owns is DERIVED by that owner** (an engine stall clearing `CanMove` is done by the capability owner reading `Malfunctions`) | never a second writer (the parallel rule and ruling 9) |
| M-6 | **not `PartDamage`**: a malfunction costs no health and kills nothing; `PartDamage` stays the hit path's record | the two concepts differ (§1); a later design may let a part's damage RAISE a malfunction — one direction, one owner each |
| M-7 | the training side is unchanged and generic: the variant draws WHICH and WHEN at load (drone design DR-2); the reaction is judged by the kind's rule; the debrief shows the shared **`MalfunctionCards`** — the drone debrief uses them first, the marksmanship debrief can show a rifle stoppage with the same part | one training mechanism for every equipment domain |

## 6. Slices

| slice | builds | rails | feature scenarios — `checks.json` expect rows |
|---|---|---|---|
| **MF-1** | the graph re-check (§1) · `Malfunctions`, `MalfunctionKind`, the catalogue, the request event + transport kind, `MalfunctionSystem` apply / end / refuse, the `Malfunction` verb, cluster wiring | a request crosses nodes; a refused kind is logged; one variant = one draw; a steady frame allocates nothing; the parallel checks on | `mf-refused-kind` (a rifle asked for GPS loss: refused, logged) |
| **MF-2** | the generic `device.*` kinds in the press reader, the HUD scope and the device view | each generic kind on two different devices | `mf-device-power-loss` (the rangefinder goes dead and comes back) · `mf-device-video-loss` (the drone station's picture) |
| **MF-3** | the drone kinds — the drone design's DT-1 | drone design §9.5 | drone design §9.5 |
| **MF-4** | the reaction judge, `MalfunctionReaction`, `MalfunctionCards` | each rule met / missed | the drone's `dt-reaction-*` |
| later | `rangefinder.*`, `designator.*`, `rifle.stoppage`, `vehicle.engine-stall`, `radio.comms-loss` | per kind | per kind |

## 7. How a malfunction ENDS *(round 2 — 🔒 user, `2026-12-04`)*

> 🔒 *"Please think also about how a device can deactivate or solve the malfunction by some resolution sequence done by the training. As not all malfunctions
> come from outside, some can be healed, some can be deactivated by proper procedure done by the trainee. Some needs to be deactivated from the instructor. We
> need to support all this."* — then: *"I think the device which knows that the malfunction is active will on its own decide that the malfunction was healed. So
> there is no need for second press reader or something. It's all inside the device logic. No special handling. We just need an event or some way how to tell the
> system that the malfunction was deactivated."*

⭐ Decided the same day: MF-2 (the generic `device.*` kinds) is in the first build; the rifle stoppage is the second equipment domain after the drone.

### 7.1 Who decides an end

| exit | who decides | how |
|---|---|---|
| **Passed** — its duration ran out | `MalfunctionSystem` (generic) | `EndsAt` from the drawn duration; no device code |
| **Healed** — it recovered by itself | ⭐ **the entity's own logic** | e.g. the drone's GPS reacquires — the logic that simulates GPS knows when |
| **Cleared** — the trainee's procedure fixed it | ⭐ **the entity's own logic** | the device already reads the trainee's presses; it knows its own drill (the rifle's stoppage drill, a power-cycle) and when it is done |
| **Isolated** — the procedure contained it (the function stays lost) | ⭐ **the entity's own logic** | e.g. a failed channel switched off |
| **Repaired** — the instructor ended it | the instructor | the entity's Details section · a trigger fired from the Rules window · the debug API |

⭐ **The rule: the entity's logic decides; it only REPORTS.** ⛔ No procedure data, no second input reader, no matcher — the procedure is the device's own logic,
like everything else it does.

### 7.2 The states

```mermaid
stateDiagram-v2
  [*] --> Active : Start (a trigger · the instructor · the API)
  Active --> Isolated : the entity reports Isolated
  Active --> Ended : its duration ran out (Passed)
  Active --> Ended : the entity reports Healed
  Active --> Ended : the entity reports Cleared
  Active --> Ended : the instructor ends it (Repaired)
  Isolated --> Ended : the instructor ends it (Repaired)
  Ended --> [*]
```
*What the picture shows that prose hid: every end goes through the SAME event and is RECORDED with its exit (`EndedBy`) — the score and the debrief read how it
ended; `Isolated` is the one in-between state.*

### 7.3 The one event, both directions

```mermaid
classDiagram
  class MalfunctionEvent { <<the request, grown>> Target · Kind · Op: Start / End / Isolate · EndedBy: Passed / Healed / Cleared / Repaired · Source: Trigger / Instructor / Api / Self · Severity · Duration · Mistakes }
  class Malfunctions { <<grows>> Rows: + State (Active / Isolated / Ended) · EndedBy · EndedAt · Source · Mistakes }
  class MalfunctionSystem { <<the one writer>> applies every MalfunctionEvent · ends Passed rows }
  class EntityLogic { <<a device's / drone's own logic>> reads Malfunctions.Active(self) · runs its own drill · reports }
  class MalfunctionReport { <<NEW static helper>> Healed(world, self, kind) · Cleared(…, mistakes) · Isolated(…) — a follow-up publishing MalfunctionEvent }
  class EntityMalfunctionsSection { <<NEW editor Details section>> the rows · Start · End · Isolate }
  class MalfunctionVerb { <<grows>> Malfunction · EndMalfunction }
  EntityLogic ..> Malfunctions : reads its own rows
  EntityLogic ..> MalfunctionReport : decides, reports
  MalfunctionReport ..> MalfunctionEvent : Source Self (a follow-up)
  EntityMalfunctionsSection ..> MalfunctionEvent : Source Instructor
  MalfunctionVerb ..> MalfunctionEvent : Source Trigger
  MalfunctionSystem ..> MalfunctionEvent : consumes
  MalfunctionSystem --> Malfunctions : the one writer
```
*What the picture shows that prose hid: starting and ending are ONE event with an `Op`; the entity's logic only READS its rows and REPORTS — so `Malfunctions`
keeps one writer even though the entity itself decides the end.*

| ⭐ why a report and not a direct write | |
|---|---|
| the entity's logic runs in the PARALLEL brain / device phase | a report is a follow-up (`BatchContext.Later`), played serially; `MalfunctionSystem` applies it at the next frame's start — ⛔ one writer, no race |
| the instructor and triggers end rows too | the same event from every source ⇒ one path, one record |
| the latency | one frame — invisible at the scale of a drill |

### 7.4 The sequence — a rifle stoppage cleared by the drill

```mermaid
sequenceDiagram
  participant T as trigger (the variant drew it)
  participant S as MalfunctionSystem (owner node)
  participant R as the rifle device's logic
  T->>S: MalfunctionEvent {rifle, rifle.stoppage, Start}
  S->>S: a row Active
  loop each live frame
    R->>R: Active(self, rifle.stoppage) ⇒ the trigger press does not fire
    R->>R: its own drill state advances on the trainee's presses
  end
  R->>S: MalfunctionReport.Cleared(rifle.stoppage, mistakes 0) — a follow-up
  S->>S: the row Ended · EndedBy Cleared · the time recorded
  R->>R: not active ⇒ the rifle fires again
```

### 7.5 Scoring and the debrief

| | |
|---|---|
| ⭐ `MalfunctionReaction` | per row: did it end by the EXPECTED exit (the kind's standard, or the scenario's for this instance — e.g. `Cleared`, not `Repaired`), within its time, with how many mistakes the entity reported |
| ⭐ `MalfunctionCards` | per row: what, when, how it ended, the time, the mistakes, a replay link |
| ⚠ no exercise tells | the device shows only its real behaviour (the rifle does not fire; the display stays dark) |

### 7.6 Decisions *(round 2)*

| # | decision | why |
|---|---|---|
| M-8 | ⭐⭐ **five exits, recorded** — `Passed` · `Healed` · `Cleared` · `Isolated` (a state) · `Repaired`; a kind declares the exit that is its standard, a scenario may set it per instance | the user's cases + containment; scoring reads the exit |
| M-9 | ⭐⭐ **the entity's OWN logic decides Healed / Cleared / Isolated** and reports it; it keeps its drill state in its own memory | 🔒 user: "it's all inside the device logic. No special handling" |
| M-10 | ⭐⭐ **ONE event `MalfunctionEvent` (`Op` Start / End / Isolate, `EndedBy`, `Source`) for every source**; the entity reports through a follow-up helper; `MalfunctionSystem` stays the one writer | one path; the parallel rule |
| M-11 | the instructor's three doors (the Details section, a trigger from the Rules window, the API) send the same event with `Source Instructor` | as for starting |

### 7.7 Slices *(round 2 additions)*

| slice | adds | rails | feature scenarios |
|---|---|---|---|
| **MF-1** | + the states, `EndedBy`, `Op`, `Source`, the `MalfunctionReport` helper, `EndMalfunction`; `Passed` | each exit recorded; a report from the parallel phase lands next frame; a steady frame allocates nothing | `mf-passes` |
| **MF-2** | + the device framework honours `device.power-loss` and reports `Cleared` when the device is switched off and on (its own POWER logic) | power-cycle clears it on two device types | `mf-power-cycle` (the rangefinder goes dead; POWER off–on clears it) |
| **MF-5** *(new)* | the instructor's **Active malfunctions** section (Start · End · Isolate) — ⭐ **its mockup first** (R-4143) | `Source Instructor` recorded; a kind the entity does not offer is not listed | `mf-instructor-repair` (a motor failure only the instructor ends) |
| **later** | `rifle.stoppage`, its drill inside the rifle device's logic (the second domain) | the drill | `mf-rifle-stoppage-drill` |
