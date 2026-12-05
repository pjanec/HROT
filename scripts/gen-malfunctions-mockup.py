#!/usr/bin/env python3
"""MF-5 mockup for docs/designs/malfunctions/DESIGN_Malfunctions.md §8 — the instructor's Malfunctions tab in an entity's Details.
M1 the tab during a live run (Start · the active rows with End · the ended rows with their exit and the reaction verdict · the request verdicts) · M2 the Kind list open (only the type's TKB
kinds) · M3 the same tab in replay (read only) · M4 the tab while editing (the scenario's pool, D5 of the drone training design).

    python3 scripts/gen-malfunctions-mockup.py      # -> docs/designs/malfunctions/mockups/malfunctions-instructor.svg

SCOPE (R-4151):
  SPECIFIES  the Malfunctions tab's content: the Start row, the Active and Ended tables, the row actions, the Kind list, the replay and edit states.
  CONTEXT    dashed / grey, tagged "unchanged": the Details window frame and its other tabs (Unit · Orders · Brain · Components), as built
             (DetailsWindow + DetailsViewDescriptor: Requires Malfunctions, Availability by the run state). D5's pool is specified in the drone training design, not here.
  PROPOSAL   every layout and wording; the entities, times and numbers are invented examples.
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mockup_kit import Svg, C, FA, text_width

SATELLITE = 0xf7bf; BATT = 0xf240; WIND = 0xf72e; FAN = 0xf863; SIGNAL = 0xf012; POWER = 0xf011; DESKTOP = 0xf108; STOP = 0xf04d
BAN = 0xf05e; STOPWATCH = 0xf2f2; DICE = 0xf522; HAND = 0xf256; WRENCH = 0xf0ad; PLUG = 0xf1e6

# the exits (DESIGN §6): name -> colour
EXIT = {"Passed": C.GREY, "Healed": C.GREEN, "Cleared": C.TEAL, "Repaired": C.VIOLET, "Isolated": C.AMBER, "Refused": C.RED, "Active": C.ORANGE}
# the drone type's kinds (its Gen.Malfunctions record): name, label, icon, colour, layer
KINDS = [("drone.link-loss", "Link loss", SIGNAL, C.TEAL, "drone"), ("drone.gps-loss", "GPS loss", SATELLITE, C.AMBER, "drone"),
         ("drone.fast-drain", "Fast drain", BATT, C.GREEN, "drone"), ("drone.motor-failure", "Motor failure", FAN, C.RED, "drone"),
         ("drone.wind-gust", "Wind gust", WIND, C.BLUE, "drone"),
         ("device.power-loss", "Power loss", POWER, C.ORANGE, "device"), ("device.display-fault", "Display fault", DESKTOP, C.PINK, "device"),
         ("device.video-loss", "Video loss", FA.VIDEO, C.VIOLET, "device")]
K = {k[0]: k for k in KINDS}

W, H = 1300, 1200
s = Svg(W, H, "Malfunctions — the instructor's tab in Details  (DESIGN_Malfunctions §8, MF-5)",
        "Full colour = SPECIFIED · grey dashed + 'unchanged' = CONTEXT · entities, times and numbers are invented examples.")


def ctx(x, y, w, h, tag):
    s.rect(x, y, w, h, "none", stroke="#8A8A96", dash="4 3")
    s.text(x + w - 3, y - 3, tag, "#8A8A96", 9.5, "end")


def head(x, y, title, scope):
    s.text(x, y, title, "#E8E8EE", 13.5, weight="bold")
    s.text(x, y + 17, scope, C.NOTE, 11)
    return y + 28


def legend(x, y, lines):
    for i, l in enumerate(lines): s.text(x, y + i * 14, l, C.SUB, 11)
    return y + len(lines) * 14 + 18


def chip(x, y, label, col, glyph=None):
    """A state chip: tinted pill, the colour of its meaning."""
    w = text_width(label, 11) + (30 if glyph else 14)
    s.rect(x, y, w, 17, col, rx=8, op=0.22); s.rect(x, y, w, 17, "none", stroke=col, rx=8)
    tx = x + 7
    if glyph: s.glyph(glyph, x + 6, y + 2.5, col, 11); tx = x + 22
    s.text(tx, y + 12.5, label, col, 11)
    return w


def kind_cell(x, y, key, dim=False):
    _, label, g, gc, _ = K[key]
    s.glyph(g, x, y + 3, C.DIS if dim else gc, 12); s.text(x + 18, y + 14, label, C.DIS if dim else C.TXT, 12)


def details_frame(x, y, w, h, title, tab_sel=3, live=None):
    s.rect(x, y, w, h, C.BG, stroke=C.BORDER); s.rect(x, y, w, 22, C.TITLE); s.text(x + 8, y + 15, title, C.TXT, 12)
    s.tabs(x + 8, y + 30, w - 16, [("Summary", FA.INFO, C.BLUE), ("Orders", FA.ROUTE, C.GREEN), ("Brain", FA.BRAIN, C.PINK),
                                   ("Malfunctions", FA.WARNING, C.AMBER), ("Components", FA.CODE, C.GREY)], tab_sel)
    ctx(x + 2, y + 2, w - 4, 20, "unchanged — the Details window")
    ctx(x + 8, y + 28, 268, 25, "unchanged — the other tabs")
    if live:
        lab, col = live; cw = text_width(lab, 11) + 18
        s.rect(x + w - cw - 10, y + 3, cw, 16, col, rx=8, op=0.25); s.text(x + w - 10 - cw / 2, y + 15, lab, col, 11, "middle")
    return y + 62


COLS = ((0, "#"), (26, "kind"), (150, "state"), (256, "started"), (310, "for"), (390, "source"), (466, "standard"), (566, ""))


def table_head(x, y, w, cols=COLS):
    s.rect(x, y, w, 20, C.HDR)
    for dx, name in cols: s.text(x + 6 + dx, y + 14, name, C.SUB, 10.5)
    return y + 22


# ══ M1 · the tab during a live run ═════════════════════════════════════════════════════════════════════════════════
X, Y, PW = 20, 64, 740
y = head(X, Y, "M1 · LIVE — the instructor's Malfunctions tab on the trainee's drone",
         "A Details view (DetailsViewDescriptor), shown for an entity that carries Malfunctions; every action is a MalfunctionCommands request (EditRequests), Source Instructor.")
PH1 = 474
top = y
y = details_frame(X, y, PW, PH1, "Details — Trainee drone (Quad-1)", live=("LIVE  06:12", C.GREEN))
ix = X + 14; iw = PW - 28
# Start row
s.separator_text(ix, y, "Start a malfunction", ix + iw)
y += 26
s.text(ix, y + 14, "Kind", C.TXT, 12.5); s.combo(ix + 70, y, 190, "GPS loss", glyph=SATELLITE, gc=C.AMBER)
s.text(ix + 280, y + 14, "Severity", C.TXT, 12.5); s.slider(ix + 342, y, 120, 1.0, "lost")
s.text(ix + 480, y + 14, "For", C.TXT, 12.5); s.field(ix + 510, y, 64, "40 s"); s.checkbox(ix + 584, y, False); s.text(ix + 608, y + 14, "until ended", C.SUB, 11.5)
y += 28
s.text(ix, y + 14, "Expected", C.TXT, 12.5); s.combo(ix + 70, y, 190, "— (reaction judged)", dis=True)
s.text(ix + 280, y + 14, "drone kinds: the trainee reacts, the judge scores it", C.NOTE, 11)
s.button(ix + iw - 110, y, 110, "Start", glyph=FA.PLAY, gc=C.ORANGE, fill=C.BTNSEL)
y += 34
# Active
s.separator_text(ix, y, "Active  (2)", ix + iw)
y += 24
y = table_head(ix, y, iw, COLS[:-2] + ((466, "reaction standard"), (566, "")))
act = [("#4", "drone.gps-loss", "Active", "06:02", "10 s / 40 s", "Trigger", "LAND ≤ 60 s"),
       ("#5", "drone.wind-gust", "Active", "06:09", "3 s / 6 s", "Instructor", "hold 5 m ≤ 5 s")]
for i, (rid, key, st, at, dur, src, std) in enumerate(act):
    ry = y + i * 26
    if i == 0: s.rect(ix, ry - 2, iw, 24, C.NEUTRALSEL)
    s.text(ix + 6, ry + 14, rid, C.DIS, 11); kind_cell(ix + 32, ry, key)
    chip(ix + 156, ry + 1, st, EXIT[st], STOPWATCH if st == "Active" else BAN)
    s.text(ix + 262, ry + 14, at, C.SUB, 11.5); s.text(ix + 316, ry + 14, dur, C.SUB, 11.5)
    s.text(ix + 396, ry + 14, src, C.SUB, 11.5); s.text(ix + 472, ry + 14, std, C.SUB, 11.5)
    s.button(ix + 572, ry + 1, 64, "End", glyph=WRENCH, gc=C.VIOLET)
y += 2 * 26 + 10
# Ended
s.separator_text(ix, y, "Ended this run  (3)", ix + iw)
y += 24
y = table_head(ix, y, iw, COLS[:-2] + ((466, "reaction standard"), (566, "met (the judge)")))
ended = [("#1", "drone.link-loss", "Passed", "03:41", "18 s", "Trigger", "new mode ≤ 15 s", (True, "+9 s")),
         ("#2", "drone.fast-drain", "Passed", "04:30", "60 s", "Trigger", "RTH/LAND ≤ 20 s", (True, "+12 s")),
         ("#3", "drone.motor-failure", "Repaired", "05:05", "41 s", "Trigger", "touchdown ≤ 10 s", (False, "none in 10 s"))]
for i, (rid, key, ex, at, dur, src, std, met) in enumerate(ended):
    ry = y + i * 26
    s.text(ix + 6, ry + 14, rid, C.DIS, 11); kind_cell(ix + 32, ry, key)
    chip(ix + 156, ry + 1, ex, EXIT[ex])
    s.text(ix + 262, ry + 14, at, C.SUB, 11.5); s.text(ix + 316, ry + 14, dur, C.SUB, 11.5)
    s.text(ix + 396, ry + 14, src, C.SUB, 11.5); s.text(ix + 472, ry + 14, std, C.SUB, 11.5)
    ok, why = met
    s.glyph(FA.CIRCLE_CHECK if ok else FA.CIRCLE_XMARK, ix + 576, ry + 3, C.OK if ok else C.ERR, 13)
    s.text(ix + 596, ry + 14, why, C.SUB, 11)
y += 3 * 26 + 4
s.separator_text(ix, y, "Requests  (the verdicts — EditOutcomeLog)", ix + iw)
y += 22
s.glyph(FA.CIRCLE_CHECK, ix + 8, y + 3, C.OK, 12); s.text(ix + 28, y + 14, "06:09  Start  Wind gust  (you)  —  Applied: row #5", C.SUB, 11.5)
y += 22
s.rect(ix, y - 3, iw, 22, C.ERRROW, rx=2)
s.glyph(FA.CIRCLE_XMARK, ix + 8, y + 2, C.ERR, 12); s.text(ix + 28, y + 13, "06:10  Start  device.input-fault  (Api)  —  Refused: not in this type's list", C.SUB, 11.5)
# callouts M1
cx = X + PW + 24
s.callout(ix + iw - 55, top + 105, cx, top + 96, ["Start: MalfunctionCommands.Start — the RuleCommands path (EditRequests,",
                                                   "routed to the owner node). The drone decides at its next tick;",
                                                   "the verdict lands in Requests below, never a silent nothing."])
s.callout(ix + 600, top + 218, cx, top + 170, ["End = Repaired, always honoured. It names the ROW (RowId #4),",
                                                "not the kind — two GPS losses stay distinct. No Isolate here:",
                                                "only the device's own procedure isolates (M-4)."])
s.callout(ix + 170, top + 216, cx, top + 236, ["The state chip is the registry's State; the clock 'for' is",
                                                "elapsed / drawn duration ('—' = until ended)."])
s.callout(ix + 600, top + 342, cx, top + 290, ["met: the drone's reaction judge (MalfunctionReactions) — what the",
                                                "trainee DID, not how the fault ended; the same value the score",
                                                "reads, so the tab and the score cannot disagree."])
s.callout(ix + 300, top + 412, cx, top + 350, ["Rows and verdicts are replicated (dtMalfunctions, the outcome",
                                                "log): any node's tab shows the same; only the owner decides."])
y = legend(X, top + PH1 + 16, ["SPECIFIED: the Start row (Kind · Severity · For / until ended · Expected · Start), the Active table with End per row, the Ended",
                               "table with the exit chip and the reaction verdict, the Requests verdict strip. Exit colours: Passed grey · Healed green · Cleared",
                               "teal · Repaired violet · Isolated amber · Active orange (the same in the debrief's MalfunctionCards); a refusal is red, in Requests."])

# ══ M2 · the Kind list open ══════════════════════════════════════════════════════════════════════════════════════
y2 = y + 6
y = head(X, y2, "M2 · the Kind list — only what this TYPE offers",
         "The list is the type's Gen.Malfunctions record (TKB), its own list; a kind the type does not list is never offered here.")
s.text(X + 14, y + 14, "Kind", C.TXT, 12.5); s.combo(X + 84, y, 190, "GPS loss", glyph=SATELLITE, gc=C.AMBER)
items = [("#", "Drone  (its Gen.Malfunctions list)")] + [(k[1], None, k[2], k[3]) for k in KINDS if k[4] == "drone"]
mh = s.menu(X + 84, y + 22, 230, items)
s.rect(X + 88, y + 26 + 22 * 2 + 0, 222, 22, C.NEUTRALSEL, op=0.6)
s.callout(X + 318, y + 60, X + 360, y + 50, ["Exactly the kinds the type LISTS in its TKB record. The drone is",
                                              "a brain, not a device, so no device.* kinds; a device type (a",
                                              "rangefinder) lists them explicitly. Labels and icons come from",
                                              "MalfunctionKinds.Register."])
s.tooltip(X + 360, y + 112, 350, ["GPS loss — drone.gps-loss", "Duration 30–90 s (the TKB range of this type)",
                                   "Reaction standard: LAND within 60 s (the drone judge)"])
y = legend(X, y + 22 + max(mh, 132) + 16, ["SPECIFIED: the list, an icon in its colour per kind, the tooltip with the type's ranges and standard."])

# ══ M3 · replay / M4 · editing ═══════════════════════════════════════════════════════════════════════════════════
X3, Y3, W3 = 760, 640, 520
y3 = head(X3, Y3, "M3 · REPLAY — the same tab, read only", "What was recorded: the registry plays back; no Start, no End.")
t3 = y3
y3 = details_frame(X3, y3, W3, 220, "Details — Trainee drone (Quad-1)", live=("REPLAY  05:20", C.INFO))
ix3 = X3 + 14; iw3 = W3 - 28
s.separator_text(ix3, y3, "Active at 05:20  (1)", ix3 + iw3)
y3 += 24
rows3 = [("#3", "drone.motor-failure", "Active", "05:05", "15 s / —")]
for i, (rid, key, st, at, dur) in enumerate(rows3):
    ry = y3 + i * 26
    s.text(ix3 + 4, ry + 14, rid, C.DIS, 11); kind_cell(ix3 + 28, ry, key)
    chip(ix3 + 150, ry + 1, st, EXIT[st], STOPWATCH); s.text(ix3 + 250, ry + 14, at, C.SUB, 11.5); s.text(ix3 + 300, ry + 14, dur, C.SUB, 11.5)
y3 += 34
s.separator_text(ix3, y3, "Ended before 05:20  (2)", ix3 + iw3)
y3 += 24
for i, (rid, key, ex, at) in enumerate((("#1", "drone.link-loss", "Passed", "03:41"), ("#2", "drone.fast-drain", "Passed", "04:30"))):
    ry = y3 + i * 26
    s.text(ix3 + 4, ry + 14, rid, C.DIS, 11); kind_cell(ix3 + 28, ry, key); chip(ix3 + 150, ry + 1, ex, EXIT[ex]); s.text(ix3 + 250, ry + 14, at, C.SUB, 11.5)
s.glyph(FA.INFO, ix3, t3 + 200, C.INFO, 12); s.text(ix3 + 18, t3 + 211, "Replay shows what was recorded — the controls appear in a live run.", C.NOTE, 11)
y3 = legend(X3, t3 + 236, ["SPECIFIED: in replay the Start row, the End buttons and the Requests strip are not drawn;", "the tables show the registry at the replay head."])

y4 = head(X3, y3 + 4, "M4 · EDITING — the scenario's pool", "Before the run: what the variant may draw (D5 of the drone training design).")
t4 = y4
y4 = details_frame(X3, y4, W3, 150, "Details — Trainee drone (Quad-1)")
s.rect(ix3, y4, iw3, 54, "#16161B", rx=3, stroke=C.BORDER)
s.glyph(DICE, ix3 + 10, y4 + 9, C.BLUE, 12); s.text(ix3 + 28, y4 + 20, "Per run: pick 2 of 4 enabled · Preview", C.SUB, 11.5)
s.text(ix3 + 28, y4 + 40, "the pool table — specified in DESIGN_Drone_Operator_Training D5", C.NOTE, 11)
ctx(ix3, y4, iw3, 54, "specified elsewhere (D5)")
s.text(ix3, y4 + 76, "Start / End need a live run.", C.DIS, 11.5)
y4 = legend(X3, t4 + 172, ["SPECIFIED: ONE tab serves both — the pool while editing, the registry while", "running or replaying; the window chooses by the run state."])

# ══ the rules ═══════════════════════════════════════════════════════════════════════════════════════════════════════
yr = y2 + 380
yr = head(X, yr, "What the tab never does", "")
for i, l in enumerate(["⛔ write Malfunctions — it sends a MalfunctionCommands request; the", "   entity decides (accept · refuse) at its next tick",
                       "⛔ offer a kind the type's TKB record does not list",
                       "⛔ show a training tell to the TRAINEE — this is the instructor's", "   window; the trainee sees only the device's real behaviour",
                       "⭐ 0 B per steady frame: the row texts are rebuilt only when", "   the registry's chunk version changes (the hot-path rule)"]):
    s.text(X, yr - 6 + i * 16, l, C.SUB, 11.5)

out = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "docs", "designs", "malfunctions", "mockups", "malfunctions-instructor.svg")
os.makedirs(os.path.dirname(out), exist_ok=True)
s.save(out)
print(os.path.normpath(out))
