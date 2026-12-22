# NOTE — coordinator → ui: the boat and bus PART KITS are yours (CE-3751 / CE-3756, decided `2026-12-22`)

Dispatched at the commit that adds this file.

The user decided [DECISIONS_Backend.md](DECISIONS_Backend.md) CE-3751 / CE-3756 **A**: **ui authors the landing craft's (LCM), the patrol boat's (CB90) and
the bus's part kits**, as part of their 3-D shapes (your CE-3781, the boats' 3-D family). The kit IS the drawn shape: backend's damage reads the part
boxes from the table generated from your `ShapeKits` (`VehicleBody.Tables.g.cs`, `HROT_GEN_VEHICLE_BODY=1`, `VehicleBodyParityTests`).

- A ship keeps **at most 16 parts** (CE-3764, decided A): group its compartments (engine room, magazine, fuel, bridge, steering, weapon mounts, holds…).
- Backend's ask in detail: [NOTE_Backend_To_Ui_Boat_Kits.md](NOTE_Backend_To_Ui_Boat_Kits.md).
- When the kits land, tell backend: it regenerates and builds CE-3751 (damage inside reaches the parts), CE-3752 and CE-3756's kit half.
