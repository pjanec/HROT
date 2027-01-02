#!/usr/bin/env python3
"""demo-city-green — demo-city with city parks and urban greenery (user, 2026-12-11: "i just need some parks in big empty areas (needs
walking paths there) and some vegetation in other areas so the city does not look so empty and looks real").

    python scripts/demo-city-green.py [--out assets/terrain/demo-city-green] [--seed 11]

Writes a NEW terrain beside demo-city (28 scenarios keep the original, some rely on its open sight lines); demo-city's roads, houses and
data buildings are copied unchanged, the greenery is ADDED, all of it as HROT terrain data so HROT and Unreal show the same world:

  park paths   pedestrian-only edges appended to the SUMO net (Sim.Scene draws them in HROT and, through `hrot-ig-export roads`, in Unreal);
               every existing lane / junction stays byte-identical (a netconvert round trip moved 9 lanes - measured)
  trees        kind "tree" Points: lone trees (a trunk in the sim: sight, cover, a navmesh obstacle); park alleys, clumps,
               street trees, garden trees
  shrubs       surface "scrub" polygons (low brush, walked through and seen over): hedges, shrub beds
  benches      kind "poi" Points (DwellSpot, amenity=bench: facing, capacity) in the parks - people sit on them (CE-13480)
  venues       kind "poi" Points (Venue: cafes, shops) on the street side of some houses - where trips go
  lawns        surface "open" polygons (drawn as grass)
  water        surface "water" polygon (a park pond)

The layout follows the Central European city park and street (research, 2026-12-11): a perimeter walk with an avenue of lime /
plane / chestnut, diagonal paths to a central round, lawns with free-standing clumps, a pond in the landscape park, shrub beds at
the edges; street trees in a planting strip beside the pavement every ~11 m; garden trees and hedges behind the houses.

Kept clear: the uf-car-shootout street (no new object within 110 m of the fight or on its street), every lane / junction / house.
"""
import argparse, json, math, os, random, re, shutil, sys
import xml.etree.ElementTree as ET

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from greenery import Site, Out, append_footways, lanes_of, footprints, ellipse, offset_line, along, densify, in_poly   # noqa: E402

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
SRC = os.path.join(REPO, "assets", "terrain", "demo-city")
ANCHOR = (2200.0, 2200.0)
BOUNDS = (0.0, 0.0, 800.0, 800.0)
FIGHT = (517.0, 400.0, 110.0)                 # uf-car-shootout: the cars at x 470-564, y 392-408 -> nothing new within 110 m
FIGHT_STREET = (380.0, 370.0, 680.0, 430.0)   # ... nor on its street and kerbs

# the parks: block interiors (between the pavements' outer edges, measured from the net) - the empty blocks of the 800 m box
PARKS = [
    # name, x0, y0, x1, y1, style
    ("park-west", 165.0, 415.0, 385.0, 635.0, "landscape"),   # the large empty block north-west of the fight street: a landscape park with a pond
    ("park-south", 165.0, 18.0, 385.0, 135.0, "square"),      # the strip south of the 150 street, west
    ("park-north", 165.0, 665.0, 385.0, 790.0, "square"),     # the strip north of the 650 street, west
    ("park-villa", 165.0, 165.0, 385.0, 385.0, "villa"),      # the empty block south-west of the fight street, a lone building in its middle
]
# small woods (surface forest - they hide units) only far from the fight (> 300 m): demo-city's west column and the far corners
WOODS = [(60.0, 560.0, 38.0, 26.0, 0.3), (55.0, 250.0, 30.0, 40.0, 1.1), (730.0, 745.0, 34.0, 22.0, 0.2), (70.0, 60.0, 30.0, 22.0, 0.7)]


def keep_out(p):
    """uf-car-shootout: nothing new within 110 m of the fight, nor on its street."""
    if math.hypot(p[0] - FIGHT[0], p[1] - FIGHT[1]) < FIGHT[2]: return True
    sx0, sy0, sx1, sy1 = FIGHT_STREET
    return sx0 <= p[0] <= sx1 and sy0 <= p[1] <= sy1


def park(o, name, x0, y0, x1, y1, style, ponds):
    rng = o.rng
    W, H = x1 - x0, y1 - y0
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    inset = 7.0
    loop = [(x0 + inset, y0 + inset), (x1 - inset, y0 + inset), (x1 - inset, y1 - inset), (x0 + inset, y1 - inset), (x0 + inset, y0 + inset)]
    # 1. paths: the perimeter walk, paths from the corners to a central round (r 14 m) - straight in a square, curving in a landscape
    #    park; in a villa park the round is a walk round the building at its middle
    o.path(loop, 3.5)
    inner = [h for h in o.site.houses if all(x0 < q[0] < x1 and y0 < q[1] < y1 for q in h)]
    if inner:
        bx0 = min(q[0] for h in inner for q in h) - 10; bx1 = max(q[0] for h in inner for q in h) + 10
        by0 = min(q[1] for h in inner for q in h) - 10; by1 = max(q[1] for h in inner for q in h) + 10
        ring_pts = [(bx0, by0), (bx1, by0), (bx1, by1), (bx0, by1), (bx0, by0)]
        o.path(ring_pts, 3.5); targets = ring_pts[:4]; r0 = 0.0
        cx, cy = (bx0 + bx1) / 2, (by0 + by1) / 2
    else:
        r0 = 14.0
        o.path(ellipse(cx, cy, r0, r0, 32) + [ellipse(cx, cy, r0, r0, 32)[0]], 4.0)
        targets = [(cx + (ax - cx) * r0 / math.hypot(cx - ax, cy - ay), cy + (ay - cy) * r0 / math.hypot(cx - ax, cy - ay)) for ax, ay in loop[:4]]
    spokes = []
    for (ax, ay), t in zip(loop[:4], targets):
        if style == "landscape":   # a gentle S: a quadratic curve bowed 22 m to one side
            mx, my = (ax + t[0]) / 2, (ay + t[1]) / 2; dx, dy = t[0] - ax, t[1] - ay; L = math.hypot(dx, dy) or 1
            sgn = 1 if rng.random() < 0.5 else -1
            c = (mx - dy / L * 22 * sgn, my + dx / L * 22 * sgn)
            pts = [((1 - u) ** 2 * ax + 2 * (1 - u) * u * c[0] + u * u * t[0], (1 - u) ** 2 * ay + 2 * (1 - u) * u * c[1] + u * u * t[1]) for u in (k / 16 for k in range(17))]
        else:
            pts = [(ax, ay), t]
        o.path(pts, 3.0); spokes.append(pts)
    if style == "square":
        o.path([(cx, y0 + inset), (cx, cy - r0)], 3.0); o.path([(cx, cy + r0), (cx, y1 - inset)], 3.0)
    # 4. a pond (landscape park), off centre in its largest lawn
    if style == "landscape":   # the first spot in the lawns where a 26 x 16 m pond and its bank clear every path and tree
        for fx, fy in ((-0.30, 0.0), (0.30, 0.0), (0.0, 0.30), (0.0, -0.30), (-0.25, 0.25), (0.25, -0.25), (-0.25, -0.25), (0.25, 0.25)):
            px, py = cx + W * fx, cy + H * fy
            pond = ellipse(px, py, 24, 14, 28, rot=0.4, jitter=0.10, rng=rng)
            bank = ellipse(px, py, 29, 19, 28, rot=0.4)
            if not all(o.site.free(q, road=3.0, house=5.0, path=1.5) for q in bank): continue
            o.surface("water", pond, check=False)
            ponds.append((px, py))
            o.site.mark_path(pond + [pond[0]], 2.5)
            for q in along(ellipse(px, py, 32, 22, 30, rot=0.4) + [ellipse(px, py, 32, 22, 30, rot=0.4)[0]], 7.0):
                if rng.random() < 0.55: o.tree(q, spacing=5.0)   # willows / alders round the water
            break
    # 2. the avenue along the perimeter walk: trees both sides, 9 m apart
    for side in (-4.5, 4.5):
        for p in along(offset_line(loop, side), 9.0, 4.0): o.tree(p, spacing=6.0, road=2.5)
    # ... and along the spokes (one side each)
    for pts in spokes:
        for p in along(offset_line(pts, 3.8 if rng.random() < 0.5 else -3.8), 10.0, 12.0):
            if math.hypot(p[0] - cx, p[1] - cy) > r0 + 6: o.tree(p, spacing=6.0)
    # 3. a ring of trees round the central round
    if r0 > 0:
      for p in along(ellipse(cx, cy, r0 + 7, r0 + 7, 36) + [ellipse(cx, cy, r0 + 7, r0 + 7, 36)[0]], 10.0): o.tree(p, spacing=6.0)
    # 5. free-standing clumps (3-7 trees) on the lawns
    for _ in range(int(W * H / 1800)):
        c = (rng.uniform(x0 + 15, x1 - 15), rng.uniform(y0 + 15, y1 - 15))
        if not o.site.free(c, placed=6.0): continue
        for _k in range(rng.randint(3, 7)):
            a, r = rng.uniform(0, 2 * math.pi), rng.uniform(2.5, 7.0)
            o.tree((c[0] + r * math.cos(a), c[1] + r * math.sin(a)), spacing=3.5)
    # 6. shrub beds at the corners and along the edges (scrub), and the lawns (open) inside the loop
    for (ax, ay) in loop[:4]:
        sx, sy = (1 if ax < cx else -1), (1 if ay < cy else -1)
        bed = ellipse(ax + sx * 9, ay + sy * 9, 5.5, 3.5, 12, rot=rng.uniform(0, math.pi), jitter=0.15, rng=rng)
        o.surface("scrub", bed)
    o.surface("open", [(x0 + 2, y0 + 2), (x1 - 2, y0 + 2), (x1 - 2, y1 - 2), (x0 + 2, y1 - 2)], check=False)


def bench(o, p, toward):
    """CE-13480 (docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md section 11) - one park bench: a `poi` (DwellSpot, amenity=bench) with the way its sitters face and its places.
    Only where it stands clear of trees, roads and houses."""
    if not o.site.free(p, road=2.0, house=3.0, placed=1.2, path=0.0): return False
    dx, dy = toward[0] - p[0], toward[1] - p[1]; L = math.hypot(dx, dy) or 1.0
    o.features.append({"type": "Feature", "properties": {"kind": "poi", "poiKind": "DwellSpot", "tag": "amenity=bench",
                                                         "facing": [round(dx / L, 3), round(dy / L, 3)], "capacity": 3},
                       "geometry": {"type": "Point", "coordinates": [round(p[0], 2), round(p[1], 2)]}})
    o.site.mark(p, 1.0)
    return True


def benches(o, x0, y0, x1, y1, style, ponds):
    """Benches along the perimeter walk (one every ~40 m, just inside it, facing the walk), round the central round (facing its middle) and by the pond (facing the water).
    Added after all greenery, so no tree moves."""
    inset, back = 7.0, 3.5 / 2 + 1.0          # the walk: 3.5 m wide; a bench stands 1 m beyond its edge
    ax, ay, bx, by = x0 + inset, y0 + inset, x1 - inset, y1 - inset
    for (sx, sy), (ex, ey), (nx, ny) in (((ax, ay), (bx, ay), (0, 1)), ((bx, ay), (bx, by), (-1, 0)), ((bx, by), (ax, by), (0, -1)), ((ax, by), (ax, ay), (1, 0))):
        L = math.hypot(ex - sx, ey - sy); n = max(1, int(L // 40))
        for k in range(n):
            u = (k + 0.5) / n
            walk = (sx + (ex - sx) * u, sy + (ey - sy) * u)
            for shift in (0.0, 4.0, -4.0):     # a tree in the way: a few metres along
                q = (walk[0] + (ex - sx) / L * shift, walk[1] + (ey - sy) / L * shift)
                if bench(o, (q[0] + nx * back, q[1] + ny * back), q): break
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    if style != "villa":                       # the central round (r 14 m, 4 m wide): four benches outside it, facing its middle
        r = 14.0 + 2.0 + 1.0
        for a in (math.radians(d) for d in (20, 110, 200, 290)):
            bench(o, (cx + r * math.cos(a), cy + r * math.sin(a)), (cx, cy))
    for px, py in ponds:                       # three benches on the bank, facing the water
        for a in (math.radians(d) for d in (60, 180, 300)):
            ca, sa = math.cos(0.4), math.sin(0.4)
            ex, ey = 30.5 * math.cos(a), 20.5 * math.sin(a)
            bench(o, (px + ex * ca - ey * sa, py + ex * sa + ey * ca), (px, py))


def venues(o, houses, lanes, count=12, apart=100.0):
    """CE-13480 - cafes and shops as `poi` Venue points, on the street side of houses spread over the city: where trips go (TripSpots)."""
    kinds = (("amenity=cafe", "Cafe"), ("shop=convenience", "Corner shop"), ("shop=bakery", "Bakery"), ("amenity=restaurant", "Restaurant"))
    def road_dist(p):
        return o.site.roads.clearance(p)
    chosen = []
    for ring in houses:
        if len(chosen) >= count: break
        cx = sum(p[0] for p in ring) / len(ring); cy = sum(p[1] for p in ring) / len(ring)
        if max(math.hypot(p[0] - cx, p[1] - cy) for p in ring) > 40: continue
        best = None
        for i in range(len(ring)):
            a, b = ring[i], ring[(i + 1) % len(ring)]
            dx, dy = b[0] - a[0], b[1] - a[1]; L = math.hypot(dx, dy) or 1.0
            mx, my = (a[0] + b[0]) / 2, (a[1] + b[1]) / 2
            nx, ny = dy / L, -dx / L
            if (mx + nx - cx) ** 2 + (my + ny - cy) ** 2 < (mx - cx) ** 2 + (my - cy) ** 2: nx, ny = -nx, -ny
            p = (mx + nx * 1.5, my + ny * 1.5)
            if not o.site.free(p, road=0.5, house=1.0, placed=0.5, path=0.0): continue
            d = road_dist(p)
            if d <= 12.0 and (best is None or d < best[0]): best = (d, p)
        if best is None or any(math.hypot(best[1][0] - q[0], best[1][1] - q[1]) < apart for q in chosen): continue
        tag, name = kinds[len(chosen) % len(kinds)]
        chosen.append(best[1])
        o.features.append({"type": "Feature", "properties": {"kind": "poi", "poiKind": "Venue", "tag": tag, "name": f"{name} {len(chosen)}"},
                           "geometry": {"type": "Point", "coordinates": [round(best[1][0], 2), round(best[1][1], 2)]}})


def street_trees(o, net):
    """A tree every ~11 m in a planting strip 1.8 m beyond each pavement (a pedestrian lane on a street edge)."""
    for e in net.findall("edge"):
        if e.get("function") == "internal": continue
        ls = e.findall("lane")
        walk = [l for l in ls if l.get("allow") == "pedestrian"]
        if not walk or len(ls) < 2: continue
        l = walk[0]
        pts = [(float(a) - ANCHOR[0], float(b) - ANCHOR[1]) for a, b in (p.split(",") for p in l.get("shape").split())]
        w = float(l.get("width") or 2.0)
        # the pavement is the rightmost lane (index 0): its outside is to the RIGHT of the driving direction
        strip = offset_line(pts, -(w / 2 + 1.8))
        L = sum(math.hypot(b[0] - a[0], b[1] - a[1]) for a, b in zip(strip, strip[1:]))
        if L < 30: continue
        for p in along(strip, 11.0, 8.0): o.tree(p, h=round(o.rng.uniform(8.0, 14.0), 1), spacing=8.0, road=1.2, house=3.5)


def gardens(o, houses):
    """Behind / beside each house: a garden tree or two and a hedge (scrub strip), where it is clear."""
    rng = o.rng
    for ring in houses:
        cx = sum(p[0] for p in ring) / len(ring); cy = sum(p[1] for p in ring) / len(ring)
        r = max(math.hypot(p[0] - cx, p[1] - cy) for p in ring)
        if r > 40: continue   # the big data buildings: no garden
        for _ in range(rng.randint(1, 3)):
            a = rng.uniform(0, 2 * math.pi); d = r + rng.uniform(4.0, 9.0)
            o.tree((cx + d * math.cos(a), cy + d * math.sin(a)), h=round(rng.uniform(6.0, 11.0), 1), spacing=4.5, house=3.0)
        if rng.random() < 0.5:   # a hedge along one side, 1.2 m wide, ~2 m off the wall
            i = rng.randrange(len(ring)); a, b = ring[i], ring[(i + 1) % len(ring)]
            dx, dy = b[0] - a[0], b[1] - a[1]; L = math.hypot(dx, dy) or 1.0
            nx, ny = dy / L, -dx / L   # outward for a CCW ring; flip if it points to the centre
            if (a[0] + nx - cx) ** 2 + (a[1] + ny - cy) ** 2 < (a[0] - cx) ** 2 + (a[1] - cy) ** 2: nx, ny = -nx, -ny
            d0, d1 = 2.0, 3.2
            hedge = [(a[0] + nx * d0, a[1] + ny * d0), (b[0] + nx * d0, b[1] + ny * d0), (b[0] + nx * d1, b[1] + ny * d1), (a[0] + nx * d1, a[1] + ny * d1)]
            o.surface("scrub", hedge)


def woods(o):
    """A few small woods (surface forest) far from the fight - in HROT they hide units; Unreal fills them with trees."""
    for cx, cy, rx, ry, rot in WOODS:
        ring = ellipse(cx, cy, rx, ry, 18, rot=rot, jitter=0.18, rng=o.rng)
        if o.surface("forest", ring):
            o.site.mark_line(ring + [ring[0]], 4.0)
            o.site.placed.add_seg((cx - rx * 0.5, cy), (cx + rx * 0.5, cy), max(rx, ry) * 0.7)


def fill(o):
    """The leftover open ground (not a park, not a house's garden): scattered clumps and single trees, and a few shrub patches."""
    rng = o.rng
    x0, y0, x1, y1 = BOUNDS
    for _ in range(900):
        p = (rng.uniform(x0, x1), rng.uniform(y0, y1))
        if any(px0 <= p[0] <= px1 and py0 <= p[1] <= py1 for _n, px0, py0, px1, py1, _s in PARKS): continue
        if not o.site.free(p, road=4.0, house=6.0, placed=14.0): continue
        k = rng.choice((1, 1, 2, 3, 4))
        for _k in range(k):
            a, r = rng.uniform(0, 2 * math.pi), (0 if k == 1 else rng.uniform(2.5, 6.0))
            o.tree((p[0] + r * math.cos(a), p[1] + r * math.sin(a)), spacing=3.5, road=3.0)
        if rng.random() < 0.25:
            o.surface("scrub", ellipse(p[0] + 6, p[1] - 4, rng.uniform(2.5, 5), rng.uniform(1.5, 3), 10, rot=rng.uniform(0, 3), jitter=0.2, rng=rng))


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", default=os.path.join(REPO, "assets", "terrain", "demo-city-green"))
    ap.add_argument("--seed", type=int, default=11)
    a = ap.parse_args()
    rng = random.Random(a.seed)
    net = ET.parse(os.path.join(SRC, "demo-city.net.xml")).getroot()
    with open(os.path.join(SRC, "demo-city.world.geojson"), encoding="utf-8-sig") as f:
        world = json.load(f)
    lanes, junctions = lanes_of(net, ANCHOR)
    houses = footprints(world, SRC)
    site = Site(lanes, junctions, houses, BOUNDS, keep_out)
    o = Out(site, rng)
    ponds = {n: [] for n, *_ in PARKS}
    for n, x0, y0, x1, y1, style in PARKS: park(o, n, x0, y0, x1, y1, style, ponds[n])
    street_trees(o, net)
    woods(o)
    gardens(o, houses)
    fill(o)
    for n, x0, y0, x1, y1, style in PARKS: benches(o, x0, y0, x1, y1, style, ponds[n])
    venues(o, houses, lanes)

    os.makedirs(a.out, exist_ok=True)
    name = os.path.basename(a.out.rstrip("/\\"))
    if os.path.isdir(os.path.join(SRC, "buildings")):
        shutil.copytree(os.path.join(SRC, "buildings"), os.path.join(a.out, "buildings"), dirs_exist_ok=True)
    for fn in ("demo-city.houses.json", "premises.json"):
        if os.path.exists(os.path.join(SRC, fn)): shutil.copy2(os.path.join(SRC, fn), os.path.join(a.out, fn.replace("demo-city", name)))
    append_footways(os.path.join(SRC, "demo-city.net.xml"), os.path.join(a.out, f"{name}.net.xml"), o.paths, ANCHOR)
    world2 = dict(world)
    world2["hrot"] = dict(world["hrot"])
    world2["hrot"]["description"] = (f"Generated by scripts/demo-city-green.py --seed {a.seed}: demo-city (its roads, houses and data buildings unchanged) "
                                     "with city parks, walking paths, street and garden trees, hedges and shrubs. " + world["hrot"].get("description", ""))
    world2["features"] = world["features"] + o.features
    with open(os.path.join(a.out, f"{name}.world.geojson"), "w", encoding="utf-8", newline="\n") as f:
        json.dump(world2, f, ensure_ascii=False, indent=0)
    with open(os.path.join(SRC, "terrain.json"), encoding="utf-8-sig") as f:
        t = json.load(f)
    t["$comment"] = f"Generated by scripts/demo-city-green.py from demo-city: the same roads and houses, with parks and greenery added. " + t.get("$comment", "")
    t["name"] = name; t["world"] = f"{name}.world.geojson"; t["sumoNet"]["file"] = f"{name}.net.xml"
    # ⭐ CE-13397 — the streets are demo-city's (its footpaths are pedestrian-only edges, which a road graph leaves out), so the green city carries
    #   demo-city-roads' road graph: copied byte for byte (a terrain is ONE self-contained folder — a node stages, hashes and reloads it as a folder,
    #   so a link to a sibling's file is not seen there); TerrainDefinitionTests.CE13397_* fails the day the two differ
    t = {**{k: v for k, v in t.items() if k != "world" and k != "sumoNet"}, "roadNetworks": ["roads.json"], "world": t["world"], "sumoNet": t["sumoNet"]}
    t["$comment"] += " CE-13397: its streets are demo-city's (the same road graph from both nets), so it carries demo-city-roads' road graph: roads.json is written by scripts/demo-city-green.py from demo-city-roads/roads.json, byte for byte (a terrain is one self-contained folder: staged, hashed and reloaded as a folder), and TerrainDefinitionTests.CE13397_* fails the day the two differ."
    shutil.copyfile(os.path.join(os.path.dirname(SRC), "demo-city-roads", "roads.json"), os.path.join(a.out, "roads.json"))
    with open(os.path.join(a.out, "terrain.json"), "w", encoding="utf-8", newline="\n") as f:
        json.dump(t, f, ensure_ascii=False, indent=2)
    counts = {}
    for f in o.features:
        k = f["properties"]["kind"] if f["properties"]["kind"] == "tree" else f["properties"].get("surface") or f["properties"]["poiKind"]
        counts[k] = counts.get(k, 0) + 1
    print(json.dumps({"out": a.out, "paths": len(o.paths), "pathMetres": round(sum(sum(math.hypot(b[0] - a_[0], b[1] - a_[1]) for a_, b in zip(p, p[1:])) for p, _ in o.paths)), **counts}))


if __name__ == "__main__":
    main()
