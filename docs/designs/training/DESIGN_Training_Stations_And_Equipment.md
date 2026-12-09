<!--STATUS
state: LIVE
build-state: BUILDING — §19.3 as built: TST-5, TST-1, TST-10 (brake + gear) (`2026-11-29`)
updated: 2026-12-05 (§20a.1 E-8337 a cabin man's site is the cabin spawn point's, CE-8335) · 2026-12-05 (§20a.1 the cabin's RWS gun operates itself — a seat preset's StartTask RemoteOperated + OperatesItself, CE-8333, BUILT) · 2026-12-05 (§20a the fire-control cabin 123 + station `cabin-fc`, R-4313 / CE-4827, BUILT) · 2026-12-01 (§22 the replica's weapon is a separate CARRIED weapon, one weapon device for every replica — R-3121; DESIGN) · 2026-11-29 (§19.3 AS BUILT — the deploy wire fields, point spawn points, brake + gear) · 2026-11-29 (§20 the cabin's second position OPERATES the built laser target designator, not the gun control unit — R-4302) · 2026-11-29 (§19 the second independent review folded in: point spawn points, authored DeployRoles, server-side outfitting (EquipAtSpawn, pre-allocated ids), the server stamps TraineeOf, the house wire pattern, training Leave despawns, dedup + the one deploy client, check-in authenticated, CabinOf in the world, cabins OPERATE seat devices (not Riding) with a shared vehicle-eyepoint view, the server picks the kit by weapon mount, reload read by the man's brain, BehaviorParamsValidation, departure handled by the server, DeviceInputBinding; station ids corrected) · 2026-11-29 (§18 cabin check-in examples: driver and gunner for one cabin, position-keyed params, the PositionTaken refusal, the deploy requests and answers with vehicleNetId / vehicleCreated / seatDeviceNetId) · 2026-11-29 (§17 CABINS: a cabin station with positions bound to vehicle seats and fixed hardware; the crew devices belong to the vehicle (StartWith); DriverControls; ONE vehicle per cabin per run, keyed by the cabin in the one deploy server; a placed vehicle alternative; each trainee evaluated by his role) · 2026-11-29 (§16 free-form device parameters: the device behaviour's own ParamsDto, three JSON layers (type ← replica row ← check-in), strict validation before spawn, DeviceParams on the device, the JSON on the deploy request) · 2026-11-29 (§14 the check-out flow in order (evaluation, detach, deploy Leave, release); §15 weapon and ammunition: TKB = what the weapon is and can take, the RUN's issue = rounds per magazine and magazines, the check-in = the replica's capabilities + an instructor override; manual reload on magazine sensing, AmmoChoice.Select, the device shows the loaded round) · 2026-11-29 (§13 the three ids (requestId · checkIn · session), DeployDevice.Replica = the replica id, kit vs deviceType — the replica's kit field dropped for a WEAPON match via the device type) · 2026-11-29 (§12 a group scenario's deploy requests: one per trainee from his own (seat) station, role-specific spawn points, the shared runId, refusals per trainee, late joiners) · 2026-11-29 (§11 the deploy request with devices: DeployRequestTopic + Trainee + a fixed 4-device array, DeployStatusTopic + the devices' network ids; the server answers when man and devices exist; the station possesses and attaches) · 2026-11-29 (§10 the check-in request and response: the outside source, refusals with codes, the T1-screen variant, what the station flow receives, check-out; idempotent by requestId) · 2026-11-29 (§9 the full replicas.json example: device type, kit, tracker, calibration, the driver's channel → element map, outputs, maintenance; held state is runtime only) · 2026-11-29 (§8 the full stations.json example: per-scenario default spawn points, tracker hub + calibration, rack, check-in sources) · 2026-11-29 (§7 round 3: spawn POINTS and episode SITES are separate, linked entities; a lane is a preset (one site + one spawn point); the check-in names a spawn point or a role; association by assignment through the spawn point's site) · 2026-11-29 (§6 round 2: ONE spawn path through the deploy server (DeployRequest + Trainee + Devices), a ShootingLane IS a spawn area, episodes independent of players, association by place, an attempt = one participation, leaving closes his instance, binoculars prove the device path in slice 1) · 2026-11-29 (first draft — CHECK-IN: an outside system says "trainee X with replicas R… is at station S"; stations and replicas as registered data; spawning the trainee with his weapon and his rifle device bound to the physical replica; how evaluation learns who the trainee is, for scenarios and episodes, one or many)
current-answer: ⭐ §24 mode A — the check-in names the scenario drone (CE-2522, BUILT — see its AS BUILT) · ⭐ §22 the replica's weapon (R-3121, WINS over E-3 / W-1 / TST-12 on the trainee's weapon) · ⭐ §20 the cabin's designator position (R-4302, WINS over §17–§19 on the second position) · ⭐ §19 the review folded in (TST-1–TST-17, WINS over earlier sections) · ⭐ §18 cabin check-in (E-55–E-58) · ⭐ §17 cabins (E-48–E-54) · ⭐ §16 device params (E-42–E-47) · ⭐ §15 weapon and ammunition (W-1–W-8) · ⭐ §14 check-out (E-40–E-41) · ⭐ §13 ids and the weapon match (E-37–E-39) · ⭐ §12 group deploy (E-33–E-36) · ⭐ §11 deploy with devices (E-30–E-32) · ⭐ §10 check-in (E-27–E-29) · ⭐ §9 replicas.json · ⭐ §8 stations.json · ⭐ §7 (E-20–E-26: spawn points vs sites) · ⭐ §6 (E-10–E-19, WINS over E-4 / E-5 and §4 rows 2–3 where they differ) · the whole document
stale-below: nothing
known-rot: ⛔ SUPERSEDED by §22 (when built) — E-3 one device type per weapon kind ⇒ RW-2 · W-1 the trainee's weapon on the kit's mount ⇒ RW-1 · TST-12 / §19.3's KitByWeapon name match ⇒ RW-5 · ⛔ SUPERSEDED by §20 — §17–§19's gunner device (the RWS control unit, `Trigger`, "its weapons") ⇒ the laser designator, E-59 · ⛔ SUPERSEDED by §19 — §2's diagrams (the station's TraineeOutfitter, the flow doing DeviceEquip) and §4 rows 1/4/5 (the station stamps TraineeOf) ⇒ TST-3 / TST-4 · §6 graph "ShootingLane = a SPAWN AREA" and its clearance lean ⇒ TST-1 · §7's roles list ⇒ TST-1 · §11's FixedString / InlineArray structs ⇒ TST-5 · E-37's weapon category and station-side kit match ⇒ TST-12 · E-41 ⇒ TST-15 · E-44 CheckArgs ⇒ TST-14 · E-50's frame fallback for cabins ⇒ TST-10 · W-5 WeaponReload ⇒ TST-13 · ⛔ SUPERSEDED by §13 — the replicas' `kit` field (§3, §9) and E-32 (kit by name) ⇒ the weapon match, E-37 · ⛔ SUPERSEDED by §8 / §9 — §3's stations.json and replicas.json examples · ⛔ SUPERSEDED by §7 — §6 E-11 (a lane IS a spawn area ⇒ a site + a spawn point, E-20 / E-21), E-15 (association by place ⇒ by assignment, E-23), E-16 (members: lane ⇒ members: site, E-24) · ⛔ SUPERSEDED by §6 — E-4 (the flow spawns and outfits ⇒ the deploy server spawns and equips, E-10) · E-5 + §4 row 3 (an episode names its trainees ⇒ independent of players, E-14) · E-9 (devices later ⇒ binoculars in slice 1, E-19)
known-conflict: none
related-designs:
  - DESIGN_Fire_Control_Training.md — the SECOND cabin: an RWS cabin `cabin-fc` (R-4313) for the fire-control courses; §20's designator cabin unchanged
  - DESIGN_Training_Feature_Scenarios.md — the FEATURE-TEST catalogue: the scenarios and expect rows that prove this design's features work (R-4277)
  - DESIGN_Trainee_Training_And_Assessment.md — OWNS training management (sessions, attempts, the station flow); THIS document adds the CHECK-IN that starts a station's session and the equipment it brings
  - DESIGN_Training_Data_And_Rules.md — OWNS the files and the ITrainingService; §4 gains stations.json and replicas.json, §12 gains the check-in calls, §10 / §15 / §16 say how the trainee is bound to a scenario or an episode
  - DESIGN_Marksmanship_Training.md — OWNS lanes and courses (§8, §13); a station is assigned to a lane here
  - ../devices/DESIGN_Simulated_Devices.md — OWNS the laser target designator (§3.13d S5c, BUILT) the cabin's second position operates (§20), the rifle device (§3.13g SD-S7), DeviceEquip (§3.10b), the per-station IO binding (§3.13e): the replica's adapter attaches to the trainee's device through it
  - ../../DESIGN_Civilians_And_Crowd_Control.md — OWNS the carry stations Hands / Back / Hidden and the carried pick-up rifle / pistol (§7.13) §22 builds the replica's weapon on
  - ../weapons/DESIGN_Weapon_Systems.md — OWNS weapon systems: a separate weapon entity, carried and fired by its controller (W-I, WS-6) — §22's weapon is one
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
  Sv-->>F: CheckedIn {session, trainee, replicas resolved: R-0417 = rifle, DeviceType 649, Kit "AR", Tracker T-12, calibration}
  Note over F: the station shows "Pvt. Adam Král · rifle R-0417 · Lane 3 — ready"
  F->>W: (when a run needs him) spawn the Trainee role at the lane with Kit "AR", possess
  F->>W: DeviceEquip.Equip(him, 649) — the rifle device in his hand station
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
  { "id": "R-0417", "kind": "rifle",           "deviceType": 649, "kit": "AR",  "tracker": "T-12",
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
| E-3 | ⭐⭐ **one rifle-device TKB type per weapon KIND** (⭐ AS BUILT `2026-11-30`, SD-S7 R-1: **rifle 649** — `TkbEntityTypes.Device_Rifle`; ⛔ 650 is the DRIVER device (CE-4748), so the earlier "rifle 650" placeholder is SUPERSEDED; pistol, grenade launcher and RPG get free ids from the 640–659 device block when built — 651–659 free today): the same `Rifle` behaviour (devices SD-S7) with its own descriptor (elements, MODE positions, the mount it fires); a new replica kind = a new device type + a registry row | data, not code (D-142) |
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

## 6. Round 2 — ONE spawn path (the deploy server), episodes independent of players, a device in slice 1 *(🔒 user, `2026-11-29`)*

> *"I think we shouldn't leave the trainee to device association to later stages. We might need to extend the checkpoint scenario with something that actually
> needs a device … binocular or laser target designator … we need to prove this principle of creating devices and spawning players. By the way, how the spawning
> of the players relates to the deployment of the player on a player node? Isn't it almost the same thing, calling for unification? Also, I think the episode is
> not started for someone. The episode can be started even with no initial player there. The player can be deployed later when the episode is already running.
> And the evaluation system should count with such a case. And also the player can despawn from a running episode, like he simply checks out and goes away. So
> the relation … is that episode is placed on some location, which we call training lane, it can be started and ended and stopped independently on the players.
> The players, when checking in, bring their own pre-configured rifle device or whatever other device … or there can be multiple devices at once. and the
> players are spawned at the training lane location, which associates him with the episode which is running there. If we are not running any episode, then the
> association is with the scenario for the purpose of the evaluation. Please check the overlap with player deployment in the gaming mode and the player spawn
> locations."*

**INVENTORY (§6):**
- `GameplayTopics.cs:25-42` (`DeployRequestTopic`: `StationNodeId`, `Side`, `UnitNetId` (a unit or a role), `Observe`, `Kit` (S3), `AreaNetId` (the spawn area chosen, S3), `Leave` (S12-3)).
- `DeployProcessorSystem.cs:15-41, :233-236` (THE deploy server: validates, reserves, spawns a role's man by the ONE creation path at a free point of a spawn area of the side, answers; slot life Choosing → TakingControl → Playing → disposed; one server per cluster).
- `DESIGN_Player_Join.md` D-10 (roles), D-11 (*"a spawn area: a map graphic with Side + FACING; a random free point (ground, navmesh, ≥ 3 m from anyone)"*), S3 (kits, the area chosen on the map), §12 (the editor as the all-in-one server).
- Coverage could not be checked.

| the unification rests on | code — how it IS |
|---|---|
| the game ALREADY has a spawn service: a station asks, ONE server validates, spawns a role's man at a spawn area with a facing, the station possesses him; a `Leave` releases him; a death sends him back to choose | ✅ `DeployProcessorSystem`, `DeployRequestTopic`, `DeployFlowSystem` |
| the request already carries a KIT and a chosen SPAWN AREA | ✅ `Kit`, `AreaNetId` (S3) |
| a spawn area is an authored map entity with a side and a FACING | ✅ D-11 |
| ⛔ the request carries no IDENTITY (who the player is) and no DEVICES | ✅ the fields above |

```mermaid
graph TD
  subgraph SOURCES["what asks for a man"]
    G[Player — game deploy screen<br/>side · role · kit · area]
    T[Trainee check-in<br/>trainee · replicas → kit + devices · his station's LANE]
    S[a test / the AI agent]
  end
  G --> R
  T --> R
  S --> R
  R["ONE DeployRequest<br/>+ Trainee + Devices"]
  R --> D[THE deploy server — DeployProcessorSystem<br/>validates · reserves · spawns the role at the AREA<br/>with the kit · EQUIPS the devices]
  D --> P[the station possesses him<br/>and ATTACHES each device's adapter]
  P --> B[the binder: TraineeOf · the lane's EPISODE if one runs, else the scenario]
  L[ShootingLane = a SPAWN AREA<br/>point-sized · facing down-range · + an episode anchor] -. is a .-> A[spawn area — D-11]
```

*What the picture shows that prose hid: the game player and the trainee arrive through the SAME request to the SAME server. The training check-in only adds
WHO he is and WHAT he brings. The lane is a spawn area that can also host an episode, so "spawn at the lane" and "deploy at an area" are one operation.*

| # | decision | why |
|---|---|---|
| E-10 | ⭐⭐⭐ **ONE spawn path: the deploy server.** The training check-in does not spawn by itself: the station's flow sends a `DeployRequest` (role, kit, area = his lane) that gains two APPENDED fields — **`Trainee`** (his session's trainee key, empty for a game player) and **`Devices[]`** (device TKB types + the replica id each one serves). The server spawns him as for any player and **equips the devices** at spawn (`DeviceEquip`, server side); the station possesses him and **attaches** each device's adapter (station-local, `DevicePanelIoBinding.Attach`). ⛔ SUPERSEDES E-4's "the flow spawns and outfits" | 🔒 user (*"isn't it almost the same thing, calling for unification?"*); ruling 9 — one spawn service |
| E-11 | ⛔ **SUPERSEDED by §7 E-20 / E-21** — ⭐⭐⭐ **a ShootingLane IS a spawn area** (Player Join D-11) of the trainee side: point-sized, facing down-range, with its footprint and the anchor episodes run at. A navigation scenario's trainee START is a plain spawn area. ⛔ SUPERSEDES marksmanship T-86's "the lane carries a trainee seat" and data-and-rules §10 G-4's own "trainee start" | 🔒 user (*"pretty similar to the shooting lane concept and might be unified into one"*) |
| E-12 | ⭐⭐ **the game gets the same gains for free**: a game kit may name devices too (a scout's binoculars), and the game's deploy screen is unchanged | one server, both modes |
| E-13 | ⭐⭐ **check-out = the deploy request's `Leave`**: the server releases him, the station detaches the adapters, his devices go with his man (removed) and his replicas are freed in the service | the existing leave path |
| E-14 | ⭐⭐⭐ **episodes are INDEPENDENT of players**: `StartEpisode {course, lane, args}` names NO trainee; it can start, end and stop with nobody on the lane. ⛔ SUPERSEDES §4 row 3 / E-5 ("an episode names its trainees"), marksmanship T-114's "subject bound at StartEpisode", T-117 and data-and-rules §15 P-5 ("the episode id IS the attempt id") | 🔒 user (*"the episode is not started for someone"*) |
| E-15 | ⛔ **REVISED by §7 E-23** — ⭐⭐⭐ **association by PLACE**: a trainee is evaluated by **the episode running on the lane he is spawned at**; with no episode there, by the **scenario's** trainee evaluation (data-and-rules §10); with neither (a range host with no course running), by nothing: he is warming up and no attempt starts | 🔒 user (*"which associates him with the episode which is running there. If we are not running any episode, then the association is with the scenario"*) |
| E-16 | ⛔ **REVISED by §7 E-24** — ⭐⭐⭐ **per-trainee evaluation INSIDE a course, bound late**: the course macro holds a `MemberEvaluation` whose members are **the trainees on its lane** (`members: "lane"`, the same per-member insertion as `trainees`, data-and-rules §10 G-5b), plus its course-wide objectives (the schedule's own progress). A trainee who arrives mid-course gets his instance at arrival; it counts from then. ⛔ SUPERSEDES marksmanship T-114's single root over the course | the late-binding mechanism exists (claim rows of data-and-rules §10) |
| E-17 | ⭐⭐⭐ **an ATTEMPT = one trainee's continuous participation in one evaluation scope**: it starts at the LATER of his arrival and the scope's start (an episode started while he stands on the lane, or his spawn into a running one), and ends at the EARLIER of the scope's end and his departure. The binder starts it; the attempt names the episode (`run.episodeId`), several attempts share it (`runId` = the episode id) | the only definition that survives join and leave |
| E-18 | ⭐⭐ **leaving closes HIS instance early**: a departure (check-out, `Leave`, a disconnect) closes his evaluation instance alone — the closing machinery scoped once more, to ONE evaluation instance (data-and-rules §16 V-1: the phase an entity reads becomes the latest of its instance's, its episode's and the exercise's) — and records the attempt **Aborted** ("left the lane") unless his root was already final (a GO before he left stays a GO) | the existing machinery, a third scope |
| E-19 | ⭐⭐⭐ **slice 1 proves the device path with BINOCULARS on the checkpoint course**: the dev registry holds a VIRTUAL replica `B-V01` (kind binoculars, device type 641, driver `virtual`: the station's virtual panel adapter, no hardware); the check-in brings it; the deploy server spawns the trainee and equips the binoculars; the station attaches B-V01's adapter. N-1's `checks.json` asserts the trainee carries the binoculars, that their primary input is B-V01's adapter, and that a scripted `view: binoculars` works through it. ⭐ An indicator that USES them (e.g. "confirm the next checkpoint's marker through the binoculars before moving") is a later navigation step, so the slice needs no new measure | 🔒 user (*"we shouldn't leave the trainee to device association to later stages … prove this principle of creating devices and spawning players"*) |

| what this exposed | lean |
|---|---|
| ⚠ the deploy server is a GAMEPLAY pack, ON by default where installed (R-4115); a training lane cluster must compose it | ⭐ the training client pack depends on it; the all-in-one editor already composes the server (Player Join §12, S12-4) |
| ⚠ the deploy server picks a RANDOM free point of an area; a lane needs THE firing point | ⭐ a point-sized area (radius 0) spawns at its point; the "≥ 3 m from anyone" rule is relaxed for a lane, which holds one trainee at a time (E-6) |
| ⚠ the deploy request's `Devices[]` is variable-length on a DDS topic | ⭐ a fixed small array (≤ 4 devices) of `{tkbType, replicaId}`, APPENDED (R-42) |
| ⚠ an episode that keeps running with NO trainee costs simulation time | ⭐ allowed (the user's model); the instructor or the course's own trigger ends it |

## 7. Round 3 — SPAWN POINTS and episode SITES are two things; a lane is just one site with one spawn point *(🔒 user, `2026-11-29`)*

> *"Sometimes we can have a group scenario which really requires different locations for spawning different trainees. So the check-in probably needs to come
> with some identification of what spawn location the trainee is deploying to. This is likely the case for engagement scenarios only … but maybe even
> marksmanship might use it. This is closer to the spawn area with multiple spawn points maybe now identified … We still need to place the episode somewhere. But
> it doesn't need to be the same place where we are spawning players. Any idea how can we solve that?"*

⚠ §6 E-11 merged two different things into "the lane": **where a trainee APPEARS** and **where an episode's content is PLACED**, and it associated the
trainee with the episode by that shared place. A group scenario breaks it: four trainees spawn at four places, while one episode (or none) runs elsewhere.

```mermaid
classDiagram
  direction LR
  class SpawnPoint { <<a spawn area, point-sized>> Key Alpha1 · position · FACING · Side · Roles accepted · its Site, optional }
  class TrainingSite { <<new TKB entity>> Key Range1 · ANCHOR position + heading · footprint }
  class Episode { <<running at a site>> course macro · args }
  class CheckIn { trainee · devices · a spawn point or a role, optional }
  class Trainee { TraineeOf attemptId · his Site, from his spawn point }
  SpawnPoint --> TrainingSite : belongs to, optional
  Episode --> TrainingSite : placed at its anchor
  CheckIn ..> SpawnPoint : names one, or the station default
  Trainee ..> SpawnPoint : spawned at
  Trainee ..> TrainingSite : associated through his spawn point
```

*What the picture shows that prose hid: a spawn point and a site are separate entities joined by a LINK, not by sharing a position. The trainee is associated
with a site, and so with whatever episode runs there, through the spawn point he was sent to, wherever the two stand. A shooting lane is the special case where
one site has one spawn point standing at its firing line.*

| # | decision | why |
|---|---|---|
| E-20 | ⭐⭐⭐ **two entities**: a **SPAWN POINT** (a point-sized spawn area of Player Join D-11 with a KEY, a facing, its side and the ROLES it accepts) and a **TRAINING SITE** (the anchor an episode's course is placed at: position + heading + footprint). A spawn point may name the SITE it belongs to. ⛔ SUPERSEDES §6 E-11 ("a ShootingLane IS a spawn area") | 🔒 user (*"we still need to place the episode somewhere … it doesn't need to be the same place where we are spawning players"*) |
| E-21 | ⭐⭐ **a SHOOTING LANE is a preset, not a third concept**: one training site + one spawn point at its firing line, linked (the editor's *Add ▸ Shooting lane* places both, already linked and facing down-range). A multi-position course (a team drill, several firing points on one range) is one site with several spawn points | ruling 9: no third concept for a common arrangement |
| E-22 | ⭐⭐⭐ **the check-in may NAME a spawn point** (`spawn: "@Alpha1"`) or a ROLE (the server picks a free spawn point accepting that role); without either, the STATION's default spawn point (`stations.json`) is used. The deploy request carries it in its existing **`AreaNetId`** (a spawn point IS a spawn area), so no new wire field is needed for it | 🔒 user (*"the check-in probably needs to come with some identification of what spawn location the trainee is deploying to"*) |
| E-23 | ⭐⭐⭐ **association by ASSIGNMENT, not by current position**: at spawn the binder stamps `TraineeOf {attemptId, site}` with the site of his spawn point; he is evaluated by the episode running at THAT site, wherever he moves afterwards. A spawn point with no site ⇒ the scenario's trainee evaluation; none of either ⇒ no attempt. ⛔ REVISES §6 E-15 (association by place) | a trainee who walks off the firing line is still on his course |
| E-24 | ⭐⭐ **the course's per-trainee evaluation selects its members by SITE**: `MemberEvaluation members: "site"` = the trainees whose `TraineeOf.site` is the episode's site. ⛔ REVISES §6 E-16's `members: "lane"` | the same late binding (join mid-course, leave early: E-17, E-18 unchanged) |
| E-25 | ⭐⭐ **role-specific spawn points for group scenarios**: an engagement scenario authors one spawn point per trainee role (`@Alpha1` rifleman, `@Alpha2` gunner …); the check-in or the instructor names the point or the role; the server refuses a point already taken or one that does not accept that role, with the reason | engagement group runs |
| E-26 | ⭐ **a site's episode may also be placed away from every spawn point** (an RPG drill: the trainees spawn in a trench, the course's targets run 300 m out); the course is authored around the site's anchor and relocated there (marksmanship §8) | the decoupling the user asked for |
| E-68 | ⭐⭐⭐ **ONE CHECK-IN SPANS EVERY EPISODE ON ITS SITE** *(user, `2026-11-30`, R-4304)*: checking in at a training site while NO episode runs there is the MOST FREQUENT case (he waits, warming up; no attempt, E-15 / E-23). From that one check-in he is associated with EVERY episode that later runs on that site, each with its own attempt and evaluation (E-17, E-24), until he CHECKS OUT or CHECKS IN AT ANOTHER SITE (which ends the first association: one site at a time). ⛔ A check-in is never per episode. ⚠ The SCENARIO path differs: a check-in after the exercise has ENDED is REFUSED (*"the exercise has ended"*), since a scenario has nothing to run him in afterwards | 🔒 user: *"one check-in should keep the trainee associated with all subsequent episodes (and their evaluation) on that traing site until the trainee check-out or check-in to another training site"* |
| E-69 | ⭐⭐⭐ **E-68's man is ADOPTED by each episode, NEVER respawned** (user-accepted lean, `2026-11-30`): the one check-in spawns his man ONCE; he stays on the site between episodes and is reset at his lane before each course (data-and-rules §15 P-3); an episode's stop removes only the COURSE's tagged entities (the trainee is never episode-tagged), so it never despawns him; each episode gives him a NEW attempt (minted by the station flow), with no new spawn ⇒ the deploy server's `AlreadyDeployed` stays correct. The server's validated check-in cache (`DeployProcessorSystem._checkIns`) is DROPPED on that check-in's training leave, so a check-in elsewhere ends it (backend's measured gap) | backend's `NOTE_Backend_To_Coordinator_Training_Episode_CheckIn.md` |

```jsonc
// in a scenario's entities (excerpt) — a range with one shooting lane, and an engagement group's spawn points
"@Range1":  { "TrainingSite": { "footprint": [6, 320] }, "SimTransform": { "position": [214, -88, 312], "heading": 0 } },
"@Lane1FP": { "SpawnArea": { "side": "Friend", "radius": 0, "roles": ["Trainee"], "site": "@Range1" },
              "SimTransform": { "position": [214, -88, 312], "heading": 0 } },                    // the lane preset: site + its firing point
"@Alpha1":  { "SpawnArea": { "side": "Friend", "radius": 0, "roles": ["Rifleman"] }, "SimTransform": { … } },   // engagement: no site ⇒ the scenario evaluates
"@Alpha2":  { "SpawnArea": { "side": "Friend", "radius": 0, "roles": ["Gunner"]   }, "SimTransform": { … } }

// a check-in naming the spawn point
{ "station": "lane-3-pc", "trainee": { "militaryId": "CZ-104-88213" }, "replicas": ["R-0417"], "spawn": "@Alpha1" }

// StartEpisode now names a SITE, never a trainee:  { "course": "courses/field-fire", "site": "@Range1", "args": { … } }
```

| what this exposed | lean |
|---|---|
| ⚠ `stations.json`'s `lane` becomes a default SPAWN POINT (and, for a range, the site it belongs to) | ⭐ rename it `spawn` (`"spawn": "@Lane1FP"`); the site follows from the spawn point's link |
| ⚠ a spawn point linked to a site where NO episode runs | ⭐ he falls back to the scenario's evaluation if it has one, else no attempt (E-23); the station says *"no course running on Range 1"* |
| ⚠ two trainees sent to one spawn point | ⭐ a point-sized spawn point holds one man at a time; the second is refused (*"@Alpha1 is taken by Pvt. Král"*) |

## 8. `training/stations.json` — the full example *(🔒 user, `2026-11-29`: "What is inside the stations.json file? Can you give me some example?")*

⭐ SUPERSEDES §3's `stations.json` example (it predates §7: `lane` → per-scenario `spawns`; `laneCalibration` → `trackerCalibration`).

```jsonc
{
  "schemaVersion": 1,
  "stations": [
    {
      "id": "lane-3-pc",                        // the station's id: what a check-in names, and the T1 screen's top bar shows
      "name": "Range — Lane 3",
      "node": "lane-3-pc",                      // the cluster node (machine) that IS this station
      "active": true,
      "modes": ["selfTraining", "instructorLed"],

      "spawns": {                                // ⭐ the DEFAULT spawn point when a check-in names none — PER SCENARIO, since a key lives in one scenario
        "ranges/flat-range": "@Lane3FP",         //   the range host: this station's firing point (its site @Range3 follows from the point's link)
        "ranges/flat-range-night": "@Lane3FP"
      },                                         //   any other scenario: the check-in must name a spawn point or a role

      "trackerHub": {                            // where this station's replicas are tracked
        "driver": "vive-lighthouse",
        "endpoint": "localhost:7000"
      },
      "trackerCalibration": {                    // tracker space → the spawn point's frame (measured once by the installer)
        "originM": [0.12, -0.04, 0.00],          //   where the physical firing position is in tracker space
        "headingDeg": 1.5,                       //   the physical down-range direction vs the tracker's axis
        "scale": 1.0,
        "calibratedUtc": "2026-11-20T10:00:00Z", "by": "installer:svoboda"
      },

      "rack": ["R-0417", "R-0418", "P-0021"],    // replicas normally kept here: the T1 screen offers these (a check-in may bring any free replica)

      "checkIn": {
        "screen": true,                          // the T1 screen may check in (PIN)
        "external": ["armoury-kiosk-1", "ios-instructor"],   // registered sources allowed to check trainees in here
        "maxTrainees": 1                         // a lane holds one trainee
      },

      "version": 3
    },
    {
      "id": "desk-07",                            // an ordinary desktop station: no hardware, any scenario
      "name": "Training room — desk 7",
      "node": "desk-07",
      "active": true,
      "modes": ["selfTraining"],
      "spawns": {},                              // none: the scenario's trainee spawn point (navigation's start) is used
      "trackerHub": null,
      "trackerCalibration": null,
      "rack": ["B-V01"],                         // the VIRTUAL binoculars of slice 1 (driver "virtual", no hardware)
      "checkIn": { "screen": true, "external": [], "maxTrainees": 1 },
      "version": 1
    }
  ]
}
```

| field | used by | rule |
|---|---|---|
| `id`, `node` | the check-in, the service, the flow | the station that receives the check-in is the node that spawns and possesses |
| `spawns` | the check-in's default spawn point | keyed by SCENARIO path; a spawn point key is meaningful only inside its scenario. No entry ⇒ the check-in names a point or a role, or the scenario's trainee spawn point is used |
| `trackerHub`, `trackerCalibration` | the replica adapters on this station | the adapter maps tracker space → the spawn point's frame (this), then applies the replica's own tracker → muzzle offset (`replicas.json`) |
| `rack` | the T1 screen's replica picker | a convenience list, not ownership: a replica is free or held (§5 E-6) whatever rack it sits on |
| `checkIn.external` | the service, on an outside check-in | only these registered sources may check trainees in at this station |
| `maxTrainees` | the service | a lane holds 1; a group room may hold more (each with his own replicas and spawn point) |
| `version` | the store | a versioned file, refused on a stale write (§4 rules) |

## 9. `training/equipment/replicas.json` — the full example *(🔒 user, `2026-11-29`: "show an example of replicas.json too")*

⭐ SUPERSEDES §3's short `replicas.json` example. A replica's ROW is its configuration; whether it is HELD right now is runtime state the service keeps
(§5 E-6), never written here.

```jsonc
{
  "schemaVersion": 1,
  "replicas": [
    {
      "id": "R-0417",                              // the tag on the replica (a label, a barcode or an RFID read by the armoury)
      "name": "Rifle replica 17",
      "kind": "rifle",                             // rifle · pistol · grenadeLauncher · rpg · binoculars · rangefinder · designator …
      "deviceType": 649,                           // the device TKB type created for it (one per weapon kind; devices SD-S7, stations E-3)
      "kit": "AR",                                 // the avatar's kit variant: the weapon he holds (Player Join S3)
      "active": true,
      "tracker": { "id": "T-12", "hub": "vive-lighthouse" },
      "calibration": {                             // the replica's OWN geometry; the station's tracker calibration is applied before it
        "trackerToMuzzleM": [0.42, 0.00, -0.03],   //   where the muzzle is, in the tracker puck's frame
        "trackerToBoreDeg": [0.0, 0.3, 0.0],       //   the bore's direction vs the puck (yaw, pitch, roll)
        "sightHeightM": 0.065,                     //   sight line above the bore (the zero solve, devices D-194)
        "calibratedUtc": "2026-11-18T09:30:00Z", "by": "armourer:dvorak"
      },
      "driver": {                                  // how the station reads its inputs
        "type": "replica-usb-hid",
        "usb": { "vendorId": "0x1209", "productId": "0x4F21", "serial": "RF17-0417" },
        "inputs": {                                //   hardware channel → the device type's ELEMENT name (devices D-142)
          "button0": "Trigger",
          "switch0": { "element": "Mode", "positions": { "0": "Safe", "1": "Single", "2": "Auto" } },
          "axis0":   { "element": "TriggerSqueeze", "min": 0, "max": 1023 }   //   an analog trigger, if the replica has one
        },
        "outputs": { "rumble0": "Recoil" }         //   a recoil kicker fired on each shot, if fitted
      },
      "maintenance": { "rounds": 18240, "lastServiceUtc": "2026-10-02T00:00:00Z", "note": "trigger spring replaced" },
      "version": 4
    },
    {
      "id": "P-0021", "name": "Pistol replica 21", "kind": "pistol", "deviceType": 651, "kit": "PST", "active": true,
      "tracker": { "id": "T-31", "hub": "vive-lighthouse" },
      "calibration": { "trackerToMuzzleM": [0.11, 0.00, 0.02], "trackerToBoreDeg": [0.0, 0.0, 0.0], "sightHeightM": 0.020,
                       "calibratedUtc": "2026-11-18T09:40:00Z", "by": "armourer:dvorak" },
      "driver": { "type": "replica-usb-hid", "usb": { "vendorId": "0x1209", "productId": "0x4F22", "serial": "PS21-0021" },
                  "inputs": { "button0": "Trigger", "switch0": { "element": "Mode", "positions": { "0": "Safe", "1": "Single" } } } },
      "version": 2
    },
    {
      "id": "A-0001", "name": "RPG replica 1", "kind": "rpg", "deviceType": 653, "kit": "RPG", "active": true,
      "tracker": { "id": "T-41", "hub": "vive-lighthouse" },
      "calibration": { "trackerToMuzzleM": [0.55, 0.00, 0.08], "trackerToBoreDeg": [0.0, 0.0, 0.0], "sightHeightM": 0.090,
                       "calibratedUtc": "2026-11-18T10:05:00Z", "by": "armourer:dvorak" },
      "driver": { "type": "replica-usb-hid", "usb": { "vendorId": "0x1209", "productId": "0x4F30", "serial": "RP01-0001" },
                  "inputs": { "button0": "Trigger", "button1": "Arm" } },
      "version": 1
    },
    {
      "id": "B-V01",                               // ⭐ slice 1: a VIRTUAL replica — no hardware, proves the whole device path (§6 E-19)
      "name": "Binoculars (virtual)", "kind": "binoculars", "deviceType": 641, "kit": null, "active": true,
      "tracker": null, "calibration": null,
      "driver": { "type": "virtual" },             // the station's virtual panel adapter is attached as its "replica" adapter
      "version": 1
    }
  ]
}
```

| field | used by | rule |
|---|---|---|
| `id` | the check-in, the service, the attempt | the tag on the physical object; unique; a replica is held by one trainee at a time (E-6) |
| `kind`, `deviceType`, `kit` | the deploy server at spawn | equip `deviceType` in his hand station; give him `kit` (a device with no weapon, e.g. binoculars, has `kit: null` and keeps the role's kit) |
| `tracker`, `calibration` | the replica's adapter on the station | the station's `trackerCalibration` (§8), then this row's tracker → muzzle / bore offsets, give the device's pose in the spawn point's frame |
| `driver.inputs` | the adapter | maps each hardware channel to an ELEMENT NAME of the device type's descriptor, so the adapter sends the same element-keyed changes as every other source (devices D-142); a channel naming an element the device type lacks is a load-time error |
| `driver.outputs` | the adapter | the device's panel outputs driven back to the hardware (a recoil kicker on a shot) |
| `maintenance` | the web app (admin) | informational; the service counts `rounds` from the attempts' summaries |
| `active: false` | the check-in | an inactive replica is refused (*"R-0417 is out of service"*) |

## 10. The CHECK-IN request and response — examples *(🔒 user, `2026-11-29`: "show an example of the check-in request and response")*

⭐ The check-in goes to the TRAINING SERVICE (it knows trainees, replicas and stations, E-1); the station's flow receives the result through its pending
`WaitCheckInAsync` (data-and-rules §12 A-2). The same command, as `ITrainingService.CheckInAsync`, serves the T1 screen and the scripted source.

### 10.1 From an outside system (an armoury kiosk)

```http
POST /api/v1/checkins
Authorization: Bearer <the kiosk's own credential — a registered source with the role "checkin">
Content-Type: application/json

{
  "requestId": "6c2f1e0a-8b7d-4c1e-9a55-2f0d3b6e7a10",     // the caller's id; a retry with the same id returns the same answer
  "station":   "lane-3-pc",
  "trainee":   { "militaryId": "CZ-104-88213" },            // or { "badge": "04A2B91C" } — the service maps a badge to the trainee
  "replicas":  ["R-0417"],                                  // 0…4 replicas he carries
  "spawn":     null,                                        // a spawn point key, or null ⇒ the station's default for the scenario
  "role":      null,                                        // or a role name ⇒ any free spawn point accepting it
  "mode":      "selfTraining"                               // "selfTraining" | "instructorLed"
}
```

```http
201 Created
Content-Type: application/json

{
  "requestId": "6c2f1e0a-8b7d-4c1e-9a55-2f0d3b6e7a10",
  "checkIn":   "ci-1f9a07",                                 // the check-in id (check-out names it)
  "session":   "s-7e21c4",                                  // his training session, opened by this check-in (no PIN at the station: E-7)
  "station":   "lane-3-pc",
  "trainee":   { "key": "7f3c1e2a-…", "militaryId": "CZ-104-88213", "displayName": "Pvt. Adam Král", "unit": "2coy" },
  "replicas":  [
    { "id": "R-0417", "kind": "rifle", "deviceType": 649, "kit": "AR", "tracker": "T-12", "seen": true }   // "seen": the station's tracker sees it
  ],
  "spawn":     { "key": null, "resolvedAtLoad": true },     // the default is per scenario (§8): resolved when a world is loaded
  "state":     "ready",                                     // "ready" — the station shows him; "queued" — the station is busy (maxTrainees reached)
  "checkedInUtc": "2026-11-29T14:01:55Z"
}
```

### 10.2 Refused — a value with the sentence to show, never a bare error

```http
409 Conflict
Content-Type: application/json

{
  "requestId": "6c2f1e0a-8b7d-4c1e-9a55-2f0d3b6e7a10",
  "refusal": {
    "code":    "ReplicaHeld",
    "message": "Rifle replica R-0417 is held by Pvt. Jan Dvořák at lane-5-pc since 13:40.",
    "details": { "replica": "R-0417", "heldBy": "CZ-104-88190", "station": "lane-5-pc", "sinceUtc": "2026-11-29T13:40:12Z" }
  }
}
```

| `code` | when | HTTP |
|---|---|---|
| `UnknownTrainee` · `TraineeInactive` · `TraineeDeleted` | the id or badge matches nobody usable | 404 / 409 |
| `SessionElsewhere` | he is already checked in at another station | 409 |
| `UnknownReplica` · `ReplicaInactive` · `ReplicaHeld` · `ReplicaNotSeen` | the replica is unknown, out of service, in another trainee's hands, or not seen by this station's tracker | 404 / 409 |
| `UnknownStation` · `StationInactive` · `StationFull` | `maxTrainees` reached (unless the source asked to queue) | 404 / 409 |
| `SpawnTaken` · `SpawnRefusesRole` | the named spawn point is occupied, or does not accept the role | 409 |
| `SourceNotAllowed` | this source is not in the station's `checkIn.external` | 403 |
| `WrongPin` · `LockedOut` | the T1 screen's PIN check (10.3) | 401 / 423 |

### 10.3 From the station's own screen (T1) — the self-service source

```jsonc
// ITrainingService.CheckInAsync(…) from the station flow — the same command, with the PIN instead of an outside credential
{ "requestId": "…", "station": "desk-07", "trainee": { "militaryId": "CZ-104-88213", "pin": "••••••" },
  "replicas": ["B-V01"], "spawn": null, "role": null, "mode": "selfTraining" }
// ⇒ the same response as 10.1 (the PIN is checked in the service and never stored or echoed)
```

### 10.4 What the station's flow receives (its pending `WaitCheckInAsync`)

```jsonc
{ "checkIn": "ci-1f9a07", "session": "s-7e21c4",
  "trainee": { "key": "7f3c1e2a-…", "displayName": "Pvt. Adam Král", "unit": "2coy" },
  "replicas": [ { "id": "R-0417", "kind": "rifle", "deviceType": 649, "kit": "AR",
                  "tracker": { "id": "T-12", "hub": "vive-lighthouse" },
                  "calibration": { "trackerToMuzzleM": [0.42, 0.0, -0.03], "trackerToBoreDeg": [0.0, 0.3, 0.0], "sightHeightM": 0.065 },
                  "driver": { "type": "replica-usb-hid", "usb": { … }, "inputs": { … }, "outputs": { … } } } ],
  "spawn": null, "role": null, "mode": "selfTraining" }
// ⇒ the station shows "Pvt. Adam Král · rifle R-0417 · Lane 3 — ready"; when a run needs him the flow sends the DeployRequest (§6 E-10):
//    role · kit "AR" · AreaNetId = the spawn point · Trainee = 7f3c1e2a-… · Devices = [{tkbType 649, replica "R-0417"}]
```

### 10.5 Check-out

```http
POST /api/v1/checkins/ci-1f9a07/checkout
Authorization: Bearer <the kiosk's credential, the trainee's session, or an instructor's>

{ "reason": "returned the weapon" }
```

```http
200 OK
{ "checkIn": "ci-1f9a07", "checkedOutUtc": "2026-11-29T15:12:08Z",
  "released": ["R-0417"],
  "attempt": { "id": "c7e1…", "outcome": "Aborted", "reason": "left the lane" } }   // only when he left a running scope (E-18)
```

| # | decision | why |
|---|---|---|
| E-27 | ⭐⭐ **idempotent by `requestId`**: a kiosk retrying after a lost answer gets the SAME check-in, never a second one | a network retry must not hand out a replica twice |
| E-28 | ⭐ **the response says whether the station's tracker SEES each replica** (`seen`): refused when the station has a tracker hub and does not see it (`ReplicaNotSeen`); a virtual replica is always seen | a dead battery is found at check-in, not on the firing line |
| E-29 | ⭐ **the check-out returns what it closed**: the released replicas, and the attempt it ended (Aborted "left the lane") when he left a running episode or scenario | the kiosk and the instructor see the consequence |

## 11. The DEPLOY REQUEST with devices — example *(🔒 user, `2026-11-29`: "show an example of the deploy request with devices")*

**INVENTORY (§11):** `GameplayTopics.cs:22-42` (`DeployRequestTopic`: `RequestId`, `StationNodeId`, `Side`, `UnitNetId`, `Observe`, `Kit`, `AreaNetId`, `Leave`)
· `:43-60` (`DeployStatusTopic`: `StationNodeId` (key), `RequestId`, `Accepted`, `Reason`, `UnitNetId`, `HolderStation`) · `PlayerSlotTopic`. Every addition
below is **APPENDED** (R-42: an older node reads the fields it knows).

### 11.1 The request — the topic with the appended fields

```csharp
[DdsTopic]
public partial struct DeployRequestTopic
{
    [DdsManaged] public string RequestId;     // the caller's id; the status echoes it
    public int  StationNodeId;                // the requesting station
    public byte Side;                         // ForceId
    public int  UnitNetId;                    // a placed unit, or a role (−TKB type for an implicit role); 0 = observe
    public bool Observe;
    public byte Kit;                          // S3: 0 = the role's own type, 1…3 = its extra kits
    public int  AreaNetId;                    // S3: the spawn area — ⭐ now also a keyed SPAWN POINT (§7 E-22)
    public bool Leave;                        // S12-3: the station leaves (= the training CHECK-OUT, §6 E-13)
    // ── ⭐ APPENDED (§6 E-10) ───────────────────────────────────────────────────────────────────────────────
    public FixedString64 Trainee;             // the trainee's KEY (a GUID as text); empty = a game player
    public byte DeviceCount;                  // 0…4
    public DeployDevices Devices;             // a fixed inline array of 4 (no variable-length data on the wire)
}

[InlineArray(4)] public struct DeployDevices { private DeployDevice _e; }
public struct DeployDevice
{
    public long TkbType;                      // the device type to equip (649 = the rifle device of an AR kit; 641 = binoculars)
    public FixedString32 Replica;             // the replica it serves ("R-0417", "B-V01") — the station attaches that replica's adapter
    public sbyte Seat;                        // the carry station to equip into: −1 = the first free that accepts it (the hand for a weapon device)
}
```

```jsonc
// the same request as the station's flow fills it (rendered as JSON) — a rifle trainee on Lane 3, and binoculars on desk 7
{ "requestId": "dr-5b81", "stationNodeId": 3, "side": "Friend",
  "unitNetId": -70011,                       // the role "Trainee" of the range host (an implicit role: −its person TKB type)
  "observe": false, "kit": 2,                // the role's kit "AR" (the replica's kit, by name → its index in the role)
  "areaNetId": 20483,                        // the spawn point @Lane3FP (resolved from the station's default for this scenario, §8)
  "leave": false,
  "trainee": "7f3c1e2a-5b0d-4c51-9e3e-1f2a4b6c8d90",
  "deviceCount": 1,
  "devices": [ { "tkbType": 649, "replica": "R-0417", "seat": -1 } ] }

{ "requestId": "dr-5b90", "stationNodeId": 7, "side": "Friend", "unitNetId": -70011, "observe": false, "kit": 0,
  "areaNetId": 0,                            // 0 = the scenario's trainee spawn area (navigation's start)
  "leave": false, "trainee": "9a11…", "deviceCount": 1,
  "devices": [ { "tkbType": 641, "replica": "B-V01", "seat": -1 } ] }
```

### 11.2 The answer — the status topic with the appended fields

```csharp
public partial struct DeployStatusTopic
{
    [DdsKey] public int StationNodeId;
    [DdsManaged] public string RequestId;
    public bool Accepted;
    [DdsManaged] public string Reason;        // refused: NoSuchUnit · WrongSide · … ⭐ + SpawnTaken · SpawnRefusesRole · DeviceNotEquippable · DeviceTypeUnknown
    public int  UnitNetId;                    // the man spawned for him
    public int  HolderStation;
    // ── ⭐ APPENDED ──────────────────────────────────────────────────────────────────────────────────────────
    public byte DeviceCount;
    public DeployDeviceResults DeviceNetIds;  // [InlineArray(4)] of int: the equipped devices' network ids, in the request's order (0 = not equipped)
}
```

```jsonc
{ "stationNodeId": 3, "requestId": "dr-5b81", "accepted": true, "reason": "",
  "unitNetId": 80112, "holderStation": 0, "deviceCount": 1, "deviceNetIds": [80113] }
```

```mermaid
sequenceDiagram
  participant F as station flow (station 3)
  participant D as deploy server (DeployProcessorSystem)
  participant W as the world
  participant IO as DevicePanelIoBinding (station 3)
  F->>D: DeployRequestTopic {role Trainee, kit AR, area @Lane3FP, trainee 7f3c…, devices [{649, R-0417}]}
  D->>D: validate: side, role, kit, the spawn point free and accepting the role, each device type equippable
  D->>W: spawn the role's man at @Lane3FP (the one creation path), facing down-range, with kit AR
  D->>W: DeviceEquip.Equip(him, 649) → the rifle device in his hand
  W-->>D: the man 80112 and the device 80113 EXIST
  D-->>F: DeployStatusTopic {accepted, unit 80112, devices [80113]}
  F->>W: possess 80112 (EntityOrders.Possess — the deploy path's own step)
  F->>IO: Attach(device 80113, ReplicaRifleAdapter(R-0417: tracker T-12, its calibration, the station's tracker calibration))
  F->>W: TraineeOf {attemptId?, site @Range3} on 80112 — the binder (an attempt starts if an episode runs at @Range3)
```

*What the picture shows that prose hid: the SERVER creates the man and his devices, the way it creates any player's man, and answers only once both exist.
The STATION does the two things that are station-local: it possesses him, and it plugs the physical replica into the device it was given back by network id.*

| # | decision | why |
|---|---|---|
| E-30 | ⭐⭐ **the server answers only when the man AND every requested device exist** (the S2-e rule extended to the devices), with their network ids in request order; a device that cannot be equipped refuses the WHOLE request (`DeviceNotEquippable`, the man not spawned) | the station must never hold a body without the device its replica feeds |
| E-31 | ⭐ **the replica id travels with the device** in the request, so the server can record which replica each device serves (on the device: `ReplicaOf {id}`, unmanaged, recorded) and the station attaches by it | the replay and the debrief can say which physical replica fired |
| E-32 | ⛔ **SUPERSEDED by §13 E-37** (the kit is matched by the device type's weapon) — ⭐ **the KIT is chosen by NAME on the station** (the replica's `kit` → its index among the role's kits, from the deploy offer) and sent as today's `Kit` byte | the wire field stays as built |

## 12. A GROUP scenario — the deploy requests *(🔒 user, `2026-11-29`: "show an example of the DeployRequest for a group scenario")*

⭐ A group run is **one request PER TRAINEE**, each from his own station. Two trainees at one PC are two SEAT stations of that node (Player Join §12:
`StationId = node | seat << 16`), so the server keeps one slot per trainee exactly as for game players.

**The scenario** — `training/marksmanship/compound-clearance` (an engagement scenario, `scope: scenario`): four trainee roles, each with its own spawn point,
no training site (so each trainee is evaluated by the scenario's `MemberEvaluation`, §7 E-23):

| spawn point | accepts role | kit | where |
|---|---|---|---|
| `@Alpha1` | `TeamLeader` | `AR` | the wall's corner |
| `@Alpha2` | `Rifleman` | `AR` | behind the car |
| `@Alpha3` | `Grenadier` | `GL` | the ditch |
| `@Alpha4` | `Gunner` | `MG` | the roof |

**The check-ins** (instructor-led: the instructor's IOS checks each trainee in, naming the ROLE; the service resolves the spawn point):

| station | trainee | replicas | role ⇒ spawn point |
|---|---|---|---|
| `lane-1-pc` (node 11) | Sgt. Tomáš Šimek | `R-0410` rifle, `B-0002` binoculars | `TeamLeader` ⇒ `@Alpha1` |
| `lane-2-pc` (node 12) | Pvt. Adam Král | `R-0417` rifle | `Rifleman` ⇒ `@Alpha2` |
| `room-pc` seat 1 (node 20) | Pvt. Jan Dvořák | `G-0003` grenade launcher | `Grenadier` ⇒ `@Alpha3` |
| `room-pc` seat 2 (node 20) | Cpl. Eva Malá | `M-0005` MG | `Gunner` ⇒ `@Alpha4` |

**The four deploy requests** (rendered as JSON; the role ids are the scenario's Deploy Role entities' network ids):

```jsonc
{ "requestId": "dr-a1", "stationNodeId": 11,               "side": "Friend", "unitNetId": 61001 /* TeamLeader */, "kit": 0 /* AR */,
  "areaNetId": 61101 /* @Alpha1 */, "trainee": "c2d4…" /* Šimek */, "deviceCount": 2,
  "devices": [ { "tkbType": 649, "replica": "R-0410", "seat": -1 },          // the rifle device in his hand
               { "tkbType": 641, "replica": "B-0002", "seat": -1 } ] }       // binoculars in a free kit seat

{ "requestId": "dr-a2", "stationNodeId": 12,               "side": "Friend", "unitNetId": 61002 /* Rifleman */,  "kit": 0 /* AR */,
  "areaNetId": 61102 /* @Alpha2 */, "trainee": "7f3c…" /* Král */,  "deviceCount": 1,
  "devices": [ { "tkbType": 649, "replica": "R-0417", "seat": -1 } ] }

{ "requestId": "dr-a3", "stationNodeId": 65556 /* node 20 | 1 << 16 */, "side": "Friend", "unitNetId": 61003 /* Grenadier */, "kit": 1 /* GL */,
  "areaNetId": 61103 /* @Alpha3 */, "trainee": "9e07…" /* Dvořák */, "deviceCount": 1,
  "devices": [ { "tkbType": 652, "replica": "G-0003", "seat": -1 } ] }

{ "requestId": "dr-a4", "stationNodeId": 131092 /* node 20 | 2 << 16 */, "side": "Friend", "unitNetId": 61004 /* Gunner */,   "kit": 2 /* MG */,
  "areaNetId": 61104 /* @Alpha4 */, "trainee": "5b3a…" /* Malá */,  "deviceCount": 1,
  "devices": [ { "tkbType": 654, "replica": "M-0005", "seat": -1 } ] }
```

**The answers** — one status per station, each with his man and his devices:

```jsonc
{ "stationNodeId": 11,     "requestId": "dr-a1", "accepted": true, "unitNetId": 80201, "deviceCount": 2, "deviceNetIds": [80202, 80203] }
{ "stationNodeId": 12,     "requestId": "dr-a2", "accepted": true, "unitNetId": 80204, "deviceCount": 1, "deviceNetIds": [80205] }
{ "stationNodeId": 65556, "requestId": "dr-a3", "accepted": true, "unitNetId": 80206, "deviceCount": 1, "deviceNetIds": [80207] }
{ "stationNodeId": 131092, "requestId": "dr-a4", "accepted": false, "reason": "SpawnTaken",                         // e.g. a late duplicate
  "unitNetId": 0, "deviceCount": 0, "deviceNetIds": [0] }
```

```mermaid
sequenceDiagram
  participant I as instructor's IOS
  participant Sv as TrainingService
  participant S1 as station 11 / 12 / 20.1 / 20.2 (each its own flow)
  participant D as deploy server
  participant W as world (compound-clearance, Live)
  I->>Sv: four check-ins, each naming a ROLE
  Sv-->>S1: each station's WaitCheckInAsync → its trainee, replicas, role ⇒ spawn point
  Note over W: the instructor loads the scenario (one load for everyone — the trainee is never a load parameter)
  S1->>D: four DeployRequests (one per trainee, his own station id)
  D->>W: four men at @Alpha1…@Alpha4, each with his kit and devices
  D-->>S1: four DeployStatus answers (his man + his devices)
  S1->>W: each station possesses its man, attaches its replicas, the binder stamps TraineeOf
  Note over W: the scenario's MemberEvaluation (members: trainees) inserts one evaluation per man — four attempts, one runId (this run)
```

*What the picture shows that prose hid: a group run needs no group-level request. Each trainee deploys alone through his own station, and the GROUP exists in
two places only: the one scenario they all joined, and the shared `runId` their four attempts carry (data-and-rules §17 S-3).*

| # | decision | why |
|---|---|---|
| E-33 | ⭐⭐ **a group run = N independent deploy requests**, one per trainee, from his own station (a seat station when several share a PC) | the deploy server's one-slot-per-station model stays as built |
| E-34 | ⭐ **each attempt's `runId` = the scenario run's id** (the exercise id of this load); the binder stamps it with `TraineeOf` | the group is found afterwards by that id (who ran with whom, the team's statistics) |
| E-35 | ⭐ **a refusal affects only that trainee**: the others deploy; the instructor sees *"Cpl. Malá — @Alpha4 taken"* on the IOS and re-assigns | one failed spawn must not block the group |
| E-36 | ⭐ **a trainee joining LATER** (a reinforcement, a reconnect) sends his request into the running world; the `MemberEvaluation` gives him his instance then (data-and-rules §10), and his attempt starts at his arrival (§6 E-17) | late joins work the same way for one or many |

## 13. Ids and fields explained — and the replica's `kit` replaced by a WEAPON match *(🔒 user, `2026-11-29`)*

> *"`"checkIn": "ci-1f9a07"` - what the string means, how it differs from the request ID. In deploy device structure, what the replica fixed string means, is
> that the unique ID of the replica? In replicas.json, what the 'kit' attribute means, how does it differ from the device type number?"*

### 13.1 The three ids of a check-in

| id | who makes it | lives | what it is for |
|---|---|---|---|
| `requestId` (`6c2f1e0a-…`) | the CALLER (the kiosk), a fresh GUID per check-in attempt | as long as the caller retries one call | **idempotency only**: the same `requestId` sent twice (a lost answer, a retry) returns the SAME result instead of a second check-in (E-27). It names an HTTP CALL, not anything in the world |
| `checkIn` (`ci-1f9a07`) | the SERVICE, when it accepts | from check-in to check-out | **the PRESENCE record**: this trainee is at this station holding these replicas. The check-out names it; the instructor's IOS lists open check-ins; a held replica points to it (`heldBy`) |
| `session` (`s-7e21c4`) | the SERVICE | from log-in to log-out | **the AUTHENTICATION**: what the station flow's calls carry (data-and-rules §12). A check-in opens one; an instructor's web-app session exists without any check-in |

⇒ a retry repeats a `requestId`; one `checkIn` can see many attempts (his courses on the lane); one `session` belongs to one person.

### 13.2 `DeployDevice.Replica`

✅ **Yes: the replica's unique id**, the `id` of its `replicas.json` row (the tag on the object: `"R-0417"`, `"B-V01"`), in a `FixedString32` (up to 31 bytes).
It travels with the device so that ① the SERVER stamps the created device with `ReplicaOf {id}` (recorded: the replay and the debrief say which physical
replica fired, E-31), and ② the STATION, getting the device's network id back in the answer, attaches THAT replica's adapter to it. The device TYPE
(`TkbType`) says what to create; the replica id says which physical object feeds it.

### 13.3 `kit` vs `deviceType` — two different things, and the `kit` field was the wrong coupling

| | `deviceType` (e.g. 649) | the avatar's KIT |
|---|---|---|
| what it is | the TKB type of the DEVICE entity created for the replica: its controls (trigger, MODE positions), its outputs, its `Rifle` behaviour, which weapon mount it fires (devices SD-S7, D-185) | a VARIANT of the trainee's ROLE: another **person TKB type** (Player Join S3, *"a kit is only another person TKB type on the SAME role"*), up to 3 extras per role, carrying its own WEAPON SUITE |
| it decides | HOW he aims and fires: the input side | WHAT fires: the weapon he holds, its ammunition and ballistics |
| example | 649 = the rifle device · 652 = the grenade-launcher device (placeholder) | the role *Rifleman* with its own type (an AR) and an extra kit carrying a grenade launcher |

⇒ **both are needed and they must AGREE**: a grenade-launcher replica drives a grenade-launcher device, which must fire a grenade launcher the avatar actually
carries.

⚠ **The flaw**: `replicas.json`'s `"kit": "AR"` named a kit by its LABEL, but kits are authored PER ROLE IN EACH SCENARIO (`KitNName`). Every scenario author
would have to name kits exactly "AR", "GL", "MG", or a replica would silently get the wrong weapon. The same fact (what the replica fires) would then live
in two places: the device type and the replica's row.

| # | decision | why |
|---|---|---|
| E-37 | ⛔ **SUPERSEDED by §19 TST-12** — ⭐⭐⭐ **the replica's `kit` field is DROPPED; the WEAPON is matched**: the device type's descriptor names the weapon CATEGORY it operates (`DeviceDefDto.Weapon`: AssaultRifle · Pistol · GrenadeLauncher · Rpg · MachineGun, beside its `WeaponMount`); the station picks the role's kit (0…3) whose person type carries a mount of that category, and sends that index as today's `Kit` byte. A device with no weapon (binoculars) keeps the role's own kit. ⛔ SUPERSEDES §3 / §9's `kit` field and E-32 ("the kit chosen by name") | ONE source of "what this replica fires": its device type; no label convention between replicas and every scenario |
| E-38 | ⭐⭐ **no matching kit ⇒ refused** with the reason (*"the role Rifleman has no kit carrying a grenade launcher"*); several replicas with weapons (a rifle AND a launcher) ⇒ the kit must carry BOTH categories | a trainee never holds a weapon his replica does not drive |
| E-39 | ⭐ **the scenario author's rule**: give each trainee role the kits for the replica kinds it should accept (the validator lists, per role, which replica kinds it can serve); `training.acceptsReplicas` (§5) is derived from that, not written by hand | the editor can show the author the gap |

```jsonc
// replicas.json row — revised (no "kit")
{ "id": "G-0003", "name": "Grenade launcher replica 3", "kind": "grenadeLauncher", "deviceType": 652, "active": true,
  "tracker": { "id": "T-40", "hub": "vive-lighthouse" }, "calibration": { … }, "driver": { … }, "version": 3 }

// the device type 652 (TKB) — names the weapon category it operates
{ "DeviceDef": { "Behavior": "Rifle", "Weapon": "GrenadeLauncher", "WeaponMount": 0, "Elements": [ … ] } }

// ⇒ for the role Grenadier of compound-clearance the station finds kit 1 (its person type carries a GrenadeLauncher mount) and sends "kit": 1
```

## 14. The CHECK-OUT flow — example *(🔒 user, `2026-11-29`: "show an example of the check-out flow")*

```mermaid
sequenceDiagram
  participant K as who checks him out (the station's Check out · the kiosk when the weapon is returned · the instructor)
  participant Sv as TrainingService
  participant F as station flow (lane-3-pc)
  participant W as world
  participant D as deploy server
  participant IO as DevicePanelIoBinding
  K->>Sv: POST /api/v1/checkins/ci-1f9a07/checkout {reason}
  Sv-->>F: the station's pending WaitCheckInAsync completes: CheckedOut {ci-1f9a07}
  alt he is in a running scope (an episode at his site, or the scenario's evaluation)
    F->>W: close HIS evaluation instance (stations §6 E-18: reason "left the lane")
    W-->>F: his instance closed — the root's state (final GO stays GO, else Aborted)
    F->>Sv: RecordAttemptAsync(draft) via the spool
  end
  F->>IO: Detach(device 80113) — the replica stops feeding it
  F->>D: DeployRequestTopic {stationNodeId 3, Leave: true}
  D->>W: release and remove his man, and the devices equipped for him
  D-->>F: DeployStatusTopic {accepted}
  Sv->>Sv: replicas freed (R-0417) · the check-in closed · his session ended
  F->>F: the station returns to its idle screen (T1)
```

```jsonc
// 1. the request — from the station's own Check out button (the session's token), or the kiosk, or an instructor
POST /api/v1/checkins/ci-1f9a07/checkout
{ "reason": "returned the weapon" }

// 2. the station flow's pending call completes with
{ "event": "checkedOut", "checkIn": "ci-1f9a07", "by": "armoury-kiosk-1", "reason": "returned the weapon" }

// 3. the response — after the station confirmed (the attempt recorded or spooled, the man removed)
200 OK
{ "checkIn": "ci-1f9a07", "checkedOutUtc": "2026-11-29T15:12:08Z",
  "released": ["R-0417"],
  "attempt":  { "id": "c7e1…", "outcome": "Aborted", "reason": "left the lane" },   // only when he left a running scope; a GO already final stays GO
  "session":  "ended" }
```

| # | decision | why |
|---|---|---|
| E-40 | ⭐⭐ **check-out runs IN ORDER**: close his evaluation (and record the attempt) → detach the replicas → the deploy `Leave` (his man and his devices removed) → the replicas and the check-in released in the service. The kiosk's answer waits for the station's confirmation (≤ 10 s), else it answers *"pending at the station"* and the service completes it when the station reports | an attempt is never lost to a man removed first |
| E-41 | ⛔ **REVISED by §19 TST-15** — ⭐ **a station that went DOWN** (no confirmation): the service releases the replicas after a timeout and marks the open attempt **Abandoned** (data-and-rules §5.6) | a physical weapon must not stay "held" by a dead PC |

## 15. The WEAPON and its AMMUNITION — what is fixed where, what the trainee is issued, how he switches *(🔒 user, `2026-11-29`)*

> *"please explain again how we define the weapon parameters, like weapon type and ammunition type used … how do we allow the trainee to switch ammunition?
> … some kind of launchers can be fed by different type of ammunition. In such a case, the device likely needs to have an indication what kind of ammunition
> is currently loaded. In case of small arms, we likely define the munition type up front together with the weapon type. Because the weapon replica might not
> support any identification of the ammunition. It might at most detect whether the magazine is inserted or not. Also, how do we define how many rounds we have
> in a magazine and how many magazines the trainee is given for his training session? I think this all needs to be the parameter of the weapon passed when
> checking in."*

**INVENTORY (§15):** `WeaponSuiteDto.cs:60-110, :236-252` (`WeaponMountDto`: `MagazineSize`, `ReloadSeconds`, `AmmoGuid`, `TracerAmmoGuid` / `TracerEvery`,
`Loadout: List<AmmoLoadDto {AmmoGuid, Rounds}>` up to 4 types, the first loaded at spawn; `InitialAmmunition` = the total carried) · `AmmoLoadout.cs:7-40`
(runtime: `Count`, `Loaded`, `SwitchRemaining`, `Ammo0…3` / `Rounds0…3`; on the mount, brain-owned, recorded) · `Magazine.cs:6-41` (`WeaponState.Ammo` = the
total, `MagazineRounds`, `MagazineSize`, `ReloadSecondsRemaining`; an emptied magazine starts the reload AUTOMATICALLY) · `AmmoChoice.Cycle` (the operator's
`AmmoSeq` press moves to the NEXT round, costing one reload) · Player Join §5 (*"a kit as AmmoLoadout overrides — a loadout system, rejected"* for the game).

| the design rests on | code — how it IS |
|---|---|
| the WEAPON and its POSSIBLE ammunition are TKB data on the kit's weapon mount: the default munition, magazine size, reload time, and for a multi-round weapon up to 4 munition types with a count each | ✅ `WeaponMountDto` |
| at run time the weapon keeps the TOTAL, the rounds in the magazine, a running reload, and (multi-round) the loaded type and the count of each | ✅ `WeaponState`, `AmmoLoadout` |
| a reload is AUTOMATIC when the magazine empties | ✅ `Magazine.Spend` |
| an operator can already switch the round: one press = the NEXT type, one reload | ✅ `AmmoSeq` → `AmmoChoice.Cycle` |
| ⛔ nothing ISSUES a different number of rounds or magazines per run; nothing reloads ON DEMAND; nothing selects a type BY INDEX; no device shows the loaded round | ⛔ none |

```mermaid
graph TD
  TKB["① TKB — the WEAPON: the kit's mount<br/>category · default munition · magazine size · reload time · the munitions it CAN take (Loadout)"]
  RUN["② the RUN's ISSUE — the course or scenario training block<br/>munitions · rounds per magazine · magazines (the course of fire decides: 3 × 5 rounds)"]
  CI["③ the CHECK-IN — optional OVERRIDE by an instructor<br/>(an extra magazine) · the replica's CAPABILITIES (magazine sensing, ammo selector)"]
  W["the weapon at spawn / at each attempt start<br/>WeaponState + AmmoLoadout set from the ISSUE"]
  DEV["the device — shows the loaded round, rounds in the magazine, magazines left<br/>takes the trainee's SELECT and the replica's MAGAZINE in / out"]
  TKB --> W
  RUN --> W
  CI --> W
  W --> DEV
  DEV -->|select a round · reload on magazine in| W
```

*What the picture shows that prose hid: three layers decide the weapon, each owning what it knows. The TKB knows what the weapon IS and CAN take. The course
knows what a trainee is ISSUED for this exercise. The check-in knows what this physical replica can SENSE, plus an instructor's exception. The device then
mirrors the weapon both ways: it shows the state, and it carries the trainee's choices and the replica's magazine back in.*

| # | decision | why |
|---|---|---|
| W-1 | ⭐⭐⭐ **the WEAPON TYPE and the munitions it CAN take are TKB**, on the kit's weapon mount (category, default `AmmoGuid`, `MagazineSize`, `ReloadSeconds`, `Loadout` of up to 4 types). The replica's device type names the weapon CATEGORY (§13 E-37), and the kit carrying it is matched | the weapon's physics stay one definition |
| W-2 | ⭐⭐⭐ **the ISSUE belongs to the RUN, not to the check-in**: the course's (or scenario's) training block declares `issue`: for each munition its rounds per magazine and the number of magazines. A course of fire decides the ammunition (*"3 strings of 5"*), and one check-in runs MANY courses with different issues. Applied when he is outfitted and again at each attempt's start (an episode resets him, data-and-rules §15) | 🔒 user (*"how many rounds in a magazine and how many magazines"*); ⚠ the lean differs from *"all a parameter of the weapon passed when checking in"*: the check-in carries the REPLICA's capabilities and an instructor's override (W-3), the course carries the issue |
| W-3 | ⭐⭐ **the check-in may OVERRIDE the issue** (an instructor's exception: an extra magazine, a different munition the weapon can take) and declares the replica's CAPABILITIES from its row: `senses: ["magazine"]` (the replica detects a magazine in or out), `selector: "ammo"` (it has a physical ammo selector) | the replica differs, not the exercise |
| W-4 | ⭐⭐ **rounds per magazine × magazines** map onto the existing model: `WeaponState.MagazineSize` := the issued rounds per magazine (5 for a 5-round string, even in a 30-round replica), `Ammo` := rounds × magazines; a multi-round weapon's `AmmoLoadout` gets each type's issued count. ⚠ Magazines of DIFFERENT sizes in one issue are not modelled (uniform per munition) | the built magazine rule (`Magazine`), no second model |
| W-5 | ⛔ **REVISED by §19 TST-13** (the man's brain reads the device's Magazine) — ⭐⭐ **SMALL ARMS: the munition is fixed by the issue** (5.56 ball, with its tracer mix from the mount); the replica cannot identify a round. **Reload**: a replica that SENSES its magazine reloads on the trainee's real action: the device's `Magazine` switch going out → in starts the reload (`WeaponReload` on his weapon, the existing reload time); the automatic reload is OFF for a human-aimed weapon with magazine sensing. Without sensing: the automatic reload stays, or a `Reload` element (button) asks for it | 🔒 user (*"it might at most detect whether the magazine is inserted or not"*) |
| W-6 | ⭐⭐ **LAUNCHERS with several munitions: the trainee SELECTS** the round — the device type has an `AmmoSelect` element (a SWITCH whose positions name the munitions of the weapon's `Loadout`, or a button stepping them). The rifle behaviour turns a new position into **`AmmoChoice.Select(index)`** (a new sibling of `Cycle`: go to THAT type, one reload). A replica with a physical selector maps it to the element (W-3); without one, the HUD's virtual panel button does (the same element, devices D-138) | one path for the switch; the existing reload cost |
| W-7 | ⭐⭐ **the device SHOWS the weapon's state**: its panel outputs carry `LoadedAmmo` (the round's short name as a text line), `RoundsInMagazine`, `MagazinesLeft`, `Reloading` (a lamp), read by the rifle behaviour from his weapon (a declared read of the carrier's mount: `WeaponState`, `AmmoLoadout`). The HUD draws them; a replica with a display or LEDs gets them through `driver.outputs` | 🔒 user (*"the device likely needs to have an indication what kind of ammunition is currently loaded"*) |
| W-8 | ⭐ **every shot record carries the munition** (`AimedShot` gains `Ammo`), so a debrief and a summary can count rounds per type and "rounds per hit" per munition | the "right round" indicator (`AmmoSuitability`) needs it |

```jsonc
// ② the course's ISSUE (in its training block) — a 3 × 5 grouping course, and an RPG course with two munitions
"issue": [ { "weapon": "AssaultRifle", "ammo": "5.56x45-ball", "roundsPerMagazine": 5, "magazines": 3 } ]
"issue": [ { "weapon": "Rpg", "ammo": "rpg-heat", "rounds": 2 }, { "weapon": "Rpg", "ammo": "rpg-he", "rounds": 2 } ]   // single-shot: rounds, no magazines

// ③ the check-in — the replica's capabilities come from its row; the instructor's override is explicit
{ "station": "lane-3-pc", "trainee": { "militaryId": "CZ-104-88213" }, "replicas": ["R-0417"],
  "issueOverride": [ { "weapon": "AssaultRifle", "magazines": 4 } ] }                 // optional: one extra magazine for this trainee

// replicas.json — the capabilities on the replica's row
{ "id": "R-0417", "kind": "rifle", "deviceType": 649, "senses": ["magazine"], "driver": { "inputs": { "button0": "Trigger",
  "switch0": { "element": "Mode", "positions": { "0": "Safe", "1": "Single", "2": "Auto" } },
  "switch1": { "element": "Magazine", "positions": { "0": "Out", "1": "In" } } } } }
{ "id": "A-0001", "kind": "rpg", "deviceType": 653, "senses": [], "driver": { "inputs": { "button0": "Trigger", "button1": "Arm" } } }   // no selector: the HUD's AmmoSelect

// the device's panel outputs (what the HUD and a replica display show)
{ "LoadedAmmo": "HEAT", "RoundsInMagazine": 1, "MagazinesLeft": 3, "Reloading": false }
```

| what this exposed | lean |
|---|---|
| ⚠ an issue whose munition the weapon cannot take (a course issuing HE to a rifle) | ⭐ a load-time validator error on the course; a check-in override likewise refused with the reason |
| ⚠ the AI and the game keep the TKB's loadout (Player Join §5 rejected loadout overrides for the GAME) | ⭐ the issue applies only to a TRAINEE's weapon (a man with `TraineeOf`); the game is unchanged |
| ⚠ the trainee's real reload is slower or faster than `ReloadSeconds` | ⭐ with magazine sensing the reload completes on the magazine going back IN (the real action decides), not on the timer |

## 16. Free-form DEVICE PARAMETERS — JSON from the replica and the check-in, into the device's behaviour *(🔒 user, `2026-11-29`)*

> *"And these are the parameters of the device. So maybe the check-in might need to support some JSON or something which allows us to define whatever
> parameters we need."*

**INVENTORY (§16):**
- `DeviceTickSystem.cs:69-75` (a device's behaviour is STARTED from `DeviceInfo.Behavior` with params **`"{}"`**) and `:99-101` (`RequestRestart(entity, name, json)` exists).
- `BehaviorIngressSystem.AssignNow(world, entity, name, json, origin)` (any behaviour takes a JSON params object).
- `[ParamsDto]` structs + `StepRunner.CheckArgs` (STRICT validation at assignment: an unknown property or an unreadable value THROWS; the runtime seeding stays a lenient overlay, CE-4163).
- Layered params and presets (`DESIGN_Scenario_Macros.md` §2.1, §4: SR-27…SR-32).
- `DeployRequestTopic` (`[DdsManaged] string RequestId`: a managed string on the wire is already used).
- Coverage could not be checked.

| the design rests on | code — how it IS |
|---|---|
| every behaviour takes a JSON params object, declared by a `[ParamsDto]` struct, validated strictly at assignment | ✅ `AssignNow`, `CheckArgs` |
| a device's behaviour is started with EMPTY params today | ✅ `DeviceTickSystem.cs:75` |
| layering (a type's defaults ← an instance's values ← a run's override) is an existing pattern | ✅ Macros SR-27…SR-32 |
| a deploy request may carry a managed string | ✅ `RequestId` |

```mermaid
graph LR
  A["① the device TYPE (TKB)<br/>the behaviour's ParamsDto defaults"] --> M
  B["② the REPLICA's row<br/>replicas.json: params — this physical object (its calibrated zero, its recoil output)"] --> M
  C["③ the CHECK-IN<br/>params per replica — this trainee / this session (an instructor's choice)"] --> M
  M["the merged JSON<br/>validated STRICTLY against the behaviour's ParamsDto"] --> D["DeviceParams on the device<br/>(managed, immutable, set once)"]
  D --> T["the device tick starts its behaviour WITH it<br/>(instead of {})"]
```

*What the picture shows that prose hid: there is no new parameter system. The device's behaviour already declares what it accepts. The replica and the
check-in only add LAYERS of JSON over the type's defaults, and the strict validation that every behaviour gets refuses a typo before the trainee is ever
spawned.*

| # | decision | why |
|---|---|---|
| E-42 | ⭐⭐⭐ **device parameters ARE the device behaviour's params**: the rifle behaviour (and every device behaviour) declares a `[ParamsDto]` of what it accepts (zero range, reticle, trigger smoothing, recoil output on / off, steadiness window …); the device tick starts it with the merged JSON instead of `"{}"` | 🔒 user (*"some JSON … whatever parameters we need"*); the existing params machinery, no second one |
| E-43 | ⭐⭐ **three layers, the later winning**: the device TYPE's defaults (the DTO's) ← the REPLICA's row (`replicas.json` `params`: what belongs to this physical object) ← the CHECK-IN's `params` for that replica (this trainee, this session). Merged as a JSON overlay (object fields replace; arrays replace whole) | the macros' layering pattern (SR-27…SR-32) |
| E-44 | ⛔ **SUPERSEDED by §19 TST-14** — ⭐⭐ **validated STRICTLY before he is spawned**: the merged JSON goes through `CheckArgs` against the behaviour's DTO when the station receives the check-in. An unknown field or a bad value refuses the check-in with the sentence (*"R-0417: params: unknown field 'zeroRang' — did you mean 'zeroRange'?"*), and the station reports it back to the service and the kiosk | a typo must fail at the counter, not silently on the lane |
| E-45 | ⭐ **the JSON travels on the deploy request** as one APPENDED managed string per device (`DeployDevice.ParamsJson`, like `RequestId`); the server stores it on the device as **`DeviceParams`** (a managed `record` with the JSON, `init`-only: set once at creation, so it is recorded at keyframes only — CLAUDE.md NEW COMPONENTS) | the existing wire shape; immutable by construction |
| E-46 | ⭐⭐ **device params ≠ the weapon's ISSUE**: params tune the DEVICE (how he aims and fires); the ammunition he is ISSUED stays the weapon's (§15 W-2: the course's issue, and the check-in's `issueOverride`) | two owners: the device entity and the man's weapon mount |
| E-47 | ⭐ **the service can check the shape early**: the engine exports each device behaviour's params as a JSON schema (generated from the `[ParamsDto]`, seeded with the TKB under `training/schemas/devices/<type>.json`), and the service checks a check-in against it before answering; the station's `CheckArgs` remains the authority | an immediate answer at the kiosk; one source (the DTO) |

```jsonc
// replicas.json — layer ②: what belongs to this physical replica
{ "id": "R-0417", "kind": "rifle", "deviceType": 649, "senses": ["magazine"],
  "params": { "zeroRangeM": 300, "recoilOutput": true, "triggerDebounceMs": 8 },
  "driver": { … }, "version": 5 }

// the check-in — layer ③: per replica, for this trainee / session
{ "station": "lane-3-pc", "trainee": { "militaryId": "CZ-104-88213" },
  "replicas": [ { "id": "R-0417", "params": { "zeroRangeM": 100, "reticle": "dot" } } ],     // the bare string "R-0417" stays accepted (no params)
  "issueOverride": [ { "weapon": "AssaultRifle", "magazines": 4 } ] }

// ⇒ merged and validated against the rifle behaviour's ParamsDto:
{ "zeroRangeM": 100, "reticle": "dot", "recoilOutput": true, "triggerDebounceMs": 8 }        // + the DTO's defaults for everything else

// the deploy request carries it per device (appended):
"devices": [ { "tkbType": 649, "replica": "R-0417", "seat": -1,
               "paramsJson": "{\"zeroRangeM\":100,\"reticle\":\"dot\",\"recoilOutput\":true,\"triggerDebounceMs\":8}" } ]

// a refused check-in (E-44)
409 { "refusal": { "code": "DeviceParamsInvalid", "message": "R-0417: params: unknown field 'zeroRang' — did you mean 'zeroRange'?",
                   "details": { "replica": "R-0417", "field": "zeroRang" } } }
```

| what this exposed | lean |
|---|---|
| ⚠ the rifle behaviour's DTO must exist before params can be validated (today devices start with `{}`) | ⭐ each device behaviour gains its `[ParamsDto]` when its slice is built; binoculars (slice 1) gets one with what it already reads from the TKB (its magnification steps), proving the path with B-V01 |
| ⚠ params that CHANGE mid-session (an instructor switches the reticle) | ⭐ a new `DeviceParams` value (a new immutable record) and a behaviour restart (`RequestRestart` with the new JSON) — the existing restart path |

## 17. CABINS — several trainees, ONE vehicle, a device per crew position *(🔒 user, `2026-11-29`)*

> *"Will this mechanism support also cases when we are training, for example, driving a vehicle, where the training station is basically a cabin with steering
> wheel and pedals and dashboard … check-in using his military ID, which basically creates his avatar and likely also the vehicle he's going to drive, and
> seats him as a driver … the second trainee comes, checks in for another role in the vehicle, and his avatar gets created and seated inside the vehicle on the
> seat corresponding to his role. … What device the vehicle is represented by? … one vehicle … represented by multiple devices. Device for driver seat, device
> for gunner seat … the devices need to somehow know that they belong to one single vehicle entity … check-in from multiple trainees for the same cabin does
> not create multiple virtual vehicle entities … the first check-in does, and the second check-in for the same vehicle reuses that vehicle."*

**INVENTORY (§17):**
- `NedTkbCatalog.cs:263-275` (`ObserverSeats`: a vehicle SEAT with `Role = Station`, `Accepts = Device`, `OperatedBy = 6`, **`StartWith = Device_LaserRangefinder`**: a device created WITH the vehicle at its station and operated from another seat).
- `SeatDto` / `SeatRole` (Driver, Commander, Station, Passenger …).
- `OperatorControlBehavior.cs:100-115` (*"a RIDER: the possession takes his frames while the station drives his vehicle"*).
- `ManualDrive` (`Forward` = throttle / brake, `Steer` for a vehicle).
- Player Join D-12 (*"a crew seat is a seat slot"*: a player deploys into a PLACED vehicle's seat).
- The scenario verb `SetVehicleLights` (§8 verbs).
- devices §3.13f (the CONTROL UNIT pattern: a device writes a control component on ITSELF and the driven entity reads it — RWS, launcher box).
- Coverage could not be checked.

| the design rests on | code — how it IS | design |
|---|---|---|
| a vehicle's seat can be a STATION that STARTS WITH a device and is OPERATED from a crew seat | ✅ `SeatDto.StartWith`, `OperatedBy` (the observer HMMWV) | ✅ devices D-164 ② (a device at a vehicle station) |
| a possessed crew member's frames drive his VEHICLE (throttle, steer) through `ManualDrive` | ✅ `OperatorControlBehavior.cs:110-115` | ✅ Entity Control §8 |
| a player can deploy into a PLACED vehicle's crew seat | ✅ D-12 (S1) | ✅ Player Join |
| a device that operates another entity writes its control on ITSELF; the driven entity reads it | ✅ the RWS / launcher control units (SD-S4c) | ✅ devices §3.13f |
| ⛔ no device type drives a VEHICLE; no hardware is bound to a cabin POSITION; nothing guarantees one vehicle per cabin | ⛔ none | — |

```mermaid
classDiagram
  direction LR
  class CabinStation { <<stations.json kind cabin>> Id · Node · Vehicle: type + spawn per scenario, or a PLACED vehicle key · Positions[] }
  class CabinPosition { seat station node+seat · VehicleSeat role (Driver · Gunner · Commander) · Hardware: driver + inputs → the device's elements }
  class Vehicle { <<ONE per cabin per run>> its crew seats · its seat DEVICES created WITH it (StartWith) · CabinOf cabinId }
  class DriverControls { <<new device type>> Steering · Throttle · Brake · Clutch · Gear · dashboard buttons (Engine, Lights, Horn) → writes DriveControl on ITSELF }
  class DesignatorControls { <<BUILT — the laser designator, TKB 643, S5c>> POWER · LASE · CODE · RANGE · its look relative to the mount }
  class Trainee { his man, seated in his position's vehicle seat · TraineeOf }
  CabinStation *-- CabinPosition
  CabinStation ..> Vehicle : owns, for the run
  Vehicle *-- DriverControls : at the driver station
  Vehicle *-- DesignatorControls : at the device station the gunner seat operates
  CabinPosition ..> DriverControls : its hardware attaches here (Driver position)
  CabinPosition ..> DesignatorControls : (Gunner position)
  Trainee ..> CabinPosition : checked in for
```

*What the picture shows that prose hid: in a cabin the DEVICES belong to the VEHICLE, created with it at its crew stations, because they are part of the
vehicle, not of a person. The HARDWARE belongs to the CABIN position: the wheel and pedals are bolted into the driver position whoever sits there. The trainee
brings only himself (and any personal replica), and is seated in the vehicle seat of the position he checked in for.*

```mermaid
sequenceDiagram
  participant K1 as check-in 1 (Pvt. Král → cabin-2, Driver)
  participant K2 as check-in 2 (Pvt. Dvořák → cabin-2, Gunner)
  participant D as deploy server
  participant W as world
  participant P1 as cabin-2 seat 1 (driver position)
  participant P2 as cabin-2 seat 2 (gunner position)
  K1->>D: DeployRequest {trainee Král, vehicle {cabin "cabin-2", type 120, spawn @Motorpool}, vehicleSeat Driver}
  D->>D: cabin-2 has NO vehicle this run
  D->>W: spawn the vehicle 120 at @Motorpool (its seat devices created with it: DriverControls, DesignatorControls) · CabinOf "cabin-2"
  D->>W: spawn Král EMBARKED in the driver seat
  D-->>P1: status {unit Král, vehicle 90011, the driver seat's device 90012}
  P1->>W: possess Král · Attach(90012, wheel + pedals adapter)
  K2->>D: DeployRequest {trainee Dvořák, vehicle {cabin "cabin-2", …}, vehicleSeat Gunner}
  D->>D: cabin-2 ALREADY has vehicle 90011 (alive) ⇒ reuse
  D->>W: spawn Dvořák EMBARKED in the gunner seat of 90011
  D-->>P2: status {unit Dvořák, vehicle 90011, the gunner seat's device 90013 (the designator)}
  P2->>W: operate 90013 · Attach(90013, gunner handles adapter)
```

*What the picture shows that prose hid: the vehicle is created by the FIRST request that needs it and found by the second, because the ONE deploy server keys
it by the CABIN. Both trainees' requests go through that single serial server, so two check-ins arriving together can never make two vehicles.*

| # | decision | why |
|---|---|---|
| E-48 | ⭐⭐⭐ **a CABIN is a station of kind `cabin`** whose POSITIONS are seat stations of its node (Player Join §12 seats); each position names the VEHICLE SEAT it occupies (Driver, Gunner, Commander …) and its fixed HARDWARE (a driver and an input map onto the seat device's elements, as a replica's `driver.inputs`, §9). A check-in for a cabin names the POSITION (or the role, the service picks a free one) | 🔒 user; the cabin's hardware is the cabin's, not a person's |
| E-49 | ⭐⭐⭐ **the crew DEVICES belong to the VEHICLE**: a cabin-capable vehicle type declares, per crew station, the device it STARTS WITH (`SeatDto.StartWith`, as the observer HMMWV's rangefinder) and the seat that OPERATES it (`OperatedBy`). They are created WITH the vehicle, once, and survive a change of crew | 🔒 user (*"the devices need to somehow know that they belong to one single vehicle entity"*): they ARE parts of it |
| E-50 | ⛔ **REVISED by §19 TST-10** (cabins OPERATE their seat devices; no frame fallback) — ⭐⭐ **a new device type `DriverControls`** (steering, throttle, brake, clutch, gear, dashboard buttons) whose behaviour writes a **`DriveControl`** on ITSELF (the control-unit pattern, §3.13f); the vehicle takes its `ManualDrive` from its driver station's device when that device is operated, and from the driver's station frame otherwise (one path, as the rifle device replaces the frame's aim, devices D-186). Dashboard buttons reach the vehicle through the existing verbs (`SetVehicleLights` …). ⛔ *(was: the GUNNER position uses the RWS control unit, SD-S4c — REPLACED by §20: the second position operates the laser designator)* | 🔒 user (*"what device the vehicle is represented by?"*): one device per crew position |
| E-51 | ⭐⭐⭐ **ONE vehicle per cabin per run, by construction**: the deploy request gains `Vehicle {cabin, type, spawn}` and `VehicleSeat`; the ONE deploy server keeps `cabin → vehicle`. The first request for a cabin spawns the vehicle (`CabinOf {cabin}` on it) and then the man EMBARKED in his seat; every later request for that cabin finds the vehicle and embarks into it. Serial on one server ⇒ no race | 🔒 user (*"the first check-in does, and the second check-in for the same vehicle reuses that vehicle"*) |
| E-52 | ⭐⭐ **or the scenario PLACES the vehicle**: the cabin names a placed vehicle's key per scenario (`vehicle: {placed: "@Truck1"}`), and each position deploys into its crew seat (Player Join D-12, built) | an exercise with a vehicle already in its position |
| E-53 | ⭐ **the vehicle's life**: it stays while ANY position of the cabin is occupied; when the last trainee checks out it is removed (spawned) or released (placed). Destroyed in action ⇒ its crew is down; the next request for the cabin spawns a new one | the cabin owns it, not a trainee |
| E-54 | ⭐ **each trainee is evaluated as HIMSELF**: `TraineeOf` on his man; his evaluation macro is chosen by his ROLE (`MemberEvaluation`'s per-member macro by role / designation, SR-81): the DRIVER's standards take his VEHICLE as their subject (lane keeping, speed, collisions — §13's driving indicators), the GUNNER's his shooting. One attempt each, sharing the `runId` | driving is judged on the vehicle he drives, the gunnery on the gunner |

```jsonc
// stations.json — a two-position cabin
{ "id": "cabin-2", "name": "Vehicle cabin 2", "kind": "cabin", "node": "cabin-2", "active": true,
  "vehicle": { "type": 120, "spawn": { "training/driving/convoy-route": "@Motorpool" },     // spawn one per run …
               "placed": { "training/driving/checkpoint-drill": "@Truck1" } },             // … or take a placed one, per scenario
  "positions": [
    { "seat": 1, "vehicleSeat": "Driver",
      "hardware": { "type": "wheel-usb-hid", "usb": { "vendorId": "0x046D", "productId": "0xC24F" },
                    "inputs": { "axis0": "Steering", "axis1": "Throttle", "axis2": "Brake", "axis3": "Clutch",
                                "switch0": { "element": "Gear", "positions": { "0": "R", "1": "N", "2": "1", "3": "2", "4": "3" } },
                                "button3": "Engine", "button4": "Lights", "button5": "Horn" } } },
    { "seat": 2, "vehicleSeat": "Gunner",                                            // §20: operates the vehicle's laser designator
      "hardware": { "type": "handles-usb-hid", "usb": { … }, "inputs": { "axis0": "Traverse", "axis1": "Elevation", "button0": "Lase", "button1": "Power", "button2": "Code", "button3": "Range" } } } ],
  "checkIn": { "screen": true, "external": ["ios-instructor"], "maxTrainees": 2 }, "version": 1 }

// a check-in for a cabin position
{ "station": "cabin-2", "trainee": { "militaryId": "CZ-104-88213" }, "position": "Driver" }

// the deploy request it produces (appended fields)
{ "requestId": "dr-c1", "stationNodeId": 65557 /* cabin-2 = node 21 | 1 << 16 */, "side": "Friend", "unitNetId": -70015 /* role Driver */,
  "trainee": "7f3c…", "vehicle": { "cabin": "cabin-2", "type": 120, "spawnNetId": 61201 /* @Motorpool */ }, "vehicleSeat": "Driver",
  "deviceCount": 0 }                                                                       // the seat's device is the VEHICLE's, not his
```

| what this exposed | lean |
|---|---|
| ⚠ the driver position's hardware must attach to a device the station does not create (the vehicle's) | ⭐ the status answer returns the seat device's network id (E-30's device list carries it as the VEHICLE's device for that seat); the position attaches to it |
| ⚠ a cabin occupied by ONE trainee in a vehicle that needs a crew of two | ⭐ an AI fills the empty crew seat if the scenario allows (`crewFill: "ai"`), else the vehicle waits (the driver can still drive) |
| ⚠ `DriveControl` vs the station frame both trying to drive | ⭐ the device wins while it is OPERATED (it has a live adapter); the frame drives only a vehicle with no operated driver device (the FPS test mode) — one input at a time, as D-186 |

## 18. A CABIN check-in — examples *(🔒 user, `2026-11-29`: "show an example of the check-in for a cabin")*

### 18.1 The driver checks in (the cabin is empty)

```http
POST /api/v1/checkins
Authorization: Bearer <the instructor's IOS credential>

{ "requestId": "3d8e…-01", "station": "cabin-2",
  "trainee":   { "militaryId": "CZ-104-88213" },
  "position":  "Driver",                         // a cabin position (or "role": "Driver" ⇒ any free position with that vehicle seat)
  "replicas":  [],                               // a cabin's hardware is the CABIN's; he may still bring a personal replica (a rifle for a dismount)
  "params":    { "Driver": { "steeringDeadzone": 0.02, "pedalCurve": "linear" } },   // layer ③ for the POSITION's device (§16), optional
  "mode":      "instructorLed" }
```

```http
201 Created
{ "requestId": "3d8e…-01", "checkIn": "ci-77a0", "session": "s-91c2", "station": "cabin-2",
  "trainee":  { "key": "7f3c…", "militaryId": "CZ-104-88213", "displayName": "Pvt. Adam Král", "unit": "2coy" },
  "position": { "name": "Driver", "seatStation": 65557, "vehicleSeat": "Driver", "hardware": "wheel-usb-hid", "seen": true },
  "vehicle":  { "cabin": "cabin-2", "state": "none-yet" },        // created by the first DEPLOY that needs it (E-51)
  "state":    "ready", "checkedInUtc": "2026-11-29T09:00:14Z" }
```

### 18.2 The gunner checks in (the same cabin)

```http
POST /api/v1/checkins
{ "requestId": "3d8e…-02", "station": "cabin-2", "trainee": { "militaryId": "CZ-104-88190" }, "position": "Gunner", "mode": "instructorLed" }

201 Created
{ "requestId": "3d8e…-02", "checkIn": "ci-77a1", "session": "s-91c3", "station": "cabin-2",
  "trainee":  { "key": "9e07…", "militaryId": "CZ-104-88190", "displayName": "Pvt. Jan Dvořák", "unit": "2coy" },
  "position": { "name": "Gunner", "seatStation": 131093, "vehicleSeat": "Gunner", "hardware": "handles-usb-hid", "seen": true },
  "vehicle":  { "cabin": "cabin-2", "state": "alive", "netId": 90011 },   // already spawned for the driver: he joins it
  "state":    "ready", "checkedInUtc": "2026-11-29T09:01:40Z" }
```

### 18.3 Refused — the position is taken

```http
409 Conflict
{ "requestId": "3d8e…-03",
  "refusal": { "code": "PositionTaken",
               "message": "The Driver position of cabin-2 is taken by Pvt. Adam Král since 09:00.",
               "details": { "station": "cabin-2", "position": "Driver", "heldBy": "CZ-104-88213" } } }
// also: UnknownPosition · PositionHardwareNotSeen ("the wheel of cabin-2 is not connected") · CabinFull
```

### 18.4 The deploy requests and answers that follow (when the instructor's scenario is Live)

```jsonc
// the driver position (cabin-2 seat 1)
{ "requestId": "dr-c1", "stationNodeId": 65557, "side": "Friend", "unitNetId": -70015 /* role Driver */,
  "trainee": "7f3c…", "vehicle": { "cabin": "cabin-2", "type": 120, "spawnNetId": 61201 /* @Motorpool */ }, "vehicleSeat": "Driver",
  "deviceCount": 0, "seatDeviceParamsJson": "{\"steeringDeadzone\":0.02,\"pedalCurve\":\"linear\"}" }

{ "stationNodeId": 65557, "requestId": "dr-c1", "accepted": true,
  "unitNetId": 80301,                               // Král, embarked in the driver seat
  "vehicleNetId": 90011, "vehicleCreated": true,    // ⭐ the FIRST request for cabin-2 made the vehicle
  "seatDeviceNetId": 90012,                         // the vehicle's DriverControls at the driver station: the position attaches its wheel here
  "deviceCount": 0 }

// the gunner position (cabin-2 seat 2)
{ "requestId": "dr-c2", "stationNodeId": 131093, "side": "Friend", "unitNetId": -70016 /* role Gunner */,
  "trainee": "9e07…", "vehicle": { "cabin": "cabin-2", "type": 120, "spawnNetId": 61201 }, "vehicleSeat": "Gunner", "deviceCount": 0 }

{ "stationNodeId": 131093, "requestId": "dr-c2", "accepted": true,
  "unitNetId": 80302, "vehicleNetId": 90011, "vehicleCreated": false,   // ⭐ the SAME vehicle, reused
  "seatDeviceNetId": 90013,                                              // the vehicle's laser designator, operated from the gunner seat (§20)
  "deviceCount": 0 }
```

| # | decision | why |
|---|---|---|
| E-55 | ⭐⭐ **a cabin check-in names a POSITION** (or a role); the response reports the position's seat station, its hardware and whether it is SEEN, and the cabin's vehicle state (`none-yet` · `alive` with its id) | the kiosk / IOS shows *"cabin-2: Driver Král, Gunner Dvořák — vehicle ready"* |
| E-56 | ⭐⭐ **`params` in a cabin check-in are keyed by POSITION** and go to that position's SEAT DEVICE (layer ③ over the vehicle device type's defaults and the cabin position's own `params`, §16) | the seat device is the vehicle's; the tuning is the trainee's |
| E-57 | ⭐ **the deploy answer for a vehicle seat carries `vehicleNetId`, `vehicleCreated` and `seatDeviceNetId`** (APPENDED to `DeployStatusTopic`): the position attaches its hardware to the seat device it is given, never to a device it created | the device belongs to the vehicle (E-49) |
| E-58 | ⭐ **a refusal names the position and who holds it** (`PositionTaken`, `PositionHardwareNotSeen`, `CabinFull`) | the IOS re-assigns without guessing |

## 19. The second independent review, folded in *(🔒 user, `2026-11-29`)*

> *"Joining a course late — trainee to be evaluated as usual, just there will be no data from the time when he was not present · Check-out despawns the man
> for training — yes · Cabin driving — reuse possession only if it really fits; keep in mind that the vehicle's view might be shared with other participants
> (imagine a cylindrical projection screen around the cabin, watched by both driver and commander who look out of the hatch; also that possession of the
> vehicle in the cabin mode if just driver is present is not the same as possession the vehicle in FPS game mode where the driver can control the weapon
> systems if there is no gunner) · yes fold the fixes in"*

⭐ Two independent reviewers read §1–§18 and the episode model against the code (**6 + 5 blocking, 10 + 9 important**). This section answers the stations
findings; the episode / evaluation ones are `DESIGN_Training_Data_And_Rules.md` §18. **It WINS** over every earlier section here (STATUS known-rot). Verified
by the coordinator before folding:
- `SpawnArea` = `{Side, FacingDeg}` only, while `SpawnPoints.Pick` samples an outline with a 3 m clearance from anyone.
- `DeployProcessorSystem.cs:242`: an implicit role refuses any kit ≠ 0.
- `StationId.Of(20, 1)` = 65556, `Of(20, 2)` = 131092 (§12 was one seat off).
- `PossessionMode` = `Fps · Riding · Operated` (`Possession.cs:13-25`: Riding = *"its human drives a vehicle"*; Operated = *"CONTROL without a body"*).
- `MacroInsertion.cs:41-47` (no `EpisodeTag` on an inserted instance).
- `EpisodeHandlerPayload(EpisodeId, ScenarioId, IsStart)`.
- `MemberEvaluationBehavior.cs:196-202` (args hard-coded to `{subject, parent}`, heading 0).

### 19.1 Who runs what — the module diagram the review asked for

```mermaid
graph TD
  subgraph SVC["TrainingServer — or embedded in the editor"]
    TS[TrainingService<br/>check-in · sessions · attempts · replicas held]
  end
  subgraph BRAIN["the node running THE deploy server (GameplayServerPack — the editor in all-in-one)"]
    DS[DeployProcessorSystem<br/>+ trainee requests: validate the check-in, spawn, OUTFIT]
    OUT[server-side outfitting<br/>EquipAtSpawn · TraineeOf · ReplicaOf · DeviceParams · CabinOf]
    DEP[on a station's departure:<br/>close his instance · despawn · report]
  end
  subgraph STATION["each station node (TrainingClientPack)"]
    TF[TrainingFlowSystem]
    DF[DeployFlowSystem — the ONE deploy client]
    IO[DevicePanelIoBinding — the replica / cabin adapters]
    VIEW[the cabin's shared view — a vehicle eyepoint on its projectors]
  end
  TF -->|ITrainingService| TS
  TF --> DF
  DF -->|DeployRequest + CheckIn + Devices| DS
  DS --> OUT
  DS -->|validate the check-in| TS
  DS --> DEP
  DEP -->|attempt closed, replicas free| TS
  DF -->|status: man, devices, vehicle| TF
  TF --> IO
```

*What the picture shows that prose hid: everything that WRITES the world (spawn, equip, stamp, despawn) happens on the deploy server's node, which owns
what it creates. The station only asks, operates and plugs in hardware. In the all-in-one editor every box is one process, and nothing in the picture
changes.*

### 19.2 Decisions

| # | finding | decision |
|---|---|---|
| TST-1 | B2 a point spawn never resolves; lanes refuse each other | ⭐⭐⭐ `SpawnArea` gains **`Mode` (Area · Point)**, **`Role`** (an `EntityRef` to a `DeployRole`, null = any) and **`Site`** (an `EntityRef` to a `TrainingSite`), all unmanaged. `SpawnPoints.Pick` gains an EXACT-POINT branch (no random search); a point's clearance is **"no man spawned for this point still standing on it"**, never the 3 m rule. ⛔ SUPERSEDES §6's "relaxed clearance" lean and §7's `roles: [...]` list |
| TST-2 | B1 implicit roles cannot carry kits; area 0 is random | ⭐⭐ **training scenarios author `DeployRole` entities** for every trainee role (an implicit role carries one kit and exists only while a man of its type lives); the station always sends a RESOLVED spawn point (`AreaNetId 0` keeps its built meaning: any area of the side, at random). §10.4 / §11 / §12 examples corrected below |
| TST-3 | B3 DeviceEquip is an editor op | ⭐⭐⭐ **`DeviceEquip.EquipAtSpawn(world, host, type, seat, extraComponents, preAllocatedNetId)`**, a non-edit overload sharing `Equip`'s body (no undo journal, allowed while recording). The server PRE-ALLOCATES the devices' network ids (as `SpawnerOf` does for the man, CE-4266) and creates them in the SAME batch as the man, with `PresetSeatIntent{HostNetworkId, Seat}`, `ReplicaOf` and `DeviceParams` carrying their FINAL values (CLAUDE.md "add it WITH its final value"). `PendingSpawn` gains the devices; the answer waits for all (E-30) |
| TST-4 | B5 the station cannot write the man | ⭐⭐⭐ **the SERVER stamps `TraineeOf {traineeKey, checkIn, site, runId}` at creation** (in the man's creation components). ⭐ This document OWNS `TraineeOf`; it holds no attempt id (attempts live with the evaluation instance, data-and-rules §18). ⛔ SUPERSEDES every station-side "binder stamps TraineeOf" (§2, §6, §11, data-and-rules G-4b) |
| TST-5 | B4 the wire shape has no precedent | ⭐⭐⭐ **the house pattern**: `[DdsManaged] string Trainee`, `[DdsManaged] string CheckIn` (TST-8), `[DdsManaged] List<DeployDeviceWire> Devices` (`long TkbType; [DdsManaged] string Replica; [DdsManaged] string ParamsJson; sbyte Seat`), and for a cabin `[DdsManaged] string Cabin; long VehicleType; int VehicleSpawnNetId; [DdsManaged] string VehicleSeat`. The status: `[DdsManaged] List<int> DeviceNetIds; int VehicleNetId; bool VehicleCreated; int SeatDeviceNetId`. All APPENDED. ⭐ An IDL-generation rail precedes READY-TO-BUILD. ⛔ SUPERSEDES §11's `FixedString` / `[InlineArray]` structs |
| TST-6 | B6 Leave does not despawn | ⭐⭐ 🔒 **a TRAINING `Leave` (a request carrying `Trainee`) DESPAWNS his man and the devices made for him**; a game player's `Leave` keeps today's release. The cabin's vehicle follows E-53 |
| TST-7 | I3 a retry spawns a second man | ⭐⭐ the server dedups on (station, `RequestId`) and refuses a role request from a station already Playing a man (*"already deployed"*); **the training flow drives the existing `DeployFlowSystem`** (the ONE deploy client, which already waits for a server) — ⛔ never a second client |
| TST-8 | I9 an unauthenticated `Trainee` | ⭐⭐ the request carries the **`CheckIn` id**; the server accepts a trainee request only for a check-in the SERVICE confirms is open at that station (the server's node holds an `ITrainingService` client, answers cached for the check-in's life) |
| TST-9 | I2 the cabin table is session state | ⭐⭐ a cabin's vehicle is FOUND by querying the world for **`CabinOf {cabin}`** (recorded, replicated) — a failover server finds it; never a session table. The man embarks through `PresetSeatIntent{HostNetworkId, Seat}` with the vehicle's pre-allocated id, in the same batch |
| TST-10 | I1 + 🔒 user: cabin driving | ⭐⭐⭐ **a cabin is NOT `Riding`.** Riding is the game's FPS drive: the station drives the vehicle AND runs its weapons when no gunner is there. **A cabin POSITION OPERATES its seat device** (the built `PossessionMode.Operated`: control without a body); the trainee's man is spawned SEATED and is not possessed as a body. The vehicle takes its drive ONLY from its driver-station device (`DriveControl`); its gunner-station device ONLY from the gunner position (⭐ §20: that device is the laser designator); an unmanned position leaves its function unmanned (or AI crew fill, §17). The drive model gains **`Brake` (0…1) and `Gear` (sbyte)** beside `Forward` / `Steer`, read by the vehicle model when present; a clutch is later. ⛔ SUPERSEDES E-50's "the frame drives a vehicle with no operated device" for cabins (the FPS test mode stays the game's Riding) |
| TST-11 | 🔒 user: the shared view | ⭐⭐⭐ **a cabin renders ONE view from a VEHICLE EYEPOINT**, shared by every position: the devices §3v mechanism (a view shows a SOURCE — a device, a weapon sight, a cockpit), here the vehicle's eyepoint named in `stations.json` (`display: {source: {vehicleSeat: "Commander", eye: "hatch"}, channels: [{yawDeg: -60, fovDeg: 60}, {yawDeg: 0, …}, {yawDeg: 60, …}]}`) on the cabin's projectors. A position's OWN device view (the gunner's sight) goes on that position's own monitor. No trainee's head drives the shared view · ⭐ buildable design: [devices §3v-C](../devices/DESIGN_Simulated_Devices.md) (CE-4751, `2026-12-02`) |
| TST-12 | I6 an invented weapon enum | ⭐⭐ ⛔ no new enum: **the device type names the weapon MOUNT TYPE it fires** (`DeviceDefDto.WeaponMountType`, a TKB weapon id); **the SERVER** (it has the TKB and the world) picks the role's kit whose person type carries that mount, never the station from kit labels. ⛔ SUPERSEDES §13 E-37's `Weapon` category and station-side match |
| TST-13 | I5 the reload writes the weapon | ⭐⭐ **the man's brain READS the device's `Magazine` element** (the same tick-start read as `WeaponDeviceAim`, devices D-186) and reloads HIS weapon through the `Magazine` rule (a manual reload request); the device never writes the weapon. Devices §3.13g gains the `Magazine` element (D-200); `MagRelease` stays dropped (D-196). ⛔ SUPERSEDES W-5's `WeaponReload` |
| TST-14 | I7 the wrong validator | ⭐ **`BehaviorParamsValidation.Validate`** (CE-2377, unknown members disallowed): in the service (against the exported schema, E-47) and on the SERVER at spawn (the authority); the station needs no behaviour registry. ⛔ SUPERSEDES E-44's `StepRunner.CheckArgs` |
| TST-15 | I8 crash / partition | ⭐⭐ on a station's DEPARTURE (`NodeDeparted`) **the server** closes his evaluation instance (Aborted "station lost"), despawns his man and devices, and reports to the service; the service frees replicas only after the server's report or a heartbeat timeout — ⛔ never while the station's heartbeat is alive. ⛔ REVISES E-41 |
| TST-16 | I10 testability | ⭐ the device records **`DeviceInputBinding {replicaId, sourceKind}`** itself, from the source of the input events it merges (`DeviceInputSource` travels in every event) — recorded, readable by `checks.json`; **an episode recording includes its participants** (the filter: `EpisodeTag == e` OR `TraineeOf.site == e`'s site). Tracker hot-plug: a replica's events stopping make the device show *"no signal"* (the merge's hold expiry) and the station reports `ReplicaLost` to the service |
| TST-17 | minor | §12 / §17 / §18 station ids corrected (`node | seat << 16`: seat 1 = 65556 on node 20); cabin-2 is node 21. Device types 650–654 are PLACEHOLDERS, allocated from the coordinator block when built (⭐ as built: the rifle is 649 and 650 is the driver device — E-3). `B-0002` / `M-0005` join the replicas example. Devices D-189's "calibrated once per lane" moves to this document's §8 (station + spawn point) |

### 19.3 AS BUILT *(stage 5 / 8 wave 1, `exp/agg-backend` for the backend handoff, `2026-11-29`)*

| # | as built | where |
|---|---|---|
| TST-5 (CE-4731) | ✅ exactly the decided fields, appended; the device is a nested `[DdsStruct] DeployDeviceWire` (the `FeatureOverrideWire` precedent). Proven over REAL DDS (two participants, the generated marshalling) and the in-process hub | `GameplayTopics.cs`; `GameplayDeployServerTests.TheTrainingFields_RoundTripTheWire_RequestAndStatus` |
| TST-1 (CE-4728) | ✅ `SpawnArea` + `Mode` (`SpawnAreaMode` Area · Point), `Role`, `Site` (`EntityRef`s). `SpawnPoints.PickPoint`: exact position (the ground there) + `FacingDeg`; HELD while a man the server spawned for it is alive within **1.5 m** (`PointHoldM`) — the server keeps (role, man, point) in its spawn ledger, and a spawn still PENDING for the point holds it too; refusals `SpawnTaken: <point> is taken by <man>` and `SpawnRefusesRole`. A point is never drawn by the random any-area pick, and its anchor is no one standing there for the area crowd rule. ⚠ The ledger is the deploy server's session state (as the role counts already are): a failover server forgets who holds a point until that man walks off | `SpawnPoints.cs`, `DeployProcessorSystem.HandleRole` |
| TST-10 (CE-4747) | ✅ `ManualDrive.Brake` (0…1 of `MaxDecel`, on top of the drive, never through zero; held standing it keeps the car still against the drive) and `Gear` (sbyte: **0 = automatic, today's drive** — so every existing writer is unchanged; −1 R, −2 N, 1…n forward with no ratios yet). Both APPENDED to `EntityManualDrive` on the wire (the brain → muscle hop) | `ManualMotion.Vehicle`, `SimDescriptors.cs`; `CarKinematicsSystemTests.CE4747_*`, `PossessionReplicationTests` |
| TST-10 (CE-4771, ui) | ✅ **the interactive station OPERATES a cabin seat**: no body held + a man whose `CabinPosition` names the host's own station (`HrotNodeContext.OwnStation`) ⇒ an operate-only driver — his seat's eye, bound to his seat device, B / panel / device frames through the same code, never a body frame or a possess; Esc back to the map | `PossessionStation` (`OwnStation`, `EnterOperating`, `FpsCameraDriver.OperateInput`), `MapInteractionPack.AttachMapLayers(ownStation)`; rails `PossessionStationTests.CE4771_*`, `DevicesViewFrameRail.CE4771_*` (DESIGN_Scenario_Regression §16 part ② AS BUILT) |
| TST-14 / E-42 / E-45 (CE-4735) | ✅ `DeviceParams` (component **296**, a managed `sealed record` with an init-only `Json`) in the device's CREATION components; the device tick starts its behaviour WITH it (instead of `"{}"`). The deploy server checks every device's `ParamsJson` STRICTLY before anything is made, through the host's check on the `TrainingGate` (`ValidateParams` = `BehaviorParamsValidation.Validate` over its registry: the DTO read with unknown keys refused + the behaviour's validator) ⇒ `InvalidParams: <replica>: <problems>`; no check on the host ⇒ refused. Binoculars are the first device with params: `BinocularsParamsJsonDto {zoom}` (one of 5 · 7 · 10, its validator names them), the behaviour starts at that step. ⚠ **Layers**: the type's defaults (the DTO) ← the request's JSON (the station merges the replica row + the check-in, E-43) are built; ~~the plan's SCENARIO layer has NO designed shape yet (lean: a per-TYPE scenario-header block)~~ ⛔ **SUPERSEDED — DECIDED by the user 2026-11-30**: 🔒 *"It has to be per concrete device. It cannot be by general for any device of that type in scenario."* · *"Params can be per replica, but this is just another layer. the top priority one that should override everything are the params that are passed in the check-in message."* ✅ **AS BUILT (backend 2026-11-30)**: a TRAINEE's device = type default ← its replica's `params` (`ReplicaRow.Params` → `ReplicaDef.Params`, E-43 ②) ← the check-in's params FOR THAT REPLICA (the request's `Params` keyed by replica id — a cabin's by position, E-56; the scenario grammar's `replicas: [{"id", "params"}]` builds it), merged key by key in the service (`DeviceParamsLayers.ForReplica`); ⚠ **DEVIATION FIXED**: the service used to copy ONE flat `Params` onto every replica — a flat or unknown-key params is now refused `InvalidInput`. A scenario-PLACED device = type default ← its OWN entity params `"DeviceParams": {"zoom": 7}` (`DeviceParamsTranslator`, the device parameter intent; saved back on save). Validation: the deploy server for a trainee's (before he is made); the DEVICE TICK at the start of a placed one (strict; refused ⇒ it runs nothing, Error log — ⚠ not a load refusal: the load step has no TKB to name the device's behaviour). Judged by `tr-device-params-layers` | `DeviceParams.cs`, `DeviceParamsTranslator`, `DeviceParamsLayers`, `DeviceTickSystem`, `DeployProcessorSystem.ParamsProblem`, `BinocularsBehavior`; rails `CE4735_*` (2), `EquipmentRails.DeviceParams_…`, `GameplayDeployServerTests.ADevicesParams_…` ×2; scenarios `tr-device-params-layers` / `-typo` / `-range` |
| TST-12 / E-38 (CE-4736) | ✅ the SERVER picks the kit: a requested device whose type names `DeviceDefDto.WeaponMountType` ⇒ the lowest kit (0…3; an implicit role: its type) whose man's `WeaponSuiteDto` has a mount of EVERY such name; the request's kit byte is then ignored; none ⇒ `NoMatchingKit: the role <name> has no kit carrying <mounts>`, before anything is made. A device with no weapon keeps the request's kit. ⚠ **DEVIATION — the key is the mount's catalogue NAME, not "a TKB weapon id"**: measured, a man's mount carries no weapon id — `WeaponMountDto.WeaponGuid` is never set in production, and the only identity, the catalogue's `WeaponMount.WeaponType` (`"M4_Carbine"`, `"M249_LMG"`), was DROPPED by `NedTkbBuilder` ⇒ it now rides on `WeaponMountDto.WeaponType`, and `WeaponMountType` is that string. ⏳ No weapon device type exists yet (the rifle device, devices SD-S7) ⇒ `tr-checkin-no-kit` waits for it and H-2 | `DeployProcessorSystem.KitByWeapon`; rail `GameplayDeployServerTests.AWeaponDevice_PicksTheRolesKit…` |
| TST-16 (CE-4737, engine half) | ✅ `DeviceInputBinding` (component **297**, unmanaged, recorded) on every device with `ReplicaOf`: the replica id, the highest-priority source heard lately, `Heard`, `Signal` (`NoSignal` ⇔ no Replica/Tracker source heard) — written by the device tick's serial pre-pass on the device itself, on a change only (devices without a replica untouched ⇒ every `dv-*` golden unchanged). ⚠ **DEVIATION — "heard" is `DeviceInputMerge.SignalSeconds` = 2 × the encoder's heal (2 s wall), NOT the field hold (0.5 s)**: a live source that changes nothing re-sends only on its 1 s heal (D-140), so the hold would flicker *no signal* on a quiet replica. ✅ **the HUD's *NO SIGNAL* banner** — ONE projector for every replica-served device (`NoSignalHudGizmo`, in the device's HUD run beside its own HUD), mockup [`devices-hud-nosignal.svg`](../devices/mockups/devices-hud-nosignal.svg) panels 20–21 (generator `scripts/gen-devices-nosignal-mockup.py`): a 240 × 46 box at top centre, amber rim, *NO SIGNAL* amber, *replica &lt;id&gt;* (⚠ the mockup's advice line was dropped — a HUD text holds 32 bytes); the real frame matches (rendered by `DesignatorHudFrameRail` panels 20 / 21 under `xvfb-run -a`). ~~⏳ H-2 (coordinator): the FS-G6 fake-replica cue and the `ReplicaLost` report~~ ✅ **both landed** — coordinator's FS-G6 `replica` do-row + `ReportReplicaAsync(checkIn, replicaId, lost)`; backend's station-side watcher `TrainingFlow.WatchReplicas` (heard → silent ⇒ lost, silent → heard ⇒ back; never-heard is not lost). ✅ `tr-device-replica-drop` PASSES live (`DESIGN_Scenario_Regression.md` FS-G6 as-built) | `DeviceInputBinding.cs`, `DeviceInputMerge.Heard`, `DeviceTickSystem`; rails `DeviceInputBindingTests.CE4737_…` (Hrot.SimHost.Tests — ⚠ not Fdp.Toolkits.Tests: CE-3509), `NoSignalHudGizmoTests` ×3 (0 B), `DesignatorHudFrameRail` 20 / 21, scenario `tr-device-replica-drop` |
| TST-7 (CE-4732, the client half) | ✅ the ONE deploy client takes a trainee's request: `DeployFlowSystem.RequestTraining(side, role, point, trainee, checkIn, devices, kit)` sends `Trainee` · `CheckIn` · `Devices` on the request (only from Choosing); the accepted answer's `DeviceNetIds` land on the flow; its `Leave` carries the trainee (so the server despawns, TST-6) and clears him; a game `Request` carries none. ⏳ The CALLER — the station's training flow that turns a confirmed check-in into this request — is coordinator's (CE-4726, `TrainingFlowSystem`) | `DeployFlowSystem`; rail `GameplayDeployFlowTests.CE4732_ATrainingRequest_…` (both transports, red-proved) |
| TG-4 / TG-5 (CE-4732 + CE-4730, with coordinator's H-2) | ✅ `who: "trainee:<row>"` resolves: the verifier maps the row to its ACCEPTED check-in id and `EditorVerifyWorld.TraineeManById` finds the man whose `TraineeOf.CheckIn` is that id. ✅ Both training hosts read the installer's files: `TrainingHost.Stations` is an `InMemoryStationCatalog` (what rails / a grammar ADD) layered over `Equipment` (the `FileStationCatalog`); the editor's own host and each verify run's fresh host (`TrainingHostSlot.BeginRun`, over the run's seeded copy) get one; the deploy server's gate follows the slot's current host. ⏳ `tr-harness-smoke`'s *"names the trainee's man"* row waits for a man to be spawned from a scripted check-in — the station flow that sends `RequestTraining` (coordinator's CE-4726) | `EditorVerifyWorld.TraineeManById`, `ConditionBook.ManOfCheckIn`, `InMemoryStationCatalog(under)`; rail `ScenarioChecksTests.CE4732_ATraineeRow_…` (red-proved) |
| E-51 / E-53 / E-67 / TST-9 / TST-10 (CE-4750) | ✅ a trainee request carrying `Cabin` + `VehicleSeat` (+ `VehicleType`, `VehicleSpawnNetId` for the first): the server finds the cabin's ONE vehicle — its own entry this run (reused while the vehicle is still being made), else a world query for **`CabinOf` (298)** — or MAKES it (`CabinOf` with its final value, at the request's spawn point or a random area); the man gets **`CabinPosition` (299)** {his station} and `PresetSeatIntent` into his role's seat in the SAME batch; refusals `NoSuchSeat` · `SeatTaken` (occupied, or another station boarding it) · `NoVehicle`. The answer waits until he is aboard AND the device his seat operates (a station whose `OperatedBy` is his seat) is there, and carries `VehicleNetId` · `VehicleCreated` · `SeatDeviceNetId`. **E-67**: `DeviceOperators.StationOf` gives a seated man's `CabinPosition.Station` the device's Operated row when he has no body hold. **E-53**: the LAST position out (no other seated or boarding) removes a vehicle this server MADE, with the devices aboard; a found one is left. ⚠ Ids 298 / 299 are also test structs of `Fdp.Toolkits.Tests`' harness (CE-3509) — their rails live in SimHost. ✅ **the client half**: `DeployFlowSystem.RequestCabin(side, role, trainee, checkIn, cabin, vehicleSeat, vehicleType, spawn)` sends the cabin fields; on the answer the flow does NOT possess the man — it waits until ONE shared rule, `CabinSeats.HeldBy` (a body hold, or his `CabinPosition` naming the station), holds, and the server's slot uses the same rule (TakingControl → Playing, Playing → released); `VehicleNetId` / `SeatDeviceNetId` land on the flow. ⏳ the `tr-cabin-*` scenarios (need CE-4726's caller) | `DeployProcessorSystem.CabinPlace` / `Seated` / `ReleaseCabin`, `CabinOf.cs` (`CabinSeats`), `DeviceOperators.CabinStationOf`, `DeployFlowSystem.RequestCabin`; rails `GameplayDeployServerTests.ACabin_…` (both transports, incl. the slot Playing without a body), `CabinDriverControlsTests.CE4750_…`, `GameplayDeployFlowTests.CE4750_…` ✅ **AS BUILT (backend 2026-11-30, the station half): the editor's station flow sends `RequestCabin` for a check-in that names a POSITION** (`TrainingFlow`, cross-lane): the cabin's vehicle type and its spawn point per scenario path come from the station row (`StationDef.Vehicle` = `CabinVehicleDef`, the one mapping `ToStationDef`); each cabin seat is a scripted station bound to the cabin id and takes ONLY the check-in for ITS position (the position's seat number = the seat's station index). ⚠ **FIXED, found by `tr-cabin-checkin`**: `Seated` let the FIRST station a seat operates decide — the cabin gunner operates the EMPTY roof-ring mount (4) AND the designator station (7), so his answer never came; now the station carrying a device answers, and only a station whose type STARTS WITH a device is waited for. Judged by `tr-cabin-checkin` (8/8 live) |
| TST-3 / E-30 / E-31 (CE-4734) | ✅ `DeviceEquip.EquipAtSpawn(world, hostNetworkId, hostType, side, type, seat, extra, at, ref usedSeats, out components, out seat)` — the NON-EDIT form sharing `Equip`'s ONE component body (`ComponentsOf`): the seat from the man's TYPE carrier (kit 4–7 for a device), nothing journalled, nothing sent; the deploy server creates each device through its own spawner (pre-allocated id) right after the man, `PresetSeatIntent` naming his id, `ReplicaOf` (component **295**) with its final value. Every device is CHECKED before the man is made (`DeviceTypeUnknown` / `DeviceNotEquippable` refuse the WHOLE request); the answer waits for the man AND every device and carries their ids in request order; his devices join what is despawned at his check-out. ⚠ `DeviceParams` is CE-4735 | `DeviceEquip.cs`, `DeployProcessorSystem.HandleRole/ResolveSpawns`, `ReplicaOf.cs`; `GameplayDeployServerTests` (2 × 2) |
| TST-6 / TST-15 (CE-4733) | ✅ the server remembers what it made for each station's trainee (set when the man's spawn resolves). A training `Leave` (it carries `Trainee`) despawns it through the ONE network teardown (`NetworkEntityDestroy`); a game player's leave keeps today's release. On `NodeDeparted` the same despawn, then `ReportDepartureAsync(checkIn, "stationLost")` per check-in (fire-and-forget; the service frees the replicas then, never while the station lives). ✅ (`2026-11-30`) on a LOST station his evaluation instance closes "station lost" FIRST, while his man still lives — through `TrainingGate.CloseEvaluation`, which the host wires to coordinator's `TraineeEvaluation.CloseFor` (CE-4743, data-and-rules §28; the gate takes a delegate because the behaviours assembly is the hot-reload one Hrot.Gameplay does not reference). A CHECK-OUT closes nothing here — the service closes his attempt (E-29) | `DeployProcessorSystem.DespawnTraineeMade`; `GameplayDeployServerTests` (2 × 2 transports; the close red-proved) |
| TST-4 / TST-7 / TST-8 (CE-4732) | ✅ `TraineeOf {TraineeKey, CheckIn, Site, RunId}` (component **294**, unmanaged, recorded) in the man's CREATION components, stamped by the deploy server; `Site` = his spawn point's `SpawnArea.Site`; ⚠ `RunId` empty until the one id table (CE-4739). The server's trainee path: ① a RETRY (same station + `RequestId`) repeats the first answer, spawns nothing; ② a station already holding a man (pending spawn or a slot on a live unit) ⇒ `AlreadyDeployed`; ③ `ValidateCheckInAsync(checkIn, station)` asked OFF the frame (polled each tick, cached per check-in for its life) and the check-in's trainee must be the request's ⇒ else `NoCheckIn: <the service's sentence>`; ④ the ONE role path spawns him. The station map is a `TrainingGate`: an explicit BINDING (the training grammar's stations, H-2) else the files' rule (`EquipmentCatalog.StationIdOf`: the node's station, a cabin position's seat). The editor passes its gate (service = its own training host, resolved per request); ⚠ the CGF node has none yet (its service is remote, CE-4752) | `DeployProcessorSystem` (`HandleTrainee`, `PollValidations`), `TrainingGate.cs`, `TraineeOf.cs`; `GameplayDeployServerTests` (3 × 2 transports), editor `EditorDeployServerAsksItsTrainingService` |
| TST-8 / E-48 (CE-4730, the files half) | ✅ `stations.json` / `equipment/replicas.json` as RECORDS in `Hrot.Training.Contracts` (`StationsFile` · `StationDef` (+ `Kind` cabin, `Vehicle`, `Positions`) · `ReplicasFile` · `ReplicaDef` — §9's `kit` DROPPED per TST-12) and ONE `EquipmentCatalog` (by station id, by cluster NODE, by replica tag) validated as a PAIR at load (sentences naming file · row · field; a replica's `driver.inputs` checked against its device type's elements through a host-given TKB answer). ⛔ No file IO in the catalogue (`Store_OnlyTheStoreTouchesFiles`): `FromBytes` — the store or the deploy server's host reads the bytes. Dev files `training/stations.json` (desk-01, cabin-1 → TKB 122) and `training/equipment/replicas.json` (virtual binoculars, rangefinder), written through `TrainingJson`. ⏳ the check-in's deploy-server half (node id ↔ station, `ValidateCheckInAsync`) is CE-4732; the refusal scenarios need H-2 | `Equipment.cs`; `EquipmentRails` (21) |

## 20. The cabin's gunner seat operates the LASER DESIGNATOR, not a gun *(🔒 user, `2026-11-29`, R-4302)*

> *"in part 8 'The cabin' avoid working with the gun device … use another device instead for the gunner seat (laser target designator for example)"*

⭐ **It WINS over §17–§19 wherever they name the gunner's device** (the RWS control unit, the `Trigger` button, *"its weapons"*). The rest of the cabin (check-in,
one vehicle per cabin, Operated not Riding, the shared view) is unchanged.

| the decision rests on | code — how it IS | design |
|---|---|---|
| the laser designator is BUILT: POWER · LASE · CODE · RANGE, the duty cycle, the HUD panels 16–19, its own view source | ✅ `DesignatorBehavior.cs`, `DesignatorHudGizmo.cs`, TKB 643 (`NedTkbCatalog.cs:355-368`); `dv-ltd-procedure`, `dv-ltd-linked` pass | ✅ devices §3.13d S5c AS BUILT |
| a vehicle can carry a device in a STATION that a crew seat OPERATES, created with the vehicle | ✅ `SeatDto.StartWith` + `OperatedBy` — the observer HMMWV's rangefinder (`NedTkbCatalog.cs:263-275`) | ✅ devices D-1″ |
| a mounted device's look is RELATIVE TO ITS MOUNT, from its own input; the world pose walks the station | ✅ `DeviceLooks.Follow`, `DevicePoses.TryWorld` (`DevicePose.cs:52-120`) | ✅ devices D-48 |
| ⛔ nothing turns handle RATES (Traverse, Elevation) into the device's look | ⛔ `DeviceControl.Orientation` is an absolute look | — ⇒ the cabin's handles adapter integrates them (CE-4749) |

| # | decision | why |
|---|---|---|
| E-59 | ⭐⭐⭐ **the cabin vehicle type's GUNNER seat OPERATES a device station that STARTS WITH the laser designator** (TKB 643) — the observer HMMWV's shape with the designator in place of the rangefinder, and no turret weapon. The gunner position's hardware maps `Traverse` / `Elevation` onto the designator's look and its buttons onto POWER · LASE · CODE · RANGE | 🔒 user; the device is built, so stage 8 builds no new device for this seat |
| E-60 | ⭐⭐ **no change to `DesignatorBehavior`**: the cabin only MOUNTS it and feeds its input; the gunner's own monitor shows the designator's built view source and HUD | one implementation per concept (ruling 9) |
| E-61 | ⭐ **the gun control unit (devices §3.13f SD-S4c) leaves the training plan**: CE-4749 is rewritten to the designator position; the device design itself is untouched | the user's scope, not a judgement on that design |
| E-62 | ⭐⭐ 🔒 **clarified (user, same day): the concern is GUIDED AMMUNITION** — *"magazine and rifle is not an issue, this is ok, guided ammo is the problem"*. ⇒ the rifle device and its magazine (CE-4738, TST-13) stay in the plan; ⛔ no training scenario fires a guided round, and the cabin's designator scenarios only LASE (no seeker, no guided bomb, devices SD-S6b) | the designator itself is built and guides nothing unless a seeker is in the scene |

## 20a. The fire-control cabin — the RWS console on the gunner seat *(🔒 user, `2026-12-05`, R-4313, CE-4827; build-state: BUILT)*

> *"Let's use cabin with the remote weapon station."* (FC-Q10, [DESIGN_Fire_Control_Training.md](DESIGN_Fire_Control_Training.md) §11.2)

| # | decision | why |
|---|---|---|
| E-4798 | ⭐⭐⭐ **a SECOND cabin vehicle type, `Truck_HMMWV_CabinRws` = 123 ("HMMWV (cabin, RWS)")**: the designator cabin's seat indices, the roof ring (4) holding the uncrewed RWS MG, station 7 starting the RWS console (645, `OperatedBy` 3, `ControlsSeat` 4); NO laser designator; crewed `false` | the cheap paths refused (FC-Q10): 121 has a crewed gunner (`SeatTaken`); §20's 122 has a designator, not the console |
| E-4799 | ⭐⭐ **ONE definition of the shared seats**: the driver station (6) and the Commander seat (8) are `CabinDriverStation` / `CabinCommanderSeat` in `NedTkbCatalog.cs`, used by both cabins; 122 is unchanged in behaviour | ruling 9 — no copy-paste of the cabin |
| E-4800 | ⭐⭐ **`stations.json` station `cabin-fc`** = `cabin-1` with `vehicle.type` 123 and an empty `vehicle.spawn` (the fire-control scenarios add theirs); same positions (Driver, Gunner) and shared display | the check-in machinery is type-driven (`CabinPlace`); nothing else changes |
| E-4801 | ⭐ **the check-in's seat device skips a WEAPON in the ring**: `DeployProcessorSystem.Seated` takes the first DEVICE a seat operates (the RWS MG at 4 is aboard and alive but not a device) | found while building: the gunner seat now operates TWO stations, the MG's mount (4) and the console (7) |

```mermaid
classDiagram
    class Truck_HMMWV_Rws_121 {
        existing, NedTkbCatalog.cs RwsSeats
        gunner CREWED
        station 6 RwsConsole
    }
    class Truck_HMMWV_Cabin_122 {
        existing, NedTkbCatalog.cs CabinSeats
        ring 4 empty
        station 7 LaserDesignator
    }
    class Truck_HMMWV_CabinRws_123 {
        NEW, NedTkbCatalog.cs CabinRwsSeats
        ring 4 RWS MG
        station 7 RwsConsole ControlsSeat 4
        gunner seat empty
    }
    class CabinSharedSeats {
        NEW helpers
        CabinDriverStation 6
        CabinCommanderSeat 8
    }
    Truck_HMMWV_Cabin_122 --> CabinSharedSeats
    Truck_HMMWV_CabinRws_123 --> CabinSharedSeats
    Truck_HMMWV_CabinRws_123 ..> Truck_HMMWV_Rws_121 : console and MG as
```

*What the picture shows that prose hid: 123 is 121's console-and-MG pair on 122's cabin skeleton — the two cabins share one definition of seats 6 and 8 and differ only in station 7 and the ring.*

### 20a.1 Who fires the cabin's gun *(🔒 user, `2026-12-05`: "Okay, do it." — CE-8333; build-state: BUILT)*

📌 Measured first (fc-static): the console aimed and its trigger was live, but the gun never moved. Nobody in the cabin is possessed, so the ring's
controller was the HOST, and the host's brain `CabinVehicle` is an SOP, which must never fire (CE-2084).

| # | decision | why |
|---|---|---|
| E-8333 | ⭐⭐⭐ **the ring's RWS gun OPERATES ITSELF**: seat 4 of type 123 is `OperatesItself` ⇒ `WeaponSystems.ControllerOf` names the weapon, and `Embarkation.StrippedOn` leaves it `CanShoot` aboard | a real RWS: the gun has its own drives and fire control, the console commands it (devices D-149). One flag, read by the one controller rule and the one boarding rule |
| E-8334 | ⭐⭐ **a seat PRESET can start with a TASK**: `SeatDto.StartTask` (here `RemoteOperated`); `CreateEntityRequestSystem` gives the preset a pending `UnitIntent` (origin Superior) in the same place it gives a console its `ControlledEntities` (`SeatPresets.TaskOf`) | the gun is created by the preset, so nothing else could start its brain; generic — any seat may name a task |
| E-8335 | ⛔ **type 121 unchanged**: no task, no flag — its possessed gunner's `OperatorControlBehavior` works the gun; CE-2084 unchanged | the wider alternative (treat the seated trainee as possessed for weapons) changes the controller rule every gunner seat uses |
| E-8336 | ⭐ **the scripted trainee aims from the SIGHT HEAD, as the trainee's camera does** (`FpsCameraDriver.WeaponSightPose`): 📐 measured, with the gun firing, every fc-static round passed ~1 m over its truck — the script looked from the console box 1 m under the roof gun and the muscle traced that parallel line from the gun's sight, met nothing, and laid the gun on a point 1 km out | a test that aims differently from the person it stands in for proves nothing (DESIGN_Scenario_Regression §3) |
| E-8337 | ⭐⭐ **a CABIN man's site is the CABIN's spawn point's** (`DeployProcessorSystem`: the request's `VehicleSpawnNetId`, for the man who makes the vehicle and the one who finds it) — E-23 (*"the site is his spawn point's"*) for a man whose point is a seat (CE-8335) | 📐 measured: `TraineeOf.Site` was 0 for both cabin men, so a course's `members: "site"` evaluation (`TraineesAtSite`) never counted them — fc-static's hits were scored by nobody |

```mermaid
sequenceDiagram
    participant Trainee
    participant Console as RWS console (station 7)
    participant Gun as RWS MG (ring 4, OperatesItself)
    participant Dispatch as WeaponDispatcherSystem
    Note over Gun: preset made with UnitIntent RemoteOperated (StartTask)
    Trainee->>Console: look, ARM, trigger
    Console->>Console: FireControl (LayDir, Trigger, FireMode)
    Gun->>Console: RemoteOperated reads FireControl (Selected = this gun)
    Gun->>Gun: OperateWeaponWith (its own WeaponChannel)
    Dispatch->>Gun: CanShoot kept (StrippedOn) - AimAndFire runs
    Gun->>Gun: ControllerOf = the gun - SystemHold passes - rounds fired
```

*What the picture shows that prose hid: the trainee and the cabin's SOP never touch a weapon channel — the gun's own brain carries the console's order, so CE-2084 needs no exception.*

## 21. The DRIVER DEVICE and the CABIN VEHICLE's brain — buildable design for CE-4748 / CE-4749 *(backend, `2026-11-29`)*

**INVENTORY (§21)** — `scripts/cbm.sh search_graph` (`.*(DeviceDef|DeviceControl|DeviceElement|DeviceInput).*`, Class: 0 hits — these are structs) + grep:
`DroneStationBehavior.cs` (a device's logic reads `DeviceInput.Control.Axes` / presses, writes `RemoteControl` ON ITSELF) · `RemotePilotBehavior.cs` (the DRIVEN
entity's own brain reads its station's command — a declared tick-start read — and writes its OWN `ManualDrive`, `NavigationMode.Manual`) · `DeviceControl.cs`
(`DeviceAxes` 4, `DeviceSwitches` 8, `DevicePresses` 16) · `DeviceOperators.cs` (③ a vehicle station's device is operated by the occupant of its `OperatedBy` seat;
its `PossessedBy {Operated}` row follows that occupant's BODY hold) · `NedTkbCatalog.ObserverSeats` (a station that `StartWith`s a device, `OperatedBy` a crew seat) ·
`ManualDrive` + CE-4747's `Brake` / `Gear` · `OperatorControlBehavior` (a POSSESSED vehicle — `Riding` — drives from the station frame: the FPS path, unchanged).
Coverage could not be checked (the CLI has no `check_index_coverage`).

```mermaid
classDiagram
  direction LR
  class DriverControls { <<device type TKB 650>> axes STEER · THROTTLE · BRAKE · CLUTCH · switch GEAR (D · R · N · 1 · 2 · 3) · buttons ENGINE · LIGHTS · HORN }
  class DriverControlsBehavior { <<device logic, NEW>> reads its DeviceInput · writes DriveControl on ITSELF (live frames) }
  class DriveControl { <<component 293, NEW, recorded>> Throttle · Steer · Brake · Clutch · Gear · Engine · Lights · Horn · Operated · Seq }
  class CabinVehicleBehavior { <<the vehicle's brain, NEW>> finds its driver-station device · reads DriveControl (declared) · writes its OWN ManualDrive }
  class ManualDrive { <<existing + CE-4747>> Forward · Steer · Brake · Gear }
  class HmmwvCabin { <<vehicle type TKB 122, NEW>> HMMWV seats + station 6 (OperatedBy Driver 5) StartWith 650 + station 7 (OperatedBy Gunner 3) StartWith 643 · no ring weapon }
  class DesignatorBehavior { <<BUILT, unchanged>> }
  class HandlesLookAdapter { <<station-side panel IO, NEW>> Replica source · owns the look · TRAVERSE / ELEVATION rates → yaw / pitch relative to the mount }
  HandlesLookAdapter ..> DesignatorBehavior : its input (orientation, presses)
  HmmwvCabin *-- DriverControls : station 6
  HmmwvCabin *-- DesignatorBehavior : station 7 (the laser designator 643)
  DriverControls ..> DriverControlsBehavior : its logic
  DriverControlsBehavior --> DriveControl : writes (own entity)
  CabinVehicleBehavior ..> DriveControl : reads (tick-start)
  CabinVehicleBehavior --> ManualDrive : writes (own entity)
```

*What the picture shows that prose hid: the device and the vehicle each write only THEMSELVES — the drone station / remote pilot shape, so the parallel rule holds by
construction. The gunner's device is a different entity at a different station; nothing it does can reach `DriveControl`, so "only the driver drives" needs no check.*

```mermaid
sequenceDiagram
  participant S1 as station 1 (driver position)
  participant DC as DriverControls (device at station 6)
  participant V as the cabin vehicle (CabinVehicle brain)
  participant K as CarKinematicsSystem (muscle)
  S1->>DC: DeviceInput (axes, GEAR switch, presses) — the operated device's input
  DC->>DC: DriverControlsBehavior: DriveControl {Throttle, Steer, Brake, Gear, Operated 1}
  V->>DC: read DriveControl (tick-start view)
  V->>V: ManualDrive {Forward = Throttle, Steer, Brake, Gear} · NavigationMode.Manual
  V-->>K: ManualDrive (EntityManualDrive on the wire, CE-4747)
  K->>K: ManualMotion.Vehicle(throttle, steer, brake, gear)
```

```mermaid
graph TD
  DT[DeviceTick — the device logic phase] --> DCB[DriverControlsBehavior]
  BR[the brain phase — per-entity parallel] --> CVB[CabinVehicleBehavior]
  CVB -. declared read .-> DCTL[DriveControl on the device]
  DCB --> DCTL
  CVB --> MD[ManualDrive on the vehicle]
  MD --> EG[EntityManualDrive egress → the muscle node]
  POSS[PossessionSystem: a POSSESSED vehicle] --> OCB[OperatorControlBehavior — Riding, the FPS path, unchanged]
```

*What the module picture shows: a POSSESSED vehicle's brain is replaced by `OperatorControl` (Riding) for as long as it is held, so the cabin brain and the FPS
drive can never both write `ManualDrive` — "the FPS contrast" is the possession system's existing switch, not a new check.*

| # | decision | why |
|---|---|---|
| E-63 | ⭐⭐⭐ **`DriveControl` (component 293) on the DEVICE**, written only by `DriverControlsBehavior` on live frames; the vehicle's brain reads it (declared, `BrainReads`). `Operated` = the device has an operator row (`PossessedBy {Operated}`) — the vehicle drives from it only then; otherwise its `ManualDrive` is neutral (it coasts to a stop) | the control-unit pattern (devices §3.13f, the drone station D-104); one writer per entity |
| E-64 | ⭐⭐ **the GEAR switch's position 0 is `D` (the automatic drive, `ManualDrive.GearAuto`)**, then R · N · 1 · 2 · 3 — so a fresh device (switch 0) drives forward on throttle; a hardware map names its own positions onto these (`stations.json` `switch0.positions`) | ⛔ a default of R or N would leave a keyboard trainee unable to move (`tr-cabin-drive` sets no gear) |
| E-65 | ⭐⭐ **the cabin vehicle is a NEW TKB type (122, *HMMWV (cabin)*)**: the HMMWV's seats + a driver device station (6, `OperatedBy` the Driver seat 5, `StartWith` 650) + the designator station (7, `OperatedBy` the Gunner seat 3, `StartWith` 643, E-59), the roof ring (4) left empty (no weapon); its behaviour is `CabinVehicle` | the observer HMMWV's shape (E-49); a type per cabin vehicle keeps the game's HMMWVs untouched |
| E-66 | ⭐ **ENGINE · LIGHTS · HORN** are toggles / a hold recorded on `DriveControl`; the vehicle acts on LIGHTS through the existing `SetVehicleLights` path in a later item — ⛔ not in CE-4748's success conditions | E-50's "dashboard buttons reach the vehicle through the existing verbs" |
| E-67 | ⚠ **finding for CE-4750**: `DeviceOperators.Sync` writes a device's `Operated` row from its operator's BODY hold (`StationBody.IsBodyMode`) — a cabin position (TST-10: control WITHOUT a body) gets no row and would lose one it was given. The cabin check-in must give the station its seat device's row by its own rule (the position's station, not a body) | measured `DeviceOperators.cs:42-74` |
| E-68 | ⭐⭐ **the gunner's HANDLES are a `Replica`-source panel IO that OWNS the look** (`HandlesLookAdapter`, the D-130 seam): TRAVERSE / ELEVATION rates (30°/s at full handle; pitch −20° … +60°) integrated into a yaw / pitch RELATIVE TO THE MOUNT, staged as the device's orientation; its buttons press the designator's own channels. `DeviceLooks.Follow` puts the look on the station's place, so the designator turns WITH the hull while the handles rest | E-60: the designator is fed, never changed; the seam every replica uses |

### 21.1 AS BUILT *(CE-4748 / CE-4749 backend half, `2026-11-29`)*

| as built | where |
|---|---|
| ✅ `DriveControl` (component **293**, the first of the run 293–299 the training stages take — measured FREE by `ComponentIdCatalogueTests`; the lane blocks are full), created WITH the device (`DeviceDefDto.DriverControls`, the `RemoteStation` rule) so the vehicle reads it from its first tick; declared in `BrainReads` | `DriveControl.cs`, `DeviceTkbTranslator` |
| ✅ **`DriverDevices.Of(vehicle)`** — the ONE "which device drives this vehicle" lookup (the first station occupant carrying `DriveControl`), shared by the cabin brain and the possession system | `DriveControl.cs` |
| ✅ ⚠ **found while building: `PossessionSystem.LetGoOfManual`** lets go of Manual motion on any unit not held by a body — the drone's exception (`ControlledBy`) did not cover a cabin vehicle. A cabin vehicle is now its THIRD owner (`DriverDevices.Of` non-null). 📐 Without it the vehicle's brain re-asked Manual every frame: the drive looked right but the motion request's `IntentId` churned each frame (replicated) — the end-to-end rail pins `IntentId` steady | `Possession.cs` `LetGoOfManual` |
| ✅ TKB **650** *Driver controls* (ENGINE · LIGHTS · HORN, GEAR 6 positions, STEER · THROTTLE · BRAKE · CLUTCH; hidden from the palette — a vehicle's part) and TKB **122** *HMMWV (cabin)* (`CabinSeats`: station 6 → 650 operated by the Driver seat 5, station 7 → 643 operated by the Gunner seat 3, the roof ring empty; brain `CabinVehicle`) | `NedTkbCatalog.cs`, `TkbEntityTypes.cs` |
| ✅ `DriverControlsBehavior` (device logic) and `CabinVehicleBehavior` (the vehicle's brain), each writing only itself; 0 B steady; green under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1` | `CabinDriverControlsTests` (5) |
| ✅ **the driver HUD** (`2026-11-29`) — mockup FIRST: [`devices-hud-driver.svg`](../devices/mockups/devices-hud-driver.svg) panels 22–24 (generator `scripts/gen-devices-driver-mockup.py`; the layout is that sheet's PROPOSAL — this section had named the HUD only): status (ENGINE / LIGHTS), SPEED (the host vehicle's ground speed, `SimVelocity`), THROTTLE and BRAKE bars, the GEAR strip D R N 1 2 3 (`DriveGears.PositionOf`, the inverse of `GearOf`), the STEER marker, chips ENGINE · LIGHTS · HORN through `HudPanel` (lit = on / held); engine off greys the throttle and the gear strip. `DriverControlsHudGizmo`, one projector on the brain. ⚠ As built: the steer marker is a small square (the view canvas has no triangle) — the mockup updated to it. Rails `DriverControlsHudGizmoTests` ×5 (0 B, cs-CZ; red-proved), the real frame `DriverControlsHudFrameRail` 22–24 under `xvfb-run -a` | — |
| ✅ E-67's operated-without-a-body row — CE-4750 (`DeviceOperators.CabinStationOf`) · ⏳ the scenarios (`tr-cabin-*` need CE-4726's caller) · the handles adapter's wiring into a station's binding from `stations.json` | — |

## 22. The replica's WEAPON is a separate weapon the trainee CARRIES — one weapon device for every replica *(🔒 user, `2026-12-01`, R-3121 / R-3122; backend; build-state: BUILDING — user `2026-12-01` *"ok go to the RW-*"*; RW-S1 … S4 BUILT — as built §22.7)*

> 🔒 **User, `2026-12-01`:** *"I would like the weapon in the simulation be the correct one, the one matching the replica. So the system stays without
> exceptions. What weapon the soldier has on its mount or in his hand, that defines the ballistics of it … The parameters doesn't come from the device. The
> device is just something that defines what kind of weapon the trainee is actually holding in his hand, and provides the aiming direction and trigger impulses
> and various limitations like magazine capacity, number of rounds, and maybe some malfunctions of the weapons."* · *"that idea of an unarmed soldier kit with the weapon as a separate entity,
> just linked and used by the trainee, is good. I would definitely like to reuse the same rifle device for many various kinds of
> weapons, because the interface is pretty similar. The weapon can aim, fire, and can have malfunction, and can provide some extra sensor inputs like weapon cant
> or trigger press force. The aiming tracking system for the weapons is usually also unified … so one single rifle device can simply connect to the aiming
> tracking system for basically any kind of weapon."*

⛔ **SUPERSEDES** (when built): E-3's *"one rifle-device TKB type per weapon KIND"* (RW-2) · W-1's *"the WEAPON TYPE … on the KIT's weapon mount"* for a trainee
(RW-1) · TST-12's weapon match by the mount's NAME and its as-built `KitByWeapon` (RW-5).

### 22.1 INVENTORY *(at `backend@fb160fa75`; codebase-memory CLI + grep; ⚠ `check_index_coverage` is not available through the CLI)*

| query | result |
|---|---|
| `scripts/cbm.sh search_graph '{"name_pattern":".*(Kit\|WeaponCategory\|ItemLook\|WeaponMount).*","label":"Class"}'` | 27, `has_more:false` — `WeaponMountDto`, `WeaponMountInfo`, `WeaponMountQuery`, `WeaponKits`, `KitFromTkb`, `ShapeKit*` (drawing). ⛔ nothing builds a person's weapons per spawn |
| `scripts/cbm.sh search_graph '{"name_pattern":".*(WeaponSystem\|Carried\|Carry\|InHands\|HandWeapon\|DeviceEquip\|Equip).*"}'` | 69 — the load-bearing hit: [civilians §7.13](../../DESIGN_Civilians_And_Crowd_Control.md) B-11 (carry stations Hands / Back / Hidden; the pick-up rifle 616 and pistol 617) |
| grep `WeaponMountType` · `KitTkb` · `EquipAtSpawn` · `ControlledMountBase` · `OperatorHuman` · `new WeaponChannel()` | the rows below |

| the lean rests on | code — how it IS | design basis — how it was MEANT to be |
|---|---|---|
| a KIT is a whole person type, his weapons included; 4 = three fixed fields beside the role's own | ✅ `GameplayComponents.cs:11-34` (`DeployRole`, "an unmanaged component cannot hold" a list) | ✅ [Player Join](../../DESIGN_Player_Join.md) S3-a D-10 |
| today a replica's shot flies with the MAN's own mount 0 | ✅ `OperatorControlBehavior.cs:243-244, :329`; `WeaponDeviceAim.cs:81` (`ZeroAngle` reads `MountOf(man, 0)`) | ✅ devices §3.13g-B1 D-186 |
| a weapon can be its OWN entity in the man's HANDS (seat 1), fired by him | ✅ `CarrierDefDto.cs:49-62`; `WeaponSystems.Controlled` (`WeaponSystems.cs:172-199`); 616 / 617 (`NedTkbCatalog.cs:871-884`) | ✅ civilians §7.13 ST-7 · [weapon systems](../weapons/DESIGN_Weapon_Systems.md) W-I |
| devices sit in KIT stations 4–7, so the hands stay free for the weapon | ✅ `CarrierDefDto.cs:57-62` | ✅ devices S1b-3 D-63 |
| the operator path ALREADY fires a CONTROLLED weapon: index 32 + k ⇒ that weapon's mount 0, its type, its `WeaponState` | ✅ `OperatorControlBehavior.cs:276-280`; `WeaponSystems.cs:23` | ✅ weapon systems §6 WS-6 · CE-1155 |
| the HUMAN flag reaches the shot of whichever platform fires ⇒ R-2's point-mass flight follows | ✅ `AimAndFireExecutor.cs:418-419` | ✅ devices §3.13g-B2 |
| a device can COMMAND an entity (4 slots: "a drone, a weapon") | ✅ `DeviceEquip.SetControlled` (`DeviceEquip.cs:227-237`) | ✅ devices D-175 / D-147 |
| the server makes devices IN THE MAN'S BATCH, pre-allocated, boarded by `PresetSeatIntent` | ✅ `DeployProcessorSystem.cs:635-682` | ✅ E-30, TST-3 |
| `EquipAtSpawn` takes only a DEVICE type | ✅ `DeviceEquip.cs:95-118` | ⛔ searched, none |
| a man's weapon channel comes from his BRAIN tier, not from his weapons ⇒ an unarmed body can still fire a carried weapon | ✅ `BehaviorTkbTranslator.cs:171-180` | ⛔ searched, none |
| a replica row has no weapon | ✅ `StationDefs.cs:17` (`ReplicaDef`) | ✅ §9's `kit` dropped by TST-12 |
| a weapon type has no fire-SELECTOR list (safe / semi / auto) | ✅ grep `WeaponSuiteDto.cs`: none | ⛔ searched, none |
| ⭐ **the proven solution for this problem class**: the trainee's avatar holds a separate WEAPON object chosen per trainee, and the instrumented replica is a generic INPUT device (tracker + trigger + sensors) | — | ⭐ ADOPTED: the engine already carries, draws and fires a separate weapon (civilians §7.13), and a device already commands a weapon (D-175); ⛔ the alternatives need a special case (ballistics from the device) or a kit per weapon |

### 22.2 The picture

```mermaid
classDiagram
  direction LR
  class ReplicaDef { <<existing, + 1 field>> Id · Kind · DeviceType 649 · + Weapon : weapon TKB type · Calibration · Driver }
  class DeployDeviceWire { <<existing, + 1 field appended>> TkbType · Replica · ParamsJson · Seat · + WeaponTkbType }
  class WeaponDevice { <<existing 649, renamed from "Rifle device">> TRIGGER · MODE · MAG · later CANT · TRIGGER_FORCE · clearing inputs }
  class WeaponType { <<NEW TKB types, the 616 pattern>> M4A1 · AK-74 · Glock 17 · RPG-7 … WeaponSystemDto OneMan Carried FireWhileCarried · WeaponMountDto ballistics, ammo, magazine, + FireModes }
  class TraineeBody { <<NEW person type>> the rifleman's body, senses, brain tier · PersonCarrier · NO own mount }
  class ItemAtSpawn { <<DeviceEquip.EquipAtSpawn generalised>> a device OR a carried weapon · the ONE creation body }
  class DeployProcessorSystem { <<existing>> + the weapon in the man's batch · + the device commands it · KitByWeapon ⇒ HandsFree }
  class OperatorControlBehavior { <<existing>> the device fires the weapon it COMMANDS (32 + k) }
  class AimAndFireExecutor { <<existing>> fires the platform's mount 0 · + applies a marked reload }
  ReplicaDef --> WeaponType : names
  ReplicaDef --> WeaponDevice : DeviceType
  DeployDeviceWire ..> ReplicaDef : the station fills it from the row
  DeployProcessorSystem ..> ItemAtSpawn : device + weapon
  TraineeBody "1" o-- "1" WeaponType : seat 1 HANDS
  TraineeBody "1" o-- "1" WeaponDevice : kit station 4–7
  OperatorControlBehavior ..> WeaponType : his PRIMARY = the weapon in his hands (WeaponSystems.PrimaryMount)
  OperatorControlBehavior ..> WeaponDevice : reads aim, presses, MAG
  OperatorControlBehavior ..> AimAndFireExecutor : order on mount 32 + k
```

*What the picture shows that prose hid:* **the ballistics live in exactly one place — the weapon in his hands — and the device holds NO reference to it** (§22.6 R-1):
the man's PRIMARY is whatever he holds, by the rule the executor already uses (`WeaponSystems.PrimaryMount`). Nothing new fires: the weapon is the 616 pattern.

```mermaid
sequenceDiagram
  participant S as station (check-in)
  participant D as deploy server
  participant C as creation path
  participant B as his brain (OperatorControl)
  participant X as AimAndFire executor
  S->>D: DeployRequest · device {649, R-0417, WeaponTkbType = M4A1}
  D->>D: role kit = the first with FREE HANDS (else NoMatchingKit)
  D->>C: ONE batch: the man (TraineeBody) · the weapon (seat 1, controller = man) · the device (a kit seat)
  C-->>D: all three exist AND the weapon is boarded in his hands ⇒ Accepted
  Note over B: a TRIGGER press on the replica ⇒ WeaponDeviceAim.Seq
  B->>B: his primary = the weapon in his hands, zero angle from ITS mount 0 + the replica's sight height
  B->>X: AimAndFire {Operator Human, Mount 0 = primary, the bore point}
  X->>X: the weapon fires itself (its WeaponState, its magazine)
  Note over B: MAG out → in ⇒ WeaponDeviceAim.ReloadSeq
  B->>X: ReloadSeq + 1 in the order (a monotonic count)
  X->>X: count passed its own ⇒ Magazine.Reload on the weapon (the writer it already is)
```

```mermaid
graph TD
  ST[station — the check-in, fills the wire from replicas.json] --> DP[DeployProcessorSystem — the server node, on a request]
  DP --> CR[creation path — every node gets man + weapon + device]
  EMB[EmbarkedStateSystem — every node, every frame] --> HANDS[the weapon stands in his hands]
  BR[OperatorControlBehavior — the man's brain phase, his owner node] --> AF[AimAndFireExecutor — the weapon muscle]
  AF --> FP[FireProcessingSystem → BallisticsSystem: the point-mass flight]
  DRAW[3-D view — every viewing node] --> LOOK[the carried weapon drawn in his hands, its Look]
```

*Caption:* every box runs today; the new edges are the weapon in the deploy batch and the brain resolving mount 0 the way the executor does. ⚠ The man's brain (his node) and the weapon's job in the weapon phase must run on the SAME node — M-5.

### 22.3 Decisions *(✅ APPROVED by the user `2026-12-01`, R-3122: RW-1 … RW-11)*

> 🔒 **User, `2026-12-01`:** *"Approved. Do the checks but do not start implementation. Run independent review."*

| id | decision | rejected — one line each |
|---|---|---|
| **RW-1** | ⭐⭐⭐ **the replica's weapon is a WEAPON-SYSTEM TKB type carried in HANDS (seat 1)** — one type per real weapon, with its ballistics, ammunition and magazine, built like 616 / 617 | ballistics read from the device: a special case (user); one kit per replica: 4 kits, person types copied for a rifle's numbers |
| **RW-2** | ⭐⭐ **ONE weapon device type (649) for every replica kind** — its inputs are RW-9's list; what a replica lacks (an RPG's selector) stays idle — `driver.inputs` already lists what it has. E-3's pistol / RPG device types (651, 653) are NOT built | a device type per kind: the interface is the same (user) |
| **RW-3** | ⭐⭐ **the replica row names its weapon** (`"weapon": <TKB type>`); the station puts it in the deploy entry (`DeployDeviceWire.WeaponTkbType`, appended; 0 = a device with no weapon) | the server reading replicas.json: it has no catalogue (`DeployProcessorSystem` holds none); the station already resolves `deviceType` the same way |
| **RW-4** | ⭐⭐⭐ **the server makes the weapon in the man's batch** — pre-allocated, boarded into HANDS by `PresetSeatIntent`, controller the man — — ⚠ amended §22.6 R-1: **no device → weapon link**; `EquipAtSpawn` becomes the ONE item-at-spawn body (a device or a carried weapon) | a second spawn helper for weapons: two creation bodies (ruling 9) |
| **RW-5** | ⭐⭐ **the kit is the BODY**: a training role's kits are unarmed trainee bodies; the server takes the role's first kit with NO weapon of its own (⚠ §22.6 R-4) whose HANDS are free and accept the weapon, else `NoMatchingKit: the role <name> has no kit with free hands for <weapon>`. `KitByWeapon`'s name match and `DeviceDefDto.WeaponMountType` retire | keeping the name match: it compares a field nothing needs once the weapon is carried |
| **RW-6** | ⭐⭐⭐ **the device fires the weapon IN HIS HANDS** (⚠ amended §22.6 R-1 / R-2: his PRIMARY by `WeaponSystems.PrimaryMount`, the brain's `OperatedMount` resolving mount 0 by the same rule); the zero, the cooldown, `CanFireNow`, the human flag and R-2's flight all read the WEAPON's mount 0 — the existing controlled-weapon path. A man holding no weapon keeps today's own-mount-0 shot (the dev desk) | a rifle-only branch beside the controlled path: two fire paths |
| **RW-7** | ⭐⭐ **the reload (and the F ammo switch, §22.6 R-3) of the carried weapon is MARKED by the brain as a monotonic count and APPLIED by the executor** — the one writer of that weapon's `WeaponState` already — never written from the brain (the parallel rule: another entity) | the brain writing the weapon: an undeclared cross-entity write; a command to the weapon: a tick late for no reason |
| **RW-8** | ⭐ **fire MODES are the weapon type's** (`WeaponMountDto.FireModes`, appended: Safe · Semi · Burst · Auto); the device's MODE positions map onto them; a position the weapon lacks reads SAFE, and the HUD says so (⚠ who maps it: §22.6 R-7) | the device deciding the modes: a pistol replica could fire AUTO |
| **RW-9** | ⭐⭐ **every replica sensor is an input / output of the ONE weapon device** — 🔒 user `2026-12-01`: *"Cant angle and trigger force and the state of safety lever or bust selector etc are not different devices, theae are the inputs/outputs of the unified rifle device"*. Its elements: TRIGGER (+ TRIGGER_FORCE axis) · MODE = the safety / selector positions · CANT axis · MAG = magazine inserted / a round in the launcher (the reload's ONLY source for a replica, RW-7) · ⭐ **CHARGE** (a button, hotkey X — the charging handle; ⭐ BUILT `2026-12-08`, CE-4644: its press clears a `weapon.stoppage`, [DESIGN_Weapon_Malfunctions.md](../weapons/DESIGN_Weapon_Malfunctions.md) §2 AS BUILT) · later the further malfunction-clearing inputs (double-feed, misfire). Cant and force feed the HUD, scoring and debrief, never the ballistics (a cant reaches the shot through the bore pose, B2-5). **Malfunctions are a WEAPON DEVICE's state** (🔒 R-2152 `2026-12-08`: a stoppage is a malfunction kind of the device, from the instructor or the device's own optional chance per round), handled by the device's logic and cleared through its inputs — [DESIGN_Weapon_Malfunctions.md](../weapons/DESIGN_Weapon_Malfunctions.md) (⛔ the earlier line here, *"a WEAPON state"*, is SUPERSEDED) | a device per sensor: one replica would be several devices; malfunction on the device: the next replica of that weapon would not have it |
| **RW-11** | ⭐⭐ **FUN-GAMEPLAY spawns stay device-less, with their predefined ARMED kits** (Player Join S3) — 🔒 user `2026-12-01`: *"If fun gameplay player spawn still benefits from devuce-less predefined kits for armed soldier, we can keep it."* Both paths already meet where it matters — the WEAPON and the one `AimAndFireExecutor` (same ammunition, magazine, flight) — and differ only in the INPUT: a keyboard / mouse body frame aims by the camera ray (crosshair, lock, along-barrel, F ammo cycle), a replica by its tracked bore. Routing a mouse through a device would add a hop: the device writes `WeaponDeviceAim` and the brain reads it at the NEXT tick's start (D-200's tick-start read) ⇒ +1 tick (17 ms at 60 Hz) on every press, and the camera-ray semantics would have to move into the device | the rifle device for every player: +1 tick per shot and the FPS aiming re-built inside a device, for no player-visible gain |
| **RW-10** | ⭐ **the avatar shows the weapon he carries** — its `Look` in his hands (built, civilians §7.13 ①) | a kit per weapon look: the same 4-kit limit |

### 22.4 Slices, each with its scenarios *(R-4277 — tracker ids allocated at dispatch)*

| slice | builds | ⭐ its scenario(s) and expect rows |
|---|---|---|
| **RW-S1** | the M4A1 weapon type (from 616's numbers + G7 0.151) · the trainee body · `ReplicaDef.Weapon`, the wire field · item-at-spawn · the link | `tr-replica-weapon-spawn`: ① accepted · ② the man holds an M4A1 (`carried(trainee, hands) == M4A1`) · ③ the device commands it |
| **RW-S2** | RW-6 + RW-7 | `dv-rifle-crosshair` re-pointed at a trainee body + carried M4A1: its 14 rows unchanged (the 300 m face) · `tr-device-magazine` 10 rows on the carried weapon · under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1` |
| **RW-S3** | a pistol weapon type (617's numbers) + RW-8 | `tr-replica-pistol`: the same device, a pistol in his hands, AUTO refused (`shots == presses` on a held trigger), its 360 m/s round lands lower at 50 m than the rifle's |
| **RW-S4** | RW-5 | `tr-checkin-no-kit`: a role whose only kit's hands are taken ⇒ ① refused `NoMatchingKit` · ② the reason names the role and the weapon |
| later | RW-9 cant / force elements; malfunctions (own design) | — |

### 22.5 Measured before RW-S1 *(step 0, `2026-12-01` — M-1…M-4 DONE; M-5 / M-6 DONE `2026-12-01` (second session); none changes a row above, M-6 sharpens RW-S2's re-point)*

| # | question | ✅ the answer | code | design |
|---|---|---|---|---|
| M-1 | in which phase does the executor write a CONTROLLED weapon's `WeaponState`? | the WEAPON phase (`WeaponDispatcherSystem`, a per-entity parallel phase) — and its job CLAIMS the weapon systems its unit controls (disjoint by `ControllerOf`), so the executor writing the carried weapon is the owning job's own write. ⇒ **RW-7 holds**: the reload is marked by the brain (brain phase, his own entity) and applied by the executor (weapon phase, the weapon claimed by him); ⛔ the brain writing it would cross the phase | `AimAndFireExecutor.cs:358-370` (`GetComponentRW<WeaponState>(mountEntity)`, `platform = mountEntity` for 32 + k); `WeaponDispatcherSystem.cs:18` | ✅ [Parallel Simulation §18.7](../../DESIGN_Parallel_Simulation.md) — "a job claims the weapon systems its unit controls" |
| M-2 | is a carried weapon drawn in a POSSESSED man's hands in his own view? | yes: a carried weapon in the HANDS station (not stowed, not concealed) is drawn `InHands` on its bearer's figure, and the first-person man's figure IS drawn (only his head is hidden); an unarmed body draws no weapon of its own ⇒ no double rifle. ⚠ proven by reading only — RW-S1 adds the frame rail | `EntityBodyLayer3D.cs:1737-1748` (`DrawCarried`), `:359`, `:762` | ✅ civilians §7.13 ①; People Display U8 (CE-1169) |
| M-3 | who reads the name match that RW-5 retires? | `DeployProcessorSystem.KitByWeapon` (`:262-291`, called at `:583`), `DeviceDefDto.WeaponMountType` (`:97`), a doc comment in `WeaponSuiteDto.cs:36`, and ONE rail (`GameplayDeployServerTests.cs:1106-1133`, the PKM refusal) — nothing else (`scripts/find.sh WeaponMountType`: graph + grep agree). ⇒ RW-S4 re-points that rail at "no kit with free hands" | as listed | ✅ TST-12 (§19.2), CE-4736 |
| M-4 | does the replica calibration need the WEAPON's numbers? | no: `trackerToMuzzle` and `sightHeightM` are measured on the PHYSICAL replica (where its tracker sits), so they stay on the replica row; the weapon type keeps its ballistics. ⚠ **found:** the zero ignores the sight height today — `RifleDevices.ZeroAngle` calls `PointMass.ZeroAngle` with sight 0, though `Fly` / `ZeroAngle` take one ⇒ RW-S2 passes the replica's `sightHeightM` (6.5 cm moves a 100 m zero by ~0.65 mrad). ⚠ §3 / §9's replica examples (device types 651–653, `kit`) are superseded by RW-2 / RW-3 | `WeaponDeviceAim.cs:79-86`; `PointMass.cs:110, :142`; `EquipmentRails.cs:33` | ✅ §9 `calibration`; devices §3.13g-B2 B2-4 |
| M-5 | is the deploy-made weapon OWNED (so its weapon-phase job and `WeaponState` claim) by the man's brain node, on the split cluster too? (§22.6 R-6) | **yes, by construction — no new code.** ① `GameplayServerPack.SpawnerOf` publishes EVERY item of the batch (man, device, weapon) with the server's own node as owner, and `CreateEntityRequestSystem` honours it. ② Each entity is then granted per role group from ITS OWN template by `RoleGroupOwnershipStrategy`: a weapon-system type is in the **Brain** group (every `WithCombat` template carries `CombatPlatformDefDto` ⇒ `HasBrain`; rail `EveryProductionTemplateWithHealth_HasABrain_…CE523` covers every production one) and in the **MuscleGround** group (`WeaponSystemDto` ⇒ `HasKinematics`, WS-4); `WeaponState` is a Brain-group LINKED component (ownership-groups §2). ③ A role's node is the lowest id carrying it (`PickNodeForRole`, CE-4075) — one answer per role, the same for the man and his weapon. ⇒ his weapon channel and weapon-phase job (it claims the weapons he controls, M-1) run on the node that holds his weapon's `WeaponState` claim; the weapon's Muscle group goes where the man's does. Usually the server IS the Brain pick, so no Brain grant happens at all and only the Muscle group leaves. **Pinned by a new rail:** `RoleGroupOwnershipStrategyTests.AManAndTheWeaponMadeInHisBatch_ShareTheirBrainNodeAndTheirMuscleNode_WhicheverNodeCreatesThem_M5` — real templates (soldier 2002 + rifle 616), two Brain nodes, creator = each Brain / SimHost: same node for every Brain descriptor and `dtWorldPos` (PASS; ⚠ not red-proved by a mutation). ⚠ **Not measured:** a live multi-process cluster; a node joining mid-batch (the batch is one serial pass, repaired by crash reclaim R-167). ⚠ **Known, not new:** boarding (`PresetSeatIntent`) happens on the creating node only and the man's `dtPassengerBuffer` is Brain-owned — if the server is NOT the pick, the man's brain node sees the weapon in his hands a replication tick later, exactly as for a device in his kit (CE-4734) and every seat preset today; R-9's *Accepted waits for the weapon boarded in hands* is judged on the server's local world | as listed | ✅ [ownership groups §2 G-4 / G-5 / G-6](../../DESIGN_Ownership_Groups_And_Grants.md); weapon systems WS-4 |
| M-6 | can an AUTHORED scenario place a weapon embarked in a man's hands at load? (needed to re-point `dv-rifle-crosshair` / `dv-rifle-window`, §22.6 R-5) | **yes — nothing to build.** A scenario file stores a carried weapon as an entity with `IsEmbarkedTag {Vehicle: <the man's guid>, Seat: 1}` plus the man's `PassengerBuffer {Count, Passengers, Seats: [1]}`; four shipped scenarios already author a pick-up rifle 616 at seat 1 (`ua-armed-celebration`, `ua-civ-escalation`, `ua-civ-escalation-warn`, `ua-armed-self-defence`; others at seat 3, hidden), all ✅ in `CAPABILITIES.md` (⚠ their verdicts were read there, not re-run today). ⛔ **But the re-point is NOT "add a weapon to the Observer":** the `dv-rifle-*` host is TKB **2002** (`TkbInfantrySoldier`), an ARMED kit with his own mount 0 ⇒ §22.6 R-4's two rifles (`PrimaryMount` prefers his own). ⇒ **RW-S2 swaps the host to RW-S1's unarmed trainee body** and adds one tuple `(weapon type, "M4A1", 1)` to the generator's kit list — the helper writes both the `IsEmbarkedTag` and the `PassengerBuffer` from `(tkb, name, seat)` tuples; ⭐ edit the generator, never the JSON (the scenario header says *Generated by `scripts/gen-devices-scenarios.py`*). So RW-S2's re-point waits on RW-S1's body type | `scenarios/demos/civilians-and-crowd/ua-armed-self-defence/scenario.json` (616 on host 1201, `Seats: [1]`); `scenarios/demos/devices/dv-rifle-crosshair/scenario.json` (host 2002, device 649 at seat 4); `scripts/gen-devices-scenarios.py:14, :37, :46`; `UrbanCombatTkbCatalog.cs:66`; `CarrierDefDto.cs:49-62` | ✅ civilians §7.13 ST-1 (seat 1 = the hands, "presets name it by index"); devices S1b-3 D-63 (kit seats 4–7) |

### 22.6 The INDEPENDENT REVIEW, folded *(a separate reviewer, `2026-12-01`, read-only; user: "Run independent review.")*

Each finding was re-checked against the code before it changed a row. ⛔ Nothing was built.

| # | finding | verified | ⭐ the change |
|---|---|---|---|
| R-1 | ⭐⭐⭐ the device → weapon link (`ControlledEntities[0]`) is a SECOND source of truth: put the weapon down, swap or sling it (`CarryStations.Move`) and the link points at a weapon he no longer holds; it also forces the weapon to be spawned before the device | ✅ the executor already fires an unarmed man's mount 0 from his first controlled, un-stowed weapon (`AimAndFireExecutor.cs:362`, `WeaponSystems.PrimaryMount` `WeaponSystems.cs:243-258`) | **RW-4 / RW-6: no link.** The device fires his PRIMARY — the weapon in his hands — found from his seats at run time, exactly as `RifleDevices.Of` finds the device |
| R-2 | ⭐⭐⭐ RW-6 is NOT "the existing path" as it stands: the rifle branch is gated `platform == self` (`OperatorControlBehavior.cs:328`); the frame-less fallback names mount 0 (`:244`); `OperatedMount(self, 0)` returns the MAN (`:449-454`) while the executor's `PrimaryMount` picks the WEAPON ⇒ `CanFireNow` passes vacuously and the cooldown falls back to 0.25 s; the zero reads the man's mount 0 (`WeaponDeviceAim.cs:81`) | ✅ all four read | **RW-S2 names the three brain changes:** ① `OperatedMount` resolves mount 0 through `PrimaryMount` (one rule, brain and executor); ② the rifle branch fires when the platform is his primary; ③ `ZeroAngle` takes the weapon's mount (+ the replica's sight height, M-4) |
| R-3 | ⭐⭐ a second cross-entity write: the F ammo switch, `AmmoChoice.Cycle(world, mountEntity, …)` from the brain (`OperatorControlBehavior.cs:382`) writes the controlled weapon's `AmmoLoadout` (`AmmoChoice.cs:258`) — already latent on the gunner path (CE-1155) | ✅ read | **RW-7 covers both**: the brain carries a monotonic `ReloadSeq` / `AmmoSeq` in the order; the executor (weapon phase, the weapon claimed by him — M-1) compares with its own stored count and applies. ⛔ not a one-frame flag (lost while the action is not running). Filed as a defect of the gunner path too |
| R-4 | ⭐⭐ an ARMED kit passes "free hands" (his rifle is his OWN mount 0, seat 1 stays empty) ⇒ two rifles, and `PrimaryMount` picks his own | ✅ `PrimaryMount` prefers own mount 0 | **RW-5: a kit qualifies only with NO weapon of its own and free hands**; else `NoMatchingKit: the role <name> has no unarmed kit to carry <weapon>` |
| R-5 | ⭐⭐ the scenario plan is incomplete: `tr-device-magazine` reads `WeaponState` on `trainee:ci` (the man); RW-S1's `carried(…)` and a "his weapon" target are NEW check grammar; `dv-rifle-crosshair` / `dv-rifle-window` are AUTHORED (Observer 2002 + device 649), not deploys | ✅ | **§22.4 amended:** the ui lane's `ScenarioChecks` gains a target `<unit>/weapon` (his primary) and a `carried(unit, seat)` cue (cross-lane, said); the two `dv-rifle-*` scenarios author the weapon as an embarked passenger in hands — ⚠ M-6 measures that the scenario format can |
| R-6 | ⭐⭐ check-out, death and ownership: `DespawnTraineeMade` removes only the man and `DeviceNetIds` (`DeployProcessorSystem.cs:525-534, :700`); a dead man's weapon falls (`DiesWithCarrier = false`) and may be picked up; nothing says the weapon's job runs on the man's node | ✅ | **RW-4 amended:** the weapon's id joins the request's item ids (created, awaited, answered, despawned with the man). ⭐ Lean: a trainee's weapon is despawned with his man on check-out AND on death (a training replica's weapon is no battlefield pick-up). **M-5** added: the deploy-made weapon's owner = the man's owner |
| R-7 | ⭐ RW-8's mapping has no owner: the device decides SAFE / AUTO from its own `Mode` (`RifleBehavior.cs:133, :140`); the HUD reads only the device | ✅ | **RW-8: the server writes the weapon's modes into the device's `DeviceParams` at creation** (its own entity, final value) ⇒ the device refuses a missing position itself and the HUD shows it; the brain clamps again on fire (authority). ⛔ no cross-entity read |
| R-8 | ⭐ an alternative not weighed: a trainee person TYPE per weapon with the weapon preset in hands (`StartWith`, as `ManpadsGunner`) | ✅ the mechanism exists | **rejected, one line:** role × weapon person types multiply, and the weapon choice goes back into the four kits — the limit §22 removes |
| R-9 | `DeployDeviceWire` is a DDS struct — appending a field changes the topic for every node; the weapon boards a phase later, so the first frames cannot fire; §15's issued ammunition must now target the weapon | ✅ / ✅ / ⚠ no code yet | all nodes ship together (as CE-4731); **Accepted waits for the weapon boarded in hands** (sequence above); §15 W-2 targets the man's primary |

| added measurement | |
|---|---|
| **M-5** | ✅ measured, §22.5 — the deploy-made weapon's owner groups are the man's (same Brain node, same Muscle node) |
| **M-6** | ✅ measured, §22.5 — an authored scenario places a weapon in hands today; the `dv-rifle-*` host must become the unarmed trainee body |
| ⚠ not measured | RW-11's "+1 tick" is D-200's tick-start read, from the design — not a timing measurement |

### 22.7 AS BUILT *(backend, `2026-12-01`; user: "ok go to the RW-*")*

| slice | tracker | as built | deviation from §22.3–§22.6 |
|---|---|---|---|
| **RW-S1** | [CE-3510](../../blueprints/Blueprint_Issues_Tracker.md) | M4A1 **625** (`NedTkbCatalog`, 616's mount + numbers, DIS sub 8) · **TraineeBody 2017** (`UrbanCombatTkbCatalog`: 2002 without `WeaponSuiteDto`) · `ReplicaRow` / `ReplicaDef` / `ReplicaInfo` `.Weapon` (row + info: `long?`, never written when null — every file and record round-trips) · R-V01 → `"weapon": 625` · `DeployDeviceWire.WeaponTkbType` (appended) filled by `TrainingFlow.DevicesOf` · `DeviceEquip.EquipAtSpawn` takes a device OR a carried (`FireWhileCarried` + `MountKinds.Carried`) weapon; seat −1 ⇒ the first free UN-STOWED carry station (the hands) · `DeployProcessorSystem`: checked before the man, made after his devices in the same batch, `PendingSpawn.WeaponNetIds`, answered once each stands in his carry station (`WeaponsInHands`), despawned at check-out (in `_traineeMade`) and on death (`_traineeWeapons`, the Playing → Dead step) · check target `trainee:<row>/weapon` = `WeaponSystems.PrimaryMount` (the man himself when armed) | ① the answer carries NO weapon id (no `DeployStatusTopic` field): the station never needs it — his weapon is his primary (R-1). ② the weapon's controller is NOT set: boarding it in his hands makes him its controller (`WeaponSystems.ControllerOf`: carried + `FireWhileCarried`) — so RW-4's *"controller = the man"* needs no code. ③ a death BEFORE the slot reaches Playing (TakingControl) despawns nothing until his check-out — the station claims him within frames, and the check-out despawns it. ④ the `carried(unit, seat)` cue (§22.6 R-5) was NOT added: `trainee:<row>/weapon` + `IsEmbarkedTag.Seat` judges the same thing with one new target |
| **RW-S2** | [CE-3511](../../blueprints/Blueprint_Issues_Tracker.md) | ① `OperatorControlBehavior.OperatedMount`: mount 0 / auto ⇒ `WeaponSystems.PrimaryMount` (a controlled index ⇒ the weapon, its mount 0) — the brain's mode, cooldown, `CanFireNow` and zero now read the weapon the executor fires · ② the rifle branch fires when the platform is his own OR his primary reached by mount 0 (a controlled index he picked — a gunner's station weapon — is not the rifle's) · ③ `RifleDevices.ZeroAngle(platform, mount, device)` reads the FIRED weapon's mount and `WeaponDeviceAim.SightHeightM` (appended; the device publishes its params' `sightHeightM`) · RW-7: the brain raises `OperatorWeaponOrders` (NEW, id **176**, on the man: `ReloadSeq` / `AmmoSteps`), `AimAndFireExecutor.ApplyOrders` applies the difference to the weapon it fires (`Magazine.Reload` / `AmmoChoice.Cycle`) and raises `Applied*` · `dv-rifle-crosshair` / `dv-rifle-window` (generator: `observer_with(…, body=2017)` + `("M4A1", 625, 1)`) and `tr-device-magazine` (role 2017; its reload rows read `trainee:ci/weapon`) | ① **the sight height rides the device's PARAMS** (`RifleParamsJsonDto.SightHeightM`, validated 0…0.3 m) — so the replica row's own `params` layer (E-43 ②) carries it, as M-4 wants it on the replica row; `calibration.sightHeightM` (§9's example) is still read by NOTHING — one key would serve both once calibration is consumed. ② the orders are ONE component with two writers, one per field pair and phase (brain: requested, weapon task: applied) — the order params (32 B) are full, and only one id was free of fixtures. ③ the F switch and the magazine now apply one phase later in the SAME tick (weapon phase), for every operator — the AI path is unchanged |
| **RW-S4** | [CE-3513](../../blueprints/Blueprint_Issues_Tracker.md) | `DeployProcessorSystem.KitByWeapon` = RW-5: only when a device entry names a weapon; the role's kits 0…3 (an implicit role: its type); a kit qualifies with no weapon of its own AND free hands for every requested weapon (`DeviceEquip.EquipAtSpawn`, one seat mask per kit); the first qualifying kit wins (the request's kit byte ignored); none ⇒ `NoMatchingKit: the role <name> has no unarmed kit to carry <weapon names>` before anything is made · `DeviceDefDto.WeaponMountType` retired (`WeaponMountDto.WeaponType`, the mount's catalogue name, stays) · rails `AReplicasWeapon_PicksTheRolesUnarmedKitWithFreeHands_OrIsRefused` (re-points the CE-4736 rail; red-proved) + `ADeviceWithoutAWeapon_LeavesTheRequestsKitAlone` · scenario `tr-checkin-no-kit` (built by the Sonnet worker, reviewed) | ① **"no weapon of its own" = no mount but the HANDS** — `PersonHands.EnsureOnPersons` gives EVERY person type a Hands mount at catalogue build, so a `Mounts.Count == 0` test refused 2017. ② **a weapon type that is no carried weapon at all** keeps `EquipAtSpawn`'s own `DeviceTypeUnknown` reason (no kit could carry it — the truer sentence than `NoMatchingKit`) |
| **RW-S3** | [CE-3512](../../blueprints/Blueprint_Issues_Tracker.md) | Glock 17 **626** (617's mount, 17 rounds) · `WeaponMountDto.FireModes` (appended `[Flags] FireModes : byte`: `Unstated` 0 = every mode · `FireSafe` · `FireSemi` · `FireBurst` · `FireAuto`; carried by `SimCombatDef.WeaponMount` / `NedTkbBuilder`) — M4A1 Safe·Semi·Auto (11), Glock Semi (2) · `DeployProcessorSystem.WithFireModes` merges `"fireModes"` into the device's params from the weapon's mount 0 · `RifleParamsJsonDto.FireModes` (0…15) → `RifleBehavior.EffectiveMode`: a lever position the weapon lacks reads SAFE (presses `Refused`, never `Held`), `WeaponDeviceAim.Mode` = the effective mode, `RifleState.Mode` = the lever; the HUD reads the effective one · the brain clamps again (no Semi ⇒ no press shot; no Auto ⇒ never held) · replica R-V02 (pistol, 649, weapon 626) in desk-01's rack · scenario `tr-replica-pistol` (built by the Sonnet worker, reviewed) | ① enum members prefixed (`FireSafe` …, `Unstated`): an IDL file is one enum scope and `ItemLook.None` already lives in it. ② the scenario's AUTO row is a MODE press past SINGLE + `Refused`, not a held trigger (the `replica` do-row presses, it does not hold). ③ §22.4's *"its round lands lower at 50 m"* is NOT judged: the 9 mm ball (6042) states no G7, so the point-mass flight does not apply to it — a G7 for it is the next step if wanted. ④ a weapon with Auto and no Semi would fire nothing on a single press (no such replica). ⑤ found: `EquipmentRails.WriteTheDevEquipment_WhenAsked` is stale for `stations.json` (no desk-02, no cabins) — running it would clobber the file; replicas.json is byte-identical to it |

```mermaid
sequenceDiagram
  participant F as TrainingFlow (station)
  participant D as DeployProcessorSystem
  participant E as DeviceEquip.EquipAtSpawn
  participant C as creation path
  F->>D: DeployDeviceWire {649, R-V01, WeaponTkbType 625}
  D->>E: check device (kit seat) then weapon (hands) — refuse the WHOLE request on either
  D->>C: man (2017) · device (seat 4) · weapon (seat 1) — one batch, pre-allocated ids
  C-->>D: all exist — the weapon's IsEmbarkedTag names the man
  D->>F: Accepted (DeviceNetIds = the device only)
  Note over D: man dies (Playing → Dead) ⇒ his weapons despawned · check-out ⇒ everything
```
*What the picture shows that prose hid:* the weapon is checked AFTER its device in the same per-entry pass, so one shared seat mask holds both kinds — a second
replica that also names a weapon finds no free hands and refuses the request (one weapon in the hands; RW-5's kit rule stays RW-S4's).

| rails | |
|---|---|
| `GameplayDeployServerTests.AReplicasWeapon_IsMadeInHisHands_TheAnswerWaitsForItBoarded_AndItGoesWhenHeDies` (both transports) | 🔴 red-proved: the answer not waiting for the boarded weapon · the death despawn dropped |
| RW-S2: `RifleDeviceTests.RWS2_AnUnarmedMan_TheDeviceFiresTheWeaponInHisHands_…` · `RWS2_ARoundFromTheWeaponInHisHands_LeavesFromHisEye_NotFromHisFeet` · the R-3 rail through the weapon task · `Fdp.Toolkits` combat 281/281 | 🔴 red-proved: the rifle branch on `platform == self` · `ApplyOrders` dropped. 📌 found by the goldens: 616's mount states no rate ⇒ an AUTO replica fired ~3 rounds/s (the M4A1 now 700/min); a real FPS station names the carried weapon by its controlled index ⇒ ② compares ENTITIES. ⚠ `dv-rifle-window`'s one unjudged level shot ends `StoppedByTerrain` (was `Expired`) — observed, cause not established |
| RW-S2 scenarios | `dv-rifle-crosshair` · `dv-rifle-window` · `tr-device-magazine` PASS, all under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`; the crosshair golden the same at 1 / 4 / 8 threads |
| `…AReplicasWeapon_ThatCannotBeCarried_RefusesTheWholeRequest_BeforeTheManIsMade` · the wire round-trip (`WeaponTkbType`) · `EquipmentRails.AReplicasWeapon_IsATkbType_AndARowWithoutOneWritesNoKey` · `TheRepoDevEquipment_IsValid` (R-V01 → 625) · `TheTrainingFlowTests.Flow_PassesTheReplicasAsDevices` | |
| scenario `tr-replica-weapon-spawn` (5 rows) | the trainee body · his primary is an M4A1 · in seat 1 · the device in his kit |


## 23. A replica SEEN by its station (E-28), and devices LINKED at check-in *(🔒 user, `2026-12-03`; backend; CE-4730, CE-4737; build-state: BUILT)*

> 🔒 **User, `2026-12-03`:** *"Point 1, the tracker 1 approved"* (seen = heard within the signal window, no new source) · *"Approved, go ahead and build both"* (links declared by the check-in).

**INVENTORY** *(at `backend@5af2d4779`; grep + reads)*: `ReplicaInfo.Seen` is passed `true` always (`TrainingService.CheckIns.cs:137`); `RefusalCode.ReplicaNotSeen`
exists and nothing returns it (`Result.cs:24`); the contract already says *"a virtual one is always seen (E-28)"* (`ServiceShapes.cs:66`) · "heard within
`DeviceInputMerge.SignalSeconds`" is measured PER DEVICE today (`DeviceInput.cs:236-240`, `DeviceTickSystem.cs:127`) — ⛔ at check-in no device exists yet ·
the fake replica feeds a DEVICE (`ReplicaFeeds.Apply`: *"no device serves replica"*, `ReplicaFeeds.cs:45-50`) · `trackerHub` has no reader · a link is
`DeviceLinks {Peer0, Peer1}` — two network ids on the device (`DeviceLink.cs:21-31`), set by authoring and the editor form (`DeviceEquip.SetLink`,
`DeviceForm.cs:40, :46`) · the deploy server makes the man, his devices and their weapons in ONE batch with pre-allocated ids (`DeployProcessorSystem.cs:717-739`) ·
`DeployDeviceWire` has no link (`GameplayTopics.cs:65-78`) · `tr-device-equip-at-spawn` checks in `RF-V01` + `B-V01` UNLINKED.

```mermaid
classDiagram
  direction LR
  class CheckInRequest { <<existing>> Replicas[] · + Links : string[][] (pairs of replica ids, this request's only) }
  class ReplicaSightings { <<NEW, station side>> Heard(replicaId, wallNow) · Seen(replicaId, now) — heard within DeviceInputMerge.SignalSeconds }
  class IReplicaSighting { <<NEW seam, Hrot.Training>> Seen(station, replicaId) }
  class TrainingService { <<existing>> CheckIn: a NON-virtual replica not seen ⇒ ReplicaNotSeen · links validated }
  class DeployDeviceWire { <<existing, DDS>> + LinkTo : sbyte (index into the request's devices; −1 none), APPENDED }
  class DeployProcessorSystem { <<existing>> the one batch: writes DeviceLinks on BOTH ends with the pre-allocated ids }
  class ReplicaFeeds { <<existing, verify>> + a feed before any device (heartbeat) ⇒ Heard }
  TrainingService ..> IReplicaSighting
  ReplicaSightings ..|> IReplicaSighting
  ReplicaFeeds ..> ReplicaSightings : Heard
  CheckInRequest ..> TrainingService
  TrainingService ..> DeployDeviceWire : the station's deploy entries
  DeployDeviceWire ..> DeployProcessorSystem
```

```mermaid
sequenceDiagram
  participant H as replica hardware / fake replica
  participant RS as ReplicaSightings (station node)
  participant S as TrainingService.CheckIn
  participant St as station flow (deploy request)
  participant D as DeployProcessorSystem (one batch)
  H->>RS: a frame from R-0417 ⇒ Heard(R-0417, now)
  St->>S: CheckIn {replicas [RF-V01, B-V01], links [[RF-V01, B-V01]]}
  S->>S: each replica: virtual ⇒ seen · else IReplicaSighting.Seen(station, id) ⇒ false ⇒ ReplicaNotSeen
  S->>S: each link: both ids in this request, not the same, ≤ 2 per device ⇒ else InvalidParams naming the pair
  S-->>St: CheckInInfo (replicas + links)
  St->>D: DeployRequest devices[] — RF-V01 {LinkTo 1}, B-V01 {LinkTo 0}
  D->>D: pre-allocate both ids · DeviceLinks.Peer0 on each = the other · ONE batch (EquipAtSpawn, not an edit)
```

*What the pictures show that prose hid:* "seen" needs a record that exists BEFORE the device — the station's, keyed by replica id — and the service asks it
through a seam the host passes (the silent-default rule: a host that HAS the station's sightings passes them). A link is decided by the check-in and lands in the
creation batch, so both ends exist with it from their first frame.

| # | decision | rejected — one line |
|---|---|---|
| RS-1 | ⭐⭐ **a VIRTUAL replica (`driver.type: virtual`) is always seen**; any other is seen when its station heard it within `DeviceInputMerge.SignalSeconds` | applying it to virtual replicas: every check-in scenario would be refused |
| RS-2 | ⭐⭐ **`ReplicaSightings`** on the station node, keyed by replica id, fed by every replica input source (today the fake replica; the real adapter when built) — ⭐ the fake replica's `replica` do-row may feed BEFORE a device exists (a heartbeat) | reading the device merge: no device yet |
| RS-3 | ⭐ **`IReplicaSighting`** passed to the service by the host that composes it (editor, CGF); no sighting source ⇒ the service treats a non-virtual replica as NOT seen and says why | a static: the editor and CGF must not share one |
| LK-1 | ⭐⭐ **the CHECK-IN declares the links** (`links: [[a, b]]`, both in its own `replicas`) | the replica row: the same hardware is used unlinked (`tr-device-equip-at-spawn`) |
| LK-2 | ⭐⭐ **`DeployDeviceWire.LinkTo`** (sbyte, APPENDED — every node ships together) = an index into the same request's devices; the server writes `DeviceLinks.Peer0` on both ends in the batch | a link written after spawn: an edit in the undo journal, a frame late |
| LK-3 | ⭐ only this trainee's devices; a device takes at most two links (Peer0, Peer1) | a link to another trainee's device: needs his ids — later |

**Proof:** `tr-checkin-unseen-replica` (a non-virtual replica with no feed ⇒ `ReplicaNotSeen`, no man; the same replica fed ⇒ accepted) · `tr-device-linked-pair`
(as `dv-linked-target` through a check-in: SEND ⇒ the binoculars hold the marker's point ±2 m one tick later) · `tr-device-equip-at-spawn` unchanged (no links) ·
rails: the service refusal (virtual seen, unheard refused, heard accepted), the link validation, the wire round-trip, both ends linked in the batch.

**AS BUILT** *(backend, `2026-12-03`, CE-4730 + CE-4737 — built as drawn; deviations named)*: `IReplicaSighting` + `ReplicaSightings` live in `Hrot.Training` (no Fdp reference there — the host passes the window, `DeviceInputMerge.SignalSeconds`, and a clock over `DeviceClock`);
`TrainingService` takes the seam as its last ctor argument and `TrainingHost.ForNas(…, sightings:)` passes it; the editor passes it for its own host and — through `TrainingHostSlot(own, deviceClock)` — a FRESH one to every verify run's host
(`BeginRun`; rail `TrainingHostSlot_PassesItsSightings_ToTheRunsService`, asserted on the constructed host); `ReplicaFeeds` takes the run host's sightings and marks every non-dropped feed heard in `Frame`, on the feed's own clock (= `DeviceClock`),
whether or not a device exists; its `replica` row gained `heartbeat: true` (alone, true only). `ReplicaDef.NeedsHearing` (one reader of `driver.type`: `ReplicaDriver.TypeOf`, also behind `ReplicaRow.DriverType`) is RS-1.
Deviations: ① **`RefusalCode.InvalidInput`** for a bad link — there is no `InvalidParams` code (the params check uses `InvalidInput`); the sentence names the pair. ② **`LinkTo2` appended beside `LinkTo`** (both sbyte, −1 none): LK-3 allows two links per device
and `DeviceLinks` has two slots, one field could not carry the second. ③ **A link is honoured only when the peer names it back** (`DeployProcessorSystem.LinkPeers`): an unset sbyte reads 0 on every wire struct nobody filled, which must never become a link; the station flow writes both ends, so a
real link always agrees. ④ The server needs every device's id before the first is spawned, so `RoleSpawner` gained a trailing `preAllocatedNetId` and `DeployProcessorSystem` an optional `NetIdAllocator` (the pack passes `GameplayServerPack.AllocatorOf(creation)`); without one a linked request is
refused "links unavailable". ⑤ A replica with NO driver block counts as virtual (nothing physical to hear; the files require `driver.type`, an in-memory def may omit it). ⑥ **CGF passes no sightings** — a CGF node has no replica input source (a station's hardware is heard where the station runs), so a
non-virtual replica is refused there with *"no replica sighting source"*; the editor's LIVE host has sightings that nothing feeds yet (the real replica adapter is not built), so hardware replicas are refused there until it is.
Data: `RF-H01` (hardware rangefinder, `replica-usb-hid`, tracker `T-RF01`) added to `training/equipment/replicas.json` (and the git-ignored `data/shared/` copy, CE-4797). Grammar: `docs/DESIGN_Scenario_Regression.md` §14 FR-5 and §13 TG-1 (`checkIn.links`).
Proof as built: scenarios `tr-checkin-unseen-replica` and `tr-device-linked-pair` pass, plain and under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`, with every `tr-checkin-*`, `tr-device-*` and `dv-linked-target` (20 of 20 both ways).


## 24. MODE A — the check-in NAMES the scenario drone a station commands *(backend, `2026-12-05`; behaviors' [HANDOFF](../../blueprints/batches/HANDOFF_Behaviors_To_Backend_Drone_CheckIn_Pick.md) PK-1, CE-2522; build-state: BUILT — see its AS BUILT at the end of this section)*

> 🔒 **User, `2026-12-04`:** *"picking was only meant for drone predefined in scenario … trainee/instructor must simply pick the drone to operate and its id must come in checking"* · *"(at most if single drone in scenario then again nothing to pick)"*.

**INVENTORY** *(at `backend@1b3c9d145`; grep + reads)*: the pairing is ONE write — attribute `DeviceControls` 327 slot 0 through `EditRequests.Write`, sent by `DeviceCommands.Control` (`FDP/…/Devices/DeviceCommands.cs:22-38`, "serial callers only") and by the device form; ⛔ no other path to `ControlledEntities` (devices D-147a) · "a drone a station can command" = it carries `DroneLink` (`OperatedDrones.Of`, `OperatedDrones.cs:13-40` — the ONE trainee → drone path every drone measure reads) · the check-in already carries per-replica data keyed by REPLICA id (`params`, CE-4735, `TrainingService.CheckIns.cs:124`) and per-device links on the deploy wire (`DeployDeviceWire.LinkTo` / `LinkTo2`, §23 LK-2, `GameplayTopics.cs:78-82`) · the deploy server makes the devices in ONE batch with pre-allocated ids (`DeployProcessorSystem`, §23 ④) — a device does not exist until that batch lands · the flow surfaces only refusals today (`TrainingFlow.LastRefusal`); a check-in that is ACCEPTED but leaves a station unpaired has nowhere to say so.

```mermaid
classDiagram
  direction LR
  class CheckInRequest { <<existing>> Replicas · Params · Links · + Controls : replica → drone network id }
  class TrainingService { <<existing>> CheckIn: each Controls key is a replica of THIS request, one entry per replica, id > 0 ⇒ else InvalidInput naming it }
  class DeployDeviceWire { <<existing, DDS>> + Controls : long (APPENDED) — >0 that drone · −1 the scenario's ONLY drone · 0 none }
  class DeployProcessorSystem { <<existing, serial, the deploy server's node>> + a pending pairing list: when the device exists ⇒ DeviceCommands.Control(device, 0, drone) }
  class DeviceCommands { <<existing — THE pairing write>> Control(world, device, slot, entity) }
  class OperatedDrones { <<existing>> Of(world, man) — the trainee's drone }
  class TrainingFlow { <<existing>> + Pairing : the station's pairing line (cue flow(n).pairing) }
  CheckInRequest ..> TrainingService
  TrainingService ..> DeployDeviceWire : the station flow fills Controls (−1 for a droneStation replica with no entry)
  DeployDeviceWire ..> DeployProcessorSystem
  DeployProcessorSystem ..> DeviceCommands : the ONE write
  TrainingFlow ..> OperatedDrones : paired? names the drone, else "unpaired"
```

```mermaid
sequenceDiagram
  participant St as station flow
  participant S as TrainingService.CheckIn
  participant D as DeployProcessorSystem (serial)
  participant W as world (the deploy server's node — the brain)
  St->>S: CheckIn {replicas [DS-V01], controls {DS-V01: 1007}}
  S-->>St: accepted (shape checked only — the service has no world)
  St->>D: DeployRequest devices[] — DS-V01 {Controls 1007} (no entry and a droneStation ⇒ −1)
  D->>W: the one creation batch (the device, pre-allocated id)
  loop each frame until the device exists (bounded)
    D->>W: device alive? ⇒ resolve the drone: 1007, or −1 ⇒ the ONLY live DroneLink entity
    D->>W: DeviceCommands.Control(device, 0, drone) — or none (0 drones, ≥ 2 for −1, an id that is not a drone)
  end
  St->>W: OperatedDrones.Of(his man) ⇒ Pairing "paired: Drone 2" · else "unpaired: pair it in the device form"
```

*What the pictures show that prose hid:* the service can only check the SHAPE (it has no world); every world question — does the drone exist, is it a drone, is it the only one — is answered once, on the deploy server's node, the frame the device exists, and the pairing then goes through the existing write. The flow's line is read back from the world, so it cannot disagree with what was written.

| # | decision | rejected — one line |
|---|---|---|
| PK-1a | ⭐⭐ **`controls` on the check-in, keyed by REPLICA id** → the drone's network id from the LIVE world (the station UI / instructor picks it); `CheckInRequest.Controls` | an authored network id (S8) · one field for the whole check-in: a check-in may carry two controllers |
| PK-1b | ⭐⭐ **`DeployDeviceWire.Controls : long`, APPENDED** (every node ships together, §22.6 R-9): `>0` that drone, `−1` the scenario's only drone, `0` none | a separate pairing message: a second channel for one device's birth |
| PK-1c | ⭐⭐ **the pairing IS `DeviceCommands.Control(device, 0, drone)`**, called by the deploy server the first frame the device exists (a pending list, bounded by the deploy's own timeout) | ⛔ writing `ControlledEntities` in the creation batch like LK-2's `DeviceLinks`: D-147a — one path to `ControlledEntities`, the device form's and the verb's |
| PK-1d | ⭐ **"only drone"** = exactly one live entity carrying `DroneLink` (the `OperatedDrones` test); `−1` with 0 or ≥ 2 ⇒ no write, the check-in stands | refusing the check-in: the user — *"the station is simply unpaired"*, the instructor pairs it in the device form |
| PK-1e | ⭐ **the flow's `Pairing` line**, read from `OperatedDrones.Of(his man)` once his man is deployed: `paired: <name>` / `unpaired: …` (a cue `flow(n).pairing`) | a deploy-reply field: a second source for a fact the world holds |
| PK-1f | ⚠ **where it runs**: the deploy server's node — the brain (mode A: the device and the drone run their brains on one node until SD-C / DC-12) | — |

**Proof (R-4277, editor AND `scripts/cluster-verify-split.py`):** `dt-pick-one` (ONE drone, no field ⇒ `trainee:ci/device:1`'s `ControlledEntities.Entity0 != 0` within 3 s; he powers, arms, takes off — `dt-course-kit`'s press sequence) · `dt-pick-named` (TWO drones, the check-in names the second ⇒ his station names THAT one, never the first) · `dt-pick-none` (TWO drones, no field ⇒ accepted, `Entity0 == 0`, `flow(1).pairing` starts `unpaired`). Rails: the service's shape check (unknown replica, two entries for one replica, id ≤ 0 ⇒ `InvalidInput`), the wire round-trip, the pending pairing (device not yet alive ⇒ waits; alive ⇒ one `DeviceControls` write; `−1` with 0 / 1 / 2 drones), the flow's line. Gates: `DeviceEquipTests` (the pairing) + the check-in suites + every `tr-checkin-*` / `tr-device-*` + `dt-course-kit`.

⭐ **§24 AS BUILT (`2026-12-05`, backend, CE-2522; the prior READY-TO-BUILD state above is SUPERSEDED where it differs — each difference is in the table).** [NOTE → behaviors](../../blueprints/batches/NOTE_Backend_To_Behaviors_Drone_CheckIn_Pick_Built.md).

| row | as built |
|---|---|
| PK-1a | ✅ `CheckInRequest.Controls : ControlPick[]?` (`ControlPick(Replica, Entity)`, `ServiceShapes.cs`), carried to the station in `CheckInInfo.Controls`; `TrainingService.ControlsProblem` checks the SHAPE (a replica of THIS request, once, `Entity > 0`, else `InvalidInput` naming it). A scenario row writes `checkIn.controls: {"DS-V01": "Drone 2"}` — the drone's NAME, resolved by the verifier to the live network id (⚠ the handoff's `[{replica, entity}]` is the C# shape; the file never carries an id, S8) |
| PK-1b | ✅ `DeployDeviceWire.Controls : long` APPENDED (`GameplayTopics.cs`); `TrainingFlow.DevicesOf` fills it through `ControlsOf`: the named drone's id, `−1` for a `droneStation` replica with no entry, `0` for any other replica. Round-trip rail extended (hub and DDS) |
| PK-1c | ✅ `DeployProcessorSystem._pairings` (a `PendingPairing(DeviceNet, Controls, Deadline)` list, serial): `ResolvePairings` each tick — the device does not exist (`DeviceMarker.IsDevice` over the map) ⇒ wait, dropped at `SpawnTimeoutMs`; it exists ⇒ ONE `PairingWrite(device, drone)`, which IS `DeviceCommands.Control(device, 0, drone)` (the property is a seam only so a rail can count the writes). Cleared with the pending spawns when the world ends |
| PK-1d | ✅ `DroneFor`: `> 0` that network id when it is a live entity carrying `DroneLink`; `−1` the only live `DroneLink` entity (a query, once per request — a user action, not a frame); 0 or ≥ 2, an id that is no drone, or 0 ⇒ no write, the check-in stands |
| PK-1e | ✅ `TrainingFlow.Pairing` — computed on read from `OperatedDrones.Of(his man)` (nothing stored): `paired: <drone's name>` / `unpaired: pair it in the device form`; empty for a check-in with no `droneStation` replica or before his man exists. Cue `flow(n).pairing` (⚠ judge with `contains "paired: Drone 2"` / `contains "unpaired"` — the second word contains the first) |
| PK-1f | ✅ the deploy server's node; the split runs prove it where the deploy server sits on the brain (A) |
| as built, differs | ⚠ an UNPAIRED station carries **no `ControlledEntities` at all** (the component appears with the first pairing write), so a field cue `Entity0 == 0` cannot be read for it — `dt-pick-none` judges it by a `never Entity0 != 0` row plus the pairing line read back through `OperatedDrones` (the handoff's `== 0` is for a CLEARED slot, `dt-course-kit-stop`) · ⚠ a drone placed 8 cm up reads `FlightState.Airborne = 1` until it first flies, so "never left the ground" is judged by HEIGHT (`SimTransform.Position.2`), not by that flag |

**Rails:** `EquipmentRails.Controls_…` (the service's shape check, red-proved: the in-this-request test dropped ⇒ red) · `GameplayDeployServer{OverDds,OverLocalHub}Tests`: `TheTrainingFields_RoundTripTheWire` extended (`Controls` 7007 / −1), `APairing_WaitsForItsDevice_ThenSendsOneWrite_ToTheNamedDrone`, `TheOnlyDrone_IsPaired_NoneOrTwoIsNot` (0 / 1 / 2 drones, an id that is no drone, nothing asked) — red-proved: `−1` taking the first of two drones ⇒ the 2-drone row sends ⇒ red · `TheTrainingFlowTests.TheDeployWire_CarriesTheNamedDrone_MinusOne…` (the wire's `Controls` for named / unnamed / non-drone replicas) · `ScenarioChecksTests.CheckInControls_Parse`. Scenarios (`scripts/gen-drone-pick.py` → `scenarios/training/drone/`): **`dt-pick-one`** · **`dt-pick-named`** · **`dt-pick-none`** — PASS in the editor, plain and under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`, AND on `cluster-verify-split.py` (all three).

