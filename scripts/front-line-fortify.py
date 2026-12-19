#!/usr/bin/env python3
"""Author the fortifications of the modern-front terrain `front-line` (CE-13019, R-4407) into its import input set (CE-12020).

📄 docs/designs/modern-front/DESIGN_Front_Line_Terrain.md §3 (the layout and why), RESEARCH_Modern_Battlefield.md §"Fortifications moved…".

The place is real (OSM + Copernicus GLO-30, south of Robotyne, Zaporizhzhia oblast); the earthworks are authored on top as the terrain's OWN ground
features (input set ground/ground.geojson -> the importer -> world `ground` features, carved on load, R-11028), along the REAL lines:

  trench 1      the first line: a zig-zag trench (bays) 8 m north of the mapped trench / windbreak on the ridge (off the field track) (OSM barrier=ditch 1208601162 + 1263849772,
                joined along the windbreak east of the road); foxholes every 60 m, 7 m in front (north)
  strongpoint   every other OSM barrier=ditch inside the box, kept as mapped (the zig-zag cluster where the line crosses the Orikhiv-Tokmak road)
  at-ditch      an anti-tank ditch 450 m in front of trench 1 (the research's 300-600 m), offset from it and smoothed; a spoil berm 10 m behind it (south)
  trench 2      the second, older line ~1 km behind: along the diagonal windbreak at y ~ -1100 (where OSM maps a short ditch too)
  (every trench and foxhole is written with NO depth: the importer makes it a V-trench feature - the V, a 1 m board floor 1.5 m down, its
   fighting positions and climb links - DESIGN_Earthworks_V_Trench.md, R-4410; CE-12022)
  windbreaks    every NARROW wood (mean width < 40 m: a planted shelterbelt, OSM natural=wood) gets a shelterbelt density, 1000 trees / ha (3 x 3 m
                planting) instead of the forest default 115 (OSM gives none) - HROT hides a man in woods by density x depth (TerrainWoods), so at
                115 / ha a man 16 m inside a belt was seen at 300 m (the scenario's row 5); at 1000 he is hidden and one at its edge is still seen

Facing: the defence faces NORTH, toward Robotyne (the 2023 Russian first line south of the village).

    python scripts/front-line-fortify.py --osm <the box's OSM file> --input assets/terrain-input/front-line
    python scripts/input-set-native-heights.py assets/terrain-input/front-line --rehash-only     # (run by this script at the end)

Deterministic: the same OSM file gives the same ground.geojson. Coordinates are the input set's local metres (UTM zone + e0/n0 from its manifest).
"""
import argparse
import json
import math
import os
import subprocess
import sys
import xml.etree.ElementTree as ET

from pyproj import Transformer
from shapely.geometry import LineString, Point, Polygon, box
from shapely.ops import linemerge, unary_union

TRENCH1_WAYS = ["1208601162", "1263849772"]   # the long mapped line along the ridge windbreak, and its piece east of the road
TRENCH1_EAST_END = (1450.0, 300.0)            # the windbreak goes on east of the mapped piece (woods.geojson) — the line follows it
BAY, BAY_SWING = 30.0, 4.0                    # a trench is traversed: 30 m legs, 4 m either side of the line (research: 2023-style zig-zag)
FOXHOLE_EVERY, FOXHOLE_AHEAD = 60.0, 7.0
DUGOUT_EVERY = 5                              # every 5th foxhole of trench 1 is a DUGOUT: the same hole with a thin roof of branches / camouflage net
                                              #   over its end (HROT VT-6: hides a man from a drone above, stops nothing; user 2026-12-19: "go")
AT_AHEAD, BERM_AHEAD = 450.0, 440.0           # in front (north) of trench 1; the spoil berm on the defender's side of the ditch
TRENCH2_NEAR = (-200.0, -1100.0)             # a point on the diagonal windbreak the second line follows
EDGE = 30.0                                   # nothing within this of the terrain's edge
TRENCH1_SHIFT = 8.0                           # trench 1 is moved this far NORTH (toward the enemy) off the mapped line: the mapped ditch runs ON the
                                              #   field track beside the windbreak, and a V is cut away where a road corridor runs (42 % of it, measured
                                              #   2026-12-18); 8 m north it lies along the windbreak's forward edge (14 m left on roads = the crossings)
WINDBREAK_WIDTH, WINDBREAK_DENSITY = 40.0, 1000.0
BURNT_ALONG, BURNT_REACH, BURNT_DENSITY = (0.305, 0.513), 45.0, 150.0   # the burnt stretch of trench 1's windbreak (user 2026-12-18: "burnt wood/tree line"):
                                              #   the woods within BURNT_REACH m of trench 1 between these fractions of its length (~750 m, wood 13 -
                                              #   NOT row 5's belt), split off as their own wood, look "burnt", 150 standing dead trees / ha (bare
                                              #   trunks hide far less than a leafy belt: HROT's sight check must agree with the picture)   # a wood narrower than this (mean: 2 x area / perimeter) is a shelterbelt: trees / ha


def windbreaks(input_dir):
    """Give every narrow wood the shelterbelt density (idempotent; the rest keep theirs). Returns (count, hectares)."""
    path = os.path.join(input_dir, "vegetation", "woods.geojson")
    doc = json.load(open(path, encoding="utf-8"))
    n, ha = 0, 0.0
    for f in doc["features"]:
        g = Polygon(f["geometry"]["coordinates"][0], f["geometry"]["coordinates"][1:])
        if (f.get("properties") or {}).get("look") == "burnt": continue   # a burnt wood keeps its own density
        if 2 * g.area / max(g.length, 1e-9) < WINDBREAK_WIDTH:
            f.setdefault("properties", {})["density"] = WINDBREAK_DENSITY
            n += 1; ha += g.area / 1e4
    with open(path, "w", encoding="utf-8", newline="\n") as fo:
        json.dump(doc, fo, separators=(",", ":"))
    return n, ha


def burn(input_dir, line):
    """Split off the burnt stretch (BURNT_*) of the woods along <line> as their own woods, look "burnt" (idempotent: once a burnt wood exists, nothing).
    Returns (count, hectares)."""
    from shapely.ops import substring
    from shapely.geometry.polygon import orient
    path = os.path.join(input_dir, "vegetation", "woods.geojson")
    doc = json.load(open(path, encoding="utf-8"))
    def ring(r):   # the importer's rule: exterior counter-clockwise, holes clockwise (shapely's cuts come out either way)
        return [[round(x, 2), round(y, 2)] for x, y in r.coords]
    def oriented(pg):
        pg = orient(pg, 1.0)
        return {"type": "Polygon", "coordinates": [ring(pg.exterior)] + [ring(r) for r in pg.interiors]}
    if any((f.get("properties") or {}).get("look") == "burnt" for f in doc["features"]):
        for f in doc["features"]:   # (repairs a file an earlier run wrote clockwise)
            f["geometry"] = oriented(Polygon(f["geometry"]["coordinates"][0], f["geometry"]["coordinates"][1:]))
        with open(path, "w", encoding="utf-8", newline="\n") as fo:
            json.dump(doc, fo, separators=(",", ":"))
        b = [Polygon(f["geometry"]["coordinates"][0]) for f in doc["features"] if f["properties"].get("look") == "burnt"]
        return len(b), sum(x.area for x in b) / 1e4
    zone = substring(line, BURNT_ALONG[0], BURNT_ALONG[1], normalized=True).buffer(BURNT_REACH)
    out, n, ha = [], 0, 0.0
    for f in doc["features"]:
        g = Polygon(f["geometry"]["coordinates"][0], f["geometry"]["coordinates"][1:])
        if not g.intersects(zone): out.append(f); continue
        for part, burnt in ((g.difference(zone), False), (g.intersection(zone), True)):
            for pg in parts(part):
                if pg.geom_type != "Polygon" or pg.area < 20: continue
                props = dict(f.get("properties") or {})
                if burnt:
                    props["look"] = "burnt"; props["density"] = BURNT_DENSITY; n += 1; ha += pg.area / 1e4
                out.append({"type": "Feature", "properties": props, "geometry": oriented(pg)})
    doc["features"] = out
    with open(path, "w", encoding="utf-8", newline="\n") as fo:
        json.dump(doc, fo, separators=(",", ":"))
    return n, ha


def osm_lines(osm, project):
    root = ET.parse(osm).getroot()
    nodes = {n.get("id"): project(float(n.get("lon")), float(n.get("lat"))) for n in root.iter("node")}
    ways = {}
    for w in root.iter("way"):
        tags = {t.get("k"): t.get("v") for t in w.iter("tag")}
        pts = [nodes[n.get("ref")] for n in w.iter("nd") if n.get("ref") in nodes]
        if len(pts) >= 2:
            ways[w.get("id")] = (tags, pts)
    return ways


def zigzag(line, swing, leg):
    """A traversed trench along `line`: corners alternately `swing` m left / right of it every `leg` m."""
    n = max(2, int(line.length // leg) + 1)
    pts = []
    for i in range(n + 1):
        d = min(line.length, i * line.length / n)
        p = line.interpolate(d)
        q = line.interpolate(min(line.length, d + 0.5)) if d < line.length - 0.5 else line.interpolate(d)
        r = line.interpolate(max(0.0, d - 0.5))
        dx, dy = q.x - r.x, q.y - r.y
        L = math.hypot(dx, dy) or 1.0
        s = 0.0 if i in (0, n) else (swing if i % 2 else -swing)
        pts.append((round(p.x - dy / L * s, 2), round(p.y + dx / L * s, 2)))
    return pts


def feature(coords, mode, label, value=None, width=None, order=0, area=False):
    props = {"mode": mode, "label": label}
    if value is not None:
        props["value"] = value
    if width is not None:
        props["width"] = width
    if order:
        props["order"] = order
    geom = {"type": "Polygon", "coordinates": [coords + [coords[0]]]} if area else {"type": "LineString", "coordinates": coords}
    return {"type": "Feature", "geometry": geom, "properties": props}


def parts(geom):
    if geom.is_empty:
        return []
    return list(geom.geoms) if hasattr(geom, "geoms") else [geom]


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--osm", required=True)
    ap.add_argument("--input", required=True)
    a = ap.parse_args()

    m = json.load(open(os.path.join(a.input, "manifest.json"), encoding="utf-8"))
    utm = m["frame"]["utm"]
    epsg = (32600 if utm["hemisphere"] == "N" else 32700) + utm["zone"]
    tr = Transformer.from_crs(4326, epsg, always_xy=True)
    project = lambda lon, lat: tuple(v - o for v, o in zip(tr.transform(lon, lat), (utm["e0"], utm["n0"])))
    x0, y0, x1, y1 = m["bounds"]
    inner = box(x0 + EDGE, y0 + EDGE, x1 - EDGE, y1 - EDGE)
    ways = osm_lines(a.osm, project)
    ditches = {i: LineString(p) for i, (t, p) in ways.items() if t.get("barrier") == "ditch"}
    feats = []

    # trench 1 — the mapped ridge line, joined across the road and carried on east along the windbreak
    t1 = [ditches[i] for i in TRENCH1_WAYS]
    west, east = t1[0], t1[1]
    if west.coords[0][0] > west.coords[-1][0]:
        west = LineString(list(west.coords)[::-1])
    if east.coords[0][0] > east.coords[-1][0]:
        east = LineString(list(east.coords)[::-1])
    main_line = LineString(list(west.coords) + list(east.coords) + [TRENCH1_EAST_END]).intersection(inner)
    main_line = max(parts(main_line), key=lambda g: g.length)
    main_line = max(parts(main_line.offset_curve(TRENCH1_SHIFT)), key=lambda g: g.length)   # + = left of west->east = north (TRENCH1_SHIFT)
    feats.append(feature(zigzag(main_line, BAY_SWING, BAY), "ditch", "trench 1", order=3))
    d, k = FOXHOLE_EVERY / 2, 1
    while d < main_line.length:
        p, q = main_line.interpolate(d - 1), main_line.interpolate(d + 1)
        dx, dy = q.x - p.x, q.y - p.y
        L = math.hypot(dx, dy) or 1.0
        nx, ny = -dy / L * FOXHOLE_AHEAD, dx / L * FOXHOLE_AHEAD            # left of west->east = north
        feats.append(feature([(round(p.x + nx, 2), round(p.y + ny, 2)), (round(q.x + nx, 2), round(q.y + ny, 2))], "dugout" if k % DUGOUT_EVERY == 0 else "foxhole",
                             f"{'dugout' if k % DUGOUT_EVERY == 0 else 'foxhole'} 1-{k}", order=4))
        d += FOXHOLE_EVERY
        k += 1

    # the strongpoint — every other mapped ditch in the box, as mapped (≥ 20 m; the short stubs are mapping noise)
    k = 1
    for i in sorted(ditches, key=int):
        if i in TRENCH1_WAYS:
            continue
        for g in parts(ditches[i].intersection(inner)):
            if g.length >= 20 and not g.within(Point(TRENCH2_NEAR).buffer(400)):
                feats.append(feature([(round(x, 2), round(y, 2)) for x, y in g.coords], "ditch", f"strongpoint {k} (osm {i})", order=3))
                k += 1

    # the anti-tank ditch and its spoil berm, in front of trench 1
    for dist, mode, label, order in ((AT_AHEAD, "at-ditch", "anti-tank ditch", 1), (BERM_AHEAD, "berm", "spoil berm", 2)):
        off = main_line.offset_curve(dist, join_style="round").simplify(25)
        for g in sorted(parts(off.intersection(inner)), key=lambda g: g.coords[0][0]):
            if g.length >= 50:
                feats.append(feature([(round(x, 2), round(y, 2)) for x, y in g.coords], mode, label, order=order))

    # trench 2 — the older line along the diagonal windbreak behind (its centre line from the wood polygon, 8 m on its north side)
    woods = json.load(open(os.path.join(a.input, "vegetation", "woods.geojson"), encoding="utf-8"))["features"]
    polys = [Polygon(f["geometry"]["coordinates"][0]) for f in woods]
    wb = min(polys, key=lambda q: q.distance(Point(TRENCH2_NEAR)))
    if wb.distance(Point(TRENCH2_NEAR)) > 60:
        sys.exit(f"no windbreak within 60 m of {TRENCH2_NEAR} - has the OSM data changed?")
    rect = list(wb.minimum_rotated_rectangle.exterior.coords)[:4]
    e = sorted(((rect[i], rect[(i + 1) % 4]) for i in range(4)), key=lambda s: -math.dist(*s))
    (a0, a1), (b0, b1) = e[0], e[1]
    axis = LineString([((a0[0] + b1[0]) / 2, (a0[1] + b1[1]) / 2), ((a1[0] + b0[0]) / 2, (a1[1] + b0[1]) / 2)])
    if axis.coords[0][0] > axis.coords[-1][0]:
        axis = LineString(list(axis.coords)[::-1])
    half = min(math.dist(a0, b1), math.dist(a1, b0)) / 2
    t2 = axis.offset_curve(half + 8).intersection(inner)
    t2 = max(parts(t2), key=lambda g: g.length)
    feats.append(feature(zigzag(t2, BAY_SWING, BAY), "ditch", "trench 2", order=3))

    out = os.path.join(a.input, "ground")
    os.makedirs(out, exist_ok=True)
    doc = {"type": "FeatureCollection",
           "$comment": "Authored by scripts/front-line-fortify.py (CE-13019 / CE-12020) - docs/designs/modern-front/DESIGN_Front_Line_Terrain.md §3. "
                       "Local metres of this input set; modes as the world's `ground` features (carved on load, R-11028).",
           "features": feats}
    with open(os.path.join(out, "ground.geojson"), "w", encoding="utf-8", newline="\n") as f:
        json.dump(doc, f, indent=1)
        f.write("\n")
    kinds = {}
    for f in feats:
        kinds[f["properties"]["mode"]] = kinds.get(f["properties"]["mode"], 0) + 1
    print(f"ground.geojson: {len(feats)} features {kinds}; trench 1 {main_line.length:.0f} m, trench 2 {t2.length:.0f} m")
    bn, bha = burn(a.input, main_line)
    print(f"woods.geojson: {bn} burnt woods ({bha:.1f} ha) along trench 1 at {BURNT_DENSITY:.0f} trees / ha")
    wn, wha = windbreaks(a.input)
    print(f"woods.geojson: {wn} windbreaks ({wha:.1f} ha) at {WINDBREAK_DENSITY:.0f} trees / ha")
    subprocess.check_call([sys.executable, os.path.join(os.path.dirname(os.path.abspath(__file__)), "input-set-native-heights.py"), a.input, "--rehash-only"])


if __name__ == "__main__":
    main()
