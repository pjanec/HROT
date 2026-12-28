<!--STATUS
state: LIVE
updated: 2026-12-27 (first walk — ui; PLAN_Tutorials R68, CE-13248)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (batch 8, R68) and its outline; this file is T78's takes
  - ../../designs/devices/DESIGN_Simulated_Devices.md — OWNS devices, sights and HUDs (§5a the dv-* scenarios)
  - ../../designs/training/DESIGN_Training_Stations_And_Equipment.md — OWNS the replica presets and the check-in params layering
  - TUTORIAL_T47_Devices_In_The_Hand.md — OWNS equipping a man with devices
-->
# Tutorial T78 — Sights and HUDs

Walked through the editor UI only (`POST /ui/input`). ⭐ What it teaches: a device's parameters layer (type, replica preset, check-in); a rifle's sight HUD; a fighter's cockpit
HUD; the HUD in a review of a paused moment.

✅ **Models at the start:** `tr-device-params-layers` · `dv-rifle-sight-view` · `dv-cockpit-view` · `dv-replay-hud` — 4 of 4 pass.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 78.1 | 🖥 | open `tut-77-check-in-refused-and-retried` ▸ *Save As* `tut-78-sights-and-huds`; *Start* **This point, one man**; end after **0:25** | The range. | ✅ |
| 78.2 | 🖥 | *Add Entity ▸ Friendly… ▸* **TraineeBody** `Observer` ▸ right-click ▸ *Equip ▸* **Binoculars** | A man with binoculars. | ✅ |
| 78.3 | 🖥 | a **Rifleman** `Shooter` ▸ *Equip ▸* **Rifle device**; a **TraineeBody** `Ranger` ▸ *Equip ▸* **Laser rangefinder**; `Marker 450` 450 m east (drag it on the map) | A sight, a rangefinder, a mark. | ✅ |
| 78.4 | 🖥 | *Add Entity ▸ Friendly… ▸* **F-16** `Viper` (placed at 300 m) ▸ Ctrl+S | A fighter in the air. | ✅ |
| 78.5 | 🎬 | (key) DEV-001 checks in with B-V01, B-V02, B-V03 (zoom 5) | 7x · 10x · 5x: type, replica, check-in. | ✅ (key) |
| 78.6 | 🎬 | (key) station 1 takes the Shooter, station 2 the Viper | An iron sight with rounds and mode; the cockpit's g. | ✅ (key) |
| 78.7 | 🎬 | (key) the Ranger views the rangefinder, aims, pauses, opens the menu, ranges | 450 m, marked PREVIEW while paused. | ✅ (key) |
| 78.8 | 🎬 | (key) the run is reviewed at 4 s | The review shows what was shown. | ✅ (key) |

## 2. What the walk found

| id | P | what | state |
|---|---|---|---|
| **CE-6672** | P2 | a placed device's own parameters (the zoom the model gives the observer's binoculars) have no editor surface | 📋 asked: [DECISIONS](../../blueprints/batches/DECISIONS_Ui.md) |
| — | — | a marker placed in a depression (the 510 m berm) is not reached by the range: the measure is the ground it meets | terrain, not a defect |

## 3. The answer key

| key | what | result |
|---|---|---|
| `scenarios/tutorials/tut-78-sights-and-huds` | `tr-device-params-layers`; the placed binoculars are at the type default 7x (not the model's own 5x, CE-6672) | ✅ 7 of 7 pass |
| `scenarios/tutorials/tut-78b-sights` | `dv-rifle-sight-view` + `dv-cockpit-view` | ✅ 8 of 8 pass |
| `scenarios/tutorials/tut-78c-replay-hud` | `dv-replay-hud`, live and reviewed | ✅ 8 of 8 pass, review same, return exact |

No goldens.
