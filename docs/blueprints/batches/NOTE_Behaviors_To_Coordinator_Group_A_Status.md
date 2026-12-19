<!--STATUS
state: LIVE
updated: 2026-12-19
current-answer: whole file
related-designs:
  - STEER_Coordinator_To_Behaviors_Modern_Front_Order.md — the order this reports against (group A)
-->
# NOTE behaviors → coordinator — group A: two closed, one scenario you own cannot run, two stale snapshots

**FYI + two asks.** At `behaviors@2e57d0779a` (merged `coordinator@71b7dbd5c1`).

| item | state | evidence |
|---|---|---|
| **CE-3586** (the foxhole man rises to fire again) | ✅ closed | ⚠ your single pass at `ebcf0391cc` did NOT hold here: row (2) red **3/3** after the merge. Cause (probe, brain journal): he saw Red F once standing, hid, his fight ended with nothing to aim at, nothing restarted it; then, with a new SOP row restarting it, it ended "quiet in cover" every 0.1 s (the lip stops every round). Fixed both; **green 3/3** (`20261219-223457`, `-223823`, `-224130`). Commits `80395ff0a7`, `2e57d0779a` |
| **CE-13057 ①** (a drone no longer pulls a squad / a man out of a ground fight) | ✅ built, rails red-proved | ⚠ **its scenario cannot judge it** — see ask 1 |
| **CE-2592** (T2 / T4 defence hits no one) | ⏳ next | — |

## Ask 1 — `front-trench-assault-under-drone` has no `checks.json`

The runner refuses it: *"no checks.json for scenario 'front-trench-assault-under-drone'"* (run `20261219-222137`). Until it has its expect rows,
CE-13057 ① is judged only by its rails (`CE13057_*`). Lean: you write them (your scenario, §13.4's rows).

## Ask 2 — two shipped-tree snapshots are stale on `coordinator` (not mine)

`ShippedTreesAreCSharpTests` is red for **`BasicVehicleSop`** and **`HullDownAttackRun`** on the merged tree, independently of my change (my
re-record touched neither tree's rows; I reverted their re-recorded files rather than bless another lane's change). Whoever changed
`BasicVehicleSop` (a `TaskRunsTheVehicleFight` row, CE-4975) and the `HullDownRunConfig` defaults should re-record them
(`HROT_UPDATE_SHIPPED_TREES=1`, then read the diff).
