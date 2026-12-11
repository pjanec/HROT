#!/usr/bin/env python3
"""cqb-village-green — cqb-village with a village street, gardens, orchards and a green belt around it, for filming (user, 2026-12-11:
"enhance in similar way also the terrain, which is used for scenarios for house defense and house attack and house clearing").

    python scripts/cqb-village-green.py [--out assets/terrain/cqb-village-green] [--seed 7]

Writes a NEW terrain beside cqb-village (13 platoon / house demos keep the original); its houses, walls, berms, hedge row, compound
and wreck are copied unchanged. The village is the platoon demos' STAGE (DESIGN_Platoon_Attack_Defend_Clear §12.1; premises.json's
sight lines), so INSIDE the original 330 x 232 m box only sight-safe things are added:

  the street     Main Street (y 184..196) and the Cross Road (x 194..206) - open ground before - become a village road: a SUMO net of
                 one 3.25 m lane each way and 2 m pavements, inside the street's 12 m (no traffic unless a scenario's demand asks)
  gardens        fruit trees and plot hedges BEHIND the north row (y >= 216, the ambush street and every premise line stay clear)
  shrub beds     scrub (no concealment, walked through) by the houses' side walls, off every premise line

and OUTSIDE it - the bounds grow by 160 m (the terrain drops a tree outside its bounds) - the village edge of Central Europe:
orchards in rows, fruit-tree alleys along the roads leaving the village, windbreak tree lines between fields, a village pond with
trees round it, two woodlots, field tracks.
"""
import argparse, json, math, os, random, shutil, subprocess, sys, tempfile

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from greenery import REPO, Site, Out, append_footways, footprints, ellipse, lanes_of, in_poly, smooth   # noqa: E402
import xml.etree.ElementTree as ET   # noqa: E402

SRC = os.path.join(REPO, "assets", "terrain", "cqb-village")
BOX = (0.0, 0.0, 330.0, 232.0)                 # the platoon demos' stage
BOUNDS = (-160.0, -160.0, 490.0, 392.0)        # + the green belt
ANCHOR = (1000.0, 1000.0)                      # the net's coordinates = terrain metres + 1000 (SUMO wants them positive)
MAIN_Y, CROSS_X = 190.0, 200.0                 # the streets' centre lines (Main Street y 184..196, the Cross Road x 194..206)
NETCONVERT = os.path.join(REPO, ".local", "sumo", "1.20.0", "bin", "netconvert.exe")

# premises.json's sight lines (pc-stage) - nothing new within 5 m of any of them
PREMISE_LINES = [((121.1, 38.0), (121.1, 154.0)), ((119.6, 38.0), (119.6, 154.0)), ((305.0, 204.6), (122.9, 161.3)),
                 ((305.0, 204.6), (120.0, 38.0)), ((119.8, 153.0), (36.0, 100.0)), ((285.0, 103.5), (236.0, 82.5))]


def seg_d(p, a, b):
    dx, dy = b[0] - a[0], b[1] - a[1]; L = dx * dx + dy * dy
    t = max(0.0, min(1.0, ((p[0] - a[0]) * dx + (p[1] - a[1]) * dy) / L))
    return math.hypot(p[0] - a[0] - t * dx, p[1] - a[1] - t * dy)


def in_box(p, m=0.0):
    return BOX[0] - m <= p[0] <= BOX[2] + m and BOX[1] - m <= p[1] <= BOX[3] + m


def near_premise(p, d=5.0):
    return any(seg_d(p, a, b) < d for a, b in PREMISE_LINES)


def keep_out(p):
    """No new TREE on a premise sight line (3 m): the stage's premises still hold (DemoPremisesTests). Otherwise the stage is greened
    as a real village front (user, 2026-12-11: "Ignore the consequences to the scenario, just make it nice") - the scenarios stay on
    cqb-village, this copy is for filming."""
    return near_premise(p, 3.0)


def write_net(dst):
    """The village roads: Main Street and the Cross Road across the whole terrain, one lane each way with pavements (netconvert)."""
    x0, y0, x1, y1 = BOUNDS
    nodes = {"W": (x0 + 2, MAIN_Y), "C": (CROSS_X, MAIN_Y), "E": (x1 - 2, MAIN_Y), "S": (CROSS_X, y0 + 2), "N": (CROSS_X, y1 - 2)}
    tmp = tempfile.mkdtemp()
    with open(os.path.join(tmp, "v.nod.xml"), "w", encoding="utf-8") as f:
        f.write("<nodes>\n" + "".join(f'  <node id="{k}" x="{x + ANCHOR[0]:.2f}" y="{y + ANCHOR[1]:.2f}" type="{"priority" if k == "C" else "dead_end"}"/>\n'
                                      for k, (x, y) in nodes.items()) + "</nodes>\n")
    edges = [("main_w", "W", "C"), ("main_e", "C", "E"), ("cross_s", "S", "C"), ("cross_n", "C", "N")]
    with open(os.path.join(tmp, "v.edg.xml"), "w", encoding="utf-8") as f:
        f.write("<edges>\n")
        for eid, a, b in edges:
            for suffix, fr, to in (("", a, b), ("_r", b, a)):
                f.write(f'  <edge id="{eid}{suffix}" from="{fr}" to="{to}" numLanes="1" speed="13.89" width="3.25" sidewalkWidth="2.0" '
                        f'type="highway.residential"/>\n')
        f.write("</edges>\n")
    r = subprocess.run([NETCONVERT, "-n", os.path.join(tmp, "v.nod.xml"), "-e", os.path.join(tmp, "v.edg.xml"), "-o", dst,
                        "--offset.disable-normalization", "true", "--no-turnarounds", "true", "--crossings.guess", "true",
                        "--junctions.corner-detail", "8"], capture_output=True, text=True)
    if r.returncode != 0: raise SystemExit("netconvert failed:\n" + r.stderr)
    shutil.rmtree(tmp, ignore_errors=True)


def alley(o, a, b, off=7.5, step=12.0, h=(7.0, 11.0)):
    """Fruit / lime trees both sides of a road leaving the village (the Central European roadside alley)."""
    L = math.hypot(b[0] - a[0], b[1] - a[1]); ux, uy = (b[0] - a[0]) / L, (b[1] - a[1]) / L
    s = 6.0
    while s < L:
        for side in (1, -1):
            p = (a[0] + ux * s - uy * off * side, a[1] + uy * s + ux * off * side)
            o.tree(p, h=round(o.rng.uniform(*h), 1), spacing=6.0, road=2.0)
        s += step


def orchard(o, x0, y0, x1, y1, dx=7.0, dy=6.0, rot=0.0):
    """Rows of fruit trees (apple, plum, cherry: 4-7 m), a grassed orchard; a gap now and then (an old orchard)."""
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    c, s = math.cos(rot), math.sin(rot)
    y = y0
    while y <= y1:
        x = x0
        while x <= x1:
            if o.rng.random() > 0.17:
                px, py = x - cx + o.rng.uniform(-0.4, 0.4), y - cy + o.rng.uniform(-0.4, 0.4)
                o.tree((cx + px * c - py * s, cy + px * s + py * c), h=round(o.rng.uniform(4.0, 7.0), 1), spacing=3.0)
            x += dx
        y += dy


def tree_line(o, a, b, step=6.0, h=(12.0, 20.0), jitter=1.2):
    """A windbreak between fields: a single row of tall trees, irregular."""
    L = math.hypot(b[0] - a[0], b[1] - a[1]); s = 2.0
    while s < L:
        p = (a[0] + (b[0] - a[0]) * s / L + o.rng.uniform(-jitter, jitter), a[1] + (b[1] - a[1]) * s / L + o.rng.uniform(-jitter, jitter))
        o.tree(p, h=round(o.rng.uniform(*h), 1), spacing=3.5)
        s += step * o.rng.uniform(0.7, 1.3)


# footpaths (user, 2026-12-11: "put also some paths for pedestrians there, so the big green areas visually break into smaller pieces"):
# laid FIRST, so the trees keep off them. Inside the stage they may cross the kept-clear zones (a path on the ground blocks no sight) -
# never a house, wall, berm or the compound (the clearance grid holds those). Control points, smoothed into meanders.
STAGE_PATHS = [
    [(98, 183), (92, 165), (95, 130), (97, 112), (80, 95), (60, 70), (50, 45), (48, 25)],          # Main Street to the hedge row's south end, between H1 and OBJ
    [(192, 180), (178, 150), (160, 128), (150, 100), (140, 70), (132, 48)],                     # the crossroads to the support line
    [(208, 165), (215, 135), (226, 105), (236, 84)],                                            # the Cross Road to the compound gate
    [(48, 25), (90, 30), (140, 27), (193, 24)],                                                 # along the south, behind the support line
    [(62, 145), (100, 146), (140, 145), (178, 146)],                                            # behind the south row's back gardens
    [(255, 183), (270, 160), (298, 135), (310, 116), (312, 90), (305, 62), (300, 45), (260, 42), (208, 45)],   # round the compound, east
]
BELT_PATHS = [
    [(-150, 256), (-60, 257), (60, 255), (193, 256)], [(207, 256), (330, 257), (480, 255)],   # the lane behind the gardens
    [(-150, 330), (-100, 326), (-60, 331), (20, 334), (110, 338), (185, 336)],                  # through the north orchards
    [(-40, 183), (-70, 150), (-95, 110), (-110, 60), (-120, 20), (-125, -40)],                  # west, across the west orchard
    [(336, 182), (352, 165), (372, 150), (430, 140), (482, 136)], [(432, 152), (431, 90), (428, 25)],   # east, into the east orchard
    [(207, 0), (240, -20), (300, -40)],                                                         # south-east, out to the windbreak
]
TRACKS = [[(-154, -51), (484, -51)], [(-154, 170.5), (-28, 170.5)], [(246, 262), (246, 386)]]   # straight field tracks (3 m)


def footpaths(o):
    for pts in STAGE_PATHS: o.path(smooth([tuple(map(float, q)) for q in pts]), width=2.2, keep=False)
    for pts in BELT_PATHS: o.path(smooth([tuple(map(float, q)) for q in pts]), width=2.2)
    o.path(ellipse(372.0, 300.0, 36.0, 25.0, 40, rot=0.3), width=2.2)                          # round the pond
    for pts in TRACKS: o.path([tuple(map(float, q)) for q in pts], width=3.0)


def walls_into(site, world):
    """The stage's walls, berms, the hedge row: obstacles a path keeps off (they are not houses, so footprints() does not hold them)."""
    for f in world["features"]:
        p, g = f["properties"], f["geometry"]
        if p.get("kind") == "wall" and g["type"] == "LineString":
            pts = [tuple(c[:2]) for c in g["coordinates"]]
            for a, b in zip(pts, pts[1:]): site.houses_g.add_seg(a, b, float(p.get("thickness", 0.5)) / 2)


def meadow_with_gardens(houses):
    """The stage's meadow outline (y 0 .. the south pavement), the south row's front gardens notched out of its north edge."""
    notches = sorted((min(q[0] for q in r) - 9.0, max(q[0] for q in r) + 9.0, min(q[1] for q in r))
                     for r in houses if max(q[0] for q in r) - min(q[0] for q in r) <= 20 and max(q[1] for q in r) < MAIN_Y)
    top = 184.0
    pts = [(BOX[0], BOX[1]), (BOX[2], BOX[1]), (BOX[2], top)]
    for gx0, gx1, hy in reversed(notches):   # east to west along the north edge; each garden: down to the house's back wall line
        pts += [(gx1, top), (gx1, hy - 1.0), (gx0, hy - 1.0), (gx0, top)]
    pts.append((BOX[0], top))
    return pts


def stage_green(o, houses):
    """The village front: front gardens on both rows, and the field before the village - solitary trees and clumps, shrub clumps,
    tall-grass patches (an open surface marked look "tall-grass": Unreal grows knee-high meadow grass there; HROT ignores the mark)."""
    rng = o.rng
    for ring in houses:
        xs = [q[0] for q in ring]; ys = [q[1] for q in ring]
        if max(xs) - min(xs) > 20: continue
        x0_, x1_, y0_, y1_ = min(xs), max(xs), min(ys), max(ys)
        if y1_ < MAIN_Y:   # the south row: its front (north) garden between the house (y ~161) and the pavement (y 184.75)
            for x in (x0_ - 3.5, x1_ + 3.5, rng.uniform(x0_, x1_)):
                o.tree((x + rng.uniform(-1, 1), rng.uniform(168.0, 178.0)), h=round(rng.uniform(5.0, 9.0), 1), spacing=4.0, house=3.0, road=2.5)
            for gx0, gx1 in ((x0_ - 9.0, (x0_ + x1_) / 2 - 1.5), ((x0_ + x1_) / 2 + 1.5, x1_ + 9.0)):   # a low hedge along the pavement, a gate gap
                o.surface("scrub", [(gx0, 181.6), (gx1, 181.6), (gx1, 182.8), (gx0, 182.8)], check=False)
        else:              # the north row: a narrow front (y 196..204) - shrubs by the door, a small tree at a corner
            o.tree((rng.choice((x0_ - 3.0, x1_ + 3.0)), rng.uniform(199.0, 202.0)), h=round(rng.uniform(4.5, 7.0), 1), spacing=4.0, house=2.0, road=2.0)
            for gx0, gx1 in ((x0_ - 7.0, x0_ + 3.5), (x1_ - 3.5, x1_ + 7.0)):
                o.surface("scrub", [(gx0, 197.4), (gx1, 197.4), (gx1, 198.6), (gx0, 198.6)], check=False)
    # the meadow (user, 2026-12-11: "It shouldn't look like a golf court"): the whole stage is uncut meadow, mown only in the gardens -
    # the front gardens of the south row (to the pavement) and the north row's front and back gardens
    o.surface("open", meadow_with_gardens(houses), check=False, look="tall-grass")
    # north of the street: the gaps between the north row's houses (their mown yards +-8 m kept), up to the garden band
    taken = sorted((min(q[0] for q in r) - 8.0, max(q[0] for q in r) + 8.0) for r in houses
                   if max(q[0] for q in r) - min(q[0] for q in r) <= 20 and min(q[1] for q in r) > MAIN_Y)
    x = BOX[0]
    for gx0, gx1 in taken + [(BOX[2], BOX[2])]:
        if gx0 - x > 6.0: o.surface("open", [(x, 196.5), (gx0, 196.5), (gx0, 215.0), (x, 215.0)], check=False, look="tall-grass")
        x = max(x, gx1)
    for _ in range(260):
        p = (rng.uniform(5.0, 328.0), rng.uniform(5.0, 228.0))
        if not o.site.free(p, road=2.5, house=3.0, placed=4.0, path=1.5, keep=False) or near_premise(p, 2.0): continue
        o.surface("scrub", ellipse(p[0], p[1], rng.uniform(1.2, 3.5), rng.uniform(0.9, 2.2), 10, rot=rng.uniform(0, 3), jitter=0.2, rng=rng),
                  check=False)
        o.site.mark(p, 1.5)
    n = 0
    for _ in range(400):
        if n >= 26: break
        p = (rng.uniform(5.0, 328.0), rng.uniform(5.0, 228.0))
        if not o.site.free(p, road=4.0, house=6.0, placed=16.0): continue
        k = rng.choice((1, 1, 1, 2, 3))
        for _k in range(k):
            a, r = rng.uniform(0, 2 * math.pi), (0 if k == 1 else rng.uniform(2.5, 5.0))
            if o.tree((p[0] + r * math.cos(a), p[1] + r * math.sin(a)), h=round(rng.uniform(7.0, 15.0), 1), spacing=3.5, road=3.0): n += 1


def north_gardens(o, houses):
    """Behind the north row (y 216..~250): each plot a few fruit trees, a walnut now and then, plot hedges (scrub) between plots."""
    rng = o.rng
    for x in range(-150, 485, 30):
        x0, x1 = float(x), float(x + 30)
        for _ in range(rng.randint(3, 6)):
            p = (rng.uniform(x0 + 3, x1 - 3), rng.uniform(218.0, 252.0))
            big = rng.random() < 0.15   # a walnut / old pear
            o.tree(p, h=round(rng.uniform(10.0, 14.0) if big else rng.uniform(4.5, 7.5), 1), spacing=4.5, house=4.0)
        hx = x1 - 0.6   # the plot boundary: a 1.2 m hedge from the house line back
        o.surface("scrub", [(hx - 0.6, 217.0), (hx + 0.6, 217.0), (hx + 0.6, 252.0), (hx - 0.6, 252.0)])


def shrub_beds(o, houses):
    """Shrub beds (scrub) against the houses' side walls - off every premise line (inside the stage nothing taller)."""
    rng = o.rng
    for ring in houses:
        xs = [p[0] for p in ring]; ys = [p[1] for p in ring]
        if max(xs) - min(xs) > 20: continue
        for sx in (min(xs) - 2.2, max(xs) + 2.2):
            cy = (min(ys) + max(ys)) / 2 + rng.uniform(-1.5, 1.5)
            bed = ellipse(sx, cy, 1.4, rng.uniform(2.5, 3.5), 10, jitter=0.15, rng=rng)
            if not any(near_premise(q, 3.0) for q in bed) and all(o.site.roads.clearance(q) > 1.0 for q in bed):
                o.surface("scrub", bed, check=False)


def belt(o):
    """The green belt round the village: orchards, alleys, windbreaks, a pond, woodlots, field tracks."""
    x0, y0, x1, y1 = BOUNDS
    # the roads leaving the village: alleys (outside the stage)
    alley(o, (x0 + 4, MAIN_Y), (BOX[0] - 8, MAIN_Y)); alley(o, (BOX[2] + 8, MAIN_Y), (x1 - 4, MAIN_Y))
    alley(o, (CROSS_X, y0 + 4), (CROSS_X, BOX[1] - 8)); alley(o, (CROSS_X, 258.0), (CROSS_X, y1 - 4))
    # a village pond north-east, trees round it
    pond = ellipse(372.0, 300.0, 24.0, 15.0, 22, rot=0.3, jitter=0.1, rng=o.rng)
    if o.surface("water", pond):
        o.site.mark_line(pond + [pond[0]], 3.0)
        for k in range(14):
            a = 2 * math.pi * k / 14 + o.rng.uniform(-0.1, 0.1)
            o.tree((372.0 + 31.0 * math.cos(a) * (1 + 0.6 * abs(math.cos(a))) * 0.9, 300.0 + 21.0 * math.sin(a)),
                   h=round(o.rng.uniform(8.0, 13.0), 1), spacing=4.0)
    # woodlots (they hide units - far from the stage)
    for cx, cy, rx, ry, rot in ((-95.0, -100.0, 50.0, 35.0, 0.4), (440.0, 345.0, 38.0, 30.0, 1.0)):
        ring = ellipse(cx, cy, rx, ry, 18, rot=rot, jitter=0.18, rng=o.rng)
        if o.surface("forest", ring):
            o.site.mark_line(ring + [ring[0]], 4.0)
            o.site.placed.add_seg((cx - rx * 0.5, cy), (cx + rx * 0.5, cy), max(rx, ry) * 0.7)
    # orchards
    # (old village orchards: small, a few rows, gaps, meadow between them - not a plantation)
    orchard(o, -140.0, 70.0, -45.0, 160.0, rot=0.04)
    orchard(o, -150.0, 285.0, -60.0, 365.0, dx=8.0, dy=7.0, rot=-0.06)
    orchard(o, 20.0, 300.0, 110.0, 375.0, dx=8.0, dy=7.0, rot=0.08)
    orchard(o, 385.0, 40.0, 478.0, 135.0, rot=0.05)
    # windbreaks between the fields
    tree_line(o, (x0 + 5, -45.0), (x1 - 5, -45.0))
    tree_line(o, (240.0, 262.0), (240.0, y1 - 5))
    tree_line(o, (-20.0, -150.0), (-20.0, -55.0))
    tree_line(o, (345.0, -150.0), (345.0, -55.0))
    # the belt is uncut meadow too (orchards included - an old orchard is not mown); the garden band behind the north row stays mown
    for ring in ([(x0, y0), (x1, y0), (x1, BOX[1]), (x0, BOX[1])], [(x0, BOX[1]), (BOX[0], BOX[1]), (BOX[0], 254.0), (x0, 254.0)],
                 [(BOX[2], BOX[1]), (x1, BOX[1]), (x1, 254.0), (BOX[2], 254.0)], [(x0, 254.0), (x1, 254.0), (x1, y1), (x0, y1)]):
        o.surface("open", ring, check=False, look="tall-grass")
    # scattered field trees and shrub patches in the belt
    for _ in range(500):
        p = (o.rng.uniform(x0, x1), o.rng.uniform(y0, y1))
        if in_box(p, 15.0) or not o.site.free(p, road=5.0, house=8.0, placed=25.0): continue
        k = o.rng.choice((1, 1, 2, 3))
        for _k in range(k):
            a, r = o.rng.uniform(0, 2 * math.pi), (0 if k == 1 else o.rng.uniform(2.5, 5.5))
            o.tree((p[0] + r * math.cos(a), p[1] + r * math.sin(a)), spacing=3.5, road=4.0)
        if o.rng.random() < 0.3:
            o.surface("scrub", ellipse(p[0] + 5, p[1] - 3, o.rng.uniform(2.5, 5), o.rng.uniform(1.5, 3), 10, rot=o.rng.uniform(0, 3),
                                       jitter=0.2, rng=o.rng))


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", default=os.path.join(REPO, "assets", "terrain", "cqb-village-green"))
    ap.add_argument("--seed", type=int, default=7)
    a = ap.parse_args()
    rng = random.Random(a.seed)
    with open(os.path.join(SRC, "cqb-village.world.geojson"), encoding="utf-8-sig") as f:
        world = json.load(f)
    os.makedirs(a.out, exist_ok=True)
    name = os.path.basename(a.out.rstrip("/\\"))
    net_path = os.path.join(a.out, f"{name}.net.xml")
    write_net(net_path)
    lanes, junctions = lanes_of(ET.parse(net_path).getroot(), ANCHOR)
    houses = footprints(world, SRC)
    site = Site(lanes, junctions, houses, BOUNDS, keep_out)
    walls_into(site, world)
    o = Out(site, rng)
    footpaths(o)
    belt(o)
    north_gardens(o, houses)
    stage_green(o, houses)
    shrub_beds(o, houses)
    paths = o.paths
    tracks = [q for q in paths if q[1] >= 3.0]; foot = [q for q in paths if q[1] < 3.0]
    if tracks: append_footways(net_path, net_path, tracks, ANCHOR, prefix="track_", etype="highway.track")
    if foot: append_footways(net_path, net_path, foot, ANCHOR, prefix="path_", etype="highway.footway")

    for fn in ("premises.json",):
        shutil.copy2(os.path.join(SRC, fn), os.path.join(a.out, fn))
    world2 = dict(world); world2["hrot"] = dict(world["hrot"])
    world2["hrot"]["bounds"] = list(BOUNDS)
    world2["hrot"]["description"] = (f"Generated by scripts/cqb-village-green.py --seed {a.seed}: cqb-village (its houses, walls, berms, hedge row, "
                                     "compound unchanged; the stage 0..330 x 0..232) with a village road on Main Street and the Cross Road, gardens "
                                     "behind the north row, shrub beds, and a green belt (orchards, alleys, windbreaks, a pond, woodlots) - the "
                                     "bounds grown by 160 m. " + world["hrot"].get("description", ""))
    world2["features"] = world["features"] + o.features
    with open(os.path.join(a.out, f"{name}.world.geojson"), "w", encoding="utf-8", newline="\n") as f:
        json.dump(world2, f, ensure_ascii=False, indent=0)
    with open(os.path.join(SRC, "terrain.json"), encoding="utf-8-sig") as f:
        t = json.load(f)
    t["$comment"] = ("Generated by scripts/cqb-village-green.py from cqb-village: the same stage, with a village road, gardens and a green belt. "
                     + t.get("$comment", ""))
    t["name"] = name; t["world"] = f"{name}.world.geojson"; t["sumoNet"] = {"file": f"{name}.net.xml", "anchor": list(ANCHOR)}
    with open(os.path.join(a.out, "terrain.json"), "w", encoding="utf-8", newline="\n") as f:
        json.dump(t, f, ensure_ascii=False, indent=2)
    counts = {}
    for f in o.features:
        k = f["properties"]["kind"] if f["properties"]["kind"] == "tree" else f["properties"]["surface"]
        counts[k] = counts.get(k, 0) + 1
    inside = sum(1 for f in o.features if f["properties"]["kind"] == "tree" and in_box(f["geometry"]["coordinates"]))
    print(json.dumps({"out": a.out, "paths": len(paths), "pathMetres": round(sum(sum(math.hypot(b[0] - a_[0], b[1] - a_[1]) for a_, b in zip(q, q[1:])) for q, _ in paths)), "treesInsideStage": inside, **counts}))


if __name__ == "__main__":
    main()
