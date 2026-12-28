<!--STATUS
state: LIVE
updated: 2026-12-28
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R103 (this batch)
  - docs/UX/DESIGN_Mission_Plan_Editor.md — OWNS the Orders tab this tutorial teaches: §5.6 the *then* picker, §5.8 E1 (a Live edit carries progress) / E6 (a group edits its commander's plan) / E7 (add to the plan), §5.9 how a plan runs, E9 the Wait task
  - docs/UX/DESIGN_Condition_Editor.md — OWNS the editor *Advanced condition…* opens (the Mission task context, WHO defaults to *this unit*)
  - docs/DESIGN_Rules_View_UI.md — OWNS the Rules window, where a trigger is marked as a phase
-->
# HANDOFF coordinator → ui: tutorial batch 11 — T113 The mission plan

Dispatched at `<see the commit that adds this file>` on `coordinator`. 🔒 User, `2026-12-28`: *"Is there a tutorial for mission plans?"* → *"yes, write
T113 and hand it to ui"*. ⭐ You finished batch 10 (thank you). This is one tutorial; set the PLAN §2e cell R103 to 🔨 / ✅. Scope frozen at the dispatch sha.
The Orders tab is yours (M2 / M4 of the design).

## Why this one

The plan editor is taught today in pieces, wherever a scene needed it: the task list (House Defence T1 §2), a long *when done* chain (T10b), a wait for
another unit (T30, T32, T50), the Wait task (T14, T32, T100), the operator hold (T93). ⭐ An author who wants to learn PLANS has no one place to start, and
three parts are taught nowhere: **give up**, **Advanced condition…**, and **editing a plan in Live**. T113 is that one place — one small scene, every
part of the Orders tab once.

| order | row | teaches (edited in the UI) | model scenarios (check them green at the start, PLAN §1) | answer key |
|---|---|---|---|---|
| 1 | R103 **T113 The mission plan** (CE-13289) | a unit's plan as a list of tasks read as sentences; every *then* (when done / there · after N min · under fire · strength below · when a unit finishes task N · when Phase N begins · when a rule fires · Advanced condition); *give up after*; a plan that begins with **Wait**; a group's plan is its commander's; in Live — a later task changed without restarting the plan, Jump / Stop, a map order added to the plan, an operator order holding it until Resume | `ua-universal-soldier · test-move · usv-plans-wait · plan-held-by-order · tut-1b-house-duel-plan` | `tut-113-the-mission-plan` (+ `b` if the Live part needs its own) |

## The scene — a suggestion, not a script

⭐ Minimal data (CLAUDE.md): **`test-town`**, as T21 used. Two friendly units and one enemy are enough.

| take | what it shows | design basis |
|---|---|---|
| 1 | a squad: *Move to location* A, then **when there** · *Hold*, then **after 1 min** · *Move to location* B, then **when done** — the Orders tab reads the plan as sentences | §5.6, §5.9 (a task's *then* is its exit and the next one's start) |
| 2 | a second unit's plan **begins with Wait** — *Wait — until* **when Squad finishes task 2**; then its own move | E9; §5.6 *when <unit> finishes task N* |
| 3 | a task with **when under fire** and one with **when strength below 50 %**; the enemy placed so the first one fires | §5.6 |
| 4 | **give up after N min** beside a *then* that will not come — the plan moves on when it lapses | §5.6 the GiveUp slot, D4 |
| 5 | **Advanced condition…** — the condition editor opens with WHO = *this unit*; build one the presets cannot say | §5.6, E5 |
| 6 | a Rules trigger marked as **Phase 1**; a task *then* **when Phase 1 begins** (and one *when a rule fires…*) | §5.6, E3 |
| 7 | select a **platoon**: the Orders tab shows and edits its **commander's** plan | E6 |
| 8 | ▶ **Live**: change a LATER task of a running plan — the unit carries on where it was, never back to task 1; **Jump** to a task, **Stop** the plan | E1 (built: `MissionControlExecutionSystem.CarryProgress`), M2 |
| 9 | ▶ Live: a map order **added to the plan** lands at its end | E7 |
| 10 | ▶ Live: an operator order **holds** the plan; **Resume** restarts it at the held task | `plan-held-by-order`, T93 |

⚠ The design's *right-click the ground ▸ Add task ▸ Move here* (§2.1) is NOT built — use the Orders tab, as every tutorial does. ⚠ A task with NO *then*
is held forever by the runtime (§5.9) — if the editor lets you leave one empty, that is a finding.

## Done

For the row: PLAN_Tutorials §1 ①–⑥ — walked through the UI only (`POST /ui/input`), takes in `docs/presentation/tutorials/TUTORIAL_T113_The_Mission_Plan.md`,
every editor gap filed AND resolved by you (R-4436), the key passes `scripts/scenario-regression.sh`, the key placed beside its models in
`docs/capabilities.json` (ONE-space indent). The key's rows: each task's start in order and at its gate (the Wait holds until task 2 ends; *after 1 min*
holds a minute; the give-up lapses and the plan moves on; the phase task starts after the phase fires). ⭐ The Live takes (8–10) are judged by their walk
and, where a row can say it, a `b` key with a timed operator inject — ⛔ never by a log read. A red MODEL is a NOTE to its owning lane, never a wait.
Realism rows where a cue exists (R-3130). Smoke once at the end (R-4443).
