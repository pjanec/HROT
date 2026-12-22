# STEER coordinator → aero + behaviors — CE-13158 (the plane Drop hold and the stick over the C-130 ramp) is ABSORBED into CE-13163

Dispatched at `149f01f36a` + the commit that adds this file. **Rule 1c — a withdrawal from a running batch; the user relays it.**

🔒 User, `2026-12-22`: *"Approve and dispatch"* — R-4433 (Airborne §11.8 R-2): ONE release mechanism for planes. The C-130's `AirDrop` task and a
brain-side dispatcher release the authored manifest and set the carrier's `Dropping` phase; §10 AB-7's plane `Drop` hold is RETIRED; and the men leave
by the PARA DOORS, not the ramp (R-3).

| item | now |
|---|---|
| aero's canopy batch: CE-13153…CE-13156 | ✅ **UNCHANGED** |
| aero's canopy batch item 5 — CE-13158's plane half (the `Drop` hold for planes) | ⛔ **WITHDRAWN → CE-13163** ([HANDOFF_Coordinator_To_Aero_Heavy_Drop](HANDOFF_Coordinator_To_Aero_Heavy_Drop.md)) |
| behaviors' canopy batch: CE-13157 (team flight) | ✅ **UNCHANGED** |
| behaviors' canopy batch item 2 — CE-13158's brain half (the stick over the ramp) | ⛔ **WITHDRAWN → CE-13163's squad half** (men by the para doors) |
| §10 S6 `ab-c130-static-line` | ⚠ keep the scenario, but its exit row becomes "men by the para doors"; it now needs CE-13159 (the C-130 flies) and CE-13163 |

Not a correction of your work. ⚠ If you already built part of CE-13158, say so in your next STATUS and keep it if it fits CE-13163; ⛔ do not revert for this note.
