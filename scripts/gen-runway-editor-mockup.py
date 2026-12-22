# Generates docs/designs/air-attack/runway-editor.svg — CE-13144, the runway in the editor (DESIGN_Airfields_And_Runways §17), house style (R-4143).
# Regenerate: python3 scripts/gen-runway-editor-mockup.py [out.svg]
# SCOPE (R-4151): the Earthworks flyout's Runway entry, the draw panel's runway rows, the Terrain Details tab of a runway with its warnings (the same lines
# appear in the Problems window), a plane snapping to a parking spot, and (c) the plane's Home runway Details tab (CE-13141's HomeRunway). CONTEXT, unchanged: the Editor Toolbar window, the 2-D terrain plan's paved colour
# (TerrainPlan2D.PavedFill), the draw panel's frame and place (TerrainDrawPanel.cs), label-first Details, the placement ghost and its hint.
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mockup_kit import Svg, C, FA

PAVED, GROUND = "#4E5056", "#33452C"
s = Svg(1240, 660, "Runway in the editor (CE-13144) - scope: the palette entry, the draw panel, the runway's Details tab, the plane's snap, the plane's Home runway tab. Everything else is unchanged context.")

# a1: the Earthworks flyout
s.text(20, 76, "a  Editor Toolbar > Earthworks", C.SUB, 12)
s.menu(20, 86, 190, [("Berm", None, FA.MOUNTAIN, C.ORANGE), ("Bunker", None, FA.MOUNTAIN, C.ORANGE), "---", ("Runway", None, FA.PLANE, C.BLUE)])
# a2: the draw panel
s.rect(20, 210, 270, 92, C.POPUP, stroke=C.ACC, rx=4)
s.glyph(FA.PLANE, 32, 220, C.BLUE, 13); s.text(52, 231, "Runway — click the other end")
s.text(32, 258, "Width", C.SUB); s.field(92, 244, 60, "45 m"); s.text(164, 258, "1 200 m · Enter ends", C.NOTE)
s.text(32, 286, "300 m or longer; pads are added", C.NOTE, 11.5)

# a3: Details - Terrain tab of a runway
s.window(310, 66, 420, 300, "Details — Runway", chip=None)
s.tabs(318, 92, 404, [("Terrain", FA.MOUNTAIN, C.ORANGE)])
s.text(322, 140, "Width"); s.field(432, 126, 70, "45.0 m")
s.text(322, 168, "Length"); s.text(432, 168, "700 m")
s.text(322, 196, "Ends"); s.text(432, 196, "09 · 27, pads on the right of 09, 6 spots each")
s.separator_text(322, 214, "Contents", 718)
s.text(322, 248, "700 × 45 m paved, graded (at most 1.5 %) · planes park on its pads")
for i, line in enumerate(["700 m is shorter than A-10C's take-off run (950 m)",
                          "700 m is shorter than A-10C's landing need (1 050 m)",
                          "building 9 m above the 3.0° approach to 27, 180 m out"]):
    y = 270 + i * 22
    s.glyph(FA.WARNING, 322, y, C.ERR, 12); s.text(342, y + 11, line, C.ERR)
s.note(322, 350, ["red lines: the same text the Problems window lists"], C.NOTE)

# b: a plane snapping to a spot
s.text(760, 76, "b  placing a plane near a pad (2-D map)", C.SUB, 12)
s.rect(750, 86, 470, 330, GROUND)
s.rect(770, 290, 440, 60, PAVED)                      # the strip
s.rect(770, 350, 200, 56, PAVED)                      # the pad
for k in range(6): s.rect(778 + k * 31, 376, 22, 22, "none", stroke="#9A9CA6", dash="3 2")
s.line(780, 320, 1200, 320, "#E8E8EE", 2, dash="14 10")
s.glyph(FA.PLANE, 809, 376, C.GREY, 22, op=0.95)        # a parked plane: its spot is taken
s.glyph(FA.PLANE, 841, 376, C.BLUE, 22, op=0.55)        # the ghost on the next free spot
s.rect(838, 373, 28, 28, "none", stroke=C.OK, sw=1.6)
s.raw("<path d='M905 366 l0 14 4 -3 3 7 3 -1 -3 -7 5 0 z' fill='#FFFFFF'/>")   # cursor
s.text(905, 340, "A-10C", C.TXT, 13); s.text(905, 356, "snapped: a parking spot · Ctrl: free", C.SUB, 12)
s.note(760, 440, ["dashed = TerrainRunway.Spot (not drawn). Nearest FREE spot within 60 m,",
                  "parked, nose along the runway. Ctrl: as today (airborne over the click)."], C.NOTE)

# c: the plane's Details - Home runway tab
s.text(20, 492, "c  Details of a plane that uses a runway", C.SUB, 12)
s.window(20, 502, 460, 134, "Details — A-10C", chip=None)
s.tabs(28, 528, 444, [("Home runway", FA.PLANE, C.BLUE)])
s.text(32, 576, "Home runway"); s.field(150, 562, 310, "Runway · 09/27 (700 m)        ▾")
s.note(32, 604, ["parking the plane on a pad spot sets it; the author's choice stays"], C.NOTE)
s.menu(500, 556, 300, [("none (the one it starts at)", None, FA.XMARK, C.GREY), ("Runway · 09/27 (700 m)", None, 0xf5b0, C.BLUE), ("Runway 2 · 18/36 (1200 m)", None, 0xf5b0, C.BLUE)])
s.text(500, 548, "the pick: every runway of the scenario", C.SUB, 12)

s.save(sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "docs", "designs", "air-attack", "runway-editor.svg"))
