"""Generates V_TRENCH_Geometry.svg — the V trench (user 2026-12-18): a V carved on the 1 m height grid, a 1 m board floor (a walkable
deck) at 1.5 m, climb links over the edges. Run: python3 docs/designs/modern-front/V_TRENCH_Geometry.py (prints the clearance check)."""
import math
D, W, FLOOR, DECK = 4.0, 1.0, -1.5, 1.0          # V depth at the centre, half top on the grid (one post), the board floor's depth and width
def post(i, j, a, off):                           # the carve, sampled at a grid post: depth = D * max(0, 1 - n / W)
    n = abs(-i * math.sin(a) + (j - off) * math.cos(a)); return -D * max(0.0, 1 - n / W)   # the centreline passes (0, off)
def surf(x, y, a, off):                           # the ground between posts (bilinear — close to the terrain's triangles)
    i, j = math.floor(x), math.floor(y); fx, fy = x - i, y - j
    p = lambda u, v: post(u, v, a, off)
    return p(i, j)*(1-fx)*(1-fy) + p(i+1, j)*fx*(1-fy) + p(i, j+1)*(1-fx)*fy + p(i+1, j+1)*fx*fy
def check():
    worst = -9
    for deg in range(0, 46, 5):
        a = math.radians(deg)
        for k in range(10):
            off = k / 10
            for s in range(200):
                t = s * 0.05; cx, cy = t*math.cos(a), off + t*math.sin(a)
                for lat in (-0.3, 0.0, 0.3):
                    worst = max(worst, surf(cx - lat*math.sin(a), cy + lat*math.cos(a), a, off) - FLOOR)
    return worst
S = 60; out = []
def T(x, y, s, anchor="start", size=12, weight="normal", fill="#222"):
    out.append(f'<text x="{x:.1f}" y="{y:.1f}" font-family="Helvetica,Arial,sans-serif" font-size="{size}" font-weight="{weight}" fill="{fill}" text-anchor="{anchor}">{s}</text>')
def poly(pts, fill, stroke="none", sw=1):
    out.append('<polygon points="' + " ".join(f"{x:.1f},{y:.1f}" for x, y in pts) + f'" fill="{fill}" stroke="{stroke}" stroke-width="{sw}"/>')
def line(x1, y1, x2, y2, c="#222", w=1, dash=None, extra=""):
    d = f' stroke-dasharray="{dash}"' if dash else ""
    out.append(f'<line x1="{x1:.1f}" y1="{y1:.1f}" x2="{x2:.1f}" y2="{y2:.1f}" stroke="{c}" stroke-width="{w}"{d} {extra}/>')
def man(x, yf, h=1.7, c="#2f6f3e"):
    out.append(f'<circle cx="{x:.1f}" cy="{yf - h*S:.1f}" r="{0.13*S:.1f}" fill="{c}"/>')
    poly([(x-0.18*S, yf-(h-0.15)*S), (x+0.18*S, yf-(h-0.15)*S), (x+0.25*S, yf-0.45*S), (x+0.2*S, yf), (x-0.15*S, yf), (x-0.2*S, yf-0.45*S)], c)
def section(x0, y0, title, a_deg, off, note):
    a = math.radians(a_deg); xmin, xmax, zmin, zmax = -2.2, 2.2, -4.3, 2.1
    X = lambda v: x0 + (v - xmin) * S; Z = lambda z: y0 + (zmax - z) * S
    T(x0, y0 - 10, title, weight="bold", size=14)
    out.append(f'<rect x="{X(xmin):.1f}" y="{Z(zmax):.1f}" width="{(xmax-xmin)*S:.1f}" height="{(zmax-zmin)*S:.1f}" fill="#f4f8fc"/>')
    # the cross-section perpendicular to the trench through a station on the centreline
    cx, cy = 0.0, off
    pts = [(X(v/20), Z(surf(cx - (v/20)*math.sin(a), cy + (v/20)*math.cos(a), a, off))) for v in range(int(xmin*20), int(xmax*20)+1)]
    poly(pts + [(X(xmax), Z(zmin)), (X(xmin), Z(zmin))], "#d2b98a", "#3a2a10", 1.6)
    out.append(f'<rect x="{X(-DECK/2):.1f}" y="{Z(FLOOR):.1f}" width="{DECK*S:.1f}" height="{0.08*S:.1f}" fill="#8a5a2b" stroke="#5a3a18"/>')
    man(X(0), Z(FLOOR))
    for sgn in (-1, 1):   # the climb links: from the board edge to the ground beside the trench
        line(X(sgn*0.5), Z(FLOOR+0.9), X(sgn*1.6), Z(0.15), "#1f4fa0", 1.6, "5 3", 'marker-end="url(#b)"')
    T(X(xmin)+2, Z(zmin)+16, note, size=10.5, fill="#555")
H = 860; W_ = 1220
section(40, 90, "① along the grid, centre ON a post", 0, 0.0, "the true V: 4 m at the centre, top 2 m")
section(330, 90, "② along the grid, centre BETWEEN posts", 0, 0.5, "the posts either side at 2 m: the grid gives a flat bottom")
section(620, 90, "③ at 30° to the grid", 30, 0.3, "the grid's own mix — the boards always clear")
section(910, 90, "④ at 45° to the grid", 45, 0.0, "top up to ~2.8 m on the diagonal")
w = check()
rows = [("part", "terrain", "numbers"),
        ("the V", "ground shape, a new V mode", "depth 4.0 m at the centreline, 0 at 1 m to each side (one grid cell) — walls ≈ 76°"),
        ("the floor", "a walkable deck (like a bridge's), along the centreline", "1.0 m wide, at 1.5 m below the natural ground — the soldier stands, walks and fires from it"),
        ("climb links", "off-mesh links (as the animals' jump links), every 2–3 m both sides", "a 'climb' flag OFF by default: inside he stays in the trench; ON when ordered / assaulting / escaping"),
        ("the check", "1 m grid, 0°…45°, every offset", f"the ground within ±0.3 m of the centre stays at least {-w:.2f} m below the boards (a 3.0 m V: buried in 5.7 % of places)")]
y = 570; T(40, y - 22, "⑤ THE V TRENCH — what HROT builds", weight="bold", size=15)
cw = [110, 360, 700]
for k, r in enumerate(rows):
    x = 40
    if k == 0: out.append(f'<rect x="36" y="{y-14}" width="{sum(cw)+8}" height="20" fill="#e9eef5"/>')
    for j, c in enumerate(r): T(x, y, c, size=12, weight="bold" if k == 0 or j == 0 else "normal"); x += cw[j]
    y += 24
T(40, y + 14, "brown = the ground as the 1 m grid draws it (one section each) · brown bar = the board floor · blue dashes = climb links (closed unless allowed)", size=11, fill="#555")
T(40, y + 30, "Foxholes follow the same rule: a pit, deepest at its centre, with a board square at its floor; the dugout = such a foxhole with a thin roof (branches / a net) over part of it.", size=11, fill="#555")
svg = f'''<svg xmlns="http://www.w3.org/2000/svg" width="{W_}" height="{H}" viewBox="0 0 {W_} {H}">
<defs><marker id="b" markerWidth="10" markerHeight="10" refX="8" refY="5" orient="auto"><path d="M0,0 L10,5 L0,10 z" fill="#1f4fa0"/></marker></defs>
<rect width="{W_}" height="{H}" fill="#ffffff"/>
<text x="20" y="30" font-family="Helvetica,Arial,sans-serif" font-size="19" font-weight="bold" fill="#222">The V trench — a V carved on the 1 m grid, a 1 m board floor, climb links over the edges</text>
{chr(10).join(out)}
</svg>'''
open(__file__.replace('.py', '.svg'), 'w').write(svg)
print(f"worst ground above the boards within +-0.3 m: {w:+.2f} m")
