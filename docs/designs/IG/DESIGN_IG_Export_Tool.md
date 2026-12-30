<!--STATUS
state: LIVE
updated: 2026-12-17
build-state: BUILT `2026-12-17` — approved R-11026 (the user, 2026-12-17: "ok to a single hrot-unreal-export tool", then "is the tool really for unreal of for any external IG in general?" - renamed hrot-ig-export before any build); tracker CE-11121
current-answer: §2 module diagram, §3 classes, §4 sequence, §5 the ground verb, §6 decisions
stale-below: nothing
known-rot: none
known-conflict: none
related-designs:
  - DRAFT_Unreal_Image_Generator.md — §U-28 OWNS Unreal's two landscapes (the core at 1 m, the band coarse) that the `ground` verb feeds; §U-21 the ground path
  - ../../DESIGN_Terrain_Height.md — OWNS HROT's height grid, `TerrainHeightGrid.Sample` (the triangle rule) and the HRTH v1 store the `ground` verb writes
  - ../../DESIGN_Map_3D_Mode.md — §6ad-2 OWNS the hilly band beyond the terrain (`BeyondGround`, `GroundHeightAt` outside) and the apron's 40 m lattice and collar rule the band reuses
  - ../../DESIGN_Ground_Patches_And_Road_Blockage.md — OWNS the ground shapes (`GroundShapes.Apply`) a terrain's own `ground` features are carved by
-->

# One HROT export tool for external image generators — `hrot-ig-export`

> 🔒 **User, `2026-12-17`:** *"btw is the tool really for unreal of for any external IG in general?"* ⇒ named for ANY DPS client: its outputs are IG-neutral (panels keyed as DPS `BuildingDamage`, plain road mesh tiles, HRTH heights; R-146) — Unreal is the first user.
> 🔒 **User, `2026-12-17`:** *"terrain export tools needs aggregation into one tool executable to avoid having too many export tools"* · *"ok to a single
> hrot-ig-export tool"*. ⭐ Unreal's ask that triggered it: [NOTE_UnrealIg_To_UiIntegration_Ground_Heights_Export.md](../../blueprints/batches/NOTE_UnrealIg_To_UiIntegration_Ground_Heights_Export.md).

## 1. The measured ground — INVENTORY

`ls Hrot/Tools` + each `.csproj`'s `AssemblyName` (`2026-12-17`): 12 tool projects. **Unreal exporters: 2** — `hrot-building-panels` (CE-11052,
`Hrot/Tools/Hrot.Tools.BuildingPanels/Program.cs`, 20 lines over `BuildingPanelDump`) and `hrot-roadscene` (CE-4651, `Hrot.Tools.RoadScene/Program.cs` over
`SumoNetTerrainLoader.Prepare` + `TrafficRoadScene`). The other ten build HROT's own terrains or are dev tools (`hrot-heights`, `-trees`, `-terrain-import`,
`-terrain-osm`, `-terrain-synth`, `-content-migrate`, `-mutation-audit`, `-reach`); none has subcommands. Graph: `search_graph name_pattern
.*(Verb|Subcommand|CommandLine|CliCommand).*` → only HTTP verb tables (`CommandVerbs`, `ScenarioVerbs` …), no CLI multiplexer. Callers of the two exporters
(grep): `scripts/terrain-to-unreal.py:538`, `scripts/terrain_look.py:264` (panels), `scripts/demo-city-green.py:10`, `scripts/unreal/hrot_add_roads.py` (roads).

## 2. Modules

```mermaid
graph TD
  EXE["NEW hrot-ig-export (Hrot/Tools/Hrot.Tools.IgExport)"] --> P["verb panels"]
  EXE --> R["verb roads"]
  EXE --> G["NEW verb ground"]
  EXE --> A["verb all (panels + roads + ground)"]
  P --> BPD["BuildingPanelDump (existing, Fdp.Toolkits)"]
  R --> RS["SumoNetTerrainLoader + TrafficRoadScene (existing)"]
  G --> GE["NEW GroundExport (Fdp.Toolkits/Terrain)"]
  GE --> TW["TerrainFolderWorld.ReadWorld + the merge that carves ground features (existing)"]
  GE --> HG["TerrainHeightGrid.Sample / GroundHeightAt (existing)"]
  GE --> HT["TerrainHeightTiles HRTH v1 writer (existing)"]
  GE --> AP["the apron lattice + collar rule (TerrainWorldMesh, existing)"]
  OLD1["hrot-building-panels (REMOVED)"] -.-> P
  OLD2["hrot-roadscene (REMOVED)"] -.-> R
```

*What the picture shows that prose hides: the tool only DISPATCHES — every output is computed by a rule HROT already runs (R-157); the only new code is the
`ground` verb's grid walk. The two old executables disappear (dashed): one way to do one thing.*

## 3. Classes

```mermaid
classDiagram
  class Program { <<NEW, hrot-ig-export>> Main(args) : dispatch on args[0] }
  class PanelsVerb { <<moved from hrot-building-panels>> Run(folder, out.json) }
  class RoadsVerb { <<moved from hrot-roadscene>> Run(folder, outDir, tile, lift) }
  class GroundVerb { <<NEW>> Run(folder, outDir, coreCell, bandCell, bandExtent) }
  class AllVerb { <<NEW>> Run(folder, outDir) }
  class GroundExport { <<NEW, Fdp.Toolkits>> Core(world, cell) TerrainHeightGrid; Band(world, cell, extent) grid; Manifest(world) }
  Program ..> PanelsVerb
  Program ..> RoadsVerb
  Program ..> GroundVerb
  Program ..> AllVerb
  GroundVerb ..> GroundExport
  AllVerb ..> PanelsVerb
  AllVerb ..> RoadsVerb
  AllVerb ..> GroundVerb
```

## 4. Sequence — `ground`

```mermaid
sequenceDiagram
  participant U as Unreal build (terrain-to-unreal.py)
  participant X as hrot-ig-export ground
  participant L as TerrainFolderWorld (HROT's loader + merge)
  participant E as GroundExport
  U->>X: ground <terrain folder> <out folder>
  X->>L: read the terrain as a node loads it (base ground features carved)
  L-->>X: TerrainWorld
  X->>E: Core(world, cell <= 1 m)
  E-->>X: posts = Sample of the merged ground over the bounds
  X->>E: Band(world, 40 m, out to the drawn distance)
  E-->>X: GroundHeightAt outside, inner edge on the core's edge heights (collar)
  X-->>U: core.heights + band.heights (HRTH v1) + ground.json (origin, cell, size, terrain commit)
```

## 5. The `ground` verb (Unreal's request, as approved)

| output | content |
|---|---|
| `core.heights` | the terrain's bounds on a grid of `min(1 m, the terrain's own cell)`: every post = HROT's merged base ground (`ground` features carved) by `TerrainHeightGrid.Sample` — the surface HROT stands men on |
| `band.heights` | `GroundHeightAt` on the apron's 40 m lattice (`TerrainWorldMesh.ApronCoarseCell`) out to the apron's extent, posts inside the core skipped; the inner edge on the core's edge heights (the apron's collar rule) |
| `ground.json` | origin, cells, sizes, the terrain name and the HROT commit; invariant culture |

Byte-identical output for the same terrain (the panels tool's rails are the model). A flat terrain with no shapes: a flat core at 1 m.

## 6. Decisions

| # | decision | rejected (one line each) |
|---|---|---|
| D-1 | one executable `hrot-ig-export` (any DPS client's terrain package, not Unreal's alone) with verbs `panels`, `roads`, `ground`, `all` | a third separate exe for ground: the user's "too many export tools" |
| D-2 | the two old projects are REMOVED and their callers switched in the same change | keeping both names: two ways to do one thing |
| D-3 | the verbs call the existing rules; the only new rule is `GroundExport` in `Fdp.Toolkits` (testable without the exe) | the grid walk in the exe: untestable, and Unreal's Python would be the only other copy |
| D-4 | `all` writes every output for one terrain into one folder, one call per level build | Unreal's script calling three verbs: fine, but `all` is the common case |
| D-5 | ⭐ `CE-5505` (`2026-12-27`, unreal-ig's ask) — beyond a SEA edge the band is the sea bed: `BeyondGround`'s hills fade out where the edge is under the terrain's sea level, and `ground.json` names that level (`band.seaLevel`) so the IG may lay its water sheet over the band (look only; HROT's sea polygon stays the terrain's) | masking the band in the IG: the band must be what a node stands units on · a shelf down to a fixed depth: invents a bed HROT never asks |
| D-6 | ⭐ `CE-5506` — a `surfaces` verb (in `all` too) writes the LOADED world's surfaces with their kind and level, so the runway is HROT's own expansion | the IG expanding the centreline: a second runway maker · reading `world.geojson`: it holds the runway unexpanded and no kinds the IG can map one-to-one |
| D-7 | ⭐ `R-5081` / `CE-5507` (user, `2026-12-27`; ✅ BUILT `2026-12-27`, §7.2) — the band is exported only where HROT draws one. A terrain with insets writes NO `band` part (`ground.json` v2: the outer is the last part, with no `over` / `collar`; the top level says `"beyond": "edge-held"` and `seaLevel` when there is a sea). A dense terrain's band is unchanged — a dry edge's hills, a sea edge's flat depth with `seaLevel` (D-5 as built): ⭐ measured, HROT's 3-D view past a sea edge is EMPTY SKY without its apron, so the sea edge keeps it (⛔ `"beyond": "open-sea"` not taken) | a 4 km fringe past a 40 km outer: invisible in the haze, pure cost · hills past a sea edge: a pond in a meadow (CE-5505) |

## 7. As built

**Built `2026-12-17` (CE-11121, unreal-ig). Design matches; deviations and measured facts below.**

| piece | as built |
|---|---|
| exe | `Hrot/Tools/Hrot.Tools.IgExport` → `hrot-ig-export` (in `HROT.sln`, with `Hrot.Tools.IgExport.Tests`); verbs `panels`, `roads`, `ground`, `all`; no args / unknown verb / a missing argument: usage on stderr, exit 1; invariant culture; every input error is an `ExportException` → stderr, exit 1 |
| `panels` / `roads` | the retired tools' code moved verbatim (`PanelsVerb`, `RoadsVerb`); **byte-identical** to what `hrot-building-panels` / `hrot-roadscene` wrote — measured on city-battle (panels 4,693,990 B, 22 road files) and demo-city-green (302 road files) before the old projects were deleted; the hashes are pinned in `IgExportToolTests` |
| `GroundExport` | `FDP/Toolkits/Fdp.Toolkits/Terrain/GroundExport.cs`: `Core(world, cell)`, `Band(world, cell, extent)`, `IsSkipped`, `Manifest`; the apron's lattice rule was SPLIT OUT of `TerrainWorldMesh.BuildApron` as `ApronLatticeOf` (one rule, shared; `BuildApron` calls it) and `ApronDefaultExtent` (4000 m) |
| `all` | panels → net prepare → roads (skipped with a note when the terrain declares no SUMO net: basic-desert) → ground; one load |

**Measured: which call is "the ground a node stands men on".** A node's folder → world step is `TerrainFolderWorld.ReadWorld` (`TerrainResidency.Prepare`, `TerrainResidency.cs:258`), then `TerrainWorldMerge.Merge(base, overlay)` ONLY when a scenario carries an overlay, then the net loader's `Prepare`. ⛔ **A BASE terrain's own `ground` features are parsed into `world.GroundShapes` but NOT applied to `Height`** — `GroundShapes.Apply` has one caller, `TerrainWorldMerge.Merge`, and it applies the OVERLAY's shapes (`TerrainWorldMerge.cs:254`). No committed terrain has such a feature, and the exe loads exactly what a node loads, so the export carries exactly what a node stands on (a base ground feature would be absent from both). `GroundExport` takes any `TerrainWorld`: handed a merged world (base + overlay) the core holds the carved ground (rail `ACarvedGround_AppearsInTheCore_AtOneMetre`). ⚠ Whether a base `ground` feature SHOULD be carved at load is a design question for the ground-patches owner ([DESIGN_Ground_Patches_And_Road_Blockage.md](../../DESIGN_Ground_Patches_And_Road_Blockage.md)), not decided here.

**Measured: the band must be a node's.** `SumoNetTerrainLoader.Prepare` ATTACHES the SUMO field's own ground beyond the terrain (`TerrainWorld.AttachBeyond`), so a world read without the prepare has the default hilly band and a prepared one does not (city-battle: band bytes differed between `ground` alone and `ground` after `roads`). Hence `ground` (and `roads`) run the prepare first, and `ground.json` says which band it is (`band.beyond`: `sumo-field` / `default-hills`); the panels are written from the unprepared base world, as the retired tool did.

**Format decisions (the design left open).**
- `core.heights`: HRTH v1, origin = the terrain's `BoundsMin`, cell = `min(--core-cell, the terrain's own height cell)` (a flat terrain: the request), `ceil(extent / cell) + 1` posts per side, every post `TerrainWorld.GroundHeightAt`.
- `band.heights`: HRTH v1 on the apron's lattice (`ApronLatticeOf`: posts at multiples of the cell; the collar rectangle 20..60 m clear of the terrain, then `--band-extent` beyond it, default 4000 m). ⚠ An HRTH store is a RECTANGLE, so "posts inside the core skipped" cannot be absent: the posts STRICTLY INSIDE the collar rectangle hold **the ground at the nearest point of the terrain's bounds** (the core's own edge height; inside the terrain that is the core's own ground) — `ground.json` names them (`band.skippedColumns` / `skippedRows`) and the collar rectangle (`collarMin/Max`); a client draws its band only outside that rectangle and zips the collar as the apron does. The SUMO field's `ApronOverlapDrop` (0.3 m sink under SUMO's own mesh) is a drawing device and is NOT applied.
- `ground.json`: format `hrot-ground/1`, terrain name, the HROT commit (env `HROT_COMMIT`, else `.git/HEAD` and its ref read from the checkout above the terrain folder or the tool — no git process — else `"unknown"`), core / band placement, bounds, band extent, collar rectangle, skipped index ranges, `band.beyond`. Indented, invariant, no clock.
- Sizes and times (Debug build, this machine, `all` in one process): **basic-desert** (stored 10 m) core 601 × 601 at 1 m = 2.3 MB, band 218 × 218 at 40 m = 0.26 MB, whole `all` 0.37 s; **city-battle** core 1501 × 1501 at 1 m = 9.0 MB, band 240 × 240 = 0.26 MB, panels 4.5 MB, 21 road tiles, whole `all` 1.3 s.

**Rails.** `Fdp.Toolkits.Tests/Terrain/GroundExportTests` (basic-desert core is 1 m and every post equals `GroundHeightAt`; a finer-stored terrain keeps its cell; a carved ground appears; the band is the apron's lattice, collar margin 20..60 m, skipped posts hold the core's edge height, the rest the world's ground; sloped offset-bounds terrain; deterministic; manifest; HRTH round trip), `Hrot.Tools.IgExport.Tests/IgExportToolTests` (the exe as a process: panels / roads hashes of the retired tools, ground two runs identical and = in-process `GroundHeightAt`, `ground` alone = `ground` inside `all` on city-battle, `all` on a net-less terrain, usage exit 1), and the existing `BuildingPanelDumpTests`. **Mutations (each red, restored):** the band's skip-the-core dropped (2 rails), the core at the stored cell (2), the collar's margin dropped (1), the core-edge clamp dropped (1), `ground` without the net prepare (1).

**Callers switched (D-2).** `scripts/terrain-to-unreal.py` (the `--panels` help names `hrot-ig-export panels`), `scripts/terrain_look.py`, `scripts/demo-city-green.py`, `scripts/unreal/hrot_add_roads.py`, `scripts/unreal/hrot_look.py`, `scripts/unreal/look.py` — all were COMMENTS / help strings naming the old tools (none ran an exe by name: Unreal's pipeline takes the output folders as inputs); `BuildingPanelDump.cs` and `BuildingPanelDumpTests.cs` doc comments; one cross-lane pointer line at the top of [DRAFT_Unreal_Image_Generator.md](DRAFT_Unreal_Image_Generator.md) (Unreal's lane's file; its older lines keep the names they were written with, and the U-28 section names no tool). The dated NOTE / HANDOFF files under `docs/blueprints/batches/` are history and are left as written.

### 7.2 No band past a terrain's outer *(terrain, `2026-12-27`, CE-5507 / R-5081)*

| | as built |
|---|---|
| `GroundExport.Parts(world)` | ⛔ was `Parts(world, bandCell, extent)` with a `band` part round the outer. Now the insets, then the outer — LAST, `Over` and `Collar` null; `SparsePart` carries a grid only (the band constructor gone) |
| `GroundExport.PartsManifest` | top level `"beyond": "edge-held"`, plus `"seaLevel"` when the terrain has a sea (⛔ was the band part's `seaLevel`) |
| `hrot-ig-export ground` | a terrain with insets: `WriteParts(folder, name, world, outDir)` — `--band-cell` / `--band-extent` do not apply to it. A dense terrain: `core` + `band` exactly as before |
| rails | `SparseGroundExportTests.CE5094_TheParts_…` — names without `band`, `beyond` = `edge-held`, the outer last with no `over` |

### 7.1 Sea band and surfaces *(terrain, `2026-12-27`, CE-5505 / CE-5506, unreal-ig's ask)*

```mermaid
classDiagram
  direction LR
  class TerrainWorld { <<exists>> SeaLevel NEW · GroundHeightAt }
  class BeyondGround { <<exists>> HeightAt(…, seaLevel) NEW arg }
  class GroundExport { <<exists>> band.seaLevel NEW }
  class SurfaceExport { <<NEW, Fdp.Toolkits>> Write(stream, world, commit) }
  class TerrainSurface { <<exists>> Label NEW }
  class SurfacesVerb { <<NEW, hrot-ig-export>> surfaces and all }
  TerrainWorld --> BeyondGround : outside the bounds
  GroundExport ..> TerrainWorld
  SurfaceExport ..> TerrainSurface
  SurfacesVerb ..> SurfaceExport
```

```mermaid
sequenceDiagram
  participant T as hrot-ig-export
  participant F as TerrainFolderWorld.ReadWorld
  participant X as SurfaceExport
  participant G as GroundExport
  T->>F: folder
  F->>F: parse, BaseFeatures.Expand (the runway becomes paved parts)
  T->>X: surfaces.geojson from world.Surfaces
  T->>G: ground (the band reads GroundHeightAt, hence BeyondGround with SeaLevel)
```

| piece | as built |
|---|---|
| why the band rose | ⚠ D-5 named the hills; 📐 the larger cause was the SUMO ground field (a terrain with roads attaches it): `arch-karst`'s band median was +20 m with an edge median of −36 m, more than the 25 m hills can do. Both are now scaled by how dry the edge is (0 at or under the sea, 1 from 3 m above) |
| band medians after | `arch-karst` −43 m · `arch-peleliu` −38 m · `arch-lipe` −38 m · composed −45 m (the sparse path had the same fault: +13 m before) |
| `seaLevel` | the highest stored level of the `sea` surfaces, or the sparse outer's sea; a sea surface with no stored level does not count. `ground.json` `band.seaLevel` (v2: on the `band` part), omitted on land, so a land manifest is byte-identical |
| `surfaces.geojson` | format `hrot-surfaces/1`, terrain frame, world order (later over earlier); `kind`, `label`, `water` + `level`, and on a runway's strip and pads `runway` + `runwayWidth`. No markings: HROT has none |
| Peleliu's runway | 12 m wide: OSM's way says `width=12`, `surface=gravel`; HROT's expansion paves it (`paved`) |
| roads need netconvert | the export recipe is `hrot-terrain-synth` → `hrot-terrain-import` → `hrot-ig-export all`, with SUMO's `netconvert` present (`scripts/install-sumo.sh`, or `HROT_SUMO_HOME`); without it the archipelago is composed with NO roads, now a `WARNING:` line (CE-5133, this terrain only) |

Rails: `GroundExportTests.CE5505_*` (a sea-edge world with a field at +20 m; a land world unchanged), `CE5506_*` (a runway read from a folder).

