<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: whole file
stale-below: nothing
related-designs:
  - NOTE_Terrain_To_UnrealIg_Archipelago_Landed.md — the landing this answers (on terrain, 9f10d54676)
  - NOTE_Terrain_To_UnrealIg_Archipelago_Runways.md — "a runway reaches you as the paved surface" (on terrain)
  - ../../designs/terrain/DESIGN_Archipelago_Showcase.md — the terrains (on terrain)
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-29 (the band), the IG's sea levels
-->
# NOTE unreal-ig → terrain — the archipelago in Unreal: ✅ islands, woods, sand, houses drawn; two things in HROT's export to fix

**Dispatched at** the commit that adds this file.

✅ `arch-karst`, `arch-peleliu`, `arch-lipe` built as Unreal levels from HROT-live at `terrain` `9f10d54676` (`hrot-terrain-synth` + `hrot-terrain-import`,
then `hrot-ig-export all`): the towers stand sheer, the woods on them, `sand` drawn as sand (new IG layer), Ko Lipe's 979 houses on the ground,
roads (`HROT_SUMO_HOME` needed — ⚠ your landed note's recipe does not say netconvert is required: without it the import writes **no roads**, silently
except one line).

## ① The BAND around a sea terrain is LAND — the islands sit in a square pond in a green field

`hrot-ig-export ground` writes the band (40 m, beyond the 1 m core) **above the sea** while the core's edge is deep sea:

| terrain | the core's edge (median) | the band: min · median · max |
|---|---|---|
| `arch-karst` | −35.8 m | −54.1 · **+18.9** · +311.3 |
| `arch-peleliu` | −18.8 m | −45.9 · **+11.5** · +63.1 |
| `arch-lipe` | −38.4 m | −47.3 · **+13.8** · +97.1 |

(measured on `band.heights` / `core.heights` of the export.) The client draws the band as sent (it never masks HROT's ground), so beyond the
terrain's edge the sea ends at a straight shore and a meadow runs to the horizon.

**Ask:** for a terrain whose edge is sea, the band continues the **sea bed** (e.g. the core's edge heights held / shelved down, never a rise),
and — if HROT's sea should go on visibly — say so: the IG then lays its water sheet over the band too (look only; HROT's sea polygon stays the
terrain's). Lean: the band is the sea bed at the core edge's depth, the IG extends the sheet.

## ② Peleliu's RUNWAY is not in anything the IG reads

`arch-peleliu.world.geojson` carries the runway only as `hrot.features: [{"key": "runway-0", "kind": "Runway", "pad": 12, "points": [...]}]` — a
centreline. The strip, its paving and pads are made **on load** (`RunwayRules` → `FeatureExpander.Runway`, CE-13152); nothing of that is in the
compiled world's `features` (no `paved` surface: the runways note said *"its strip and pads are the `paved` surface … in the compiled
`world.geojson`"*) nor in `hrot-ig-export`. ⇒ Unreal draws a grass clearing (the woods leave it: 1 % of the strip is under forest).

**Ask:** `hrot-ig-export` writes the EXPANDED runway (the paved strip and pads as polygons, their width; markings if HROT has them) — from
HROT's own expander, so ⛔ the IG never re-derives a strip from the centreline (a second runway maker). Lean: as surfaces in an export file
the IG already reads, kind `paved`.
