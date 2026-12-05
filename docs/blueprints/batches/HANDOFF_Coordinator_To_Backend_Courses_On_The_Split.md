<!--STATUS
state: LIVE
updated: 2026-12-04
current-answer: whole file
related-designs:
  - docs/designs/training/DESIGN_Marksmanship_Training.md — OWNS it: §19 CH-2 (courses as macros run as episodes), §25 (records on the brain; BR-6′ the authored-schedule correction this repeats)
  - docs/DESIGN_Scenario_Regression.md — §11.6 the multi-process tier (`scripts/cluster-verify-split.py`) that judges it
  - docs/DESIGN_Parallel_Simulation.md — N-13 (windows read the live world only where it does not tick) — the precedent for CE-5050
-->
# HANDOFF coordinator → backend: COURSES ON THE SPLIT (CE-3526) + the debug-API read race (CE-5050)

**Dispatched at:** `a4c87b0f3d` on `coordinator`. ⭐ Your scope is FROZEN at that sha; documents that change after it are FYI only. A later change that INVALIDATES an item ⇒ stop that item and report it (R-106).

🔒 **User, `2026-12-04`:** asked *"what is left from marksmanship"*, then *"Yes"* to: CE-3526 + CE-5050 to backend. ⭐ Why you: you built §25 and found both defects with the split runs; this is BR-6′'s shape a second time.

⭐ Every marksmanship item CE-4798…CE-4809 passes in the editor. What blocks marksmanship on a cluster is these two. ⛔ CE-3527 (the parent evaluation reads 0) is NOT yours any more — the coordinator takes it with CE-4795 (it lives in the objective close rules, `ObjectiveHost.Enter` / `ObjectiveRules.OnClose`, which CE-4788 just changed).

## The items — each DONE only when its scenarios pass (R-4277)

| # | build | ⭐ done when |
|---|---|---|
| **C-1** [CE-3526](../Blueprint_Issues_Tracker.md) | **a course runs on a CGF + SimHost split.** The authored `CourseDefinition` (174, managed, immutable) is made on the brain (the course controller, `CourseDefinitionTranslator`); `CourseSystem` runs on the muscle (`CombatModule.cs:50`) and needs it with a `CourseProgress` (175). ⭐ Lean — BR-6′'s shape: the authored definition travels brain → muscle ONCE (keyed, TransientLocal KeepLast 1, so a late / restarted SimHost still gets it), the running `CourseProgress` muscle → brain on change (the controller's Done, the debrief). ⭐ Step 0: the design detail in marksmanship §25 (a BR-8 row + the module diagram's new edges), INVENTORY by `search_graph` | `scripts/cluster-verify-split.py` on `mk-field-fire`, `mk-positions`, `mk-qualification`, `mk-engage-patrol`: every expect row of each scenario's OWN `checks.json`, judged on the brain; and the same scenarios unchanged in the editor (`scripts/scenario-regression.sh`) |
| **C-2** [CE-5050](../Blueprint_Issues_Tracker.md) | **an HTTP read never walks a world while it ticks.** `QueryCandidateIndex.Build` throws when the debug API queries the live world from another thread (5 of 8 split runs that polled `/combat/shots`). ⭐ Lean (the row's): HTTP reads of the sim world run where it does not tick — between ticks on the worker, or World A — as N-13 did for the windows; and `Build` marks itself stale rather than placing past a type's counted slots (a loud warning, never a dead process) | `mk-grouping-25` through `cluster-verify-split.py` with FULL `/combat/shots` reads: 9/9 in 8 of 8 runs (was 5 of 8 crashed); a rail that polls a route from a second thread while the world ticks, red before the fix |

**Order:** C-2 first (it makes every split run trustworthy), then C-1.

## Decided — do not reopen

| | |
|---|---|
| ⭐ one `CourseSystem`, on the muscle | the brain keeps a COPY of the progress — never a second system (§25's rule for `AimedShot`) |
| ⭐ one node (editor, `--mode all`) unchanged | the ingress ignores its own node's samples, as §25 |
| ⛔ not yours | CE-3527 and CE-4795 (coordinator) · CE-4810 the LATER courses (after C-1) |

## Rules that bind it

The parallel rule (rails with `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`) · hot path 0 B · ids from your block · wire ids measured free (`ComponentIdCatalogueTests`) · fold the as-built back into §25.

## Gates (rule 8)

One row per gate with its `--no-build` column, reds proven pre-existing at a named base sha, golden movement as a diff shape; every `mk-*` / `tr-mk-*` scenario still passes in the editor (known load-sensitive: `tr-mk-debrief` with the `mk-engage-*` partners, CE-3522); the split runs above with their row counts; the ids you allocated.
