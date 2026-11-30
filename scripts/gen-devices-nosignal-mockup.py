#!/usr/bin/env python3
"""Mockup for docs/designs/training/DESIGN_Training_Stations_And_Equipment.md §19 TST-16 / §22 — the NO SIGNAL banner a replica-served device's view shows when
its replica's feed is not heard (DeviceInputBinding.NoSignal, CE-4737). R-4138 / R-4143. Built on scripts/mockup_kit.py, in the house style of the device sheets.

    python3 scripts/gen-devices-nosignal-mockup.py      # -> docs/designs/devices/mockups/devices-hud-nosignal.svg

SCOPE (R-4151):
  SPECIFIES  what NoSignalHudGizmo draws in a view bound to ANY replica-served device: the banner (box, NO SIGNAL, the replica line), its place and colours.
  CONTEXT    grey dashed, tagged "unchanged": the device's own HUD (here the laser designator's, devices-hud-designator.svg) and the scene.
  PROPOSAL   the banner's place (top centre, clear of every device HUD's top-left status and bottom chips) and its wording.
Panel numbers continue the device sheets (… 16–19).
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mockup_kit import Svg, C

W, H = 1400, 600
PW, PH = 640, 360
AMBER, WHITE, GREY = "#F2C033", "#FFFFFF", "#A0A0AA"
s = Svg(W, H, "Training stations — NO SIGNAL on a replica-served device  (CE-4737, DESIGN_Training_Stations_And_Equipment §19 TST-16)",
        "Full colour = SPECIFIED · grey dashed + 'unchanged' = CONTEXT · the scene is illustrative · one banner for EVERY replica-served device type.")


def esc(t): return str(t).replace("&", "&amp;").replace("<", "&lt;")


def ht(x, y, t, c=WHITE, sz=12, anchor="start", weight="normal", op=1):
    s.raw(f"<text x='{x}' y='{y}' fill='{c}' font-size='{sz}' font-family='Roboto, Segoe UI, Arial, sans-serif' text-anchor='{anchor}' font-weight='{weight}' "
          f"stroke='#000' stroke-width='2.2' stroke-opacity='0.6' paint-order='stroke' opacity='{op}' xml:space='preserve'>{esc(t)}</text>")


def scene(x, y):
    s.raw(f"<rect x='{x}' y='{y}' width='{PW}' height='{PH * 0.55}' fill='#7F9BB0'/>")
    s.raw(f"<rect x='{x}' y='{y + PH * 0.55}' width='{PW}' height='{PH * 0.45}' fill='#5E7A4E'/>")
    s.rect(x, y, PW, PH, "none", stroke=C.BORDER)


def context_hud(x, y):
    """The device's own HUD — CONTEXT (unchanged): drawn grey and dashed."""
    m = 26
    s.rect(x + m, y + m, PW - 2 * m, PH - 2 * m, "none", stroke="#8A8A96", dash="5 4")
    ht(x + 40, y + 50, "LASER DESIGNATOR", GREY, 12, weight="bold", op=0.8)
    ht(x + 40, y + 70, "STATE  STANDBY", GREY, 11, op=0.8)
    ht(x + 40, y + 89, "CODE  1688", GREY, 11, op=0.8)
    cx, cy = x + PW / 2, y + PH / 2
    for sx, sy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
        s.line(cx + sx * 10, cy + sy * 10, cx + sx * 46, cy + sy * 46, "#C8C8D0", 1.2, dash="4 3")
    for i, label in enumerate(("POWER", "LASE", "CODE", "RANGE")):
        s.rect(x + 150 + i * 88, y + PH - 56, 78, 24, "none", stroke="#8A8A96", rx=4, dash="4 3")
        ht(x + 189 + i * 88, y + PH - 40, label, GREY, 10.5, "middle", op=0.8)
    s.text(x + PW - 8, y + PH - 8, "the device's own HUD — unchanged (context)", C.NOTE, 10, anchor="end")


def banner(x, y, replica):
    """SPECIFIED — the NO SIGNAL banner: top centre, 240 × 46 (mockup px), black 70 % with an amber rim, NO SIGNAL bold amber, the replica line below."""
    bx, by, bw, bh = x + PW / 2 - 120, y + 22, 240, 46
    s.rect(bx, by, bw, bh, "#000000", stroke=AMBER, sw=2, rx=4, op=0.7)
    s.rect(bx, by, bw, bh, "none", stroke=AMBER, sw=2, rx=4)
    ht(x + PW / 2, by + 21, "NO SIGNAL", AMBER, 17, "middle", "bold")
    ht(x + PW / 2, by + 38, f"replica {replica}", "#E8E8EE", 10.5, "middle")


x1, y1 = 30, 110
s.text(x1, y1 - 14, "20 · the replica's feed is lost (none heard for 2 s) — the banner", C.TXT, 13, weight="bold")
scene(x1, y1); context_hud(x1, y1); banner(x1, y1, "R-0417")

x2, y2 = 730, 110
s.text(x2, y2 - 14, "21 · the replica is heard again — no banner", C.TXT, 13, weight="bold")
scene(x2, y2); context_hud(x2, y2)

s.note(30, y1 + PH + 30, [
    "SPECIFIED banner: box 240 × 46 (mockup px) at top centre, y 22; black 70 % with an amber rim (2, #F2C033); 'NO SIGNAL' bold 17 amber; 'replica <id>' 10.5 #E8E8EE (a HUD text holds 32 bytes: no advice line).",
    "A HUD click (a Virtual source) while the replica is silent does NOT clear the banner — only a Replica or Tracker source does.",
    "SPECIFIED: one projector (NoSignalHudGizmo) for every replica-served device — drawn when the device is Operated, this node runs its brain, and",
    "  DeviceInputBinding.NoSignal (no Replica / Tracker source heard within DeviceInputMerge.SignalSeconds = 2 s). A device with no ReplicaOf never has a binding ⇒ never a banner.",
    "PROPOSAL: the place (top centre, clear of every device HUD's top-left status block and bottom chips) and the wording.",
    "Judged by tr-device-replica-drop ① (the HUD shows no signal within the expiry) and ③ (the feed returns ⇒ it clears).",
])

os.makedirs("docs/designs/devices/mockups", exist_ok=True)
s.save("docs/designs/devices/mockups/devices-hud-nosignal.svg")
print("wrote docs/designs/devices/mockups/devices-hud-nosignal.svg")
