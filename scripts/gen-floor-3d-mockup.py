# Generates docs/UX/floor-3d-visual.svg - CE-4961 (Lifecycle Review LC-34, tutorial 3-D batch V-1): choosing a FLOOR in the 3-D map.
# Regenerate: python3 scripts/gen-floor-3d-mockup.py docs/UX/floor-3d-visual.svg  (needs fonttools; draws through scripts/mockup_kit.py)
# Scope: the level hint, the always-on-top marker and the Details "Level" row. The 3-D scene, the building renderer (no cutaway, R-4392),
# the ghost and the rest of the Unit form are CONTEXT, unchanged.
import sys
from mockup_kit import Svg, C, FA

W, H = 1500, 800
s = Svg(W, H, title="3-D map — a FLOOR inside a building (CE-4961, LC-34)",
        subtitle="Scope: the hint lines, the on-top marker (green frames) and the Level row. The scene and the building's look are unchanged (no cutaway, R-4392). Grey = annotation.")

def scene(x, y, w, h):
    s.rect(x, y, w, h, "#7FA0C0")                     # sky
    s.rect(x, y + h * 0.62, w, h * 0.38, "#7C8A5A")    # ground
    # a 3-storey house, front face + side (closed: the renderer is unchanged)
    bx, by, bw, bh = x + w * 0.30, y + h * 0.20, w * 0.36, h * 0.48
    s.raw(f"<path d='M{bx + bw} {by} l{w*0.10} {-h*0.06} l0 {bh} l{-w*0.10} {h*0.06} z' fill='#B8AE9A'/>")
    s.raw(f"<path d='M{bx} {by} l{w*0.10} {-h*0.06} l{bw} 0 l{-w*0.10} {h*0.06} z' fill='#8E5A48'/>")
    s.rect(bx, by, bw, bh, "#D4CBB6")
    for fl in range(3):
        for c in range(4):
            s.rect(bx + 14 + c * (bw - 28) / 4 + 6, by + 12 + fl * bh / 3, (bw - 28) / 4 - 14, bh / 3 - 30, "#4E6478")
    s.line(bx, by + bh / 3, bx + bw, by + bh / 3, "#B0A690"); s.line(bx, by + 2 * bh / 3, bx + bw, by + 2 * bh / 3, "#B0A690")
    return bx, by, bw, bh

def marker(mx, my, label):
    # the always-on-top marker: the 3-D card's own drawing (a person glyph in a ring) + a dashed drop line to where he stands
    s.raw(f"<line x1='{mx}' y1='{my + 14}' x2='{mx}' y2='{my + 54}' stroke='#5BD06A' stroke-dasharray='4 3' stroke-width='1.6'/>")
    s.raw(f"<circle cx='{mx}' cy='{my + 56}' r='4' fill='#5BD06A'/>")
    s.raw(f"<circle cx='{mx}' cy='{my}' r='13' fill='#1E2A1E' stroke='#5BD06A' stroke-width='2'/>")
    s.glyph(FA.PERSON_RIFLE, mx - 6, my - 7, "#7FD69A", 13)
    s.rect(mx + 18, my - 10, 8 + len(label) * 7, 18, "#1A1A1E", rx=3, op=0.9); s.text(mx + 22, my + 3, label, "#E8E8EE", 12)

# ---------- panel A: placing over a house ----------
ax, ay, aw, ah = 20, 70, 700, 420
s.window(ax, ay, aw, ah, "Map 3D — Add Entity ▸ Rifleman (placing)")
bx, by, bw, bh = scene(ax + 2, ay + 22, aw - 4, ah - 24)
mx, my = bx + bw * 0.55, by + bh / 3 + 40
marker(mx, my, "Rifleman")
hx, hy = mx + 30, my + 60
s.rect(hx - 4, hy - 4, 330, 44, "none", stroke="#5BD06A", sw=1.6, rx=3)
s.rect(hx, hy, 322, 36, "#141416", rx=3, op=0.92)
s.text(hx + 8, hy + 15, "1st floor above ground (1 of 3)   PgUp / PgDn", "#E8E8EE", 12.5)
s.text(hx + 8, hy + 30, "drag: heading · right-click / Esc: done", C.DIS, 11.5)
s.callout(hx + 330, hy + 10, ax + aw + 20, hy + 10, ["THE HINT — the 2-D one (PlacementSession.Hint), worded for people:",
                                                     "Ground · 1st / 2nd … floor above ground · Roof · Basement;",
                                                     "\"(n of m)\" = the levels SurfacesAt stacks under the cursor"])
s.callout(mx + 14, my, ax + aw + 20, my - 60, ["THE MARKER — drawn on top (the 3-D card's own drawing), so a",
                                               "man behind a wall still shows WHERE he will stand; the dashed",
                                               "drop line ends at his floor's height. The ghost itself is drawn",
                                               "as today (the walls may hide it)."])

# ---------- panel B: a placed man, selected — PgUp / PgDn ----------
s.text(ax + aw + 20, 470, "A PLACED MAN, SELECTED — PgUp / PgDn move him one floor (each selected unit,", "#E8E8EE", 12.5, weight="bold")
for i, ln in enumerate(["in the building he stands in): MoveToSurfaceLevel(n) (Add Entity D6c), owner-routed through the",
                        "edit framework, ONE undo step for the whole selection. The same hint line shows his new floor",
                        "for 2 s at his marker: \"Rifleman 3 → 1st floor above ground (1 of 3) · Ctrl+Z undoes\".",
                        "At the top / bottom floor the key does nothing and the line says \"already on the top floor\".",
                        "A man outside any building: the keys do nothing (no line)."]):
    s.text(ax + aw + 20, 490 + 16 * i, ln, C.SUB, 11.5)

# ---------- panel C: the Details "Level" row ----------
dx, dy, dw = 20, 510, 470
s.window(dx, dy, dw, 150, "Details — Rifleman 3 (US, Friend)", chip=("Edit mode", "#7FD69A", "#163A24"))
s.tabs(dx + 8, dy + 25, dw - 16, [("Unit", FA.USER, "#5AA9FF"), ("Crew & cargo", FA.VAN, "#F29B38"), ("Orders", FA.ROUTE, "#5BD06A"),
                                  ("Brain", FA.BRAIN, "#E8A0C8")], 0)
lx, cx, cw = dx + 14, dx + 150, dw - 196
yy = dy + 62
s.separator_text(lx, yy, "State", dx + dw - 14); yy += 24
s.rect(dx + 6, yy - 4, dw - 12, 29, "none", stroke="#5BD06A", sw=1.6, rx=3)
s.text(lx, yy + 14, "Level")
s.combo(cx, yy, cw, "1st floor above ground   3.2 m", glyph=FA.HOUSE, gc="#E8C060")
s.menu(cx, yy + 21, cw, [("Roof   9.6 m", None, FA.HOUSE, "#C8C8D0"), ("2nd floor above ground   6.4 m", None, FA.HOUSE, "#C8C8D0"),
                         ("1st floor above ground   3.2 m", None, FA.HOUSE, "#E8C060"), ("Ground   0.0 m", None, FA.HOUSE, "#C8C8D0")])
s.callout(cx + cw + 8, yy + 10, 560, yy + 30, ["THE LEVEL ROW (D6c) — only for a man inside a building",
                                               "(SurfacesAt stacks > 1 level at his feet); top floor first;",
                                               "picking one = the same MoveToSurfaceLevel as PgUp / PgDn"])

s.save(sys.argv[1] if len(sys.argv) > 1 else "docs/UX/floor-3d-visual.svg")
