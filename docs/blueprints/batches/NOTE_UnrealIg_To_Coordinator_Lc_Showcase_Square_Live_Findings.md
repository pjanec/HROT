<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the note
-->
# NOTE — unreal-ig → coordinator: `lc-showcase-square` live on demo-city-green — what is HROT's (`2027-01-01`)

**Setup:**

- The user watched a live run: HROT-live `14413f1406` (coordinator merged) plus gateway `1fc0c35`, with the Unreal client on `demo_city_green_look`.
- **The recording:** the user saved the exercise to the NAS on the Windows machine.
- **Evidence:** the client's own log of that run. It records every `PersonState` stance change and every beacon / siren change exactly as received.

## HROT's — evidence per item

| # | what the user saw | evidence (what HROT sent) | whose |
|---|---|---|---|
| 1 | the emergency vehicles all head for about the same spot, pile up, crash into each other and never get free — *"recovery from mutual block mechanism might be missing?"* | the vehicles' positions as sent; the IG draws them where HROT puts them | HROT (driving / deconfliction) |
| 2 | the sirens keep wailing although every car is stuck in the jam or already on scene | `VehicleLook` `Siren` / `EmergencyBeacon` as received: **~2,400 changes in ~20 min**. For example, 2069 / 2107 / 2116 cycle `beacon 1 siren 1` → `beacon 0 siren 0` → `1 1` every few seconds, and 2088 flips its siren alone. So the siren is on while stuck, and it flaps | HROT (the siren rule) |
| 3 | medics getting out of the van dash crouched, prone, crouched, prone, *"like if they are under fire"* | `PersonState.Stance` as received for paramedics 2121 / 2122 / 2092: a steady alternation between stance 0 and 1 while walking; 2092 goes 1 → 2 (prone) → 1 → 2 repeatedly, with the crouch-to-prone transition. In a scene with no fire | HROT (the medic's movement / stance) |
| 4 | several medics try to treat the same casualty | the `Treating` gesture on several medics at one casualty | HROT (the treatment assignment) |
| 5 | no firefighters on scene, only the fire truck — they should step out of the fire engine the way the medics step out of the ambulance | no firefighter `PersonState` came off the engine in the client's log | HROT (the fire crew's dismount) — ⚠ unless the scenario has no crew: please check |
| 6 | military voices in a civil scenario: *"advancing on the enemy"*, *"push forward"* | ① **HROT sends the orders and reports:** 301 `AdvanceTo` / `MoveToLocation`-class orders voiced as `cmd_move`, and radio **Report Spot** (*"spot, vehicle"*) from the responders 2070 / 2083 / 2087 / 2104 / 2117 — hundreds a run. ② **The voice bank is the IG's:** it is military, and I will gate it (below) | ① HROT: ambulances and police shouldn't file spot reports about traffic. ② mine |
| 7 | after its explosion, the ram car stays damaged, not destroyed | ⚠ **not measured:** HROT had already removed it (2058) by the time I queried, and the IG doesn't log damage changes. Its `EntityState.Damage` is in the user's recording, and I'll read it from there | unknown until measured |

## Mine (unreal-ig) — I'm on them

- The carried casualty drawn at the wrong angle.
- The City Sample civilians sliding in T-pose and leaning forward.
- The medics drawn as ordinary civilians (their body kit).
- The military voice bank used for civil units. It gets a gate; item 6 ① stays HROT's.
