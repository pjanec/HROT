<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: §Items
related-designs:
  - ../../DESIGN_Scenario_Regression.md — §23 (smoke), §23.5b (where these reds came from)
  - ../../designs/training/DESIGN_Marksmanship_Training.md — K-3 (CE-13207)
  - NOTE_Coordinator_To_Backend_Smoke_Reds.md — the FYI this handoff replaces
  - STATUS_Coordinator_Smoke.md — the smoke log
-->
# HANDOFF coordinator → backend: the sight, orders and shot-record reds smoke found

🔒 User, `2026-12-26`: *"backend, behaviors, drone lanes are idle they might solve some reds"*.

Dispatched at `3c7cc4e8aa` (coordinator). ⭐ Your scope is FROZEN at `3c7cc4e8aa`; documents that change after it are FYI only — a later one that invalidates an item ⇒ STOP that item and report it.

⭐ **Start:** merge `origin/coordinator` (it carries `docs/smoke.json`, `scripts/regression-select.py`, the R-4443 `scenario-regression.sh` tiers), push an empty `chore: started` commit, then work the items in order. Per item: **R-3130** — a realism row is strict; an outcome / timing row that is wrong ⇒ look at what the soldiers do and reword it if they are realistic (say so in the scenario's design). **R-106** — a blocked item stops itself, never the batch.

**Origin:** smoke v0 (DESIGN_Scenario_Regression §23.5b, `5eb60eb8e7`). Every red below fails the SAME row at `517d14d769` (12-24 17:19, the oldest commit in a cloud clone) unless marked — so it is older than the clone and **cannot be bisected from one**: diagnose it, do not bisect. The smoke list now pins a PASSING scenario for each feature, so these reds are watched only by you.

## Gates (CLAUDE.md gate contract, rows 1–9)

| row | what |
|---|---|
| each item | `scripts/scenario-regression.sh <its scenarios>` — all PASS, or a reworded row argued in the report |
| the rails | the touched feature's OWN suite (T-1), each new rail red-proved |
| behaviour code | the parallel checks (`HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`, `HROT_WORLD_GUARD=1`) on the new rails |
| ⭐ row 9 | `scripts/scenario-regression.sh --smoke` ONCE before the hand-back: pass / total, VOID, wall time (76/76 in 47 min at `5eb60eb8e7`) |
| ids | from YOUR block; `tracker-counts.py --check`; CAPABILITIES ✅ marks corrected for what stays red |

When an item is green, say so in the report — the coordinator decides whether that scenario goes back into the smoke list.

## Items

| # | scenarios (score at `5eb60eb8e7`) | the failing row(s) | measured so far |
|---|---|---|---|
| **K-1** | `front-log-cover` 1/2 (CE-13046) · `front-still-vs-recon` 1/3 · `tt-nav-los` 1/2 | the CONTROL *standing, Blue Log is seen by Red North in the first second* · *(F1) the moving man is acquired quickly (~2 s at 500 m)* · *(F3) the sniper in the open IS acquired* · *the Bradley arrives within 5 m of its point* | two of three fail on being ACQUIRED quickly ⇒ suspect one acquisition-time change, not three defects; `sp-hull-down`, `sp-radar-horizon`, `gw-fire-out` PASS. ⚠ `tt-nav-los` fails on ARRIVAL — check it is the same cause before folding it in |
| **K-2** | `ua-universal-soldier` 0/4 (CE-3094) | unseen approach (hit at 38 s) · the mission never reaches its second leg · his rounds never reach a hostile · no hostile hurt | everything fails ⇒ look at the first leg first |
| **K-3** 🔴 — [CE-13207](../Blueprint_Issues_Tracker.md) (yours for this batch) | `mk-engage-record` 10/12 | *a miss that names the man (closest)* · *all three rounds carry a figureRange* | the third round (the miss *beside*, 6.55 s) gets NO record: `CombatReport.cs:138` finds no `AimedShot` for its bullet. ⛔ Not the run length: a probe with `runFor` 20 fails the same rows. Suspect where the miss record lives once the round is gone (`AimedShotSystem.Close`). `mk-shot-record` 30/30 PASS |

⭐ Owning designs to read first: `docs/designs/modern-front/DESIGN_Trench_Fighting.md` (K-1, the log), the Sensing design (`DESIGN_Thermal_And_Acoustic_Sensing.md`) for acquisition, `docs/designs/training/DESIGN_Marksmanship_Training.md` §22 / §24 (K-3).

