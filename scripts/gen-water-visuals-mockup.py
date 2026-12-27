#!/usr/bin/env python3
"""Mockup for docs/designs/weapons/DESIGN_Flame_Weapons.md §9.7 (ui's water look, NOTE_Backend_To_Ui_Water_Stream_And_Fire_Crew): a firefighter's hose into
a burning window, a fire engine's monitor arc, a doused fire fading, the same from above, and the two new types' looks. Every stream, splash and steam is drawn
FROM THE SIMULATION'S STATE (FlameJets.TryGetStream + the sim's own StreamArc), the same on every node. Built on scripts/mockup_kit.py (R-4143).

    python3 scripts/gen-water-visuals-mockup.py      # -> docs/UX/water-visuals.svg
"""
import math, os, random, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mockup_kit import Svg, C

SKY = "#2A3442"; GROUND = "#3B5131"; WALL = "#C9B48A"; WALL_EDGE = "#7A6646"; DARK = "#1A1A20"; RED = "#B22222"; SMOKE = "#5A5652"
FIRE = ("#FFC846", "#F05A14", "#50241A")
WATER = "#E6F2FF"; WATER_DEEP = "#9CC4EC"; STEAM = "#ECEEF0"
s = Svg(1400, 960, "Water on the 3-D map — hose · monitor arc · splash · steam · a doused fire  (CE-3901 look)",
        "Annotations in grey are not drawn by the app. Every stream, splash and steam is read from the simulation's state (§9.7): a replay and a second node draw the same.")


def panel(x, y, w, h, title):
    s.rect(x, y, w, h, SKY, stroke=C.BORDER)
    s.rect(x, y + h * 0.66, w, h * 0.34, GROUND)
    s.text(x + 10, y + 20, title, C.TXT, 13, weight="bold")


def tongues(cx, cy, size, n, seed, intensity=1.0):
    rnd = random.Random(seed)
    for i in range(n):
        t = rnd.random()
        jx = (rnd.random() - 0.5) * size * 0.9 * (1 - 0.6 * t); h = t * size * 1.3
        r = size * 0.22 * (1 - 0.5 * t)
        col = FIRE[0] if t < 0.3 else FIRE[1] if t < 0.7 else FIRE[2]
        s.raw(f"<circle cx='{cx + jx:.1f}' cy='{cy - h:.1f}' r='{max(r, 1.5):.1f}' fill='{col}' fill-opacity='{0.85 * (1 - t) ** 0.6 * intensity:.2f}'/>")


def puffs(cx, cy, size, n, seed, col, op=0.5, rise=3.0):
    rnd = random.Random(seed)
    for i in range(n):
        t = (i + rnd.random()) / n
        s.raw(f"<circle cx='{cx + (rnd.random() - 0.5) * size * 0.8:.1f}' cy='{cy - t * size * rise:.1f}' r='{size * (0.3 + 0.55 * t):.1f}' "
              f"fill='{col}' fill-opacity='{op * (1 - t):.2f}'/>")


def stream(x0, y0, x1, y1, lift, width, drops, seed):
    """The sim's own arc (StreamArc) up to where it comes down: a translucent core tube and flowing droplets that grow along it."""
    def at(t):
        return x0 + (x1 - x0) * t, y0 + (y1 - y0) * t - lift * 4 * t * (1 - t)
    pts = " ".join(f"{at(i / 12)[0]:.1f},{at(i / 12)[1]:.1f}" for i in range(13))
    s.raw(f"<polyline points='{pts}' fill='none' stroke='{WATER_DEEP}' stroke-width='{width}' stroke-opacity='0.45' stroke-linecap='round'/>")
    s.raw(f"<polyline points='{pts}' fill='none' stroke='{WATER}' stroke-width='{width * 0.45:.1f}' stroke-opacity='0.65' stroke-linecap='round'/>")
    rnd = random.Random(seed)
    for i in range(drops):
        t = rnd.random()
        px, py = at(t)
        sp = 1 + t * width * 1.3
        s.raw(f"<circle cx='{px + (rnd.random() - 0.5) * sp:.1f}' cy='{py + (rnd.random() - 0.5) * sp:.1f}' r='{1.2 + t * width * 0.22:.1f}' fill='{WATER}' fill-opacity='{0.8 - 0.3 * t:.2f}'/>")


def splash(cx, cy, rx, seed, spray=True):
    s.raw(f"<ellipse cx='{cx}' cy='{cy}' rx='{rx}' ry='{rx * 0.34:.1f}' fill='{WATER_DEEP}' fill-opacity='0.45'/>")
    s.raw(f"<ellipse cx='{cx}' cy='{cy}' rx='{rx}' ry='{rx * 0.34:.1f}' fill='none' stroke='{WATER}' stroke-opacity='0.6'/>")
    if spray:
        rnd = random.Random(seed)
        for i in range(40):
            a = rnd.uniform(0, 2 * math.pi); r = rnd.random() * rx
            s.raw(f"<circle cx='{cx + math.cos(a) * r:.1f}' cy='{cy + math.sin(a) * r * 0.34 - rnd.random() ** 2 * rx * 0.7:.1f}' r='{rnd.uniform(1.2, 3):.1f}' fill='{WATER}' fill-opacity='0.75'/>")


def man(x, y, coat, vest, helmet, legs="#23262E"):
    s.rect(x - 8, y - 26, 6, 26, legs); s.rect(x + 2, y - 26, 6, 26, legs)
    s.rect(x - 10, y - 58, 20, 32, coat)
    s.rect(x - 10, y - 50, 20, 9, vest)
    s.raw(f"<circle cx='{x}' cy='{y - 67}' r='8' fill='#C8A882'/>")
    s.raw(f"<path d='M {x - 10} {y - 69} a 10 9 0 0 1 20 0 z' fill='{helmet}'/>")
    s.rect(x + 8, y - 72, 7, 3, helmet)


def engine(x, y, scale=1.0):
    w = 280 * scale; h = 74 * scale
    s.rect(x, y - h, w * 0.68, h, RED, rx=3)                                                  # the pump body
    s.rect(x + w * 0.70, y - h * 1.02, w * 0.30, h * 1.02, RED, rx=6)                         # the cab
    s.rect(x + w * 0.83, y - h * 0.94, w * 0.14, h * 0.42, "#41566A")                          # its glass
    for k in range(3): s.rect(x + 8 + k * w * 0.21, y - h * 0.82, w * 0.19, h * 0.6, "#9AA0A6", rx=2)   # silver shutters
    s.rect(x + 6, y - h - 7 * scale, w * 0.62, 5 * scale, "#C8CCD0")                           # the roof ladder
    for k in range(12): s.rect(x + 12 + k * w * 0.05, y - h - 10 * scale, 2 * scale, 10 * scale, "#C8CCD0")
    s.rect(x + w * 0.76, y - h * 1.02 - 8 * scale, w * 0.18, 7 * scale, "#6E7782")             # light bar (metal)
    for wx in (x + w * 0.20, x + w * 0.84):
        s.raw(f"<circle cx='{wx}' cy='{y}' r='{16 * scale}' fill='#1E1E1E'/>")
    mx, my = x + w * 0.62, y - h - 12 * scale                                                  # the roof monitor (turret 0)
    s.rect(mx - 6, my - 6, 12, 10, "#44484C"); s.raw(f"<rect x='{mx}' y='{my - 7}' width='{26 * scale}' height='6' fill='#2A2A2A' transform='rotate(-22 {mx} {my})'/>")
    return mx + 24 * scale, my - 12 * scale


# ── A: a firefighter's hose into a burning window ────────────────────────────────────────────────────────────
ax, ay, aw, ah = 20, 70, 680, 420
panel(ax, ay, aw, ah, "A · a firefighter's hose into a burning room — FlameJets.TryGetStream (water) + StreamArc")
s.rect(ax + 420, ay + 140, 220, 190, WALL, stroke=WALL_EDGE, sw=2)
s.rect(ax + 480, ay + 190, 66, 76, DARK)
tongues(ax + 514, ay + 262, 46, 24, 3)
puffs(ax + 514, ay + 206, 17, 9, 4, SMOKE, 0.45, 4)
fx, fy = ax + 70, ay + 330
man(fx, fy, "#23262E", "#D9E021", "#F2C200")
s.raw(f"<path d='M {fx + 8} {fy - 36} q -30 30 -52 34' fill='none' stroke='#2B2B2B' stroke-width='5'/>")   # hose on the ground
s.rect(fx + 8, fy - 41, 26, 8, "#8A8F96")                                                           # the nozzle
stream(fx + 8, fy - 66, ax + 500, ay + 244, 40, 6, 90, 11)   # as built: a man's stream leaves at his EYE (FlameJets.Origin; 1117 places no muzzle)
splash(ax + 498, ay + 252, 34, 12)
puffs(ax + 516, ay + 228, 13, 9, 13, STEAM, 0.6, 5)
s.callout(fx + 8, fy - 66, ax + 30, ay + 45, ["the stream: from FlameJets.Origin along StreamArc.Launch/Point,",
                                               "stopped where WaterJetSystem's trace says (the sim's own arc",
                                               "and wall test, never a second one)"])
s.callout(ax + 498, ay + 254, ax + 60, ay + 378, ["splash: a translucent disc of jet.SplashRadiusM with spray where it lands"])
s.callout(ax + 520, ay + 180, ax + 420, ay + 80, ["steam: white puffs over each burning", "spot the water reaches", "(FireDousing.Reaches)"])

# ── B: a fire engine's monitor ──────────────────────────────────────────────────────────────────────
bx, by, bw, bh = 720, 70, 660, 420
panel(bx, by, bw, bh, "B · a fire engine's roof monitor, 40 m — the same rule, a longer arc")
mx, my = engine(bx + 24, by + 320, 0.85)
s.rect(bx + 470, by + 170, 160, 160, WALL, stroke=WALL_EDGE, sw=2)
tongues(bx + 540, by + 186, 40, 20, 21)
tongues(bx + 540, by + 300, 30, 16, 22)
puffs(bx + 545, by + 150, 16, 9, 23, SMOKE, 0.45, 4)
stream(mx, my, bx + 540, by + 190, 115, 9, 140, 31)
splash(bx + 540, by + 190, 46, 32)
puffs(bx + 520, by + 175, 13, 8, 33, STEAM, 0.55, 5)
s.callout(mx, my, bx + 40, by + 55, ["the muzzle of the roof monitor (turret 0, pivot 3.4 m):", "FlameJets.Origin — the point the sim's round leaves from"])
s.callout(bx + 380, by + 110, bx + 40, by + 390, ["a white core tube along 12 sim arc points + flowing droplets (stateless: age + seed)"])

# ── C: dousing fades the fire ──────────────────────────────────────────────────────────────────────
cx0, cy0, cw, ch = 20, 510, 500, 430
panel(cx0, cy0, cw, ch, "C · a doused spot fades — FireSpot.Intensity (existing Fire / Smoke)")
for k, (inten, label) in enumerate(((1.0, "intensity 1.0"), (0.5, "0.5"), (0.15, "0.15"), (0.0, "out"))):
    x = cx0 + 70 + k * 120
    if inten > 0:
        puffs(x, cy0 + 270, 14, 8, 40 + k, SMOKE, 0.7 * inten, 5)
        tongues(x, cy0 + 300, 44, 24, 50 + k, inten)
    else:
        s.raw(f"<ellipse cx='{x}' cy='{cy0 + 308}' rx='34' ry='9' fill='#15120F' fill-opacity='0.8'/>")
    s.text(x, cy0 + 350, label, C.TXT, 12, anchor="middle")
s.note(cx0 + 16, cy0 + 385, ["The flames' and the smoke's alpha follow the intensity (measured: already so);", "a spot below 0.05 goes out and leaves its scorch."], C.SUB, 11.5)

# ── D: from above ─────────────────────────────────────────────────────────────────────────────────
dx, dy, dw, dh = 540, 510, 420, 430
s.rect(dx, dy, dw, dh, "#2F3B2A", stroke=C.BORDER)
s.text(dx + 10, dy + 20, "D · the 2-D map (from above)", C.TXT, 13, weight="bold")
s.rect(dx + 250, dy + 150, 120, 130, WALL, stroke=WALL_EDGE, sw=2)
tongues(dx + 310, dy + 230, 46, 18, 61)
s.rect(dx + 40, dy + 270, 110, 46, RED, rx=4)
s.raw(f"<line x1='{dx + 110}' y1='{dy + 293}' x2='{dx + 272}' y2='{dy + 215}' stroke='{WATER_DEEP}' stroke-width='9' stroke-opacity='0.55' stroke-linecap='round'/>")
s.raw(f"<line x1='{dx + 110}' y1='{dy + 293}' x2='{dx + 272}' y2='{dy + 215}' stroke='{WATER}' stroke-width='3' stroke-opacity='0.8'/>")
s.raw(f"<circle cx='{dx + 272}' cy='{dy + 215}' r='30' fill='{WATER_DEEP}' fill-opacity='0.4' stroke='{WATER}' stroke-opacity='0.8'/>")
s.callout(dx + 272, dy + 215, dx + 20, dy + 60, ["from above: the arc is a straight line; the splash a", "disc and a rim of jet.SplashRadiusM, over the flames"])

# ── E: the two new types ────────────────────────────────────────────────────────────────────────────
ex, ey, ew, eh = 980, 510, 400, 430
panel(ex, ey, ew, eh, "E · 1117 Firefighter and 170 Fire engine")
man(ex + 70, ey + 250, "#23262E", "#D9E021", "#F2C200")
s.rect(ex + 78, ey + 212, 26, 7, "#8A8F96")
engine(ex + 120, ey + 330, 0.9)
s.callout(ex + 70, ey + 200, ex + 12, ey + 60, ["outfit: dark turnout coat and trousers, a yellow-lime", "reflective vest, a yellow helmet; he holds a nozzle", "(HeldLook.Hose), no marking band"])
s.callout(ex + 190, ey + 280, ex + 12, ey + 380, ["its own kit (BodyStyle FireEngine): red body and cab, silver", "shutters, roof ladder; the monitor is the TKB turret"])

s.note(20, 948, ["Scope: the stream, splash, steam, fade, outfit, engine kit. The house, ground and smoke are context (drawn today, unchanged). Picker photos re-shot with the new looks."], C.NOTE, 11)
out = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "docs", "UX", "water-visuals.svg")
s.save(out)
print("wrote", os.path.normpath(out))
