<!--STATUS
state: LIVE
updated: 2026-12-27 (§3 CE-3908 the fire truck and the five ships)
current-answer: §1 the inventory · §2 the plan with leans · §3 as built: the fire truck and the five ships (CE-3908)
stale-below: nothing
known-rot: none
related-designs:
  - DRAFT_Unreal_Image_Generator.md — U-50: the IG's converted models (the kits these types draw with)
  - ../../DESIGN_Unique_Dis_Entity_Types.md — the DIS rules every type here follows (one kit per DIS)
  - ../undersea/DESIGN_Undersea_Warfare.md — OWNS subsurface motion; the submarines, the UUV and the torpedo wait on its decisions
  - ../naval/DESIGN_Harbour_Raid_And_Ship_Defence.md — OWNS anti-ship missiles; Harpoon / Angel Arrow wait on it
  - ../naval/DESIGN_Vehicles_In_Water.md — VW-4: the fording-depth table the driven ground types are listed in
  - ../naval/DESIGN_Water_And_Boats.md — OWNS the boats' hull model (HullParamsDto, NavalMotion) the five ships of §3 use
  - ../weapons/DESIGN_Flame_Weapons.md — OWNS the fire engine (170) and the firefighter (1117); §3 only re-sizes them to the IG's models
-->
# Unreal-IG models → HROT types: the inventory and the plan *(CE-3878, backend, `2026-12-25`)*

This covers the two unreal-ig notes, [New_Vehicle_Models](../../blueprints/batches/NOTE_UnrealIg_To_Backend_New_Vehicle_Models.md) (10 kits) and
[Usvs_Drones_And_Vehicles](../../blueprints/batches/NOTE_UnrealIg_To_Backend_Usvs_Drones_And_Vehicles.md) (26 kits). It answers which models already have a type,
which need only data, and which need machinery HROT does not have.

## 1. Inventory — measured `2026-12-25` (`TkbEntityTypes.cs`, `NedTkbCatalog.cs`, `VehicleFordingDepths.cs`, grep + `scripts/cbm.sh search_code`)

| group | models | state |
|---|---|---|
| ✅ typed by CE-3816 (backend, `2026-12-23`) | Leopard 2 (133), T-62A (134), Jaguar (135), Patriot trailer / MAN truck (136 / 137), TRM radar truck (138), CH-47 (415), MH-6 (416), RAH-66 (417), Cessna 172 (418) | DIS sent: [NOTE_Backend_To_UnrealIg_New_Vehicle_Types](../../blueprints/batches/NOTE_Backend_To_UnrealIg_New_Vehicle_Types.md) |
| ✅ typed by CE-13187 (coordinator, `2026-12-24`) | Magura V5 / V3, Sea Baby (144–146), FFG-7, Type 054A (147 / 148), Puma (149), T-72B3 (150), EQ240 (151), HEMTT (152), Tigr (153), M-ATV (154), Foxhound (155), S-400 (156), Orion-E, Chaklun, P1-SUN (420–422), Su-75 (423), UH-1Y (424), V-22 (425) | DIS sent: [NOTE_Coordinator_To_UnrealIg_Usvs_Drones_And_Vehicles](../../blueprints/batches/NOTE_Coordinator_To_UnrealIg_Usvs_Drones_And_Vehicles.md) |
| ✅ data the types carry | USV and frigate draughts are the IG's water lines (0.28 / 0.26 / 0.47, 4.7 / 5.2 m; `StrikeUsv`, `Frigate`). The mass leans are taken as the IG gave them. Every driven tracked type has a fording depth | — |
| ⭐ a data gap (fixed here) | three driven WHEELED types took the 0.3 m class default: HEMTT, TRM truck, EQ240 | → §2 row 1 |
| ⛔ need machinery HROT lacks | Type 209 and the generic submarine, the Sea Trident UUV, the 533 mm torpedo (Subsurface: there is no `LocomotionClass` for it, and no depth motion) · Harpoon, Angel Arrow (no anti-ship munition) | → §2 rows 2–3, DECISIONS_Backend |
| ⛔ no type, by choice | the D77-TC Pelican (a fictional game vehicle) | → §2 row 4 |

## 2. The plan

| # | what | lean | state |
|---|---|---|---|
| 1 | fording depths for HEMTT 1.22 m (published 48 in), TRM 1.2 m, EQ240 0.9 m (the 2.5 t 6×6 class; no published EQ240 figure) | data only: one line each in `VehicleFordingDepths` (VW-4 still to be confirmed) | ✅ built, rail `NedTkbBuilderCombatTests.CE3878_*` |
| 2 | the submarines, the UUV, the torpedo as entities | **wait** for `DESIGN_Undersea_Warfare` US-1…US-16 (the user's decisions). A type now would be a surface hull that cannot dive, which is worse than none | DECISIONS_Backend CE-3878 |
| 3 | Harpoon / Angel Arrow / the torpedo as MUNITIONS | **wait** for `DESIGN_Harbour_Raid_And_Ship_Defence` (owns anti-ship missiles). The IG's munition kinds map by munition type id once a weapon fires them | DECISIONS_Backend CE-3878 |
| 4 | the Pelican | **no type**: it is fictional and no scenario needs it. Revisit only if the user wants a show piece | DECISIONS_Backend CE-3878 |

Rejected: register the submarines as Surface hulls now, so the IG can draw them. They would sail surfaced for ever, and the DIS they took would later have to mean
a diving boat. A TKB type is a permanent wire value, and one type has exactly one DIS (R-1068), so the type waits for the motion.

## 3. As built — the fire truck and the five ships *(CE-3908, backend, `2026-12-27`)*

From [Fire_Truck](../../blueprints/batches/NOTE_UnrealIg_To_Backend_Fire_Truck.md) and [Tankers_Feeder_Patrol_Boats](../../blueprints/batches/NOTE_UnrealIg_To_Backend_Tankers_Feeder_Patrol_Boats.md).
Both notes use HROT's frame (y LEFT), so no coordinate is negated; a note's seat z is the HIPS, a `Stand` seat is the FEET (hips − 0.95).

| TKB | type | DIS | hull / size | crew and guns |
|---|---|---|---|---|
| 170 | `Truck_FireEngine` (kept, re-sized) | `1.1.0.7.210.0.0` | 7.27 × 2.64 × 2.89 | 4 passengers + driver (1.22, 0.49, 1.78); monitor pivot (0.98, 0, 2.6) |
| 171 | `Ship_SuezTanker` | `1.3.0.82.200.0.0` | 322 × 40, draught 14.0, top 39.9; 7.7 m/s, 0.8°/s | bridge crew of two (⚠ placed by backend, x −132) |
| 172 | `Ship_Tanker` (VLCC-like) | `1.3.0.82.201.0.0` | 303.3 × 49.5, draught 19.0, top 49.8; 7.7 m/s, 0.7°/s | bridge crew of two (⚠ x −108) |
| 173 | `Ship_Coaster` (container feeder) | `1.3.0.81.200.0.0` | 64 × 14, draught 5.0, top 14.2; 6.2 m/s, 3°/s | bridge crew of two (⚠ x −22) |
| 174 | `Boat_Patrol18` | `1.3.0.7.201.0.0` | 18 × 5.5, draught 1.72, top 7.4; 15.4 m/s, 15°/s | coxswain, bow gunner; turret 0 ring (6.09, 0, 2.90), bore +0.26, muzzle 1.64, ±150° |
| 175 | `Boat_PatrolM21` | `1.3.0.7.202.0.0` | 22 × 5.4, draught 2.22, top 7.7; 15.4 m/s, 12°/s | coxswain, bow gunner, aft gunner (yaw 180); turret 0 ring (8.88, 0, 2.61); turret 1 aft (−8.55, 0, 2.59), 30°…330° |

The guns are one 12.7 mm M2-class mount each (`Hmg`), the patrol boats' family `CombatBoat` (a turret). The merchants draw as `SmallShip` until they have kits
(two new class rows: `DryCargoShip` 1.3.*.81, `Tanker` 1.3.*.82). ⚠ SISO's subcategories for 81 / 82 are not in the repo, so 200 / 201 are HROT's; the patrol
boats take country 0 (no navy is named). The IG draws the M21's aft gun fixed (a kit turns one turret); HROT turns it.
Rail `NedTkbBuilderCombatTests.CE3908_*`; scenarios `nv-tanker-holds-course`, `nv-patrol-boat-engages`.
