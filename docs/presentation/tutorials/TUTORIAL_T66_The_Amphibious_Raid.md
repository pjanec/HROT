<!--STATUS
state: LIVE
updated: 2026-12-26 (first walk — drone; PLAN_Tutorials R56, CE-13236)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (R56) and what "done" means (§1); this file is T66's takes
  - ../../designs/naval/DESIGN_Small_Boat_Raids.md — OWNS the raid: the wave, landing fires and their shift (§7b, §8)
  - ../../designs/naval/DESIGN_Water_And_Boats.md — OWNS the landing force (§10; §10.12 how it is authored) and beaching (§9g)
  - TUTORIAL_T65_The_Submarine.md — teaches stowing ONE squad; this one adds the covering fire and the craft that beaches
  - ../../UX/DESIGN_Mission_Plan_Editor.md — OWNS the Orders tab
-->
# Tutorial T66 — The amphibious raid

Walked through the editor UI only (`POST /ui/input`: clicks, drags, typed text, keys), editor on `drone`. ⛔ No scenario file is edited (the header's
description excepted) and no authoring route is used.
⭐ What it teaches: **one order lands a platoon.** The platoon is ordered to land; the ship under which it stands launches a boat per squad and sends its own
gunboat to cover them. Nobody orders the boats or the gunboat. ⭐ And a craft that BEACHES: it runs its bow up the sand and backs off again by itself.
Terrain: `beach-deep` (400 × 1000 m; the waterline at y ≈ 600) — the models use the larger `coast`; the raid needs only a beach with deep water before it.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 66.1 | 🖥 | *New scenario… ▸* **beach-deep** ▸ `tutorials` ▸ `tut-66-amphibious-raid` ▸ Create | A beach held by the enemy. | ✅ |
| 66.2 | 🖥 | *Hostile… ▸* **Rifleman** ▸ drag south at (200, 690), and at (190, 950), (210, 950); names `Beach Sentry`, `Depth Gunner 1`, `Depth Gunner 2` | A sentry behind the waterline. Two men deeper inland. | ✅ |
| 66.3 | 🖥 | *Friendly… ▸* **Small ship (patrol / support)** ▸ drag at (200, 60); **Swift boat (PCF)** ▸ drag north at (330, 200); **Landing craft (LCM)** ▸ drag north at (270, 150); names `Raider Ship`, `Gunboat`, `Landing Craft` | A ship, a gunboat, a landing craft. Each comes with its crew. | ✅ (the gunboat's two guns: `Gunboat Bow Gun`, `Gunboat Aft Gun`) |
| 66.4 | 🖥 | **Infantry Platoon** ▸ **empty**; **Infantry Squad** ▸ **empty**, two clicks; names `Raid Platoon`, `Raid 1`, `Raid 2` | A platoon and two squads, without their men: they are aboard. | ✅ |
| 66.5 | 🖥 | each squad ▸ *Stowed aboard ▸ List… ▸* `Raider Ship`; *Commander ▸* `Raid Platoon`. The platoon ▸ *Commander ▸* `Raider Ship`. The gunboat ▸ *Commander ▸* `Raider Ship` | The squads wait in the ship. The platoon and the gunboat are under her. | ✅ **CE-13114** |
| 66.6 | 🖥 | `Raid Platoon` ▸ *Orders ▸* **Amphibious assault** ▸ *Lane ▸ Pick Map* ▸ the waterline (200, 602), *give up after* **3 min**; **Attack** ▸ 200, 950, *Search radius* 40 ▸ **Apply** | Two orders, for the platoon alone: land here. Then attack inland. | ✅ **CE-15011** |
| 66.7 | 🖥 | `Landing Craft` ▸ **Idle** until `Raid Platoon` finishes task 1 (give up 6 min) ▸ **Move to location** 270, 602, arrival 3 ▸ **Wait** 0.5 min ▸ **Move to location** 270, 150, arrival 15 ▸ **Apply** | The landing craft comes in when the platoon is ashore, stays half a minute, and leaves. | ✅ |
| 66.8 | 🖥 | *File ▸ Save*; Play | — | ✅ |
| 66.9 | 🎬 | watch: beside the ship · behind the gunboat · on the beach as the boats come in · the landing craft's bow on the sand | The ship launches two boats — and sends the gunboat, on her own. Its guns fire while the boats run in. Then they leave the beach alone: our men are landing there. | §3 |

## 2. What the walk found

Everything this tutorial needs was fixed on the way through T65 ([its §2](TUTORIAL_T65_The_Submarine.md)): **CE-13114** (stow a squad, a ship commands), **CE-15011** (the
landing lane on the map).

| id | what happened | resolution |
|---|---|---|
| P3 | the gunboat, given a commander, is shown with the ROLE *Machine gunner* (a soldier's role, guessed from the gun it carries) · a boat's crew and guns are all named *Rifleman* and *M2 HMG*: with three boats the *when a unit finishes a task* list shows five *Rifleman* rows | noted |

## 3. The answer key

`scripts/scenario-regression.sh tut-66-amphibious-raid` — green (15 rows).

The ship launches two boats and both run onto the beach; the men step out onto dry ground, nobody swims; the gunboat covers the run-in, takes its fire off the beach
before they land, never fires at a raider and never grounds; the platoon goes inland within three minutes; then the landing craft beaches, and gets off again.

⭐ The first run stood still for good: a landing is "done" only when every man has rallied, and a man shot on the way in never does. *Give up after* 3 min (66.6) is the
author's answer — the raid goes inland with the men it has.
