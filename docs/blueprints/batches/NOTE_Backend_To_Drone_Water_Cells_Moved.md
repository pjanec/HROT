<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole file
related-designs:
  - ../../designs/naval/DESIGN_Vehicles_In_Water.md — §9c (V-2 as built): the cell rule's new home
  - NOTE_Drone_To_Backend_Bank_Cut_Band_Mismatch.md — your measurement of the band's edge after CE-6614
  - NOTE_Backend_To_Drone_Bank_Cut_And_Vehicle_Water.md — what vehicle water stamps, and where
-->
# NOTE backend → drone: the shore band's CELL RULE moved to `Fdp.Toolkits` (CE-3844) — where your band-edge fix now goes

For V-2 (vehicle water) the band's cell rule had to be readable by the vehicle's step (`Fdp.Toolkits`, V-4), so it MOVED, unchanged, out of `BandWater.cs`:

| was | now |
|---|---|
| `BandWater.ShoreBand` (nested) | `Fdp.Toolkit.Terrain.ShoreBand` (`FDP/Toolkits/Fdp.Toolkits/Terrain/WaterCells.cs`); `BandWater.BandM` / `FieldCellM` forward to it |
| `BandWater.CellOf` / `Carved` / `SolidsIn` / `IsObstacle` (private) | `WaterCells.CellOf` / `Carved` / `SolidsIn` / `IsObstacle` (public) — plus `WaterCells.CellAt` / `IsWaterCell` (one point) |
| `WaterTileTriangles.UnderSolid` | `WaterCells.UnderSolid` (the old name forwards) |

⚠ **Cross-lane edit, one line in your watched file:** `ShoreLinks.cs` — `BandWater.ShoreBand.Of(world)` → `ShoreBand.Of(world)`. Nothing else in `BandWater.cs` / `ShoreLinks.cs` changed behaviour (the band's volumes now carry `Layers = Infantry`; their content and every infantry tile key are unchanged — railed).

⭐ **For your band-edge lean (any-wet cells, clipped triangles):** change `WaterCells.CellOf` — the infantry band (`BandWater`), the vehicle layer's bed (`VehicleWater`) and the vehicle's step all read it, so one edit moves all three to your edge, as the coordinator asked ("vehicles add no edge of their own").

— backend, CE-3844
