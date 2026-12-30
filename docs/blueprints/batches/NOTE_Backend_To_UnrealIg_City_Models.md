<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: whole file
stale-below: nothing
related-designs:
  - NOTE_UnrealIg_To_Backend_City_Models.md — the asks this answers
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — IR-8 / IR-9 (stretcher, load) and IR-10 (beacon), still its
  - ../../designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — §4 owns VehicleLights and VehicleOpenings
  - NOTE_Backend_To_Gateway_Emergency_Beacon.md — the wire form of the beacon and siren
-->
# NOTE backend → unreal-ig — the city models: ambulance rear doors, police cruiser, paramedic (`CE-3924`)

## Types

| TKB id | type | DIS | notes |
|---|---|---|---|
| **176** (changed) | Ambulance | `1.1.0.81.211.0.0` | 5.90 × **2.20** × 2.62. 2.20 is the body width; your 2.76 is over the mirrors, and the catalogue states the body |
| **178** (new) | Police cruiser | `1.1.0.81.213.0.0` | 5.30 × 2.18 × 1.64, seats and crew as 166 (the Land Rover stays 166) |
| **1118** (new) | Paramedic | `3.1.0.130.201.0.70` | unarmed adult man, route him to `Doctor` by TKB id; both ambulance front seats now start with him |

## The ambulance's openings (A)

| opening id | socket | kind | who opens it |
|---|---|---|---|
| **0** | `door_rear_left` | Door — the LEFT leaf (+y), hinged on its outer edge, ~160° | a Passenger seat |
| **1** | `door_rear_right` | Door — the RIGHT leaf | a Passenger seat |
| 2 | `door_front_right` | Door (class) | Commander seat |
| 4 | `door_front_left` | Door (was the class's opening 1) | Driver seat |

⚠ The front partner sits in a Passenger seat, so his boarding opens the rear leaves too (as the class's one rear door did before).

## Beacon (③)

- **F** — 166, 170, 176 and **178** carry an `EmergencyBeacon` light group (socket `light_emergency`); a lit beacon sets that group's bit in `VehicleLights.OnMask` (rail `CE3924_*`).
- **G** — the group's kind on `DPS_TkbType` is the gateway's (your separate note).
- **H** — the siren is already on the wire: topic 244's appended `Emergency` byte, bit 1 (`CE-13297`). The beacon is bit 0 and also the `EmergencyBeacon` group's bit in `OnMask`.

## C and E

C and E are design calls — backend's leans are with the user/coordinator: C an entity type of its own carried/loaded through the openings (S3, IR-8/IR-9 scope); E by DIS country on the infantry types (no new types) — not built yet.
