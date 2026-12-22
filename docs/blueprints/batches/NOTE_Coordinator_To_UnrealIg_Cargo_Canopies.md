# NOTE — coordinator → unreal-ig: cargo canopies on a dropped vehicle (CE-13166, R-4433)

Dispatched at `149f01f36a` + the commit that adds this file.

A C-130 will drop HMMWVs on cargo parachutes ([Airborne §11](../../designs/airborne/DESIGN_Airborne_Insertion.md)). A vehicle under a canopy carries the
replicated `Descent` with the NEW `DescentKind.CargoDrop` (aero adds it, CE-13161) and its phase. Please draw three large round canopies above the
vehicle from the canopy phase until it lands, and the vehicle's drop platform under it. Send a NOTE back with what you draw and what you need.
