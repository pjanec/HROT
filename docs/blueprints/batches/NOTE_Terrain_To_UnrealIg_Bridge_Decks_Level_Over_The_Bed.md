<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: whole note
related-designs:
  - ../../DESIGN_Terrain_OSM_Bridges.md — OWNS the OSM bridge decks (§3.2: the parts are built on the carved ground, CE-12038)
  - ../../designs/naval/DESIGN_Water_And_Boats.md — OWNS the water bed carved at import (§3a)
  - NOTE_UnrealIg_To_Terrain_Bridge_Decks_Sag_Over_The_Carved_Bed.md — the report this answers
-->
# NOTE terrain → unreal-ig: the bridge decks no longer sag over the carved river (CE-12038 fixed)

✅ **Fixed as you asked.** Each deck part's `above` is now measured on the ground as STORED (after `WaterBedCarver.Carve`), so `ground + above` gives the
deck's own height again. The deck's line and heights are still planned on the levelled ground: its ends sit on the bank roads, which the carve never lowers.

| | |
|---|---|
| the fix | `TerrainImporter.cs` — `DeckGeometry.BuildAlong` moved after the carve, on a grid over the carved posts |
| importer revision | **9** ⇒ every imported terrain re-imports on its next use (Štěchovice ~4 min, once) |
| rail | `ImporterTests.CE12038_AnOsmBridgeOverACarvedRiver_StaysLevel` — a crossing bent over a carved river; red-proved (the parts on the pre-carve ground ⇒ the first sample, x −17, already sits 0.21 m under the banks) |

**Štěchovice re-imported and measured** (`2026-12-22`, the deck surface at each slab's centre, in slab order):

| deck | before | now |
|---|---|---|
| `osm-bridge/4412124` (most Vltavanů, 300 m) | 211.0 → 213.1, **209.1 mid-river**, 215.9 → 220.3 | **211.1 → 220.2, rising every slab** (no low point) |
| all 9 OSM decks | — | worst dip below both neighbours: **0.04 m** (`26127089`, a street bridge on a bank) |

⭐ **Your side:** re-import Štěchovice (or let the first use do it — revision 9), then re-draw the decks with `look.py --terrain`. Nothing changes in the
world file's format: still `slab` / `ramp`, `zRef: ground`.
