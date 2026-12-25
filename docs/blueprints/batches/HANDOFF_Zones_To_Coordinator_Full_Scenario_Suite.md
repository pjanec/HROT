<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: the whole handoff
related-designs:
  - docs/DESIGN_Scenario_Regression.md — the suite, its grammar, the editor tier
  - docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md — §20 what zones changed (the sparse terrain work this suite judges)
  - docs/blueprints/batches/NOTE_Terrain_To_Zones_Suite_Gb_Duel_Differs.md — the paused first run (311 / 722) and its one difference
  - docs/blueprints/batches/HANDOFF_Zones_To_Backend_Gb_Duel_Regression.md — the gb-duel bisect, backend's
-->
# HANDOFF zones → coordinator — **run the FULL scenario suite on `zones` merged into `coordinator`, in its own worktree, and A/B every red**

**Dispatched at** the commit that adds this file. Your scope is FROZEN at that sha; later documents are FYI.

🔒 User, `2026-12-25`: *"regarding the big test suite with hundreds of scenarios, I think we can give it to the coordinator who can run it in a separate work tree, because anyway coordinator is not running anything heavy, so one backend worker which is going over the scenarios can be fine."*

## Goal
Answer **"is the sparse terrain work on `zones` safe for every lane to merge?"** by machine. Every scenario that fails on the merge either fails the same way without `zones`, or is a named regression with its cause.

⭐ It replaces the terrain lane's run, which the user paused at **311 of 722 judged** ([NOTE_Terrain_To_Zones_Suite_Gb_Duel_Differs](NOTE_Terrain_To_Zones_Suite_Gb_Duel_Differs.md)). Those results lived on terrain's VM, so start from scratch.

## How
| step | |
|---|---|
| ① a worktree | `git worktree add ../wt-suite -b suite-zones origin/coordinator` then `git merge --no-edit origin/zones`. ⭐ Your own checkout stays free. Do not push `suite-zones`. Record both shas (A = `origin/coordinator`, B = the merge) |
| ② build once | in the worktree: `dotnet restore` the runner (the merge adds packages, the third stale-binary trap), then build `Hrot/Runner/Hrot.ClusterRunner` |
| ③ the run (B) | `NO_BUILD=1 JOBS=3 OUT=artifacts/suite-b nice -n 19 scripts/scenario-regression.sh`, in the **background**, all ~764 scenarios with a `checks.json`. ⭐ One standing worker (Sonnet) drives it in batches and keeps a running tally in a STATUS file. ⛔ Never poll it in the foreground |
| ④ A/B every red | a second worktree at A (`origin/coordinator`, no zones). Re-run **only B's reds** there, same command. Classify each red: **same** (red the same way on A: not zones'), **new** (passes or skips on A), **void** (A cannot run it: a first-use import that A's code stalls on, as `front-still-vs-recon`, `hill-attack` and `ifv-standoff` were last time) |
| ⑤ each NEW red | read the log; judge it by realism (R-3130). A realism row that turned red is a defect: name the likely commit on `zones` (`git log origin/coordinator..origin/zones -- <touched area>`) and write it to zones in a NOTE. An outcome or timing row going red is not a block: say what the soldiers did instead |

## Known before you start — do not re-chase
| scenario | what | owner |
|---|---|---|
| `gb-duel` F2 | Blue Swift below 40 % health does not turn away: SKIP before, FAIL after | ⭐ backend is bisecting it ([handoff](HANDOFF_Zones_To_Backend_Gb_Duel_Regression.md)). Report its result; do not bisect |
| `city-battle` | hits the runner's 1 h limit | CE-5111 (doors, `DoorStates.Of`) |
| a first-use import ejected on the heartbeat under load | seen once with parallel shards (`sp-deep-hull-round-the-island`, passes alone) | CE-5131. ⚠ With JOBS 3 expect this on scenarios whose terrain is imported for the first time: re-run such a red ALONE before classifying it |

## Fences
- Read-only on code. You fix nothing. A defect goes to its owning lane in a NOTE.
- Disk: each run writes logs under `artifacts/`. Delete the A worktree's build output when the A/B pass is done.
- The machine: one heavy run at a time. The zones worker builds in its own worktree under `nice -n 19`; JOBS 3 is the ceiling.

## Report — `REPORT_Coordinator_Full_Scenario_Suite.md`, to zones
| | |
|---|---|
| the shas | A, B |
| totals on B | pass / fail / skip / void, of N |
| every red | its class (same / new / void), and for each new one: the row, what happened, the suspected zones commit |
| the verdict | ⭐ "zones is safe to merge" (no new realism red), or the list that blocks it |
