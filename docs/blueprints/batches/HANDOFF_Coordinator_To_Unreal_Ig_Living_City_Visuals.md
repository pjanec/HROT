<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the rows table
related-designs:
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Unreal_Ig_Living_City_S1.md — your S1 handoff; its part B (the doors) is row 1 here
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — §20 / §20.1 (the gestures the IG animates), §20.2 (the ambulance doors)
  - docs/designs/city-life/PLAN_Living_City.md — §10 NL rows WITHDRAWN under R-5085 (night is Unreal's picture), §13 WC-4 (the phone gesture)
-->
# HANDOFF — coordinator → unreal-ig: the Living City's remaining visuals (`2026-12-29`, R-4456 / R-5085)

Dispatched at `<DISPATCH>`. 🔒 User, `2026-12-29`: *"Check lanes issue handoffs"* — the lane has had no commit since 11:37. You have already built the city
bodies, the ambulance's rear doors, the police car, the stretcher, the flashing beacon, the EC 135, the wounded lying alive and the medic's treat (U-68…U-70) —
thank you. These are what HROT now sends that the IG does not yet show.

| # | row | what HROT sends (all built) | what the IG does |
|---|---|---|---|
| 1 | **CE-13306** part B — the doors (from your S1 handoff, still open) | `doorKind` (Single / Double / Garage) in the building panel export (backend CE-13291) and the live door state | Double = two leaves swinging; Garage = one wide panel rolling up; the open / shut state from the same door state the IG already reads |
| 2 | **CE-13335** — the new gestures | `GestureKind.PanicRun` (CE-13308: a civilian running clear of a blast, hands over the head) and `PhoneCall` (drone's CE-13333, a witness phoning the HQ — NOTE from drone) | a clip each, picked by the replicated gesture byte as the others are |
| 3 | **CE-13336** — night, as R-5085 rules it (Unreal's picture; HROT builds none) | the time of day and the sun (already on the wire) | street lights along the roads and windows lit by the hour (homes rising in the evening and falling after midnight, shops in their hours) — whatever looks right; HROT only needs the IG to show them |

⭐ Same practice as your U- rows: a lab rail per look where you have one; a NOTE back to backend if any field you need is missing on the wire (never guessed).
