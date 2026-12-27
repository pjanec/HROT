<!--STATUS
state: LIVE
updated: 2026-12-26 (first walk — ui; PLAN_Tutorials R31, CE-13211)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (batch 5, R31) and its outline; this file is T41's takes
  - ../../designs/malfunctions/DESIGN_Malfunctions.md — OWNS the kinds, the requests, the instructor's tab
  - ../../designs/devices/DESIGN_Simulated_Devices.md — OWNS the device, its view and buttons
-->
# Tutorial T41 — Faults and the instructor

Walked through the editor UI only (`POST /ui/input`), editor on `ui`, on **basic-desert**. ⛔ No scenario file is edited (the header's description excepted) and no authoring route is used.
⭐ What it teaches: how a scenario gives a device a fault by rule, how the instructor injects and repairs one live, and what the trainee sees.

✅ **Models at the start** (PLAN §1): `mf-input-fault` · `mf-device-video-loss` · `mf-instructor-repair` pass.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 41.1 | 🖥 | *New scenario…* ▸ **basic-desert** ▸ `tutorials` ▸ `tut-41-faults-and-the-instructor` | — | ✅ |
| 41.2 | 🖥 | *Add Entity ▸ Friendly…* ▸ **Observer (thermal sight)** ▸ place; *Name* `Observer` | The trainee. | ✅ |
| 41.3 | 🖥 | *Unit ▸ Kit ▸ **Equip…*** ▸ **Laser rangefinder** | His device. | ✅ |
| 41.4 | 🖥 | *Rules* ▸ *+ Add ▸ More… ▸ **Trigger*** ▸ *Do ▸ Add step ▸ **Malfunction*** ▸ Target *Laser rangefinder*, Kind `device.power-loss`, Duration 0 | A fault by rule, until ended. | ✅ (the kind is typed, P3) |
| 41.5 | 🖥 | *When ▸ Add condition ▸ it is after* 0:20 ▸ Apply ▸ Ctrl+S | At twenty seconds. | ✅ |
| 41.6 | 🖥 | Play ▸ select the rangefinder ▸ *Details ▸ **Malfunctions*** ▸ Kind **Input fault**, For 30 s ▸ Start | The instructor injects one. | ✅ (**CE-6659**: no kinds were offered · **CE-6660**: Start was lost; both fixed) |
| 41.7 | 🖥 | at 0:20 the *Power loss* row appears (source *Trigger*) | The rule's fault. | ✅ |
| 41.8 | 🖥 | *End* on the power-loss row | Repaired — and recorded. | ✅ (**CE-6660**) |
| 41.9 | 🎬 | the trainee (key): possess the Observer, view the rangefinder, press MENU during the input fault and after it | Buttons are dead while it lasts. | ✅ (key) |
| 41.10 | 🎬 | a video loss: NO VIDEO, then the view returns | — | ✅ (key) |

⚠ **The trainee's view** (NO VIDEO, the menu) is checked by the key, not looked at frame by frame in the walk.

## 2. What the walk found

| id | P | what | state |
|---|---|---|---|
| **CE-6659** | P1 | the instructor's tab said every device lists no malfunctions | ✅ FIXED, rail red-proved |
| **CE-6660** | P1 | the instructor's Start / End were silently lost in the threaded editor | ✅ FIXED, rail red-proved |
| P3 | — | a rule's kind is free text · renaming a man keeps his old slot name | in CE-6592 |

## 3. The answer key

`scenarios/tutorials/tut-41-faults-and-the-instructor` — the scene above; `checks.json` takes the three models' trainee and instructor steps in one run.
✅ **11 of 11 pass:** the input fault is applied · MENU does nothing during it · the press after it opens the menu · NO VIDEO during the loss · the view returns ·
the loss passes by itself · the rule's power loss at 0:20 · still active before the repair · it never ends on its own · the repair is applied · ended *Repaired*.
⛔ **Not judged by the key:** the tab's buttons themselves — the key sends the instructor's request by its own row; the tab is held by `MalfunctionsDetailsViewTests` and this walk.
