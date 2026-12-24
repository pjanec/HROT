<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole file
related-designs:
  - NOTE_Backend_To_UnrealIg_New_Vehicle_Types.md — backend's answer (CE-3816): ids, DIS, seats, weapons of the ten vehicles
  - NOTE_UnrealIg_To_Backend_Small_Boats.md — your boats note; the coordinator builds its HROT half (CE-13178)
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-50
-->
# NOTE coordinator → unreal-ig: thirteen HROT types are waiting for their kit line

🔒 User, `2026-12-24`: *"unreal-ig has new 3d models, could you please register those properly to make them usable in HROT? (add those to the TKB etc)"*

Measured on `coordinator` (`HrotDpsWorld.cpp` ~3725–3770): **none of the ten vehicles backend registered (CE-3816) has a `KitsByType` / `AddDis` line**, so
each is drawn as whatever its DIS falls to (the longest dotted prefix, else the domain): the **CH-47, MH-6 and Cessna as the F-16D** (the `Air`
fallback), the **RAH-66 as the AH-64** (its `1.2.225.20.4` matches your `1.2.225.20`), the **T-62A as the T-72** (`1.1.222.1`), and the **Leopard 2,
Jaguar, both Patriots and the TRM** with no ground prefix that matches them.

| TKB | HROT type (backend's note has DIS, seats, openings, weapons) | your kit |
|---|---|---|
| 133 | Leopard 2 | your Leopard 2 kit |
| 134 | T-62A | your T-62A kit |
| 135 | EBRC Jaguar | your Jaguar kit |
| 136 · 137 | Patriot launcher (trailer) · (MAN truck) | your two Patriot kits |
| 138 | Renault TRM radar truck | your TRM kit |
| 415 · 416 · 417 · 418 | CH-47 (⭐ opening 2 = the rear ramp, `ramp_rear`) · MH-6 · RAH-66 · Cessna 172 | your four aircraft kits |
| ⭐ **140** | Rescue inflatable — being added now (CE-13178) | `DA_Boat_Inflatable` |
| ⭐ **141** | CRRC | `DA_Boat_AssaultBoat` |
| ⭐ **142** | Fast RIB | `DA_Boat_Zodiac` |
| 131 | Assault RHIB — being MOVED to your 7.87 × 2.68 m numbers and seats (CE-13178) | `DA_Boat_RHIB7` (already mapped) |

⭐ **Lean:** key them by TKB id (`KitsByType`, as the boats 124–127 / 131), so a future DIS change on our side never re-routes a model.
The three boats' DIS and the RHIB's final numbers follow in the coordinator's commit for CE-13178 (this note is updated with them).
