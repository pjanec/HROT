#!/usr/bin/env python3
"""gen-beach-yard.py - assets/terrain/beach-yard: the smallest beach for a boat and a car (CE-5123).

400 x 560 m, one shoreline at y = 450: sand rising 1 : 12.5 to 3 m north of it, a sea bed falling 1 : 12.5 to 5 m deep south of it. Loads in under a second
(the coast terrain takes 24 - 62 s): feature development uses minimal data (CLAUDE.md). Local metres, X east, Y north, Z up."""
import json, os, struct

OUT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "assets", "terrain", "beach-yard")
W, H, SHORE, CELL, SLOPE, TILE = 400, 560, 450, 4, 0.08, 256


def height(y):
    return max(-5.0, min(3.0, SLOPE * (y - SHORE)))


os.makedirs(OUT, exist_ok=True)
cols, rows = W // CELL + 1, H // CELL + 1
with open(os.path.join(OUT, "beach-yard.heights"), "wb") as f:   # the HRTH store (TerrainHeightTiles.Write): one 256 x 256 tile, row by row from the south
    f.write(b"HRTH" + struct.pack("<3I3d3I", 1, cols, rows, 0.0, 0.0, float(CELL), TILE, 1, 1))
    for r in range(TILE):
        f.write(struct.pack(f"<{TILE}f", *([height(r * CELL)] * cols + [0.0] * (TILE - cols) if r < rows else [0.0] * TILE)))
with open(os.path.join(OUT, "terrain.json"), "w") as f:
    json.dump({"schemaVersion": 2, "origin": {"lat": 43.2538, "lon": 14.9877, "alt": 0.0}, "name": "beach-yard", "world": "beach-yard.world.geojson"}, f, indent=2)
    f.write("\n")
sea = [[0, 0], [W, 0], [W, SHORE], [0, SHORE], [0, 0]]
with open(os.path.join(OUT, "beach-yard.world.geojson"), "w") as f:
    json.dump({"type": "FeatureCollection",
               "hrot": {"schemaVersion": 1, "bounds": [0, 0, W, H], "groundZ": 0, "heightGrid": "beach-yard.heights",
                        "description": "The smallest beach for a boat and a car (scripts/gen-beach-yard.py): sand north of y 450, a sea to the south that deepens gently to 5 m."},
               "features": [{"type": "Feature", "properties": {"kind": "surface", "surface": "water", "label": "sea", "water": "sea", "level": 0},
                             "geometry": {"type": "Polygon", "coordinates": [sea]}}]}, f, indent=1)
    f.write("\n")
print("wrote", OUT)
