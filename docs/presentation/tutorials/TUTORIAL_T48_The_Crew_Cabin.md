<!--STATUS
state: LIVE
updated: 2026-12-26 (first walk — ui; PLAN_Tutorials R38, CE-13218)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (batch 6, R38)
  - ../../designs/training/DESIGN_Training_Stations.md — OWNS the cabin station, its seats and check-in positions
  - ../../designs/devices/DESIGN_Simulated_Devices.md — OWNS the seat devices, the designator and the shared hull view (§3v-C)
-->
# Tutorial T48 — The crew cabin

Walked through the editor UI only. No scenario file edited but the header description.
What it teaches: a course whose trainees check into one vehicle's seats. The cabin brings the vehicle (at the course start); each seat works only its own device.
✅ Models at the start (PLAN §1): `tr-cabin-checkin` · `tr-cabin-driver-alone` · `tr-cabin-ltd-marks` · `tr-cabin-shared-view` pass.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 48.1 | 🖥 | *Open scenario…* ▸ the T46 course | The course we built. | ✅ |
| 48.2 | 🖥 | *Add Entity ▸ Hostile… ▸ Rifleman* 150 m south; rename **Marker** | Something to lase. | ✅ |
| 48.3 | 🖥 | *File ▸ Save Scenario As…* ▸ `tut-48-the-crew-cabin` | A copy, in *tutorials*. | ✅ (**CE-6663**: it first offered the library root and would not ask before overwriting) |
| 48.4 | 🎬 | DEV-001 checks in as Driver, DEV-002 as Gunner (the key's hands) | Two seats, one vehicle. | ✅ (key) |
| 48.5 | 🎬 | each looks through his own seat; POWER, LASE on the marker | The gunner lases. | ✅ (key) |
| 48.6 | 🎬 | LIGHTS, HORN, throttle | The driver drives. | ✅ (key) |
| 48.7 | 🎬 | both shared displays: the commander's hatch, turning with the hull | The crew share one view. | ✅ (key) |

## 2. What the walk found

| id | P | what | state |
|---|---|---|---|
| **CE-6663** | P2 | Save As of a scenario opened by its leaf name opened at the root, listed the folder empty and never asked before overwriting | ✅ FIXED, rail red-proved |
| P3 | — | the cabin itself (vehicle, seats, display) is data (`data/shared/training/stations.json`): no editor surface picks a cabin's vehicle | CE-6592 |

## 3. The answer key

`scenarios/tutorials/tut-48-the-crew-cabin` — the scene above (the station's vehicle appears at the course start). ✅ 11 of 11 pass, live, no golden.
