<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: §0 the answer key and the final takes · §1 what it teaches
stale-below: §3 (the takes as first walked, 2026-12) — superseded by §0
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R81 (this row, CE-13261)
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_From_Drone_Batch_3.md — batch 3 row 3 (dispatched at `fbda9ba9ad`; retargeted from drone)
  - docs/presentation/tutorials/TUTORIAL_T8a_APC_Dropoff.md — §2b: the drop falls out of the route ENDING where the men are wanted; this row is the same idea at sea and in the air
-->
# T91 — Loading, recovering and range  *(batch 3 row 3, CE-13261)*

## 0 · The answer key and the final takes — walked `2027-01-01`, through the UI only

Two keys. `tut-91-past-the-edge-and-back` on `air-range`: ⭐ **PASS 7 / 7**, golden recorded (`2027-01-01`): 5 km beyond the edge and back, one height per leg, the ground-collision guard never needed; it circles at the end · `tut-91b-no-way-by-water` on `coast`: ⭐ **PASS 3 / 3**, golden recorded (`2027-01-01`): "no way" in the first second; the boat stays where it lies

| # | type | the take (on screen) | subtitle |
|---|---|---|---|
| 91.1 | 🖥 | **air-range** ▸ Friendly **F-16C Fighting Falcon**; *Map Graphics… ▸* **Route**, four points, two of them far off the map ▸ **Enter** | The map ends. The world does not. |
| 91.2 | 🖥 | the jet ▸ **Follow route**, the route by name, *Speed* 220 ▸ **Apply** | Out, round and back. |
| 91.3 | 🎬 | Preview: one height out, one height home; then it circles | A jet cannot stop. |
| 91.4 | 🖥 | **coast** ▸ **Speedboat** on the lagoon ▸ **Move** to the lake in the hills ▸ **Apply** | Water. But not this water. |
| 91.5 | 🎬 | Preview: it does not move | It says so, and stays. |

**Weak spots — shown, not hidden:** troops over a ramp and a helicopter home to its ship are the models' (`os-carrier-loads`, `nv-carrier-heli-plan-authored-return`) and T19's. A *Follow route* with no route chosen flies straight on for ever.

**Editor gaps found:** ⭐ CE-18105, CE-18110 (the terrain palette and the *Home runway* tab could not be read or driven from outside) — fixed.

## 1 · ⭐ What it teaches — **a vehicle that comes BACK, and a limit you only meet by flying at it**

| | |
|---|---|
| ⭐⭐ **mooring is a PLACE held to half a metre — and a thing you must not do** | `os-carrier-loads`: *(F1)* moored **within 0.5 m of the berth** · *(F2)* moored — ⛔ *(R1)* **her stern never meets the quay** ⇒ ⭐ the negative is the realism: ⛔ arriving "at the berth" by driving the hull through it would satisfy F1 alone |
| ⭐⭐⭐ **the return is AUTHORED, and the check says who saw it** | `nv-carrier-heli-plan-authored-return`: a **`PROBE`** row — *"it HAS a running behaviour at the end (ui saw `doing:ReturnToBase` for 100 s+)"* → *(F1)* **back ABOARD her at the end** · *(F2)* its model has put it down ⇒ ⭐⭐ the plan says *return to base*, and **the base MOVED** — ⛔ a route to a fixed point could not do this |
| ⭐⭐ **a cruise holds its altitude, and the floor is never needed** | `ac-cruise-altitude`: leg 1 **holds 550 m (never below ±15)** · ⛔ **GCAS never needed on a cruise route** · ⛔ **Viper is never lost** ⇒ ⭐ *"the safety net never fired"* is the assertion — ⛔ a flight that survives BY the net has not shown level flight |
| ⭐ **and the map has an edge you can fly past** | `ac-map-edge`: it **flies beyond the edge**, GCAS still never needed, the aircraft never lost |

⇒ ⭐⭐ **The through-line with T8a:** nothing here is commanded *"unload"* or *"come home"* step by step — ⭐ **the plan ends where the thing should
be**, and the behaviour does the rest. ⭐ T8a found it for an APC's men; this row finds it for **a helicopter whose home is a ship under way.**

### ✅ Models — **5 of 5, 32 rows**

| | |
|---|---|
| ✅ `os-carrier-loads` **12/12** | moored to half a metre **and** the stern never meets the quay |
| ✅ `nv-carrier-heli-plan-authored-return` **6/6** | ⭐⭐ **the helicopter comes home to a ship that MOVED** — `doing:ReturnToBase` held, back aboard, put down |
| ✅ `ac-cruise-altitude` **8/8** | 550 m held within ±15, **GCAS never needed**, never lost |
| ✅ `ac-map-edge` **3/3** · ✅ `nav-unreachable` **3/3** | |

⇒ ⭐ **Nothing to report to another lane.**

## 3a · Takes — ⏳ in progress

### ⭐⭐ 91.1 — **where a runway actually comes from** *(walked `2026-12-29`)*

⭐ T89's fix (CE-18105) made the **Home runway** pick readable; this row then asked the obvious next question — *how do you give the aircraft a
runway to choose?* ⭐⭐ The answer was **not** where it looked:

| tried | what the editor said |
|---|---|
| **Add Entity ▸ Map Graphics…** | ⭐ a **Grid** picker, **15 kinds** — `Minefield · Route · Air Arena · Area · Deploy Role · Fire Line · Ladder · Lift car · Point · Population area · Spawn Area · Stone Source · Terrain Zone · Train car · Weather Region` ⇒ ⛔ **no Runway** |
| the feature's own suite | ⭐⭐⭐ **`TheRunwayAuthoringTests` settles it**: the runway is in the **Earthworks palette** of the TERRAIN editor — `TerrainPickCatalog.FeaturePicks()`, group `Earthworks`, shape `Line`, icon `terrain/runway` ⇒ ⭐ **a runway is TERRAIN, not a map graphic** |
| `GET /panels/terrain_tools` | ⭐ *"instrumented but has published no model — its window is probably closed"* — ⭐⭐ the API says exactly why, instead of a bare 404 |
| `POST /perspective {"name":"Terrain"}` | ⛔ *"'Terrain' is not a perspective any registered window claims. Claimed: **[BTree, Blueprint, HSM, Review, Scenario]**. A perspective exists because a window claims it, so this list is derived, not configured."* |

⇒ ⭐⭐ **So there is no Terrain perspective to switch to:** `terrain_tools` is a WINDOW inside the Scenario perspective, and the walk's next step is to
find what opens it (a View/toolbar toggle — `main_toolbar` lists an `EditorToolbars` entry). ⛔ **Not yet established**, and recorded rather than guessed.

⭐ **This also explains 89.3's single row honestly:** the Home runway pick offered only *"none"* on `air-range` **and** on `airfield` because
⭐ **neither terrain has a runway drawn on it** — ⛔ not because the list was broken.

### ✅ 91.2 — **the runway is drawn, and the aircraft takes it as home** *(walked `2026-12-29`; built CE-18110)*

⭐⭐ **The whole chain now runs through the UI, and every step is READ from a published model rather than hoped for:**

| step | what the walk reads |
|---|---|
| `POST /panels/terrain_tools/focus` | the strip opens (`isOpen: true`) |
| `GET /panels/terrain_tools` | ⭐⭐ **9 families with labels, rects and members** — `Wood · Trees · Walls · Obstacles · Earthworks · Buildings · Water · Scatter`, plus the **Select** tile, correctly **lit while nothing is armed** |
| the **Earthworks** tile's published **bar** rect | ⭐⭐ **17 rows**, each with its own rectangle — `Level · Raise · Lower · Ditch · Anti-tank ditch · Berm · Foxhole · Dugout · Side dugout · Buried room · Tunnel · Vehicle tunnel · Underground post · … · Bunker · **Runway**` |
| click the **Runway** row's rect | ⭐⭐⭐ **`anyToolArmed: True`, Earthworks lit** — ⛔ the first time a walk can **CONFIRM an arming** instead of inferring it from whether an entity appeared |
| two map clicks, then `Return` | ⭐ a new entity: **`Runway`** |
| the F-16's **Home runway** pick | ⭐⭐⭐ now offers **`Runway · 09/27 (900 m)`** — ⭐ the editor names it by **heading and length** |
| click that row's rect | ⭐⭐ **`preview: "Runway · 09/27 (900 m)", isSet: true`** |

⇒ ⭐⭐⭐ **This is the row's central lesson made walkable.** ⛔ Before today the walk could not see the palette, could not tell an armed tool from a dead
click, and could not read what the aircraft chose. ⭐ Three gaps, all filed and all built: **CE-18105** *(the Home runway view publishes)* and
**CE-18110** *(a strip publishes its tiles, its ▾ bar's rect, its open family's rows, and whether a tool is armed)*.

⚠ **One measured detail that cost a round:** ⛔ clicking just right of a family tile does **not** open it — ⭐ the ▾ bar is a separate hit zone, which is
why the tile publishes `barX…barY2` of its own.

## 2 · ⭐⭐ INVENTORY

⭐ **To be run before the walk:** `.*ReturnToBase.*` / `.*Recover.*` / `.*Berth.*` / `.*Moor.*`, `Class` **and** `Interface`.
⭐⭐ **One lead is already in hand and it is unusually strong:** the model's `PROBE` row names the live behaviour string **`doing:ReturnToBase`** as the UI
showed it ⇒ ⛔ not a guess about a type name — **a measured runtime value**, and the natural first query.

## 3 · Takes — ⏳ to be walked

⚠ **Mixed terrains:** `harbour-yard` (the quay), `air-range` (the two flights), `coast` (`nav-unreachable`). ⭐ Three of the five are small;
⛔ `coast` is the slow one, shared with T90 — ⭐ so run T90 and this row's `coast` take together rather than paying the load twice.
⛔⛔ **CORRECTED TWICE — and the second correction is the useful one.**
⭐ First: the `terrain: None` I flagged was **my own reader**, not the scenario — the run's log says *"terrain 'coast'"*.
⛔ But my first correction said the file *"keys its sections `Header`/`Entities` (capitalised)"*, which implied a convention. ⚠ **That was wrong too.**
📐 **Measured across every `scenarios/**/scenario.json`: 801 use `header`/`entities`, 216 use `Header`/`Entities`.**
⇒ ⭐⭐⭐ **BOTH casings are real in this repo, so a scenario probe must accept EITHER** — ⛔ picking one and treating the other as absent is how a present
field reads as missing. 📌 The same shape bit the panel dump, whose keys are camel-cased.
⭐ And the habit still held: *"recorded rather than assumed"* kept this from reaching a lane as a false defect report.
