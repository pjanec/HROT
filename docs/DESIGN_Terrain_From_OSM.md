<!--STATUS
state: LIVE
build-state: DESIGN — §14 library side BUILT 2026-11-10 (CE-4373, as-built table §14.8; the live Overpass run is not tested); §6 wizard MOCKUP for the user; §4a the wizard ⇄ pipeline contract BUILT as types (coordinator 2026-11-09); reviewed (builder check + coordinator review F-1…F-11, folded in 2026-11-09), Q-O1…Q-O9 answered; map background / imagery LEFT OPEN for the user (§8)
updated: 2026-12-28 (§16 Living City POIs + garages — READY-TO-BUILD, CE-13304) · 2026-12-28 (§15 a coarse area with 1 m insets — DESIGN, R-5082…R-5084, terrain) · 2026-11-10 (§14.8 as built — CE-4373; §14 detailed design of the library side — coordinator) · 2026-11-09 (source-data session)
current-answer: ⭐ §16 POIs and garages (Living City S1) · ⭐ §15 a coarse area with 1 m insets (DESIGN, R-5082…R-5084; the Area step mockup) · ⭐ §14 the detailed design (inventory, measured sample, classes, sequence, modules, E-1…E-12, Q-O10…Q-O12) · §4a the wizard contract · §5 the rules · §13 the review
known-rot: §5.1 / §7 / Q-O3 "max 6 × 6 km" as a REFUSAL — R-5082 makes it a recommendation (§15.4) · §5.5's "split along the shortest cut" for holes is replaced by §14.5 E-4 (a cut through each hole's centre)
related-designs:
  - designs/city-life/DESIGN_City_Pattern_Of_Life.md — OWNS what the activity spots ARE (§4.1, PL-16); §16 here only imports them; ⭐ its §11 (CE-13406, benches) adds `TerrainPoi.Facing` / `Capacity` and asks this importer to carry OSM `direction` / `seats` (T-2)
  - designs/terrain/DESIGN_Sparse_Terrain_Build.md — OWNS the coarse + insets format, its checks (§12), the sparse import and the measured costs; §15 here PRODUCES that format from OSM
  - designs/terrain/DESIGN_Archipelago_Showcase.md — the prior art for §15: the OSM pipeline run per inset and merged into one layout set (its composition moves into §15's OsmLayoutWriter)
  - designs/structure-damage/DESIGN_Solid_Building_Collapse.md — OWNS collapsing SOLID buildings (garages, sheds: R-4193's solid prisms) by an HE burst or a heavy vehicle's ram, into the house's rubble mound, recorded in its own per-cell `SolidDamage` (a `CellRecordSystem` sibling of `TreeDamage`, CE-11116)
  - docs/DESIGN_Map2D_Relief_Background.md — HOW §8's approved M2 is drawn: live from the loaded terrain (shading + contours on the GPU, real-width roads), not a JPEG stored at import
  - DESIGN_Terrain_OSM_Bridges.md — OWNS what the importer makes of an OSM bridge edge (a deck bank to bank, the net on the deck; CE-11063 / CE-5057); ⚠ it records that G-25 drapes a bridge's road onto the valley today, against §5.3
  - DESIGN_ImGui_Draw_Data_Renderer.md — §5: the preview map's level of detail (tiny buildings = one rectangle, cull, dash budget, vertex caps) and the renderer fix behind the 65 536-vertex crash (CE-1495)
  - PLAN_Large_Terrain.md — §9: this pipeline goes THROUGH the importer and is built in parallel; O-0 adds the input-set READER + conformance checks to Hrot.Terrain.InputSet
  - DESIGN_Terrain_Import_UTM.md §10 — the import input set (the target format of this tool)
  - DESIGN_Terrain_Synth.md — the synthetic generator of the same input set
  - blueprints/Architect_Question_93_Sumo_Traffic_Node.md §11.3 — SUMO net placement (anchor), terrain-from-sumo.py; §4 E2b — what a flat net is drawn on (and why the importers now write the heights into the net)
  - designs/naval/DESIGN_Water_And_Boats.md — §3c OWNS brooks: what WaterRules makes of a stream line (reaches, kind stream) and how the importer carves them (drivable banks, culverts at roads)
  - docs/designs/modern-front/DESIGN_Front_Line_Terrain.md — an OSM import of a real front-line place (south of Robotyne) through `--osm-file` when Overpass failed (§1 there), with authored earthworks
-->

# DESIGN — an HROT terrain from any place on OpenStreetMap

## 0. Why

🔒 User, `2026-11-09`: *"Do the OpenStreetMaps contain the building information, some that can be used for generating the building, at least
approximate? If so, that would be a really interesting option to create a generator that takes whatever place from OpenStreetMap and generates
hrot terrain including road net."*

🔒 User, `2026-11-09` (Q-O1): *"The OpenStreetMap importer is for scenario authors, and it would become a feature in the editor in the HROT, a way
how to create new terrains. HROT doesn't have any authoring capability for terrains at the moment, so this will become one. So no CLI tool only. It
needs to work within HROT editor, which is IMGUI application in raylib/cs."*

⇒ This is HROT's FIRST terrain-authoring feature. It lives in `Hrot.Editor` (ImGui on raylib-cs; offline scenario authoring, no DDS needed —
`00-SOLUTION-OVERVIEW.md:308`). The user is a scenario author, not a developer: picking a place, seeing what will come out, and getting a usable
terrain must work without command lines or hand-edited files.

## 1. What exists today *(measured `2026-11-09`)*

| fact | where |
|---|---|
| no OSM import anywhere in HROT (no reader, no Overpass client) | grep of `docs/`, `scripts/` |
| `terrain-from-sumo.py` builds a terrain folder straight from a SUMO net + a buildings JSON (solid prisms) — `demo-city` was made this way | `scripts/terrain-from-sumo.py`, `assets/terrain/demo-city` |
| the import input set (§10 of Terrain Import UTM) is the agreed source-neutral format the importer reads: heights, unique buildings with doors / windows / storeys / roofs, trees, a SUMO net, walls | `DESIGN_Terrain_Import_UTM.md` §10, §10.6, §10.7 |
| SUMO ships the OSM tooling: `netconvert --osm-files` (roads, junctions, traffic lights), `polyconvert` (areas: buildings, landuse), `tools/osmGet.py` / `osmBuild.py` / `osmWebWizard.py` | the installed SUMO |

## 2. What OpenStreetMap can give *(general knowledge — to be verified per target area)*

| layer | in OSM | gap to the input set |
|---|---|---|
| roads | excellent: `highway=*`, lanes, speed, one-way, bridges / tunnels (`layer`), rail | none — `netconvert` builds the SUMO net directly |
| building footprints | very complete in most of Europe (`building=*` polygons, incl. holes / multipolygons) | holes: the input set has none → split or drop |
| building height | partial: `building:levels` common in cities, sparse in villages; `height`, `roof:levels`, `min_level` rarer | storeys and height must be INFERRED where missing (by type, size, neighbours) |
| roofs | `roof:shape` / `roof:height` sometimes | default by type / region |
| doors | `entrance=*` nodes on the outline, sometimes; `door=*` rarely | the rest GENERATED (street-facing facade) |
| windows | essentially none | GENERATED by rule (rows per storey) |
| woods / vegetation | `landuse=forest`, `natural=wood`, `natural=scrub`; single trees `natural=tree`, rows `natural=tree_row` in places | woods → tree points by density (or polygons directly, §9.6 of the UTM design); scrub could finally give the "bush" class |
| walls / fences | `barrier=wall/fence/hedge` lines, fairly common | none — maps to `walls.geojson` |
| water | `natural=water`, `waterway=*` | not in the input set yet |
| heights (terrain) | ⛔ not in OSM | a public DEM: Copernicus GLO-30 (30 m), SRTM (30 m), or national LiDAR DEMs (1 m, many countries, various licences) |

**Licence:** OSM data is ODbL — internal use is free; a PUBLISHED derived database must credit OSM and stay under ODbL. Copernicus GLO-30 is
free with attribution. ⇒ a generated terrain committed to a public repo is allowed, with attribution and the ODbL terms attached.

## 3. Approaches and the choice *(Q-O6)*

| approach | trade-off | |
|---|---|---|
| ⭐ **A. ONE pipeline library, used in-process by the editor AND by a thin CLI** | the editor shows a live preview from the same data the import writes; one code path; an editor bug or out-of-memory in the pipeline can stall or crash the editor | ✅ **CHOSEN** |
| B. a separate import exe the editor launches | crash / memory isolation, cancel = kill; but the preview needs intermediate files and a progress protocol between processes | rejected |
| C. SUMO's Python OSM scripts | a Python runtime on every author machine | rejected |

🔒 User, `2026-11-09`: *"I want a library that can be used both in the offline tool as well integrated into the editor. The preview capability is of
course very important, so better to have it in the editor even at the cost of some crash risk. If distributing the netconvert is okay with sumo
license, let's do it."*

## 4. Architecture

```
                         ┌────────────── Hrot.Terrain.Osm (library) ──────────────┐
 area (UTM box) ──► OsmFetch ──► OsmModel ──┬─► RoadsStage ── netconvert ──► roads/
                    DemFetch ──► DemGrid ───┤   BuildingsStage ─────────────► buildings/
                                            │   VegetationStage ────────────► trees/, walls/, water/
                                            └─► HeightsStage ───────────────► heights/
                                                PreviewModel (for the editor) ManifestWriter ► manifest.json
                         └──── writes through Hrot.Terrain.InputSet (shared with hrot-terrain-synth) ────┘
 input set ──► the terrain importer (Terrain Import UTM §6.1 stages) ──► assets/terrain/<name>/
```

| part | what | notes |
|---|---|---|
| **`Hrot.Terrain.InputSet`** (new library) | the §10 input-set MODEL + WRITERS (heights BIL, buildings / unassigned GeoJSON, trees CSV, SUMO plain XML + netconvert runner, walls, manifest with SHA-256) | ⭐ EXTRACTED from `Hrot.Tools.TerrainSynth` (its `HeightField.Write`, `GeoJsonWriter`, `SumoWriter`, `ManifestWriter`), so the format is defined ONCE; the synth tool then references it |
| **`Hrot.Terrain.Osm`** (new library) | fetch (Overpass, DEM), parse, the stages, the preview model, cancellation, progress | references `Hrot.Terrain.InputSet` and the ONE shared `Utm` class (✅ MOVED 2026-11-10, CE-4372: `FDP/Toolkits/Fdp.Toolkits/Geographic/Transforms/Utm.cs`, namespace `Fdp.Modules.Geographic.Transforms`; north + south; measured round trip 0.29 mm on the central meridian, 0.47 mm at 3.04° = a 6 km box centred on a zone edge, 2.8 mm at 4° — F-8); no UI, no raylib |
| **`Hrot.Tools.TerrainOsm`** (new exe, `hrot-terrain-osm`) | thin CLI: `--bbox lat0,lon0,lat1,lon1 --name N --out DIR [options]` | headless tests, batch use, reproducing an author's import |
| **editor wizard** (`Hrot.Editor`) | pick area → options → preview → import → open in the New Scenario picker | §6 |
| **the terrain importer** | input set → `assets/terrain/<name>/` | ⛔ NOT part of this design — Terrain Import UTM §6.1 stages 0–7. This feature DEPENDS on it |

### 4a. ⭐ The wizard ⇄ pipeline CONTRACT *(coordinator, `2026-11-09`; built as code — `Hrot/Engine/Hrot.Terrain.Osm/OsmContract.cs`, `Hrot/Engine/Hrot.Terrain.InputSet/ITerrainImporter.cs`)*

🔒 User, `2026-11-09`: the coordinator builds the library side (O-0…O-2) itself; the ui lane builds only the wizard, overnight. ⇒ the boundary
is fixed FIRST, as compiled types, so the two sides build at once — the wizard against a fake pipeline, the pipeline against its tests.

```mermaid
classDiagram
  class IOsmTerrainPipeline {
    <<interface, coordinator implements>>
    MaxSideMetres
    Measure(GeoBox) width, height, refusal
    PreviewAsync(GeoBox, OsmImportOptions, progress, ct) OsmPreview
    WriteInputSetAsync(GeoBox, OsmImportOptions, folder, progress, ct) folder
  }
  class OsmPreview { Frame; Bounds; Counts; Verdict; VerdictReason; Warnings; Roads; Buildings; Areas; Lines; Attribution }
  class OsmCounts { Buildings Doors Windows LoneTrees WoodsAreaM2 EstimatedTrees RoadKm Walls WaterAreas }
  class ITileSource { <<interface, coordinator implements>> Attribution; GetTileAsync(z, x, y) }
  class IPlaceSearch { <<interface, coordinator implements>> SearchAsync(query) }
  class ITerrainImporter { <<interface in Hrot.Terrain.InputSet, backend implements CE-4368>> ImportAsync(set, name, replace, progress, ct); ScenariosUsing(name) }
  class OsmTerrainWizard { <<ui builds, CE-4375>> Area; Options; Preview; Import }
  OsmTerrainWizard --> IOsmTerrainPipeline
  OsmTerrainWizard --> ITileSource
  OsmTerrainWizard --> IPlaceSearch
  OsmTerrainWizard ..> ITerrainImporter : last step, when composed
  IOsmTerrainPipeline --> OsmPreview
  OsmPreview *-- OsmCounts
```
*What the picture shows: the wizard sees four interfaces and nothing else of the pipeline; the importer reaches it only as an optional
dependency the editor's composition passes in (null until backend's CE-4368 lands — the Import step then stops after the input set).*

```mermaid
sequenceDiagram
  participant A as Author
  participant W as Wizard (ui)
  participant P as IOsmTerrainPipeline
  participant I as ITerrainImporter (optional)
  A->>W: drag a box
  W->>P: Measure(box)
  P-->>W: 4.8 x 5.1 km, no refusal
  A->>W: Options, then Preview
  W->>P: PreviewAsync(box, options, progress, ct) on a worker
  P-->>W: OsmPreview (geometry, counts, verdict, warnings)
  A->>W: Import (verdict not Refused)
  W->>P: WriteInputSetAsync(box, options, folder, progress, ct)
  P-->>W: input set folder
  alt importer composed
    W->>I: ImportAsync(folder, name, replace, progress, ct)
    I-->>W: terrain folder, then "open in New Scenario"
  else not yet
    W-->>A: input set written - the terrain importer is not built yet
  end
```

## 5. The pipeline

### 5.1 Area and frame
- the author gives a box in lat/lon; the library converts it to the **UTM zone of the box centre**; `e0/n0` = the box centre rounded to 100 m;
  bounds = the box in local metres. Max **6 × 6 km** (Q-O3). A box crossing a UTM zone edge is accepted (the frame uses the centre's zone). ⭐ ANY zone and BOTH hemispheres ("whatever place", §0) — a
  requirement on the shared `UtmTransform`; tests include a southern-hemisphere and a zone-edge box. *(source session's call)*
- needs `UtmTransform` and the moved `Utm` class (Terrain Import UTM stage 1, F-8) — shared, not built here.

### 5.2 Fetch (online only, Q-O2)
| data | source (default — replaceable behind an interface) | size for 6 × 6 km |
|---|---|---|
| OSM features | Overpass API (public instance, configurable URL): `highway`, `railway`, `building` (+ `building:part`), `entrance`, `landuse`, `natural`, `barrier`, `waterway` in the box + a 200 m margin | ≈ 10–50 MB XML |
| elevation | Copernicus GLO-30 DEM (30 m, global, free with attribution; public cloud-optimised GeoTIFF tiles) | a few 1° tiles, read by window |

- HTTP: one `HttpClient`, a descriptive User-Agent, timeouts, 3 retries with back-off, the OS proxy settings.
- ⛔ no connection or a service error ⇒ the import FAILS with a clear message; nothing is written into the output folder (write to a temp
  folder, move on success).
- the raw downloads are kept in a per-import cache folder so the preview and the import (and a re-import of the same box with other options)
  do not download twice.

### 5.3 Heights
- resample the 30 m DEM to the input set's grid at **1 m** (bicubic) over the bounds; no nodata (sea is 0 m, see water).
- ⛔ NO flattening under buildings (F-1): the ground stays as the DEM gives it; a building stands on the LOWEST ground under its footprint
  (HROT's slope rule, Terrain Height TH-C), exactly as the real input set does.
- road corridors are levelled ACROSS their width (blended over 3 m each side) so roads do not tilt sideways — ONLY ways at `layer` 0 without
  `bridge` / `tunnel` (F-2): a bridge stays SUMO-elevated with the valley under it untouched; a tunnel leaves the hill above it untouched.
- the manifest records the TRUE source resolution, `heights.sourceResolution: 30` (metres), so the importer and the 3-D map do not over-trust
  the 1 m grid (F-9).
- ⚠ 30 m data gives smooth hills only — no banks, ditches or walls in the ground. A better DEM (national 1 m LiDAR) is a later, per-country source.

### 5.4 Roads
- the OSM ways (`highway`, `railway`) of the box go to **`netconvert --osm-files`** with SUMO's standard OSM type map and an EXPLICIT
  projection, because `--proj.utm` picks its own zone and normalises the offset (F-7):
  `--proj "+proj=utm +zone=<Z> [+south] +datum=WGS84 +units=m" --offset.disable-normalization true --offset.x -<e0> --offset.y -<n0>`
  ⇒ net coordinates == local metres (manifest `sumoAnchor` = [0, 0]). A test asserts that a known OSM node lands at its local metres (as
  `SumoNetPlacement` does for the existing nets).
- ⭐ **AS-BUILT `2026-11-12` (CE-1494, ui; 🔒 user: *"adjust after netconvert"*) — THE NET CARRIES OUR HEIGHTS.** netconvert writes a FLAT net (no z), so the roads sat at z 0 under a 300–400 m terrain. After the heights grid is written and netconvert has run, ONE shared step — `Hrot.Terrain.InputSet.NetElevation.Apply(net, setFolder)`, which the random generator (`TerrainSynthesizer.Write`) calls too — rewrites every `shape="…"` of `roads/roads.net.xml` (lanes, internal lanes, crossings, walking areas, junction outlines) with a z per point from `heights/` (`HeightSampler`: the planar-triangle rule of the terrain's own `TerrainHeightGrid.Sample`) and a `z` on each `<junction>`. A straight run is densified to a point every **10 m** (≈ one cell of the compiled grid; a longer run would cut across a hill); a z netconvert already wrote is kept; lane `length`s and everything else stay byte-for-byte; SumoSharp needs a z on EVERY point of a shape to give a lane `ShapeZ`, so none is skipped. The net is then not flat (`TrafficDrape.IsFlat` false), SUMO's own sim, the road scene and `TerrainField` read the right heights, and the host-side drape of AQ93 E2b (a safety net for hand-made flat nets) does not apply. It runs inside the same `try` as the road build (a failure there is the "no roads" warning, CE-4409). Net size on the random terrain `tiny` preset: 213 169 → 247 859 bytes (+16 %). Rails: `NetElevationTests` (InputSet.Tests), `WriteTests.TheRoadNet_GetsTheHeightsOfTheGridJustWritten` (Osm.Tests), `E2b_V_ARandomTerrain_TheRoadsStandOnTheHills` (Presentation.Tests, screenshot via `HROT_RAIL_SHOTS`). ⚠ The live Overpass source was not run (no network on the build VM); the pipeline rail uses the fake source and builder, and real netconvert is covered by the random-terrain path and F-7.
- ⭐ **AS-BUILT `2026-11-13` (CE-6021, showcase-world → ui; 🔒 user on an import of Týn nad Vltavou: *"city buildings ok but no road among them"*) — SERVICE STREETS CARRY CARS.** SUMO's standard map (`data/typemap/osmNetconvert.typ.xml`) gives `highway.service` `allow="delivery pedestrian bicycle"`; in a Czech town the streets between blocks of flats, yards and industry are tagged `service` ⇒ 189 of 550 drivable ways became edges with NO car lane (no traffic, and the 2-D road layer — drivable lanes only — drew none). `NetconvertRoadBuilder` now passes `--type-files <SUMO's map>,<NetconvertRoadBuilder.TypeOverrides>` (a later definition of the same id wins; the override file is written beside the net and deleted after the run); SUMO's map not found ⇒ a clear error. 📐 Measured on the Týn import (4 × 3.5 km, 70.1 km of drivable OSM highway; import incl. terrain 25 s): OSM drivable carried by a net edge within 6 m **73.0 % → 99.2 %** (residential 99.5 %, service 99.4 %), one vehicle component holds 99.8 %. The remaining 0.8 % = stubs cut by `--keep-edges.in-boundary` and short links; `--junctions.join` folds ~5 very short residential connectors into a joined junction's internal lanes (still driven — kept, SUMO recommends it). Rail: `DemAndRoadsTests.AServiceStreet_CarriesCars` (red-proved: override without the service type ⇒ `allow='delivery'`). ⭐ Same commit, the 2-D road layer (`TrafficRoadPlan` / `TrafficRoadGizmo`): it drew 2 801 segments' worth of streets into its 2 048 budget in the net's edge order, so whole town streets were skipped — now a two-way street is ONE line, the view steps to a coarser level before dropping anything, and the slowest roads go first (`TheRoadLayerFitsTheMapBufferTests.FarOut_ATwoWayStreet_IsOneLine_AndTheFasterRoadsComeFirst`).
- ⭐ **AS-BUILT `2026-11-13` (CE-6022, Windows session on `exp/threaded-build`; 🔒 user on an import of Štěchovice: *"does not show any visible roads in the 2d nor 3d maps"*) — NETCONVERT READS A NODES-FIRST COPY.** A box Overpass answers in ONE query comes back in the query's output order (`out meta; >; out meta qt;`): the tagged elements, then the ways and relations, and only then the ~70 000 nodes that carry the roads' geometry. netconvert 1.20 resolves a way's points only from nodes it has already read ⇒ *"65 618 × the referenced geometry information is not known"*, almost every road dropped, **exit 0** — the import succeeds with no warning. 📐 Štěchovice (4 × 4.3 km, 1 005 highway ways in the download, every referenced node present): **30 edges (6 secondary road) as downloaded → 2 554 road edges nodes-first** (779 residential, 270 service, 200 secondary, 94 unclassified, 74 tertiary, …); the type map (CE-6021) changes neither number. A SPLIT answer was never affected — `OsmXmlMerge` (§7) already writes nodes first, which is why the Týn measurement above (merged tiles) saw roads. ⇒ `NetconvertRoadBuilder.BuildAsync` passes netconvert `OsmXmlMerge.Merge([osm], <roads>/hrot-osm-nodes-first.osm)` (deleted after the run) — at the netconvert boundary, so a cached download from before the fix, an offline `--osm-file` and any future source are all covered by one ordering. Rail: `DemAndRoadsTests.WaysBeforeTheirNodes_StillBecomeRoads` (red-proved: netconvert handed the file as given ⇒ *"No nodes loaded"* ⇒ red).
- `netconvert` comes from the SUMO install script (§9.1).
- ⭐ **AS-BUILT `2026-11-11` (`CE-4409`, 🔒 user: *"if sumo roadnet fails, it shouldn't fail the whole import"*):** roads are OPTIONAL. The child netconvert gets `SUMO_HOME` = the located install's home (`Netconvert.SumoHomeOf`; Windows: *"environment variable SUMO_HOME is not set properly"*, exit 1), and a road failure imports the terrain WITHOUT `roads/` — the pipeline reports `OsmProgress.Warning` (*No roads were imported — netconvert failed (exit N): …*), the wizard's finished box shows it as an amber line (full text on hover). Cancellation is still a cancel.

### 5.5 Buildings (Q-O4: every building enterable)
| attribute | rule |
|---|---|
| footprint | the OSM outer ring; multipolygon holes (courtyards) → the ring is split into hole-free parts along the shortest cut; `building:part` merged into its building; footprints < 12 m² or thinner than 2.5 m dropped |
| type | `building=roof` / `carport` → NO building (a slab later); `ruins` / `construction` → a solid low prism, NOT enterable; `greenhouse` → enterable, 1 storey; `building:part` with `min_level` > 0 (an overhang) → ignored; everything else → an enterable building (F-6) |
| storeys | `building:levels` (+ `roof:levels` as an attic storey) when tagged; else `height` / 3 m; else by `building=` type: house / detached / residential 2, apartments 4, commercial / retail 2, industrial / warehouse 1 (tall), garage / shed 1, church 1 (tall); else 2 |
| floors (`storeyZ`) | ground floor (`baseZ`) = the LOWEST ground under the footprint (TH-C, F-1); 3.0 m per storey; a "tall" single storey = `height` or 6 m |
| roof | `roof:shape` flat → flat, else pitched (`ridgeZ` = eaves + `roof:height`, else 0.35 × the shorter side); untagged: houses pitched, apartments / commercial / industrial flat |
| party walls | an edge shared with another footprint (≤ 0.3 m apart and parallel — terraced / semi-detached houses) gets NO doors and NO windows; slivers between touching footprints are snapped so the shared edge is ONE edge, which the importer builds as ONE party wall (F-4) |
| doors | OSM `entrance` nodes on the outline when present (never on a party wall); else ONE door on the facade facing the nearest road (the centre of the wall whose outward normal points closest to the road); + a back door on houses larger than 150 m² |
| windows | every storey, every wall except party walls: one every 2.5–3 m, 1 m margins, none within 1 m of a door; garages / sheds / industrial ground floors without windows |
| id | the OSM way / relation id (stable across re-imports of the same data) |
| material | `building:material` when tagged (brick / concrete / stone / wood / metal), else omitted (importer default) |

### 5.6 Vegetation, walls, water
- woods (`landuse=forest`, `natural=wood`) → POLYGONS in `vegetation/woods.geojson` with `properties: { density }` (trees / ha; default ≈ 115) —
  NOT invented tree points (F-3, accepted as UTM §10.9 ②); `trees.csv` holds only lone `natural=tree` nodes and `tree_row` lines (a tree every
  10 m). `natural=scrub` → SCRUB polygons (`vegetation/scrub.geojson`) for the future concealment class (Terrain Import UTM T-8) — shown in the
  preview, not consumed by the importer until that class exists.
- `barrier=wall|fence|hedge|retaining_wall` → `walls.geojson` (height by type: wall 2 m, fence 1.5 m, hedge 1.5 m).
- water → `water/water.geojson` (polygons): `natural=water` / `waterway=riverbank` polygons as they are; `waterway=river|canal` LINES buffered
  by their `width`, else by type (river 10 m, canal 8 m); `stream` / `ditch` → no water (too narrow to matter); `natural=coastline` (sea polygons
  assembled from lines) → a later stage (F-5). HROT already has water surfaces (`TerrainSurfaceType.Water`, unwalkable), so the importer
  consumes the file in its stage 5 (UTM §10.9 ①).
- water, scrub and woods are OPTIONAL files of the §10 input set, listed in the manifest like the others, `schemaVersion` stays 1 —
  ✅ accepted by the importer side (Terrain Import UTM §10.8 / §10.9).

### 5.7 Content budget *(Q-O8)*

🔒 User, `2026-11-09`: *"The OpenStreetMap import needs to be kept somehow. 60,000 buildings is likely way out of possibilities for HROT."*

HROT is being tuned for ≈ 1 800 enterable buildings, ≈ 70 000 doors + windows and ≈ 176 000 trees in a 5.5 km square (Terrain Import UTM
§10.7). The preview computes the same three counts for the chosen box — trees as lone trees + woods AREA × density (woods are polygons, F-3) —
and applies a budget:

| load vs. the tuned load | wizard |
|---|---|
| ≤ 2× (≤ 3 600 buildings, ≤ 140 000 openings, ≤ 350 000 trees) | OK |
| 2×–3× | a warning ("heavier than HROT is tuned for"); import allowed |
| > 3× (> 5 400 buildings or > 210 000 openings or > 530 000 trees) | ⛔ REFUSED before any import work — the author picks a smaller box (the preview shows how much smaller) |

The limits are settings (one place), so they follow HROT's measured performance. *(thresholds: source session's call)*

⭐ The preview also shows an ESTIMATED import time from the counts — the importer's interior navmesh bake is the slow part (UTM R-4187) — once
the importer's stage 6 has measured the bake time per building (F-10).

### 5.8 Output and handover
- the library writes the input set to a per-import folder outside git (`<content>/terrain-input/<name>/`), then the importer writes
  `{shared}/assets/terrain/<name>/` — a folder with `terrain.json` is picked up by the New Scenario picker without registration
  (`TerrainCatalog.List`, `EditorSubsystem.cs:4181`).
- the wizard calls the importer IN-PROCESS through one interface (`ITerrainImporter`: input set → terrain folder, with progress and
  cancellation), as Q-O6 chose for the pipeline. ⚠ until the importer exists (Terrain Import UTM §6.1), the wizard stops after writing the input
  set; "open in New Scenario" arrives with the importer. *(source session's call)*
- an existing terrain name is REFUSED unless the author ticks "replace"; replacing warns and lists the scenarios that use that terrain.
  *(source session's call)*
- `manifest.json` gets `source: {osm: <Overpass data timestamp>, dem: "Copernicus GLO-30"}` and the ATTRIBUTION text (§9); the terrain's
  description carries the attribution too, so it travels with the terrain.

## 6. The editor wizard *(one-shot, Q-O5)* — ⭐ MOCKUP `2026-11-10` (coordinator, for the user)

![steps 1–2](UX/terrain-osm-wizard-visual.svg)
![steps 3–4](UX/terrain-osm-preview-visual.svg)

*Generated by `scripts/gen-terrain-osm-wizard-mockup.py`. Scope: the wizard window only. ⭐ ONE map canvas through every step — OSM's
standard map tiles to pick the place (Area), the same map dimmed with the fetched data on top (Preview); the right panel changes per step.
Preview colours are HROT's own 2-D map colours (`TerrainPlan2D.HeightColor` / forest / water / wall fills), so the preview looks like the
scenario map will.*


| step | what the author sees | notes |
|---|---|---|
| 1. **Area** | a map with live OSM tiles; search a place name (Nominatim); drag a box; its size in km with the 6 × 6 km limit enforced | its own small map widget in the wizard, not the scenario map |
| 2. **Options** | terrain name; toggles: buildings / trees / walls / water; building defaults (storey height, default storeys) | everything else per §5 |
| 3. **Preview** | the downloaded data drawn over the tiles: roads by class, footprints coloured by storeys, woods, walls, water; counts (buildings, doors, windows, trees, road km); warnings (heights inferred, shapes dropped) | `PreviewModel` built on a worker; drawn as retained meshes like `TerrainLayer2D` (CE-1227) |
| 4. **Import** | progress per stage + Cancel; on success: "open in New Scenario" | worker + `CancellationTokenSource`, mirroring `ReplaySearchPanel` |

- host: an ImGui modal via `WindowManager.RegisterFrameOverlay` (as the existing modals), opened from the New menu next to New Scenario.
- the frame never blocks: fetch, parse, stages and preview run on a worker; only texture / mesh uploads on the frame thread.

### 6a. ✅ APPROVED `2026-11-10` (R-4194) — the layout, and the wizard's OWN map

🔒 User, `2026-11-10`: *"Layout approved, 2-D only, colour by height, rectangle. … The wizard will show [the map] rendered inside the wizard's
ImGui window … this is not the 2D map the HROT is using, correct? It's something that the wizard operates itself in its own context."*

| | |
|---|---|
| layout | ✅ one map canvas through every step, the right panel changes per step (the mockup above) |
| preview | ✅ **2-D only** (no 3-D block view: heights are not fetched until Import) · buildings **coloured by height** (`TerrainPlan2D.HeightColor`), solid ones grey · the area is a **rectangle** |
| the map | ✅ **the wizard's own small map, drawn INSIDE its ImGui window** — not HROT's scenario 2-D map |

📐 **Why not the scenario map** (measured): `MapCanvas` (`Fdp.Presentation/Vis2D/MapCanvas.cs`) is the editor's scene canvas — a `MapCamera` in the
terrain's LOCAL metres, scene layers, its own input map, drawn into the main viewport. The wizard needs a map of the WHOLE EARTH in
web-Mercator tiles, inside a modal, before any terrain exists. ⇒ a different job; ⛔ forcing it through `MapCanvas` would bend the scene
canvas for one dialog.

| the wizard map — ⭐ what it REUSES (no second copy) | where |
|---|---|
| PNG bytes → raylib texture → drawn in ImGui | `Raylib.LoadImageFromMemory` + `LoadTextureFromImage` (`EmbeddedAtlasResources.cs:21`), `drawList.AddImage` (`IconWidgets.cs:41`) |
| the preview's colours | `TerrainPlan2D.HeightColor`, its forest / water / wall fills (public statics — read, never copied) |
| concave footprints and woods filled | `PolygonMath.Triangulate` (ImGui fills only convex polygons) |
| ⭐ NEW, small | an ImGui child region: XYZ tiles from `ITileSource` laid out by zoom / pan (web-Mercator maths), an LRU of tile textures, the drag box with 8 handles, and the preview's geometry (local metres → lat/lon through the frame → screen) drawn with the draw list |

### 6b. ⭐ The wizard's design — for the build *(ui, `2026-11-10`, CE-4375 W-1; build-state: BUILT against the fakes — the pipeline is not on the tree yet)*

**INVENTORY** *(grep + reads `2026-11-10` — the graph server was not up on this VM, ⚠ so absence claims are "not found by grep")*: the modal host = `WindowManager.RegisterFrameOverlay` (6 hosts use it, e.g.
`EditorSubsystem` `assetRenameModal.Draw`) · the New submenu = `FileMenuLayout` (`File/New/Scenario…` …) · the worker + `CancellationTokenSource` = `ReplaySearchPanel`
(`Fdp.Presentation/ImGui/Panels/ReplayBrowser`) · PNG → texture = `Raylib.LoadImageFromMemory` + `LoadTextureFromImage` (`EmbeddedAtlasResources`) · concave fill =
`PolygonMath.Triangulate` (`Fdp.Toolkits/Terrain`) · the colours = `TerrainPlan2D.HeightColor` (public) and its forest / water / wall fills (private ⇒ made public, read
never copied) · local metres → lat/lon = **`Utm.ToGeodetic`** (the ONE UTM class — `Fdp.Modules.Geographic.Transforms.Utm`, moved from `Hrot.Traffic` by CE-4372; ⛔ no second UTM) · the glyphs and their
colours = `Icons` / `IconPalette`. ⛔ Not found: any web-Mercator / XYZ tile code — the map widget's maths is new (small, pure, tested).

```mermaid
classDiagram
  class OsmWizardServices { <<record, the editor composes>> Pipeline? Tiles? Search? Importer? TerrainsRoot InputSetRoot OpenNewScenario ShowFolder }
  class OsmWizardModel { <<NEW · pure, no ImGui>> Step · Box GeoBox · Measure() · Options · NameState · Preview · Notes · Stages · Verdict · Failure · CanNext / NextReason · Next() Back() Cancel() Retry() Pump() }
  class WebMercator { <<NEW · pure>> ToPixel(lat,lon,zoom) · ToGeo(px,py,zoom) }
  class OsmMapView { <<NEW · ImGui child>> Centre · Zoom · Draw(model, layers) · box drag (8 handles) · zoom / fit · attribution }
  class OsmTileTextures { <<NEW>> the loader of the shared ImageCache: fetch on a worker, upload on the frame thread }
  class ImageCache~TKey~ { <<existing, NodeEditor.UI — generalised CE-1468>> THE texture LRU; pending / failed / loaded; PickerImageCache = ImageCache~string~ }
  class OsmTileSource { <<NEW, Hrot.Terrain.Osm, CE-4381>> ITileSource: ≤ 2 in flight, header-honouring disk cache }
  class NominatimPlaceSearch { <<NEW, Hrot.Terrain.Osm, CE-4381>> IPlaceSearch: ≤ 1 a second, on Enter only }
  class HttpRetry { <<existing, §14.8>> the ONE client + retry policy (User-Agent) }
  class OsmPreviewLayers { <<NEW>> ten toggles (C-11) }
  class OsmTerrainWizardWindow { <<NEW · the modal>> step bar · map · right panel per step · footer }
  class IOsmTerrainPipeline { <<existing contract>> }
  class ITileSource { <<existing contract>> }
  class IPlaceSearch { <<existing contract>> }
  class ITerrainImporter { <<existing contract>> }
  class Utm { <<existing, Hrot.Traffic>> ToGeodetic }
  class TerrainPlan2D { <<existing>> HeightColor · ForestFill · WaterFill · WallFill }
  class PolygonMath { <<existing>> Triangulate }
  OsmTerrainWizardWindow --> OsmWizardModel
  OsmTerrainWizardWindow --> OsmMapView
  OsmMapView --> WebMercator
  OsmMapView --> OsmTileTextures
  OsmMapView --> OsmPreviewLayers
  OsmMapView ..> Utm : preview metres → lat/lon
  OsmMapView ..> TerrainPlan2D : colours
  OsmMapView ..> PolygonMath : footprints, woods
  OsmTileTextures --> ITileSource
  OsmTileTextures --> ImageCache~TKey~
  OsmTileSource ..|> ITileSource
  NominatimPlaceSearch ..|> IPlaceSearch
  OsmTileSource --> HttpRetry
  NominatimPlaceSearch --> HttpRetry
  OsmWizardModel --> IOsmTerrainPipeline
  OsmWizardModel --> IPlaceSearch
  OsmWizardModel ..> ITerrainImporter : optional
  OsmWizardServices ..> OsmTerrainWizardWindow
```
*What the picture shows that the prose hid: the step logic is a PURE model (the state-machine rail drives it with fakes, no window); the window only draws it; the map
widget is the one canvas of Area and Preview, and it is the only new drawing code — every colour, triangulation and projection is read from where it already lives.*

```mermaid
stateDiagram-v2
  [*] --> Area
  Area --> Options : Next (box measured, no refusal, ≤ 6 km)
  Options --> Area : Back
  Options --> Previewing : Preview (name valid; exists ⇒ Replace ticked)
  Previewing --> Preview : the pipeline answered
  Previewing --> Failed : the service / stage failed
  Failed --> Previewing : Retry
  Failed --> Options : Back
  Preview --> Options : Back
  Preview --> Importing : Import (verdict not Refused)
  Importing --> Done : finished (importer composed)
  Importing --> InputSetOnly : finished (no importer — "not built yet")
  Importing --> ImportFailed : a stage failed
  ImportFailed --> Importing : Retry
  Importing --> Preview : Cancel (temp folder discarded)
  Done --> [*] : Open in New Scenario / close
  InputSetOnly --> [*]
  Area --> [*] : Cancel
  Options --> [*] : Cancel
  Preview --> [*] : Cancel
```
*What the picture shows: Cancel in Importing stops the run and returns to Preview (nothing written); Refused is not a state — it is Preview with Import greyed.*

```mermaid
graph TD
  EDITOR["EditorSubsystem — composes OsmWizardServices ONCE from what it has"] -->|"File ▸ New ▸ Terrain from OpenStreetMap… (greyed: no pipeline, or no tiles and no search)"| WIN[OsmTerrainWizardWindow]
  EDITOR -->|"RegisterFrameOverlay(window.Draw) — every frame"| WIN
  WIN -->|"Pump() every frame: the worker's results, progress, tile uploads"| MODEL[OsmWizardModel]
  MODEL -->|"Task.Run + CancellationTokenSource"| PIPE["IOsmTerrainPipeline — OsmPipelines.Online: an OsmTerrainPipeline per area (CE-4373/4374)"]
  CLI["hrot-terrain-osm CLI"] -->|"the same composition"| PIPE
  MODEL -->|"Import into HROT"| IMP["ITerrainImporter — TerrainImporter (CE-4368, composed CE-4378)"]
  TILES["OsmTileSource / NominatimPlaceSearch — on the pipeline's ONE HttpRetry client (CE-4381)"] --> WIN
```
*What the picture shows: the window ticks only through the frame overlay; the pipeline is composed in ONE place (`OsmPipelines`, shared with the CLI — netconvert's road
builder is bound to one area, so it builds an `OsmTerrainPipeline` per area and shares the download cache); the red boxes are NOT on the tree yet — with neither tiles nor
search there is no way to pick a place, so the item stays greyed saying so, and the rails drive the same window with the fakes (W-2). ⛔ No stub in production code.*

#### 6b-as-built *(ui, `2026-11-10`, CE-4375 W-3…W-5)* — what the build changed, and the ⚠ list

✅ Built as the three diagrams above: `Hrot.Presentation/TerrainOsm/` (`OsmWizardModel` · `OsmMapView` · `OsmTileTextures` · `OsmWizardStyle` · `OsmTerrainWizardWindow` ·
`WebMercator`), composed by `EditorSubsystem`; the menu item is registered by the SHARED `ScenarioMenuCommands` (run-gated like its siblings). Conformance per C-row, with
the rails that measure it: [`STATUS_Ui_Osm_Wizard.md`](blueprints/batches/STATUS_Ui_Osm_Wizard.md) §1.

| ⚠ as-built difference from the mockup | why |
|---|---|
| the greyed item says why in its LABEL — *"… (unavailable — the pipeline is not built yet)"* — not a tooltip; not on the Start surface | the shell's menu items have no tooltip (VC-3 is the label); the Start surface draws every Idle item as a button, which the mockup does not cover (R-4151) |
| ONE window size (1200 × 600) for all four steps | C-1 "the SAME window"; the mockup draws Options / Import shorter to save page space |
| Fit centres the box | the mockup's off-centre box is page layout, not behaviour |
| the name check shows `WARNING` amber while the name exists | the mockup draws the tick and the amber row together only to show both cases |
| ~~no lone trees; the hover tooltip = id · enterable/solid · storeys · ≈ height — the contract (`OsmPreview`) has no lone-tree positions and no building type / roof / openings / shared walls — ⭐ a contract extension, then the window draws them~~ ⛔ SUPERSEDED by CE-4382 (below) | the contract now carries them |
| ~~notes not clickable, header "Notes (n)"; severity from the words; the data line = attribution — `Warnings` are strings (no location, no severity); no data timestamp in the contract — same extension~~ ⛔ SUPERSEDED by CE-4382 (below) | the contract now carries them |
| Import rows follow `OsmStage` ("Read the map data" for Parse; elevation is inside Heights) | the contract's stages; the mockup's "Elevation (Copernicus 30 m)" row is not a stage the pipeline reports |
| the Import step's right box shows only what is TRUE (heading "When it finishes" until it has) | the mockup's inset illustrates both ends at once |

⭐ **CE-4378 (`2026-11-10`)** — the importer (`Hrot.Terrain.Import.TerrainImporter`) is composed: it writes into the NAS's `assets/terrain` — the folder the New Scenario
picker lists — and *Open in New Scenario* opens that picker with the new terrain selected (`NewAssetLauncher.OpenScenarioOn`). The terrain-name rule is ONE
(`Hrot.Terrain.InputSet.TerrainName`), shared by the importer and the Options step (dots are no longer accepted). Rail `TheWizardImportsWithTheRealImporterTests`.

⭐ **CE-4381 (`2026-11-10`, E-1 of the "wizard live" handoff) — the real tiles and search; the item is enabled.** `OsmTileSource` (XYZ, the URL a setting `HROT_OSM_TILE_URL`,
≤ 2 requests in flight, a disk cache under the OSM cache folder honouring `Cache-Control: max-age` / `Expires` — 7 days when none —, a stale tile revalidated with its
`ETag` / `Last-Modified` and served when offline; no prefetch: only the tiles `OsmMapView` draws) and `NominatimPlaceSearch` (`jsonv2`, 8 results, ≤ 1 request a second,
`boundingbox` → `GeoBox`; asked only from the search box's Enter), both on the pipeline's ONE `HttpRetry` client (its User-Agent; one retry for these interactive calls —
the same policy, `retries: 1`). `HttpRetry` now passes a 304 through (a conditional request's answer; nothing else sends one). ⭐ **CE-1468 folded in:** the texture LRU is
`ImageCache<TKey>` (`NodeEditor.UI/Picker/ImageCache.cs`) — `PickerImageCache` is its `string` form, `OsmTileTextures` its loader with a `(z, x, y)` struct key and a PENDING
answer for a tile still downloading (no budget spent, asked again next frame). Rails: `MapServicesTests` (fake HTTP handler: URL, User-Agent, ≤ 2 in flight, cache hit,
revalidation, offline, 1/s; opt-in live `HROT_OSM_LIVE=1`: tile 0/0/0 + "Kolín", measured green from the cloud VM) · `ImageCacheTests` · `TheWizardSearchesOnEnterOnlyTests` ·
`TheTerrainFromOsmItemOnTheRealEditorTests`. ⭐ **CE-4382 (`2026-11-10`, E-2) — the preview's missing details, as a contract extension** (`OsmContract.cs`, its own commit): `PreviewBuilding` gains `Type`,
`StoreysSource` ("tagged" / "from height" / "from type" / "default"), `Roof` + `RoofShape` (the `roof:shape` tag) + `RoofSource`, `Doors`, `Windows`, `DoorRule` ("entrance node" /
"road-facing" / "road-facing + back door" / "longest wall" / "none") and `SharedWallsWith`; `PreviewNote(Text, Severity, Box)`; `OsmPreview.Trees`, `.Notes`, `.DataTimestamp`
(`Warnings` keeps the same texts — one source). The rules record each where they decide it (`BuildingRules`: the storeys / roof branch, `PlaceDoors`, `FindParties` /
`ProcessPair`; a box per note kind via `BuildingRulesResult.Touch`). The wizard draws them: the four tooltip lines (*way 112233445 · house* / *2 storeys (tagged) · pitched roof
(gabled)* / *1 door (road-facing rule) · 9 windows* / *shares 1 wall with way …*), a dot per tree, a note's glyph from its `Severity` and a click that zooms the map to its box
(`OsmMapView.ZoomTo`, ≥ 120 m view), and *OSM data of 2026-11-10 08:12 UTC* above the attribution. The mockup (`gen-terrain-osm-wizard-mockup.py`) is updated to the same
lines. Rails: `PreviewDetailsTests` (library) · `TheOsmWizardMatchesItsMockupTests.Preview_MatchesTheMockup` (tooltip, trees, severity, data line, note click).

⛔ SUPERSEDED by the CE-1468 fold-in above — ⚠ **One duplicate, filed — [CE-1468](blueprints/Blueprint_Issues_Tracker.md):** `OsmTileTextures` is an LRU of uploaded textures like `PickerImageCache` (the pickers'). Not shared yet because that
cache remembers a `null` load as failed forever (a downloading tile is "not yet") and keys by `string` (a per-frame allocation per tile). Graph INVENTORY re-run `2026-11-10`
once the index was up: `search_graph` `.*Mercator.*` (1 — ours) · `.*Tile(Source|Cache|Texture|Provider|Fetch).*` (4 — ours + the navmesh `NavTileCache`, unrelated) ·
`.*SlippyMap.*|.*MapTile.*|.*TileMap.*` (0) · `.*PlaceSearch.*|.*Geocod.*|.*Nominatim.*` (1 — the fake) · `.*TextureCache.*|.*ImageCache.*` (1 — `PickerImageCache`) — ⇒ the grep-only
"not found" above holds; coverage could not be checked (`check_index_coverage` is not in the CLI).

## 7. Failure and limits
| case | behaviour |
|---|---|
| no network / service down / rate-limited | clear error naming the service; a Retry button; nothing written |
| box > 6 × 6 km | the wizard refuses before any download |
| Overpass result too large (dense city) | split the box into 4 and fetch the parts (merge by OSM id) — ⭐ **BUILT `2026-11-10` (CE-4384):** a 200 whose `<remark>` says *out of memory* / *timed out*, or a 504 after the retries ⇒ four parts, each fetched the same way, at most twice (16 parts); `OsmXmlMerge` keeps every node / way / relation once, nodes first, the first part's `osm_base`. Still too large at the last split ⇒ *"… pick a smaller box"* |
| a 200 carrying `<remark> runtime error …</remark>` (anything else) | ⭐ **BUILT (CE-4384):** a FAILURE naming the service and the remark — never an empty area |
| the error's retry advice | ⭐ **BUILT (CE-4384):** the server's own `Retry-After` when it sent one (*"the service asks to wait 30 s"*), else *"try again in a minute or two"* (`HttpRetry.RetryHint`). Rails `OverpassRobustnessTests` (hand-written answers). ⏳ The live proof against a dense city waits for the Windows run (Overpass is unreachable from the cloud VM) |
| a footprint the rules cannot make valid | dropped, counted in the preview warnings |
| `netconvert` fails | the import fails with its stderr (roads are not optional) |
| out of memory / crash in a stage | accepted risk (Q-O6); stages stream where they can (heights by band, as the synth tool does) |

## 8. ⛔ OPEN (✏ M3 DROPPED 2026-11-10, R-4193) — map background and terrain imagery *(the user decides later; the importer side leans M2 as the baseline for every terrain, M3 per country later — §13 F-11)*

✏ 🔒 User, `2026-11-10`: *"I'm changing my mind that we probably do not need satellite imagery at all."* ⇒ **M3 (satellite / aerial imagery) is dropped**; M1 / M2 / M4 stay open. ⚠ The wizard's Area step still shows OSM's standard MAP tiles (drawn streets, not imagery) to pick the place.

🔒 User, `2026-11-09`: *"best to mention all the possibilities in the document without any concrete decision, and I will take the decision later.
The satellite imagery as the 3D map default terrain texture is very tempting."* — and: most editing happens in the 3-D view, so a 2-D
background matters less; imagery used in 3-D could serve the 2-D map too; HROT would then need a texture / tile cache.

| option | what | licensing / usage (as known — to be verified before choosing) |
|---|---|---|
| **M1. live OSM tiles as the 2-D background** of OSM-made terrains (the wizard's tile view, reused) | the familiar map look; a tile cache in the editor | OSM tile servers: interactive use with attribution allowed; ⛔ bulk download / offline storage forbidden by their usage policy. Commercial OSM-based tile providers (keyed, paid tiers) allow caching under their terms; or a self-hosted tile renderer |
| **M2. a background RENDERED BY HROT** from the input set (roads, buildings, woods, water + hillshade from the heights), stored with the terrain as one low-resolution georeferenced JPEG (2 m / px ⇒ ≈ 3 000 px, ≈ 2 MB for 6 km) | no extra download; HROT's own style; works for EVERY terrain made from an input set (real, synthetic, OSM) | derived from ODbL data for OSM terrains ⇒ attribution; no tile-policy issue |
| **M3. satellite / aerial imagery as the default 3-D terrain texture** (and the 2-D background) | the most realistic look; needs texture streaming / a tile cache in HROT (6 km at 0.5 m ≈ 12 000² px) | ⛔ Google / Bing / Esri / Mapbox imagery: terms forbid storing it in a product without a licence. ✅ free: Copernicus Sentinel-2 (10 m — too coarse up close); EOX Sentinel-2 cloudless (10 m; licence differs by year, some non-commercial); national orthophotos (0.2–1 m, open data in many EU countries — per-country licence); USGS NAIP (US, public domain) |
| **M4. none** — the 3-D view only, the 2-D map without background (today) | nothing to build | — |

Combinations are possible (e.g. M2 for every terrain + M3 per country where open orthophotos exist).

## 9. Licensing and attribution
| item | licence | what HROT must do |
|---|---|---|
| OSM data | ODbL 1.0 | credit "© OpenStreetMap contributors"; a PUBLISHED terrain made from it is a derived database under ODbL |
| Copernicus GLO-30 | free, attribution | credit Copernicus DEM GLO-30 (DLR / Airbus, provided under COPERNICUS by the EU and ESA) — exact wording to be copied from the provider |
| SUMO `netconvert` (only if a packaged release later bundles it — today the install script downloads it, §9.1) | EPL-2.0 (secondary licence GPL-2.0+); binary redistribution allowed | ship the licence text and notices; state where the source is available; ship the notices of its runtime libraries (e.g. Xerces-C: Apache-2.0, PROJ: MIT, zlib); it runs as a separate process, so HROT's own code is unaffected. ⚠ confirm against the exact SUMO build shipped |
| Overpass / Nominatim / OSM tiles | usage policies | low-volume interactive use, a real User-Agent, attribution; no bulk downloads |

### 9.1 Getting `netconvert` *(Q-O9)*

🔒 User, `2026-11-09`: *"HROT has no installer now. It is still living just in the Git repository as a source files. So maybe the right option is to
provide a script that downloads or installs the sumo from its official source? And yes, it should follow the version which is in sumo sharp."*

- the version is **SUMO 1.20.0** — the one the vendored SumoSharp follows (`FDP/ExtDeps/SumoSharp/src/Sim.Ingest/NetworkParser.cs:916`); ONE
  file holds it (`tools/sumo/version.txt`), read by the scripts and by the library.
- `scripts/install-sumo.ps1` (Windows: the official `sumo-win64-<version>.zip` from the SUMO release site) and `scripts/install-sumo.sh` (Linux:
  the official `eclipse-sumo==<version>` package in a private virtual environment) install into a gitignored folder of the repo
  (`.local/sumo/<version>/`); nothing SUMO-made is committed.
- the library finds `netconvert` in this order: `HROT_SUMO_HOME` → `.local/sumo/<version>/bin` → `SUMO_HOME/bin` → `PATH`, runs `netconvert
  --version`, and refuses a different version with a message that names the install script.
- licensing: nothing is redistributed by HROT — the script downloads from the official source; the notices of §9 apply only if a packaged
  release later bundles SUMO.

## 10. Tests
- `Hrot.Terrain.Osm.Tests`: the stages on a small RECORDED Overpass response + a small DEM window committed as test data (a few hundred KB,
  with attribution), so tests run offline; building rules (levels, height, type defaults, holes split, entrances, door on the road-facing facade,
  window spacing, party walls, building types); road levelling (skipping bridges and tunnels); the netconvert projection lands a known node at its local metres; the output passes the same input-set conformance checks as the synth tool (shared in
  `Hrot.Terrain.InputSet.Tests`).
- the CLI against the live services: one opt-in test (not in CI).
- the wizard: a headless test of the step state machine (area → options → preview → import) with a fake pipeline.

## 11. Stages
| # | stage | depends on |
|---|---|---|
| O-0 | extract `Hrot.Terrain.InputSet` from the synth tool (no behaviour change; the synth tests stay green) | — |
| O-1 | `Hrot.Terrain.Osm`: fetch + parse + buildings / vegetation / walls / water + the CLI, writing an input set | O-0, `UtmTransform` (UTM stage 1) |
| O-2 | heights from the DEM (road levelling, no flattening under buildings); roads via `netconvert` from the install script (§9.1) | O-1 |
| O-3 | the editor wizard (area with live tiles, options, preview, import with progress / cancel) | O-2, the importer (UTM §6.1) |
| O-4 | (after the user's §8 decision) the chosen background / imagery | O-3 |

## 12. Questions

| # | question | answer |
|---|---|---|
| **Q-O1** | ✅ who uses it? — **scenario authors, as an editor feature** (§0) | |
| **Q-O2** | ✅ where does the data come from? — 🔒 user `2026-11-09`: *"Assume the internet access is available. And if not, then the import simply fails."* ⇒ **online services only** (OSM API / Overpass, a DEM service, map tiles for the area picker); no offline extracts; no connection = a clear error, nothing half-written | |
| **Q-O3** | ✅ area size — 🔒 user `2026-11-09`: *"HROT will need to be optimized for the terrain data which we are going to import from [the imported terrain], meaning 6 by 6 kilometers squared. So this could become the size limit."* ⇒ **up to 6 × 6 km (36 km²)** — the same envelope the imported-terrain work is tuned for; one inset, no sparse-insets dependency | |
| **Q-O4** | ✅ buildings — 🔒 user `2026-11-09`: *"Buildings should have generated floors and a staircase ramp. Street side doors, windows on every floor. All buildings enterable."* ⇒ **every OSM building enterable**: storeys from OSM levels / height where tagged, else inferred; one empty floor per storey + a stair ramp (as R-4186); doors on the street-facing facade (OSM `entrance` nodes used where present); window rows on every floor | |
| **Q-O5** | ✅ one-shot — 🔒 user `2026-11-09`: *"One shot. No terrain editor for now."* ⇒ an **import wizard**: pick the area, choose options, preview, import; to change anything, import again | |
| **Q-O6** | ✅ in-process library or separate exe? — **one library used by the editor in-process and by a CLI**; `netconvert` shipped if SUMO's licence allows (§3, §9) | |
| **Q-O7** | ⛔ OPEN — map background / imagery (§8) | the user decides later |
| **Q-O8** | ✅ a cap on the CONTENT of the box, not only its size — a budget against the tuned load: warn above 2×, refuse above 3× (§5.7) | |
| **Q-O9** | ✅ how `netconvert` reaches authors — an install script from the official source, SUMO 1.20.0 as SumoSharp (§9.1) | |

## 13. Coordinator review *(`2026-11-09`; the importer side's feedback — each row a finding with a lean; the source session folds in what it accepts)*

✅ **Folded in `2026-11-09` (source session, the user: "Yes, please"): F-1…F-10 all accepted and written into §4–§5.7 above; F-11 recorded in §8 (the user decides).**

✅ **The shape is right**: one pipeline library for the editor and a CLI, writing the SAME §10 input set the real and synthetic sets use, then ONE
importer (Terrain Import UTM §6.1). ⭐ That makes the importer the single consumer of three producers — no OSM-specific path inside HROT's terrain.
✅ Extracting `Hrot.Terrain.InputSet` from the synth tool first (O-0) is exactly the one-format rule.

| # | finding | lean |
|---|---|---|
| **F-1** | ⛔ **§5.3 flattening under buildings conflicts with HROT's slope rule.** HROT already stands a building on the **lowest ground under its footprint** and skips the ground inside it (Terrain Height **TH-C**, `DESIGN_Terrain_Height.md` §TH-C); the real input set does not flatten (its `baseZ` = ground at the lowest door, §10). Flattening to the footprint MEAN buries the downhill doors' sill or floats the uphill side, and makes OSM terrains behave differently from the real one | ⭐ **do not flatten under buildings**; write `baseZ` = the lowest ground under the footprint (TH-C), doors on that floor. Keep the ground as the DEM gives it |
| **F-2** | ⛔ **§5.3 road levelling must skip bridges and tunnels** — levelling a `bridge=yes` corridor carves the valley under it; a `tunnel=yes` corridor cuts the hill | ⭐ level only ways at `layer` 0 with no `bridge` / `tunnel`; bridges stay SUMO-elevated, the ground under them untouched |
| **F-3** | ⚠ **woods make a lossy round trip**: OSM gives woods as POLYGONS; §5.6 turns them into points (≈ 115 / ha), and the importer (R-4190, §9.6 T-1) clusters points back into polygons. Edges blur by a grid cell and 36 km² of forest is ≈ 400 000 points for nothing | ⭐ an OPTIONAL `vegetation/woods.geojson` (Polygon, `properties: { density }` trees / ha) beside `scrub.geojson`; `trees.csv` then holds only lone trees and `tree_row` points. The importer takes woods polygons when present and clusters dense points otherwise (the real set). ⇒ the content budget counts woods by AREA, not by invented points |
| **F-4** | ⚠ **terraced / semi-detached houses**: OSM footprints in towns share walls (touching or overlapping by centimetres). A shared wall must get no windows and no door; an exactly-shared edge must not become two walls 0 m apart | ⭐ detect edges shared with another footprint (≤ 0.3 m apart, parallel) → no openings there; snap slivers. The importer's door / wall builder treats a shared edge as ONE party wall |
| **F-5** | ⚠ **rivers are mostly LINES in OSM** (`waterway=river/stream/canal`), polygons only for wide ones (`natural=water` + `water=river`); `natural=coastline` needs sea polygons assembled from lines | ⭐ buffer `waterway` lines by `width` (else by type: river 10 m, canal 8 m, stream 2 m — streams as no water, too narrow to matter); coastline → sea polygon in a later stage (rare inland). ⛔ SUPERSEDED for streams `2026-12-24` (R-3132, CE-5105): `stream` / `ditch` / `drain` lines ARE water now — brooks as ~20 m reaches, kind `stream`, 3 / 1.5 / 1.5 m, drivable banks ([DESIGN_Water_And_Boats §3c](designs/naval/DESIGN_Water_And_Boats.md)) |
| **F-6** | ⚠ **building types that are not houses**: `building=roof` (a canopy, no walls), `ruins`, `construction`, `carport`, `greenhouse`, `transformer_tower`, `building:part` with `min_level` > 0 (an overhang) | ⭐ `roof` / `carport` → no building (or a slab later); `ruins` / `construction` → solid low prism, not enterable; `greenhouse` → enterable, 1 storey; tiny technical buildings < 12 m² already dropped |
| **F-7** | ⚠ **§5.4 "net == local metres"** needs the exact `netconvert` options spelled out — `--proj.utm` picks the zone itself and then NORMALISES the offset | ⭐ `--proj "+proj=utm +zone=Z [+south] +datum=WGS84" --offset.disable-normalization --offset.x -e0 --offset.y -n0` (or `--proj.plain-geo` + own projection); a rail asserts a known node lands at its local metres (as `SumoNetPlacement` does) |
| **F-8** | ⚠ **§1/§4 references "geographic transforms in `Fdp.Toolkits`"** — the UTM maths lives in `Hrot/Engine/Hrot.Traffic/Utm.cs` (north and south hemispheres already, `ToGeodetic(..., south)`). Stage 1's `UtmTransform` should MOVE it to the shared place, not copy it | ⭐ one `Utm` class; the OSM library and `UtmTransform` both reference it |
| **F-9** | ⚠ **1 m heights from a 30 m DEM** — fine as the input-set spacing (the importer's tile store is 1 m anyway), but the manifest should say the TRUE source resolution so the importer and the 3-D map do not over-trust it | ⭐ `manifest.heights.sourceResolution: 30` |
| **F-10** | ⚠ **§5.5 "every building enterable" at OSM counts** — a town box hits the budget in buildings long before area; §5.7's budget covers it. Also: the importer's interior navmesh bake is the slow part (§7 R-4187), so the preview should show an ESTIMATED import time from the counts | ⭐ add the estimate once stage 6 measures bake time per building |
| **F-11** | ✅ **§8 background** — the user decides; for the record the importer side's lean is **M2 (rendered by HROT from the input set) for every terrain** as the baseline, M3 per country later — M2 needs no download and serves real, synthetic and OSM terrains alike | — |

**Accepted from Terrain Import UTM §10.8:** `water/water.geojson` and `vegetation/scrub.geojson` as optional files — ⚠ correction to §5.6: HROT ALREADY has water surfaces (`TerrainSurfaceType.Water`, unwalkable, drawn — `TerrainWorld.cs:17`, `PlacementSolverSystem.cs:138`), so water is consumed in the importer's stage 5, not "once supported". ⭐ Plus F-3's `vegetation/woods.geojson`.

## 14. ⭐ DETAILED DESIGN — the library side, for the build *(coordinator, `2026-11-10`; CE-4371…CE-4374; the user: "Lets focus in designing the open street map importer now")*

### 14.0 INVENTORY *(graph queries run `2026-11-10`; ⚠ `check_index_coverage` is not available through the CLI, so absence claims are "not found by these queries + grep")*

| query (`scripts/cbm.sh search_graph`, `label: Class`) | total | what it found that matters |
|---|---|---|
| `.*(Osm\|Overpass\|Nominatim\|Tile).*` | 26 | ⛔ **no OSM, Overpass, Nominatim or map-tile code** — only `NavTileCache`, `AnnouncingZoneTileLoader` (terrain zones) and same-substring names (`HostileAct`, `Projectile`) |
| `.*(Tiff\|Dem\|Raster\|HeightGrid).*` | 140 | ⛔ **no TIFF / GeoTIFF reader**; `BepuHeightGridProbe` only (the rest is `Demo*`) |
| `.*(Polygon\|Clipper\|Triangulat\|Buffer).*` | 9 + 75 | `PolygonMath` (`Fdp.Toolkits/Terrain/PolygonMath.cs`: signed area, contains, ear-clip triangulate, segment-inside intervals) · SumoSharp's pedestrian `PolygonGeometry` / `PolygonGraph` · ⛔ **no boolean ops, no offset / buffer, no simplification** |
| `.*(Utm\|Geographic\|Wgs84\|Projection\|GeoOrigin).*` | 28 | `Hrot.Traffic.Utm` (north + south) · `WGS84Transform` · `TerrainGeoOrigin` · `GeographicModule` |
| `.*(HttpClient\|Download\|Fetch\|WebClient).*` | 14 | ⛔ no HTTP download helper (only the orchestrator's asset PREFETCH, a cluster protocol) |
| NuGet (grep of every `.csproj`) | — | ⛔ no geometry library (NetTopologySuite, Clipper), no image / TIFF library; ✅ `System.Text.Json`, `System.IO.Compression` (in the framework) |

### 14.1 Measured on real data *(not in git — a one-off sample in the scratchpad, `2026-11-10`)*

📐 OSM API 0.6 `map`, one box ≈ **1.8 × 1.7 km of a Czech town** (10 MB XML, 32 225 nodes, 5 044 ways): ⚠ Overpass is NOT reachable from the
cloud VM (`overpass-api.de`, `overpass.kumi.systems` time out); the OSM API, Nominatim, the OSM tiles and the Copernicus DEM bucket ARE.

| | measured | ⇒ for the design |
|---|---|---|
| buildings | **2 974** in ≈ 3 km² — residential 931, **garage 689**, house 401, yes 271, detached 212, apartments 118 | ⚠ a 6 × 6 km TOWN box is ≈ 30 000 buildings — 17× the tuned load. The budget refuses it (§5.7) ⇒ in towns the author picks ≈ 1.5 × 1.5 km. ⚠ and **garages are 23 %** — see **Q-O10** |
| footprint area | p10 19 · p50 100 · p90 259 · max 4 897 m²; 20 under 12 m² | the 12 m² drop rule removes almost nothing; the small ones are garages / sheds |
| shared walls | **1 852 edges shared by node ids** (of 19 722) | ⭐ terraces are the NORM in towns (the synthetic set has 140 in 5.5 km) ⇒ party walls (F-4) are core, and OSM shares NODE IDS — detection by id, not by distance, for most of them |
| `building:levels` | 64 % tagged (1: 920, 2: 816, 3: 147, 4: 23) | the type defaults matter for one in three |
| `roof:shape` | 62 % (gabled 736, flat 337, hipped 326, **many 281**, half-hipped 55) | `many` → pitched |
| `entrance` nodes | **41** for 2 974 buildings | ⇒ the road-facing door RULE places almost every door |
| woods / water / barriers | `landuse=forest` 3, `natural=water` 7, `tree_row` 3, stream 11, ditch 4; walls 76, fences 88, **retaining_wall 61**, city_wall 12 | `city_wall` → wall 6 m; `retaining_wall` → wall 2 m (a terrain step the DEM does not have) |

📐 **Copernicus GLO-30 tile** (`Copernicus_DSM_COG_10_N49_00_E015_00_DEM.tif`, range request): 3 600 × 3 600 float32, **deflate + predictor 3
(floating point)**, **1 024 × 1 024 internal tiles**, overviews follow, server `Accept-Ranges: bytes`, 42 MB. ⚠ the tile WIDTH varies with
latitude in GLO-30 (narrower above 50°) — read it from the tags, never assume 3 600.

### 14.2 The classes

```mermaid
classDiagram
  direction LR
  class IOsmTerrainPipeline { <<contract, OsmContract.cs>> }
  class OsmTerrainPipeline { <<NEW>> Measure; PreviewAsync; WriteInputSetAsync }
  class AreaFrame { <<NEW>> FromBox(GeoBox) UtmFrame + local bounds; ToLocal(lat, lon) }
  class Utm { <<MOVED, CE-4372>> ToGeodetic; FromGeodetic; zone; south }
  class DownloadCache { <<NEW>> folder per area hash; GetOrFetch(key, fetch) }
  class OsmSource { <<NEW interface>> FetchAsync(box with margin) osm XML path }
  class OverpassSource { <<NEW>> one query, XML out, the same file netconvert reads }
  class OsmXmlReader { <<NEW>> streaming XmlReader to OsmModel }
  class OsmModel { <<NEW>> nodes; ways; relations; tags }
  class GeometryAssembler { <<NEW>> closed ways + multipolygon rings to polygons in local metres }
  class Polygons { <<NEW, over Clipper2>> Clip; Union; Offset; Simplify; SplitHoles }
  class BuildingRules { <<NEW>> type, storeys, roof, party walls, doors, windows, budget counts }
  class VegetationRules { <<NEW>> woods, scrub, lone trees, tree rows }
  class BarrierRules { <<NEW>> walls, fences, hedges }
  class WaterRules { <<NEW>> water polygons; river lines buffered }
  class DemSource { <<NEW interface>> SampleGrid(frame, bounds, spacing) }
  class CopernicusDem { <<NEW>> tile names; range-fetch the needed 1024 tiles }
  class CogReader { <<NEW>> TIFF tags; deflate; predictor 3 }
  class HeightBuilder { <<NEW>> bicubic to 1 m; road levelling F-2 }
  class RoadBuilder { <<NEW>> netconvert --osm-files with the F-7 projection }
  class NetconvertLocator { <<NEW>> HROT_SUMO_HOME, .local/sumo, SUMO_HOME, PATH; version check }
  class PreviewBuilder { <<NEW>> OsmPreview + counts + budget verdict }
  class InputSetWriter { <<EXTRACTED, CE-4371>> heights; buildings; trees; walls; water; vegetation; manifest }
  class OsmCli { <<NEW exe hrot-terrain-osm>> }
  IOsmTerrainPipeline <|.. OsmTerrainPipeline
  OsmTerrainPipeline --> AreaFrame
  AreaFrame --> Utm
  OsmTerrainPipeline --> DownloadCache
  OsmTerrainPipeline --> OsmSource
  OsmSource <|.. OverpassSource
  OsmTerrainPipeline --> OsmXmlReader
  OsmXmlReader --> OsmModel
  OsmTerrainPipeline --> GeometryAssembler
  GeometryAssembler --> Polygons
  OsmTerrainPipeline --> BuildingRules
  OsmTerrainPipeline --> VegetationRules
  OsmTerrainPipeline --> BarrierRules
  OsmTerrainPipeline --> WaterRules
  WaterRules --> Polygons
  OsmTerrainPipeline --> DemSource
  DemSource <|.. CopernicusDem
  CopernicusDem --> CogReader
  OsmTerrainPipeline --> HeightBuilder
  OsmTerrainPipeline --> RoadBuilder
  RoadBuilder --> NetconvertLocator
  OsmTerrainPipeline --> PreviewBuilder
  OsmTerrainPipeline --> InputSetWriter
  OsmCli --> OsmTerrainPipeline
```
*What the picture shows: ONE pipeline class composes small single-purpose stages; the only network edges are `OsmSource` and `DemSource`
(both interfaces — tests pass fixtures); the only external process is `netconvert`; the only output path is the shared `InputSetWriter`.
Every box is NEW except `Utm` (moved) and the writer (extracted) — the inventory found nothing to reuse for OSM, TIFF or polygon booleans.*

### 14.3 Preview, then write

```mermaid
sequenceDiagram
  participant W as Wizard or CLI
  participant P as OsmTerrainPipeline
  participant C as DownloadCache
  participant O as OverpassSource
  participant D as CopernicusDem
  participant R as Rules (buildings, vegetation, barriers, water)
  participant N as netconvert
  participant S as InputSetWriter
  W->>P: PreviewAsync(box, options)
  P->>P: AreaFrame.FromBox (zone of the centre, e0/n0 rounded to 100 m)
  P->>C: GetOrFetch("osm", box + 200 m)
  C->>O: FetchAsync (only on a miss)
  O-->>C: area.osm (XML)
  P->>P: OsmXmlReader then GeometryAssembler (local metres, clipped to the bounds)
  P->>R: apply the rules (no heights needed yet)
  R-->>P: buildings, woods, scrub, water, walls, lone trees + counts
  P-->>W: OsmPreview (geometry, counts, budget verdict, warnings) - no DEM, no netconvert yet
  W->>P: WriteInputSetAsync(box, options, folder)
  P->>C: the same area.osm (cached)
  P->>D: SampleGrid (range-fetch only the 1024-px tiles the box touches, cached)
  D-->>P: 30 m samples
  P->>P: HeightBuilder (bicubic to 1 m, level roads at layer 0 only)
  P->>R: baseZ = lowest ground under each footprint (TH-C), storeyZ
  P->>N: netconvert --osm-files area.osm (F-7 projection)
  N-->>P: roads.net.xml
  P->>S: write every file into a temp folder, manifest with hashes, attribution
  P->>P: move the temp folder into place
  P-->>W: the input set folder
```
*What the picture shows: the PREVIEW needs no heights and no netconvert — it is only the OSM download and the rules, so it is fast and works
without SUMO installed; the heavy work (DEM, resampling, netconvert) happens once, on Write.*

### 14.4 The modules — who calls it

```mermaid
graph TD
  ED["Hrot.Editor wizard (later, with the user)"] --> OSM
  CLI["hrot-terrain-osm (exe)"] --> OSM
  OSM["Hrot.Terrain.Osm"] --> IS["Hrot.Terrain.InputSet (writer, reader, checks)"]
  OSM --> FT["Fdp.Toolkits (Utm, PolygonMath)"]
  OSM --> CL["Clipper2 (NuGet, Boost licence)"]
  OSM -. "process" .-> NC["netconvert 1.20.0 (.local/sumo)"]
  OSM -. "HTTPS" .-> NET["Overpass · Copernicus S3 · Nominatim · tiles"]
  SYN["hrot-terrain-synth"] --> IS
  IMP["the importer (backend, CE-4368)"] --> IS
  T["Hrot.Terrain.Osm.Tests (fixtures, no network)"] --> OSM
```
*What the picture shows: nothing calls the pipeline per FRAME — it is a one-shot authoring tool, so the hot-path rules do not bind it (it may
allocate); the editor reaches it only through the contract. `Hrot.Terrain.InputSet` stays free of engine references (both the synth tool and
the importer use it).*

### 14.5 Engineering decisions *(coordinator; each with the reason — none needs the user)*

| # | decision | rejected (one line each) |
|---|---|---|
| **E-1** | **one OSM download, XML**: an Overpass query for the box + 200 m returning OSM XML (`out meta; >; out meta qt;`), cached; the SAME file goes to `netconvert --osm-files` | JSON with inline geometry (`out geom`) — netconvert cannot read it, so it would be two downloads |
| **E-2** | **a streaming `XmlReader`** into a compact model (node ids → coordinates in local metres; ways as id arrays; relations' members) | `XDocument` — a 50 MB file costs ≈ 10× its size in memory |
| **E-3** | **Clipper2** (NuGet, Boost licence, C#) for clip to bounds, union, offset (river lines → polygons), simplify, and hole splitting | NetTopologySuite — far larger for the same four operations · hand-written booleans — the robustness Clipper already has |
| **E-4** | **holes**: a polygon with courtyards is cut by a straight line through each hole's centre, across the shorter axis (two Clipper intersections with half-planes), repeated until no hole is left; parts under 12 m² dropped | the shortest-cut search of §5.5 — more code, same result for courtyards |
| **E-5** | **party walls by NODE IDS first** (two footprints sharing a consecutive node pair — 1 852 in the sample), then by distance (≤ 0.3 m, parallel, overlapping) for the rest; a shared edge is written ONCE: in BOTH footprints with identical vertices, so the importer sees the same shape the synthetic set has | distance only — misses nothing but costs a spatial search per edge |
| **E-6** | **an own minimal COG reader** (TIFF tags, tile offsets / byte counts, deflate through `ZLibStream`, predictor 3 undone) with HTTP RANGE requests for just the 1 024² tiles the box touches (a 6 km box ≈ 1–4 internal tiles ≈ 4–16 MB, not the 42 MB file) | `BitMiracle.LibTiff.NET` — reads files, not ranges, so the whole 42 MB would download; its floating-point predictor support would have to be proven anyway |
| **E-7** | **heights**: bicubic from the 30 m samples straight to the 1 m grid; written through the input set's heights writer; `sourceResolution: 30` | bilinear — visible facets on slopes at 1 m |
| **E-8** | **the frame**: the UTM zone of the box centre; e0 / n0 rounded to 100 m; local bounds = the box's four corners projected, taking the INNER rectangle (no slivers outside the data) | the outer rectangle — corners outside the fetched data |
| **E-9** | **every rule is a pure function of the model** (`BuildingRules.Apply(model, frame, options)` → records), so each §5.5 row and each F-row is one unit test against a hand-written fixture | rules inside the parser — untestable apart |
| **E-10** | **HTTP**: one `HttpClient` per pipeline, User-Agent `HROT-terrain/<version> (+repo url)`, 60 s timeout, 3 retries with back-off on 429 / 5xx / timeouts, the system proxy; an Overpass `429` / `504` names the service and the retry time in the error | per-call clients · no back-off (Overpass rate-limits) |
| **E-11** | **tests**: a hand-written synthetic `.osm` fixture (≈ 300 lines: a street grid, a terrace of 4 sharing node ids, a courtyard building, an entrance node, a garage, a church, a wood multipolygon with a clearing, a river line, a stream, a wall, a tree row, a bridge) and a synthetic 3 × 3-tile COG (written by the test itself, predictor 3) — ⛔ no real OSM data in git (ODbL) | a recorded real response — ODbL obligations in the repo |
| **E-12** | **the CLI** `hrot-terrain-osm --bbox s,w,n,e --name N [--out DIR] [--preview-only] [--osm-file F] [--dem-dir D]` — `--osm-file` / `--dem-dir` run offline from local files (CI, and environments without Overpass, like this VM) | network-only — untestable here |

### 14.6 Questions for the user

| # | question | ⭐ lean |
|---|---|---|
| **Q-O10** | **garages, sheds, barns, carports with walls** (689 garages = 23 % of the sample): enterable like houses (Q-O4 "all buildings enterable"), or **solid** (they still block sight, fire and movement) and counted apart from the enterable budget? | ⭐ **solid, not enterable** — an empty 18 m² garage interior adds a navmesh island and openings nobody uses; it cuts the town load by ≈ a quarter. Types: `garage`, `garages`, `shed`, `hut`, `kiosk`, `service`, `transformer_tower`, and any footprint under 25 m² |
| **Q-O11** | the budget in TOWNS: 6 × 6 km is a village / countryside size; a town fits ≈ 1.5 × 1.5 km under the 2× limit. Keep the budget as is (the preview tells the author to shrink the box), or allow a mode where only part of the buildings are enterable (e.g. within 500 m of a chosen point) and the rest solid? | ⭐ **keep it as is for the first version**; the "enterable focus area" is a good later option — noted, not designed |
| **Q-O12** | Overpass is blocked from the cloud VM: for the ONE opt-in live test, allow `overpass-api.de` in the environment? | ⭐ **not now** — the CLI's `--osm-file` makes every test offline; allow it only if a live run is wanted |

### 14.7 ✅ DECIDED `2026-11-10` (R-4193)

🔒 User: *"What is the overpass for? … No issue trying to reach it, but maybe we might avoid it at all. I'm changing my mind that we probably
do not need satellite imagery at all. otherwise accepted."*

| | |
|---|---|
| **Q-O10** | ✅ garages, sheds, huts, kiosks, service / transformer buildings and anything under 25 m² are **SOLID, not enterable**; counted apart from the enterable budget |
| **Q-O11** | ✅ the budget stays as is; an "enterable focus area" is a later option |
| **Q-O12** | ✅ no environment change now; tests run offline (`--osm-file`, `--dem-dir`) |
| Overpass | ✅ **kept** — it is the read-only QUERY service for OSM DATA (not imagery): one request returns every road, building, wood, wall and river in the box. The alternatives are worse: the OSM editing API (`/api/0.6/map`) refuses boxes over 50 000 nodes (a 1.8 × 1.7 km town is already 32 000) and its policy forbids bulk reads; a country extract (Geofabrik `.pbf`) is hundreds of MB to download plus a PBF reader. ⭐ Behind `OsmSource`, so a second source can be added later |
| imagery | ✅ M3 dropped (§8) |

### 14.8 ✅ AS BUILT `2026-11-10` (CE-4373) — what matched §14.2 and where it deviated

`Hrot/Engine/Hrot.Terrain.Osm/` (+ `Hrot.Terrain.Osm.Tests`, 100 offline rails; CLI `Hrot/Tools/Hrot.Tools.TerrainOsm`, assembly `hrot-terrain-osm`). Clipper2 **1.5.4** (Boost).

| §14.2 box | as built |
|---|---|
| `OsmTerrainPipeline` | ✅ as drawn; the constructor takes `IOsmSource`, `IDemSource`, `IRoadBuilder` (CE-4374's `NetconvertRoadBuilder`), `DownloadCache`, `OsmBudget`. Preview = fetch + parse + rules only (a rail asserts no DEM / road call); Write = DEM + heights + roads + files into `<out>.osm-tmp-<id>`, `InputSetChecks` on it, then moved into place; cancel or failure deletes the temp folder |
| `AreaFrame` | ✅ static; E-8 as designed, bounds rounded INWARD to whole metres so the 1 m posts fall on them; also `Measure` (6 000 m, inverted, UTM latitudes) and `WithMargin` |
| `DownloadCache` | ✅ `GetOrFetchAsync(box, file, fetch)`, folder per area hash, temp name then rename |
| `OsmSource` / `OverpassSource` | ⚠ **renamed `IOsmSource`**, `FetchAsync(box, destFile, …)` WRITES the file (no returned path); + `FileOsmSource` (`--osm-file`, tests) and `HttpRetry` (E-10: one client, User-Agent, 60 s per attempt, 3 retries 2/4/8 s or `Retry-After`, 4xx not retried, `OsmServiceException` names the service) |
| `OsmXmlReader` / `OsmModel` | ✅ streaming; ⚠ node positions are projected to local metres AT READ, so `Read` takes the `UtmFrame`; DTDs refused |
| `GeometryAssembler` + `Polygons` | ✅ rings joined end to end from open ways, inners matched to outers; E-4 holes: the cut is parallel to the hole's SHORTER axis (crosses it where narrowest), a concave hole no cut can bisect is filled and counted in the warnings |
| `BuildingRules` | ✅ §5.5 + F-4/F-6 + R-4193; ⚠ **two phases**: `Apply` → `BuildingDraft` (no heights; all the preview needs), `Finish(draft, ground)` → `Building` (baseZ = lowest ground, TH-C). Party walls by node ids first, then ≤ 0.3 m antiparallel overlap with vertex snapping (E-5); a wall = a run of collinear edges (an entrance vertex does not split it) |
| `VegetationRules` / `BarrierRules` / `WaterRules` | ✅ all in `Rules/AreaRules.cs`; woods are polygons (density 115), holes split; water per kind (`lake` / `river` / `pond`), river lines buffered (width tag, else 10 / 8 m), streams none |
| `HeightBuilder` | ✅ + ONE `GroundAt(x, y)` used by the grid, the buildings' baseZ and the trees' z; ⚠ lat / lon per post come from a 50 m lattice of exact projections, bilinearly interpolated (36 M exact `ToGeodetic` calls were the cost); F-2: levelled only at layer 0 without bridge / tunnel, half-width by class or `width`, 3 m smooth blend; ⚠ not parallel (the `IDemSource` is not promised thread-safe) |
| `PreviewBuilder` | ✅ + `OsmBudget` (the three tuned loads and the 2× / 3× factors in one record) |
| `CopernicusDem`, `CogReader`, `RoadBuilder`, `NetconvertLocator` | CE-4374 (coordinator), not part of this item |
| `InputSetWriter` | ⚠ not a class — the pipeline writes through `Hrot.Terrain.InputSet`'s static writers |
| `OsmCli` | ✅ `--bbox --name [--out] [--preview-only] [--osm-file] [--dem-dir]`; real Overpass / Copernicus / netconvert; `--osm-file` uses a private cache that is deleted afterwards |

**Decisions the build made that §14.5 left open** (each is a line in the code, change it there):
- `OsmCounts.Buildings` = the ENTERABLE buildings only (R-4193: solid ones are "counted apart"); the contract is unchanged, the solid count is a preview warning. Openings = doors + windows of enterable buildings only (solid ones have none).
- A building crossing the area's edge is DROPPED (counted), not clipped. `building:part` inside a building's outline is merged into it (the outline is the building); with `min_level` > 0 it is ignored.
- Ids: `w<way>` / `r<relation>`, courtyard parts `r<id>-1`, `-2` (way and relation numbers can collide).
- Windows: `round(usable / 2.75) + 1` per wall (spacing ≈ 2.4–3.3 m), 1 m margins, none within 1 m of a door on ANY storey, none on a party stretch (± 0.5 m); a back door on every enterable building > 150 m² that has no mapped entrance.
- `walls.geojson` kinds use the input-set vocabulary: `stone` (wall, retaining_wall, city_wall), `fence`, and **`hedge`** — ⚠ the importer (CE-4368) must accept `hedge`; thickness wall 0.4 / fence 0.1 / hedge 0.8 / retaining 0.5 / city 2.0 m. Heights as §14.1.
- Roads: netconvert reads the whole margin file; `NetconvertRoadBuilder` keeps edges inside the bounds.

**Not built / not tested:** the live Overpass call (Q-O12: not reachable here) — the query text and the retry policy are rails, the real response is not; §7's "split a too-large Overpass result into 4" (a 504 just fails with the service named); an Overpass 200 carrying a `<remark>` runtime error is not detected; the importer-side consumption of `woods` / `water` / `scrub` is CE-4368's.

### 14.9 ✅ BUILT `2026-11-10` — heights and roads (CE-4374, coordinator)

| as built | rails (`Hrot.Terrain.Osm.Tests/DemAndRoadsTests`, 9) |
|---|---|
| `Dem/CogReader` — tiled float32, deflate + predictor 3 (libtiff's floating-point layout), PixelIsArea / PixelIsPoint, the first IFD only, internal tiles fetched by RANGE (`IRangeSource`: `HttpRangeSource` with a disk cache, 3 retries, 403 / 404 = a missing file; `FolderRangeSource` for tests and `--dem-dir`) | a test-written COG decodes exactly; the georeference both ways |
| `Dem/CopernicusDem : IDemSource` — `Copernicus_DSM_COG_10_N49_00_E015_00_DEM.tif` naming (S / W too), only the windows the area touches (+ a margin), Catmull-Rom bicubic, a post past a file's edge taken from the neighbouring file, a missing file = open sea = 0 m | a plane is reproduced exactly, also ACROSS the 1° file edge; sea = 0 |
| ⭐ **verified on the REAL public bucket** (opt-in `HROT_LIVE_DEM=1`, run here `2026-11-10`): Sněžka reads inside 1 570…1 620 m (GLO-30 is a surface model) | `Live_TheRealBucket_ReadsAKnownSummit` |
| `Roads/NetconvertRoadBuilder : IRoadBuilder` — the shared locator (1.20.0), F-7's explicit `--proj` (+south), offset (−e0, −n0) with normalisation off, `--keep-edges.in-boundary` the local bounds, SUMO's recommended OSM cleanup options, the run-date comment stripped | ⭐ a known OSM node lands at its local metres (± 5 cm) — red-proved: a 1 m offset error moves it 1 m |
| `scripts/install-sumo.sh` (pip `eclipse-sumo==<version>` into `.local/sumo/<v>/venv`) · `scripts/install-sumo.ps1` (the official win64 zip into `.local/sumo/<v>/`) · `tools/sumo/version.txt` = 1.20.0 · `.local/` gitignored | the Linux script run here (idempotent) |

## 15. ⭐ A COARSE AREA WITH 1 m INSETS *(terrain, `2026-12-28`; build-state: DESIGN — rulings R-5082…R-5084 approved, nothing built; CE-5515…CE-5519)*

🔒 User, `2026-12-28`: *"let's start talking about how to change the OSM importer, including its UI, to support selecting large coarse area first and then define
one or multiple high resolution insets, like for cities or villages or another interesting places within the big terrain, and make sure these insets do not
overlap and there is some gap between them … And maybe we should make the 6x6 just a recommendation. Same for the big area. We might set some recommended
limit to 40 by 40 kilometers. And it would be nice if we could estimate the requirements for memory and disk"* → on the three leans: *"Agreed on all three,
write the design section and mockup"*.

| ruling | decided |
|---|---|
| **R-5082** | the per-inset 6 × 6 km and the 40 × 40 km coarse area are RECOMMENDATIONS (amber), never a refusal; refused only what would break: an inset over 64 M posts, two insets closer than twice the ring, an inset or its ring outside the coarse area. ⛔ supersedes Q-O3's hard 6 km limit |
| **R-5083** | the coarse area fetches only roads, railways, water, coastline and woods; buildings and everything else only inside the insets |
| **R-5084** | the coarse area's height cell defaults to 20 m (10 m and 50 m offered) |

### 15.0 INVENTORY *(queries run `2026-12-28`; ⚠ `check_index_coverage` is not available through the CLI, so absence claims are best-effort)*

`search_graph name_pattern ".*(Osm|AreaFrame|Inset|Sparse).*" label Class` → 40 classes · `search_graph ".*(Layout|Inset|OuterGround|InputSetChecks).*" Class`
→ 86 (nearly all unrelated) · a third run here returned a stale index (`.*Inset.*` → `BrainSetting`), so the inventory leans on grep + reads:

| exists | where | role in §15 |
|---|---|---|
| the coarse + insets FORMAT: `SetLayout(Outer, RingM, Insets)`, `LayoutPart`, `LayoutInset`, manifest `schemaVersion` 2 | `Hrot.Terrain.InputSet/Model.cs:53-67`, `Manifest.cs:25,55-78` | ⭐ reused as is — §15 only PRODUCES it |
| `InputSetChecks.CheckLayout`: inside the outer, a gap ≥ 2 × ringM, unique names, 64 M posts per grid, cell lattice | `InputSetChecks.cs:91,109-150` | ⭐ the hard rules — the wizard runs the SAME checks live; ⚠ "inside" tests the bounds without the ring (fixed by CE-5519) |
| the importer's sparse path: buildings only in insets (the rest → built-up areas), roads / woods / water world-wide, fine navmesh in insets + ring, coarse outer bake | DESIGN_Sparse_Terrain_Build §12, §16, §20; `TerrainImporter.cs:127-131` | ⭐ reused as is |
| OSM pipeline: ONE `GeoBox` per call, one dense 1 m grid, 6 km refused | `OsmContract.cs:100-116`, `AreaFrame.cs:20,59-66`, `OsmTerrainPipeline.cs:36-37` | ✏ extended (§15.2) |
| `OsmPipelines.ForAreas` — one pipeline per area (netconvert is bound to its bounds) | `OsmPipelines.cs:28-33` | ⭐ one pipeline per inset |
| ⭐ PRIOR ART: `ArchipelagoSynth` runs the OSM pipeline per inset box, merges the features, writes ONE layout set from a composed ground | `Hrot.Terrain.Synth/ArchipelagoSynth.cs` `Compose` / `AddIsland` / `Layout` / `WriteFeatures` / `WriteRoads` | ✏ its composition moves into the OSM library (`OsmLayoutWriter`); the archipelago keeps only what it designs (placement, sea bed, WorldCover, sand) |
| the wizard: 4 steps, its own map, one box with 8 handles, a size chip, `OsmBudget` content bars | `Hrot.Presentation/TerrainOsm/OsmWizardModel.cs`, `OsmMapView.cs:154`, `OsmTerrainWizardWindow.cs`; `PreviewBuilder.cs:9-41` | ✏ the Area step grows (mockup) |
| ⛔ searched, none found: a memory / disk estimate anywhere in the wizard or pipeline; a limit on inset count or outer size; `MaxInsets` (designed in Sparse_Terrain_Build §15.1, not in code) | grep `estimate`, `MB`, `GB`, `MaxInsets` | NEW: `ImportEstimate` |

### 15.1 The picture — the Area step *(mockup, generated by `scripts/gen-terrain-osm-coarse-insets-mockup.py`)*

![Area step — a coarse area with insets](UX/terrain-osm-coarse-insets-visual.svg)

*Scope: the Area step only; Options / Preview / Import change only as §15.6 says and are not drawn. Context (frame, steps, search, zoom, footer) is the
approved §6 mockup's. What the picture shows that prose could not: amber and red are DIFFERENT kinds — amber is a recommendation the import still
allows, red is a layout the terrain could not hold.*

### 15.2 The classes

```mermaid
classDiagram
  class OsmArea {
    <<NEW record>>
    +GeoBox Outer
    +double OuterCellM
    +IReadOnlyList~OsmInsetBox~ Insets
    +bool IsDense
  }
  class OsmInsetBox {
    <<NEW record>>
    +string Name
    +GeoBox Box
  }
  class OsmAreaRules {
    <<NEW>>
    +Check(OsmArea, frame) List~AreaFinding~
  }
  class AreaFinding {
    <<NEW record>>
    +Severity Hard or Recommendation
    +string Who
    +string Text
  }
  class ImportEstimate {
    <<NEW>>
    +Of(OsmArea, counts?) EstimateRows
  }
  class IOsmTerrainPipeline {
    <<existing, extended>>
    +Measure(OsmArea)
    +PreviewAsync(OsmArea, opts)
    +WriteInputSetAsync(OsmArea, opts, folder)
  }
  class OsmLayoutWriter {
    <<NEW — from ArchipelagoSynth.Compose>>
    +Write(OsmArea, inset sets, outer data, folder)
  }
  class OsmTerrainPipeline {
    <<existing>>
    one GeoBox, one dense set
  }
  class InputSetChecks {
    <<existing>>
    +CheckLayout()
    +MaxPosts
  }
  class SetLayout {
    <<existing>>
  }
  class OsmBudget {
    <<existing>>
  }
  class OsmWizardModel {
    <<existing, extended>>
    +OsmArea Area
    +AreaTool Tool
    +Findings
    +Estimate
  }
  class ArchipelagoSynth {
    <<existing>>
  }
  OsmArea "1" *-- "0..*" OsmInsetBox
  OsmWizardModel --> OsmArea
  OsmWizardModel ..> OsmAreaRules : on every box change
  OsmWizardModel ..> ImportEstimate : on every box change
  OsmAreaRules ..> InputSetChecks : the same constants
  IOsmTerrainPipeline <|.. OsmTerrainPipeline
  OsmTerrainPipeline ..> OsmLayoutWriter : an area with insets
  OsmLayoutWriter ..> OsmTerrainPipeline : one run per inset
  OsmLayoutWriter --> SetLayout : writes
  ImportEstimate ..> OsmBudget : content counts
  ArchipelagoSynth ..> OsmLayoutWriter : the composition, once
```

*What it shows that prose could not: the hard rules have ONE home (`InputSetChecks`' constants) read by both the import and the wizard's live check, so the
wizard cannot allow a layout the import refuses; and the composition `ArchipelagoSynth` invented becomes the library's, used by both producers.*

### 15.3 The sequence — from boxes to a terrain

```mermaid
sequenceDiagram
  participant U as author
  participant W as OsmWizardModel
  participant R as OsmAreaRules
  participant E as ImportEstimate
  participant P as IOsmTerrainPipeline
  participant L as OsmLayoutWriter
  participant I as TerrainImporter
  U->>W: draw the coarse area, then insets
  W->>R: Check(area)
  R-->>W: findings (hard = red, recommendation = amber)
  W->>E: Of(area)
  E-->>W: disk, import time and memory, load memory and time
  U->>W: Next (no hard finding)
  W->>P: PreviewAsync(area)
  P->>P: outer: Overpass filtered (R-5083) + DEM at OuterCellM
  P->>P: each inset: the existing preview
  P-->>W: one preview, counts per inset, budget summed
  U->>W: Import
  W->>P: WriteInputSetAsync(area)
  P->>L: inset sets + outer data
  L->>L: heights: outer at OuterCellM, insets at 1 m + ring
  L->>L: features merged once, netconvert over the merged roads
  L-->>P: one layout set, InputSetChecks green
  W->>I: import (existing sparse path)
```

*What it shows: the coarse area is fetched ONCE, filtered; each inset reuses today's whole pipeline untouched; the merge is the one new step.*

### 15.4 The rules — hard (red, Next greys) vs recommendation (amber)

| rule | kind | value | where it already lives |
|---|---|---|---|
| an inset (with its ring) inside the coarse area | ⛔ hard | ring 100 m | `CheckLayout` (bounds only today ⇒ CE-5519 adds the ring) |
| two insets apart | ⛔ hard | ≥ 2 × ring = **200 m** | `CheckLayout:137-139` — *Merge* replaces both by their union box |
| an inset's grid | ⛔ hard | ≤ 64 M posts (≈ 8 × 8 km at 1 m with its ring) | `MaxPosts`, `InputSetChecks.cs:91` |
| the coarse grid | ⛔ hard | ≤ 64 M posts (≈ 160 km at 20 m) | the same |
| an inset's size | ⚠ amber | ≤ 6 × 6 km recommended | R-5082 (was Q-O3's refusal) |
| the coarse area | ⚠ amber | ≤ 40 × 40 km recommended | R-5082 |
| the content (buildings, openings, trees) | ⚠ amber (Heavy) / ⛔ Refused as today | `OsmBudget`, summed over the insets | `PreviewBuilder.cs:9-41` |
| load memory / load time | ⚠ amber | ≤ 4 GB per node, ≤ 30 s | R-5079 |
| no inset at all | — | ⭐ a DENSE set: the one box IS the terrain, all of it at 1 m — exactly today's path (`OsmArea.IsDense`); its size follows the inset rows above (≤ 6 × 6 km amber, ≤ 64 M posts hard) | ⭐ user `2026-12-28`: *"we should still support the case where there is no big terrain surrounding some inset, that the high resolution inset is the only terrain"* — every existing terrain and test unchanged |

### 15.5 The estimate — formulas, calibrated on terrains measured here *(first constants; CE-5518 fits them on three imported sizes)*

`A` = the insets' area with their rings (km²), `O` = the coarse area (km²), `c` = its cell (m), `B` = buildings in the insets (Preview's count; before
Preview, the Area step uses `OsmBudget`'s 1 000 per km² of town as "up to").

| row | formula | calibrated on |
|---|---|---|
| disk | `6·A + 8·O/c² + 0.025·B` MB (heights + fine navmesh + the outer's heights and steep store + buildings) **+ the road net `1·A + 0.35·O` MB** (CE-5518 part 2: the measured `.net.xml` is 3.5 MB for a 3.49 km² town; ⚠ the `O` coefficient is unmeasured for a large rural area) — ⛔ ~~`8·O/(c/20)²/100`~~ (ten times too large) | `arch-phawt` 236 MB for 35.5 km²; the three small imports below |
| import time (4 cores) | `16 s · A + 20 s · (outer posts, millions) + 0.05 s · B` — ⛔ ~~`+ 80 s` for any coarse area~~ (measured: a 3.49 km² outer costs ≈ 0.2 s, not 80 s; the flat constant estimated 95 s for a 20 s import) | `arch-phawt` 571 s; bigland's 4 M-post outer 80 s |
| import peak memory | `0.45 GB + 40 MB · A + 0.15 GB per 1 000 B` — ⛔ ~~`0.4 GB + 40 MB · A`~~ (30 % low on the small imports); ⛔ a `0.04 · O` term was tried and dropped (a 40 × 40 km outer would have read 65 GB) | archipelago 1.8 GB; dense 8 km 4.0 GB; the three small imports |
| load memory per node | `0.8 GB + 15 MB · A + 0.3 MB · B` | archipelago 1.7 GB |
| load time, warm | `3 s + 0.1 s · A + 3 s per 1 000 B` | archipelago 8.5 s; bigland 20 s |

⭐ As built (`ImportEstimate`, CE-5518): the mockup's numbers ARE these formulas' (state A ≈ 650 MB · 15 min · 2.8 GB · 2.5 GB · 17 s; B ≈ 890 MB · 25 min · 4.2 GB · 3.2 GB · 23 s — `ImportEstimateTests`). ⭐ **Calibrated `2026-12-28` (CE-5518 part 2)** on three imports of the PLAN §4 area measured by `scripts/osm-estimate-calibrate.py` (`Hrot.Terrain.Osm.Tests/Calibration/osm-import-measured.json`; rail `ImportEstimateCalibrationTests` — every case within ±30 %):

| case | measured disk · import · peak | estimate error |
|---|---|---|
| one box, 0.12 km², 94 buildings | 3.9 MB · 9.3 s · 0.43 GB | −18 % · −29 % · +9 % |
| two insets 0.5 km² + a 3.49 km² outer at 20 m, 139 buildings | 11.2 MB · 19.7 s · 0.60 GB | −26 % · −23 % · −18 % |
| dense 3.49 km², 1 726 buildings | 58.3 MB · 116 s · 0.80 GB | +16 % · +22 % · +6 % |

⚠ The load rows are NOT calibrated here (not measured on small terrains). ⚠ Stated as **≈** in the UI. The rows are an author's guide, not a gate (R-5079: an import is not gated; the load limits are the amber line).

### 15.6 The wizard, step by step

| step | change |
|---|---|
| ① Area | ⭐ ONE box alone = a 1 m terrain, as today (the panel's cell reads *"1 m — the whole area (no insets)"* and the coarse-cell combo stays hidden until an inset exists); the FIRST inset turns that box into the coarse area. Then the mockup: two map tools (*Area*, *Add inset*), the coarse area's cell combo (20 m recommended), the insets list (select, rename, delete; selecting syncs with the map), findings inline (red row / amber row), *Merge* on a too-close pair, the Estimate panel. A search result proposes the place's box as an INSET when a coarse area exists, else as today |
| ② Options | unchanged (the name, the toggles, storey defaults) — they apply to every inset |
| ③ Preview | the coarse area's roads / water / woods dimmed, each inset's full preview inside it; counts and the content bars per inset and summed |
| ④ Import | the stages once for the coarse area, then per inset, then *Merge* and *Import* |

### 15.7 The modules — who calls it

```mermaid
graph TD
  WIN["OsmTerrainWizardWindow (each frame)"] --> MODEL["OsmWizardModel"]
  MODEL -->|"box changed only, not per frame"| RULES["OsmAreaRules"]
  MODEL -->|"box changed only"| EST["ImportEstimate"]
  MODEL --> PIPE["IOsmTerrainPipeline (Online / ForAreas)"]
  CLI["hrot-terrain-osm --inset NAME:S,W,N,E (CE-5517)"] --> PIPE
  PIPE --> WRITER["OsmLayoutWriter"]
  SYN["ArchipelagoSynth"] --> WRITER
  WRITER --> CHECKS["InputSetChecks"]
  RULES --> CHECKS
  IMP["TerrainImporter (existing sparse path)"] --> CHECKS
```

*What it shows: the rules and the estimate run on a box CHANGE, never per frame (the hot-path rule); the CLI and the archipelago reach the same writer.*

### 15.8 The tracked items *(terrain's block)*

| id | what | gate |
|---|---|---|
| CE-5515 | `OsmArea` / `OsmInsetBox` / `OsmAreaRules` in the contract; `AreaFrame`'s 6 km becomes a recommendation; the pipeline takes an `OsmArea` (dense when no inset) | contract rails; every existing OSM test unchanged |
| CE-5516 | `OsmLayoutWriter`: the outer fetch (R-5083) + DEM at `OuterCellM`, per-inset runs, the merge, one layout set; `ArchipelagoSynth` moved onto it (its output byte-identical) | a fixture set with two insets passes `InputSetChecks` and imports; archipelago unchanged |
| CE-5517 | the wizard's Area step as the mockup (tools, list, findings, Merge, estimate) + Preview / Import per inset; the CLI's `--inset` | mockup fidelity rail (frame vs SVG); `OsmWizardModelTests` rows |
| CE-5518 | `ImportEstimate` + its calibration rail (three sizes imported, constants within ±30 %) | the rail |
| CE-5519 | `CheckLayout` tests an inset's ring, not only its bounds, inside the outer | a red-proved rail |

⭐ Scenarios (R-4277): `osm-two-insets-drive` — a vehicle drives from one inset to the other along an outer road (the plan whole, it arrives, never off a
road in a wood) on an offline OSM fixture (two villages 3 km apart); `osm-inset-gap-refused` is a rail, not a scenario (the wizard refuses).

**Rejected:** one dense 1 m grid for a large area — 6.4 GB of heights at 40 km · separate terrains per place — no shared world to drive between · free-form
inset shapes — the format, the checks and the sight trace assume rectangles · automatic insets from OSM town boundaries — a later convenience, not v1 ·
fetching everything on the coarse area — a 40 km city download is hundreds of MB and its buildings could only become built-up areas.

**Design docs checked:** DESIGN_Sparse_Terrain_Build (owns the format, checks, import and the measured costs — applies, reused as is) · DESIGN_Terrain_World
§9d (G11, the 6 × 6 km inset budget — the estimate's basis) · DESIGN_Archipelago_Showcase (the prior art — its composition moves here) · PLAN_Large_Terrain
§9 (said the OSM path needs no insets — superseded by this request) · DESIGN_Terrain_Zones_And_Assets §11 (an inset = full detail, outside coarse — consistent).

### 15.9 ✅ AS BUILT *(terrain, `2026-12-28`, PLAN_Build_OSM_Coarse_Insets steps 1–10)*

| §15 said | as built | why |
|---|---|---|
| a NEW `OsmLayoutWriter` (§15.2, §15.7) | ⛔ ~~a separate writer class~~ — `OsmTerrainPipeline.WriteInputSetAsync(OsmArea)` / `PreviewAsync(OsmArea)`: ONE analysis of the coarse box, the dense write path with a heights branch (`HeightBuilder.Write(rect, cell)`: the outer at its cell, each inset at 1 m over its box ⊕ ring, one frame) and `ManifestHead.Layout`; `IOsmTerrainPipeline` carries the `OsmArea` members (a dense area = today's call, byte for byte) | the dense path already did every other step (one fetch, one netconvert over the whole area, buildings, woods, water, the manifest, the checks) — a second class would have duplicated it (*shared and unified*) |
| R-5083: the coarse area FETCHES only roads, rails, water, coast, woods | ✅ **built (`CE-5520`, `2026-12-29`)**: `IOsmSource.FetchAsync` takes an `OsmQuery` — the coarse box with `Coarse` (highway, railway, landuse, natural, waterway, barrier, aeroway), each inset's box ⊕ ring ⊕ margin with `Full`, merged by OSM id (`OsmXmlMerge`) into the one file the analysis and netconvert read; a dense area is one `Full` fetch. Cache files are per kind and box. POIs are kept only inside the insets (with the buildings); the `Full` keys gained `amenity` / `shop` / `public_transport` (the live query never asked for what `PoiRules` reads). The budget counts inside the insets (`LayoutCounts`). ⛔ SUPERSEDED: v1 fetched the whole coarse box once | on the fixture: coarse box 6 957 B coarse vs 15 800 B full; the written set is byte-identical to v1's |
| the inset's rectangle | `OsmAreaRules.InFrame` — the outer rectangle of the inset's corners in the COARSE area's frame, whole metres (the 1 m posts on the outer's lattice) | one frame for every grid |
| `CheckLayout` "inside the outer" | + the ring (CE-5519) | §15.4 row 1 |
| `ArchipelagoSynth ..> OsmLayoutWriter : the composition, once` (§15.2, CE-5516 part 2) | ⛔ ~~moved onto the writer~~ — unchanged | measured: nothing is duplicated — the archipelago writes a DESIGNED ground across islands placed by translation (its own `Ground`), the pipeline one real place's DEM (`HeightBuilder`); the archipelago merges several islands' roads, the pipeline has one place |

| a search result becomes an INSET "when a coarse area exists" (§15.6) | ⭐ when the *Add inset* TOOL is active and an area exists; otherwise it sets the area's box (CE-5517 part 1, `OsmWizardModel.PickResult`) | the tool the author chose decides — predictable; an area with insets can still be re-pointed by searching with the Area tool |
| the wizard reads the map data from Overpass | + `HROT_OSM_FILE`: the editor's wizard reads it from an `.osm` file (`OsmPipelines.FromFile`); the DEM and netconvert stay live | offline authoring, and the cloud VM where Overpass is unreachable (the step-9 walk) |

| the CLI (§15.8) | `hrot-terrain-osm --inset NAME:S,W,N,E … [--coarse-cell 10\|20\|50]`; the rules print `ERROR` (exit 2) / `NOTE` before any download; one culture-invariant `estimate:` line after the preview (CE-5517 part 3, `cf3bbee3b2`) | the wizard's and the CLI's refusals are the same rules |
| inset names (not in §15) | ⭐ a hard rule: an inset's name must be a folder name — `TerrainName.IsValid`, in `OsmAreaRules` AND `InputSetChecks.CheckLayout` (`baaacc76a5`) | the name becomes a folder of the set; `a/b` or `..` would escape it |
| the estimate's constants (§15.5) | recalibrated on three measured small imports (CE-5518 part 2, `75cddc22ca`) — see §15.5 | the flat 80 s for a coarse area was 5× off on a small one |
| the walk (§15 acceptance) | ⭐ `scripts/walk-osm-coarse-insets.py WORKDIR` drives the REAL editor like a person (Xvfb, `/ui/input` clicks / drags / keys / text) and reads it back through the new read-only `GET /ui/osm-wizard` and `/ui/osm-wizard/screen` (`40012d6637`): two insets, a too-close red with Merge, preview, import (20 s → 8 MB, a 20 m outer + two 1 m insets + its road net), then ONE box → a dense 1 m set as today. **WALK PASSED** `2026-12-28` | the user's acceptance: *"test it using … the user clicking and operating the UI, the same that we are using for tutorials"* |
| the feature scenario | `osm-two-insets-drive` (on the walked set, committed as `assets/terrain-input/osm-two-insets`): a tank drives from the Štěchovice inset across the outer into the Hradištko inset — **PASS** | ⚠ its first start (the southern old town) was cut off on EVERY import of the place, dense too — CE-5521, not this feature |

**The Area step as built (CE-5517 part 2, `cd0d56df51`) vs the §15.1 mockup** — the frame follows the mockup (frame rails `Area_WithInsets_MatchesTheCoarseMockup`, `Area_WithProblems_ShowsAmberAndRed_ThePopup_AndGreysNext`, `TheClicks_DrawAnInset_Zoom_Merge_AndDelete`, `TheMapProjection_RoundTripsAPoint`, `ASteadyAreaStepFrame_AllocatesNothing` — 0 B a steady frame). Deviations: the window stays 600 high (the map 800 × 476, not × 500 — Options / Preview / Import unchanged) · the search field kept, right of the two tools (the mockup omits it) · the SELECTED box has 8 handles, the others 4 corners · the selected inset row is highlighted grey · a clean row shows no building count (none per inset before Preview) · no green gap line between clean insets (only the red too-close one) · before Preview the Content row reads "after Preview" · a line above the insets for the AREA's own problem · the list scrolls past 5 insets · the text is the wizard's existing font size (smaller than the mockup's 12 px; the other steps share it). ⭐ Found building it: the map's invisible button did not allow overlap, so the widgets drawn over the map could miss clicks — fixed (`SetNextItemAllowOverlap`, the click rail reds without it). For the walk: `OsmMapView.LastCanvas` / `ScreenOf` / `GeoOf` (the last drawn frame's projection).

Rails: `InputSetTests.ABrokenLayout_IsNamed(ring)` · `OsmAreaRulesTests` (4) · `ImportEstimateTests` (3) · `LayoutWriteTests` (3: one box alone = today's bytes; an inset ⇒ one layout set, buildings only inside; a hard problem refused before any download) · `OsmLayoutImportTests` (the set imports: one 1 m inset, a 20 m outer) — each red-proved.


## 16. ⭐ LIVING CITY — points of interest and garages from OSM *(terrain, `2026-12-28`; build-state: BUILT — R-4453, CE-13304)*

🔒 Basis: [PLAN_Living_City](designs/city-life/PLAN_Living_City.md) S1 item 1.11 and §6 D-5 / D-6 · [City Pattern of Life](designs/city-life/DESIGN_City_Pattern_Of_Life.md)
§4.1 (activity spots DERIVED at load from OSM — one vocabulary, SumoSharp's `PedPoiKind`) and PL-16 (an OSM `building=garage` is a garage with a Garage door,
not a solid prism) · [Urban Incident](designs/urban-incident/DESIGN_Urban_Incident_Response.md) IR-36 (an OSM hospital keeps its own shape; its role comes later).

**INVENTORY** (2026-12-28): `search_code "pois"` — 59 results, every hit in SumoSharp (`PedPoi`, `PedPoiReader`, `LiveCityScene`) or docs; ⛔ none in the HROT importer,
input set or terrain world. `grep amenity|shop|bus_stop|helipad` over `Hrot.Terrain.Osm` — one hit, `RoadRules.NotRoads` skipping a `highway=bus_stop` WAY.
`BuildingRules.SolidTypes` makes `garage` SOLID (`BuildingRules.cs:16`). `TerrainWorldParser` THROWS on an unknown feature kind (`TerrainWorldParser.cs:498`).
Prior art for a point list carried input set → world: the bridge piers (`InputSetLayout.Piers`, `GeoJsonWriter.WritePiers`, `InputSetReader.ReadPiers`, CE-5070).

```mermaid
classDiagram
  class PoiRules { <<NEW, Hrot.Terrain.Osm/Rules>> Apply(OsmModel, AreaBounds) List~PoiFeature~ }
  class BuildingRules { <<existing>> garage: SOLID today → enterable, a Garage door NEW }
  class PoiFeature { <<NEW, InputSet Model>> Kind · X · Y · Tag · Name? · Entrance? }
  class Opening { <<existing record>> Type · X · Y · Z · Heading · Storey · DoorKind? NEW · Width? NEW }
  class InputSetLayout { <<existing>> Pois = "pois/pois.geojson" NEW }
  class GeoJsonWriter { <<existing>> WritePois NEW }
  class InputSetReader { <<existing>> ReadPois NEW }
  class TerrainImporter { <<existing>> carries pois into world.geojson NEW }
  class BuildingTemplateGenerator { <<existing>> writes doorKind + width on a door NEW }
  class TerrainWorldParser { <<existing, FDP>> case "poi" NEW → TerrainWorld.Pois }
  class PedPoiKind { <<existing SumoSharp>> the kind names }
  PoiRules ..> PoiFeature
  PoiFeature ..> PedPoiKind : Kind is one of its names (+ Helipad)
  GeoJsonWriter ..> InputSetLayout
  InputSetReader ..> PoiFeature
  TerrainImporter ..> InputSetReader
  TerrainImporter ..> TerrainWorldParser : world.geojson
  BuildingRules ..> Opening : DoorKind Garage
  BuildingTemplateGenerator ..> Opening
```
*What the picture shows: POIs ride the SAME input-set → world path the piers took — no second loader; the garage needs no new type, only two optional fields
on the opening the chain already carries, and the expander's `doorKind` parse is backend's (D-5, PLAN §6.7).*

```mermaid
sequenceDiagram
  participant P as OsmTerrainPipeline
  participant R as PoiRules / BuildingRules
  participant S as input set (pois.geojson, buildings.geojson)
  participant I as TerrainImporter
  participant W as world.geojson
  participant L as TerrainWorldParser (load)
  P->>R: Apply(model, bounds)
  R-->>P: pois · a garage ≥ 4.8 m wall ⇒ Garage door, else a Single door + a note
  P->>S: WritePois · buildings with DoorKind / Width
  I->>S: ReadPois
  I->>W: a Point feature per POI, kind "poi", terrain-local
  L->>W: case "poi" ⇒ TerrainWorld.Pois
```

| the mapping (`Kind` ← OSM) | |
|---|---|
| `Venue` | `amenity=cafe / restaurant / bar / pub / fast_food / hospital / clinic / police / fire_station / pharmacy` · any `shop=*` |
| `DwellSpot` | `amenity=bench` |
| `TransitStop` | `highway=bus_stop` (node) · `public_transport=platform` |
| `ParkingLot` / `ParkingAccess` | `amenity=parking` / `amenity=parking_entrance` (cheap round-out) |
| `Helipad` | `aeroway=helipad` — ⚠ outside `PedPoiKind`; the City design's `SpotKind` extends it (§3 there) |
| point · entrance | a node's position, or a polygon's centroid; `Entrance` = an `entrance=*` node on that polygon's ring (or inside the building that holds a node POI), else none |
| `Tag` | the deciding `key=value`, so later stages can refine (`SpotKind`) without a re-import |

| the garage (D-6) | |
|---|---|
| `building=garage` (⛔ not `garages`, a row stays solid) | enterable, one storey, flat roof |
| its road-facing wall ≥ 4.8 m + 2 × 0.3 m jamb | one door, `DoorKind: Garage`, width **4.8**, head **2.4** |
| narrower | a `Single` door (drawn; no vehicle passes) and one `NoteKinds` line "garage narrower than a vehicle door" |

⛔ WHY not a separate `pois.json` beside the world: every consumer already loads `world.geojson` on every node (R-4452 "derived at load"); a second file is a
second loader. ⛔ WHY not `SpotKind` now: the vocabulary refinement is S2's (City §7), the `Tag` keeps the data for it.

### 16.1 ✅ AS BUILT *(terrain, `2026-12-28`, CE-13304)*

| §16 said | as built | why |
|---|---|---|
| `DoorKind: Garage`, width 4.8, head 2.4 | the constants are one place, `Hrot.Terrain.InputSet.GarageDoor` (kind, width, head, jamb) — read by the OSM rules and the importer; the template gets `"doorKind"` and `"headZ"` (≤ the storey height) | the importer does not reference the OSM library |
| its road-facing wall ≥ 5.4 m | the longest free stretch of ONE footprint edge of that wall | the importer places openings per footprint edge: a wall split by a collinear node would lose the door |
| door choice: reuse `PlaceDoors` | a garage ignores `entrance=*` nodes (a walker's way in is not the vehicle's) and gets no back door | one vehicle door |
| — | `garage` also: tagged levels / roof shape are overridden (one flat storey) | §16 row 1 |
| `TerrainWorld.Pois` | carried by the overlay merge and the obstacle bake's copy too (as the runway table); `TerrainPoi` in `Fdp.Toolkit.Terrain` | else a scenario overlay or a placed obstacle would drop them |
| entrance = an `entrance=*` node | on the ring = within 0.6 m (as the buildings' entrance rule); `highway=bus_stop` as a NODE only | the mapping table |

| ⭐ CE-13480: a bench carries `facing` (OSM `direction`, else the footway within 5 m) and `capacity` (`capacity` / `seats`) | `PoiFeature` gained both, optional, written and read along the same path | [City Pattern of Life §11.12](designs/city-life/DESIGN_City_Pattern_Of_Life.md) |

`pois.geojson` is written only when there is a point. Rails: `PoiRulesTests` (2) · `BuildingRulesTests` garages (3) · `ImporterTests` CE13304 (2) — each red-proved.

