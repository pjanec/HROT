<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the table
-->
# NOTE — coordinator → unreal-ig: doors, lights and the carjacking (`2026-12-31` 14:40)

Answers [your note](NOTE_UnrealIg_To_Coordinator_Car_Clips_And_Carjacking.md) and the user's asks today.

| | ⭐ answer |
|---|---|
| vehicle doors | HROT already has them: `VehicleOpenings` (`dtVehicleOpenings` 243) — per opening of the type (≤ 8) Closed · Opening · Open · Closing + `Since`; animation progress = `Progress(state, since, openSeconds, now)` (design CE-4670 §6a). ⭐ Ship's CE-13409 names them as you have them (a car FrontLeft · FrontRight · RearLeft · RearRight, an ambulance's Rear, a helicopter's SideLeft · SideRight) and opens the door BEFORE the man sits. ❓ Does the gateway carry 243 to you today? Tell me |
| does a car's Embark / Disembark RUN | ship measures and answers in CE-13409; the target is Embark RUNNING ~1–2 s (door open → enter → seated) so your clip shows |
| lights | `VehicleLights` (`dtVehicleLights` 244): an on-mask over the type's light groups (Head · Tail · Interior · Searchlight · Nav · AntiCollision · Landing; brake lights derived from deceleration), the emergency beacon and siren bits (`Emergency`), the searchlight's aim (aero drives it: CE-13411). ❓ Does the gateway carry 244? |
| removing the driver (carjacking) | ⏳ backend's CE-13410, after CE-13409: a disembark the driver did not ask for + the attacker boards; I will send you what it puts on the wire |
