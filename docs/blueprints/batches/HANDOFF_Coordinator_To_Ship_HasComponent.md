<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: the whole handoff
stale-below: nothing
related-designs:
  - ../../DESIGN_Parallel_Simulation.md — ⭐ §18.2d the ruling and the rule; §18.2 / §18.2a the last-tick copy and who declares
  - DECISIONS_Drone.md — §1 the measurement (the three throws, the call chains), DECIDED
-->
# HANDOFF coordinator → ship — make `HasComponent` on another entity answer from the same world as `GetComponentRO` (CE-13176)

**Dispatched at `7813a4ddbc` + the commit that adds this file** (coordinator). Your scope is FROZEN at that sha; later documents are FYI (R-106). **Merge first:**
`coordinator`, `behaviors`, `backend`, `drone` — and merge again before your final commit (the drone lane is re-running the civilian demos).

🔒 User, `2026-12-23`: *"has component simply must not return something else than what get component is accessing. This is an obvious error. So we simply must fix the has component no matter what it means anywhere, because it's wrong as it is"* · *"yes, give it to ship"* (R-4435).

| # | item | done when |
|---|---|---|
| 0 | ⭐ **baseline FIRST, on the base sha**: the survey (`HROT_READ_CHECK=2`) over the whole scenario set, the ten civilian demos under the three checks, `stepped-hash.py --threads 1,4,8` on the set below, the Fdp.Core / Fdp.Toolkits / behaviour suites with the parallel checks on — so no pre-existing red is blamed on the fix | the baseline recorded in your STATUS |
| 1 | **the fix** — `HasComponent<T>` (unmanaged AND managed) on another entity in a parallel phase follows `GetComponentRO`'s routing exactly (§18.2d table); measure `IsAlive(other)` and a query over other entities in a phase, fix the same way if they read the live world | ① the Fdp.Core rails, one per routing case, red-proved, 0 B in a steady frame |
| 2 | **the survey after** — every NEW undeclared existence check found declared in `BrainReads` (or fixed, if it is a bug), each listed | ② |
| 3 | **the original symptom** — the ten civilian demos under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1` | ③ no throw |
| 4 | **determinism** — `scripts/stepped-hash.py --threads 1,4,8` on the civilian demos, a city battle, `pc-defend-house`, a drone scenario, `bus-firefight-moving`, `gb-duel` | ④ the same world at every count |
| 5 | **the suites** — Fdp.Core, Fdp.Toolkits and the behaviour tests with the parallel checks on | ⑤ no new red against item 0 |
| 6 | **the scenario regression** — background (T3), plus a cluster sample | ⑥ a realism red is a defect; a timing row moved by a tick is judged by realism (R-3130) |

⚠ This is ENGINE code (`Fdp.Core`), backend's — you own it for this work (backend is busy); say the cross-lane edit in the commit. ⛔ Not an opt-in
API: the existing call becomes consistent. **Report**: the gate contract (CLAUDE.md rule 8), item 0's baseline next to every result, the ids you
allocated; fold the as-built into §18.2d.
