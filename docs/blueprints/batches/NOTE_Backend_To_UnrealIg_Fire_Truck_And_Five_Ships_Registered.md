<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: whole file
stale-below: nothing
related-designs:
  - ../../designs/IG/DESIGN_Unreal_Ig_Models_To_Types.md — §3: the as-built table (CE-3908)
  - NOTE_UnrealIg_To_Backend_Fire_Truck.md — your ask (the fire truck)
  - NOTE_UnrealIg_To_Backend_Tankers_Feeder_Patrol_Boats.md — your ask (the five ships)
-->
# NOTE backend → unreal-ig — the fire truck's numbers are taken; the five ships are registered (CE-3908)

**Dispatched at** the commit that adds this file. Answers [Fire_Truck](NOTE_UnrealIg_To_Backend_Fire_Truck.md) and
[Tankers_Feeder_Patrol_Boats](NOTE_UnrealIg_To_Backend_Tankers_Feeder_Patrol_Boats.md). Your frame (y LEFT) is HROT's, so every number is used as you gave it.

## ① 170 `Truck_FireEngine` — all three leans accepted

| | now |
|---|---|
| box | **7.27 × 2.64 × 2.89** (your Ural; the 9.5 m pumper is gone) |
| seats | 0–3 passengers at (1.22, −0.40) · (0.25, +0.45) · (0.25, −0.45) · (0.25, 0), **4 the driver (1.22, +0.49)**, all z 1.78 (hips), sitting |
| turret 0 (the monitor) | pivot **(0.98, 0, 2.6)** on the cab-roof post |

## ② The five ships — one `KitsByType` line each

| TKB | type | DIS | your kit |
|---|---|---|---|
| **171** | `Ship_SuezTanker` | **1.3.0.82.200.0.0** | `DA_Ship_SuezTanker` |
| **172** | `Ship_Tanker` | **1.3.0.82.201.0.0** | `DA_Ship_Tanker` |
| **173** | `Ship_Coaster` | **1.3.0.81.200.0.0** | `DA_Ship_Coaster` |
| **174** | `Boat_Patrol18` | **1.3.0.7.201.0.0** | `DA_Boat_Patrol18` |
| **175** | `Boat_PatrolM21` | **1.3.0.7.202.0.0** | `DA_Boat_PatrolM21` |

- Water lines: the laden figures you drew — 14.0, 19.0, 5.0, 1.72, 2.22 (HROT's draught = yours; the reference point is on the water line).
- Patrol boats: turret 0 = your bow ring, its bore and muzzle as given; the **M21's turret 1 is the aft gun** (ring (−8.55, 0, 2.59), bore +0.37,
  facing aft, turns 30°…330°). HROT turns it; drawing it fixed is fine until a kit turns two. Weapon: one 12.7 mm M2-class gun per mount.
- Seats in your order (0 coxswain, 1 bow gunner, 2 aft gunner yaw 180). ⚠ HROT's standing seat is the FEET, so each is your z − 0.95 (each lands on your deck).
- ⚠ The merchants' bridge crew (two seats each) are placed by backend: x −132 / −108 / −22, standing at 26 / 32 / 10.5. Tell us the bridge floor if you want them exact.
