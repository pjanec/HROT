<!--STATUS
state: LIVE
build-state: DESIGN — not built (user, `2026-11-29`)
updated: 2026-11-29 (first draft — CHECK-IN: an outside system says "trainee X with replicas R… is at station S"; stations and replicas as registered data; spawning the trainee with his weapon and his rifle device bound to the physical replica; how evaluation learns who the trainee is, for scenarios and episodes, one or many)
current-answer: the whole document
stale-below: nothing
known-rot: none
known-conflict: none
related-designs:
  - DESIGN_Trainee_Training_And_Assessment.md — OWNS training management (sessions, attempts, the station flow); THIS document adds the CHECK-IN that starts a station's session and the equipment it brings
  - DESIGN_Training_Data_And_Rules.md — OWNS the files and the ITrainingService; §4 gains stations.json and replicas.json, §12 gains the check-in calls, §10 / §15 / §16 say how the trainee is bound to a scenario or an episode
  - DESIGN_Marksmanship_Training.md — OWNS lanes and courses (§8, §13); a station is assigned to a lane here
  - ../devices/DESIGN_Simulated_Devices.md — OWNS the rifle device (§3.13g SD-S7), DeviceEquip (§3.10b), the per-station IO binding (§3.13e): the replica's adapter attaches to the trainee's device through it
  - ../../DESIGN_Player_Join.md — OWNS role spawning, spawn areas and KITS (S2, S3) the trainee's spawn reuses
-->

# DESIGN — training STATIONS, weapon REPLICAS and CHECK-IN: who stands where, holding what

> 🔒 **User, `2026-11-29`:** *"When we are starting the episode or even loading a scenario, how do we tell the evaluation system what trainee is associated with
> the scenario or the episode? … maybe even multiple trainees … Do we have some AI debug REST API for that? Is the trainee a parameter of the command for starting
> episode or loading a scenario? Also another question: how do we associate a rifle device with a trainee? … He goes to the training place and he takes one of the
> trainee weapons, basically the replicas, which are represented by rifle devices in our system. Each replica is identified, it has its unique ID. It's necessary
> for identifying the tracker … we need to associate the trainee with a concrete device at runtime before the episode starts or before the scenario is loaded …
> different types of weapon replicas representing different weapons, like a rifle, like a pistol or a grenade launcher, or … RPG launcher. All these need to have
> their own rifle device configuration … I think it should come from outside, from some special device … some external system that tells the simulation, here is
> the trainee with this ID and having this kind of weapon, and he came to this trainee station which is associated with some lane, and he's there ready to play.
> Please spawn and create whatever entities and devices and associations you need."*

## 1. What exists — measured `2026-11-29`

**INVENTORY:**
- `search_graph .*(Replica|Tracker|Hardware|Serial|Calibrat|PanelIoBinding|AdapterRegistry|DeviceAdapter).*` (Class) found no replica, tracker or hardware registry: the hits are serializers, trackers of other kinds, and `DevicePressTracker`.
- `DevicePanelIo.cs:32-60` (`DevicePanelIoBinding.Attach(device, adapter)`: *"the PRIMARY adapter (an attached replica / tracker / test adapter, else the station's virtual panel)"*, station-local).
- `DeviceEquip` (devices §3.10b: `Equip(world, host, type)` creates a device in a man's kit at run time).
- Player Join S2 / S3 (roles spawned at spawn areas and possessed; KIT variants per role).
- The debug API routes found: `/entities/spawn`, `/entities/{id}/possess`, `/session/seat`, `/deploy`. ⛔ No check-in, no episode start, no equip route.
- grep `replica registry|replica id|hardware id|tracker serial|check-in` over `docs/` + `.dev/`: no design of replica identity or of a check-in.
- Coverage could not be checked.

| the design rests on | code — how it IS | design |
|---|---|---|
| a physical replica becomes a device's input by ATTACHING its adapter to that device on the station (`DevicePanelIoBinding.Attach`) | ✅ built (SD-S5v) | ✅ devices D-131 / D-141 |
| a device can be CREATED in a man's kit at run time | ✅ `DeviceEquip.Equip` (SD-S5e) | ✅ devices §3.10b |
| a man is SPAWNED for a role at a spawn area and possessed, with a KIT variant | ✅ Player Join S2, S3 | ✅ D-10, D-11, S3 kits |
| ⛔ a replica has no identity in the system; nothing maps a replica to a device type, a weapon or a tracker | ⛔ none | ⛔ searched, none |
| ⛔ nothing tells a station "this trainee is here" except its own log-in screen | ⛔ none | training T1 only |
| the proven solution: a range or simulator centre runs a CHECK-IN (an armoury or kiosk hands out the weapon, scans the soldier's ID and the weapon's tag, and assigns a firing point), and the simulator receives a "shooter X with weapon W at point P" message. We ADOPT it, because it is the user's own description and it keeps the identity step outside the simulator | — | ⭐ range practice |

## 2. The model

```mermaid
classDiagram
  direction LR
  class StationDef { <<training/stations.json>> StationId · Node · Host scenario · Lane «@Lane3» · Tracker hub · Lane calibration (tracker space → lane frame) }
  class ReplicaDef { <<training/equipment/replicas.json>> ReplicaId «the tag on the replica» · Kind (rifle · pistol · grenade launcher · RPG) · DeviceType «its rifle-device TKB type» · Kit «the avatar's kit variant» · Tracker «the tracker's id» · Calibration (tracker → muzzle, sight height) · Driver }
  class DeviceTypePerWeapon { <<TKB, devices SD-S7>> one rifle-device type per weapon kind: elements, MODE positions, the mount it fires }
  class CheckIn { <<the one command>> Station · Trainee (military id or badge) · Replicas[] · Source · Mode (self-training · instructor-led) }
  class ICheckInSource { <<interface, on the station>> }
  class ExternalCheckIn { HTTP from an armoury / kiosk / the instructor's IOS — via the training service }
  class ScreenCheckIn { the T1 screen: PIN + pick the replica from the station's rack }
  class ScriptedCheckIn { checks.json / the AI agent's debug API }
  class StationRoster { <<the station's live state>> the checked-in trainee(s) · their resolved replicas · ready }
  class TraineeOutfitter { <<the station flow's step>> spawn the role with the replica's KIT · Equip the replica's device type · Attach the replica adapter · TraineeOf }
  ICheckInSource <|.. ExternalCheckIn
  ICheckInSource <|.. ScreenCheckIn
  ICheckInSource <|.. ScriptedCheckIn
  ICheckInSource --> CheckIn
  CheckIn --> StationRoster
  StationRoster ..> ReplicaDef
  StationRoster ..> StationDef
  TraineeOutfitter ..> StationRoster
  ReplicaDef --> DeviceTypePerWeapon
```

*What the picture shows that prose hid: a check-in is ONE command whatever brings it (an armoury system, the station's own log-in screen, a test), just as a
device input is one event whatever adapter sends it. The equipment is DATA: a replica's tag resolves to its weapon kind, its device type, the avatar's kit and
its tracker, so a new kind of replica is a registry row and a TKB device type, not code.*

```mermaid
sequenceDiagram
  participant X as armoury / kiosk / IOS (or the T1 screen, or a test)
  participant Sv as TrainingService
  participant F as station flow (station S)
  participant W as the world
  participant IO as DevicePanelIoBinding (station S)
  X->>Sv: CheckIn {station S, trainee CZ-104-88213, replicas [R-0417], source "armoury"}
  Sv->>Sv: trainee known and active · replica known and free · the source allowed → a SESSION for him at S
  F->>Sv: WaitCheckInAsync(S) — the flow's pending call (long poll)
  Sv-->>F: CheckedIn {session, trainee, replicas resolved: R-0417 = rifle, DeviceType 650, Kit "AR", Tracker T-12, calibration}
  Note over F: the station shows "Pvt. Adam Král · rifle R-0417 · Lane 3 — ready"
  F->>W: (when a run needs him) spawn the Trainee role at the lane with Kit "AR", possess
  F->>W: DeviceEquip.Equip(him, 650) — the rifle device in his hand station
  F->>IO: Attach(device, ReplicaRifleAdapter(tracker T-12, calibration, lane calibration))
  F->>W: TraineeOf {attemptId, trainee} on his man · (an episode: StartEpisode with him as its trainee)
```

*What the picture shows that prose hid: the identity and the equipment arrive BEFORE any world needs them; the station holds them as its roster. The world
learns about the trainee only when a run spawns him, and at that moment the three bindings are made together: the body, the device in his hand, and the
physical replica feeding that device.*

## 3. The data

```jsonc
// training/stations.json — the site's stations (seeded for dev, edited by an admin later)
{ "schemaVersion": 1, "stations": [
  { "id": "lane-3-pc", "node": "lane-3-pc", "host": "ranges/flat-range", "lane": "@Lane3",
    "trackerHub": { "driver": "vive-lighthouse", "endpoint": "localhost:7000" },
    "laneCalibration": { "origin": [0.0, 0.0, 0.0], "headingDeg": 0.0 } } ] }       // tracker space → the lane's firing point

// training/equipment/replicas.json — every physical replica, by the tag on it
{ "schemaVersion": 1, "replicas": [
  { "id": "R-0417", "kind": "rifle",           "deviceType": 650, "kit": "AR",  "tracker": "T-12",
    "calibration": { "trackerToMuzzle": [0.42, 0.0, -0.03], "sightHeightM": 0.065 }, "driver": "replica-usb-hid", "active": true },
  { "id": "P-0021", "kind": "pistol",          "deviceType": 651, "kit": "PST", "tracker": "T-31", "calibration": { … }, "driver": "replica-usb-hid", "active": true },
  { "id": "G-0003", "kind": "grenadeLauncher", "deviceType": 652, "kit": "GL",  "tracker": "T-40", "calibration": { … }, "driver": "replica-usb-hid", "active": true },
  { "id": "A-0001", "kind": "rpg",             "deviceType": 653, "kit": "RPG", "tracker": "T-41", "calibration": { … }, "driver": "replica-usb-hid", "active": true } ] }

// the check-in command (from the armoury, the kiosk, the IOS, the T1 screen or a test)
{ "station": "lane-3-pc", "trainee": { "militaryId": "CZ-104-88213" }, "replicas": ["R-0417"],
  "mode": "selfTraining",                       // "selfTraining" | "instructorLed"
  "source": "armoury-kiosk-1" }                 // a REGISTERED source (its own credential); the T1 screen's source is the trainee's PIN
```

## 4. Answers to the questions

| question | answer |
|---|---|
| **how does the evaluation know which trainee a run is for?** | ⭐ through his BODY: the flow spawns his avatar and stamps it `TraineeOf {attemptId, trainee}`. A **scenario** evaluates him through its `MemberEvaluation` (members: trainees), which inserts his evaluation at that body (data-and-rules §10); an **episode** gets him as its `trainee` argument when it starts (marksmanship §13 T-114). The attempt record names the trainee from the station's session |
| **is the trainee a parameter of loading a scenario?** | ⭐ **no**: a world load is trainee-agnostic (several trainees, late joiners, instructor-led sessions all join a loaded world). The trainee enters at SPAWN, as above. ⛔ Putting him in the load would make a group run, a reconnect, or a second trainee joining later impossible to express |
| **is the trainee a parameter of starting an episode?** | ⭐ **yes**: an episode is a run FOR someone, so `StartEpisode {course, host lane, trainees[], attemptIds[]}` names the trainee body (or bodies) its objectives are about. A group episode lists several |
| **several trainees?** | ⭐ each is checked in at his own station (or several at one station, each with his replicas); each spawns his own avatar; each gets his own `TraineeOf` and attempt. A group scenario's `MemberEvaluation` evaluates each; a group episode's objectives take the list. One run, several attempts sharing a `runId` (data-and-rules §17 S-3) |
| **is there an AI / debug REST API?** | ⭐ the debug API today has `/entities/spawn`, `/entities/{id}/possess`, `/session/seat`, `/deploy` and the training flow routes designed in data-and-rules §7 D-1. ⭐ It gains `POST /station/checkin` (the SAME `CheckIn` command, through the scripted source), `GET /station/roster`, `POST /station/checkout`, and `POST /episodes/start` / `/episodes/{id}/end` / `/episodes/{id}/stop` for tests (the same calls the flow makes) |
| **how is a rifle device associated with the trainee?** | ⭐ the replica's registry row names its DEVICE TYPE (one rifle-device TKB type per weapon kind: rifle, pistol, grenade launcher, RPG, each with its own elements and MODE positions, devices SD-S7) and the avatar's KIT (the weapon he holds, Player Join S3 kits). At spawn the flow gives him that kit, **equips** that device type in his hand station (`DeviceEquip.Equip`), and **attaches** the replica's adapter to that device on the station (`DevicePanelIoBinding.Attach`), with the replica's tracker id and calibration and the lane's calibration |

## 5. Decisions

| # | decision | why |
|---|---|---|
| E-1 | ⭐⭐⭐ **CHECK-IN is ONE command** `CheckIn {station, trainee, replicas[], mode, source}`, received by the TRAINING SERVICE (it knows trainees, replicas and stations, and verifies them in one place) and delivered to the station's flow, which holds it as its ROSTER. Its sources are adapters (`ICheckInSource`): an external system over HTTP, the station's own T1 screen (PIN + the replica picked from the station's rack), and a scripted source for tests and the AI agent | 🔒 user (*"it should come from outside … here is the trainee with this ID and having this kind of weapon, and he came to this trainee station"*); the device-input pattern again (one event, many adapters) |
| E-2 | ⭐⭐ **replicas and stations are REGISTERED DATA** (`training/equipment/replicas.json`, `training/stations.json`, seeded for dev, read by the service): a replica's id → kind, device type, kit, tracker, calibration, driver; a station → its node, host, lane, tracker hub and lane calibration | 🔒 user (*"each replica is identified … different types of weapon replicas … their own rifle device configuration"*) |
| E-3 | ⭐⭐ **one rifle-device TKB type per weapon KIND** (rifle 650, pistol 651, grenade launcher 652, RPG 653 — ids to be allocated): the same `Rifle` behaviour (devices SD-S7) with its own descriptor (elements, MODE positions, the mount it fires); a new replica kind = a new device type + a registry row | data, not code (D-142) |
| E-4 | ⭐⭐⭐ **the outfitting is ONE step of the station flow** (`TraineeOutfitter`), done when a run spawns him: the role at the start or lane, with the replica's KIT → `DeviceEquip.Equip` of the replica's device type → `DevicePanelIoBinding.Attach` of the replica's adapter → `TraineeOf`. A re-spawn (an episode reset, a death in a group scenario) repeats it, so the binding always follows the CURRENT body | the body, the device and the hardware bound together, or not at all |
| E-5 | ⭐⭐ **the trainee is bound at SPAWN, never at LOAD** (a scenario); **an episode names its trainees when it starts** | §4 rows 2 and 3 |
| E-6 | ⭐ **a replica is held by ONE trainee at a time** (the service refuses a second check-in of R-0417 until the first checks out); a check-OUT (the trainee leaves, or the instructor ends his session) detaches the adapter and frees the replica | a physical object is in one pair of hands |
| E-7 | ⭐ **the external source is TRUSTED by registration**: an armoury / kiosk / IOS holds its own credential (a registered client of the service, a role `checkin`); its check-in counts as the trainee's log-in (he does not type a PIN at the station). The T1 screen remains the self-service source (PIN) | the identity step lives where the badge or ID card is read |
| E-8 | ⭐ **the station shows its roster** (who is checked in, with which replica, which lane, ready / waiting), and the T2 home page opens directly for a trainee checked in from outside | the trainee sees that the station knows him |
| E-9 | ⭐ **slice 1 (navigation)** needs only the trainee part: the check-in with `replicas: []` (the crosshair test mode, no hardware), from the T1 screen and the scripted source. The replica registry, the outfitter's equip / attach and the external source arrive with marksmanship | 🔒 scenarios first |

| what this exposed | lean |
|---|---|
| ⚠ the trainee's KIT must agree with the replica (a pistol replica, a rifle in the avatar's hands) | ⭐ the replica's `kit` overrides the role's default kit; a scenario may restrict the kinds it accepts (`training.acceptsReplicas: ["rifle"]`), and the briefing refuses with the reason |
| ⚠ the TRACKER's space must map to the LANE's frame (a station physically turned differently from the virtual lane) | ⭐ the station's `laneCalibration` (one-off, by the installer) plus the replica's `trackerToMuzzle`; the adapter applies both, so the device pose is in the lane's frame (devices D-195) |
| ⚠ a replica broken or offline at check-in | ⭐ the station's tracker hub reports which trackers are live; the check-in is refused with *"R-0417 is not seen by this station's tracker"* |
| ⚠ the instructor-led group exercise: who decides which role each checked-in trainee takes? | ⭐ the scenario's training block lists its trainee roles; the instructor assigns roster → roles (the Player Join deploy screen, or automatically in roster order); each assignment spawns and outfits |
