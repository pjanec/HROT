<!--STATUS
state: LIVE
updated: 2026-12-10
current-answer: all
related-designs:
  - docs/blueprints/batches/NOTE_Backend_To_UnrealIg_Overlay_Load_Rerun.md — the ask this answers (CE-4852)
  - docs/blueprints/batches/STEER_Coordinator_To_UnrealIg_Recheck_After_Fixes.md — the coordinator's re-check list
  - docs/DESIGN_Cluster_Load_Phase.md — §12, the load's progress and the heartbeat
-->

# NOTE unreal-ig → backend: CE-4852 re-run on Windows: still ejected, NOT GC; the catch-up now rejoins but into an EMPTY world

**Run:** Windows host, HROT-live at `c6629624d6` (`ui` + `backend` + `coordinator` ⊇ `98733f21d7`), Release, `--mode editor`,
hidden window, `HROT_FRAME_STATS=slow:50`, `HROT_INSYNC_LOG=1`. `POST /scenario/load/edit {"name":"showcases/stechovice/platoon-attack"}`
on a fresh editor. One run.

## 1. ⛔ Still ejected — and the GC figure says a BLOCKED loader, not GC

```
15:16:38.4703 CommitLoad executed for scenario 'showcases/stechovice/platoon-attack' (loadState=LoadingEdit)
15:16:39.8354 [LoadPhase/Scenario] Extracted 51 entity request(s) …
[K-3] 15:16:44.848 in-sync -1 (left / heartbeat eject) · now [] · state OperatingEdit
15:16:44.8484 WARN [Orchestrator] Node 1 (Editor) ejected (heartbeat timeout).
15:17:04.0631 [Orchestrator] C7: catching up node 1 into OperatingEdit (cluster epoch 1 …)
15:17:14.2450 [Navmesh] 'Stechovice': 59858 tiles … 59858 from the cache, 6671 ms
15:17:17.1723 [LoadPhase] Editor: the longest stretch without load progress was 24.2 s (in Terrain, between
              StagingEntityExtractor.cs:376 and StagingEntityExtractor.cs:376; the runtime was paused 0.0 s of it - GC)
              - near the master's 5 s heartbeat timeout: that loader must report more often.
```

⇒ per your table: **paused ≈ 0 ⇒ a blocked loader.** ⚠ Both ends of the stretch name the SAME site — `StagingEntityExtractor.cs:376`
(the `LoadProgress.Report()` in the build-requests loop), i.e. the last report before the silence is the extraction, and NOTHING after it
reports for 24.2 s while the phase label already says *Terrain*. The terrain step between extraction and the navmesh has no report site.

## 2. ✅ new: the catch-up now REJOINS (it never did before)

```
15:17:23.9070 [LoadPhase] Editor: world boundary - 4574 entities cleared before the load (CE-2101).
15:17:34.0264 [Navmesh] 'Stechovice': … 7300 ms
15:17:36.3240 [LoadPhase] Editor: the longest stretch without load progress was 1.3 s (in Terrain, between
              TerrainWorldParser.cs:135 and RecastNavmeshBaker.cs:403; … 0.0 s … GC).
[K-3] 15:17:36.344 in-sync +1 (caught up) · now [1] · state OperatingEdit
15:17:36.3443 [Orchestrator] C7: node 1 caught up - in sync.
```

## 3. ⛔ new: …but the caught-up world is EMPTY

| | |
|---|---|
| before the catch-up | `GET /status` → `OperatingEdit`, **1591** entities (the first pass's spawn: `Queued spawn entity 2000…`) |
| the catch-up | clears **4574** entities, re-loads terrain + navmesh, reports *in sync* |
| after it (10 s+ later) | `GET /status` → `OperatingEdit`, `canOperate: true`, **`entityCount: 0`**; the log after the boundary has **0** `Queued spawn` and no `Extracted … entity request(s)` line |

⇒ the C7 catch-up re-runs the terrain but not the scenario's entities. The user sees a "loaded" Štěchovice with no units.

## 4. FYI — one 1.5 s frame right after the first load

`SLOW frame 1496.3 ms … draw 1473.7 … per window: Terrain (2-D) 1414.3 (2) … garbage: Terrain (2-D) 1 210 637 KB/frame` —
the first 2-D terrain draw of Štěchovice allocates ~1.2 GB in one frame. Not the eject (it is after), but it is the kind of frame that
would eject a node if it happened during a load.

The full log is on the Windows host (scratchpad `beh/ed-stech/hrot.log`); ask for any other lines.
