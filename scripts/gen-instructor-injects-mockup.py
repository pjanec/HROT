# Generates docs/UX/instructor-injects-visual.svg — CE-13428 "the instructor inserts an incident" in Window ▸ Game master
# (DESIGN_Scenario_Macros.md §1.1), house style (R-4143).
# Regenerate: python3 scripts/gen-instructor-injects-mockup.py docs/UX/instructor-injects-visual.svg
# CE-15055 (found walking T119): state A is drawn just after the click on Car bomb — the map is armed, Run now waits for the place.
# Scope: the NEW "Insert an incident" row ONLY. The rest of the Game master (its "Run an action" form, Run now, the skill rows) is context — unchanged.
import sys
from mockup_kit import Svg, C, FA
W, H = 1240, 560
s = Svg(W, H, "Insert an incident — Window ▸ Game master (CE-13428; scope: the Incidents row; the rest of the window is unchanged context)")
# ── A: the window, a running exercise ────────────────────────────────
AX, AY = 20, 70
s.text(AX, AY - 8, "A — Game master, Live and running", C.SUB, 12)
s.window(AX, AY, 560, 450, "Game master")
s.text(AX + 12, AY + 44, "Insert an incident", C.TXT, 13, weight="bold")
s.note(AX + 12, AY + 62, ["Pick one, click its place on the map, then Run now."], C.DIS, 11.5)
rows = [("Street fight", FA.USERS, C.ORANGE), ("Traffic accident", FA.VAN, C.AMBER), ("Bomb", FA.FIRE, C.RED),
        ("Car bomb", FA.FIRE, C.RED), ("Ram, then blast", FA.FIRE, C.RED), ("Civilian car", FA.VAN, C.BLUE)]
for i, (label, g, gc) in enumerate(rows):
    x = AX + 12 + (i % 3) * 178; y = AY + 78 + (i // 3) * 30
    s.button(x, y, 170, label, glyph=g, gc=gc)
s.line(AX + 10, AY + 146, AX + 550, AY + 146)
# context: the existing form, now holding the InsertMacro step
s.text(AX + 12, AY + 168, "Run an action", C.SUB, 12.5)
s.note(AX + 12, AY + 184, ["(unchanged) Pick an action, fill its arguments, Run. It becomes a one-shot rule."], C.DIS, 11.5)
s.form_row(AX + 12, AY + 200, "Act", 90, "combo", 300, "InsertMacro", glyph=FA.BOLT, gc=C.ORANGE)
s.form_row(AX + 12, AY + 230, "Macro", 90, "combo", 300, "inject/incident-car-bomb", glyph=FA.CUBES, gc=C.VIOLET)
s.form_row(AX + 12, AY + 260, "At", 90, "field", 200, "no place yet")
s.button(AX + 312, AY + 260, 110, "[Picking...]", glyph=FA.CROSSHAIRS, gc=C.TEAL)
s.form_row(AX + 12, AY + 290, "Heading", 90, "field", 80, "90")
s.button(AX + 12, AY + 330, 110, "Run now", glyph=FA.PLAY, gc=C.DIS, dis=True)
s.text(AX + 132, AY + 346, "click its place on the map first", C.DIS, 12)
s.line(AX + 10, AY + 366, AX + 550, AY + 366)
s.note(AX + 12, AY + 388, ["(unchanged) the skill rows per side"], C.DIS, 11.5)
s.callout(AX + 560, AY + 100, AX + 600, AY + 100, ["NEW: one button per macro in macros/inject/,", "its tooltip the macro's What line; greyed", "with the reason outside a running Live exercise", "(the same rule as the instructor's End)"])
s.callout(AX + 560, AY + 245, AX + 600, AY + 245, ["CE-15055: the click fills the existing form, open,", "and ARMS the map: the next click is its place.", "Run now waits for it — no second path"])
# ── B: disabled ──────────────────────────────────────────────────────
BX, BY = 820, 410
s.text(BX, BY - 8, "B — in Edit / not started", C.SUB, 12)
s.window(BX, BY, 400, 110, "Game master")
s.text(BX + 12, BY + 44, "Insert an incident", C.DIS, 13, weight="bold")
s.button(BX + 12, BY + 60, 170, "Car bomb", glyph=FA.FIRE, gc=C.DIS, dis=True)
s.note(BX + 192, BY + 78, ["the exercise is not running"], C.DIS, 11.5)
s.save(sys.argv[1])
