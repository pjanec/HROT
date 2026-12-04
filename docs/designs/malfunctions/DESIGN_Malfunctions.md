<!--STATUS
state: LIVE
updated: 2026-12-04
build-state: DESIGN — round 1: the generic model, for the user's review; the drone kinds are the first domain (DESIGN_Drone_Operator_Training.md §9–§10)
current-answer: §3 the model · §4 the two layers of kinds · §5 decisions · §6 slices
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

⚠ **The code graph had no indexed project this round** (`list_projects` → 0; a full `index_repository` is running). Everything below is **grep and file reads —
unconfirmed by the graph**; DT-0's first step re-runs `search_graph` `.*(Fault|Failure|Malfunction|Degrad|Stoppage|Jam|Inop).*` and `.*Device.*` (`label=Class`)
before anything is built. Coverage cannot be checked (no `check_index_coverage` in the CLI).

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
  class MalfunctionRequestEvent { <<NEW event>> Target · Kind · Severity · Duration · Source (trigger / instructor / API) · IsRemote }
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
  MalfunctionVerb ..> MalfunctionRequestEvent : follow-up
  InteractionTransport ..> MalfunctionRequestEvent : to the owner
  MalfunctionSystem ..> MalfunctionRequestEvent : consumes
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
  TRIG["a trigger's Malfunction verb"] -->|follow-up| REQ["MalfunctionRequestEvent"]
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
  T->>S: MalfunctionRequestEvent {target, kind, severity, duration}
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
