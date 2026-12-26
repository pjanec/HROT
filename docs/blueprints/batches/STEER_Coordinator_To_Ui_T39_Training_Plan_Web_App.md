<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: whole file
related-designs:
  - ../../designs/training/DESIGN_Training_Data_And_Rules.md — §50 plans maintained in the web app (CE-3567, BUILT: API by backend, pages by ui) · §49 the way in (File › Training management…, demo trainees, CE-3566) · §37 the web app
  - HANDOFF_Coordinator_To_Ui_Tutorials_Batch_5.md — the batch this item belongs to (its T39 row is WITHDRAWN AND REPLACED by this steer)
-->
# STEER coordinator → ui: T39 becomes the training-plan OPERATIONS tutorial, in the web app

Written at `d9ad61f45d`. 🔒 User, `2026-12-26`: *"Do we have tutorial for training plan operations"* → (none: T39 as dispatched teaches only the plan's RULES
inside a scenario) → *"yes re-dispatch T39 as the web app tutorial"*. ⭐ A separate steer (rule 1c), not an edit, because your branch already holds the
batch-5 dispatch (`d9ad61f45d`, merged at `7afd55c962`). ⛔ This is not a correction of your work — nothing of T39 was started.

**Unchanged:** T38 The rifle range · T40 The fire-control course · T41 Faults and the instructor — exactly as in the handoff, same order (T39 stays second).

## T39 — Training plan operations (CE-13209, reserve R29)

| | |
|---|---|
| **teaches** | maintaining and running a training plan in the **training web app**, entered from the editor's `File › Training management…` (§49): an admin drafts a plan, runs its check, fixes the error it names, **publishes** it (the version rises); the plan is **assigned** to a demo trainee; the instructor **releases** a step; the trainee's offer shows it; a **GO** unlocks the next step; a **NO-GO** brings the cool-down and the owed retraining; a plan is **retired** |
| **rests on** | §50 (CE-3567: list · draft · one check · publish · retire · the installed copy · assignment) · §49 (the way in, the demo trainees) · §20 (unlock, gate, recommender) |
| **model scenarios** | `tr-plan-publish` (14 rows — the publish / release flow through the API) · `tr-mk-plan-unlock` · `tr-mk-plan-retraining` |
| **answer key** | `tut-39-training-plan-operations` — ⭐ **yours to design as step 1**: the model scenarios judge the flow through the API, not the PAGES. Prove the walk as far as the grammar reaches (the API calls the pages make, the store's state after each step); a page step it cannot judge ⇒ say so in the tutorial and the report, and propose the grammar extension (R-4277: never a verdict read by an agent) |
| **first** | ⚠ verify the §50 pages exist and work end to end (the tracker row CE-3567 still shows only the API built; the design says both halves are). A missing or broken page is the item — file it from your block and build it (R-18000 / R-4436) — not a reason to skip the tutorial |
| **done** | PLAN_Tutorials §1 ①–⑥ as in the handoff; takes in `docs/presentation/tutorials/` (the web app's pages may be shown as a measured render, never committed as a screenshot) |
