"""hrot_parachutes.py - U-49 (CE-11134, gateway DD-047): the airborne look the IG draws itself (user 2026-12-22: "we do not have any parachute model
so you will need to build something on your own") - plain numpy, writes OBJ (z-up, cm) + parachutes.json into --out:

    SM_HrotCanopy_Round      the static-line / ejection canopy: ~10 m across, its skirt 6.5 m above the shoulders, 28 gores billowing between
                             the lines, a vent at the apex; the lines down to two risers at the shoulders (HROT's sizes, DPS guide "Canopies")
    SM_HrotCanopy_RamAir     the free-fall wing: 8.5 m span, 3.4 m chord, 4.8 m above, arched (tips lower), 9 cells with an aerofoil section,
                             lines from 4 rows to the risers
    SM_HrotCanopy_RoundFallen / _RamAirFallen   the canopy lying on the ground BEHIND the man (its middle ~6 m back), crumpled, a few lines to him
    SM_HrotEjectionSeat      a rocket seat: pan, back, headrest, side rails, the rocket tube under the pan; origin = where the man's hips sit
    SM_HrotRope              5 cm fast rope, 1 m long, from z 0 DOWN to -1 m (scaled to its length)
    SM_HrotRopeCoil          the spare rope lying coiled at the foot

Fabric and Lines are drawn with TWO-SIDED materials (one face each). Every canopy's origin is the man's SHOULDERS (his body frame: x forward, y left, z up); the IG opens it by scaling x / y (HROT's opening formula,
a long narrow streamer while it deploys) and crossfades to the fallen sheet as it collapses.
Slots: Fabric, Lines, Seat, Rope.

    python scripts/unreal/hrot_parachutes.py --out <dir>
"""
import argparse, json, math, os
import numpy as np

SLOTS = ("Fabric", "Lines", "Seat", "Rope")


class Mesh:
    def __init__(self):
        self.v, self.n, self.uv, self.f = [], [], [], {s: [] for s in range(len(SLOTS))}

    def vert(self, p, n, uv):
        self.v.append(tuple(p)); self.n.append(tuple(n)); self.uv.append(tuple(uv)); return len(self.v) - 1

    def tri(self, slot, a, b, c, two=False):
        """one face, wound so its front faces along its vertices' normal (two-sidedness is the MATERIAL's: Fabric, Lines)"""
        g = np.cross(np.subtract(self.v[b], self.v[a]), np.subtract(self.v[c], self.v[a]))
        if np.dot(g, self.n[a]) < 0: b, c = c, b
        self.f[slot].append((a, b, c))

    def quad(self, slot, a, b, c, d, two=False):
        self.tri(slot, a, b, c); self.tri(slot, a, c, d)

    def write(self, fn):
        with open(fn, "w", encoding="ascii") as o:
            o.write("# hrot_parachutes.py\n")
            for x, y, z in self.v: o.write(f"v {x * 100:.2f} {-y * 100:.2f} {z * 100:.2f}\n")   # HROT y left -> Unreal y right
            for u, w in self.uv: o.write(f"vt {u:.4f} {w:.4f}\n")
            for x, y, z in self.n: o.write(f"vn {x:.4f} {-y:.4f} {z:.4f}\n")
            for s, name in enumerate(SLOTS):
                if not self.f[s]: continue
                o.write(f"g {name}\nusemtl {name}\n")
                for a, b, c in self.f[s]:   # the y mirror flips the handedness: write c, b to keep the faces outward
                    o.write(f"f {a + 1}/{a + 1}/{a + 1} {c + 1}/{c + 1}/{c + 1} {b + 1}/{b + 1}/{b + 1}\n")

    def tris(self): return sum(len(t) for t in self.f.values())


def unit(v):
    v = np.asarray(v, float); n = np.linalg.norm(v); return v / n if n > 1e-9 else v


def line(m, a, b, w=0.012):
    """a suspension line: two crossed thin ribbons from a to b (seen from any side)"""
    a, b = np.asarray(a, float), np.asarray(b, float)
    d = unit(b - a); s1 = unit(np.cross(d, [0, 0, 1] if abs(d[2]) < 0.95 else [1, 0, 0])); s2 = unit(np.cross(d, s1))
    for s in (s1, s2):
        i = [m.vert(p, s, uv) for p, uv in ((a - s * w, (0, 0)), (a + s * w, (1, 0)), (b + s * w, (1, 1)), (b - s * w, (0, 1)))]
        m.quad(1, *i, two=True)


def surface(m, P, slot=0, two=True):
    """a grid surface P[i][j] (rows i, columns j) with per-vertex normals"""
    P = np.asarray(P, float); R, C = P.shape[:2]
    du = np.gradient(P, axis=0); dv = np.gradient(P, axis=1)
    idx = [[m.vert(P[i][j], unit(np.cross(du[i][j], dv[i][j])), (j / (C - 1) * 4, i / (R - 1) * 4)) for j in range(C)] for i in range(R)]
    for i in range(R - 1):
        for j in range(C - 1):
            m.quad(slot, idx[i][j], idx[i + 1][j], idx[i + 1][j + 1], idx[i][j + 1], two=two)
    return idx


RISER = (np.array([0.0, 0.22, 0.0]), np.array([0.0, -0.22, 0.0]))   # the two riser tops at his shoulders (y left)


def round_canopy(gores=28, rings=10, R=5.0, skirt=6.5, crown=2.4, vent=0.35):
    m = Mesh(); P = []
    for i in range(rings + 1):   # from the vent (i 0) down to the skirt
        t = i / rings; r = vent + (R - vent) * math.sin(t * math.pi / 2)
        z = skirt + crown * math.cos(t * math.pi / 2)
        row = []
        for j in range(gores * 4 + 1):   # 4 columns per gore: it billows outward between two lines
            a = 2 * math.pi * j / (gores * 4); g = (j % 4) / 4.0
            bulge = 1 + 0.045 * math.sin(g * math.pi) * (0.3 + 0.7 * t)
            zz = z - (0.25 * math.sin(g * math.pi) if i == rings else 0)   # the scalloped skirt
            row.append((r * bulge * math.cos(a), r * bulge * math.sin(a), zz))
        P.append(row)
    surface(m, P)
    for j in range(gores):   # a line from each gore seam at the skirt to the nearer riser
        a = 2 * math.pi * j / gores; top = (R * math.cos(a), R * math.sin(a), skirt)
        line(m, top, RISER[0] if math.sin(a) >= 0 else RISER[1])
    for rz in RISER: line(m, rz, rz + np.array([0, 0, 0.55]), w=0.02)   # the risers themselves
    return m


def ram_air(cells=9, span=8.5, chord=3.4, height=4.8, droop=0.9, thick=0.42):
    m = Mesh(); nsp = cells * 4; nch = 14
    def arc(s):   # s -1..1 across the span: the wing's arch (tips lower, angled in)
        return s * span / 2, height - droop * s * s
    def section(u):   # u 0 (leading edge) .. 1 (trailing): upper / lower surface offsets
        up = thick * 2.9 * math.sqrt(max(u, 0)) * (1 - u) ** 1.3; lo = -thick * 0.18 * math.sin(u * math.pi)
        return up, lo
    for surf in (0, 1):
        P = []
        for i in range(nch + 1):
            u = i / nch; x = chord * (0.35 - u)   # leading edge forward of his shoulders
            up, lo = section(u)
            row = []
            for j in range(nsp + 1):
                s = -1 + 2 * j / nsp; y, z = arc(s); cell = (j % 4) / 4.0
                bulge = 1 + 0.10 * math.sin(cell * math.pi) if surf == 0 else 1.0
                row.append((x, y, z + (up * bulge if surf == 0 else lo)))
            P.append(row)
        surface(m, P)
    for j in range(cells + 1):   # the ribs' lines: 4 rows along the chord
        s = -1 + 2 * j / cells; y, z = arc(s)
        for u in (0.08, 0.3, 0.55, 0.85):
            x = chord * (0.35 - u); _, lo = section(u)
            line(m, (x, y, z + lo), RISER[0] if y >= 0 else RISER[1])
    for rz in RISER: line(m, rz, rz + np.array([0, 0, 0.55]), w=0.02)
    return m


def fallen(kind, rng):
    """the canopy lying flat on the ground behind him: origin = his FEET (it is drawn where he lies / sits), its middle ~6 m back"""
    m = Mesh(); L, W = (8.0, 5.5) if kind == "Round" else (4.0, 8.5)
    nx, ny = 24, 18; cx = -6.0
    P = []
    for i in range(nx + 1):
        row = []
        for j in range(ny + 1):
            u, v = i / nx - 0.5, j / ny - 0.5
            edge = max(abs(u) * 2, abs(v) * 2)
            shrink = 1 - 0.18 * edge ** 3 if kind == "Round" else 1.0
            x = cx + u * L * shrink; y = v * W * (1 - 0.25 * abs(u) if kind == "Round" else 1)
            z = 0.03 + 0.12 * max(0, math.sin(u * 9 + v * 3) * math.cos(v * 7)) * (1 - edge) + rng.uniform(0, 0.04)
            row.append((x, y, z))
        P.append(row)
    surface(m, P)
    for k in range(6):   # a few lines from the sheet's near edge to his shoulders on the ground (he sits: ~0.9 m up)
        y = (k / 5 - 0.5) * W * 0.6
        line(m, (cx + L * 0.45, y, 0.05), (0, 0.15 if y >= 0 else -0.15, 0.9))
    return m


def box(m, slot, lo, hi):
    lo, hi = np.asarray(lo, float), np.asarray(hi, float)
    c = [np.array([hi[0] if k & 1 else lo[0], hi[1] if k & 2 else lo[1], hi[2] if k & 4 else lo[2]]) for k in range(8)]
    for f, n in (((0, 2, 3, 1), (0, 0, -1)), ((4, 5, 7, 6), (0, 0, 1)), ((0, 1, 5, 4), (0, -1, 0)), ((2, 6, 7, 3), (0, 1, 0)), ((0, 4, 6, 2), (-1, 0, 0)), ((1, 3, 7, 5), (1, 0, 0))):
        i = [m.vert(c[k], n, (c[k][0] + c[k][2], c[k][1] + c[k][2])) for k in f]
        m.quad(slot, *i)   # wound outward by its normal


def seat():
    m = Mesh()
    box(m, 2, (-0.30, -0.27, -0.10), (0.25, 0.27, 0.0))     # the pan, its top where his hips sit (z 0)
    box(m, 2, (-0.36, -0.27, -0.05), (-0.26, 0.27, 0.80))    # the back
    box(m, 2, (-0.38, -0.20, 0.80), (-0.24, 0.20, 1.05))     # the headrest / the parachute container
    for y in (-0.30, 0.30):
        box(m, 2, (-0.42, y - 0.03, -0.35), (-0.36, y + 0.03, 1.10))   # the rails
        box(m, 2, (-0.30, y - 0.025, -0.08), (0.18, y + 0.025, 0.12))  # the side handles' frame
    box(m, 2, (-0.20, -0.07, -0.42), (0.05, 0.07, -0.10))     # the rocket under the pan (its flame is the IG's effect)
    return m


def rope(sides=8, r=0.025):
    m = Mesh(); ring = []
    for z in (0.0, -1.0):
        ring.append([m.vert((r * math.cos(2 * math.pi * k / sides), r * math.sin(2 * math.pi * k / sides), z),
                            (math.cos(2 * math.pi * k / sides), math.sin(2 * math.pi * k / sides), 0), (k / sides, -z)) for k in range(sides)])
    for k in range(sides):
        a, b = ring[0][k], ring[0][(k + 1) % sides]; c, d = ring[1][(k + 1) % sides], ring[1][k]
        m.quad(3, a, d, c, b)
    return m


def coil(turns=5, R=0.38, r=0.025, sides=6, seg=28):
    m = Mesh(); prev = None
    for t in range(turns * seg + 1):
        a = 2 * math.pi * t / seg; rr = R - 0.012 * (t / seg); z = r + 0.045 * (t / seg) / turns * 2
        c = np.array([rr * math.cos(a), rr * math.sin(a), z]); tng = unit((-math.sin(a), math.cos(a), 0)); nr = unit((math.cos(a), math.sin(a), 0))
        ring = [m.vert(c + r * (math.cos(2 * math.pi * k / sides) * nr + math.sin(2 * math.pi * k / sides) * np.array([0, 0, 1])),
                       math.cos(2 * math.pi * k / sides) * nr + math.sin(2 * math.pi * k / sides) * np.array([0, 0, 1]), (k / sides, t / seg)) for k in range(sides)]
        if prev:
            for k in range(sides): m.quad(3, prev[k], prev[(k + 1) % sides], ring[(k + 1) % sides], ring[k])
        prev = ring
    return m


def platform():
    """CE-11137: an air-drop PLATFORM - 1 x 1 m (the IG scales it to the vehicle: 1 m longer, 0.6 m wider), 0.35 m thick, its TOP at z 0 (the deck);
    side rails and three cross skids under it (the Seat slot's dark metal)"""
    m = Mesh()
    box(m, 2, (-0.5, -0.5, -0.27), (0.5, 0.5, 0.0))            # the deck
    for y in (-0.5, 0.47):
        box(m, 2, (-0.5, y, -0.27), (0.5, y + 0.03, 0.05))     # the side rails, a little proud of the deck
    for x in (-0.42, -0.02, 0.38):
        box(m, 2, (x, -0.48, -0.35), (x + 0.04, 0.48, -0.27))  # the skids
    return m


def main():
    ap = argparse.ArgumentParser(); ap.add_argument("--out", required=True); ap.add_argument("--seed", type=int, default=49)
    a = ap.parse_args(); os.makedirs(a.out, exist_ok=True); rng = np.random.default_rng(a.seed)
    items = {"SM_HrotCanopy_Round": round_canopy(), "SM_HrotCanopy_RamAir": ram_air(), "SM_HrotCanopy_RoundFallen": fallen("Round", rng),
             "SM_HrotCanopy_RamAirFallen": fallen("RamAir", rng), "SM_HrotEjectionSeat": seat(), "SM_HrotRope": rope(), "SM_HrotRopeCoil": coil(), "SM_HrotCargoPlatform": platform()}
    out = []
    for name, m in items.items():
        fn = name + ".obj"; m.write(os.path.join(a.out, fn)); out.append({"name": name, "file": fn, "tris": m.tris()})
        print(f"{name}: {m.tris()} triangles")
    json.dump({"items": out}, open(os.path.join(a.out, "parachutes.json"), "w"), indent=1)


if __name__ == "__main__":
    main()
