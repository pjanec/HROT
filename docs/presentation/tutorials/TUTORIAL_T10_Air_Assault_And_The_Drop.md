<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: §1 and §2 — what it teaches and the INVENTORY; §3 takes are filled by the walk
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §3.7 T10's outline (this) · §2b B3
  - docs/presentation/tutorials/TUTORIAL_T10b_Heavy_Drop_Raid.md — the C-130 raid that FOLLOWS this (CE-13184); this one teaches the waypoint Hold it reuses
  - docs/presentation/tutorials/TUTORIAL_T8a_APC_Dropoff.md — the ground version of the same idea: carry, arrive, let them out
-->
# T10 — Air assault and the drop  *(queue B3, CE-13173)*

## 1 · ⭐ What it teaches, in one line each

| | |
|---|---|
| ⭐⭐ **a waypoint carries the ORDER TO ACT, not just a place** | the whole tutorial turns on **`Hold`** on one waypoint: **`Unload`** sets the aircraft down and lets the squad out; **`Drop`** puts them out of the door in flight |
| ⭐ **the two are the same gesture on the same control** | *Edit Route* ▸ click the waypoint ▸ the Waypoint Editor's `Hold` — ⇒ a person who learns one has learned the other |
| ⭐ **height is part of the plan** | the assault route runs at the deck; the drop route runs at **`HeightAgl: 400`** — set on the same waypoint, next to `Hold` |
| ⭐ **what happens after the aircraft leaves is a SEPARATE order** | the squad's own march to its objective; ⛔ the aircraft's plan does not contain it |

## 2 · ⭐⭐ INVENTORY — **read from the model scenarios before writing a take** *(the rule: enumerate, do not assume)*

⭐ **Queries run** *(the checkable artefact)*: `search_graph {"name_pattern":".*AirDrop.*","label":"Class"}` → **total 5** (`AirDropBehavior` `Hrot/Subsystems/Hrot.AI.Behaviors/Brains/AirDropBehavior.cs:59-303`, `AirDropParams` `:28-37`, + 3 map-definition types) · `search_graph {"name_pattern":".*Parachute.*|.*Canopy.*","label":"Class"}` → **total 6** (`Fdp.Toolkits.Motion.CanopyFlight` `FDP/Toolkits/Fdp.Toolkits/Motion/CanopyFlight.cs:12-116`, `Map3D.DescentDraw.CanopyPiece`, …) · plus `search_code "Hold"` over `scenarios/`, and both models read end to end.
⇒ ⭐ **the drop is ONE behaviour (`AirDropBehavior`) with ONE params type**, and the canopy is a shared FDP motion model — ⛔ nothing for a tutorial to add or duplicate; the teaching is entirely in the WAYPOINT.

| model | what it actually contains |
|---|---|
| ✅ **`ua-air-assault`** *(9 entities, `test-town`)* | `UH-60 (doors off)` (TKB **404**) with **6 passengers already in its `PassengerBuffer`** · `Behavior: FollowRoute {routeEntityId, Speed: 15}` · `Insertion route` (TKB **8802**) = **`[{190,340, TargetSpeed 10, Hold: "Unload"}, {380,390, TargetSpeed 30, HeightAgl 40}]`** · `Air assault squad` (302) with `Behavior: SquadMarch {Objective: [200,195], Shape: 0, Spacing: 4}` |
| ✅ **`ua-airborne-drop`** *(11 entities)* | `UH-60 (doors off)` + 8 × `Paratrooper` (TKB **204**, each `IsEmbarkedTag`) · `Drop route` = **`[{-300,300, HeightAgl 400}, {0,300, HeightAgl 400, Hold: "Drop"}, {500,300…}, {900,300…}]`** · `Airborne squad` carries an `Sop` |
| ⚠ **`ab-c130-heavy-drop-raid`** | **belongs to T10b**, not here (coordinator's handoff, CE-13184). ⚠ Its terrain `airfield` **imports on first use (~3 min measured)** and a cold verify gives up at 30 s — warm it before trusting a red |

⭐⭐ **Both aircraft are the UH-60 (404).** ⇒ the drop half does **not** need the C-130, which is why T10b exists separately.
⛔ **Neither model gives the squad its post-landing order through a MISSION TASK** — the behaviour is on the unit (`SquadMarch`, `Sop`). ⚠ The walk must find out what the UI offers here; that is a question for the walk, not an assumption.

## 3 · Takes — ⭐ **walked `2026-12-24`, UI only** *(the assault half; the drop half follows)*

| # | ✓ | what the person does | where | what to say |
|---|---|---|---|---|
| 3.1 | ✅ | **New scenario** on `test-town` | File ▸ New | ⚠ the walker uses `POST /scenario/new` instead of the picker — ⛔ a picker modal left open makes ImGui capture everywhere and then NO map right-click works (CE-18030) |
| 3.2 | ✅ | **Place the helicopter** — right-click the ground ▸ *Add Entity* ▸ *Friendly…* ▸ **`UH-60A Black Hawk (doors off)`** | the map, at (200, 300) | ⛔⛔ **Type `Black Hawk`, not `UH-60`** — measured: the picker's search returns NOTHING for a term with a hyphen. ⭐ It arrives crewed: two door gunners and two M134 miniguns |
| 3.3 | ✅ | **Place the squad** — the same menu, `Infantry Squad` | (210, 310) | nine men, each its own entity |
| 3.4 | ✅ | **Draw the insertion route** — right-click ▸ *Add Entity* ▸ *Map Graphics…* ▸ `Route`, click each point, **Enter to finish** | (300,250) → (320,260) → (200,310) | ⛔ right-click is only the MENU; **Enter commits** (`PointSequenceGizmo`) |
| 3.5 | ✅ | **Make the last waypoint the LANDING** — select the route ▸ right-click ▸ **`Edit Route`** ▸ click the waypoint ▸ *Hold* ▸ **`Unload`** | the Waypoint Editor | ⭐⭐ **this is the tutorial's whole point**: the waypoint carries the order to act. 📐 Measured: the route saves as `[(300,250,None), (320,260,None), (200,310,'Unload')]` |
| 3.6 | ⏳ | put the squad aboard | | ⚠ blocked by the one-man pick (CE-18022, drone's) — the walk boards men one at a time |
| 3.7 | ⚠ | **the squad's order after it lands** — Orders ▸ *Add task* ▸ `Move` ▸ expand the row ▸ **Pick Map** ▸ click the place ▸ **Apply** | ⭐⭐ **the plan is STAGED until *Apply*** — that is the step a person misses, and `TaskCount` stays 0 until it is pressed (measured). ⛔ **But the saved task's params come out EMPTY** (`Order.Move {}`) where a good one carries its `Location` — **CE-18036**, so the order is authored and does nothing. ⇒ the take is written, the row stays ⚠ |
| ~~3.7-old~~ | — | **the squad's order after it lands** — Orders ▸ *Add task* ▸ **`Move`** ▸ its destination | the Details panel | ⭐⭐ **the open question is ANSWERED: a unit CAN be given a mission task** — the picker offers **49** for a squad (`Move`, `Hold`, `Attack`, `Clear building`, `Assemble after drop`, `Airborne jump`, `Amphibious assault`…), so the models' unit-behaviour is one way, not the only way. ⛔ The walk adds the row but cannot fill in its destination (**CE-18034** — a task's own fields publish no rects), and `TaskCount` stays 0 until a `Move` has its `Objective` |
| 3.8 | ✅ | **the drop**: on a run-in waypoint set *Hold* ▸ **`Drop`** and **Height above ground (m)** ▸ `400` | the Waypoint Editor | ⭐⭐ **the same two controls as the landing** — ⇒ a person who learned 3.5 already knows this. 📐 Saved: `(300,250,'Drop',400)` beside `(200,310,'Unload')` |

⭐ **Saved as `tut-10-air-assault`** (16 entities) — `scenarios/tutorials/tut-10-air-assault/scenario.json`.

### ⚠ Two traps this walk measured, both costly

| | |
|---|---|
| ⛔⛔ **The picker's search cannot match a HYPHEN** — `UH-60` lists nothing, `Black Hawk` lists all three Black Hawks | ⭐ search a hyphen-free word and click the exact label |
| ⛔ **Clicking off the terrain does nothing, silently** — on `test-town` (600, 150) gives no menu at all; the ground is around 100–400 | ⭐ the same trap `front-line` set in M2 — ⇒ **always check the map menu opens before blaming the picker** |

### ⛔⛔ The trap that cost the height twice — **a number field is NOT replaced by typing**

📐 **Measured.** `Height above ground (m)` is an `ImGui.InputFloat` (`WaypointEditorPanel.cs:237`) showing **`0.000`**.
Clicking it and typing `400` **inserts at the caret** ⇒ the field became **`0.400`** and the waypoint got **0.4 m**, not 400 m.
⚠ **It looked like a unit bug** *(exactly 1/1000)* and it is not — it is the existing text.

| ⭐ the gesture that works | |
|---|---|
| click the field, **select all**, then type, then **Enter** | `{"keyDown":"LeftControl"},{"key":"A"},{"keyUp":"LeftControl"},{"text":"400"},{"key":"Enter"}` ⇒ **400** ✅ |
| ⭐ the same shape as the picker's search box, which needed `replace:true` (CE-18014) | ⇒ **any number or text field a walk sets needs the old text cleared first** |

## 4 · Takes still to walk

⭐ Prerequisite now MET: setting a waypoint's `Hold` through the UI was blocked by **CE-18019** (a click in the Waypoint Editor dragged the waypoint); fixed and verified `2026-12-24` (**CE-18029**).
⭐ The driving order that works (measured, worth repeating here because it cost an hour):
`POST /selection {"entity": <route>}` → `POST /ui/map/menu {"unit": <route>}` → ⭐ **`Edit Route`** → `POST /ui/map/menu/choose` → `mapClick` the waypoint ⇒ the panel publishes `##speed` `##kind` `##height` `##hold`.
