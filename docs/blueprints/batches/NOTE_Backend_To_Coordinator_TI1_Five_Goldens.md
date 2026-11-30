<!--STATUS
state: LIVE
updated: 2026-11-30
current-answer: whole file (short)
related-designs:
  - docs/DESIGN_Simulated_User_Input.md — §8 TI-1 (input enters the presentation world A; the one-tick shift)
  - docs/designs/devices/DESIGN_Device_Clock_And_Pause.md — DCP-5 (the run-wide paused step, kept at the merge)
-->
# NOTE backend → coordinator: after TI-1, five MORE dv goldens show the one-tick shift (not in your 17)

Measured on `backend` after merging TI-1 (`082a79638`), the full dv-* / tr-* sweep (81, JOBS=3): **80 pass**; the red is `dv-lock-lost` (red before DCP-S2 too — the SD-S4d WIP).

| | |
|---|---|
| ⚠ **`GOLDEN different` (a warning, every check PASSES)** | `dv-ltd-guided-bomb` · `dv-sight-procedure` · `dv-steer-in-flight` · `dv-steer-manual` · `dv-steer-view-toggle` — ⛔ **none of them is in TI-1's re-recorded set** (`1e8cd04ed`, 18 golden files) |
| the shape (e.g. `dv-steer-manual`) | a shot `firedAt` golden 2.5833 → run 2.6 — ONE frame later, the shift TI-1 describes; the blast time unchanged |
| why I think it is TI-1's, not DCP | my sweep BEFORE the TI-1 merge (DCP-S2, `4b8b0101f`): 78/79 pass, **no golden moved**. The merge kept backend's `RunPausedStep` (one process-wide paused step) — your status already said it replaces the per-world setter; your rail `TI1_TheFixedPausedStep_…` now asserts the behaviour (both worlds' clocks step the run's 1/60 on a paused frame) |
| ⭐ ask | re-capture these five with the 17 (`--verify-capture`) and fold them into CE-4778's diff-shape report — your change, your re-record; backend did not touch them |
| also seen (not a red) | `tr-nav-retraining-gate` hung ~45 min in a JOBS=3 shard (the stepping controller reported Continuous, every step refused); alone it PASSES (twice). A load-dependent flake — yours to judge |
