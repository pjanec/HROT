<!--STATUS
state: LIVE
build-state: §9 piers BUILT (2026-12-22) · BUILT (2026-11-27) — the synthetic net (A-1…A-4) and Stechovice (A-5: the Vltava crossings are decks; stechovice-battle's bridge rows pass on them)
updated: 2026-12-22 (§9 PIERS — the design, awaiting P-1…P-6) · 2026-12-22 (§3.2: the parts are built on the carved ground, CE-12038, revision 9) · 2026-11-27 (§8a: a fallen OSM bridge closes its road, revision 6; CE-11077 / CE-11078 answered) · 2026-11-26 (§8 as built — the synthetic net) · 2026-11-26 (first version)
current-answer: ⭐ §9 piers (P-1…P-7 APPROVED) + §9.1 as built · §8 as built (+ §8a) · §2 the decision · §3 the UML · §4 the claim table · §5 open questions with leans · §6 acceptance
stale-below: nothing
known-rot: none
known-conflict: DESIGN_Terrain_From_OSM.md §5.3 says "a bridge stays SUMO-elevated with the valley under it untouched" — the valley stays untouched here too, but the importer's net re-elevation (G-25) DRAPES the bridge's road onto the valley today (measured, §1); this design makes the bridge's road follow its deck
related-designs:
  - DESIGN_Terrain_From_OSM.md — OWNS the OSM stage (F-2: bridge / tunnel / layer kept on the net's edges); this owns what the importer makes of a bridge edge
  - DESIGN_Terrain_Import_UTM.md — OWNS the importer's stages and its revision (§13: a revision bump re-imports); a new stage "bridges" and revision 5
  - designs/engineering/DESIGN_Bridge_Laying.md — OWNS the ONE deck geometry (DeckGeometry, BL-4) and decks as walkables / hull decks (BL-12, CE-4694); this adds a deck ALONG a polyline at given heights
  - DESIGN_Ground_Patches_And_Road_Blockage.md — OWNS the road corridors (G-21…G-25, V-15: a bridge edge levels no corridor; G-25: the net re-elevated over the levelled ground)
  - designs/naval/DESIGN_Water_And_Boats.md — OWNS the boats' layers (§9g); §9 here cuts the piers out of them (P-5)
  - designs/IG/DRAFT_Unreal_Image_Generator.md — the IG's look-only piers (`add_piers`), to be replaced by §9's (P-6)
  - DESIGN_Terrain_Height.md — the prior art: `highway-rest`'s overpass piers (`wall` features, §TH H5d)
  - DESIGN_Terrain_Authoring.md §8 — OWNS the AUTHORED bridge feature (a deck 1.5 m above the ground under it, ramps); an OSM bridge is written with the same parts and the same structure rule
-->
# OSM bridges become terrain bridges — a deck from bank to bank (CE-11063 (unreal-ig) · CE-5057)

## 1. The problem (measured `2026-11-26`)

| | measured | file |
|---|---|---|
| ① an OSM `bridge=yes` road | the OSM stage keeps `bridge` / `tunnel` / `layer` as edge params; the importer uses them ONLY to skip the edge's road corridor (V-15) | `NetconvertRoadBuilder.cs:41-43`, `Corridors.cs:35`, `:164` |
| ② the deck | ⛔ **no deck**: nothing turns a bridged edge into a walkable — units, vehicles, the navmesh, the map and Unreal see road ends on two banks | handoff §1 (Stechovice: 0 bridges) |
| ③ ⭐ the net's height on a bridge | ⛔ the importer re-elevates EVERY net point over the LEVELLED ground, forced (`NetElevation.Apply(…, force: true)`, G-25) — so a bridged edge's lanes lie ON THE RIVER BED: SUMO's cars and Unreal's road mesh drive under water | `TerrainImporter.cs:116-121`, `NetElevation.cs:41,56,77` |
| ④ Stechovice's committed net | 0 bridge tags — generated before the OSM stage kept them | handoff §1 (`unreal-ig` regenerates it) |

## 2. Decision

⭐ **A new importer stage — BRIDGES — after the road levelling: every bridged edge chain of the net becomes ONE deck, straight in height from bank to bank, written as the authored bridge's own parts (slabs and, where needed, ramps) under one collapsible structure; and the net's lanes on those edges are re-elevated onto the deck, not the river bed.**

| # | rule | why |
|---|---|---|
| D-1 | a **bridged edge** = OSM `bridge` says yes (`Corridors.Says`); ⛔ `tunnel` never; `layer` > 0 WITHOUT `bridge` only when the levelled ground at the edge's middle lies ≥ 1 m under the straight line between its ends | OSM tags every real bridge `bridge=*`; a bare `layer=1` is often a ramp or a road on an embankment, which the ground already carries |
| ⭐ D-1a *(user, `2026-11-26`: "road bridges are important, not rail bridges")* | a `railway.*` edge (the SUMO edge type) is never a deck | 📐 Stechovice's rail edges are netconvert-merged to 1 145 / 1 749 / 2 694 m — far longer than the structures |
| D-2 | **chain**: consecutive bridged edges joined at a junction with exactly one bridged edge in and one out become ONE polyline; a **two-way road**'s pair (the corridors' `PairTwoWay`, CE-4694) is ONE deck along their midline, as wide as both | one bridge = one deck (no staircase of decks); the same pairing as the road corridors — one rule |
| D-3 | **heights**: the deck's two ENDS sit at the levelled ground at the chain's first and last points (the bank roads, which the corridors levelled); in between the deck is LINEAR along the arc length | the bridge meets the road at the bank with no step; a straight deck over a valley — not 1.5 m above the river (the authored rule, made for a footbridge) |
| ⭐ D-3a *(measured on Stechovice, `2026-11-26`)* | a deck is laid only over the DIPS of a chain, two cases: ① the straight line between its ends never cuts the ground (by > 0.3 m) — the edge IS the structure: that line (D-3), kept where it clears the ground by > 0.3 m, a kept stretch re-based on its own banks; ② it cuts the ground (a hill: the edge is longer than the structure) — each dip filled to its SPILL level (the lower of its two rims, as rain-water is trapped) and decked FLAT there. Each deck reaches 2 m onto a level or rising bank (meeting rising ground), never past a crest; an edge may give several decks (`osm-bridge/<id>#k`) or none; its lanes off every deck stay on the ground | 📐 netconvert merges a bridge with its approaches: a 201 m path edge's straight deck ran **15 m under a hill** (`951897521#1`). ⛔ Tried and rejected on the way, both measured on a hill-and-dip rail: the UPPER HULL of the profile (a dip decked from the distant hilltop, a deck over flat ground) and re-based chords alone (the chord from a hill's flank floats ~4 m over flat ground). ⚠ What remains approximate: which part of a merged edge is the structure is not in the data — a dip is bridged where the ground is lower than its rims |
| D-4 | **width**: the edge's lanes' widths (as the corridor's `half` × 2, without the shoulder) | the deck carries what the road carries |
| D-5 | **geometry**: `DeckGeometry.BuildAlong(polyline, width, zAt, groundAt)` — mitred quads (the corners at an interior vertex on the bisector, so neighbouring slabs share an edge), each corner's height ABOVE THE GROUND under it (`z(s) − ground(corner)`), exactly the format the authored bridge writes; a RAMP at an end only when that end's deck stands > 0.3 m (one step) above the ground under it (`RampLengthFor`) | ONE deck geometry (ruling 9): the authored bridge, the laid bridge and now the OSM bridge |
| D-6 | **written** to `world.geojson` as `slab` (and `ramp`) features, `zRef: ground`, under `"structure": "osm-bridge/<first edge id>"`, labels `osm-bridge/<id>/<i>` | the parser already makes them walkables of a STRUCTURE building (collapsible, a hull deck — `TerrainBuilding.Structure`, CE-4694); destruction as the authored bridge |
| D-7 | **the net**: `NetElevation.Apply` takes an optional per-EDGE height override; a bridged edge's lane points take the deck's `z(s)` | ⛔ NOT "the max of ground and deck" — that lifts a road passing UNDER a bridge onto the deck |
| D-8 | `TerrainImporter.Revision` → 5 | an existing import re-imports once (CE-5056 / CE-11061: into the machine root) |

| rejected | the one fact |
|---|---|
| the authored rule (1.5 m above the ground under it) | over a river the deck would sit 1.5 m above the WATER, metres below both banks — the road would step down into the valley |
| a deck at the net's own z | the net's z IS the ground (G-25, §1 ③) — it would be the river bed; and netconvert's OSM import has no elevation of its own here |
| the net's lane geometry as the deck outline | lanes are per direction and per lane; the deck must be one surface, as the corridor is one profile (CE-4694's cliff lesson) |

## 3. The UML

### 3.1 Classes — existing beside proposed (`<<new>>` / `<<changed>>`)

```mermaid
classDiagram
  class TerrainImporter {
    <<existing>>
    +Revision 5 changed
    +ImportAsync()
  }
  class Corridors {
    <<existing>>
    +Apply(posts, net) bool[]
    ~Read(net) edges, junctions
    ~PairTwoWay(edges)
  }
  class Edge {
    <<existing, changed>>
    +Lanes
    +OffGround bool
    +Bridge bool new
  }
  class Bridges {
    <<new, importer stage>>
    +Plan(edges, junctions, groundAt) BridgeDeck list
  }
  class BridgeDeck {
    <<new>>
    +Id string
    +Line Vector2 array
    +Width float
    +ZStart float
    +ZEnd float
    +EdgeIds string list
    +ZAt(s) float
  }
  class DeckGeometry {
    <<existing, Fdp.Toolkits>>
    +Build(a, b, width, height, ramp) Part array
    +BuildAlong(line, width, zAt, groundAt) Part array new
  }
  class TerrainFolderWriter {
    <<existing>>
    +WriteWorld(..., entrances, bridges new)
  }
  class NetElevation {
    <<existing, changed>>
    +Apply(net, ground, force, edgeHeight new)
  }
  TerrainImporter ..> Corridors
  TerrainImporter ..> Bridges : after the levelling
  Bridges ..> Corridors : Read, PairTwoWay (shared)
  Corridors *-- Edge
  Bridges --> BridgeDeck
  BridgeDeck ..> DeckGeometry : BuildAlong
  TerrainImporter ..> TerrainFolderWriter : slabs + ramps, structure
  TerrainImporter ..> NetElevation : bridged edges follow ZAt
```

*What the picture shows that prose hid:* the bridge stage invents no parsing and no geometry — it reads the net through `Corridors` (the SAME edges, the SAME two-way pairing) and builds through `DeckGeometry` (the SAME deck the authored and the laid bridge use); the only genuinely new pieces are the chain planner and a per-edge override in the net re-elevation.

### 3.2 Sequence — one import

```mermaid
sequenceDiagram
  participant I as TerrainImporter
  participant C as Corridors
  participant B as Bridges
  participant D as DeckGeometry
  participant W as TerrainFolderWriter
  participant N as NetElevation
  I->>C: Apply — levels the ground roads (bridged edges skipped, V-15)
  I->>B: Plan(edges, junctions, levelled ground)
  B->>C: the same edges, PairTwoWay
  B-->>I: decks (chained, paired, ends at the bank heights)
  I->>I: WaterBedCarver.Carve — the river bed cut into the ground (CE-13092)
  I->>D: BuildAlong per deck, on the STORED (carved) ground (CE-12038)
  D-->>I: slab and ramp parts, ground-relative corners
  I->>W: WriteWorld(..., bridges)
  I->>N: Apply(net, levelled ground, force, edgeHeight = deck ZAt on bridged edges)
```

*What the picture shows:* the decks are planned on the LEVELLED ground (the bank heights are the corridor's), and the net is re-elevated AFTER the decks exist, so its bridged lanes take the deck's height. ⭐ **CE-12038 (`2026-12-22`):** the deck's PARTS are built AFTER the water bed is carved — the world stores each corner as ground + above on the carved ground, so an `above` measured on the uncarved ground sank the deck by the bed's depth mid-river (Štěchovice `osm-bridge/4412124` dipped to 209.1 m between 213 m and 216 m ends). The deck's line and heights stay planned before the carve: its ends sit on the bank roads, which the carve never lowers.

### 3.3 Modules — who reads what the bridge stage writes

```mermaid
graph TD
  IMP[TerrainImporter, import time] -->|world.geojson: slab + ramp, structure osm-bridge| WG[world.geojson]
  IMP -->|net: bridged lanes at deck height| NET[net.xml and roads.json]
  WG -->|TerrainWorldParser, every load| TW[TerrainWorld walkables, Structure building]
  TW --> NAV[RecastNavmeshFactory: infantry and vehicle decks]
  TW --> HULL[HullClearance, IsDeck: hulls on decks]
  TW --> UE[Unreal export: reads the terrain]
  NET --> SUMO[SUMO traffic, RoadNetwork routing]
```

*Caption:* every consumer already exists — the decks ride the authored bridge's path into the parser (walkables of a structure ⇒ navmesh, hull decks, collapse), and the net's z reaches SUMO and the road graph unchanged in shape. Nothing downstream needs a new code path.

## 4. Claim table

| the decision rests on | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| the OSM stage keeps `bridge` on the net's edges | ✅ `NetconvertRoadBuilder.cs:41-43` (`--osm.extra-attributes bridge,tunnel,layer`) | ✅ `DESIGN_Terrain_From_OSM.md` F-2 |
| the importer reads it per edge | ✅ `Corridors.cs:164` (`OffGround`) | ✅ V-15 / G-22 |
| bridged edges level no corridor; the banks do | ✅ `Corridors.cs:35` | ✅ G-22 |
| the net is draped over the levelled ground, bridges included | ✅ `TerrainImporter.cs:120` (`force: true`), `NetElevation.cs:56,77` | ⛔ `DESIGN_Terrain_From_OSM.md` §5.3 wants a bridge "SUMO-elevated" — a conflict, named in the STATUS |
| ground-relative corners can carry a straight deck over a valley | ✅ the parser sets each corner to `under + above` (`TerrainWorldParser.cs:304-313`) — a corner's absolute z is free | ✅ TH-I (`docs/DESIGN_Terrain_Height.md` §3.4) |
| a structure's walkables are decks for hulls and collapse | ✅ `TerrainWorld.IsDeck` (`Structure`), CE-4694 | ✅ `DESIGN_Bridge_Laying.md` BL-12; O-2 |
| ⛔ assumed | a junction between two bridged edges of one OSM bridge has exactly one bridged edge in and out — a bridge with a junction ON it (a ramp joining mid-span) is chained by its through-edges only | not searched — measured on the synthetic net, then on Stechovice when its net is regenerated |
| the proven solution | road importers (OSM → game engines, e.g. the bridge handling of CityEngine / OSM2World) build a bridge as a deck between its endpoints at the connecting roads' heights, with the terrain under it untouched — adopt: it is exactly what HROT's corridors already do on the ground | — |

## 5. Open questions (with leans)

| # | question | lean |
|---|---|---|
| Q1 | a bridge end on an embankment where the ground falls away AT the end (the deck end stands above the bank) | ⭐ a ramp at that end (D-5) — the authored rule's ramp, only where needed |
| Q2 | a very long viaduct over a valley that rises in the middle (the straight deck would cut the ground) | ⭐ the deck is `max(linear, ground + 1 m)` at its interior vertices — measure on Stechovice first; none expected on the Vltava crossings |
| Q3 | footbridges / railway bridges (`highway=footway`, `railway`) | ⭐ the same rule: any bridged EDGE of the net (the net carries what the OSM stage kept); a railway bridge's deck is walkable for infantry, which is right |
| Q4 | `bridge=movable` / a ford | ⭐ treated as a bridge (`Says` already: anything but no) — a ford is `ford=yes`, not `bridge`, and gets no deck |

## 6. Acceptance

| # | rail / scenario | asserts |
|---|---|---|
| A-1 | `BridgesTests` on a SYNTHETIC net (a straight road over a 6 m dip, one edge tagged `bridge=yes`) | one deck from bank to bank, its ends at the banks' levelled height (± 0.05 m), straight between; an untagged edge over the same dip ⇒ none |
| A-2 | the same, a bridge split into two edges at a junction, and a two-way pair | ONE deck each, no step at the joint |
| A-3 | `ImporterTests` on a synthetic input set with a river | the world has the deck parts under one `structure`; the infantry AND vehicle navmesh connect the banks over it; the net's bridged lanes lie on the deck (not the river bed) |
| A-4 | a scenario on that synthetic terrain (`te-osm-bridge`) — `scripts/scenario-regression.sh te-osm-bridge` | a vehicle crosses (a `near` row on the far bank); a man walks across |
| A-5 | Stechovice, once `unreal-ig` commits the regenerated net | the Vltava crossings are decks in `Stechovice.world.geojson`; `stechovice-battle` stays green on its bridgehead rows |

## 8. As built *(terrain, `2026-11-26`)*

| piece | as built | vs §2–§3 |
|---|---|---|
| D-1 | `Corridors.Edge` gets `Bridge`, `Tunnel`, `Layer` beside `OffGround`; `Bridges.Plan` takes `Bridge`, a bare `layer` > 0 only over a ≥ `Bridges.LayerDip` (1 m) dip, never `Tunnel` | as designed |
| D-2 | `Corridors.PairTwoWay(edges, eligible)` — the corridors' own pairing, its eligibility now a parameter (default: the ground roads, unchanged); the stage pairs its bridged edges through it, then chains through junctions joining exactly two segments | `PairTwoWay` was `OffGround`-only; generalised, not copied (ruling 9) |
| D-3 / D-4 | ends at `finalGround` (after the pads, which never alter a road) at the chain's first and last points; width = the lanes' widths (a pair: the corridor's `half` × 2 − the shoulders) | as designed |
| D-5 | `DeckGeometry.BuildAlong(line, width, zAt, groundAt)` — mitred slabs (the mitre capped at 2 × half-width), a ramp only where an end stands > `RampThreshold` (0.3 m) above the ground, length `RampLengthFor` | as designed |
| D-6 | `TerrainFolderWriter.WriteWorld(…, bridges)` — `slab` / `ramp` features, `zRef: ground`, `structure: osm-bridge/<forward edge id>` (SUMO's reverse edge is `-<id>`: the forward one names it) | the name rule added |
| D-7 | `NetElevation.Apply(…, edgeSurface, junctionZ)` — a second pass over the bridged `<edge>` blocks onto `Deck.ZNear`, a junction ON a bridge to the deck; no override ⇒ the single pass as before | as designed |
| D-8 | `TerrainImporter.Revision` 5; `ImportReport.Bridges` | as designed |
| the synthetic set | ⭐ `assets/terrain-input/te-osm-bridge` (224 KB): a 200 m square, a 6 m dip with a river (x −10..10), a two-way road along y 0 — its net made by **SUMO's own netconvert** from plain nodes / edges (the crossing edges carry `<param key="bridge" value="yes"/>`, as the OSM stage keeps it); written through the rails' `MiniSet` writers by a local generator | 📐 a hand-written minimal net (the rails' form) failed SUMO's traffic loader (*"&lt;lane&gt; is missing required attribute 'speed'"*) — the committed set needs a full net |

**Stechovice (A-5), `2026-11-26`, after `unreal-ig`'s net (24 bridged edges) and D-1a / D-3a (final):** 9 decks, none more than 0.9 m under the ground (a side corner on a cross-sloped bank) — ⭐ **the Vltava south (`26476508`, 124 m, 0–5.7 m over the ground) and north (`4412124` "most Vltavanů", 300 m, up to 15.8 m) crossings**; footbridges (`153205115#1` "Starý davelský most" 148 m, `4929683` 106 m, `1151327975`) and small street / path bridges kept (men cross them); no rail; the merged path / track edges give only their real dips (or none). ⚠ Before D-1a / D-3a the same net gave a 2 694 m rail deck 25.6 m under the ground and the path 15 m under a hill.

**Gates (`2026-11-26`):** `ImporterTests.CE5057_*` 4 / 4 — each red-proved by a compiling mutation (no stage ⇒ 3 red; no net override ⇒ 2 red; no chaining ⇒ 1 red; no pairing of bridged edges ⇒ the committed-set rail red) · `Hrot.Terrain.Import.Tests` 93 / 1 / 1 — ⚠ the one red is **CE-5021** (*"red wherever SUMO is installed"* — SUMO was installed for this set's net; pre-existing) · `Hrot.Terrain.InputSet.Tests` 19 / 19 · `Fdp.Toolkits` deck / feature / world 109 / 109 · ⭐ **`scripts/scenario-regression.sh te-osm-bridge` — 3 / 3 PASS** (the tank reaches the east bank at 33 s, never below the banks' height over the river; the squad's objective Achieved).


⭐ **CE-5521 (terrain, `2026-12-29`) — a deck at a chain's END lands on the bank road BEYOND its line.** 📐 Štěchovice `26476508` (Vltava south): netconvert's
bridged edge begins where the approach edge ends, its first profile sample already down the bank (≈ 202.5 m) while the levelled approach stood at 204.58 m ⇒ the
deck's end lay 1.2 m under the road and the old town south of it was cut off for men AND vehicles (`osm-two-insets`, and the dense import the same). Two changes
in `Bridges.Spans`, both only at a chain's ends: ① D-3a's `SpanMargin` reaches PAST the line along its end direction (`Bridges.Beyond`), not clamped at it;
② there the dip's bank height is the bank road's (`max(za, ground beyond)`). ⭐ Measured on the re-imported set: deck ↔ south junction 18 (men) / 134 (vehicles),
the north bank ↔ the south town both ways; before: no route. Rail `CE5521_ADeckAtTheChainsEnd_StartsOnTheApproachRoad_BeyondItsLine` (on `Spans`, red-proved).
Importer revision 16 (every import re-imports once). ⚠ Not this: vehicles still cannot take the old town's south main road from that junction — CE-5523.
### 8a. A fallen OSM bridge closes its road — CE-11075 (`terrain`, `2026-11-27`; `unreal-ig`'s live test: a SUMO HMMWV drove onto the fallen deck and stopped in the air)

| piece | as built |
|---|---|
| the cause | `BridgeClosureSystem` closes the rows of `TerrainDefinition.ResolvedBridges`, which came only from an OVERLAY's `bridges[]`: an importer's `osm-bridge/*` decks are BASE structures with no row — D-6's *"destruction as the authored bridge"* held for the deck, not for the road |
| `NetRoadNetwork.Read(…, segmentsOfEdge)` | each SUMO edge id's road-graph segments (an edge and its reverse share one set — the reverse is not written twice) |
| `TerrainImporter.DeckRow` → `terrain.json` `bridges[]` | per deck: `key` = its structure label, `sumoEdges` = every bridged edge (both directions), `segments` = their road-graph segments — the overlay header's row shape (`TerrainOverlayHeader.ParseBridges` reads both) |
| `TerrainDefinition.Bridges` → `TerrainResidency` | the base rows published in `ResolvedBridges`, the overlay's appended (base segment indices come first in the merged net) — `BridgeClosureSystem` unchanged |
| `TerrainImporter.Revision` | **6** — every machine re-imports a bridged terrain once (Stechovice: its 9 decks get their rows) |
| rails (red-proved) | `ImporterTests.CE11075_*` (the row: key, both edges, only the bridge's segment); `BridgeClosureTests.CE11075_*` (a base deck's collapse drops its segment — the route takes the detour) |

⭐ **CE-11077 (lane shapes under the deck) — not reproduced:** on the revision-5 import of input manifest `7a73289d…` every bridged lane follows the deck within 0.15 m of its edge
shape (`4412124_0` lowest 211.03 vs its edge 211.14; `26476508_0` 202.75 vs 202.90; the junction lanes at both ends on the deck too), in all three copies on this machine
(`assets/terrain`, `data/shared`, `data/nodes/node-1`). ⇒ lean: the reading came from a copy WITHOUT bridges (CE-11078's reverted `fe13be9c…` import). Re-measure on revision 6.

⭐ **CE-11078 (which folder is "the" import):** the MACHINE ROOT (`TerrainSources.SharedImportRoot` — `assets/terrain/<name>` in a dev checkout; else the NAS shared root;
`TerrainCatalog.SharedImportTarget`, CE-11039 / CE-11061). `data/shared/…` and `data/nodes/*/Terrain/…` are a run's copies; a copy whose recorded input manifest or importer revision
differs from the input set is STALE and is never used — the stale hit re-imports into the machine root (exactly what the live run did). ⛔ Not determinable here: what wrote the
older `fe13be9c…` import into `data/shared` at that editor's start (on this machine every copy is `7a73289d…`) — the editor log's terrain lines of that start would say.

## 9. DESIGN — PIERS: a bridge describes its piers, and every consumer adapts *(terrain, `2026-12-22`; CE-5070…CE-5073 — ✅ P-1…P-7 APPROVED, user `2026-12-22`: "other leans approved")*

🔒 User, `2026-12-22` (unreal-ig's NOTE): *"a technically perfect solution would be if the bridge can describe its pylons in its data so that every part can
adapt to it (navmesh for boats and cars, visibility/hit checks....) … note there are dynamic bridges (likely floating ones - not needing pylons) and maybe also
static bridges added to scenario as part of terrain editing"* · *"needs analysis first how to approach it"*. 📄 [NOTE_UnrealIg_To_Terrain_Bridge_Piers](blueprints/batches/NOTE_UnrealIg_To_Terrain_Bridge_Piers.md).

**INVENTORY** *(`2026-12-22`; ⚠ the graph holds no `DeckGeometry`, `Bridges`, `FeatureKinds` or `WaterTileTriangles` — grep rows; coverage not checkable from the CLI)*

| query | found |
|---|---|
| `search_graph .*(Deck\|Bridge\|Pier\|Pylon\|Span).*` (Class) | `TerrainOverlay.OverlayBridge` / `TerrainBridges` (authored), `BridgeRoads`, `BridgeClosureSystem`, `BridgeNetBuilder`, `TownPlan.TownBridge` — no pier anywhere |
| grep `DeckGeometry.Build(Along)?` (3 production callers) | ① the OSM import (`TerrainImporter.cs:148`, `BuildAlong` on the carved ground) · ② the AUTHORED bridge feature (`FeatureKinds.cs:529`, a deck 1.5 m over each bank) — also the random town's bridges (`TownPlan.cs:81`, feature kind 10) · ③ a LAID bridge (`StaticObstacles.cs:153`, floating / assault) |
| grep `pier` in `docs/` | ⭐ **prior art**: `DESIGN_Terrain_Height.md:181` "piers ✅ `building` / `wall` prisms" — `highway-rest`'s overpass has two, written as `wall` features (`Pier south` / `north`: 1 m thick, 5.5 m, concrete) · unreal-ig's look-only blade piers (`DRAFT_Unreal_Image_Generator.md:796`: spans ≤ 40 m, none within 10 m of an end, only where the underside clears the ground by ≥ 2.5 m; 60 % of the width across, 1.4 m along — 13 piers on 5 Štěchovice bridges) |
| the solids a pier could be | `kind: "prism"` (`TerrainWorldParser.cs:290`: polygon, height, baseZ, material — a static, non-destructible solid, G-15; the authored compile already writes them, `FeatureKinds.cs:325, 393, 463`) · `kind: "building"` (joins a `structure`, `:212`) · `kind: "wall"` (a line; joins no structure) |
| who sees a solid | ✅ sight / fire (`TerrainWorld.SegmentBlockedCore` walks the prisms) · ✅ the ground navmesh (`TerrainTileTriangles` → `TerrainWorldMesh.BuildRegion`, the drawn pieces) · ✅ the 3-D map (the same mesh) · ⛔ **the boats' layers** (`WaterTileTriangles`: water cells only) · ⛔ a boat's bow check (`NavalMotionModel.Floats`: depth only) |
| a deck seen from below | ✅ already blocks: the trace walks the walkables (`TerrainWorld.cs` `SegmentBlockedCore`, the walkable loop) — ⛔ the NOTE's point 5 (an underside solid) is not needed |
| a structure's collapse | generic over its parts: a collapsed structure's walkables and solids are dropped from sight, the navmesh and the mesh (`DamagedBuildings.cs:17-24`, `StaticObstacles.cs:246`) |

```mermaid
classDiagram
  class DeckGeometry { <<existing, changed>> Build · BuildAlong · +Piers(line, width, zAt, groundAt, spec, blocked) }
  class PierSpec { <<NEW>> Exact points · or Count · or the default }
  class PierDefaults { <<NEW static>> Count(length) · Span 40 · EndClear 10 · MinClearance 2.5 }
  class Pier { <<NEW record struct>> Footprint (4 pts) · BaseZ · TopZ }
  class TerrainImporter { <<existing, changed>> bridge parts + piers on the STORED ground }
  class TerrainFolderWriter { <<existing, changed>> WriteWorld(+piers) - prism features }
  class FeatureKinds { <<existing, changed>> Bridge - + pier prisms where it clears }
  class StaticObstacles { <<existing>> a laid deck - no piers }
  class TerrainWorldParser { <<existing>> prism -> TerrainPrism Wall }
  class WaterTileTriangles { <<existing, changed>> a wet cell under a solid is dropped }
  class TerrainWorld { <<existing>> Prisms · SegmentBlocked }
  DeckGeometry --> Pier
  DeckGeometry ..> PierSpec
  DeckGeometry ..> PierDefaults
  TerrainImporter ..> DeckGeometry : PiersAlong
  FeatureKinds ..> DeckGeometry : PiersAlong
  StaticObstacles ..> DeckGeometry : Build only
  TerrainImporter ..> TerrainFolderWriter
  TerrainFolderWriter ..> TerrainWorldParser : world.geojson prism
  FeatureKinds ..> TerrainWorldParser : overlay prism
  TerrainWorldParser --> TerrainWorld
  WaterTileTriangles ..> TerrainWorld : Prisms
```

*What it shows that prose hid: a pier is NOT a new kind of thing — it is the existing static solid, placed by one new function beside the deck it carries;
every consumer but the boats' bake already sees it.*

```mermaid
sequenceDiagram
  participant I as TerrainImporter (base) / FeatureKinds (authored)
  participant D as DeckGeometry
  participant W as world.geojson / the overlay
  participant P as TerrainWorldParser (every node)
  participant N as RecastNavmeshFactory
  I->>D: PiersAlong(the deck's line, width, zAt, ground, the roads under it)
  D-->>I: piers - stations, each a footprint from the ground to the deck's underside
  I->>W: prism features (concrete), labelled the deck's key /pier/k
  P->>P: TerrainPrism (Wall) - sight, fire, the 3-D mesh
  N->>N: ground layers - the pier is in the mesh (walkers and vehicles go round)
  N->>N: boats' layers - wet cells under a solid dropped (boats go between the piers)
```

*What it shows that prose hid: the piers travel as ordinary terrain data — the base terrain's file and the scenario's compiled overlay, both read by every
node's parser — so a cluster needs no new message.*

| # | decision | lean ⭐ / why | rejected — one line each |
|---|---|---|---|
| **P-1** | **where the rule lives** | ⭐ `DeckGeometry.PiersAlong` — the ONE deck geometry (BL-4, ruling 9); the OSM import and the authored compile call it; a laid bridge does not | the importer alone — the authored bridge over a dip would have none; Unreal's script — HROT must own the data (user) |
| **P-2** | **what a pier IS** | ⭐ a **`prism`** (a static solid of `concrete`: sight, fire, the ground navmesh, the 3-D mesh — all existing) | a `wall` line (`highway-rest`'s form) — a line footprint is a blade with no width choice; a `building` — it brings floors, panels and breaching a pier does not have |
| **P-3** | ✅ **a pier does NOT fall with its deck** (user `2026-12-22`: *"PIERS DO NOT NEED TO FALL WITH THE BRIDGE"*) — a prism takes no `structure`; a blown bridge drops its spans and keeps its piers | the NOTE's lean (a pier in the deck's `structure`) |
| **P-4** | ✅ **WHERE piers go is DATA** (user `2026-12-22`: *"must be possible to describe exactly by the terrain/bridge data - to mimic real bridges. Unreal will adapt to it. terrain definition makes sure the piers are not located in the middle of a road or a house. if exact data is missing, at least the number of piers should be specifiable and as a fallback some default should be assumed using a shared function (number of piers depending of the bridge length)"*) — three levels, the first given wins: ① **EXACT** piers (position; optional `across` / `along` size, `headingDeg` — default a blade across the deck) · ② a **COUNT** (evenly spaced) · ③ the **DEFAULT**: `PierDefaults.Count(length)` (one per started 40 m of span past the first, none within 10 m of an end). ② and ③ are placed by the shared rule, a station SHIFTED (≤ half a span) or dropped where its footprint would stand on a road, a rail or a house, or where the deck clears the ground by < 2.5 m; ① is placed as given (the data's author answers for it) and the import REPORTS an exact pier on a road or a house | a fixed rule only (the first lean) — no real bridge could be mimicked |
| **P-7** | ✅ **where the pier data lives** | ⭐ **base terrain**: an optional input-set file `bridges/piers.geojson` — a `Point` per exact pier (it belongs to the deck whose line it stands on: no key), or `{"bridge": "osm-bridge/<edge>", "piers": N}` (a count); ⏳ later the OSM stage fills it from OSM's `bridge:support=pier` · **a scenario's bridge** (`TerrainFeature` kind 10 — no free numeric field, the component-id space is full): its polyline's INTERIOR points are its exact piers (drawn bank → pier → … → bank), its `Template` `piers:N` a count · **the output**: concrete `prism` features in `world.geojson` / the compiled overlay (`<deck key>/pier/<k>`), what every node's parser — and Unreal — reads | a new component for an authored bridge's piers — no id is free |
| **P-5** | **the boats** | ⭐ `WaterTileTriangles` drops a wet cell whose centre lies in a solid standing above the water (the piers, a quay's prisms, anything) — so the boats' layers go round them, and a pier never closes a river (40 m spans, 1.4 m piers) | a pier cut only for bridges — any solid in water stops a boat the same way |
| **P-6** | **the IG and the editor** | ⭐ base terrain: the prisms are in `world.geojson` (Unreal builds its level from it — it drops `add_piers` and draws ours); a scenario's authored bridge: the overlay's compiled prisms — ⏳ how they reach Unreal goes through the gateway session (a NOTE) | the gateway sending pier parameters — the rule would live twice |

**Scenarios (on LIGHT terrains — the user's rule, `DESIGN_Scenario_Regression` §0):** the scenarios place an AUTHORED bridge over `coast`'s river (deck 1.5 m over the banks ⇒ ~6 m over the bed: piers in the river) — the authored path, the boats and sight in one (the OSM path is railed on the importer's mini sets). `br-boat-under-bridge` — a speedboat up the river under the bridge:
F arrives · R never aground · R never within 1 m of a pier · `br-pier-cover` — a rifleman on the bank behind a pier from a shooter across the river: F the pier
blocks the line (`exposed` false) · `br-blown-bridge-piers-stand` — the deck collapses (a demolition): F the deck is gone · F a pier still blocks the line.

| task | lane | what | done when |
|---|---|---|---|
| **CE-5070** | terrain | P-1 / P-2 / P-4 / P-7 `DeckGeometry.Piers` + `PierDefaults` + `bridges/piers.geojson` + the OSM import writes the piers (revision 11) | rails: exact / count / default, the clearance, the ends, a road and a house under; Štěchovice's counts reported |
| **CE-5071** | terrain | P-5 the boats' layers drop the cells under a solid | rail: a boat's path runs between two piers, never through one |
| **CE-5072** | terrain | P-1 / P-7 the authored bridge writes its piers: its interior points (exact), `piers:N`, or the default | rails: exact, count and default; over flat ground none |
| **CE-5073** | terrain | the `coast` bridge + the three scenarios | `scripts/scenario-regression.sh br-*` pass |
| — | unreal-ig / gateway | P-6 draw HROT's piers (drop `add_piers`); the authored bridge's piers over the gateway | a NOTE from terrain with the format, once built |

### 9.1 AS BUILT *(terrain, `2026-12-22`; CE-5070…CE-5073)*

| design said | built | why (measured) |
|---|---|---|
| P-1 `DeckGeometry.PiersAlong` | ✅ `DeckGeometry.Piers(line, width, zAt, groundAt, PierSpec, blocked, exactBlocked)` + `Pier` / `PierPlace` / `PierSpec`; `PierDefaults` (the shared default and the shapes) | — |
| P-4 the rule | ✅ as approved; the default stations shift by an eighth of a span at a time (≤ half a span), never within 10 m of an end | — |
| P-7 base data | ✅ `bridges/piers.geojson` (`InputSetLayout.Piers`, `InputSetReader.ReadPiers`, `GeoJsonWriter.WritePiers`); the importer's `PierPlan` matches a Point to the deck it stands on (≤ half the width + 3 m), takes the ground LANES (not bridged / tunnelled) and the HOUSES as the blockers; importer revision 11; the report prints `N bridges (M piers)` | 📐 Štěchovice by the default: **15 piers on 4 decks** (most Vltavanů 7) |
| P-7 scenario data | ✅ the polyline's interior points / `piers:N` (`FeatureExpander.PierCountTemplate`); blockers: the base's building solids and its road corridors | ⚠ the base terrain's SUMO roads are not in the base `TerrainWorld` (only overlay road corridors are): a scenario bridge's DEFAULT piers are not kept off a base road — its author places exact ones where it matters |
| P-3 | ✅ a pier is a `prism`, and a prism cannot join a `structure` (the parser ignores the key) — piers stand **by construction** | 📐 a red-proof writing it into the structure was a no-op; a `building` part is the way it would fall |
| P-5 | ✅ `WaterTileTriangles` drops a cell any solid standing out of the water OVERLAPS (rectangle–polygon) | a 1.4 m pier is narrower than the 2 m cell: a centre test misses it |
| CE-5059 *(`2026-12-29`)* | an authored bridge over a base building WARNS (names the building, points at the `Remove` base edit); never removes it — `FeatureExpander.BridgeLandsOn`, the deck and both ramps against building footprints; a structure (another deck) is not a building | 📐 `stechovice-battle`: a house on a ramp held every tank and nothing said so |
| scenarios | `br-boat-under-bridge` (coast). ⏳ `br-pier-cover` and `br-blown-bridge-piers-stand` became RAILS: collapsing a terrain bridge in a scenario needs a demolition set-up that exists only for laid bridges | — |

⚠ **What changes for existing scenarios**: an authored bridge that clears 2.5 m now has default piers — `stechovice-battle`'s 166 m bridge gets up to 4.

## 7. INVENTORY

| query | total | found |
|---|---|---|
| `search_graph name_pattern ".*Bridge.*" label Class` | 13 | terrain/traffic: `BridgeClosureSystem`, `BridgeNetBuilder`, `BridgeRoads` (+ `BridgePlan`, `BridgeNetRequest`) — the LAID bridge's road ADD (CE-4692); the rest are unrelated (animation / editor selection "bridges") — ⇒ none turns an OSM edge into a deck |
| `… ".*Bridge.*" label Interface` | 1 | `BridgeRoads.IBridgeNet` (the laid bridge's roads) |
| `… ".*Deck.*" label Class` | 2 | cloud decks (weather) — ⚠ `DeckGeometry` is NOT in the graph (indexed before CE-4692); grep: `FDP/Toolkits/Fdp.Toolkits/Terrain/DeckGeometry.cs` |
| `… ".*Corridor.*" label Class` | 9 | `Corridors` (the importer), `RoadCorridor(s)`, `CorridorReport`; the rest are navigation / SUMO pedestrians |
| `… ".*Netconvert.*" label Class` | 2 | `Netconvert` (input set), `NetconvertRoadBuilder` (OSM stage) |
| grep `NetElevation.Apply` | 2 callers | the input set and the importer (G-25, forced) |
| grep the importer's written features | `TerrainFolderWriter.WriteWorld` | entrance ramps are written as `ramp` features (`:80`) — the bridge parts go the same way |

⚠ `check_index_coverage` is not available through the CLI — the absence claims rest on the graph plus grep.
