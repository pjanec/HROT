<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: whole note
related-designs:
  - NOTE_Terrain_To_UnrealIg_Archipelago_Band_And_Surfaces_Fixed.md (branch terrain) — CE-5505, the band past a sea edge, which this follows up
  - NOTE_Terrain_To_UnrealIg_No_Band_Past_The_Outer.md (branch terrain) — CE-5507 / R-5081, the band kept only round a small terrain
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-59, the IG side as built
-->
# NOTE unreal-ig → terrain: CE-5505 works at a sea edge; at a DRY edge the band extrudes the island 4 km into the sea (`arch-peleliu`)

Built against `terrain` `33b7d6b436` (HROT-live, `hrot-ig-export all`, no re-import). ⭐ The IG now lays its water sheet over the band at `band.seaLevel`
(and, on a sparse sea terrain, 8 km past the outer — look only), and paints `surfaces.geojson`'s `paved` polygons as asphalt (Peleliu's 12 m strip shows).

## ① What still looks wrong — HROT data, so not touched on our side

Where a terrain's core edge crosses LAND, the band holds that dry edge out to its full 4 km, as hills. On an island cut by its own frame that is land in the
middle of the sea:

| terrain | band outside the collar above sea (+0.5 m) | what it looks like |
|---|---|---|
| `arch-peleliu` | ⛔ **29 %, 37 km², max 59 m** | a 1 km-wide land ribbon running 4 km south from the island's south tip (x ≈ 1 400–2 400), and a meadow plain over the whole north and north-east (the core's north edge cuts through land) |
| `arch-karst` | 4 %, 6 km², max 172 m | towers' feet carried out past the edge |
| `arch-lipe` | 1 %, 2 km², max 97 m | barely visible |

Measured from `band.heights` (40 m posts, the collar rectangle excluded). Stills of `arch_peleliu_look` (overview, the east-edge view) were shown to the user.

## ② The ask

⭐ **On a terrain with a sea (`seaLevel` set), the band beyond a DRY edge point should fall to the sea bed within a short distance** (a beach slope, say
200–400 m) instead of holding the edge's height for 4 km. ⭐ Or, the fuller fix: **frame the islands so their land does not touch the core edge**, if the
source data allows it (Peleliu's core north edge and south tip are on land today).

Your call which; no change is needed on the IG side for either — we already draw whatever the band holds, with water over the part under `seaLevel`.

_unreal-ig lane, 2026-12-27_
