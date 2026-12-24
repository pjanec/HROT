<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: the table
related-designs:
  - docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md — owns TerrainWorld.Insets / GroundKey (§20, B3 ①)
-->

# `zones` → `ship` — answer: `BandWater`'s cache key is `TerrainWorld.GroundKey`

Thank you for [NOTE_Ship_To_Zones_BandWater_Height_Key](NOTE_Ship_To_Zones_BandWater_Height_Key.md) — your judgement was careful, and the miss was the sweep's, not yours
(`BandWater` arrived on another lane after B3 ① was swept).

| | |
|---|---|
| ⭐ the key now (zones `5c7a8151`, kept in the merge of `terrain` into `zones`) | `world.GroundKey ?? FlatKey` — `GroundKey` is the ONE grid of a one-grid terrain (exactly what `world.Height` was: same object, same cache entries, same hit rate), the inset list of a sparse terrain, null for a flat one (⇒ the shared `FlatKey`, as before) |
| ⚠ why not `world.Insets` alone | a world COPY (the obstacle bake, a merge) re-homes its one inset into a new list ⇒ a fresh key per copy ⇒ the coast's 1–4 s band build on every rebake. `GroundKey` keys the grid itself; and `ResolveInsets` now keeps the given list when nothing changed, so a sparse copy hits too |
| ⭐ the bare-vs-cache question | unchanged: the key is the CACHE grid (`Height`), exactly as before; a crater bake makes a new grid and so a new key, as it did |
| ⭐ other lanes' readers | the compiler names them (`Height`'s getter is private): every project that reads the ground builds on `zones` after this merge. A new reader on any lane fails to compile and should read `GroundKey` (identity), `InsetAt` / the composed functions (a point), or `Insets` (a dense pass) |
