#!/usr/bin/env python3
"""Top-down explainer for docs/DESIGN_Prone_Clearance.md — why a man prone at a wall pokes through it, and the three outcomes
of the muscle's clearance step (push back · turn · stay crouched). Not a UI mockup: a geometry picture (house SVG style).

    python3 scripts/gen-prone-clearance-diagram.py    # -> docs/designs/behaviours/prone-clearance.svg
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mockup_kit import Svg, C

S = 120.0   # px per metre
W, H = 1460, 640
s = Svg(W, H, "Prone clearance — the lying body vs the wall, and the muscle's three outcomes  (DESIGN_Prone_Clearance.md)",
        "Top-down, 1 m = 120 px · body boxes = the PersonBody Prone table (PersonBody.Tables.g.cs:89) · red = through the wall")

BODY = [  # (x centre, y centre, half-x, half-y) from the Prone table, rifle added as a thin box
    (-0.413, 0.158, 0.22, 0.065), (-0.843, 0.168, 0.22, 0.06), (-0.413, -0.158, 0.22, 0.065), (-0.843, -0.168, 0.22, 0.06),
    (0.04, 0.0, 0.30, 0.21), (0.48, 0.0, 0.12, 0.10), (0.44, 0.205, 0.149, 0.055), (0.71, 0.044, 0.207, 0.05), (0.38, -0.245, 0.10, 0.055), (0.518, -0.198, 0.107, 0.05)]
RIFLE = (0.78, -0.06, 0.42, 0.025)   # shoulder ~0.36 m → muzzle ~1.2 m (estimate: M4-class rifle ~0.84 m)


def panel(ox, oy, title, sub, man_x, yaw, wall_x=0.30, wall_t=0.25, ok=True, note=None, crouch=False, back_room=2.2):
    s.rect(ox, oy, 340, 470, "#141418", stroke=C.BORDER, rx=6)
    s.text(ox + 12, oy + 24, title, "#E8E8EE", 13, weight="bold")
    s.text(ox + 12, oy + 42, sub, C.SUB, 11)
    cx, cy = ox + 262, oy + 250
    # floor behind (left) and the wall (right of man) — threat is to the right
    fw = min(back_room * S, cx - ox - 8)
    s.rect(cx - fw, cy - 190, fw, 380, "#1C2433")
    s.rect(cx + wall_x * S, cy - 190, wall_t * S, 380, "#6E6E80")
    s.text(ox + 330, oy + 62, "threat →", C.RED, 11, "end")
    if back_room < 2.0: s.rect(cx - back_room * S - 14, cy - 190, 14, 380, "#6E6E80")
    import math
    c, sn = math.cos(yaw), math.sin(yaw)

    def box(x, y, hx, hy, col):
        pts = []
        for dx, dy in ((-hx, -hy), (hx, -hy), (hx, hy), (-hx, hy)):
            px, py = man_x + (x + dx) * c - (y + dy) * sn, (x + dx) * sn + (y + dy) * c
            pts.append(f"{cx + px * S:.1f},{cy - py * S:.1f}")
        s.raw(f"<polygon points='{' '.join(pts)}' fill='{col}' fill-opacity='0.85' stroke='#0F0F0F' stroke-width='1'/>")

    def through(x, hx):
        return man_x + (x + hx) * c > wall_x if abs(sn) < 0.5 else False
    if crouch:
        s.raw(f"<circle cx='{cx + man_x * S:.1f}' cy='{cy:.1f}' r='{0.28 * S:.1f}' fill='{C.BLUE}' fill-opacity='0.85'/>")
        s.text(cx + man_x * S, cy + 4, "crouched", "#0F0F0F", 11, "middle", "bold")
    else:
        for (x, y, hx, hy) in BODY:
            box(x, y, hx, hy, C.RED if (not ok and through(x, hx)) else C.BLUE)
        x, y, hx, hy = RIFLE
        box(x, y, hx, hy, C.RED if (not ok and through(x, hx)) else "#C8C8D0")
    s.raw(f"<circle cx='{cx + 0 * S:.1f}' cy='{cy:.1f}' r='4' fill='none' stroke='{C.AMBER}' stroke-width='2'/>")
    s.text(cx + 0 * S, cy + 22, "was here", C.AMBER, 10, "middle")
    if man_x != 0: s.line(cx, cy, cx + man_x * S, cy, C.AMBER, 2, "4 3")
    if note:
        yy = oy + 420
        for ln in note:
            s.text(ox + 12, yy, ln, C.SUB, 11); yy += 15


import math
panel(20, 70, "① today", "crouched 0.3 m off the wall (navmesh edge), lies down facing it", 0.0, 0.0, ok=False,
      note=["head 0.60 m ahead, arms 0.92 m, rifle ~1.2 m —", "all past the wall face 0.30 m away,", "so seen and HIT from the far side"])
panel(375, 70, "② PUSH BACK", "slide back along his facing by the overlap", -0.98, 0.0,
      note=["first choice: he keeps facing the threat", "kept only where floor continues, nothing stands", "and no wall lies between (SetBack's tests); ≤ 1.0 m"])
panel(730, 70, "③ TURN", "no room behind: lie ALONG the wall (not aiming)", -0.25, math.pi / 2, back_room=0.75,
      note=["the side (±90°) whose footprint fits; the head", "watches the threat (LookFollow), the body stays", "turned (ProneLie.Yaw beats the look, never the aim)"])
panel(1085, 70, "④ STAY CROUCHED", "neither fits (alcove, aiming at the wall)", 0.0, 0.0, crouch=True, back_room=0.75,
      note=["the muscle does not perform prone; StanceStatus", "reports Crouched + ProneBlocked, so the brain,", "the eyes and the hit model agree with the picture"])
s.save(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "docs", "designs", "behaviours", "prone-clearance.svg"))
