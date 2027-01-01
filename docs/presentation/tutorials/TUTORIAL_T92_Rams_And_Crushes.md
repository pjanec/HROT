<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: §0 the answer key and the final takes · §1 what it teaches
stale-below: §3 (the takes as first walked, 2026-12) — superseded by §0
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R82 (this row, CE-13262)
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_From_Drone_Batch_3.md — batch 3 row 4 (dispatched at `fbda9ba9ad`; retargeted from drone)
  - docs/presentation/tutorials/TUTORIAL_T103_Slopes_And_Steep_Ground.md — the ground refusing a vehicle; here it is another VEHICLE in the way
-->
# T92 — Rams and crushes  *(batch 3 row 4, CE-13262)*

## 0 · The answer key and the final takes — walked `2027-01-01`, through the UI only

`scenarios/tutorials/tut-92-rams-and-crushes` on `bt-range`: ⭐ **PASS 9 / 9**, golden recorded (`2027-01-01`): one car flat under the tank, one shoved 15 m and more by the blade; neither driver scratched, nobody fires

| # | type | the take (on screen) | subtitle |
|---|---|---|---|
| 92.1 | 🖥 | *New scenario…* ▸ **bt-range**. Neutral **Pickup (Toyota)** at (150, 150); Hostile **T-72** 25 m south of it, dragged north | A parked car. And forty-one tonnes. |
| 92.2 | 🖥 | T-72 ▸ **Orders ▸ + Add task ▸ Ram target**, *Target* the car, **Speed** 6 ▸ **Apply** | Drive at it. Not round it. |
| 92.3 | 🖥 | the same pair again 28 m east: **Pickup (Toyota)** and **Bulldozer (D9-class)**, **Ram target**, **Speed** 3 | The same order, another machine. |
| 92.4 | 🎬 | Preview: the tank drives onto its car and leaves it flat; the blade takes the other one along | One goes over. One pushes. |

**Weak spots — shown, not hidden:** the cars are neutral on purpose: beside an enemy car the tank answers the enemy first and the ram waits (`vv-tank-crushes-car` has the same pair as enemies, without a second one near).

**Editor gaps found:** none.

## 1 · ⭐ What it teaches — **the vehicle is a WEIGHT, and every model pins HOW the thing died**

⭐⭐⭐ **The batch's most precise models.** ⛔ None of them settles for *"the car is destroyed"* — each names the **mechanism**, and each carries a negative
that rules out the plausible wrong one.

| | ⭐ the row that does the work |
|---|---|
| ⭐⭐⭐ **crushed, not shot** | `vv-tank-crushes-car`: *"the pickup is **CRUSHED (flat), not knocked out by fire**"* · *"the tank is **not stopped** at the pickup: it drives **ONTO** it (centre at y 147.5, where a stop holds it at about 143)"* ⇒ ⭐⭐ **two readings separated by 4.5 m** — ⛔ a stop and a drive-over would both "destroy the car"; only the coordinate tells them apart |
| ⭐⭐⭐ **the wheels kill, not a radius** | `ua-dozer-runover`: the Victim is killed by the dozer **driving over him** — ⛔ and **the Bystander BESIDE THE BLADE is untouched** ⇒ ⭐ the negative is the lesson: ⛔ a blast-shaped kill would have taken both |
| ⭐⭐ **two solids never occupy one place** | `vv-car-rams-truck`: ⛔ *"the pickup is **never inside** the HMMWV (centres closer than their half lengths)"* — then both hurt, and **the HMMWV is not moved** ⇒ ⭐ a geometric negative: the ram stops at contact |
| ⭐ **a blade SHOVES** | `vv-dozer-pushes-car`: pushed **at least 5 m north** |

⇒ ⭐⭐ **This is the row to point at when someone asks what a machine-checked cue buys over a human reading a log.** ⛔ *"The car was destroyed"* reads
the same in all four; the models disagree about **what killed it**, and say so in metres.

### ✅ Models — **4 of 4, 16 rows** — ⭐⭐ **every mechanism distinction holds**

| | |
|---|---|
| ✅ `vv-tank-crushes-car` **5/5** | ⭐ crushed flat **and** the tank at y 147.5, not stopped at 143 — **the 4.5 m that tells a drive-over from a stop is real** |
| ✅ `ua-dozer-runover` **3/3** | ⭐ the victim dies under the wheels, **the bystander beside the blade is untouched** — ⛔ not a blast-shaped kill |
| ✅ `vv-car-rams-truck` **4/4** | the pickup is **never inside** the HMMWV; both hurt; the HMMWV unmoved |
| ✅ `vv-dozer-pushes-car` **4/4** | pushed ≥ 5 m north |

⇒ ⭐⭐⭐ **§1's claim is now MEASURED, not argued:** the four models agree the car is destroyed and disagree — correctly, in metres — about **what did
it.** ⛔ Nothing to report to another lane.

## 2 · ⭐⭐ INVENTORY

⭐ **Graph:** to be run against the collision/crush seam before the walk (`.*Collision.*`, `.*Crush.*`, `.*Ram.*`, `label` `Class` **and** `Interface`).
⚠ **The standing prior from T105 and T26 holds:** mass, blade and crush figures are most likely **data on the vehicle type**, not named classes —
⛔ and `label:"Class"` cannot see fields, so an empty result proves nothing (`check_index_coverage` is unavailable through the CLI).

## 3 · Takes

### ✅ 92.1 — the tank drives over the pickup  *(walked `2026-12-29`)*

| step | what the editor did |
|---|---|
| **M1 Abrams** → `TKB 100` · **Pickup (Toyota)** → `TKB 106` | both placed from the picker |
| the tank's **Orders** tab ▸ *Move* | ⭐ its fields publish: **Location · Speed · Arrival radius · Road use · Lights**, and a `then: when done` |
| `pick_location_of("Location", 150, 190)` ▸ **Apply** | `MissionPlanQueue.TaskCount 1` |
| play at 4× | ⭐⭐ **tank at (148, 199), pickup `Health.Current` **0**, order `Done`** — ⭐ the drive-over of §1, done by hand |

⭐ **A detail worth keeping:** a ground vehicle's Details offers **`Unit · Brain · Orders · Components`** — ⛔ **no `Home runway`** ⇒ ⭐ that tab is
aircraft-only, which is exactly why the view must publish `applies: false` rather than nothing (T89 §89.2, CE-18105).

### ⛔⛔ 92.2 — **the lesson that cost the most: PLACE WHERE THE MODEL PLACES**

📌 My first attempt put the tank at **(600, 150)** and the pickup at **(600, 420)** on `bt-range`. ⭐ Both placed cleanly, both reported a real
`SimTransform`, and the terrain accepted the clicks — ⛔ **but every Move failed instantly**: `MissionPlanQueue.LatestOutcome: "Failed"`,
`LocomotionChannel.Status: "Failure"`, the tank motionless at 4× for **285 s of sim time**.

⭐⭐ **The answer was in the model scenario all along:** `vv-tank-crushes-car` places its two vehicles at **(150, 130)** and **(150, 150)**.
⇒ ⭐⭐⭐ **the navigable part of a terrain is where its own scenarios put things** — ⛔ a point can be ON the terrain, hold an entity and still be off
the navmesh. ⭐ Replaced at (150, 110) / (150, 150) and the same order ran first time.

🔒 **The habit for every later walk:** ⭐ **read the model scenario's coordinates BEFORE choosing where to place**, and treat a `Failed` move with a
motionless unit as *"I am off the navmesh"* first — ⛔ not as a behaviour defect, and ⛔ not as something to file.


⭐ **All four on `bt-range`** — small, fast, and the right call: nothing here needs a city or a coast. ⭐ Contrast T90, whose four sit on `coast` because
the lesson needs water.
