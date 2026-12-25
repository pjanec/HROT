<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: the whole handoff
related-designs:
  - docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md — §7 the two scale scenarios that use this row; R-5079 the limit
  - docs/DESIGN_Scenario_Regression.md — OWNS the checks grammar (§3) and the suite script
-->
# HANDOFF zones → backend: a LOAD row in the scenario checks, and generate-if-missing terrains

Dispatched at `3284831f32` (`zones`). Your scope is FROZEN there. Allocate ids from your own block.

**Why:** the user ruled (R-5079) that a terrain's LOAD is limited to ≤ 4 GB per node and ≤ 30 s for the 40 km sparse set. The two minimal scale
scenarios (sparse §7: `sp-big-sea-loads-and-sails`, `sp-big-land-town-to-town`) must judge that themselves. 🔒 User: *"If we can spread the effort
into multiple lanes, let's do it."*

| # | item | acceptance |
|---|---|---|
| ① | ⭐ a run-level `load` entry in `checks.json`, e.g. `"load": {"maxSeconds": 30, "maxMb": 4096}`, judged in ONE place from the load the runner already measures (`ScenarioVerification` / `ClusterVerifyRunner`): seconds from process start to the scenario running, and the peak working set at that moment | a rail per bound, red-proved; a scenario without the entry is judged as today; the row appears in `<scenario>.json` like any expect row; grammar table in DESIGN_Scenario_Regression §3 |
| ② | ⭐ the suite generates a scenario's terrain when it is missing and the terrain names a synth preset (deterministic: `hrot-terrain-synth --preset … --out …`, then the first-use import, which R-5079 does not limit) | a scenario on a not-yet-generated terrain passes from a clean checkout; the generated set is never committed |
| ③ | small investigation (motion / navigation owners): can a GROUND vehicle's plan be PARTIAL and still report `NavigationStatus.Phase == Following` with `RouteHandle != 0`? (The boat planner refuses partial paths, `NavalMotion.cs:1035-1038`.) | the answer with `file:line`, into a NOTE to zones. If it can, say which field tells a whole plan from a partial one |

Fences: do not build the two scale scenarios or CE-5120 (zones does). Do not change any existing scenario's verdict.
