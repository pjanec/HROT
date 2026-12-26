<!--STATUS
state: LIVE
updated: 2026-12-26 (first walk — drone; PLAN_Tutorials R59, CE-13239)
current-answer: §1 the takes · §2 what the walk found · §3 the answer keys
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (R59) and what "done" means (§1); this file is T69's takes
  - ../../designs/airborne/DESIGN_Airborne_Insertion.md — OWNS free fall, canopies and the team's glide (§10)
  - TUTORIAL_T10_Air_Assault_And_The_Drop.md — teaches the static-line drop, a waypoint's *Hold*
  - ../../UX/DESIGN_Mission_Plan_Editor.md — OWNS the Orders tab
-->
# Tutorial T69 — Free-fall teams

Walked through the editor UI only (`POST /ui/input`: clicks, drags, typed text, keys), editor on `drone`. ⛔ No scenario file is edited (the header's
description excepted) and no authoring route is used.
⭐ What it teaches: **one order takes a whole team out of the aircraft and to one place** — falling long and opening low (HALO), or opening at once and gliding a
drawn route one behind the other (HAHO).

Three stages, all on `basic-desert`: **A** the low opening, **B** the high opening and a C-130 being boarded, **C** a man under his canopy, shot at.

## 1. The takes

### A. High up, opening low — `tut-69-free-fall-teams`

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 69.1 | 🖥 | *New scenario… ▸* **basic-desert** ▸ `tutorials` ▸ `tut-69-free-fall-teams` ▸ Create | A desert. | ✅ |
| 69.2 | 🖥 | *Friendly… ▸* **UH-60A Black Hawk (doors off)** ▸ drag east at (60, 450); name `Black Hawk`; *Unit ▸ Height* **4000** | A helicopter. Four thousand metres up — the crew goes with it. | ✅ **CE-15017** |
| 69.3 | 🖥 | *Map Graphics… ▸* **Route** ▸ two points due east ▸ **Enter**, `Flight Route`; *Edit Route* ▸ each point: *Height* 4000, *Speed* 35. A second route, `Canopy Route`, to the landing point; its last point: *Kind* **Ground** | One line for the helicopter. One for the team — it ends on the ground. | ✅ |
| 69.4 | 🖥 | an empty **Infantry Squad**, `HALO team`; four **SF operator**, `HALO 1…4` ▸ *Commander* the team; `Black Hawk` ▸ *Crew & cargo ▸* **From the ORBAT… ▸** `HALO team` | Four operators, one team. Aboard in one step. | ✅ |
| 69.5 | 🖥 | `Black Hawk` ▸ *Orders ▸* **Follow route** ▸ `Flight Route`, 35 ▸ **Apply**; `HALO team` ▸ *Orders ▸* **Canopy team flight** ▸ `Canopy Route` ▸ **Apply** | Fly the line. And for the team: jump, and land there. From four thousand metres they fall first. | ✅ |
| 69.6 | 🖥 | *File ▸ Save*; Play | — | ✅ |
| 69.7 | 🎬 | watch: beside the last man, falling | A minute of falling. Then four canopies, one after the other. | §3 |

### B. High up, opening high — `tut-69b-high-opening`

| # | type | on screen — the gesture | subtitles | walked |
|---|---|---|---|---|
| 69.8 | 🖥 | *New Scenario… ▸* **basic-desert** ▸ `tut-69b-high-opening` ▸ Create; the helicopter as before, *Height* **1000**; `Flight Route` at 1000 m | The same helicopter, at a thousand metres. | ✅ |
| 69.9 | 🖥 | `Canopy Route`: (300, 480) · (640, 480) · (640, 150) · (60, 320), the last point *Kind* **Ground**; four operators `HAHO 1…4` under `HAHO team`, aboard | This route bends. The team will fly every corner of it. | ✅ |
| 69.10 | 🖥 | `HAHO team` ▸ *Orders ▸* **Canopy team flight** ▸ `Canopy Route` ▸ **Apply** | The same order. From here they open at once — and glide the route. | ✅ |
| 69.11 | 🖥 | *Friendly… ▸* **C-130H Hercules** at (330, 400); name `C-130`; *Height* **0**; a **Rifleman** `Loadmaster` ▸ *Crew & cargo* of the C-130 | A transport on the ground, its ramp up. One man inside. | ✅ **CE-15017** |
| 69.12 | 🖥 | four **Rifleman** behind it ▸ *Orders ▸* **Move to location** ▸ *On* `C-130`, *Location* a place in its hold (−1, ±0.7, −1.65) · (1.5, ±0.7, −1.65), speed 2.5; `Loadmaster` ▸ *Orders ▸* **Disembark** | Four men, each with a place inside the aircraft. The loadmaster steps out — that lowers the ramp. | ✅ |
| 69.13 | 🖥 | *File ▸ Save*; Play | — | ✅ |
| 69.14 | 🎬 | watch: behind the last canopy · at the foot of the ramp | A stack: each man behind and above the one in front. / Up the ramp, and in. | §3 |

