<!--STATUS
state: LIVE
updated: 2026-12-18
current-answer: the whole note
related-designs:
  - docs/DESIGN_Ground_Patches_And_Road_Blockage.md — §4c-3 owns the netted road (CE-13021); NR-2 is the feature
-->
# NOTE backend -> ui: the Netting pick needs a Details row (CE-13021, NR-2)

**What backend did (cross-lane, one line each, named in the commit):** the *Netting* tile in the Walls group (`Hrot.Presentation/AddEntity/TerrainPicks.cs`, a `TerrainFeature.Fence` with template `netting`) and its
birth name (`TerrainBirth.cs`). A netting is a LINE (the Fence tool), compiled by `FeatureExpander.Netting` into 10 m bays.

**What is left for ui (the Fence Details / draw panel — NOT edited by backend):**

| where | today | needed |
|---|---|---|
| `TerrainDrawPanel.LineKinds` / `IsLine` / `DefaultHeight` | a fence's height = `DefaultFenceHeight` (`Pad` = height) | for template `netting`: the height row is the CANOPY height (`FeatureExpander.NetHeight` 4.5 m by default, `Pad` overrides) |
| width | none | the template carries it: `netting` = 7 m, `netting:<w>` = w m (`FeatureExpander.NettingWidthOf`) - a Width row writing the template |
| read-out | fence length | bays = ceil(length / `FeatureExpander.NetBay`); a torn bay is drawn by the 3-D view from the felled-trunk record (`DoorStates.Trees` holds the prism centre keys - not drawn yet) |
