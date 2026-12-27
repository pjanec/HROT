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
| 69.8 | 🖥 | *New Scenario… ▸* **basic-desert** ▸ `tut-69b-high-opening` ▸ Create; the helicopter as before, *Height* **3000**; `Flight Route` (300, 450) · (2500, 450) at 3000 m, well past the point where the team jumps | The same helicopter, three thousand metres up. It flies on past the jump. | ✅ |
| 69.9 | 🖥 | `Canopy Route`: zoom out; (700, 480) · (1900, 240) · (3000, 480) · (3500, 480), out over the open plain, the last point *Kind* **Ground**; four operators `HAHO 1…4` under `HAHO team`, aboard | Three and a half kilometres, gently bent. That is why they must open high. | ✅ |
| 69.10 | 🖥 | `HAHO team` ▸ *Orders ▸* **Canopy team flight** ▸ `Canopy Route` ▸ **Apply** | The same order. The long route makes them open high — and glide it. | ✅ |
| 69.11 | 🖥 | *Friendly… ▸* **C-130H Hercules** at (330, 400); name `C-130`; *Height* **0**; a **Rifleman** `Loadmaster` ▸ *Crew & cargo* of the C-130 | A transport on the ground, its ramp up. One man inside. | ✅ **CE-15017** |
| 69.12 | 🖥 | four **Rifleman** behind it ▸ *Orders ▸* **Move to location** ▸ *On* `C-130`, *Location* a place in its hold (−1, ±0.7, −1.65) · (1.5, ±0.7, −1.65), speed 2.5; `Loadmaster` ▸ *Orders ▸* **Disembark** | Four men, each with a place inside the aircraft. The loadmaster steps out — that lowers the ramp. | ✅ |
| 69.13 | 🖥 | *File ▸ Save*; Play | — | ✅ |
| 69.14 | 🎬 | watch: behind the last canopy · at the foot of the ramp | A stack: each man behind and above the one in front. / Up the ramp, and in. | §3 |

### C. Under his canopy, shot at — `tut-69c-under-fire`

| # | type | on screen — the gesture | subtitles | walked |
|---|---|---|---|---|
| 69.15 | 🖥 | *New Scenario… ▸* **basic-desert** ▸ `tut-69c-under-fire` ▸ Create; the helicopter at *Height* **700** with its `Flight Route`; `Canopy Route` (300, 440) · (540, 400) · (540, 220), the last point **Ground** | One man this time. | ✅ |
| 69.16 | 🖥 | one **SF operator**, `Jumper`, aboard; *Orders ▸* **Disembark** ▸ *Exit* **Jump Out** ▸ **Follow route** ▸ `Canopy Route` ▸ **Apply** | Two orders: jump. Then follow the line. | ✅ **CE-15023** |
| 69.17 | 🖥 | *Hostile… ▸* **Rifleman** at (330, 150), `Enemy Rifleman`; *File ▸ Save*; Play | An enemy, under his way down. | ✅ |
| 69.18 | 🎬 | watch: from beside the rifleman, looking up | He shoots. Hit or not — a man under a canopy comes down as one. | §3 |

## 2. What the walk found

| id | what happened | resolution |
|---|---|---|
| 🔴 **CE-15022** | *New Scenario* while another scenario was open: the next *Save* went into the terrain's TEMPLATE, and the new scenario stayed empty | ✅ fixed: the new name stands, the template is never written |
| 🟠 **CE-15017** | an aircraft's starting height could not be set anywhere | ✅ fixed: *Height* on its Unit page; 0 = parked on its wheels |
| 🟠 **CE-15021** | a new scenario's autosave was filed in the template's folder: the next *New Scenario* offered to recover it | ✅ fixed: it goes beside the scenario |
| 🟠 **CE-15023** | *Disembark* asked for its way out as a number: 0, 1 or 2 | ✅ fixed: *Step Out · Rope Down · Jump Out …* by name |
| P3 | the *Waypoint Editor* window opens over the ORBAT · a place inside a vehicle's hold is three typed numbers (nothing to click in the hold) · a team released too low for its route opens all at one height and its men come within 15 m of one another; so does a sharp corner. Nothing says so: go high, keep the bends gentle | noted |

## 3. The answer keys

`scripts/scenario-regression.sh tut-69-free-fall-teams tut-69b-high-opening tut-69c-under-fire` — all green.

| key | what it checks |
|---|---|
| `tut-69-free-fall-teams` | four canopies open at 900 m or above; nobody within 15 m of another in the air, nobody faster than 8 m/s near the ground; all land by the landing point and gather |
| `tut-69b-high-opening` | every man passes every point of the route, 15 m apart, and lands by its end; the four riflemen come in over the C-130's ramp, pass no wall and stand at their places |
| `tut-69c-under-fire` | the rifleman fires at him in the air; hit or not, he never stops in the air, never drops like a stone, and reaches the ground |
