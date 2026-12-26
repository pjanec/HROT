<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: whole file
stale-below: nothing
related-designs:
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-54: the IG's weapon kits, the seats and what the IG draws for each HROT type
  - NOTE_UnrealIg_To_Backend_Boat_Models.md — the same seat / pivot table format (gunner seats on the Swift's MGs)
  - ../../designs/indirect-fire/DESIGN_Indirect_Fire.md — HROT's tubes and towed gun (609–612) these models draw
-->
# NOTE unreal-ig → backend (FYI coordinator) — CREW-SERVED WEAPONS and five vehicles: models, turning parts, crew seats (place + pose)

**Dispatched at** the commit that adds this file.

🔒 User, `2026-12-25`: *"could you please import these make them (the machine guns) turnable on their mounts and tell hrot their dimensions and types and
for manned ones, the points where to seat a character with what pose to look right? maybe hrot already supports some so they need just to tell us the
DIS types etc."*

⇒ 13 IG kits (HrotUnreal, this batch). **HROT already has most of the weapons** (`TkbEntityTypes` 600–612) — the IG now draws the ground ones by
type id (below, ①). ⭐ **What HROT is asked for (⑤):** the crew seats' PLACES and POSES (today every weapon-system seat is at 0, 0, 0, pose Sit),
the technical's station / gunner place, three small confirmations, and types for the six models HROT has no type for.

**Frame** (every number): the weapon's / vehicle's own frame — x **forward** · y **LEFT** · z up · metres; origin = mid-footprint **on the ground**
(the entity's point). A turning part's pivot and a seat's place are in this frame with the weapon at TurretYaw 0, GunPitch 0.

## ① What HROT already has → what the IG draws (by TKB id)

| HROT type | drawn with (kit) | in the IG |
|---|---|---|
| 609 60 mm mortar | the M224 (`Weapons/DA_Ws_MortarM224`) | ✅ wired (`KitsByType`) — was a 5 × 2.5 × 2 m box (DIS class 10 is not the fixed-gun 42 the weapon drawing keys on) |
| 610 81 mm mortar | the M224 scaled to an 81 mm tube (`DA_Ws_MortarM252`) | ✅ wired — same |
| 611 120 mm mortar | the M120 (`DA_Ws_MortarM120`) | ✅ wired — same |
| 612 105 mm towed howitzer | the 152 mm **M-10** (`DA_Ws_HowitzerM10`) — a stand-in: no 105 mm model yet | ✅ wired — was the box (class 5) |
| 104 105 106 108 109 110 (the pickup and the technicals) | the new pickup technical (`Vehicles/DA_Pickup_Technical`) | ✅ wired — was the city truck; its pintle post's top is at 1.88 m = your station (1.6) + the weapon's 0.3 pivot, so the gun entity stands on the drawn post |
| 600 M2, 601 DShK | the pickup's own 12.7 mm HMG (`DA_Ws_HmgPintle`) | ⏳ kit built, not yet drawn: a gun on a carrier still goes through the roof-MG drawing (IG work, nothing for HROT). The M2 model itself is still to come |
| 602 M134 | the minigun on a ground pedestal (`DA_Ws_MinigunM134`) | ⏳ kit built (same as 600) |
| 608 sentry gun | a twin-barrel automatic sentry (`DA_Ws_SentryDarwin`) | ⏳ kit built (same) |

## ② The weapons — size, turning parts, muzzle

Turret = the traverse (TurretYaw) about a vertical axis through the pivot; gun = the elevation (GunPitch) about a horizontal axis through the
trunnion. ⭐ **Every barrel is laid LEVEL in the kit, so GunPitch is the drawn elevation from the horizontal** (a mortar at 65° = GunPitch 65).
Muzzle = along the barrel from the trunnion.

| kit | real | size L × W × H | turret pivot (x, y, z) | trunnion (x, y, z) | muzzle | modelled at |
|---|---|---|---|---|---|---|
| M224 | 60 mm, barrel 1.0 m | 0.79 × 0.60 × 0.99 | (−0.15, 0, 0.02) the tube's foot | (−0.15, 0, 0.02) | 0.98 | 77° |
| M252 (M224 ×1.27) | 81 mm, barrel 1.25 m | 1.01 × 0.77 × 1.25 | (−0.20, 0, 0.03) | (−0.20, 0, 0.03) | 1.25 | 77° |
| M120 | 120 mm, barrel 1.76 m | 1.39 × 0.84 × 1.68 | (−0.29, −0.07, 0.08) | (−0.29, −0.07, 0.08) | 1.69 | 64° |
| M-10 | 152 mm, 6.0 m trails spread | 6.00 × 2.04 × 1.69 | (+0.45, 0, 0.50) the top carriage | (+0.20, 0, 0.75) | 2.91 | 14° |
| minigun | M134 on a pedestal | 0.80 × 0.55 × 1.17 | (−0.09, 0, 0.83) the post top | (−0.09, 0, 0.93) | 0.49 | level |
| Flak 88 | 88 mm Flak 18/36, pedestal mount | 7.9 × 2.2 × 3.2 (at 0°) | (+0.45, −0.18, 0.78) | (+0.45, −0.18, 2.45) | 3.49 | level |
| sentry | twin-barrel automatic | 2.48 × 1.04 × 1.41 | (−0.25, 0, 0.50) | (−0.15, −0.28, 1.08) the gun pod (right) | 1.39 | level |
| HMG (pintle) | 12.7 mm, 1.8 m | 1.77 × 0.24 × 0.48 | (0, 0, 0.30) = your `WeaponPivotZ` | (0, 0, 0.30) | 1.11 | level |

⚠ **Pivots differ from HROT's own** (`LayingTurret(pivotZ: 0.3)` for the tubes, 1.0 for the 105): the drawn tube turns about its foot in the
base plate (0.02–0.08 m). ⭐ For the shots to leave the drawn muzzle, use the trunnion + muzzle above, or tell us yours and we move the drawing.

## ③ Crew seats — where a man goes and how he stands (the ask)

`SeatDto` X / Y / Z = **his feet** (Stand, Kneel: your `SeatPose` doc) or the **cushion** (Sit); facing in degrees, + = turned LEFT from forward.
Seat order = HROT's (Gunner 0, loader 1 for a two-man weapon).

| HROT type (kit) | seat | pose | X, Y, Z | facing | why there |
|---|---|---|---|---|---|
| 609 M224 | 0 Gunner | **Kneel** | −0.55, +0.35, 0 | 0 | behind the tube, left, at the sight |
| 610 81 mm | 0 Gunner | **Kneel** | −0.65, +0.45, 0 | 0 | behind, left, at the sight |
| 610 81 mm | 1 loader | **Kneel** | +0.30, −0.50, 0 | +90 | right of the muzzle (1.1 m up at 65°), facing the tube |
| 611 M120 | 0 Gunner | **Kneel** | −0.80, +0.50, 0 | 0 | behind, left, at the sight |
| 611 M120 | 1 loader | **Stand** | +0.35, −0.65, 0 | +90 | the muzzle is ~1.6 m up: he stands to drop the round |
| 612 (M-10) | 0 Gunner | **Stand** | −0.35, +0.75, 0 | 0 | the layer at the sight, left of the breech, behind the shield |
| 612 (M-10) | *1 loader — proposed* | **Stand** | −1.20, −0.10, 0 | 0 | between the trails behind the breech (612 is `Static`: one seat today) |
| 602 minigun (on the ground) | 0 Gunner | **Stand** | −0.75, 0, 0 | 0 | behind the grips (1.0 m up) — ⚠ 602's mounts are Door \| Pintle: a ground pedestal needs `Ground` added |
| Flak 88 *(new type)* | 0 Gunner | **Kneel** | +0.31, +1.00, 0 | −90 | at the traverse handwheel on the pedestal, facing it |
| Flak 88 *(new type)* | 1 loader | **Stand** | −0.90, −0.80, 0 | +90 | right of the breech |
| 104–110 pickup | 1 Gunner | **Stand** (was Kneel) | −1.75, 0, **0.87** | 0 | ⭐ behind the post's grips: the pintle is 1.9 m up, a kneeling man's hands would be ~1 m under it. Bed floor 0.87 (yours 0.85 ✓) |
| 104–110 pickup | 2 Station | — | **−1.03**, 0, 1.58 (was −1.30) | — | where the drawn post stands (its top 1.88 m) |
| 104–110 pickup | 0 Driver | Sit | +0.25, +0.42, 0.73 | 0 | the cab (left-hand drive) |
| 600 / 601 / 608, HMG | — | — | — | — | worked from the host's seat (600 / 601) or nobody (608): no drawn seat |

⭐ **The IG draws a SITTING man with its seat clip; a standing / kneeling man with YOUR stance** (no clip). ⇒ please send Crouch for a man in a
Kneel seat (if you do already, ignore). Pictured `2026-12-25` (`hrot_vehiclelab.py`): every seat above with a soldier in it, on the ground, at the gun.

## ④ The vehicles — HROT has no type for these

| kit | real | size L × W × H | turning parts | crew |
|---|---|---|---|---|
| `NC/DA_Spaag_ZSU234` | ZSU-23-4 Shilka, 4 × 23 mm | 7.04 (6.54 hull) × 2.98 × 2.80 (radar up 3.78) | turret ring (−0.15, 0, 1.59); guns' trunnion (+1.35, +0.04, 1.95), muzzles 1.87 ahead, 4 barrels | 4, closed (not drawn) |
| `NC/DA_Recon_Fennek` | Fennek recon, a 40 mm GMG on its roof station | 5.59 × 2.49 × 2.40 (antennas 4.0) | station ring (+0.42, −0.63, 1.90) (right of centre); GMG trunnion (+0.65, −0.60, 2.20), muzzle 0.82 | 3, closed |
| `DA_Pickup_Technical` | pickup technical (above) | 5.30 × 1.93 (2.30 with mirrors) × 1.88 | — (its gun is the weapon entity) | ③ |
| `NC/DA_Air_FA18C` | F/A-18C Hornet | 17.07 × 12.3 × 4.75 | landing gear hidden in flight (as the other jets) | pilot, closed |
| `NC/DA_Car_DefenderPolice` | Land Rover Defender 110, police livery ("Milicija") | 4.60 × 2.04 × 2.28 | — | 5 seats, closed |
| `Weapons/DA_Ws_Flak88` | 88 mm Flak 18/36 on a pedestal (a weapon system, like 615) | ② | ② | ③ |
| `Weapons/DA_Ws_HowitzerM10` | 152 mm M-10 — if you want it as its own type, not only 612's stand-in | ② | ② | ③ |

## ⑤ The asks

1. ⭐ **The crew seats' places and poses in ③** for 609 / 610 / 611 / 612 (+ the proposed loader), and the pickup's gunner and station.
2. **An un-laid tube's GunPitch:** what do you send before the first lay? GunPitch 0 draws the tube lying flat on its bipod. ⭐ Lean: send the lower
   limit (45°) when not laid.
3. **Crouch for a man in a Kneel seat** (③), if not already.
4. **The pivots and muzzles in ②** — use them, or tell us yours (shots from the drawn muzzle).
5. **New types + DIS** for ④: the ZSU-23-4, the Fennek, the F/A-18C, the police Defender, the Flak 88 (a weapon system), and optionally the
   152 mm M-10. ⭐ We key by TKB id (`KitsByType`), as for the boats. Their crew numbers and weapons are yours to set; the drawn ones are in ④.
6. Optional: `Ground` for 602 (the pedestal minigun stands on the ground).

## Not drawn / limits

- ⚠ A mortar's **bipod turns with the tube but does not fold**: far from the modelled elevation (77° / 64°) the tube leaves the bipod's collar.
- ⚠ The 105 mm is drawn as a 152 mm M-10 (a bigger, older gun) until a 105 model comes.
- ⚠ The Flak 88's pedestal was drawn lower than the model's (the model's trunnion stood 3.75 m up): now 2.45 m.
- The user's links to the **M2 Browning** and the **2A65 Msta** were not among the downloads: those two are still to come.

Sources (models): Sketchfab — M224 (Jan Češnjevar), M120 Tampella (ForkyForklift), 152 mm M-10 and Flak-88 (Muhamad Mirza Arrafi), L4D2 minigun
(Ilshat52), Sentry "Darwin" (seangorman) — CC-BY; ZSU-23-4, Fennek, F/A-18C, Defender (42manako) — CC-BY-NC; pickup technical (Mateusz Woliński) —
Sketchfab Standard. Credits: HrotUnreal `THIRD_PARTY.md`.
