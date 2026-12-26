<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: §1 what it teaches · §2 the INVENTORY · §3 the takes · §4 what the walk found · §5 the answer key
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R24 (this row, CE-13202)
  - docs/designs/devices/DESIGN_Simulated_Devices.md — ⭐ the owning design: a device, its channels, who may drive it
  - docs/designs/devices/DESIGN_Device_Clock_And_Pause.md — the device clock (the battery's time base)
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_4.md — batch 4 row 1
  - docs/DESIGN_Simulated_User_Input.md — the camera recipe, the picker-name traps, the TKB-type rule
-->
# T34 — The drone pilot  *(batch 4 row 1, CE-13202)*

## 1 · ⭐ What it teaches — **a station, a soldier, and a drone that can lose its link**

| | |
|---|---|
| ⭐⭐⭐ **the pairing is a COMPONENT on the station, not an order** | the station holds **`ControlledEntities`** (slot 0 = the drone); the drone's brain *"finds its station"*. ⇒ ⭐ the tutorial AUTHORS a link, it does not command one |
| ⭐⭐ **a device has POWER and STATE** | `dv-drone-fly`: *before POWER the station is OFF* → *POWER: the drone answers — **LINKED*** |
| ⭐⭐ **the camera is driven in STEPS** | `dv-drone-camera`: *CAM DOWN twice: **−30°*** · *CAM UP: **−15°*** ⇒ a real control surface, not a free look |
| ⭐⭐⭐ **the link can FAIL, and failing is DESIGNED behaviour** | `dv-drone-jammed`: *JAMMED in the bubble* → *the failsafe **hovers*** → *then **returns home*** → *the station shows **FAILSAFE*** |
| ⭐ **and the battery is a clock** | `dv-drone-battery-out`: *down where it is* · *the station shows it coming down* |

⇒ ⭐⭐ **the lesson is the LINK, not the flight** — three of the four models are about the link holding, breaking, or running out.

## 2 · ⭐⭐ INVENTORY

⭐ **Graph:** `search_graph {"name_pattern":".*DroneStation.*|.*ControlledEntities.*","label":"Class"}` → **total 11** —
`ControlledEntities` (`FDP/Toolkits/Fdp.Toolkits/Behavior/Devices/`), **`DroneStationBehavior`** (27-202), `DroneStationBlackboard`,
`DroneStationChannels`, **`DroneStationHudGizmo`** (39-732) and its **`DroneStationHudFrameRail`**.
⚠ **The `label:"Class"` caution applies** (it hid a struct, fields and a rule earlier today) — ⭐ the owning design is
`docs/designs/devices/DESIGN_Simulated_Devices.md`, read before the walk.
⭐ **There is already a frame rail for the station's HUD** ⇒ per **T-1**, any new assertion extends `DroneStationHudFrameRail`, ⛔ never a new class.

| model (all on **`berlin`**) | cast | rows |
|---|---|---|
| **`dv-drone-fly`** (3) | `Drone station` **642** · `Operator` **2002** · `Drone` **407** (has `Behavior`) | the pairing (`ControlledBy`) · the station flies it (`ControlledEntities` slot 0) · OFF before power · **LINKED** after |
| **`dv-drone-camera`** | the same | films through its drone · powered · **CAM DOWN ×2 = −30°** · **CAM UP = −15°** |
| **`dv-drone-jammed`** (4) | **+ `Jammer` 113** | jammed in the bubble · failsafe **hovers** · **returns home** · the station shows **FAILSAFE** |
| **`dv-drone-battery-out`** | the same | the battery runs out · down where it is · the station shows it · down at the end |

⭐⭐ **Note the station carries `IsEmbarkedTag`** — it is *carried by the operator*, which is why the cast is three entities and not two.

### ⚠ Models checked at the start — **3 of 4 pass** *(`20261225-093123`, after merging drone `efe879f4`)*

| | |
|---|---|
| ✅ `dv-drone-fly` · ✅ `dv-drone-camera` · ✅ `dv-drone-jammed` | the link, the camera steps and the failsafe all hold |
| ⛔ **`dv-drone-battery-out`** | 6 rows pass; **"far from home: it came down where it was" never fires** — at t 15 s the drone is **54 m further along** than the golden. **NOTE sent to drone** |
| ⚠ two **stale goldens** | `dv-drone-jammed`'s jamming moved **`DroneLink` → `RadioLink`**, and LINK LOST shifted 22.75 → 30.75 s |

⭐⭐ **I merged drone (236 commits) and re-ran: identical** ⇒ ⛔ **not the stale-tree case** that explained the AAV7 report this morning — ⭐ the
habit of saying which of their commits the tree holds is what makes that statement worth anything.

⭐ **The tutorial goes on against the three green models** — the battery take is written from `dv-drone-battery-out`'s six passing rows.

## 3 · Takes — walked `2026-12-26`, UI only

| # | type | on screen — the gesture | subtitle (≈ 3 s) | walked |
|---|---|---|---|---|
| 34.1 | 🖥 | a blank scenario on `berlin`, the 2-D map framed on (−290, −395) | An open field: one soldier, one drone. | ✅ ⚠ the blank came from `POST /scenario/new`, as in T17 |
| 34.2 | 🖥 | right-click the ground ▸ *Add Entity ▸ Friendly…* ▸ `rifleman` ▸ **Rifleman** ▸ *Place on map* ▸ click | The pilot is an ordinary soldier. | ✅ TKB 200 |
| 34.3 | 🖥 | the same ▸ `recon` ▸ **Recon drone** ▸ *Place on map* ▸ **Shift+click** 20 m away | Hold Shift: the drone starts on the ground. | ✅ TKB 407, z 0. ⚠ a plain click puts it in the air at 120 m (§4) |
| 34.4 | 🖥 | right-click the soldier ▸ *Equip ▸* **Drone station** | Give him the station. It goes into his kit. | ✅ TKB 642, kit seat 4 |
| 34.5 | 🖥 | select him ▸ *Unit ▸ Kit* ▸ click the **Drone station** row | Click it to open its own form. | ✅ since CE-18038 |
| 34.6 | 🖥 | *Device ▸ Controls 1* ▸ *Pick on the map* ▸ click the drone | This station flies that drone. | ✅ since CE-18037 — `ControlledEntities` slot 0 |
| 34.7 | 🖥 | select the drone ▸ *Orders ▸ + Add task* ▸ **Remote pilot** ▸ *Add* ▸ **Apply** | The drone waits for its pilot, not for a plan of its own. | ✅ |
| 34.8 | 🖥 | 700 m north ▸ *Add Entity ▸ Neutral…* ▸ `jammer` ▸ **HMMWV (drone jammer)** ▸ place | A jammer: its bubble is 400 m wide each way. | ✅ TKB 113 |
| 34.9 | 🖥 | *Ctrl+S* | Save. | ✅ |
| 34.10 | 🎬 | Preview: possess the soldier, view the station, POWER, CAM DOWN ×2, CAM UP | Power on. The camera tilts in steps. | the key's rows P, C |
| 34.11 | 🎬 | ARM, TAKEOFF, the stick forward | Up, and north. | the key's row F |
| 34.12 | 🎬 | LINK LOST, JAMMED on the station's screen; the drone hovers, turns back, lands | The link is gone. The drone knows what to do. | the key's rows J |

## 4 · What the walk found

| id | what | state |
|---|---|---|
| CE-18037 (a new station could not be paired) | the Device form said *"controls nothing"* until the station was paired already — no way to pair the first time | ✅ fixed |
| CE-18038 (a Kit row did not open its device) | only the ORBAT led to a carried device's form | ✅ fixed |
| CE-18039 (a carried device took its carrier's clicks) | on the 2-D map a right-click on the soldier selected his station | ✅ fixed |
| ⭐ not a gap: a drone placed by a plain click starts at 120 m | the design (Map Interaction Q3): an aircraft is placed in the air, Shift parks it. ⚠ In the air the station's sequence never starts: *LINKED ▸ ARM ▸ TAKEOFF* is for a drone on the ground | taught in 34.3 |
| ✅ the battery take | the recon drone ▸ *Unit* ▸ **Battery (%)** ▸ type **3** ▸ save as a second scene. Preview: it flies out, hovers, the station warns *BATTERY LOW — RETURN HOME*, then *BATTERY EMPTY*, and it comes down where it is. Subtitle: *"Three per cent. It will not come home."* | `2026-12-26`, UI ⚠ the copy under a new name was made by `POST /scenario/save`. Key `tut-34b-the-battery` **PASS 6 / 6**, golden recorded: low at 2.75 s, empty at 55 s. ⛔ The model `dv-drone-battery-out` flies a bomber; this take does not (R-4445). Found and fixed: CE-18051 (no battery on the form), CE-18052 (a percent row refused a typed 3) |

⭐ **How a person pairs a station (the question this file opened with):** 34.4–34.6.

## 5 · The answer key

`scenarios/tutorials/tut-34-the-drone-pilot` — ⭐ **PASS 14 / 14** (`scripts/scenario-regression.sh tut-34-the-drone-pilot`, 59 s, `2026-12-26`): LINKED at 2 s, the camera −30° then −15°, flying at 8 s, JAMMED and FAILSAFE at 33.5 s, turning home at 38.5 s, down within 30 m of its launch point at the end. The golden is recorded and a second run gives the same. ⚠ Judged by its rows; not yet watched as a picture.
