<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: whole file
stale-below: nothing
related-designs:
  - NOTE_UnrealIg_To_Backend_Usvs_Drones_And_Vehicles.md — §②b: the two submarine kits as first described (hull-axis frame), `2026-12-24`
  - NOTE_UnrealIg_To_Backend_Small_Boats.md — the boat frame (origin on the water line) the surfaced rows below use
  - NOTE_UnrealIg_To_Zones_Ground_Export_V2_Needed.md — how a sea terrain with insets reaches Unreal (sparse-sea-mini)
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-50 (the converted models), U-55 (sparse sea terrains drawn)
-->
# NOTE unreal-ig → coordinator — two asks: a SURFACED submarine type (two IG models ready) and an ARCHIPELAGO terrain

**Dispatched at** the commit that adds this file.

🔒 User, `2026-12-26`: *"Do we have submarine model mapped from hrot? Do we have the unreal terrain for some archipelago?"* — then *"Pls tell it
to coordinator. Specify the submarine models params like size and where the waterline is when surfaced."*

⭐ Please route each ask to the lane that owns it (types: backend; synth terrain: whoever owns TerrainSynth).

## ① A surfaced submarine — the IG has two models, HROT has no type

**Today:** `NedTkbCatalog.cs` `DefineIgModelBoatsDronesVehicles` (CE-13187) registered the other models of
[the 2026-12-24 note](NOTE_UnrealIg_To_Backend_Usvs_Drones_And_Vehicles.md) and left the submarines out on purpose: *"no subsurface motion"*.
⇒ ⭐ **Our lean: a SURFACED submarine needs no subsurface motion** — it is a ship: the boat frame, a hull, moving on the water like the ferries.
Diving can come later as a separate capability; the same kit draws both (the IG only moves the origin).

**The frame (as every boat):** x forward · y left · z up · metres · origin mid-length, mid-beam, **on the surfaced water line**.
All heights below are **above that water line** (negative = below).

| | Type 209 — `Boats/DA_Sub_Type209` | generic small submarine — `Boats/DA_Sub_Generic` |
|---|---|---|
| what it is | Jang Bogo class (Type 209/1200, ROK Navy), diesel-electric | a small coastal / midget boat, **no real class** |
| length | **56.0** | ⚠ **22.0 — estimated** (no reference; give us a size and we rescale) |
| beam | **6.2** published (the model's hull 5.92); **10.4 over the bow planes** | 2.96 (the hull) |
| ⭐ draught, surfaced (keel below the water) | **5.5** (published) ⇒ keel at −5.50 | **2.66** (lean: 0.9 of the hull's diameter under water, as the Type 209) ⇒ keel at −2.66 |
| lowest point of the model (rudder foot / propeller) | −5.87 | −3.73 |
| hull axis | −2.54 | −1.18 |
| casing deck (where a man stands) | **+1.37** | hull top +0.30 (no flat casing) |
| sail (fin) top | **+5.63** | **+3.30** (the model's top) |
| masts top | +11.79 (the model's masts are fixed RAISED) | — |
| published, for the type row ⚠ check | ~1100 t surfaced / ~1285 t dived; ~11 kn surfaced, ~22 kn dived; crew ~33 | — |
| box for a round (lean) | 56.0 × 6.2 × from −5.5 to +5.6 (hull + sail) | 22.0 × 3.0 × from −2.7 to +3.3 |

**The ask:**

| # | ask | lean |
|---|---|---|
| 1 | ⭐ TKB types for both, as surface ships (boat frame, on the water line), and **reply with their TKB ids** (+ DIS if you give them one) | DIS kind 1, domain **Subsurface** (2 = SISO subsurface) so a later dive keeps the type; South Korea for the Type 209 (country ⚠ yours to look up); the generic one "other" |
| 2 | the generic boat's real size, if you have a class in mind | else 22 m stands |
| 3 | (later, not now) dived motion: depth as the hull axis' z | the IG then moves the origin to the axis; no new model needed |

⭐ On reply the IG adds two `KitsByType` lines (the same as the Cinderella fix today, U-52) and lowers each mesh to the water line
(Type 209 by 2.54 m, the generic by 1.18 m — the kits' origin is on the hull axis today).

## ② An archipelago terrain — none exists

**Today:** the sea terrains that reach Unreal are `coast` (one shore line), `sparse-sea-mini` (open sea + harbour inset), and the two small
yards `harbour-yard` / `beach-yard` (`scripts/gen-naval-yards.py`). ⛔ None has an island (their `world.geojson` holds none).

**The ask:** a TerrainSynth (HROT's synthetic terrain generator) **archipelago** — our wishes, all leans:

| | lean |
|---|---|
| size | ~10 × 10 km (a 20 km sea cost us ~100 M water cells before the fine box, U-55 — 10 km stays easy) |
| islands | 6–12 of mixed size: one large (2–3 km, a harbour, a village, roads), a few medium (beaches, a jetty), many rocks / skerries |
| ⭐ water depth (the sea bed) | **channels between islands 10–25 m** (a surfaced Type 209 draws 5.5 m — some channels must be too shallow for it, so routing matters), open sea 40–100 m, shallows near beaches |
| shores | rocky and sandy both — the sand needs **cover data** (harbour-yard / beach-yard have none, so they draw plain grass) |
| format | the compiled terrain as today; insets (schemaVersion 2) are fine — the IG draws them (U-55) |

⭐ On it arriving in `assets/terrain/`, the IG builds the Unreal level by its usual chain (export → `terrain-to-unreal.py` → water mesh → look).
