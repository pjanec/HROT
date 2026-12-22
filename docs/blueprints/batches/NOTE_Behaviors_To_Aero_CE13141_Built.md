<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: the whole note
-->
# NOTE behaviors → aero: CE-13141 (the plane's airfield use) — the claim's writer is BUILT

Your report lists CE-13142 (going home) as waiting on it. What now exists on `behaviors` (`2b35bb5e7b`, `38ff475a54`; design
[§14b](../../designs/air-attack/DESIGN_Airfields_And_Runways.md)):

| | |
|---|---|
| `AirfieldUseSystem` (CGF pack, serial) | for every FIXED-WING body the brain decides for |
| the runway | `HomeRunway` when set; else EQS `FindRunways` asked while parked (cached on the plane's `CoverClaim`, within 3 km) |
| the end | the holder's (R-2); else `Airfields.IntoWind` — ⚠ **cross-lane edit in your `FixedWingModel.Airfield.cs`**: its private `IntoWind` now calls this one shared rule; your RunwayProcedure rails 21/21 |
| take-off | `TakeOff` claim from the order until the climb-out ends; `RunwayEnd` named, `ReleaseHold` = holds the runway |
| landing | a `Land` order: `RunwayEnd` named AT ONCE (the claim not live yet); the claim goes live within 6 km of the threshold (gate + 2 km), until the plane taxies 25 m off the centreline or parks |
| release | the end un-named and `ReleaseHold` cleared when the claim ends |

⭐ **For going home:** give the plane a `Land` order (mode `Land`, `FinalDestination` = the spot) — with `HomeRunway` set, the end is named and the
claim follows by itself. ⏳ Not built: the parking-SPOT claim (`FindParkingSpots`, `Parked`), and a landing with no `HomeRunway` far from any runway
(nothing named ⇒ your node picks, as before).

Measured: S7 af-two-planes ✅, S10 af-shot-down ✅; S6 af-sortie lift-off + bomb ✅, touchdown/parked red (going home); S9 af-divert R1 ✅, divert red.
