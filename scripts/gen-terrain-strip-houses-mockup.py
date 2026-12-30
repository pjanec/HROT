# Generates docs/UX/terrain-strip-houses.svg — CE-6592 (ui, user-approved "houses in the Terrain strip"), house style (R-4143).
# SCOPE (R-4151): ONLY the house rows (with their separator) in the Terrain strip's Buildings dropdown. CONTEXT, drawn as measured and UNCHANGED: the strip window,
# its tiles, the three building-edit rows and their ✓ (frame walked 2026-12-26).
# Regenerate: python3 scripts/gen-terrain-strip-houses-mockup.py
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mockup_kit import Svg, C, FA

# the building templates a house row places: every assets/buildings template except vehicle decks ("frameZ"), the lift / train cabins, and the two the Earthworks
# family already places (bunker, underground post)
HOUSES = ["barn", "courtyard-house", "cqb-house", "frame-platform", "house-2f", "house-3f", "ladder-house", "ladder-tower", "lift-house",
          "market-hall", "office-4f", "shed", "shop-2f", "timber-house"]
title = lambda i: (i.replace('-', ' ')[0].upper() + i.replace('-', ' ')[1:])

W, H = 620, 570
s = Svg(W, H, "Terrain strip ▸ Buildings ▾ — the houses (CE-6592)", "NEW: the separator and the house rows. Everything else unchanged.")
x, y = 20, 62
s.window(x, y, 478, 66, "Terrain")
tiles = [(0xf245, C.TXT), (0xf1bb, C.GREEN), (0xf1bb, C.GREEN), (0xf7a4, C.GREY), (FA.VAN, C.GREY), (FA.MOUNTAIN, C.GREEN), (FA.TRASH, C.RED), (0xf773, C.BLUE), (0xf4d8, C.GREEN)]
tx = x + 8
for i, (g, gc) in enumerate(tiles):
    s.glyph_toggle(tx, y + 28, g, gc, i == 0); tx += 32
    if i:
        s.rect(tx - 2, y + 28, 10, 26, C.NEUTRAL, stroke="#2E2E36", rx=3); s.raw(f"<path d='M{tx} {y + 39} l3 4 l3 -4 z' fill='{C.TXT}'/>"); tx += 14
    if i == 6: bar = tx - 14
items = [("Remove building", "✓", FA.TRASH, C.RED), ("Make enterable", None, FA.PEN, C.GREEN), ("Add door", None, 0xf52b, C.TEAL), "---"]
items += [(title(i), None, 0xe3af, C.ORANGE) for i in HOUSES]
s.menu(bar, y + 56, 190, items)
s.note(20, H - 30, ["A house row arms Add Entity's own placement (one house, fitted to the ground); its tooltip: storeys, footprint.",
                    "The face keeps the member chosen last, as every strip family does."])
s.save("docs/UX/terrain-strip-houses.svg")
