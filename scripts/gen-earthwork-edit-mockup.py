# Generates docs/UX/earthwork-point-edit.svg — TE-20 (CE-6591): turning and deleting a PLACED point earthwork in the 3-D map (DESIGN_Terrain_Editor_UX.md §5 TE-20), house style (R-4143).
# Regenerate: python3 scripts/gen-earthwork-edit-mockup.py [out.svg]
# SCOPE (R-4151): ONLY ① the right-click menu a point earthwork gets (its rows), ② the Rotate gizmo on it (the units' existing one), ③ the Heading row of its Details form.
# CONTEXT, unchanged: the 3-D map's ground and trench (drawn simply), the menu's other rows (the entity menu as it is), the form's other rows (CE-6588's point-kind form).
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mockup_kit import Svg, C, FA

s = Svg(1240, 600, "Earthworks TE-20 (CE-6591) - scope: the point earthwork's map menu rows, the Rotate gizmo on it, the Heading row. Ground, trench and the other rows are unchanged context.")
GROUND, TRENCH, BOARD, BUNKER, ROOF = "#4A6B35", "#6B4A2E", "#8A6A44", "#5B4630", "#4A3A28"

# a: the 3-D map, a right-click on the bunker
s.text(20, 76, "a  right-click on a placed bunker (Terrain toolbar open)", C.SUB, 12)
s.rect(20, 86, 560, 380, GROUND)
s.raw(f"<path d='M40 330 L170 260 L300 330 L430 260 L560 330 L560 352 L430 282 L300 352 L170 282 L40 352 Z' fill='{TRENCH}'/>")   # the zig-zag trench (context)
s.raw(f"<path d='M40 341 L170 271 L300 341 L430 271 L560 341' stroke='{BOARD}' stroke-width='3' fill='none'/>")
s.rect(140, 196, 64, 46, BUNKER); s.rect(132, 188, 80, 12, ROOF)                                   # the bunker (context)
s.rect(128, 184, 88, 64, "none", stroke=C.ACC, rx=2, sw=2)                                          # NEW: the hover / pick outline of the earthwork
s.note(226, 214, ["NEW the ray hits the earthwork itself", "(a volume per point earthwork, as a tree's canopy)"], C.SUB, 11)
mh = s.menu(232, 252, 230, [
    ("Center View", "C", FA.CROSSHAIRS, C.GREY), ("Select", "Space", None, None), ("Properties…", None, FA.SLIDERS, C.GREY), "---",
    ("Copy", "Ctrl+C", None, None), ("Paste", "Ctrl+V", None, None), ("Duplicate", "Ctrl+D", None, None), "---",
    ("Rotate", "R", FA.ROTATE_LEFT, C.TEAL), "---",
    ("Delete", "Delete", FA.XMARK, C.RED)])
s.rect(228, 252 + 4 + 3 * 22 + 9 + 3 * 22 + 9 - 2, 238, 24, "none", stroke=C.TEAL, rx=3, sw=1.5)
s.note(40, 486, ["NEW Rotate on a point earthwork (was units only) · Delete now reachable (the menu was never opened on it)"], C.TEAL, 11)
s.note(40, 506, ["⛔ no Edit Shape on a point earthwork: its shape is ONE vertex — a drag of it would move the hole off the entity",
                 "context, unchanged: Center View · Select · Properties… · Copy · Paste · Duplicate (the entity menu as it is)"], C.NOTE, 11)

# b: Rotate armed — the units' rotator gizmo, on the bunker
s.text(610, 76, "b  Rotate (R): the same rotator gizmo units use", C.SUB, 12)
s.rect(600, 86, 300, 380, GROUND)
cx, cy = 750, 260
s.rect(cx - 32, cy - 23, 64, 46, BUNKER); s.rect(cx - 40, cy - 31, 80, 12, ROOF)
s.raw(f"<circle cx='{cx}' cy='{cy}' r='70' fill='none' stroke='{C.AMBER}' stroke-width='2' stroke-dasharray='6 4'/>")
s.raw(f"<path d='M{cx} {cy} L{cx} {cy + 70}' stroke='{C.AMBER}' stroke-width='3'/><path d='M{cx - 7} {cy + 60} L{cx} {cy + 74} L{cx + 7} {cy + 60} Z' fill='{C.AMBER}'/>")
s.text(cx + 12, cy + 64, "door 180°", C.AMBER, 12)
s.note(616, 372, ["drag round · release = ONE undo step", "Esc / right-click cancels (unchanged)",
                  "NEW the release writes the earthwork's", "heading (door), not only its transform"], C.SUB, 11)

# c: Details — the point-kind form, its Heading row editable
s.text(930, 76, "c  Details ▸ Ground (CE-6588's point form)", C.SUB, 12)
s.window(920, 86, 300, 230, "Details")
s.tabs(926, 112, 288, [("Ground", FA.EARTH, C.ORANGE), ("Unit", None, None), ("Brain", None, None), ("Components", FA.CODE, C.GREY)], 0)
y = 146
s.form_row(930, y, "Kind", 80, "field", 200, "Bunker", dis=True); y += 26
s.form_row(930, y, "Heading", 80, "field", 120, "180°", border=C.TEAL); s.text(1056, y + 14, "its door · 0 = north, clockwise", C.NOTE, 10.5); y += 26
s.form_row(930, y, "Size", 80, "field", 200, "one log-earth room", dis=True); y += 26
s.form_row(930, y, "Way in", 80, "field", 200, "its door toward the heading", dis=True); y += 26
s.note(930, y + 14, ["NEW Heading is typed: a bearing (0 = north,", "clockwise) of its door / open end;", "ONE undo step; the hole re-bakes",
                     "context, unchanged: Kind · Size · Way in"], C.SUB, 11)
s.note(920, 420, ["the SAME op behind b and c:", "GroundFeatureOps.SetHeading —", "TerrainFeature.HeadingDeg + the transform"], C.TEAL, 11.5)

s.save(sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "docs", "UX", "earthwork-point-edit.svg"))
