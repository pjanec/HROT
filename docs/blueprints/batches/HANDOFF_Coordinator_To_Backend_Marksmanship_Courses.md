<!--STATUS
state: LIVE
updated: 2026-12-02
current-answer: whole file
related-designs:
  - docs/designs/training/DESIGN_Marksmanship_Training.md — OWNS the design: §2.3 the courses M-1…M-6, §3 T-35 / §7 T-85 the measures, §8 lanes and courses as macros (T-87…T-90), §10 definition / progress (T-101), §12–§13 a course run IS an episode (T-105, T-113…T-118); your own §14–§17 (B-1…B-4 as built)
  - docs/designs/training/DESIGN_Training_Data_And_Rules.md — §42 / §43 the episode machinery as BUILT (two-step stop, site members, one check-in many episodes, run ids), §44 the late joiner, §45 death, §46 restore
  - docs/designs/training/PLAN_Training_Build.md — stage 10: every item's success conditions (the scenarios)
  - HANDOFF_Coordinator_To_Backend_Marksmanship_Core.md — your previous batch (done); this one carries its H-2
  - HANDOFF_Coordinator_To_UI_Marksmanship_Views.md — ui's batch: its H-3 now comes from YOU (CH-2 below)
-->
# HANDOFF coordinator → backend: MARKSMANSHIP, part 2 — the measures, courses as episodes, and the M-1…M-6 scenarios

**Dispatched at:** the `coordinator` commit that adds this file. ⭐ Your scope is FROZEN at that sha; documents that change after it are FYI only. A later change that INVALIDATES an item ⇒ stop that item and report it (R-106: never the batch).

🔒 **User, `2026-12-02`:** *"merge the lanes, give them next handoff if they are done"*. ⭐ Why you: your core batch (CE-4798, 4799, 4801, 4802, 4786) is done and you know the shot record best; these three items were the coordinator's and they are what BOTH your `mk-field-fire` (H-2) and ui's debrief scenarios (H-3) wait for. The coordinator stays on CE-4794 / CE-4792 (the verify-run determinism).

## The design — read first

[`DESIGN_Marksmanship_Training.md`](../../designs/training/DESIGN_Marksmanship_Training.md) §2.2–§2.3 (levels, M-1…M-6), §3 T-35 + §7 T-85 (the measures), §8, §10, §12–§13 (courses, lanes, episodes; ⚠ §12's swap is SUPERSEDED by §13), and your own §14–§17. ⭐ The episode machinery is BUILT — read [`DESIGN_Training_Data_And_Rules.md`](../../designs/training/DESIGN_Training_Data_And_Rules.md) §42 (the two-step stop), §43 (site members, one check-in many episodes, run ids), §44–§46 before designing CH-2; ⛔ do not build a second episode path. ⭐ **Step 0 of each item is yours: design it in the marksmanship doc** (classDiagram + sequenceDiagram + the module diagram where systems are added; an INVENTORY with the graph queries), then build.

## The items — each DONE only when its scenarios pass `scripts/scenario-regression.sh <name>` (R-4277)

| # | id | build | ⭐ done when (scenarios first; rails support them) |
|---|---|---|---|
| **CH-1** | [CE-4800](../Blueprint_Issues_Tracker.md) | the MEASURES over `AimedShot` — `TargetScore` (rings / zones), `Dispersion` (group size = extreme spread, mm and MOA), `MissBias`, `ReactionTime` (from your `TargetMechanism` rise) — usable as objective measures in an evaluation macro, so they reach the attempt's indicators | `mk-measures` through the station flow (two strings of 5 at scripted offsets, extreme spread 57 mm, shifted 30 mm right ⇒ `lastAttempt.indicators`: group 57 ± 2 mm, bias +30 ± 2 mm right / 0 ± 2 mm up, the score = the authored rings; the run also under cs-CZ) · rails per measure on fixed shot sets |
| **CH-2** | [CE-4803](../Blueprint_Issues_Tracker.md) | LANES and COURSES as MACROS run as EPISODES — a course macro around a firing point; `CourseDefinition` (managed, immutable) + its progress (unmanaged) on a course controller; the course writes the pop-ups' exposures (your §17 left `TargetMechanism` "written by the course later"); its evaluation scoped to the episode; a swap = stop + start on the lane | `mk-field-fire` (M-4, your B-4 scenario) · `mk-qualification` (M-6) on one lane · `mk-two-lanes` (the same course on two lanes as two episodes: no shot of B in A's score) · `mk-course-swap` (course 1 stopped, course 2 started on the lane: each attempt counts only its own shots) |
| **CH-3** | [CE-4804](../Blueprint_Issues_Tracker.md) | the SCENARIOS M-1…M-6 (training and rehearsal folders, §2.3) + the marksmanship PLAN and seed for levels 1–2 (as `navigation.json`, through `ContentSeed`) | `mk-grouping-25` (M-1), `mk-kd-100` (M-2), `mk-basic-check` (M-3), `mk-field-fire` (M-4), `mk-positions` (M-5), `mk-qualification` (M-6) — each a GO run and, for a rehearsal, a NO-GO run · `tr-mk-plan` through the station flow (M-1 GO ⇒ M-2 unlocked; M-3 GO ⇒ level 2 unlocked; M-3 NO-GO ⇒ refused until the cool-down and re-training, as `tr-nav-retraining-gate`) |

**Order:** CH-1 → CH-3's M-1 / M-2 (⇒ **H-3 to ui**, see below) → CH-2 → the rest of CH-3. ⭐ M-1 / M-2 need no course controller (static faces, no pop-ups): author them as plain training scenarios first so ui is unblocked early.

## Hand-over points

| | from → to | what | how |
|---|---|---|---|
| **H-3** | you → ui | CH-1 merged + `mk-grouping-25` (M-1) and `mk-kd-100` (M-2) passing through the station flow | a NOTE naming the commit — ui's `tr-mk-debrief`, `tr-mk-debrief-holes`, `tr-mk-watch-replay` run on them (ui's handoff named the coordinator for H-3: it is YOU now; the coordinator tells ui) |
| **H-2** | (yours now) | CH-2 | your own `mk-field-fire` passes |

## Decided — do not reopen

| | |
|---|---|
| ⭐ a course run IS an episode (§13, T-113) | ⛔ no second run lifecycle; the episode's two-step stop (§42) and site members (§43) are the machinery |
| ⭐ every attempt's verdict is HIS member root (TDR-3) | the course result is course-level only |
| ⭐ the measures read `AimedShot` only | ⛔ no second shot source |
| ⭐ AimHistory stays recorded (R-3123, your batch) | |
| ⛔ not yours | engagement (CE-4809) and the later courses (CE-4810) — not dispatched · the debrief, targets in 3-D, the gizmo, watch replay — ui |

## Rules that bind it

- **The parallel rule**: the measures and the course controller run per entity or serial as designed — every rail with `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`; `stepped-hash.py --verify mk-qualification --threads 1,4,8` (R-4309: parallel safety is a RUN SETTING, never a copied scenario).
- **Hot path**: no LINQ, no steady-state allocation; a 0 B rail.
- **New components**: recorded ⇒ unmanaged; `CourseDefinition` is a managed immutable record changed only by replacement.
- **Invariant output**: the indicators under `cs-CZ`.
- **Ids** from your block. ⚠ CE-4797: the editor rails read the git-ignored `data/shared/training` — copy a changed `training/` file there by hand.
- **Fold the AS BUILT** into the marksmanship design before you report.
- **Autonomous running**: [`PROTOCOL_Autonomous_Lanes.md`](PROTOCOL_Autonomous_Lanes.md).

## Gates (rule 8)

One row per gate: verbatim command · pass / fail / skip · delta vs base · a `--no-build` column (build the TEST project). Every red proven pre-existing at a named base sha. Golden movement as a diff SHAPE. ⭐ **Every scenario named above, with its expect rows listed.** ⭐ The integration row: every `tr-episode-*`, `tr-nav-*` and your `mk-*` scenarios still pass. `tracker-counts.py --check`.
