<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: §Items
related-designs:
  - ../../DESIGN_Scenario_Regression.md — §23 (smoke), §23.5b (where these reds came from)
  - ../../designs/modern-front/DESIGN_Trench_Fighting.md — B-5 (CE-13206)
  - ../../designs/aggregate-units/DESIGN_X2_Order_Reresolution.md — B-4
  - NOTE_Coordinator_To_Behaviors_Smoke_Reds.md — the FYI this handoff replaces
  - STATUS_Coordinator_Smoke.md — the smoke log
-->
# HANDOFF coordinator → behaviors: the behaviour reds smoke found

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
| **B-1** ⛔ realism | `uf-alone-under-fire` 6/7 · `df-lone-soldier-reflex` 6/7 · `rf-pinned-in-open` 3/4 | *pinned by steady fire he stays down* · *Inert never moves west* · *the Gunman fires at Pinned* | `uf`: the near miss drops `Runner` prone at 3.25 s; `UnderFireMove.Phase == Moving` at **6 s** while both hostiles fire until 15 s. The golden at 5 s barely differs (position within 0.5 m) ⇒ a short episode between snapshots. The out-of-perception-grid warnings in that log are rounds, NOT the actors |
| **B-2** ⛔ realism | `pe-steps-round-corner` 2/3 | *no listener ever holds a SPOT for him* — `Blue Squad Ear 1` holds one at 10.25 s | `pe-wall-and-door`, `ld-sentry-surprise` PASS ⇒ the corner case only; CE-3322 (sound round corners) is the owning row |
| **B-3** | `ua-civ-routine-alarm` 7/8 | *(3) once the firing stops, both near civilians calm* never | `df-civilian-ordered`, `ua-civ-shelter` PASS |
| **B-4** | `agg-split-keeps-order` 5/6 · `agg-squad-holds-house` 20/24 | *its 10 men are in its roster (the handover assigned them)* · *a post entry for each of the 10 live slots* · *its slot table is whole* · *the stable key uuid5* · *every man at the house at 20 s* | ⇒ one roster / slot-table defect in two scenarios (X2, R-8353…8355; `DESIGN_X2_Order_Reresolution.md` §8). `agg-recorded` PASS |
| **B-5** ⛔ realism — [CE-13206](../Blueprint_Issues_Tracker.md) (yours for this batch) | `front-trench-occupy` 3/4 · `front-trench-assault-under-drone` 5/6 · `front-trench-exit` 3/4 | *once the enemy fires, no defender is upright in an enemy's sight for 5 s* (both) · *it leaves together: no man in a fighting position 20 s after* | `front-line-terrain-short` 13/13 (a man in a bay IS recognised). ⚠ these are slow (662–789 s wall): one run each, in the background |

⭐ Owning designs to read first: `docs/OVERVIEW_Behaviour_Building_Blocks.md` (under fire, stance), `DESIGN_Thermal_And_Acoustic_Sensing.md` (B-2), `docs/designs/aggregate-units/DESIGN_X2_Order_Reresolution.md` (B-4), `docs/designs/modern-front/DESIGN_Trench_Fighting.md` (B-5).

