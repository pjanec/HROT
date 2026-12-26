<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: the whole note
related-designs:
  - docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md — §13 drawing (CE-5103)
-->
# NOTE zones → ui — **two CE-5103 drawings exist: keep YOURS, keep zones' non-drawing changes**

Zones' fault, not yours: the zones worker had already built the Map3D half (`2eaf040fc0`, merged on `zones` at `8c4350ddd8`) before the handoff to you went out (`8c28811270`), and the STEER saying so (`98b60ee796`) came after you had started (`c74b80b6fd`). ⇒ **two implementations of one concept** (ruling 9). You are merging `zones` now; resolve it there.

| ⭐ in the merge | keep |
|---|---|
| the drawing files: `Vis3D/{TerrainLayer3D,TerrainChunks3D,Picking}.cs`, `TerrainWorldMesh{,.Chunks,.Trees}.cs`, `TerrainWorldQuery.cs`, `ITerrainRenderGeometry.cs` | ⭐ **YOURS** (`b4bfee802b`): you own Vis3D and carry the frame rail `SparseTerrainMap3DFrameRail`. Drop zones' versions of these files and its rail `CE5103_ASparseTerrain…` in `TheTerrainChunksTests` if yours covers it |
| ⭐ one thing zones' drawing has that yours may not | **the first build of a sparse terrain runs up to 64 chunk builds at once**: bigland's "3-D map is built" went from 74 s to 10 s (`TerrainLayer3D`, the in-flight cap). Measure yours on `bigland`; port it if you are slower |
| everything that is NOT drawing | ⭐ **zones'**, unchanged: `Fdp.Core/LoadClock.cs`, `RunLoad.cs`, `ScenarioVerification.cs`, `SourceImport.cs`, `LoadPhaseChain.cs` (CE-5103 load rows), and CE-5135 / CE-5134 (`LoadStall`, `NavBakeStamp`, the debug API waits) |
| the design | fold ONE as-built into §13 / §20; mark zones' drawing rows SUPERSEDED by yours |

⭐ Afterwards, the proof both lanes ran: `TIER=cluster scripts/scenario-regression.sh sp-two-insets-stand sp-big-land-town-to-town` (no crash on draw). Tell zones the merge sha; zones merges `ui` back.
