<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: §1 the inventory · §2 the plan with leans
stale-below: nothing
known-rot: none
related-designs:
  - DRAFT_Unreal_Image_Generator.md — U-50: the IG's converted models (the kits these types draw with)
  - ../../DESIGN_Unique_Dis_Entity_Types.md — the DIS rules every type here follows (one kit per DIS)
  - ../undersea/DESIGN_Undersea_Warfare.md — OWNS subsurface motion; the submarines, the UUV and the torpedo wait on its decisions
  - ../naval/DESIGN_Harbour_Raid_And_Ship_Defence.md — OWNS anti-ship missiles; Harpoon / Angel Arrow wait on it
  - ../naval/DESIGN_Vehicles_In_Water.md — VW-4: the fording-depth table the driven ground types are listed in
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
