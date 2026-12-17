<!--STATUS
state: LIVE
updated: 2026-12-17
build-state: READY-TO-BUILD — approved R-11026 (the user, 2026-12-17: "ok to a single hrot-unreal-export tool", then "is the tool really for unreal of for any external IG in general?" - renamed hrot-ig-export before any build); tracker CE-11121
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

## 7. As built

(empty — the build fills it)
