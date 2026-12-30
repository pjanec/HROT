"""CE-6694 - the Open picker opens on the current asset: Recent as a closed top folder, the path unfolded, the row selected.

Scope: the TREE (left) only. The search box, the side pane and the footer are context, unchanged.
Run: python3 scripts/mockups/picker_current.py
"""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
from mockup_kit import Svg, C, FA

W, H = 1040, 640
s = Svg(W, H, "Open picker - opens on the current scenario  (CE-6694)")
x0, y0, ww, wh = 20, 56, 1000, 560
s.window(x0, y0, ww, wh, "Open Asset")
s.field(x0 + 8, y0 + 26, 420, "Search", hint=True)

tx, y, tw = x0 + 12, y0 + 54, 412
FOLDER, AMBER = FA.FOLDER_OPEN, "#D9B46A"
def row(depth, label, glyph=None, gc=None, open_=None, sel=False):
    global y
    s.tree_row(tx, y, depth, label, glyph=glyph, gc=gc, open_=open_, sel=sel, w=tw)
    y += 22

row(0, "Recent", FA.CLOCK_BACK, C.AMBER, open_=False)
row(0, "My scenarios", FOLDER, AMBER, open_=False)
row(0, "showcases", FOLDER, AMBER, open_=False)
row(0, "demos", FOLDER, AMBER, open_=True)
row(1, "air", FOLDER, AMBER, open_=False)
row(1, "infantry-and-squads", FOLDER, AMBER, open_=True)
for name in ["ia-attack-order-live", "ua-ambush", "ua-posture", "ua-revive", "ua-universal-soldier"]:
    row(2, name, FA.MAP, "#7FB4E8", sel=(name == "ua-posture"))
row(1, "platoons-and-vehicles", FOLDER, AMBER, open_=False)

s.rect(x0 + 436, y0 + 26, ww - 444, wh - 66, "#141418", stroke=C.BORDER)
s.text(x0 + 448, y0 + 50, "ua-posture", C.TXT, 15)
s.text(x0 + 448, y0 + 70, "side pane (unchanged)", C.DIS, 12)
s.button(x0 + 8, y0 + wh - 30, 80, "Open", fill=C.BTNSEL)
s.button(x0 + 96, y0 + wh - 30, 130, "Open and go live")

s.note(x0 + 448, y0 + 110, [
    "1. leaves inside a folder are alphabetical (no favourites / recents blocks).",
    "2. Recent is a folder row like any other: closed by default, its state remembered,",
    "    the newest 10 inside, amber clock icon.",
    "3. opens on the active perspective's current asset (here: the loaded scenario):",
    "    its folders unfolded, the row selected and scrolled into view.",
    "    Nothing current: the newest Recent of that kind.",
])
s.save(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "docs", "UX", "picker-current-visual.svg"))
