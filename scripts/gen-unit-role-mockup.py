# Generates docs/UX/unit-role-visual.svg - CE-4951 (Lifecycle Review LC-23): a man's ROLE in his squad on the Unit form.
# Regenerate: python3 scripts/gen-unit-role-mockup.py docs/UX/unit-role-visual.svg  (needs fonttools; draws through scripts/mockup_kit.py)
# Scope: ONLY the Role row under the Commander list. The rest of the Unit form is CONTEXT, drawn unchanged (DESIGN_Details_Forms.md panel A).
import sys
from mockup_kit import Svg, C, FA

W, H = 1520, 660
s = Svg(W, H, title="Unit form — a man's ROLE in his squad (CE-4951, LC-23)",
        subtitle="Scope: the Role row only (green frame). Everything else is the existing Unit form, unchanged. Annotations in grey are not drawn by the app.")

def unit_form(x, y, has_commander, open_combo=False):
    w, h = 470, 300 if has_commander else 250
    s.window(x, y, w, h, "Details — Rifleman 3 (US, Friend)", chip=("Edit mode", "#7FD69A", "#163A24"))
    s.tabs(x + 8, y + 25, w - 16, [("Unit", FA.USER, "#5AA9FF"), ("Crew & cargo", FA.VAN, "#F29B38"), ("Orders", FA.ROUTE, "#5BD06A"),
                                    ("Brain", FA.BRAIN, "#E8A0C8")], 0)
    lx, cx, cw = x + 14, x + 150, w - 196
    yy = y + 62
    s.separator_text(lx, yy, "Identity", x + w - 14); yy += 24
    s.text(lx, yy + 14, "Name"); s.field(cx, yy, cw, "Rifleman 3"); yy += 25
    s.text(lx, yy + 14, "Type"); s.field(cx, yy, cw, "Rifleman (US)", dis=True); yy += 30
    s.separator_text(lx, yy, "Command", x + w - 14); yy += 24
    s.text(lx, yy + 14, "Commander")
    if has_commander:
        s.glyph(FA.USERS, cx, yy + 3, "#5AA9FF", 12); s.text(cx + 18, yy + 14, "Alpha 1 (Squad)")
        s.button(cx + cw - 64, yy, 64, "Detach")
        yy += 25
        s.button(cx, yy, 110, "Commander...", glyph=FA.PLUS, gc="#7FD69A"); yy += 30
        top = yy - 4
        s.rect(x + 6, top, w - 12, 29, "none", stroke="#5BD06A", sw=1.6, rx=3)
        s.text(lx, yy + 14, "Role")
        s.combo(cx, yy, cw, "Machine gunner", glyph=FA.CROSSHAIRS, gc="#F29B38")
        s.glyph(FA.INFO, x + w - 34, yy + 3, "#7FB5E6", 12)
        role_y = yy
        yy += 29
        return (x, y, w, cx, cw, role_y)
    else:
        s.text(cx, yy + 14, "no commander", C.DIS); yy += 25
        s.button(cx, yy, 110, "Commander...", glyph=FA.PLUS, gc="#7FD69A")
        return (x, y, w, cx, cw, None)

# ---------- panel A: a man in a squad — the Role row, the combo open ----------
ax, ay, aw, cx, cw, ry = unit_form(20, 70, True)
roles = [("#", "Leads"), ("Squad leader", None, FA.STAR, "#E8C060"), ("Team leader", None, FA.STAR, "#C8C8D0"),
         ("Commander", None, 0xf521, "#FFB333"),   # as built (CE-4951): offered because HeldItems / the slot table read it; Crown, as the ORBAT's leader key
         "---", ("#", "Fights as"), ("Rifleman (no special role)", None, FA.PERSON_RIFLE, "#C8C8D0"),
         ("Automatic rifleman", None, FA.CROSSHAIRS, "#F29B38"), ("Machine gunner", None, FA.CROSSHAIRS, "#F29B38"),
         ("Grenadier", None, FA.FIRE, "#F07850"), ("Marksman", None, FA.TARGET, "#7FB5E6"), ("Anti-tank", None, FA.SHIELD, "#C890E0"),
         "---", ("Medic", None, FA.HEART, "#F06070"), ("Wingman", None, FA.USER, "#C8C8D0")]
s.menu(cx, ry + 21, cw, roles)
s.callout(cx + cw + 22, ry + 10, 540, ry - 40, ["ROLE — shown only while he HAS a commander (a role is",
                                                  "his job IN that squad). The words are the squad plays'",
                                                  "TacticalDesignation values; 'Rifleman' = Undefined."])
s.callout(cx + cw + 4, ry + 60, 540, ry + 60, ["the menu groups leaders / fighting roles / support;",
                                                "each glyph in the colour of its meaning (R-4139)"])
s.callout(ax + aw - 28, ry + 10, 540, ry + 160, ["ⓘ hover: \"What the squad's plays read: the machine",
                                                  "gunner goes first into the base of fire, the team leader",
                                                  "takes over when the squad leader falls, the medic is",
                                                  "sent for a man who is down.\""])   # as built

# ---------- panel B: no commander — no Role row ----------
unit_form(1030, 70, False)
s.text(1044, 345, "NO COMMANDER: no Role row (nothing to have a role in).", C.SUB, 11.5)
s.text(1044, 362, "As today: the Commander list reads \"no commander\".", C.SUB, 11.5)

# ---------- panel C: attaching — the role he arrives with (no new dialog) ----------
bx, by = 540, 505
s.text(bx, by + 12, "ON ATTACH — no new dialog (Commander... and an ORBAT drop stay one step):", "#E8E8EE", 12.5, weight="bold")
for i, ln in enumerate(["the role travels in the ONE write (EditOp.SetCommander), never Undefined (Edits.cs:230);",
                        "its default is read from his kit: MG → Machine gunner · automatic rifle → Automatic rifleman ·",
                        "medkit → Medic · AT launcher → Anti-tank · grenade launcher → Grenadier · DMR → Marksman ·",
                        "else Rifleman. A unit's first man defaults to Squad leader only if the unit has none.",
                        "Change it on the Role row (panel A); a saved scenario keeps it (R-4277 rail: set, save, reload)."]):
    s.text(bx, by + 34 + 16 * i, ln, C.SUB, 11.5)

s.save(sys.argv[1] if len(sys.argv) > 1 else "docs/UX/unit-role-visual.svg")
