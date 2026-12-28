#!/usr/bin/env python3
"""Mockup for docs/designs/weapons/DESIGN_Flame_Weapons.md §10.6 (CE-6682): how a brick house with room fires looks from outside as the fire ages.
Built on scripts/mockup_kit.py (R-4143).

    python3 scripts/gen-room-fire-mockup.py      # -> docs/UX/room-fire-visuals.svg
"""
import os, random, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mockup_kit import Svg, C

SKY = "#2A3442"; GROUND = "#3B5131"; BRICK = "#8A4532"; ROOF = "#4A4A4E"; GLASS = "#7FA0B8"; DARK = "#1A1A20"; SMOKE = "#6A6662"
FIRE = ("#FFC846", "#F05A14", "#50241A")
s = Svg(1400, 560, "A room fire seen from outside — a brick house  (CE-6682)",
        "Annotations in grey are not drawn by the app. Flames stay inside under their ceiling; what shows is at the openings, later through the roof.")


def puffs(cx, cy, size, n, seed, col, op, rise):
    rnd = random.Random(seed)
    for i in range(n):
        t = (i + rnd.random()) / n
        s.raw(f"<circle cx='{cx + (rnd.random() - 0.5) * size:.1f}' cy='{cy - t * rise:.1f}' r='{size * (0.35 + 0.8 * t):.1f}' fill='{col}' fill-opacity='{op * (1 - t):.2f}'/>")


def licks(cx, cy, size, seed):
    rnd = random.Random(seed)
    for i in range(18):
        t = rnd.random()
        col = FIRE[0] if t < 0.35 else FIRE[1] if t < 0.75 else FIRE[2]
        s.raw(f"<circle cx='{cx + (rnd.random() - 0.5) * size:.1f}' cy='{cy - t * size * 1.3:.1f}' r='{size * 0.2 * (1 - 0.4 * t):.1f}' fill='{col}' fill-opacity='{0.9 * (1 - t) ** 0.5:.2f}'/>")


def house(x, y, title, open_door=False, vents=(), roof=False):
    s.rect(x, y - 210, 320, 440, SKY, stroke=C.BORDER)
    s.rect(x, y + 120, 320, 110, GROUND)
    s.text(x + 10, y - 190, title, C.TXT, 13, weight="bold")
    s.rect(x + 50, y - 60, 220, 180, BRICK)
    s.rect(x + 46, y - 68, 228, 10, ROOF)
    wins = [(x + 80, y - 35), (x + 200, y - 35), (x + 80, y + 55)]
    for wx, wy in wins: s.rect(wx, wy, 34, 34, GLASS)
    s.rect(x + 165, y + 55, 28, 65, DARK)
    seeds = 1
    spots = [(wins[0][0] + 17, wins[0][1] + 16), (wins[1][0] + 17, wins[1][1] + 16), (wins[2][0] + 17, wins[2][1] + 16), (x + 179, y + 72)]
    for k in vents:
        vx, vy = spots[k]
        puffs(vx, vy - 14, 11, 10, 40 + k, SMOKE, 0.75, 130)
        licks(vx, vy + 4, 30, 10 + k)
    if roof:
        puffs(x + 115, y - 74, 17, 12, 77, SMOKE, 0.8, 120)
        licks(x + 115, y - 68, 36, 78)


house(20, 290, "t = 5 s: nothing yet")
house(360, 290, "from 8 s: the open door", vents=(3,))
house(700, 290, "from 25 s: the windows too", vents=(0, 2, 3))
house(1040, 290, "from 90 s: the roof (top storey)", vents=(0, 1, 2, 3), roof=True)
s.note(20, 545, ["Scope: the fire and smoke of a room fire only; the house is context (drawn today). A shut door holds it in; a doused room fades with its intensity and stops."], C.NOTE, 11)
out = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "docs", "UX", "room-fire-visuals.svg")
s.save(out)
print("wrote", os.path.normpath(out))
