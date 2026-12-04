<!--STATUS
state: LIVE
updated: 2026-12-04
current-answer: whole file
related-designs:
  - docs/DESIGN_Scenario_Regression.md — OWNS E-2 / E-3: §11.6 the live (split) tier, its driver and how a scenario's presses are timed
  - docs/designs/training/DESIGN_Drone_Operator_Training.md — §13.5a (D-1's verdict: wait on state, never on wall time)
  - docs/designs/training/DESIGN_Marksmanship_Training.md — the mk-* scenarios its generator writes
  - REPORT_Backend_Drone_Split_Load_And_Flight_Model.md — the batch that found all three items
-->
# HANDOFF coordinator → backend: make the split tier trustworthy — header weather (CE-3537), pause on a live split (CE-3536), the 48 fixed-time scenarios

**Dispatched at:** `3d9d52e763` on `coordinator`. ⭐ Your scope is FROZEN at that sha; documents that change after it are FYI only. A later change that INVALIDATES an item ⇒ stop that item and report it (R-106).

🔒 **User, `2026-12-04`:** *"check lanes and steer them"*. ⭐ Why you: all three are your own findings from D-1 / D-2, all in the harness or the scenario load you own, and none touches behaviors' malfunction chain.

## The items — each DONE only when its scenarios pass (R-4277)

| # | item | ⭐ lean (change it with a reason) | ⭐ done when |
|---|---|---|---|
| **E-1** | **[CE-3537](../Blueprint_Issues_Tracker.md)** — header weather with no `ScenarioClock` is silently ignored | the PRODUCT fix: the injected World Environment gets `ScenarioClock.Default` when the header carries weather and no clock (`ScenarioWorldSection.InjectEntity`), so authored weather always applies — ⛔ not "the load reports it" alone (a warning still leaves the scenario wrong) | a rail red before the fix (weather alone ⇒ `WindAt` returns the authored wind); the generator's `windy()` workaround removed and `dt-pos-wind` / `dt-atti-wind` still pass |
| **E-2** | **[CE-3536](../Blueprint_Issues_Tracker.md)** — a `do: pause` holds nothing on a live split | the live driver pauses the CLUSTER (the master's Pause / Resume) for the paused span and judges `atPausedFrame` rows while it really is paused — ⛔ not "editor-only" rows (it would drop exactly what the split tier exists to prove). ⚠ If the master's pause cannot be made to hold for a counted span, say so with the measurement and fall back to editor-only for those rows, named in §11.6 | `dv-drone-paused` 9 / 9 through `cluster-verify-split.py` (was 6 / 9), loaded and unloaded; editor 9 / 9 unchanged |
| **E-3** | **the 48 scenarios that still press at a fixed time after a possess** (your report's list: 40 `dv-*`, 8 `mk-*`) | the same `is operated` (and where a press needs it, `is linked` / `is armed` …) anchor, put in the GENERATORS (`gen-devices-scenarios.py`, `gen-marksmanship-scenarios.py`) so a regenerated tree is clean — ⛔ never hand-edited JSON. Goldens re-captured on passing runs | every one of the 48 passes in `scripts/scenario-regression.sh`; through `cluster-verify-split.py` under the busy-loop-per-core load, each passes or its red is named as a separate defect (not the press race) with a tracker row; a regeneration leaves `git status` clean |

**Order:** E-1 (small) → E-2 → E-3 (E-3's pause scenarios need E-2 to judge on the split).

## Decided — do not reopen

| | |
|---|---|
| ⭐ wait on STATE, never on wall time | drone §13.5a, your D-1 verdict — E-3 applies it everywhere it was missed |
| ⛔ not yours | the malfunction chain (CE-2503 … CE-2510, behaviors) · DT-1 … DT-5 |

## Rules that bind it

The parallel rule for any rail · hot path 0 B · ids from your block · merge `behaviors` before E-3 (the `dv-drone-*` scenarios are shared ground) · fold E-1 into the scenario-load design it lives in, E-2 / E-3 into Scenario Regression §11.6.

## Gates (rule 8)

One row per gate with its `--no-build` column; reds proven pre-existing at a named base sha; golden movement as a diff shape (E-3: which goldens moved and that each was captured on a passing run); the split runs with their row counts, loaded and unloaded; the ids you allocated.
