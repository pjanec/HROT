<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: §1 what it teaches · §4 the three answer keys and what the walk fixed (§3 is the first, partial walk; its CE-18106 limit no longer holds)
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R97 (this row, CE-13283)
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_11.md — batch 11 row 5 (dispatched at `c3f1a9ee94`)
  - docs/presentation/tutorials/TUTORIAL_T10_Air_Assault_And_The_Drop.md — the helicopter's Unload/Drop gestures this row reuses
-->
# T107 — Rescue and the air threat  *(batch 11 row 5, CE-13283)*

## 1 · ⭐ What it teaches — **everyone comes back, and the radar is a weapon that can be seen**

| | |
|---|---|
| ⭐⭐⭐ **the rescue is checked by COUNTING** | `ua-air-rescue` (9): down within 12 m of the LZ · holds on the ground · the squad dismounts *(the Medic is out)* · a man **picks the pilot up** *(aboard a carrier)* · ⭐⭐ **`4 crew + 5 men + pilot = 10 aboard`** · *Leader is back aboard* ⇒ ⛔ a lift-off that left anyone behind cannot pass |
| ⭐⭐⭐ **a SAM is a SEQUENCE the target can hear** | `sam-site` (8): cued → *the radar comes on* → **warned `SEARCHED`** → **warned `TRACKED` BEFORE the first launch** → *a salvo (2+)* → ⭐⭐ **the radar goes OFF after the launch** *(relocating, or destroyed)* ⇒ ⭐ shoot-and-scoot, and the warnings are ordered |
| ⭐⭐ **and it knows what NOT to shoot** | **`the FPV is never fired at (below the seeker's lock floor)`** ⇒ ⛔ a SAM that fired at everything would fail — ⭐ the restraint is the row |
| ⭐ **two fighters merge and one dies** | `ac-dogfight-1v1` |

## 2 · ⭐⭐ INVENTORY

⭐ **Graph:** `search_graph {"name_pattern":".*Sam.*Site.*|.*RadarWarn.*|.*SeekerLock.*|.*AirRescue.*","label":"Class"}` → **2**, both the
*receiving* half: **`RadarWarning`** (`FDP/Toolkits/Fdp.Toolkits/Perception/Radar/RadarComponents.cs`) and
**`RadarWarningReceiverSystem`** (`…/Perception/Systems/`).
⇒ ⭐⭐⭐ **the warnings the model asserts are a real receiver, not a scenario fiction** — ⭐ `SEARCHED` and `TRACKED` are states a target *holds*,
which is why their ORDER can be asserted against the launch.
⛔ **No `SamSite`, no `SeekerLock`, no `AirRescue` class** — ⇒ the site, the lock floor and the rescue are **composed from parts**, not types:
⚠ the seeker's lock floor is certainly **data** and this query cannot reach it *(the T26 lesson — backend corrected me there)*.

### ✅ Models — **3 of 3 · 25 rows · 0 failures**

| | |
|---|---|
| ✅ **`ua-air-rescue` 14/14** | the LZ, the dismount, the pickup, and **the count** *(10 aboard)* — nobody left behind |
| ✅ **`sam-site` 7/7** | ⭐ the whole ordered sequence — `SEARCHED` → `TRACKED` **before** the launch → salvo → radar **off** — ⭐⭐ **and the FPV never fired at** |
| ✅ **`ac-dogfight-1v1` 4/4** | close to 2 km (14 s) · a shot inside 120 s (16.35 s) · one shot down (231.5 s) · **the fight stays over the map** |

⇒ ⭐⭐ **Every lesson in §1 is carried by a green row** — ⭐ the strongest model set of batch 11.

## 3 · Takes — ⭐ **walked `2026-12-27`** *(the rescue half; the SAM half ⏳)*

⭐ Answer key: **`scenarios/tutorials/tut-107-rescue-and-the-air-threat`** on **`sparse-land-mini`** *(minimal data, R-4440)*, ⭐ a **regression test** *(`checks.json`, **2/2** — the far waypoint at 11.25 s, and it really left its start at 10 s)*.

⚠⚠ **Two defects in my own key, both found by writing that check** *(`2026-12-28`)*: ① the `Follow route` task of take 107.5 had been added but **never applied**, so the helicopter had NO plan at all — re-walked, and `FollowRoute.routeEntityId` now matches the route's own guid; ② my first row *"reaches the route's last waypoint"* **passed at `t = 0 s`** — ⛔ because the helicopter is placed AT `(2950,3000)`, which IS that waypoint. ⇒ ⭐ the row now names the **far** waypoint `(2860,3080)`, ~120 m off, with a second row requiring it to have left the start. 🔒 **A green row that is true at t=0 proves nothing** — the `t 0 s` stamp is the tell.

| # | | the take | what the editor answered |
|---|---|---|---|
| 107.1 | ✅ | **Place the helicopter** — right-click ▸ `Add Entity` ▸ `Friendly...` ▸ **`UH-60A Black Hawk (doors off)`** (TKB **404**), **Shift held** | it is born ON THE GROUND *(⛔ without Shift an aircraft is placed in the AIR at cruise height)* — ⭐ and it arrives **crewed**: `Rifleman` ×2 and **`M134 minigun`** ×2, with a `PassengerBuffer` |
| 107.2 | ✅ | **Place the squad to be lifted** — `Infantry Squad` (TKB **302**) | one pick makes **a whole squad**: `Leader`, `A Team Leader`, `Automatic Rifleman`, `Grenadier`… ⇒ ⭐ the tutorial's cast is two clicks, not ten |
| 107.3 | ✅ | **Place the downed pilot** — an `InfantrySoldier` out in the open | ⚠ the first point was refused: *"covered by the panel `Details###scenario_details`"* — ⭐ **the editor will not click through its own panel**, which is protection, not a fault |
| 107.4 | ⭐⭐ | **Ask the helicopter what it can be told** | **20 tasks** — `Move`, `Attack`, `Strike`, `Hold`, `Convoy`, **`Cabin vehicle`**, `Drone launch swarm`, **`Return to base`**, `Follow route`, `Wait`… ⛔ **and NO `Unload`** |
| 107.5 | ⭐⭐⭐ | **…because the drop is not a task** | ⭐ **`Follow route`** takes a **`Route entity id`** ⇒ the route is **its own entity**, and T10 §1 already says it: *"a waypoint carries the ORDER TO ACT, not just a place — `Unload` sets the aircraft down and lets them out"* |
| 107.6 | ✅ | **Draw the route** — `Add Entity` ▸ **`Map Graphics...`** ▸ `Route` ▸ `Place on map`, then **a click per waypoint and `Return` to finish** | **`Route 1`** (TKB **8802**) — ⭐ the same type the model `ua-air-rescue` carries |
| 107.7 | ⭐⭐⭐ | **Save, and read what was written** | ⭐⭐ **`RoutePlan: {Waypoints:[{X:2860,Y:3080,Z:0,TargetSpeed:0}, …×3], IsLoop:false}`** — ⭐ **exactly the shape T10's model carries**, at the coordinates clicked ⇒ **the authoring works end to end** |

### ⭐⭐ What the walk taught that the models could not

| | |
|---|---|
| ⭐⭐⭐ **the drop lives on the WAYPOINT, not on the aircraft** | 📌 I expected an `Unload` task and there is none. ⛔ **That is not a gap** — T10's design says so plainly, and `Follow route`'s `Route entity id` field is the tell. ⇒ ⭐ T107's walk must author a ROUTE first and the helicopter second |
| ⭐ **`Add Entity` is the one door** | ⚠ `Map Graphics...` is a SUBMENU of it, not a sibling — a right-click on bare ground offers only `Add Entity` and `Measurement Tool` |
| ⭐ **a route is drawn, not placed** | ⛔ one click leaves nothing behind; ⭐ it is click-per-waypoint then **`Return`** |

### ⛔ Where the walk STOPPED, and whose fault it is — **my harness, not the editor** *(CE-18104)*

⭐ The LZ waypoint's `Unload` is set in the **waypoint editor**, and that panel is REAL and reachable: `editor_waypoint_editor`
*(`Hrot/Engine/Hrot.Presentation/Windows/ScenarioPanelWindows.cs:58`)*, publishing exactly the fields T10 names —
**`hold`**, **`holdSeconds`**, **`heightAgl`**, `kind` *(`Pass`)*, `positionX/Y/Z`, `targetSpeed`.

⛔ **But it reports `hasSelection: false`, `selectedVertexIndex: -1`, and nothing I clicked changed that.** 📐 Measured: the route selected via
`POST /selection`, the camera posed on it, and a `map_click` at each of the three authored vertices — ⛔ all three left the panel unselected.

⚠⚠ **A WRONG TURN, recorded because it is instructive.** The live entity shows **`MapGraphic` + `RouteTrajectoryCache` and NO `RoutePlan`**, where
T10's model route carries `RoutePlan`. ⇒ I was about to file *"the editor's map-graphic Route is a DIFFERENT THING from the `RoutePlan` that
`FollowRoute` consumes"* — a large claim. 📐 **The saved file disproved it:** the editor wrote
**`RoutePlan` with all three waypoints and no `MapGraphic` at all.** ⇒ ⭐ same entity, **`RoutePlan` on disk, `MapGraphic` + cache as the runtime
projection.** ⛔ **Never read a live component list as the authored model.**

⭐⭐⭐ **That is MY HARNESS, not a defect.** 🔒 A waypoint is selected through the **`RouteWaypointGizmo`** *(`OnInteractionStarted(token, point)`)*, and
`scripts/ui_walk.py` has **no gizmo support at all** — ⭐ the product's own rail
**`RouteWaypointGizmoTests.CE1096_AClickedWaypointStaysSelected_AndThePanelsAirFieldsAreCommittedToTheRoute`** asserts the real thing works, *"the
field the panel changes is COMMITTED to the route at once."* ⇒ ⛔ **filing an editor row here would have been my SEVENTH false alarm of the day.**

⭐⭐⭐ **RESOLVED `2026-12-27` — CE-18104 is FIXED**, and the cause was in my own guess above, not in the editor:

| | |
|---|---|
| ⭐⭐ **the tool must be ARMED first** | right-click **ON a waypoint** ▸ **`Edit Route`** — ⛔ *not* `Edit overlay` *(that is the `EditablePolyline` arm; a route carries `RoutePlan` and gets `GlobalActionIds.EditRoute`, `EditorSubsystem.cs:2866`)*. ⚠ The item appears **only on the line** — my first three clicks were ~40 m off and got the bare map menu |
| ⭐⭐ **the panel publishes only when DRAWN** | read it through `POST /panels/editor_waypoint_editor/focus`; ⛔ otherwise the `GET` 404s *"published no model"*, **which looks exactly like "nothing is selected"** — that is what I mis-read |
| ✅ **proven** | `hasSelection:true`, vertex **0** then **1**, positions `(2860,3080)` / `(2900,3030)` matching the authored waypoints; **3 red proofs** (unarmed · wrong index · off-line) |

⭐ `scripts/ui_walk.py` gains **`arm_route_edit`** *(idempotent — an armed route answers with `Insert waypoint after / … / Finish`, which is success)*,
**`select_waypoint`** and **`waypoint_panel`**.

### ⭐ The SAM half — **walked `2026-12-27`**

⭐ Answer key: **`scenarios/tutorials/tut-107b-the-air-threat`** on **`city-battle`**.

| # | | the take | what the editor answered |
|---|---|---|---|
| 107.8 | ✅ | **Place the threat and the target** — `Radar SAM vehicle` (TKB **114**, Hostile) and `A-10C Thunderbolt II` (**405**, Friendly) | ⭐ two picks for the whole lesson |
| 107.9 | ⭐⭐ | **Ask the SAM what it can be told** | **20 tasks**, incl. **`Radar sam engage`**, `Engage aircraft`, **`Shelter from air`**, `Mine strike`, `Back out` ⇒ ⭐ an air-defence vehicle has a vocabulary of its own |
| 107.10 | ⭐⭐⭐ | **Give it `Radar sam engage` and look at its fields** | ⛔ **NONE — it takes no parameters**, saved as `RadarSamEngage` with empty params |
| 107.11 | ⭐ | **And the A-10's `Air armed search`** | `Location · Radius m · Seconds · **Height agl**` |

### ⭐⭐⭐ Take 107.10 is the lesson

⛔ The whole sequence `sam-site` asserts — radar on → **`SEARCHED`** → **`TRACKED` before the launch** → a salvo of 2+ → **radar off to relocate** →
**and never a shot at the FPV** — is produced by a task with **nothing to configure**.
⇒ ⭐⭐ **the doctrine lives in the behaviour, not in the author's hands**: a person places the vehicle and says *"engage"*; the restraint, the
ordering and the shoot-and-scoot come free. ⭐ That is the honest teaching point — ⛔ not *"here is how to tune a SAM"*.

⚠ **A third place HEIGHT is authored** *(after the waypoint's `heightAgl` and the `Location` row's z box)*: **`Air armed search` has `Height agl`.**
⇒ ⭐ worth weighing in **CE-18103** — the engine already says *how high* in several places, so a new height surface would be a fourth.

### ⏳ Why the LZ half is STILL not walked — **a smaller, separate gap (CE-18106)**

⛔ The waypoint editor publishes its controls — **`##speed ##kind ##height ##hold`** *(⭐ `##height` is the very control T27 take 27.4 named)* — in
**panel-LOCAL pixels**, with no window origin. 📐 Clicking `##height` at its published `(291,172)` lands on the map and **deselects the waypoint**.
⇒ ⭐ **a walk can now READ a waypoint but not SET one**; `Hold: Unload` + `HeightAgl` wait on **CE-18106** *(`ui`/`backend` own the panel)*.

⭐ *(Superseded: CE-18104 originally read "teach `ui_walk.py` to select and edit a route waypoint"*

⚠ **And one open question for whoever takes CE-18104**: the menu item that arms the tool, **`Edit overlay`**, is gated on `EditablePolyline` (`PlayerApplication.cs:1182-1187`) — ⛔ which this route does NOT have. ⭐ `ActivateAreaEditingTool`'s own doc says a **`RoutePlan`** entity gets the `RouteWaypointGizmo` ⇒ **how a person arms it for a route is not yet established** — ⛔ do not assume it is `Edit overlay`.

⭐⭐ **Narrowed further by T103's walk `2026-12-27`:** the `Anti-tank ditch` it drew saves with **`EditablePolyline`** *(and `TerrainFeature`)*, where this route saves with **`RoutePlan`** and no `EditablePolyline`. ⇒ ⭐ **`Edit overlay` is the arming path for POLYLINE shapes** *(ditches, areas)*, and a route's must be another one — ⛔ so the CE-18104 build should look for the ROUTE path, not re-use the ditch's.

⚠ **One thing worth noting for `CE-18103`** *(the Location pick returns the surface)*: this panel has **BOTH** a `positionZ` **and** a separate
`heightAgl` ⇒ ⭐ a waypoint already distinguishes *"where"* from *"how high above the ground"*. ⛔ That is a precedent the CE-18103 row should weigh
before anyone adds a third way to say height.

## 4 · ⭐ The finished walk — `2026-12-29` *(ui)*

Answer keys: **⭐ **PASS 22 / 22**, golden recorded (`2026-12-29`): rescue 13/13, air defence 5/5, dogfight 4/4**

| key | terrain | built in the editor | passes |
|---|---|---|---|
| `scenarios/tutorials/tut-107-rescue-and-the-air-threat` | `sparse-land-mini` | a squad of five dragged onto a UH-60A, a wounded pilot (Strength 29), a three-waypoint route (Unload, Pickup, exit), the squad's orders Squad recover then Squad embark | 13 / 13 |
| `scenarios/tutorials/tut-107b-the-air-threat` | `air-range` | a Radar SAM vehicle ordered *Radar sam engage*; an A-10 9.5 km away ordered *Air armed search* over it | 5 / 5 |
| `scenarios/tutorials/tut-107c-the-dogfight` | `air-range` | an F-16C and a MiG-29 each ordered *Attack* on the other, inside an Air arena | 4 / 4 |

| # | type | the take (on screen) | subtitle |
|---|---|---|---|
| 107.12 | 🖥 | **drag the squad onto the helicopter** in the ORBAT: *Board UH-60A* | the whole squad gets in with one drag |
| 107.13 | 🖥 | the pilot: **Strength 29** | a wounded man, not a passenger |
| 107.14 | 🖥 | draw the **Route**; right-click it ▸ **Edit Route**; set **Unload**, then **Pickup** and *Unit to pick up*, then a height for the way out | the landing is written on the route |
| 107.15 | 🖥 | the squad: **Squad recover** (casualty: the pilot), then **Squad embark** (the helicopter) | fetch him, then come back |
| 107.16 | 🎬 | Preview: down at the LZ, out, the pilot carried aboard, ten in the cabin, away | nobody is left behind |
| 107.17 | 🎬 | the SAM: radar on, **tracked** before the first missile, fires, radar off | it warns before it fires |
| 107.18 | 🎬 | the two fighters merge; one goes down inside the arena | the arena keeps them on the map |

### Weak spots — shown, not hidden

| what you see | why |
|---|---|
| the pilot **bleeds out** about two minutes in, if the clock runs on | the squad has no medic; the key ends at 100 s, as its model does |
| this SAM scene has no drone, so *it does not fire at what is too small* is not shown | `sam-site` shows it |
| an airborne A-10 that starts inside 7 km is tracked at once, with no *searched* warning first | it starts 9.5 km out |

**Found and fixed on this walk:** CE-6698 (a squad dropped on a vehicle boarded nobody) · CE-6699 (a Pickup unit could only be typed as a
network id) · CE-6700 (the pick for a vehicle took the squad drawn over it) · CE-6701 (after a preview, a route's Pickup unit was saved as a
zero GUID and the scenario no longer loaded).
