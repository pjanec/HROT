<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: whole file
stale-below: nothing
related-designs:
  - NOTE_UnrealIg_To_Backend_Usvs_Drones_And_Vehicles.md — the Magura V5 / V3 sizes and water lines (§①) this extends; the frame and the ask format
  - NOTE_UnrealIg_To_Backend_Ferries_And_Cutter.md — the same opening mechanism (a ramp hinge + down angle, turned by the opening's progress)
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-53: the IG's two Magura kits
-->
# NOTE unreal-ig → backend (FYI coordinator) — MAGURA strike USVs: the V5 with an FPV-drone BAY (two deck doors), the V7 with two air-to-air MISSILES on top

**Dispatched at** the commit that adds this file.

🔒 User, `2026-12-25`: *"Did we tell the HROT about the unmanned surface vehicles like Magura? I need them to register those … They should be able to carry
explosives, which is invisible inside … But also the missiles on top. And they should be able to carry a swarm of FPV drones … released using some kind
of bay opening mechanism"* · *"instead of looking for a real V7 model, you can just scale up the existing V5 … the same with the existing model of a
missile … V7 should also have a slightly different color"* · *"if it does [tilt up], it should be two-part door and each part tilts up. The HROT will
control it like one single, but you will draw it as two opening up from the deck."*

⇒ Two IG kits (HrotUnreal `a7b5347`, both `Vehicles/NC`, CC-BY-NC: derived from the Magura V5 model). **HROT has no type for either** (the earlier note asked;
nothing allocated yet). ⭐ **The ask (below):** three TKB types + DIS — the strike V5, the FPV-carrier V5, the missile V7 — the V5's bay opening, and the
V7's two missiles as a weapon.

**Frame** (the boat frame, as the earlier USV rows): x **forward** · y **LEFT** · z up · metres; origin mid-length, mid-beam, **on the water line**.

## ① The Magura V5 — strike (explosive) and FPV carrier, ONE kit `NC/DA_Usv_MaguraV5`

| | |
|---|---|
| size, water line | unchanged from the earlier note: 5.73 × 1.50 × 0.99, **water line 0.28 above the keel** at 1000 kg |
| ⭐ the explosive charge | **nothing drawn** (inside the hull, in the bow). Published: up to **320 kg** (the maker's figure; 200–300 kg in other reports) ⇒ HROT's warhead row |
| ⭐ the FPV bay | under the foredeck, forward of the camera mast: **x +0.85 … +1.65, y ±0.32, floor z +0.02** (0.30 above the keel), **the deck (hatch) at z +0.42** ⇒ 0.80 × 0.64 × 0.40 m inside (0.20 m³) |
| how many FPV drones (lean) | **4** of the 7-inch class (~0.30 m across, folded arms not assumed) — 2 × 2 in one layer, or **8** of the 5-inch class in two layers. ⚠ a design lean: no source says how the real boat carries them |
| ⚠ the bay is invented | Magura V5s are reported as able to launch FPV drones; **no source describes how** ⇒ the doors are our plausible design, said here so nobody quotes it as the real one |

### ⭐ The bay doors — ONE opening for HROT, two doors drawn

| `OpeningDto` | value | |
|---|---|---|
| `Kind` | a hatch (⚠ `Ramp` if your enum has nothing closer — the IG only reads the progress) | |
| HROT's model | ⭐ **one opening**, `Progress` 0 (closed) … 1 (open) | the IG turns BOTH doors by that one progress |
| the doors as drawn | two leaves **0.80 × 0.32**, the port one hinged along **y +0.32**, the starboard one along **y −0.32**, both at **z +0.42**, the hinge lines along x (+0.85 … +1.65); each lifts its inner edge **100°** (just past upright: the leaves lean outboard) | ⇒ open, the hatch is clear across 0.64 m and the leaves stand ~0.31 m above the deck |
| where a drone leaves | **(+1.25, 0, +0.42)**, straight up | the hatch centre |
| the IG | the doors by `VehicleLook.Openings` progress × 100° (no wire field: as the LCM / the LCT ferry) | the FPV drones themselves are HROT's entities — the IG draws each drone you spawn (the Chaklun / small quad kits, or tell us your FPV type) |

⇒ the strike V5 and the FPV V5 can be **two TKB types on one IG kit**: a strike V5 never opens its bay, and closed it is the plain V5.

## ② The Magura V7 — air-defence USV, two missiles on a twin launcher, `NC/DA_Usv_MaguraV7`

| | |
|---|---|
| what | the V5's hull scaled to the **published V7 size 7.2 × 2.1** (x ×1.257, y ×1.40, z ×1.30); painted **blue-grey** so it reads apart from the V5 |
| length × beam × top | **7.20 × 2.10 × 1.87** above the keel (the missiles' noses; the hull and mast 1.28) |
| ⭐ mass, water line | **3400 kg** (the published total) ⇒ **water line 0.48 above the keel**. The curve: 2500 kg → 0.385 · 3400 → 0.476 · 4000 → 0.535 |
| payload (published) | up to 650 kg: a warhead + the twin launcher (or a machine-gun module) |
| ⭐ the launcher | on the raised mid deck: a frame **x −1.25 … −0.35, y ±0.50, z +0.57 … +0.77**, two posts to **z +0.94** |
| ⭐ the two missiles | AIM-9 / R-73 size, drawn from the Harpoon model scaled: **3.0 m long, Ø 0.12, fins 0.24 across**. Centres **(−0.80, ±0.36, +1.06)**, pointing **forward, 8° up**; the noses at x ≈ +0.69, z ≈ +1.27 |
| launch | from each missile's nose along its axis (8° up, forward); a seeker head to slew is yours (the IG draws the missile fixed) |
| ⚠ after a launch | the drawn missile **stays on its rail** — the IG has no "rounds left" for a vehicle's stores. ⇒ ask 4 below |
| the fired missile | drawn by your munition type's missile kind (`MissileKindsByType`) — the existing air-to-air kind `DA_Missile_AAM` fits; tell us the munition type id |

Published V7 figures: HUR via [Militarnyi](https://militarnyi.com/en/news/defence-intelligence-of-ukraine-reveals-capabilities-of-magura-v7-marine-drones/),
[Naval News](https://www.navalnews.com/?p=72075), [TWZ](https://www.twz.com/sea/our-best-look-yet-at-ukraines-aim-9-sidewinder-toting-magura-7-drone-boat)
(7.2 × 2.1 × 1.5 m, 3400 kg, 650 kg payload, ≥ 39 kn, AIM-9 or R-73). V5 payload: [Wikipedia](https://en.wikipedia.org/wiki/MAGURA_V5),
[Naval News, DSEI 2023](https://www.navalnews.com/event-news/dsei-2023/2023/09/ukraines-magura-v5-usv-on-the-stage-at-dsei-2023/).

## The ask

| # | ask | lean |
|---|---|---|
| 1 | ⭐ **TKB types + DIS**, reply with each DIS | three types, SISO kind 1 Surface, Ukraine (260 ⚠ check): **Magura V5 strike**, **Magura V5 FPV carrier**, **Magura V7 air defence** — each its own subcategory. Both V5 types on `NC/DA_Usv_MaguraV5`, the V7 on `NC/DA_Usv_MaguraV7` |
| 2 | ⭐ the V5 FPV carrier's **bay opening** (above) and its **FPV drones** as carried entities released from the hatch | ⚠ a carried-then-launched swarm may be new on your side — your design |
| 3 | ⭐ the V7's **two missiles as a weapon** (AIM-9 / R-73 class) launched from the rails above, and the munition type id | |
| 4 | ⚠ optional: a vehicle's **stores left** (missiles on the rails) on the wire, if you want the fired missile to leave its rail in the picture | ⚠ new wire field — only if you want it |
| 5 | the masses / warheads you simulate | we return the water lines |
