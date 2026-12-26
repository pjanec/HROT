# Generates docs/UX/door-state-visual.svg — CE-6641: the scenario author sets a door's starting state (DESIGN_Building_Interiors.md §3j "5f").
# House style (R-4143) through scripts/mockup_kit.py. Regenerate: python3 scripts/gen-door-state-mockup.py docs/UX/door-state-visual.svg
# SCOPE (R-4151): only the door's pick, its map menu rows and its Details "Door" tab are specified. The map, the plan, the menu chrome,
# the Details window and its other tabs are CONTEXT, drawn as they are (unchanged).
import sys
from mockup_kit import Svg, C, FA

DOOR_OPEN, DOOR_CLOSED, UNLOCK, HAMMER = 0xf52b, 0xf52a, 0xf09c, 0xf6e3
GREY_LEAF, OPEN_LEAF, LOCK_LEAF, SEL = "#6E6E6E", "#28B43C", "#963CC8", "#56A6FA"
W, H = 1240, 640
s = Svg(W, H, "Door state in the editor — pick a door, set Closed · Open · Locked · Destroyed (CE-6641; house style; scope: the door rows only)")

# ── A: the 2-D map, a house plan, the back door picked and right-clicked ─────────────────────────────
AX, AY = 20, 78
s.text(AX, AY - 8, "A — 2-D map · Edit · right-click the back door (context: the plan and the menu chrome, unchanged)", C.SUB, 12)
s.rect(AX, AY, 560, 380, "#2A2E26", stroke=C.BORDER)
hx, hy, hw, hh = AX + 90, AY + 70, 300, 220
s.rect(hx, hy, hw, hh, "#3B3B40", stroke="#8C8C94", sw=3)          # walls
s.line(hx + 150, hy, hx + 150, hy + hh, "#8C8C94", 2)               # an inner wall
s.text(hx + 160, hy + 20, "CQB House", "#C8C8D0", 11.5)
def leaf(x1, y1, x2, y2, c, w=3.5): s.line(x1, y1, x2, y2, c, w)
leaf(hx - 2, hy + 100, hx - 2, hy + 130, GREY_LEAF)                  # front (west), closed
s.text(hx - 46, hy + 120, "front", C.NOTE, 11)
leaf(hx + 60, hy - 2, hx + 90, hy - 2, LOCK_LEAF)                   # north, locked
s.text(hx + 64, hy - 8, "north", C.NOTE, 11)
leaf(hx + 200, hy + hh + 2, hx + 200, hy + hh + 30, OPEN_LEAF)      # south, open (swung)
s.text(hx + 206, hy + hh + 26, "south", C.NOTE, 11)
# the back (east) door: selected — the leaf drawn in the selection blue, a halo, its pick corridor
s.rect(hx + hw - 6, hy + 92, 12, 46, "none", stroke=SEL, rx=3, sw=1.2, dash="3,2")
leaf(hx + hw + 2, hy + 100, hx + hw + 2, hy + 130, SEL, 4.5)
s.text(hx + hw + 10, hy + 96, "back", "#C8C8D0", 11)
s.menu(hx + hw + 20, hy + 60, 150, [("Open", None, DOOR_OPEN, C.GREEN), ("Unlock", None, UNLOCK, C.AMBER),
                                     ("Break", None, HAMMER, C.RED), "---", ("Center View", "C", None, None), ("Select", "Space", None, None), ("Properties…", None, None, None)])
s.note(AX + 12, AY + 345, ["Leaf colours are the doors layer's (CE-3117): grey closed · green open (swung) · purple locked;",
                            "the picked door is drawn in the selection blue. The pick corridor (dashed) is the leaf, ~5 px at every zoom."], C.SUB)

# ── B: the Details window, the Door tab ──────────────────────────────────────────────────────────────
BX, BY, BW = 620, 78, 420
s.text(BX, BY - 8, "B — Details · the Door tab (context: the window and the Components tab, unchanged)", C.SUB, 12)
s.window(BX, BY, BW, 180, "Details — door: CQB House / back", chip=("Edit mode", "#7FD69A", "#163A24"))
s.tabs(BX + 8, BY + 25, BW - 16, [("Door", DOOR_CLOSED, C.ORANGE), ("Components", FA.CODE, C.GREY)], 0)
LX, CX = BX + 14, BX + 140
s.separator_text(LX, BY + 58, "Door", BX + BW - 14)
s.text(LX, BY + 96, "Door"); s.field(CX, BY + 82, BW - 160, "CQB House · back", c=C.DIS)
s.text(LX, BY + 128, "State")
for i, (g, c) in enumerate([(DOOR_CLOSED, C.GREY), (DOOR_OPEN, C.GREEN), (FA.LOCK, C.VIOLET), (HAMMER, C.RED)]):
    s.glyph_toggle(CX + i * 34, BY + 110, g, c, selected=(i == 2))
s.text(CX + 4 * 34 + 8, BY + 128, "Locked", C.TXT)
s.note(LX, BY + 160, ["one row writes the door's state (the edit framework, one undo step); the word names the chosen one"], C.SUB)

# ── C: the 3-D map, the same door ────────────────────────────────────────────────────────────────────
CX0, CY0 = 620, 300
s.text(CX0, CY0 - 8, "C — 3-D map · the same pick (context: the 3-D leaf, CE-1068/CE-1069, unchanged)", C.SUB, 12)
s.rect(CX0, CY0, 420, 158, "#25303A", stroke=C.BORDER)
s.rect(CX0 + 60, CY0 + 40, 220, 100, "#5A5A60")                       # a wall face
s.rect(CX0 + 150, CY0 + 62, 36, 78, "#8E5E80", stroke=SEL, sw=2)    # the leaf: wood tinted locked purple, selected outline
s.note(CX0 + 296, CY0 + 60, ["a locked leaf: wood", "half-way to purple;", "Open swings it 90°;", "Break removes it"], C.SUB)

# ── D: the flow ─────────────────────────────────────────────────────────────────────────────────────
s.note(20, 490, ["D — the flow: click (2-D or 3-D) selects the door · right-click: Open · Close · Lock · Unlock · Break — only the rows that CHANGE it ·",
                 "Details ▸ Door ▸ State: any of the four · each is ONE edit (Edits.Submit ▸ the Door.State attribute ▸ the door's owner writes DoorState, paused or not) ·",
                 "Ctrl+Z undoes it · File ▸ Save writes it into TerrainObjects (only a door that differs from the terrain) · reopening starts the door that way.",
                 "",
                 "Menu rows by state:  Closed → Open · Lock · Break     Open → Close · Lock · Break     Locked → Open · Unlock · Break",
                 "                     Destroyed → Open · Close · Lock — the author's state, not an actor's verb: no animation time, no reach, no sound.",
                 "As built (2026-12-26): the rows and the Door tab match the real frames; the selection also draws the map's green selection ring (context, unchanged)."], C.SUB)
s.save(sys.argv[1] if len(sys.argv) > 1 else "docs/UX/door-state-visual.svg")
