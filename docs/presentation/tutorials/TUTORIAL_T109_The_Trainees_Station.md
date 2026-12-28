<!--STATUS
state: LIVE
updated: 2026-12-28 (first walk - ui; PLAN_Tutorials R99, CE-13285)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (batch 10, R99)
  - ../../designs/training/DESIGN_Trainee_Training_And_Assessment.md — OWNS the station screens (§19a)
-->
# Tutorial T109 — The trainee's station

Walked through the station's own screens (`POST /ui/input`), as a trainee. No authoring: the key's scenario is empty (test-town) — the station loads its own step.
✅ Models at the start (PLAN §1): `tr-station-screens` · `tr-station-episode-step` · `tr-mk-watch-replay` pass. ⛔ `tr-start-self-training` hangs (CE-6686,
[NOTE](../../blueprints/batches/NOTE_Ui_To_Backend_Tr_Start_Self_Training_Hangs.md)): its close-and-reopen part is left out.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 109.1 | 🖥 | Start screen ▸ **Self-training…** ▸ military id `DEV-001`, PIN `000000` ▸ *Log in* (no replica ticked: navigation needs no weapon) | His station. | ✅ |
| 109.2 | 🖥 | *Checkpoint navigation* ▸ **Train** | What he may train, what is locked and why. | ✅ (CE-6683) |
| 109.3 | 🖥 | **N-1** ▸ **Open briefing** | What he will be judged on. | ✅ |
| 109.4 | 🎬 | **Start** | He stands at the start point. | ✅ (CE-6684) |
| 109.5 | 🎬 | **Esc** (the station says *Esc — give up the run*) | He gives up. | ✅ (CE-6685) |
| 109.6 | 🖥 | the debrief: verdict, proficiency change, what next ▸ **Watch replay** | The run again. | ✅ |
| 109.7 | 🖥 | **Back to the debrief** ▸ **Done** | The step list: N-1, 2 attempts. | ✅ |
| 109.8 | 🖥 | the log-out icon | The next trainee. | ✅ |

⚠ A course step run as an episode (one attempt saved at debrief close) and *Seek to this shot* are covered by the models `tr-station-episode-step` and `tr-mk-watch-replay`; the walk did not repeat them.

## 2. What the walk found

| id | P | what | state |
|---|---|---|---|
| **CE-6683** | P2 | long step titles and lock reasons drew over each other | ✅ FIXED |
| **CE-6684** | P1 | a refused Start hid the station behind the Start screen | ✅ FIXED |
| **CE-6685** | P1 | Esc was the only way out of a run and it was judged as a death | ✅ FIXED |
| **CE-6686** | P2 | `tr-start-self-training` hangs in Idle | open, NOTE to backend |
| P3 | — | the briefing names indicators by id (*cp-reached*, *course-time*) · its picture is a placeholder (known, §19a.1b) | — |

## 3. The answer key

`scenarios/tutorials/tut-109-the-trainees-station` — an empty test-town scenario; `checks.json` clicks the station screens by their item ids (windowed),
gives up with the flow's verb (the Esc is the model rail `Flow_Scenario_ReleaseIsGiveUp`), watches the replay, closes and logs out. Live, no golden.
