<!--STATUS
state: LIVE
updated: 2026-12-17
current-answer: §2 (the diagrams), §3 (the earthworks), §7 (as built)
stale-below: nothing
build-state: BUILT
related-designs:
  - docs/designs/modern-front/PLAN_Modern_Front.md — §10 the dispatch (R-4407, CE-13019); the programme that uses this terrain (MF-2 onward, the M-series tutorials)
  - docs/RESEARCH_Modern_Battlefield.md — OWNS what a front looks like (§"Fortifications moved…": belts, ditch sizes, ditch-to-trench gap); §3 here takes its numbers
  - docs/DESIGN_Terrain_From_OSM.md — OWNS the OSM pipeline (hrot-terrain-osm) this terrain is imported with; §1 here records the day its Overpass source could not be used
  - docs/DESIGN_Terrain_Import_UTM.md — OWNS the import input set (§10) and the importer; §10.11 is the optional `ground` layer this design added (CE-12020)
  - docs/DESIGN_Ground_Patches_And_Road_Blockage.md — OWNS the earthworks' modes (ditch / at-ditch / foxhole / berm) and their carving; §9.18 carves a base terrain's own ground on load (R-11028)
  - docs/designs/modern-front/DESIGN_Fighting_Position.md — a trench bay is a fighting position by construction (FP-1): row (2) of the scenario
  - docs/designs/modern-front/DESIGN_Earthworks_V_Trench.md — OWNS the trench / foxhole shape (the V, the board floor, climb links, R-4410); this terrain's trenches and foxholes are its features (CE-12022)
  - docs/designs/IG/DRAFT_Unreal_Image_Generator.md — U-29: how a terrain becomes an Unreal level (hrot-ig-export all → the 1 m core + HROT's band)
-->
# DESIGN — the modern-front terrain `front-line` (CE-13019, R-4407)

🔒 User, `2026-12-17`: *"yes, 4x4 km, unreal-ig builds it"* · *"best of some real place can be mimicked. AI is not good at designing real terrains"*.

## 0. INVENTORY *(graph queries run `2026-12-17`; ⚠ `check_index_coverage` is not available through the CLI)*

| query | total | what it found |
|---|---|---|
| `search_graph name_pattern=".*(InputSet\|GroundFeature\|GroundShape\|Earthwork\|Fortif).*" label=Class` | 10 | `InputSetChecks`, `InputSetLayout`, `InputSetReader`, `GroundShape(s)` (Fdp.Toolkits), `GroundFeatureOps` / `GroundFeatureDetailsView` (the editor's drawn features — a scenario's, not a terrain's). ⛔ **no earthworks layer in the input set** |
| `search_graph name_pattern=".*(TerrainImporter\|TerrainFolderWriter\|OverpassSource\|FileOsmSource\|TerrainFolderWorld\|SourceImport\|TerrainSources).*" label=Class` | 14 | the pipeline as drawn in §2 — every box exists; only the `ground` pass-through is new |
| grep `DESIGN_Terrain_Import_UTM.md` §10–§10.10 for earthwork / ditch / trench | 0 | the input set never planned one; §10.8 / §10.9 added optional files the same way (water, scrub, woods) — the precedent followed |
| grep `TerrainImporter.cs` for `ground` | 0 | the importer wrote no `ground` feature — an authored trench in an input set had no way into the terrain |

## 1. The place — south of Robotyne, Zaporizhzhia oblast

**Decision:** the box 47.41202 N 35.79727 E … 47.44944 N 35.85243 E (4007 × 4006 m, UTM 36N), centred 1.75 km south and 0.75 km west of Robotyne.
It holds what the handoff asked for, as OSM maps it: Robotyne's edge (67 buildings), **19.6 km of windbreaks** (`natural=wood` strips), a ridge
(150 m) falling north to the village (135 m) and south to a stream valley (115 m), 12 km of streams with track crossings, 25.7 km of roads (the
Orikhiv–Tokmak road through the middle) — ⭐ **and 5 km of `barrier=ditch` lines that are the 2023 trench line itself**: a straight 3.2 km line along the
ridge windbreak and a zig-zag strongpoint where it crosses the road.

| rejected | the one fact |
|---|---|
| a box holding both Robotyne and Verbove | they are 12 km apart |
| boxes west / east of this one (scored by windbreak length) | equal windbreaks, but no mapped trench line and no village |
| fields west of Pokrovsk | not needed: this box has the tree rows the research describes |

📌 **Network, `2026-12-17`:** overpass-api.de answered 502 on every query, kumi.systems / private.coffee answered with a broken database, mail.ru timed out
on anything larger than one layer. ⇒ the box came from the **OSM API 0.6 `map` call** (one request, 753 KB) into `hrot-terrain-osm --osm-file` — the
pipeline's own offline path. Copernicus GLO-30 (AWS S3) was reachable.

## 2. The diagrams

```mermaid
classDiagram
    class OsmCli {
        +bbox
        +osmFile
        +out
    }
    class OsmTerrainPipeline {
        +WriteInputSetAsync()
    }
    class FileOsmSource
    class CopernicusDem
    class InputSetLayout {
        +string Ground  NEW
    }
    class InputSetReader {
        +ReadGround() List~GroundFeature~  NEW
    }
    class GroundFeature {
        <<NEW record>>
        +Points
        +bool Area
        +string Mode
        +double Value
        +double Width
        +string Label
        +int Order
    }
    class InputSetChecks {
        +string[] GroundModes  NEW
    }
    class TerrainImporter {
        +ImportAsync(set, name)
    }
    class TerrainFolderWriter {
        +WriteWorld(ground)  NEW param
    }
    class TerrainFolderWorld {
        +ReadWorld()  carves own ground R-11028
    }
    class GroundShapes {
        +OffCorridors()
        +Apply()
    }
    class FortifyScript {
        <<NEW script front-line-fortify.py>>
    }
    class NativeHeightsScript {
        <<NEW script input-set-native-heights.py>>
    }
    OsmCli --> OsmTerrainPipeline
    OsmTerrainPipeline --> FileOsmSource
    OsmTerrainPipeline --> CopernicusDem
    FortifyScript ..> InputSetLayout : writes the ground layer
    FortifyScript ..> NativeHeightsScript : rehash
    TerrainImporter --> InputSetReader
    InputSetReader --> GroundFeature
    InputSetChecks --> InputSetReader
    TerrainImporter --> TerrainFolderWriter
    TerrainFolderWorld --> GroundShapes
```
*What the picture shows that prose hid: every box but the NEW ones existed — the only engine change is ONE optional layer carried from the input set into the
world file; carving, navmesh, cover and the IG export all come from the world's existing `ground` features.*

```mermaid
sequenceDiagram
    participant A as author (once)
    participant O as hrot-terrain-osm
    participant F as front-line-fortify.py
    participant G as git (assets/terrain-input/front-line)
    participant C as TerrainCatalog (first use, CE-11037)
    participant I as TerrainImporter
    participant W as TerrainFolderWorld
    A->>O: --osm-file box.osm --bbox … (GLO-30 online)
    O-->>A: input set, heights at 1 m (64 MB)
    A->>A: input-set-native-heights.py → 30 m (73 KB)
    A->>F: --osm box.osm --input …
    F-->>A: ground/ground.geojson + manifest rehash
    A->>G: commit (1.2 MB)
    C->>I: a scenario names front-line, no terrain yet / manifest changed
    I->>I: heights → 1 m, buildings, roads, woods, ground (NEW) → world.geojson, navmesh
    W->>W: on every load: carve the base's own ground (R-11028)
```
*What it shows: the earthworks travel with the committed input — no machine can have the terrain without them, because the only way to the terrain is the
import of that input.*

```mermaid
graph TD
    E[the editor / ClusterRunner] -->|scenario names front-line| C[TerrainCatalog.Resolve]
    C -->|miss or stale| S[SourceImport → TerrainImporter]
    S -->|terrain folder| C
    C --> R[TerrainResidency.Prepare → TerrainFolderWorld.ReadWorld]
    R -->|carved height grid, GroundShapes| N[navmesh · cover · FightingPosition · soil]
    X[hrot-ig-export all] --> R
    X --> U[terrain-to-unreal --ground · look.py → front_line_look]
```
*Who calls it: everything that loads a terrain passes `TerrainFolderWorld.ReadWorld`, so the carve is reached by the editor, the cluster nodes and the IG
export alike — no host can see a terrain without its trenches.*

## 3. The earthworks (`scripts/front-line-fortify.py`) — authored along the real lines

The defence faces **north**, toward Robotyne (the 2023 first line south of the village). Numbers from the research (§"Fortifications moved…").

| feature | where | mode · size | why |
|---|---|---|---|
| **trench 1** | the mapped ridge line (OSM 1208601162 + 1263849772), joined across the road and carried east along the windbreak: 3574 m | `ditch`, 1.5 m deep, zig-zag 30 m legs ± 4 m | research: 2023-style zig-zag trenches along the windbreaks |
| **foxholes** | every 60 m along trench 1, 7 m in front: 60 | `foxhole` (2 m × 1.5 m × 1 m) | fighting positions ahead of the line |
| **strongpoint** | every other mapped `barrier=ditch` in the box (≥ 20 m): 17 lines, as mapped | `ditch`, 1.5 m | the real geometry where the line crosses the road |
| **anti-tank ditch** | trench 1 offset 450 m north, smoothed: one line across the fields | `at-ditch` (4 m × 2 m, a vehicle obstacle) | 300–500 m of open ground in front of the line |
| **spoil berm** | 10 m behind the ditch (south, the defender's side) | `berm` (3 m × 1.5 m) | ditch → berm |
| **trench 2** | the diagonal windbreak ~1 km behind (OSM maps a short ditch there too), 8 m on its north side: 927 m | `ditch`, 1.2 m (older), zig-zag | ditch-to-trench gap ~1 km; a second line behind |
| dugout / netted-road sites (MF-1c, not built) | dugout: the strongpoint, input (150, 40); netted road: the track from the strongpoint south to trench 2 | — | marked here only; no asset exists yet |

⚠ Where a ditch meets a road it stops (`GroundShapes.OffCorridors`, the existing rule) — the main road and one track cross trench 1 and the anti-tank ditch
through gaps. Real belts leave such gaps blocked or mined; HROT has no road block of that kind yet.

## 4. Storage — the input is committed, the terrain is imported on first use

| | why |
|---|---|
| `assets/terrain-input/front-line/` committed (1.2 MB): heights at the DEM's native **30 m** (`input-set-native-heights.py`, 135 × 135 posts), everything else as written | the 1 m heights are 64 MB; GLO-30 carries nothing finer. Precedent: Štěchovice (`59c97eccc`, then by hand) |
| the terrain folder is NOT committed (`assets/terrain/*` is ignored) | CE-11037: a terrain missing or older than its input's manifest is imported on first use, once per machine (CE-11039) |
| `SOURCES.md` + the manifest's `source` | ODbL and the Copernicus attribution travel with the input set |

## 5. The feature scenario — `scenarios/demos/modern-front/front-line-terrain` (R-4402, written before the run)

Generated by `scripts/gen-front-line-terrain-scenario.py` from the committed input (positions follow the earthworks). Rows:

| # | row | cue |
|---|---|---|
| ① | the terrain loads; Infantry Squad 1 (ordered to defend trench 1) is 9 men alive at 5 s | `field Health.Current > 0 atLeast:9` |
| ② | Blue Trench, placed in a bay of trench 1, is in a fighting position | `field FightingPositionOccupant.Depth > 0.5` |
| ③ | Blue Runner, ordered along trench 2 end to end, gets > 600 m along and is never 15 m behind it in the open (4 points) | `far`, `never near` |
| ④ | Tank Across Ditch, sent from 100 m north of the anti-tank ditch to 100 m south of it, moves and never stands on the ditch floor (3 points) | `far`, `never near` |
| ⑤ | crouched in a N–S windbreak, Blue Treeline is never seen by Red Watcher 300 m away; Blue Open, crouched in the field at 300 m, is | `never exposed`, `exposed` |
| ⑥ | the load time — reported in §7, not a row (VG-1) | — |

## 6. Unreal

The same path as every look level (U-29): `hrot-ig-export all front-line` → `scripts/terrain-to-unreal.py --ground --look --panels` → `look.py` → the
level `front_line_look` in HrotUnreal (the 1 m core + HROT's band). §7 records the build.

## 7. ✅ As built `2026-12-17` (unreal-ig)

| piece | as built |
|---|---|
| CE-12020 the input set's `ground` layer | `InputSetLayout.Ground`, `GroundFeature`, `InputSetReader.ReadGround`, `InputSetChecks` (mode ∈ the world parser's vocabulary), `TerrainImporter` → `TerrainFolderWriter.WriteWorld(…, ground)` as `kind: ground` features, terrain-local; `ImportReport.GroundFeatures`. Rails `ImporterTests.CE12020_*` (2): a trench line and a raised area imported, then carved through the real load path (`TerrainFolderWorld.ReadWorld`); an unknown mode is a format problem. ⭐ **A preset line with no `value` gets its PRESET's depth** — found by the first export: the world parser reads a missing `value` as 0 (`TerrainWorldParser.cs:337`; a scenario's feature resolves the preset before it writes, `FeatureKinds.cs:63-64`), so the anti-tank ditch and the berm came out 0 m deep while the trenches (which state 1.5) were carved; the writer now resolves it the same way, and an area mode (`level` / `raise` / `lower`) with no value is a format problem (rail `CE12020_AnAreaEarthworkWithNoValue_IsAFormatProblem`) |
| the input set | 13 files, 1.2 MB; 81 earthworks (19 ditches, 60 foxholes, 1 anti-tank ditch, 1 berm) |
| measurements | import ~390 s on this Windows host (navmesh ~370 s: 55 770 tiles, 19.5 MB; the folder 89 MB) · the IG export 2 min 51 s (core 4008 × 4007 at 1 m, 64 MB; band 303 × 303 at 40 m) · ⑥ **the scenario's load 15.8 s** (world boundary → baseline settling; longest silence 1.0 s, in the navmesh) |
| CE-12021 the carve | the first two scenario runs never started — the node was ejected (heartbeat) 6 s into the load; with the earthworks removed it loaded. `GroundShapes.Apply` tested every shape and house at every post of a 16 M-post box with no progress report; now bucket-culled (Ground Patches §9.19) ⇒ the 15.8 s above |
| the rows, `2026-12-17` (`scripts/scenario-regression.sh front-line-terrain`, editor, Windows) | ✅ ① 9 men at 0 s · ✅ ② `Depth > 0.5` at 0.25 s · ✅ ③ 600 m along trench 2 at 321 s, never at the four open points · ✅ ④ the tank moves and is never on the ditch floor (at its own crossing and ± 20 m) · ✅ ⑤ the man in the open is seen at 3.25 s · ⛔ **⑤ the man 16 m inside the windbreak is seen at 3.75 s** — see below. ⭐ **Re-run after the fix (`artifacts/scenario-regression/front-line-4`): every row PASSES, ⑤ both halves** (load silence 1.0 s) |
| ⛔ finding — row ⑤ | HROT hides a man in woods by DEPTH: `TerrainWoods` (115 trees / ha) is calibrated so *"a man 20 m inside is seen, 100 m inside is not"*; the sight line here crosses 16.6 m of wood ⇒ transmittance ≈ 0.8 > 0.5. OSM gives no density, so the windbreaks got the forest default 115 / ha; a planted shelterbelt is ~1000 / ha (3 × 3 m) ⇒ ≈ 0.14, hidden (and at its edge still seen). ⭐ Lean: give narrow woods (windbreaks) a shelterbelt density in the input set — ⚠ NOT done: density also sets how many trees the 3-D map draws (`TerrainWorldMesh.Trees.cs:73`) and the windbreaks are most of the 99 ha ⇒ measure that first; the row stays red until then |
| ✅ row ⑤ fixed — windbreak density (user `2026-12-17`: yes) | `scripts/front-line-fortify.py` `windbreaks()`: every wood with mean width (2 × area / perimeter) under 40 m gets `density: 1000` in `vegetation/woods.geojson` — 28 of 33 woods, 51.9 ha; the 5 broad woods (47.1 ha) keep 115. ⇒ HROT's sight check hides Blue Treeline, Blue Open is still seen. 📐 Cost: drawn wood trees (`TerrainWorldMesh.Trees.cs:73`, density × cell area) go from ≈ 11 400 to ≈ 57 300 over the terrain (×5), counted from the polygons — ⚠ frame time NOT measured. Unreal's scatter (`terrain-to-unreal.py`, one tree per `tree_spacing`² of forest) does not read density, so the Unreal level is unchanged |
| ⭐ trenches are V trenches — CE-12022 (`2026-12-18`, user: "ok go") | the importer writes the input set's trench / foxhole lines as declared features (`hrot.features`), so they load as backend's V (4 m, ~2 m across the top) with a 1 m board floor 1.5 m down, fighting positions every 2.5 m and climb links ([DESIGN_Earthworks_V_Trench.md](DESIGN_Earthworks_V_Trench.md), R-4410) — instead of the ~6.5 m soft dip. `scripts/front-line-fortify.py` writes them with no depth (the V's own). Scenario re-based: Blue Trench stands on a BAY (a zig-zag corner is up to ~1.25 m from one, outside `OccupantRadius` 0.8), the runner starts and ends on the boards. Re-run `front-line-6`: ✅ ① ② ④ ⑤ · ⛔ **③ the runner** — he drops UNDER the boards ~185 m in, crawls, freezes ~2 min at the next corner: a backend V-trench defect, reported ([NOTE_UnrealIg_To_Backend_V_Trench_Walker_Drops_Under_Boards.md](../../blueprints/batches/NOTE_UnrealIg_To_Backend_V_Trench_Walker_Drops_Under_Boards.md)); the row stays as is. ✅ Unreal rebuilt from this import (IG export from this tree — HROT-live's predates the V): the V reads as a narrow slit. ⭐ **The stills found a layout defect of mine:** trench 1 followed the mapped OSM ditch, which runs ON the field track beside the windbreak, and a V is cut away along a road corridor — **42 % (1509 of 3613 m) was gone**. ⇒ `TRENCH1_SHIFT` = 8 m NORTH (toward the enemy, along the windbreak's forward edge; foxholes stay 7 m ahead): 14 m left on roads (the crossings). Measured options: 8 m south also clears it (7 m) but puts the track and the trees in front of the line. Re-run `front-line-7`: the same verdict (③ only, backend) |
| ✅ every row passes — `front-line-8` (`2026-12-18`) | after backend's CE-13056 (boards in 2 m pieces that follow the ground; the navmesh stamps the board band): ③ the runner gets 600 m along trench 2 at 338.75 s. Unreal: the board floor drawn (CE-13041, DRAFT_Unreal_Image_Generator U-30) |

| row fixes before the run | ④'s floor points were the ditch's nearest points to (x, 0), 12–52 m off the tank's line (it passed with NO ditch) ⇒ now the crossings of x = cx, cx ± 20 |
| Unreal (U-29 path) | `hrot-ig-export all` (HROT-live `d922895dc1`) → `terrain-to-unreal.py --look --panels --ground` → `look.py`: the level **`front_line_look`** in HrotUnreal, 7 min 10 s end to end (1219 wall panels, 114 road tiles, core 4008 × 4007 at 1 m grown to the 4081 collar, band 303 × 303 at 40 m). ⚠ In an offline still the earthworks show by SHADING only — the dug-soil colour is HROT's runtime ground change (`HrotGroundChange`, U-28), not baked into a look level; trench 1 lies beside the OSM field track along the windbreak (the track's corridor stops the ditch, `GroundShapes.OffCorridors`) |
| ⚠ finding — the trench's shape | the carved trench reads as a soft ~6 m wide dip, not a slot: CE-13002 gives every ditch 45° banks (1.5 × depth each side) so a man scrambles out and a vehicle cannot; a real fire trench is ~0.8–1 m wide with near-vertical revetted walls. Not changed here (owning design: Terrain Height §10 / Ground Patches) |
