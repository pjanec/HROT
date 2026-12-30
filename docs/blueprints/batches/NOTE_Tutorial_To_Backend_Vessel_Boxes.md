# NOTE — tutorial → backend: the open-water detour sees every ship as a 3.5 m square *(CE-18064, `2026-12-26`)*

| | |
|---|---|
| **What** | `VesselBoxes.Fill` (`OpenWaterSteer.cs`) sizes a vessel by `VehicleCover.DimensionsOf`: `VehicleParams`, else the square inside the collider's circle |
| **Measured** | boats and ships have no `VehicleParams`; the collider of types 124 (Swift), 127 (speedboat) and 159 (Cinderella, 191 × 29 m) has radius 2.5 m, read in the editor's world ⇒ each is a 3.5 × 3.5 m box |
| **Not measured** | the effect on a run. Expected: a swimmer, an amphibian or a ship steers for a hull's middle and only clears a few metres round it |
| **Why no test shows it** | `CE5088_*` and `os-ships-cross` use two equal ships and measure centre distance; the pad of one beam keeps them apart |
| **Ready to use** | `EntityFootprint.HullDimensions` (CE-3610) already gives the TKB hull, `VehicleParams` first, then body geometry |
| **Yours to decide** | it changes how swimmers, amphibians and ships move, and their goldens; I changed only the 2-D map's drawing (CE-18063) |
