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
s.rect(x + SW - 190, y + 14, 176, 26, "#1F3A5F", rx=3); s.glyph(FA.XMARK, x + SW - 182, y + 19, C.TXT, 12); s.text(x + SW - 162, y + 31, "Esc — give up the run", C.TXT, 12)   # ⭐ CE-6685 — self-training only
bx, by = x + 14, y + 14
bar(bx, by, 270, "steady", "0.6 mil", 0.15, 0.85)
bar(bx, by + 24, 270, "hits", "9 / 12", 0.45, 0.75)
bar(bx, by + 48, 270, "react", "3.6 s", 0.8, 0.30)
s.callout(bx + 272, by + 10, x + 330, y + 120, ["each bar: its ICON (what it measures),", "the name, the fill toward GOOD,", "the colour by how good, the value"])
y = legend(x, y + SH + 14, "self-training: Esc gives up (said at the top right) · a column of bars top-left, over the view · per bar: the indicator's own icon in its colour, name, a bar that fills toward the good side and takes the ramp colour (T8), the value with its unit",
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

# ══ the ENGAGEMENT + LANE sheet (DESIGN_Marksmanship_Training.md §8, §9) ═══════════════════════════════════════════════════
s = Svg(W, 1300, "Marksmanship — the ENGAGEMENT debrief and the shooting LANE  (DESIGN_Marksmanship_Training §8, §9)",
        "Full colour = SPECIFIED · grey dashed + 'unchanged' = CONTEXT · people, ids and units are invented examples.")
SKULL_X = FA.SKULL; PERSON = FA.USER


def figure(cx, top, k, hits=(), view="front", dim=False):
    """The STANDARD standing figure (§9 T-97), front view, from the person's ten part boxes (BodyParts 0–9): k = px per metre; top = the head's top.
    hits = [(part, u, v, colour, label)] — u, v in the part's own unit box (−0.5 … 0.5 across, −0.5 … 0.5 up), mapped onto that part's drawn box."""
    z0 = top + 1.74 * k                              # the ground
    def Z(z): return z0 - z * k
    parts = {5: (0, 1.62, 0.22, 0.24), 4: (0, 1.24, 0.40, 0.50), 6: (-0.26, 1.30, 0.10, 0.30), 8: (0.26, 1.30, 0.10, 0.30),
             7: (-0.27, 1.00, 0.09, 0.28), 9: (0.27, 1.00, 0.09, 0.28), 0: (-0.10, 0.70, 0.16, 0.46), 2: (0.10, 0.70, 0.16, 0.46),
             1: (-0.10, 0.25, 0.13, 0.44), 3: (0.10, 0.25, 0.13, 0.44)}
    parts = {k_: (-v[0],) + v[1:] for k_, v in parts.items()}   # ⭐ CE-4817 review: facing him, his LEFT (parts 0, 1, 6, 7) is on the viewer's RIGHT
    fill = "#3A4450" if not dim else "#2A2E34"
    if view == "back": parts = {k_: (-v[0],) + v[1:] for k_, v in parts.items()}   # seen from behind: his right is on the viewer's right
    for pid, (x, z, w, h) in parts.items():
        rx = 11 if pid == 5 else 4
        s.rect(cx + (x - w / 2) * k, Z(z + h / 2), w * k, h * k, fill, stroke="#59626E", rx=rx, sw=1)
    s.text(cx, Z(-0.08) + 4, view, "#8A8A96", 10, "middle")
    for (pid, u, v, col, lab) in hits:
        x, z, w, h = parts[pid]
        hx = cx + (x + u * w) * k; hy = Z(z + v * h)
        s.raw(f"<circle cx='{hx:.1f}' cy='{hy:.1f}' r='4.2' fill='{col}' stroke='#000' stroke-width='1'/>")
        if lab: s.text(hx + 6, hy - 4, lab, "#FFFFFF", 10, weight="bold")


# ── T11 · the engagement debrief — overview ────────────────────────────────────────────────────────────────
x, y = COL[0], 70
y = head(x, y, "T11 · ENGAGEMENT DEBRIEF — a card per enemy, hits on the standard figure (§9 T-97)",
         "Scope: the body of the engagement debrief controller (the shared verdict header above it); the card strip scrolls when there are more figures.")
top = screen(x, y, SW, SH + 40)
s.rect(x + 16, top + 10, 200, 44, "#3A1E1E", rx=5); s.glyph(FA.CIRCLE_XMARK, x + 26, top + 21, C.ERR, 20)
s.text(x + 54, top + 30, "NO-GO", C.ERR, 16, weight="bold"); s.text(x + 54, top + 46, "civilian hit — a required standard", C.SUB, 10.5)
s.text(x + 232, top + 28, "Compound clearance · Expert · M-10 · attempt 2", C.TXT, 12.5)
s.text(x + 232, top + 46, "3 of 4 enemies down · 11 rounds · 1 no-shoot hit", C.SUB, 11.5)
cards = [("Enemy 1", "down", C.GREEN, "42 m", "1.8 s", "2 / 2", [(4, -0.1, 0.25, "#FFFFFF", "1"), (5, 0.1, 0.0, "#FFFFFF", "2")]),
         ("Enemy 2", "down", C.GREEN, "65 m", "3.4 s", "3 / 4", [(4, 0.2, -0.1, "#FFFFFF", "1"), (4, -0.25, 0.3, "#FFFFFF", "3"), (8, 0.0, 0.2, "#FFFFFF", "4")]),
         ("Enemy 3", "hit", C.AMBER, "90 m", "5.1 s", "1 / 3", [(2, 0.2, 0.1, "#FFFFFF", "2")]),
         ("Civilian", "no-shoot", C.ERR, "38 m", "—", "1", [(6, 0.0, -0.2, C.ERR, "1")])]
cx0 = x + 16
for i, (nm, out, oc, rng, t1, hr, hits) in enumerate(cards):
    cx = cx0 + i * 162
    s.rect(cx, top + 68, 154, 300, C.SECTION, rx=5, stroke=(C.ERR if out == "no-shoot" else None), sw=1.6)
    s.glyph(PERSON, cx + 10, top + 78, C.RED if out != "no-shoot" else C.GREEN, 13); s.text(cx + 30, top + 90, nm, C.TXT, 12.5)
    chip(cx + 154 - text_width(out, 11) - 22, top + 77, out, "#0F0F0F", oc)
    figure(cx + 77, top + 104, 92, hits)
    s.text(cx + 10, top + 300, f"range {rng}", C.SUB, 11); s.text(cx + 144, top + 300, f"hits {hr}", C.SUB, 11, "end")
    s.glyph(STOPWATCH, cx + 10, top + 310, C.AMBER, 11); s.text(cx + 26, top + 320, f"first hit {t1}", C.SUB, 11)
    s.glyph(0xf03d, cx + 10, top + 334, C.TEAL, 11); s.text(cx + 28, top + 344, "watch", C.INFO, 11)
s.text(x + 16, top + 392, "Indicators: first-round hits 2/4 · rounds per enemy down 2.7 · torso / head 6 of 7 · exposure 14 s", C.SUB, 11)
y = legend(x, y + SH + 54, "the verdict (a required no-shoot failure first) · one CARD per enemy and per civilian: the icon, the outcome chip (down green · hit amber · no-shoot red), the STANDARD standing figure with his hits numbered in firing order (white; a civilian's in red), range, hits / rounds at him, time from his first exposure to the first hit, Watch (DAR at his first shot) · the engagement indicators",
           ["⭐ Each hit is a HitMarks entry (part + point in the part's own box) drawn on the same part of the standard figure — exact WHERE, independent of his pose (T-97).",
            "⭐ How he stood is the 3-D replay's job: Watch enters During Action Review (T-98)."])

# ── T12 · one enemy card opened ───────────────────────────────────────────────────────────────────────────
x, y = COL[1], 70
y = head(x, y, "T12 · ENGAGEMENT ▸ one enemy opened — front / back, his rounds, DAR seeks (§9)",
         "Scope: the card enlarged: the figure front and back (a hit's face says which side it entered), every round fired at him.")
top = screen(x, y, SW, SH + 40)
s.glyph(PERSON, x + 16, top + 12, C.RED, 15); s.text(x + 38, top + 26, "Enemy 2 · rifleman · 65 m", C.TXT, 14)
chip(x + 226, top + 13, "down", "#0F0F0F", C.GREEN)
figure(x + 90, top + 52, 150, [(4, 0.2, -0.1, "#FFFFFF", "1"), (4, -0.25, 0.3, "#FFFFFF", "3")], "front")
figure(x + 250, top + 52, 150, [(8, 0.0, 0.2, "#FFFFFF", "4")], "back")
lx = x + 350
s.separator_text(lx, top + 44, "Rounds at him", x + SW - 16)
rows = [("1", "3.4 s", "torso · front", "hit", C.GREEN), ("2", "3.9 s", "— passed 0.3 m left", "miss", C.GREY),
        ("3", "4.3 s", "torso · front", "hit", C.GREEN), ("4", "5.0 s", "upper arm R · back", "hit", C.GREEN)]
ry = top + 72
for n, t, where, res, col in rows:
    s.rect(lx, ry - 2, 314, 26, "#2C3A52" if n == "3" else C.NEUTRAL, rx=3)
    s.text(lx + 10, ry + 15, n, C.AMBER, 12, weight="bold"); s.text(lx + 30, ry + 15, t, C.SUB, 11.5)
    s.text(lx + 80, ry + 15, where, C.TXT, 11.5); s.text(lx + 260, ry + 15, res, col, 11.5)
    s.glyph(0xf03d, lx + 292, ry + 4, C.TEAL, 11)
    ry += 30
s.separator_text(lx, ry + 6, "Timings", x + SW - 16)
s.text(lx + 10, ry + 40, "exposed at 0.0 s · first shot 3.4 s · down at 4.3 s", C.SUB, 11.5)
s.glyph(HAND, lx + 10, ry + 52, C.TEAL, 12); s.text(lx + 30, ry + 63, "steadiness before shot 1: 0.9 mil", C.SUB, 11.5)
btn(lx, top + SH - 18, 150, "Watch from exposure", 0xf03d, C.TEAL)
btn(lx + 160, top + SH - 18, 150, "Back to enemies", ARROW_R, C.TXT)
y = legend(x, y + SH + 54, "the figure FRONT and BACK (a mark's face picks the view) with the hits numbered · the rounds fired at him: number, time since his exposure, where it struck (part · side) or how it missed, a seek (DAR) per row · his timings and steadiness · Watch from his exposure · Back",
           ["⭐ A miss's distance is the AimedShot's closest pass to his torso plane (T-99, an approximation, stated)."])

# ── T13 · the shooting LANE in the editor ─────────────────────────────────────────────────────────────────
x, y = COL[0], 700
y = head(x, y, "T13 · EDITOR — shooting LANES with their COURSE macro relocated (§8 T-86, T-87)",
         "Scope: the map with two lanes and the Details form of the selected lane. The map and the form's other rows are context.")
s.rect(x, y, SW, SH + 40, "#2B3324", stroke=C.BORDER); ctx(x + 4, y + 4, SW - 8, SH + 32, "unchanged — the 2-D map")
import math
def lane(ox, oy, hdg, sel, label):
    a = math.radians(hdg); dx, dy = math.sin(a), -math.cos(a); px, py = math.cos(a), math.sin(a)
    L, Wd = 300, 46
    pts = [(ox - px * Wd / 2, oy - py * Wd / 2), (ox + px * Wd / 2, oy + py * Wd / 2), (ox + px * Wd / 2 + dx * L, oy + py * Wd / 2 + dy * L), (ox - px * Wd / 2 + dx * L, oy - py * Wd / 2 + dy * L)]
    s.raw("<polygon points='" + " ".join(f"{a_:.0f},{b_:.0f}" for a_, b_ in pts) + f"' fill='{'#3A4A2A' if sel else '#33402A'}' stroke='{C.AMBER if sel else '#6B7F4A'}' stroke-width='{1.8 if sel else 1}' stroke-dasharray='{'' if sel else '4 3'}'/>")
    for d, off in ((60, -10), (120, 12), (180, -6), (240, 8)):
        tx_, ty_ = ox + dx * d + px * off, oy + dy * d + py * off
        s.rect(tx_ - 5, ty_ - 5, 10, 10, "#D8C9A8", rx=1)
    s.raw(f"<path d='M{ox + dx * 140 + px * 18:.0f} {oy + dy * 140 + py * 18:.0f} L{ox + dx * 200 - px * 18:.0f} {oy + dy * 200 - py * 18:.0f}' stroke='{C.VIOLET}' stroke-width='1.5' stroke-dasharray='4 3'/>")
    s.raw(f"<circle cx='{ox}' cy='{oy}' r='9' fill='{C.BLUE}' stroke='#FFFFFF' stroke-width='1.5'/>")
    s.raw(f"<path d='M{ox} {oy} L{ox + dx * 34:.0f} {oy + dy * 34:.0f}' stroke='#FFFFFF' stroke-width='2.2'/>")
    s.glyph(FA.PERSON_RIFLE, ox - 6, oy + 12, C.BLUE, 12)
    s.text(ox - px * 40 - 10, oy - py * 40 + 26, label, C.AMBER if sel else C.SUB, 11.5, "middle")
lane(x + 170, y + 400, 0, True, "Lane 3")
lane(x + 470, y + 410, 32, False, "Lane 4")
s.callout(x + 180, y + 395, x + 250, y + 360, ["the firing point = the lane's anchor", "and the trainee's spawn, facing down-range"])
s.callout(x + 175, y + 160, x + 230, y + 90, ["the course's targets and mover path,", "relocated from the macro's anchor"])
y = legend(x, y + SH + 54, "each ShootingLane drawn as its footprint (width × length) from the firing point down-range · the firing point (blue dot, a heading tick, the trainee icon) · its course's targets and mover path where the expander put them · the selected lane outlined",
           ["⭐ Lane 4 runs the SAME course turned 32°: the macro's authored anchor → the lane (SR-127). Dragging or turning a lane moves its whole course (SR-157)."])

# ── T14 · the lane's Details form ─────────────────────────────────────────────────────────────────────────
x, y = COL[1], 700
y = head(x, y, "T14 · DETAILS ▸ the Lane form — course, its arguments, the trainee seat (§8)",
         "Scope: a new Details form for a ShootingLane. Every row is an ordinary FormRow; the course row is the macro instance's macro.")
s.window(x, y, SW, SH + 40, "Details — Lane 3", ("ShootingLane", "#0F0F0F", C.AMBER))
fy = y + 34
s.header(x + 10, fy, SW - 20, "Lane", FA.ROUTE, C.AMBER); fy += 30
for lab, ctrl, args in [("Firing point", "field", ("x 214.0  y -88.5  z 312.1", )), ("Down-range", "field", ("0.0°  (north)", )), ("Width / length", "field", ("6 m · 320 m", ))]:
    s.form_row(x + 22, fy, lab, 150, ctrl, 300, *args); fy += 26
s.header(x + 10, fy + 4, SW - 20, "Course", FA.TARGET, C.RED); fy += 34
s.form_row(x + 22, fy, "Course macro", 150, "combo", 300, "courses/field-fire-50-300", glyph=FA.CUBES, gc=C.VIOLET); fy += 26
s.form_row(x + 22, fy, "Exposures", 150, "field", 300, "20 rows · 3 groups shuffled", dis=True); fy += 26
s.form_row(x + 22, fy, "Shuffle seed", 150, "field", 300, "per attempt (recorded)", dis=True); fy += 26
s.form_row(x + 22, fy, "Up seconds", 150, "field", 300, "5 – 10 s  (a course argument)"); fy += 26
s.header(x + 10, fy + 4, SW - 20, "Trainee", FA.USER, C.BLUE); fy += 34
s.form_row(x + 22, fy, "Seat", 150, "combo", 300, "Trainee — rifleman (spawns here)", glyph=FA.PERSON_RIFLE, gc=C.BLUE); fy += 26
s.form_row(x + 22, fy, "Station", 150, "field", 300, "lane-3-pc", hint=True); fy += 34
btn(x + 22, fy, 180, "Preview the course", FA.PLAY, C.GREEN)
btn(x + 212, fy, 180, "Open the course macro", FA.CUBES, C.VIOLET)
y = legend(x, y + SH + 54, "the Lane form: firing point, down-range heading, footprint · Course: the course macro (a combo of macros/courses/), its read-only exposure count and shuffle, its arguments as ordinary rows · Trainee: the seat that spawns here, the station config that owns this lane (Q-39) · Preview plays the schedule on the map; Open edits the macro",
           ["PROPOSAL: the form's rows and buttons; the schedule's own table editor is later (Q-38)."])
s.save(os.path.join(OUT_DIR, "marksmanship-engagement-lanes.svg"))

# ══ the WEB APP sheet (DESIGN_Trainee_Training_And_Assessment.md §24 — Blazor WebAssembly + MudBlazor) ════════════════════
s = Svg(W, 1420, "Training web app — instructor pages  (DESIGN_Trainee_Training_And_Assessment §10, §23 T-58, §24 — Blazor WebAssembly + MudBlazor)",
        "Drawn in the web app's DARK palette (CE-6523: the HROT UI colours) · people, ids and units are invented examples.")
MP = "#5AA9FF"; MBAR = "#294A7A"; MBG = "#0F0F0F"; MCARD = "#1A1A1E"; MDRAWER = "#141416"; MSEL = "#20263A"; MTX = "#FFFFFF"; MSUB = "#C8C8D0"; MLINE = "#3A3A44"   # CE-6523 dark palette


def mpage(x, y, w, h, title, active):
    s.rect(x, y, w, h, MBG, stroke="#3A3A44")
    s.rect(x, y, w, 40, MBAR); s.glyph(GRAD, x + 14, y + 12, "#FFFFFF", 16); s.text(x + 40, y + 26, "HROT Training", "#FFFFFF", 14, weight="bold")
    s.text(x + w - 16, y + 26, "Sgt. Petr Novák · Instructor", "#FFFFFF", 12, "end")
    s.rect(x, y + 40, 150, h - 40, MDRAWER, stroke=MLINE)
    for i, (nm, g) in enumerate((("Units", FA.USERS), ("Trainees", FA.USER), ("Scenarios", FA.TARGET), ("Plans", FA.LIST_CHECK), ("Audit", CLIP))):
        yy = y + 54 + i * 34
        if nm == active: s.rect(x + 6, yy - 6, 138, 28, MSEL, rx=4)
        s.glyph(g, x + 16, yy, MP if nm == active else MSUB, 13); s.text(x + 38, yy + 12, nm, MP if nm == active else MTX, 12.5)
    s.text(x + 168, y + 66, title, MTX, 17)
    return x + 168, y + 80


def mcard(x, y, w, h, title=None):
    s.rect(x + 1, y + 2, w, h, "#000000", rx=4); s.rect(x, y, w, h, MCARD, rx=4)
    if title: s.text(x + 14, y + 22, title, MTX, 13, weight="bold")


def mchip(x, y, label, fg, bg):
    w = text_width(label, 11) + 16; s.rect(x, y, w, 18, bg, rx=9); s.text(x + w / 2, y + 13, label, fg, 11, "middle"); return w


def mbtn(x, y, w, label, primary=True):
    s.rect(x, y, w, 30, MP if primary else MCARD, rx=4, stroke=None if primary else MP)
    s.text(x + w / 2, y + 20, label.upper(), "#FFFFFF" if primary else MP, 11.5, "middle", "bold")


PW, PH = 680, 520
# ── W1 · a unit's overview ─────────────────────────────────────────────────────────────────────────────────
x, y = COL[0], 70
y = head(x, y, "W1 · UNITS ▸ 2nd Company — who holds what, who is due, who is stalled (§10)",
         "Scope: the unit page: per skill area the level distribution, then the trainee table (MudDataGrid: sort, filter, page).")
cx, cy = mpage(x, y, PW, PH, "2nd Company · Marksmanship — rifle", "Units")
mcard(cx, cy, 480, 120, "Levels held")
levels = [("Basic", 14, C.GREEN), ("Qualified", 9, "#7CB342"), ("Advanced", 3, "#FB8C00"), ("Expert", 1, "#E53935"), ("none", 5, "#BDBDBD")]
bx = cx + 14
for nm, n, col in levels:
    w = n * 13; s.rect(bx, cy + 40, w, 26, col); s.text(bx + w / 2, cy + 58, str(n), "#FFFFFF" if nm != "none" else MTX, 11, "middle"); bx += w
lx_ = cx + 14
for nm, n, col in levels:
    s.rect(lx_, cy + 82, 10, 10, col, rx=2); s.text(lx_ + 14, cy + 91, nm, MSUB, 11); lx_ += 22 + text_width(nm, 11)
s.text(cx + 14, cy + 112, "mean proficiency 0.61 ▲ +0.04 in 4 weeks", MSUB, 11)
gx, gy = cx, cy + 134
mcard(gx, gy, 500, 270)
cols = [("Trainee", 0), ("Level", 150), ("Proficiency", 232), ("Trend", 330), ("Last", 400)]
for nm, dx in cols: s.text(gx + 14 + dx, gy + 24, nm, MSUB, 11.5, weight="bold")
s.line(gx + 8, gy + 32, gx + 472, gy + 32, MLINE)
rowsW = [("Pvt. Adam Král", "Basic", 0.68, [0.4, 0.5, 0.6, 0.68], "today", None),
         ("Pvt. Jan Dvořák", "Qualified", 0.81, [0.7, 0.75, 0.8, 0.81], "2 d", None),
         ("Cpl. Eva Malá", "Qualified", 0.44, [0.6, 0.52, 0.47, 0.44], "9 d", "falling"),
         ("Pvt. Tomáš Šimek", "Basic", 0.30, [0.3, 0.3, 0.31, 0.30], "21 d", "stalled"),
         ("Pvt. Lukáš Beneš", "—", 0.0, [], "never", None)]
ry_ = gy + 50
for nm, lvl, pr, tr, last, flag in rowsW:
    s.text(gx + 14, ry_, nm, MTX, 12)
    s.text(gx + 164, ry_, lvl, MTX, 12)
    s.rect(gx + 246, ry_ - 9, 70, 8, "#2C2C34", rx=2)
    if pr: s.rect(gx + 246, ry_ - 9, 70 * pr, 8, ramp(1 - pr), rx=2)
    if tr:
        pth = " ".join(f"{'M' if i == 0 else 'L'}{gx + 344 + i * 14} {ry_ - 4 - v * 14:.0f}" for i, v in enumerate(tr)); s.raw(f"<path d='{pth}' stroke='{MP}' stroke-width='1.6' fill='none'/>")
    s.text(gx + 414, ry_, last, MSUB, 11.5)
    if flag: mchip(gx + 446, ry_ - 13, flag, "#FFFFFF", "#E53935" if flag == "stalled" else "#FB8C00")
    s.line(gx + 8, ry_ + 12, gx + 492, ry_ + 12, MLINE); ry_ += 40
s.text(gx + 470, gy + 262, "1–5 of 32  ‹  ›", MSUB, 11, "end")
y = legend(x, y + PH + 14, "the app bar (the signed-in instructor), the navigation drawer (Units · Trainees · Scenarios · Plans · Audit) · a LEVELS card (the stacked distribution per level, the unit's mean proficiency and its 4-week trend) · the trainee GRID: level, proficiency bar (the HUD's colour ramp), a trend sparkline, last practised, a chip for stalled (no progress in N attempts) or falling",
           ["⭐ Every figure is derived by the service from attempts + progress events (§10, T-57); a per-unit index keeps it cheap (T-72).",
            "PROPOSAL: the unit and area pickers sit in the page title; a row click opens W2."])

# ── W2 · a trainee's page ─────────────────────────────────────────────────────────────────────────────────
x, y = COL[1], 70
y = head(x, y, "W2 · TRAINEES ▸ Pvt. Adam Král — levels, the proficiency curve, indicator trends, his attempts",
         "Scope: one trainee's page as an instructor sees it (the trainee sees the same page about himself only, Q-37).")
cx, cy = mpage(x, y, PW, PH, "Pvt. Adam Král · CZ-104-88213 · 2nd Coy", "Trainees")
mcard(cx, cy, 236, 92, "Marksmanship — rifle")
mchip(cx + 14, cy + 34, "Level 1 · Basic", "#FFFFFF", "#43A047"); s.text(cx + 14, cy + 72, "proficiency 0.68 · nearly ready", MSUB, 11.5)
mcard(cx + 246, cy, 230, 92, "Rehearsal")
s.text(cx + 260, cy + 46, "M-6 Qualification: NO-GO 27 Nov", "#E53935", 11.5); s.text(cx + 260, cy + 66, "opens after: cool-down 5 h ·", MSUB, 11.5); s.text(cx + 260, cy + 82, "1 more training run (T-56)", MSUB, 11.5)
mcard(cx, cy + 104, 476, 150, "Proficiency (weekly)")
pts = [0.15, 0.22, 0.35, 0.33, 0.44, 0.52, 0.55, 0.62, 0.68]
gx0, gy0, gw, gh = cx + 20, cy + 134, 440, 104
s.line(gx0, gy0 + gh * 0.2, gx0 + gw, gy0 + gh * 0.2, "#43A047", 1, "4 3"); s.text(gx0 + gw, gy0 + gh * 0.2 - 4, "ready 0.8", "#43A047", 10, "end")
pth = " ".join(f"{'M' if i == 0 else 'L'}{gx0 + i * gw / 8:.0f} {gy0 + gh - v * gh:.0f}" for i, v in enumerate(pts)); s.raw(f"<path d='{pth}' stroke='{MP}' stroke-width='2.2' fill='none'/>")
for i, v in enumerate(pts): s.raw(f"<circle cx='{gx0 + i * gw / 8:.0f}' cy='{gy0 + gh - v * gh:.0f}' r='3' fill='{MP}'/>")
mcard(cx, cy + 266, 476, 160, "Attempts")
for nm, dx in [("Date", 0), ("Scenario", 90), ("Kind", 250), ("Result", 330), ("Score", 410)]: s.text(cx + 14 + dx, cy + 310, nm, MSUB, 11.5, weight="bold")
att = [("28 Nov 14:02", "M-4 Field fire", "Training", "GO", "71"), ("27 Nov 09:40", "M-6 Qualification", "Rehearsal", "NO-GO", "52"), ("26 Nov 16:15", "M-4 Field fire", "Training", "NO-GO", "58")]
ay = cy + 334
for d, sc, k, r, v in att:
    s.text(cx + 14, ay, d, MTX, 11.5); s.text(cx + 104, ay, sc, MTX, 11.5); s.text(cx + 264, ay, k, MSUB, 11.5)
    mchip(cx + 344, ay - 13, r, "#FFFFFF", "#43A047" if r == "GO" else "#E53935"); s.text(cx + 446, ay, v, MTX, 11.5, "end"); ay += 28
y = legend(x, y + PH + 14, "per area: the level chip and proficiency · a REHEARSAL card that says why the next one is not open yet (the cool-down left and the re-training still owed, T-56) · the weekly proficiency chart (MudChart line) with the ready line · the ATTEMPTS grid: date (UTC shown local), scenario, kind, GO / NO-GO / Aborted chip, score",
           ["⭐ No shot-level data here: the service stores aggregates only (T-36); a row opens the attempt's indicator values and summary."])

# ── W3 · instructor actions ────────────────────────────────────────────────────────────────────────────────
x, y = COL[0], 750
y = head(x, y, "W3 · TRAINEES ▸ New trainee · Reset PIN · Release a level — the instructor's forms (§23 T-58)",
         "Scope: the three forms (MudForm with validation, MudDialog); each action is recorded as a ProgressEvent with who and when (T-57).")
cx, cy = mpage(x, y, PW, PH, "New trainee", "Trainees")
mcard(cx, cy, 476, 250)
for i, (lab, val, err) in enumerate((("Military id", "CZ-104-88290", None), ("First name", "Ondřej", None), ("Middle name", "", None),
                                     ("Last name", "Veselý", None), ("Unit", "2nd Company", None))):
    yy = cy + 18 + i * 44
    s.text(cx + 16, yy + 6, lab, MSUB, 10.5); s.line(cx + 16, yy + 30, cx + 300, yy + 30, MP if i == 0 else "#6E6E80", 1.4)
    s.text(cx + 16, yy + 24, val, MTX, 12.5)
s.text(cx + 316, cy + 48, "unique — checked as you type", MSUB, 10.5)
mbtn(cx + 316, cy + 200, 140, "Create")
mcard(cx, cy + 262, 230, 156, "Reset PIN")
s.text(cx + 14, cy + 304, "Pvt. Tomáš Šimek", MTX, 12); s.text(cx + 14, cy + 324, "a new 6-digit PIN is shown once,", MSUB, 11); s.text(cx + 14, cy + 340, "for you to hand over", MSUB, 11)
s.rect(cx + 14, cy + 350, 120, 28, MSEL, rx=4); s.text(cx + 74, cy + 369, "4 8 1 0 3 7", MP, 14, "middle", "bold")
mbtn(cx + 14, cy + 386, 120, "Done", False)
mcard(cx + 246, cy + 262, 230, 156, "Release a level")
s.text(cx + 260, cy + 304, "Cpl. Eva Malá · Marksmanship", MTX, 12); s.text(cx + 260, cy + 326, "Release: Level 3 Advanced", MTX, 11.5)
s.text(cx + 260, cy + 346, "Reason (required)", MSUB, 10.5); s.line(cx + 260, cy + 370, cx + 462, cy + 370, "#6E6E80", 1.4)
s.text(cx + 260, cy + 366, "qualified at the live range 12 Nov", MTX, 11.5)
mbtn(cx + 342, cy + 386, 120, "Release")
y = legend(x, y + PH + 14, "NEW TRAINEE: military id (unique, checked), names, unit (a select) · RESET PIN: a new PIN generated and shown ONCE (never stored readable, T-2 / T-60) · RELEASE A LEVEL: area, level, a required reason · each action writes a ProgressEvent (T-57) shown in Audit",
           ["⭐ Validation runs in the browser AND the service from the SAME rules in Hrot.Training.Contracts (T-94).", "PROPOSAL: the PIN is generated by the service; an Admin may also deactivate or erase (T-72) from the trainee page's menu."])

# ── W4 · a scenario's statistics ───────────────────────────────────────────────────────────────────────────
x, y = COL[1], 750
y = head(x, y, "W4 · SCENARIOS ▸ M-6 Qualification — its real difficulty and the indicators most often failed (§10)",
         "Scope: one scenario across every trainee: pass rate, the score distribution, the failed-indicator ranking.")
cx, cy = mpage(x, y, PW, PH, "M-6 Qualification · Rehearsal · Level 2", "Scenarios")
mcard(cx, cy, 150, 92, "Pass rate"); s.text(cx + 14, cy + 70, "58 %", MP, 26, weight="bold"); s.text(cx + 136, cy + 70, "of 43", MSUB, 11, "end")
mcard(cx + 160, cy, 316, 92, "Score distribution")
hist = [1, 2, 4, 6, 9, 8, 7, 4, 2]
for i, v in enumerate(hist):
    s.rect(cx + 178 + i * 31, cy + 80 - v * 5, 24, v * 5, "#43A047" if i >= 5 else "#BDBDBD", rx=2)
s.line(cx + 178 + 5 * 31 - 4, cy + 30, cx + 178 + 5 * 31 - 4, cy + 84, "#E53935", 1.2, "3 2"); s.text(cx + 178 + 5 * 31, cy + 36, "pass", "#E53935", 10)
mcard(cx, cy + 104, 476, 200, "Most often failed")
fails = [("hits", "Hits at 250–300 m", 0.62), ("react", "Reaction time", 0.31), ("steady", "Steadiness (standing)", 0.24), ("bias", "Miss bias low-left", 0.18)]
fy_ = cy + 150
for k, lab, v in fails:
    nm, g, gc = IND[k]; s.glyph(g, cx + 16, fy_ - 12, gc, 13); s.text(cx + 38, fy_, lab, MTX, 12)
    s.rect(cx + 230, fy_ - 10, 200, 10, "#2C2C34", rx=2); s.rect(cx + 230, fy_ - 10, 200 * v, 10, "#FB8C00", rx=2); s.text(cx + 462, fy_, f"{int(v * 100)} %", MSUB, 11, "end")
    fy_ += 36
mcard(cx, cy + 316, 476, 110, "Trend")
pts2 = [0.40, 0.45, 0.52, 0.50, 0.58]
pth = " ".join(f"{'M' if i == 0 else 'L'}{cx + 20 + i * 110:.0f} {cy + 410 - v * 100:.0f}" for i, v in enumerate(pts2)); s.raw(f"<path d='{pth}' stroke='{MP}' stroke-width='2' fill='none'/>")
s.text(cx + 462, cy + 344, "pass rate by month", MSUB, 10.5, "end")
y = legend(x, y + PH + 14, "pass rate and count · the score histogram with the pass line · the MOST OFTEN FAILED indicators, each with its icon (the same icon set as the station, T-23) and its failure share · the pass-rate trend by month",
           ["⭐ It answers \"is this scenario too hard, and at what?\" — from aggregates alone (T-36)."])
s.save(os.path.join(OUT_DIR, "training-web-app.svg"))
print(OUT_DIR)
