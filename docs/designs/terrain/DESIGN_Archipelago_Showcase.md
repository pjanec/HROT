<!--STATUS
state: LIVE
updated: 2026-12-27
build-state: READY-TO-BUILD
current-answer: ⭐ §0 REAL ISLANDS COMPOSED (v2, OVERRIDES §1–§3 and the synthetic generator of §4) · §2 rows E, F, H still hold · §5 scenarios · §6 build order as amended in §0
stale-below: §1's map and §3's synthetic parts and the ArchipelagoSynth shapes in §4 — SUPERSEDED by §0 (user, 2026-12-26: real shapes, not synthetic)
known-rot: none
known-conflict: none
related-designs:
  - ../../DESIGN_Terrain_From_OSM.md — §15 OWNS the OSM coarse area + insets producer; this synth's per-inset composition moves into its OsmLayoutWriter (CE-5516)
  - DESIGN_Sparse_Terrain_Build.md — OWNS the coarse outer + fine insets model, the import, the outer navmesh, the boats' layers in insets, the IG export v2; this terrain only USES it
  - ../naval/DESIGN_Water_And_Boats.md — OWNS boat motion, beaching, the boats' draught classes; this terrain gives them channels and beaches
  - ../naval/DESIGN_Open_Sea_Navigation.md — OWNS the open-water route and the berths (Moor, astern); this terrain gives the harbour and the ferry berths
  - ../undersea/DESIGN_Undersea_Warfare.md — OWNS the submarine; this terrain gives the deep channel and the reef it must avoid
  - ../naval/DESIGN_Vehicles_With_Decks.md — OWNS the ferries' ramps and decks; this terrain gives the ferry route and quays
  - ../../blueprints/batches/HANDOFF_Coordinator_To_Terrain_Archipelago_Showcase.md — the frame this designs (user, 2026-12-26)
  - PROPOSAL_Archipelago_Scenario_Showcase.md — the 26-scenario SHOWCASE set that rides on this terrain, and the five builds it needs; this design owns the terrain, that one owns what runs on it
-->
# DESIGN — the ARCHIPELAGO showcase terrain (20 × 20 km sparse sea, Phang Nga-style karst)

🔒 User, `2026-12-26`: *"Can the archipelago be much bigger, like 20x20km of coarse open sea terrain with island insets, some [close] to each other like in Phang Nga Bay
for impressive speed boat runs and chasing and beaches …"* · *"Shrink to 10x10km if 20x20km not achievable"* (when taking the handoff).

## 0. ⭐ v2 — REAL ISLANDS, COMPOSED *(user `2026-12-26`, OVERRIDES §1–§3)*

🔒 User: *"take inspiration from real world island shapes and roads etc, not fully synthetic, that does not look real"* · *"Just per partes real, can combine real
islands from different parts of the world placed closer together to fit into this 20x20km area"*.

⭐ **Each island is a REAL place** — its OSM coastline, roads, buildings, piers, runway and its Copernicus GLO-30 heights — **lifted out of its own location and placed,
translated only (no rotation, no scaling), into one 20 × 20 km sea.** What no data gives is designed: the sea bed between them, the karst cliffs' steepness, nothing else.

| island (real place) | why | source box (S, W, N, E) | measured `2026-12-26` (OSM API) |
|---|---|---|---|
| **Peleliu**, Palau — the airport + landing island | ⭐ a real **1 829 m runway (04/22)**, the WWII **landing beaches** (Orange One/Two, White One/Two), roads, the limestone ridge for a defence | 6.98, 134.21, 7.07, 134.27 (inset: the airfield + the beaches, ~5 × 4 km) | aerodrome + runway `length 1829`, 62 roads, 22 buildings |
| **Ko Phawt**, Mergui Archipelago, Myanmar — the speedboat islands *(⭐ CE-5510, user `2026-12-27`: "Replace Phang Nga with Ko Phawt")* | forested hills, beaches and sand flats: Ko Phawt Kyun (3.8 km²), a two-lobed island (1.1 km²), a long south island (0.76 km²), an east island (0.36 km²) and four small islets, channels 100–400 m | 10.80, 98.16, 10.875, 98.23 (inset 4.8 × 6.0 km, every island whole) | ⛔ ~~**Phang Nga Bay**, Thailand — the karst cluster — the karst cluster: its whole cluster does not fit the 6 km box limit (Q-O3)~~ |
| **Ko Lipe**, Thailand — the resort / beach island | white beaches (Pattaya, Sunrise), a village, resorts, ferry piers | 6.475, 99.28, 6.505, 99.32 (inset ~2.5 × 2 km) | **992 buildings**, 163 roads |
| skerries | small rocks from the same three sources' outlying islets | — | — |

| what is designed (no free data) | how |
|---|---|
| the sea bed | distance-to-shore shelving + the depth bands of §2 D: the deep channel ≥ 30 m for the submarine, the reef < 5 m, the ferry route ≥ 8 m (⚠ not the real bathymetry; Phang Nga Bay is shallow) |
| karst cliffs | ⚠ no island uses it now (Ko Phawt is not karst; `SheerKarst` false) — kept as a capability: inside each karst islet's OSM outline the DEM's soft 30 m hill is steepened to near-vertical sides (a height field) |
| the placement | the three placed so the channels between them are 0.5–3 km (§1's spirit: close together), the runway's approaches over open sea |

⭐ **Reuse, not a second pipeline:** each island is fetched and built by the EXISTING `hrot-terrain-osm` (DESIGN_Terrain_From_OSM; `--osm-file` from the OSM API
`/map` — the Overpass mirror timed out here — and `--dem-dir`) into a DENSE input set of its own box; ONE new step, the **composer**, translates each into an inset of
one sparse set (outer 50 m sea + the designed bed) and keeps what the OSM pipeline made (buildings, roads, runway via `RunwayRules`, water, woods). ⭐ **Houses, roads and vegetation are real too** (user: *"Real including vegetation, hauses, roads"*): OSM buildings and highways;
vegetation from OSM woods / scrub / trees, its gaps (thinly mapped islands: 5–11 wood ways each) filled from **ESA WorldCover 10 m** (tree cover → forest, shrubland → scrub,
bare on a shore → sand; OSM wins where both exist). The sand surface (§2 E, CE-5503) comes from OSM `natural=beach` / `natural=sand` first. Licence: ODbL (OSM), Copernicus, ESA WorldCover (CC-BY 4.0) — credited in the manifest.

### 0.1 ⭐ Start small: THREE standalone island terrains first; the composed 20 km is the performance check *(user `2026-12-26`)*

🔒 *"If too big we can cut to 3 main parts (we should do that anyway to start smaller and treat all of them together as the performance check)"*.

| terrain | what | used by |
|---|---|---|
| `arch-peleliu` | Peleliu's airfield + landing beaches core (~4 × 3 km, the whole 1 829 m runway and its approaches), a sea margin, the designed bed | the beach landing, the runway take-off |
| `arch-phawt` | ⭐ Ko Phawt and its islands (4.8 × 6.0 km, CE-5510; ⛔ ~~`arch-karst`, Phang Nga's Ko Thalu / James Bond towers~~), a deep pool and a reef west of it | the speedboat run, the submarine refused the reef |
| `arch-lipe` | Ko Lipe (~2.5 × 2 km) | resort / ferry / civil scenarios |
| `archipelago` | the three composed into the 20 × 20 km sea | ⭐ the PERFORMANCE check only (`ar-loads`) — never a feature scenario |

⇒ these three REPLACE §5's `archipelago-karst-mini` / `archipelago-beach-mini` cuts. ⭐ The sea-bed, karst, WorldCover and sand steps are written once and shared by the
standalone terrains and the composer (⛔ never per island).

## 0.2 As built *(terrain, `2026-12-27`, branch `terrain-arch`; OVERRIDES §0.1 where it says so)*

```mermaid
classDiagram
  class ArchipelagoSynth {
    <<NEW>>
    +Islands
    +WriteIsland(dir, terrain)
    +Write(dir) composed
  }
  class Ground {
    <<NEW, inside>>
    land from outlines and DEM, karst sheer, designed bed
  }
  class OsmTerrainPipeline {
    <<existing>>
    per island box: buildings, roads, woods, water, runway
  }
  class CoastlineRules {
    <<existing + Islands()>>
    place=island multipolygons
  }
  class CogReader {
    <<existing + uint8>>
    WorldCover
  }
  class TerrainImporter {
    <<existing + sand, scrub>>
  }
  class TerrainWater {
    <<existing + EdgeBands>>
  }
  ArchipelagoSynth --> OsmTerrainPipeline
  ArchipelagoSynth --> Ground
  ArchipelagoSynth ..> CoastlineRules : Islands
  ArchipelagoSynth ..> CogReader
  TerrainImporter ..> TerrainWater : the bake's water tests
```

```mermaid
sequenceDiagram
  participant S as scripts/archipelago-sources.py
  participant A as ArchipelagoSynth (preset)
  participant O as OsmTerrainPipeline
  participant I as importer
  S->>S: once: OSM /map (+ Peleliu relation) · Copernicus and WorldCover windows → committed
  A->>O: each island's inset box (offline)
  A->>A: features moved, WorldCover fills, sand, ground composed
  A-->>I: input set
  I->>I: import (islands cut from the sea, navmesh)
```

| as built | |
|---|---|
| sources | `assets/terrain-input/archipelago-sources/` (7.8 MB, committed), written by `scripts/archipelago-sources.py`; the sets are generated offline (`arch-*.synth.json`, `archipelago.synth.json`) |
| standalone terrains | `arch-peleliu` (S 6.984–7.011, E 134.214–134.250), `arch-phawt` (S 10.810–10.8642, E 98.170–98.214 — ⭐ **Ko Phawt**, CE-5510; ⛔ ~~`arch-karst`, Phang Nga~~), `arch-lipe` (S 6.476–6.497, E 99.290–99.318), each + 300 m sea, at its true UTM place; local coordinates = the composed set's minus its south-west corner |
| Peleliu's outline | a `place=island` multipolygon, not coastline: `CoastlineRules.Islands` (the pipeline's sea cuts it too) |
| ground | land: DEM (GLO-30, a surface model: tree canopy included), ≥ 0.3 m · karst islets < 1 km²: sheer within 4 m of the outline to 30–220 m · bed: from −0.1 m at the coast, 1 : 20, to 35–55 m |
| vegetation | OSM woods, then WorldCover tree cover → forest, shrubland → scrub (none occurred) where OSM has none; bare shore → sand where OSM has no beach |
| scrub | the importer carries scrub areas now (it skipped them); ⚠ other input sets with scrub gain scrub surfaces on their next import |
| sand (CE-5503) | `TerrainSurfaceType.Sand`, `ground/sand.geojson`, thermal class `sand`, a 2-D map fill · ⚠ **not in `hrot-ig-export`**: the export carries no surface kinds at all (heights, roads, parts), so the IG reads sand, water and forest from the terrain's `*.world.geojson`; §2 E's "IG export of the kind" had no seam to extend |
| runway | Peleliu's OSM `aeroway=runway` (1 819 m) as the terrain's own feature — scenarios need no runway entity |
| runway width + clearing (CE-5509) | ⛔ ~~12 m as OSM maps it (`width=12`, `surface=gravel`)~~ — it read as a road down a ~65 m clearing (user `2026-12-27`). ⭐ `RunwayClearing.FitToBand`: the runway fills the treeless band (median free distance each side over the middle 80 %, re-centred on it; never narrowed) **up to 45 m** (`MaxWidth` = `TerrainRunway.DefaultWidth`; ⛔ ~~66 m, the whole band~~ — user `2026-12-27`: *"66m is too much please make it 45m"*) ⇒ **45 m**, paved (the world paves every runway: `paved`, asphalt grey) · `RunwayClearing.Corridor`: the strip and both pads (`TerrainRunway.Areas`, the shapes the world paves) grown by **20 m** — woods, scrub and OSM trees cut out of it. 📐 Measured after: nearest wood 42–43 m from the axis (22.5 + 20), ~108 m beside the pads |
| karst box moved (CE-5510) | 🔒 user `2026-12-27`: *"are the towers realistic? There are few big ones, not really a scene for speed boat duel around them"* → *"Move the box to the Thalu cluster"*. 📐 Measured: the James Bond box held ~9 of the extract's 38 mapped islets — one 0.41 km² island, two of 0.14 / 0.04 km² and rocks, 0.5–1 km apart; the Ko Thalu box holds Thalu Nai, Ok, Ai, Yai, Noi, Nok, Khao Nap Noi and Ko Raya Ring's north, channels ~150–400 m. ⭐ OSM is complete there at the DEM's resolution: every Copernicus blob > 5 m in the box is a mapped islet (7 of 7) — this IS the real density. The source point moved with the box (8.322 N, 98.501 E → composed −5000, 3000), so the inset keeps its place in the composed sea; the pool and its reef bar moved to the open water NE of the cluster (≥ 150 m from every islet). Scenarios re-authored: `ar-speedboat-between-towers` (Thalu Nai → past Raya Ring's tip, between Nok and the Ok group), `ar-sub-refuses-the-reef`, `ar-loads`' inset target |
| Phang Nga → Ko Phawt (CE-5510) | 🔒 user `2026-12-27`: the Ko Thalu box cut Ko Raya Ring and Ko Song Phi Nong Noi in half; holding every island whole needs 2.9 × 7.6 km — over the OSM import's 6 km side limit (Q-O3, a user ruling) — so the user chose another place: *"What about ko phawt area"* → *"Replace Phang Nga with Ko Phawt"*. 📐 Its whole group fits 4.8 × 6.0 km (OSM: 1 island + 7 islets, all closed outlines; Lampi Island's shore only grazes the east sea margin). Placed at composed (−6300, 0) (box −8696…−3903, −2989…2991); the pool and its reef bar in the open water W of Ko Phawt (≥ 150 m from land, 150 m inside the inset); the sources' `phangnga` set is removed. ⚠ the sea bed is designed (shelving), so the real sand flats between the islands are ordinary water |
| shore sand (CE-5511) | 🔒 user via unreal-ig (`NOTE_UnrealIg_To_Terrain_Shore_Sand`, `2026-12-27`): *"looks more like flooded meadow than a seashore - i would expect a band of sand beach around the shore"*. ⭐ `ShoreSand.Band`: from each coast point (every 5 m) inland along the normal while the ground stays ≤ **4 m** above the sea, at most **30 m** — a flat shore gets a wide beach, a steep one a narrow one; every island but a sheer-karst islet. Woods, scrub and OSM trees are cut out of it (`RunwayClearing.Cut`, an area that would be left holding a hole is kept whole and logged); the sand set is OSM beaches ∪ WorldCover bare shore ∪ the band, split hole-free (`ShoreSand.WithoutHoles` — a ring round an islet would otherwise fill it). ⚠ the DEM is a SURFACE model, so a forested shore 'rises' with the canopy and gets a narrower beach. 📐 Ko Phawt: sand 1.9 → 36 ha, mean width ~13 m over ~27 km of coast (2.5 m top gave 27 ha, ~9 m) · ⭐ **in the composed `archipelago` the band follows each island's WHOLE coastline**, not only its inset box (it needs only the outline and the DEM): user *"can we have it on the other islands in the 20x20 archipelago where there is mild slope to the water?"* · *"unreal did not show it for the island with the runway"* — 📐 most of Peleliu lies outside its inset; composed sand 33 → 122 ha (Peleliu 14 → 69 ha). A standalone terrain keeps its own box |
| performance | `TerrainWater` tests long rings by Y bands (same answers): arch-karst import 11 min → 5 min; arch-peleliu stopped finishing without it |
| ⛔ not built | palms (no species in OSM) |

### 0.3 The composed `archipelago`, measured *(terrain, `2026-12-27`, a 4-core 15 GB machine)*

| | |
|---|---|
| generate / cold import | 114 s, 0.4 GB · **802 s, 1.8 GB peak** · terrain folder 235 MB |
| stamped load (`ar-loads`, R-5079 ≤ 30 s / ≤ 4 GB) | **8.5 s / 1.7 GB** — the 20 × 20 km stays; ⛔ no shrink to 10 × 10 km |
| the defect the first import found | out of memory at 10 GB: the sea is 141 polygons meeting along seams, each ear-clipped into thin triangles; in the ground clip a fragment on a shared edge is kept by both half-planes, so zero-area fragments doubled with every triangle. Fixed in `TerrainWorldMesh.GroundBins` (area-less fragments dropped in the loop, rail `CE5502_TwoSeas…` on the two real outlines) |
| the first load after a first-use import | the importer now copies the committed `preview.jpg` into the temporary folder BEFORE the navmesh bake: the content hash reads it, so carried only after the swap (CE-14019) the bake stamp never matched and that load gathered every tile (31–87 s; now 2–8 s). ⚠ A preview shot AFTER an import still costs one such load |
| outside the 1 m insets | coarse 50 m ground only: the islands' parts beyond their inset boxes (Peleliu's north) have no woods or buildings (Peleliu's roads do reach there); ⭐ the shore sand DOES reach there (CE-5511) |

## 1. The map

![the archipelago — 20 × 20 km, input frame](archipelago-map.svg)

*⭐ v2 (§0): the picture is DRAWN FROM OSM — each real island's coastline, roads, buildings, woods and Peleliu's runway, moved to its place; the deep channel is designed.
What it shows that prose could not: how close the real islands sit once composed (Ko Lipe 2 km from Peleliu's north tip, the karst cluster across the channel), and
that Peleliu's runway's approaches lie over open water. ⛔ The synthetic sketch it replaced is gone.*

## 2. Decisions — the handoff's leans, measured

| # | the handoff's lean | ⭐ designed | why (measured) |
|---|---|---|---|
| A | sparse preset, 20 km outer at 50 m, 1 m insets | ✅ as leaned — `archipelago` | `sparse-sea-mini` is 20 km at 50 m and loads; `opensea --sparse` (40 km) loads in 16.6 s on a cluster (DESIGN_Sparse_Terrain_Build §14). ⚠ The insets are ~2.7× `bigland`'s area (§3) — the budget is MEASURED in step ② and the 10 km fallback (user) applies if it fails |
| B | karst cluster 15–30 towers in ~4 × 3 km | ✅ **22 towers** in the `karst` inset: radius 40–150 m, 60–200 m high, sides ≥ 75° (a height field: the wall is one to three 1 m cells), forest on each top, 30–200 m channels | the boats' layers live in insets only (CE-5098), so the channels must be inside the inset; the importer cuts each island out of the sea polygon by its heights (CE-5104) |
| C | one large + 2–3 medium islands + skerries | ✅ **harbour island** (town, quay, ferry berth, deep berth for a stern-ramp ship, roads, a village, a helipad, a ridge position) · **beach island A** (a landing beach, a village, a jetty) · **resort island B** (a cove, a jetty, the ferry's far berth) · ~30 skerries in the outer | the skerries are coarse mounds (≥ 75 m radius at 50 m) — no inset |
| D | depth bands | ✅ open sea 40–100 m · **deep channel ≥ 30 m, 3 km wide** S→N between the karst and the harbour island · channels 10–25 m · a **reef < 5 m** across the karst ↔ island A short cut · the harbour basin 12 m at the quay | a surfaced Type 209 (5.5 m) must take the channel, never the reef |
| E | green and sandy cover | ✅ `vegetation/woods.geojson` forest on every island and tower top · palms as trees along the beaches · ⭐ **a NEW surface kind `sand`** on every beach | ⚠ DEVIATION from the fence *"no new terrain model"*: `TerrainSurfaceType` has open / forest / water / scrub / paved and **no sand** (`TerrainWorld.cs:17`, `TerrainWorldParser.cs:470`). It is one enum value + one parser case + the IG export of the kind, exactly the shape of `scrub` (T-2, CE-4429): drawn and walked, no concealment. ⛔ Without it the IG draws grass on beaches — the very thing unreal-ig asked to stop |
| F | a ferry route | ✅ harbour quay ↔ resort B, ≥ 8 m all the way (the Cinderella draws 6.6 m) | the ferry features (drive-on, astern berth) |
| H | ⭐ **runways** (user `2026-12-26`: *"I will need airport runway on one or more of the islands"*) | ✅ **a 2 000 × 45 m runway on the harbour island**, along its long (E–W) axis, both approaches over open sea, a parking apron and a hangar · **an 800 m strip on beach island A** (light aircraft, short take-off) | the airfield model (DESIGN_Airfields_And_Runways §13, AF-16) keeps a runway a TERRAIN FEATURE compiled into the terrain; the generator levels its ground (≤ 1.5 % grade) and keeps its approaches clear, as `AirfieldSynth` does. ⚠ Whether the terrain's OWN feature set can carry the runway (so every scenario has it) or it ships as a scenario preset is measured in the build; the lean is the terrain's own |
| G | two small cuts | ✅ `archipelago-karst-mini` (2 × 2 km of the towers + a channel, one grid at 1 m) · `archipelago-beach-mini` (2 × 2 km: island A's beach + village) | written by the SAME `Height` / features functions, cropped — ⛔ never a second shape |

**Rejected:** a 10 × 10 km first — the user asked for 20 km and nothing measured says it fails; it stays the named fallback. · Insets at 2 m to save load time — buildings, pads and the beaching rules are tuned at 1 m; measure first. · Karst as walls / prisms — towers are ground (a height field) so boats, sight and the navmesh all read one surface.

## 3. The parts (input frame, metres; centred, ±10 000)

| part | box (x0, y0 → x1, y1) | cell | area | holds |
|---|---|---|---|---|
| outer | −10 000, −10 000 → 10 000, 10 000 | 50 m | 400 km² | sea bed, channel, reef, skerries |
| `karst` | −8 000, 2 000 → −4 000, 5 000 | 1 m | 12 km² | 22 towers, channels |
| `harbour` | 1 000, −2 000 → 6 000, 1 000 | 1 m | 15 km² | the island ~4.6 × 2.6 km |
| `beach` | −5 000, −6 500 → −3 000, −5 000 | 1 m | 3 km² | island A |
| `resort` | 5 000, 4 500 → 6 500, 6 000 | 1 m | 2.25 km² | island B |
| ring | 100 m (as `sparse-sea-mini`) | | | |

📐 For scale: `bigland`'s three 2 km towns are 12 km² of inset; these are **32 km²**.

## 4. UML

```mermaid
classDiagram
  class ArchipelagoSynth {
    <<NEW · Hrot.Terrain.Synth>>
    +Name = "archipelago"
    +Height(x, y) float
    +Water() AreaFeature list
    +Woods() AreaFeature list
    +Sand() AreaFeature list
    +Trees() palms
    +Roads() polylines
    +Buildings() list
    +Layout() SetLayout
    +Write(dir, log) problems
    +WriteCut(dir, name, box, log) problems
  }
  class SparseSeaMiniSynth { <<existing>> +WriteHeights(dir, part, ring, frame, height) }
  class BigLandSynth { <<existing · the pattern>> }
  class SparseLandMiniSynth { <<existing>> +House(id, x, y, height) }
  class RoadNetwork { <<existing>> +FromPolylines() }
  class SumoWriter { <<existing>> }
  class GeoJsonWriter { <<existing>> +WriteAreas() }
  class SynthPresets { <<existing>> +Write(preset, dir, args) }
  class TerrainSurfaceType { <<existing enum + Sand>> }
  class TerrainWorldParser { <<existing + "sand" case>> }
  class GroundExport { <<existing · IG v2>> }
  SynthPresets --> ArchipelagoSynth : archipelago, archipelago-karst-mini, archipelago-beach-mini
  ArchipelagoSynth ..> SparseSeaMiniSynth : WriteHeights
  ArchipelagoSynth ..> SparseLandMiniSynth : House
  ArchipelagoSynth ..> RoadNetwork
  ArchipelagoSynth ..> SumoWriter
  ArchipelagoSynth ..> GeoJsonWriter
  TerrainWorldParser --> TerrainSurfaceType : "sand"
  GroundExport ..> TerrainSurfaceType : sand drawn as sand
```
*What it shows: ONE new class; everything it writes goes through writers that exist, and the only engine change is one surface kind.*

```mermaid
sequenceDiagram
  participant S as SynthPresets
  participant A as ArchipelagoSynth
  participant I as SourceImport (first use)
  participant L as load (TerrainResidency + navmesh stamp)
  participant G as hrot-ig-export
  S->>A: Write(assets/terrain-input/archipelago)
  A-->>S: input set (outer + 4 insets, water, woods, sand, roads, buildings)
  I->>I: import: compose, cut islands from the sea (CE-5104), bake + stamp
  L->>L: stamped load — measured against ≤ 30 s / ≤ 4 GB (R-5079)
  G->>G: ground.json v2 + sand cover → unreal-ig
```

```mermaid
graph TD
  P[SynthPresets.Write — the tool, by hand or generate-if-missing CE-3881] --> A[ArchipelagoSynth]
  R[ScenarioTerrains.EnsureGenerated — before a verify run] --> P
  A --> IS[assets/terrain-input/archipelago*]
  IS --> IMP[SourceImport — first load]
  IMP --> T[assets/terrain/archipelago*]
  T --> LD[every node's load]
  T --> X[hrot-ig-export ground — unreal-ig]
```
*Who calls it: nothing at runtime — the generator runs when a scenario names a missing terrain (CE-3881) or by hand.*

## 5. Scenarios — on the CUTS (minimal data), never on the 20 km terrain

⭐ **The wider SHOWCASE set that rides on this terrain — 26 scenarios, of which most are authoring-only — is proposed in
[PROPOSAL_Archipelago_Scenario_Showcase.md](PROPOSAL_Archipelago_Scenario_Showcase.md)** *(aero, `2026-12-27`, at the user's ask)*. ⭐ The four rows below stay this
design's own; the proposal adds the air show, the drops, the ferry, the chase and the rest, and names the five that need building.


| scenario | cut | expect rows |
|---|---|---|
| `ar-speedboat-between-towers` | karst-mini | F arrives through the channel · R never below the surface (grounded) · R never inside a tower (`near` each tower centre within its radius) · ⭐ `route` passes the channel point |
| `ar-sub-refuses-the-reef` | the full set's reef + channel is a SCALE check ⇒ ⭐ on karst-mini a deep pool + a reef: a Type 209 ordered across the reef | F its plan goes round by the pool (`route avoids` the reef) · R never on the reef |
| `ar-beach-landing` | beach-mini | landing craft beach, troops ashore, an attack on the village: F troops at the village · R nobody in the water after landing |
| `ar-loads` (scale) | archipelago | `load ≤ 30 s` · F a boat's plan from the harbour to the karst whole (plan only, user: no long travel) |

## 6. Build order (each step's gate in brackets)

1. ⭐ NOTE unreal-ig the plan (cells, inset area, the `sand` kind) **before** building — the fence.
2. `ArchipelagoSynth` + presets; the import of the full set measured [≤ 30 s / ≤ 4 GB load, else shrink to 10 km per the user].
3. The `sand` surface kind [a parser rail + the IG export carries it].
4. The two cuts + the four scenarios [`scenario-regression.sh`].
5. `preview.jpg` for each terrain; NOTE unreal-ig when it lands.
