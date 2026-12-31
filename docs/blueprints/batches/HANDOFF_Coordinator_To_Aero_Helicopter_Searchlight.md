<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the row
related-designs:
  - docs/designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — VA-3 VehicleLights (the searchlight group and its aim)
-->
# HANDOFF — coordinator → aero: the police helicopter's searchlight (`2026-12-31`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha. ⭐ Start: **after CE-13400** — the incident and stability come first (R-4473).

🔒 User, `2026-12-31`: *"and search light for helicopter."*

| row | what | done when |
|---|---|---|
| **CE-13411** | `VehicleLights` already has the Searchlight group (the helicopter class template) and its aim (`SearchAz` / `SearchEl`, ⏳ *not driven yet*). ⭐ Drive it: lit at night (darkness × the crew's job — the light rule), aimed at what the helicopter watches (`WatchOrbit`'s scene point, or the man it follows), written by the helicopter's brain owner on change (replicated 244) | rails; a night police-helicopter run: the beam lit and on the scene / the suspect; realism rows (never lit by day; the aim within a few degrees of the target) |

⭐ Current rows: [NOTE_Coordinator_To_Aero_What_Others_Do.md](NOTE_Coordinator_To_Aero_What_Others_Do.md). Mark the row `🟡 BUILDING` and push before code (R-4470). Report `NOTE_Aero_To_Coordinator_*`. ⛔ No submarines.
