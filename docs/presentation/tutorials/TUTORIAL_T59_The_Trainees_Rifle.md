<!--STATUS
state: LIVE
updated: 2026-12-27 (first walk — ui; PLAN_Tutorials R49, CE-13229)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (batch 7, R49) and its outline; this file is T59's takes
  - ../../designs/training/DESIGN_Marksmanship_Training.md — OWNS wind, the replica rifle and its stoppages
  - TUTORIAL_T38_The_Rifle_Range.md — OWNS setting up a course from scratch
-->
# Tutorial T59 — The trainee's rifle

Walked through the editor UI only (`POST /ui/input`), with one exception stated in §2. ⭐ What it teaches: wind drifts the round; an instructor gives a stoppage the
trainee clears by charging; a stoppage comes by itself only when a chance is set; the replica's magazine drives the man's weapon.

✅ **Models at the start:** `mk-wind` · `wm-instructor-stoppage` · `wm-natural-seeded` · `tr-device-magazine` — 4 of 4 pass.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 59.1 | 🖥 | *New Scenario…* ▸ **basic-desert** ▸ `tutorials/tut-59-the-trainees-rifle` | A flat range. | ✅ |
| 59.2 | 🖥 | *Add Entity ▸ Neutral… ▸* **RoundTenRing** 300 m east; *Rotate* west; name `Face 300 m` | A ten-ring face, facing the shooter. | ✅ |
| 59.3 | 🖥 | *Scenario ▸ + Add wind level*: 10 m, from **0**, **5** m/s | A crosswind. | ✅ |
| 59.4 | 🖥 | *Map Graphics…* ▸ **Deploy Role**, **Area** `Lane1`, **Spawn Area** `Start` (*This point, one man*, *Training site* Lane1) | The lane and the shooter's spot. | ✅ |
| 59.5 | 🖥 | *Rules* ▸ **MemberEvaluation** (Title, Library, Members, At) · **End the exercise when …** after 15:00 | What judges him; the range closes. | ✅ (see §2) |
| 59.6 | 🖥 | *Training course* ▸ tick · Role `Trainee` · Person **TraineeBody** · Starts at `Start` · Scored by the evaluation ▸ Ctrl+S | A course. | ✅ |
| 59.7 | 🎬 | the trainee (key): check in with R-V01 ▸ SINGLE ▸ aim at the centre ▸ TRIGGER | The wind carries the round right of the aim. | ✅ (key) |
| 59.8 | 🎬 | the instructor gives a stoppage ▸ TRIGGER (refused) ▸ CHARGE ▸ TRIGGER | Charge to clear it. | ✅ (key) |
| 59.9 | 🎬 | MAG out ▸ TRIGGER (refused) ▸ MAG in | No magazine, no shot; the man reloads. | ✅ (key) |

⚠ *Natural* stoppages (a chance set at check-in) stay with their model `wm-natural-seeded`; the key asserts that none comes without a chance.

## 2. What the walk found

| id | P | what | state |
|---|---|---|---|
| **CE-6668** | P2 | a rule saved before its required field was filled (MemberEvaluation without *Library*) makes the **saved** scenario refuse to open: Ctrl+S takes it, the next load says *behaviour problem — the load is refused* | 📋 OPEN, lean in the row |

⚠ **The exception:** to get past CE-6668 the two half-built rules were removed from the saved file by hand, then authored again in the editor (59.5).

## 3. The answer key

`scenarios/tutorials/tut-59-the-trainees-rifle` — the range above; `checks.json` joins the four models' steps into one check-in. ✅ **18 of 18 pass** (24 s): the
face struck, drifted 200–379 mm (the 5 m/s is at 10 m; near the ground it is slower) · no natural stoppage · the instructor's stoppage refuses the trigger and
CHARGE clears it · magazine out refuses, magazine in reloads his weapon. Live, so no golden.
