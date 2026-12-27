<!--STATUS
state: LIVE
updated: 2026-12-26 (first walk — ui; PLAN_Tutorials R39, CE-13219)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (batch 6, R39)
  - ../../designs/training/DESIGN_Training_Data_And_Rules.md — OWNS episodes, attempts, late join and check-out (§43–§46) and plans (§49–§50)
-->
# Tutorial T49 — Fair judging

Walked through the editor UI only. No scenario file edited but the header description.
What it teaches: a lane course judges each trainee on his own attempt.
✅ Models at the start (PLAN §1): `tr-episode-late-join` · `tr-episode-checkout-mid` · `tr-episode-verdict-per-trainee` pass.
⚠ `tr-episode-death-continue` is RED (CE-3552, open before this batch): **the death-and-respawn case is not taught** until it is green.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 49.1 | 🖥 | *Open scenario…* ▸ the T46 course | The course we built. | ✅ |
| 49.2 | 🖥 | *Map Graphics… ▸ Area* beside the start ▸ Enter; rename **Lane1** | The lane. | ✅ |
| 49.3 | 🖥 | select the start ▸ *Shape* ▸ **Training site ▸ Lane1**, *Spawn at ▸ This point* | A man spawned here belongs to the lane. | ✅ |
| 49.4 | 🖥 | *Rules* ▸ the evaluation ▸ *Settings* ▸ Library `macros/test/tr-flow-eval` ▸ Apply | The lane's judge. | ✅ |
| 49.5 | 🖥 | *File ▸ Save Scenario As…* ▸ `tut-49-fair-judging` | Saved beside the other tutorials. | ✅ |
| 49.6 | 🎬 | the instructor's plan (the key's calls: create, check, publish, assign) and the course `test/tr-episode-late-course` at `@Lane1` | An attempt is kept for a planned course. | ✅ (key) |
| 49.7 | 🎬 | DEV-001 checks in, then checks out mid-course | Aborted: he left. The course goes on. | ✅ (key) |
| 49.8 | 🎬 | DEV-002 checks in late on the freed point; the course stops | Step 1 not observed. His own verdict: GO. | ✅ (key) |

## 2. What the walk found

| id | P | what | state |
|---|---|---|---|
| **CE-3552** | — | death and respawn over two lives is red (the model) | ⏳ drone ([note](../../blueprints/batches/NOTE_Ui_To_Drone_T49_Death_Case_Waits_On_CE_3552.md)) |
| P3 | — | *Shape ▸ Training site* is offered on an area spawn too, but a man spawned there is not associated with the site (only a point, or a cabin's vehicle start) | CE-6592 |

## 3. The answer key

`scenarios/tutorials/tut-49-fair-judging` — the scene above. ✅ 14 of 14 pass, live, no golden.
