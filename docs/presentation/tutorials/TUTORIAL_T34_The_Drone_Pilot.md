<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: §1 what it teaches · §2 the INVENTORY · §3 takes (to be walked)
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

## 3 · Takes — ⏳ to be walked

⭐ The usual opening (`DESIGN_Simulated_User_Input.md`): pose the camera and assert `rect2D`; resolve **642 / 2002 / 407** through
`GET /tkb/types/{tkbType}` rather than guessing names; verify each placed entity's type against the model.
⚠ **The interesting UI question this tutorial must answer:** *how does a person author `ControlledEntities` slot 0?* — if there is no friendly way
to pair a station with its drone, that is a gap for me to design and build (R-18001 / R-4436), filed before the take is written.
