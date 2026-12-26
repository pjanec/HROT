<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: §1 what it teaches · §2 the INVENTORY · §3 the takes · §4 the answer key
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · R16 (this row, CE-13194)
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_3.md — batch 3, self-dispatched
  - docs/presentation/tutorials/TUTORIAL_T11_From_The_Sea.md — T11 first: the same `coast` water, and swimming is a TERRAIN rule there too
  - docs/DESIGN_Simulated_User_Input.md — the camera recipe and the picker-name trap every walk needs
-->
# T26 — Water crossing  *(batch 3 row 1, CE-13194)*

## 1 · ⭐ What it teaches — **the water decides, not the order**

| | |
|---|---|
| ⭐⭐⭐ **the same order gives four different outcomes, because the VEHICLE differs** | an **AAV7** swims · a **truck** fords when ordered · a **HMMWV** refuses water too deep · a **convoy** takes the bridge |
| ⭐⭐ **a crossing is a property of the GROUND and the HULL, not a behaviour you author** | the tutorial authors a destination; the water and the vehicle settle the rest |
| ⭐ **and "refuses" is a RESULT, not a failure** | `vf-hmmwv-too-deep`'s row is *"it never drives into the deep reach"* — ⇒ ⭐ the HMMWV going the long way round **is the lesson** |

## 2 · ⭐⭐ INVENTORY

⭐ **Graph query run:** `search_graph {"name_pattern":".*Ford.*|.*Amphib.*|.*WaterDepth.*|.*Buoyan.*","label":"Class"}` → **total 6** — `AmphibiousAssaultBehavior` /
`…Params` / `…State` (`Hrot.AI.Behaviors/Brains/ShipToShore.cs:334-486`), its DTO, and nothing else.
⇒ ⭐ **no "Ford" BEHAVIOUR to author** — ⛔⛔ **but my query missed the machinery, because it is FIELDS AND A STATIC RULE, not classes** *(backend's correction, `2026-12-25`)*:
**`Gen.Locomotion.FordingDepthM` · `WaterSpeedMps` · `Tracks`** (per type, `VehicleFordingDepths.cs`) and the one rule **`WaterCrossing`** (`DESIGN_Vehicles_In_Water` VW-1…VW-14).
⭐ The answer key should name them.

⛔⛔ **AND THE ORDER MATTERS — my §1 claim needs this qualifier** *(R-3132 / R-3133)*: a vehicle enters a **RIVER** only on an **explicit ford order**, and only as deep as its fording depth;
a **BROOK or a ROAD ford** it crosses **unordered** if it is deep enough. ⇒ ⭐ *"the same order, four outcomes"* holds **only if the order is the same KIND for all four** —
`vf-truck-ford-ordered` · `vf-hmmwv-too-deep` · `vf-tank-brook-car-round` · `am-river-swim` are the four cases.
*(T11's inventory found the other half: `Fdp.Toolkits.Terrain.Swim` — swimming is a terrain rule.)*

| model (all on **`coast`**) | its rows |
|---|---|
| **`am-river-swim`** (1 entity, `AAV7` TKB **143**) | F1 reaches the east bank (547, 895) before 190 s · **F2 it SWIMS — in the water 10 s on end** · **R1 never drives the deep bed** (`z < -1.3`; afloat it rides at level − 1.1) · R2 never stuck 120 s |
| **`vf-truck-ford-ordered`** | F1 across the ford to (547, 895) before 120 s · **R1 never stands in the water 40 s on end** (stuck in the ford) |
| **`vf-hmmwv-too-deep`** (1 entity, `HMMWV` TKB **102**) | F1 reaches (520, 700) before 230 s · **R1 never drives into the deep reach** (the river's band x 440–530 below `z < 0.6` north of the ford) |
| **`vf-convoy-takes-bridge`** | F1 all three trucks to (555, 840) before 240 s · **R1 no truck is ever down in the river** — *"a ford wants an order"* |

⭐ **Each model is ONE vehicle and ONE destination.** ⇒ the tutorial is four short takes, not one long one.

### ✅ Models — **ALL FOUR PASS** *(re-run `20261225-072410`, after merging backend)*

| | |
|---|---|
| ✅ **`am-river-swim`** | **4/4** — F1 the east bank at **110.75 s** · F2 it swims at 10 s · R1 never the deep bed · R2 never stuck. ⚠ **My first run was red**: the tree predated **CE-3858** (the AAV7 had no brain; it did not float up when put in on the bed). ⭐ Backend diagnosed it, I re-ran and confirmed |
| ✅ `vf-truck-ford-ordered` | across the ford at **16.5 s**, never stuck |
| ✅ `vf-hmmwv-too-deep` | the long way round at **114.5 s**, **never enters the deep reach** |
| ✅ `vf-convoy-takes-bridge` | all three over by **148.25 s**, none ever below the water's level |

⇒ ⭐⭐ **all four cases are demonstrable**: swim · ford on order · refuse when too deep · take the bridge.

⚠⚠ **A lesson about MY OWN reporting.** I filed the red honestly and said *"I have not diagnosed it and cannot say whether it is a regression."*
⭐ That was the right shape — ⛔ **but I never checked whether my tree was current**, the cheapest first question for a red another lane owns.
📌 Backend answered it in one line. ⇒ ⭐ **before noting a red to another lane, say which of their commits the tree holds.**

## 3 · Takes — walked `2026-12-26`, UI only

| # | type | on screen — the gesture | subtitle (≈ 3 s) | walked |
|---|---|---|---|---|
| 26.1 | 🖥 | `coast`; *Add Entity ▸ Friendly…* ▸ **HMMWV (M2, crewed)** at (470, 880) by the ford; **AAV7A1** at (435, 700), on the beach by the river mouth | One river. Two vehicles. | ✅ TKB 102 crewed · 143 |
| 26.2 | 🖥 | the HMMWV ▸ *Orders ▸ + Add task* ▸ **Move to location** ▸ *Pick Map* on the far bank (547, 895) ▸ tick **Ford** ▸ **Apply** | Ford: only when you say so. | ✅ |
| 26.3 | 🖥 | the AAV7 ▸ the same order to the far beach (525, 700), **Ford left alone** | The same order. This one swims. | ✅ |
| 26.4 | 🖥 | *Ctrl+S* | Save. | ✅ |
| 26.5 | 🎬 | Preview: the HMMWV wades through the ford | It drives on the bottom. | the key's rows F |
| 26.6 | 🎬 | the AAV7 goes into the sea, round the river mouth and up the far beach | It never touches the bottom. | the key's rows S |

⏸ The refusal (`vf-hmmwv-too-deep`) and the bridge (`vf-convoy-takes-bridge`) stay as their models; not walked.

⭐⭐ **Where the swimmer starts decides whether it swims.** Beside the ford it takes the ford too: swimming costs its planner three times the road. And away from the ford the river has cut banks (45°) no vehicle can enter (Vehicles in Water §12) — so it starts on the beach, the one gentle shore.

⚠ **A lesson about the walker:** once *Pick Map* is pressed the button is replaced by the text *"[Picking…]"*. A probe that then finds no button under the pointer
means the pick is ARMED — I read it as a dead button for half a day.

## 4 · The answer key

`scenarios/tutorials/tut-26-water-crossing` — ⭐ **PASS 7 / 7** (`2026-12-26`): the HMMWV is over the ford by 21 s; the AAV7 swims from 14 s on and is ashore on the far side at 55 s.
