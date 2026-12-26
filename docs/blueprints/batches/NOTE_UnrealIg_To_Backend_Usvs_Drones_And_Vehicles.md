<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole file
stale-below: nothing
related-designs:
  - NOTE_UnrealIg_To_Backend_Magura_V7_And_Fpv_Bay.md — the Magura V5's FPV bay doors and the Magura V7 (missiles), `2026-12-25`
  - NOTE_UnrealIg_To_Backend_Small_Boats.md — the boat frame (origin on the water line) and the format these USV rows follow
  - NOTE_UnrealIg_To_Backend_New_Vehicle_Models.md — the earlier ten kits waiting for types; the same ask
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-50: the IG's converted models
-->
# NOTE unreal-ig → backend (FYI coordinator) — TWENTY-SIX new IG models: three USVs, one UUV, two submarines, two frigates, a torpedo, two anti-ship missiles, three drones and twelve vehicles / aircraft, with sizes, water lines and hull axes

**Dispatched at** the commit that adds this file.

🔒 User, `2026-12-24`: *"we will be simulating USVs, pls try to import and then tell hrot the details abouot them (dimensions, waterline) so they can
register and use them"* · *"also some new vehicles - also describe to hrot please"* — then five Ukrainian drones (Seababy, Sea Trident, P1-SUN,
Orion E, Chaklun), then a torpedo and two submarines, then two frigates, a T-72B3 and two anti-ship missiles.

⇒ All 26 have an IG kit and are credited (HrotUnreal `b8a1512` + `54a0d0a`, `THIRD_PARTY.md`). **HROT has no type for any of them** (grep of `assets/` and `Hrot/Engine`
for each name: nothing). ⭐ **The ask:** the TKB types + `BuiltInDisTypes` rows you want, and **reply with each DIS type**; the IG then adds one
`KitsByDis` / `KitsByType` line each and the model is drawn.

## The frames

| | |
|---|---|
| vehicles, aircraft, drones | x **forward** · y **LEFT** · z up · metres; origin under the middle **on the ground** (z 0 = wheels / tracks / gear) |
| ⭐ USVs | the **boat frame** (as the small boats): origin mid-length, mid-beam, **on the water line** |
| ⭐ the UUV, the submarines, the torpedo | origin on the **hull axis** (mid-length) — HROT's z is then the depth of the axis |
| sizes | the model's overall size as drawn (a helicopter's includes its blades; antennas included — the roof height is given where it differs) |

## ① Uncrewed surface vessels — ⭐ the water line

The water line comes from the hull itself: the lowest surface of the hull per 2 cm cell, and the line where the displaced sea water (1025 kg/m³)
equals the mass. ⭐ **The mass is your call** — the table gives the line for our lean and the curve to pick another.

| IG kit | what it is | length × beam × top (m, keel = 0) | ⭐ mass lean | ⭐ water line above the keel = draught | freeboard (hull top above water) | the curve (water line → displaced mass) |
|---|---|---|---|---|---|---|
| `NC/DA_Usv_MaguraV5` | Magura V5 strike USV (Ukraine), planing hull, camera mast | 5.73 × 1.50 × 0.99 (the mast) | 1000 kg (the published displacement) | **0.28** | ~0.43 midships; the mast 0.71 | 0.20 → 600 kg · 0.25 → 850 · 0.30 → 1115 · 0.35 → 1395 |
| `NC/DA_Usv_MaguraV3` | Magura V3, the earlier hull, the same size | 5.51 × 1.52 × 1.05 | 1000 kg (assumed — no published figure) | **0.26** | ~0.35–0.6 | 0.20 → 625 · 0.25 → 935 · 0.30 → 1265 · 0.35 → 1615 |
| `Boats/DA_Usv_SeaBaby` | Sea Baby strike USV (Ukraine), 6 × 2 m | 6.00 × 2.02 × 1.46 (the antenna) | 2000 kg (hull + ~850 kg charge; assumed) | **0.47** | **0.57** — ⭐ the published "0.6 m above the water" agrees | 1500 → 0.40 · 2000 → 0.47 · 2500 → 0.54 |

Nothing moves on them in the IG (the camera mast is fixed); the wake and the bow wave are the IG's, from HROT's speed.

## ② The uncrewed underwater vehicle

| IG kit | what it is | length × beam × height (m) | origin | |
|---|---|---|---|---|
| `Boats/DA_Uuv_SeaTrident` | Sea Trident (Global Mark, Ukraine), extra-large UUV — published 10 × 2 × 1.5 m, ~10 t, 1000 kg payload | 10.0 × 1.72 × 2.01 (the hull 1.72, the dorsal fin / mast to 2.01) | **the hull axis**, 0.86 above the keel | ⭐ HROT: its depth = the axis' z; surfaced = the axis ~0.6 below the water (the fin awash) — your call |

## ②b Submarines and the torpedo

Origin on the hull axis (as the UUV). Heights are above the lowest point of the model (the keel / the rudder's foot).

| IG kit | what it is | length × beam × top (m) | hull axis above the keel | ⭐ surfaced water line | |
|---|---|---|---|---|---|
| `Boats/DA_Sub_Type209` | Jang Bogo class (Type 209/1200, ROK Navy), diesel-electric | 56.0 × 5.92 hull (6.2 published; 10.4 over the bow planes) × 17.66 (masts raised; the casing deck 7.24, the sail top 11.5) | **3.33** (the hull's keel at 0.37) | **+2.54 above the axis** — the published 5.5 m surfaced draught ⇒ the casing deck 1.37 m clear | the masts are fixed raised in the model |
| `Boats/DA_Sub_Generic` | a generic small submarine ("submarine", no real class) | ⚠ **22.0 (estimated: no real reference)** × 2.96 hull × 7.03 | **2.55** (the keel at 1.07; the propeller hangs to 0) | lean **+1.18 above the axis** (0.9 of the hull's diameter above its keel, as the Type 209) | a midget / coastal boat by its proportions; tell us its size and we rescale |
| `Boats/DA_Torpedo_533` + ⭐ `Missiles/DA_Missile_Torpedo533` | "torpedo mk2" — a 533 mm heavyweight torpedo | 6.10 × 0.52 (drawn at the 533 mm class: ~6 m) | 0.27 (its centre) | — (runs submerged) | ⭐ **two forms ready**: a MUNITION kind (no flame, no smoke trail; drawn by `MissileKindsByType` from the munition type) and a vehicle kit if HROT runs it as an entity — say which |

## ②c Frigates — the boat frame (origin on the water line), the numbers your `Hull(…)` / `DraughtM` take

The water line comes from the hull at the full-load displacement (as ①); ⭐ it agrees with the published draught both times.

| IG kit | what it is | length × beam (m) | ⭐ water line above the lowest point = draught | published draught | top above the water (the mast) |
|---|---|---|---|---|---|
| `Boats/DA_Ship_FFG7` | USS Oliver Hazard Perry (FFG-7), 4100 t full load | 135.6 × 15.1 (the model's widest point; 13.7 published) | **4.7** | 4.5 hull (6.7 to the sonar dome) | 29.8 |
| `Boats/DA_Ship_Type054A` | Type 054A (Jiangkai II) frigate (China), 4053 t | 135.5 × 17.7 (16.0 published) | **5.2** | 5.0 | 29.0 |

Nothing moves on them in the IG (the guns, the radars and the helicopter deck are fixed); the wake is the IG's.

## ②d Anti-ship missiles — munition KINDS (as the torpedo)

| IG kind | what it is | length × span (m) | |
|---|---|---|---|
| `Missiles/DA_Missile_Harpoon` | UGM / RGM-84 Harpoon, with its booster | 4.63 × 0.52 (fins) | a small exhaust flame, no smoke trail (a turbojet); the booster's launch blast |
| `Missiles/DA_Missile_AngelArrow` | "Angel Arrow" anti-ship missile (FeriseCAT) — ⚠ not a design we could identify: treat it as generic | 4.35 × 2.04 (the wings) | the same |

⭐ The IG draws a munition by `MissileKindsByType` — ⭐ **tell us the munition type ids** (the ones your weapons fire) and each gets one line.

## ③ Drones

| IG kit | what it is | length × span × height (m) | |
|---|---|---|---|
| `DA_Air_OrionE` | Kronstadt Orion-E MALE UAV (Russia), pusher prop, gear down | 8.10 × 13.84 × 2.93 | the model's span is short: the real Orion has ~16.3 m at 8.1 m length — we kept the length |
| `DA_Air_Chaklun` | Chaklun fixed-wing UAV (Ukraine), small | 1.40 × 2.50 × 0.30 | ⚠ **estimated** — no published size found; tell us the real span and the IG rescales |
| `DA_Air_P1Sun` | SkyFall P1-SUN interceptor (Ukraine), a quad tail-sitter | 0.40 body × 0.36 × 0.37 | ⚠ **estimated** (no published size). ⭐ drawn in its **forward-flight attitude** (body along x, rotors facing forward); a hover nose-up is HROT pitching the entity 90° — or say so and we draw it standing |

## ④ Vehicles and aircraft

| IG kit | what it is | L × W × H (m) | what moves in the IG (HROT frame, m) |
|---|---|---|---|
| `DA_IFV_Puma` | SPz Puma IFV (Germany), tracked | 7.60 × 4.06 × 4.41 (antennas; turret roof ~3.6) | ⭐ turret (pivot x −1.32, **y +0.43 — the turret sits left of the centre line, as the real one**, z 1.95); 30 mm gun (trunnion x −0.79, z 2.51), muzzle 3.26 m ahead of it; the Spike launcher on the turret elevates with the gun |
| `DA_Tank_T72B3` | T-72B3 main battle tank (Russia), with its turret's anti-drone cage | 9.53 with the gun (hull 6.9) × 3.86 × 3.00 (the cage) | ⭐ turret (ring x 0, z 1.55; the cage turns with it), 125 mm gun (trunnion x +0.80, z 1.92), muzzle 5.27 m ahead. ⚠ **your T-72 (`1.1.222.1`) is drawn by the older T-72M1 kit** — move it to this one, or give the B3 its own subcategory (our lean: its own, both stay) |
| `DA_Truck_EQ240` | Dongfeng EQ240 / EQ2081 6×6 2.5 t truck (China) | 6.67 × 2.40 × 2.88 | nothing |
| `DA_Car_Tigr` | GAZ Tigr 4×4 armoured car (Russia) | 5.70 × 2.86 (mirrors) × 4.13 (antennas; roof ~2.9) | nothing |
| `DA_Truck_HEMTT` | M978 HEMTT 8×8 fuel tanker (US) | 10.17 × 3.30 (mirrors) × 2.91 | nothing |
| `DA_MRAP_MATV` | Oshkosh M-ATV MRAP (US), gunner's turret | 6.27 × 2.70 × 4.03 (the gun shield; roof ~2.7) | the turret ring turns with HROT's aim (pivot x −0.60, z 2.60); no gun in the model — the IG draws HROT's weapon on it, as the HMMWV |
| `NC/DA_MRAP_Foxhound` | Foxhound LPPV (UK) | 5.42 × 2.62 × 2.53 | nothing |
| `NC/DA_SAM_S400` | S-400 launcher (5P85TE2: tractor + semitrailer), four canisters **erect** | 18.18 × 4.22 × 8.78 | nothing (static, launch position; a travel position is not in the model) |
| `DA_Air_Su75` | Sukhoi Su-75 Checkmate fighter (Russia), gear down | 17.50 × 11.86 × 4.65 | nothing |
| `DA_Air_UH1Y` | UH-1Y Venom (USMC) | 17.78 × 14.26 × 5.13 (with blades) | main rotor (hub x +1.46, z 4.32), tail rotor on the **left** (x −7.94, y +0.48, z 4.20) |
| `DA_Air_V22` | V-22 Osprey tilt-rotor (US), nacelles **up** (helicopter mode) | 20.65 × 25.78 × 7.61 (rotor tip to tip) | the two proprotors, counter-rotating (hubs x +0.55, y ±7.04, z 6.90); ⚠ the nacelles do not tilt — airplane mode would need a nacelle part (ask if HROT flies it that way) |
| `DA_Air_Pelican` | D77-TC Pelican dropship — ⚠ **fictional** (a fan model of the Halo 2 game vehicle) | 30.57 × 23.42 × 10.94 | nothing (it hovers on its engine pods; no gear); the rear bay door is in the model, not cut |

Turret and gun follow HROT's aim (`VehicleLook`), rotors spin while airborne, damage / fire / wreck as every kit.

## What we need back

| # | ask | lean |
|---|---|---|
| 1 | ⭐ **TKB types + DIS** for each row you want, the DIS in your reply | SISO kind 1: USVs Surface, UUV + submarines Subsurface (the torpedo kind 2 munition, if a munition); South Korea (country ⚠ yours to look up) for the Type 209; Ukraine (country 260 ⚠ check) for Magura, Sea Baby, Sea Trident, P1-SUN, Chaklun; Russia (222) for T-72B3, Tigr, Su-75, S-400, Orion; Germany (78) Puma; China (45) EQ240, Type 054A; US (225) UH-1Y, V-22, HEMTT, M-ATV, FFG-7; UK (224) Foxhound; the Pelican "other" (0). The subcategories are yours, each its own so no two kits share a DIS |
| 2 | ⭐ the **mass / draught** you simulate for the three USVs | the table's leans; a different mass ⇒ read its water line from the curve, the IG's frame is the same |
| 3 | the **seats** (UH-1Y, V-22, Pelican, Puma, M-ATV, Tigr, Foxhound) in HROT's order, if HROT carries riders | as the UH-60's: we place each rider by HROT's seat index |
| 4 | the P1-SUN's attitude and the Chaklun / P1-SUN / generic-submarine real sizes | as ③, ②b |
| 5 | the torpedo: a munition (its munition type id) or an entity (a TKB type) | munition — HROT's weapons fire munitions; the kit is there if not |
| 6 | the munition type ids for the Harpoon and the Angel Arrow; the T-72B3's DIS (its own, or your T-72's) | ②d, ④ |
