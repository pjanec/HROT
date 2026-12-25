# Generates docs/UX/with-its-men-visual.svg - CE-4953 ui half (tutorial handoff W-1): the Add Entity picker's "with its men" switch.
# CE-13182 (found walking tutorial T18): the switch is now THREE choices on its row - with its men / as one unit / empty.
# Regenerate: python3 scripts/gen-with-its-men-mockup.py docs/UX/with-its-men-visual.svg  (needs fonttools; draws through scripts/mockup_kit.py)
# Scope: ONLY the switch above the footer and the side pane's "Men" fact. The gallery, its groups, tiles and footer are CONTEXT, unchanged (R-4393).
import sys
from mockup_kit import Svg, C, FA

W, H = 1400, 640
s = Svg(W, H, title="Add Entity — place a unit WITH ITS MEN, AS ONE UNIT, or EMPTY (CE-4953 W-1, CE-13182)",
        subtitle="Scope: the men choice and the Men fact (green frames). The picker's layout is unchanged (R-4393). Grey = annotation.")

def radio(x, y, on):
    s.raw(f'<circle cx="{x + 8}" cy="{y + 9}" r="7" fill="#1E2A3C" stroke="#56627A"/>')
    if on: s.raw(f'<circle cx="{x + 8}" cy="{y + 9}" r="3.6" fill="#E8E8EE"/>')

def picker(x, y, mode):
    on = mode == "men"
    w, h = 640, 430
    s.window(x, y, w, h, "Add Friendly Entity")
    # sidebar (context)
    s.rect(x + 6, y + 26, 130, h - 70, C.FRAME, op=0.5)
    for i, (g, gl, gc) in enumerate([("Soldiers", FA.PERSON_RIFLE, "#C8C8D0"), ("Vehicles", FA.VAN, "#F29B38"), ("Units", FA.USERS, "#5AA9FF"),
                                     ("Devices", FA.CROSSHAIRS, "#C890E0")]):
        sel = g == "Units"
        if sel: s.rect(x + 8, y + 30 + i * 24, 126, 22, C.NEUTRALSEL, rx=3)
        s.glyph(gl, x + 14, y + 33 + i * 24, gc, 12); s.text(x + 32, y + 45 + i * 24, g)
    # tiles (context)
    for i, name in enumerate(["Fire Team", "Infantry Squad", "Platoon HQ"]):
        tx = x + 146 + i * 118
        s.rect(tx, y + 30, 110, 96, C.NEUTRALSEL if name == "Infantry Squad" else C.NEUTRAL, stroke="#C8C8D4" if name == "Infantry Squad" else None, rx=4)
        s.glyph(FA.USERS, tx + 44, y + 52, "#5AA9FF", 22); s.text(tx + 55, y + 116, name, anchor="middle", sz=11.5)
    # side pane
    px = x + 146; py = y + 140
    s.text(px, py + 14, "Infantry Squad", "#E8E8EE", 13.5, weight="bold")
    s.text(px, py + 34, "Echelon", C.DIS, 12); s.text(px + 90, py + 34, "Squad")
    fy = py + 54
    s.rect(px - 6, fy - 4, 480, 24 if on else 24, "none", stroke="#5BD06A", sw=1.6, rx=3)
    s.text(px, fy + 12, "Men", C.DIS, 12)
    if on:
        s.text(px + 90, fy + 12, "9 — a squad leader and two fire teams of four, with their roles")
    elif mode == "one":
        s.text(px + 90, fy + 12, "9 — as one stochastic unit; it splits into its men near the enemy")
    else:
        s.text(px + 90, fy + 12, "none — it comes empty; attach its men after placing it", C.DIS)
    s.text(px, fy + 36, "DIS", C.DIS, 12); s.text(px + 90, fy + 36, "1.1.225.3.0.0.0", C.DIS)
    # the switch, above the footer
    sy = y + h - 74
    s.rect(px - 6, sy - 4, 480, 27, "none", stroke="#5BD06A", sw=1.6, rx=3)
    for k, (lbl, m, dx) in enumerate([("with its men", "men", 0), ("as one unit", "one", 118), ("empty", "empty", 230)]):
        radio(px + dx, sy, mode == m)
        s.text(px + dx + 22, sy + 14, lbl)
    s.glyph(FA.INFO, px + 302, sy + 3, "#7FB5E6", 12)
    # footer (context)
    s.button(x + w - 140, y + h - 34, 126, "Place on map")
    s.button(x + w - 220, y + h - 34, 70, "Cancel")
    return px, sy, fy

# A: switch ON (the default for a type that can have men)
px, sy, fy = picker(20, 70, "men")
for k, ln in enumerate(["THE CHOICE — only for a type that CAN have men (a TkbCompositionDef with no child blueprints); default WITH ITS MEN; remembered per session.",
                        "with its men ⇒ MembersBirth.Mark(pendingJson) · as one unit ⇒ Aggregate.Resolution = Stochastic in the placement (the one stochastic unit, CE-13182) · empty ⇒ nothing.",
                        "each choice's hover says what it places; ⓘ shows all three  ·  THE MEN FACT follows the choice (the preview never lies)."]):
    s.text(34, 525 + 16 * k, ln, C.SUB, 11.5)

# B: as one unit
picker(740, 70, "one")
s.text(34, 590, "AS ONE UNIT: one stochastic unit standing for its men; it splits into its squads / men near the enemy and merges back when quiet (DESIGN_Stochastic_Unit_UI UI-1).", C.SUB, 11.5)
s.text(34, 606, "EMPTY: the Men fact says it comes empty — CE-4958's text, unchanged.", C.SUB, 11.5)

s.save(sys.argv[1] if len(sys.argv) > 1 else "docs/UX/with-its-men-visual.svg")
