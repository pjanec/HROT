"""hrot_burnt_trees.py - U-31b (user 2026-12-22: "burnt and cut-in-the-half trees ... procedurally in multiple variants sizes and shapes ... so that we
could have whole burnt forests from these, not forced to use one model we have, also placing burnt fallen tree logs on the ground").

Plain Python (numpy), outside Unreal: writes one Wavefront OBJ per variant + burnt-trees.json into --out; hrot_burnt_assets.py imports them as
/Game/Hrot/BurntTrees/SM_HrotBurnt_<Kind>_<NN> (slot 0 "Bark" = charred bark, slot 1 "Wood" = the broken / splintered inner wood).

    python hrot_burnt_trees.py --out <dir> [--tall 8] [--trunk 6] [--stump 5] [--log 8] [--seed 31]

Kinds (the names hrot_add_burnt sorts by): Tall = a dead snag, tapering, short broken stubs low, bare forked branches and twigs high (the
first picture); Trunk = snapped part-way, a jagged broken top, sometimes a side leader carrying on up (the second picture); Stump = a low jagged
stump; Log = a clean fallen trunk lying along +X, broken at both ends, a few stubs, sunk a little into the ground; Fallen = a whole Tall or Trunk
snapped at its foot and lying along +X, its branches sticking out (U-31b, user 2026-12-22: "those with the branches pointing out of the tree
trunk (not just clean logs)").

Each mesh: metres in the generator, written in Unreal centimetres (x, -y, z) with z up; pivot at the foot (standing) or the middle of the
underside (log); the root flare sinks 0.4 m under 0 so a slope does not show a gap. LOOK ONLY - HROT's sight reads the wood's density, nothing
here is in the simulation.
"""
import argparse, json, math, os
import numpy as np

TEX_M = 1.2   # one bark texture tile covers about this many metres (both ways)


class Mesh:
    def __init__(self):
        self.v, self.n, self.uv, self.f = [], [], [], {0: [], 1: []}   # faces per slot: (vi, vi, vi) with vt = vn = vi

    def add(self, pts, nrm, uv):
        b = len(self.v); self.v += list(pts); self.n += list(nrm); self.uv += list(uv); return b

    def tri(self, slot, a, b, c): self.f[slot].append((a, b, c))

    def write(self, fn):
        with open(fn, "w", encoding="ascii") as o:
            o.write("# hrot_burnt_trees.py\n")
            # z-up as generated: measured 2026-12-22, Unreal's OBJ import does NOT turn a y-up OBJ upright (the first set came in lying down)
            for x, y, z in self.v: o.write(f"v {x * 100:.2f} {y * 100:.2f} {z * 100:.2f}\n")
            for u, w in self.uv: o.write(f"vt {u:.4f} {w:.4f}\n")
            for x, y, z in self.n: o.write(f"vn {x:.4f} {y:.4f} {z:.4f}\n")
            for slot, name in ((0, "Bark"), (1, "Wood")):
                if not self.f[slot]: continue
                o.write(f"g {name}\nusemtl {name}\n")
                for a, b, c in self.f[slot]:
                    o.write(f"f {a + 1}/{a + 1}/{a + 1} {b + 1}/{b + 1}/{b + 1} {c + 1}/{c + 1}/{c + 1}\n")

    def tris(self): return sum(len(t) for t in self.f.values())


def frames(P):
    """Parallel-transport frames along a polyline: tangent T, normal N, binormal B per point."""
    T = np.gradient(P, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True)
    a = np.array([0, 0, 1.0]) if abs(T[0][2]) < 0.9 else np.array([1.0, 0, 0])
    N = [np.cross(T[0], np.cross(a, T[0]))]; N[0] /= np.linalg.norm(N[0])
    for i in range(1, len(P)):
        n = N[-1] - T[i] * np.dot(N[-1], T[i]); ln = np.linalg.norm(n)
        N.append(n / ln if ln > 1e-6 else N[-1])
    N = np.array(N); return T, N, np.cross(T, N)


def tube(m, P, R, sides, rng, furrow=0.0, flare=None, end="point", start_cap=False, uv0=0.0, splinter=5.0):
    """A bark tube along spine P (k x 3) with radii R; furrow = relative depth of the vertical bark ridges; flare(i, theta) -> extra radius
    factor (the root buttresses); end = "point" (closes to the tip), "broken" (a jagged splintered top in the Wood slot) or "cut"."""
    T, N, B = frames(P)
    k = len(P); th = np.linspace(0, 2 * math.pi, sides + 1)   # the seam duplicated for the UVs
    reps = max(1, round(2 * math.pi * float(np.mean(R)) * 1.6 / TEX_M))   # whole texture repeats around: no seam
    s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]) + uv0
    ph = rng.uniform(0, 2 * math.pi, 3); fq = rng.integers(5, 9)
    rings = []
    for i in range(k):
        rr = []
        for t in th:
            f = 1.0 + furrow * (0.6 * math.sin(fq * t + ph[0] + s[i] * 0.3) + 0.4 * math.sin(2 * fq * t + ph[1]))
            if flare: f *= flare(i, t)
            rr.append(R[i] * f)
        rings.append(rr)
    base = len(m.v)
    for i in range(k):
        for j, t in enumerate(th):
            d = N[i] * math.cos(t) + B[i] * math.sin(t)
            m.v.append(P[i] + d * rings[i][j]); m.n.append(d); m.uv.append((reps * j / sides, s[i] / TEX_M))
    w = sides + 1
    for i in range(k - 1):
        for j in range(sides):
            a, b, c, d = base + i * w + j, base + i * w + j + 1, base + (i + 1) * w + j + 1, base + (i + 1) * w + j
            m.tri(0, a, b, c); m.tri(0, a, c, d)
    top = base + (k - 1) * w
    if end == "point" or end == "broken" or end == "cut":
        # the end: a jagged (broken) or flat-ish (cut) cap in the Wood slot, its rim lifted in splinter teeth
        c = P[-1]; t_ = T[-1]; r = R[-1]
        if end == "point":
            tip = m.add([c + t_ * r * 3.0], [t_], [(0.5, s[-1] / TEX_M + 0.1)])
            for j in range(sides): m.tri(0, top + j, top + j + 1, tip)
        else:
            teeth = rng.uniform(0.0, 0.35, sides) * r * (3.0 if end == "broken" else 0.15)
            if end == "broken":
                for _ in range(rng.integers(1, 4)): teeth[rng.integers(sides)] += rng.uniform(1.5, max(1.6, splinter)) * r   # a few long splinters
            ring = []
            for j, t in enumerate(th[:-1]):
                d = N[-1] * math.cos(t) + B[-1] * math.sin(t)
                ring.append(c + d * rings[-1][j] * 0.92 + t_ * teeth[j])
            rim = m.add(ring, [t_] * sides, [(0.5 + 0.5 * math.cos(t), 0.5 + 0.5 * math.sin(t)) for t in th[:-1]])
            mid = m.add([c + t_ * float(np.mean(teeth)) * 0.6], [t_], [(0.5, 0.5)])
            for j in range(sides):   # bark wall up to the teeth (outside), then the splintered top
                jn = (j + 1) % sides
                m.tri(0, top + j, top + j + 1, rim + jn); m.tri(0, top + j, rim + jn, rim + j)
                m.tri(1, rim + j, rim + jn, mid)
    if start_cap:   # a log's other end
        c = P[0]; t_ = -T[0]; r = R[0]
        teeth = rng.uniform(0, 0.4, sides) * r
        ring = [c + (N[0] * math.cos(t) + B[0] * math.sin(t)) * rings[0][j] * 0.92 + t_ * teeth[j] for j, t in enumerate(th[:-1])]
        rim = m.add(ring, [t_] * sides, [(0.5 + 0.5 * math.cos(t), 0.5 + 0.5 * math.sin(t)) for t in th[:-1]])
        mid = m.add([c + t_ * float(np.mean(teeth)) * 0.6], [t_], [(0.5, 0.5)])
        for j in range(sides):
            jn = (j + 1) % sides
            m.tri(0, base + j + 1, base + j, rim + jn); m.tri(0, base + j, rim + j, rim + jn)
            m.tri(1, rim + jn, rim + j, mid)
    return T, N, B


def spine(p0, d, length, n, rng, wander=0.04, droop=0.0):
    """A gently wandering centre line from p0 along d; droop pulls it down along its length (a long branch)."""
    d = np.asarray(d, float) / np.linalg.norm(d); P = [np.asarray(p0, float)]
    step = length / (n - 1)
    for i in range(1, n):
        d = d + rng.normal(0, wander, 3) + np.array([0, 0, -droop * step]); d /= np.linalg.norm(d)
        P.append(P[-1] + d * step)
    return np.array(P)


def unit_dir(az, el): return np.array([math.cos(el) * math.cos(az), math.cos(el) * math.sin(az), math.sin(el)])


def branch(m, P, R, rng, at, length, r0, el, sides, twigs, broken):
    """A side branch leaving the stem at index position `at` (fraction), up at `el` rad; with twigs (thin forks) on its outer half."""
    k = len(P); i = min(k - 2, max(1, int(at * (k - 1))))
    az = rng.uniform(0, 2 * math.pi); d = unit_dir(az, el)
    p0 = P[i] + d * R[i] * 0.6   # start just inside the stem surface
    nseg = max(3, int(length / 0.35))
    Q = spine(p0, d, length, nseg, rng, wander=0.12, droop=0.02 if length > 1.5 else 0.0)
    Rq = np.linspace(r0, r0 * (0.55 if broken else 0.12), nseg)
    tube(m, Q, Rq, sides, rng, furrow=0.05, end="broken" if broken else "point")
    if twigs:
        for _ in range(twigs):
            f = rng.uniform(0.35, 0.95); j = min(nseg - 2, int(f * (nseg - 1)))
            tl = rng.uniform(0.2, 0.7) * max(0.6, length * 0.45)
            Tq = np.gradient(Q, axis=0)[j]; Tq /= np.linalg.norm(Tq)
            side = np.cross(Tq, rng.normal(0, 1, 3)); side /= np.linalg.norm(side)
            dd = Tq * 0.6 + side * 0.8 + np.array([0, 0, rng.uniform(0.0, 0.5)])
            W = spine(Q[j], dd, tl, 3, rng, wander=0.25)
            tube(m, W, np.linspace(max(0.008, Rq[j] * 0.45), 0.004, 3), 4, rng, end="point")
            if rng.random() < 0.6:   # a fork on the twig
                W2 = spine(W[1], dd + rng.normal(0, 0.6, 3), tl * 0.5, 3, rng, wander=0.3)
                tube(m, W2, np.linspace(0.006, 0.003, 3), 3, rng, end="point")


def roots(m, r_base, rng, n):
    """Thin exposed root strands spreading over the ground from the foot (the pictures' roots)."""
    for _ in range(n):
        az = rng.uniform(0, 2 * math.pi); d = unit_dir(az, rng.uniform(-0.35, -0.1))
        p0 = np.array([math.cos(az), math.sin(az), 0]) * r_base * 0.9 + np.array([0, 0, rng.uniform(0.0, 0.15)])
        L = rng.uniform(0.3, 0.9)
        Q = spine(p0, d, L, 4, rng, wander=0.2)
        tube(m, Q, np.linspace(rng.uniform(0.015, 0.03), 0.004, 4), 4, rng, end="point")


def standing(rng, kind, height, fallen=False):
    """A standing dead tree of `height` m. kind: tall | trunk | stump. fallen: snapped off at the foot (no root flare, a broken base) -
    lay_down() then puts it on the ground."""
    m = Mesh()
    r_base = {"tall": rng.uniform(0.22, 0.32), "trunk": rng.uniform(0.18, 0.30), "stump": rng.uniform(0.18, 0.32)}[kind]
    lean = unit_dir(rng.uniform(0, 2 * math.pi), math.radians(90 - rng.uniform(0, 6 if kind != "stump" else 10)))
    if fallen: lean = np.array([0, 0, 1.0])   # lying: no lean, or its top would dive into the ground (or float)
    n = max(6, int(height / 0.45)) + 2
    P = spine((0, 0, 0.0 if fallen else -0.4), lean, height + (0.0 if fallen else 0.4), n, rng, wander=0.018 if kind == "tall" else 0.03)
    z = P[:, 2]; f = (z - z[0]) / (z[-1] - z[0])
    if kind == "tall": R = r_base * (1 - 0.93 * f ** 0.85)              # tapers almost to a point
    else: R = r_base * (1 - rng.uniform(0.15, 0.4) * f)               # snapped: still thick at the break
    lobes = rng.integers(4, 7); lph = rng.uniform(0, 2 * math.pi)
    def flare(i, t):   # the root flare: up to ~1.7x at the foot, buttress lobes, gone by ~0.9 m
        h = max(0.0, P[i][2]); e = math.exp(-h / 0.35)
        return 1 + e * (0.45 + 0.3 * max(0.0, math.cos(lobes * t + lph)))
    sides = 14 if kind != "stump" else 12
    # a trunk snapped by a shell: its splinters anywhere from short to violently long (shattered); a stump's stay short against its height
    tube(m, P, R, sides, rng, furrow=0.06, flare=None if fallen else flare, end="point" if kind == "tall" and rng.random() < 0.6 else "broken",
         splinter=2.0 if kind == "stump" else (rng.uniform(4.0, 10.0) if kind == "trunk" else 5.0), start_cap=fallen)
    if not fallen: roots(m, r_base * 1.4, rng, rng.integers(5, 10))
    if kind == "tall":
        for _ in range(rng.integers(3, 7)):   # short broken stubs, low
            branch(m, P, R, rng, rng.uniform(0.2, 0.55), rng.uniform(0.15, 0.6), r_base * rng.uniform(0.15, 0.25), math.radians(rng.uniform(5, 35)), 6, 0, True)
        for _ in range(rng.integers(4, 9)):   # bare branches with twigs, high
            a = rng.uniform(0.45, 0.92)
            branch(m, P, R, rng, a, rng.uniform(1.3, 3.4) * (1.25 - a), r_base * rng.uniform(0.1, 0.17), math.radians(rng.uniform(15, 55)), 6,
                   int(rng.integers(4, 10)), rng.random() < 0.25)
    elif kind == "trunk":
        for _ in range(rng.integers(1, 4)):
            branch(m, P, R, rng, rng.uniform(0.3, 0.8), rng.uniform(0.15, 0.5), r_base * rng.uniform(0.15, 0.25), math.radians(rng.uniform(5, 35)), 6, 0, True)
        if rng.random() < 0.55:   # a side leader carrying on up past the break (the second picture's fork)
            a = rng.uniform(0.45, 0.75); i = int(a * (n - 1)); el = math.radians(rng.uniform(62, 78))
            az = rng.uniform(0, 2 * math.pi); d = unit_dir(az, el)
            L = height * rng.uniform(0.6, 1.0)
            Q = spine(P[i] + d * R[i] * 0.4, d, L, max(5, int(L / 0.45)), rng, wander=0.03)
            Rq = R[i] * rng.uniform(0.5, 0.7) * (1 - 0.85 * np.linspace(0, 1, len(Q)) ** 0.9)
            tube(m, Q, Rq, 10, rng, furrow=0.05, end="broken" if rng.random() < 0.5 else "point")
            for _ in range(rng.integers(2, 5)):
                branch(m, Q, Rq, rng, rng.uniform(0.3, 0.9), rng.uniform(0.6, 1.6), float(Rq[0]) * rng.uniform(0.25, 0.4),
                       math.radians(rng.uniform(10, 45)), 5, int(rng.integers(3, 7)), rng.random() < 0.3)
    return m


def lay_down(m, length, r):
    """A fallen tree: the standing mesh turned onto its side - its foot at -length/2 on X, its top at +length/2, the trunk's underside ~20 % of
    its radius in the ground; branches that point down go into the ground (as a fallen crown does)."""
    m.v = [np.array([z - length / 2, y, -x + r * 0.8]) for x, y, z in m.v]
    m.n = [np.array([nz, ny, -nx]) for nx, ny, nz in m.n]
    return m


def log(rng, length):
    """A fallen trunk along +X: broken at both ends, a few stubs, its underside about 20 % of its radius under 0."""
    m = Mesh()
    r = rng.uniform(0.14, 0.28)
    n = max(6, int(length / 0.5)) + 1
    P = spine((-length / 2, 0, 0), (1, 0, 0), length, n, rng, wander=0.02)
    P[:, 2] = r * 0.8                                         # lying: the centre line one radius up, less the sink
    R = r * (1 - rng.uniform(0.1, 0.35) * np.linspace(0, 1, n))
    tube(m, P, R, 12, rng, furrow=0.06, end="broken", start_cap=True)
    for _ in range(rng.integers(2, 6)):
        branch(m, P, R, rng, rng.uniform(0.2, 0.9), rng.uniform(0.12, 0.5), r * rng.uniform(0.15, 0.28), math.radians(rng.uniform(-20, 40)), 6, 0, True)
    return m


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    ap.add_argument("--tall", type=int, default=10); ap.add_argument("--trunk", type=int, default=12)
    ap.add_argument("--stump", type=int, default=8); ap.add_argument("--log", type=int, default=6); ap.add_argument("--fallen", type=int, default=14)
    ap.add_argument("--seed", type=int, default=31)
    a = ap.parse_args()
    os.makedirs(a.out, exist_ok=True)
    spec = {"meshes": []}
    kinds = ("Tall", "Trunk", "Stump", "Log", "Fallen")
    for kind, count, size in (("Tall", a.tall, (9.0, 15.0)), ("Trunk", a.trunk, (1.8, 7.0)), ("Stump", a.stump, (0.6, 1.6)), ("Log", a.log, (3.5, 10.0)),
                              ("Fallen", a.fallen, (4.0, 14.0))):
        for i in range(count):
            rng = np.random.default_rng([a.seed, kinds.index(kind), i])
            s = float(rng.uniform(*size))
            if kind == "Log": m = log(rng, s)
            elif kind == "Fallen":   # every other one a whole crowned snag, the rest snapped trunks (often with their leader)
                k_ = "tall" if i % 2 == 0 else "trunk"
                m = standing(rng, k_, s, fallen=True)
                m = lay_down(m, s, 0.27 if k_ == "tall" else 0.24)
            else: m = standing(rng, kind.lower(), s)
            name = f"SM_HrotBurnt_{kind}_{i + 1:02d}"
            m.write(os.path.join(a.out, name + ".obj"))
            spec["meshes"].append({"name": name, "kind": kind, "file": name + ".obj", "size": round(s, 2), "triangles": m.tris()})
            print(f"{name}: {s:.1f} m, {m.tris()} triangles")
    json.dump(spec, open(os.path.join(a.out, "burnt-trees.json"), "w", encoding="utf-8"), indent=1)
    print(f"{len(spec['meshes'])} meshes -> {a.out}")


if __name__ == "__main__":
    main()
