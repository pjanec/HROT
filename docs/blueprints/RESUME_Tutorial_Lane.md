<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: §0 NOW
stale-below: nothing yet; §4 is a log and is not instructions
related-designs:
  - docs/blueprints/batches/STATUS_Tutorial_Queue.md — the per-row queue state (the detail behind §2)
  - docs/presentation/PLAN_Tutorials.md — §1 what "done" means for a tutorial row
  - docs/DESIGN_Simulated_User_Input.md — ⭐⭐ the walk's hard-won traps; READ IT BEFORE ANY WALK
  - docs/blueprints/batches/DECISIONS_Tutorial.md — questions put to the user (D-2 open)
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_4.md — the current batch
-->
# RESUME — tutorial lane

⭐ **Branch `tutorial`. Tree clean, everything pushed.** ⭐ Refreshed `2026-12-26` against `origin/*` — ⚠ **one blocker CLEARED overnight (T28), see §2.**
▶️ **RESUMED by the user `2026-12-26`** (*"continue with the tutorials"*). History: paused `2026-12-25` (*"Pause when you finish current tutorial"*, then *"pause hourly wakeup"*).
⭐ **The hourly self-wake-up is `trig_01BFBRLMbd41HuXapVebfwyr`** (`tutorial self-wake-up`, :23, into this session; user `2026-12-26`: *"please create hourly wakeup as other lanes have"*). The old one no longer exists.

## 0 · NOW *(`2027-01-01` 19:05)*

⭐⭐⭐ **Idle** (`2027-01-02`). CE-13491 / 13492 done ([note](batches/NOTE_Tutorial_To_Coordinator_Stolen_Car_Search_And_Carjacker_Done.md)). CE-13472 done ([note](batches/NOTE_Tutorial_To_Coordinator_CE13472_Hurt_Fighter_Done.md)), CE-13180 (T16) done ([note](batches/NOTE_Tutorial_To_Coordinator_T16_Done.md)). Before it: CE-13440 / 13443 ([note](batches/NOTE_Tutorial_To_Coordinator_Debug_Api_Fixed.md)) and CE-13466 / 13467 ([note](batches/NOTE_Tutorial_To_Coordinator_Stolen_Car_And_Open_By_Path_Done.md)) done. Before them: CE-13436 and T89–T97, T103–T105 done ([note](batches/NOTE_Tutorial_To_Coordinator_CE13436_And_Tutorials_T89_T105_Done.md)); next work comes from the coordinator. Run the long showcase directly (`--verify lc-showcase-square --verify-report f.json`): `scenario-regression.sh` stops it after an hour.

### ⛔ HISTORY — `2026-12-31`

⭐⭐⭐ **The showcase is done: 25 / 25 on `demo-city-green`** ([report](batches/REPORT_Tutorial_Living_City_Showcase.md)). CE-13379 (dog and buffalo) is done too ([note](batches/NOTE_Tutorial_To_Coordinator_CE13379_Dog_And_Buffalo_Done.md)). CE-13425 (both animals on `demo-city-green`) is done ([note](batches/NOTE_Tutorial_To_Coordinator_CE13425_Animals_In_The_Nice_City_Done.md)); CE-13430 went to drone. **Idle, waiting for a handoff**; open: CE-18134 (`pl-witness`).

### ⛔ HISTORY — the showcase, `2026-12-30`

⭐ **CE-13352, `scenarios/demos/living-city/lc-showcase-square`** ([handoff](batches/HANDOFF_Coordinator_To_Tutorial_Living_City_Showcase.md), scope frozen at `dc19098c15`; the user: *"take the handoff about incident showcase"*). Built in the editor so far:
hospital (217, 427), police (330, 427), fire (705, 674) and news (330, 674) stations · 40 walkers round `com-hall` · 200 cars · the dispatch HQ · a rule that brings the ram car in at 0:30 from (766, 398), heading 305.7°.
⭐ Runs on **`demo-city-roads`** (a copy of demo-city + `roads.json` from `scripts/roads-from-sumo.py`). The attack works; the rows are in its `checks.json`, red ones marked *(open: link n)*.
⭐⭐⭐ **RELEASED `2026-12-30` 23:07 (user): follow [the coordinator's plan](batches/PLAN_Coordinator_Incident_Finish.md).** Where it stands: [STATUS](batches/STATUS_Tutorial_Queue.md), its first section. Mine: CE-13369 (go round, after ship's brake) and the showcase. **18 / 21.**

⭐⭐⭐ **Score `2026-12-30` 21:50: 17 / 21.** CE-18116 (street legs + smarter recovery) built and pushed here at the user's word; drone's "police stay" merged. The four reds have two causes, both handed over: CE-18119 (the HQ's table of six is full, *scene secure* is lost → backend) and CE-18118 (the ambulance jumps when it is called in → ship). `ir-dispatch` has one red row, CE-18117 (ship). Waiting for drone's answer to [this note](batches/NOTE_Tutorial_To_Drone_Who_Does_What_On_The_Vehicles.md). **Next free id CE-18120.** Then: merge, score, `preview.jpg`, smoke, report.

⛔ Older: ⭐⭐ **Score `2026-12-30` 20:03: 16 / 21** on coordinator + backend + drone's `2f4754c4d1`, the fire out for the first time with the engine standing clear (CE-18115 ①②③ done, five fire scenarios green). The five reds are the last hundred metres: [note to backend and drone](batches/NOTE_Tutorial_To_Backend_And_Drone_Showcase_Last_Hundred_Metres.md), CE-18116 … 18118 (**next free id CE-18119**). `StronglyPrefer` on the leg to the stand was tried and works; theirs to put in. Then: merge, score, `preview.jpg`, smoke, report.

⛔ Older: ⭐ **Score `2026-12-30` 15:40: 17 / 21**, with backend's CE-13355…57 merged and CE-18111 / CE-18114 fixed here. Stations: hospital (217, 427), fire (240, 180), police (230, 674), news (330, 674); keep them on separate streets (note §11). **Smoke 78 / 78**, 0 void, 65 min, on tree `6e89d59e47`.
⏳ **Waiting for backend** on [what stops the services](batches/NOTE_Tutorial_To_Backend_Showcase_First_Run.md) (§6: the squad SOP takes the police car off its run; pile-up) and [the missing links](batches/NOTE_Tutorial_To_Coordinator_Incident_Missing_Links.md) (fire call, medics, stretchers, helicopters). Merge `backend` when they land, run the scenario, then SMOKE and the report.
⭐ The hourly wake-up is ON again (the user, `2026-12-30`).

## 1 · START HERE — **state at `2026-12-28 03:45 UTC`** *(overnight autonomous run; user: "keep going autonomously overnight")*

### ⭐ What is DONE and needs nothing

| | |
|---|---|
| **batch 11 (T103–T107)** | ⭐ all five DESIGNED with INVENTORY · **18 models judged (14 green)** · **4 walked** with answer keys committed · [report](batches/REPORT_Tutorial_Batch_11.md) |
| **T8a** | ⭐ now **WALKED** — the Watch half ran `2026-12-28`: aboard 5 → 0 at **10.6 s** at the route's end, APC 125 m clear by 57 s |
| **T28 sea drones** | ✅ **COMPLETE** *(walked `2026-12-26`, key **10/10** + golden)* — ⛔ the wake-up prompt still calls it *"needs its first models"*: **STALE** |
| **CE-18048** *(the Fire team field)* | ✅ **built `2026-12-26`** — ⛔ also stale in the wake-up prompt |
| **CE-18104** | ✅ **BUILT** — `ui_walk` gains `arm_route_edit` · `select_waypoint` · `waypoint_panel`, 3 red proofs |
| **4 answer keys are regression tests** | ⭐ T103 `1/1` · T104 `1/1` · T105 `2/2` · T107 `2/2` — ⛔ **every one failed or passed vacuously first**, each exposing a defect the walk had missed *(report §3b)* |
| **`--smoke`** | ✅ **75/75 + windowed 2/2, 0 failed, 0 VOID** *(`20261228-052040`, ~50 min)* — the tree is clean after merging behaviors and backend |

### ⛔ What is OPEN, and whose it is

| row | |
|---|---|
| **CE-18106** *(tutorial → ui)* | the waypoint panel publishes control rects in PANEL-LOCAL pixels ⇒ a walk can READ a waypoint but not SET one. **Blocks T107's LZ half only** |
| **CE-18105** *(tutorial → ui)* | **14 of 23** detail views publish no view model ⇒ those forms cannot be walked or asserted |
| **CE-18092** *(tutorial)* | the seam to reuse is found (`DeviceEquip.KitOf` + `DeviceName`); ⛔ the order-param RENDER PATH is not located. `ui` owns it |
| **CE-18103** | ⬇ **P3** — the depth IS typeable (`DrawXyz` draws `##z`); only the pick cannot reach it. ⛔ **No build warranted** |
| **CE-18102** | ✅ **CLOSED** — already built (`HrotForms.cs:192-230`, gated `IsAggregate`) and owned by the `aggregate-units` programme. ⭐ One question [raised to them](batches/NOTE_Tutorial_To_AggUi_How_Does_A_Unit_Become_Aggregate.md); **T96 waits on their answer, not on us** |

### ⚠ Waiting on other lanes — **nothing of ours is blocked**

⭐ behaviors: T104's `MinefieldAhead`, T105's rifleman row + `hill-attack`, T106's reserve *(each sent with a measured lead, not a guess)*.
⭐ coordinator: **is `hill-attack` the right model for T105?** *(`tests/hill-attack` was retired by the user; I judged the Stechovice showcase)*.
⭐ backend: ✅ answered — **CE-18079 confirmed fixed** (tank 10.23 m/s at 8×, man 5.58). ⛔⛔ **CORRECTED `2026-12-29`: my `SimVelocity` observation was WRONG and is REFUTED (CE-3913).** `GET /tkb/types/100` → **`MaxSpeedFwd = 20`**, so 19.6 m/s is the M1 at its own type speed; my *"rated 10"* came from an earlier note's prose, never measured, and my 10.23 was NET DISPLACEMENT across the standstill and turns, not a path speed. ⚠ **That also means my CE-18079 "confirmed" rested on a coincidence of two errors** — the fix is real, but backend's live probe proves it, not my §1. 🔒 **A rated figure is a TYPE fact: read the TKB.**

⭐ ui: writing its OWN tutorial batch (`TUTORIAL_T112_Nerve_Bravery_And_The_Wounded`, CE-13288) — ⛔ not ours, no overlap.

### 🔴 For the NEXT session — **read this before trusting the wake-up prompt**

⛔⛔ **The hourly wake-up's "CURRENT QUEUE" is STALE**: it still names batch 10's T94–T97 *(all walked)*, CE-18048 *(built)* and T28 *(complete)*.
⛔ I did not edit it — a firing may not change scheduled tasks (R-4292). ⇒ ⭐ **trust THIS section, and update the trigger's prompt when a human is present.**

⭐⭐ **The night's most useful lesson, measured 11 times:** on this codebase the **LIVE component list and the AUTHORED model differ by design**
*(a route is `RoutePlan` on disk and `MapGraphic` live; a form's fields are gated and hidden, not missing)*. ⇒ ⛔ **never read a live panel or a live
entity as evidence of absence** — open the saved file, or count the siblings, first. Every phantom defect tonight came from that one mistake.

## 2 · Where the queue stands

| | |
|---|---|
| ✅ **walked** | **M2** · **T10** · **T11** · **T10b** · **T16** · **T26** *(4/4 models)* · **T27** *(3 models, 62 rows, loop profile built)* |
| ✅ **T34 The drone pilot** (CE-13202) | done `2026-12-26`; only the battery take waits (drone's red model row) |
| ✅ **T35 · T36 · T37** | done `2026-12-26`; open rows from them: CE-18044 (an aircraft's Strike shows artillery fields, mine) · CE-18045 (backend) · CE-18046 (behaviors) |
| ⭐⭐ **T28 Sea drones (CE-13196) — UNBLOCKED `2026-12-26`** | ⛔ it was blocked on CE-13187 *(the unreal-ig types)*; that is now **BUILT** and the types are registered: 📐 **`Usv_MaguraV5 = 144` · `Usv_MaguraV3 = 145` · `Usv_SeaBaby = 146`** (`Hrot.Core/MapDefinitions/TkbEntityTypes.cs:109-111`). ⚠ **It still has NO model scenarios** — per the batch-3 handoff I write its first with ship lane's review, so it is the one row needing a design conversation before a walk |
| ⏸ **blocked elsewhere** | **T8a A5** — behaviors CE-18027 (`FollowRoute` never reports done) · **T3 re-walk** — behaviors CE-4992 |
| 📮 **notes sent, no reply needed** | drone *(T34's battery row + two stale goldens)* · backend *(AAV7 — ✅ resolved, it was my stale tree)* |

## 3 · ⛔⛔ The four traps every walk now depends on — **in `DESIGN_Simulated_User_Input.md`**

| | |
|---|---|
| ⭐⭐⭐ **`rect2D` is `[minX, minY, maxX, maxY]`** *(`DebugApiService.View.cs:40`)* | ⛔ **NOT `[x,y,w,h]`** — I read it wrong for most of this programme; it judged correct views wrong and the pose loop gave up silently. ⭐ **An empty map menu after a right-click is the real "the click landed nowhere" signal** — no arithmetic |
| ⭐⭐⭐ **the TKB-type rule, 4 steps** | model's `TkbType` → `GET /tkb/types/{t}` → **confirm the name is in the picker's `listed`** → verify the placed entity's type. ⚠ 2002's name `InfantrySoldier` is **not** a picker label; 642/407 are verbatim |
| ⭐⭐ **never trust the picker's top hit** | 5 wrong matches caught by the `chosenName` guard, incl. `HMMWV` → **`HMMWV (drone jammer)`** and `Recon` → a **Scenario Macro** |
| ⭐⭐ **a number field INSERTS** | `Ctrl+A` before typing (`400` into `0.000` gives `0.400`) |

## 4 · ⚠ The habit this lane keeps needing — **a log, not instructions**

⭐⭐⭐ **Four times on `2026-12-25` I was about to report an editor defect and the cause was MY OWN HARNESS**: CE-18030 *(“the editor publishes no panels”)*, CE-18035 *(twice)*, CE-18036 *(filed P1, really a walker limit)*, and T34 *(“the picker cannot place a device”)*.
⇒ ⭐ **the one that went right is the model: I declined to file T34's until a probe settled it, and the probe proved the product fine.**
⭐⭐ **And before noting a red to another lane, say which of THEIR commits the tree holds** — 📌 the AAV7 swim was my stale tree *(backend answered in one line)*; T34's battery row survived merging **236** drone commits, which is what makes that report worth reading.

## 5 · ⭐ Suggested order when work resumes

| | |
|---|---|
| **①** | ✅ the five rails — done |
| **②** | ⭐ **CE-18044**, then **T10b**'s manifest and task chain |
| **③** | ✅ batch 4 — done |
| **④** | ⭐⭐ **T28** — now unblocked, but it needs its **first model scenarios written with ship lane**, so start it with that conversation, not with a walk |

⚠ **Checked `2026-12-26`:** no new `HANDOFF_*`/`STEER_*`/`NOTE_*` addressed to `tutorial`, and no new `DECIDED:` in `DECISIONS_Tutorial.md` — **D-2 is still open.**

