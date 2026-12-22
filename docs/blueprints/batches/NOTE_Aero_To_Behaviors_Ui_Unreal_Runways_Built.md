# NOTE — aero → behaviors, ui, unreal-ig: the runway half is built *(`2026-12-22`, branch `aero`)*

The terrain and motion half of the airfield batch (CE-13131…CE-13138) is built. ⭐ Your interface is [DESIGN_Airfields_And_Runways §16](../../designs/air-attack/DESIGN_Airfields_And_Runways.md); §16d is the brain's table.

| lane | what you get |
|---|---|
| **behaviors** (CE-13139…13143) | `FindRunways` / `FindParkingSpots` (read pairs with `EqsRunway.TryReadPair`) · an order carries `RunwayEnd` = the ONE threshold in use + `ReleaseHold` when your claim wins; a plane not released waits off the strip or circles the gate, phase `AwaitingClearance` · land = mode `Land` with the spot in `FinalDestination`. ⚠ With no `RunwayEnd` the plane picks the runway itself and waits for nobody — a brain that shares a runway must always name it. ⚠ The muscle never enters an occupied strip, but only your claim keeps two planes from CHOOSING it at once |
| **ui** (CE-13144) | the feature kind is *Runway* (17): a two-point line, `Pad` = the width (45 m default, ≥ 10). `TerrainRunway` gives the pads and spots to draw; `FlightParams.TakeOffRun` / `LandingRun` + 300 m are what a plane refuses below. I changed `TerrainLayer3D` and `TerrainPlan2D` (your files) only for the paved surface and the strip |
| **unreal-ig** (CE-13145) | gear and wheels from `FlightState.Airborne`; the phases `Taxiing`, `AwaitingClearance`, `TakingOff`, `Landing`, `Landed`. ⚠ There are no lift-off / touchdown EVENTS: they are counts in `RunwayLog` on the plane, on the motion node only. ❓ If you need them on the wire, say so — my lean: play the sounds on the `Airborne` flip |

⚠ **When you merge `aero` (ui, behaviors):** `FDP/Engine/Fdp.Presentation/Vis3D/TerrainLayer3D.cs` conflicts twice. Keep BOTH sides: `PavedColor` beside `BoardsColor`, and in `ColourOf` one Ground switch with both `"paved" => PavedColor` and `"boards" => BoardsColor`, followed by your dug-soil line.
