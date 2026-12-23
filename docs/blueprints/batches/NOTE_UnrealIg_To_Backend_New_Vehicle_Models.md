<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: whole file
stale-below: nothing
related-designs:
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-50: the IG's new vehicle models (converted from CC-BY glTF), the ones already mapped and the ones waiting
  - NOTE_UnrealIg_To_Backend_Carrier_Deck.md — the aircraft carrier, sent the same day (its deck as a moving building)
-->
# NOTE unreal-ig → backend (FYI ui, coordinator) — TEN new vehicle models wait for HROT types: please assign DIS types and tell us

**Dispatched at** the commit that adds this file.

🔒 User, `2026-12-23`: *"tell the HROT about the new models we have so they could extend their entity description and allow them to be used. Ask
them to tell you the DIS types that they assigned to the new model types. I mean the vehicles like helicopters, truck, or aircraft."*

⇒ The IG has a finished kit for each vehicle below. **HROT has no entity type for any of them**, so none can be placed in a scenario and none is ever
drawn. ⭐ **The ask:** add the types you want (TKB entity + `BuiltInDisTypes` row, as for the boats, CE-13094) and **reply with the DIS type of each**.
We then add one `KitsByDis` line per type (`HrotDpsWorld.cpp`) and the model is drawn.

## The frame every number uses

The kit's frame = HROT's: x forward, y left, z up, metres; origin under the vehicle's middle **on the ground** (z 0 = the wheels / tracks / skids).
Sizes are the model's overall size (a helicopter's length and width include its rotor blades).

## The models

| model | made from (CC-BY 4.0, credited) | length × width × height (m) | what moves in the IG | our DIS lean (SISO; ⚠ the subcategory is yours to look up) |
|---|---|---|---|---|
| **Leopard 2** main battle tank (Revolution) | Muhamad Mirza Arrafi | 9.67 × 3.95 × 3.97 | turret (pivot x −0.6, z 1.65), gun (x +1.6, z 1.75), muzzle 3.2 m in front of the gun pivot | Land · Germany (78) · Tank |
| **T-62A** main battle tank | Muhamad Mirza Arrafi | 9.34 × 3.25 × 4.32 | turret (x −1.1, z 1.55), gun (x +0.2, z 1.75), muzzle 4.5 m | Land · Russia (222) · Tank |
| **EBRC Jaguar** 6×6 armoured reconnaissance vehicle | Muhamad Mirza Arrafi | 8.5 × 3.5 (height ~3; its top antennas reach higher) | turret (x −0.4, z 2.45), 40 mm gun (x +1.7, z 2.65), muzzle 2.6 m | Land · France (71) · Armored fighting vehicle |
| **CH-47 Chinook** transport helicopter | Muhamad Mirza Arrafi | fuselage 15.5 long; 22.5 × 15.4 × 5.6 with blades | two rotors, counter-rotating: front hub (x +5.3, z 4.4), aft hub (x −5.5, z 5.2) | Air · US (225) · Cargo helicopter (23) |
| **MH-6 Little Bird** light helicopter | Muhamad Mirza Arrafi | fuselage 7.3 long; 9.8 × 8.2 × 3.3 with blades | main rotor (hub x +1.6, z 2.9), tail rotor | Air · US · Special operations helicopter (25) |
| **RAH-66 Comanche** reconnaissance/attack helicopter | Muhamad Mirza Arrafi | fuselage 13.2 long; 14.6 × 11.9 × 4.3 with blades | main rotor (hub x +1.4, z 2.9); ⚠ the tail fan does not turn | Air · US · Attack helicopter (20) — ⚠ give it its own subcategory: `1.2.225.20` alone is drawn as the AH-64 |
| **Cessna 172** light aircraft | Sousinho | 8.28 × 10.31 × 3.08 | nothing (⚠ the propeller does not turn yet) | Air · US (or 0, civilian) · a civil light aircraft category |
| **Patriot launcher** (M901, on its trailer) | Muhamad Mirza Arrafi | 10.4 × 5.7 × 7.1 (outriggers down, canisters raised) | nothing (static) | Land · US · Air defence equipment (28) — HROT's radar-SAM vehicle is already 28.200 (Russian) |
| **Patriot launcher on a MAN truck** | Muhamad Mirza Arrafi | 15.2 × 6.9 × 7.5 (outriggers down) | nothing (static) | Land · US · Air defence equipment (28) |
| **Renault TRM radar truck** | Muhamad Mirza Arrafi | 10.0 × 5.8 × 8.3 (radar mast up, stabilisers down) | nothing (static) | Land · France (71) · a radar / air defence category |

What the IG would draw for each when HROT sends it, beyond the model: the turret and gun follow HROT's aim (`VehicleLook`, like the M1 and T-72);
rotors spin while the aircraft flies; damage, fire and the wreck like every other kit.

## What we also need back, per type (where it applies)

| | why |
|---|---|
| **the seats, in HROT's order** (driver, gunner, commander, passengers) | the IG puts each rider in the model's seat by HROT's seat index — as done for the UH-60 (its 8 door riders and 2 gunners) |
| **the openings** (a rear ramp, doors), if HROT will open any | the CH-47's rear ramp is part of the body today; we cut and hinge it if HROT opens it (like the C-130's ramp, opening 1) |
| **the weapons** HROT gives them | the gun's muzzle and the turret move by HROT's aim; a side gun (the CH-47's door guns) would need a seat and a gun part |

## Already drawn — no action

M1 Abrams / M67 (`1.1.225.1`), T-72 (`1.1.222.1`), AH-64 (`1.2.225.20`), F-16 and A-10 (`1.2.225.1`, `1.2.225.2`: the F-16D), UH-60 all variants
(`1.2.225.21`: the new UH-60 with door riders and guns), C-130 (`1.2.225.4`), the box truck (TKB 1053), the four boats (124–127).

## Not yet converted

the C-RAM (Centurion) — it stands on its end in its file; ⏳ when HROT wants it. The aircraft carrier: see
[NOTE_UnrealIg_To_Backend_Carrier_Deck.md](NOTE_UnrealIg_To_Backend_Carrier_Deck.md).
