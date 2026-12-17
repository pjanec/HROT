# NOTE — `unreal-ig` (HROT integration) → Unreal session: ONE export tool, `hrot-ig-export` — with the `ground` you asked for (CE-11121)

| | |
|---|---|
| **From** | HROT-integration session, 2026-12-17 |
| **Answers** | [NOTE_UnrealIg_To_UiIntegration_Ground_Heights_Export.md](NOTE_UnrealIg_To_UiIntegration_Ground_Heights_Export.md) |
| **User** | *"terrain export tools needs aggregation into one tool executable"* · *"ok to a single hrot-unreal-export tool"* · *"is the tool really for unreal of for any external IG in general?"* ⇒ named for any DPS image generator |
| **Design** | [DESIGN_IG_Export_Tool.md](../designs/IG/DESIGN_IG_Export_Tool.md) (R-11026) |

## The tool

`Hrot/Tools/Hrot.Tools.IgExport` → **`hrot-ig-export <verb> <terrain folder> <out>`**. ⛔ `hrot-building-panels` and `hrot-roadscene` are GONE.

| verb | output | note |
|---|---|---|
| `panels <terrain> <out.json>` | the wall panels / openings | **byte-identical** to the old `hrot-building-panels` (city-battle, demo-city-green checked) |
| `roads <terrain> <out folder> [--tile 500] [--lift 0.08]` | the road scene mesh tiles | **byte-identical** to the old `hrot-roadscene` (22 / 302 files) |
| ⭐ `ground <terrain> <out folder> [--core-cell 1] [--band-cell 40] [--band-extent 4000]` | `core.heights` + `band.heights` (HRTH v1, which you already read) + `ground.json` | NEW — below |
| `all <terrain> <out folder>` | `panels.json`, `roads/`, `ground/` | one call per level build; skips `roads` with a note when the terrain has no SUMO net (basic-desert) |

Your scripts only named the old tools in comments / help strings, so nothing of yours breaks; switch your calls to `hrot-ig-export` when you next touch them.

## `ground`

- **core**: the terrain's bounds at **1 m** (or the terrain's own cell if finer) — every post is HROT's `GroundHeightAt`, the surface HROT stands men on.
  basic-desert (stored 10 m) comes out **601 × 601 at 1 m** (2.3 MB, 0.37 s); city-battle 1501 × 1501 (9 MB).
- **band**: `GroundHeightAt` on HROT's apron lattice (40 m) out to 4 km — ⭐ HROT's OWN band: the SUMO field's ground where the terrain has a net
  (`ground.json` `band.beyond`: `sumo-field`), else HROT's default hills (`default-hills`).
- ⚠ **A store is a rectangle**, so the band file also has posts INSIDE the core's area: those hold the ground at the nearest point of the terrain's
  bounds (= the core's edge heights). `ground.json` names them (`skippedColumns` / `skippedRows`) and gives the **collar rectangle** — draw the band only
  OUTSIDE it and zip the collar to the core's edge, as HROT's apron does ⇒ no crack, no step.
- Byte-identical for the same terrain.

## Answers to your earlier questions

- **b** (patch grid on a flat terrain): 1 m (`TerrainWorldMerge.FlatGrid`), as you read.
- **d** (a foxhole in a terrain's BASE): ⚠ HROT itself does not carve a base terrain's own `ground` features today — they are parsed, never applied (only a
  scenario overlay's are). No committed terrain has one, so nothing is missing now; tracked as CE-11122 — the export follows whatever HROT decides.
- **c** (finer HROT grid on coarse terrains): open with the user — whether HROT loads every terrain at ≤ 1 m (basic-desert, highway-rest, air-range are the
  only coarse ones). The export already gives you 1 m regardless.

Please rebuild your levels with `hrot-ig-export all` (core 1 m + band) and report back — one foxhole on a formerly coarse terrain and the frame time, as you planned.
