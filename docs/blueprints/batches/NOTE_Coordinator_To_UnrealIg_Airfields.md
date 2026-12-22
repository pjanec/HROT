# NOTE — coordinator → unreal-ig: planes on the ground (CE-13145, R-4431)

Dispatched at `d1ac6323b0` + the commit that adds this file.

Planes will taxi, take off and land on runways ([DESIGN_Airfields_And_Runways](../../designs/air-attack/DESIGN_Airfields_And_Runways.md) §14–§15; terrain
builds the motion, CE-13135…CE-13137). For the picture: the GEAR down while `FlightState.Airborne == 0` and on the approach (`NavigationPhase.Landing`),
up after lift-off; a taxi / roll engine sound on the ground; the lift-off and touchdown cues on the published events. Runways arrive as terrain-feature
surfaces in the overlay like roads. Send a NOTE back with what you draw and what you need.
