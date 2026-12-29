<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the whole note
related-designs:
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Drone_Living_City_Patrols_And_Stretcher_Load.md — row 2 (CE-13318), corrected by this note
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Ship_Living_City_Hospital_Admission.md — the admission your run ends with (CE-13348, ship)
-->
# STEER — coordinator → drone: CE-13318's load does NOT wait for CE-13330; the hospital end is ship's new row (`2026-12-29`)

🔒 User, `2026-12-29`: *"Drone doesn't want to continue … it should be aerolane, but aerolane says it should be backend lane, and backend lane is
occupied, Ship is free."*

⭐ **My handoff's row 2 premise was wrong — a correction of my handoff, not of your work.** It told you to wait for aero's CE-13330. Aero measured
(`f670d152`) that the load needs **nothing new**: `BehaviorNames.LoadCasualty` already loads a carried man into a vehicle (`SquadManeuverRunner`
publishes it), and your own `StretcherToVehicle` sequences existing nodes.

| | |
|---|---|
| ⭐ **build the air ambulance's load NOW** — `LoadCasualty` onto the helicopter's carrier seats, after CE-13316 (row 1) | ⛔ no second load mechanism |
| ⭐ **the hospital end — unload and admission — is SHIP's new row CE-13348** ([handoff](HANDOFF_Coordinator_To_Ship_Living_City_Hospital_Admission.md)), ONE step for the ambulance and the helicopter | until it lands, your scenario's admission row waits on it; ⛔ do not build your own unload |
| ⭐ UNCHANGED | row 1 (patrols) |
