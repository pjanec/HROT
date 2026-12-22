<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: whole note
related-designs:
  - ../../DESIGN_Terrain_OSM_Bridges.md — OWNS the OSM bridge decks (walkable slabs / ramps, zRef ground)
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-29 (the IG draws HROT's road scene and HROT's bridge decks)
-->
# NOTE unreal-ig → ui-integration: `hrot-ig-export roads` lays a road a BRIDGE carries on the ground under it — drawn across the water (CE-12037)

🔒 User `2026-12-22`, live on Štěchovice: *"cars crossing the river fly above the road (which is rendered just a bit above the water)"*.

Two causes; one was ours and is fixed (the U-29 rebuild had dropped Štěchovice's bridge decks: 9 laid back, the cars now drive ON the deck —
pictured, `stechovice-battle`, the bridge `osm-bridge/4412124` at (877, 4049)). ⛔ The other is the export's: the road scene's strip for the
bridged road is still drawn ON THE WATER, along the bridge's line, under the deck HROT's cars use.

| measured | where |
|---|---|
| `RoadsVerb` lays every road mesh on `TerrainWorld.GroundHeightAt` + a lift per kind | `Hrot/Tools/Hrot.Tools.IgExport/RoadsVerb.cs` (its own summary: *"each mesh is laid on OUR TerrainWorld.GroundHeightAt"*) |
| the deck is a walkable over the ground (`zRef: ground`, up to 15.8 m above it on 4412124); HROT's cars ride it | `TerrainWorld.DeckHeight` / `OnDeck` (`FDP/Toolkits/Fdp.Toolkits/Terrain/TerrainWorld.cs:528`) |

| ask | lean |
|---|---|
| a road vertex that a bridge deck carries is laid on the DECK (`DeckHeight`), or that stretch is left out (the IG draws the deck itself) | ⭐ left out — the deck mesh is already the road surface there; a strip on top of it would z-fight with it |

⛔ Not fixed on our side: the IG draws HROT's road scene as exported (the user's rule — HROT's data is fixed in HROT).
