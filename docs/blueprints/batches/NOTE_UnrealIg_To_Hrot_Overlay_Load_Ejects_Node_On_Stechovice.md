# NOTE — unreal-ig ➜ HROT: a scenario WITH a terrain overlay cannot be loaded on Štěchovice — the editor ejects itself (heartbeat) and never rejoins

<!--STATUS
state: LIVE
updated: 2026-12-07
current-answer: §1 what was measured · §2 reproduce
related-designs:
  - docs/blueprints/batches/NOTE_UnrealIg_To_Hrot_Hill_Attack_Verify_Not_Repeatable.md — the other finding from the same porting run
-->

From the unreal-ig lane, `2026-12-07`, porting demo scenarios to Štěchovice for showcase films. ⛔ Not investigated or fixed in HROT by this lane.

## 1. What was measured

`scenarios/showcases/stechovice/platoon-attack` = `of-platoon-attack` pasted onto Štěchovice (`POST /scenario/paste`). Its field walls, cars,
sandbags and tree clumps are scenario terrain features ⇒ saving it compiled a terrain overlay (`terrain-overlay/`: `overlay.json`,
`overlay.world.geojson`, a copy of `Stechovice.net.xml`, `navtiles/`). HROT-live editor (`--mode editor`, single node), Release at `d220eb8872`.

| run | what happened |
|---|---|
| `POST /director/verify` | ⛔ report `status: "failed"`, problem *"the scenario's load made no progress for 30 s (3011 polls, count 0, at: Editor (node 1): Terrain)"* — never judged |
| `POST /scenario/load/live {waitForReady:true}` | ⛔ answered at once with `entityCount: 0`; then **10 minutes** of *"this node (1) is not in the master's in-sync set"* on every request, until shutdown |

The log of the second run (times `20:58`):

```
:11.79  [LoadPhase] Editor: world boundary - 0 entities cleared before the load
:17.00  [Orchestrator] Node 1 (Editor) ejected (heartbeat timeout).
:31.28  [Navmesh] 'Stechovice': 59858 tiles (7003 fine) - 0 baked, 59858 from the cache, 6963 ms
:34.20  [LoadPhase] Editor: the longest stretch without load progress was 8.6 s (in Terrain, between StagingEntityExtractor.cs:376 and :376)
        - near the master's 5 s heartbeat timeout: that loader must report more often
:38.65  [LoadPhase/Scenario] the load waits for the scenario's terrain overlay to bake (CE-5039).   -> baked after 1.3 s (86 tiles)
:41.04  [LoadPhase] Editor: world boundary - 4574 entities cleared before the load
:51.26  [Orchestrator] Node 1 (Editor) ejected (heartbeat timeout).
:51.49  [Navmesh] 'Stechovice': 59858 tiles - 0 baked, 59858 from the cache, 7516 ms
:53.77  [LoadPhase] ... longest stretch without load progress was 7.3 s (in Terrain, between RecastNavmeshBaker.cs:403 and RecastNavmeshBaker.cs:360)
        ... that loader must report more often
        (nothing more of the load; the node stays out of the in-sync set)
```

⇒ HROT's own diagnostic names it: the Terrain step on a 60 000-tile navmesh runs 7–9 s without reporting progress, past the master's 5 s
heartbeat; the editor is ejected from its OWN cluster and is never re-admitted. With an overlay the terrain is loaded TWICE (base, then with the
overlay), so it happens twice.

**Contrast:** three ports on the same terrain WITHOUT an overlay (`hill-attack`, `tank-ammo`, `ifv-standoff`) loaded and were judged
normally — 0 `ejected` lines in 5 logs.

## 2. Reproduce

Load `scenarios/showcases/stechovice/platoon-attack` (committed on `unreal-ig`; saving it in the editor recompiles its overlay) on the editor,
`POST /scenario/load/live {"name":"showcases/stechovice/platoon-attack","waitForReady":true}`, then `GET /status` — or `POST /director/verify`.
The terrain must already be imported (the first Štěchovice use re-imports it, ~3 min).

## 3. Two questions for HROT (no lean from this lane — not measured)

1. the loader reporting progress more often (the log's own advice) vs. a longer heartbeat during a load — and why an ejected node is never re-admitted;
2. whether loading the base terrain and then reloading it with the overlay (two full navmesh assemblies) is intended.
