<!--STATUS
state: LIVE
updated: 2026-12-26 (first walk — drone; PLAN_Tutorials R55, CE-13235)
current-answer: §1 the takes · §2 what the walk found · §3 the answer keys
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (R55) and what "done" means (§1); this file is T65's takes
  - ../../designs/undersea/DESIGN_Undersea_Warfare.md — OWNS the submarine: diving on sight, depths, landing a team
  - ../../designs/naval/DESIGN_Water_And_Boats.md — OWNS the landing force: §10.10 stowed squads, §10.11 the lift, §10.12 how it is authored (CE-13114)
  - ../../UX/DESIGN_Mission_Plan_Editor.md — OWNS the Orders tab
-->
# Tutorial T65 — The submarine

Walked through the editor UI only (`POST /ui/input`: clicks, drags, typed text, keys), editor on `drone`. ⛔ No scenario file is edited (the header's
description excepted) and no authoring route is used.
⭐ What it teaches: **a boat that hides on its own, and a landing force that waits inside it.** The soldiers are not on the map: the squad is placed *empty* and
*stowed aboard*; they appear in the rubber boats when the submarine launches them.

Two stages, as T14: **A** the landing (`beach-deep`, 400 × 1000 m), **B** the dive (`sparse-sea-tiny`) — the landing needs a beach, the dive deep open water.

## 1. The takes

### A. The landing — `tut-65-the-submarine`

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 65.1 | 🖥 | *Start ▸ New scenario… ▸* **beach-deep** ▸ OK ▸ `tutorials` ▸ `tut-65-the-submarine` ▸ Create; *Details ▸ Scenario time ▸ Start* **2025-06-21 22:30 UTC** | An enemy beach, half an hour past midnight. | ✅ |
| 65.2 | 🖥 | right-click ▸ *Add Entity ▸ Friendly… ▸* **Rifleman** ▸ drag inland at (196, 800) and (204, 800); names `Post Guard 1`, `Post Guard 2`; each *Orders ▸* **Hold** | Two men guard a post, two hundred metres inland. | ✅ |
| 65.3 | 🖥 | *Hostile… ▸* **Submarine (Type 209)** ▸ drag east at (200, 250); name `Submarine` | Off the beach: a submarine. It carries rubber boats. | ✅ |
| 65.4 | 🖥 | *Hostile… ▸* **Infantry Platoon** ▸ **empty** ▸ *Place on map*, a click beside her; **Infantry Squad** ▸ **empty**, the same; names `Raid Platoon`, `Raid 1` | The raiders: a platoon and a squad — placed empty. Their men are not on the map yet. | ✅ |
| 65.5 | 🖥 | `Raid 1` ▸ *Unit ▸ Stowed aboard ▸* **Stow aboard… ▸ List…** ▸ `Submarine`; *Commander… ▸* `Raid Platoon` | The squad waits aboard the submarine. Its men appear when she launches her boats. | ✅ **CE-13114** |
| 65.6 | 🖥 | `Raid Platoon` ▸ *Commander… ▸* `Submarine` | And the platoon is under the submarine: it will ask her for the boats. | ✅ **CE-13114** |
| 65.7 | 🖥 | `Raid Platoon` ▸ *Orders ▸ + Add task ▸* **Idle** ▸ *when a unit finishes a task* ▸ `Submarine`, task **3**, *give up after* 3 min ▸ **Amphibious assault** ▸ *Lane ▸* **Pick Map** ▸ the waterline (200, 602); **Attack** ▸ *Position* 200, 800, *Search radius* 40 ▸ **Apply** | Its orders: wait until she is up. Land here — then attack the post. | ✅ **CE-15011** |
| 65.8 | 🖥 | `Submarine` ▸ *Orders ▸* **Set depth** *Periscope* ▸ **Wait** 0.5 min ▸ **Set depth** *Surface* ▸ **Idle** ▸ *when a unit finishes a task* ▸ `Raid Platoon`, task **2**, *give up after* 4 min ▸ **Set depth** *Deep* ▸ **Apply** | The submarine looks round through the periscope, comes up, and waits. Her team ashore — she goes deep. | ✅ |
| 65.9 | 🖥 | *File ▸ Save*; Play | — | ✅ |
| 65.10 | 🎬 | watch: beside the hull · the boats' run in, from the beach · behind the squad inland | She dives. She rises. Two boats — and nine men who were not there before. | §3 |

### B. The dive — `tut-65b-dive-and-hide`

| # | type | on screen — the gesture | subtitles | walked |
|---|---|---|---|---|
| 65.11 | 🖥 | *File ▸ New ▸ New Scenario… ▸* **sparse-sea-tiny** ▸ OK ▸ `tutorials` ▸ `tut-65b-dive-and-hide` ▸ Create | Open sea. | ✅ (the folder's list: **CE-15012**) |
| 65.12 | 🖥 | *Hostile… ▸* **Submarine (Type 209)** ▸ drag east at (600, 600); *Orders ▸* **Move to location** 3500, 600, speed 8 ▸ Apply | A submarine on the surface, sailing east. | ✅ |
| 65.13 | 🖥 | *Friendly… ▸* **AH-64 Apache** ▸ drag west at (2600, 1500); *Orders ▸* **Move** 1100, 700, speed 35 ▸ **Wait** 1 min ▸ **Move** 1100, 3800, speed 70 ▸ Apply | A helicopter comes to look, stays a minute, and leaves. | ✅ after **CE-15013** (the first walk picked *Platform move*: it never left) |
| 65.14 | 🖥 | *File ▸ Save*; Play | Nobody told the submarine to hide. | ✅ |
| 65.15 | 🎬 | watch: beside the submarine, then under water | She sees the helicopter — and is gone. When the sky is clear she looks round, and comes up. | §3 |

## 2. What the walk found

| id | what happened | resolution |
|---|---|---|
| 🔴 **CE-13114** (the squad half) | a squad could not be put aboard a ship at all, and a ship was refused as a commander: no landing force could be authored | ✅ fixed: *Stowed aboard* on a squad's Unit page; a ship with landing boats may command a unit |
| 🔴 **CE-15012** | *New Scenario* and *Save As* said *(empty)* for `tutorials`, which holds forty scenarios — and gave no warning when a name in it was taken | ✅ fixed: one rule says which folder a scenario is in |
| 🟠 **CE-15011** | the landing lane was three bare number boxes; the gunboat's *Support by fire* target too | ✅ fixed: a map point with *Pick Map* |
| 🟡 (with CE-13114) | a squad placed empty showed a man's rows: *Carried by*, *Second man*, *In hand* | ✅ fixed: it is a unit by its type, with or without men |
| 🟠 **CE-15013** | the helicopter's task list held *Platform move*, a ground vehicle's order, beside its own *Move*: picked, it did nothing | ✅ fixed: another class's way of the same order is not listed |
| 🟡 **CE-15016** | a *Move* order's height is ignored by an aircraft: it flies at its own 120 m | → aero (their scenarios pass a height today; honouring it changes them) |
| P3 | an *empty* unit's strength reads *1 / 1 men* once it commands a squad · *Set depth* rows do not say which depth when folded | noted |

## 3. The answer keys

`scripts/scenario-regression.sh tut-65-the-submarine tut-65b-dive-and-hide` — both green.

| key | what it checks |
|---|---|
| `tut-65-the-submarine` | periscope depth, then up; two boats launched only once she is up, beside her; nine men on dry ground, nobody ever swimming; they go inland and fire on the post; she is down again at the end |
| `tut-65b-dive-and-hide` | seen on the surface by the helicopter; dives; deep, the helicopter over her does not see her; keeps her clearance from the bed and her course; looks round, and surfaces once it has gone |

⭐ The first run launched the boats a quarter of a second in, from a submarine still diving to periscope depth: the platoon now waits (*Idle*) until she has finished coming up (65.7).
