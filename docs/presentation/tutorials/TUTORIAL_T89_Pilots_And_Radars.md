<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: §0 the answer key and the final takes · §1 what it teaches
stale-below: §3 (the takes as first walked, 2026-12) — superseded by §0
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R79 (this row, CE-13259)
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_From_Drone_Batch_3.md — batch 3 row 1 (dispatched at `fbda9ba9ad`; retargeted from drone, which never started it)
  - docs/presentation/tutorials/TUTORIAL_T107_Rescue_And_The_Air_Threat.md — the SAM's own sequence (`sam-site`); THIS row is what happens when its radar is taken away
-->
# T89 — Pilots and radars  *(batch 3 row 1, CE-13259)*

## 0 · The answer key and the final takes — walked `2027-01-01`, through the UI only

`scenarios/tutorials/tut-89-pilots-and-radars` on `city-battle`: ⭐ **PASS 8 / 8**, golden recorded (`2027-01-01`): warned at 2 s, below 15 m at 8 s, arrives; with the SAM gone the second flies high, never warned

| # | type | the take (on screen) | subtitle |
|---|---|---|---|
| 89.1 | 🖥 | **city-battle** ▸ Hostile **Radar SAM vehicle** on the hill | It sees further than you think. |
| 89.2 | 🖥 | Friendly **UH-60A Black Hawk** ▸ **Move** east past it, *Speed* 40 ▸ **Apply** | Straight past it. |
| 89.3 | 🖥 | a second **UH-60A**, **Wait** *after* 1.3 min, then the same **Move** | The same flight. A little later. |
| 89.4 | 🎬 | Preview: the first is tracked, drops to the ground and flies on | Too low to be seen. |
| 89.5 | 🖥 | 70 s: the instructor destroys the SAM | Now nothing looks for them. |
| 89.6 | 🎬 | the second flies the same way, high; nobody warns it | Nothing happens. That is the point. |

**Weak spots — shown, not hidden:** a SAM that lives on with its radar shot away is the model's (`ad-radar-hit`: the editor cannot author a part's damage). Who wins a duel between two pilots is the models' (`ac-ir-hits-late`, `ac-stalemate-lapse`); `rs-transit-react` has one red row: the recon drone does not climb back.

**Editor gaps found:** ⭐ [CE-18141](../../blueprints/Blueprint_Issues_Tracker.md): a *Move* to the plain Black Hawk stopped the whole program — fixed, and it flies. ⭐ CE-18105 (the *Home runway* tab published nothing) — fixed.

## 1 · ⭐ What it teaches — **a radar is a thing you can break, and a pilot is a man who can be late**

| | |
|---|---|
| ⭐⭐⭐ **kill the radar and the SAM goes BLIND — proved by what STOPS** | `ad-radar-hit` (4): *(F1)* the Apache **is warned** before the hit → *(F2)* **the warning CLEARS** after it, *"the SAM lost its track"* → ⛔ *(R1)* **never warned again while the radar is out** · ⛔ *(R2)* **the SAM fires no missile after the hit** ⇒ ⭐⭐ two positive rows then two negatives: the lesson is the SILENCE |
| ⭐⭐ **being warned is not enough — you must get DOWN** | `rs-transit-react` (4): the UH-60 and the recon drone are each *warned `TRACKED`*, and each is **below 15 m within 30 s** ⇒ ⭐ the drill is measured in **metres and seconds**, not named |
| ⭐⭐ **a pilot who is LATE loses** | `ac-ir-hits-late`: *the MiG fires* · **the late F-16 is hit** ⇒ ⭐ the same duel, decided by who acted first |
| ⭐ **…and a pilot who FIXATES eventually loses too** | `ac-stalemate-lapse`: *a pilot lapses* → *someone is down* |

## 2 · ⭐⭐ INVENTORY

⭐ **Graph:** `search_graph {"name_pattern":".*RadarWarning.*|.*PilotSkill.*|.*Fixation.*|.*ClutterFloor.*","label":"Class"}` → **2**, both the
RECEIVING half: **`RadarWarning`** (`FDP/Toolkits/Fdp.Toolkits/Perception/Radar/RadarComponents.cs`) and **`RadarWarningReceiverSystem`**.
⇒ ⭐ the same pair T107 found — **`SEARCHED` / `TRACKED` are states a target HOLDS**, which is why `ad-radar-hit` can assert that one *clears*.
⛔ **No `PilotSkill`, no `Fixation`, no `ClutterFloor` class** — ⇒ the pilot's lateness, his fixation and the clutter floor are **not named types**.
⚠ `label:"Class"` hides structs, fields and rules; after T105 *(`AmmoLoadout` was data, not a behaviour)* and T26 *(the fording depths were fields)*,
⭐ **the strong prior is that all three are DATA on the type or the brain** — ⛔ not established here, and the walk should say which.

### ⚠ Models — **3 of 4** *(re-run after merging `aero`: identical)*

| | |
|---|---|
| ✅ **`ad-radar-hit` 4/4** | ⭐ the whole blind-SAM lesson: warned → **clears** → never warned again → no missile |
| ✅ `ac-ir-hits-late` **2/2** · ✅ `ac-stalemate-lapse` **2/2** | the late pilot is hit; the lapse ends with someone down |
| ⚠ `rs-transit-react` **5/6** | ⭐ **the DUCK half is wholly green** — both warned, both **below 15 m within 30 s** (18 s, 20 s), the UH-60 reaches its point — ⛔ the one red is the drone **not climbing back over 60 m after the warning clears** |

⇒ ⭐⭐ **The red is the RECOVERY, not the reaction.** ⭐ §1's second lesson *(being warned is not enough — you must get down)* is carried in full;
⛔ what is missing is the *"and then go back up"* tail. ⚠ An **OUTCOME/TIMING** row by R-3130 ⇒ noted to `aero`, never chased, and it does not block
the walk.

## 3 · Takes

### ✅ 89.1 — the duel is placed  *(walked `2026-12-29`)*

| step | what the editor did |
|---|---|
| `POST /scenario/new {t89-walk, air-range}` | ⭐ an empty scenario on the terrain, saved |
| right-click ▸ **Add Entity** | ⭐ offers **Friendly… · Hostile… · Neutral… · Map Graphics… · Measurement Tool** — the shape T107 found, unchanged |
| the picker | ⭐⭐ **409 types**, and it **fuzzy-matches**: *"MiG"* also returns `AAV7A1`, `Fennek`, `M2 Bradley` ⇒ ⛔ a walk must click the row whose name **IS** the type, never the first hit |
| **MiG-29 Fulcrum** → `TKB 409` · **F-16C Fighting Falcon** → `TKB 401` | both born from one click |

⭐⭐ **Two editor behaviours worth keeping** — both are the editor being careful, not failing:
- ⭐ a map click under a panel is **refused by name**: *"The world point (400, 900) is at pixel 999, 64, covered by the panel 'Scenario tools###scenario_tools'"* ⇒ ⛔ it does not silently click the panel; ⭐ the walk re-poses and retries.
- ⭐ an aircraft's **unit menu carries no `Orders`** (it offers Rotate, Copy, Embark…, Properties…, Copy plan, AI trace, Delete) ⇒ ⭐⭐ **orders are authored in the DETAILS panel's tabs**, not on the map menu.

### ⛔ 89.2 — the aircraft's five detail tabs, and the one that is empty

⭐ Selecting the F-16 offers **Home runway · Unit · Brain · Orders · Components** — ⭐⭐ and **`Home runway` is the DEFAULT tab for an aircraft**, which is
the editor telling you where a return-to-base is authored.

| view | publishes |
|---|---|
| `details.form.unit` | ✅ **26 fields** |
| `details.brain` · `details.orders` | ✅ 2 each |
| ⛔ **`details.homerunway`** · ⛔ `details.components` | 🔴 **NULL** |

### ✅ 89.3 — **FIXED, and the combo came with it**  *(built `2026-12-29`, CE-18105)*

⭐ The view now publishes every frame it draws. Read LIVE from the rebuilt editor:

```
GET /panels/scenario_details_variables%2Fdetails.homerunway
{ "applies": true, "hasTarget": true, "preview": "none (the one it starts at)",
  "isSet": false, "open": false, "pickX": 1740, "pickY": 94, "pickX2": 2198, "pickY2": 114, "rows": [] }
```

| ⭐ what it buys | |
|---|---|
| ⭐⭐ **the walk can READ an aircraft's home** | `preview` is the closed pick's own text |
| ⭐⭐⭐ **and CLICK the pick, then its ROWS** | clicking `pickX…pickY2` gives `open: true` and a row carrying its own rectangle and `chosen` ⇒ ⭐⭐ **this is `CE-18109` beaten for this surface**: ⛔ the walk never drives the ImGui popup, it clicks a published rectangle |
| ⭐⭐ **"no home runway" ≠ "nothing published"** | the view publishes with `applies: false` for a unit that has none — ⛔ the exact confusion of 89.2 |
| ⚠ the id's scope is **`scenario_details_variables`**, not `scenario_details` | ⭐ and the slash needs `%2F` |

⚠ **One row only, and that is CORRECT, not a gap:** on `air-range` **and** on `airfield` the list offers just *"none"*, because
⭐ **runways are DRAWN by the author** (`HomeRunwayOps.Runways` reads world entities — the same thing `TheRunwayAuthoringTests` draws), ⛔ they do not
ship with a terrain. ⇒ proving a list of several is **T91's own walk**, not this row's.

⇒ ⛔ **`details.homerunway` publishing nothing HAD BLOCKED T91 at its central lesson** *(the helicopter that returns to a ship under way)* — filed into
**CE-18105**. ⭐ The selection was proved real first (`GET /selection` → `primary 1003`, `entityCount` 1, and the Unit view rendering 26 fields off that
same selection) ⇒ ⛔ a null view with nothing selected would have proved nothing.

⚠ **A near-miss, recorded on purpose:** the panel also reports `selectionCount: 0` with a unit selected. ⛔ **Not filed** — `entityCount` tracks the
selection correctly, and `POST /selection` takes one entity only, so I cannot show the field does not count something else. ⭐ Unexplained ≠ broken.


⚠ **Two terrains, deliberately:** `air-range` for the duels, `city-battle` for the radar and the transit — ⭐ both small (R-4440).
⭐ **T107 is the companion:** it walks the SAM doing its job; **this row walks the same machine losing its eyes.** ⇒ the two should be read together,
and a reader who did T107 already knows the warning words.
