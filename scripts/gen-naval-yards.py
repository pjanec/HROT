#!/usr/bin/env python3
"""gen-naval-yards.py - the smallest naval terrains: feature development uses minimal data (CLAUDE.md). Local metres, X east, Y north, Z up.

beach-yard   (CE-5123)  400 x 560 m: one shoreline at y 450, sand rising 1 : 12.5 to 3 m north of it, a sea bed falling 1 : 12.5 to 5 m deep south of it
beach-deep   (CE-19048) 400 x 1000 m: the same beach with its shoreline at y 600, falling on to 25 m deep: room for a submarine to lie dived 330 m off it
harbour-yard (CE-5132)  500 x 1100 m: a basin 15 m deep, a quay 2 m above the water along y 1000"""
import json, os, struct

ROOT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "assets", "terrain")
TILE = 256


def terrain(name, w, h, cell, shore, height, description):
    out = os.path.join(ROOT, name)
    os.makedirs(out, exist_ok=True)
    cols, rows = w // cell + 1, h // cell + 1
    tx, ty = (cols + TILE - 1) // TILE, (rows + TILE - 1) // TILE
    with open(os.path.join(out, name + ".heights"), "wb") as f:   # the HRTH store (TerrainHeightTiles.Write): whole 256 x 256 tiles, row by row from the south
        f.write(b"HRTH" + struct.pack("<3I3d3I", 1, cols, rows, 0.0, 0.0, float(cell), TILE, tx, ty))
        for j in range(ty):
            for i in range(tx):
                n = max(0, min(TILE, cols - i * TILE))
                for r in range(j * TILE, (j + 1) * TILE):
                    f.write(struct.pack(f"<{TILE}f", *([height(r * cell)] * n + [0.0] * (TILE - n) if r < rows else [0.0] * TILE)))
    with open(os.path.join(out, "terrain.json"), "w") as f:
        json.dump({"schemaVersion": 2, "origin": {"lat": 43.2538, "lon": 14.9877, "alt": 0.0}, "name": name, "world": name + ".world.geojson"}, f, indent=2)
        f.write("\n")
    sea = [[0, 0], [w, 0], [w, shore], [0, shore], [0, 0]]
    with open(os.path.join(out, name + ".world.geojson"), "w") as f:
        json.dump({"type": "FeatureCollection",
                   "hrot": {"schemaVersion": 1, "bounds": [0, 0, w, h], "groundZ": 0, "heightGrid": name + ".heights", "description": description},
                   "features": [{"type": "Feature", "properties": {"kind": "surface", "surface": "water", "label": "sea", "water": "sea", "level": 0},
                                 "geometry": {"type": "Polygon", "coordinates": [sea]}}]}, f, indent=1)
        f.write("\n")
    print("wrote", out)


terrain("beach-yard", 400, 560, 4, 450, lambda y: max(-5.0, min(3.0, 0.08 * (y - 450))),
        "The smallest beach for a boat and a car (scripts/gen-naval-yards.py): sand north of y 450, a sea to the south that deepens gently to 5 m.")
terrain("beach-deep", 400, 1000, 4, 600, lambda y: max(-25.0, min(3.0, 0.08 * (y - 600))),
        "The smallest beach a submarine can lie dived off (scripts/gen-naval-yards.py): beach-yard's sand north of y 600, a sea to the south that deepens gently to 25 m.")
terrain("harbour-yard", 500, 1100, 2, 1000, lambda y: 2.0 if y >= 1000 else -15.0,
        "The smallest harbour for a big ship (scripts/gen-naval-yards.py): a basin 15 m deep, a quay 2 m above the water along y 1000.")
