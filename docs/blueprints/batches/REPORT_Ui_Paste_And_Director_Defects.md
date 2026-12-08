<!--STATUS
state: LIVE
updated: 2026-12-08
current-answer: whole file
related-designs:
  - HANDOFF_Coordinator_To_UI_Paste_And_Director_Defects.md — the dispatch (`ba85bb775b`)
  - ../../UX/DESIGN_Entity_Copy_Paste.md — §2.4 as-built rows for CE-4856 and CE-4855
  - ../../DESIGN_Director_Timeline_Editor.md — §11q as-built lines for CE-4857 and CE-4858
-->
# REPORT ui → coordinator: paste and director defects — all four BUILT

The scope was frozen at `ba85bb775b`, and coordinator was merged at `dbb9f8f23c`. The first worker was stopped by an API safety check partway through CE-4856; its edits were discarded and a fresh worker redid the item.

## 1. The items

| # | item | cause (measured) | fix | commit |
|---|---|---|---|---|
| 1 | **CE-4856** — a paste kept a route waypoint's `HoldUnit` on the source GUID | the shared walker (`EntityRefRemap`) did not descend into read-only collection members (`RoutePlan.Waypoints` is an `IReadOnlyList`), and the route case in `ScenarioEntityWalk` ended in `continue`, skipping the leaf walk | the walker enters generic collection interfaces (rewriting a copy, never in place); the route goes through the same walk. ⭐ A sweep rail checks that every registered component's EntityRef / EntityLink / AreaLink field is reached | `426d50cc01` |
| 2 | **CE-4855** — a turned paste left `TerrainFeature.HeadingDeg` unturned | `Relocation` turns typed leaves only; the heading is a plain anticlockwise float | `[HeadingDegrees(Anticlockwise)]` and `[RelativeOffsets]` attributes become two new leaf kinds; the copy gets `(heading − turn) mod 360`. Marked: `TerrainFeature`, `TerrainBlock`, `SpawnArea.FacingDeg`, and `EditablePolyline.Points`, which are world-axis offsets (`LiveOverlay.cs:209`), so every area's points now turn | `d58c7aafaa` |
| 3 | **CE-4857** — after an HTTP live load, the editor had no scenario name, so the drafter refused | the debug API keeps its own `ScenarioLoadSequence` with no `beforeLoad` (`DebugApiService.cs:1572`); the session set its name only there | the session takes its name from the master's broadcast of every load (`ClusterView.LastLoadRequestId` / `LastLoadScenario`), so one place covers every sender. The session's own `beforeLoad` setter is kept so its own loads show the name before the broadcast arrives | `dfeda976b9` |
| 4 | **CE-4858** — drafted cameras ended up inside hills | the drafter knew the ground (`DraftOptions.GroundAt`) but used it only for a blast's point | one clearance step (`Cleared`) over every drafted distance/yaw/pitch key: at least 3 m above the ground and a line of sight to the subject at each sampled time; the pitch is steepened, then the distance shortened. One copy of the camera math, `CameraPose.Eye`, shared with `MapCamera3D` | `51ecd82a4a` |

## 2. Gates (rule 8)

All test projects were built (after a restore where needed), then run with `--no-build`.

| gate | pass / fail / skip |
|---|---|
| Fdp.Toolkits: `EntityRefTests`, `S0WalkerTests`, `BehaviorRemappingTests` | 22 / **1** / 0 — `S0WalkerTests.Resolve_AtLoad_RefusesAnOldForm_…`, which fails the same in a clean worktree at HEAD (pre-existing) |
| SimHost: `EntityClipboardTests`, `EntityRefWalkerSweepTests`, `MacroExpanderTests`, `EditablePolylineTranslatorTests`, `RoutePlanTranslatorTests`, plus the load-path classes | 59 / 0 / 0 · 36 / 0 / 0 |
| SimHost: `CourseMacrosTests`, `CityBattleMacrosTests`, `CgfEpisodeLoadHandlerTests`, `ScenarioLoadStepTests` (re-run by ui after CE-4855, which changes macro placement) | 36 / 0 / 0 |
| Editor: `SelectionMacroTests` · `DirectorDraftRoutesTests`, `DocumentationTakesTests` | 23 / 0 / 0 · 14 / 0 / 0 |
| Editor.AiShared: `EditorScenarioSession*` · the whole suite | 38 / 0 / 0 · 2327 / **2** / 69 — two repo-wide source scans (`TheWalkUpHasOneImplementationTests`, `TheAssetRootsComeFromTheOneResolverTests`), which fail the same with the session file at the base commit (pre-existing) |
| ClusterRunner: `TheStartGateIsComposedOnceTests` · Orchestrator: `ThePanelAsksTheOneRunSurfacesTests` | 42 / 0 / 0 · 14 / 0 / 0 |
| Presentation: `DrafterTests`, `DirectorPackTests`, other Director classes | 120 / 0 / 0 |
| ReplayBrowser: the whole suite (restored first; the worker's CS0012 was a missing restore, not a code defect) | 96 / 0 / 10 |

**Red-proofs.** Each item's key rail was reddened by removing its fix, then restored, touched and rebuilt:
- the sweep rail;
- the heading clipboard and macro rails;
- the session name rail;
- the clearance rail.

## 3. Not done, said plainly

- **Scenario-level checks:** no item was proven by pasting or drafting over the debug API in a running editor.
  - CE-4856 and CE-4855 are proven in-process on the real `ua-air-rescue` and `fl-timber-house` files: the pasted `HoldUnit` is the pasted squad, and the house heading is 45 after a 315° turn. Those are the values unreal-ig measured to decide each run.
  - CE-4858 has a synthetic valley rail, not the `stechovice/tank-kill-kinds` draft.
  - CE-4857 has a session rail, not a `/status` rail; `/status` reads the same property directly.
- **The debug API's second load sequence** stays. It carries `ForceRecording` and `startPaused`, which the session's live load lacks; unifying them is a separate change.
- **`DirectorTracks` and `FollowCameraDriver`** still carry their own copy of the camera forward formula. Only `MapCamera3D` and the drafter share `CameraPose` now. Filed as [CE-6518](../Blueprint_Issues_Tracker.md).

Ids allocated: CE-6518.
