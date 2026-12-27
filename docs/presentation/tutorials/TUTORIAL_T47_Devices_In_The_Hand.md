<!--STATUS
state: LIVE
updated: 2026-12-26 (first walk — ui; PLAN_Tutorials R37, CE-13217)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (batch 6, R37)
  - ../../designs/devices/DESIGN_Simulated_Devices.md — OWNS the devices, their menus, sensors, stacking and links, and the scripted trainee (§5a)
-->
# Tutorial T47 — Devices in the hand

Walked through the editor UI only (`POST /ui/input`). No scenario file edited but the header description.
What it teaches: place devices, give them to a man, stack one on another, link them; then watch a trainee pick one up and work it.
✅ Models at the start (PLAN §1): `dv-device-pickup` · `dv-menu-and-modes` · `dv-sensor-switch` · `dv-stacked-devices` pass.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 47.1 | 🖥 | *New scenario…* ▸ basic-desert ▸ `tut-47-devices-in-the-hand` | A flat range. | ✅ |
| 47.2 | 🖥 | *Add Entity ▸ Friendly… ▸ Rifleman* twice; rename **Scout**, **Observer** | Two men. | ✅ |
| 47.3 | 🖥 | *Add Entity ▸ Friendly…* ▸ *Binoculars* (one beside the Scout, one aside), *Laser rangefinder*, *Laser designator* | The devices. | ✅ |
| 47.4 | 🖥 | select Observer ▸ *Carries ▸ + Add…* ▸ click the rangefinder, then the designator | What he carries. | ✅ (the second + Add moves down as the first lands) |
| 47.5 | 🖥 | select the rangefinder ▸ *Carries ▸ + Add…* ▸ click the spare binoculars | Stacked on top. | ✅ |
| 47.6 | 🖥 | rangefinder ▸ *Device* tab ▸ *Sends to* ▸ the stacked binoculars · Ctrl+S | What it sends to. | ✅ |
| 47.7 | 🎬 | the trainee (key): walks to the loose binoculars, presses use, looks through them | He picks them up. | ✅ (key) |
| 47.8 | 🎬 | Observer: MENU ▸ MENU ▸ SELECT, MODE, MENU, SELECT | Power high, continuous, menu closed. | ✅ (key) |
| 47.9 | 🎬 | RANGE the scout, SEND, look through the stacked binoculars | The target arrives. | ✅ (key) |
| 47.10 | 🎬 | SENSOR twice on the binoculars, once on the designator | Thermal, day, night. | ✅ (key) |

## 2. What the walk found

| id | P | what | state |
|---|---|---|---|
| — | P3 | renaming a man keeps his playable slot name (*Rifleman 2*) | CE-6592 |
| — | P3 | the key with `"windowed": true` did not finish (over 9 CPU-minutes) on this scene; headless it passes in seconds — cause not measured | CE-6592 |

No P1 or P2: every gesture of this scene has a surface (devices, *Carries*, stacking, *Sends to*).

## 3. The answer key

`scenarios/tutorials/tut-47-devices-in-the-hand` — the scene above. ✅ 18 of 18 pass, no golden.
