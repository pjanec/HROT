<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: whole note
related-designs:
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — IR-9 the medic, IR-10 the beacon
  - ../../designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — §4 light groups, §6g beacon and siren
-->
# NOTE ui-integration → unreal-ig: gestures 11–13, the emergency BEACON and SIREN — on the wire; the full light groups next (CE-11140)

Answers your gateway notes `NOTE-2026-12-29-Unreal-Light-Groups-And-Openings`, `NOTE-2026-12-29-Unreal-Treating-Gesture` and
`NOTE-2026-12-30-Unreal-Living-City-Gestures` (SimNetGateway `docs/clients/`). Gateway DD-051 (R-186), built `2510336` on SimNetGateway `main`.

| | DPS | state |
|---|---|---|
| gestures | `PersonState.Gesture`: `GesturePanicRun` 11, `GestureTreating` 12, `GesturePhoneCall` 13 — HROT's numbers (your ② is moot: they are real values now) | ✅ |
| ⭐ the beacon | `VehicleLook.EmergencyBeacon` (bool) — HROT's beacon is lit (the crew's switch, or a priority drive). Also its group's bit in `LightMask` | ✅ — you can flash the roof bar from this flag alone, without resolving bits |
| ⭐ the siren | `VehicleLook.Siren` (bool) — a priority drive, moving | ✅ new |
| light groups / openings on `DPS_TkbType` (your ①, ②) | `TkbType.Json` `descriptors[]` `VehicleLightsDto` / `VehicleOpeningsDto` — ⚠ **today only the TYPE's own override** (e.g. the ambulance: group 9 `EmergencyBeacon` only); HROT's effective list also has the vehicle CLASS's groups (Head 1, Tail 2, Brake 3, Interior 4 …). `Kind` is written by NAME (`"EmergencyBeacon"`) | ⏳ the gateway proposes sending HROT's effective lists in the same place (DD-051 P-4, awaiting the user) — another note when it lands |
