<!--STATUS
state: LIVE
updated: 2026-12-26 (first walk — drone; PLAN_Tutorials R58, CE-13238)
current-answer: §1 the takes · §2 what the walk found · §3 the answer keys
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (R58) and what "done" means (§1); this file is T68's takes
  - ../../designs/airborne/DESIGN_Airborne_Insertion.md — OWNS ejection (§6.5), the downed pilot's evasion, and the fast rope
  - TUTORIAL_T10_Air_Assault_And_The_Drop.md — teaches the same waypoint control (*Hold*) for a landing and a drop
  - ../../UX/DESIGN_Mission_Plan_Editor.md — OWNS the Orders tab and what a unit is offered
-->
# Tutorial T68 — Eject and evade

Walked through the editor UI only (`POST /ui/input`: clicks, drags, typed text, keys), editor on `drone`. ⛔ No scenario file is edited (the header's
description excepted) and no authoring route is used.
⭐ What it teaches: **a pilot leaves a dying aircraft by himself** — or on an order, for a scripted failure — and **a waypoint can be a rope stop**: the squad goes
down without being told.

Two stages: **A** the ejections (`basic-desert`, 600 m of ground with open plain round it), **B** the fast rope (`test-town`, a flat roof).

## 1. The takes

### A. Two ejections — `tut-68-eject-and-evade`

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 68.1 | 🖥 | *New scenario… ▸* **basic-desert** ▸ `tutorials` ▸ `tut-68-eject-and-evade` ▸ Create | A desert strip. | ✅ |
| 68.2 | 🖥 | right-click ▸ *Add Entity ▸ Map Graphics… ▸* type *route* ▸ **Route** ▸ four clicks (150, 300) · (850, 300) · (850, 700) · (150, 700) ▸ **Enter**; name `Jet Route`; tick **Closed loop** | A route for a jet: four points — closed into a loop. | ✅ **CE-15015**, **CE-15018** |
| 68.3 | 🖥 | *View ▸ Windows ▸ Scenario ▸* **Waypoint Editor**; the route's menu ▸ **Edit Route** ▸ click each point ▸ *Target Speed* 100, *Height above ground* **150** ▸ ✓ | Every point has its height: a hundred and fifty metres. | ✅ |
| 68.4 | 🖥 | *Friendly… ▸* **A-10C Thunderbolt II** ▸ drag east at (150, 300); name `A-10`; *Strength* **330**; *Orders ▸* **Follow route** ▸ *Route* `Jet Route`, speed 100 ▸ **Apply** | A ground-attack jet, already badly damaged. It flies the loop. | ✅ **CE-15014** |
| 68.5 | 🖥 | *Hostile… ▸* **Rifleman (Stinger)** at (500, 480); **Technical (ZU-23-2)** at (400, 420); three **Rifleman** at (560…572, 560); names `Stinger Gunner`, `ZU Technical`, `Patrol 1…3` | Under it: a missile, a twin cannon — and a patrol. | ✅ |
| 68.6 | 🖥 | far to the north: a second **A-10C** ▸ drag east at (200, 2600); name `Failing Jet`; *Orders ▸* **Move** 4200, 2600, speed 150, *after* **0.25 min** ▸ **Eject** ▸ **Apply** | A second jet, out of their sight. After fifteen seconds its pilot is ordered out: a failure on cue. | ✅ |
| 68.7 | 🖥 | *File ▸ Save*; Play | — | ✅ |
| 68.8 | 🎬 | watch: behind the A-10 · beside the gun · under the canopy | They fire. The jet is finished — and the pilot is out. Nobody gave him that order. | §3 |

### B. The fast rope — `tut-68b-fast-rope`

| # | type | on screen — the gesture | subtitles | walked |
|---|---|---|---|---|
| 68.9 | 🖥 | *File ▸ New ▸ New Scenario… ▸* **test-town** ▸ `tutorials` ▸ `tut-68b-fast-rope` ▸ Create | A town block with a flat roof. | ✅ |
| 68.10 | 🖥 | *Friendly… ▸* type *black hawk* ▸ **UH-60A Black Hawk (doors off)** ▸ drag at (20, 370); **Infantry Squad** at (60, 330); names `Black Hawk`, `Rope Squad` | A helicopter with its doors off. A squad of nine. | ✅ |
| 68.11 | 🖥 | delete the squad's last rifleman (*Edit ▸ Delete*); `Black Hawk` ▸ *Crew & cargo ▸* **From the ORBAT… ▸** `Rope Squad` | Eight seats are free: one man stays behind. The squad goes aboard in one step. | ✅ |
| 68.12 | 🖥 | *Map Graphics… ▸* **Route** ▸ over the roof (65, 255), then (230, 370) ▸ **Enter**; name `Rope Route`; *Edit Route* ▸ the first point: *Height* **12**, *Hold* **Rope**; the second: *Height* 40 ▸ ✓ | Two points. At the first it holds — for the ropes. | ✅ |
| 68.13 | 🖥 | `Black Hawk` ▸ *Orders ▸* **Follow route** ▸ `Rope Route`, speed 15 ▸ **Apply**; *File ▸ Save*; Play | One order: fly the route. | ✅ |
| 68.14 | 🎬 | watch: on the roof, looking up | Two ropes. A man on each. Eight men in a few seconds — then it leaves. | §3 |

## 2. What the walk found

| id | what happened | resolution |
|---|---|---|
| 🔴 **CE-15014** | no aircraft and no boat was offered *Follow route*: no flight could be authored | ✅ fixed: the order fits aircraft and boats |
| 🟠 **CE-15015** | a drawn route could not be closed into a loop | ✅ fixed: the *Closed loop* tick |
| 🟡 **CE-15018** | typing *route* listed the whole folder *Areas & routes*, a recent *Point* first | ✅ fixed: what the word names comes first |
| 🔴 **CE-15020** | the shot-down jet hung in the air at 145 m for good: it "stood" on its own pilot, who was drifting under his canopy below it | ✅ fixed: a wreck falls past a man in the air |
| P3 | *Edit Route* selects a waypoint, but its speed, height and *Hold* are in a window the author must know to open (*View ▸ Windows ▸ Scenario ▸ Waypoint Editor*), whose labels are cut · a squad's own page has no *Board…* — it goes aboard from the vehicle's page only | noted |

## 3. The answer keys

`scripts/scenario-regression.sh tut-68-eject-and-evade tut-68b-fast-rope` — both green.

| key | what it checks |
|---|---|
| `tut-68-eject-and-evade` | the A-10 is fired at, hit, and crashes; two pilots get out — one on his own decision, one on the order, never two from one aircraft; the first canopy opens within 4.5 s; both come down alive |
| `tut-68b-fast-rope` | all eight leave by the ropes, the helicopter waits for the last man and flies on; all eight end on the roof, none on the ground |
