<!--STATUS
state: LIVE
updated: 2026-12-27 (first walk — ui; PLAN_Tutorials R67, CE-13247)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (batch 8, R67) and its outline; this file is T77's takes
  - ../../designs/training/DESIGN_Training_Stations_And_Equipment.md — OWNS check-in, deploy retry and the refusals
  - ../../DESIGN_Scenario_Regression.md — OWNS the two scripted stations (§12) and the after-end refusal (§17)
  - TUTORIAL_T46_The_Trainees_Check_In.md — OWNS the check-in and its other refusals
-->
# Tutorial T77 — Check-in, refused and retried

Walked through the editor UI only (`POST /ui/input`). ⭐ What it teaches: a repeated request makes no second man; a game player leaving hands his man back to the AI; a late
check-in is refused; two stations hold two units.

✅ **Models at the start:** `tr-checkin-after-end` · `tr-checkin-retry` · `tr-game-leave-unchanged` · `sr-two-stations` — 4 of 4 pass.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 77.1 | 🖥 | open `tut-75b-the-late-trainee` (role, spawn area, evaluation) ▸ delete `Lane1` ▸ *Save As* `tut-77-check-in-refused-and-retried` | The range. | ✅ |
| 77.2 | 🖥 | *Rules ▸ End the exercise* ▸ after **0:14** ▸ Apply ▸ Ctrl+S | It closes early. | ✅ |
| 77.3 | 🎬 | (key) DEV-001 checks in; the station's deploy request is sent twice | One man, not two. | ✅ (key) |
| 77.4 | 🎬 | (key) a game player joins, then leaves | His man stays, and the AI takes him back. | ✅ (key) |
| 77.5 | 🎬 | (key) DEV-002 checks in after the end | Refused: the exercise has ended. | ✅ (key) |
| 77.6 | 🖥 | *New Scenario…* ▸ basic-desert ▸ `tut-77b-two-stations` ▸ *Add Entity ▸ Friendly… ▸* **Rifleman** ×2, 20 m apart ▸ Ctrl+S | Two men for two stations. | ✅ |
| 77.7 | 🎬 | (key) station 1 takes Rifleman 1, station 2 takes Rifleman 2; each walks east | Two stations, two units; neither takes the other's. | ✅ (key) |

## 2. What the walk found

No editor gap. ⚠ The second station of 77.7 is a scripted seat: the editor window is one station.

## 3. The answer key

| key | what | result |
|---|---|---|
| `scenarios/tutorials/tut-77-check-in-refused-and-retried` | the three training models in one run | ✅ 14 of 14 pass |
| `scenarios/tutorials/tut-77b-two-stations` | the model `sr-two-stations` | ✅ 6 of 6 pass |

Live where the check-in is used; no golden.
