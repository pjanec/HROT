<!--STATUS
state: LIVE
updated: 2026-12-26 (first walk — ui; PLAN_Tutorials R48, CE-13228)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (batch 7, R48) and its outline; this file is T58's takes
  - ../../designs/training/DESIGN_Marksmanship_Training.md — OWNS the courses, their targets and the verdict (§19, §27)
  - TUTORIAL_T38_The_Rifle_Range.md — OWNS setting up a course from scratch; T58 adds running a library course on a lane
-->
# Tutorial T58 — Running a marksmanship course

Walked through the editor UI only (`POST /ui/input`). ⭐ What it teaches: a range that hosts the library courses — a lane, a start point on it, a trainee role,
an evaluation and an end rule — and what a checked-in trainee gets: targets that rise or cross, a civilian, and one GO / NO-GO.

✅ **Models at the start:** `mk-advanced-check` · `mk-stress` · `mk-movers` pass. ⛔ `mk-qualification` · `mk-positions` are RED (before this batch too) —
[NOTE to backend](../../blueprints/batches/NOTE_Ui_To_Backend_Mk_Qualification_And_Positions_Red.md); the walk uses the green course.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 58.1 | 🖥 | *New Scenario…* ▸ **basic-desert** ▸ `tutorials/tut-58-running-a-course` | The range. | ✅ |
| 58.2 | 🖥 | *Add Entity ▸ Map Graphics… ▸* **Deploy Role** ▸ place | Who the trainee will be. | ✅ |
| 58.3 | 🖥 | *Map Graphics… ▸* **Area** (draw) name `Lane1`; **Spawn Area** (draw) name `Start`; *Shape ▸ Spawn at* **This point, one man**, *Training site* **Lane1** | The lane, and where the shooter stands. | ✅ |
| 58.4 | 🖥 | *View ▸ Windows ▸ Scenario ▸* **Rules** ▸ *+ Add ▸ More… ▸* **MemberEvaluation**: Title `Trainee evaluation`, Library, Members `trainees`, At `self` ▸ Apply | What judges him. | ✅ |
| 58.5 | 🖥 | *+ Add ▸* **End the exercise when …** ▸ *Add condition ▸ it is after* 900 s ▸ Apply | A range closes by itself. | ✅ |
| 58.6 | 🖥 | *Scenario ▸ Training course* ▸ tick · Level 3 · Kind **rehearsal** · Role `Trainee` · Person **TraineeBody** · Starts at **Start** ▸ Ctrl+S | A marksmanship course. | ✅ |
| 58.7 | 🎬 | the trainee (key): DEV-001 checks in at desk-01 with R-V01 ▸ the course *mk-advanced-check* starts on Lane1 | A walker, a runner, a hostile — and a civilian. | ✅ (key) |
| 58.8 | 🎬 | lead the walker ▸ fire ▸ lead the runner ▸ fire ▸ the hostile's head ▸ fire; the civilian is left alone | Three hits, no civilian: GO. | ✅ (key) |

⚠ The library course is started by the key's `episode` row; in the product it is a training-plan step of kind *Course (episode)* whose host is this scenario (T39).

## 2. What the walk found

| id | what | state |
|---|---|---|
| NOTE (backend) | `mk-qualification` / `mk-positions` never proceed after the check-in | 📮 sent |
| P3 (in CE-6592) | the Add Entity search keeps *recent* tiles first, so the same search picks a different first tile · a drawn area saves a zero rotation | open |

## 3. The answer key

`scenarios/tutorials/tut-58-running-a-course` — the range above; `checks.json` is the model `mk-advanced-check`'s steps (history, check-in, the course, the
lead aims). ✅ **12 of 12 pass** (29 s): check-in · 3 rounds · walker and runner hit with lead · head hit · hits per enemy 1.0 · no civilian hit · verdict GO ·
the figures remain after the course stops. Live, so no golden.
