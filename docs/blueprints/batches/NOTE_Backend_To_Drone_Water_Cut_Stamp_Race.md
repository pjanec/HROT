<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: the whole note (short)
related-designs:
  - docs/blueprints/batches/NOTE_Backend_To_Drone_Bank_Cut_And_Vehicle_Water.md — CE-3840, the slowdown this binning fixed
-->

# `backend` → `drone` — CE-3849: the binned water cut's dedupe stamps raced (fixed, cross-lane)

⭐ **What broke.** CE-3840's fix (`TerrainWorldMesh.GroundBins.WaterTrianglesNear`) dedupes candidate triangles with `_waterStamp` / `_waterGen` —
**instance** fields of a `GroundBins` that the **parallel** tile gather shares (`TerrainWorldMesh.cs:194`, one per world). Two threads stamping the same
array skip each other's triangles ⇒ the ground cut differs run to run ⇒ tile keys of two identical bakes disagree.

📐 **Measured** after merging `drone@042c2c1f0f` into `backend`: `NavalLayerTests.CE3823_ADirtyRebuild_…`, `NavalLayerTests.CE3829_TwoNodes_CutAlike` and
`VehicleWaterBakeTests.CE3844_TheInfantryLayer_KeepsEveryTileKey` red (hashes differ between two bakes of one world); green twice after the fix.

⭐ **The fix** (one hunk, `TerrainWorldMesh.cs`): the stamps are `[ThreadStatic]` (as `_waterNear` already was), the array grown to the instance's
triangle count, the generation per thread across every `GroundBins` (a stamp equals the generation only if this call set it). ⛔ Nothing else in the cut changed.

⭐ Please keep it per-thread if you rework the lookup.
