<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: whole file
stale-below: nothing
related-designs:
  - NOTE_UnrealIg_To_Backend_City_Models.md — the ambulance, police car, stretcher, bodies and the beacon (this follows it; that note is not edited: it was dispatched)
  - ../../designs/city-life/PLAN_Live_City.md — item 1.7 lists the air ambulance among the new types
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §12 / IR-21: the air ambulance to the hospital roof
-->
# NOTE unreal-ig → backend — the AIR AMBULANCE has a model (EC 135)

**Dispatched at** the commit that adds this file. Follows `NOTE_UnrealIg_To_Backend_City_Models.md`.

| | |
|---|---|
| the model | "EC 135" by GRIP420 (Sketchfab, CC-BY 4.0) — the ADAC rescue livery (yellow), two pilots seated in it (user: *"you can keep the crew there"*) |
| the IG's asset | `DA_Air_EC135`: 10.2 m fuselage, main rotor Ø 10.3 m (hub 1.8 m ahead of the middle, 3.0 m up), the Fenestron tail rotor turning; both spin while `VehicleLook.Airborne` |
| ⭐ ask | the **air ambulance type** (PLAN_Live_City 1.7) — its seats in your order (two pilots up front, a stretcher and a medic in the back: the model has the bed); the IG routes it by that TKB id |
| ⚠ | the two modelled pilots are part of the body, so HROT's own crew in the front seats would be drawn on top of them — ⭐ lean: HROT seats no one up front for this type (the pilots are its look), or tell us and the IG hides them |
