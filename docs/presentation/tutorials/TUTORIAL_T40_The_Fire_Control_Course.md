<!--STATUS
state: LIVE
updated: 2026-12-26 (first walk — ui; PLAN_Tutorials R30, CE-13210)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (batch 5, R30) and its outline; this file is T40's takes
  - ../../designs/training/DESIGN_Fire_Control_Training.md — OWNS the cabin, the console, the courses and libraries (§12)
  - ../../designs/training/DESIGN_Training_Data_And_Rules.md — OWNS the training block, the site and the episode (§47, §51)
  - TUTORIAL_T39_Training_Plan_Operations.md — OWNS how a plan step runs a course on a host
-->
# Tutorial T40 — The fire-control course

Walked through the editor UI only (`POST /ui/input`), editor on `ui`, on **basic-desert**. ⛔ No scenario file is edited (the header's description excepted) and no authoring route is used.
⭐ What it teaches: how an author sets up a gunner's course on a lane, and what the crew's procedure and fire are judged on.

✅ **Models at the start** (PLAN §1): `fc-course-smoke-l1` · `fc-procedure-record` pass.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 40.1 | 🖥 | *New scenario…* ▸ **basic-desert** ▸ `tutorials` ▸ `tut-40-fire-control-course` ▸ Create | A range with room ahead. | ✅ |
| 40.2 | 🖥 | *Add Entity ▸ Map Graphics… ▸ **Area*** ▸ draw around (80, 40) ▸ Enter; *Unit ▸ Name* `Lane1` | The lane. | ✅ |
| 40.3 | 🖥 | *Map Graphics… ▸ **Spawn Area*** ▸ draw on the lane; *Name* `Start`; *Shape ▸ **Training site** ▸ Lane1* | Where the crew starts, and which lane. | ✅ (**CE-6657**: no field existed; added) |
| 40.4 | 🖥 | *Map Graphics… ▸ **Deploy Role*** ▸ place | Who the trainee will be. | ✅ |
| 40.5 | 🖥 | *Rules* ▸ *+ Add ▸ More… ▸ **MemberEvaluation*** ▸ Title `Trainee evaluation`, Library `macros/evaluation/firecontrol-basic`, Members `trainees`, At `self` ▸ Apply | What judges him: procedure, hits, time. | ✅ |
| 40.6 | 🖥 | *+ Add ▸ **End the exercise when ...*** ▸ *it is after* 1:00 ▸ Apply | The course ends by itself. | ✅ (counted from the course's own load; CE-6655 was the key's clock, fixed) |
| 40.7 | 🖥 | *Scenario ▸ **Training course*** ▸ tick · Area **firecontrol** · Role name `Trainee` · Person **TraineeBody** ▸ Ctrl+S | A fire-control course. | ✅ |
| 40.8 | 🎬 | the crew (the key's hands): DEV-001 Driver and DEV-002 Gunner check in at cabin-fc; the course *fc-c1-procedure* starts on Lane1 | One truck, 200 m ahead. | ✅ (**CE-6658**: no attempt was recorded; fixed) |
| 40.9 | 🎬 | POWER ▸ ARM during the self-test (refused) ▸ MODE ×2 (auto) ▸ ARM ▸ FIRE | The order matters. | ✅ (key) |
| 40.10 | 🎬 | lay on the truck ▸ a 1.5 s burst | Lay, then fire. | ✅ (key) |

⚠ **Starting the course** (40.8) is the key's `episode` row here; in the product it is a training-plan step of kind *Course (episode)* whose host is this scenario (T39). That path was not walked for T40.
⚠ **The debrief screen** was not walked or judged; the attempt's indicators are.

## 2. What the walk found

| id | P | what | state |
|---|---|---|---|
| **CE-6657** | P1 | no editor surface gave a spawn point its training site (lane) | ✅ FIXED — *Shape ▸ Training site*, rail red-proved |
| **CE-6658** | P1 | a course run at the cabin on an author's scenario recorded no attempt | ✅ FIXED, the key's rows red without it |
| P3 | — | Add dialog tiles reorder · *Delete* needs the map's menu · a new rule files under the selected one | in CE-6592 |

## 3. The answer key

`scenarios/tutorials/tut-40-fire-control-course` — the scene above; `checks.json` checks the two in as `fc-procedure-record` does, starts `courses/fc-c1-procedure` at `@Lane1`, and presses the console.
✅ **12 of 12 pass:** POWER starts the self-test · the early ARM is refused · the second arms · `Procedure order` below 1 and at least 1/3 · the course starts on the lane · the truck has its engagement row · the gun is on target · the burst hits · hits per enemy 1 · the gunner's stored attempt keeps the procedure error. Live, so no golden.
