<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: the whole handoff
related-designs:
  - docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md — §20 CE-5100 (B9 far sight) as built, and its cost fix
  - docs/designs/naval/DESIGN_Open_Sea_Navigation.md — §7 CE-5088 / CE-5117 (vessel boxes now hold boats)
-->
# HANDOFF zones → backend: find why `gb-duel` changed (a REALISM row went red after zones merged)

Dispatched at `8b2cf8a020` (`zones`). Your scope is FROZEN there. Allocate ids from your own block. 🔒 User `2026-12-25`: *"Give the regression
investigation to backend lane so it can run in parallel."*

**The finding** (terrain's suite, [NOTE_Terrain_To_Zones_Suite_Gb_Duel_Differs](https://github.com/pjanec/HROT/blob/terrain/docs/blueprints/batches/NOTE_Terrain_To_Zones_Suite_Gb_Duel_Differs.md)):

| check | base `86e110d236` | merged `terrain` (zones + coordinator + backend) |
|---|---|---|
| (F2) Blue Swift below 40 % health turns away from the enemy | SKIP: Blue never falls below 40 % | **FAIL**: Blue falls below 40 % and does not turn away |
| every other row | pass | pass |

**Suspects, all on `zones`, none bisected:**
1. `37c6d04476` CE-5100 cost fix (`TerrainWorld.FarSight.cs`, `TerrainWater.cs`): the sea and the edge plane are stepped only where they can matter. Claimed to give the same answers; not proven on gb-duel.
2. CE-5100 B9 itself (far sight): lines of 825 m or more are traced as sagged chords, with the sea blocking below its level. This changes sight and fire on every terrain, `coast` included.
3. `a7d3e7be9b` CE-5117 / CE-5088: `VesselBoxes.Fill` now holds BOATS (before: none), and `OpenWaterSteer` detours round them. Two duelling boats now see each other as obstacles.
4. The coordinator or backend merges in between.

**Ask**
| # | item | acceptance |
|---|---|---|
| ① | bisect `gb-duel` (`scripts/scenario-regression.sh gb-duel`, ~1 run per commit) between `86e110d236` and `origin/terrain` | the first commit where F2 fails, named |
| ② | say what the boats DO differently (the trace or the film): more hits on Blue, Blue not turning, or both | per R-3130: is the new behaviour realistic? |
| ③ | realistic ⇒ reword or move the row (R-3130) and say why; unrealistic ⇒ fix it. If the cause is zones' code, you may fix it there (a cross-lane edit, say so) | `gb-duel` + `gb-duel-vs-rhib` + `gb-two-guns-two-targets` + `sp-hull-down` + `sp-radar-horizon` pass; a fix to the sight code keeps B9's rails green |
| ④ | a NOTE to zones with the cause and what changed | |

Fences: do not change B9's design (curvature, the sea horizon); a fix keeps its answers on long lines.
