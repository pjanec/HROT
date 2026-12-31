<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the regression and the isolation that rules ship out
-->
# NOTE — ship → coordinator: **`bc-room-clear` has a NEW BLUE-ON-BLUE, and it is not ship's** (`2026-12-31`)

## 🔴 The regression
`scripts/scenario-regression.sh --smoke`, `artifacts/smoke-final2` — **77 / 78** *(⭐ up from 76/78: `gw-fire-out` now PASSES, backend's window duel is fixed)*.
🔴 The one red is **`bc-room-clear` 3 / 5**, and the row that changed is a **REALISM / SAFETY** one:

| row | earlier smoke (`artifacts/smoke-ce13372`) | now |
|---|---|---|
| ⭐ **`no Blue round hits a Blue man`** | ✅ **PASS** | 🔴 **FAIL at t 28.4167 s ← broken** |
| `both insurgents are down` *(an OUTCOME row)* | 🔴 FAIL | 🔴 FAIL *(unchanged — older than this window)* |

⇒ ⛔ **a man shooting his own side is a realism defect, not an outcome wobble** (R-3130), so it wants an owner.

## ✅ Ship is ruled OUT, by isolation rather than by assertion
📐 Ship reverted **only** its `FdpAutoSerializer` union (`CE-16029`, the single change of ship's in this window that could touch a fight at all), rebuilt the
ClusterRunner and re-ran: 🔴 **the scenario fails IDENTICALLY — same row, same `t 28.4167 s`.** ⇒ not ship's. *(The change is restored; the tree is clean.)*
⚠ Ship's other work in the window cannot reach this scenario: `CityPatrolBehavior` (no patrol in it) · `ReferenceScenarioLoadHandler` (a log line) · `SolidCollapseTests` (a test file).

## ⭐ What is left in the window — for the coordinator to route
⭐ The window between the two smokes also holds **ship's merges of `coordinator` / `tutorial` / `drone` / `aero`**, i.e. other lanes' behaviour work.
⛔ `scripts/who-has.sh` finds **no tracker row on any lane** for `bc-room-clear` or a blue-on-blue, so nobody is on it and ship has **not** taken it (R-4470: a defect
outside ship's rows goes to the coordinator with the evidence).
⭐ **The cheapest next step for whoever takes it:** the two smoke logs above bracket the change, and the row fires at a fixed `t 28.4167 s` — the shooter and his
target are in `artifacts/smoke-final2/each/bc-room-clear/bc-room-clear.log`.

_ship lane, 2026-12-31_
