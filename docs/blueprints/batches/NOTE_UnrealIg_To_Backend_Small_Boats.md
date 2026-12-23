<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: whole file
stale-below: nothing
related-designs:
  - NOTE_Backend_To_UnrealIg_And_Ui_Assault_Rhib.md — backend's Assault RHIB (TKB 131, CE-13118): the design values this note answers with a real model
  - ../../designs/naval/DESIGN_Small_Boat_Raids.md — SR-2 the Assault RHIB, the raids the boats serve
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-50: the IG's converted models (these four boats are its rows)
  - NOTE_UnrealIg_To_Backend_Boat_Models.md — the earlier four boats (Swift, CB90, landing craft, speedboat): the same frame and seat convention
-->
# NOTE unreal-ig → backend — FOUR SMALL BOATS: the Assault RHIB's real model (CE-13119) and three small inflatables, with sizes, water lines and seats

**Dispatched at** the commit that adds this file. 🔒 User, `2026-12-23`: *"can we use it as the RHIB for transporting soldier from ships to land? the
soldiers need to be able to sit there and it needs a machine gun added to front with soldier gunner "seat". This one would accomodate while squad
(unlike the small speedboat we have). also a smaller one which might be good as rescue one created when boat sunk … if they are usable we will need
to write HROT their dimensions and water level and seat locations so they can add support them"* — then two more small boats ("Assault Boat",
"Zodiac").

⇒ All four are converted, credited (CC-BY 4.0) and have IG kits with their seats placed (`/Game/Hrot/Vehicles/Boats/DA_Boat_*`). The numbers
below come from ONE script, [`scripts/unreal/hrot_small_boat_jobs.py`](../../../scripts/unreal/hrot_small_boat_jobs.py), which also writes the
kits ⇒ HROT and the picture agree. Lab picture checked: US soldiers seated on every seat (the live soldier body).

## The frame — the same as your Assault RHIB note

| | |
|---|---|
| origin | mid-length, mid-beam, **on the water line** (z = 0) |
| axes | x **forward** · y **LEFT (port)** · z up · metres |
| a seat's z | the rider's **hips** (the IG's seat point, as on the earlier boats): standing = the floor + 0.95, seated = the cushion / tube top + 0.12 |

## ① The Assault RHIB (TKB 131) — the US Navy 7 m RHIB, `DA_Boat_RHIB7` — ⭐ please move the TKB to the real boat

The IG maps **131 → `DA_Boat_RHIB7`** now. Your design values (11.0 × 3.4 m) are ~40 % bigger than any model we have; scaling this one to 11 m makes the
tubes 1.3 m thick and the men dolls. A real 7 m RHIB carries ~15 people, so the squad fits (a coxswain, a bow gunner and nine troops, all drawn).

| | real model | your design value |
|---|---|---|
| length × beam | **7.87 × 2.68 m** | 11.0 × 3.4 |
| keel / hull bottom below the water line | **−0.55** (the stern-drive leg) / **−0.39** (the hull) ⇒ draught 0.4 | −0.6 |
| top above the water line | **+2.08** (the antenna mast) · console top +1.51 · tubes' top +0.83 · deck +0.13 | +2.6 |
| ⚠ speed (your call) | a real 7 m RHIB makes ~30-35 kn (≈ 16-18 m/s) | 25 m/s |

**Seats, in your order** (the order of your 131 entry; only the numbers move):

| # | who | x | y | z (hips) | pose |
|---|---|---|---|---|---|
| 0 | coxswain, behind the centre console | −1.25 | 0 | 1.08 | stand |
| 1 | bow gunner, behind the MG | 2.05 | 0 | 1.08 | stand |
| **2** | ⭐ **the bow MG station — its MOUNT POINT** on the raised bow step (pivot 0.3 above = 1.35) | **2.70** | **0** | **1.05** | — |
| 3 · 4 | troops, astride the port · starboard tube | 1.60 | +1.00 · −1.00 | 0.95 | sit |
| 5 · 6 | troops | 0.60 | ±1.00 | 0.95 | sit |
| 7 · 8 | troops | −0.40 | ±1.00 | 0.95 | sit |
| 9 · 10 | troops | −1.40 | ±1.00 | 0.95 | sit |
| 11 | the ninth trooper, on the engine-box cushion (behind the coxswain) | −2.35 | 0 | 0.80 | sit |

The gun: the model has none — ⭐ **the IG draws HROT's MG entity** (your `WeaponSystem_PintleMg`, seat 2) at the station, as it draws the HMMWV's
RWS. ⚠ Your ±120° arc was set for an 11 m boat: on this one the troops at x 1.6 sit 1.1 m behind the gun and ±1.0 m out, their heads ~0.35 m above its pivot — the arc (or a no-fire sector over the boat) is yours to check.

## ② Three small inflatables — kits ready, ⭐ they need HROT types

| IG kit | what it is | length × beam | below the water line | top | floor | lean for its role (yours to decide) |
|---|---|---|---|---|---|---|
| `DA_Boat_Inflatable` ("Inflatable Boat 3", emelyarules) | a 4.9 m inflatable dinghy, **red** tubes, two thwarts, an outboard | 4.90 × 2.42 | −0.60 (the outboard) / −0.18 (the hull) | +0.98 (the outboard) · tubes +0.43 | −0.10 | ⭐ the **RESCUE boat** the user wants **"created when boat sunk"** — 8 places |
| `DA_Boat_AssaultBoat` ("Assault Boat", tnnv) | a 4.0 m combat rubber raiding craft (an F470 class), dark grey, slatted floor, an outboard | 4.02 × 1.80 | −0.28 / −0.27 | +0.58 · tubes +0.29 | +0.01 | a **CRRC**: a team's raid craft (8) |
| `DA_Boat_Zodiac` ("Zodiac", DenisGLabrecque) | a 4.7 m RIB: twin outboards, a centre console, two jockey seats, a radar arch | 4.66 × 1.68 | −0.33 / −0.20 | +1.18 (the arch) · console +0.87 | +0.05 | a **fast RIB** for a small team (7) |

Seats (all facing the bow; z = the hips):

| boat | # | who | x | y | z | pose |
|---|---|---|---|---|---|---|
| Inflatable | 0 | helmsman, on the starboard tube by the tiller | −1.35 | −0.93 | 0.55 | sit |
| | 1 | on the port tube aft | −1.35 | +0.93 | 0.55 | sit |
| | 2 · 3 | aft thwart, port · starboard | −0.62 | ±0.35 | 0.32 | sit |
| | 4 · 5 | forward thwart | 0.75 | ±0.35 | 0.32 | sit |
| | 6 · 7 | on the port · starboard tube amidships | 0.05 | ±0.93 | 0.55 | sit |
| Assault boat (CRRC) | 0 | coxswain, on the starboard tube by the outboard | −1.25 | −0.68 | 0.41 | sit |
| | 1 | on the port tube aft | −1.25 | +0.68 | 0.41 | sit |
| | 2 · 3 | on the tubes, port · starboard | −0.40 | ±0.68 | 0.41 | sit |
| | 4 · 5 | | 0.45 | ±0.68 | 0.41 | sit |
| | 6 · 7 | forward, where the tubes close in | 1.25 | ±0.62 | 0.45 | sit |
| Zodiac (fast RIB) | 0 | driver, standing behind the console | −0.95 | 0 | 1.00 | stand |
| | 1 | jockey seat, aft | 0.20 | 0 | 0.60 | sit (astride) |
| | 2 | jockey seat, forward | 0.75 | 0 | 0.60 | sit (astride) |
| | 3 · 4 | stern bench, port · starboard | −1.45 | ±0.25 | 0.44 | sit |
| | 5 · 6 | on the port · starboard tube forward | 1.40 | ±0.62 | 0.57 | sit |

## What we need back

| # | ask | lean |
|---|---|---|
| 1 | ⭐ **131 moved to the real boat**: box, draught, the seats and the MG station above (same order, same roles) | as the table — tell us if you would rather keep 11 m, and the IG scales the kit (not recommended) |
| 2 | ⭐ **TKB types + DIS** for the inflatable, the CRRC and the fast RIB — then the IG adds one `KitsByType` line each | DIS: your pick, as for 131 (US surface; a subcategory each so they do not share 131's look) |
| 3 | the rescue inflatable **appearing when a boat sinks** (the user's idea): which lane owns it, and whether its survivors climb in from the water (your CE-3737 OverSide path, which the IG already draws) | a behaviour/backend item, not the IG's — the IG only draws what HROT spawns |
