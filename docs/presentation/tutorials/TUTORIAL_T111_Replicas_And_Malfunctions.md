<!--STATUS
state: LIVE
updated: 2026-12-28 (first walk - ui; PLAN_Tutorials R101, CE-13287)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (batch 10, R101)
  - ../../designs/training/DESIGN_Training_Stations.md — OWNS check-in, replicas and their loss
  - TUTORIAL_T56_Remote_Weapon_Station.md — walked the console firing a free-standing uncrewed gun (the fourth point of this row)
  - TUTORIAL_T41_Faults_And_The_Instructor.md — the instructor's malfunctions
-->
# Tutorial T111 — Replicas and malfunctions

Walked through the editor UI only (`POST /ui/input`), terrain **basic-desert**. No scenario file edited but the header description.
✅ Models at the start (PLAN §1): `tr-device-replica-input` · `tr-device-replica-drop` · `mf-refused-kind` · `dv-rws-remote` pass.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 111.1 | 🖥 | *New scenario…* ▸ basic-desert ▸ `tutorials/tut-111-replicas-and-malfunctions` · **Spawn Area** `Start` (one man) · **Deploy Role** | A range and a start point. | ✅ |
| 111.2 | 🖥 | *Friendly…* ▸ **Rifleman** 340 m east, `Marker` · **Observer (thermal sight)** ▸ *Unit ▸ Kit ▸ Equip…* **Laser rangefinder** | Something to range, and a device to break. | ✅ |
| 111.3 | 🖥 | *Rules* ▸ **MemberEvaluation** (`macros/evaluation/marksmanship`) · *Training course*: marksmanship, `Trainee`, **TraineeBody** ▸ Save | A course. | ✅ |
| 111.4 | 🖥 | Preview ▸ select the rangefinder ▸ *Details ▸ Malfunctions ▸ Kind* | Only what this type can break is offered. | ✅ |
| 111.5 | 🎬 | a request for *GPS loss* on the rangefinder (a drone's fault) | Refused: not in this type. | ✅ (key) |
| 111.6 | 🎬 | DEV-001 checks in with the replica RF-V01 ▸ aims at the marker ▸ presses the real RANGE and the virtual one | The replica wins. | ✅ (key) |
| 111.7 | 🎬 | the replica goes silent ▸ comes back | No signal; reported lost, then back. | ✅ (key) |
| 111.8 | 🖥 | T56: a console fires a free-standing uncrewed gun | (walked there) | ✅ (T56, key `tut-56-…`) |

## 2. What the walk found

No new editor gap. ⚠ *Details ▸ Malfunctions* lists a type's kinds only in a run (in Edit: *Start / End need a live run*).

## 3. The answer key

`scenarios/tutorials/tut-111-replicas-and-malfunctions` — the scene above; `checks.json` refuses the unlisted fault, checks in with RF-V01, ranges, drops and restores it. ✅ 10 of 10 pass; live, no golden.
The console-and-gun point is T56's key.
