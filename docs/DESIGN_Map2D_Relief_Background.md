<!--STATUS
state: LIVE
build-state: BUILT — all four slices built 2026-12-07; ⭐ §12 a SPARSE terrain's relief (CE-5103, 2026-12-24) (S-1 relief + contours + switches §10a · S-2 real-width roads §10b · S-3 contour labels §10c · S-4 the plan's restyle + the whole-feature check §10d). ⏳ open: a destroyed house's rubble colour reads weakly on the sand (§8, a damage-look question); the GPU numbers (all frame costs here are Xvfb/llvmpipe)
updated: 2026-12-24
current-answer: §3 the classes, §4 the sequences, §5 the module diagram, §6 the decisions (RB-1…RB-12), §8 the mockup, §9 the open measurements
stale-below: none
related-designs:
  - docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §13 — owns the SPARSE terrain (insets + outer) and assigns its 2-D relief to ui; §12 here is that relief
  - docs/DESIGN_Terrain_From_OSM.md §8 — owns the BACKGROUND OPTIONS (M1 / M2 / M4); the user approved M2 (a background rendered by HROT). This design is HOW: live from the loaded terrain, not a JPEG stored at import (RB-2)
  - docs/DESIGN_Terrain_Height.md TH-H — deferred "a 2-D hillshade or contour layer"; this is that layer. Owns the height grid itself (TerrainHeightGrid, the large store §9)
  - docs/DESIGN_Terrain_World.md §10 — owns TerrainLayer2D / TerrainPlan2D (the retained 2-D terrain layer and its cache); RB-6 restyles its colours, nothing else in it changes
  - docs/DESIGN_Map_3D_Mode.md — owns the SUMO road scene (TrafficRoadScene meshes) the 3-D map draws; RB-7 draws the same meshes flat in 2-D
  - docs/DESIGN_Map_Rendering_And_Interaction.md — the map's render frame (reference of the as-is); the new layers sit in its layer order
-->
# DESIGN — the 2-D map's relief background (shading, contours, real-width roads)

🔒 **User, `2026-12-07`** (from the unreal-ig prototype, [NOTE](blueprints/batches/NOTE_UnrealIg_To_Ui_Map2D_Relief_Background.md)): *"The 2D maps you are
showing … look amazing. I would like to have those in the HROT 2D map … For different zooms without rendering always the full size and so on, similar
optimizations. … how the houses are rendered, the forest areas, the water, the roads, this is good. What is missing is the intersections of the roads."* ·
then, on this design's leans: *"for any terrain from the vector data."* · *"yes to both"* (real-width roads from the 3-D geometry; restyle to the sample's
colours) · and asked for the contour lines (§6 RB-4, RB-5).

## 1. INVENTORY *(`2026-12-07`)*

| query | result |
|---|---|
| `search_graph name_pattern ".*(Tile\|Pyramid\|Hillshade\|Contour\|Relief\|Basemap\|Background).*" label Class` | total 44, `has_more:false`. ⛔ **no hillshade, contour or relief class**. Reusable: `OsmTileTextures` + the shared LRU `ImageCache<TKey>` (`NodeEditor.UI/Picker/ImageCache.cs`), `TerrainHeightTiles` (the height store) |
| `search_graph ".*Road.*(Layer\|2D\|Plan\|Draw).*"` + `(RoadNetwork\|RoadGraph\|...)` | `TrafficRoadGizmo` (2-D: roads as SYMBOL centrelines, constant pixel width), `TrafficRoadScene` / `TrafficRoadMesh` (3-D: asphalt, junction, marking, crosswalk triangle lists in terrain-local metres), `RoadNetworkGizmo` |
| grep `LoadShaderFromMemory` | shaders exist in 3-D only: `LitShader`, `CardOcclusion`, `SensorPostProcess` (all `#version 330`); they compile in the 2-D frame rails' windows (`MinefieldFrameRail` calls `LitShader.Reset()`) |
| grep `ShowSatelliteLayer` | a stored map setting (`MapViewConfig.cs:12`, default true) **that nothing draws** — imagery (M3) was dropped. ⛔ Not removed here (CLAUDE.md "no rush removals"); RB-11 |
| terrains with heights | 5 of 13 (`air-range`, `basic-desert`, `city-battle`, `highway-rest`, Štěchovice at 30 m, 137 × 145 posts); 8 flat |

⚠ Coverage could not be checked (`check_index_coverage` is not in the CLI).

## 2. The idea in one picture

```mermaid
graph TD
  TW[TerrainWorld as LOADED<br/>Height grid, Surfaces, Buildings] --> RS[ReliefSource<br/>pack heights once per grid]
  RS --> TEX[(height texture<br/>~80 KB for Štěchovice)]
  TEX --> SH[relief shader<br/>per pixel: bicubic z, shade, contours]
  RS --> LBL[contour label anchors<br/>CPU, same bicubic twin]
  NET[SUMO net as LOADED<br/>TrafficRoadScene meshes] --> RF[RoadFill2D<br/>flat asphalt + junctions]
  TW --> PLAN[TerrainPlan2D — unchanged<br/>woods, water, buildings, damage]
  SH --> SCREEN[2-D map frame]
  LBL --> SCREEN
  RF --> SCREEN
  PLAN --> SCREEN
```

*What the picture shows that prose hid: nothing is baked into an image. Each source the map already holds is drawn live by the cheapest means for its
kind. Low-frequency relief goes through the GPU per pixel from a tiny texture. Fine vector detail stays vector, already culled per view. So no zoom
level ever renders "the full size".*

## 3. Classes

```mermaid
classDiagram
  direction LR
  class TerrainHeightGrid { <<EXISTS>> Origin · CellSize · Cols · Rows · MinZ · MaxZ · Sample() }
  class TerrainWorld { <<EXISTS>> Height : TerrainHeightGrid? · Rect }
  class ReliefSource { <<NEW, pure>> From(TerrainHeightGrid?) · Heights : float[] (R32) · Cols · Rows · Decimation · IsFlat · Labels(tier) }
  class ReliefBicubic { <<NEW, pure>> Z(grid, x, y) · Gradient() — the CPU twin of the shader's sampler }
  class ContourLabels { <<NEW, pure>> Trace(ReliefSource, interval) : ContourLabel[] — position, angle, text }
  class ReliefLayer2D { <<NEW>> ISceneLayer · height texture · shader · Draw(ctx) — the quad, then the labels }
  class ReliefStyle { <<NEW>> base sand · light dir · contour colour · interval tiers }
  class TerrainLayer2D { <<EXISTS>> the vector plan + its cache · restyled colours only }
  class TerrainPlan2D { <<EXISTS>> Emit — ForestFill, ScrubFill, WaterFill, building fills }
  class TrafficRoadScene { <<EXISTS>> Meshes : TrafficRoadMesh[] (Asphalt, Junction, LaneMarking, Crosswalk) }
  class RoadMeshBuild { <<NEW, shared>> FlatVertices(meshes, kinds) — split out of TrafficLayer3D.BuildVertexData }
  class RoadFill2D { <<NEW>> ISceneLayer · casing edges + fills · from zoom RoadFillMinZoom }
  class TrafficRoadGizmo { <<EXISTS>> the symbol — drawn only BELOW RoadFillMinZoom }
  class TrafficLayer3D { <<EXISTS>> calls RoadMeshBuild (one implementation) }
  TerrainWorld --> TerrainHeightGrid
  ReliefSource ..> TerrainHeightGrid : reads once per grid instance
  ReliefSource ..> ReliefBicubic
  ContourLabels ..> ReliefBicubic
  ReliefLayer2D --> ReliefSource
  ReliefLayer2D --> ReliefStyle
  ReliefLayer2D --> ContourLabels
  TerrainLayer2D ..> TerrainPlan2D
  RoadFill2D ..> RoadMeshBuild
  TrafficLayer3D ..> RoadMeshBuild
  RoadMeshBuild ..> TrafficRoadScene
```

*What the picture shows that prose hid: three new layers sit around two that exist and stay. `TerrainLayer2D` changes only colours. The one shared
road-geometry builder is split out of the 3-D layer, so the 2-D and 3-D roads cannot drift. The CPU sampler exists only because labels must sit on the
GPU's lines (RB-5).*

## 4. Sequences

```mermaid
sequenceDiagram
  participant Map as 2-D map frame
  participant R as ReliefLayer2D
  participant S as ReliefSource
  participant GPU
  participant RF as RoadFill2D
  participant T as TerrainLayer2D
  Note over R,S: once per TerrainHeightGrid INSTANCE (load, or a ground edit's Patched grid)
  R->>S: From(world.Height)
  S-->>R: R32 heights + Cols/Rows (or IsFlat)
  R->>GPU: upload texture (one call)
  R->>S: Labels(tier) for the 3 tiers
  Note over Map,T: every frame — 0 B
  Map->>R: Draw(ctx)
  R->>GPU: SetShaderValue(view transform, zoom tier) · one full-screen quad
  R->>R: draw the culled contour labels of the current tier
  Map->>RF: Draw(ctx) — only zoom ≥ RoadFillMinZoom
  RF->>GPU: casing edges, then fills (uploaded once per net)
  Map->>T: Draw(ctx) — its cached vector plan, unchanged
```

*What the picture shows that prose hid: the per-frame cost is a fixed handful of GPU calls, whatever the zoom or the terrain size. Work happens only
when the grid instance changes, which is also how a ground-shaping edit (`TerrainHeightGrid.Patched`) refreshes the relief.*

## 5. Modules — who registers each layer, who calls it each frame

```mermaid
graph TD
  PACK[MapInteractionPack :558<br/>every map host] -->|registers, order 1| R[ReliefLayer2D]
  PACK -->|order 2| RF[RoadFill2D]
  PACK -->|order 3 — exists| T[TerrainLayer2D]
  PACK -->|exists| G[TrafficRoadGizmo<br/>global gizmo seam]
  FRAME[the 2-D map's render frame<br/>window AND film pass] -->|each frame| R
  FRAME -->|each frame| RF
  FRAME -->|each frame| T
  FRAME -->|each frame, gated by zoom| G
  M3[3-D map] -.->|never — FlatOnly| R
  M3 -.->|never| RF
  style M3 stroke-dasharray: 5 5
```

*What the picture shows that prose hid: the new layers must be registered exactly where `TerrainLayer2D` is, so every host that draws the 2-D terrain
also draws its relief. That's the editor, the player, the station and a film pass. A layer registered elsewhere would be missing on some host. The
dashed edges are deliberate: the 3-D map draws its own ground and roads.* (Registration site measured: §9 row 3.)

## 6. Decisions

| # | decision | why — what it rules out |
|---|---|---|
| **RB-1** | ⭐⭐ **the relief is drawn LIVE on the GPU**: a full-screen quad, one fragment shader, the height grid as one texture | the relief's detail is bounded by the grid (30 m at Štěchovice). A baked pixel at 0.5 m/px holds only interpolation, which the GPU computes exactly per pixel. ⛔ rejected: a zoom **pyramid** of tiles (thousands of tiles of data that does not exist; an LRU, a worker and an upload budget for nothing); ⛔ one baked image (squares or blur up close, the prototype's defect) |
| **RB-2** | ⭐⭐ **every terrain, from what is LOADED** — `TerrainWorld.Height` (a grid, or none ⇒ flat), the plan's surfaces, the loaded SUMO net | 🔒 user: *"for any terrain from the vector data."* ⛔ rejected: M2's *"JPEG stored with the terrain at import"* — only input-set terrains would get one, and it is a second copy to keep in sync (a ground edit would leave it stale) |
| **RB-3** | ⭐ **the texture: R32 float heights (`PixelFormat.UncompressedR32`), one per grid instance**; larger than 2048 posts a side ⇒ box-decimated to fit | measured (§9 row 1): R32 uploads and samples straight from `.r`; a packed RGBA8 also worked but made `fwidth` coarse (ragged contours). Štěchovice: 137 × 145 × 4 B ≈ 80 KB; the cap is 16 MB |
| **RB-4** | ⭐ **contours IN THE SHADER**: `fract(z / interval)` against `fwidth` for a ~1 px line at any zoom; every 5th an INDEX contour (thicker); brown; intervals by zoom 50 / 20 / 10 m (index 250 / 100 / 50 m); **never finer than 10 m** | the lines are exactly on the shading (same z), crisp at every zoom, free. A 5 m contour on a 30 m grid would draw the smoothing, not the ground. ⛔ rejected: vector contours traced at load (tens of thousands of strokes for the plan cache to redraw on every pan, and they can sit off the shading) |
| **RB-5** | ⭐ **elevation labels on INDEX contours only**, from a CPU trace (`ContourLabels`, marching squares on `ReliefBicubic`) at load: a few anchors per line, rotated along it, culled per view, shown from `LabelMinZoom` | a shader cannot place text. ⚠ the bicubic exists twice (GLSL and C#) — necessary, two processors. A rail renders the frame and checks the GPU's line passes under each label anchor |
| **RB-6** | ⭐ **woods, scrub, water, open strips, buildings, walls, ditches, craters stay `TerrainPlan2D`'s live vector plan** — only their COLOURS move to the sample's (🔒 *"yes"*) | they are already drawn for every terrain, with damage. ⛔ rejected: baking them (a second implementation, wrong after a house is destroyed — CLAUDE.md "shared and unified") |
| **RB-7** | ⭐ **roads at REAL WIDTH from the 3-D road meshes**: Asphalt + Junction triangles drawn flat, **each kind ONE uploaded GPU mesh, one draw call** (~140 000 triangles at Štěchovice, §9 row 2); a 1 px dark casing from their boundary edges drawn FIRST, fills on top (so the asphalt–junction seams vanish and the intersections join); LaneMarking + Crosswalk from a closer zoom | 🔒 user: *"yes"* — and the intersections the user missed come with the junction fills. The geometry builder is SPLIT OUT of `TrafficLayer3D` and called by both (RoadMeshBuild): one implementation |
| **RB-8** | ⭐ **`RoadFillMinZoom` = 0.4 px/m (2.5 m/px): a 6 m carriageway is 2.4 px** *(user-approved mockup decides, `2026-12-07`: it draws the MIDDLE panel at 2.4 m/px; the first value, 0.5 px/m / 3 px, would have kept that panel on the symbol — ⛔ SUPERSEDED)*; below it the existing symbol (`TrafficRoadGizmo`) draws, above it the symbol's centrelines stop (its signal dots and cars stay) | one road look at a time, and the far view stays the light symbol (§12.4's budget unchanged) |
| **RB-9** | ⭐ **draw order**: relief (base tint + shading + contours) → road fills → the terrain plan (woods, water, buildings) → contour labels with the plan's labels → everything else as today | buildings and woods sit on the ground; roads under woods (a lane through a forest shows as a gap in the green) — the mockup confirms |
| **RB-10** | ⭐ **a flat terrain** draws the base tint over its rectangle only: no shading, no contours. **Outside the terrain rectangle**: no relief (the outside ground stays as today) | a flat terrain then looks like the same map family; the beyond-ground hills (CE-4122) are a 3-D horizon device, not map data |
| **RB-11** | ⭐ **two layer switches**: *Relief* and *Contours* (new trace-layer ids, next free after `TrainingAim = 34`), both on by default. `ShowSatelliteLayer` is left as it is and FILED, not reused | ⛔ reusing a dead setting under a new meaning would silently flip every saved config's value |
| **RB-12** | ⭐ **hot path**: the frame sets cached uniform locations and draws one quad + the culled labels; **0 B per steady frame**, proved in the rail | CLAUDE.md HOT PATH. All allocation is per grid instance (load / edit) |

## 7. What it costs

| | |
|---|---|
| GPU per frame | one full-screen quad. Bicubic with its analytic gradient is 16 texel reads per pixel ≈ 33 M reads at 1920 × 1080: trivial for a GPU, measured in the rail under Xvfb's software renderer |
| memory | Štěchovice ≈ 80 KB texture + label anchors (a few hundred); the largest allowed grid 2048² × 4 B = 16 MB |
| at load / on a ground edit | pack + one upload + three label traces: milliseconds for Štěchovice (measured in the rail) |
| roads | uploaded once per net, as the 3-D map already does; drawn only from `RoadFillMinZoom` |

## 8. Mockup *(R-4143 — before building; R-4146 — the build is checked against it)*

✅ **[`designs/map/mockups/map2d-relief.svg`](designs/map/mockups/map2d-relief.svg)** (`2026-12-07`, generated by `scripts/gen-map2d-relief-mockup.py` from the
Štěchovice input set; 366 KB, of which 34 KB is the three panels' smooth relief raster and the rest is vector). Four panels: **FAR** (whole terrain,
6 m/px, 50 m contours, the road symbol), **MIDDLE** (the town, 1.5 × 1 km, 2.4 m/px, 20 m contours with labels on the 100 m index, real-width roads with
joined junctions), **CLOSE** (one block, 400 × 300 m, 0.6 m/px, 10 m contours, lane markings, one destroyed house) and **the layer list**: *Relief* and
*Contours* as new rows directly under *Terrain (2-D)* in `MapLayerGroup` (`LayerControlGizmo.cs:279-312`, rows built by reflection). Scope: the
map's ground and that list only; entities, cards, toolbar and panels are context, *unchanged* (R-4151).

| what the mockup fixed that the design left open | value |
|---|---|
| the shading | light from the north-west on the bicubic slope: `shade = clamp(0.74 + 1.25 · lit, 0.34, 1)` × the base sand |
| contour strength | brown at opacity 0.55 (index 0.8, 1.6× width). The design's α110 / α170 was too faint to read |
| lane markings | ⚠ the white dashes were DRAWN FROM THE LANES by the mockup generator: **Štěchovice's net carries no paint** (0 `LaneMarking` triangles; its only crossings are rail crossings). The paint path (`LaneMarking` + `Crosswalk` meshes, from 1 px/m) is proved on a hand-made crossroads only; a net that has markings draws them |
| crosswalks | ⚠ none at Štěchovice: the net's only crossings are rail crossings |
| the layer switches | *Relief* = base tint + shading; *Contours* = lines + labels (Contours off leaves the shading) |

⚠ **Open style point:** a destroyed house in `TerrainPlan2D.RubbleFill` (grey) reads weakly on the sand. Left as today's colour; changing it is a
damage-look question, not part of this design.

## 9. Open measurements — ⛔ assumed until measured, each settles before building

| # | claim the design rests on | status |
|---|---|---|
| 1 | a `#version 330` fragment shader draws in the **2-D** map path, in a window AND under Xvfb, at 0 B per steady frame; which height format uploads | ✅ **measured `2026-12-07`** (throwaway spike, worker task 36): GL 4.5 core / GLSL 4.50 on llvmpipe under Xvfb; the program compiled (not the default); `UncompressedR32` uploads and samples; shade follows height; contours ~1 px via `fwidth`; **0 B over 20 steady frames** with cached uniform locations. ⚠ not yet tried inside `TerrainLayer2D`'s own `BeginTextureMode` (the relief draws to the frame, not that cache — RB-9) |
| 2 | the road meshes can be drawn flat in the 2-D map's transform; their triangle count for Štěchovice | ✅ data shape: `TrafficRoadMesh(Kind, Vector3[] Vertices, int[] Indices)`, terrain-local metres. 📐 **count, estimated from `roads.net.xml` (`2026-12-07`)**: 10 676 vehicle lanes, 64 677 lane segments ⇒ ~129 000 asphalt triangles + 993 junctions ⇒ ~11 000 fill triangles ≈ **140 000** before markings. ⇒ RB-7 draws each kind as ONE uploaded GPU mesh in one call (as `TrafficLayer3D` does). ⛔ Never through the gizmo buffer (16 384 primitives a frame) or a per-triangle draw. ⏳ The 2-D draw call itself (the mesh under the map camera's transform) is the build's first rail |
| 3 | where `TerrainLayer2D` is registered, so the new layers sit beside it on every host (§5) | ✅ **measured**: the shared `MapInteractionPack` (`MapInteractionPack.cs:558`) adds it FIRST, under every gizmo, for every map host; its checkbox is the map buffer's `DebugTraceLayers.Terrain2D` bit (the layer panel, `LayerControlGizmo`). ⇒ `ReliefLayer2D` is added there BEFORE it, `RoadFill2D` after it (RB-9), each gated by its own buffer bit |
| 4 | `TrafficRoadGizmo` can tell the zoom, to stop its centrelines above `RoadFillMinZoom` (RB-8) | ✅ **measured**: it already reads the map's scale (`mapView.MetresPerPixel`, `TrafficRoadGizmo.cs:36`) and switches lanes ↔ edge centrelines at `LanesMaxMetresPerPixel = 0.5`. ⇒ one more condition: no centrelines at ≤ 2 m/px when `RoadFill2D`'s bit is on |

## 10. Slices *(`2026-12-07`, build order)*

| slice | builds | done when |
|---|---|---|
| **S-1** ✅ BUILT `2026-12-07` — see §10a | `ReliefSource` (R32 pack, flat, decimation), `ReliefLayer2D` (shader quad, base tint, shading, contours by zoom tier), the *Relief* / *Contours* bits + rows, registered in `MapInteractionPack` before `TerrainLayer2D` | frame rails vs mockup §8 panels 1–3 (relief + contours only), 0 B steady frame, a ground edit refreshes, a flat terrain draws the tint only |
| **S-2** ✅ BUILT `2026-12-07` — see §10b | `RoadMeshBuild` split out of `TrafficLayer3D` (3-D unchanged), `RoadFill2D` (casing edges, fills, markings by zoom), `TrafficRoadGizmo` stops centrelines from `RoadFillMinZoom` | frame rails vs mockup panels 2–3 roads; one draw per kind; 3-D road rails unchanged |
| **S-3** ✅ BUILT `2026-12-07` — see §10c | `ReliefBicubic` (C# twin), `ContourLabels`, labels drawn culled | rail: the GPU line under every label anchor; labels vs mockup |
| **S-4** ✅ BUILT `2026-12-07` — see §10d | `TerrainPlan2D` colours → §8 / RB-6 | frame rails vs mockup; existing plan rails updated to the new colours, nothing else |

## 10a. S-1 as built *(`2026-12-07`)*

| as designed | as built (⚠ = a deviation) |
|---|---|
| `ReliefSource.From(grid)`: R32 + Cols/Rows, flat, decimation | ✅ `Map2D/ReliefSource.cs` — row 0 = south, box-decimated by a whole factor when a side > 2048 posts (each post the block's mean, placed at the block's centre), `Flat` singleton for a terrain with no grid. `Labels(tier)` is NOT here: it is S-3 |
| `ReliefStyle` (sand, light, brown, tiers) | ✅ `Map2D/ReliefStyle.cs` — the §8 numbers once: sand 235·228·205, brown 120·90·55, `0.74 + 1.25·lit` clamped 0.34..1, opacity 0.55 / index 0.8, index 1.6× wide, `IntervalFor(zoom)` = 50 / 20 / 10 below 0.3 / 1.5 px per metre. The shader repeats these as literals (GLSL cannot read C# constants); `ReliefSourceTests` pins the tiers |
| `ReliefLayer2D`: quad + shader | ✅ `Map2D/ReliefLayer2D.cs` — one quad over `TerrainWorld.GroundRect` (RB-10: nothing outside), `#version 330`, 4 × 4 Catmull-Rom posts per pixel via `texelFetch` (no filtering), **z and its exact gradient from the same 16 posts** (⚠ not finite differences of the bicubic — one fetch set instead of five, same surface), contour lines by `fwidth` ≈ 1 px, ⚠ **fading out where lines come closer than ≈ 3 px** (`fw` 0.2..0.4) so a steep slope never smears into a brown wash |
| shading = the exact bicubic slope | ⚠ **the lit side is the MEAN of five taps** (the pixel and four diagonals 0.4 of a post away). The exact per-pixel slope of a 30 m DEM showed cell-scale speckle the approved mockup (15 m cells + a half-cell blur) does not have; five taps give the mockup's softness at 5 × the posts fetched. Contours use the centre sample's z, unsmoothed. Measured: the GPU shade of the CENTRE tap correlates 0.97 with the mockup generator's CPU twin (300 random Štěchovice pixels) |
| (not in the design) the relief drawn every frame | ⚠ **superseded `2026-12-07` (follow-up A): cached.** Headless runs (the scenario regression suite, filming) draw on a software rasteriser every frame with the camera mostly still, and the live shader cost 12–21 ms there. `Map2D/FrameCache<TKey>` (the CE-4559 mechanics LIFTED out of `TerrainLayer2D`: a screen-size render texture, the closed-window unload, the premultiplied blend, the camera's transform, the blit) now serves BOTH layers; each keeps its own key. The relief's key: camera Offset / Target / Zoom, target size, the `TerrainWorld` and its grid instance, the Contours switch (the interval follows the zoom), flat. The relief renders into the cache when the key changes, else ONE blitted quad; a film pass draws directly (`ctx.Film`), `UseCache = false` for the rails. Rails: a still view renders once over 30 frames; a pan, a zoom, a switch and a new grid re-render; the cached frame equals the direct one within 1 px; 0 B steady (the blit). `TerrainLayer2D` lost its private copy — same behaviour, its cache rails unchanged |
| rebuild on a new grid instance | ✅ `terrain.Height` compared by reference each frame ⇒ `Builds` / `Uploads` count once per instance (a `Patched` grid refreshes it; a re-published `TerrainWorld` with the same grid does not). A new GL window (a closed one's objects died with it) re-uploads from the kept `ReliefSource` |
| the relief draws to the frame, not into `TerrainLayer2D`'s cache | ✅ it ignores `ctx.Film`: a film pass draws the same quad into its own target |
| bits `Relief`, `Contours` after `TrainingAim = 34` | ✅ `DebugTraceLayers.Relief = 35`, `Contours = 36`; ⚠ **`LayerControlDto.FirstUntoggledLayer` 35 → 37** (the always-on range starts above the last toggle) |
| rows under "Terrain (2-D)" | ✅ `MapLayerGroup.Relief` / `.Contours` declared right after `Terrain2D` (rows are reflection-built, so order = declaration), default on. ⚠ they are in `LayerControlSets.SceneRows` too, so a film that "starts clean" keeps the ground's relief with its plan. ⚠ the 3-D view's set carries the two rows as well (one DTO for both views, as `Grid (2-D)`); the 3-D map ignores them |
| registered in `MapInteractionPack` before `TerrainLayer2D` | ✅ `MapInteractionPack.AttachMapLayers` (and `MapLayers.Relief`); `EveryMapHostAttachesTheSharedLayersTests` now also forbids `new ReliefLayer2D(` anywhere else. ⚠ **`EditorSubsystem.MapOnlyLayer` lists it** (`"ReliefLayer2D"`) — in the threaded kernel's frames WITHOUT the world only the gizmo layer, the grid and the 2-D terrain draw; the relief reads the same retained height grid as the plan, so leaving it out would blink the ground off on those frames |
| 3-D map never calls it | ✅ `Has3D` is false (the interface default) and `MapCanvas` skips `Camera.Is3D && !layer.Has3D` layers in both passes; rail asserts it |
| 0 B steady frame | ✅ cached uniform locations, `SetShaderValue` through stack pointers, immediate-mode quad; rail: 0 B over 30 steady `Draw` calls |

**Fidelity (R-4146), measured `2026-12-07`:** `ReliefLayer2DFrameRail.TheStechoviceHeights_DrawAtTheMockupsThreeWindows_WithTheirIntervals` draws the input set's own 30 m grid at the mockup's three windows (far 705 × 745 px at 6 m/px, middle 625 × 417 at 2.4, close 667 × 500 at 0.6) with intervals 50 / 20 / 10 m; same ground, same lit side, same lines, side by side with `map2d-relief.svg`'s panels. Differences, all expected for S-1: no plan (woods, water, buildings: S-4), no roads (S-2), no labels (S-3); the real shading is crisper at cliffs (the mockup's green wood fill covers them); contour lines are the shader's ≈ 1 px (index 1.6 px), the mockup's polylines are thinner. **Frame time** under Xvfb (llvmpipe, a CPU rasteriser — an upper bound, no GPU measured), 1280 × 800 over the whole 1.2 km hill: **still camera 4.6 ms vs 2.0 ms for an empty map (the cache's blit ≈ 2.6 ms); panning 53.8 ms (a render every frame, ≈ 11 ms more than the direct 42.5 ms: the texture pass); direct, no cache, 42.5 ms.** The Štěchovice windows (≈ 0.6 MPx) cost ≈ 1 ms over an empty map while still (they were 21 / 12 / 13 ms before the cache). 📌 A GPU is orders of magnitude faster at 80 fetches a pixel; ⏳ real-window measurement (`HROT_FRAME_STATS`) still open.

## 10b. S-2 as built *(`2026-12-07`)*

| as designed | as built (⚠ = a deviation) |
|---|---|
| `RoadMeshBuild` split out of `TrafficLayer3D` (3-D unchanged) | ✅ `Hrot.Presentation/Roads/RoadMeshBuild.cs` (namespace `Hrot.UI.Common.Roads`): `Unindexed` (the un-indexed, lifted, coloured stream — `TrafficLayer3D.BuildVertexData` now calls it and only flips the axes; a rail compares its streams with a reference copy of the old loop, byte for byte) and `BoundaryEdges` (the casing). |
| the casing = the boundary edges of Asphalt + Junction | ✅ edges used by exactly ONE triangle of the union of the surface kinds (asphalt, sidewalks, junction fills), vertices welded by position on a 5 cm grid (the asphalt and junction meshes have their own vertices); a seam edge is used by two ⇒ not casing. ⚠ keys are `(int, int)` tuples: a packed `long` key hashed to `lo ^ hi` and took **112 s** for Štěchovice; now 0.11 s |
| `RoadFill2D`: casing line mesh + fill mesh + marking mesh, one draw each | ✅ `Map2D/RoadFill2D.cs`, built per net instance on a worker (`BackgroundMeshBuild`, as the 3-D layer), uploaded on the frame thread (a new GL window re-uploads the kept streams). Three raylib `Mesh`es, three `DrawMesh` calls (casing → fill → markings). The casing is a quad per edge whose corners the VERTEX shader pushes out by `CasingPx / zoom` metres (square caps): a screen-constant line, one mesh whatever the zoom. ⚠ `CasingPx` is the VISIBLE width beside the fill (⚠ since S-3: 1 px below 1 px/m — the mockup's 1.6 m is under a pixel there, and at 1.5 px the joints between ribbon segments showed as ticks —, 1.5 px to 2 px/m, 2 px from there): the line is centred on the edge and its inner half is under the fill |
| drawn under the map camera's transform: a Camera3D, or rlgl? | ✅ **the matrices `BeginMode2D` already set in rlgl**: `DrawMesh` multiplies them in as `TerrainLayer2D`'s fill mesh does — no second camera, nothing to keep in step. Measured: pixel rails below (8 m arm = 8 × zoom px at 0.6 / 2 / 5 px/m) |
| fills from `RoadFillMinZoom`, markings from 1 px/m | ✅ `RoadFill2D.RoadFillMinZoom` = 1 / `TrafficRoadGizmo.RoadFillMaxMetresPerPixel` (**2.5 m/px since Task 41**, `2026-12-07`; was 2: ONE constant for the layer and the symbol), `MarkingsMinZoom` 1. ⚠⚠ **the approved MIDDLE mockup panel is drawn at 2.4 m/px (0.417 px/m), BELOW the first RB-8 value 0.5** — ✅ DECIDED `2026-12-07`: RB-8 is now 0.4 px/m (2.5 m/px), the mockup being the acceptance spec; the middle window renders with the fills on, by default |
| through `FrameCache<TKey>`, key = camera + net + switch + zoom tier | ✅ key: camera Offset / Target / Zoom, target size, the net instance, the tier (fills / fills+markings), the window; a hidden switch or no net draws nothing and builds nothing; a film pass draws directly |
| gate: the Traffic switch | ✅ `DebugTraceLayers.Traffic` — one switch for the symbol and the fills |
| registered between the relief and the plan | ✅ `MapInteractionPack.AttachMapLayers` (`MapLayers.RoadFill`), `EditorSubsystem.MapOnlyLayer` lists `RoadFill2D` (it reads the retained road scene, built once off the main thread, like the plan); `EveryMapHostAttachesTheSharedLayersTests` forbids `new RoadFill2D(` elsewhere |
| `TrafficRoadGizmo` stops its centrelines at ≤ 2 m/px | ✅ in the viewed branch (lanes AND edges); the light dots (≤ 0.5 m/px), pedestrians and cars stay. ⚠ the lanes-vs-edges switch at 0.5 m/px is now reached only without fills (a host with no `RoadFill2D`) |
| markings from `LaneMarking` + `Crosswalk` | ✅ drawn as meshes of those kinds. ⚠ **Štěchovice's scene has none** (paint triangles 0: its net carries no lane markings, and its only crossings are rail crossings), so the mockup's white dashes were my invention from the lanes; the rails prove the paint path on a hand-made crossroads |

📐 **Štěchovice counts:** 140 884 surface triangles (the design estimated ≈ 140 000), 152 322 casing edges, 0 paint; parse 1.9 s, scene 0.7 s, boundary edges 0.11 s (on the worker).

## 10c. S-3 as built *(`2026-12-07`)*

| as designed | as built (⚠ = a deviation) |
|---|---|
| `ReliefBicubic`, the C# twin | ✅ `Map2D/ReliefBicubic.cs`: the shader's Catmull-Rom on the same posts of a `ReliefSource` (decimated grids too), the same clamp at the rim, `Z` and the exact gradient. ⚠ the SHADING averages five taps; the CONTOURS (and so the twin) use the centre sample |
| `ContourLabels`: marching squares per index tier, chained, anchors along the line | ✅ `Map2D/ContourLabels.cs`. One sample grid of the twin at half a post (a huge terrain bounded to ≈ 1 200 samples a side), the three tiers' INDEX levels (250 / 100 / 50 m = interval × `IndexEvery`) traced from it, segments chained, an anchor every `SpacingPx` (270) screen px **at the tier's reference zoom** (0.15 / 0.45 / 1.6 ⇒ 1.8 km / 600 m / 170 m), ≥ 1 per line longer than 0.3 spacings. ⚠ **every anchor is refined onto the exact contour** (Newton along the gradient of the twin) because the polyline is only the half-post sampling; its angle from a chord of ± 8 % of the spacing; upright = within (−90°, 90°]; text = the level in metres, `CultureInfo.InvariantCulture` (a rail runs it under cs-CZ, sv-SE — whose minus is U+2212 — and de-DE) |
| built once per grid instance at load | ✅ on a worker (`BackgroundMeshBuild`, as the roads), keyed by the `ReliefSource` instance; the cache's key carries a version so the labels appear in the next render. Štěchovice: **62–81 ms** for the three tiers (12 / 70 / 451 labels far / mid / near) |
| drawn in `ReliefLayer2D` under the Contours switch, the current tier, culled, inside the cache render | ✅ `DrawQuadAndLabels`: after the quad, the tier's labels inside the view (18 px margin) drawn with the gizmo font at 11 px, a 1.2 px halo in the sand (8 offset copies) and dark-brown digits, each under a `Rlgl` push (translate, rotate, un-flip the north-up mirror). A still view costs the blit; a render allocates only the font calls' strings. Contours off ⇒ none; the film path draws them too (direct). ⚠ the **plan draws above the relief (RB-9), so a label under a building is covered** — as designed |
| rail: the GPU line under every anchor | ✅ `TheGpuLine_PassesUnderEveryLabelAnchor` at the three tiers (the frame rendered with labels off; a contour-coloured pixel within 2 px of EVERY in-view anchor). 🔴 proved: the twin shifted half a post ⇒ red at the middle and near tiers |
| (not in the design) | `DrawLabels` property for rails; `ReliefStyle.TierOf` / `IntervalOfTier` (the tier cut-offs once) |

**Fidelity (R-4146):** Štěchovice middle and close windows with relief + roads + labels beside the mockup panels (`compare-middle.png`, `compare-close.png`): same index lines, the digits ON the lines, rotated along them, a sand halo; 3 labels in the 1.5 × 1 km window (the mockup's panel shows 2), 1 in the close window (as the mockup). Differences: no plan yet (S-4); the real font at 11 px is a raster font, the mockup's a vector one (digits are coarser, esp. rotated).

## 10d. S-4 as built, and the whole feature checked *(`2026-12-07`)*

| as designed (RB-6) | as built (⚠ = a deviation) |
|---|---|
| woods, scrub, water, buildings take the mockup's colours — colours ONLY | ✅ `TerrainPlan2D`: `ForestFill` 60·130·60 α110 · `WaterFill` 70·120·210 α230 · `ScrubFill` 120·160·80 α80 · new `BuildingFill` 150·40·40 α230 (+ `BuildingEdge` 112·28·28, the building outline: the near-black one read as black specks on small houses). Geometry, order, labels, damage handling untouched; `RubbleFill` stays (the open point of §8) |
| (found while reading the readers) | ⚠ **`TerrainLayer2D.HouseTopFill` / `HouseTopEdge`** — a template house seen from far is drawn as ONE footprint, and most imported buildings are template houses: they were tan (228·196·144) and would have stayed tan beside the red buildings. Now 150·40·40 / 112·28·28 (opaque: it covers the floor plan under it) |
| every reader of the constants | `ForestFill` / `WaterFill` are read by **`OsmWizardStyle`** (the OSM wizard's map preview, with its own alpha): SHARED — the wizard's preview is this map's look by construction, so it follows. `HeightColor` (the wizard's by-storeys ramp) is read only by the wizard and by non-building prisms: **left as it is** — the plan's buildings moved to `BuildingFill`, the wizard keeps its ramp. `PresentationGizmoTests` reads the constants, not literals. `LaneFill` (a synthetic block's open strip, grey 112·112·120) does not clash with the road cream (236·226·196): left |
| plan rails that assert old colours | ✅ one: `TerrainBlockFrameRail` counted the old TAN house tops (228·196·144) — it now counts the new red (150·40·40): the colour is what that rail asserts; its geometry asserts are unchanged. ✅ `Map3DFrameRail.CE1227_V` needed Relief / Contours / Traffic off in its layer masks (S-1, S-2: it compares the PLAN with the old path) |
| shading | ⚠ the five taps sit **max(0.4 post, 2 screen px)** from the pixel (was 0.4 post): a terrain IMPORTED from a 30 m DEM is a 1 m grid whose taps would smooth nothing, and the 30 m facets of its resampling showed as blocks |

**The whole feature, checked (R-4146).** `ReliefWholeFeatureFrameRail` imports Štěchovice with the real `TerrainImporter` (≈ 18 s), loads it with `TerrainResidency` + `SumoNetTerrainLoader` and draws it through the shared pack (`MapInteractionPack.AttachMapLayers`, so the layers are the ones every host gets) at the mockup's three windows; side by side with `map2d-relief.svg`: `compare-far.png`, `compare-middle.png`, `compare-close.png`. Matching: the ground, the index lines and their labels, the roads (real width, casing, joined junctions), woods / scrub / water / buildings in the mockup's colours. **Remaining differences:**

- the editor's *"Empty scenario → right-click the map → Add Entity"* hint (`EmptyScenarioHintLayer`) — a scenario with entities does not show it;
- ⛔ SUPERSEDED `2026-12-07` (S-5: the plan's height labels were REMOVED — §10e): the plan's own LABELS are drawn at ≥ 1.5 px/m (a building's height *"2.1m"*, a ramp's *"ramp 312.5-313.2m"*): the mockup's close panel omits them (scope: "labels unchanged"); they cover little at 0.6 m/px, and clutter the close window — a question for the plan's `LabelMinZoom`, not for this feature;
- lone-tree trunks (331 000 prisms in the imported terrain, mostly trees and walls) draw as small dark dots at the middle window; the mockup has no trees;
- a soft dark halo round each house at the close window: the imported 1 m height grid carries the buildings' footprints (the DEM's own), so the relief shades them;
- the labels' raster font (the mockup's vector one), the dashes on the roads (the net has no paint).

**"Any terrain" (R-1061):** `AnyTerrain_DrawsItsRelief_FlatOrWithHeights` — `demo-city` (flat: the sand tint over the rectangle, its road net filled), `city-battle` (a 1 501 × 1 501 grid at 1 m, 2–40 m), `basic-desert` (61 × 61 at 10 m, −3…10 m): `any-demo-city.png`, `any-city-battle.png`, `any-basic-desert.png`.

**Frame cost with everything on (Xvfb/llvmpipe, a CPU rasteriser — upper bounds):** still 4.1 / 3.4 / 4.1 ms at the far / middle / close windows (705 × 745, 625 × 417, 667 × 500); panning 286 / 170 / 71 ms — ≈ 30–50 ms of it the relief + roads (§10a, §10b), the rest the PLAN's own cache re-render (18 442 / 9 592 / 1 735 strokes in view; the plan's cost, unchanged by this feature).

## 10e. S-5 — antialiasing and no height labels *(`2026-12-07`)*

🔒 **User, `2026-12-07`:** *"there is no antialising making it ugly - pixelized edges. the height label are not needed, they belong to contour lines only"* (ruling R-1062).

| ask | as built (⚠ = a finding / deviation) |
|---|---|
| **antialiasing of the cached layers** | **Cause (measured):** the window asks for 4× MSAA (`ApplicationConfig.Flags`), a plain render texture has none ⇒ every layer cached by `FrameCache<TKey>` (the plan's fills, the road fills and casing, the contour labels) had hard edges. **Fix, ONCE, in the shared `FrameCache`: `Supersample` 1 → 2.** The cache texture has twice the texels; the blit's bilinear filter at exactly 2 : 1 is a correct 2 × 2 box average. |
| how the 2× is made | ⚠ **by the VIEWPORT, not by a matrix.** `BeginTextureMode` sets the viewport to the 2× texture; the screen's own projection is put back, so the viewport stretches the SAME logical picture over twice the texels and no drawer changes. (First try — a scale put into the modelview — drew the plan in one quarter of the texture: the gizmo renderer begins its own camera mode, `BeginMode2D`, which loads the camera matrix over the whole modelview and wipes the scale.) ⚠ the cache's size is read from `GetRenderWidth/Height`: `BeginTextureMode` leaves rlgl's framebuffer state at the texture's size, and a size read from it doubled with every re-render (a black frame, then a crash) |
| line widths (CE-4559's half-strength failure) | ✅ nothing here draws a GL line: strokes are `DrawLineEx` quads (logical-pixel widths, rasterised at 2× the texels), the casing a shader quad, the labels text. The relief shader measures its contour lines in TEXELS (`fwidth`) and is told the factor (`ss` uniform) |
| MSAA FBO (candidate 2) | ⛔ not taken: Raylib-cs exposes no multisample framebuffer entry points (`glRenderbufferStorageMultisample`, `glBlitFramebuffer`), a raw GL loader would be a platform shim of its own — and **an xvfb window gets NO MSAA even with `Msaa4xHint`** (measured: 0 intermediate values along a diagonal edge drawn directly), so it could not be proved here anyway. The supersample works on every GL context and is measured |
| rails (`FrameCacheAntialiasRail`) | ✅ a diagonal road edge: 3 graded casing values and 6 graded fill values cached, **0 direct**; a slanted building edge: 6 cached, 1 direct; the casing's outline darkness cached = direct (40 = 40); the building outline's MASS (an unmixing of the frame into clear + fill + outline: a box filter conserves it) 907 cached vs 912 direct — the half-strength failure would read ≈ 450. 🔴 proved: `Supersample` 2 → 1 ⇒ the two edge rails go red. The earlier cache rails stay (a still view renders once, 0 B steady) |
| rails relaxed because the cached frame is smoother now (only where the asserted thing is a hard edge) | `Map3DFrameRail.CE1227_V` (the plan vs the old gizmo path: `only the layer` fringe 2 % → 5 %), `ReliefLayer2DFrameRail.TheCachedRelief…` (cached vs direct within 1 px: ≤ 0.1 % of samples may differ at the lines' edges), `…TheLabels_AreDrawn…` (the digits' core pixels: ≥ 60), `RoadFill2DFrameRail` (a casing pixel is "clearly darker than the clear colour", not "within 14 of the casing colour": a 1 px antialiased line is never that colour) |
| frame cost (Xvfb/llvmpipe, a CPU rasteriser — an upper bound) | still 4.8 / 4.0 / 3.5 ms at the far / middle / close windows (S-4: 4.1 / 3.4 / 4.1); panning 213 / 180 / 109 ms (S-4: 286 / 170 / 71) — the cache re-renders at 4× the pixels, mostly the plan's; no "1× while moving" flag was needed |
| **height labels off the plan** | ✅ `TerrainPlan2D`: the deck's / ramp's metres (*"ramp 312.5-313.2m"*, *"deck 3m"*) and a building's height / storeys (*"2.1m"*, *"6m 2F"*) are no longer drawn. **Kept:** a building's NAME (*"{Name} rubble"*, *"{Name} {Storeys}F"* — a name, not a height). The contour labels are the map's only height text. Rails: `PresentationGizmoTests.TerrainWorldGizmo_…` asserted one building label — now none (renamed `…AndLabelsNoHeights`). Superseded in prose: `DESIGN_Terrain_Authoring.md` §U-4 (*deck 3m*, *ramp 0-3m*), §10d above (the plan's labels), the `TerrainLayer2D.InteriorMinZoom` comment |

## 11. ⏳ The scale target — 100 × 100 km (R-1063, CE-6516) *(`2026-12-07`)*

🔒 User: *"we can not select technology based on existing terrain, we need something that survives 100x100km terrain"*. What is built (§10) is sized to
Štěchovice (4 × 4 km). Measured against 100 × 100 km:

| piece | today | at 100 × 100 km |
|---|---|---|
| relief | one R32 texture, ≤ 2048 posts a side | ⛔ 49 m posts (a 10 m grid is 10 000² = 400 MB): needs a HEIGHT-TILE PYRAMID, the tiles in view at the zoom's resolution |
| plan + roads | whole-terrain, culled per re-render | ⛔ ≈ 2.6 M buildings, ≈ 88 M road triangles at Štěchovice's density; far out every one is drawn below a pixel: needs LEVEL OF DETAIL (built-up areas, main roads) and TILES streamed with the terrain's residency |
| the cached picture | screen-sized, 4× capped at 160 MB | ✅ independent of terrain size |

⭐ Lean, to be designed under CE-6516 — not decided: GPU-drawn vector tiles with a level of detail per zoom (the technique of current web maps),
generalised at import or lazily per tile, beside `TerrainResidency` / `AnnouncingZoneTileLoader`. Proof: a synthetic 100 × 100 km terrain in
`tools/map2d-sandbox` at every zoom, frame cost and memory measured.


## 12. A sparse terrain's relief *(CE-5103, sparse terrain B3 step 5 — ui, `2026-12-24`)*

**INVENTORY** (grep only — the graph was not queried this session; coverage unchecked): the relief's readers of the ground — `ReliefLayer2D.Draw` (one grid, `ReliefGrid` →
null for insets, so a sparse terrain drew **no** relief), `ReliefSource.From` (one grid → R32 texture), `ContourLabels.TraceTiers` (one source). Terrain's side, as built on
`zones`: `TerrainWorld.Insets` (`TerrainInset` Min/Max/Height), `TerrainWorld.Outer` (`OuterGround` Grid/Min/Max), `TerrainWorld.GroundKey` (the ground's identity).

```mermaid
classDiagram
  class ReliefLayer2D {
    -ReliefPart[] _parts
    -ReliefSource[] _sources
    -Texture2D[] _textures
    +Draw(ctx)
    -RebuildParts(terrain, ground)
    -DrawPart(i, min, max)
    -TraceParts(parts, sources)$
  }
  class ReliefParts {
    +Of(TerrainWorld)$ ReliefPart[]
    +LabelVisible(parts, part, at)$ bool
  }
  class ReliefPart { +Min +Max +Grid }
  class ReliefSource { <<existing>> +From(grid)$ }
  class ContourLabels { <<existing>> +TraceTiers(source)$ }
  class TerrainWorld { <<existing, terrain>> +Insets +Outer +GroundKey }
  ReliefLayer2D --> ReliefParts : once per GroundKey
  ReliefParts --> TerrainWorld : reads Insets / Outer
  ReliefParts ..> ReliefPart : 1..n, draw order
  ReliefLayer2D --> ReliefSource : one per part
  ReliefLayer2D --> ContourLabels : per part, worker
```
*What the picture shows that prose hid: nothing new draws the ground — the ONE shader and `ReliefSource` serve every part; only the layer's state became a list.*

```mermaid
sequenceDiagram
  participant F as frame
  participant L as ReliefLayer2D
  participant P as ReliefParts
  participant W as label worker
  F->>L: Draw(ctx)
  alt GroundKey changed
    L->>P: Of(terrain) — outer first, then each inset
    L->>L: a ReliefSource per part, old textures released
    L->>W: TraceParts — each part's tiers, a label dropped where a LATER part covers it
  end
  loop each part i (draw order)
    L->>L: upload part i's texture (once)
    L->>L: DrawPart(i): uniforms + one quad over the part's rectangle
  end
```
*The later quad covers the earlier: the inset's fine relief sits on the outer's, and the outer's contours stop at the inset's edge (§13 there: the ring is in the outer
store, so the lines do not jump).*

```mermaid
graph TD
  MIP[MapInteractionPack] -->|registers, before TerrainLayer2D| L[ReliefLayer2D]
  C[Map canvas, every 2-D frame] -->|Draw| L
  L --> P[ReliefParts.Of — Hrot.Presentation/Map2D/ReliefSource.cs]
  P --> TW[TerrainWorld — Fdp.Toolkits, terrain lane]
```

| decision | why |
|---|---|
| a one-grid terrain is ONE part over `GroundRect` | unchanged BY CONSTRUCTION — the same quad, the same source, the same labels as before; the existing frame rails are the proof |
| the outer, then the insets, each its own quad | ⛔ one texture for the whole would have to resample the fine insets to the outer's cell (or the outer to the insets' — 8 km at 1 m) |
| keyed by `TerrainWorld.GroundKey`, not a grid instance | a sparse ground has no single grid; the key changes with any inset or the outer |
| a label under a later part is dropped | the later quad covers the line it labels |

**As built:** `ReliefParts` / `ReliefPart` (`ReliefSource.cs`); `ReliefLayer2D` per-part sources, textures (`UploadTexture(i)`, `ReleaseTextures`), quads (`DrawPart`) and
labels (`TraceParts`); `Source` = part 0 (a one-grid terrain's only one). Rail `ReliefSourceTests.CE5103_ASparseTerrain_DrawsTheOuterThenEachInset_AOneGridTerrainIsOnePart`
(red-proved). ⏳ The 3-D chunk sets (§13's Map3D row) wait for terrain's `ITerrainChunkedGeometry` list.
