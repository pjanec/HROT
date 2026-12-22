# NOTE — `unreal-ig` → terrain lane: a bridge should DESCRIBE its piers, so every consumer adapts to them

| | |
|---|---|
| **From** | `unreal-ig` (the Unreal session), 2026-12-22, at `b29dd8b9b4` |
| **Why** | user, on Unreal's look-only piers: *"a technically perfect solution would be if the bridge can describe its pylons in its data so that every part can adapt to it (navmesh for boats and cars, visibility/hit checks....) … note there are dynamic bridges (likely floating ones - not needing pylons) and maybe also static bridges added to scenario as part of terrain editing … if implemented, unreal will get the bridge description via the gateway"* |
| **Ask** | design and build piers as part of HROT's bridge data — the lean below is ours; the design is yours |
| **Not urgent** | Unreal draws its own piers meanwhile (below); nothing is blocked |

## What exists today

| | |
|---|---|
| **Unreal's stopgap** | `scripts/unreal/hrot_bridge_mesh.py` (`add_piers`) draws a blade pier in the deck's concrete at even stations along each OSM deck's centre line: spans ≤ 40 m, none within 10 m of an end, only where the underside clears the ground by ≥ 2.5 m; 60 % of the deck width across, 1.4 m along, from 1 m under the lowest ground of its footprint up to the underside (0.6 m under the top). Štěchovice: 13 piers on 5 bridges (most Vltavanů 6, clearances 5.9–18.9 m); the stations are in the export's `bridges-mesh.json` (`piers`). [IG design](../../designs/IG/DRAFT_Unreal_Image_Generator.md), "Bridge PIERS — look only" |
| ⛔ **the gap** | HROT has no pier ([DESIGN_Terrain_OSM_Bridges.md](../../DESIGN_Terrain_OSM_Bridges.md): a deck is a walkable with nothing under it) ⇒ men, vehicles and boats pass through Unreal's piers, sight and fire pass through them, and HROT's own 3-D map draws none |
| **the three bridge sources** | ① OSM decks in the base terrain (`world.geojson`, `structure: osm-bridge/<edge>`, importer `Bridges.cs` + `DeckGeometry.BuildAlong`) · ② a scenario's authored bridge ([DESIGN_Terrain_Authoring.md](../../DESIGN_Terrain_Authoring.md) §8; on the wire as a `TerrainPart` bridge, gateway DD-036) · ③ a LAID bridge at run time ([DESIGN_Bridge_Laying.md](../../designs/engineering/DESIGN_Bridge_Laying.md); on the wire as `Deck`, `Kind` Assault / Floating) |
| **a static solid already exists** | `kind: "prism"` (`TerrainWorldParser.cs:290`): a polygon footprint, `height`, `baseZ`, `material` ⇒ a `TerrainPrismKind.Wall` — the sight / fire / navmesh solid. ⚠ it takes no `structure` today (a wall does, `:211`), so a prism pier would not fall with its deck |

## Our lean (yours to overrule)

1. **One rule, in the one deck geometry** (BL-4, ruling 9): `DeckGeometry` returns the piers with the deck parts — the stations, each a footprint, from the ground (sunk) to the deck's underside. The placement rule lives there, once; every source calls it. The figures above are a start; real spans and pier sizes are yours to choose (the bridge-laying design's Q-6 "real figures, recorded with the source" is the model). If OSM maps a bridge's supports (`bridge:support=*`, `man_made=bridge` outlines), use them before the rule ("prepare, do not invent").
2. **Written as solids of the bridge's structure**: a `prism` with the deck's `structure` (the parser's `StructureOf` taken for prisms as for walls) ⇒ one structure: the deck and its piers collapse together, and the piers block sight, fire and the ground navmesh like any wall.
3. **Per kind**: OSM and authored static bridges get piers by the rule (an authored bridge may also list its own, or say "none"); a laid **Floating** bridge has none (pontoons — they float); an **Assault** span has none (bank to bank). A deck lower than the clearance gets none.
4. **The boats' layer**: the `Naval` layer is baked from the water's surface (`WaterTileTriangles`, NV-8) — as far as we read it, no prism is cut out of it, so a pier in the river would not stop a boat. ⛔ not measured; please check, and cut the piers' footprints there too.
5. **The deck's underside** (optional, same topic): a walkable has no thickness, so sight and fire pass through the deck itself from below. A thin solid under the deck would close that; your call whether it is worth it now.

## What Unreal needs on the wire (so it draws HROT's piers instead of its own)

| source | where Unreal would read them |
|---|---|
| ① base terrain | `world.geojson` — the pier prisms with the deck's `structure` (Unreal builds the level from the terrain folder, as it does the decks now) |
| ② scenario bridge | the gateway's `TerrainPart` bridge (DD-036) — its piers as parts, or a `Piers` list on the bridge part |
| ③ laid bridge | the `Deck` topic — none for Floating / Assault, so nothing new unless a pier-bearing laid type appears |

⭐ Once HROT's piers exist, Unreal drops `add_piers` and draws only what HROT sends (the client never invents what HROT lacks or masks what it has). Please send a NOTE back (`NOTE_Terrain_To_UnrealIg_…`) naming the format when it is built; a gateway change goes through the SimNetGateway session as usual.
