# front-line — sources and licences

A real place: farmland south of Robotyne, Zaporizhzhia oblast, Ukraine — the box 47.41202 N 35.79727 E … 47.44944 N 35.85243 E
(4007 × 4006 m in UTM zone 36N, e0 713000, n0 5256900). Modern-front terrain, CE-13019 (R-4407);
design: `docs/designs/modern-front/DESIGN_Front_Line_Terrain.md`.

| layer | source | licence |
|---|---|---|
| roads, buildings, woods / windbreaks, water, walls (`roads/`, `buildings/`, `vegetation/`, `water/`, `walls/`, `trees/`) | © OpenStreetMap contributors — the OSM API 0.6 `map` call for the box + 200 m, fetched 2026-12-17 (the public Overpass servers were failing that day), through `hrot-terrain-osm --osm-file` | **ODbL 1.0** — https://www.openstreetmap.org/copyright. This input set is a derived database: it stays under the ODbL and must credit "© OpenStreetMap contributors" wherever it, or a terrain made from it, is published |
| heights (`heights/`) | Copernicus DEM GLO-30 (a surface model, 30 m), stored at its native 30 m (`scripts/input-set-native-heights.py`); the importer resamples to 1 m | free with attribution: "produced using Copernicus WorldDEM-30 © DLR e.V. 2010-2014 and © Airbus Defence and Space GmbH 2014-2018 provided under COPERNICUS by the European Union and ESA; all rights reserved" |
| earthworks (`ground/ground.geojson`) | AUTHORED by `scripts/front-line-fortify.py` along the OSM trench lines and windbreaks — not a record of real positions | HROT's own; the OSM geometry it follows is ODbL as above |
