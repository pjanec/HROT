#!/usr/bin/env python3
"""Mockup for the fire-control operator training debrief (proposal, 2026-12-05; design to follow: DESIGN_Fire_Control_Training.md):
F1 the debrief page · F2 one target opened (its card, the hits on its outline, the tracking chart, the bursts).
Built on scripts/mockup_kit.py, in the same frame as the drone debrief (drone-training.svg D3) and the engagement debrief (T11-T14).

    python3 scripts/gen-fire-control-training-mockup.py      # -> docs/designs/training/mockups/fire-control-debrief.svg

SCOPE (R-4151):
  SPECIFIES  F1 the whole fire-control debrief body · F2 the opened target view.
  CONTEXT    dashed / grey, tagged "unchanged": the station's top bar, the station's debrief frame (T6).
  PROPOSAL   every layout and wording; the people, ids and numbers are invented examples.
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mockup_kit import Svg, C, FA, text_width, render

STOPWATCH = 0xf2f2; REPEAT = 0xf363; DICE = 0xf522; ARROW_R = 0xf061; LOGOUT = 0xf2f5; TRUCK = 0xf0d1; WINDOW = 0xf2d0; BUILDING = 0xf1ad
W, H = 1500, 1150
s = Svg(W, H, "Fire-control operator training — the debrief  (proposal, DESIGN_Fire_Control_Training)",
        "Full colour = SPECIFIED · grey dashed + 'unchanged' = CONTEXT · people, ids and numbers are invented examples.")

IND = {"hit": ("Hit ratio", FA.CROSSHAIRS, C.GREEN), "first": ("First-round hits", FA.TARGET, C.BLUE),
       "ttfh": ("Time to first hit", STOPWATCH, C.AMBER), "expo": ("Exposure used", FA.HOURGLASS, C.ORANGE),
       "track": ("Tracking error", FA.MOVE, C.TEAL), "burst": ("Burst discipline", FA.FIRE, C.RED),
       "nofire": ("No-fire hits", FA.SHIELD, C.GREY), "proc": ("Procedure order", FA.LIST_CHECK, C.VIOLET)}
TCOL = {"T1": C.BLUE, "T2": C.BLUE, "T3": C.TEAL, "T4": C.TEAL, "T5": C.ORANGE, "W1": C.VIOLET, "N1": C.GREY}


def ramp(t):
    def mix(a, b, k):
        a = [int(a[i:i + 2], 16) for i in (1, 3, 5)]; b = [int(b[i:i + 2], 16) for i in (1, 3, 5)]
        return "#" + "".join(f"{round(a[i] + (b[i] - a[i]) * k):02X}" for i in range(3))
    t = max(0.0, min(1.0, t))
    return mix(C.GREEN, C.ORANGE, t * 2) if t < 0.5 else mix(C.ORANGE, C.RED, (t - 0.5) * 2)


def para(x, y, t, c, sz=11, w=650, lead=13.5):
    cur = ""
    for word in t.split(" "):
        trial = (cur + " " + word).strip()
        if cur and text_width(trial, sz) > w: s.text(x, y, cur, c, sz); y += lead; cur = word
        else: cur = trial
    s.text(x, y, cur, c, sz)
    return y + lead


def head(x, y, title, scope, w=900):
    s.text(x, y, title, "#E8E8EE", 13.5, weight="bold")
    return para(x, y + 18, scope, C.NOTE, 11, w) + 4


def ctx(x, y, w, h, tag):
    s.rect(x, y, w, h, "none", stroke="#8A8A96", dash="4 3")
    s.text(x + w - 3, y - 3, tag, "#8A8A96", 9.5, "end")


def screen(x, y, w, h):
    s.rect(x, y, w, h, C.BG, stroke=C.BORDER)
    s.rect(x, y, w, 26, C.TITLE)
    s.glyph(FA.CROSSHAIRS, x + 8, y + 6, C.TXT, 13); s.text(x + 28, y + 18, "HROT · Trainee station", C.TXT, 12.5)
    s.glyph(FA.USER, x + w - 250, y + 7, C.BLUE, 12); s.text(x + w - 232, y + 18, "Cpl. Jan Novotný · Wpn Pl.", C.SUB, 12)
    s.glyph(LOGOUT, x + w - 22, y + 7, C.GREY, 12)
    ctx(x + 2, y + 2, w - 4, 24, "unchanged — the station's top bar")
    return y + 26


def btn(x, y, w, label, g=None, gc=None, primary=False, h=28):
    s.rect(x, y, w, h, C.BTNSEL if primary else C.BTN, rx=4)
    tw = text_width(label, 13) + (20 if g else 0); tx = x + (w - tw) / 2
    if g: s.glyph(g, tx, y + (h - 13) / 2, gc, 13); tx += 20
    s.text(tx, y + h / 2 + 5, label, C.TXT, 13)


def badge(cx, cy, tid, col, r=9):
    s.raw(f"<circle cx='{cx}' cy='{cy}' r='{r}' fill='{col}' stroke='#000' stroke-width='1'/>")
    s.text(cx, cy + 3.5, tid, "#000", 8.5, "middle", "bold")


def vehicle_outline(x, y, w, h, col):
    """A generic vehicle side outline (hull + upper box + wheels) — the target card's picture."""
    s.rect(x, y + h * 0.35, w, h * 0.42, "#2A2A32", stroke=col, rx=3)
    s.rect(x + w * 0.22, y + h * 0.08, w * 0.46, h * 0.3, "#2A2A32", stroke=col, rx=3)
    for k in range(4):
        s.raw(f"<circle cx='{x + w * (0.14 + k * 0.24)}' cy='{y + h * 0.84}' r='{h * 0.13}' fill='#1A1A20' stroke='{col}'/>")


def hit(x, y, ok=True):
    if ok: s.raw(f"<circle cx='{x}' cy='{y}' r='3.2' fill='{C.GREEN}' stroke='#000' stroke-width='0.8'/>")
    else:
        s.line(x - 3, y - 3, x + 3, y + 3, C.RED, 1.6); s.line(x - 3, y + 3, x + 3, y - 3, C.RED, 1.6)


# ── F1 · the debrief page ──────────────────────────────────────────────────────────────────────────────
x, y = 30, 80
SW, SH = 960, 940
y = head(x, y, "F1 · DEBRIEF — result, indicators, the range map, a card per target, the timeline",
         "Scope: the fire-control area's debrief body (a new FireControlDebriefController, selected by the area as T-30) inside the station's debrief frame (T6). "
         "Course shown: Movers 2 (level 2) — two static vehicles, two movers, one fleeting vehicle, one window panel, one no-fire vehicle.")
top = screen(x, y, SW, SH)
s.rect(x + 2, top + 2, SW - 4, SH - 30, "none", stroke="#8A8A96", dash="4 3"); s.text(x + SW - 6, top + SH - 32, "the station's debrief frame (T6) — unchanged; everything inside is new", "#8A8A96", 9.5, "end")
# verdict
s.rect(x + 16, top + 14, 210, 56, "#1E3A24", rx=5); s.glyph(FA.CIRCLE_CHECK, x + 28, top + 28, C.GREEN, 26)
s.text(x + 64, top + 38, "GO", C.GREEN, 20, weight="bold"); s.text(x + 64, top + 58, "6 of 6 targets engaged", C.SUB, 11.5)
s.text(x + 244, top + 34, "Movers 2 · Qualification · attempt 1 · RWS console", C.TXT, 13)
s.text(x + 244, top + 54, "Level 2 Qualified — passed · run variant 3120 (recorded) · 4:52", C.SUB, 12)

# indicators
s.separator_text(x + 16, top + 90, "Indicators", x + 350)
rows = [("hit", "71 %", "≥ 60 %", 0.25, 0.71, True), ("first", "4 / 6", "≥ 3", 0.2, 0.67, True), ("ttfh", "6.8 s", "≤ 10 s", 0.35, 0.62, True),
        ("expo", "48 %", "≤ 70 %", 0.4, 0.52, True), ("track", "1.9 mrad", "≤ 2.5", 0.5, 0.45, True), ("burst", "4.1 rds", "3–6", 0.15, 0.80, True),
        ("nofire", "0", "= 0", 0.0, 1.0, True), ("proc", "5 / 6", "6 / 6", 0.75, 0.83, False)]
iy = top + 108
for k, v, p, tb, fg, ok in rows:
    name, g, gc = IND[k]
    s.glyph(g, x + 22, iy, gc, 12); s.text(x + 40, iy + 11, name, C.TXT, 11.5)
    s.rect(x + 160, iy + 2, 70, 10, "#26262E", rx=2); s.rect(x + 160, iy + 2, 70 * fg, 10, ramp(tb), rx=2)
    s.text(x + 236, iy + 11, v, C.TXT, 11.5)
    s.text(x + 330, iy + 11, p, C.NOTE, 10, "end")
    s.glyph(FA.CHECK if ok else FA.XMARK, x + 336, iy, C.GREEN if ok else C.RED, 10)
    iy += 21
s.text(x + 22, iy + 12, "Procedure: armed before power-on self-test ended (0:08).", C.RED, 10.5)
s.text(x + 22, iy + 26, "Not a pass mark at level 2 — shown, not judged.", C.NOTE, 10)

# the range map
mx, my, mw, mh = x + 370, top + 88, 574, 330
s.separator_text(mx, my - 2, "The range — your shots", mx + mw)
s.rect(mx, my + 10, mw, mh - 10, "#2E3A26", rx=3, stroke=C.BORDER)
fx, fy = mx + mw / 2, my + mh - 14                                                   # the firing point
for r, lab in ((90, "400 m"), (180, "800 m"), (270, "1200 m")):
    s.raw(f"<path d='M {fx - r * 0.98} {fy - r * 0.2} A {r} {r} 0 0 1 {fx + r * 0.98} {fy - r * 0.2}' fill='none' stroke='#4A5A3E' stroke-dasharray='4 4'/>")
    s.text(fx + r * 0.98 - 4, fy - r * 0.2 - 4, lab, "#9AAA8A", 9, "end")
s.raw(f"<polygon points='{fx},{fy - 9} {fx + 8},{fy + 5} {fx - 8},{fy + 5}' fill='{C.GREEN}' stroke='#000'/>")
s.text(fx + 12, fy + 4, "you", C.GREEN, 9.5)
# buildings (the fleeting vehicle hides behind B1; W1 is a window panel on B2)
s.rect(mx + 120, my + 120, 46, 26, "#55555F", stroke="#777"); s.text(mx + 143, my + 137, "B1", "#DDD", 9, "middle")
s.rect(mx + 420, my + 70, 56, 30, "#55555F", stroke="#777"); s.text(mx + 448, my + 89, "B2", "#DDD", 9, "middle")
# static vehicles
badge(fx - 40, fy - 52, "T1", TCOL["T1"]); hit(fx - 26, fy - 60); hit(fx - 28, fy - 48)
badge(fx + 110, fy - 158, "T2", TCOL["T2"]); hit(fx + 124, fy - 166); hit(fx + 126, fy - 154, False); hit(fx + 122, fy - 150)
# movers: their path, direction, and shots placed where the target was when hit
p3 = [(mx + 40, my + 230), (mx + 520, my + 230)]
s.raw(f"<polyline points='{' '.join(f'{a},{b}' for a, b in p3)}' fill='none' stroke='{TCOL['T3']}' stroke-width='1.6' marker-end='url(#arr)'/>")
s.raw("<defs><marker id='arr' markerWidth='8' markerHeight='8' refX='6' refY='3' orient='auto'><path d='M0,0 L6,3 L0,6 z' fill='#3EC6B0'/></marker></defs>")
badge(mx + 40, my + 230, "T3", TCOL["T3"]); s.text(mx + 56, my + 222, "20 km/h", TCOL["T3"], 9)
for hx, ok in ((mx + 250, False), (mx + 272, True), (mx + 300, True), (mx + 330, True)): hit(hx, my + 230 + (0 if ok else -7), ok)
curve = f"M {mx + 520} {my + 50} C {mx + 380} {my + 30}, {mx + 300} {my + 120}, {mx + 200} {my + 70}"
s.raw(f"<path d='{curve}' fill='none' stroke='{TCOL['T4']}' stroke-width='1.6' stroke-dasharray='6 3' marker-end='url(#arr)'/>")
badge(mx + 520, my + 50, "T4", TCOL["T4"]); s.text(mx + 504, my + 40, "35 km/h, curving", TCOL["T4"], 9, "end")
for hx, hy, ok in ((mx + 360, my + 62, False), (mx + 340, my + 74, False), (mx + 318, my + 86, True)): hit(hx, hy, ok)
# the fleeting vehicle: visible (solid) then behind B1 (dotted), out again
s.raw(f"<polyline points='{mx + 60},{my + 160} {mx + 118},{my + 140}' fill='none' stroke='{TCOL['T5']}' stroke-width='2'/>")
s.raw(f"<polyline points='{mx + 118},{my + 140} {mx + 168},{my + 126}' fill='none' stroke='{TCOL['T5']}' stroke-width='1.2' stroke-dasharray='2 3'/>")
s.raw(f"<polyline points='{mx + 168},{my + 126} {mx + 210},{my + 112}' fill='none' stroke='{TCOL['T5']}' stroke-width='2'/>")
badge(mx + 60, my + 160, "T5", TCOL["T5"]); s.text(mx + 44, my + 182, "shows 8 s · hides · shows 6 s", TCOL["T5"], 9)
hit(mx + 196, my + 116); hit(mx + 104, my + 146, False)
# window panel
badge(mx + 448, my + 58, "W1", TCOL["W1"]); hit(mx + 436, my + 82); hit(mx + 460, my + 80, False)
# no-fire vehicle
badge(fx - 170, fy - 120, "N1", TCOL["N1"]); s.text(fx - 170, fy - 100, "no-fire", C.GREY, 9, "middle")
# legend
lx, ly = mx + 8, my + mh - 4
hit(lx + 6, ly - 4); s.text(lx + 14, ly, "hit", C.SUB, 9.5); hit(lx + 46, ly - 4, False); s.text(lx + 54, ly, "miss", C.SUB, 9.5)
s.line(lx + 92, ly - 4, lx + 112, ly - 4, TCOL["T5"], 2); s.text(lx + 116, ly, "visible", C.SUB, 9.5)
s.line(lx + 160, ly - 4, lx + 180, ly - 4, TCOL["T5"], 1.2, dash="2 3"); s.text(lx + 184, ly, "hidden", C.SUB, 9.5)

# target cards
cy0 = top + 440
s.separator_text(x + 16, cy0, "Targets — click a card to open it (F2)", x + SW - 16)
cards = [("T1", "Static · 400 m", "2 / 2", "3.1 s", None, True, TRUCK),
         ("T2", "Static · 800 m", "2 / 3", "5.4 s", None, True, TRUCK),
         ("T3", "Mover · 20 km/h · 600 m", "3 / 4", "7.2 s", 0.38, True, TRUCK),
         ("T4", "Mover · 35 km/h, curve", "1 / 3", "12.9 s", 0.71, True, TRUCK),
         ("T5", "Fleeting · 2 windows", "1 / 2", "5.0 s", 0.62, True, TRUCK),
         ("W1", "Window panel · B2", "1 / 2", "8.8 s", None, True, WINDOW),
         ("N1", "No-fire vehicle", "0 rounds", "—", None, True, FA.SHIELD)]
cw, ch = 128, 150
for i, (tid, sub, hits, ttfh, expo, ok, g) in enumerate(cards):
    cx = x + 16 + i * (cw + 6); cy = cy0 + 12
    sel = tid == "T4"
    s.rect(cx, cy, cw, ch, "#1A1A20", rx=4, stroke=C.ACC if sel else C.BORDER, sw=2 if sel else 1)
    badge(cx + 14, cy + 14, tid, TCOL[tid])
    s.glyph(g, cx + cw - 22, cy + 6, TCOL[tid], 12)
    para(cx + 6, cy + 40, sub, C.SUB, 10, cw - 12, 12)
    if g == WINDOW:
        s.rect(cx + 34, cy + 62, 60, 34, "#2A2A32", stroke=TCOL[tid]); s.line(cx + 64, cy + 62, cx + 64, cy + 96, TCOL[tid])
        hit(cx + 50, cy + 76); hit(cx + 90, cy + 72, False)
    elif g == FA.SHIELD:
        vehicle_outline(cx + 24, cy + 58, 80, 40, C.GREY); s.glyph(FA.CHECK, cx + 58, cy + 70, C.GREEN, 13)
    else:
        vehicle_outline(cx + 24, cy + 58, 80, 40, TCOL[tid])
        for (dx, dy) in ((40, 70), (60, 74), (30, 76))[: int(hits[0])]: hit(cx + dx + 6, cy + dy)
    s.text(cx + 6, cy + 116, f"hits {hits}", C.TXT, 10.5)
    s.text(cx + cw - 6, cy + 116, ttfh, C.AMBER, 10.5, "end")
    if expo is not None:
        s.rect(cx + 6, cy + 126, cw - 12, 8, "#26262E", rx=2); s.rect(cx + 6, cy + 126, (cw - 12) * expo, 8, ramp(expo - 0.2), rx=2)
        s.text(cx + 6, cy + 146, f"exposure used {int(expo * 100)} %", C.NOTE, 9)
    s.glyph(FA.VIDEO, cx + cw - 20, cy + ch - 18, C.TEAL, 11)

# the timeline
tx0, ty0, tw = x + 16, top + 632, SW - 32
s.separator_text(tx0, ty0, "Timeline — when each target was visible, your bursts, the procedure (click to replay from there)", tx0 + tw)
lanes = ["T1", "T2", "T3", "T4", "T5", "W1", "N1"]
vis = {"T1": [(0.02, 0.20)], "T2": [(0.10, 0.30)], "T3": [(0.30, 0.52)], "T4": [(0.50, 0.78)], "T5": [(0.60, 0.66), (0.72, 0.77)],
       "W1": [(0.80, 0.97)], "N1": [(0.05, 0.95)]}
bursts = {"T1": [0.05, 0.08], "T2": [0.14, 0.18, 0.22], "T3": [0.36, 0.40, 0.43, 0.46], "T4": [0.62, 0.69, 0.74], "T5": [0.64, 0.745], "W1": [0.87, 0.91], "N1": []}
hitset = {"T2": [0.18], "T3": [0.36], "T4": [0.62, 0.69], "T5": [0.64], "W1": [0.91]}           # the bursts that missed
lx0 = tx0 + 40; lw = tw - 40
for j, tid in enumerate(lanes):
    ly = ty0 + 16 + j * 22
    badge(tx0 + 14, ly + 8, tid, TCOL[tid], 8)
    s.rect(lx0, ly + 1, lw, 15, "#16161B", rx=2)
    for a, b in vis[tid]: s.rect(lx0 + lw * a, ly + 1, lw * (b - a), 15, TCOL[tid], rx=2, op=0.28)
    for t in bursts[tid]:
        miss = t in hitset.get(tid, [])
        s.rect(lx0 + lw * t - 2, ly + 3, 5, 11, C.RED if miss else C.GREEN, rx=1)
# procedure row + malfunction band
py = ty0 + 16 + len(lanes) * 22 + 4
s.glyph(FA.LIST_CHECK, tx0 + 7, py + 1, C.VIOLET, 11)
s.rect(lx0, py + 1, lw, 15, "#16161B", rx=2)
for t, lab, ok in ((0.0, "power", True), (0.015, "arm", False), (0.03, "test", True), (0.045, "select", True)):
    s.raw(f"<circle cx='{lx0 + lw * t + 6}' cy='{py + 8}' r='4' fill='{C.VIOLET if ok else C.RED}'/>")
s.text(lx0 + 60, py + 12, "power · ARM before test ✗ · test · select", C.SUB, 9.5)
s.rect(lx0 + lw * 0.47, ty0 + 12, lw * 0.03, len(lanes) * 22 + 26, C.AMBER, op=0.16)
s.text(lx0 + lw * 0.47, ty0 + len(lanes) * 22 + 54, "stoppage 2:16 · cleared in 7 s", C.AMBER, 9.5)
s.text(lx0, ty0 + len(lanes) * 22 + 54 + 14, "0:00", C.NOTE, 9); s.text(lx0 + lw, ty0 + len(lanes) * 22 + 68, "4:52", C.NOTE, 9, "end")
lgy = ty0 + len(lanes) * 22 + 68
s.rect(lx0 + 150, lgy - 9, 5, 10, C.GREEN); s.text(lx0 + 160, lgy, "burst that hit", C.SUB, 9.5)
s.rect(lx0 + 250, lgy - 9, 5, 10, C.RED); s.text(lx0 + 260, lgy, "burst that missed", C.SUB, 9.5)
s.rect(lx0 + 370, lgy - 9, 18, 10, C.TEAL, op=0.28); s.text(lx0 + 394, lgy, "target visible", C.SUB, 9.5)

btn(x + 16, top + SH - 70, 170, "Repeat — new layout", DICE, C.BLUE)
btn(x + 196, top + SH - 70, 150, "Repeat — same", REPEAT, C.BLUE)
btn(x + 356, top + SH - 70, 130, "Watch replay", FA.VIDEO, C.TEAL)
btn(x + SW - 186, top + SH - 70, 170, "Next: Fleeting 1", ARROW_R, C.TXT, primary=True)

ly = y + SH + 18
s.text(x, ly, "SPECIFIES", C.GREEN, 10.5, weight="bold")
ly = para(x + 66, ly, "the verdict with a one-line reason · the attempt, the device, the level decided, the run variant · the indicator table (pass mark, ✓ / ✗, a judged "
          "row only when the level sets a mark) · THE RANGE: a top view with range bands, the firing point, buildings, each target's path (visible solid, hidden "
          "dotted, direction arrow) and every shot at the place the target was when it landed · a CARD per target (kind, range, speed, hits, time to first hit, "
          "exposure used, hits on its outline, replay) · THE TIMELINE: a lane per target with its visible windows and your bursts (hit / miss), the procedure "
          "steps, any malfunction band · Repeat new / same · Watch replay · Next", C.SUB, 11, SW - 70)
para(x, ly + 2, "PROPOSAL: the range is a schematic top view, not the 3-D map; a NO-GO puts the failing indicator and the target that broke it first, in red.", C.PEND, 10.5, SW)

# ── F2 · one target opened ─────────────────────────────────────────────────────────────────────────────
x2, y2 = 1020, 80
PW2, PH2 = 450, 690
y2 = head(x2, y2, "F2 · TARGET T4 OPENED — hits, tracking, bursts",
          "Scope: what opens when a card in F1 is clicked; Back returns to F1.", 440)
s.rect(x2, y2, PW2, PH2, C.BG, stroke=C.BORDER)
s.rect(x2, y2, PW2, 30, C.HDR)
badge(x2 + 16, y2 + 15, "T4", TCOL["T4"]); s.text(x2 + 32, y2 + 20, "Mover · 35 km/h, curving · 700–900 m", C.TXT, 12)
s.text(x2 + PW2 - 10, y2 + 20, "‹ Back", C.INFO, 12, "end")
# outline with hits
s.separator_text(x2 + 12, y2 + 50, "Where it was hit (side view)", x2 + PW2 - 12)
vehicle_outline(x2 + 110, y2 + 66, 230, 110, TCOL["T4"])
hit(x2 + 240, y2 + 120); s.text(x2 + 248, y2 + 124, "3rd burst, 2 rds", C.SUB, 9.5)
hit(x2 + 360, y2 + 108, False); s.text(x2 + 364, y2 + 98, "1st: behind", C.RED, 9.5)
hit(x2 + 370, y2 + 140, False); s.text(x2 + 374, y2 + 156, "2nd: behind", C.RED, 9.5)
para(x2 + 12, y2 + 200, "Both misses fell BEHIND the target's direction of travel — the burst trailed the mover.", C.AMBER, 10.5, PW2 - 24)
# tracking chart
cx2, cyc, cw2, chh = x2 + 40, y2 + 266, PW2 - 60, 150
s.separator_text(x2 + 12, cyc - 14, "Tracking error while the trigger was held (mrad)", x2 + PW2 - 12)
s.rect(cx2, cyc, cw2, chh, "#16161B", rx=3, stroke=C.BORDER)
band = 2.5; ymax = 6.0
def yv(v): return cyc + chh - v / ymax * chh
s.rect(cx2, yv(band), cw2, chh - (yv(band) - cyc), C.GREEN, op=0.10)
s.line(cx2, yv(band), cx2 + cw2, yv(band), C.GREEN, 1, dash="4 3"); s.text(cx2 + cw2 - 4, yv(band) - 4, "pass ≤ 2.5", C.GREEN, 9, "end")
for (a, b) in ((0.08, 0.22), (0.40, 0.55), (0.74, 0.92)): s.rect(cx2 + cw2 * a, cyc, cw2 * (b - a), chh, C.RED, op=0.10)
vals = [4.8, 4.6, 4.1, 3.9, 3.5, 3.6, 3.2, 3.0, 2.8, 3.1, 2.9, 2.6, 2.4, 2.2, 2.1, 1.9, 1.6, 1.5, 1.4, 1.3, 1.2]
pts = " ".join(f"{cx2 + cw2 * i / (len(vals) - 1)},{yv(v)}" for i, v in enumerate(vals))
s.raw(f"<polyline points='{pts}' fill='none' stroke='{C.TEAL}' stroke-width='1.8'/>")
for v in (0, 2, 4): s.text(cx2 - 6, yv(v) + 3, str(v), C.NOTE, 9, "end")
s.text(cx2, cyc + chh + 14, "first sight 0:00", C.NOTE, 9); s.text(cx2 + cw2, cyc + chh + 14, "12.9 s", C.NOTE, 9, "end")
s.text(cx2 + cw2 * 0.15, cyc + 14, "burst 1", C.RED, 9, "middle"); s.text(cx2 + cw2 * 0.47, cyc + 14, "burst 2", C.RED, 9, "middle")
s.text(cx2 + cw2 * 0.83, cyc + 14, "burst 3 ✓", C.GREEN, 9, "middle")
# burst table
by0 = cyc + chh + 36
s.separator_text(x2 + 12, by0, "Bursts", x2 + PW2 - 12)
s.text(x2 + 16, by0 + 28, "#", C.NOTE, 10); s.text(x2 + 40, by0 + 28, "time", C.NOTE, 10); s.text(x2 + 100, by0 + 28, "rounds", C.NOTE, 10)
s.text(x2 + 160, by0 + 28, "range", C.NOTE, 10); s.text(x2 + 220, by0 + 28, "aim error", C.NOTE, 10); s.text(x2 + 300, by0 + 28, "result", C.NOTE, 10)
for i, (t, r, rg, e, res, ok) in enumerate((("1.8 s", "5", "880 m", "4.6", "miss — behind", False), ("6.1 s", "4", "820 m", "3.0", "miss — behind", False),
                                            ("10.9 s", "4", "760 m", "1.4", "2 hits", True))):
    ry = by0 + 48 + i * 20
    s.text(x2 + 16, ry, str(i + 1), C.TXT, 10.5); s.text(x2 + 40, ry, t, C.TXT, 10.5); s.text(x2 + 100, ry, r, C.TXT, 10.5)
    s.text(x2 + 160, ry, rg, C.TXT, 10.5); s.text(x2 + 220, ry, e, C.TXT, 10.5); s.text(x2 + 300, ry, res, C.GREEN if ok else C.RED, 10.5)
    s.glyph(FA.VIDEO, x2 + PW2 - 30, ry - 11, C.TEAL, 11)
s.text(x2 + 16, by0 + 120, "Exposure used 71 % of its 18 s on the course (pass ≤ 70 % — shown, not judged here).", C.NOTE, 10)
btn(x2 + 12, y2 + PH2 - 44, 200, "Replay this target", FA.VIDEO, C.TEAL)
btn(x2 + PW2 - 140, y2 + PH2 - 44, 128, "‹ Back", None, None)

ly = y2 + PH2 + 18
s.text(x2, ly, "SPECIFIES", C.GREEN, 10.5, weight="bold")
ly = para(x2 + 66, ly, "the target's header · its outline with each hit and miss placed relative to it, a miss labelled by where it fell (behind / ahead / over / "
          "short) · the tracking chart (aim error over time, the pass band, each burst a band, red when it missed) · the burst table (time, rounds, range, aim "
          "error, result, replay) · Replay this target · Back", C.SUB, 11, PW2 - 70)
para(x2, ly + 2, "PROPOSAL: a static target or a window shows the outline and the bursts only (no tracking chart).", C.PEND, 10.5, PW2)

if __name__ == "__main__":
    out = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "docs", "designs", "training", "mockups", "fire-control-debrief.svg")
    s.save(out)
    print(os.path.abspath(out))
    if len(sys.argv) > 1: render(out, sys.argv[1], W, H)
