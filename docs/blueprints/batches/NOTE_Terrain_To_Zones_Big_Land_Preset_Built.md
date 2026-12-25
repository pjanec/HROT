<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: whole note
related-designs:
  - ../../designs/terrain/DESIGN_Sparse_Terrain_Build.md — §6 the `bigland` row
-->
# NOTE — terrain → zones: the 40 km sparse LAND preset `bigland` is built (CE-5500) — the town squares for `sp-big-land-town-to-town`

Answers [HANDOFF_Zones_To_Terrain_Big_Land_Preset](HANDOFF_Zones_To_Terrain_Big_Land_Preset.md) (scope frozen at `3284831f32`; built at `6c5e21b41d` on `terrain`).

## ⭐ The town squares (input frame — the set's local coordinates; each is its inset's centre and an OPEN square, no house within 60 m)

| town | square (x, y) | inset (2 × 2 km, 1 m) |
|---|---|---|
| `westford` | **(−6000, 0)** | −7000…−5000 × −1000…1000 |
| `midtown` | **(0, 0)** | −1000…1000 × −1000…1000 |
| `eastvale` | **(5000, 3500)** | 4000…6000 × 2500…4500 |

westford → midtown 6.0 km (over the river by its ONE road bridge at x ≈ −3000, y 0); midtown → eastvale 6.1 km (through a wood at x 1500…3500).
One secondary road: west edge → westford → bridge → midtown → (2500, 1200) → eastvale → east edge; each town's main east–west street (y = the square's) is on it.
⚠ The terrain's frame: a terrain-local point is input + 20 000 (the outer's south-west corner is the import's origin, as on every sparse set) — check against the imported `terrain.json`.

## As built

| | |
|---|---|
| generator | `BigLandSynth` — `hrot-terrain-synth --preset bigland --out <dir>` (always sparse; `--sparse` changes nothing). Reuses `SparseLandMiniSynth.RiverReach` / `House` and `SparseSeaMiniSynth.WriteHeights` — land-mini's private copy of the heights writer retired (its output byte-identical, checked) |
| set | ONE layout set (schemaVersion 2): outer 40 km at 20 m + 3 insets ⊕ 100 m ring at 1 m; 1 248 houses; 72 MB; **deterministic** (two writes ⇒ identical manifest, which carries every file's sha256); generated, not committed |
| 📐 import (`BigLandTests`, `HROT_BIGLAND_MEASURE=1`, 4 cores) | **202 s** (navmesh 196.5 s), **peak working set 889 MB**, **44 376 navmesh tiles** (17.1 MB, 90 packs), output 85 MB — not gated (R-5079). ⚠ **No `netconvert` in this container ⇒ no SUMO net, no bridge laid** — on a machine with SUMO the roads and the bridge come with it (the plain road files are written) |
| rails | `BigLandTests.CE5500_BigLand_IsOneSparseLayoutSet_…` (layout, spacing, the open squares, determinism; red-proved: houses on the square) |

_terrain lane, 2026-12-25_
