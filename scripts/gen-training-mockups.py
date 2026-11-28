#!/usr/bin/env python3
"""Mockups for docs/designs/training/DESIGN_Trainee_Training_And_Assessment.md §19 — the trainee station's SELF-TRAINING sequence, slice 1 (marksmanship):
log in → skill areas → the area's plan and offered scenarios → briefing → the run with the HUD indicator bars → the debrief at the end → progress and trends.
Built on scripts/mockup_kit.py (the ImGui house style; icons are FontAwesome glyphs in the colour of their meaning — R-4139).

    python3 scripts/gen-training-mockups.py      # -> docs/designs/training/mockups/training-self-training.svg (T1–T8)
                                                  #    + docs/designs/training/mockups/marksmanship-debrief.svg (T9–T10, DESIGN_Marksmanship_Training §5)

SCOPE (R-4151):
  SPECIFIES  T9 the debrief target view with Show aim (the 15-point traces) · T10 the replay gizmo (3-D target, traces, holes, bore lines, hover card).
             T1 log-in · T2 skill areas · T3 the plan + offered scenarios · T4 briefing · T5 the HUD indicator bars (icon · name · bar · value) · T6 the debrief
             (result, indicators, the target face with numbered holes, what next) · T7 progress and trends · T8 the bar's colour rule.
  CONTEXT    dashed / grey, tagged "unchanged": the 3-D view behind the HUD, the existing Player HUD elements (crosshair, ammo, the clock).
  PROPOSAL   every layout and wording; the people, ids and units are invented examples.
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mockup_kit import Svg, C, FA, text_width

# icons not in the kit's table (FontAwesome 6 solid)
HAND = 0xf256; COMPASS = 0xf14e; TO_DOT = 0xe4be; STOPWATCH = 0xf2f2; CIRCLE_DOT = 0xf192; ID_CARD = 0xf2c2; KEY = 0xf084
CHART = 0xf201; ARROW_R = 0xf061; REPEAT = 0xf363; GRAD = 0xf19d; MEDAL = 0xf5a2; WALK = 0xf554; BAN = 0xf05e; LOGOUT = 0xf2f5
TREND = 0xe098; BOOK = 0xf518; LOC_X = 0xf601; HEART = 0xf21e; LOCK_OPEN = 0xf3c1; CLIP = 0xf46c; GAUGE = 0xf624

# the indicators of slice 1: (name, icon, icon colour)
IND = {"steady": ("Steadiness", HAND, C.TEAL), "group": ("Group size", TO_DOT, C.BLUE), "score": ("Score", FA.TARGET, C.RED),
       "hits": ("Hits", CIRCLE_DOT, C.GREEN), "react": ("Reaction time", STOPWATCH, C.AMBER), "bias": ("Miss bias", COMPASS, C.VIOLET),
       "heart": ("Heart rate", HEART, C.PINK)}

W, H = 1460, 2420
s = Svg(W, H, "Trainee station — SELF-TRAINING, slice 1 marksmanship  (DESIGN_Trainee_Training_And_Assessment §19; §5, §15, §17)",
        "Full colour = SPECIFIED · grey dashed + 'unchanged' = CONTEXT · people, ids and units are invented examples.")


def ramp(t):
    """The bar colour (§17.4): t = 0 at the GOOD mark … 1 at the BAD mark — green → orange → red, continuous."""
    def mix(a, b, k):
        a = [int(a[i:i + 2], 16) for i in (1, 3, 5)]; b = [int(b[i:i + 2], 16) for i in (1, 3, 5)]
        return "#" + "".join(f"{round(a[i] + (b[i] - a[i]) * k):02X}" for i in range(3))
    t = max(0.0, min(1.0, t))
    return mix(C.GREEN, C.ORANGE, t * 2) if t < 0.5 else mix(C.ORANGE, C.RED, (t - 0.5) * 2)


def ctx(x, y, w, h, tag):
    s.rect(x, y, w, h, "none", stroke="#8A8A96", dash="4 3")
    s.text(x + w - 3, y - 3, tag, "#8A8A96", 9.5, "end")


def para(x, y, t, c, sz=11, w=650, lead=13.5):
    cur = ""
    for word in t.split(" "):
        trial = (cur + " " + word).strip()
        if cur and text_width(trial, sz) > w: s.text(x, y, cur, c, sz); y += lead; cur = word
        else: cur = trial
    s.text(x, y, cur, c, sz)
    return y + lead


def head(x, y, title, scope):
    s.text(x, y, title, "#E8E8EE", 13.5, weight="bold")
    return para(x, y + 18, scope, C.NOTE, 11, 660) + 4


def legend(x, y, specs, notes=()):
    s.text(x, y, "SPECIFIES", C.GREEN, 10.5, weight="bold"); y = para(x + 66, y, specs, C.SUB, 11, 600)
    for n in notes: y = para(x, y + 2, n, C.PEND if n.startswith("PROPOSAL") else C.NOTE, 10.5, 660)
    return y


def screen(x, y, w, h, who=True):
    """The station's full screen: a top bar (the logged-in trainee, log out) over the page."""
    s.rect(x, y, w, h, C.BG, stroke=C.BORDER)
    s.rect(x, y, w, 26, C.TITLE)
    s.glyph(FA.PERSON_RIFLE, x + 8, y + 6, C.TXT, 13); s.text(x + 28, y + 18, "HROT · Trainee station", C.TXT, 12.5)
    if who:
        s.glyph(FA.USER, x + w - 250, y + 7, C.BLUE, 12); s.text(x + w - 232, y + 18, "Pvt. Adam Král · 2nd Coy", C.SUB, 12)
        s.glyph(LOGOUT, x + w - 22, y + 7, C.GREY, 12)
    return y + 26


def bar(x, y, w, key, value_txt, t_bad, fill_good, big=False):
    """One HUD indicator (§17.4): ICON · name · bar (fills toward GOOD, coloured by where it is between Good and Bad) · value."""
    name, g, gc = IND[key]; sz = 15 if big else 12; hh = 22 if big else 16
    s.rect(x, y, w, hh + 6, "#0B0B0E", rx=3, op=0.78)
    s.glyph(g, x + 5, y + 3 + (hh - sz) / 2, gc, sz)
    s.text(x + 9 + sz + 4, y + hh - 2, name, C.TXT, 12.5 if big else 10.5)
    bx = x + (150 if big else 104); bw = w - (bx - x) - (60 if big else 44)
    s.rect(bx, y + 4, bw, hh - 2, "#26262E", rx=2)
    s.rect(bx, y + 4, bw * fill_good, hh - 2, ramp(t_bad), rx=2)
    s.text(x + w - 5, y + hh - 2, value_txt, C.TXT, 12.5 if big else 10.5, "end")


def chip(x, y, label, fg, bg):
    w = text_width(label, 11) + 14
    s.rect(x, y, w, 17, bg, rx=8); s.text(x + w / 2, y + 12.5, label, fg, 11, "middle")
    return w


def btn(x, y, w, label, g=None, gc=None, primary=False, h=28):
    s.rect(x, y, w, h, C.BTNSEL if primary else C.BTN, rx=4)
    tw = text_width(label, 13) + (20 if g else 0); tx = x + (w - tw) / 2
    if g: s.glyph(g, tx, y + (h - 13) / 2, gc, 13); tx += 20
    s.text(tx, y + h / 2 + 5, label, C.TXT, 13)


SW, SH = 680, 400
COL = (30, 750)

# ── T1 · log in ─────────────────────────────────────────────────────────────────────────────────────────────
x, y = COL[0], 70
y = head(x, y, "T1 · LOG IN — military id + PIN",
         "Scope: the station's first screen. The PIN is checked by the training service (T-15) — the station never sees a hash.")
top = screen(x, y, SW, SH, who=False)
cx = x + SW / 2
s.glyph(FA.PERSON_RIFLE, cx - 22, top + 40, C.BLUE, 44)
s.text(cx, top + 118, "Self-training", C.TXT, 20, "middle")
s.text(cx, top + 140, "Log in with your military id and PIN", C.SUB, 12, "middle")
fx = cx - 140
s.glyph(ID_CARD, fx, top + 168, C.BLUE, 13); s.text(fx + 20, top + 180, "Military id", C.TXT, 12.5)
s.field(fx, top + 188, 280, "CZ-104-88213")
s.glyph(KEY, fx, top + 222, C.AMBER, 13); s.text(fx + 20, top + 234, "PIN", C.TXT, 12.5)
s.field(fx, top + 242, 280, "• • • • • •")
btn(fx, top + 280, 280, "Log in", ARROW_R, C.TXT, primary=True)
s.rect(fx, top + 322, 280, 40, C.ERRROW, rx=3); s.glyph(FA.WARNING, fx + 8, top + 328, C.ERR, 12)
s.text(fx + 28, top + 340, "Wrong PIN — 3 tries left before the", C.TXT, 11.5); s.text(fx + 28, top + 355, "account locks for 15 minutes.", C.TXT, 11.5)
y = legend(x, y + SH + 14, "military id + PIN fields with their icons · Log in · a wrong PIN says how many tries are left before the lock (T-2)",
           ["⭐ The error box shows only after a failed try; a locked account says until when. A forgotten PIN is reset by the instructor.",
            "PROPOSAL: the PIN is shown masked; Enter logs in."])

# ── T2 · skill areas ────────────────────────────────────────────────────────────────────────────────────────
x, y = COL[1], 70
y = head(x, y, "T2 · SKILL AREAS — what I hold, how ready I am, what to do next",
         "Scope: the home page after log-in: one card per skill area of his plan. Slice 1 has one area; the others show as they arrive.")
top = screen(x, y, SW, SH)
s.text(x + 16, top + 30, "Your skill areas", C.TXT, 16)
cards = [("Marksmanship — rifle", FA.PERSON_RIFLE, C.RED, "Level 1 · Basic", 0.62, "nearly ready for Qualified", "Field fire (M-4)", True),
         ("Observation and reporting", FA.BINOCULARS, C.TEAL, "not started", 0.0, "unlocks after Marksmanship 1", "", False),
         ("Drone operation", 0xf03d, C.BLUE, "not started", 0.0, "unlocks after Observation 1", "", False)]
cy = top + 46
for name, g, gc, lvl, prof, ready, nxt, live in cards:
    s.rect(x + 16, cy, SW - 32, 86, C.SECTION if live else C.NEUTRAL, rx=5, op=1 if live else 0.6)
    s.glyph(g, x + 30, cy + 14, gc, 26, op=1 if live else 0.45)
    s.text(x + 72, cy + 28, name, C.TXT if live else C.DIS, 15)
    if live:
        chip(x + 72, cy + 38, lvl, "#0F0F0F", C.GREEN)
        s.text(x + 72, cy + 76, "Proficiency", C.SUB, 11.5)
        s.rect(x + 150, cy + 66, 180, 12, "#26262E", rx=2); s.rect(x + 150, cy + 66, 180 * prof, 12, ramp(1 - prof), rx=2)
        s.text(x + 340, cy + 77, ready, C.SUB, 11.5)
        s.glyph(FA.STAR, x + SW - 258, cy + 18, C.AMBER, 12); s.text(x + SW - 240, cy + 29, "Next: " + nxt, C.TXT, 12)
        btn(x + SW - 160, cy + 56, 128, "Train", ARROW_R, C.TXT, primary=True)
    else:
        s.glyph(FA.LOCK, x + 72, cy + 44, C.DIS, 12); s.text(x + 90, cy + 55, lvl + " · " + ready, C.DIS, 12)
    cy += 94
s.glyph(CHART, x + 16, top + SH - 62, C.BLUE, 13); s.text(x + 36, top + SH - 51, "My progress", C.INFO, 12.5)
y = legend(x, y + SH + 14, "one card per area: icon, name, the level held (badge), proficiency bar (same colour rule as the HUD), how ready for the next level, the recommended next scenario, Train · locked areas with the unlock rule · My progress",
           ["⭐ \"Next\" is the recommender's first pick (§6) — the same list T3 marks with a star."])

# ── T3 · the plan and the offered scenarios ─────────────────────────────────────────────────────────────────
x, y = COL[0], 650
y = head(x, y, "T3 · MARKSMANSHIP — the plan, the offered scenarios, the locked ones",
         "Scope: the area page: the plan's parts (levels) with their steps; each step's kind, best result, attempts; locked steps say why.")
top = screen(x, y, SW, SH)
s.glyph(FA.PERSON_RIFLE, x + 16, top + 14, C.RED, 16); s.text(x + 40, top + 30, "Marksmanship — rifle", C.TXT, 16)
chip(x + 230, top + 17, "Level 1 · Basic", "#0F0F0F", C.GREEN)
rows = [("#", "Level 1 — Basic", LOCK_OPEN, C.GREEN),
        ("M-1", "Grouping 25 m", "T", "best 4.1 cm · 5 attempts", "ok", False),
        ("M-2", "Known distance 100 m", "T", "best 83 / 100 · 2 attempts", "ok", False),
        ("M-3", "Basic check", "R", "GO · 21 Nov", "go", False),
        ("#", "Level 2 — Qualified", LOCK_OPEN, C.GREEN),
        ("M-4", "Field fire 50–300 m", "T", "not tried", "new", True),
        ("M-5", "Positions", "T", "not tried", "new", False),
        ("M-6", "Qualification", "R", "locked — proficiency in M-4 and M-5 first", "lock", False),
        ("#", "Level 3 — Advanced", FA.LOCK, C.DIS)]
ry = top + 48
for r in rows:
    if r[0] == "#":
        s.header(x + 16, ry, SW - 32, r[1], r[2], r[3]); ry += 26; continue
    sid, name, kind, res, st, rec = r
    if rec: s.rect(x + 16, ry - 2, SW - 32, 24, "#2C3A52", rx=2)
    s.text(x + 34, ry + 14, sid, C.DIS, 11.5)
    kg, kc, kl = (GRAD, C.BLUE, "Training") if kind == "T" else (CLIP, C.AMBER, "Rehearsal")
    s.glyph(kg, x + 72, ry + 3, kc, 12); s.text(x + 90, ry + 14, kl, kc, 11.5)
    s.text(x + 170, ry + 14, name, C.TXT if st != "lock" else C.DIS, 13)
    resc = {"ok": C.SUB, "go": C.GREEN, "new": C.NOTE, "lock": C.DIS}[st]
    if st == "go": s.glyph(FA.CIRCLE_CHECK, x + 340, ry + 3, C.GREEN, 12)
    if st == "lock": s.glyph(FA.LOCK, x + 340, ry + 3, C.DIS, 12)
    s.text(x + 358, ry + 14, res, resc, 11.5)
    if rec: s.glyph(FA.STAR, x + SW - 40, ry + 3, C.AMBER, 13)
    ry += 25
btn(x + SW - 196, top + SH - 66, 180, "Open briefing", BOOK, C.TXT, primary=True)
s.text(x + 16, top + SH - 74, "★ recommended: the next step whose unlock you meet, weakest skill first", C.NOTE, 11)
y = legend(x, y + SH + 14, "the parts as collapsing headers (open lock = unlocked) · per step: id, kind icon + word (Training blue / Rehearsal amber), name, best result or GO, attempts · locked steps say what unlocks them · ★ the recommendation · Open briefing for the selected row",
           ["⭐ Repeating a step is always allowed and accumulates nothing (T-5); \"best\" is shown, the proficiency uses the recent results.",
            "PROPOSAL: one click selects, a double click opens the briefing."])

# ── T4 · briefing ───────────────────────────────────────────────────────────────────────────────────────────
x, y = COL[1], 650
y = head(x, y, "T4 · BRIEFING — what happens, how I am judged, what I will see",
         "Scope: the automatic briefing before the run (the Player's briefing, DESIGN_Player_HUD_And_Debrief §10), with the assessment added.")
top = screen(x, y, SW, SH)
s.rect(x + 16, top + 14, 240, 135, "#2B3324", stroke=C.BORDER)                     # preview.jpg
for i, d in enumerate((40, 80, 120)):
    s.rect(x + 40 + i * 70, top + 60 - i * 8, 18 - i * 3, 34 - i * 6, "#D8C9A8")
s.text(x + 136, top + 142, "preview.jpg", "#8A8A96", 10, "middle")
s.glyph(GRAD, x + 272, top + 18, C.BLUE, 13); s.text(x + 292, top + 30, "Training · Level 2 · M-4", C.INFO, 12)
s.text(x + 272, top + 54, "Field fire 50–300 m", C.TXT, 17)
para(x + 272, top + 76, "Single silhouettes pop up at 50 to 300 m for 5–10 s each, in a random order. Fire one aimed round at each. You lie prone.", C.SUB, 12, 390, 15)
s.separator_text(x + 16, top + 160, "How you are judged", x + SW - 16)
judge = [("hits", "Hits", "pass 14 of 20"), ("react", "Reaction time", "pass under 4.0 s"), ("steady", "Steadiness", "shown on your HUD")]
jy = top + 186
for k, n, p in judge:
    _, g, gc = IND[k]; s.glyph(g, x + 24, jy, gc, 13); s.text(x + 46, jy + 12, n, C.TXT, 12.5); s.text(x + 200, jy + 12, p, C.SUB, 12); jy += 22
s.separator_text(x + 16, top + 256, "Rules", x + SW - 16)
s.text(x + 24, top + 290, "20 rounds · no time limit · safety on until the range is clear", C.SUB, 12)
s.text(x + 24, top + 310, "Your weapon: the crosshair (no replica connected)", C.NOTE, 11.5)
btn(x + 16, top + SH - 66, 120, "Back")
btn(x + SW - 196, top + SH - 66, 180, "Start", FA.PLAY, C.GREEN, primary=True)
y = legend(x, y + SH + 14, "the scenario's picture, kind + level + id, title, the What text · How you are judged: each indicator with ITS icon and pass mark, or \"shown on your HUD\" · the rules (rounds, time) · which weapon input is live · Back / Start",
           ["⭐ A rehearsal briefing shows the same, with the line \"this is a check — no HUD indicators\" (T-7)."])

# ── T5 · the run — the HUD indicator bars ───────────────────────────────────────────────────────────────────
x, y = COL[0], 1230
y = head(x, y, "T5 · THE RUN — the HUD indicator bars (icon · name · bar · value)",
         "Scope: the stacked bars at the top-left of the Player HUD while he trains; the instructor can turn each one on or off (T-7).")
s.rect(x, y, SW, SH, "#6F8FB0")                                                     # the 3-D view (context)
s.rect(x, y + SH * 0.48, SW, SH * 0.52, "#6B7F4A")
for i, (dx, sz) in enumerate(((0.22, 30), (0.47, 18), (0.70, 11))):
    s.rect(x + SW * dx, y + SH * 0.48 - sz * 1.6, sz, sz * 1.6, "#D8C9A8")
ctx(x + 4, y + 4, SW - 8, SH - 8, "unchanged — the 3-D view")
cxh, cyh = x + SW * 0.47 + 9, y + SH * 0.48 - 14
s.line(cxh - 14, cyh, cxh - 4, cyh, "#FFFFFF", 1.5); s.line(cxh + 4, cyh, cxh + 14, cyh, "#FFFFFF", 1.5)
s.line(cxh, cyh - 14, cxh, cyh - 4, "#FFFFFF", 1.5); s.line(cxh, cyh + 4, cxh, cyh + 14, "#FFFFFF", 1.5)
s.rect(x + SW - 150, y + SH - 58, 136, 44, "#0B0B0E", rx=3, op=0.7); s.text(x + SW - 82, y + SH - 30, "13 / 20 rounds", C.TXT, 13, "middle")
ctx(x + SW - 154, y + SH - 62, 144, 52, "unchanged — ammo")
bx, by = x + 14, y + 14
bar(bx, by, 270, "steady", "0.6 mil", 0.15, 0.85)
bar(bx, by + 24, 270, "hits", "9 / 12", 0.45, 0.75)
bar(bx, by + 48, 270, "react", "3.6 s", 0.8, 0.30)
s.callout(bx + 272, by + 10, x + 330, y + 120, ["each bar: its ICON (what it measures),", "the name, the fill toward GOOD,", "the colour by how good, the value"])
y = legend(x, y + SH + 14, "a column of bars top-left, over the view · per bar: the indicator's own icon in its colour, name, a bar that fills toward the good side and takes the ramp colour (T8), the value with its unit",
           ["⭐ Only the scenario's hudIndicators show, and only while the instructor has them on; a rehearsal shows none by default.",
            "PROPOSAL: top-left, 270 px wide, 3–5 bars; the crosshair adapter's crosshair is the existing Player crosshair."])

# ── T6 · the debrief ────────────────────────────────────────────────────────────────────────────────────────
x, y = COL[1], 1230
y = head(x, y, "T6 · DEBRIEF — at the end of EVERY scenario: the result, the indicators, the target, what next",
         "Scope: the page shown when the run ends (T-1); the attempt is recorded before it shows (T-14).")
top = screen(x, y, SW, SH)
s.rect(x + 16, top + 12, 210, 56, "#1E3A24", rx=5); s.glyph(FA.CIRCLE_CHECK, x + 28, top + 26, C.GREEN, 26)
s.text(x + 64, top + 36, "GO", C.GREEN, 20, weight="bold"); s.text(x + 64, top + 56, "14 of 20 hits · score 71", C.SUB, 12)
s.text(x + 244, top + 32, "Field fire 50–300 m · Training · attempt 1", C.TXT, 13)
s.text(x + 244, top + 52, "Proficiency 0.62 → 0.68 · nearly ready for Qualified", C.SUB, 12)
s.separator_text(x + 16, top + 78, "Indicators", x + 380)
rowsI = [("hits", "14 / 20", "≥ 14", 0.45, 0.70, True), ("react", "3.6 s", "< 4.0 s", 0.7, 0.35, True), ("steady", "0.6 mil", "—", 0.15, 0.85, None),
         ("bias", "low-left", "—", 0.55, 0.5, None), ("group", "—", "—", 0, 0, None)]
iy = top + 102
for k, v, p, tb, fg, ok in rowsI[:4]:
    name, g, gc = IND[k]
    s.glyph(g, x + 22, iy, gc, 13); s.text(x + 42, iy + 12, name, C.TXT, 12)
    s.rect(x + 150, iy + 2, 110, 11, "#26262E", rx=2); s.rect(x + 150, iy + 2, 110 * fg, 11, ramp(tb), rx=2)
    s.text(x + 266, iy + 12, v, C.TXT, 12)
    if ok is True: s.glyph(FA.CHECK, x + 352, iy + 1, C.GREEN, 11)
    s.text(x + 345, iy + 12, p, C.NOTE, 10.5, "end") if p != "—" else None
    iy += 22
s.text(x + 22, iy + 14, "By range (m):  50 4/4 · 100 3/4 · 150 3/3 · 200 2/3 · 250 1/3 · 300 1/3", C.SUB, 10.5)
# target face with numbered holes
tx0, ty0 = x + 400, top + 80
s.separator_text(tx0, ty0 - 2, "Your hits — 250 m target", x + SW - 16)
s.rect(tx0 + 40, ty0 + 24, 170, 204, "#D8C9A8", rx=4)
s.raw(f"<circle cx='{tx0+125}' cy='{ty0+62}' r='20' fill='#3A3A3A'/>"); s.raw(f"<path d='M{tx0+82} {ty0+92} q43 -18 86 0 l10 130 h-106 z' fill='#3A3A3A'/>")
s.raw(f"<ellipse cx='{tx0+125}' cy='{ty0+128}' rx='26' ry='32' fill='none' stroke='#D8C9A8' stroke-width='1.4'/>")
for n, (hx, hy, on) in enumerate(((112, 140, True), (98, 196, False), (164, 174, False)), 1):
    s.raw(f"<circle cx='{tx0+hx}' cy='{ty0+hy}' r='4' fill='{'#FFFFFF' if on else '#E65555'}' stroke='#000' stroke-width='1'/>")
    s.text(tx0 + hx + 7, ty0 + hy - 4, str(n), "#000", 10.5, weight="bold")
s.raw(f"<path d='M{tx0+125} {ty0+128} L{tx0+108} {ty0+160}' stroke='{C.VIOLET}' stroke-width='2' marker-end='none'/>")
s.glyph(COMPASS, tx0 + 214, ty0 + 150, C.VIOLET, 12); s.text(tx0 + 230, ty0 + 162, "low-left", C.SUB, 11)
s.text(tx0 + 125, ty0 + 246, "◀ 4 of 6 targets ▶", C.INFO, 11.5, "middle")
s.separator_text(x + 16, top + 270, "What next", x + 380)
s.glyph(FA.STAR, x + 22, top + 296, C.AMBER, 12); s.text(x + 40, top + 307, "Positions (M-5) — your 250–300 m hits need steadier holds", C.TXT, 12)
btn(x + 16, top + SH - 66, 120, "Repeat", REPEAT, C.BLUE)
btn(x + 146, top + SH - 66, 150, "Watch replay", 0xf03d, C.TEAL)
btn(x + SW - 196, top + SH - 66, 180, "Next: Positions", ARROW_R, C.TXT, primary=True)
y = legend(x, y + SH + 14, "the verdict (GO / NO-GO / Aborted) with hits and score · the attempt line and the proficiency change · the indicator table (icon, name, bar in the ramp colour, value, pass mark ✓) · the result by range · each TARGET's face with its holes numbered in firing order (white = scoring, red = miss), the miss-bias arrow · What next with the reason · Repeat / Watch replay / Next",
           ["⭐ The holes are the target's HitMarks (§17 T-21); ◀ ▶ steps through the targets. Watch replay opens this run's recording at the first shot.",
            "⭐ NO-GO uses the same page in red with the failed rows first; Aborted records no proficiency (T-1)."])

# ── T7 · progress and trends ────────────────────────────────────────────────────────────────────────────────
x, y = COL[0], 1810
y = head(x, y, "T7 · MY PROGRESS — level, proficiency trend, each indicator's trend against its pass mark",
         "Scope: the trainee's own statistics (§10): only himself; the instructor's unit views are the service's web app.")
top = screen(x, y, SW, SH)
s.glyph(FA.PERSON_RIFLE, x + 16, top + 14, C.RED, 16); s.text(x + 40, top + 30, "Marksmanship — rifle · progress", C.TXT, 16)
s.separator_text(x + 16, top + 44, "Proficiency (weekly)", x + SW - 16)
gx, gy, gw, gh = x + 40, top + 70, SW - 80, 110
s.rect(gx, gy, gw, gh, "#15151A"); s.line(gx, gy + gh * 0.3, gx + gw, gy + gh * 0.3, C.GREEN, 1, "4 3")
s.text(gx + gw - 4, gy + gh * 0.3 - 4, "ready for the next level", C.GREEN, 10, "end")
pts = [0.15, 0.22, 0.35, 0.33, 0.44, 0.52, 0.55, 0.62, 0.68]
path = " ".join(f"{'M' if i == 0 else 'L'}{gx + 10 + i * (gw - 20) / (len(pts) - 1):.0f} {gy + gh - 8 - v * (gh - 16):.0f}" for i, v in enumerate(pts))
s.raw(f"<path d='{path}' stroke='{C.BLUE}' stroke-width='2' fill='none'/>")
s.glyph(MEDAL, gx + 10 + 6 * (gw - 20) / 8 - 6, gy + gh - 8 - 0.55 * (gh - 16) - 22, C.AMBER, 13)
s.text(gx, gy + gh + 14, "Oct 6", C.NOTE, 10.5); s.text(gx + gw, gy + gh + 14, "Nov 28", C.NOTE, 10.5, "end")
s.separator_text(x + 16, top + 206, "Indicators", x + SW - 16)
trends = [("steady", "0.6 mil", "improving", [0.4, 0.5, 0.55, 0.7, 0.8]), ("group", "4.1 cm", "improving", [0.3, 0.45, 0.6, 0.65, 0.72]),
          ("react", "3.6 s", "steady", [0.5, 0.52, 0.48, 0.55, 0.55]), ("bias", "low-left", "persistent", [0.4, 0.42, 0.4, 0.45, 0.42])]
ty = top + 230
for k, v, word, sp in trends:
    name, g, gc = IND[k]
    s.glyph(g, x + 24, ty, gc, 13); s.text(x + 46, ty + 12, name, C.TXT, 12.5)
    sx0 = x + 190
    sp_path = " ".join(f"{'M' if i == 0 else 'L'}{sx0 + i * 30} {ty + 14 - q * 14:.0f}" for i, q in enumerate(sp))
    s.raw(f"<path d='{sp_path}' stroke='{ramp(1 - sp[-1])}' stroke-width='2' fill='none'/>")
    s.text(x + 340, ty + 12, v, C.TXT, 12); s.text(x + 440, ty + 12, word, C.SUB, 12)
    if word == "persistent": s.glyph(FA.WARNING, x + 520, ty, C.AMBER, 12)
    ty += 24
s.text(x + 16, top + SH - 38, "M-3 Basic check GO on 21 Nov (medal) · 12 attempts · last practised today", C.NOTE, 11)
y = legend(x, y + SH + 14, "the weekly proficiency curve with the ready line and a medal where a level was proven · per indicator: icon, name, a sparkline in the ramp colour of its latest value, the latest value, a trend word (improving / steady / worse / persistent ⚠)",
           ["⭐ Every number is derived from his attempts (§10, T-9) — the same recency-weighted measure that decides \"ready\"."])

# ── T8 · the bar's colour rule ──────────────────────────────────────────────────────────────────────────────
x, y = COL[1], 1810
y = head(x, y, "T8 · THE BAR — anatomy and the colour rule (§17.4)",
         "Scope: one HUD indicator bar, large, in its three bands; the same bar draws the debrief rows and the T2 proficiency.")
s.rect(x, y, SW, SH, "#15151A", stroke=C.BORDER)
bar(x + 30, y + 30, 520, "steady", "0.4 mil", 0.05, 0.95, big=True)
bar(x + 30, y + 70, 520, "steady", "1.1 mil", 0.5, 0.5, big=True)
bar(x + 30, y + 110, 520, "steady", "1.9 mil", 0.95, 0.08, big=True)
s.text(x + 560, y + 50, "good", C.GREEN, 12); s.text(x + 560, y + 90, "middling", C.ORANGE, 12); s.text(x + 560, y + 130, "bad", C.RED, 12)
rx0, ry0 = x + 30, y + 176
for i in range(100):
    s.rect(rx0 + i * 5.2, ry0, 5.4, 18, ramp(i / 99))
s.text(rx0, ry0 + 34, "Good mark", C.GREEN, 11.5); s.text(rx0 + 260, ry0 + 34, "pass mark (between)", C.ORANGE, 11.5, "middle"); s.text(rx0 + 520, ry0 + 34, "Bad mark", C.RED, 11.5, "end")
s.separator_text(x + 30, y + 236, "The icons of slice 1", x + SW - 30)
iy = y + 262
for i, k in enumerate(("steady", "group", "score", "hits", "react", "bias", "heart")):
    name, g, gc = IND[k]; cx2 = x + 40 + (i % 4) * 158; cy2 = iy + (i // 4) * 30
    s.glyph(g, cx2, cy2, gc, 14); s.text(cx2 + 22, cy2 + 12, name, C.TXT, 12)
s.note(x + 30, y + SH - 50, ["The fill always grows toward GOOD (a steadier hold = fuller and greener), whether lower or higher is better.",
                             "The colour is a continuous ramp of where the value lies between the indicator's Good and Bad marks."])
y = legend(x, y + SH + 14, "ICON (the indicator's own, in its colour) · name · bar · value with unit · the green → orange → red ramp between Good and Bad · the slice-1 icon set",
           ["⭐ Indicator gains Good and Bad (§17.4) and an icon name (TKB / the scenario's assessment, defaulted per indicator kind)."])


OUT_DIR = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "docs", "designs", "training", "mockups")
os.makedirs(OUT_DIR, exist_ok=True)
s.save(os.path.join(OUT_DIR, "training-self-training.svg"))

# ══ the MARKSMANSHIP sheet (DESIGN_Marksmanship_Training.md §5) — the type's own panels ══════════════════════════════════════
s = Svg(W, 650, "Marksmanship — the debrief body and the replay gizmo  (DESIGN_Marksmanship_Training §3–§5)",
        "Full colour = SPECIFIED · grey dashed + 'unchanged' = CONTEXT · people, ids and units are invented examples.")

# ── T9 · the debrief's target view with Show aim ───────────────────────────────────────────────────────────
x, y = COL[0], 70
y = head(x, y, "T9 · DEBRIEF ▸ the target view with SHOW AIM — each shot's aim trace on the face (§3, §5)",
         "Scope: the marksmanship debrief body's target view (T6, right half), enlarged, with the trace toggle on and one shot selected.")
top = screen(x, y, SW, SH)
s.separator_text(x + 16, top + 8, "Your hits — 25 m round target · string 2", x + SW - 16)
s.checkbox(x + 20, top + 34, True); s.text(x + 46, top + 48, "Show aim", C.TXT, 12.5)
s.checkbox(x + 130, top + 34, True); s.text(x + 156, top + 48, "Group circle", C.TXT, 12.5)
fx, fy, fr = x + 205, top + 215, 520                                          # the face: 10 rings, ZOOMED to the group
s.raw(f"<clipPath id='t9clip'><rect x='{x + 20}' y='{top + 62}' width='360' height='300' rx='4'/></clipPath><g clip-path='url(#t9clip)'>")
s.rect(x + 20, top + 62, 360, 300, '#E8E2D0')
for k in range(10, 0, -1):
    rr = fr * k / 10
    s.raw(f"<circle cx='{fx}' cy='{fy}' r='{rr:.1f}' fill='{'#1A1A1A' if k <= 4 else '#E8E2D0'}' stroke='{'#E8E2D0' if k <= 4 else '#1A1A1A'}' stroke-width='0.8'/>")
import math
shots = [(-42, 30, -1.2, 0.0), (18, 66, 0.6, 1.2), (54, -18, 2.0, -0.4), (-12, -48, -0.2, -2.0), (72, 42, 0.4, 2.4)]
for n, (hx, hy, dx, dy) in enumerate(shots, 1):
    sel = n == 3
    pts = []
    for i in range(15):
        t = (i - 7) / 7.0
        wob = 26 * math.sin(i * 1.7 + n) * (1 - 0.7 * (t > 0)) * abs(t) ** 0.6
        pts.append((fx + hx + wob + (dx * 22 if t > 0 else 0) * t, fy + hy + 20 * math.cos(i * 1.3 + n) * abs(t) ** 0.6 + (dy * 22 if t > 0 else 0) * t))
    before = " ".join(f"{'M' if i == 0 else 'L'}{px:.0f} {py:.0f}" for i, (px, py) in enumerate(pts[:8]))
    after = " ".join(f"{'M' if i == 0 else 'L'}{px:.0f} {py:.0f}" for i, (px, py) in enumerate(pts[7:]))
    op = 1 if sel else 0.45
    s.raw(f"<path d='{before}' stroke='{C.BLUE}' stroke-width='{2.2 if sel else 1.3}' fill='none' opacity='{op}'/>")
    s.raw(f"<path d='{after}' stroke='#B8B8C4' stroke-width='{2 if sel else 1.1}' fill='none' stroke-dasharray='3 2' opacity='{op}'/>")
    if sel:
        for (px, py) in pts: s.raw(f"<circle cx='{px:.0f}' cy='{py:.0f}' r='2.2' fill='{C.BLUE}'/>")
    hx2, hy2 = pts[7]
    s.raw(f"<circle cx='{hx2:.0f}' cy='{hy2:.0f}' r='{6 if sel else 5}' fill='#FFFFFF' stroke='{C.AMBER if sel else '#000'}' stroke-width='{2 if sel else 1}'/>")
    s.text(hx2 + 8, hy2 - 6, str(n), C.AMBER if sel else "#FFFFFF", 11.5, weight="bold")
s.raw(f"<circle cx='{fx + 18}' cy='{fy + 14}' r='100' fill='none' stroke='{C.GREEN}' stroke-width='1.6' stroke-dasharray='5 3'/>")
s.raw(f"<path d='M{fx + 12} {fy + 14} h12 M{fx + 18} {fy + 8} v12' stroke='{C.GREEN}' stroke-width='1.8'/>")
s.raw('</g>')
s.rect(x + 20, top + 62, 360, 300, 'none', stroke=C.BORDER, rx=4)
s.text(x + 26, top + 356, 'zoomed to the group · scroll to zoom, drag to pan', '#9A9AA6', 10.5)
px0 = x + 390
s.rect(px0, top + 70, 274, 230, C.SECTION, rx=4)
s.text(px0 + 12, top + 92, "Shot 3", C.AMBER, 14, weight="bold"); s.text(px0 + 262, top + 92, "ring 8 · 8 pts", C.TXT, 12, "end")
rows3 = [("steady", "1.4 mil — unsteady before the press"), ("react", "—  (static target)"), ("bias", "pulled right after the press")]
ry3 = top + 108
for k, v in rows3:
    nm, g, gc = IND[k]; s.glyph(g, px0 + 12, ry3, gc, 12); s.text(px0 + 30, ry3 + 11, v, C.SUB, 11.5); ry3 += 22
s.line(px0 + 12, ry3 + 6, px0 + 262, ry3 + 6)
s.raw(f"<path d='M{px0 + 14} {ry3 + 24} h22' stroke='{C.BLUE}' stroke-width='2'/>"); s.text(px0 + 42, ry3 + 28, "1 s before the shot", C.SUB, 11.5)
s.raw(f"<path d='M{px0 + 14} {ry3 + 44} h22' stroke='#B8B8C4' stroke-width='2' stroke-dasharray='3 2'/>"); s.text(px0 + 42, ry3 + 48, "1 s after (the follow-through)", C.SUB, 11.5)
s.raw(f"<circle cx='{px0 + 25}' cy='{ry3 + 64}' r='9' fill='none' stroke='{C.GREEN}' stroke-width='1.6' stroke-dasharray='4 2'/>"); s.text(px0 + 42, ry3 + 68, "group 3.4 cm · centre + cross", C.SUB, 11.5)
s.text(px0 + 137, top + 318, "◀ shot 3 of 5 ▶     ◀ string 2 of 3 ▶", C.INFO, 11.5, "middle")
y = legend(x, y + SH + 14, "Show aim and Group circle toggles · the face with its rings · per shot: the 15-point trace (solid blue = the second BEFORE, dashed grey = the second AFTER), the hole numbered in firing order · the selected shot full strength with its points, the others faded · the group circle and its centre · the shot card: ring and points, steadiness, reaction, the follow-through, the legend · ◀ ▶ through shots and strings",
           ["⭐ A miss shows its trace on the target it passed closest to, the 'hole' drawn hollow where the line crossed the face's plane (T-34).",
            "PROPOSAL: clicking a hole selects it; the trace's last point before the hole is the shot itself (point 8)."])

# ── T10 · replay — the AimedShot gizmo in 3-D ──────────────────────────────────────────────────────────────
x, y = COL[1], 70
y = head(x, y, "T10 · REPLAY — the AimedShot gizmo: traces and holes on the targets, the bore lines, a hover card (§4, in DAR)",
         "Scope: the 3-D layer drawn in the debrief's replay — During Action Review (T-45) — and for an instructor live; never for the trainee during the run (T-38).")
s.rect(x, y, SW, SH, "#6F8FB0"); s.rect(x, y + SH * 0.42, SW, SH * 0.58, "#6B7F4A")
ctx(x + 4, y + 4, SW - 8, SH - 8, "unchanged — the 3-D view")
lx = x + 120; ly = y + SH - 30
s.raw(f"<path d='M{x + 80} {ly} L{x + 330} {y + SH * 0.42 + 6} M{x + 300} {ly} L{x + 420} {y + SH * 0.42 + 6} M{x + 520} {ly} L{x + 510} {y + SH * 0.42 + 6}' stroke='#C8C8A0' stroke-width='1' opacity='0.5'/>")
s.raw(f"<path d='M{x + 120} {ly - 30} L{x + 370} {y + 150}' stroke='{C.AMBER}' stroke-width='1.6' stroke-dasharray='6 4'/>")
s.rect(x + 100, ly - 46, 34, 22, "#3A4A2A", rx=3); s.glyph(FA.PERSON_RIFLE, x + 108, ly - 43, C.BLUE, 15)
tx1, ty1 = x + 330, y + 100
s.rect(tx1, ty1, 80, 104, "#D8C9A8", rx=2)
s.raw(f"<circle cx='{tx1 + 40}' cy='{ty1 + 22}' r='11' fill='#3A3A3A'/><path d='M{tx1 + 18} {ty1 + 38} q22 -9 44 0 l5 62 h-54 z' fill='#3A3A3A'/>")
trace = [(tx1 + 30, ty1 + 74), (tx1 + 36, ty1 + 66), (tx1 + 33, ty1 + 60), (tx1 + 41, ty1 + 56), (tx1 + 38, ty1 + 52), (tx1 + 44, ty1 + 50), (tx1 + 40, ty1 + 54), (tx1 + 42, ty1 + 52)]
s.raw("<path d='" + " ".join(f"{'M' if i == 0 else 'L'}{a} {b}" for i, (a, b) in enumerate(trace)) + f"' stroke='{C.BLUE}' stroke-width='2' fill='none'/>")
s.raw(f"<path d='M{tx1 + 42} {ty1 + 52} L{tx1 + 48} {ty1 + 46} L{tx1 + 52} {ty1 + 40}' stroke='#E0E0E8' stroke-width='1.6' stroke-dasharray='3 2' fill='none'/>")
for n, (a, b) in enumerate(((tx1 + 42, ty1 + 52), (tx1 + 30, ty1 + 80)), 1):
    s.raw(f"<circle cx='{a}' cy='{b}' r='4' fill='#FFFFFF' stroke='#000' stroke-width='1'/>"); s.text(a + 6, b - 4, str(n), "#000", 10, weight="bold")
tx2, ty2 = x + 490, y + 150
s.rect(tx2, ty2, 40, 52, "#D8C9A8", rx=1)
s.raw(f"<circle cx='{tx2 + 20}' cy='{ty2 + 11}' r='6' fill='#3A3A3A'/><path d='M{tx2 + 9} {ty2 + 19} q11 -5 22 0 l3 31 h-28 z' fill='#3A3A3A'/>")
s.raw(f"<path d='M{tx2 + 6} {ty2 + 40} L{tx2 + 12} {ty2 + 34} L{tx2 + 8} {ty2 + 30} L{tx2 + 3} {ty2 + 28}' stroke='{C.BLUE}' stroke-width='1.6' fill='none'/>")
s.raw(f"<circle cx='{tx2 + 3}' cy='{ty2 + 28}' r='3.5' fill='none' stroke='{C.RED}' stroke-width='1.6'/>")
s.tooltip(x + 420, y + 230, 236, ["Shot 1 · Pvt. Adam Král · 100 m", "hit · centre chest · 5 pts", "steadiness 0.7 mil · reaction 2.1 s", "fired 00:03:41.2"])
s.rect(x + 14, y + 14, 214, 70, "#0B0B0E", rx=3, op=0.8)
s.text(x + 24, y + 32, "Layers", C.SUB, 11.5)
s.checkbox(x + 24, y + 40, True); s.glyph(FA.TARGET, x + 50, y + 42, C.RED, 12); s.text(x + 68, y + 54, "Training — aim and hits", C.TXT, 12)
s.checkbox(x + 24, y + 62, False); s.text(x + 50, y + 76, "Fire traces (debug)", C.DIS, 12)
s.callout(x + 372, y + 130, x + 440, y + 92, ["the trace up to the shot (blue),", "the follow-through (dashed),", "the holes numbered"])
s.callout(x + 240, y + 260, x + 160, y + 310, ["the bore line: muzzle → face"])
s.callout(x + 495, y + 178, x + 560, y + 128, ["a miss: hollow red ring", "where the line crossed"])
y = legend(x, y + SH + 14, "the Training layer toggle · on every target face: each shot's trace (blue before, dashed after), the holes numbered (a miss as a hollow red ring where the line crossed the face's plane) · the selected / hovered shot's bore line from the muzzle to the face · the hover card: shot, shooter, range, zone and points, steadiness, reaction, time · shots up to the replay's current time only",
           ["⭐ It reads the recorded AimedShot entities (T-37) — the same records the debrief and the measures read.",
            "⭐ A bore line for the HOVERED shot only (T-85); the layer sits beside the existing Fire traces toggle. Holes are drawn from the AimedShots (T-75)."])

s.save(os.path.join(OUT_DIR, "marksmanship-debrief.svg"))
print(OUT_DIR)
