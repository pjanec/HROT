<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: §1 what it teaches · §2 the INVENTORY · §3 the takes · §4 the answer key
stale-below: the HISTORY heading (the first walk)
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2b B3b
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorial_T10b_Heavy_Drop_Raid.md — the dispatch (CE-13184)
  - docs/presentation/tutorials/TUTORIAL_T10_Air_Assault_And_The_Drop.md — T10 FIRST: it teaches the waypoint's Hold and the task's Apply, which this reuses
  - docs/designs/air-attack/ — aero owns the C-130, AirDrop and the cargo canopies; behaviors owns the stick on the ground
-->
# T10b — The heavy-drop raid  *(queue B3b, CE-13184)*

## 1 · ⭐ What it teaches

| | |
|---|---|
| ⭐⭐ **one aircraft drops VEHICLES and MEN, in that order** | the C-130's `AirDrop` carries a **manifest** (the two HMMWVs) and `MenAfterSeconds` — ⇒ the heavy load leaves the ramp first and the stick follows |
| ⭐⭐⭐ **a RAID IS A CHAIN OF TASKS, each handing over when the last finishes** | six tasks on the platoon, every one with `then: when done` — ⭐ this is the tutorial where the *then* earns its keep |
| ⭐ **the men find their vehicles after landing** | `AssembleAfterDrop` names the vehicles and a timeout; the stick walks to them |
| ⭐ **mount, drive, dismount, clear** | `SquadEmbark` → `PlatoonConvoy` (a route) → `SquadDismount` → `ClearBuilding` |

## 2 · ⭐⭐ INVENTORY — **read before writing a take**

⭐ **Graph query run:** `search_graph {"name_pattern":".*AirDrop.*|.*AssembleAfterDrop.*|.*SquadEmbark.*|.*PlatoonConvoy.*|.*SquadDismount.*|.*ClearBuilding.*","label":"Class"}` → **total 34**, including
`AirDropBehavior` + `AirDropParams` (`Hrot.AI.Behaviors/Brains/AirDropBehavior.cs:28-37, 59-303`) · `AssembleAfterDropBehavior` / `…Params` / `…Play` (`AirborneDrillBehaviors.cs:676-828`) ·
`AssembleAfterDropManeuver` (`FDP/Toolkits/…/Squad/Maneuvers/AirborneManeuvers.cs`) · `ClearBuildingBehavior` / `…Params` / `…Play` (`ClearBuildingBehavior.cs:22-381`) ·
`SquadEmbarkBehavior` · `SquadDismountBehavior` · and each one's `…ParamsJsonDto` under `Hrot.Core/MapDefinitions/Behavior/`.
⇒ ⭐ **every step this tutorial authors already exists as ONE behaviour with ONE params DTO** — ⛔ nothing for the walk to invent.

| the model `ab-c130-heavy-drop-raid` (18 entities, `airfield`) | what it actually holds |
|---|---|
| **`Hercules`** (TKB **402**) | `Behavior: AirDrop {DropZone [2400,700,100], RunInDeg 90, Height 400, Speed 67, GapSeconds 1, **MenAfterSeconds 8**, Manifest [the two HMMWV guids]}`, **9 aboard** |
| **`Raid Platoon`** (TKB **305**) | a **six-task** `MissionPlan`, each `then: BehaviorFinished` — `AirborneJump {}` → `AssembleAfterDrop {vehicles, timeoutSeconds 600}` → `SquadEmbark {vehicles, timeoutSeconds 180}` → `PlatoonConvoy {Route, Speed 12}` → `SquadDismount {}` → `ClearBuilding {Building [3300,700,100], Speed 2}` |
| `Alpha` (302) + `Alpha 1…9` (204) · `HMMWV 1` / `HMMWV 2` (111) · `The house` (8818) | the cast |

### ⛔⛔ The terrain trap, measured properly — **"warm it first" is right but incomplete**

| what the log actually says | |
|---|---|
| `'airfield': the import at …/.staging/…/assets/terrain/airfield is **stale (importer revision 11, now 13**; or its input changed) — it is passed over for /home/user/HROT/assets/terrain/airfield` | ⭐ the committed terrain that ships in the staging copy is at **revision 11**; the importer is now **13** ⇒ it is ignored |
| `importing 'airfield' … into /home/user/HROT/assets/terrain (first use…)` | ⭐ it imports into the **SHARED source-tree root**, exactly as `Program.cs:68` (CE-11039) intends — *"once per machine, whatever staging root a run has"* |
| `'airfield' imported in **224.0 s**` · the editor then loads **74 entities** | ⭐ and `scenario-regression.sh` kills a load with **no progress for 30 s** |

⇒ ⭐⭐ **The rule, sharper than "warm it first":** the shared import goes stale **whenever the importer's revision bumps**, and the FIRST run after that always dies void.
⭐ Warm it by opening the scenario once in the editor *(~4 min)*, then the verify is fine until the next bump.
⛔⛔ **And do NOT delete `assets/terrain/airfield.import-*`** — 📌 I did, assuming they were abandoned partials, and threw away the import I had just paid 224 s for; the next run reported *"first use"* again and I nearly filed it as a harness defect.

## 3 · Takes — ⭐ walked whole `2026-12-26`, UI only

⚠ **One vehicle and three men, where the model has two and nine.** A convoy's second car rams its lead (CE-2607, open: the model itself is red on it), and one empty HMMWV boards only its three passenger seats (CE-18062, open).

| # | type | on screen — the gesture | subtitle (≈ 3 s) | walked |
|---|---|---|---|---|
| 10b.1 | 🖥 | a blank scenario on `airfield` | A runway, a road, and a house at the far end. | ✅ ⚠ from `POST /scenario/new`; warm the terrain first (§2) |
| 10b.2 | 🖥 | *Friendly* **HMMWV (M2, no crew)** at (2400, 700) · **Infantry Squad** with its men · an **empty Infantry Platoon** ▸ *ORBAT*: drag the squad onto the platoon | A car, a squad, and someone to command them. | ✅ TKB 111 · 302 · 305 |
| 10b.3 | 🖥 | keep the leader and two men, delete the rest | Three seats, three men. | ✅ |
| 10b.4 | 🖥 | *Neutral* **House 2f** at (3300, 700) · *Map Graphics* **Route** from (2420, 700) to (3200, 700) | The house, and the way to it. | ✅ |
| 10b.5 | 🖥 | **C-130H Hercules** at (−1200, 700), dragged east ⚠ about 3.5 km out, on the line: nearer, it flies off to line up | It needs room to line up. | ✅ TKB 402; search `130` |
| 10b.6 | 🖥 | *Crew & cargo ▸ Seats ▸ From the ORBAT…* ▸ the squad ▸ OK | The men are aboard. | ✅ |
| 10b.7 | 🖥 | *Crew & cargo ▸* **Cargo hold** *▸ From the ORBAT…* ▸ the HMMWV ▸ OK | And the car, lashed to its platform. | ✅ after CE-18061 ⚠ load it last: moving the aircraft leaves it behind |
| 10b.8 | 🖥 | the HMMWV ▸ *Unit ▸* **Time to free it** ▸ 30 | Half a minute to cut it loose. | ✅ |
| 10b.9 | 🖥 | the C-130 ▸ **Air drop** ▸ *Drop zone ▸ Pick Map* (2400, 700) · *Manifest*: the HMMWV, then the squad ▸ **Apply** | First the car, then the men. | ✅ |
| 10b.10 | 🖥 | the platoon ▸ six tasks: **Airborne jump · Assemble after drop** (*Vehicles*: the HMMWV) **· Squad embark** (*Vehicle*) **· Platoon convoy** (*Route*) **· Squad dismount · Clear building** (*Pick Map*) ▸ **Apply** | Jump. Gather. Mount. Drive. Dismount. Clear. Each starts when the last is done. | ✅ after CE-18060 |
| 10b.11 | 🎬 | Preview: the drop | It goes out under three canopies. Eight seconds later, they follow. | rows D |
| 10b.12 | 🎬 | freeing the car, the drive, the house | No car moves until its men have cut it loose. | rows G |

## 4 · The answer key

`scenarios/tutorials/tut-10b-heavy-drop-raid` — ⭐ **PASS 13 / 13** on its first run, golden recorded (`2026-12-26`; 900 simulated seconds, ~10 min): out at 42 s, the men 8 s later, down at 81 s, freed at 304 s, at the house at 367 s, inside at 451 s, nobody lost.

## 5 · Found

| id | what |
|---|---|
| **CE-18061** ✅ | a heavy drop could not be authored: nothing rigged a vehicle or stood it in the hold |
| **CE-18060** ✅ | a platoon was not offered *Squad embark*, *Squad dismount* or *Clear building* |
| CE-18062 → behaviors | one empty HMMWV that seats five boards three |
| CE-2607 → behaviors | known: a convoy's follower rams its lead |
| P3, not filed apart | a list of entities says *Add entity link* and adds an empty folded row: *Add vehicle*, opened, would read better |

## ⛔ HISTORY — the first walk, `2026-12-25` (a platoon on the ground, no cargo): superseded by §3. Its two traps stay true

### ⛔⛔ §3a — two traps, both of which READ AS SOMETHING ELSE

| what it looks like | what it is |
|---|---|
| *"no row matched in the picker"*, *"the map-graphic picker did not open"* | ⭐⭐ **the camera is not looking at the build area.** A `mapClick` outside `rect2D` lands nowhere. 📌 `airfield`'s default 2-D rect is **x 4051..8560**; the scenario is at x ≈ 2400. ⇒ pose **3-D → `lookAt` → 2-D**, and **ASSERT** `rect2D` covers the point: measured, the pose is swallowed the first time and takes on the second (`pose try 1 -> no`, `try 2 -> yes`) |
| the type is not in the picker | ⭐ **the search term is.** `Herc` lists **nothing**; **`130`** lists `C-130H Hercules`. ⚠ Nor is the name what the model calls it (`Hercules`). ⇒ **always verify `chosenName` before placing** — the harness does, which is why this failed safe instead of placing the wrong thing |
