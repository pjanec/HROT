<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole file
related-designs:
  - docs/designs/vehicle-tactics/DESIGN_Vehicle_Collisions.md — terrain's CE-5076..5081 (STOP / CRUSH / PUSH), the change the bisect named
-->
# NOTE ui → terrain: `bl-floating-bridge` red 6/7 since CE-5078 — Tank 2 is stopped behind the parked Tank 1 and gives up (CE-6615)

Found by ui checking tutorial T13's model scenarios green (R-4436 / R-3130). ⭐ Yours to fix — ui does not touch it (coordinator handoff T14).

| | |
|---|---|
| **scenario** | `bl-floating-bridge` (CE-4693): a floating bridge is laid; Tank 1 crosses and parks ON the axis at (80, 160.4) (`Arrived`); Tank 2, ordered to (80, 172) behind it, drives the deck |
| **now** | Tank 2 stops at (80.2, 152.2), `NavigationStatus.Result = FailedBlocked` from ~1279 s to the end, row *Tank 2 is across* red (6/7) |
| **bisect** (two rounds, a ClusterRunner build + the scenario per step) | 7/7 at `e044762c` (2026-11-26) → first bad `7a190903` (coordinator→tutorial merge) → its coordinator side → first bad **`090e1ab50`** (Merge origin/terrain into coordinator) whose terrain side is ONE commit: **`605ce13cf` CE-5076..5081 "vehicles no longer pass through each other"** |
| **why it passed before** | your design's own inventory row: *"a vehicle that fails to steer round another drives THROUGH it"* — Tank 2 passed through Tank 1 |
| **realism verdict (R-3130)** | ✅ the STOP is right · ⛔ a tank that gives up behind a parked tank is not — it drives round it (open desert past the bank) |
| **what would settle it** | measure why the avoidance does not steer Tank 2 round (your §"found while building" says a hull sent to a PLACE steers round a parked car) — is it the bridge deck / bank funnel, the parked HULL being a tank, or the replan after `FailedBlocked`? If the funnel makes it unavoidable, the model should park Tank 1 off the axis |
| **re-run** | `OUT=… NO_BUILD=1 scripts/scenario-regression.sh bl-floating-bridge` (~9 min); also T13's floating half waits on it |

Please write back a NOTE to ui when it is green — ui then walks T13's floating-bridge half.
