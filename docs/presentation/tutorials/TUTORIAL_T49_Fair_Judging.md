<!--STATUS
state: LIVE
updated: 2026-12-27 (the death-and-respawn case added, CE-3898; first walk 2026-12-26 — ui; PLAN_Tutorials R39, CE-13219)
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
✅ `tr-episode-death-continue` passes 6/6 since CE-3898: **the death-and-respawn case is taught** (49.9–49.11).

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
| 49.9 | 🖥 | *View ▸ Windows ▸ Scenario ▸ Rules* ▸ the evaluation ▸ *Settings*: **On death** (empty = the death ends the attempt; `continue` = he respawns in it) | What a death does, per course. | ✅ (read only) |
| 49.10 | 🎬 | (key) a second planned course `test/tr-episode-continue-course` on Lane1; DEV-002's man is killed in it | He dies. The attempt stays open. | ✅ (key) |
| 49.11 | 🎬 | (key) he respawns (the default 10 s); the course stops | One attempt, two lives. The last life counts: GO. | ✅ (key) |

⚠ **The course must be an episode.** On a scenario's own evaluation a death ends the attempt whatever *On death* says (training design §45, L-6).

## 2. What the walk found

| id | P | what | state |
|---|---|---|---|
| **CE-3552** | — | death and respawn over two lives was red (the model) | ✅ fixed by CE-3898 (backend) |
| **CE-6677** | P3 | the scenario's respawn delay (`GameplaySettings`) has no editor field; the key uses the default 10 s | open |
| P3 | — | *Shape ▸ Training site* is offered on an area spawn too, but a man spawned there is not associated with the site (only a point, or a cabin's vehicle start) | CE-6592 |

## 3. The answer key

`scenarios/tutorials/tut-49-fair-judging` — the scene above. ✅ 20 of 20 pass, live, no golden. The death case is in the same key (the same lane and trainee DEV-002, a second
planned course after the first stops), so one key shows all three cases. Its rows: the attempt held open across the death, nothing recorded at the death, his respawned man still his,
one attempt over two lives, the last life's verdict GO with step 2 not observed.
