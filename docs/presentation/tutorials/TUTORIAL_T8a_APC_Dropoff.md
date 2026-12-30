<!--STATUS
state: LIVE
updated: 2026-12-23
build-state: WALKED — Build (§2, 1.1-1.14) and Watch (§2b) are walked; the answer key is `scenarios/tutorials/tut-8a-apc-dropoff`
current-answer: §2 the takes (what is walked) · §3 the four editor questions · §4 the findings
stale-below: nothing
related-designs:
  - ../PLAN_Tutorials.md — OWNS queue B and §3.5's outline for this tutorial
  - ../../blueprints/batches/STATUS_Tutorial_Queue.md — the lane's state and findings
  - ../../DESIGN_Simulated_User_Input.md — §7.2a, the routes this walk is driven with
-->
# TUTORIAL T8a — the APC drop-off *(queue B1, CE-13171)*

**Stage:** `demo-city`, the street of `uc-convoy-hit` (Avenue E, x ≈ 652). **Answer key:** `tut-8a-apc-dropoff`.
⭐ Walked through the UI only (`/ui/input`, `/ui/imgui/*`), every coordinate read from a published panel — ⛔ never a hard-coded pixel.
⭐⭐ **Entities are added the way a person does it** — *right-click the ground ▸ Add Entity ▸ Friendly…* — the gesture `ui` walks (their
[NOTE](../../blueprints/batches/NOTE_Ui_To_Tutorial_Placement_Gesture_Answer.md)), reachable over HTTP since their CE-6592 ⑤ fix.
⛔ **Not** through the Entity Spawner window: that is a debug panel, and it places a squad with **no men** where this gesture brings all nine.

## 1. The four editor questions — what the walk measured

| # | question | answer |
|---|---|---|
| **①** | **where does *Put aboard* live — the carrier's form or the squad's?** | ⭐⭐ **the CARRIER's.** Select the carrier ▸ **Details ▸ Crew & cargo ▸ Seats ▸ *Put aboard…*** (and *Take off* to empty a seat). 📐 Measured live: with the carrier selected the Details offers `Unit · Crew & cargo · Brain · Orders · Components`; with the SQUAD selected it offers `Unit · Brain · Orders · Components` — ⛔ **no Crew & cargo**. The form is declared for anything with a `PassengerBuffer` that is not a person (`HrotForms.CrewAndCargo`), and its Seats list is `AddLabel = "Put aboard..."`, `RemoveLabel = "Take off"`. ⛔ It is **not** on either unit's right-click menu (CE-18009) |
| **②** | **does the route offer *Hold: Unload*?** | ⭐⭐ **Yes — a combo on the selected WAYPOINT, not a field of the order.** Select a route vertex ▸ the **Waypoint Editor** ▸ **Hold** — the choices are `None · Seconds · Unload · Pickup · Rope · Drop · Clearance` (`RouteSource.cs:19`), drawn as `ImGui.Combo("##hold", …)` (`WaypointEditorPanel.cs:210`); picking **Seconds** adds a *Hold (s)* box and **Pickup** adds a unit pick, so *Unload* needs nothing further. 📐 `GET /panels/editor_waypoint_editor` publishes the live value (`kind`, `hold`, `holdSeconds`, `holdUnit`). ⛔ It is **not** on the order: neither **Move** (Location · Speed · ArrivalRadius · RoadUse · Lights) nor **Convoy** (Destination · Lead · Rank · Gap · Mode · Priority · Speed · Route · Lights) has an unload field |
| **③** | **how is the squad's order after the ride given?** | ⭐ **As one of the squad's own orders — `Defend` is the one PLAN §3.5 names.** 📐 `GET /orders?entityId=1509` (the squad): **Attack · BreakContact · Defend · Hold · Move**. ⚠ *Clear building* is **not** an order in that list — if the tutorial wants it, it is a play or a task, not an order, and that needs its own measurement |
| **④** | **can the carrier be told to withdraw after the drop?** | ⚠ **Not as an order — and the asymmetry is the finding.** 📐 `GET /orders?entityId=1508` (the carrier): **Attack · Convoy · Hold · Move** — ⛔ no *Withdraw*, and ⛔ **no `BreakContact`, which the SQUAD has**. ⇒ a carrier's withdrawal has to be authored as a second **Move** leg (or a **Convoy** route) back out. ⏳ Whether that is the intent, or a gap, is CE-18011 |

## 2. The takes — what is walked so far

| # | type | what is on screen | subtitle | verdict |
|---|---|---|---|---|
| 1.1 | 🖥 | *File ▸ New Scenario…* ▸ **Blank, on a terrain** (click its chevron) ▸ `demo-city` ▸ OK ▸ name `tut-8a-apc-dropoff` ▸ Create | Every scenario starts on a terrain. | ✅ |
| 1.2 | 🖥 | the terrain loads — several seconds, the editor shows nothing until it is in | Give it a moment: a city is a lot of ground. | ⚠ slow enough to read as a hang (§4) |
| 1.3 | 🖥 | *View ▸ 2-D / 3-D Map* ▸ the 2-D map, framed on the street | Author from above: it is a street plan. | ✅ ⚠ never from the 3-D map — a right-click there opens nothing (§4) |
| 1.4 | 🖥 | **right-click open ground ▸ Add Entity ▸ Friendly…** ▸ search *Bradley* ▸ **M2 Bradley IFV** ▸ *Place on map* ▸ click the street at (652,140) | Right-click the ground to add anything. | ✅ |
| 1.5 | 🖥 | the same again at an EMPTY spot ▸ search *Infantry Squad* ▸ *Place on map* ▸ click at (620,185) | The squad that will ride — and its nine men come with it. | ✅ ⚠ right-click too near a placed unit and you get THAT unit's menu instead, with no *Add Entity* |
| 1.6 | 🖥 | right-click the carrier ▸ *Select* ▸ **Details ▸ Crew & cargo** | A carrier has seats; a squad does not. | ✅ — the answer to ① |
| 1.7 | 🖥 | **Seats ▸ *From the ORBAT…*** ▸ *Infantry Squad 1 (A Team)* ▸ **OK** · the same again ▸ *Infantry Squad 1 Leader* | A Bradley seats six. Take the leader and one fire team. | ✅ `2026-12-26` — five men aboard (CE-18047); B Team is refused: *4 men, 1 free seat* |
| 1.8 | 🖥 | right-click open ground ▸ *Add Entity ▸ Map Graphics… ▸ **Route*** ▸ *Place on map* ▸ click each waypoint up Avenue E ▸ **Enter** | Draw the road it will take, and press Enter to finish. | ✅ — a route entity (TKB 8802) with its waypoints. ⚠ the FIRST click after *Place on map* can be eaten — click one more than you need |
| 1.9 | 🖥 | right-click the route ▸ *Edit Route* ▸ drag its last waypoint to the drop (652, 220) ▸ **Esc** | The road ends where they get out. | ✅ `2026-12-26` (dragging is safe since CE-18029). ⛔ *Hold = Unload* is not used: a ground vehicle ignores it (CE-18049) |
| 1.10 | 🖥 | select the carrier ▸ **Details ▸ Orders ▸ Add task** ▸ **Follow route** ▸ *Add* ▸ **Apply** | Tell the APC to drive the road you drew. | ✅ — `MissionPlanQueue.TaskCount` 0 → 1 |
| 1.11 | 🖥 | expand that task ▸ its **entity chip** ▸ **Pick on the map** ▸ click a **waypoint** of the route | Say WHICH route. | ✅ — `FollowRoute.routeEntityId = {NetworkId: 1519}`. ⚠ the chip opens a small menu first (*Pick on the map · By key · Clear · Search*) — a map click without choosing *Pick on the map* does nothing |
| 1.12 | 🖥 | **Add task ▸ Move**, expand it ▸ **Pick on the map** ▸ click past the drop | The APC's withdrawal leg. | ✅ — `Order.Move.Location = [652, 340, 0]` |
| 1.13 | 🖥 | **ORBAT ▸ click *Infantry Squad 1*** (it is ABOARD, so the map cannot select it) ▸ *Orders ▸ Add task ▸ **Move*** ▸ pick the objective ▸ *Apply* | The squad's own job once it is down. | ✅ — `Order.Move.Location = [700, 250, 0]`. ⚠ an embarked unit has NO map presence: a map click selects the carrier and Alt-click does not cycle to it — the ORBAT is the only way in (CE-18021 published its row rects so a walker can click it) |
| 1.13a | 🖥 | the squad's plan ▸ *Add task* ▸ **Wait** ▸ *then* **when a unit finishes a task** ▸ *M2 Bradley IFV 1*, task **1** ▸ row menu ▸ *Move up* · *Add task* ▸ **Squad dismount** ▸ *Move up* ▸ **Apply** | The squad waits for the ride to end, gets out, then goes. | ✅ `2026-12-26` — Wait · Squad dismount · Move. ⚠ the unit list opens on the squad's own men; the Bradley is last |
| 1.13b | 🖥 | the Bradley's plan ▸ *Add task* ▸ **Wait** ▸ *then* **when a unit finishes a task** ▸ *Infantry Squad 1*, task **2** ▸ *Move up* ▸ **Apply** | The APC waits until the last man is out. | ✅ `2026-12-26` — Follow route · Wait · Move |
| 1.14 | 🖥 | **File ▸ Save Scenario** | Keep it. | ✅ — the saved `scenario.json` carries both plans |
| 1.15 | ⛔ | ~~on the carrier's FIRST task, set its *then*~~ — **WITHDRAWN: there was nothing to set.** | — | 🔴 **I had this wrong.** The *then* already reads **`when done`**, and an empty trigger list IS that: `ResolveTrigger` — *"no condition = when done"* (CE-4298). ⇒ the hand-over was authored all along; what actually happens is that **`FollowRoute` never reports done**, so the APC stops at its route's end (652, 318) with `CurrentTask 0/2` for the whole run — **CE-18027**, a behaviour row, not an authoring step |

## 2b. ⭐ WATCH — **walked `2026-12-28`** *(the half that was owed)*

⭐ `POST /scenario/load/live` on the saved answer key ▸ **`tut-8a-apc-dropoff`** *(13 entities, `demo-city`)* ▸ *Play*.
📐 Measured twice *(4× and 2×; the 2× run is quoted — same shape)*:

| # | | what to watch for | what actually happened |
|---|---|---|---|
| 2.1 | ✅ | **they start ABOARD** | `t = 0.8 s` — the Bradley's `PassengerBuffer.Count` = **5**, the squad's marker sitting with the carrier at `(630, 165)` |
| 2.2 | ⭐⭐⭐ | **the drop happens AT THE ROUTE'S END, by itself** | `t = 10.6 s` — **aboard 5 → 0** with the APC at `(652, **231**)` ⇒ ⭐ the waypoint dragged to the drop in take 1.9 is **where they got out**, and nobody ordered a dismount |
| 2.3 | ✅ | **the carrier does NOT linger** | `t = 57 s` — the APC is at `(652, **356**)`, **125 m past the drop**, running the withdrawal leg of take 1.12 |
| 2.4 | ✅ | **the squad goes its own way** | the same moment — the men at `(683, 246)`, moving off the drop toward their objective |

### ⭐⭐ What the Watch half proves that the Build half could not

| | |
|---|---|
| ⭐⭐⭐ **the two plans INTERLOCK without a dismount order** | ⛔ nothing in either plan says *"get out"*: the APC has `Follow route` + `Move`, the squad has `Move` + `Wait`. ⭐ The drop falls out of the route ENDING where the men are wanted — ⇒ **that is the lesson of this row, and only running it shows it** |
| ⭐ **the `Wait ▸ when a unit finishes a task` pair (1.13a/1.13b) holds** | the squad does not walk until it is down; the carrier does not withdraw until it has dropped |
| ⭐ **10.6 s to the drop, ~46 s more to clear** | ⭐ a reader watching knows what "working" looks like, and how long to wait before suspecting a stall |

## 3. Weak spots — what a person would stumble on

| what | row |
|---|---|
| the carrier's right-click menu has no *Embark…* / *Put aboard*, and the squad has **no right-click menu at all** — while a TERRAIN DOOR's menu does offer *Embark…* | CE-18009 |
| the terrain load after *Create* gives no sign it is working | ⏳ to file once judged against a person's patience |

## 4. ⚠ For the next walker — what cost time here

⭐ **Publish what a surface offers; never guess its label.** Four labels guessed wrong in one night: `Crew` (it is **Crew & cargo**) ·
`M2 Bradley IFV` (the spawner's combo row is **`M2 Bradley IFV (Type:101)`**) · `Create` (the picker's confirm is **OK**) · a picker row's
scope (it is the entry's **GUID**, not its name). ⛔ `POST /ui/imgui/activate` only HASHES a label, so a wrong one answers **ok** and does nothing.
⭐ **An ImGui TAB ignores a nav activation** — click its published rect (CE-18010).
⭐⭐ **A chip inside a widget has no label you can hash** — `GET /ui/probe` names it (`list.add` is *Put aboard…*) and gives its rect (CE-18012).
🔴 **A click inside a panel can still reach the MAP while a gizmo is armed** — CE-18019 moved a waypoint that way. Check what you edited.
⭐ **A control you cannot hover may be CLIPPED, not missing** — the window is too small; a clipped ImGui item keeps its rectangle but does not hit-test.
⚠ **A task with no explicit *then* is NOT missing one** — an empty condition means *when done* (`ResolveTrigger`, CE-4298), and the UI shows it. ⛔ I first read a stalled plan as "the *then* is missing"; it was not. If a plan stops, ask whether the BEHAVIOUR reports done (CE-18027).
⭐ **An *Add task* chip opens the TASK PICKER WINDOW, not a popup** — it publishes at `/panels/asset_picker`; watching for an ImGui popup is what cost this walk three sessions.
⭐ **An entity field's chip opens a small menu** — choose *Pick on the map* BEFORE clicking the map.
⭐ **A drawn shape is finished with ENTER** — a right-click only opens the gizmo's menu and commits nothing (`PointSequenceGizmo`'s header).
⛔ **`POST /ui/imgui/type` APPENDS to a text box; it does not replace it** — a second search on the same box searches for both strings
glued together (CE-18014). Re-open the picker, or type once and check `listedCount`.
⭐⭐⭐ **When a surface does not answer, READ WHAT IT ASKS FOR.** *Put aboard…* ignored every click until the code showed it takes a UNIT —
it is a MAP PICK. Four labels and three gestures were guessed wrong here at 10–20 minutes each; the one read cost two and was right.
⛔ **A bodiless `POST /panels/{id}/focus` is HTTP 411** and the window never opens.
⛔ **A panel can publish a model while its window is not drawn** — a model is not evidence of a window.

## 5. The answer key — `2026-12-26`

`scenarios/tutorials/tut-8a-apc-dropoff` — ⭐ **PASS 8 / 8**, golden recorded (`2026-12-26`): the APC is at the drop at 9.2 s, the last man is down at 11.4 s, it is gone at 24.8 s, and the squad is at its objective at 45 s.

| found on this walk | state |
|---|---|
| CE-18047 a fire team can be named when putting men aboard · CE-18048 a man's fire team on his form | ✅ built, seen live |
| CE-18050 tasks put in front of a plan were skipped by the next Preview | ✅ fixed |
| CE-18049 a ground vehicle ignores a route's stops | 📋 behaviors |
