<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: §1 what it teaches · §2 the INVENTORY · §3 takes (to be walked)
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R81 (this row, CE-13261)
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_From_Drone_Batch_3.md — batch 3 row 3 (dispatched at `fbda9ba9ad`; retargeted from drone)
  - docs/presentation/tutorials/TUTORIAL_T8a_APC_Dropoff.md — §2b: the drop falls out of the route ENDING where the men are wanted; this row is the same idea at sea and in the air
-->
# T91 — Loading, recovering and range  *(batch 3 row 3, CE-13261)*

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

## 2 · ⭐⭐ INVENTORY

⭐ **To be run before the walk:** `.*ReturnToBase.*` / `.*Recover.*` / `.*Berth.*` / `.*Moor.*`, `Class` **and** `Interface`.
⭐⭐ **One lead is already in hand and it is unusually strong:** the model's `PROBE` row names the live behaviour string **`doing:ReturnToBase`** as the UI
showed it ⇒ ⛔ not a guess about a type name — **a measured runtime value**, and the natural first query.

## 3 · Takes — ⏳ to be walked

⚠ **Mixed terrains:** `harbour-yard` (the quay), `air-range` (the two flights), `coast` (`nav-unreachable`). ⭐ Three of the five are small;
⛔ `coast` is the slow one, shared with T90 — ⭐ so run T90 and this row's `coast` take together rather than paying the load twice.
⛔⛔ **CORRECTED — the `terrain: None` I flagged was MY OWN READER, not the scenario.** The file keys its sections **`Header` / `Entities`
(capitalised)** where my probe read `header` / `entities`, so a field that is present read as absent. ⭐ The run settles it: the log says
*"terrain 'coast'"*. ⚠ **The habit:** ⛔ a scenario-file probe must not assume one casing — ⭐ and *"recorded rather than assumed"* saved this from
reaching a lane as a false defect report, which is exactly what that discipline is for.
