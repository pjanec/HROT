"""Generates EARTHWORKS_Layout.svg — the earthworks for people as approved (R-4410, VT-1…VT-10): a V trench with its board floor, a foxhole and a
dugout (a foxhole with a thin roof), the climb links, the fighting positions and the cover rules. Run: python3 docs/designs/modern-front/EARTHWORKS_Layout.py"""
import math
D, W, FLOOR = 4.0, 1.0, -1.5                     # the V's depth at its line, one grid cell to each side, the boards' depth
# each earthwork = a SEGMENT (its line); depth = D * max(0, 1 - dist(segment) / W); the deepest wins
TRENCH = ((0.0, 6.0), (12.0, 6.0))
FOXHOLE = ((2.25, 2.0), (3.75, 2.0))
DUGOUT = ((9.25, 2.0), (10.75, 2.0))
ROOF = (8.3, 10.2, 0.6, 3.4)                     # the dugout's thin roof (x0, x1, y0, y1): over most of the hole, its east end left open
def segd(px, py, a, b):
    (ax, ay), (bx, by) = a, b; dx, dy = bx-ax, by-ay; t = max(0, min(1, ((px-ax)*dx + (py-ay)*dy) / (dx*dx + dy*dy)))
    return math.hypot(px - ax - dx*t, py - ay - dy*t)
def depth(x, y): return max(D * max(0.0, 1 - segd(x, y, *s) / W) for s in (TRENCH, FOXHOLE, DUGOUT))
def ground(x, y):                                 # what the 1 m grid draws: the depth sampled at the posts, bilinear between
    i, j = math.floor(x), math.floor(y); fx, fy = x - i, y - j
    p = lambda u, v: -depth(u, v)
    return p(i, j)*(1-fx)*(1-fy) + p(i+1, j)*fx*(1-fy) + p(i, j+1)*(1-fx)*fy + p(i+1, j+1)*fx*fy
S = 42; out = []
def T(x, y, s, anchor="start", size=12, weight="normal", fill="#222"):
    out.append(f'<text x="{x:.1f}" y="{y:.1f}" font-family="Helvetica,Arial,sans-serif" font-size="{size}" font-weight="{weight}" fill="{fill}" text-anchor="{anchor}">{s}</text>')
def rect(x, y, w, h, fill, stroke="none", sw=1, extra=""):
    out.append(f'<rect x="{x:.1f}" y="{y:.1f}" width="{w:.1f}" height="{h:.1f}" fill="{fill}" stroke="{stroke}" stroke-width="{sw}" {extra}/>')
def line(x1, y1, x2, y2, c="#222", w=1, dash=None, extra=""):
    d = f' stroke-dasharray="{dash}"' if dash else ""
    out.append(f'<line x1="{x1:.1f}" y1="{y1:.1f}" x2="{x2:.1f}" y2="{y2:.1f}" stroke="{c}" stroke-width="{w}"{d} {extra}/>')
def poly(pts, fill, stroke="none", sw=1):
    out.append('<polygon points="' + " ".join(f"{x:.1f},{y:.1f}" for x, y in pts) + f'" fill="{fill}" stroke="{stroke}" stroke-width="{sw}"/>')
def man(x, yf, h, c="#2f6f3e"):
    out.append(f'<circle cx="{x:.1f}" cy="{yf - h*S:.1f}" r="{0.13*S:.1f}" fill="{c}"/>')
    poly([(x-0.18*S, yf-(h-0.15)*S), (x+0.18*S, yf-(h-0.15)*S), (x+0.25*S, yf-0.45*S), (x+0.2*S, yf), (x-0.15*S, yf), (x-0.2*S, yf-0.45*S)], c)
def drone(x, y):
    rect(x-12, y-3, 24, 6, "#444"); line(x-18, y-6, x-7, y-6, "#444", 2); line(x+7, y-6, x+18, y-6, "#444", 2)
# ---------------- ① PLAN ----------------
px0, py0 = 40, 92; xmin, xmax, ymin, ymax = -0.6, 13.0, 0.0, 8.4
X = lambda x: px0 + (x - xmin) * S; Y = lambda y: py0 + (ymax - y) * S
T(px0, py0 - 40, "① PLAN — a trench, a foxhole and a dugout (enemy to the north)", weight="bold", size=15)
rect(X(xmin), Y(ymax), (xmax-xmin)*S, (ymax-ymin)*S, "#e8dcc0")
st = 0.1; x = xmin
while x < xmax:
    y = ymin
    while y < ymax:
        d = depth(x + st/2, y + st/2)
        if d > 0.01:
            g = int(222 - 120*d/D); rect(X(x), Y(y+st), st*S+0.6, st*S+0.6, f"rgb({g},{int(g*0.88)},{int(g*0.68)})")
        y += st
    x += st
for k in range(math.ceil(xmin), math.floor(xmax)+1): line(X(k), Y(ymax), X(k), Y(ymin), "#fff", 0.6, extra='opacity="0.6"')
for k in range(math.ceil(ymin), math.floor(ymax)+1): line(X(xmin), Y(k), X(xmax), Y(k), "#fff", 0.6, extra='opacity="0.6"')
# the boards
rect(X(0), Y(6.5), 12*S, 1*S, "#8a5a2b", "#5a3a18", 1, 'opacity="0.9"')
for seg in (FOXHOLE, DUGOUT): rect(X(seg[0][0]), Y(2.5), 1.5*S, 1*S, "#8a5a2b", "#5a3a18", 1, 'opacity="0.9"')
# the dugout's thin roof (branches / a net)
rect(X(ROOF[0]), Y(ROOF[3]), (ROOF[1]-ROOF[0])*S, (ROOF[3]-ROOF[2])*S, "url(#net)", "#3f6b2a", 2)
# the fighting positions: a bay every 2.5 m along the trench, facing each bank; a hole's centre pair
def fp(x, y, north):
    s = 1 if north else -1
    poly([(X(x), Y(y + 0.42*s)), (X(x) - 6, Y(y + 0.12*s)), (X(x) + 6, Y(y + 0.12*s))], "#b0302a")
for k in range(5): fp(1.25 + 2.5*k, 6.0, True); fp(1.25 + 2.5*k, 6.0, False)
for seg in (FOXHOLE, DUGOUT):
    cx = (seg[0][0] + seg[1][0]) / 2; fp(cx, 2.0, True); fp(cx, 2.0, False)
# the climb links over the edges, every 2.5 m
def climb(x, y0, y1):
    line(X(x), Y(y0), X(x), Y(y1), "#1f4fa0", 1.4, "4 3", 'marker-end="url(#b)" marker-start="url(#b2)"')
for k in range(5): climb(2.5 + 2.5*k - 1.25, 6.55, 7.35); climb(2.5 + 2.5*k - 1.25, 5.45, 4.65)
for seg in (FOXHOLE, DUGOUT):
    cx = (seg[0][0] + seg[1][0]) / 2
    climb(cx + 0.9 if seg is DUGOUT else cx, 2.55, 3.35 if seg is not DUGOUT else 3.0)
climb(10.6, 1.45, 0.65); climb(3.0, 1.45, 0.65)
T(X(6.0), Y(6.0) + 4, "V TRENCH · boards 1 m at −1.5 m", "middle", 11, "bold", "#fff")
T(X(3.0), Y(0.35), "FOXHOLE", "middle", 11, "bold")
T(X(9.5), Y(0.35), "DUGOUT (thin roof)", "middle", 11, "bold", "#3f6b2a")
line(X(12.6), Y(7.0), X(12.6), Y(8.2), "#b0302a", 2, extra='marker-end="url(#r)"'); T(X(12.45), Y(7.4), "enemy", "end", 11, fill="#b0302a")
T(px0, Y(ymin) + 16, "darker = deeper (the V) · brown = the boards · green hatch = the thin roof · red ▲ = fighting positions · blue ↕ = climb links (closed unless allowed)", size=11, fill="#555")
# ---------------- sections ----------------
def section(x0, y0, title, prof, xs, zmin=-4.3, zmax=2.6, w=None):
    xa, xb = xs; Xs = lambda u: x0 + (u - xa) * S; Zs = lambda z: y0 + (zmax - z) * S
    T(x0, y0 - 10, title, weight="bold", size=14)
    rect(Xs(xa), Zs(zmax), (xb-xa)*S, (zmax-zmin)*S, "#f4f8fc")
    pts = [(Xs(xa + k/20), Zs(prof(xa + k/20))) for k in range(int((xb-xa)*20)+1)]
    poly(pts + [(Xs(xb), Zs(zmin)), (Xs(xa), Zs(zmin))], "#d2b98a", "#3a2a10", 1.5)
    return Xs, Zs
# ② the trench, across (north to the right)
Xs, Zs = section(40, 520, "② TRENCH, across", lambda v: ground(6.0, v), (3.6, 8.4))
rect(Xs(5.5), Zs(FLOOR), 1.0*S, 0.08*S, "#8a5a2b", "#5a3a18")
man(Xs(5.75), Zs(FLOOR), 1.1); man(Xs(6.25), Zs(FLOOR), 1.7, "#1f6f8a")
ex, ez = 8.4, 0.9                                  # an enemy eye beyond the lip, level with the ground
line(Xs(ex), Zs(ez), Xs(5.2), Zs(-0.1), "#b0302a", 1.4, "6 3")
T(Xs(3.7), Zs(2.3), "red: an enemy's sight over the lip —", size=10.5, fill="#b0302a")
T(Xs(3.7), Zs(2.3) + 13, "crouched (eye 0.4 m below it): hidden", size=10.5, fill="#b0302a"); T(Xs(3.7), Zs(2.3) + 26, "standing (eye 0.2 m above it): fires", size=10.5, fill="#b0302a")
# ③ the foxhole, along
Xs, Zs = section(400, 520, "③ FOXHOLE, along", lambda u: ground(u, 2.0), (0.9, 5.1))
rect(Xs(2.25), Zs(FLOOR), 1.5*S, 0.08*S, "#8a5a2b", "#5a3a18")
man(Xs(3.0), Zs(FLOOR), 1.1)
for xx in (1.4, 4.6):
    line(Xs(3.0 + (0.6 if xx > 3 else -0.6)), Zs(-0.6), Xs(xx), Zs(0.2), "#1f4fa0", 1.4, "4 3", 'marker-end="url(#b)"')
T(Xs(1.0), Zs(2.3), "the same V rule, a 1.5 m line", size=10.5, fill="#555"); T(Xs(1.0), Zs(2.3) + 13, "blue: climb out / jump in —", size=10.5, fill="#1f4fa0"); T(Xs(1.0), Zs(2.3) + 26, "closed unless allowed", size=10.5, fill="#1f4fa0")
# ④ the dugout, along
Xs, Zs = section(720, 520, "④ DUGOUT, along", lambda u: ground(u, 2.0), (7.9, 13.6))
rect(Xs(9.25), Zs(FLOOR), 1.5*S, 0.08*S, "#8a5a2b", "#5a3a18")
rect(Xs(ROOF[0]), Zs(0.12), (ROOF[1]-ROOF[0])*S, 0.12*S, "url(#net)", "#3f6b2a", 1.5)
man(Xs(9.6), Zs(FLOOR), 1.1)
drone(Xs(9.6), Zs(2.3)); line(Xs(9.6), Zs(2.15), Xs(9.6), Zs(0.15), "#b0302a", 1.4, "6 3")
T(Xs(10.0), Zs(2.3) + 6, "a foxhole with a thin roof", size=10.5, fill="#555"); T(Xs(10.0), Zs(2.3) + 22, "the drone's camera: blocked", size=10.5, fill="#b0302a"); T(Xs(10.0), Zs(2.3) + 35, "the roof hides, stops nothing", size=10.5, fill="#b0302a")
# ⑤ the rules
y = 832 + 20; T(40, y - 24, "⑤ THE RULES (R-4410)", weight="bold", size=15)
rows = [("shape", "a V on the 1 m grid: 4 m at its line, 0 one cell to each side (walls ≈ 76°, top ~2 m); foxholes / the dugout = a short V around a 1.5 m line"),
        ("floor", "boards 1 m wide at 1.5 m — made by the feature's own expansion, never stored (in a scenario and, on load, in a base terrain)"),
        ("climb", "links over every edge every 2.5 m, closed unless allowed: an order, an assault, leaving together, an escape — ~2–3 s out, ~1 s in, upright"),
        ("cover", "depth for people = the floor's 1.5 m: cover points and fighting positions stand on the boards, facing a bank; crouched hidden, standing fires"),
        ("roof", "the dugout's roof = branches / a net: sight ~0.1, stops nothing; overhead cover judged from the crouched eye in a hole ⇒ hidden from a drone"),
        ("vehicles", "earthworks stay closed to them (a tank crossing a 2 m trench is a later item)")]
for k, (a, b) in enumerate(rows):
    T(40, y, a, size=12, weight="bold"); T(130, y, b, size=12); y += 22
W_, H_ = 1240, y + 10
svg = f'''<svg xmlns="http://www.w3.org/2000/svg" width="{W_}" height="{H_}" viewBox="0 0 {W_} {H_}">
<defs>
<pattern id="net" width="8" height="8" patternUnits="userSpaceOnUse" patternTransform="rotate(30)"><rect width="8" height="8" fill="#6f9a4a" opacity="0.25"/><line x1="0" y1="0" x2="0" y2="8" stroke="#3f6b2a" stroke-width="1.2" opacity="0.8"/><line x1="0" y1="4" x2="8" y2="4" stroke="#3f6b2a" stroke-width="0.8" opacity="0.6"/></pattern>
<marker id="b" markerWidth="8" markerHeight="8" refX="6" refY="4" orient="auto"><path d="M0,0 L8,4 L0,8 z" fill="#1f4fa0"/></marker>
<marker id="b2" markerWidth="8" markerHeight="8" refX="2" refY="4" orient="auto"><path d="M8,0 L0,4 L8,8 z" fill="#1f4fa0"/></marker>
<marker id="r" markerWidth="10" markerHeight="10" refX="8" refY="5" orient="auto"><path d="M0,0 L10,5 L0,10 z" fill="#b0302a"/></marker>
</defs>
<rect width="{W_}" height="{H_}" fill="#ffffff"/>
<text x="20" y="30" font-family="Helvetica,Arial,sans-serif" font-size="19" font-weight="bold" fill="#222">Earthworks for people — the V trench, the foxhole, the dugout (R-4410)</text>
{chr(10).join(out)}
</svg>'''
open(__file__.replace('.py', '.svg'), 'w').write(svg)
