<!--STATUS
state: HISTORICAL — ✅ BUILT 2026-12-27 (CE-5507: `ebced61800`, rail fix `3f3bb57d58`; smoke 77/77)
updated: 2026-12-27
current-answer: the as-built is in DESIGN_Map_3D_Mode §6ad-2 (the R-5081 bullet) and DESIGN_IG_Export_Tool D-7 / §7.2 — read those, not this plan
stale-below: nothing
related-designs:
  - ../DESIGN_Map_3D_Mode.md — §6ad-2 OWNS the band beyond a terrain (BeyondGround, the apron mesh); R-5081 is its last bullet
  - ../designs/IG/DESIGN_IG_Export_Tool.md — D-5 (CE-5505, sea edge), D-7 (this change, the export half)
  - ../designs/terrain/DESIGN_Sparse_Terrain_Build.md — the coarse outer ground + insets this removes the band from
  - ../designs/terrain/DESIGN_Archipelago_Showcase.md — the island terrains (sea edges) and the composed sparse archipelago
-->
# RESUME — the invented band beyond a terrain, only where it belongs (`CE-5507`, ruling `R-5081`)

✅ **DONE `2026-12-27`.** §2's answer: a sea edge KEEPS its apron — without it HROT's 3-D view past the edge is empty sky. Found on the way: the sea apron is drawn as grass with no water over it — CE-5508 (ui).

⭐ For a session that builds this. **Lane: `terrain`** (branch `terrain`). Written at `terrain` after `134253bd53`. Ids: tracker block CE-5500…5999 (next
free after CE-5507: **CE-5508**), rulings R-5000…5999 (next free: **R-5082**). Read `docs/blueprints/RULINGS.md` first (RULE ZERO), then this.

## 1. The ruling (R-5081, user `2026-12-27`)

🔒 *"It was meant for adding some fake terrain around little test terrains and this is the only meaningful use case for it"* · *"yes, write the ruling. Do not build"*.

| terrain | the ground beyond its edge — TARGET | today (measured `2026-12-27`) |
|---|---|---|
| dense (one grid), DRY edge — the test terrains, `coast`'s land side | ⭐ unchanged: edge + 25 m hills (+ SUMO field) out to 4 km | the same |
| dense, SEA edge — `arch-karst`, `arch-peleliu`, `arch-lipe` | ⭐ nothing invented: the edge's depth held; the sea goes on to the horizon | since CE-5505 (`fde8fec622`): the hills and field fade out under the sea ⇒ a flat 4 km strip at the edge depth — heights already right; ⚠ whether it should still be DRAWN / EXPORTED is §2's question |
| ⭐ with a coarse OUTER (insets) — `bigland`, `opensea`, `archipelago` | ⭐ **no band**: the outer is the end of the world; a height query past it holds the outer's edge | a 4 km band round the 20–40 km outer: drawn, queried, exported |

## 2. Measure FIRST (one question decides the sea-edge case)

⛔ Not measured: **does HROT's own 3-D view draw sea to the horizon past a dense terrain's sea edge WITHOUT the apron?** Open `arch-karst` in the 3-D map
(`xvfb-run -a`, a frame rail's `HROT_RAIL_SHOTS`), look past the edge, then the same with the apron removed for a sea edge.

- ✅ sea to the horizon ⇒ a sea edge gets NO apron (drawn nor exported; `ground.json` says `"beyond": "open-sea"` + `seaLevel`).
- ⛔ a visible edge / void ⇒ keep the flat apron at the edge depth (what CE-5505 already gives) and keep exporting it with `seaLevel` (D-5 as built). Say which in the design.

⭐ The OUTER case does not depend on this — build it either way.

## 3. The change — every site (graph + grep, `2026-12-27`)

| site | today | target |
|---|---|---|
| `FDP/Toolkits/Fdp.Toolkits/Terrain/TerrainWorld.cs:377` `OuterHeightAt`, the `!outer.Covers` branch (:379–383) | `BeyondGround.HeightAt` past the outer | hold the outer's edge: `outer.Grid.Sample(ox, oy)` |
| `TerrainWorldMesh.Chunks.cs:355` `BuildChunkOutside`, `set == cs.Outer` (:360) | `ApronAround(… ApronDefaultExtent …, collarOnly: false)` — a 4 km band | no band past the outer (an empty mesh, or only what closes the horizon — see the skirt note at :363 for the crack it avoided) |
| `TerrainWorldQuery.cs:404` — `BuildApron` into the drawn soup | the dense path; check what a sparse world gets here | consistent with the row above |
| `TerrainWorldMesh.cs:347` `BuildApron` (dense) | always | unchanged for a dry edge; §2 decides a sea edge |
| `GroundExport.cs:152–156` `Parts` (sparse) | adds a `band` part round the outer | no `band` part; the outer is the last part, its `over` = none. `PartsManifest` says `"beyond": "edge-held"` (+ `seaLevel` when the outer has a sea) |
| `GroundExport.cs:62` `Band` / `:194` `Manifest` (dense) | always a band | §2 decides a sea edge |
| `Hrot/Tools/Hrot.Tools.IgExport/GroundVerb.cs` `WriteParts` | writes every part | follows `Parts` |
| `BeyondGround.HeightAt` (`BeyondGround.cs:102`) | CE-5505's dry-scaled hills | ⛔ keep — it is still the dense land rule |

⚠ Also search for every other reader of `ApronDefaultExtent`, `BuildApron`, `ApronAround` (`scripts/cbm.sh search_graph` + grep) before changing — an absence claim needs both.

## 4. Rails and gates

| rail | asserts | red-prove by |
|---|---|---|
| dense dry-edge band unchanged | `GroundExport.Band` + `BuildApron` bytes on a land test terrain equal today's (pin a hash) | change the hills |
| sparse: no band past the outer | `GroundExport.Parts` on a small synthetic sparse world has no `band` part; `GroundHeightAt` 2 km past the outer = the outer's edge height | restore the `BeyondGround` call |
| sparse: nothing drawn past the outer | `BuildChunkOutside(outer)` gives no triangle beyond the outer's collar | restore `ApronAround` |
| sea edge (per §2) | the chosen form | — |

⭐ **Gates** (proportionate: drawing + export + a beyond-the-world height): the touched test classes; `Fdp.Toolkits.Tests` filter Terrain (with `HROT_PARALLEL_SIM=1`
`HROT_READ_CHECK=1`); `TerrainHeightTests.Beyond_*`; **`xvfb-run -a`** `Map3DFrameRail` (display-only rails skip silently otherwise); `Hrot.Tools.IgExport.Tests`
(⚠ `Panels_AndRoads_WriteTheBytesTheRetiredToolsWrote` is red at base `96eb231178` — not yours). ⭐ Scenarios: `scripts/scenario-regression.sh ar-loads
sp-two-insets-stand` (sparse; small) + `ar-speedboat-between-towers` (sea edge), then `--smoke` once before hand-back (R-4443). ⚠ Known pre-existing reds:
four `Fdp.Toolkits` terrain rails that need never-imported terrains (`vltava-reach`, `sparse-sea-mini`, `te-osm-bridge`, `Stechovice`).

## 5. Hand-back

- ⭐ Fold the as-built into `DESIGN_Map_3D_Mode` §6ad-2 (the R-5081 bullet → built) and `DESIGN_IG_Export_Tool` D-7 + §7.1; tick `CE-5507`.
- ⭐⭐ **A NOTE to unreal-ig before or with the push** (`docs/blueprints/batches/NOTE_Terrain_To_UnrealIg_No_Band_Past_The_Outer.md`): their v2 reader expects a
  `band` part today (`ground.json` schemaVersion 2) — say it is gone for terrains with insets, what `beyond` says instead, and the sea-edge outcome of §2.
- ⭐ The 3-D drawing is ui's area (cross-lane edit — say so in the commit).
