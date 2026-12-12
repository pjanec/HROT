#!/usr/bin/env python3
"""greenery — the shared machinery of the filming terrains' greenery generators (scripts/demo-city-green.py, scripts/cqb-village-green.py):
what is already there (lanes, junctions, house footprints) as clearance grids, and the writer of the new HROT features - lone trees
(kind "tree" Points), surfaces (scrub / open / water / forest polygons) and walking paths (kept only where clear).
"""
import json, math, os

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))


def lanes_of(net, anchor):
    """Every lane (internal ones too) as (points in terrain metres, width); the junction polygons."""
    out, junctions = [], []
    for e in net.findall("edge"):
        for l in e.findall("lane"):
            w = float(l.get("width") or (2.0 if l.get("allow") == "pedestrian" else 3.2))
            pts = [(float(a) - anchor[0], float(b) - anchor[1]) for a, b in (p.split(",") for p in l.get("shape").split())]
            out.append((pts, w))
    for j in net.findall("junction"):
        if j.get("type") == "internal" or not j.get("shape"): continue
        pts = [(float(a) - anchor[0], float(b) - anchor[1]) for a, b in (p.split(",") for p in j.get("shape").split())]
        if len(pts) >= 3: junctions.append(pts)
    return out, junctions


class Grid:
    """Segments bucketed by 25 m cells: distance from a point to the nearest lane edge (or a polygon)."""
    def __init__(self, cell=25.0):
        self.cell, self.b = cell, {}

    def add_seg(self, a, b, r):
        c = self.cell
        for i in range(int(min(a[0], b[0]) - r) // int(c) - 1, int(max(a[0], b[0]) + r) // int(c) + 2):
            for j in range(int(min(a[1], b[1]) - r) // int(c) - 1, int(max(a[1], b[1]) + r) // int(c) + 2):
                self.b.setdefault((i, j), []).append((a, b, r))

    def clearance(self, p):
        """The distance from p to the nearest segment's edge (its half width subtracted); 99 if none near."""
        best = 99.0
        for a, b, r in self.b.get((int(p[0] // self.cell), int(p[1] // self.cell)), ()):
            best = min(best, seg_dist(p, a, b) - r)
        return best


def seg_dist(p, a, b):
    dx, dy = b[0] - a[0], b[1] - a[1]
    L = dx * dx + dy * dy
    t = 0.0 if L == 0 else max(0.0, min(1.0, ((p[0] - a[0]) * dx + (p[1] - a[1]) * dy) / L))
    return math.hypot(p[0] - a[0] - t * dx, p[1] - a[1] - t * dy)


def poly_edges(ring):
    return [(ring[i], ring[(i + 1) % len(ring)]) for i in range(len(ring))]


def in_poly(p, ring):
    inside, n = False, len(ring)
    for i in range(n):
        (x1, y1), (x2, y2) = ring[i], ring[(i + 1) % n]
        if (y1 > p[1]) != (y2 > p[1]) and p[0] < (x2 - x1) * (p[1] - y1) / (y2 - y1) + x1:
            inside = not inside
    return inside


def template(name, src):
    for d in (os.path.join(src, "buildings"), os.path.join(REPO, "assets", "buildings")):
        f = os.path.join(d, f"{name}.building.json")
        if os.path.exists(f):
            with open(f, encoding="utf-8-sig") as h:
                return json.load(h)
    raise SystemExit(f"template {name} not found")


def footprints(world, src):
    """Every house's footprint in terrain metres (a template placement: its footprint rotated CCW about the point, then moved)."""
    out = []
    for f in world["features"]:
        p, g = f["properties"], f["geometry"]
        if p.get("kind") != "building": continue
        if g["type"] == "Point":
            t = template(p["template"], src); a = math.radians(float(p.get("rotation", 0))); ca, sa = math.cos(a), math.sin(a)
            ox, oy = g["coordinates"][:2]
            out.append([(ox + x * ca - y * sa, oy + x * sa + y * ca) for x, y in t["footprint"]])
        else:
            out.append([tuple(c[:2]) for c in g["coordinates"][0][:-1]])
    return out


class Site:
    """What is already there: lanes, junctions, houses; and what this script has placed (trees, paths, water)."""
    def __init__(self, lanes, junctions, houses, bounds, keep_out=None):
        """keep_out(p) -> True where nothing new may go (a scenario's fight, its sight lines)."""
        self.bounds, self.keep_out = bounds, keep_out or (lambda p: False)
        self.roads, self.houses_g, self.placed, self.paths = Grid(), Grid(), Grid(10.0), Grid(10.0)
        for pts, w in lanes:
            for a, b in zip(pts, pts[1:]): self.roads.add_seg(a, b, w / 2)
        for ring in junctions:
            for a, b in poly_edges(ring): self.roads.add_seg(a, b, 0.0)
        self.junctions = junctions
        for ring in houses:
            for a, b in poly_edges(ring): self.houses_g.add_seg(a, b, 0.0)
        self.houses = houses

    def free(self, p, road=2.0, house=3.0, placed=0.0, path=1.5, keep=True):
        x0, y0, x1, y1 = self.bounds
        if not (x0 + 3 <= p[0] <= x1 - 3 and y0 + 3 <= p[1] <= y1 - 3): return False
        if keep and self.keep_out(p): return False   # a flat path (keep=False) blocks no sight: it may cross a kept-clear zone
        if self.roads.clearance(p) < road: return False
        if any(in_poly(p, j) for j in self.junctions if abs(j[0][0] - p[0]) < 60 and abs(j[0][1] - p[1]) < 60): return False
        if self.houses_g.clearance(p) < house: return False
        if any(in_poly(p, h) for h in self.houses if abs(h[0][0] - p[0]) < 160 and abs(h[0][1] - p[1]) < 160): return False
        if placed > 0 and self.placed.clearance(p) < placed: return False
        if path > 0 and self.paths.clearance(p) < path: return False
        return True

    def mark(self, p, r):
        self.placed.add_seg(p, p, r)

    def mark_line(self, pts, r):
        for a, b in zip(pts, pts[1:]): self.placed.add_seg(a, b, r)

    def mark_path(self, pts, half):
        for a, b in zip(pts, pts[1:]): self.paths.add_seg(a, b, half)


class Out:
    def __init__(self, site, rng):
        self.site, self.rng, self.features, self.paths, self.n = site, rng, [], [], {}

    def label(self, kind):
        self.n[kind] = self.n.get(kind, 0) + 1
        return f"green-{kind}-{self.n[kind]}"

    def tree(self, p, h=None, spacing=4.0, road=2.0, house=3.0):
        if not self.site.free(p, road=road, house=house, placed=spacing): return False
        h = h or round(self.rng.uniform(9.0, 17.0), 1)
        self.features.append({"type": "Feature", "properties": {"kind": "tree", "label": self.label("tree"), "height": h},
                              "geometry": {"type": "Point", "coordinates": [round(p[0], 2), round(p[1], 2)]}})
        self.site.mark(p, 0.5)
        return True

    def surface(self, cls, ring, check=True, look=None):
        if check and not all(self.site.free(q, road=1.0, house=1.5) for q in ring): return False
        r = [[round(x, 2), round(y, 2)] for x, y in ring]
        if area2(r) < 0: r.reverse()
        r.append(list(r[0]))
        props = {"kind": "surface", "surface": cls, "label": self.label(cls)}
        if look: props["look"] = look   # a LOOK-only mark (the Unreal export reads it; HROT ignores it): "tall-grass"
        self.features.append({"type": "Feature", "properties": props, "geometry": {"type": "Polygon", "coordinates": [r]}})
        return True

    def path(self, pts, width=3.0, keep=True):
        """A walking path: kept only where it is clear (pieces outside are dropped); its trees keep 2.5 m off it."""
        dense = densify(pts, 4.0)
        run = []
        for q in dense:
            if self.site.free(q, road=1.0, house=2.0, path=0, keep=keep): run.append(q)
            else:
                if len(run) >= 3: self.paths.append((run, width)); self.site.mark_path(run, width / 2)
                run = []
        if len(run) >= 3: self.paths.append((run, width)); self.site.mark_path(run, width / 2)


def area2(r):
    return sum(r[i][0] * r[(i + 1) % len(r)][1] - r[(i + 1) % len(r)][0] * r[i][1] for i in range(len(r)))


def densify(pts, step):
    out = [pts[0]]
    for a, b in zip(pts, pts[1:]):
        n = max(1, int(math.hypot(b[0] - a[0], b[1] - a[1]) // step))
        for k in range(1, n + 1): out.append((a[0] + (b[0] - a[0]) * k / n, a[1] + (b[1] - a[1]) * k / n))
    return out


def ellipse(cx, cy, rx, ry, n=24, rot=0.0, jitter=None, rng=None):
    out = []
    for k in range(n):
        t = 2 * math.pi * k / n
        f = 1.0 + (rng.uniform(-jitter, jitter) if jitter else 0.0)
        x, y = rx * f * math.cos(t), ry * f * math.sin(t)
        out.append((cx + x * math.cos(rot) - y * math.sin(rot), cy + x * math.sin(rot) + y * math.cos(rot)))
    return out


def offset_line(pts, d):
    """The polyline moved d metres to its left (a per-vertex average normal)."""
    out = []
    for i, p in enumerate(pts):
        a, b = pts[max(0, i - 1)], pts[min(len(pts) - 1, i + 1)]
        dx, dy = b[0] - a[0], b[1] - a[1]; L = math.hypot(dx, dy) or 1.0
        out.append((p[0] - dy / L * d, p[1] + dx / L * d))
    return out


def along(pts, step, start=0.0):
    """Points every `step` m along a polyline."""
    out, carry = [], start
    for a, b in zip(pts, pts[1:]):
        L = math.hypot(b[0] - a[0], b[1] - a[1]); s = carry
        while s <= L:
            out.append((a[0] + (b[0] - a[0]) * s / L, a[1] + (b[1] - a[1]) * s / L)); s += step
        carry = s - L
    return out


def append_footways(src, dst, paths, anchor, prefix="park_p", etype="highway.footway"):
    """src's net, byte-identical, plus one pedestrian-only edge per path piece (its own dead-end junctions): every existing lane / junction
    stays as it was (a netconvert round trip of demo-city's net moved 9 lanes - measured 2026-12-11)."""
    import re
    with open(src, encoding="utf-8") as f:
        text = f.read()
    edges, juncs = [], []
    for i, (pts, w) in enumerate(paths):
        net_pts = [(x + anchor[0], y + anchor[1]) for x, y in pts]
        shape = " ".join(f"{x:.2f},{y:.2f}" for x, y in net_pts)
        L = sum(math.hypot(b[0] - a[0], b[1] - a[1]) for a, b in zip(net_pts, net_pts[1:]))
        a, b = f"{prefix}{i}_a", f"{prefix}{i}_b"
        edges.append(f'    <edge id="{prefix}{i}" from="{a}" to="{b}" priority="-1" type="{etype}">\n'
                     f'        <lane id="{prefix}{i}_0" index="0" allow="pedestrian" speed="2.78" length="{L:.2f}" width="{w:.2f}" shape="{shape}"/>\n'
                     f'    </edge>\n')
        for jid, (x, y), inc in ((a, net_pts[0], ""), (b, net_pts[-1], f"{prefix}{i}_0")):
            juncs.append(f'    <junction id="{jid}" type="dead_end" x="{x:.2f}" y="{y:.2f}" incLanes="{inc}" intLanes="" shape="{x:.2f},{y:.2f}"/>\n')
    i = text.index("    <junction ")   # edges go before the first junction, junctions after the last one (SUMO's order)
    text = text[:i] + "".join(edges) + "\n" + text[i:]
    m = list(re.finditer(r'    <junction [^\n]*\n', text))[-1]
    text = text[:m.end()] + "".join(juncs) + text[m.end():]
    with open(dst, "w", encoding="utf-8", newline="\n") as f:
        f.write(text)


def smooth(pts, n=3):
    """Chaikin's corner cutting: a meandering footpath through its control points (the ends kept)."""
    for _ in range(n):
        out = [pts[0]]
        for a, b in zip(pts, pts[1:]):
            out += [(0.75 * a[0] + 0.25 * b[0], 0.75 * a[1] + 0.25 * b[1]), (0.25 * a[0] + 0.75 * b[0], 0.25 * a[1] + 0.75 * b[1])]
        out.append(pts[-1]); pts = out
    return pts
