# NOTE — unreal-ig ➜ ui: a relief background for the 2-D map (design it, do not just build it)

<!--STATUS
state: LIVE
updated: 2026-12-07
current-answer: §1 the request · §4 the questions to design
related-designs:
  - docs/DESIGN_Terrain_From_OSM.md §8 — owns the background OPTIONS (M1 / M2 / M4 open, M3 dropped); this note is the user's approval of M2
  - docs/DESIGN_Terrain_Height.md TH-H — deferred "a 2-D hillshade or contour layer"
  - Hrot/Engine/Hrot.Presentation/Map2D/TerrainLayer2D.cs — today's 2-D terrain layer (vector plan, cached render texture)
-->

From the unreal-ig lane, `2026-12-07`.

## 1. The request

While porting demo scenarios to Štěchovice (to film them for showcases), I drew overview maps of the terrain from its
input set to choose sites. The user saw them and asked for the same look in HROT's 2-D map:

> 🔒 User, verbatim: *"The 2D maps you are showing, where they come from? They look amazing. I would like to have those in the HROT 2D map.
> Any chance to using them as the map background for hrot 2d map?"* — and, approving: *"please send the 2D map drawing mechanism description
> with the sample to HROT UI line. Not to blindly implement it, but to think about how to do it. For different zooms without rendering always
> the full size and so on, similar optimizations. By the way, how the houses are rendered, the forest areas, the water, the roads, this is good.
> What is missing is the intersections of the roads."*

⇒ the user approves **option M2** of `DESIGN_Terrain_From_OSM.md` §8 (*"a background RENDERED BY HROT from the input set … + hillshade
from the heights"*), as a **design task for the ui lane**: how to draw it at every zoom without rendering the full image each time.
⛔ Not a spec. The prototype below is a throwaway Python script; it shows the look and the data, not the architecture.

## 2. What the prototype draws, and from what

All from `assets/terrain-input/Stechovice/` (scenario coordinates = input-set local + (2021, 2128)):

| layer | source | how |
|---|---|---|
| relief shading | `heights/heights.f32` (30 m grid, 137 × 145, rows north-first) + `heights.json` | bilinear height per pixel → gradient → lit from the north-west, multiplied into a sand base colour |
| contours every 10 m | same heights | the pixels where `floor(z / 10)` changes, darkened |
| woods, scrub | `vegetation/woods.geojson`, `scrub.geojson` | translucent green fills |
| water | `water/water.geojson` | blue fill |
| roads | `roads/roads.net.xml` (SUMO net, **input-set local coordinates**, `netOffset` already applied) | every lane **including the junction-internal ones**, every `<junction shape>` filled; a dark casing pass, then the fill pass, so roads merge at intersections |
| buildings | `buildings/buildings.geojson` | red fills |

📌 The user's *"intersections of the roads are missing"* was a prototype bug, now fixed. It skipped SUMO's `function="internal"` edges, which
are exactly the lanes through a junction, and drew no junction shapes. A second bug in the version the user first saw: the roads lacked the
(2021, 2128) offset, so they sat ~2.9 km south-west of the rest. Both are fixed in the script below.

**Sample:** two renders were shown to the user in chat (no images in git). To regenerate them: save the script below as `overview.py`, then
`python overview.py <repo> full.png` (2 m/px, 2033 × 2152 px) and `python overview.py <repo> village.png 1500 500 2300 1200 0.5` (a 0.5 m/px close-up).

## 3. What the samples show that matters for the design

| observation | why it matters |
|---|---|
| ⭐ **HROT's 2-D plan ALREADY draws woods, scrub, water, open strips and buildings** (`TerrainPlan2D.Emit` — the `world.Surfaces` loop; buildings with damage, floor plans and labels) | ⛔ a baked background that also carries them would be a **second implementation** of the same layers. Baked buildings would be wrong after damage. ⭐ The obvious split: bake ONLY what HROT does not draw (relief, contours, maybe roads); keep the live vector plan on top. Whether the plan's fills should then look like the sample (the user likes those colours) is a style question for the same design |
| ⚠ at 0.5 m/px the 30 m height grid shows as **squares** in the shading | bilinear heights have creased slopes. A close zoom needs a smooth (bicubic) height or a pre-blurred gradient. ⚠ Importer revision 6 may store finer heights in HROT; I did not check |
| ⚠ a dark line runs down two-lane roads | each lane is drawn on its own with its casing. Draw one stroke per edge at the edge's full width instead |
| roads: HROT has a road network (`RoadNetworkMigrationModule`, traffic) | ⛔ not measured whether the 2-D map draws roads today. If it does, roads are a third "draw it live vs bake it" question |

## 4. The questions to design (the user asked for THINKING, not building)

1. **Zoom pyramid.** One full image at the finest scale is ≈ 8000² px for Štěchovice at 0.5 m/px. Tiles at several scales
   (e.g. 256 px tiles at 8 / 4 / 2 / 1 / 0.5 m/px), made on demand for the tiles in view, kept in a GPU-texture LRU, drawn under
   `TerrainLayer2D`'s plan? Or one modest image (2 m/px, the design's ≈ 3000 px) plus vector contours drawn live at close zooms?
2. **Where it is made:** at import, stored beside the terrain (the design's M2 wording: *"stored with the terrain as one low-resolution
   georeferenced JPEG"*), or at load in the background from the loaded `TerrainWorld` + height grid? The second also covers terrains with
   no input set (hand-authored demo terrains). ⛔ Not checked whether those have one.
3. **What is baked vs live** (§3 row 1): one implementation per layer (CLAUDE.md "shared and unified").
4. **Frame cost:** the HOT PATH rule (no per-frame allocation, no LINQ). The layer already caches its plan in a render texture
   (`TerrainLayer2D` `_cache`), so a background texture fits that pattern.
5. **Mockup first** (R-4143): a UI design gets a mockup before it is built. The two samples are a starting point, not that mockup.

## 5. The prototype (scratch quality, Python + numpy + Pillow)

```python
"""Stechovice overview for choosing scenario sites: hillshade + woods + water + buildings + roads, a 250 m grid in SCENARIO coordinates
(origin = the terrain's south-west corner = input-set local + (2021, 2128)). Usage: python overview.py <repo> <out.png> [x0 y0 x1 y1 m_per_px]"""
import json, math, struct, sys, xml.etree.ElementTree as ET
import numpy as np
from PIL import Image, ImageDraw, ImageFont

repo, out = sys.argv[1], sys.argv[2]
INP = repo + '/assets/terrain-input/Stechovice'
OX, OY = 2021.0, 2128.0
x0, y0, x1, y1, mpp = (0, 0, 4066, 4304, 2.0) if len(sys.argv) < 8 else tuple(float(a) for a in sys.argv[3:8])
W, H = int((x1 - x0) / mpp), int((y1 - y0) / mpp)

meta = json.load(open(INP + '/heights/heights.json'))
cols, rows, cs = meta['cols'], meta['rows'], meta['cellSize']
hx, hy = meta['originX'] + OX, meta['originY'] + OY
h = np.frombuffer(open(INP + '/heights/heights.f32', 'rb').read(), dtype='<f4').reshape(rows, cols)[::-1]  # row 0 = south

def px(x, y):
    return ((x - x0) / mpp, (y1 - y) / mpp)

# heights on the image grid (bilinear)
gx = (x0 + (np.arange(W) + 0.5) * mpp - hx) / cs
gy = (y1 - (np.arange(H) + 0.5) * mpp - hy) / cs
GX, GY = np.meshgrid(np.clip(gx, 0, cols - 1.001), np.clip(gy, 0, rows - 1.001))
i, j = GX.astype(int), GY.astype(int)
tx, ty = GX - i, GY - j
Z = h[j, i] * (1 - tx) * (1 - ty) + h[j, i + 1] * tx * (1 - ty) + h[j + 1, i] * (1 - tx) * ty + h[j + 1, i + 1] * tx * ty
dzdx = np.gradient(Z, axis=1) / mpp
dzdy = -np.gradient(Z, axis=0) / mpp
shade = np.clip(0.6 + 0.9 * (-dzdx * 0.7 + dzdy * 0.7) / np.sqrt(1 + dzdx ** 2 + dzdy ** 2), 0.25, 1.0)
base = np.stack([235 * shade, 228 * shade, 205 * shade], -1)
img = Image.fromarray(base.astype('uint8'), 'RGB')
d = ImageDraw.Draw(img, 'RGBA')

def polys(path, kind_filter=None):
    for f in json.load(open(path, encoding='utf-8'))['features']:
        g = f['geometry']
        ps = [g['coordinates']] if g['type'] == 'Polygon' else g['coordinates'] if g['type'] == 'MultiPolygon' else []
        for p in ps:
            yield f.get('properties', {}), [px(a + OX, b + OY) for a, b, *_ in p[0]]

for _, p in polys(INP + '/vegetation/woods.geojson'):
    if len(p) > 2: d.polygon(p, fill=(60, 130, 60, 110))
for _, p in polys(INP + '/vegetation/scrub.geojson'):
    if len(p) > 2: d.polygon(p, fill=(120, 160, 80, 80))
for _, p in polys(INP + '/water/water.geojson'):
    if len(p) > 2: d.polygon(p, fill=(70, 120, 210, 230))
# roads (SUMO net; its coordinates are input-set local => + (OX, OY)). Every lane INCLUDING the junction-internal ones, every junction's
# shape filled, drawn in two passes (dark casing, then the fill) so roads merge at intersections instead of ending in gaps.
def road_geometry():
    lanes, juncs = [], []
    root = ET.parse(INP + '/roads/roads.net.xml').getroot()
    for e in root.iter('edge'):
        for ln in e.iter('lane'):
            if 'pedestrian' == ln.get('allow'): continue
            pts = [tuple(map(float, q.split(',')[:2])) for q in ln.get('shape', '').split()]
            if len(pts) > 1: lanes.append(([px(x + OX, y + OY) for x, y in pts], float(ln.get('width', 3.2))))
    for j in root.iter('junction'):
        if j.get('type') == 'internal': continue
        pts = [tuple(map(float, q.split(',')[:2])) for q in j.get('shape', '').split()]
        if len(pts) > 2: juncs.append([px(x + OX, y + OY) for x, y in pts])
    return lanes, juncs
try:
    lanes, juncs = road_geometry()
    for colour, extra in (((70, 60, 50, 255), 1.6), ((236, 226, 196, 255), 0.0)):
        for q in juncs: d.polygon(q, fill=colour)
        for pts, wd in lanes:
            w = max(1, int(round((wd + extra) / mpp)))
            d.line(pts, fill=colour, width=w, joint='curve')
            if w > 2:
                r = w / 2
                for x, y in (pts[0], pts[-1]): d.ellipse((x - r, y - r, x + r, y + r), fill=colour)
except Exception as ex:
    print('roads:', ex)
for _, p in polys(INP + '/buildings/buildings.geojson'):
    if len(p) > 2: d.polygon(p, fill=(150, 40, 40, 230))
# contours every 10 m (cheap: mark pixels crossing a 10 m level)
lv = np.floor(Z / 10)
edge = (np.abs(np.diff(lv, axis=0, prepend=lv[:1])) + np.abs(np.diff(lv, axis=1, prepend=lv[:, :1]))) > 0
ca = np.array(img); ca[edge] = (ca[edge] * 0.55).astype('uint8'); img = Image.fromarray(ca); d = ImageDraw.Draw(img, 'RGBA')
# grid
step = 250 if (x1 - x0) > 1500 else 100
font = ImageFont.load_default()
for gxv in np.arange(math.ceil(x0 / step) * step, x1, step):
    d.line([px(gxv, y0), px(gxv, y1)], fill=(0, 0, 0, 90), width=1)
    d.text((px(gxv, y1)[0] + 2, 2), str(int(gxv)), fill=(0, 0, 0), font=font)
for gyv in np.arange(math.ceil(y0 / step) * step, y1, step):
    d.line([px(x0, gyv), px(x1, gyv)], fill=(0, 0, 0, 90), width=1)
    d.text((2, px(x0, gyv)[1] + 2), str(int(gyv)), fill=(0, 0, 0), font=font)
img.save(out)
print(out, img.size, 'z', float(Z.min()), float(Z.max()))
```
