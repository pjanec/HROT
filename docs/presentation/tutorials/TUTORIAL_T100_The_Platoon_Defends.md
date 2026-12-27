<!--STATUS
state: LIVE
updated: 2026-12-27 (first walk — ui; PLAN_Tutorials R90, CE-13270)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (batch 9, R90) and its outline; this file is T100's takes
  - ../TUTORIAL_Editor_House_Defence.md — OWNS T4/T4b (a squad and a platoon defend with a drawn sector)
  - ../../UX/DESIGN_Command_Display.md — OWNS the Reports window (CE-6674)
-->
# Tutorial T100 — The platoon defends

Walked through the editor UI only (`POST /ui/input`). ⭐ What it teaches: a platoon given an area and a wide sector places its squads, holds its fire until the
enemy is inside the range, then fires; a one-man guard post takes its own posts round a house.

✅ **Models at the start:** `pc-defend-dry` · `pc-defend-house` · `pd-area-wide-sector` pass; ⛔ `ia-area-defend` is red (its two "30 m" rows), also at base
`6814618e43` — [NOTE](../../blueprints/batches/NOTE_Ui_To_Behaviors_Ia_Area_Defend_Red.md). Those rows are left out.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 100.1 | 🖥 | *New Scenario…* ▸ **cqb-village** ▸ `tutorials/tut-100-the-platoon-defends` | A village. | ✅ |
| 100.2 | 🖥 | right-click ▸ *Hostile* ▸ **Infantry Platoon** *(with its men)* ▸ at (121,157) | A platoon of 27. | ✅ |
| 100.3 | 🖥 | *Orders* ▸ **Defend** ▸ *Pick Map* the objective ▸ **Pick sector on map**: left, right, range ▸ Search radius 30 ▸ Speed 2 ▸ Apply ▸ type Max range 90 | Where to hold, where to watch, how far to shoot. | ✅ (sector picker draws the wedge) |
| 100.4 | 🖥 | *Friendly* ▸ **Rifleman** (125,24), name `Attacker` ▸ *Orders* **Move to location** (121,100), speed 2 ▸ *Brain ▸ Assign*: **InertSop**, *Fire* **Hold fire**, *Reactions* **Stay on task** | A man walks in, holding fire. | ✅ |
| 100.5 | 🎬 | (key) the squads get their own orders; no shot until he is inside 90 m | Nobody fires too early. | ✅ (key) |
| 100.6 | 🖥 | *New Scenario…* ▸ **bt-range** ▸ `tut-100b-the-guard`: **Rifleman** and an empty **Infantry Squad**; drag the man onto the squad in the ORBAT | A squad of one. | ✅ |
| 100.7 | 🖥 | the squad ▸ *Orders* **Defend** ▸ *Pick Map* the house ▸ radius 25; two attackers (**Move to location** the house; the second after a **Wait** of 1.5 min) | Cover the house. | ✅ |
| 100.8 | 🎬 | (key) the guard takes his post and fires at each attacker | He picks his posts. | ✅ (key) |

## 2. What the walk found

| id | P | what | state |
|---|---|---|---|
| **CE-6674** | P3 | the Reports window kept reports of an abandoned timeline (after preview exit: age -17 s; after a new scenario: `#81`) | ✅ FIXED, rail red-proved |

⚠ Observations, not filed: a squad ordered to *Move* under *React* stops to react to contacts it sees at 140 m and walks back (the key uses one man);
a lone rifleman's *Add task* offers no *Clear area* (it is a squad's order), so the guard's attackers are *Move to location*.

## 3. The answer key

| key | what | result |
|---|---|---|
| `scenarios/tutorials/tut-100-the-platoon-defends` | platoon Defend with a sector; hold fire until in range | ✅ 8 of 8 pass |
| `scenarios/tutorials/tut-100b-the-guard` | the guard post (`ia-area-defend`, without its red rows and its "fires first" rows, which are outcomes) | ✅ 3 of 3 pass |

No goldens.
