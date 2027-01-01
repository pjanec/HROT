<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: §0 the answer key and the final takes · §1 what it teaches
stale-below: §3 (the takes as first walked, 2026-12) — superseded by §0
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R93 (this row, CE-13279)
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_11.md — batch 11 row 1 (dispatched at `c3f1a9ee94`)
  - docs/presentation/tutorials/TUTORIAL_T97_Into_The_Earth.md — the other "the map is flat and the world is not" row; its z-box two-step applies here too
-->
# T103 — Slopes and steep ground  *(batch 11 row 1, CE-13279)*

## 0 · The answer key and the final takes — walked `2027-01-01`, through the UI only

`scenarios/tutorials/tut-103-slopes-and-steep-ground` on `city-battle`: ⭐ **PASS 3 / 3**, golden recorded (`2027-01-01`): round the ditch's end, never in it, and there

| # | type | the take (on screen) | subtitle |
|---|---|---|---|
| 103.1 | 🖥 | **city-battle** ▸ Friendly **M1 Abrams**; *Neutral… ▸* **Anti-tank ditch**, one click per vertex across its way, **Enter** | Eighty metres of ditch. |
| 103.2 | 🖥 | the tank ▸ **Move to location** straight over it ▸ **Apply** | The order goes straight across. |
| 103.3 | 🎬 | Preview: the tank turns along the ditch, round its end, and on to the point | The tank does not. |

**Weak spots — shown, not hidden:** the berm and the 24.7° flank are the models' (`front-vehicle-unreachable`, `front-slope-vehicles`).

**Editor gaps found:** none. ⛔ §3's "the key does not claim the go-round: it crosses in 11.5 s" was wrong: read off the arrival time; the track goes round the east end.

## 1 · ⭐ What it teaches — **the ground refuses, and the vehicle gets as close as it can**

| | |
|---|---|
| ⭐⭐⭐ **a vehicle sent where it cannot go does NOT fail — it stops at the nearest point it CAN reach** | `front-vehicle-unreachable` (CE-13007): *sent into the ditch, the tank drives to the **nearest reachable point*** · *sent onto the berm top, the technical does* · *the tank does* ⇒ ⭐ an order is not a promise, and a refusal is not an error |
| ⭐⭐ **the limit is the TYPE's, not the driver's** | *the pickup (rated ~20°) **never reaches** the 24.7° flank's point*, while the tank *"climbs as near as its plan allows — within 30 m, never standing"* ⇒ ⭐ two vehicles, one order, two different nearest points |
| ⭐⭐ **obstacles are gone round, not through** | `front-slope-vehicles` **13/13**: *Tank AT and Technical AT get round the anti-tank ditch* · *Tank and Technical get round the 3 m berm* · with a **flat-drive control** (*ends within 22 s*) so "got round" is not just "was slow" |
| ⭐ **and a man is not a vehicle** | `front-slope-walk` · `lt-ladder-removed` — what a person climbs, and what happens when the ladder is taken away |

## 2 · ⭐⭐ INVENTORY

⭐ **Graph:** `search_graph {"name_pattern":".*Slope.*|.*Gradient.*|.*Climb.*","label":"Class"}` → **5**: **`ClimbLinks`** and **`ClimbReach`**
(`FDP/Toolkits/Fdp.Toolkits/Navigation/`) are the production pair; the rest are tests/fixtures (`SlopeFixture`, `DeadReckoningSlopeStepTests`,
`TheImportedSlopeLooksTests`).
⇒ ⭐⭐ **climbing is NAVIGATION, not a behaviour** — ⛔ nothing here for the tutorial to author per vehicle, exactly as T26 found for fording.
⚠ `label:"Class"` hides structs, fields and static rules — and the per-type slope ratings are almost certainly **fields** *(T26's lesson: backend
corrected me there with `Gen.Locomotion.FordingDepthM` and friends)*, so ⛔ **the rating's home is NOT established by this query.**

| model | |
|---|---|
| ✅ **`front-slope-vehicles`** | **13 / 13** — the ditch, the berm, both vehicle types, and the flat control |
| ✅ **`front-vehicle-unreachable`** | **5 / 5** — the nearest-reachable-point rows, and the pickup that never arrives |
| ✅ **`front-slope-walk`** | **6 / 6** |
| ✅ **`lt-ladder-removed`** | **4 / 4** |

⭐ **4 of 4 · 28 rows · 0 failures** *(`20261227-172406`)*.

## 3 · Takes — ⭐ **walked `2026-12-27`**

⭐ Answer key: **`scenarios/tutorials/tut-103-slopes-and-steep-ground`** on **`city-battle`** *(9.6 MB — the model's own terrain, and small)*, ⭐ now a **regression test** *(`checks.json`, **1/1**)* like T28's and T8a's.

⚠⚠ **Writing that check found a defect in MY OWN KEY, `2026-12-28`.** 📐 As first walked, the tank sat at `(730,170)` and was ordered to `(760,120)` — ⛔ **SOUTH, away from the ditch at y = 200**: the move never crossed it, so the key did not exercise its own lesson. ⭐ Re-walked: the order now goes to **`(730,245)`**, the far side. ⇒ 🔒 **that is exactly what R-4277 says a machine-checked row is for** — the walk looked right and was not.

⛔ **And the key does NOT claim the go-round:** measured, the tank crosses in **11.5 s (~6.5 m/s over 75 m)**, so this 80 m hand-drawn ditch does not demonstrably stop it — an invented *"never stands in the ditch"* row **FAILED** and was removed rather than weakened. ⭐ The blocking behaviour is `front-slope-vehicles`' job *(13/13, with its flat-drive control)*; the key proves only that the authored scenario loads, orders and drives.

| # | | the take | what the editor answered |
|---|---|---|---|
| 103.1 | ✅ | **Place the two vehicles** — `M1 Abrams` (TKB **100**) and `Technical (HMG)` (TKB **104**) | ⭐ the pair the models contrast: one climbs the 24.7° flank, one never will |
| 103.2 | ⭐⭐ | **Find the obstacle** — ⛔ *not* in `Map Graphics...` | ⭐ **the ditch and the berm are ENTITIES**: the `Neutral...` picker (376 entries) lists **`Anti-tank ditch`**, **`Berm`**, **`Ditch`** — TKB **8818 `Terrain Feature`** |
| 103.3 | ⭐⭐ | **Draw it** — one click per vertex, then **`Return`** | ⛔ a single click leaves nothing: ⭐ **a terrain feature is DRAWN, exactly like a route** |
| 103.4 | ⭐ | **Order the tank across it** — `Move to location`, pick the far side | saved as **`MoveToLocation { target: [760, 120, 2] }`** |
| 103.5 | ⭐⭐⭐ | **Read the Move form** | `Location · Speed · Arrival radius · Road use · **Ford** · **On**` ⇒ ⭐⭐ **a VEHICLE's Move offers `Ford` and `On`, which a rifleman's does not** *(T96 measured four fields)* — the form follows the unit |

### ⭐⭐ What the walk taught

| | |
|---|---|
| ⭐⭐⭐ **the ground's obstacles are ENTITIES, not map decoration** | ⇒ a reader builds terrain the same way they build an army — the ditch has `TerrainFeature` **and** `EditablePolyline`, so it can be reshaped later |
| ⭐⭐ **"drawn, then `Return`" is a GENERAL gesture** | 📌 learned on T107's route, re-used here unchanged ⇒ ⭐ worth teaching ONCE, early, and referring back |
| ⭐ **the order form is context-sensitive** | ⭐ `Ford` appears for a vehicle ⇒ the tutorial can show the same task meaning different things to different units |

⚠ **Not walked:** the 24.7° flank's *nearest-reachable-point* behaviour is a RUN result, not an authoring one — ⭐ the models already prove it
*(`front-vehicle-unreachable` 5/5)*, so the walk authors the situation and points at them.

⭐ The standing opening (`DESIGN_Simulated_User_Input.md`), and ⭐⭐ **T97's z-box lesson applies here too**: a slope is a place where the
map's flatness and the world's shape disagree, so a take that sends a vehicle *onto a berm top* must say whether the height came from the pick or
was typed.
