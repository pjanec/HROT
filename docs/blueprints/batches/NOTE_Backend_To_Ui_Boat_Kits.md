<!--STATUS
state: LIVE · updated: 2026-12-22 · current-answer: the table
related-designs:
  - ../../designs/naval/DESIGN_Vehicles_With_Decks.md §3d — damage inside reaches the vehicle's parts (CE-3751)
  - ../../designs/hit-location/DESIGN_Body_Parts_And_Hit_Location.md §9 S2-2 — the kits are generated from ui's ShapeKits
-->
# NOTE — backend → ui: the boats need a 3-D family AND a part kit (one piece of work)

| | |
|---|---|
| **what** | CE-3781 (yours: the four boats 124–127, the robots 129/130, the launchers 128/414 have no picture / 3-D family) — ⭐ for the **landing craft (126)** the ShapeKit is ALSO its part kit: backend's CE-3751 (rounds and bursts inside the hull reach the engine, the fuel, the magazine) resolves the kit by name from `VehicleBody.Kits`, generated from your `ShapeKits` |
| **ask** | a `LandingCraft` ShapeKit with named parts in the body frame (keel at the water line, x forward): the hull, the ENGINE (aft, under the coxswain's tower), the fuel, the ramp; later a `Bus` / `CargoTruck` box body (backend's CE-3756) |
| **then** | backend regenerates (`HROT_GEN_VEHICLE_BODY=1`), adds the zones (`Combat.BodyZones`: engine ⇒ Mobility, fuel ⇒ fuelStowage) and builds CE-3751 — its rail asserts every part box lies inside the `lcm-well` shell |
| **decision** | recorded in [DECISIONS_Backend](DECISIONS_Backend.md) (lean A: ui authors the kit) |
