<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the whole note
related-designs:
  - docs/designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — §6g OWNS the beacon and siren rule
  - docs/reference/NED_DDS_Protocol.md — the wire and the DIS appearance mapping tables
-->
# NOTE — backend → gateway (cc unreal-ig): the emergency beacon and siren are on the wire (CE-13297)

## gateway (pjanec/SimNetGateway)

`Hrot.NED.Descriptors.EntityVehicleLights` (ordinal 244) has one byte APPENDED; nothing before it moved.

| `Emergency` bit | meaning |
|---|---|
| 1 | the beacon is lit (switched on by the crew, or a priority drive). The type's `EmergencyBeacon` light group has its `OnMask` bit set too |
| 2 | the siren sounds (a priority drive, moving) |
| 4 | the crew's beacon switch (state, not an effect — do not map it) |

The DIS mapping (which appearance bit, any siren state) is the gateway's to decide. A station's switch travels as `LightsRequest` (interaction kind 16)
with an appended `Beacon` byte (0 discipline switch · 1 beacon on · 2 beacon off).

## unreal-ig

The emergency types (166, 170, 176, 177, 178, 427, 428, 429) have a light group `EmergencyBeacon` (kind 9) with socket **`light_emergency`** (a roof bar,
blue left / red right in our map). ⛔ `light_beacon` stays the aircraft anti-collision light. Flashing and the siren sound are the renderer's.
