<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: §1 what it teaches · §2 the INVENTORY · §3 takes (to be walked)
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

## 3 · Takes — ⭐ **walked `2026-12-25`, UI only** *(the placement and the drop; the six-task chain next)*

| # | ✓ | what the person does | measured |
|---|---|---|---|
| 10b.1 | ✅ | **New scenario** on **`airfield`** | ⚠ warm the terrain first (§2) |
| 10b.2 | ✅ | **POINT THE MAP at the drop axis before anything** | ⛔⛔ **the step that cost this walk four runs** — see §3a |
| 10b.3 | ✅ | **Place the C-130** — *Add Entity ▸ Friendly… ▸* **`C-130H Hercules`** | at (1900, 700) ⚠ **search `130`, NOT `Herc`** — see §3a |
| 10b.4 | ✅ | **Place the platoon** | at (2400, 760) — a platoon is **31 entities**, so the scenario is 34 |
| 10b.5 | ✅ | **Draw the run-in along the drop axis** | `(2000,700) → (2100,700) → (2400,700) → (2900,700)` |
| 10b.6 | ✅ | **Mark the drop** — *Edit Route* ▸ the waypoint over the DZ ▸ *Hold* ▸ **`Drop`** | saved **`(2400, 700, 'Drop')`** ⇒ ⭐ the same control as T10's, third tutorial running |
| 10b.7 | ⏸ | the **manifest** (two HMMWVs in the hold) and the **six-task chain** | the chain's params are mostly entity lists and numbers — ⭐ authorable; ⛔ `Building` is a map PICK (CE-18036, a walker limit) |

⭐ **Saved as `tut-10b-heavy-drop-raid`** (34 entities) — `scenarios/tutorials/tut-10b-heavy-drop-raid/`.

### ⛔⛔ §3a — two traps, both of which READ AS SOMETHING ELSE

| what it looks like | what it is |
|---|---|
| *"no row matched in the picker"*, *"the map-graphic picker did not open"* | ⭐⭐ **the camera is not looking at the build area.** A `mapClick` outside `rect2D` lands nowhere. 📌 `airfield`'s default 2-D rect is **x 4051..8560**; the scenario is at x ≈ 2400. ⇒ pose **3-D → `lookAt` → 2-D**, and **ASSERT** `rect2D` covers the point: measured, the pose is swallowed the first time and takes on the second (`pose try 1 -> no`, `try 2 -> yes`) |
| the type is not in the picker | ⭐ **the search term is.** `Herc` lists **nothing**; **`130`** lists `C-130H Hercules`. ⚠ Nor is the name what the model calls it (`Hercules`). ⇒ **always verify `chosenName` before placing** — the harness does, which is why this failed safe instead of placing the wrong thing |

## 4 · Takes still to walk

⭐ **Do T10 first.** It teaches the two things this one leans on: a waypoint's **Hold**, and that a task plan is **STAGED UNTIL *Apply*** (`TaskCount` stays 0 until it is pressed).
⚠ **Known gap that will bite this walk:** **CE-18036** — a `Move` authored in the UI commits with **empty params**. A six-task chain is mostly params (`vehicles`, `timeoutSeconds`, `Route`, `Building`), so the walk must check each task's saved params, not just that the task exists.
