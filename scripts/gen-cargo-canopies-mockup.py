# Generates docs/designs/airborne/cargo-canopies.svg — CE-13166 (H7), a vehicle under three round cargo canopies (DESIGN_Airborne_Insertion §11.10), house style (R-4143).
# Regenerate: python3 scripts/gen-cargo-canopies-mockup.py [out.svg]
# SCOPE (R-4151): ONLY what DescentDraw draws for a CargoDrop — the three canopies, their lines, the slings and the platform under the vehicle. CONTEXT, unchanged: the vehicle's own
# 3-D model (a HMMWV, 4.6 x 2.2 x 1.8 m), the man under today's personnel canopy (shown for scale) and the 3-D map's ground and sky.
import math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mockup_kit import Svg, C

CANOPY, CANOPY_DARK, LINE, VEHICLE, PLATFORM = "#5C6440", "#4A5134", "#B0AEA0", "#8C8564", "#6B5A3E"   # DescentDraw's RoundCanopy (92,100,64) and Line (176,174,160)
R, DOME, BAND, LINES_Z, CONF_Z, SPLAY = 10.0, 4.8, 0.8, 20.0, 5.0, 11.6          # m: canopy radius, dome height, skirt band, skirt height above the deck, confluence height, canopy centre offset
DECK_L, DECK_W, DECK_T = 5.6, 2.8, 0.35                                            # platform with its honeycomb
PPM = 12.5                                                                         # px per metre (true scale in both views)

s = Svg(1240, 640, "Heavy drop (CE-13166) - scope: the three cargo canopies, lines, slings and platform DescentDraw adds. The vehicle model and the scale figure are unchanged context.")

def canopy(cx, base, r, h, band, fill):
    rp, hp, bp = r * PPM, h * PPM, band * PPM
    s.raw(f"<path d='M{cx - rp:.1f} {base:.1f} L{cx:.1f} {base - hp:.1f} L{cx + rp:.1f} {base:.1f} Z' fill='{fill}'/>")   # the cone (PartShape.Cone)
    s.rect(cx - rp, base, 2 * rp, bp, CANOPY_DARK)                                                                        # the skirt band (PartShape.Cylinder)

# a: side view
s.text(20, 76, "a  side view (true scale)", C.SUB, 12)
s.rect(20, 86, 760, 520, "#1E2A38"); s.rect(20, 560, 760, 46, "#33452C")
ox, gz = 400, 552                                                                  # platform centre x, its deck's underside (screen y)
deck = gz - DECK_T * PPM
conf = (ox, deck - CONF_Z * PPM)
skirt = deck - LINES_Z * PPM
centres = [(ox - SPLAY * PPM * 0.87, skirt + 4, CANOPY), (ox + SPLAY * PPM * 0.87, skirt + 4, CANOPY), (ox, skirt - 14, "#545C3A")]   # third behind
for cx, base, fill in [centres[2]] + centres[:2]:
    for k in (-1, -0.7, -0.35, 0, 0.35, 0.7, 1):                                   # the lines to the confluence
        s.line(conf[0], conf[1], cx + k * R * PPM, base + BAND * PPM, LINE, 1)
    canopy(cx, base, R, DOME, BAND, fill)
for k in (-1, 1):                                                                  # four slings to the platform's corners (two seen)
    s.line(conf[0], conf[1], ox + k * DECK_L / 2 * PPM, deck, LINE, 1.6)
s.rect(ox - DECK_L / 2 * PPM, deck, DECK_L * PPM, DECK_T * PPM, PLATFORM)
vw, vh = 4.6 * PPM, 1.8 * PPM
s.rect(ox - vw / 2, deck - vh * 0.72, vw, vh * 0.5, VEHICLE, rx=2); s.rect(ox - vw * 0.22, deck - vh, vw * 0.5, vh * 0.34, VEHICLE, rx=2)
for x in (-0.33, 0.33):
    s.raw(f"<circle cx='{ox + x * vw:.1f}' cy='{deck - 0.45 * PPM:.1f}' r='{0.45 * PPM:.1f}' fill='#26262A'/>")
# the man under today's 10 m canopy, for scale (unchanged)
mx = 710; feet = 552
canopy(mx, feet - (1.43 + 6.5) * PPM, 5.0, 2.4, 0.4, CANOPY)
for k in (-1, 0, 1): s.line(mx, feet - 2.0 * PPM, mx + k * 5 * PPM, feet - (1.43 + 6.5) * PPM + 5, LINE, 0.8)
s.rect(mx - 3, feet - 1.8 * PPM, 6, 1.8 * PPM, "#7A7A62")
s.text(mx - 40, 580, "today, for scale", C.NOTE, 11)
# dimensions
def dim(x, y0, y1, label):
    s.line(x, y0, x, y1, C.NOTE, 1); s.line(x - 4, y0, x + 4, y0, C.NOTE, 1); s.line(x - 4, y1, x + 4, y1, C.NOTE, 1); s.text(x + 8, (y0 + y1) / 2 + 4, label, C.SUB, 11.5)
dim(40, skirt + 4, deck, "skirt 20 m above the deck")
dim(62, conf[1], deck, "slings meet 5 m up")
s.line(centres[0][0] - R * PPM, 104, centres[0][0] + R * PPM, 104, C.NOTE, 1); s.text(centres[0][0], 100, "20 m", C.SUB, 11.5, "middle")

# b: plan view
s.text(810, 76, "b  plan view (from above, 60 % of a's scale)", C.SUB, 12)
s.rect(800, 86, 420, 520, "#33452C")
px, py, Q = 1010, 372, PPM * 0.6
pts = [(0, -SPLAY), (-SPLAY * 0.87, SPLAY * 0.5), (SPLAY * 0.87, SPLAY * 0.5)]
for x, y in pts:
    s.raw(f"<circle cx='{px + x * Q:.1f}' cy='{py + y * Q:.1f}' r='{R * Q * 0.93:.1f}' fill='{CANOPY}' fill-opacity='0.82' stroke='{CANOPY_DARK}' stroke-width='3'/>")
    s.line(px, py, px + x * Q, py + y * Q, LINE, 1, dash="4 3")
s.rect(px - DECK_L / 2 * Q, py - DECK_W / 2 * Q, DECK_L * Q, DECK_W * Q, PLATFORM, stroke="#FFFFFF", sw=1, dash="3 2")
s.rect(px - 4.6 / 2 * Q, py - 2.2 / 2 * Q, 4.6 * Q, 2.2 * Q, VEHICLE)
s.text(810, 590, "three canopies at 120°, centres 11.6 m out, one ahead", C.SUB, 11.5)
s.text(20, 628, "PartShape Cone + Cylinder + Stick, as DescentDraw.Canopy draws the round canopy; its colours. Opening grows them from streamers; on landing they collapse behind the platform.", C.NOTE, 11.5)
s.save(sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "docs", "designs", "airborne", "cargo-canopies.svg"))
