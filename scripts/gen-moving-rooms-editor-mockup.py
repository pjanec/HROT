#!/usr/bin/env python3
"""Mockup for docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.11 — MOVING ROOMS IN THE EDITOR: a lift car and a train placed,
routed and coupled through the UI (CE-6621…CE-6624; R-4138 / R-4143). Built on scripts/mockup_kit.py.

    python3 scripts/gen-moving-rooms-editor-mockup.py      # -> docs/designs/underground/mockups/moving-rooms-editor.svg

SCOPE (R-4151):
  SPECIFIES  1 Add Entity ▸ Map Graphics: the Lift car and Train car rows · 2 a placed train car born with a route (its two points, the Edit Shape handles)
             · 3 the car's Unit form: the new Track section (what it is, Coupled behind + Couple behind… / Uncouple) and NO soldier rows
             · 4 Add Entity ▸ Buildings: a car's cabin template is no longer listed.
  CONTEXT    dashed / grey, tagged "unchanged": the map, the picker's other groups and tiles, the form's Identity rows.
  PROPOSAL   positions and wording where the design is silent; every control is an existing kit helper (one ImGui call each).
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mockup_kit import Svg, C, FA, text_width

TRAIN, ELEVATOR = 0xf238, 0xe16d          # Font Awesome 6 (the editor's icon font)
W, H = 1460, 1080
s = Svg(W, H, "Moving rooms in the editor — place a lift car and a train, give the train its route, couple its cars  (CE-6621…CE-6624, §7.11)",
        "Full colour = SPECIFIED · grey dashed + 'unchanged' = CONTEXT · every control is one existing ImGui call (the Details forms' kit).")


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


# ── 1 · Add Entity ▸ Map Graphics ─────────────────────────────────────────────────────────────────────────
x, y = 30, 70
y = head(x, y, "1 · ADD ENTITY ▸ Map Graphics — the Lift car and the Train car (CE-6621)",
         "Scope: two new rows of the side-less Map Graphics group, beside the Ladder (the same point tool). Before: neither car was listed anywhere.")
s.window(x, y, 650, 300, "Add Entity — Map Graphics")
s.field(x + 10, y + 30, 300, "Search…", hint=True)
ctx(x + 10, y + 62, 170, 226, "unchanged — groups")
for i, l in enumerate(("Areas & routes", "Props", "Buildings", "Map Graphics")):
    if l == "Map Graphics": s.rect(x + 14, y + 72 + i * 22 - 14, 162, 20, "#2C3A52", rx=2)
    s.text(x + 22, y + 72 + i * 22, l, C.TXT if l == "Map Graphics" else C.DIS, 11.5)
rows = (("Area", FA.POLYGON, C.GREY, False), ("Route", FA.ROUTE, C.GREY, False), ("Ladder", FA.LEVEL_UP, C.GREY, False),
        ("Lift car", ELEVATOR, C.TEAL, True), ("Train car", TRAIN, C.ORANGE, True))
for i, (n, g, gc, new) in enumerate(rows):
    ry = y + 70 + i * 34
    s.rect(x + 196, ry - 4, 440, 30, "#1E2A3D" if n == "Train car" else C.NEUTRAL, stroke="#C8C8D4" if n == "Train car" else "#2E2E36", rx=4)
    s.glyph(g, x + 208, ry + 3, gc if new else C.DIS, 14)
    s.text(x + 232, ry + 15, n, C.TXT if new else C.DIS, 12)
    s.text(x + 620, ry + 15, "point tool · no side" if new else "unchanged", C.NOTE if new else "#8A8A96", 10.5, "end")
s.button(x + 444, y + 268, 92, "Place on map"); s.button(x + 544, y + 268, 92, "Cancel")
y = legend(x, y + 314, "a Lift car row (elevator glyph, teal) and a Train car row (train glyph, orange) in Map Graphics, after the Ladder · the point tool · side-less (an obstacle, like the ladder)",
           "the picker's other groups and rows (unchanged — Add Entity §2f)",
           ["⭐ PlacementToolRegistry.Graphics — the ladder's precedent (CE-3723): side-less obstacles live there.",
            "PROPOSAL: the glyphs and colours (teal = a lift, orange = a train, as the vehicle colours)."])

# ── 2 · a placed train car, born with its route ───────────────────────────────────────────────────────────
x, y = 750, 70
y = head(x, y, "2 · MAP — a placed Train car is BORN WITH A ROUTE (CE-6623); Edit Shape drags its stations",
         "Scope: the route a path car gets at placement (two stations: where it stands, 40 m ahead along its heading) and the existing Edit Shape handles on it.")
s.rect(x, y, 650, 300, "#2B3324", stroke=C.BORDER)
ctx(x + 6, y + 6, 638, 288, "unchanged — the map, the tunnel drawn by terrain")
s.rect(x + 40, y + 120, 570, 60, "#4A4A40", stroke="#6A6A5A")
s.text(x + 50, y + 113, "tunnel (terrain)", "#8A8A96", 10)
cx, cy = x + 110, y + 150
s.rect(cx - 30, cy - 12, 60, 24, "#B87A3A", stroke="#E0A060", rx=3)
s.glyph(TRAIN, cx - 7, cy - 8, "#1B1B20", 14)
ex = x + 560
s.line(cx, cy, ex, cy, C.ACC, sw=2.2, dash="7 4")
for px in (cx, ex):
    s.rect(px - 6, cy - 6, 12, 12, "#FFFFFF", stroke=C.ACC, sw=1.6)
s.text(cx, cy + 34, "station 1 — where it stands", C.SUB, 11, "middle")
s.text(ex, cy + 34, "station 2 — 40 m ahead", C.SUB, 11, "middle")
s.callout(ex - 40, cy - 14, ex - 120, y + 60, ["drag a station; right-click the line ▸ Add point"])
y = legend(x, y + 314, "a path car placed with the point tool gets an EditablePolyline of two points (0, 0) and 40 m along its heading · the route drawn dashed in the accent colour · Edit Shape (the existing tool) drags its stations and adds more",
           "the map and the terrain's tunnel (unchanged); Edit Shape itself (unchanged — VertexEditGizmo)",
           ["⭐ TrackStops.Of reads the route as offsets from the car's origin — exactly the VertexEditGizmo's relative points (§7.6a TR-3).",
            "PROPOSAL: 40 m — long enough to see and drag at the default zoom; a lift car gets nothing (its stops are FOUND, TR-2)."])

# ── 3 · the car's Unit form ───────────────────────────────────────────────────────────────────────────────
x, y = 30, 560
y = head(x, y, "3 · DETAILS ▸ a car's Unit form — the new TRACK section; no soldier rows (CE-6624)",
         "Scope: a Track section for any entity with a Track (what it is, read-only) and, for a path car, the Coupled behind list (Couple behind… / Uncouple). Before: Aboard, Knows about, Commander, Carried by, Carries, Second man — every soldier's row.")
s.window(x, y, 650, 350, "Details — Train Car 2")
s.tabs(x + 6, y + 26, 638, [("Unit", FA.USER, C.BLUE), ("Components", FA.CODE, C.GREY)], 0)
ctx(x + 10, y + 56, 630, 46, "unchanged — Identity (Name, Side)")
s.text(x + 18, y + 74, "Name                Train Car 2", C.DIS, 11.5); s.text(x + 18, y + 92, "Side                   Neutral", C.DIS, 11.5)
ty = y + 112
s.header(x + 10, ty, 630, "Track", TRAIN, C.ORANGE)
lw = 130
s.form_row(x + 16, ty + 30, "Kind", lw, "field", 330, "Train — runs its route, 12 s at each station", dis=True)
s.form_row(x + 16, ty + 54, "Speed", lw, "field", 330, "8 m/s · doors 2 s", dis=True)
s.form_row(x + 16, ty + 78, "Route", lw, "field", 330, "follows Train Car 1 (its own route is not used)", dis=True)
s.separator_text(x + 16, ty + 108, "Coupled behind", x + 630)
s.rect(x + 12, ty + 120, 626, 24, "#2C3A52", rx=2)
s.glyph(TRAIN, x + 22, ty + 124, C.ORANGE, 13); s.text(x + 42, ty + 136, "Train Car 1", C.TXT, 12)
s.text(x + 200, ty + 136, "8.6 m behind", C.NOTE, 11.5)
s.button(x + 540, ty + 122, 92, "Uncouple", glyph=FA.XMARK, gc=C.RED)
s.button(x + 20, ty + 152, 140, "Couple behind…", glyph=FA.LINK, gc=C.GREEN)
s.text(x + 172, ty + 166, "pick the car in front on the map or in the list", C.NOTE, 11)
s.text(x + 20, ty + 196, "(Aboard · Knows about · Commander · Carried by · Carries · Second man — gone: a car is not a soldier)", "#8A8A96", 10.5)
y = legend(x, y + 364, "Track header (train glyph) · Kind / Speed / Route read-only lines from the type and the coupling · Coupled behind: one row — the car in front, how far behind — Uncouple · Couple behind… picks the car in front (refused: itself, not a train car, a loop) · the soldier rows hidden for a car",
           "Identity rows and the Components tab (unchanged)",
           ["⭐ A FormList like Commander; its Add writes the new Track.CoupleTo attribute (the car in front's network id; the distance is measured on the owner) — the DeviceLink precedent.",
            "PROPOSAL: the gap is where the author put it (WYSIWYG): place car 2 behind car 1, then couple."])

# ── 4 · Buildings: no cabin templates ─────────────────────────────────────────────────────────────────────
x, y = 750, 560
y = head(x, y, "4 · ADD ENTITY ▸ Buildings — a car's CABIN is not a building (CE-6622)",
         "Scope: the Buildings group drops every template a TKB type wears as its deck or cabin (Lift cabin, Train car, Swift deck…). Before: 'Lift cabin' placed a static 2 × 2 m box that never moves — next to no Lift car at all.")
s.window(x, y, 650, 300, "Add Entity — search 'lift'")
s.field(x + 10, y + 30, 300, "lift")
tiles = (("Lift cabin", "a car's cabin", False), ("Lift house", "3 storeys, 10 × 6 m", True), ("Lift car", "Map Graphics", True))
for i, (n, sub, keep) in enumerate(tiles):
    tx, ty2 = x + 14 + i * 210, y + 70
    s.rect(tx, ty2, 196, 150, C.NEUTRAL if keep else "#1A1A1E", stroke="#2E2E36" if keep else C.RED, rx=5, dash=None if keep else "5 3")
    s.rect(tx + 10, ty2 + 10, 176, 90, "#2B3324" if keep else "#15151A", rx=4)
    if n == "Lift car": s.glyph(ELEVATOR, tx + 82, ty2 + 38, C.TEAL, 30)
    s.text(tx + 98, ty2 + 120, n, C.TXT if keep else C.DIS, 12, "middle")
    s.text(tx + 98, ty2 + 138, sub, C.NOTE if keep else C.RED, 10.5, "middle")
s.line(x + 14, y + 70, x + 210, y + 220, C.RED, sw=1.6); s.line(x + 210, y + 70, x + 14, y + 220, C.RED, sw=1.6)
y = legend(x, y + 314, "a building template named by any TKB DeckLayoutDto (a car's cabin, a ship's deck) is left out of Buildings · the search then finds the Lift house and the Lift car",
           "the search box and the other tiles (unchanged)",
           ["⭐ One rule, from the TKB: the cabins are whatever the types name — no list of names to keep in step.",
            "PROPOSAL: hidden, not greyed (a cabin alone is never what an author wants)."])

os.makedirs("docs/designs/underground/mockups", exist_ok=True)
s.save("docs/designs/underground/mockups/moving-rooms-editor.svg")
print("wrote docs/designs/underground/mockups/moving-rooms-editor.svg")
