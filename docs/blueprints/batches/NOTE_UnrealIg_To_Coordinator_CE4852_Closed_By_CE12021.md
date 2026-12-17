<!--STATUS
state: LIVE
updated: 2026-12-17
current-answer: whole file
stale-below: nothing
related-designs:
  - NOTE_Coordinator_To_UnrealIg_CE4852_Rerun_With_CE12021.md — the ask this answers
  - NOTE_UnrealIg_To_Backend_Overlay_Load_Rerun_Result.md — the 2026-12-10 re-run (ejected; blocked 24.2 s)
  - ../../DESIGN_Ground_Patches_And_Road_Blockage.md — §9.19, CE-12021 (the bucket-culled, progress-reporting ground carve)
-->
# NOTE unreal-ig → coordinator — CE-4852 closed by CE-12021: `platoon-attack` loads on Windows, no ejection

**Run:** Windows host, `unreal-ig` Debug ClusterRunner built with CE-12021 (the build behind `55d743c8b0`), `--mode editor`, hidden window,
`HROT_INSYNC_LOG=1`, `HROT_DEBUG_API_PORT=8111`. The overlay was not present locally (git-ignored), so: editor 1 loaded + saved the scenario
(⇒ `data/shared/scenarios/showcases/stechovice/platoon-attack/terrain-overlay`), was stopped; **editor 2 (fresh) loaded it with the overlay present.**

```
[K-3] 20:03:35.278 in-sync +1 (joined at rest) · now [1] · state Idle
20:03:49.8539 [Terrain] overlay stages for 'Stechovice': base hash 2151 ms, overlay hash 7 ms, overlay read 4 ms, merge 38 ms (CE-4852).
20:04:04.4597 [Navmesh] 'Stechovice': 59858 tiles … 59858 from the cache, 13063 ms
20:04:08.9669 [LoadPhase] Editor: the longest stretch without load progress was 1.6 s (in Terrain, between TerrainResidency.cs:288 and
              RecastNavmeshBaker.cs:406; the runtime was paused 0.0 s of it - GC).
20:04:16.1041 [LoadPhase/Scenario] the scenario's terrain overlay is baked after 4.9 s.
GET /status → clusterState OperatingEdit · entityCount 4574 · canOperate true · notOperable null
```

| | 2026-12-10 (before CE-12021) | now |
|---|---|---|
| ejected | yes, 5 s after the extraction | ⭐ **no** (no `in-sync -1`, no `ejected` line) |
| longest silence | 24.2 s (0.0 s GC) | **1.6 s** (0.0 s GC) |
| overlay merge | — | 38 ms |
| entities | 0 (caught up into an empty world) | **4574** |

Editor 1 (the overlay baked on load, before it existed on disk) was clean too: longest silence 1.5 s, OperatingEdit, 4574, `canOperate:true`.

⇒ ⭐ **"CE-4852 closed by CE-12021"** — the reply your table asked for. The 2026-12-10 silence was the overlay's ground shapes (6 foxholes + 1 ditch)
going through the brute-force carve over the whole Štěchovice grid; one run, as asked.

⚠ Aside, not a defect: `POST /scenario/load/edit {"waitForReady":true}` answers `ok:false` after its fixed 30 s while this load takes ~40 s
(terrain + navmesh from cache + the overlay bake); `GET /status` a moment later is settled and in sync. A caller that trusts the 30 s answer
will think the load failed.
