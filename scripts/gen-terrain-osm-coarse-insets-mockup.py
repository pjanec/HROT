# Generates docs/UX/terrain-osm-coarse-insets-visual.svg — DESIGN_Terrain_From_OSM.md §15 (CE-5515): the wizard's AREA step for a large coarse
# area with 1 m insets. Scope: the Area step of the wizard window ONLY; Options / Preview / Import are unchanged except as §15.6 says (they are
# not drawn). The window frame, step chips, search box, zoom controls and footer are the approved §6 mockup's (gen-terrain-osm-wizard-mockup.py).
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mockup_kit import Svg, C, FA, render, text_width

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "docs", "UX")
W, H = 1240, 1480
STEPS = ["Area", "Options", "Preview", "Import"]
PX, PW = 20, 1200
CW, CH = 800, 500
RW = PW - CW - 32
INSET = "#2E9E5B"      # an inset box: green
OUTER = C.ACC          # the coarse area: the accent blue the §6 box uses


def poly(s, pts, fill, stroke=None, op=1.0, sw=1):
    p = " ".join(f"{x:.1f},{y:.1f}" for x, y in pts)
    st = f" stroke='{stroke}' stroke-width='{sw}'" if stroke else ""
    s.raw(f"<polygon points='{p}' fill='{fill}' fill-opacity='{op}'{st}/>")


def pline(s, pts, col, w, op=1.0):
    p = " ".join(f"{x:.1f},{y:.1f}" for x, y in pts)
    s.raw(f"<polyline points='{p}' fill='none' stroke='{col}' stroke-width='{w}' stroke-linecap='round' stroke-linejoin='round' stroke-opacity='{op}'/>")


def frame(s, py, title):
    s.window(PX, py, PW, 620, title)
    x = PX + 12
    for i, name in enumerate(STEPS):
        cur = i == 0
        w = 26 + text_width(f"{i + 1}  {name}", 12) + 14
        s.rect(x, py + 30, w, 24, C.BTNSEL if cur else C.NEUTRAL, rx=12, stroke=C.ACC if cur else C.BORDER)
        s.text(x + 13, py + 46, str(i + 1), C.TXT if cur else C.DIS, 12, weight="bold")
        s.text(x + 28, py + 46, name, C.TXT if cur else C.DIS, 12)
        x += w
        if i < 3: s.line(x + 4, py + 42, x + 20, py + 42, C.SEP, 1.2); x += 24


def footer(s, py, nxt_dis):
    y = py + 620 - 34
    s.line(PX, y - 8, PX + PW, y - 8, C.SEP)
    s.button(PX + PW - 230, y, 110, "Next", 0xf054, C.TXT, fill=C.BTN if nxt_dis else C.BTNSEL, dis=nxt_dis)
    s.button(PX + PW - 110, y, 90, "Cancel")


def tiles(s, cx, cy, cid):
    """A zoomed-out OSM-like region: a coast, towns as grey blots, main roads, woods, a river."""
    s.raw(f"<clipPath id='{cid}'><rect x='{cx}' y='{cy}' width='{CW}' height='{CH}'/></clipPath><g clip-path='url(#{cid})'>")
    s.rect(cx, cy, CW, CH, "#F2EFE9")
    poly(s, [(cx + 560, cy - 5), (cx + CW + 5, cy - 5), (cx + CW + 5, cy + CH + 5), (cx + 690, cy + CH + 5), (cx + 640, cy + 380), (cx + 600, cy + 250), (cx + 610, cy + 120)], "#AAD3DF")
    for wd in [[(cx + 40, cy + 30), (cx + 230, cy + 20), (cx + 260, cy + 120), (cx + 120, cy + 170), (cx + 30, cy + 120)],
               [(cx + 300, cy + 330), (cx + 470, cy + 310), (cx + 520, cy + 430), (cx + 360, cy + 480), (cx + 280, cy + 420)],
               [(cx + 380, cy + 40), (cx + 520, cy + 50), (cx + 500, cy + 140), (cx + 400, cy + 130)]]:
        poly(s, wd, "#ADD19E")
    pline(s, [(cx - 5, cy + 260), (cx + 200, cy + 250), (cx + 380, cy + 220), (cx + 560, cy + 200)], "#AAD3DF", 6)
    for col, w, pts in [("#FCD6A4", 4, [(cx - 5, cy + 300), (cx + 180, cy + 290), (cx + 330, cy + 230), (cx + 470, cy + 175), (cx + 600, cy + 160)]),
                        ("#F7FABF", 3, [(cx + 140, cy - 5), (cx + 160, cy + 200), (cx + 175, cy + 300), (cx + 150, cy + CH + 5)]),
                        ("#F7FABF", 3, [(cx + 330, cy + 230), (cx + 420, cy + 330), (cx + 520, cy + 420), (cx + 600, cy + CH + 5)]),
                        ("#E892A2", 5, [(cx + 250, cy - 5), (cx + 300, cy + 120), (cx + 330, cy + 230), (cx + 300, cy + CH + 5)])]:
        pline(s, pts, "#C8C0B8", w + 1.5); pline(s, pts, col, w)
    for tx, ty, r in [(cx + 165, cy + 290, 26), (cx + 330, cy + 228, 22), (cx + 470, cy + 176, 14), (cx + 520, cy + 420, 12), (cx + 95, cy + 70, 8)]:
        s.raw(f"<circle cx='{tx}' cy='{ty}' r='{r}' fill='#D9D0C9' stroke='#C4B5AA' stroke-width='0.8'/>")
    s.raw("</g>")
    s.rect(cx + CW - 196, cy + CH - 18, 196, 18, "#FFFFFF", op=0.75)
    s.text(cx + CW - 190, cy + CH - 5, "© OpenStreetMap contributors", "#333333", 10.5)
    for i, g in enumerate([FA.PLUS, 0xf068, 0xf05b]):
        s.rect(cx + 10, cy + 10 + i * 28, 24, 24, C.POPUP, stroke=C.BORDER, rx=3, op=0.9)
        s.glyph(g, cx + 16, cy + 15 + i * 28, C.SUB, 12)


def box(s, x0, y0, x1, y1, col, label, chip_col=None, fill_op=0.08, sw=2, dash=None, handles=True):
    s.rect(x0, y0, x1 - x0, y1 - y0, col, op=fill_op)
    s.rect(x0, y0, x1 - x0, y1 - y0, "none", stroke=col, sw=sw, dash=dash)
    if handles:
        for hx, hy in [(x0, y0), (x1, y0), (x0, y1), (x1, y1)]:
            s.rect(hx - 3.5, hy - 3.5, 7, 7, "#FFFFFF", stroke=col, sw=1.5)
    tw = text_width(label, 11.5) * 1.08 + 18   # bold runs wider than text_width measures
    s.rect(x0, y0 - 20, tw, 18, C.POPUP, stroke=chip_col or col, rx=9)
    s.text(x0 + 8, y0 - 7, label, C.TXT, 11.5, weight="bold")


def gap(s, xa, xb, y, ok):
    col = C.OK if ok else C.RED
    s.line(xa, y, xb, y, col, 1.5, dash="3,2")
    s.line(xa, y - 5, xa, y + 5, col, 1.5); s.line(xb, y - 5, xb, y + 5, col, 1.5)


def toolbar(s, cx, cy, tool):
    x = cx + 46
    for i, (g, lab, gc) in enumerate([(0xf31e, "Area", OUTER), (FA.PLUS, "Add inset", INSET)]):
        w = 22 + text_width(lab, 12) + 14
        sel = i == tool
        s.rect(x, cy + 10, w, 24, C.BTNSEL if sel else C.POPUP, stroke=C.ACC if sel else C.BORDER, rx=3)
        s.glyph(g, x + 7, cy + 16, gc, 12); s.text(x + 24, cy + 27, lab, C.TXT, 12)
        x += w + 6


def estimate(s, rx, y, rows, total):
    s.separator_text(rx, y, "Estimate", rx + RW)
    s.text(rx, y + 22, "", C.SUB, 11)
    for i, (lab, val, st) in enumerate(rows):
        yy = y + 20 + i * 22
        col = {"ok": C.OK, "amber": C.PEND, "red": C.RED}[st]
        s.glyph({"ok": FA.CHECK, "amber": FA.WARNING, "red": 0xf00d}[st], rx, yy + 1, col, 11)
        s.text(rx + 18, yy + 12, lab, C.SUB, 11.5)
        s.text(rx + RW, yy + 12, val, C.TXT, 11.5, anchor="end")
    s.note(rx, y + 30 + len(rows) * 22, total, C.NOTE, 11)


def inset_rows(s, rx, y, rows):
    s.separator_text(rx, y, "1 m insets", rx + RW)
    for i, (nm, size, st, msg) in enumerate(rows):
        yy = y + 18 + i * 26
        if st == "red": s.rect(rx - 2, yy - 2, RW + 4, 24, C.PENDROW if False else "#4A2424", rx=3)
        s.rect(rx + 2, yy + 5, 12, 12, INSET, op=0.25); s.rect(rx + 2, yy + 5, 12, 12, "none", stroke=INSET, sw=1.5)
        s.text(rx + 22, yy + 15, nm, C.TXT, 12)
        s.text(rx + 150, yy + 15, size, C.SUB, 11.5)
        col = {"ok": C.OK, "amber": C.PEND, "red": C.RED}[st]
        s.glyph({"ok": FA.CHECK, "amber": FA.WARNING, "red": 0xf00d}[st], rx + 236, yy + 4, col, 11)
        s.text(rx + 252, yy + 15, msg, col if st != "ok" else C.NOTE, 11)
        s.glyph(0xf1f8, rx + RW - 14, yy + 4, C.SUB, 11)


# ───────────────── state A: a valid layout — 30 × 22 km coarse area, three insets ─────────────────
s = Svg(W, H, "Terrain from OpenStreetMap — Area step: a coarse area with 1 m insets (DESIGN_Terrain_From_OSM.md §15, CE-5515)")
py = 56
frame(s, py, "New terrain from OpenStreetMap")
cx, cy = PX + 10, py + 64
rx = cx + CW + 12
tiles(s, cx, cy, "a")
toolbar(s, cx, cy, 1)
box(s, cx + 40, cy + 64, cx + 600, cy + 470, OUTER, "Coarse area · 30.0 × 22.4 km · 20 m", fill_op=0.05)
box(s, cx + 130, cy + 245, cx + 210, cy + 335, INSET, "kolin · 4.3 × 4.8 km", fill_op=0.16)
box(s, cx + 300, cy + 195, cx + 365, cy + 262, INSET, "pristoupim · 3.5 × 3.6 km", fill_op=0.16)
box(s, cx + 495, cy + 395, cx + 550, cy + 445, INSET, "nymburk-bridge · 2.9 × 2.7 km", fill_op=0.16)
gap(s, cx + 210, cx + 300, cy + 300, True); s.text(cx + 233, cy + 294, "4.8 km", C.OK, 10.5)
s.separator_text(rx, cy + 10, "Coarse area", rx + RW)
s.form_row(rx, cy + 26, "Size", 74, "field", RW - 84, "30.0 × 22.4 km", dis=True)
s.form_row(rx, cy + 52, "Cell", 74, "combo", RW - 84, "20 m (recommended)")
s.form_row(rx, cy + 78, "Centre", 74, "field", RW - 84, "50.08 N · 15.06 E · UTM 33 N", dis=True)
inset_rows(s, rx, cy + 116, [("kolin", "4.3 × 4.8 km", "ok", "town · 2 900"),
                             ("pristoupim", "3.5 × 3.6 km", "ok", "village · 410"),
                             ("nymburk-bridge", "2.9 × 2.7 km", "ok", "")])
s.text(rx, cy + 222, "Drag on the map with Add inset; ≥ 200 m between insets.", C.NOTE, 11)
estimate(s, rx, cy + 244, [("Disk (terrain folder)", "≈ 360 MB", "ok"), ("Import time (4 cores)", "≈ 13 min", "ok"),
                            ("Import peak memory", "≈ 2.2 GB", "ok"), ("Load memory, per node", "≈ 2.5 GB  / 4 GB", "ok"),
                            ("Load time, warm", "≈ 15 s  / 30 s", "ok"), ("Content (buildings)", "3 310 / 1 800 tuned", "amber")],
         ["Content: Heavy (1.8×) — kolin is a dense town; the frame rate", "may drop. Recommended: ≤ 6 × 6 km per inset, ≤ 40 × 40 km area."])
footer(s, py, False)
s.note(PX, py + 640, ["A — the layout is valid: the area (blue) is drawn first with Area — alone it is a 1 m terrain, as today; the first inset (green, Add inset) makes it the coarse area; both move and",
                      "    resize by their handles. Each chip names the box, its size; the coarse chip its cell. The insets list and the map select together.",
                      "    The estimate updates as the boxes change (§15.5 formulas); a value over a recommendation is AMBER, never a refusal (R-5082).",
                      "    The content line is the existing budget (OsmBudget), summed over the insets — buildings exist only inside insets."], C.NOTE, 11.5)

# ───────────────── state B: problems — an inset too close, one over the recommendation, one sticking out ─────────────────
py2 = py + 740
frame(s, py2, "New terrain from OpenStreetMap")
cx2, cy2 = PX + 10, py2 + 64
tiles(s, cx2, cy2, "b")
toolbar(s, cx2, cy2, 1)
box(s, cx2 + 40, cy2 + 64, cx2 + 600, cy2 + 470, OUTER, "Coarse area · 30.0 × 22.4 km · 20 m", fill_op=0.05)
box(s, cx2 + 105, cy2 + 220, cx2 + 230, cy2 + 355, C.PEND, "kolin · 6.7 × 7.2 km", chip_col=C.PEND, fill_op=0.14)
box(s, cx2 + 233, cy2 + 205, cx2 + 300, cy2 + 262, C.RED, "velim · 3.6 × 3.1 km", chip_col=C.RED, fill_op=0.16)
gap(s, cx2 + 230, cx2 + 233, cy2 + 240, False)
s.rect(cx2 + 238, cy2 + 268, 196, 46, C.POPUP, stroke=C.RED, rx=4)
s.glyph(0xf00d, cx2 + 246, cy2 + 276, C.RED, 11); s.text(cx2 + 262, cy2 + 287, "160 m from kolin — needs 200 m", C.TXT, 11)
s.button(cx2 + 262, cy2 + 292, 90, "Merge", 0xf066, C.SUB); s.text(cx2 + 360, cy2 + 307, "or move it", C.NOTE, 11)
box(s, cx2 + 560, cy2 + 400, cx2 + 640, cy2 + 460, C.RED, "port · 4.1 × 3.0 km", chip_col=C.RED, fill_op=0.16)
s.separator_text(rx, cy2 + 10, "Coarse area", rx + RW)
s.form_row(rx, cy2 + 26, "Size", 74, "field", RW - 84, "30.0 × 22.4 km", dis=True)
s.form_row(rx, cy2 + 52, "Cell", 74, "combo", RW - 84, "20 m (recommended)")
s.form_row(rx, cy2 + 78, "Centre", 74, "field", RW - 84, "50.08 N · 15.06 E · UTM 33 N", dis=True)
inset_rows(s, rx, cy2 + 116, [("kolin", "6.7 × 7.2 km", "amber", "over 6 × 6 km"),
                              ("velim", "3.6 × 3.1 km", "red", "too close to kolin"),
                              ("port", "4.1 × 3.0 km", "red", "outside the area")])
s.text(rx, cy2 + 222, "Next is greyed until every red is fixed.", C.NOTE, 11)
estimate(s, rx, cy2 + 244, [("Disk (terrain folder)", "≈ 560 MB", "ok"), ("Import time (4 cores)", "≈ 21 min", "ok"),
                             ("Import peak memory", "≈ 3.4 GB", "ok"), ("Load memory, per node", "≈ 3.2 GB  / 4 GB", "ok"),
                             ("Load time, warm", "≈ 20 s  / 30 s", "ok"), ("Content (buildings)", "4 100 / 1 800 tuned", "amber")],
         ["Content: Heavy (2.3×) — over a recommendation, still allowed.", "Load over 4 GB / 30 s (R-5079) would show amber the same way."])
footer(s, py2, True)
s.note(PX, py2 + 640, ["B — problems, as they are shown: AMBER = over a recommendation (kolin over 6 × 6 km; the content budget) — the import is still allowed.",
                       "    RED = the terrain could not work, so Next greys (§15.4): an inset closer than 200 m to another (twice the 100 m ring — the format refuses it),",
                       "    an inset or its ring outside the coarse area, or an inset over 64 M posts (≈ 8 × 8 km at 1 m). Merge replaces two insets by their union box."], C.NOTE, 11.5)
s.save(os.path.join(OUT, "terrain-osm-coarse-insets-visual.svg"))
if len(sys.argv) > 1: render(os.path.join(OUT, "terrain-osm-coarse-insets-visual.svg"), sys.argv[1], W, H)
