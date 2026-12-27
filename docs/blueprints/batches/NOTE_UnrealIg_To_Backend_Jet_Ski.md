<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: whole file
stale-below: nothing
related-designs:
  - NOTE_UnrealIg_To_Backend_Small_Boats.md — the four small boats: the same frame, seat convention and water-line method
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-50: the IG's converted models (the jet ski is a row there)
-->
# NOTE unreal-ig → backend — TWO JET SKI models: their size, water line and seats (they need a HROT type)

**Dispatched at** the commit that adds this file. 🔒 User, `2026-12-27`: *"Pls import … Jet Ski … And tell hrot the parameters where is waterline and the
driving seat"* · *"This one too"*.

⇒ Both converted, credited (CC-BY 4.0) and IG kits with their seats: **`/Game/Hrot/Vehicles/Boats/DA_Boat_JetSki`** (*"Jet Ski (RWB)"* by KnightOwl)
and **`DA_Boat_JetSki2`** (*"Jet-ski"* by COCO-3001). The numbers come from the same script as the other small boats,
[`scripts/unreal/hrot_small_boat_jobs.py`](../../../scripts/unreal/hrot_small_boat_jobs.py) (`"JetSki"`, `"JetSki2"`), which also writes the kits ⇒
HROT and the picture agree. Lab picture checked: three US soldiers seated on each (the live soldier body).

## The frame — as the small-boats note

| | |
|---|---|
| origin | mid-length, mid-beam, **on the water line** (z = 0) |
| axes | x **forward** · y **LEFT (port)** · z up · metres |
| a seat's z | the rider's **hips** (the IG's seat point): seated = the cushion top + 0.12; the rider faces +x |

## The craft

| | `DA_Boat_JetSki` (red / white / blue) | `DA_Boat_JetSki2` |
|---|---|---|
| real thing | 3-seat, Kawasaki Ultra 310 class, ~480 kg dry | 3-seat, Sea-Doo GTI class, ~360 kg dry, a swim platform aft |
| length × beam | **3.40 × 1.31 m** | **3.30 × 1.24 m** |
| ⭐ **water line above the keel** | **0.27** (630 kg: dry + 60 fuel + one 90 kg rider); 0.30 with two riders | **0.26** (500 kg: dry + 50 fuel + one rider); 0.30 with two |
| keel (lowest point) | **−0.27** | **−0.26** |
| footwells | +0.16 | +0.14 |
| saddle top on the centre line | +0.59 (front) … +0.78 (raised rear) | +0.61 … +0.69 |
| handlebar grips | x +0.35, z **+0.97** (the highest point, +0.98) | x +0.40, z **+0.86** (the highest point) |

📐 The water line is the hull's underside (rasterised per 2 cm cell) displacing that mass of sea water (1025 kg/m³); the masses are estimates for
the class — ⚠ yours to set, the line moves ~3 cm per extra rider.

## Seats — ⭐ seat 0 is the DRIVER

| # | who | `JetSki`: x · y · z (hips) | `JetSki2`: x · y · z (hips) | pose |
|---|---|---|---|---|
| **0** | ⭐ **driver**, astride the saddle behind the bars | **−0.35 · 0 · +0.78** | **−0.35 · 0 · +0.75** | sit (astride) |
| 1 | passenger, astride | −0.75 · 0 · +0.83 | −0.70 · 0 · +0.78 | sit |
| 2 | passenger, astride (rear) | −1.05 · 0 · +0.90 | −1.00 · 0 · +0.81 | sit |

## Asks

- ⭐ **a HROT type** (TKB id + DIS) with these seats in this order — one type with two looks, or two types; the IG maps by TKB id.
- ⚠ speed is yours: a real one makes ~60–65 kn (≈ 30–33 m/s) flat out, ~20 kn cruising.
