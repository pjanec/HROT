#!/usr/bin/env python3
"""Review aid for the device HUD projectors (docs/designs/devices/DESIGN_Simulated_Devices.md, R-4138 / R-4146): draws the HUD runs a test dumped as JSON
(HROT_HUD_DUMP=<dir> dotnet test ... --filter FireControlUnitHudGizmoTests.SDS4_ReviewDump) onto a plain mock scene, one 1280 x 720 PNG per panel plus a
contact sheet, so the real projector output can be looked at beside the mockup (docs/designs/devices/mockups/devices-hud-sight.svg).

    python3 scripts/render-hud-dump.py <dump dir> [<out dir>]

Not a rail: it only draws primitives (text, line, box, disc, triangle) - no gizmo font, so text widths differ a little from the game's.
"""
import json, os, sys
from PIL import Image, ImageDraw, ImageFont

W, H = 1280, 720
FONT = next((p for p in ("C:/Windows/Fonts/segoeui.ttf", "C:/Windows/Fonts/arial.ttf", "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf") if os.path.exists(p)), None)
BOLD = next((p for p in ("C:/Windows/Fonts/segoeuib.ttf", "C:/Windows/Fonts/arialbd.ttf", "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf") if os.path.exists(p)), FONT)


def scene():
    im = Image.new("RGBA", (W, H))
    d = ImageDraw.Draw(im)
    hz = int(H * 0.56)
    for y in range(H):
        t = y / H
        c = (91 + int(100 * t), 135 + int(76 * t), 184 + int(43 * t)) if y < hz else (107 - int(33 * (y - hz) / (H - hz)), 126 - int(36 * (y - hz) / (H - hz)), 74 - int(23 * (y - hz) / (H - hz)))
        d.line([(0, y), (W, y)], fill=c + (255,))
    d.polygon([(0, hz), (260, hz - 40), (520, hz - 12), (780, hz - 60), (W, hz - 14), (W, hz)], fill=(76, 94, 73, 255))
    cx, cy = W // 2, H // 2 + 6                                                   # one tank under the reticle
    d.rectangle([cx - 40, cy - 12, cx + 40, cy + 12], fill=(91, 99, 80, 255)); d.rectangle([cx - 20, cy - 24, cx + 20, cy - 10], fill=(75, 83, 66, 255))
    d.line([(cx + 16, cy - 18), (cx + 62, cy - 20)], fill=(75, 83, 66, 255), width=5)
    return im


def draw(prims):
    im = scene()
    for p in prims:
        layer = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        d = ImageDraw.Draw(layer)
        c = tuple(p["c"]); s = p["s"]
        if s == "Text":
            size = max(6, int(round(p["w"] * 10)))   # a text carries its pixel size in ThicknessU16 as-is (the dump divides by 10)
            f = ImageFont.truetype(BOLD if size > 0 else FONT, size) if BOLD else ImageFont.load_default()
            anchor = {0: "ls", 1: "ms", 2: "rs"}[p["a"]]
            d.text((p["x"], p["y"]), p["t"], font=f, fill=c, anchor=anchor, stroke_width=2, stroke_fill=(0, 0, 0, 150))
            d.text((p["x"], p["y"]), p["t"], font=f, fill=c, anchor=anchor)
        elif s == "Line":
            d.line([(p["x1"], p["y1"]), (p["x2"], p["y2"])], fill=c, width=max(1, round(p["w"])))
        elif s == "Box2D":
            box = [p["cx"] - p["ex"], p["cy"] - p["ey"], p["cx"] + p["ex"], p["cy"] + p["ey"]]
            if p["f"][3] > 0: d.rectangle(box, fill=tuple(p["f"]))
            if c[3] > 0 and p["w"] > 0: d.rectangle(box, outline=c, width=max(1, round(p["w"])))
        elif s == "Sphere":
            box = [p["cx"] - p["r"], p["cy"] - p["r"], p["cx"] + p["r"], p["cy"] + p["r"]]
            if p["f"][3] > 0: d.ellipse(box, fill=tuple(p["f"]))
            if c[3] > 0 and p["w"] > 0: d.ellipse(box, outline=c, width=max(1, round(p["w"])))
        elif s == "FilledTriangle":
            d.polygon([tuple(p["a"]), tuple(p["b"]), tuple(p["cc"])], fill=c)
        else:
            continue
        im = Image.alpha_composite(im, layer)
    return im.convert("RGB")


def main():
    src = sys.argv[1]
    out = sys.argv[2] if len(sys.argv) > 2 else os.path.join(src, "png")
    os.makedirs(out, exist_ok=True)
    names = sorted(f[:-5] for f in os.listdir(src) if f.endswith(".json"))
    shots = []
    for n in names:
        im = draw(json.load(open(os.path.join(src, n + ".json"), encoding="utf-8")))
        im.save(os.path.join(out, n + ".png"))
        shots.append((n, im))
    cols = 3
    th = (W // 2, H // 2)
    rows = (len(shots) + cols - 1) // cols
    sheet = Image.new("RGB", (cols * th[0], rows * (th[1] + 22)), (27, 27, 31))
    d = ImageDraw.Draw(sheet)
    for i, (n, im) in enumerate(shots):
        x, y = (i % cols) * th[0], (i // cols) * (th[1] + 22)
        d.text((x + 6, y + 3), n, fill=(230, 230, 238))
        sheet.paste(im.resize(th), (x, y + 20))
    sheet.save(os.path.join(out, "contact-sheet.png"))
    print("wrote", len(shots), "panels to", out)


main()
