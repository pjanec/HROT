<!--STATUS
state: LIVE
updated: 2026-12-27 (first walk — ui; PLAN_Tutorials R66, CE-13246)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (batch 8, R66) and its outline; this file is T76's takes
  - ../../designs/training/DESIGN_Marksmanship_Training.md — OWNS faces (§15), the shot record (§16), pop-ups (§17, §19) and figure records (§22, §24)
  - TUTORIAL_T38_The_Rifle_Range.md — OWNS setting up a range from scratch
-->
# Tutorial T76 — Scoring the shot

Walked through the editor UI only (`POST /ui/input`). ⭐ What it teaches: every round is its own record — a face scored by ring or zone, a man by body zone, a miss naming what
it was near — and a course raises pop-up targets that fall when hit.

✅ **Models at the start:** `mk-face-zones` · `mk-engage-record` · `mk-popup` · `mk-shot-record-review` — 4 of 4 pass.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 76.1 | 🖥 | *New Scenario…* ▸ **basic-desert** ▸ `tutorials/tut-76-scoring-the-shot` | A range. | ✅ |
| 76.2 | 🖥 | *Map Graphics…* ▸ **Deploy Role**, **Area** `Lane1`, **Spawn Area** `Start` (*This point, one man*) | The firing point. | ✅ |
| 76.3 | 🖥 | *Add Entity ▸ Hostile…* ▸ **RoundTenRing** · **FullSilhouette** · **NoShootSilhouette**: *Place on map*, drag toward the shooter | Three faces, 25 m out. | ✅ |
| 76.4 | 🖥 | two **TraineeBody** ▸ *Brain ▸ Assign* ▸ **Hold** ▸ Apply; *Fire* **Hold fire**, *Reactions* **Stay on task** | Two men who stand still. | ✅ |
| 76.5 | 🖥 | *Rules* ▸ **MemberEvaluation** · **End the exercise** after 15:00, *Parent* **Clear** | What scores him. | ✅ |
| 76.6 | 🖥 | *Training course* ▸ tick · Role `Trainee` · Person **TraineeBody** ▸ Ctrl+S | A marksmanship course. | ✅ |
| 76.7 | 🎬 | (key) check-in with R-V01 ▸ SINGLE ▸ ring centre, 10 cm off, chest, torso line, no-shoot | Each round its own record. | ✅ (key) |
| 76.8 | 🎬 | (key) beside a man ▸ one man's torso ▸ the other's head | A man is scored by body zone. | ✅ (key) |
| 76.9 | 🖥 | *Save As* `tut-76b-pop-up-targets`; delete the targets; *Start ▸ Shape ▸ Training site* **Lane1** | A lane for a course. | ✅ |
| 76.10 | 🎬 | (key) course `mk-field-fire` on the lane: six silhouettes rise once each; four are hit | A hit target falls; the course ends itself. | ✅ (key) |

## 2. What the walk found

| id | P | what | state |
|---|---|---|---|
| — | — | a second hit on the same man 1–2 s after the first records nothing: he is already going down (realism, not a defect) ⇒ one man per zone | seen |
| — | — | a trainee on a training **site** records only figures of his own lane (by design, CH-2 / E-1): the authored men are scored without a site, the lane gets the course's targets | by design |
| **CE-6671** | P3 | a review of a replica-fed run returns with the device's input source changed | 📮 [NOTE to backend](../../blueprints/batches/NOTE_Ui_To_Backend_Device_Input_Binding_Review.md) |

⚠ A pop-up target is made by a course macro only (the course schedule's editor is deferred, marksmanship design Q-38); the editor places the faces.

## 3. The answer key

| key | what | result |
|---|---|---|
| `scenarios/tutorials/tut-76-scoring-the-shot` | check-in and eight aimed rounds on the authored targets | ✅ 9 of 9 pass |
| `scenarios/tutorials/tut-76b-pop-up-targets` | the model `mk-field-fire` on the authored lane | ✅ all pass |

Live, so no golden. The reviewed records are the model `mk-shot-record-review`.
