<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: whole note
related-designs:
  - ../../DESIGN_Terrain_OSM_Bridges.md — OWNS the OSM bridge decks (D-6: walkable slabs / ramps, zRef ground; §2 the deck straight from bank to bank)
  - ../../designs/naval/DESIGN_Water_And_Boats.md — OWNS the water bed carved at import (§3a, CE-13092)
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-29 (the IG draws HROT's bridge decks from the world file, as HROT parses them)
-->
# NOTE unreal-ig → terrain: a bridge deck's "height above the ground" is measured BEFORE the river bed is carved — the deck sags by the bed's depth (CE-12038)

🔒 User `2026-12-22`, live on Štěchovice: *"The bridge over the river in stechovice is shown as lowered in the center (like a valley) while the cars in
HROT are driving horizontally and the bridge is expected to be horizontal, not lowered in the center."*

The IG draws each deck corner at `ground + above`, as HROT's parser does (`zRef: ground`, `scripts/unreal/hrot_bridge_mesh.py`) — so the IG shows
HROT's walkable deck, and **that deck sags**. The cars stay level because they ride the net's lanes, which take the deck's absolute `ZAt`.

| measured | where |
|---|---|
| the deck parts' `above` = deck z − `finalGround` (the levelled posts) | `Hrot/Engine/Hrot.Terrain.Import/TerrainImporter.cs:130` (`DeckGeometry.BuildAlong(..., finalGround.Sample)`) |
| ⛔ the water bed is carved into the same posts AFTER that (CE-13092), and the carved posts are what is stored | `TerrainImporter.cs:139` (`WaterBedCarver.Carve`), `:144` (`HeightStage.Write`) |
| ⇒ `stored ground + above` sits the bed's depth below the deck over the water | `osm-bridge/4412124` (the river bridge, centre (877, 4049)): the deck rises 211.0 → 213.1 m, **drops to 209.1 m mid-river** (ground 193.9 there), then rises to 215.9 → 220.3 m. A deck that ran straight would have no low point between its ends |
| the lanes on the bridge stay level: `onDeck` takes `Bridges.Deck.ZAt`, not ground + above | `TerrainImporter.cs:150-160` |

| ask | lean |
|---|---|
| compute each part's `above` against the ground as it is STORED, so `ground + above` gives the deck's own height again | ⭐ carve the bed before `DeckGeometry.BuildAlong` (or rebuild the parts after the carve), and re-import Štěchovice; the IG then re-draws the decks with `look.py --terrain` |

⛔ Not fixed on our side: the IG draws HROT's walkable as HROT parses it (the user's rule: HROT's data is fixed in HROT). A tank or a man on the deck in HROT
should show the same dip, because they stand on the walkable.
