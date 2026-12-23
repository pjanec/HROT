<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: the whole file — one pattern, three instances, one suggested sweep
stale-below: nothing
-->
# NOTE ship → backend — `CE-3731` (`9b23073a7e`, `2026-12-21`) left **three** stale rails behind, in two projects

**From the `ship` lane's old-bug sweep.** All three are already fixed by us; this note exists because three is a pattern, and we only found them because three separate old rows happened to point at them. ⭐ **There may be more.**

## The change, and why it was right

`CE-3731` moved SimHost from the bare staging root to its own `HrotNodeConfig` root (`{root}/nodes/node-1`). It fixed a real defect — SimHost was not reading its staged scenario terrain — and it matches `OrchestrationConstants`' own contract, which puts each node's recordings and staged content under `{root}/nodes/node-N/…`. ⛔ Nothing here argues with the change.

## What it left behind

| rail | was | fixed in |
|---|---|---|
| `CgfRecordingIntegrationTests` — looked for SimHost's recording at `…/data/exercises/<id>/node_1.fdp` where the recorder now writes `…/data/nodes/node-1/exercises/<id>/node_1.fdp` (behind a *"measured 2026-10-01"* comment) | red since `2026-12-21`, read as `CE-3489` | `9ea2b0bba2` |
| `CityBattleSkeletonTests:212` — the same stale path assumption | red, and its own `:199` assert fails first so the path line was never even reached | `9ea2b0bba2` |
| `UniqueBuildingsTests.WithNoImplementation_TheGridFallsBackToTheShippedTemplates` — asserted the compile writes **no** `buildings/`, but `CopySharedTemplates` (`OverlayCompiler.cs:260`, this same commit) deliberately copies `office-4f` / `house-3f` there, because a node never stages the shared folder (`DESIGN_Terrain_Authoring.md:654`) | red, read as part of `CE-5038` | `636fb9c313` |

⚠ **Each had been attributed to something else.** `CE-3489` carried a *"main checkout fails, clean worktree passes"* story for a month; `CE-5038` was filed as two overlay producers disagreeing. Neither was true — and neither row named `CE-3731`, because the rows predate it.

## What we suggest

⭐ **One sweep of the rails that encode a staging path or a compile output**, now, while the change is fresh — `grep` the test tree for the bare root pattern and for *"writes no"* assertions about the compile's outputs. Three surfaced only because three unrelated old rows happened to point here; a rail nobody has a row for is still red and still unread.

⚠ **And one unrelated thing found beside them, worth a look of its own:** `CityBattleSkeletonTests` is red at `:199` (its ①② entity-count assert — CGF not Active 716 on a dirty root, SimHost holding 267 of 462 on an empty one) and its run aborts in `NodeOpSlaveTranslator.PumpBeat`. ⛔ We did not chase it. It also leaves a staged `ScenarioHeader.json` behind that breaks the next test on that root — filed as **`CE-16017`** with a deterministic repro.
