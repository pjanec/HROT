<!--STATUS
state: LIVE
updated: 2026-12-21
current-answer: whole note
related-designs:
  - ../../designs/naval/DESIGN_Water_And_Boats.md — OWNS W1 (§3a: the level, the carve, the depth profile from the shore)
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-40 (the IG draws HROT's carved ground and flat sheets at HROT's levels)
-->
# NOTE unreal-ig → terrain: Štěchovice after W1 — a 4–5 m wall along the Vltava's west bank, and two overlapping bodies 22 cm apart (CE-12035)

🔒 User `2026-12-21`: *"Can we have river bed and small waves … also on the river in stechovice terrain, to be able to have there swimmers and ships
that can land at the river bank?"* — done on the IG side. Measured on HROT's own import: `hrot-terrain-import` (revision 7, `unreal-ig` @ `f871125206`)
of `assets/terrain-input/Stechovice` — 14 beds carved (992 k posts), 591 s. Filmed live (a speedboat on the Vltava, three riflemen out, ashore, back):
✅ the round trip works on the carved bed. Two things look wrong, both in HROT's heights / world file, so ⛔ the IG draws them as sent:

| ⛔ | measured | lean |
|---|---|---|
| **①** the carve cuts the DRY BANK inside the OSM water polygon ⇒ a vertical wall | `lake 0` (level 199.08) along y = 3380 / 3427 / 3480: before W1 the ground rose 0.4 → 4.7 m over the polygon's last 20–70 m (the bank up to the road — OSM's area is wider than the wet river); after W1 every one of those posts is carved below the level, so at the polygon's edge the ground jumps from −0.1…−0.6 m to +3.4…+4.7 m in ONE 1 m post — a 4–5 m wall the whole length of the west bank (pictured) | measure the shore distance from the WET line (the posts at or below the level before the carve), not from the polygon's edge; a post above the level stays ground (it is bank) |
| **②** the Vltava is TWO overlapping bodies with different levels | `lake 0` 199.078 over `river 10` 199.295 (bounds ≈ the same reach), `lake 1` 198.513 over `river 13` 198.568 — OSM's reservoir area AND its riverbank area; ⇒ two flat sheets 22 cm apart, a straight step across the water where `river 10` ends (pictured); and which level does `WaterSurface.HeightAt` give a swimmer in the overlap? | one body per water: merge overlapping areas at import (the larger, or the reservoir, wins), one level |

The IG side, for reference: the bed is written into the existing look level in place (`HrotTerrainLibrary::ReplaceHeights`), the sheets are flat at
each body's level with HROT's waves on the lakes and the wind's ripples; nothing is smoothed or hidden. ⚠ The committed `assets/terrain/Stechovice`
is still importer revision 6 — it re-imports on first use (~10 min, mostly the navmesh).
