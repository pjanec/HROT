<!--STATUS
state: LIVE
updated: 2026-12-28 (first walk - ui; PLAN_Tutorials R100, CE-13286)
current-answer: §1 the takes · §2 what the walk found · §3 the answer keys
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (batch 10, R100)
  - ../../designs/training/DESIGN_Trainee_Training_And_Assessment.md — OWNS the courses, plans and station screens
  - TUTORIAL_T109_The_Trainees_Station.md — the station's recommendation, proficiency and giving up
-->
# Tutorial T110 — Land navigation training

Walked through the editor UI only (`POST /ui/input`), terrain **test-town**. No scenario file edited but the header description.
✅ Models at the start (PLAN §1): `tr-nav-go` · `tr-nav-forbidden-area` · `tr-nav-give-up` · `tr-nav-guided` pass.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 110.1 | 🖥 | *New scenario…* ▸ **test-town** ▸ `tutorials/tut-110-land-navigation-training` | A small town. | ✅ |
| 110.2 | 🖥 | *Add Entity ▸ Map Graphics… ▸* **Spawn Area** at (200, 300) ▸ *Name* `Start` ▸ *Shape ▸ Spawn at* **This point, one man** | Where he sets off. | ✅ |
| 110.3 | 🖥 | *Map Graphics… ▸* **Deploy Role** | Who walks. | ✅ |
| 110.4 | 🖥 | *Rules ▸ + Add ▸ More… ▸* **MemberEvaluation**: `macros/evaluation/navigation-level2`, `trainees`, `self` ▸ Apply | Five checkpoints in order, one area to keep out of. | ✅ |
| 110.5 | 🖥 | *+ Add ▸* **End the exercise when …** ▸ *it is after* 1200 ▸ Apply | A limit. | ✅ |
| 110.6 | 🖥 | *Scenario ▸ Training course*: **navigation** · Level 2 · 1200 s · Role `Trainee` · **TraineeBody** ▸ *Save* | A course. | ✅ |
| 110.7 | 🎬 | DEV-001 checks in (the key's hands) and walks checkpoints 1 → 5 | In order. | ✅ (key) |
| 110.8 | 🎬 | the debrief: **GO** | Done. | ✅ (key) |
| 110.9 | 🎬 | the same, cutting through the forbidden area | Every checkpoint, but **NO-GO**. | ✅ (key b) |
| 110.10 | 🖥 | the station (T109): *N-1* starred as recommended; a give-up is recorded Aborted; the area card shows proficiency | What to train next. | ✅ (T109) |

## 2. What the walk found

No new editor gap. ⚠ A check-in into a course that is no step of any plan is a free exercise: the verdict is shown, no attempt is kept (by design, `TrainingFlow`), so the key judges the verdict.

## 3. The answer keys

| key | what | result |
|---|---|---|
| `scenarios/tutorials/tut-110-land-navigation-training` | the five checkpoints in order: GO, the forbidden area clean | ✅ 5 of 5 |
| `scenarios/tutorials/tut-110b-the-forbidden-area` | the same through the forbidden area: every checkpoint, NO-GO | ✅ 5 of 5 |

Live, no golden.
