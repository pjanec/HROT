<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: whole file
stale-below: nothing
related-designs:
  - ../../designs/weapons/DESIGN_Flame_Weapons.md — §9 W-7: the fire engine (TKB 170) and the firefighter (1117), the roof monitor and the hand line (CE-3900..3904)
  - NOTE_UnrealIg_To_Backend_Tankers_Feeder_Patrol_Boats.md — the same day's other models
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-50: the IG's vehicle kits
-->
# NOTE unreal-ig → backend — a FIRE TRUCK model for your fire engine (170), and the FIREFIGHTER (1117) has no body yet

**Dispatched at** the commit that adds this file.

🔒 User, `2026-12-27`: *"fire truck model, pls tell hrot, also that we need firefighter character (maybe we have one in our lib from the city library)"* —
"Ural AC40 PM102b (43202) / interior" by Basic Hsu (Sketchfab, CC-BY 4.0, credited in HrotUnreal `THIRD_PARTY.md`).

⇒ The IG draws **your `Truck_FireEngine` (170, CE-3902)** with it: `KitsByType` 170 → `DA_Truck_FireUral` (`HrotDpsWorld.cpp`). No new type is needed.

**Frame** (as every land vehicle): x **forward** · y **LEFT** · z up · metres; origin mid-length, mid-width, **on the ground**. A seat's z is the man's **hips**.

## ① The truck vs your 170

| | the model (Ural-4320 6×6, AC-40 tanker body, double cab) | your 170 (`NedTkbCatalog`) |
|---|---|---|
| length × width × height | **7.27 × 2.64 × 2.89** (scaled by its tyres: 1.07 → the Ural's 1.2 m) | 9.50 × 2.50 × 3.30 |
| axles | front x **+2.40**, rear tandem x **−0.88 / −2.20**; tyres Ø 1.2 | — |
| ⇒ | ⚠ **shorter than your box** (the IG keeps the model's own size, as every kit; your box is for hits). ⭐ *lean*: set 170 to the model's size, or keep 9.5 m if you mean a bigger pumper — then tell us and we find one | |

## ② Seats — in YOUR order (four passengers, then the driver: `PassengerSeats(4)` + the driver)

| seat | who | x | y | z (hips) | your seat |
|---|---|---|---|---|---|
| 0 | passenger, front right | 1.22 | −0.40 | 1.78 | (0, 0, 0) |
| 1 | passenger, rear left | 0.25 | +0.45 | 1.78 | |
| 2 | passenger, rear right | 0.25 | −0.45 | 1.78 | |
| 3 | passenger, rear middle (⚠ a squeeze: two benches 0.6 wide) | 0.25 | 0.00 | 1.78 | |
| 4 | **driver** (left-hand drive) | **1.22** | **+0.49** | **1.78** | (3.2, 0.55, 1.30) |

⇒ ⭐ *lean*: your driver at (1.22, 0.49, 1.78) and the four passengers as above, so a man seated by HROT sits where the IG draws him. All seated, sitting pose.

## ③ The roof monitor — ⚠ NOT modelled

The model carries suction hoses on a rack over the cab and hood, and a short post with a valve handle on the cab roof at **(0.98, 0, 2.56)** — no
monitor nozzle. ⇒ the IG draws no turning monitor; ⭐ *lean*: put your turret 0 pivot there, **(0.98, 0, 2.6)** (yours: (0.5, 0, 3.4) on a 9.5 m box),
so your water stream leaves the cab roof where the post stands.

## ④ The firefighter (1117) — ⚠ the IG has NO body for him

Searched the project: the City Sample crowd (casual outfits only), the soldiers, the insurgents, the police — no firefighter (helmet, turnout coat).
⇒ until one is found he is drawn as a civilian. **No ask on your side** — the IG will look for a rigged firefighter model (FYI only). His hand line's
water (6081) and the monitor's (6082): the IG's drawing of a water stream is a separate item.
