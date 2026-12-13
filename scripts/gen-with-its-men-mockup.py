# Generates docs/UX/with-its-men-visual.svg - CE-4953 ui half (tutorial handoff W-1): the Add Entity picker's "with its men" switch.
# Regenerate: python3 scripts/gen-with-its-men-mockup.py docs/UX/with-its-men-visual.svg  (needs fonttools; draws through scripts/mockup_kit.py)
# Scope: ONLY the switch above the footer and the side pane's "Men" fact. The gallery, its groups, tiles and footer are CONTEXT, unchanged (R-4393).
import sys
from mockup_kit import Svg, C, FA

W, H = 1400, 640
s = Svg(W, H, title="Add Entity — place a squad WITH ITS MEN (CE-4953, W-1)",
        subtitle="Scope: the switch and the Men fact (green frames). The picker's layout is unchanged (R-4393). Grey = annotation.")

def picker(x, y, on):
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
    else:
        s.text(px + 90, fy + 12, "none — it comes empty; attach its men after placing it", C.DIS)
    s.text(px, fy + 36, "DIS", C.DIS, 12); s.text(px + 90, fy + 36, "1.1.225.3.0.0.0", C.DIS)
    # the switch, above the footer
    sy = y + h - 74
    s.rect(px - 6, sy - 4, 480, 27, "none", stroke="#5BD06A", sw=1.6, rx=3)
    s.checkbox(px, sy, on)
    s.text(px + 26, sy + 14, "with its men")
    s.glyph(FA.INFO, px + 120, sy + 3, "#7FB5E6", 12)
    # footer (context)
    s.button(x + w - 140, y + h - 34, 126, "Place on map")
    s.button(x + w - 220, y + h - 34, 70, "Cancel")
    return px, sy, fy

# A: switch ON (the default for a type that can have men)
px, sy, fy = picker(20, 70, True)
for k, ln in enumerate(["THE SWITCH — only for a type that CAN have men (a TkbCompositionDef with no child blueprints); default ON.",
                        "ON ⇒ MembersBirth.Mark(pendingJson) before the point tool is armed; OFF ⇒ nothing (placed empty, as today).",
                        "ⓘ hover: \"Places the squad with its men around the click.\"  ·  THE MEN FACT follows the switch (the preview never lies)."]):
    s.text(34, 525 + 16 * k, ln, C.SUB, 11.5)

# B: switch OFF
picker(740, 70, False)
s.text(34, 590, "OFF: the Men fact says it comes empty — exactly today's text (CE-4958). The switch is remembered per session.", C.SUB, 11.5)

s.save(sys.argv[1] if len(sys.argv) > 1 else "docs/UX/with-its-men-visual.svg")
