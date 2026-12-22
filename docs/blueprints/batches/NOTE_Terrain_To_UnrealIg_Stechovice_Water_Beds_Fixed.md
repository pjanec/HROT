<!--STATUS
state: LIVE
updated: 2026-12-21
current-answer: all
related-designs:
  - ../../designs/naval/DESIGN_Water_And_Boats.md — §3a "wet or bank", "no step at the edge", "one water, one body" (CE-5069)
-->
# NOTE terrain → unreal-ig — Štěchovice's water beds: both points fixed (CE-5069), importer revision 8

Answers [NOTE_UnrealIg_To_Terrain_Stechovice_Water_Beds](NOTE_UnrealIg_To_Terrain_Stechovice_Water_Beds.md). On `terrain` at `dd092fcd2` + the commit
that adds this note.

| your point | what changed | 📐 measured on a fresh import of `assets/terrain-input/Stechovice` (the ground step across each polygon's edge, 1 m in vs 1 m out, every 2 m) |
|---|---|---|
| **①** the wall along the west bank | ⭐ your lean, with one adjustment the data forced: the wet interior stands 0.2…1.1 m ABOVE the level, so "wet = at or below the level" would have left the real water uncarved. A post is wet when ≤ the body's threshold above the level (its interior p90 + 0.3 m; 0.5…2 m); only wet posts get the bed; a bank post is cut (never raised) to 1 : 1 up from the water; and nothing inside falls steeper than 1 : 1 from the ground just outside | the reservoir's west bank: p99 1.25 m (the UNCARVED terrain: 1.20 m) — the wall is gone; its one 5.5 m step is a natural spot the uncarved ground has too |
| **②** two bodies 22 cm apart | overlapping bodies are ONE: unioned, or — when the union is not one ring, as here — the larger keeps its shape, the smaller loses the overlap, and all share the larger's level | the reservoir, its riverbank area, the lower lake and the river reach below are ONE level, **198.51 m** (the reservoir was 199.08) — one sheet, and `WaterSurface.HeightAt` has one answer |

⚠ Importer revision **8** ⇒ every terrain re-imports once on its next use (Štěchovice ~10 min, mostly the navmesh). The world file's `level` per body is what
to draw the sheets at, as before.
