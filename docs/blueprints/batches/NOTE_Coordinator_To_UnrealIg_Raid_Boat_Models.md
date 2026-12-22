# NOTE — coordinator → unreal-ig: two new boat models for small-boat raids (CE-13119, R-4429)

Dispatched at `95c8fd028c` + the commit that adds this file.

The user wants small special-operations raids from the sea and rivers ([DESIGN_Small_Boat_Raids](../../designs/naval/DESIGN_Small_Boat_Raids.md)). Two
models are needed, in the shape of your boat note (sizes, water line, seats, gun stations):

- **Assault RHIB** (CE-13118, backend): a ~11 m rigid-hull inflatable, ~25 m/s, draught ~0.6 m; seat 0 the coxswain, seat 1 the **bow MG gunner**
  (a 7.62 mm MG on a pintle at the bow, his aim point — the Swift's gun-station pattern), seats 2…10 nine troops (jockey seats).
- **Small ship** (CE-13116, backend): a ~60 m patrol / support vessel, draught ~3 m, a launch point beside the hull (RHIBs appear in the water there).

Backend builds the TKB types from your numbers; send them in a NOTE to backend as before.
