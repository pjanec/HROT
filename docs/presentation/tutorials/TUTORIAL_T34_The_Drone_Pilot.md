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

## 3 · Takes — 🔨 **walk STARTED `2026-12-25`; the cast is not placeable yet**

| # | ✓ | what the person does | measured |
|---|---|---|---|
| 34.1 | ✅ | **New scenario** on **`berlin`**, camera on the cast | ⭐ `lookAt [-300,-295]` ⇒ `rect2D` **x −1100…0 · y −600…0** (try 1). ⚠ The default view was **x 1366…5010** — the cast sits at **−300,−300**, so an unposed walk clicks nowhere (the camera trap, third time) |
| 34.2 | ✅ | **resolve the cast from the models' TKB types** | ⭐⭐ **642 = `Drone station` · 2002 = `InfantrySoldier` · 407 = `Recon drone`** — all three named by `GET /tkb/types/{tkbType}` |
| 34.3 | ⛔ | **place them** | ⛔⛔ **all three: *"no row matched in the picker"*** searching `Drone` / `InfantrySoldier` / `Recon` |

### ✅ ANSWERED `2026-12-25` — **the product is FINE; both faults were mine**

📐 **Measured with the editor up and the camera right** (`search "drone"`): **`isOpen true · listedCount 54 · layout Grid · 54 of 54 entries carry
rectangles`**, and the list contains **`Drone station`**, **`Recon drone`**, `Drone team post`. ⭐ `search "soldier"` ⇒ 39, incl. `Rifleman`,
`Officer`, `Pilot`, `Paratrooper`.
⇒ ⛔⛔ **"the picker cannot place a device" was NEVER true** — ⭐ I declined to file it, and that was right: it would have been a false gap against
another lane's work. **Four for four tonight: every "the editor cannot…" I was tempted by turned out to be my own harness.**

⚠ **One real catalogue fact did come out of it:** ⛔ **TKB 2002's internal name `InfantrySoldier` is NOT a picker label** — the picker offers
`Rifleman`, `Officer`, `Pilot`… ⇒ ⭐ **`GET /tkb/types/{t}` gives the TYPE's name, which is not always the CATALOGUE's label.** The type rule gains a
step: resolve, then **confirm the name appears in the picker's `listed`**, and search by a word that does.

⛔ **What is still unfinished is harness work, not product work:** with the picker proven healthy my `add_entity` still reports *"no row matched"*
for `Drone station`. ⇒ the next session fixes the matcher (and the `Recon` → Scenario-Macro trap), then places the cast.

### ⛔ The other fault — **how I read `rect2D`**

⭐⭐ **The picker is fine.** 📐 With the camera genuinely on the cast the menu opens: `['Add Entity', 'Measurement Tool']` → `['Friendly...',
'Hostile...', 'Neutral...', 'Map Graphics...']`. ⇒ ⛔ **"the picker does not offer devices" was never true** — I did not file it, and this is why.

⛔⛔ **The real defect: `rect2D` is `[minX, minY, maxX, maxY]`, and my "covers" test read it as `[x, y, w, h]`**
*(`DebugApiService.View.cs:40` — `new JsonArray(lo.X, lo.Y, hi.X, hi.Y)`)*. ⇒ the pose loop judged a correct view wrong, gave up silently, and the
walk then reported *"no row matched in the picker"* — ⚠ **which reads exactly like a catalogue problem.** ⭐ Written up in
`DESIGN_Simulated_User_Input.md`, with the cheap check that needs no arithmetic: **an empty map menu is the real "the click landed nowhere" signal.**

### ⛔ HISTORY — the open question, before it was answered

📐 **What is known:** the three names are exact (from the TKB itself), the camera covered the spot, and the walk's own guard reported no row whose
name equals the one asked for. ⛔ **What is NOT known:** whether the picker listed *other* rows (a different label, e.g. a category suffix) or
*nothing at all* — ⚠ **my harness cannot tell those apart**, and the probe that would have answered it ran after the editor had exited.

⇒ ⭐ **The next step is one probe, not a conclusion:** with the editor up, open *Add Entity*, type `drone`, and dump the rows.
⛔ **I am deliberately NOT yet filing "the picker cannot place a device"** — that is exactly the shape of claim this lane has been wrong about
before *(CE-18030 "the editor publishes no panels", CE-18035 twice, CE-18036 as P1)*, and each time the cause was my own harness.

⚠ **If the probe shows the picker genuinely does not offer devices and bare soldiers**, that is a real editor gap and mine to design and build
(R-18001 / R-4436) — a tutorial about a drone station cannot be walked if its cast cannot be placed.

## 4 · Notes

⭐ The usual opening (`DESIGN_Simulated_User_Input.md`): pose the camera and assert `rect2D`; resolve **642 / 2002 / 407** through
`GET /tkb/types/{tkbType}` rather than guessing names; verify each placed entity's type against the model.
⚠ **The interesting UI question this tutorial must answer:** *how does a person author `ControlledEntities` slot 0?* — if there is no friendly way
to pair a station with its drone, that is a gap for me to design and build (R-18001 / R-4436), filed before the take is written.
