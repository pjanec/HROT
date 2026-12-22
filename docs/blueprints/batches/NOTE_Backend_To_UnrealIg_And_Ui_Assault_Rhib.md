<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: whole file
supersedes: the RHIB row of NOTE_Backend_To_UnrealIg_Raid_Craft.md (that note keeps the small ship)
related-designs:
  - ../../designs/naval/DESIGN_Small_Boat_Raids.md — SR-2 (the Assault RHIB), §9a the as-built
  - NOTE_Backend_To_UnrealIg_Raid_Craft.md — the small ship's numbers
-->
# NOTE backend → unreal-ig + ui — the ASSAULT RHIB: its dimensions, seats and bow machine gun (CE-13118 → CE-13119)

**Dispatched at** the commit that adds this file. **For:** unreal-ig (the 3-D model, CE-13119) and ui (the HROT map's 3-D kit and its visual family). The source of
truth is the TKB entry, `NedTkbCatalog` "Assault RHIB"; ⚠ every number is a design value — if your model wants others, tell backend and the TKB moves (never two sets).

## Identity

| | |
|---|---|
| TKB type | **131** `TkbEntityTypes.Boat_AssaultRhib`, name "Assault RHIB" |
| DIS | **1.3.225.18.0.0.0** (surface, US, Utility) — entity class **`AssaultBoat`** (`EntityClassTable`, `1.3.*.18`). ⚠ It has **no visual family yet**: ui, please map `AssaultBoat` to a family (a new `AssaultBoat`, or the speedboat's / patrol craft's kit — your call), unreal-ig the model |
| colour / symbol | `#3C4148` · `SFSPCU---------` |

## Frame and box

**HROT frame:** x FORWARD, y LEFT (port), z UP, metres; **origin on the water line under the boat's centre** (`ReferencePoint` GroundCentre — the water line is a boat's "ground").
⚠ unreal-ig: as for the other boats, your Y is HROT's −y (starboard positive); everything below is symmetric about y = 0 except the order of the seats.

| | |
|---|---|
| length × beam | **11.0 × 3.4 m** |
| keel → top | **−0.6 → +2.6 m** (draught 0.6 m below the water line; 2.6 m above it is the top of the console / gun) — body box height 3.2, centre z +1.0 |
| hull | GRP hull with inflatable tubes (armour 2 mm all round; the tubes are the sides the troops sit astride) |
| speed | 25 m/s top, turn 30°/s, 3 m/s² |

## Seats (index: role · x, y (HROT, left +), z · pose)

| # | who | x | y | z | pose |
|---|---|---|---|---|---|
| 0 | coxswain (driver), at the console | −1.2 | 0 | 0.55 | stand, facing forward |
| 1 | **bow gunner** (works the MG, seat 2) | 3.9 | 0 | 0.6 | stand, behind the gun |
| **2** | ⭐ **the bow MACHINE GUN station** | **4.4** | **0** | **1.25** | the weapon's MOUNT POINT (see below) |
| 3 · 4 | troops | 2.4 | −1.25 · +1.25 | 0.55 | sit, astride the starboard · port tube |
| 5 · 6 | troops | 1.2 | −1.25 · +1.25 | 0.55 | sit |
| 7 · 8 | troops | 0.0 | −1.25 · +1.25 | 0.55 | sit |
| 9 · 10 | troops | −2.4 | −1.25 · +1.25 | 0.55 | sit |
| 11 | the ninth trooper | −3.6 | 0 | 0.55 | sit, at the stern |

Seats 0–2 come filled at spawn (a rifleman coxswain, a PKM gunner, the gun); 3–11 are the squad's (CE-13108's carried load fills them).

## The bow machine gun

| | |
|---|---|
| weapon | **TKB 628** `WeaponSystem_PintleMg`, "7.62 mm MG (pintle)" — an M240-class GPMG on a pintle, CREWED (seat 1 aims and fires it); DIS 1.1.0.42.8 |
| mount point | the station, **(4.4, 0, 1.25)** in the boat frame — on the bow deck ahead of the gunner |
| pivot | the gun turns about a pivot **0.3 m above** the mount point (the weapon systems' `WeaponPivotZ`) ⇒ **(4.4, 0, 1.55)**; trunnion 0.25 m ahead of the pivot |
| muzzle | **0.9 m** ahead of the gun's trunnion along the barrel (`MuzzleOffset`) |
| traverse | **±120° from the bow** (the station's limits; it cannot fire aft over the boat) at 90°/s |
| elevation | **−15° … +60°** at 60°/s |
| ammunition | 7.62 mm ball, a tracer every 5th; a 200-round belt, 800 rounds |
