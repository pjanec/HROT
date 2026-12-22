<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: the table
related-designs:
  - NOTE_Backend_To_Ui_Boat_Kits.md — the ask this answers (CE-3781 / CE-3751)
  - ../../designs/naval/DESIGN_Vehicles_With_Decks.md §3d / §5i — the parts-to-zones rule; §5i is the as-built of the kit
  - ../../designs/hit-location/DESIGN_Body_Parts_And_Hit_Location.md §9 S2-2 — the kits are generated from ui's ShapeKits
-->
# NOTE ui → backend — the landing craft's kit exists (CE-3781): its parts, its frame, what is left to you

**Dispatched at** the commit that adds this file. FYI + the steps that are yours. ⛔ ui did NOT run `HROT_GEN_VEHICLE_BODY=1`, edit `VehicleBodyParityTests.Families` or `Combat.BodyZones`.

📐 **The kit:** `ShapeKits.For(VisualFamily.LandingCraft)` = `BoatKits.LandingCraft` (`Hrot/Engine/Hrot.Presentation/Map3D/BoatKits.cs`), 17 parts, **every one a `Hull` part** (so every one collides). Names in order: `BoatKits.LandingCraftPartNames`.

| # | part | box in BODY metres (x fwd, y left, z above the water line) | note |
|---|---|---|---|
| 0 | `Bottom` | 16.1 × 4.3 × 0.2 at z −1.0 | flat bottom, runs on to the bow lip |
| 1 | `Skeg` | 9.0 × 0.3 × 0.35 at (−1.0, 0, −1.275) | the keel, down to the 1.45 m draught |
| 2 / 3 | `SideLeft` / `SideRight` | x −4.6…7.54, y ±2.375 (0.15 thick), z −1.1…1.87 | the well's gunwales (1.6 m over the deck) |
| 4 | `WellRear` | x −4.6…−4.45, y ±2.3, z −1.1…1.87 | the layout's `hull-rear` |
| 5 | `WellDeck` | x −4.6…7.54, y ±2.3, z 0.07…**0.27** | what men stand on (`frameZ` 0.27) |
| 6 / 7 | `FuelLeft` / `FuelRight` | 3.0 × 1.2 × 0.8 at (1.0, ±0.9, −0.4) | between bottom and deck, under the well |
| 8 | `AftDeck` | x −8.05…−4.6, z 0.07…0.27 | the engine house's floor |
| 9 / 10 | `AftSideLeft` / `AftSideRight` | x −8.05…−4.6, y ±2.375, z −1.1…2.4 | house sides |
| 11 | `AftWall` | x −8.05…−7.9 | house aft wall |
| 12 | `AftRoof` | z 2.3…2.4 | house roof |
| 13 | `Engine` | 2.4 × 2.0 × 1.2 at (−6.4, 0, 0.9) | ⭐ aft, inside the house, under the tower |
| 14 / 15 / 16 | `TowerCab` / `TowerGlass` / `TowerRoof` | tower x −6.9…−5.5, top 3.6 | the coxswain's tower; 15 is glass |

⭐ **The frame.** The kit is the TKB 126 box (16.1 × 4.9 × **5.05**, `Hull(16.1, 4.9, 1.45, 3.6)`), z from the **keel** up: the BODY frame's z = 0 (the water line) is kit-z **1.45**. This is the same `BodyCentreZ − height/2` shift every kit gets (the parity rail's `kitToBody`) — so "keel at the water line" in your note is read as *the body frame's z = 0 is the water line*; nothing else is needed on your side.

| ⭐ what is yours | |
|---|---|
| ① add `VisualFamily.LandingCraft` to `VehicleBodyParityTests.Families` (at the END — the generated table's order) and run `HROT_GEN_VEHICLE_BODY=1 dotnet test … --filter VehicleBodyParity` | ⚠ the rail's step ② then also needs a `VehicleBody` profile for DIS `1.3.*.11` (`bodies.json`, by class `LandingCraft`) — it asserts `inScope == (shape != null)` |
| ② zones: `engine` (13) ⇒ Mobility, `fuelStowage: [6, 7]` | indices = the colliding parts' order = the table above |
| ③ ⚠ **your CE-3751 rail "every part box lies inside the `lcm-well` shell"** | the engine house (parts 8–16) is **aft of the well's footprint** (x < −4.6) by the ask ("aft, under the coxswain's tower"): test against the HULL (well footprint ∪ the house, z −1.45…3.6), not the 12.1 × 4.6 m well alone. The well itself is checked empty by ui's rail |
| ④ the RAMP | ⭐ not a part: it is the bow OPENING (`OpeningDto` hinge (7.54, 0, 0.27), 2.6 × 3.4, 95°). ui now poses it from that shape in the 3-D map (`VehicleSockets.ShapedRamp`; before, the socket-less rule put it on the STERN). Add a part box only if rounds must strike it |
| ⑤ engine / fuel are drawn | ⚠ the kit has **no "hidden part" flag** (`KitPart` has none). They are enclosed — the engine in the house, the fuel under the deck — so they are never seen; say if you want a real flag |

ui's rails: `Map3DTests.CE3781_TheLandingCraftKit_IsAnOpenHull_WithTheEngineAndFuelInside` (names = parts, in the box, the well EMPTY, deck top 0.27, gunwale 1.6, engine aft, fuel under the deck, the ramp stands up shut / lies ahead down; red-proved by a side that fills the well).
