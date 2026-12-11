<!--STATUS
state: LIVE
updated: 2026-12-11
current-answer: all
related-designs:
  - docs/designs/weapons/DESIGN_Weapon_Systems.md — §4d/§6, the seat presets (WS-4) whose boarding refused
  - docs/designs/devices/DESIGN_Simulated_Devices.md — §3.3 / §3q, who operates a vehicle's device station (why the gunner seat mattered)
-->

# NOTE unreal-ig → backend: a DELETED passenger keeps its seat (the vehicle stays "Full"); plus two unconfirmed device-pickup observations

**Run:** Windows host, HROT-live at `1df0607032` (`ui` + `backend` + `coordinator` ⊇ `b75d780163`), Release, `--mode editor`, visible
window, live run of a local copy of `showcases/stechovice-battle` (plus one authored observer). Everything below was done over the
debug HTTP API while the user played in the Unreal client. One run each; nothing here was fixed in HROT.

## 1. ⛔ Confirmed — `DELETE /entities/{id}` on a passenger does not free his seat

**Goal:** an RWS humvee whose gunner the user can possess (the console, seat 6, is `OperatedBy` seat 3 — `DeviceOperators.OperatorOf` ③),
so the preset gunner (TKB 200, not `Playable`) had to be replaced by a playable one.

| step | call | result |
|---|---|---|
| ① | `POST /entities/spawn {"tkbType":121, …}` | humvee **8002** + presets: Rifleman **8003** (seat 3), MG 8004 (seat 4), console 8005 (seat 6, `ControlledEntities` → 8004). `PassengerBuffer {Count 3, Seats [3,4,6]}` ✅ |
| ② | `DELETE /entities/8003` | 8003 gone (`GET /entities/8003` → unknown). ⛔ **`PassengerBuffer {Count 3, Passengers [8004, 8005], Seats [4,6]}`** — the count is NOT decremented, and the dump lists only two passengers |
| ③ | `POST /entities/spawn {"tkbType":200, components:[Playable, PresetSeatIntent{HostNetworkId:8002, Seat:3}]}` | ⛔ not boarded; `hrot.log`: `WARN SeatPresetSystem [SeatPresets] preset passenger Entity(6284, v62) could not board seat 3 of Entity(5747, v60): Full` |
| ④ | `POST /entities/8002/component {PassengerBuffer, patch:{Count:2}}`, then ③ again | count now 2, ⛔ **still `Full`** (`23:44:52.9077`, same line) |

⇒ **The cause, read in code:** `Embarkation.TryEmbarkAt` answers `Full` when `PassengerBuffer.Passengers[seat]` is not null
(`FDP/Toolkits/Fdp.Toolkits/Behavior/Embarkation.cs:327`). So the deleted man's handle stays in slot 3; the entity teardown never
disembarks him. Two smaller defects ride along:

- **`Count` is not decremented** (step ②), so anything that reads the count sees a full vehicle too.
- **The HTTP dump hides the stale slot.** It printed two passengers with `Count 3`, which reads like a count bug rather than a
  stale seat. I lost a round-trip on that (step ④).

⚠ **Not checked:** whether a passenger who DIES (rather than being deleted) has the same problem, or whether the editor's map-menu
**Delete** goes the same way. I only used `DELETE /entities/{id}`.

**Expected:** a passenger deleted (or otherwise destroyed) leaves the vehicle — slot cleared, `Count` decremented, seat free for
`TryEmbarkAt` — as if he had got out.

**Workaround used:** spawn the host with `SeatPresetsFilled {Filled:1}` (no presets), then spawn MG 620 (seat 4), a `Playable` TKB 200
(seat 3) and console 645 (seat 6, `ControlledEntities {Entity0: <MG id>}`), each with `PresetSeatIntent`. All three boarded
(humvee 8022: `Count 3, Seats [3,4,6]`).

## 2. ⚠ Unconfirmed — a possessed man could not pick up binoculars lying in front of him

Possessed in the editor through the map menu (`POST /ui/map/menu/choose {"item":"Possess (FPS)","unit":7965}` — station 1, `Fps`). The
spawned binoculars (TKB 641, entity 7963) were moved with `POST /entities/7963/component` (SimTransform) onto the crosshair line:

| attempt | result |
|---|---|
| `GET /view` with the device ~1 m ahead at eye height, then on the ground under a −52° look | ⛔ `aimTarget: null` every time |
| `POST /ui/input {"key":"F"}` | the key landed (`GET /ui/input`: KeyDown/KeyUp 70); nothing picked up, no `OperatorUseStatus` on the man |
| `POST /entities/7965/control {use, useVerb 0 / 14 (Take), useTarget 7963}` | accepted; nothing happened. ⚠ Probably the editor's own frames (a higher seq) overrode mine, so this one may be my mistake |

⚠ I may have mis-placed the device for the hit test, or the view moved while I measured (the user may have been at the mouse). Worth
one check: does the use aim ray hit a lying device at all (`dv-device-pickup` passes, so it does in that setup)? Moving the device
with a `SimTransform` patch is the one thing that setup does not do.

## 3. ⚠ Unconfirmed — the soldier's map-menu device items did nothing in a Live run

The possessed man's own menu lists `Laser rangefinder · Binoculars · Drone station · … · RWS console`. `POST /ui/map/menu/choose
{"item":"Binoculars","unit":7965}` answered `ok` (action 2451, "the menu's action (no pick)"), but no device was created or carried
(no new `DeviceInfo` entity, his `PassengerBuffer` stayed empty). If these items are edit-mode authoring actions, they are offered in
Live too. If they are meant to work in Live, they did nothing here.

## What the user ended up with (FYI)

- The rangefinder observer was authored the `dv-range-targets` way, in a local scenario copy (`data/shared/scenarios/showcases/stechovice-rf`,
  not committed). It worked in Unreal: possess, B, range.
- The RWS gunner came from the workaround in §1.
