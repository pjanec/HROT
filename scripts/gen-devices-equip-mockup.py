#!/usr/bin/env python3
"""Mockup for docs/designs/devices/DESIGN_Simulated_Devices.md §3.10b — EQUIP: the editor gives a unit a device, links it and pairs it (SD-S5e, D-172–D-178;
R-4138 / R-4143). Built on scripts/mockup_kit.py (the ImGui house style of the Details forms and the map menus).

    python3 scripts/gen-devices-equip-mockup.py      # -> docs/designs/devices/mockups/devices-equip.svg

SCOPE (R-4151):
  SPECIFIES  27 the map right-click's Equip ▸ submenu · 28 the Unit form's new Kit list (rows, Take away, Equip…, the footer) · 29 the ONE type picker narrowed
             to Devices · 30 the new Device form (Sends to, Controls).
  CONTEXT    dashed / grey, tagged "unchanged": the map, the rest of the context menu, the Unit form's other rows and lists (Aboard, Knows about), the picker's
             other filters.
  PROPOSAL   positions where the design is silent; every control is an existing kit helper (one ImGui call each, Details forms §6.2).
Panel numbers continue the device sheets (… 24–26 the link sheet).
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mockup_kit import Svg, C, FA, text_width

VIDEO = 0xf03d
W, H = 1460, 1680
s = Svg(W, H, "Simulated devices — EQUIP: give a unit a device, link it, pair it  (SD-S5e, DESIGN_Simulated_Devices §3.10b, D-172–D-184)",
        "Full colour = SPECIFIED · grey dashed + 'unchanged' = CONTEXT · every control is one existing ImGui call (the Details forms' kit).")

DEV = (("Binoculars", FA.BINOCULARS, C.TEAL, "641"), ("Laser rangefinder", FA.CROSSHAIRS, C.RED, "640"),
       ("Laser designator", FA.TARGET, C.RED, "643"), ("Drone ground station", VIDEO, C.BLUE, "642"))


def ctx(x, y, w, h, tag):
    s.rect(x, y, w, h, "none", stroke="#8A8A96", dash="4 3")
    s.text(x + w - 3, y - 3, tag, "#8A8A96", 9.5, "end")


def para(x, y, t, c, sz=11, w=640, lead=13.5):
    words, cur = t.split(" "), ""
    for word in words:
        trial = (cur + " " + word).strip()
        if cur and text_width(trial, sz) > w: s.text(x, y, cur, c, sz); y += lead; cur = word
        else: cur = trial
    s.text(x, y, cur, c, sz)
    return y + lead


def head(x, y, title, scope):
    s.text(x, y, title, "#E8E8EE", 13.5, weight="bold")
    return para(x, y + 18, scope, C.NOTE, 11, 650) + 4


def legend(x, y, specs, ctxs, notes=()):
    s.text(x, y, "SPECIFIES", C.GREEN, 10.5, weight="bold"); y = para(x + 66, y, specs, C.SUB, 11, 580)
    s.text(x, y + 2, "CONTEXT", "#8A8A96", 10.5, weight="bold"); y = para(x + 66, y + 2, ctxs, C.NOTE, 11, 580)
    for n in notes: y = para(x, y + 2, n, C.PEND if n.startswith("PROPOSAL") else C.NOTE, 10.5, 650)
    return y


# ── 27 · the map right-click ──────────────────────────────────────────────────────────────────────────────
x, y = 30, 70
y = head(x, y, "27 · MAP — right-click a soldier ▸ Equip ▸ a device type (the quick path)",
         "Scope: the Equip ▸ entry of a PERSON's context menu and its submenu of device types; a full kit greys them with the reason.")
s.rect(x, y, 650, 340, "#2B3324", stroke=C.BORDER)                                           # the map (context)
ctx(x + 6, y + 6, 638, 328, "unchanged — the map")
s.rect(x + 90, y + 120, 14, 14, "#5AA9FF", rx=7); s.text(x + 110, y + 132, "Rifleman 2", C.SUB, 11.5)
mx, my = x + 118, y + 40
mh = s.menu(mx, my, 210, [("#", "Rifleman 2"), ("Move to", None, FA.ROUTE, C.BLUE), ("Possess (FPS)", None, FA.GAMEPAD, C.VIOLET),
                          ("Embark…", None, FA.VAN, C.ORANGE), "---", ("Equip", "▸", FA.PLUS, C.GREEN), "---", ("Delete", "Del", FA.TRASH, C.RED)])
ctx(mx - 4, my - 4, 218, mh + 8, "unchanged — the menu")
s.rect(mx + 2, my + 4 + 22 * 4 + 9 + 2, 206, 20, "#3369AD", rx=2)                             # Equip highlighted
s.glyph(FA.PLUS, mx + 10, my + 4 + 22 * 4 + 9 + 4, C.GREEN, 12.5); s.text(mx + 30, my + 4 + 22 * 4 + 9 + 17, "Equip", C.TXT)
s.text(mx + 200, my + 4 + 22 * 4 + 9 + 17, "▸", C.TXT, 12, "end")
sx, sy = mx + 212, my + 4 + 22 * 4 + 9
s.menu(sx, sy, 250, [("#", "Into his kit (2 of 4 free)")] + [(n, None, g, gc) for (n, g, gc, _) in DEV])
s.menu(x + 20, y + 236, 300, [("#", "Another soldier — kit full")] + [(n, None, g, gc, "kit full — 4 of 4") for (n, g, gc, _) in DEV[:2]])
y = legend(x, y + 354, "Equip ▸ on a person's right-click · the submenu header says where it goes and how much room is left · one row per device TYPE in its colour · a full kit greys every row with the reason",
           "the map · the menu's other entries (unchanged)",
           ["⭐ A pick = DeviceEquip.Equip(world, him, type) — the same action as the Kit list's Equip… (D-173).",
            "PROPOSAL: Equip sits after Embark…; the header line is mine."])

# ── 28 · the Unit form's Kit list ─────────────────────────────────────────────────────────────────────────
x, y = 750, 70
y = head(x, y, "28 · DETAILS ▸ Unit form ▸ the new KIT list",
         "Scope: the Kit list (rows, Take away, Equip…, the footer) — the third list of the Unit form, after Aboard and Knows about.")
s.window(x, y, 650, 290, "Details — Rifleman 2")
s.tabs(x + 6, y + 26, 638, [("Unit", FA.USER, C.BLUE), ("Brain", FA.BRAIN, C.VIOLET), ("Components", FA.CODE, C.GREY)], 0)
ctx(x + 10, y + 56, 630, 64, "unchanged — the Unit form's rows, Aboard, Knows about")
for i, l in enumerate(("Name                Rifleman 2", "Aboard              not aboard              Board…", "Knows about     —                              Add…")):
    s.text(x + 18, y + 74 + i * 18, l, C.DIS, 11.5)
ky = y + 130
s.header(x + 10, ky, 630, "Kit", FA.CUBES, C.ORANGE)
rows = (("Kit 1", DEV[1]), ("Kit 2", DEV[0]))
for i, (seat, (n, g, gc, _)) in enumerate(rows):
    ry = ky + 28 + i * 26
    if i == 0: s.rect(x + 12, ry - 2, 626, 24, "#2C3A52", rx=2)
    s.text(x + 22, ry + 14, seat, C.NOTE, 12)
    s.glyph(g, x + 100, ry + 3, gc, 13); s.text(x + 120, ry + 14, n)
    s.button(x + 540, ry, 92, "Take away", glyph=FA.XMARK, gc=C.RED)
fy = ky + 28 + 2 * 26 + 6
s.button(x + 20, fy, 100, "Equip…", glyph=FA.PLUS, gc=C.GREEN)
s.text(x + 132, fy + 14.5, "2 of 4 kit stations free", C.NOTE, 11.5)
s.callout(x + 380, ky + 34, x + 450, ky + 10, ["select a row ⇒ the Device form (30)"])
y = legend(x, y + 304, "the Kit list: one row per carried device — its kit seat, its icon in its colour, its name — Take away per row · Equip… opens the type picker on Devices (29) · the footer counts the free kit stations · a selected row opens the Device form",
           "the Unit form's rows and its lists Aboard / Knows about (unchanged)",
           ["⭐ A FormList like Aboard; its Add picks a TYPE (FormList.AddType, D-174). In replay the list is read-only (Details forms §2.4).",
            "PROPOSAL: the list's place after Knows about; the cubes icon."])

# ── 29 · the type picker on Devices ───────────────────────────────────────────────────────────────────────
x, y = 30, 620
y = head(x, y, "29 · THE TYPE PICKER, narrowed to DEVICES (after Equip…)",
         "Scope: the Devices filter of the ONE type picker (the gallery) and its device tiles — a coloured glyph until SD-S5d's looks give pictures (D-177).")
s.window(x, y, 650, 300, "Equip Rifleman 2 — pick a device")
s.field(x + 10, y + 30, 300, "Search…", hint=True)
fx = x + 320
for i, (lab, on) in enumerate((("All", False), ("Devices", True))):
    w = s.chip(fx, y + 29, lab, arrow=False, border=C.ACC if on else None); fx += w + 6
ctx(fx + 4, y + 27, 650 - (fx - x) - 18, 24, "unchanged — other filters")
for i, (n, g, gc, t) in enumerate(DEV):
    tx, ty = x + 14 + i * 157, y + 66
    sel = i == 1
    s.rect(tx, ty, 148, 150, "#1E2A3D" if sel else C.NEUTRAL, stroke="#C8C8D4" if sel else "#2E2E36", rx=5, sw=1.4)
    s.rect(tx + 10, ty + 10, 128, 96, "#15151A", rx=4)
    s.glyph(g, tx + 52, ty + 36, gc, 40)
    s.text(tx + 74, ty + 124, n, C.TXT, 11.5, "middle")
    s.text(tx + 74, ty + 140, f"TKB {t}", C.NOTE, 10, "middle")
s.button(x + 444, y + 268, 92, "Equip", glyph=FA.PLUS, gc=C.GREEN); s.button(x + 544, y + 268, 92, "Cancel")
y = legend(x, y + 314, "the Devices filter chip selected · one tile per Gen.Device type, its glyph in its colour on a dark tile, the name and the type id · the selection framed · Equip / Cancel",
           "the picker's search and other filters (unchanged — Add Entity §2f)",
           ["⭐ The same picker as the map's Add Entity — devices are in its Devices group too (D-179); Equip… opens it on that group.",
            "PROPOSAL: the window title names the unit being equipped."])

# ── 30 · the Device form ──────────────────────────────────────────────────────────────────────────────────
x, y = 750, 620
y = head(x, y, "30 · DETAILS ▸ the new DEVICE form (a selected Kit row, or a loose device)",
         "Scope: Type, where it is, the LINK (Sends to, Receives from — D-119, D-183), STACKING (Stacked on, Carries — D-182) and Controls (D-147).")
s.window(x, y, 650, 420, "Details — Binoculars (Rifleman 2, Kit 2)")
s.tabs(x + 6, y + 26, 638, [("Device", FA.BINOCULARS, C.TEAL), ("Components", FA.CODE, C.GREY)], 0)
lw = 130
s.form_row(x + 16, y + 58, "Type", lw, "field", 300, "Binoculars  (TKB 641)", dis=True)
s.form_row(x + 16, y + 82, "Where", lw, "field", 300, "Rifleman 2 — Kit 2", dis=True)
s.separator_text(x + 16, y + 110, "Link", x + 630)
s.form_row(x + 16, y + 132, "Sends to", lw, "combo", 300, "— none —", hint=True)
s.form_row(x + 16, y + 156, "Sends to (2)", lw, "combo", 300, "— none —", hint=True)
s.form_row(x + 16, y + 180, "Receives from", lw, "field", 300, "Laser rangefinder — Rifleman 2", dis=True)
s.glyph(FA.CROSSHAIRS, x + 16 + lw + 306, y + 183, C.RED, 12)
s.separator_text(x + 16, y + 210, "Stacking", x + 630)
s.form_row(x + 16, y + 232, "Stacked on", lw, "combo", 300, "Laser rangefinder — Rifleman 2", glyph=FA.CROSSHAIRS, gc=C.RED)
s.form_row(x + 16, y + 256, "Carries", lw, "field", 300, "— nothing on its stacking station —", hint=True, dis=True)
s.button(x + 16 + lw + 310, y + 256, 80, "Take off", glyph=FA.XMARK, gc=C.RED, dis=True)
s.separator_text(x + 16, y + 286, "Controls", x + 630)
s.form_row(x + 16, y + 308, "Controls", lw, "field", 300, "— this device controls nothing —", hint=True, dis=True)
s.note(x + 16, y + 348, ["Stacked on lists only devices with a FREE stacking station that accepts this one; '— not stacked —' takes it off.",
                         "A drone ground station shows 'Controls 1 [Drone (recon) 3]  [Pick on map]' — narrowed to drones (D-175)."], C.NOTE, 11)
y = legend(x, y + 434, "Type and Where (read-only: a kit seat, a station, a stack, or 'lying at x, y') · Sends to / Sends to (2) combos (DeviceLinks Peer0 / Peer1) · Receives from (read-only, the devices whose links name this one) · Stacked on — a combo of devices with a free stacking station · Carries + Take off · Controls (narrowed pick fields)",
           "the Components tab (unchanged — Details forms §3.1)",
           ["⭐ Stacked on moves the device through the one embark path as an edit command (D-182); every link row writes an authored EntityLink (D-175).",
            "PROPOSAL: the three captioned groups Link · Stacking · Controls; the explanation lines."])

# ── 31 · a device placed LOOSE ────────────────────────────────────────────────────────────────────────────
x, y = 30, 1250
y = head(x, y, "31 · MAP — Add Entity ▸ Devices: a device placed LOOSE on the ground, ready to be taken (D-179, D-180)",
         "Scope: the Devices group of the Add Entity palette, the placement ghost, and the loose device on the map (its symbol until SD-S5d's lying form). The palette's other groups and the map are context.")
s.rect(x, y, 1370, 300, "#2B3324", stroke=C.BORDER)
ctx(x + 6, y + 6, 1358, 288, "unchanged — the map")
s.window(x + 20, y + 20, 300, 260, "Add Entity")
gy = y + 50
ctx(x + 28, gy, 284, 46, "unchanged — other groups")
for i, l in enumerate(("Infantry", "Vehicles")): s.text(x + 40, gy + 18 + i * 18, l, C.DIS, 11.5)
s.header(x + 28, gy + 56, 284, "Devices", FA.CUBES, C.ORANGE)
for i, (n, g, gc, t) in enumerate(DEV):
    ry = gy + 84 + i * 24
    if i == 0: s.rect(x + 30, ry - 2, 280, 22, "#2C3A52", rx=2)
    s.glyph(g, x + 44, ry + 2, gc, 12.5); s.text(x + 64, ry + 14, n)
gx, gy2 = x + 520, y + 150                                                                    # the placement ghost
s.raw(f"<circle cx='{gx}' cy='{gy2}' r='22' fill='none' stroke='{C.ACC}' stroke-width='1.5' stroke-dasharray='5 3'/>")
s.glyph(FA.BINOCULARS, gx - 9, gy2 - 9, C.TEAL, 18, op=0.6)
s.text(gx + 30, gy2 + 5, "click to place — on the ground", C.SUB, 11.5)
lx, ly = x + 900, y + 140                                                                     # a placed loose device
s.rect(lx - 16, ly - 16, 32, 32, "#15151A", stroke=C.TEAL, rx=4, sw=1.4); s.glyph(FA.BINOCULARS, lx - 9, ly - 9, C.TEAL, 18)
s.text(lx + 24, ly - 2, "Binoculars", C.TXT, 12); s.text(lx + 24, ly + 14, "loose — ready to be taken", C.NOTE, 11)
s.rect(lx - 60, ly + 70, 12, 12, "#5AA9FF", rx=6); s.text(lx - 42, ly + 81, "Rifleman 2 (possessed)", C.SUB, 11.5)
s.tooltip(lx - 70, ly + 96, 250, ["Take — Binoculars   (F)", "into his kit: Kit 3 (2 of 4 free)"], edge=C.GREEN)
y = legend(x, y + 314, "Add Entity ▸ a Devices group with the four types in their colours · the placement ghost (dashed ring + the device's glyph) · a placed device lying loose: its symbol, its name, 'loose — ready to be taken' · the possessed trainee's use prompt offers Take into his next free kit station",
           "the map, the palette's other groups (unchanged — Add Entity §2f)",
           ["⭐ Take is the existing verb, now offered for any portable Mountable (D-180); the device then appears in his Kit list (28).",
            "PROPOSAL: the symbol box for a loose device until SD-S5d draws it lying (D-181); the prompt's wording."])

os.makedirs("docs/designs/devices/mockups", exist_ok=True)
s.save("docs/designs/devices/mockups/devices-equip.svg")
print("wrote docs/designs/devices/mockups/devices-equip.svg")
