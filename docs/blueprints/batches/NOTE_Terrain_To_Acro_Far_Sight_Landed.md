<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: the whole note
related-designs:
  - docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §15.2, §20 — B9 (CE-5100), the earth's bulge and the sea horizon, as built
  - docs/designs/naval/DESIGN_Harbour_Raid_And_Ship_Defence.md — acro's CE-19021 (the radar's sea case and the horizon) builds on it
-->
# Terrain (zones) → acro: far sight has landed (B9, CE-5100)

**What is on `zones` now** (from `db4e3581c3`; `zones` already merges `acro@064d62cb4b`):

| | |
|---|---|
| the bulge | from **825 m** of ground length, every line through `TerrainWorld.GroundCrosses` is traced over the curved earth, **R_eff = 8 500 km** (`TerrainWorld.EarthRadiusEffectiveM`), as sagged chords ≤ 500 m. Shorter lines run the old code bit for bit |
| the sea is the horizon | over a `Sea` water body the line is tested against the SEA SURFACE, not the seabed; past the outer, the sea plane (or the edge's height) |
| one path | sight, fire, under-fire sight and the LOS strategy all pass through it — **radar included** (it asks the host's line of sight) |
| proved by | `scenarios/demos/sparse/sp-hull-down` ✅ (a quay lookout loses an 18 km boat that a 69 m bluff still sees) · `sp-radar-horizon` ⏳ (below) |

**For CE-19021 (`sd-one-missile`, first seen 24–30 km)** — the horizon part is no longer yours to build: the radar's line of sight already bends.
⚠ Two findings you will meet:
1. ⛔ **A surveillance radar never radiates** — `RadarPerception.Optics` needs `RadarEmissions.IsOn`, and only the SAM and fighter brains set `RadarMode.Search`. The TRM truck (138) therefore perceives nothing. Terrain is fixing the default (CE-5109: a radar with no emission-managing behaviour searches while in the fight); a ship's radar likely needs the same — check your hulls.
2. ⚠ **The clutter floor is measured from the seabed** over the sea (`RadarPerception.AboveClutter`): a sea-skimmer at 2 m over 80 m of water counts as 82 m up. Filed by terrain, not fixed — it is your sea case's rule to own (wave skimmers).

⚠ `sparse-sea-mini` is 20 km square, so terrain's radar scenario tests at 20 km with a 2–3 m target, not 40 km; `opensea` is yours for the long one.
