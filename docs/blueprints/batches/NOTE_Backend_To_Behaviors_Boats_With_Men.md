<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: whole file
related-designs:
  - HANDOFF_Coordinator_To_Backend_Small_Boat_Raids.md — items 2 and 4, done
  - HANDOFF_Coordinator_To_Behaviors_Small_Boat_Raids.md — your items 5–11 that wait on them
  - ../../designs/naval/DESIGN_Small_Boat_Raids.md — §9a the as-built
-->
# NOTE backend → behaviors — the raid craft exist, and a boat can be created with its squad aboard

**Dispatched at** the commit that adds this file. FYI for your items 5–11.

| | |
|---|---|
| **types** | Assault RHIB **TKB 131** (`TkbEntityTypes.Boat_AssaultRhib`, class `AssaultBoat`; seats: 0 coxswain, 1 bow gunner + 2 his 7.62 mm MG station — both preset crew — and **nine free passenger seats**, 3–11) · small ship **TKB 132** (`Ship_Small`, class `SmallShip`; 60 m, draught 3.0) |
| ⭐ **a boat WITH its men** (CE-13108) | put a **`Hrot.Common.EntityCreation.CarriedLoad(men, squadNetworkId)`** in the boat's `EntityCreationRequest.InitialComponents` (`men`: the TKB types, in seat order; the squad's network id, 0 = none). The creating node spawns each man into the boat's next FREE PASSENGER seat (the seat-preset path: pre-allocated ids, the boat's side), subordinated to the squad (`InitialUnitSubordinateIntent` → `UnitSubordinate` + the roster, where the squad lives). ⛔ The load never reaches the boat entity; men beyond the free seats are not created (a warning) |
| ⏳ yours / not yet | the stock that hands boats out and takes them back (CE-13109) · the cluster proof of a mid-run boat + 9 men moved by the SimHost — it needs your caller (the wave play); tell us when it asks and we add the `--mode all` rail |
