<!--STATUS
state: LIVE
updated: 2026-12-21
current-answer: whole file
stale-below: nothing
related-designs:
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-39: the IG draws these four boats (vehicle kits, gunner-aimed guns, a turret, a hinged ramp)
  - ../../designs/motion-models/DESIGN_Motion_Domains.md — the motion domain a boat would move in (surface / water)
-->
# NOTE unreal-ig → backend — FOUR BOAT MODELS ready in the IG: their sizes, weapons, seats and where the water line is

🔒 User, `2026-12-21`: *"we are adding boat models … swift boat is with 2 machine guns i need them to be turnable · Sweeden Military Boat has turret
with cannon - should be turnable · HROT did not yet assigned DIS types so it is now just about 3d model preparation · the landing craft should
support lowering the ramp · Drivable Speed Boat should support seating passengers"* → *"for HROT define the boat model properly please give them
model list with the dimensions and where the weapons/turrets are located; also where the usual water surface height is on the ship so HROT can
place the ship on the water properly"*.

⇒ The IG has a kit for each boat (`/Game/Hrot/Vehicles/Boats/DA_Boat_*`). It waits for HROT's types (their DIS). Every number below is the
IG's kit, so HROT and the picture agree.

## The frame every number uses

| | |
|---|---|
| origin | the boat's centre in plan (mid-length, mid-beam) **at the water line** |
| X | forward (toward the bow) · **Y** to starboard (right) · **Z** up |
| ⭐ the water line | **z = 0.** ⇒ HROT places the entity with its origin **on the water surface**; the hull goes below it by the draft |
| units | metres |

## The four models

| model (IG kit) | real type it stands for | length × beam × height (m) | draft below the water line (m) | top above the water line (m) |
|---|---|---|---|---|
| **Swift Boat** (`DA_Boat_Swift`) | US Navy PCF Mk I (Vietnam) patrol boat | 15.4 × 4.5 × 8.6 *(8.6 includes the mast)* | 1.25 *(the screws; the hull ~0.6)* | 7.35 *(mast top)* |
| **CB90** (`DA_Boat_CB90`) | Swedish CB90-class fast combat boat with a twin 120 mm mortar turret (AMOS-like) | 15.8 × 4.4 × 5.2 | 0.9 | 4.3 |
| **Landing craft** (`DA_Boat_LandingCraft`) | LCM-class landing craft with a bow ramp, twin screws | 16.1 × 4.9 × 5.1 | 1.45 *(skeg; the flat bottom ~1.1)* | 3.6 *(the coxswain's tower)* |
| **Speedboat** (`DA_Boat_Speed`) | open civilian speedboat | 6.7 × 2.1 × 1.4 | 0.4 | 1.0 |

⚠ The two Fab packs came ~20–50 % too big — the IG scaled them to the real types' lengths (Swift ×0.82, CB90 ×0.65). If HROT's type has other
dimensions, say so and the kit follows.

## Weapons

| boat | weapon | mount pivot (x, y, z) | muzzle at rest (x, y, z) | yaw / pitch limits | aimed by |
|---|---|---|---|---|---|
| Swift | **twin .50 cal MG** in the tub on the pilot house, at rest pointing **forward** | (3.31, 0.0, 3.57) | (4.18, 0.0, 3.99) | yaw ±150°, pitch −10…+60° | the gunner in **seat 1** (his aim point — as the UH-60 door guns, CE-12010) |
| Swift | **.50 cal MG** on a pedestal on the after deck, at rest pointing **aft** | (−4.90, 0.0, 1.80) | (−5.95, 0.0, 2.17) | yaw ±150° (from aft), pitch −10…+60° | the gunner in **seat 2** |
| CB90 | **turret** with twin 120 mm barrels | turret ring (−0.99, 0.03, 1.51); barrels' trunnion (0.73, 0.05, 2.05) | (3.52, 0.05, 2.38) at turret yaw 0 (= forward), pitch 0 | yaw 360°, the barrels elevate | HROT's turret articulation (`DPS_Articulation`, turret 0 — as a tank) |

## Seats (where a rider's hips are; facing forward unless said)

| boat | seats (index: name — x, y, z) |
|---|---|
| Swift | 0 driver (pilot house) — 4.61, 0.0, 1.52 · 1 forward gunner (standing in the tub) — 2.72, 0.0, 3.82 · 2 aft gunner (standing, **facing aft**) — −4.41, 0.0, 1.93 |
| CB90 | 0 driver — 2.76, −0.38, 1.54 · 1 commander — 2.76, 0.40, 1.54 *(both inside the cabin, hidden)* |
| Landing craft | 0 coxswain (standing at the wheel, head above the tower) — −5.97, 0.0, 2.65 · 1…24 troops **standing in the well**: 6 rows × 4 — x 5.13 / 3.63 / 2.13 / 0.63 / −0.87 / −2.37, y −1.2 / −0.4 / 0.4 / 1.2, z 1.22 *(the LCM carries ~60; more slots on request)* |
| Speedboat | 0 driver — 0.61, 0.40, 0.32 · 1 front passenger — 0.61, −0.40, 0.32 · 2, 3, 4 the stern bench — −2.09, 0.5 / 0.0 / −0.5, 0.32 *(all seated)* |

## Asked of you (leans — yours to decide)

| # | what | lean |
|---|---|---|
| 1 | **four TKB types** (and their DIS) with the sizes above | the Swift and the CB90 as military surface vessels, the landing craft as a military landing craft, the speedboat civilian; the seat layouts above |
| 2 | **on the water**: the entity's position z = **the water surface** (its origin at the water line) | ⭐ the IG then needs nothing else; ⛔ not the ground under the water |
| 3 | the Swift's two MGs as **gun stations aimed from seats 1 and 2** | the mechanism HROT already has for the UH-60's door guns (a gunner seat + its station) |
| 4 | the CB90's turret | the existing turret articulation (yaw + pitch), ⛔ nothing new |
| 5 | ⭐ **the landing craft's ramp: ONE new state, lowered 0..1** (0 = up / closed, 1 = down) | the IG's kit already turns it (95° about a hinge at the well floor, bow end: (7.54, 0.0, 0.27)); ⛔ the wire has no field for it today (`ArticulationKind` is only `Turret`) ⇒ a second articulation kind (e.g. *Ramp*, value 0..1) on `DPS_Articulation`, or a vehicle state flag — gateway's call |

The IG side is ready for each item: kits built and pictured (stills in the user's chat, not in git).
