#!/usr/bin/env python3
"""Living City S1 (R-4453, CE-13302, PLAN_Living_City §6 D-14) — writes the small flat terrain `living-town` (assets/terrain/living-town/).

📄 docs/designs/city-life/DESIGN_Living_Town.md §3. Hand-authored like test-town (⛔ never edit test-town: 116 scenarios bake from it):
a flat 300 × 300 m world, a cross of streets through a 40 × 40 m square at (150, 150) and a loop road 95 m out — the 60 m ring round the
square crosses the cross 4 times (≥ 3, D-14); the four stations, a car park and two houses with garages, each with its bay / entrance toward a
street and ≥ 8 m of straight drive (D-6); a café POI on the square; filler houses. The underground garage is a SCENARIO ground feature
(`underground-garage`, like every buried feature) — its lot east of the square's south road is kept free.

Usage: python3 scripts/gen-living-town.py
"""
import json
import os
import shutil
import subprocess
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "assets", "terrain", "living-town")
BUILDINGS = os.path.join(ROOT, "assets", "buildings")

SIZE = 300.0
C = 150.0             # the square's centre
SQUARE = 20.0         # half its side
LOOP = 95.0           # the loop road's distance from the centre
STREET_W = 7.0        # 2 × 3.5 m lanes
DRIVE = 8.0           # D-6: ≥ 8 m of straight drive in front of a bay
KERB = STREET_W / 2

# ⭐ CE-13307 — the SUMO net: the SAME road graph through netconvert (the cqb-village-green recipe), placed by an anchor (AQ93 E1b, R-4052): net = terrain + ANCHOR
ANCHOR = (1000.0, 1000.0)


def netconvert():
    """The netconvert HROT uses: SUMO_HOME's, then PATH (scripts/install-sumo.sh). ⛔ None ⇒ the generator STOPS — never a silent road-less town (CE-5133)."""
    home = os.environ.get("SUMO_HOME")
    for cand in ([os.path.join(home, "bin", "netconvert")] if home else []) + [shutil.which("netconvert") or ""]:
        if cand and os.path.isfile(cand):
            return cand
    raise SystemExit("netconvert not found — install SUMO (scripts/install-sumo.sh); living-town needs its SUMO net (CE-13307)")


def write_net(dst, nodes, segs):
    """One lane each way with pavements on every street of the road graph; junctions where the graph has them."""
    degree = {}
    for s in segs:
        degree[s["startNodeId"]] = degree.get(s["startNodeId"], 0) + 1
        degree[s["endNodeId"]] = degree.get(s["endNodeId"], 0) + 1
    tmp = tempfile.mkdtemp()
    try:
        with open(os.path.join(tmp, "t.nod.xml"), "w", encoding="utf-8") as f:
            f.write("<nodes>\n")
            for n in nodes:
                x, y = n["position"]["x"], n["position"]["y"]
                kind = "dead_end" if degree.get(n["id"], 0) <= 1 else "priority"
                f.write(f'  <node id="n{n["id"]}" x="{x + ANCHOR[0]:.2f}" y="{y + ANCHOR[1]:.2f}" type="{kind}"/>\n')
            f.write("</nodes>\n")
        with open(os.path.join(tmp, "t.edg.xml"), "w", encoding="utf-8") as f:
            f.write("<edges>\n")
            for s in segs:
                a, b = s["startNodeId"], s["endNodeId"]
                for eid, fr, to in ((f"e{s['id']}", a, b), (f"e{s['id']}_r", b, a)):
                    f.write(f'  <edge id="{eid}" from="n{fr}" to="n{to}" numLanes="1" speed="13.89" width="3.5" sidewalkWidth="2.0" type="highway.residential"/>\n')
            f.write("</edges>\n")
        r = subprocess.run([netconvert(), "-n", os.path.join(tmp, "t.nod.xml"), "-e", os.path.join(tmp, "t.edg.xml"), "-o", dst,
                            "--offset.disable-normalization", "true", "--no-turnarounds", "true", "--crossings.guess", "true",
                            "--junctions.corner-detail", "8"], capture_output=True, text=True)
        if r.returncode != 0 or not os.path.isfile(dst):
            raise SystemExit("netconvert failed:\n" + r.stderr)
        # the generated header names the machine and the time: strip it so a regeneration is byte-identical
        text = open(dst, encoding="utf-8").read()
        i = text.find("<!-- generated on"); j = text.find("-->", i)
        if i >= 0 and j > i:
            text = text[:i] + text[j + 3:].lstrip("\n")
        open(dst, "w", encoding="utf-8", newline="\n").write(text)
    finally:
        shutil.rmtree(tmp, ignore_errors=True)


# the underground garage's lot (a scenario places the feature here): its deck 20 × 30 and its ~24 m ramp shaft east of it
UNDERGROUND_LOT = (215.0, 70.0, 290.0, 135.0)


def footprint(template):
    d = json.load(open(os.path.join(BUILDINGS, template + ".building.json")))
    xs = [p[0] for p in d["footprint"]]
    ys = [p[1] for p in d["footprint"]]
    return max(xs) - min(xs), max(ys) - min(ys)


# (label, template, x of the SW corner, kerb y the south wall faces) — every one with rotation 0: its south wall (bays, entrances) faces −y
SOUTH_KERB = C - LOOP + KERB            # north side of the south loop road (y = 55)
MID_KERB = C + KERB                     # north side of the east-west cross street (y = 150)
NORTH_KERB = C + LOOP + KERB            # north side of the north loop road (y = 245)

PLACEMENTS = [
    ("hospital",       "hospital",       62.0,  SOUTH_KERB),
    ("fire-station",   "fire-station",   170.0, SOUTH_KERB),
    ("news-station",   "news-station",   62.0,  MID_KERB),
    ("police-station", "police-station", 190.0, MID_KERB),
    ("car-park",       "car-park",       62.0,  NORTH_KERB),
    ("house-garage-1", "house-garage",   180.0, NORTH_KERB),
    ("house-garage-2", "house-garage",   205.0, NORTH_KERB),
    # filler — plain houses so the streets read as a town
    ("house-a", "house-2f", 100.0, NORTH_KERB),
    ("house-b", "shop-2f",  115.0, NORTH_KERB),
    ("house-c", "house-2f", 230.0, NORTH_KERB),
    ("shop-a",  "shop-2f",  100.0, MID_KERB),
    ("shop-b",  "shop-2f",  220.0, MID_KERB),
    ("house-d", "house-2f", 100.0, SOUTH_KERB),
    ("house-e", "house-2f", 115.0, SOUTH_KERB),
]


def rect(x0, y0, x1, y1):
    return [[x0, y0], [x1, y0], [x1, y1], [x0, y1], [x0, y0]]


def overlaps(a, b, margin=0.0):
    return a[0] < b[2] + margin and b[0] < a[2] + margin and a[1] < b[3] + margin and b[1] < a[3] + margin


def main():
    os.makedirs(OUT, exist_ok=True)
    features = []
    taken = []
    streets = [  # the road strips (AABBs) a building may not stand on
        (C - KERB, 0, C + KERB, SIZE), (0, C - KERB, SIZE, C + KERB),
        (C - LOOP - KERB, C - LOOP - KERB, C + LOOP + KERB, C - LOOP + KERB), (C - LOOP - KERB, C + LOOP - KERB, C + LOOP + KERB, C + LOOP + KERB),
        (C - LOOP - KERB, C - LOOP - KERB, C - LOOP + KERB, C + LOOP + KERB), (C + LOOP - KERB, C - LOOP - KERB, C + LOOP + KERB, C + LOOP + KERB),
    ]
    square = (C - SQUARE, C - SQUARE, C + SQUARE, C + SQUARE)
    for label, template, x, kerb in PLACEMENTS:
        w, d = footprint(template)
        y = kerb + DRIVE
        box = (x, y, x + w, y + d)
        assert box[2] <= SIZE and box[3] <= SIZE, f"{label} leaves the terrain: {box}"
        for s in streets:
            assert not overlaps(box, s), f"{label} stands on a street: {box} vs {s}"
        assert not overlaps(box, square, 2.0), f"{label} stands on the square"
        assert not overlaps(box, UNDERGROUND_LOT, 2.0), f"{label} stands on the underground garage's lot"
        for other, ob in taken:
            assert not overlaps(box, ob, 2.0), f"{label} overlaps {other}"
        taken.append((label, box))
        features.append({"type": "Feature", "properties": {"kind": "building", "template": template, "label": label, "rotation": 0},
                         "geometry": {"type": "Point", "coordinates": [x, y]}})
    features.append({"type": "Feature", "properties": {"kind": "surface", "surface": "paved", "label": "The Square"},
                     "geometry": {"type": "Polygon", "coordinates": [rect(*square)]}})
    # the café on the square — a `poi` (DESIGN_Terrain_From_OSM §16: poiKind Venue, tag amenity=cafe)
    features.append({"type": "Feature", "properties": {"kind": "poi", "poiKind": "Venue", "tag": "amenity=cafe", "name": "Café on the Square"},
                     "geometry": {"type": "Point", "coordinates": [C - 12.0, C + 12.0]}})
    world = {
        "type": "FeatureCollection",
        "hrot": {"schemaVersion": 1, "bounds": [0, 0, SIZE, SIZE], "groundZ": 0,
                 "description": "Living City S1 test town (CE-13302, PLAN_Living_City D-14; docs/designs/city-life/DESIGN_Living_Town.md §3): flat 300 x 300 m, "
                                "a cross of streets through a 40 x 40 m square at (150, 150) and a loop road 95 m out; a hospital, fire, police and news "
                                "station, a car park and two houses with garages, each with its bay toward a street; a cafe on the square; the underground "
                                "garage's lot (x 215-290, y 70-135) is kept free for a scenario's ground feature. Generated by scripts/gen-living-town.py. "
                                "Local metres, X east, Y north, Z up."},
        "features": features,
    }
    nodes, segs = [], []

    def node(x, y):
        for n in nodes:
            if abs(n["position"]["x"] - x) < 1e-6 and abs(n["position"]["y"] - y) < 1e-6:
                return n["id"]
        nodes.append({"id": len(nodes), "position": {"x": x, "y": y}})
        return nodes[-1]["id"]

    def seg(a, b):
        ia, ib = node(*a), node(*b)
        t = {"x": b[0] - a[0], "y": b[1] - a[1]}
        segs.append({"id": len(segs), "startNodeId": ia, "endNodeId": ib,
                     "controlPoints": {"p0": {"x": a[0], "y": a[1]}, "t0": t, "p1": {"x": b[0], "y": b[1]}, "t1": t},
                     "speedLimit": 13.9, "laneWidth": 3.5, "laneCount": 2})

    lo, hi = C - LOOP, C + LOOP
    # the cross, split at the loop and the centre so every crossing is a node
    for a, b in [((C, 0), (C, lo)), ((C, lo), (C, C)), ((C, C), (C, hi)), ((C, hi), (C, SIZE)),
                 ((0, C), (lo, C)), ((lo, C), (C, C)), ((C, C), (hi, C)), ((hi, C), (SIZE, C))]:
        seg(a, b)
    # the loop, split at the cross
    for a, b in [((lo, lo), (C, lo)), ((C, lo), (hi, lo)), ((hi, lo), (hi, C)), ((hi, C), (hi, hi)),
                 ((hi, hi), (C, hi)), ((C, hi), (lo, hi)), ((lo, hi), (lo, C)), ((lo, C), (lo, lo))]:
        seg(a, b)
    roads = {"$meta": {"docType": "Fdp.RoadNetwork", "schemaVersion": 1}, "nodes": nodes, "segments": segs, "metadata": {"worldBounds": {"min": {"x": 0, "y": 0}, "max": {"x": SIZE, "y": SIZE}}, "gridCellSize": 10.0}}
    terrain = {"schemaVersion": 2, "origin": {"lat": 50.0, "lon": 14.0, "alt": 0.0}, "name": "living-town",
               "roadNetworks": ["roads.json"], "world": "living-town.world.geojson",
               "sumoNet": {"file": "living-town.net.xml", "anchor": list(ANCHOR)}}   # ⭐ CE-13307

    def dump(name, doc):
        with open(os.path.join(OUT, name), "w", encoding="utf-8", newline="\n") as f:
            json.dump(doc, f, indent=1, ensure_ascii=False)
            f.write("\n")
        print("wrote", os.path.relpath(os.path.join(OUT, name), ROOT))

    dump("living-town.world.geojson", world)
    dump("roads.json", roads)
    dump("terrain.json", terrain)
    write_net(os.path.join(OUT, "living-town.net.xml"), nodes, segs)
    print("wrote", os.path.relpath(os.path.join(OUT, "living-town.net.xml"), ROOT))


if __name__ == "__main__":
    main()
