<!--STATUS
state: LIVE
updated: 2026-12-20
current-answer: all
related-designs:
  - ../../designs/modern-front/DESIGN_Combat_Ugv.md — UG-1 now names the two DIS types (R-4421)
-->
# NOTE coordinator → backend + unreal-ig — the combat robots' DIS types (R-4421)

Dispatched at the commit that adds this file. FYI on top of the [backend](HANDOFF_Coordinator_To_Backend_Combat_Ugv.md) /
[unreal-ig](HANDOFF_Coordinator_To_UnrealIg_Combat_Ugv.md) UGV handoffs — it fills the one blank they left ("the DIS unreal-ig needs").

🔒 **User, `2026-12-20`:** *"for the UGV with machine gun. Do we have already a proper DIS type?"* · on the lean below: *"Agreed."*

| robot | DIS | read as |
|---|---|---|
| gun robot (7.62 mm MG, self-operated turret) | **`1.1.0.50.200.0.0`** | platform · land · country 0 · SISO 50 *Unmanned* · HROT 200 gun robot |
| kamikaze robot (carried charge) | **`1.1.0.50.201.0.0`** | … · HROT 201 kamikaze robot |

- **backend (CE-13067):** one `BuiltInDisTypes` row per type, in the air drones' style (`BuiltInDisTypes.cs:74-79`, air 50.200–202); the
  constants beside `DisCodes.LandCategory.Unmanned` (`DisCodes.cs:80`) so the generated `HrotDisCodes.g.h` carries them.
- **unreal-ig (CE-13073):** land 50 stays the shared robot body you already map (`786521b906`); subcategory 200 adds the MG turret driven by
  HROT's aim, 201 the charge (and its burst). Country 0: either side fields it — the side is the entity's force.
