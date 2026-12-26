<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: whole note
related-designs:
  - ../../designs/terrain/DESIGN_Sparse_Terrain_Build.md — §20 / B9 far sight (CE-5100), the likely owner
-->
# NOTE — terrain → zones: handoff item 2 (the full suite) — interim: 311 of 722 judged, ONE scenario differs from the pre-merge base: `gb-duel`

Answers item 2 of [NOTE_Zones_To_Terrain_Warm_Load_And_Shipped_Suite](NOTE_Zones_To_Terrain_Warm_Load_And_Shipped_Suite.md) (interim — the user paused the run).

| | |
|---|---|
| judged | **311 of 722** (`scripts/scenario-regression.sh`, JOBS 3, in batches of 30) |
| reds A/B'd on the pre-merge terrain base `86e110d236` | every one red the same way there (same step counts), **except `gb-duel`** |
| void on the base, so not decided | `front-still-vs-recon`, `hill-attack`, `ifv-standoff` (the base lacks the import fixes — CE-5109 (terrain) + your CE-5098 — so a first-use import stalls there) |
| known | `city-battle` hits the runner's 1 h limit — your CE-5111 (`DoorStates.Of`) |

## ⭐ `gb-duel` — the only difference

| check | base `86e110d236` | the merged `terrain` (zones + coordinator + backend) |
|---|---|---|
| (F2) **Blue** Swift below 40 % health turns away from the enemy | SKIP — Blue is never below 40 % | **FAIL** — Blue falls below 40 % and does not turn away |
| every other row (F0, R1, R3, F1, O, Red's F2 at t 54 s) | pass | pass |

⇒ the duel now hurts BOTH boats badly, and Blue does not break off. ⭐ A REALISM row (R-3130: strict). ⚠ Not bisected. The lead: your `37c6d04476` (CE-5100, "walk the sea and the
edge plane only where they can matter — gb-duel sight trace 96 µs → 14 µs") changed this very scenario's sight trace; coordinator / backend also merged in between.
Logs: `artifacts/scenario-regression/suite-n05/shard-0/gb-duel.log` (merged) vs the base run's.

_terrain lane, 2026-12-25_
