<!--STATUS
state: LIVE
updated: 2026-12-19
current-answer: §1 (start here) · §3 (the order and what each task touches) · §5 (gates)
related-designs:
  - ../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — OWNS the design (§4 the ground rule; §2a/§2b the measured facts and the review)
  - ../designs/underground/PLAN_Buried_And_Moving_Buildings.md — OWNS the tasks, their success conditions and the scenarios
-->
# RESUME — backend: underground stage A (the ground rule)

**RELEARN** first (read `docs/blueprints/RULINGS.md`; run `python3 scripts/design-digest.py` and `python3 scripts/rulings-check.py`).

**Written at** `4a724d0d7a` on `backend` by the backend session that wrote the design. Scope: **stage A only, CE-3593 … CE-3600**.

## 1. Start here

| | |
|---|---|
| what | make the earth solid everywhere EXCEPT inside a buried volume, for every reader — so a building placed below the ground (and later a tunnel) is a real underground space with the ground above it untouched |
| the user's decision | **R-3131**: *"Can't we support tunnels without digging in the ground? The ground level is the surface level, and no one knows that under it there is something."* — ⛔ never dig the height grid, ⛔ no earth lid (the coordinator's lean in `NOTE_Coordinator_To_Backend_Side_Dugout_Earth_Lid.md` is superseded) |
| read, in order | ① [design §0, §2a, §2b, §3, §4](../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md) · ② [plan §0–§2 stage A, §3 `ug-earth-rules`](../designs/underground/PLAN_Buried_And_Moving_Buildings.md) · ③ this file §3 |
| branch | ⭐ work on **`backend-underground`**, cut from `backend` at the sha you start from (the other backend session keeps committing to `backend`); merge `backend` into it before each push; the user decides when it merges back. Push an empty `chore: started CE-3593 at <sha>` first |
| ids | tasks are already allocated (CE-3593 … CE-3600, tracker rows exist). ⭐ For NEW findings use **CE-3700 … CE-3749** and rulings **R-3150 … R-3159** — reserved for this session so the two backend sessions cannot collide |
| not yours | stages B–E (tunnels, the side dugout rebuild, moving buildings). ⛔ Do not touch `FeatureKinds.SideDugout` or the CE-3590 rails — the v1 dugout stays until B2 |

## 2. What is measured already (do not re-derive; verify a line before you edit it)

| fact | where |
|---|---|
| the ground trace treats an END under the ground as malformed ⇒ never blocked | `TerrainHeightGrid.Crosses`, `:219-221` |
| the second ground trace (craters) | `CraterTable.GroundCrosses`, `GroundDamage.cs:362`; used at `TerrainWorld.cs:929, :937` |
| a round stops at the ground by its own point test | `BallisticsSystem.cs:304` and `:345` |
| a drone crashes at the ground | `DroneImpactSystem.cs:110-113` |
| a man stands on the highest surface within his step; the ground is a candidate unless inside a solid | `TerrainWorld.SurfaceZCore` (the `insideSolid` rule) and `Consider`, `:1454` |
| the 45° slope rule fires only within 0.15 m of the ground at both ends of a step ⇒ it would hold a man at a tunnel mouth | `CarKinematicsSystem.cs:1052`, `GroundGrade.OnGround` (`GroundGrade.cs:37`) |
| the river step refuses a step under a river footprint at the ground | `CarKinematicsSystem.cs:1075` |
| craters skip any building footprint in 2-D | `GroundDamage.cs:205-221` |
| "which building" is a 2-D test, 9 callers | `BuildingLayoutCache.BuildingAt`, `BuildingLayout.cs:457`; callers include `SoundPaths.cs:100`, `RoomAlert.cs:42`, `AimPoint.cs:146`, `TerrainChangeCheck.cs:60` |
| spawn / cover / under-fire eye use the surface | `SpawnPoints.cs:72, :114`; `TerrainCoverProvider.cs:135` (points in solids dropped at `:169`); `UnderFireSight.cs:48, :54` |
| the navmesh / drawn ground: ONE maker of ground cells; cells ≥ 2 m; an exclusion-polygon cut already exists (drops by cell centre) | `TerrainWorldMesh.AddGroundCell` `:368`; `DefaultCellSize` `:25`; `GroundBins._cutPolys` `:420-470` |
| buildings: explicit base, `Pad` separate, a ground-storey floor slab when the base is off the ground, per-storey floor rings | `TerrainBuildingExpander.cs:32, :89, :129, :131` |
| the infantry navmesh agent: 1.8 m high, 0.4 m step, 46° | `RecastNavmeshBaker.cs:70-76` |
| the gateway sends feature parts from FeatureWorld / OverlayWorld | `ScenarioTerrain.PartsOf` |

## 3. The order, and what each task touches

| # | task | touches | ⚠ decide / watch |
|---|---|---|---|
| 1 | **CE-3593 A1** — `BuriedVolume`, `Placement.Buried`, `TerrainWorld.InEarth(point)`; both ground traces; minimum earth (1 m; 2 m mouth exception) | `TerrainBuildingExpander`, `TerrainWorld`, `TerrainHeightGrid`, `GroundDamage` (the trace) | ⭐ **the authoring form is not designed yet — decide it and fold it into design §3**: lean = a building feature with `"buried": true` and a floor depth (below the lowest ground over its footprint), routed in `FeatureKinds.OfKind` the way `Bunker` is (`FeatureKinds.cs:68`); one `BuriedVolume` per storey whose space reaches under the ground. ⭐ `InEarth` is the ONE test — every later reader calls it, none re-derives it. Hot path: an empty array when no volume exists, 0 B per query |
| 2 | **CE-3595 A3** — `SurfaceZCore`, `GroundGrade.OnGround`, the river step | `TerrainWorld`, `GroundGrade`, `CarKinematicsSystem` | the CE-3589 rail (`CarKinematicsSystemTests.CE3589_*`) is the shape of rail ① |
| 3 | **CE-3594 A2** — ballistics + drone impact | `BallisticsSystem`, `DroneImpactSystem` | |
| 4 | **CE-3599 A7** — extend `GroundBins`' cut with volumes, CLIP not drop | `TerrainWorldMesh` (+ `.Chunks`) | ⛔ no second cut mechanism; the clip must stay allocation-free per cell after the first build. Display-only rails skip without a display: run frame rails under `xvfb-run -a` |
| 5 | **CE-3597 A5** — `BuildingAt` with a height, its 9 callers | `BuildingLayout` + callers | find the full caller set with `scripts/find.sh BuildingAt` (graph + grep) |
| 6 | **CE-3596 A4** — craters: height test; breaking into a volume | `GroundDamage`, the draw | what "breaks into" opens: the volume's top over the crater's footprint — record the as-built in design §4 |
| 7 | **CE-3598 A6** — spawn, cover, under-fire eye | `SpawnPoints`, `TerrainCoverProvider`, `UnderFireSight` | ⭐ also: a cover point IN EARTH is dropped (beside `InsideSolid`), and a window firing position whose outside is earth is dropped (design §7.12) |
| 8 | **CE-3600 A8** — the gateway's `buried` part + a note to unreal-ig | `ScenarioTerrain.PartsOf`; `docs/blueprints/batches/NOTE_Backend_To_UnrealIg_Buried_Volumes.md` | the note: a `buried` part = footprint, floor, ceiling; the IG cuts its landscape where the ground lies inside it and draws the interior; unreal-ig's side-dugout addendum 2 asked for exactly this |
| 9 | the scenario **`ug-earth-rules`** (plan §3) | `scenarios/demos/underground/ug-earth-rules/` | a buried room with a Blue man, a Red rifleman on the ground 15 m off, a Blue man in a trench. Rows: `never exposed` (room man, by Red) · `exposed` (trench man, by Red, within 10 s). Stage A is DONE when it passes `scripts/scenario-regression.sh ug-earth-rules` |

## 4. Rules that bite here *(CLAUDE.md, the short form)*

- **Feature rails first:** before claiming a reader still works, find and run its own suite (`TerrainWorldMergeTests`, `CarKinematicsSystemTests`, the ballistics, crater and cover suites); add rails INTO them, not new classes.
- **Build the TEST project**, then `--no-build`; after merging `backend`, `dotnet restore` the test projects once. Every build and test runs in the background, and you never poll it.
- **Red-prove every new rail** with a compiling mutation. Then restore and `touch` the files (the fourth stale-binary trap), and rebuild the test project.
- **Parallel and hot path:** `InEarth` and the traces run from parallel phases. Keep them read-only over immutable data, with no static scratch and no allocation. Run the touched behaviour rails with `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`.
- **Invariant culture** for any number you print.
- **Fold the as-built** into design §3/§4 (the authoring form, the crater opening, anything that deviated) in the same batch. Update the tracker rows CE-3593 … CE-3600, and validate Mermaid (`MERMAID_PREFIX=/tmp/mm node scripts/mermaid-check.mjs`).
- **Commits:** by path only, never `git add -A`. No model names in commits.

## 5. Gates, per task and at the end of the stage

| gate | |
|---|---|
| per task | the plan's success conditions for that task (plan §2), each rail red-proved; the touched test classes green; 0 B per steady query |
| the stage | `ug-earth-rules` passes; `TerrainWorldMergeTests`, `CarKinematicsSystemTests`, the ballistics / crater / cover / spawn suites green against their pre-existing reds (name each pre-existing red with the base sha) |
| regression | the existing earthworks scenarios still pass: `front-side-dugout`, `front-bunker`, `front-trench-move`, `front-slope-walk` (`front-trench-exit` is 2/4 at base, CE-13015/13017) |
| report | a short `docs/blueprints/batches/STATUS_Backend_Underground_Stage_A.md`: per task the rails and their red-proofs, the gate table, the ids allocated, the design sections updated |
