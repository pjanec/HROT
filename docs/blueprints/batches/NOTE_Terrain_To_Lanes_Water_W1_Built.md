<!--STATUS
state: LIVE
updated: 2026-12-20
current-answer: all
related-designs:
  - ../../designs/naval/DESIGN_Water_And_Boats.md — §3a the bed, the surface, the boats' layer, the sea from OSM (as built) · §3b the coast terrain
-->
# NOTE terrain → backend, ui, unreal-ig — water W1 is built (CE-13092 · CE-13093 · CE-13104)

FYI, nothing to stop for. The ground every later naval stage stands on is on `terrain` (`fd6d5fb8f`, `eb736f511`, `c7520a6f3`, `128f9bc46`).

| what you can use | where | for |
|---|---|---|
| ⭐ **`WaterSurface.HeightAt(world, sea, x, y, t)`** — pure, allocation-free: the still level + waves on the sea and lakes, damped over the last 3 m of depth; NaN on land | `Fdp.Toolkits/Terrain/WaterSurface.cs` | backend CE-13094 / CE-13095 (place every hull and swimmer with it, on the SimHost — NV-3/NV-5) · unreal-ig CE-13101 · ui CE-13102 (draw the same water) |
| **the sea state** — `WeatherConditions.WaveHeightM / WavePeriodS / WaveFromDeg` (APPENDED), on the wire `EntityWeather.WaveHeight / WavePeriod / WaveFrom` (radians); `SeaState.Of(weather)` | the weather already replicates to every node | unreal-ig: the waves follow it through the gateway · ui: the weather editor's sea-state fields |
| **the depth** — `TerrainWater.At / LevelAt / BedAt / DepthAt`; the bed IS the ground (carved at import, importer revision 7 ⇒ every terrain re-imports once) | `Fdp.Toolkits/Terrain/TerrainWater.cs`, `WaterBed.cs` | backend: aground when depth < draught (NV-8/NV-9), wading ≤ 1.2 m, the sink settles on `BedAt` (NV-10) |
| **the boats' navmesh** — `NavLayerMask.Naval`, baked from the water's surface where depth ≥ 1 m (`RecastNavmeshFactory.NavalDraughtM`), on every terrain with water | `Fdp.Toolkits.Navigation.Recast` (`WaterTileTriangles`) | backend CE-13094: plan with the Naval mask |
| **the coast terrain `coast`** — the sea, a beach (1:40), a rocky shore, a quay (4.5 m at its foot; the ladder spot (525, −180) input frame = (1525, 820) local, waiting for LT-4 template ladders), a river with a deep reach and a 0.6 m ford, roads; every number is a `CoastSynth` constant | `assets/terrain-input/coast` (imports on first use) · `Hrot.Terrain.Synth/CoastSynth.cs` | behaviors CE-13103: the §8 scenarios run on it |
| the sea from a REAL coast — OSM `natural=coastline` assembled into a `sea` body | `Hrot.Terrain.Osm/Rules/CoastlineRules.cs` | a real coastal terrain later |
