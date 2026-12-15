# Generates docs/UX/defend-sector-visual.svg — walk 6 S-1 (CE-4979): draw a Defend order's sector on the map, house style (R-4143).
# Regenerate: python3 scripts/gen-defend-sector-mockup.py docs/UX/defend-sector-visual.svg
# Scope: ① the Sector row's "Pick sector on map" button on the Defend form, ② the map while picking (left edge, then right edge, then the
# outer range for a platoon), with the live arc and the banner. Everything else (the other form rows, the map, the units) is CONTEXT,
# drawn as the measured frame shows it, unchanged (R-4151).
import math
import sys
from mockup_kit import Svg, C, FA

W, H = 1340, 800
s = Svg(W, H, "Defend — draw the sector on the map (walk 6 S-1, CE-4979; house style)",
        "Scope: the Sector row's button and the three-click pick with its live arc. Other rows, the map and the units are context, unchanged. Grey annotations are not drawn by the app.")

ARC = "#F2C033"   # the sector arc: the Sectors layer's amber (CommandPictureGizmo.DrawArc)


def ground(x, y, w, h):
    s.rect(x, y, w, h, "#B9B49F")   # the 2-D map's ground (measured frame)
    for (hx, hy, hw, hh) in [(40, 40, 70, 50), (150, 150, 60, 44), (270, 60, 80, 56), (300, 210, 46, 40)]:
        s.rect(x + hx, y + hy, hw, hh, "#A03A3A", op=0.85)   # buildings
    s.rect(x, y + h * 0.55, w, 14, "#E8E2C8")                   # a street


def platoon(cx, cy):
    s.rect(cx - 15, cy - 10, 30, 20, "#E88080", stroke="#202020", sw=1.2)   # the platoon's symbol (context)
    s.text(cx, cy + 4, "•••", "#202020", 10, "middle", "bold")


def ray(ox, oy, bearing, length, col, sw=2.2, dash=None):
    r = math.radians(bearing)
    ex, ey = ox + math.sin(r) * length, oy - math.cos(r) * length
    s.line(ox, oy, ex, ey, col, sw, dash)
    return ex, ey


def arc_fill(ox, oy, left, right, radius, col, op=0.18):
    sweep = (right - left) % 360
    pts = [f"{ox},{oy}"]
    for i in range(0, 25):
        b = math.radians(left + sweep * i / 24)
        pts.append(f"{ox + math.sin(b) * radius:.1f},{oy - math.cos(b) * radius:.1f}")
    s.raw(f"<polygon points='{' '.join(pts)}' fill='{col}' fill-opacity='{op}' stroke='none'/>")


def arc_edge(ox, oy, left, right, radius, col, sw=2.2, dash=None):
    sweep = (right - left) % 360
    d = ""
    for i in range(0, 25):
        b = math.radians(left + sweep * i / 24)
        d += ("M" if i == 0 else "L") + f"{ox + math.sin(b) * radius:.1f} {oy - math.cos(b) * radius:.1f} "
    dd = f" stroke-dasharray='{dash}'" if dash else ""
    s.raw(f"<path d='{d}' fill='none' stroke='{col}' stroke-width='{sw}'{dd}/>")


def cursor(x, y):
    for dx, dy in [(-9, 0), (9, 0), (0, -9), (0, 9)]:
        s.line(x + dx * 0.35, y + dy * 0.35, x + dx, y + dy, "#66BFFF", 1.5)


def banner(x, y, w, text):
    s.rect(x + 8, y + 28, w - 16, 22, "#1E2A3A", stroke=C.SEP, rx=3)
    s.text(x + 16, y + 43, text, C.TXT, 12)
    s.text(x + w - 16, y + 43, "Esc", C.DIS, 11, "end")


# ── ① the Defend form (Orders tab): the new Sector row ───────────────────────────────────────────────────────────
X, Y, WW = 20, 64, 470
s.window(X, Y, WW, 470, "Details — Red Platoon")
TABS = [("Unit", None, None), ("Brain", None, None), ("Orders", None, None), ("Components", FA.CODE, C.GREY)]
s.tabs(X + 8, Y + 26, WW - 16, TABS, 2)
y = Y + 56
s.rect(X + 8, y, WW - 16, 20, "#294A7A"); s.chevron(X + 24, y + 6, True)
s.raw(f"<circle cx='{X + 46}' cy='{y + 10}' r='6' fill='{C.BLUE}'/>"); s.text(X + 58, y + 14, "Platoon defend, then when done")
LX, CX = X + 28, X + 200
rows = [("Position", "635.40   70.00   0.00"), ("Search radius", "40"), ("Speed", "default")]
y += 30
for lab, val in rows:
    s.text(LX, y + 14, lab); s.field(CX, y, 230, val, hint=(val == "default")); y += 26
for lab, val in [("Left", "300.0°"), ("Right", "30.0°")]:
    s.text(LX, y + 14, lab); s.field(CX, y, 190, val)
    s.raw(f"<circle cx='{CX + 216}' cy='{y + 12}' r='15' fill='none' stroke='{C.DIS}'/>"); s.text(CX + 213, y + 2, "N", C.DIS, 9)
    b = math.radians(float(val[:-1])); s.line(CX + 216, y + 12, CX + 216 + math.sin(b) * 12, y + 12 - math.cos(b) * 12, ARC, 2)
    y += 36
for lab, val in [("Min range", "default"), ("Max range", "180")]:
    s.text(LX, y + 14, lab); s.field(CX, y, 230, val, hint=(val == "default")); y += 26
# ⭐ the new row
s.rect(X + 10, y - 3, WW - 20, 28, "#1E3A2A", rx=3, op=0.6)
s.text(LX, y + 14, "Sector", C.TXT)
s.button(CX, y + 1, 160, "Pick sector on map", FA.CROSSHAIRS, C.TEAL)
s.text(CX + 166, y + 15, "300°→30° · 180 m", C.SUB, 11)
y += 34
for lab in ["Fall back to", "Threat", "Squads"]:
    s.text(LX, y + 14, lab, C.DIS); s.field(CX, y, 230, "…", dis=True); y += 26
s.note(X, Y + 486, ["① NEW: the Sector row under the bearings — one button; its read-out says the sector",
                    "   as it stands (left → right, the outer range). Left / Right / Min / Max range stay",
                    "   typed fields with their dials, unchanged. Shown for a platoon / company Defend",
                    "   (the orders whose play READS the sector)."], C.SUB)

# ── ② the map while picking ──────────────────────────────────────────────────────────────────────────────────────
MW, MH = 390, 300
for i, (title, step) in enumerate([("② click 1 — the LEFT edge", 1), ("③ click 2 — the RIGHT edge", 2), ("④ click 3 — the outer range (platoon)", 3)]):
    mx, my = 520 + (i % 2) * (MW + 20), 64 + (i // 2) * (MH + 90)
    s.window(mx, my, MW, MH, "Map")
    ground(mx + 1, my + 21, MW - 2, MH - 22)
    ox, oy = mx + MW / 2 - 10, my + MH - 70   # the order's Position = the arc's apex
    platoon(ox, oy + 26)
    s.raw(f"<circle cx='{ox}' cy='{oy}' r='4.5' fill='{ARC}' stroke='#202020'/>")
    s.text(ox + 8, oy + 14, "Position", "#202020", 10.5)
    if step == 1:
        cx_, cy_ = ray(ox, oy, 300, 170, ARC, 1.6, "5 4")
        cursor(cx_, cy_)
        s.text(cx_ - 4, cy_ - 10, "300°", "#202020", 11.5, "end", "bold")
        banner(mx, my, MW, "Sector: click its LEFT edge")
    elif step == 2:
        ray(ox, oy, 300, 175, ARC)
        arc_fill(ox, oy, 300, 30, 175, ARC)
        arc_edge(ox, oy, 300, 30, 175, ARC, 1.6, "5 4")
        cx_, cy_ = ray(ox, oy, 30, 175, ARC, 1.6, "5 4")
        cursor(cx_, cy_)
        s.text(cx_ + 6, cy_ + 4, "30°", "#202020", 11.5, "start", "bold")
        s.text(ox - 4, oy - 70, "90° wide", "#202020", 11, "middle")
        banner(mx, my, MW, "Sector: click its RIGHT edge")
    else:
        ray(ox, oy, 300, 130, ARC); ray(ox, oy, 30, 130, ARC)
        arc_fill(ox, oy, 300, 30, 130, ARC, 0.24)
        arc_edge(ox, oy, 300, 30, 130, ARC)
        b = math.radians(350); cx_, cy_ = ox + math.sin(b) * 130, oy - math.cos(b) * 130
        cursor(cx_, cy_)
        s.text(cx_ + 8, cy_ - 8, "180 m", "#202020", 11.5, "start", "bold")
        banner(mx, my, MW, "Sector: click its outer range · Enter = no limit")

s.note(930, 454, ["THE GESTURE — from the Sector row's button:",
                  "  click 1 = the left edge, click 2 = the right edge,",
                  "  each a bearing from the order's Position,",
                  "  clockwise from north (the dials' convention);",
                  "  a platoon / company: click 3 = the outer range",
                  "  (Max range; Enter keeps it unlimited).",
                  "  The arc is drawn live from click 1 on — the SAME",
                  "  arc the Sectors layer draws for a man's sector.",
                  "  Esc / right-click = cancel, the fields unchanged.",
                  "  The fields are written together: ONE undo step,",
                  "  saved with the plan (they are the order's own).",
                  "",
                  "No Position yet ⇒ the button is disabled with the",
                  "reason \"pick the Position first\"."], C.SUB)

out = sys.argv[1] if len(sys.argv) > 1 else "docs/UX/defend-sector-visual.svg"
s.save(out)
