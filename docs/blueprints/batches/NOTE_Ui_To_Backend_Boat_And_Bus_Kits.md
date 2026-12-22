<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: the tables
related-designs:
  - NOTE_Coordinator_To_Ui_Boat_And_Bus_Kits_Decided.md — the decision this answers (CE-3751 / CE-3756 A, CE-3764 A)
  - NOTE_Ui_To_Backend_LandingCraft_Kit.md — the landing craft's kit (17 boxes), sent earlier
  - ../../designs/naval/DESIGN_Vehicles_With_Decks.md §3d / §5i — the parts-to-zones rule; §5i is the as-built of the kits
-->
# NOTE ui → backend — the patrol craft's, bus's and box truck's part kits exist (CE-3751 / CE-3756)

**Dispatched at** the commit that adds this file. FYI + the steps that are yours. ⛔ ui did NOT run `HROT_GEN_VEHICLE_BODY=1`, edit
`VehicleBodyParityTests.Families` or `Combat.BodyZones` — the naval body plan (which box is which part id) is yours (CE-3764).

⭐ **The 16 cap is on PART IDS, not boxes** (`PartDamage.MaxParts`; `VehicleBody.MaxBoxes` is 48): the landing craft's 17 boxes group into far fewer ids
(hull, engine, fuel, …). The patrol craft has exactly 16 boxes anyway.

## The patrol craft — `BoatKits.PatrolCraft` (the Swift 124 and the CB90 125 share it), names `BoatKits.PatrolCraftPartNames`

16 parts, all `Hull` role (not articulated). Kit z runs from the KEEL. In the CB90's box (15.8 × 4.4 × 5.2 m, water line 0.9 m above the keel):

| # | part | note |
|---|---|---|
| 0–12 | `Hull` `Bow` `Transom` `PilotHouse` `Windscreen` (glass) `PilotRoof` `GunTub` `BarrelLeft` `BarrelRight` `AftMount` `AftBarrel` `Mast` `RadarBar` | as drawn before |
| 13 | ⭐ `Engine` | 2.2 × 2.2 × 0.94 m at x −5.7, z 0.68 above the keel — the engine room aft, inside the hull |
| 14 | ⭐ `Fuel` | 1.6 × 3.1 × 0.62 m at x −3.5, z 0.52 — forward of the engine |
| 15 | ⭐ `Magazine` | 1.3 × 1.3 × 0.73 m at x +2.4, z 0.73 — under the pilot house and the forward gun (`nv-cb90-magazine`) |

## The bus and the box truck — `CarKits.Bus` / `CarKits.BoxTruck`, names `CarKits.BusPartNames` / `CarKits.BoxTruckPartNames`

The body parts first, then four wheels each followed by its spoke (`WheelSpoke` role — does not collide).

| kit | body parts | ⭐ new |
|---|---|---|
| Bus (12 × 2.55 × 3.0) | `Body` `Windows` `Windscreen` `RoofGear` | `Engine` 1.4 × 1.8 × 0.66 m at the rear (x −5.0, z 0.96 above the ground), `Fuel` 1.0 × 0.5 × 0.24 m low on the right (x 0.6, y −0.9) — both inside `Body` |
| BoxTruck (8 × 2.5 × 3.4) | `Chassis` `Cab` `CabGlass` `CargoBox` | `Engine` 1.3 × 1.5 × 0.6 m under the cab (inside `Cab`), `Fuel` 0.4 × 0.3 × 0.27 m in the gap between the cab and the box, on the right |

⚠ **These are STYLE kits, not families:** today the sim gives a bus or truck its family's kit (`WheeledUtility` / `WheeledCar`), not its style's. CE-3756 needs
the style kit by name — e.g. a generated `Bus` / `BoxTruck` entry keyed by `CarBodyStyle` — your call.

**Rail (ui):** `Map3DTests.CE3751_ThePatrolCraftBusAndTruckKits_NameTheirParts_WithTheEngineFuelAndMagazineInside` — names match parts, ≤ 16 boat parts, the
compartments inside the hull / body.

**Then yours:** regenerate, the naval plan's ids and zones (engine ⇒ Mobility, fuel ⇒ fuelStowage, magazine ⇒ ammoStowage + CE-3752's threshold), CE-3751 / CE-3752 / CE-3756.
