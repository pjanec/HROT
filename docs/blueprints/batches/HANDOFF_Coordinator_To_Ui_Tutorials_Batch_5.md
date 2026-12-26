<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: whole file
known-conflict: T39's row is WITHDRAWN AND REPLACED by STEER_Coordinator_To_Ui_T39_Training_Plan_Web_App.md (2026-12-26) — read the steer for T39; the other rows are unchanged
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R28–R35 (batch 5)
  - docs/CAPABILITY_CATALOGUE.md — where these rows came from (features no tutorial teaches yet)
-->
# HANDOFF coordinator → ui: tutorial batch 5

Dispatched at `d6a38c72f0` on `coordinator`. Scope frozen at the dispatch sha. 🔒 User, `2026-12-26`: *"Check the ui and tutorial lane thay migt need new work"* — the reserve
was used up through R27 and your batch 4 is done. ⭐ **How these rows were chosen:** the capability catalogue (`docs/capabilities.json`, 77 features) against
every tutorial document: **14 features have no tutorial anywhere**; this batch covers all 14, split by theme (the training side — courses, scoring, plans, faults — is the station UI you own). Start these yourself, in order, after
anything already in your queue.

| order | row | teaches (edited in the UI) | model scenarios (check them green at the start, PLAN §1) | answer key |
|---|---|---|---|---|
| 1 | R28 **T38 The rifle range** (CE-13208) | a marksmanship course set up in the editor: the lane, the targets, a trainee checks in, fires, every round is scored on the figure | `mk-basic-check · mk-shot-record · dv-rifle-crosshair` | `tut-38-rifle-range` |
| 2 | R29 ⛔ **WITHDRAWN AND REPLACED** `2026-12-26` by [STEER](STEER_Coordinator_To_Ui_T39_Training_Plan_Web_App.md) — ~~T39 The training plan~~ (CE-13209) | a training plan: passing one course unlocks the next, a no-go sends the trainee to retraining, the episode is evaluated | `tr-mk-plan-unlock · tr-mk-plan-retraining · tr-episode-course` | `tut-39-training-plan` |
| 3 | R30 **T40 The fire-control course** (CE-13210) | a gunner's fire-control course: the console, the procedure recorded and judged | `fc-course-smoke-l1 · fc-procedure-record` | `tut-40-fire-control-course` |
| 4 | R31 **T41 Faults and the instructor** (CE-13211) | the instructor injects faults into a trainee's devices (input, video) and repairs them — set up and triggered in the UI | `mf-input-fault · mf-device-video-loss · mf-instructor-repair` | `tut-41-faults-and-the-instructor` |

⭐ **Done**, for each: PLAN_Tutorials §1 ①–⑥ — walked through the UI only, takes in `docs/presentation/tutorials/`, every editor gap filed AND resolved by
you (R-18000 / R-4436), the key passes `scripts/scenario-regression.sh <key>`. A red MODEL is a NOTE to its owning lane, never a wait. Realism rows (R-3130).
⭐ **R-4443** (new): run only your own keys while walking; `scripts/scenario-regression.sh --smoke` ONCE before you report the batch (your gate row 9).
⚠ Known red to avoid as a model: `mk-engage-record` (CE-13207, a missed round has no record — backend's K-3).
