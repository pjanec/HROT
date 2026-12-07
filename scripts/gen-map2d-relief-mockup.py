#!/usr/bin/env python3
"""Mockup for the 2-D map's relief background (CE-6515; docs/DESIGN_Map2D_Relief_Background.md §6 RB-1..RB-12, §8).
Three zoom levels of the Štěchovice input set (assets/terrain-input/Stechovice) drawn as the design draws them, plus the two new Map-group layer rows.

    python3 scripts/gen-map2d-relief-mockup.py [out.png]    # -> docs/designs/map/mockups/map2d-relief.svg  (the PNG is for the chat, never committed)

SCOPE (R-4151):
  SPECIFIES  the relief look at three zooms (shading, contours + index labels, real-width roads, the plan's fills, the damaged building)
             · the two new Map-group rows "Relief" and "Contours" (RB-11).
  CONTEXT    dashed / grey, tagged "unchanged": the existing Map-group rows around the new ones; entities, cards, toolbar and panels of the map window.
  PROPOSAL   the exact shade strength and the colours' fine tuning (the RB-6 values are used as given); the window choices.
Pure Python (no numpy): every picture below is computed from the real files, never invented terrain.
"""
import json, math, os, re, struct, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mockup_kit import Svg, C, FA, text_width, render

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
D = os.path.join(ROOT, "assets", "terrain-input", "Stechovice")

# ── the data (terrain-local metres, x east, y north) ────────────────────────────────────────────────────────────────
HJ = json.load(open(os.path.join(D, "heights", "heights.json")))
COLS, ROWS, CS, OX, OY = HJ["cols"], HJ["rows"], HJ["cellSize"], HJ["originX"], HJ["originY"]
_raw = struct.unpack("<%df" % (COLS * ROWS), open(os.path.join(D, "heights", "heights.f32"), "rb").read())
HG = [[_raw[(ROWS - 1 - j) * COLS + i] for i in range(COLS)] for j in range(ROWS)]   # HG[j][i], j = 0 south (the file is north-first)


def _cr(p0, p1, p2, p3, t):   # Catmull-Rom (the bicubic's 1-D kernel)
    return p1 + 0.5 * t * (p2 - p0 + t * (2 * p0 - 5 * p1 + 4 * p2 - p3 + t * (3 * (p1 - p2) + p3 - p0)))


def height(x, y):
    """ReliefBicubic's twin: bicubic (Catmull-Rom) height at a point, clamped at the grid's rim."""
    u = (x - OX) / CS; v = (y - OY) / CS
    i = int(math.floor(u)); j = int(math.floor(v)); fu = u - i; fv = v - j
    col = []
    for dj in (-1, 0, 1, 2):
        jj = min(max(j + dj, 0), ROWS - 1); r = HG[jj]
        a = [r[min(max(i + di, 0), COLS - 1)] for di in (-1, 0, 1, 2)]
        col.append(_cr(a[0], a[1], a[2], a[3], fu))
    return _cr(col[0], col[1], col[2], col[3], fv)


def lit(x, y, e=4.0):
    """The shade's input: slope against a light from the north-west (RB-6: 'light from NW')."""
    dzdx = (height(x + e, y) - height(x - e, y)) / (2 * e); dzdy = (height(x, y + e) - height(x, y - e)) / (2 * e)
    return (0.7 * dzdx - 0.7 * dzdy) / math.sqrt(1 + dzdx * dzdx + dzdy * dzdy)


def shade_level(x, y, nlev=28):
    k = min(max(0.74 + 1.25 * lit(x, y), 0.34), 1.0)
    return round((k - 0.34) / 0.66 * (nlev - 1))


SAND = (235, 228, 205)
TX0, TX1 = OX - CS / 2, OX + (COLS - 1) * CS + CS / 2     # the terrain rectangle (the grid's cells)
TY0, TY1 = OY - CS / 2, OY + (ROWS - 1) * CS + CS / 2


def load_polys(rel):
    out = []
    for f in json.load(open(os.path.join(D, rel)))["features"]:
        g = f["geometry"]; polys = [g["coordinates"]] if g["type"] == "Polygon" else g["coordinates"]
        for rings in polys: out.append((f.get("properties", {}), rings))
    return out


WOODS, SCRUB, WATER = (load_polys("vegetation/woods.geojson"), load_polys("vegetation/scrub.geojson"), load_polys("water/water.geojson"))
BUILD = load_polys("buildings/buildings.geojson")


def load_roads():
    edges, junctions = [], []
    cur = None
    attr = re.compile(r'(\w+)="([^"]*)"')
    for line in open(os.path.join(D, "roads", "roads.net.xml"), encoding="utf-8"):
        t = line.lstrip()
        if t.startswith("<edge "):
            a = dict(attr.findall(t))
            cur = None if a.get("function") == "internal" else {"id": a["id"], "lanes": []}
            if cur: edges.append(cur)
        elif t.startswith("</edge"): cur = None
        elif t.startswith("<lane ") and cur is not None:
            a = dict(attr.findall(t))
            al = a.get("allow", ""); veh = ("allow" not in a) or ("motorcycle" in al) or ("emergency" in al) or ("bus" in al)
            if al == "rail": continue
            pts = [tuple(map(float, p.split(",")[:2])) for p in a["shape"].split()]
            cur["lanes"].append({"idx": int(a["index"]), "w": float(a.get("width", 3.2)), "veh": veh, "pts": pts})
        elif t.startswith("<junction "):
            a = dict(attr.findall(t))
            if a.get("type") != "internal" and a.get("shape"):
                junctions.append([tuple(map(float, p.split(",")[:2])) for p in a["shape"].split()])
    return edges, junctions


EDGES, JUNCS = load_roads()
EDGE_IDS = {e["id"] for e in EDGES}

# ── geometry helpers ─────────────────────────────────────────────────────────────────────────────────────────────────


class Win:
    """One map panel: a window of the terrain at metres-per-pixel `mpp`, placed at (px, py) on the sheet."""
    def __init__(self, x0, y0, x1, y1, mpp, px, py):
        self.x0, self.y0, self.x1, self.y1, self.mpp, self.px, self.py = x0, y0, x1, y1, mpp, px, py
        self.w = (x1 - x0) / mpp; self.h = (y1 - y0) / mpp

    def X(self, x): return self.px + (x - self.x0) / self.mpp
    def Y(self, y): return self.py + (self.y1 - y) / self.mpp
    def hit(self, pts, pad=0):
        xs = [p[0] for p in pts]; ys = [p[1] for p in pts]
        return not (max(xs) < self.x0 - pad or min(xs) > self.x1 + pad or max(ys) < self.y0 - pad or min(ys) > self.y1 + pad)


def f1(v):
    s = f"{v:.1f}"
    return s[:-2] if s.endswith(".0") else s


def path_d(win, pts, close=False, min_px=0.9, prec=1):
    """A path in sheet pixels, rounded to 0.1, relative steps, points closer than `min_px` dropped."""
    out = []; px = py = None; last = None
    for n, (x, y) in enumerate(pts):
        X = round(win.X(x) * prec) / prec; Y = round(win.Y(y) * prec) / prec
        if last is not None and n != len(pts) - 1 and abs(X - last[0]) + abs(Y - last[1]) < min_px: continue
        if px is None: out.append(f"M{f1(X)} {f1(Y)}")
        else: out.append(f"l{f1(X - px)} {f1(Y - py)}")
        px, py = X, Y; last = (X, Y)
    return "".join(out) + ("z" if close else "")


def to_hex(c): return "#%02x%02x%02x" % tuple(int(v) for v in c)


# ── relief: shading cells ────────────────────────────────────────────────────────────────────────────────────────────
NLEV = 28


def _png(w, h, rows):
    """A minimal 8-bit RGB PNG (pure python): rows = list of bytes (3 per pixel)."""
    import zlib, base64
    def chunk(k, d): return struct.pack(">I", len(d)) + k + d + struct.pack(">I", zlib.crc32(k + d) & 0xffffffff)
    raw = b"".join(b"\x00" + r for r in rows)
    return base64.b64encode(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0)) + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b"")).decode()


def relief_cells(s, win, step, blur_px, clip_id, rect=None):
    """The shade cells (sand x shade per `step` metres, from the bicubic surface) as ONE embedded image the viewer smooths bilinearly: the
    same look as per-cell rects softened by a half-cell blur (RB-3), at a fraction of the bytes. blur_px is kept for the record."""
    rx0, ry0, rx1, ry1 = rect or (max(win.x0, TX0), max(win.y0, TY0), min(win.x1, TX1), min(win.y1, TY1))
    nx = int(math.ceil((rx1 - rx0) / step)); ny = int(math.ceil((ry1 - ry0) / step)); rows = []
    for r in range(ny):
        yc = ry1 - (r + 0.5) * step; b = bytearray()
        for c in range(nx):
            k = 0.34 + shade_level(rx0 + (c + 0.5) * step, yc, 64) / 63 * 0.66
            b += bytes((int(SAND[0] * k), int(SAND[1] * k), int(SAND[2] * k)))
        rows.append(bytes(b))
    x = win.X(rx0); y = win.Y(ry1); w = (rx1 - rx0) / win.mpp; h = (ry1 - ry0) / win.mpp
    s.raw(f"<g clip-path='url(#{clip_id})'><image x='{f1(x)}' y='{f1(y)}' width='{f1(w)}' height='{f1(h)}' preserveAspectRatio='none' "
          f"href='data:image/png;base64,{_png(nx, ny, rows)}'/></g>")


# ── contours: marching squares on the bicubic surface (the CPU twin of the shader's lines, RB-5) ────────────────────
def contours(win, step, interval, index_every=5):
    """-> list of (level, [(x, y)...]) polylines; segments chained through shared cell edges."""
    x0 = max(win.x0, TX0); y0 = max(win.y0, TY0); x1 = min(win.x1, TX1); y1 = min(win.y1, TY1)
    nx = int(math.ceil((x1 - x0) / step)); ny = int(math.ceil((y1 - y0) / step))
    Z = [[height(x0 + i * step, y0 + j * step) for i in range(nx + 1)] for j in range(ny + 1)]
    zmin = min(min(r) for r in Z); zmax = max(max(r) for r in Z)
    out = []
    k0 = int(math.ceil(zmin / interval)); k1 = int(math.floor(zmax / interval))
    for k in range(k0, k1 + 1):
        lev = k * interval; segs = []
        for j in range(ny):
            for i in range(nx):
                z00, z10, z11, z01 = Z[j][i], Z[j][i + 1], Z[j + 1][i + 1], Z[j + 1][i]
                m = (z00 > lev) | ((z10 > lev) << 1) | ((z11 > lev) << 2) | ((z01 > lev) << 3)
                if m in (0, 15): continue
                # edges: ('h', i, j) bottom, ('v', i+1, j) right, ('h', i, j+1) top, ('v', i, j) left
                def pt(e):
                    t, a, b = e
                    if t == "h":
                        za, zb = Z[b][a], Z[b][a + 1]; f = (lev - za) / (zb - za)
                        return (x0 + (a + f) * step, y0 + b * step)
                    za, zb = Z[b][a], Z[b + 1][a]; f = (lev - za) / (zb - za)
                    return (x0 + a * step, y0 + (b + f) * step)
                B = ("h", i, j); R = ("v", i + 1, j); T = ("h", i, j + 1); L = ("v", i, j)
                tab = {1: [(L, B)], 2: [(B, R)], 3: [(L, R)], 4: [(R, T)], 6: [(B, T)], 7: [(L, T)], 8: [(L, T)], 9: [(B, T)], 11: [(R, T)],
                       12: [(L, R)], 13: [(B, R)], 14: [(L, B)]}
                if m in tab: pairs = tab[m]
                else:   # saddles 5 and 10: decide by the centre
                    cz = (z00 + z10 + z11 + z01) / 4
                    pairs = ([(L, T), (B, R)] if (cz > lev) == (m == 5) else [(L, B), (R, T)]) if m == 5 else ([(L, B), (R, T)] if cz > lev else [(L, T), (B, R)])
                for a, b in pairs: segs.append((pt(a), pt(b), a, b))
        adj = {}
        for n, sg in enumerate(segs):
            adj.setdefault(sg[2], []).append(n); adj.setdefault(sg[3], []).append(n)
        used = [False] * len(segs)
        for n0 in range(len(segs)):
            if used[n0]: continue
            used[n0] = True; sg = segs[n0]; chain = [sg[0], sg[1]]; ends = [sg[2], sg[3]]
            for side in (1, 0):   # grow forwards, then backwards
                while True:
                    e = ends[1] if side == 1 else ends[0]
                    nxt = [m_ for m_ in adj.get(e, []) if not used[m_]]
                    if not nxt: break
                    m_ = nxt[0]; used[m_] = True; s2 = segs[m_]
                    if s2[2] == e: p, q, qe = s2[0], s2[1], s2[3]
                    else: p, q, qe = s2[1], s2[0], s2[2]
                    if side == 1: chain.append(q); ends[1] = qe
                    else: chain.insert(0, q); ends[0] = qe
            out.append((k, lev, chain))
    return out


def draw_contours(s, win, clip_id, step, interval, w_px, label_sz, labels=True, per_line=2):
    brown = (120, 90, 55)
    cl = contours(win, step, interval)
    thin, thick = [], []; lab = []
    for k, lev, chain in cl:
        if len(chain) < 3: continue
        idx = (k % 5 == 0)
        # drop chains outside the window
        if not win.hit(chain): continue
        (thick if idx else thin).append(path_d(win, chain, min_px=1.4))
        if idx and labels:
            # arc length in px, label at fractions along the line
            px = [(win.X(x), win.Y(y)) for x, y in chain]; seg = [math.hypot(px[i + 1][0] - px[i][0], px[i + 1][1] - px[i][1]) for i in range(len(px) - 1)]
            tot = sum(seg)
            if tot < 90: continue
            n = max(1, min(per_line, int(tot // 260) + 1))
            for q in range(n):
                target = tot * (q + 0.5) / n; acc = 0
                for i, sl in enumerate(seg):
                    if acc + sl >= target:
                        # tangent over a short span
                        a = max(0, i - 2); b = min(len(px) - 1, i + 3)
                        ang = math.degrees(math.atan2(px[b][1] - px[a][1], px[b][0] - px[a][0]))
                        if ang > 90: ang -= 180
                        if ang < -90: ang += 180
                        f = (target - acc) / sl if sl else 0
                        cx = px[i][0] + (px[i + 1][0] - px[i][0]) * f; cy = px[i][1] + (px[i + 1][1] - px[i][1]) * f
                        if win.px + 18 < cx < win.px + win.w - 18 and win.py + 14 < cy < win.py + win.h - 14: lab.append((cx, cy, ang, int(lev)))
                        break
                    acc += sl
    s.raw(f"<g clip-path='url(#{clip_id})' fill='none' stroke='{to_hex(brown)}' stroke-linejoin='round' stroke-linecap='round'>")
    s.raw(f"<path stroke-opacity='0.55' stroke-width='{w_px}' d='{''.join(thin)}'/>")
    s.raw(f"<path stroke-opacity='0.8' stroke-width='{f1(w_px * 1.6)}' d='{''.join(thick)}'/></g>")
    return lab


def draw_labels(s, lab, sz):
    s.raw(f"<g font-family='Roboto, Segoe UI, Arial, sans-serif' font-size='{sz}' text-anchor='middle' stroke='{to_hex((235, 228, 205))}' stroke-width='3' "
          f"stroke-linejoin='round' paint-order='stroke' fill='{to_hex((95, 65, 35))}'>")
    for cx, cy, ang, lv in lab:
        s.raw(f"<text transform='translate({f1(cx)} {f1(cy + sz * 0.35)}) rotate({f1(ang)})'>{lv}</text>")
    s.raw("</g>")


# ── vector plan + roads ──────────────────────────────────────────────────────────────────────────────────────────────
def poly_path(win, rings, min_px, prec=2):
    return "".join(path_d(win, r, close=True, min_px=min_px, prec=prec) for r in rings)


def draw_fill_group(s, win, polys, fill, op, min_px, clip_id, stroke=None, skip=None):
    d = []
    for p, rings in polys:
        if not win.hit(rings[0]): continue
        if skip is not None and p.get("id") in skip: continue
        d.append(poly_path(win, rings, min_px))
    if d:
        st = f" stroke='{stroke[0]}' stroke-width='{stroke[1]}' stroke-linejoin='round'" if stroke else ""
        s.raw(f"<path clip-path='url(#{clip_id})' fill-rule='evenodd' fill='{fill}' fill-opacity='{op}'{st} d='{''.join(d)}'/>")
    return len(d)


def small_rects(s, win, polys, fill, op, clip_id, minpx=2.0):
    """FAR zoom: a building is a ~2 px mark — a square dot each (bigger ones a rect)."""
    dots = []; big = []; px = py = 0
    for p, rings in polys:
        r = rings[0]
        if not win.hit(r): continue
        xs = [q[0] for q in r]; ys = [q[1] for q in r]
        cx = win.X((min(xs) + max(xs)) / 2); cy = win.Y((min(ys) + max(ys)) / 2)
        w = (max(xs) - min(xs)) / win.mpp; h = (max(ys) - min(ys)) / win.mpp
        if max(w, h) > 3.2: big.append(f"M{f1(cx - w / 2)} {f1(cy - h / 2)}h{f1(w)}v{f1(h)}h-{f1(w)}z"); continue
        X = round(cx); Y = round(cy); dots.append(f"m{X - px} {Y - py}h0" if dots else f"M{X} {Y}h0"); px, py = X, Y
    s.raw(f"<g clip-path='url(#{clip_id})'><path fill='none' stroke='{fill}' stroke-opacity='{op}' stroke-width='2.2' stroke-linecap='square' d='{''.join(dots)}'/>"
          f"<path fill='{fill}' fill-opacity='{op}' d='{''.join(big)}'/></g>")
    return len(dots) + len(big)


def road_lanes(win, paths_too):
    """-> [(width_m, pts)] one lane's centreline each (the carriageway is the union of an edge's lanes)."""
    out = []
    for e in EDGES:
        for ln in e["lanes"]:
            if not ln["veh"] and not paths_too: continue
            if win.hit(ln["pts"], 6): out.append((ln["w"], ln["pts"], e, ln))
    return out


def draw_roads_far(s, win, clip_id):
    d = []
    for w, pts, e, ln in road_lanes(win, False):
        if ln["idx"] > 0 or (e["id"].startswith("-") and e["id"][1:] in EDGE_IDS): continue   # one centreline per carriageway pair
        d.append(path_d(win, pts, min_px=3.0, prec=2))
    s.raw(f"<path clip-path='url(#{clip_id})' fill='none' stroke='#6e6a62' stroke-opacity='0.9' stroke-width='1.5' stroke-linejoin='round' d='{''.join(d)}'/>")


def draw_roads_real(s, win, clip_id, min_px, markings=False):
    lanes = road_lanes(win, True)
    by_w = {}
    for w, pts, e, ln in lanes: by_w.setdefault(round(w / win.mpp, 1), []).append(path_d(win, pts, min_px=min_px))
    jd = [path_d(win, j, close=True, min_px=min_px) for j in JUNCS if win.hit(j)]
    s.raw(f"<g clip-path='url(#{clip_id})' stroke-linecap='round' stroke-linejoin='round' fill='none'>")
    cas = 1.6 * 2 / win.mpp   # 1.6 m a side
    s.raw(f"<path fill='#463c32' stroke='#463c32' stroke-width='{f1(cas)}' d='{''.join(jd)}'/>")
    for n_, (wp, ds) in enumerate(by_w.items()):
        s.raw(f"<defs><path id='{clip_id}r{n_}' d='{''.join(ds)}'/></defs><use href='#{clip_id}r{n_}' stroke='#463c32' stroke-width='{f1(wp + cas)}'/>")
    s.raw(f"<path fill='#ece2c4' stroke='#ece2c4' stroke-width='0.6' d='{''.join(jd)}'/>")
    for n_, wp in enumerate(by_w): s.raw(f"<use href='#{clip_id}r{n_}' stroke='#ece2c4' stroke-width='{f1(wp)}'/>")
    if markings:
        md = []
        for w, pts, e, ln in lanes:
            if not ln["veh"] or e["id"].startswith("-") or w < 2.6 or len(pts) < 2: continue
            twin = ("-" + e["id"]) in EDGE_IDS; multi = len(e["lanes"]) > 1 and ln["idx"] < len(e["lanes"]) - 1
            if not (twin or multi): continue
            off = []   # the lane's LEFT boundary (SUMO lane 0 is the right-most)
            for i, (x, y) in enumerate(pts):
                a = pts[max(i - 1, 0)]; b = pts[min(i + 1, len(pts) - 1)]
                dx, dy = b[0] - a[0], b[1] - a[1]; L = math.hypot(dx, dy) or 1
                off.append((x - dy / L * w / 2, y + dx / L * w / 2))
            md.append(path_d(win, off, min_px=1.0))
        s.raw(f"<path stroke='#ffffff' stroke-opacity='0.9' stroke-width='{f1(max(1.0, 0.15 / win.mpp))}' stroke-linecap='butt' stroke-dasharray='{f1(3 / win.mpp)} {f1(5 / win.mpp)}' d='{''.join(md)}'/>")
    s.raw("</g>")
    return len(lanes), len(jd)


# ── sheet ────────────────────────────────────────────────────────────────────────────────────────────────────────────
FAR_MPP, MID_MPP, CLOSE_MPP = 6.0, 2.4, 0.6
MID = (-1200, -700, 300, 300)       # 1500 x 1000 m: the town of Štěchovice (1 001 of the 4 822 buildings, found by a density scan)
CLOSE = (-600, -50, -200, 250)      # 400 x 300 m: the densest block inside it (152 buildings)
PAD = 10
fw = (TX1 - TX0) / FAR_MPP; fh = (TY1 - TY0) / FAR_MPP
FARX, FARY = 20, 150
MIDX = int(FARX + fw + 2 * PAD + 30)
MIDY = FARY
mw = (MID[2] - MID[0]) / MID_MPP; mh = (MID[3] - MID[1]) / MID_MPP
CLX, CLY = MIDX, int(MIDY + mh + 190)
cw = (CLOSE[2] - CLOSE[0]) / CLOSE_MPP; ch = (CLOSE[3] - CLOSE[1]) / CLOSE_MPP
W = int(max(MIDX + max(mw, cw) + 24, 1420)); H = int(max(CLY + ch + 90, FARY + fh + 450))
s = Svg(W, H, "2-D map relief background — three zooms of the Štěchovice input set  (proposal, DESIGN_Map2D_Relief_Background §6 / §8)",
        "Full colour = SPECIFIED · grey dashed + 'unchanged' = CONTEXT · terrain, roads and buildings are the real input files (assets/terrain-input/Stechovice); the damaged house is an example.")
OUTSIDE = "#26282c"


def para(x, y, t, c, sz=11, w=650, lead=13.5):
    cur = ""
    for word in t.split(" "):
        trial = (cur + " " + word).strip()
        if cur and text_width(trial, sz) > w: s.text(x, y, cur, c, sz); y += lead; cur = word
        else: cur = trial
    s.text(x, y, cur, c, sz)
    return y + lead


def head(x, y, title, scope, w):
    s.text(x, y, title, "#E8E8EE", 13.5, weight="bold")
    return para(x, y + 17, scope, C.NOTE, 11, w) + 2


def ctx(x, y, w, h, tag):
    s.rect(x, y, w, h, "none", stroke="#8A8A96", dash="4 3")
    s.text(x + w - 3, y - 3, tag, "#8A8A96", 9.5, "end")


def clip(win, cid, x=None, y=None, w=None, h=None):
    s.raw(f"<clipPath id='{cid}'><rect x='{f1(win.px if x is None else x)}' y='{f1(win.py if y is None else y)}' width='{f1(win.w if w is None else w)}' height='{f1(win.h if h is None else h)}'/></clipPath>")


def scale_bar(win, x, y, metres, label):
    L = metres / win.mpp
    s.raw(f"<path d='M{f1(x)} {f1(y - 4)}v4h{f1(L)}v-4' stroke='{C.SUB}' stroke-width='1.2' fill='none'/>")
    s.text(x + L + 6, y, label, C.SUB, 10.5)


def frame_note(win):
    ctx(win.px - 3, win.py - 3, win.w + 6, win.h + 6, "map panel frame · entities, cards, toolbar: context, unchanged")


def marker(win, sub, col="#ffffff"):
    """The window of a finer panel drawn on a coarser one (a grey annotation, not drawn by the app)."""
    x0, y0, x1, y1 = sub
    s.raw(f"<rect x='{f1(win.X(x0))}' y='{f1(win.Y(y1))}' width='{f1((x1 - x0) / win.mpp)}' height='{f1((y1 - y0) / win.mpp)}' fill='none' stroke='{col}' "
          f"stroke-width='1.2' stroke-dasharray='5 3'/>")


# ═══ panel 1 — FAR ═══════════════════════════════════════════════════════════════════════════════════════════════════
far = Win(TX0 - PAD * FAR_MPP, TY0 - PAD * FAR_MPP, TX1 + PAD * FAR_MPP, TY1 + PAD * FAR_MPP, FAR_MPP, FARX, FARY)
y = head(FARX, FARY - 70, "1 · FAR — the whole terrain, ≈ 6 m / px",
         "Shading and 50 m contours (every 5th, the 250 m index, thicker); roads stay the light symbol — constant ≈ 1.5 px grey centrelines (RB-8); woods, scrub, "
         "water and buildings from the plan; no labels (they come with the zoom, RB-5).", int(far.w))
s.rect(far.px, far.py, far.w, far.h, OUTSIDE)
clip(far, "cfar")
clip(far, "cterr", far.X(TX0), far.Y(TY1), (TX1 - TX0) / FAR_MPP, (TY1 - TY0) / FAR_MPP)
relief_cells(s, far, 30, 2.5, "cterr", rect=(TX0, TY0, TX1, TY1))
lab = draw_contours(s, far, "cfar", 15, 50, 0.9, 9, labels=False)
draw_roads_far(s, far, "cfar")
draw_fill_group(s, far, WOODS, "#3c823c", f1(110 / 255), 1.6, "cfar")
draw_fill_group(s, far, SCRUB, "#78a050", f1(80 / 255), 1.6, "cfar")
draw_fill_group(s, far, WATER, "#4678d2", f1(230 / 255), 1.2, "cfar")
nb_far = small_rects(s, far, BUILD, "#962828", f1(230 / 255), "cfar")
marker(far, MID)
s.text(far.X(MID[2]) + 4, far.Y(MID[3]) + 11, "panel 2", "#ffffff", 10)
frame_note(far)
scale_bar(far, far.px + 14, far.py + far.h - 14, 1000, "1 km")
s.text(far.px + far.w - 8, far.py + far.h - 8, "outside the terrain rectangle: no relief (RB-10)", "#8A8A96", 10, "end")

# ═══ panel 2 — MIDDLE ════════════════════════════════════════════════════════════════════════════════════════════════
mid = Win(*MID, MID_MPP, MIDX, MIDY)
head(MIDX, MIDY - 70, "2 · MIDDLE — the town of Štěchovice, 1.5 × 1 km, ≈ 2.4 m / px",
     "20 m contours, the 100 m index labelled along its line (a few per line, rotated with it, halo in the sand); real-width roads: dark casing, then cream fill, junction "
     "shapes filled (so intersections join), one fill per carriageway; the plan's fills over the roads (a lane through a wood shows as a gap in the green, RB-9).", int(mw))
clip(mid, "cmid")
s.rect(mid.px, mid.py, mid.w, mid.h, OUTSIDE)
relief_cells(s, mid, 15, 3.0, "cmid")
lab = draw_contours(s, mid, "cmid", 6, 20, 0.8, 9)
nl, nj = draw_roads_real(s, mid, "cmid", 0.7)
draw_fill_group(s, mid, WOODS, "#3c823c", f1(110 / 255), 0.9, "cmid")
draw_fill_group(s, mid, SCRUB, "#78a050", f1(80 / 255), 0.9, "cmid")
draw_fill_group(s, mid, WATER, "#4678d2", f1(230 / 255), 0.9, "cmid")
nb_mid = draw_fill_group(s, mid, BUILD, "#962828", f1(230 / 255), 0.7, "cmid")
draw_labels(s, lab, 9)
marker(mid, CLOSE)
s.text(mid.X(CLOSE[2]) + 4, mid.Y(CLOSE[3]) + 11, "panel 3", "#ffffff", 10)
frame_note(mid)
scale_bar(mid, mid.px + 14, mid.py + mid.h - 12, 200, "200 m")

# ═══ panel 3 — CLOSE ═════════════════════════════════════════════════════════════════════════════════════════════════
cl = Win(*CLOSE, CLOSE_MPP, CLX, CLY)
head(CLX, CLY - 70, "3 · CLOSE — one block, 400 × 300 m, ≈ 0.6 m / px",
     "10 m contours, the 50 m index labelled; lane markings in white dashes between opposite lanes (the net has no pedestrian crossings, only rail crossings — so none are drawn); "
     "one building destroyed, in the rubble colour (TerrainPlan2D.RubbleFill 128·118·104).", int(cw))
clip(cl, "ccl")
s.rect(cl.px, cl.py, cl.w, cl.h, OUTSIDE)
relief_cells(s, cl, 5, 4.0, "ccl")
lab = draw_contours(s, cl, "ccl", 2, 10, 1.0, 10, per_line=3)
nl3, nj3 = draw_roads_real(s, cl, "ccl", 0.5, markings=True)
draw_fill_group(s, cl, WOODS, "#3c823c", f1(110 / 255), 0.5, "ccl")
draw_fill_group(s, cl, SCRUB, "#78a050", f1(80 / 255), 0.5, "ccl")
draw_fill_group(s, cl, WATER, "#4678d2", f1(230 / 255), 0.5, "ccl")


def area(r):
    return abs(sum(r[i][0] * r[(i + 1) % len(r)][1] - r[(i + 1) % len(r)][0] * r[i][1] for i in range(len(r)))) / 2


cx0, cy0 = (CLOSE[0] + CLOSE[2]) / 2, (CLOSE[1] + CLOSE[3]) / 2
cand = [(math.hypot(sum(q[0] for q in r[0]) / len(r[0]) - cx0, sum(q[1] for q in r[0]) / len(r[0]) - cy0), p, r) for p, r in BUILD
        if cl.hit(r[0]) and 90 < area(r[0]) < 400]
cand.sort(key=lambda t: t[0]); dmg_id, dmg_rings = cand[0][1].get("id"), cand[0][2]
nb_cl = draw_fill_group(s, cl, BUILD, "#962828", f1(230 / 255), 0.5, "ccl", skip={dmg_id})
s.raw(f"<path clip-path='url(#ccl)' fill-rule='evenodd' fill='#80766a' fill-opacity='{f1(235 / 255)}' d='{poly_path(cl, dmg_rings, 0.4)}'/>")
draw_labels(s, lab, 10)
dx = sum(q[0] for q in dmg_rings[0]) / len(dmg_rings[0]); dy = sum(q[1] for q in dmg_rings[0]) / len(dmg_rings[0])
s.raw(f"<path d='M{f1(cl.X(dx))} {f1(cl.Y(dy))} L{f1(cl.X(dx) + 50)} {f1(cl.Y(dy) - 50)}' stroke='#fff' stroke-width='1' stroke-dasharray='3 3'/>")
s.rect(cl.X(dx) + 50, cl.Y(dy) - 68, 150, 20, "#141418", rx=3); s.text(cl.X(dx) + 58, cl.Y(dy) - 54, "damaged: rubble colour", "#fff", 11.5)
frame_note(cl)
scale_bar(cl, cl.px + 14, cl.py + cl.h - 12, 50, "50 m")

# captions under the panels
for win, y0, txt in ((far, far.py + far.h + 8, "SPECIFIES  shading + 50 m contours + the light road symbol + the plan's colours at the whole-terrain zoom. CONTEXT  entities, cards, toolbar, panels: context, unchanged."),
                     (mid, mid.py + mid.h + 14, "SPECIFIES  20 m contours with labelled 100 m index lines · real-width roads (casing, then fill; junctions filled) · the plan over the roads. CONTEXT  entities, cards, toolbar, panels: context, unchanged."),
                     (cl, cl.py + cl.h + 14, "SPECIFIES  10 m contours with labelled 50 m index lines · lane markings · a destroyed building in the rubble colour. CONTEXT  entities, cards, toolbar, panels: context, unchanged.")):
    para(win.px, y0 + 4, txt, C.SUB, 10.5, int(win.w))

# ═══ inset — the Map layer switches (RB-11) ══════════════════════════════════════════════════════════════════════════
IX, IY, IW = FARX, int(far.py + far.h + 70), int(far.w)
s.text(IX, IY - 10, "4 · The Map group of \"Tactical Map Layers\" — two new switches (RB-11)", "#E8E8EE", 13.5, weight="bold")
s.window(IX, IY, 440, 330, "Tactical Map Layers")
s.text(IX + 10, IY + 38, "Showing", C.TXT); s.text(IX + 160, IY + 38, "2-D map", C.SUB)
s.header(IX + 6, IY + 46, 428, "Map", FA.MAP, C.GREEN)
rows = [("Terrain (2-D)", True, False), ("Relief", True, True), ("Contours", True, True), ("Grid (2-D)", True, False), ("Terrain zones", True, False),
        ("Roads", True, False), ("Road nodes", False, False), ("Traffic", True, False), ("Tactical graphics", True, False), ("Doors", True, False)]
ry = IY + 74
for lab_, on, new in rows:
    if new: s.rect(IX + 8, ry - 3, 424, 25, "#1F3A24", rx=3)
    s.form_row(IX + 16, ry, lab_, 190, "checkbox", on)
    if new: s.text(IX + 232, ry + 14, "NEW", C.GREEN, 10)
    else: s.text(IX + 262, ry + 14, "", C.NOTE, 10)
    ry += 25
    if lab_ == "Contours": ry += 2
ctx(IX + 8, IY + 74 - 3, 424, 25, "unchanged")
ctx(IX + 8, IY + 74 + 2 * 25 + 2 + 22, 424, 25 * 8 - 22, "")
s.text(IX + 10, ry + 20, "… Cover, Navmesh, Navmesh: which layer, Spatial grid, Dim transient entities — unchanged.", C.NOTE, 10.5)
ty = para(IX + 460, IY + 14, "SPECIFIES  two new rows, Relief and Contours, in the look of the existing Terrain (2-D) row: label first, the checkbox in column 2 "
          "(rows are built by reflection from MapLayerGroup, LayerControlGizmo.cs:279-312). The rows around them are context, unchanged.", C.SUB, 11, int(far.w) - 470)
ty = para(IX + 460, ty + 8, "Both on by default. The stored ShowSatelliteLayer flag (nothing draws it) is NOT reused: that would flip every saved config (RB-11).", C.PEND, 10.5, int(far.w) - 470)
para(IX + 460, ty + 8, "Relief = the base tint and shading; Contours = the lines and their labels, so Contours off leaves shading only. PROPOSAL: placed beneath "
     "Terrain (2-D); their bits are the next free after TrainingAim = 34.", C.NOTE, 10.5, int(far.w) - 470)

if __name__ == "__main__":
    out = os.path.join(ROOT, "docs", "designs", "map", "mockups", "map2d-relief.svg")
    os.makedirs(os.path.dirname(out), exist_ok=True)
    s.save(out)
    print(os.path.abspath(out), os.path.getsize(out) // 1024, "KB;", "far buildings", nb_far, "mid", nb_mid, "close", nb_cl, "; mid lanes", nl, "junctions", nj,
          "; close lanes", nl3, "junctions", nj3, "; damaged", dmg_id)
    if len(sys.argv) > 1: render(out, sys.argv[1], W, H)
