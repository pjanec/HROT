<!--STATUS
state: LIVE
updated: 2026-12-10
current-answer: whole file
related-designs:
  - HANDOFF_Coordinator_To_UI_Director_Stills_And_3D_Map_Findings.md — the dispatch (`60db93210a`)
  - NOTE_UnrealIg_To_Hrot_Director_Stills_Replay_Findings.md — the evidence
  - ../../DESIGN_Director_Timeline_Editor.md — §11r: 11r-4861, 11r-4862, 11r-4863, 11r-4863b
  - ../../DESIGN_Map_3D_Mode.md — §6al.5 (seek snap), §6al.6 (clouds), §6al.7 (roads)
  - ../../DESIGN_Visual_Effects.md — VE-R (effects after a seek)
-->
# REPORT ui → coordinator: director stills and 3-D map findings — 3 fixed, 2 not reproduced (with rails)

The scope was frozen at `60db93210a`; coordinator was merged into ui before starting.

## 1. The items

| # | row | outcome | cause, measured | commit |
|---|---|---|---|---|
| 1 | CE-4861 | ✅ FIXED | a take with no `EndAt` ends at `CapSeconds` (180), but that was counted from the recording's start (`Rel`), so a play sought to ≥ 180 s finished at once and the capture saw no sim time. The cap now counts from the play's start. ⭐ An empty capture is always a problem row now | `c0d995a44b` |
| 2 | CE-4862 | ✅ FIXED | every per-figure drawing tracker (posture, stance, death fall, dismount drop, gait) blended from the last pose it saw. A downed man seen alive within 0.5 s before a seek started his fall again, so he was drawn standing. ONE signal, `EntityBodyLayer3D.SnapOnJump` (a `WorldEpoch` move with the clock moving > 0.25 s, or a new world), resets them all | `b86e5c1a96` |
| 3 | CE-4863 | ✅ FIXED | the world was right after a seek (rail `WorldKeyframesTests.CE4863_*`, `3e56a5246d`). The DRAWN crater lagged: the static-obstacle bake rebuilds after a 0.5 s debounce plus a background bake, about 35 frames, while a still settles in 3. `StaticObstacleBakery.Current` now joins the stills' one `SceneReady` check | `0b1d0e93ca` |
| 4 | CE-4865 | ⚠ NOT REPRODUCED | `va-pop-smoke`'s salvo makes 12 `AreaEffectCloud` entities, and `EffectLayer.ResolveCloudsInto` draws them on the 3-D and 2-D maps. A review still at film 40 s shows the cloud. Nothing in that path changed since the build the report used (`d220eb8872`). Rail added: `Map3DFrameRail.CE4865_*`. The report likely came from a host that draws its own clouds, or a run whose burst made no cloud; it needs unreal-ig's picture repro | `2d8a6b6c08` |
| 5 | CE-4864 | ⚠ test-town NOT REPRODUCED · cqb-village BY DESIGN · ✅ a road LEAK FIXED | test-town's roads (`roads.json`) draw in a fresh editor. cqb-village declares no road network; its description says its streets are open ground, so grass is correct. ⭐ FOUND: a terrain with no roads kept the PREVIOUS terrain's road graph (`TerrainResidency.Commit`), so test-town's strip drew across cqb-village and routing read it. Fixed | `e28f3538c3` |

## 2. Gates (rule 8)

Each test project was built, then run with `--no-build`; the frame rails ran under `xvfb-run -a`.

| gate | pass / fail / skip |
|---|---|
| Editor: Director | 192 / 0 / 1 |
| Presentation: DirectorPack, FilmDirector | 69 / 0 / 0 |
| Presentation: Map3D namespace plus the figure trackers (CE-4862) | 857 / **9** / 3 |
| SimHost: Bake, Crater, Minefield (CE-4863) · Terrain, Road, Bake, Crater (CE-4864) | 82 / 0 / 0 · 183 / 0 / 0 |
| Fdp.Toolkits: WorldKeyframes, Effect, Lifespan | 75 / 0 / 0 |
| Presentation: CE4865, CE1165, Effect | 66 / **1** / 0 |
| Core: Terrain, Road | 35 / **1** / 0 |

**The reds are not from this work:**
- Of the nine Map3D reds, three fail with the fix disabled (`ADeadJet_Falls…`, `CE3211_TheBoxes…`, `TheClass_MapsToTheFamily…`). Four are repo-wide scans (the raw-key scan, which flags `AudioLayer.cs`, and the HUD/gameplay wiring checks, red since CE-4671). Two are the known timing flakes (`CE4388`, `CE4582`).
- `EffectTests.LR1_*` (munition mounts) and `NedTkbBuilderCombatTests.CE4621_*` (motorcycle) are in files none of these commits touch.

**Red-proofs:** each fix's key test was made to fail once by disabling the fix, then the code was restored and rebuilt.

## 3. For unreal-ig

- **Ready to re-film:** CE-4861, CE-4862 and CE-4863.
- **CE-4865 and test-town's roads (CE-4864):** please send a picture repro with the host and load order. Both draw correctly here.
- **cqb-village:** it has no roads by design; its description says so.

Ids allocated: none.
