<!--STATUS
state: LIVE
updated: 2026-12-26 (first walk — ui; PLAN_Tutorials R28, CE-13208)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (batch 5, R28) and its outline; this file is T38's takes
  - ../../designs/training/DESIGN_Training_Data_And_Rules.md — OWNS the training block (§27) and the editor's Training course section (§51)
  - ../../designs/training/DESIGN_Marksmanship_Training.md — OWNS the shot record, the faces and the marksmanship evaluation (§2, §16, §20)
-->
# Tutorial T38 — The rifle range

Walked through the editor UI only (`POST /ui/input`: clicks, `mapClick` / `mapDrag`, `text`, keys), editor on `ui`. ⛔ No scenario file is edited (the
header's description excepted) and no authoring route is used.
⭐ What it teaches: how an author sets up a marksmanship course — a firing point, a trainee role, a ten-ring face, an evaluation and an end rule — marks it as
a training course, and what a checked-in trainee then gets: every round its own record, scored on the figure, and a debrief.

✅ **Models at the start** (PLAN §1): `mk-basic-check` · `mk-shot-record` · `dv-rifle-crosshair` pass (measured before the walk).

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 38.1 | 🖥 | *New scenario…* ▸ **Blank, on a terrain ▸ basic-desert** ▸ OK ▸ `tutorials` ▸ `tut-38-rifle-range` ▸ Create | A flat range. | ✅ |
| 38.2 | 🖥 | right-click ▸ *Add Entity ▸ Map Graphics… ▸ **Deploy Role*** ▸ *Place on map* ▸ click beside the range ▸ Esc | Who the trainee will be. | ✅ (its position means nothing) |
| 38.3 | 🖥 | *View ▸ Windows ▸ Scenario ▸ Rules* ▸ *+ Add ▸ More… ▸ **MemberEvaluation*** ▸ *Rule ▸ Settings*: Title `Trainee evaluation`, Library `macros/evaluation/marksmanship`, Members `trainees`, At `self` ▸ Apply | What scores him: every round, the group, the bias. | ✅ (free text fields, P3) |
| 38.4 | 🖥 | *Map Graphics… ▸ **Spawn Area*** ▸ draw around (80, 100) ▸ Enter; *Unit ▸ Name* `Firing point` | The firing point. | ✅ |
| 38.5 | 🖥 | *Add Entity ▸ Hostile… ▸* search *target* ▸ **RoundTenRing** ▸ drag from (105.15, 100) towards the firing point | A ten-ring face 25 m down-range, facing him. | ✅ |
| 38.6 | 🖥 | nothing selected ▸ *Scenario ▸ **Training course*** ▸ tick *Training course* | This scenario is a course. | ✅ (the only spawn area and evaluation are picked for you) — **CE-6647** |
| 38.7 | 🖥 | Kind **rehearsal** · *Role name* `Trainee` · *Person* **TraineeBody** | A trainee in the role "Trainee" — *A check-in can run this course.* | ✅ |
| 38.8 | 🖥 | *Rules* ▸ *+ Add ▸ **End the exercise when ...*** ▸ *Add condition ▸ it is after ...* ▸ 18 s ▸ Apply | The course ends by itself. | ✅ (**CE-6650**: it first read *before 0:00*; fixed) |
| 38.9 | 🖥 | Ctrl+S | — | ✅ (**CE-6648**: a save used to drop the training block) |
| 38.10 | 🎬 | the trainee (the answer key's hands): check in at desk-01 with rifle R-V01 ▸ view the sight ▸ single shot ▸ five rounds, one aimed a metre off | He checks in and appears on the firing point with his rifle. | ✅ (key) |
| 38.11 | 🎬 | the debrief | Five rounds recorded: four on the face with their rings, one miss. | ✅ (key) |

## 2. What the walk found

| id | P | what | state |
|---|---|---|---|
| **CE-6647** | P1 | no editor surface set up a course: the training block, the start / evaluation keys and the role's person | ✅ FIXED — the Scenario tab's *Training course* section (training §51, [mockup](../../designs/training/mockups/training-course-editor.svg)) |
| **CE-6648** | P1 | saving a training scenario dropped its training block | ✅ FIXED, rail red-proved |
| **CE-6649** | P1 | in the threaded editor the Scenario tab's Parameters edits were silently lost | ✅ FIXED, rails |
| **CE-6650** | P2 | *Add condition ▸ it is after ...* added *before 0:00* | ✅ FIXED, rail red-proved |
| P3 | — | the Person list has no filter · *+ Add* search does not reach *More…* · the evaluation's fields are free text · a course no training plan names is judged but not kept | in CE-6592 |

✅ **The 18 s count from the course's own load** (R: a trainee's load is his Start). What T39 saw as CE-6655 was the VERIFY run's clock, not the course: fixed (Scenario Regression §24).

⚠ **Not kept:** a check-in on a course that no training plan names is a free exercise — judged and shown, no attempt stored. Adding it to a plan is T39's
(the web app's Plans page).

## 3. The answer key

`scenarios/tutorials/tut-38-rifle-range` — the scene above; `checks.json` follows `mk-basic-check`'s trainee steps (check-in, view, MODE, aim, TRIGGER).
✅ **11 of 11 pass:** five rounds, each its own record, no sixth · four with a zone and score · the miss with no zone and the face as closest · at 18 s the station
shows the debrief · a verdict · five rounds, four hits, their points · the score and group indicators. Live (the station flow), so no golden.
