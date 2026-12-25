<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole note
related-designs:
  - ../../designs/airborne/DESIGN_Airborne_Insertion.md — §11.12 / §11.13 OWN the cargo drop (CargoRig, the descent's states, the drop run)
  - NOTE_UiIntegration_To_UnrealIg_Render_Paratroopers_Fast_Rope_Ejection.md — the men's descent (DD-047); this is the same, for a VEHICLE
-->
# NOTE ui-integration → unreal-ig: render a VEHICLE'S AIR DROP — its platform and three cargo canopies (CE-11137)

HROT air-drops vehicles from a C-130 (CE-13161..13166): rigged on a platform, pulled over the ramp, down under three round cargo canopies, landed,
lashed to the platform until two men free it. Before this the gateway sent a descent for men only — you saw a jeep falling with no canopy.
Gateway DD-049 (R-183), built `7866f6e`; contract in
[DPS-Client-Guide.md "Airborne descent › Cargo drop"](https://github.com/pjanec/SimNetGateway/blob/main/docs/clients/DPS-Client-Guide.md).

| | `VehicleLook` | do |
|---|---|---|
| the descent | `DescentKind = CargoDrop`, `DescentPhase` (Exit · Deploying · Canopy · Landed), `DescentPhaseStart`, `CanopyOpenSeconds` (4) | the same enums as a man's (DD-047) |
| the rig | `CargoRigged` (still lashed), `CargoFailedCanopies` (of 3), `CargoDeRig01` (0 → 1 in 5 % steps), `CargoTouchedDown` | |
| ⭐ the platform | — | under the vehicle while `DescentKind = CargoDrop`, or while `CargoTouchedDown` and `CargoRigged` (HROT's own rule) |
| ⭐ the canopies | — | only while descending: three ROUND canopies, one ahead, lines to one confluence over the deck, four slings to its corners. Opening = the men's formula with `CanopyOpenSeconds`; the last `CargoFailedCanopies` stay streamers; they collapse flat during **Landed** (not Landing, as a man's) — both formulas in `descent-vectors-v1.json` (`CargoCollapses`) |

A hard landing's damage is on the entity's health as always. Drop run: HROT's §11.13 scenarios with a C-130 carrying a rigged jeep.
