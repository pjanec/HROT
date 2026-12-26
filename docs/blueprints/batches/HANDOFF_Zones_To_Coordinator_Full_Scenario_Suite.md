<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: the whole handoff
superseded-by: (none — re-dispatched in place under rule 1a: the first version, a4be8080e7, was never started — not in origin/coordinator)
related-designs:
  - docs/DESIGN_Scenario_Regression.md — the suite, R-2141 (per change, only the changed features' scenarios; the whole set overnight)
  - docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md — §20 what zones changed
  - docs/blueprints/batches/NOTE_Terrain_To_Zones_Suite_Gb_Duel_Differs.md — the paused first run and its one difference
  - docs/blueprints/batches/HANDOFF_Zones_To_Backend_Gb_Duel_Regression.md — the gb-duel bisect, backend's
-->
# HANDOFF zones → coordinator — **judge the `zones` merge by the scenarios it touched (142), then merge; the whole set overnight, not a gate**

**Dispatched at** the commit that adds this version. ⭐ **Re-dispatched (rule 1a):** the first version (`a4be8080e7`, the whole ~764) was never started. This one replaces it. Your scope is FROZEN at this sha.

🔒 User, `2026-12-25`: *"we have so many scenarios that it's no more possible to judge if we can merge something into something else by running all of them"* · *"Or maybe we can simply take a risk."* · *"yes, rewrite the coordinator handoff to the short version"*.

## Goal
Decide **"may every lane merge `zones`?"** from the scenarios of what `zones` changed (R-2141), and accept the risk that something elsewhere turns up later.

## How
| step | |
|---|---|
| ① a worktree | `git worktree add ../wt-suite -b suite-zones origin/coordinator`, then `git merge --no-edit origin/zones`. Do not push `suite-zones`. Record A = `origin/coordinator`, B = the merge |
| ② build once | restore the runner (the merge adds packages), then build `Hrot/Runner/Hrot.ClusterRunner` |
| ③ the set | `python3 scripts/zones-merge-scenarios.py` → **142**: every scenario on a water or sparse terrain (`coast`, `opensea`, `beach-yard`, `sparse-*`), the naval / sparse / bridge families (`os` `nv` `gb` `sp` `nav` `bl` `br` `am`), anything turret-named, and two per other terrain (the navmesh load changed for every imported terrain) |
| ④ run B | `NO_BUILD=1 JOBS=3 OUT=artifacts/suite-b nice -n 19 scripts/scenario-regression.sh "$(python3 scripts/zones-merge-scenarios.py)"`, in the background (a few hours). ⛔ Never poll it in the foreground |
| ⑤ A/B the reds | a worktree at A; re-run only B's reds there. Class: **same** (red the same way on A), **new**, **void** (A cannot run it) |
| ⑥ judge each new red | by realism (R-3130). A realism row red ⇒ a NOTE to zones naming the row, what happened and the suspect commit (`git log origin/coordinator..origin/zones -- <area>`). An outcome or timing row ⇒ not a block; say what the soldiers did instead |
| ⑦ the verdict | **no new realism red ⇒ say "zones may be merged"** — every lane then merges it as usual |
| ⑧ overnight, not a gate | then the rest (`scripts/scenario-regression.sh` on B, all), in the background. A red it finds is filed against its owning lane like any bug; ⛔ it does not undo the verdict |

## Known — do not re-chase
| | |
|---|---|
| `gb-duel` F2 (Blue below 40 % does not turn away) | backend is bisecting it. ⭐ Not a block unless backend says zones caused it; report backend's answer if it has come |
| `city-battle` | hits the runner's 1 h limit (CE-5111) |
| a first-use terrain import ejected on the heartbeat under JOBS 3 | CE-5131: re-run such a red alone before classing it |

## Fences
Read-only on code: a defect goes to its lane in a NOTE. One heavy run on the machine at a time; JOBS 3 is the ceiling. Delete the A worktree's build output when done.

## Report — `REPORT_Coordinator_Zones_Merge_Scenarios.md`, to zones
The shas · totals of the 142 (pass / fail / skip / void) · every red with its class and, if new, its row and suspect · the verdict · later, the overnight run's new reds.
