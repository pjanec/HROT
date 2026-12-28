<!--STATUS
state: LIVE
updated: 2026-12-28 (first walk - ui; PLAN_Tutorials R98, CE-13284)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (batch 10, R98)
  - ../../designs/training/DESIGN_Fire_Control_Training.md — OWNS the cabin, the console, the courses and libraries (§6, §12, §43)
  - TUTORIAL_T40_The_Fire_Control_Course.md — the host setup this one repeats; T40 runs level 1, T108 the movers, windows, no-fire and the debrief
-->
# Tutorial T108 — The fire-control course: movers, windows, no-fire, debrief

Walked through the editor UI only (`POST /ui/input`), terrain **indirect-fire-range** (the fire-control lanes reach 600 m). No scenario file edited but the header description.
What it teaches: a level-3 rehearsal host judged by the *engagement* library, and what the gunner's station shows after the course.

✅ **Models at the start** (PLAN §1): `fc-static` · `fc-movers` · `fc-nofire` · `fc-debrief-c6` pass.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 108.1 | 🖥 | *New scenario…* ▸ **indirect-fire-range** ▸ `tutorials/tut-108-the-fire-control-course` | Room for 600 metres. | ✅ |
| 108.2 | 🖥 | *Add Entity ▸ Map Graphics… ▸* **Area**, draw around (210, 0) ▸ Enter · *Name* `Lane1` | The lane. | ✅ |
| 108.3 | 🖥 | *Map Graphics… ▸* **Spawn Area**, draw on it · *Name* `Start` · *Shape ▸ Spawn at* **This point, one man** · *Training site* **Lane1** | Where the crew starts. | ✅ |
| 108.4 | 🖥 | *Map Graphics… ▸* **Deploy Role**, click | Who the trainee is. | ✅ |
| 108.5 | 🖥 | *Rules ▸ + Add ▸ More… ▸* **MemberEvaluation**: `Trainee evaluation`, Library `macros/evaluation/firecontrol-engagement`, Members `trainees`, At `self` ▸ Apply | Movers, windows, and no-fire. | ✅ |
| 108.6 | 🖥 | *+ Add ▸* **End the exercise when …** ▸ *it is after* 900 s ▸ Apply | The range closes itself. | ✅ |
| 108.7 | 🖥 | *Scenario ▸ Training course*: tick · **firecontrol** · Level 3 · **rehearsal** · 180 s · Role `Trainee` · **TraineeBody** ▸ *Save* | A rehearsal. | ✅ |
| 108.8 | 🎬 | the crew (the key's hands): Driver and Gunner check in at cabin-fc; course *fc-c6-movers-check* starts on Lane1 | Two windows, two movers. | ✅ (key) |
| 108.9 | 🎬 | POWER ▸ MODE ×2 ▸ ARM ▸ lay on Window 1 ▸ burst | The window. | ✅ (key) |
| 108.10 | 🎬 | a burst laid 4 m behind the truck, then one laid with its lead | Behind, then on. | ✅ (key) |
| 108.11 | 🎬 | the course stops: the **debrief** opens — rounds and hits | What he did. | ✅ (key) |
| 108.12 | 🎬 | *fc-c8-mixed*: a burst into the parked **Neutral** truck | NO-GO. | ✅ (key) |

⚠ The library courses are started by the key's `episode` rows; in the product each is a training-plan step of kind *Course (episode)* whose host is this scenario (T39).

## 2. What the walk found

| id | what | state |
|---|---|---|
| — | no new editor gap (T40's CE-6657 / CE-6658 fixes hold) | — |
| P3 | *Trainee evaluation* rule: a second rule files under the selected one (known, CE-6592) | open |

⚠ In one course the window face at 150 m stands behind `fc-c9-qualification`'s inert walls: a burst at the window cannot reach it, so the key takes the window from `fc-c6-movers-check` and the no-fire truck from `fc-c8-mixed`.

## 3. The answer key

`scenarios/tutorials/tut-108-the-fire-control-course` — the scene above; `checks.json` is the crew's hands and two library courses. Live, so no golden.
