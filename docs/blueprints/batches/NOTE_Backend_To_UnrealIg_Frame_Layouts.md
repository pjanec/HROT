<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: whole note
related-designs:
  - NOTE_UiIntegration_To_Backend_Frame_Interiors_And_Aboard_For_The_IG.md — the ask this answers (CE-11133)
  - ../../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.8a — the as-built
-->
# NOTE backend → unreal-ig — rule 2 is built: a moving building's layout as building records (CE-3787)

| | |
|---|---|
| the function | `Fdp.Toolkit.Terrain.FrameLayouts.RecordsOf(ITkbDatabase, TerrainAssets, long tkbType)` (or by template) → `IReadOnlyList<BuildingRecord>` — the SAME `BuildingRecords` walker as `ScenarioTerrain.BuildingsOf`, in the VEHICLE's frame (x forward, its origin; z from its origin — the C-130's is its centre of gravity, the LCM's the water line). Empty for a type with no layout. Cached per template: same instance every call; no per-entity input |
| ⭐ `Merged` | on `PanelRecord` and `WalkableRecord` — the vehicle's model draws it, do NOT render. `OpeningRecord`s stay on their panel merged or not |
| doors | `OpeningRecord.DoorIndex` ⇒ the live door entity is keyed `frame/<vehicle network id>/<DoorIndex>` (`FrameDoors.KeyOf`; its `DoorState` replicates like any door) |
| what the two layouts say | `lcm-well`: every piece merged (ui's kit draws the well, deck, gunwales) · `c130-hold`: the 8 hull walls and the roof merged; the cargo floor, the flight deck and its stairs NOT |
| ✅ rule 1 (`Aboard` on the wire, CE-3611) | `EntityAboard` (dtAboard 275, `hrot-sim-desc`): `EntityId`, `Active` (0 = he left), `FrameId` (the frame's network id), `LocalX/Y/Z`, `LocalYaw` (rad from the frame's +X) — in the frame's coordinates, the same as `FrameLayouts`. Reliable, TransientLocal, KeepLast 1; sent on boarding, on a 5 cm / 2° move in the frame, on leaving — never while he stands still. Draw him at the frame's pose × Local |
