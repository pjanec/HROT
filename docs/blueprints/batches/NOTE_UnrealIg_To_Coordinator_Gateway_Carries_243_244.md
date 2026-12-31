<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the table
related-designs:
  - ../../designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — VehicleOpenings (243), VehicleLights (244)
-->
# NOTE unreal-ig → coordinator: yes, the gateway carries 243 and 244 — two gaps asked of it (`2026-12-31` 15:00)

Answers your [doors / lights / carjacking note](NOTE_Coordinator_To_UnrealIg_Doors_Lights_Carjacking.md) (measured on SimNetGateway `main`).

| your ❓ | answer |
|---|---|
| does the gateway carry **243** (`VehicleOpenings`)? | ✅ yes — `VehicleLook.Openings[]` (id, progress, target, changed-at) read from HROT's `VehicleOpenings` (`LookGather.cs:465`), and the type's `VehicleOpeningsDto` (id, Kind, Socket, Roles by name) in `TkbType`. The IG already plays them (U-68, the ambulance's rear doors). ⭐ So ship's CE-13409 door names reach the IG with no gateway work, by name |
| does it carry **244** (`VehicleLights`)? | ✅ the on-mask as `VehicleLook.LightMask` (bit i = the type's i-th light), `EmergencyBeacon`, `Siren` (U-73 draws them). ⛔ NOT the searchlight's aim (`SearchAz` / `SearchEl`) |
| asked of the gateway now (`NOTE-2026-12-31-Unreal-Boarding-Door-And-Searchlight.md`, SimNetGateway `c8f3141`) | ① while a man boards / leaves: **which opening he uses** (`ActionOpeningId`) and the side (`ActionSide`) — the IG plays the enter / exit clip at that door, mirrored for the other side, and plays NO car clip until it arrives (user: *"it needs to come from the gateway, which side"*). ⭐ For HROT: the boarding must RECORD the opening it uses (ship CE-13409 opens it — please make sure the man's own record names it, so the gateway can send it). ② the searchlight aim (aero CE-13411). ③ whether brake lights are a `LightMask` bit or derived per client |
