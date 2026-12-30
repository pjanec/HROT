#!/usr/bin/env python3
"""terrain-to-unreal.py — one HROT terrain package → a GeoTIFF heightmap + a GeoJSON of its features, for Unreal's Landscape Combinator.

CE-4651 (docs/designs/IG/DRAFT_Unreal_Image_Generator.md, option A; HANDOFF_Coordinator_To_Windows_Unreal_Terrain.md §2).

    python scripts/terrain-to-unreal.py assets/terrain/<name> <out-folder> [--crs auto|local]

Needs:  pip install rasterio pyproj numpy

Writes into <out-folder>:
    <name>.height.tif       float32 GeoTIFF, one pixel per HROT height POST — the post at the pixel's NORTH-WEST CORNER (UL-4: where
                            Landscape Combinator puts its vertex), north row first
    <name>.vectors.geojson  buildings (Polygon: height, building_levels, base_z, template), walls (LineString: material, height,
                            thickness), surfaces (Polygon: class open / forest / water), prisms (Polygon: clutter, height),
                            lone trees (Point), roads (LineString, sampled from roads.json's Hermite segments: lanes, lane_width)
    <name>.<kind>s.geojson  the same features, one file per kind (buildings, roofs, walls, surfaces, prisms, trees, roads), in WGS84
                            lon / lat (UL-5: Landscape Combinator's spline importer reads every vector file as EPSG:4326)
    <name>.height.r16       the same heights as uint16 for tools/unreal/HrotTerrain (UL-9), north row first; frame.json "unreal" holds
                            its exact placement (location, scale, components)
    <name>.frame.json       the frame used: CRS, the local → projected offset, the grid size — what the import / the checks read; "thermal" = the
                            fixed thermal classes and bare ground's (CE-4662 TD-9: every vector feature carries "thermal_class" — the image
                            generator's ground material map, a DRIVER, never a temperature)

The frame (local x east, y north, metres):
    * a terrain with frame.utm (the importer's): EPSG:326zz / 327zz, E = x + e0 + corner[0], N = y + n0 + corner[1] — exact (UTM §12.3).
    * a terrain with only origin (lat, lon): a transverse Mercator centred on the origin (+proj=tmerc +lat_0 +lon_0 +k=1), E = x, N = y.
      ⚠ HROT's own frame there is a TANGENT PLANE (WGS84Transform), not this TM — both agree within millimetres over a few km, and the
      landscape is placed by these numbers, not by lat / lon.
    * --crs local: no projection at all (the coordinates are HROT's local metres) — for Landscape Combinator's "skip coordinate conversion".
Building footprints come from assets/buildings/<template>.building.json, placed as HROT does (TerrainBuildingExpander: the template's
origin at the point, turned counter-clockwise by `rotation`°); height = the sum of the storeys.
"""
import argparse, json, math, os, struct, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))   # terrain_look

import numpy as np

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))


# ── heights ──────────────────────────────────────────────────────────────────────────────────────────────────────────────────
def read_asc(path):
    """ESRI ASCII grid → (z[rows][cols] with row 0 = SOUTH, x0, y0 = the south-west POST, cell)."""
    with open(path, encoding="utf-8") as f:
        tokens = f.read().split()
    header, i = {}, 0
    while i < len(tokens) and not _is_number(tokens[i]):
        header[tokens[i].lower()] = float(tokens[i + 1]); i += 2
    cols, rows, cell = int(header["ncols"]), int(header["nrows"]), header["cellsize"]
    x0 = header["xllcenter"] if "xllcenter" in header else header["xllcorner"] + cell / 2
    y0 = header["yllcenter"] if "yllcenter" in header else header["yllcorner"] + cell / 2
    z = np.array(tokens[i:i + cols * rows], dtype=np.float64).reshape(rows, cols)[::-1]   # the file's first row is the NORTH edge
    nd = header.get("nodata_value")
    if nd is not None and (z == nd).any():
        raise SystemExit(f"{path}: NODATA posts are not supported by the export")
    return z.astype(np.float32), x0, y0, cell


def _is_number(s):
    try: float(s); return True
    except ValueError: return False


def read_heights(path):
    """HROT's tiled height store (TerrainHeightTiles, "HRTH" v1) → (z row 0 = SOUTH, x0, y0, cell)."""
    with open(path, "rb") as f:
        data = f.read()
    magic, version, cols, rows = struct.unpack_from("<IiII", data, 0)
    if magic != 0x48545248 or version != 1:
        raise SystemExit(f"{path}: not an HRTH v1 height store")
    x0, y0, cell = struct.unpack_from("<ddd", data, 16)
    tile, tx, ty = struct.unpack_from("<III", data, 40)
    tiles = np.frombuffer(data, dtype="<f4", offset=52, count=tx * ty * tile * tile).reshape(ty, tx, tile, tile)
    z = tiles.transpose(0, 2, 1, 3).reshape(ty * tile, tx * tile)[:rows, :cols]   # tiles south row first, each row 0 = south
    return np.ascontiguousarray(z, dtype=np.float32), x0, y0, cell


# ── the frame ────────────────────────────────────────────────────────────────────────────────────────────────────────────────
def frame_of(terrain, mode):
    from pyproj import CRS
    fr = (terrain.get("frame") or {}).get("utm")
    if mode == "local":
        return None, (0.0, 0.0), "local metres (no CRS)"
    if fr:
        corner = (terrain.get("frame") or {}).get("corner") or [0, 0]
        south = str(fr.get("hemisphere", "N")).upper().startswith("S")
        epsg = (32700 if south else 32600) + int(fr["zone"])
        return CRS.from_epsg(epsg), (fr["e0"] + corner[0], fr["n0"] + corner[1]), f"EPSG:{epsg} (UTM frame)"
    o = terrain["origin"]
    crs = CRS.from_proj4(f"+proj=tmerc +lat_0={o['lat']!r} +lon_0={o['lon']!r} +k=1 +x_0=0 +y_0=0 +datum=WGS84 +units=m +no_defs")
    return crs, (0.0, 0.0), "transverse Mercator at the origin"


# ── features ─────────────────────────────────────────────────────────────────────────────────────────────────────────────────
_templates = {}
TEMPLATE_DIRS = []   # the terrain's own buildings/ first (an imported terrain generates one template per house), then the shared ones


def template(name):
    if name not in _templates:
        for d in TEMPLATE_DIRS:
            path = os.path.join(d, f"{name}.building.json")
            if os.path.exists(path):
                with open(path, encoding="utf-8") as f:
                    _templates[name] = json.load(f)
                break
        else:
            raise SystemExit(f"building template '{name}' not found in {TEMPLATE_DIRS}")
    return _templates[name]


def place(points, at, deg):
    c, s = math.cos(math.radians(deg)), math.sin(math.radians(deg))
    return [(at[0] + x * c - y * s, at[1] + x * s + y * c) for x, y in points]


def ring(points):
    pts = [tuple(p[:2]) for p in points]
    return pts if pts[0] == pts[-1] else pts + [pts[0]]


def hermite(seg, step=2.0):
    cp = seg["controlPoints"]
    p0, t0, p1, t1 = (np.array([cp[k]["x"], cp[k]["y"]], dtype=float) for k in ("p0", "t0", "p1", "t1"))
    n = max(2, int(math.ceil(np.linalg.norm(p1 - p0) / step)) + 1)
    out = []
    for t in np.linspace(0.0, 1.0, n):
        h00, h10, h01, h11 = 2*t**3 - 3*t**2 + 1, t**3 - 2*t**2 + t, -2*t**3 + 3*t**2, t**3 - t**2
        q = h00 * p0 + h10 * t0 + h01 * p1 + h11 * t1
        out.append((float(q[0]), float(q[1])))
    return out


# ── thermal classes (CE-4662, docs/designs/thermal/DESIGN_Thermal_Drivers.md TD-9) ─────────────────────────────────────────────────
SHARED_MATERIALS = os.path.join(REPO, "FDP", "Toolkits", "Fdp.Toolkits", "Terrain", "Data", "materials.json")
DEFAULT_MATERIAL = "concrete"   # TerrainMaterialLibrary.DefaultMaterial: a panel / house that names no material
THERMAL_CLASSES = ["asphalt", "concrete", "brick", "metal", "glass", "wood", "soil-dry", "soil-wet", "sand", "grass", "dense-vegetation", "water", "snow"]   # TerrainThermalClass.All


def thermal_library(folder):
    """The material library a node reads (the shared materials.json, overlaid by the terrain folder's own materials.json) as
    (material name -> thermalClass, surface name -> thermalClass) — the SAME file and keys TerrainMaterialLibrary parses."""
    by_mat, by_surf = {}, {}
    for path in (SHARED_MATERIALS, os.path.join(folder, "materials.json")):
        if not os.path.exists(path): continue
        with open(path, encoding="utf-8") as f:
            d = json.load(f)
        for k, v in (d.get("materials") or {}).items():
            if isinstance(v, dict) and v.get("thermalClass"): by_mat[k] = v["thermalClass"]
        for k, v in (d.get("surfaceThermalClasses") or {}).items():
            if not k.startswith("$"): by_surf[k] = v
    return by_mat, by_surf


def features(folder, terrain, world):
    feats, counts, roof_of = [], {}, {}
    by_mat, by_surf = thermal_library(folder)

    def thermal(material):   # ⭐ CE-4662 — the class of a material (an unnamed one is the default material's)
        return by_mat.get(material or DEFAULT_MATERIAL)

    def add(geom_type, coords, props):
        feats.append({"type": "Feature", "properties": props, "geometry": {"type": geom_type, "coordinates": coords}})
        counts[props["hrot_kind"]] = counts.get(props["hrot_kind"], 0) + 1

    for f in world["features"]:
        p, g = f["properties"], f["geometry"]
        kind = p.get("kind")
        label = str(p.get("label", ""))
        if kind == "building" and g["type"] == "Polygon" and label.endswith("-roof"):
            # an imported terrain models a house's ROOF as its own prism on top of the walls ("<id>-roof", baseZ = the eaves): in Unreal it
            # is that house's roof, not another building from the ground ⇒ its own file, and the house gets its roof height
            add("Polygon", [ring(g["coordinates"][0])], {"hrot_kind": "roof", "parent": label[:-5], "height": p.get("height"),
                                                          "base_z": p.get("baseZ"), "name": label, "thermal_class": thermal(p.get("material"))})
            roof_of[label[:-5]] = p.get("height")
            continue
        if kind == "building":
            if g["type"] == "Point":   # a template placement
                t = template(p["template"])
                height = float(t["height"]) if t.get("solid") else sum(float(s["height"]) for s in t["storeys"])
                levels = 1 if t.get("solid") else len(t["storeys"])
                fp = ring(place(t["footprint"], g["coordinates"], float(p.get("rotation", 0))))
                extra = {"template": p["template"], "base_z": p.get("baseZ"), "origin": list(g["coordinates"][:2]),
                         "rotation": float(p.get("rotation", 0))}   # terrain_look builds the house from its template (UL-13)
            else:                       # an inline prism building
                height = float(p.get("height", 3.0))
                levels = int(p.get("floors") or max(1, round(height / 3.0)))
                fp = ring(g["coordinates"][0]); extra = {}
            add("Polygon", [fp], {"hrot_kind": "building", "building": "yes", "height": round(height, 3),
                                  "building_levels": levels, "name": p.get("label", ""), **extra, "thermal_class": thermal(p.get("material"))})
        elif kind in ("wall", "fence"):
            add("LineString", [tuple(c[:2]) for c in g["coordinates"]],
                {"hrot_kind": "wall", "barrier": "hedge" if p.get("material") == "hedge" else ("fence" if kind == "fence" else "wall"), "material": p.get("material", kind),
                 "height": p.get("height"), "thickness": p.get("thickness"), "name": p.get("label", ""),
                 "thermal_class": thermal(p.get("material", "fence-wood" if kind == "fence" else None))})
        elif kind == "surface":
            cls = p.get("surface", "open")
            osm = {"forest": {"landuse": "forest"}, "water": {"natural": "water"}}.get(cls, {"landuse": "grass"})
            add("Polygon", [ring(r) for r in g["coordinates"]], {"hrot_kind": "surface", "class": cls, **osm, "name": p.get("label", ""),
                                                               "thermal_class": by_surf.get(cls), **({"look": p["look"]} if p.get("look") else {}),
                                                               # U-40: a water body's kind (river / lake / pond / sea) and its still level (HROT W1, CE-13092)
                                                               **{k: p[k] for k in ("water", "level", "depth", "slope") if p.get(k) is not None}})
        elif kind == "prism":
            add("Polygon", [ring(r) for r in g["coordinates"]], {"hrot_kind": "prism", "clutter": p.get("clutter", ""),
                                                                   "material": p.get("material", ""), "height": p.get("height"),
                                                                   "thermal_class": thermal(p.get("material"))})
        elif kind == "tree" or (g["type"] == "Point" and "tree" in str(kind)):
            add("Point", tuple(g["coordinates"][:2]), {"hrot_kind": "tree", "natural": "tree", "height": p.get("height"), "thermal_class": thermal("tree-trunk")})
        else:
            counts["skipped:" + str(kind)] = counts.get("skipped:" + str(kind), 0) + 1

    for f in feats:   # each house gets its roof's height (the roof prisms come in any order)
        pr = f["properties"]
        if pr["hrot_kind"] == "building" and pr.get("name") in roof_of:
            pr["roof_height"] = roof_of[pr["name"]]
    for road_file in terrain.get("roadNetworks") or []:
        with open(os.path.join(folder, road_file), encoding="utf-8") as f:
            net = json.load(f)
        for seg in net.get("segments", []):
            add("LineString", hermite(seg), {"hrot_kind": "road", "highway": "residential", "lanes": seg.get("laneCount"),
                                              "lane_width": seg.get("laneWidth"), "width": (seg.get("laneCount") or 1) * (seg.get("laneWidth") or 3.5),
                                              "name": f"segment {seg['id']}", "thermal_class": "asphalt"})
    return feats, counts


def dug_keepout(folder, terrain, margin=1.5):
    """U-31b: the ground a STANDING tree must keep off - HROT's own dug features (the world's hrot.features, CE-12022): a trench (ditch
    template) by its centreline, V half-width 1 m + skirt 1 m (DESIGN_Earthworks_V_Trench VT-1), a foxhole 2 m and a dugout 4 m round their
    'at', a raw ground line (anti-tank ditch, berm) by its width or 6 m - each + margin. A shapely geometry in local metres, or None."""
    if not folder or not terrain: return None
    fn = os.path.join(folder, f"{terrain}.world.geojson")
    if not os.path.exists(fn): return None
    from shapely.geometry import LineString, Point, shape
    from shapely.ops import unary_union
    w = json.load(open(fn, encoding="utf-8"))
    parts = []
    for f in (w.get("hrot") or {}).get("features") or []:
        t = f.get("template")
        if t == "ditch" and len(f.get("points") or []) >= 2: parts.append(LineString(f["points"]).buffer(2.0 + margin))
        elif t in ("foxhole", "dugout") and f.get("at"): parts.append(Point(f["at"]).buffer((2.0 if t == "foxhole" else 4.0) + margin))
    for f in w.get("features") or []:
        pr = f.get("properties") or {}
        if pr.get("kind") == "ground" and f["geometry"]["type"] == "LineString":
            parts.append(shape(f["geometry"]).buffer(float(pr.get("width") or 6.0) / 2 + margin))
    return unary_union(parts) if parts else None


# ⭐ 2026-12-27 (the archipelago: a 20 km outer ⇒ a 5 m look composite, but 1 000 houses and karst-top woods in 1 m insets): what STANDS on the
#   ground (trees, shrubs, clutter, building bases, camera views) takes its height from the finest part under it - the composite only places masks
FINE = []   # [(z, x0, y0, cell)] the inset parts, finest last; empty = the composite is the finest grid


def refine(X, Y, Z):
    """The heights Z (from the composite) replaced, inside each inset, by that inset's own bilinear height at (X, Y). Arrays or scalars."""
    if not FINE: return Z
    sc = np.isscalar(X); X = np.atleast_1d(np.asarray(X, float)); Y = np.atleast_1d(np.asarray(Y, float)); Z = np.array(np.atleast_1d(Z), float)
    for fz, fx0, fy0, fc in FINE:
        r_n, c_n = fz.shape
        fx = (X - fx0) / fc; fy = (Y - fy0) / fc
        m = (fx >= 0) & (fy >= 0) & (fx <= c_n - 1.000001) & (fy <= r_n - 1.000001)
        if not m.any(): continue
        c_ = fx[m].astype(int); r_ = fy[m].astype(int); u_ = fx[m] - c_; v_ = fy[m] - r_
        z00, z10, z01, z11 = fz[r_, c_], fz[r_, c_ + 1], fz[r_ + 1, c_], fz[r_ + 1, c_ + 1]
        Z[m] = np.where(u_ >= v_, z00 + u_ * (z10 - z00) + v_ * (z11 - z10), z00 + v_ * (z01 - z00) + u_ * (z11 - z01))
    return float(Z[0]) if sc else Z


def write_look(out, name, feats, z, x0, y0, cell, rows, cols, unreal, de, dn, tree_spacing=5.0, mask_cell=2.0, seed=4651,
               folder=None, terrain=None, surfaces=None, apron=None):
    """UL-10, the LOOK inputs — all from OUR data, so the picture follows the simulation's map:
    <name>.cover.png  RGB 8-bit, one pixel per `mask_cell` m over the whole (padded) landscape, the NORTH row first:
                      R = forest, G = water, B = uncut meadow (look "tall-grass": 0 none, 128..255 its patch field); the landscape
                      material samples it by world position
    <name>.trees.bin  float32 records X, Y, Z (Unreal cm), yaw, width scale, height scale — one tree per ~tree_spacing² m² of forest,
                      jittered, Z = HROT's own ground (TerrainHeightGrid.Sample) — for HrotTerrain.ScatterInstances
    <name>.views.json camera poses picked from the data (Unreal cm / degrees)"""
    from PIL import Image, ImageDraw
    W, H = (cols - 1) * cell, (rows - 1) * cell
    mw, mh = int(round(W / mask_cell)), int(round(H / mask_cell))
    layers = {}
    wet = None   # HROT's ground at each mask pixel (row 0 = north), made on the first water body with a level
    for key, cls in (("R", "forest"), ("G", "water")):
        img = Image.new("L", (mw, mh), 0); dr = ImageDraw.Draw(img)
        for f in feats:
            pr = f["properties"]
            if pr["hrot_kind"] != "surface" or pr.get("class") != cls: continue
            rings = f["geometry"]["coordinates"]
            lvl = pr.get("level") if cls == "water" else None
            d_ = dr
            if lvl is not None: one = Image.new("L", (mw, mh), 0); d_ = ImageDraw.Draw(one)
            for k, ring_ in enumerate(rings):
                px = [((x - de - x0) / mask_cell, (y0 + H - (y - dn)) / mask_cell) for x, y in ring_]
                if len(px) >= 3: d_.polygon(px, fill=255 if k == 0 else 0)
            if lvl is not None:
                # U-40 (2026-12-21): a body with HROT's level is water only where HROT's ground is at or below it - OSM's area also holds
                # dry bank (CE-5069 leaves it ground), which must not be painted as water
                if wet is None:
                    jj = ((np.arange(mw) + 0.5) * mask_cell / cell).astype(int).clip(0, z.shape[1] - 1)
                    ii = ((H - (np.arange(mh) + 0.5) * mask_cell) / cell).astype(int).clip(0, z.shape[0] - 1)
                    wet = z[np.ix_(ii, jj)]
                img.paste(255, mask=Image.fromarray(((np.asarray(one) > 127) & (wet <= lvl + 0.1)).astype("uint8") * 255))
        if key == "G" and apron:   # ⭐ U-59 (2026-12-27, user: "what are the green bands where there should be plain sea?"): the mask's PADDING past
            # the terrain's edge (40-100 m) had no water drawn, so the sea bed under the apron sheet read as meadow - past the edge it is the sea's
            # (the material still keeps the bed dry above the sea level, so land HROT holds there stays land)
            px_x = (np.arange(mw) + 0.5) * mask_cell + x0; px_y = y0 + H - (np.arange(mh) + 0.5) * mask_cell   # HROT metres (the px of a feature: x - de)
            ix0_, iy0_, ix1_, iy1_ = apron["inner"]
            out_ = (px_x[None, :] < ix0_) | (px_x[None, :] > ix1_) | (px_y[:, None] < iy0_) | (px_y[:, None] > iy1_)
            img.paste(255, mask=Image.fromarray(out_.astype("uint8") * 255))
        layers[key] = img
    # B = the uncut MEADOW (an open surface with look "tall-grass"; user 2026-12-11: "make them patchier ... from the air"): 0 = none,
    # 128..255 = meadow, the value a smooth random PATCH field (~25 m blotches + ~8 m detail) the ground material tints by - drier straw
    # patches vs darker lush grass, so an uncut meadow reads uneven from above, where its clumps are culled
    mimg = Image.new("L", (mw, mh), 0); mdr = ImageDraw.Draw(mimg)
    for f in feats:
        pr = f["properties"]
        if pr["hrot_kind"] != "surface" or pr.get("look") != "tall-grass": continue
        for k, ring_ in enumerate(f["geometry"]["coordinates"]):
            px = [((x - de - x0) / mask_cell, (y0 + H - (y - dn)) / mask_cell) for x, y in ring_]
            if len(px) >= 3: mdr.polygon(px, fill=255 if k == 0 else 0)
    if np.asarray(mimg).any():
        prng = np.random.default_rng(seed + 7)
        def field(m_):
            g_ = prng.uniform(0, 255, (max(2, int(mh * mask_cell / m_)), max(2, int(mw * mask_cell / m_)))).astype("uint8")
            return np.asarray(Image.fromarray(g_).resize((mw, mh), Image.BICUBIC), dtype=float) / 255.0
        pf = np.clip((0.7 * field(25.0) + 0.3 * field(8.0) - 0.5) * 3.5 + 0.5, 0.0, 1.0)
        layers["B"] = Image.fromarray(np.where(np.asarray(mimg) > 127, 128 + pf * 127, 0).astype("uint8"))
    else:
        layers["B"] = Image.new("L", (mw, mh), 0)
    # B = 51 (0.2) = SAND (CE-5503, HROT's surface "sand": beaches - the archipelago, user 2026-12-27): below the meadow's 128..255, so the two never
    #   read as each other; the ground material draws a pale sand there and grows no grass
    simg = Image.new("L", (mw, mh), 0); sdr = ImageDraw.Draw(simg)
    for f in feats:
        pr = f["properties"]
        if pr["hrot_kind"] != "surface" or pr.get("class") != "sand": continue
        for k, ring_ in enumerate(f["geometry"]["coordinates"]):
            px = [((x - de - x0) / mask_cell, (y0 + H - (y - dn)) / mask_cell) for x, y in ring_]
            if len(px) >= 3: sdr.polygon(px, fill=255 if k == 0 else 0)
    sand = np.asarray(simg) > 127   # (the near-view grass keeps off it too)
    if np.asarray(simg).any():
        layers["B"] = Image.fromarray(np.where(np.asarray(simg) > 127, 51, np.asarray(layers["B"])).astype("uint8"))
    # A = 255 − BURNT (U-31, user 2026-12-18 "burnt wood / tree line"): a forest surface with look "burnt" (HROT's density says how many
    # dead trees stand; the look says how it is drawn) - 0 = burnt; an RGB cover (A read as 1) is burnt nowhere, so older exports are unchanged
    bimg = Image.new("L", (mw, mh), 0); bdr = ImageDraw.Draw(bimg)
    for f in feats:
        pr = f["properties"]
        if pr["hrot_kind"] != "surface" or pr.get("class") != "forest" or pr.get("look") != "burnt": continue
        for k, ring_ in enumerate(f["geometry"]["coordinates"]):
            px = [((x - de - x0) / mask_cell, (y0 + H - (y - dn)) / mask_cell) for x, y in ring_]
            if len(px) >= 3: bdr.polygon(px, fill=255 if k == 0 else 0)
    burnt = np.asarray(bimg) > 127
    Image.merge("RGBA", (layers["R"], layers["G"], layers["B"], Image.fromarray(np.where(burnt, 0, 255).astype("uint8")))).save(os.path.join(out, f"{name}.cover.png"))
    forest = (np.asarray(layers["R"]) > 127) & ~burnt   # row 0 = north; a burnt wood gets its own scatter below

    rng = np.random.default_rng(seed)
    gx = np.arange(x0 + tree_spacing / 2, x0 + W, tree_spacing); gy = np.arange(y0 + tree_spacing / 2, y0 + H, tree_spacing)
    X, Y = np.meshgrid(gx, gy)
    X = X + rng.uniform(-0.45, 0.45, X.shape) * tree_spacing; Y = Y + rng.uniform(-0.45, 0.45, Y.shape) * tree_spacing
    ci = np.clip(((X - x0) / mask_cell).astype(int), 0, mw - 1); ri = np.clip(((y0 + H - Y) / mask_cell).astype(int), 0, mh - 1)
    keep = forest[ri, ci]
    X, Y = X[keep], Y[keep]
    fx = np.clip((X - x0) / cell, 0, cols - 1.000001); fy = np.clip((Y - y0) / cell, 0, rows - 1.000001)
    c = fx.astype(int); r = fy.astype(int); u = fx - c; v = fy - r
    z00, z10, z01, z11 = z[r, c], z[r, c + 1], z[r + 1, c], z[r + 1, c + 1]
    Z = refine(X, Y, np.where(u >= v, z00 + u * (z10 - z00) + v * (z11 - z10), z00 + v * (z01 - z00) + u * (z11 - z01)))
    n = len(X)
    rec = np.stack([X * 100, -Y * 100, Z * 100 - 30, rng.uniform(0, 360, n), rng.uniform(0.8, 1.25, n), rng.uniform(0.75, 1.3, n)], 1)
    rec.astype("<f4").tofile(os.path.join(out, f"{name}.trees.bin"))

    # LONE trees (kind "tree" Points - a trunk in the sim) and SHRUBS (surface "scrub": hedges, shrub beds) - demo-city-green's parks and
    # streets, 2026-12-11. Records as trees.bin, but field 5 is the HROT HEIGHT in metres (hrot_look scales each mesh to it by its bounds).
    def ground_at(X, Y):
        fx = np.clip((X - x0) / cell, 0, cols - 1.000001); fy = np.clip((Y - y0) / cell, 0, rows - 1.000001)
        c_ = fx.astype(int); r_ = fy.astype(int); u_ = fx - c_; v_ = fy - r_
        z00, z10, z01, z11 = z[r_, c_], z[r_, c_ + 1], z[r_ + 1, c_], z[r_ + 1, c_ + 1]
        return refine(X, Y, np.where(u_ >= v_, z00 + u_ * (z10 - z00) + v_ * (z11 - z10), z00 + v_ * (z01 - z00) + u_ * (z11 - z01)))
    lone = [f for f in feats if f["properties"]["hrot_kind"] == "tree"]
    if lone:
        LX = np.array([f["geometry"]["coordinates"][0] - de for f in lone]); LY = np.array([f["geometry"]["coordinates"][1] - dn for f in lone])
        LH = np.array([float(f["properties"].get("height") or 12.0) for f in lone]); m_ = len(lone)
        # a SHORT tree (a fruit tree, 4-7 m) is wide for its height; the beech scaled down to it is a stick - widen its crown
        wide = np.clip(9.0 / LH, 1.0, 2.2)
        np.stack([LX * 100, -LY * 100, ground_at(LX, LY) * 100 - 20, rng.uniform(0, 360, m_), rng.uniform(0.85, 1.15, m_) * wide, LH], 1) \
            .astype("<f4").tofile(os.path.join(out, f"{name}.lonetrees.bin"))
    pts = []
    for f in feats:
        pr = f["properties"]
        if pr["hrot_kind"] != "surface" or pr.get("class") != "scrub": continue
        ring_ = np.array(f["geometry"]["coordinates"][0], dtype=float) - [de, dn]
        bx0, by0 = ring_.min(0); bx1, by1 = ring_.max(0)
        w_, h_ = max(1, int(np.ceil((bx1 - bx0) / 0.5)) + 1), max(1, int(np.ceil((by1 - by0) / 0.5)) + 1)
        im = Image.new("L", (w_, h_), 0)
        ImageDraw.Draw(im).polygon([((x - bx0) / 0.5, (by1 - y) / 0.5) for x, y in ring_], fill=255)
        msk = np.asarray(im) > 127
        gx_ = np.arange(bx0 + 0.6, bx1, 1.2); gy_ = np.arange(by0 + 0.6, by1, 1.2)
        for yy in gy_:
            for xx in gx_:
                jx, jy = xx + rng.uniform(-0.35, 0.35), yy + rng.uniform(-0.35, 0.35)
                ci_, ri_ = int((jx - bx0) / 0.5), int((by1 - jy) / 0.5)
                if 0 <= ri_ < h_ and 0 <= ci_ < w_ and msk[ri_, ci_]: pts.append((jx, jy))
    # TALL GRASS: an open surface marked look "tall-grass" (a look-only mark; HROT ignores it) - an uncut meadow, one clump per ~0.9 m,
    # cut out of the roads and footpaths (the terrain's SUMO net), houses, walls and water so nothing grows through them
    tgr = [np.array(f["geometry"]["coordinates"][0], dtype=float) - [de, dn] for f in feats
           if f["properties"]["hrot_kind"] == "surface" and f["properties"].get("look") == "tall-grass"]
    if tgr:
        import xml.etree.ElementTree as ET
        res = 0.5
        allp = np.concatenate(tgr); bx0, by0 = allp.min(0); bx1, by1 = allp.max(0)
        w_, h_ = int(np.ceil((bx1 - bx0) / res)) + 1, int(np.ceil((by1 - by0) / res)) + 1
        px = lambda pts: [((x - bx0) / res, (by1 - y) / res) for x, y in pts]
        im = Image.new("L", (w_, h_), 0); dr = ImageDraw.Draw(im)
        for r_ in tgr: dr.polygon(px(r_), fill=255)
        for f in feats:
            pr = f["properties"]; g = f["geometry"]
            if pr["hrot_kind"] in ("building", "roof") or (pr["hrot_kind"] == "surface" and pr.get("class") == "water"):
                dr.polygon(px(np.array(g["coordinates"][0], dtype=float) - [de, dn]), fill=0)
            elif pr["hrot_kind"] == "wall" and g["type"] == "LineString":
                dr.line(px(np.array(g["coordinates"], dtype=float) - [de, dn]), fill=0, width=max(2, int((float(pr.get("thickness") or 0.5) + 0.6) / res)))
        sn = (terrain or {}).get("sumoNet") or {}
        if folder and sn.get("file") and os.path.exists(os.path.join(folder, sn["file"])):
            ax_, ay_ = (sn.get("anchor") or [0.0, 0.0])[:2]
            net = ET.parse(os.path.join(folder, sn["file"])).getroot()
            def npts(shape): return [(float(a) - ax_, float(b) - ay_) for a, b in (q.split(",")[:2] for q in shape.split())]
            for e in net.findall("edge"):
                for l in e.findall("lane"):
                    if l.get("shape"): dr.line(px(npts(l.get("shape"))), fill=0, width=max(2, int((float(l.get("width") or 3.2) + 0.4) / res)))
            for jn in net.findall("junction"):
                if jn.get("shape") and len(jn.get("shape").split()) >= 3: dr.polygon(px(npts(jn.get("shape"))), fill=0)
        msk = np.asarray(im) > 127
        gx_, gy_ = np.meshgrid(np.arange(bx0 + 0.3, bx1, 0.6), np.arange(by0 + 0.3, by1, 0.6))
        jx = gx_ + rng.uniform(-0.28, 0.28, gx_.shape); jy = gy_ + rng.uniform(-0.28, 0.28, gy_.shape)
        k = msk[np.clip(((by1 - jy) / res).astype(int), 0, h_ - 1), np.clip(((jx - bx0) / res).astype(int), 0, w_ - 1)]
        P_ = np.stack([jx[k], jy[k]], 1); k_ = len(P_)
        np.stack([P_[:, 0] * 100, -P_[:, 1] * 100, ground_at(P_[:, 0], P_[:, 1]) * 100 - 3, rng.uniform(0, 360, k_), rng.uniform(0.8, 1.3, k_),
                  rng.uniform(0.75, 1.4, k_)], 1).astype("<f4").tofile(os.path.join(out, f"{name}.tallgrass.bin"))
    for f in feats:   # a HEDGE wall line (material hedge): a double row of shrubs at its height
        pr = f["properties"]
        # ... and an EARTH BERM (material earth-berm): a low bank grown over with shrubs, rows across its thickness
        if pr["hrot_kind"] != "wall" or (pr.get("material") or "") not in ("hedge", "earth-berm") or f["geometry"]["type"] != "LineString": continue
        line = np.array(f["geometry"]["coordinates"], dtype=float) - [de, dn]
        th = float(pr.get("thickness") or 0.8)
        sides = (-0.25, 0.25) if pr.get("material") == "hedge" else tuple(np.linspace(-th / 2 + 0.3, th / 2 - 0.3, 3))
        for (ax_, ay_), (bx_, by_) in zip(line, line[1:]):
            L_ = float(np.hypot(bx_ - ax_, by_ - ay_)); ux_, uy_ = (bx_ - ax_) / L_, (by_ - ay_) / L_
            for s_ in np.arange(0.3, L_, 0.8):
                for side in sides:
                    pts.append((ax_ + ux_ * s_ - uy_ * side + rng.uniform(-0.1, 0.1), ay_ + uy_ * s_ + ux_ * side + rng.uniform(-0.1, 0.1),
                                float(pr.get("height") or 2.0)))
    if pts:
        P_ = np.array([q[:2] for q in pts]); k_ = len(P_)
        HH = np.array([q[2] if len(q) > 2 else rng.uniform(1.2, 2.0) for q in pts])
        np.stack([P_[:, 0] * 100, -P_[:, 1] * 100, ground_at(P_[:, 0], P_[:, 1]) * 100 - 5, rng.uniform(0, 360, k_), rng.uniform(0.8, 1.2, k_),
                  HH], 1).astype("<f4").tofile(os.path.join(out, f"{name}.shrubs.bin"))

    def ground(x, y):
        return refine(x, y, float(z[int(np.clip((y - y0) / cell, 0, rows - 1)), int(np.clip((x - x0) / cell, 0, cols - 1))]))
    views = []
    bc = [np.mean(np.array(f["geometry"]["coordinates"][0]), 0) - [de, dn] for f in feats if f["properties"]["hrot_kind"] == "building"]
    if bc:
        bc = np.array(bc)
        H2, xe, ye = np.histogram2d(bc[:, 0], bc[:, 1], bins=[max(1, int(W // 250)), max(1, int(H // 250))], range=[[x0, x0 + W], [y0, y0 + H]])
        i, j = np.unravel_index(np.argmax(H2), H2.shape); tx, ty = (xe[i] + xe[i + 1]) / 2, (ye[j] + ye[j + 1]) / 2
        views.append({"name": "village-aerial", "target": [tx, ty, ground(tx, ty)], "yaw": 35.0, "pitch": -22.0, "distance": 650.0})
        views.append({"name": "village-low", "target": [tx, ty, ground(tx, ty)], "yaw": 200.0, "pitch": -4.0, "distance": 350.0, "minAboveGround": 12.0})
    if forest.any():
        rr, cc = np.nonzero(forest); k = len(rr) // 2; fx_, fy_ = x0 + cc[k] * mask_cell, y0 + H - rr[k] * mask_cell
        views.append({"name": "forest-aerial", "target": [fx_, fy_, ground(fx_, fy_)], "yaw": 120.0, "pitch": -25.0, "distance": 900.0})
    views.append({"name": "overview", "target": [x0 + W / 2, y0 + H / 2, float(np.median(z))], "yaw": 30.0, "pitch": -35.0, "distance": max(W, H) * 0.9})
    bc = bc if len(bc) else None
    for vw in views:
        if "eye" in vw: continue
        tx, ty, tz = vw["target"]; d = vw["distance"]; yaw = np.radians(vw["yaw"]); pitch = np.radians(vw["pitch"])
        # HROT local: the camera BEHIND the target along its heading (yaw 0 = looking north, clockwise), raised by the pitch
        ex = tx - d * np.cos(pitch) * np.sin(yaw); ey = ty - d * np.cos(pitch) * np.cos(yaw); ez = tz - d * np.sin(pitch)
        ez = max(ez, ground(ex, ey) + vw.get("minAboveGround", 2.0))
        vw["eye"] = [ex, ey, ez]
        vw["unreal"] = {"locationCm": [ex * 100, -ey * 100, ez * 100], "pitch": vw["pitch"], "yaw": vw["yaw"] - 90.0}   # UE yaw 0 = +X (east), clockwise in its left-handed frame
    # UL-12 roads: the SUMO lanes rasterised at 1 m (the ground material paints them) - and the street view stands on one
    import terrain_look as tl
    lanes = []
    if folder and terrain and (terrain.get("sumoNet") or {}).get("file"):
        lanes = tl.sumo_lanes(os.path.join(folder, terrain["sumoNet"]["file"]), de, dn, (terrain.get("frame") or {}).get("utm"),
                              on_deck=lambda x, y, zz: zz - ground(x, y) > tl.DECK_RISE)
    # ⭐ U-59 (2026-12-27, CE-5506): HROT's PAVED surfaces - a runway's strip and pads as HROT expands them (`hrot-ig-export surfaces`), else the
    #   world's own paved polygons - painted as asphalt areas (Peleliu's runway was a grass clearing: the world holds only its centreline)
    paved = []
    if surfaces and os.path.exists(surfaces):
        for f in json.load(open(surfaces, encoding="utf-8"))["features"]:
            if f["properties"].get("kind") == "paved" and f["geometry"]["type"] == "Polygon": paved.append([tuple(c[:2]) for c in f["geometry"]["coordinates"][0]])
    else:
        paved = [[(x - de, y - dn) for x, y in f["geometry"]["coordinates"][0]] for f in feats
                 if f["properties"]["hrot_kind"] == "surface" and f["properties"].get("class") == "paved"]
    lanes += [(pts, 0.0, "asphalt-area") for pts in paved if len(pts) >= 3]
    if paved: print(f"look: {len(paved)} paved surface(s) painted as asphalt" + (" (hrot-ig-export surfaces)" if surfaces and os.path.exists(surfaces) else ""))
    roads_img = tl.roads_mask(lanes, x0, y0, W, H, 1.0)
    # b17 (sparse-sea-mini, 20 km): at 1 m the texture was 20 400 px a side - Unreal estimated 45 GB to build it and the look editor ran out of
    # memory. The material reads it in 0..1 UVs over the area, so Unreal gets a copy at most ROADS_TEX_MAX a side; the 1 m mask stays for the scatter below
    ROADS_TEX_MAX = 8192
    (roads_img if max(roads_img.size) <= ROADS_TEX_MAX else roads_img.resize(tuple(max(1, round(v * ROADS_TEX_MAX / max(roads_img.size))) for v in roads_img.size),
                                                                             resample=__import__("PIL.Image").Image.BILINEAR)).save(os.path.join(out, f"{name}.roads.png"))
    roads = np.asarray(roads_img)[..., :2].max(-1) > 127

    # U-31 BURNT woods (user 2026-12-18): standing dead trees at HROT's own density (one per 10000 / density m²) in three kinds with REAL
    # heights - tall dead trees 50 % (8-14 m), trunks 30 % (1.8-7 m: snapped at any height, U-31b), stumps 20 % (0.6-1.5 m); hrot_look scales
    # each mesh to them by its bounds - and on the ground (U-31b, user 2026-12-22 "more of them ... those with the branches pointing out of the
    # tree trunk (not just clean logs)"): FALLEN trees one per ~120 m² and clean logs one per ~400 m², each at its own mesh's size.
    # Kept 2 m off every lane (an OSM wood often covers its field track); the STANDING ones also off every trench / foxhole / dugout (user:
    # "trees standing in a trench is not good. but fallen trees over the trench is no issue" - dug_keepout). Records as trees.bin; for the
    # three standing kinds field 5 is the HEIGHT in metres (as lone trees).
    for fn_ in (f"{name}.burnt.bin", f"{name}.burnt-tall.bin", f"{name}.burnt-trunk.bin", f"{name}.burnt-stump.bin", f"{name}.burntlogs.bin",
                f"{name}.burnt-fallen.bin"):
        if os.path.exists(os.path.join(out, fn_)): os.remove(os.path.join(out, fn_))
    if burnt.any():
        near_road = roads.copy()
        for dy_ in (-2, -1, 0, 1, 2):
            for dx_ in (-2, -1, 0, 1, 2): near_road |= np.roll(np.roll(roads, dy_, 0), dx_, 1)
        def burnt_points(spacing):
            bx = np.arange(x0 + spacing / 2, x0 + W, spacing); by = np.arange(y0 + spacing / 2, y0 + H, spacing)
            BX, BY = np.meshgrid(bx, by)
            BX = BX + rng.uniform(-0.45, 0.45, BX.shape) * spacing; BY = BY + rng.uniform(-0.45, 0.45, BY.shape) * spacing
            bci = np.clip(((BX - x0) / mask_cell).astype(int), 0, mw - 1); bri = np.clip(((y0 + H - BY) / mask_cell).astype(int), 0, mh - 1)
            rci = np.clip((BX - x0).astype(int), 0, near_road.shape[1] - 1); rri = np.clip((y0 + H - BY).astype(int), 0, near_road.shape[0] - 1)
            kb = burnt[bri, bci] & ~near_road[rri, rci]
            return BX[kb], BY[kb]
        dug = dug_keepout(folder, name)   # name: the world file is <name>.world.geojson (`terrain` is terrain.json)
        dens = [float(f["properties"].get("density") or 150.0) for f in feats if f["properties"]["hrot_kind"] == "surface"
                and f["properties"].get("class") == "forest" and f["properties"].get("look") == "burnt"]
        BX, BY = burnt_points(math.sqrt(10000.0 / max(min(dens), 1.0)))
        if dug is not None:
            import shapely
            keep = ~shapely.contains_xy(dug, BX, BY)
            print(f"burnt woods: {int((~keep).sum())} standing dead trees off the trenches / foxholes / dugouts")
            BX, BY = BX[keep], BY[keep]
        kind = rng.choice(3, len(BX), p=[0.5, 0.3, 0.2])
        for k_, fn_, (hlo, hhi) in ((0, f"{name}.burnt-tall.bin", (8.0, 14.0)), (1, f"{name}.burnt-trunk.bin", (1.8, 7.0)), (2, f"{name}.burnt-stump.bin", (0.6, 1.5))):
            X_, Y_ = BX[kind == k_], BY[kind == k_]; n_ = len(X_)
            if n_: np.stack([X_ * 100, -Y_ * 100, ground_at(X_, Y_) * 100 - 30, rng.uniform(0, 360, n_), rng.uniform(0.85, 1.15, n_), rng.uniform(hlo, hhi, n_)], 1) \
                       .astype("<f4").tofile(os.path.join(out, fn_))
        rl = np.random.default_rng(seed + 31)   # its own stream: the fallen trees do not shift any other record
        for fn_, area in ((f"{name}.burntlogs.bin", 400.0), (f"{name}.burnt-fallen.bin", 120.0)):
            LX, LY = burnt_points(math.sqrt(area)); n_ = len(LX)
            if n_: np.stack([LX * 100, -LY * 100, ground_at(LX, LY) * 100 - 8, rl.uniform(0, 360, n_), rl.uniform(0.85, 1.15, n_), rl.uniform(0.9, 1.1, n_)], 1) \
                       .astype("<f4").tofile(os.path.join(out, fn_))
    if lanes and bc is not None:
        tx, ty = views[0]["target"][:2]
        best = None
        for pts, wdt, cls_ in lanes:
            if cls_ != "asphalt": continue   # the street view stands on a street (not a forest track, not a junction area)
            for i in range(len(pts) - 1):
                (ax, ay), (bx, by) = pts[i], pts[i + 1]
                d = math.hypot(ax - tx, ay - ty)
                fi = int(np.clip((y0 + H - ay) / mask_cell, 0, mh - 1)); fj = int(np.clip((ax - x0) / mask_cell, 0, mw - 1))
                if forest[fi, fj] or math.hypot(bx - ax, by - ay) < 5: continue
                if best is None or d < best[0]: best = (d, ax, ay, bx, by)
        if best:
            _, ax, ay, bx, by = best
            yaw = math.degrees(math.atan2(bx - ax, by - ay))   # HROT heading: 0 = north, clockwise
            views.insert(1, {"name": "street", "eye": [ax, ay, ground(ax, ay) + 1.7], "yaw": yaw, "pitch": -2.0, "target": [bx, by, ground(bx, by)]})
    # UL-13 grass / ferns around the close views (never on roads, water, under houses; ferns only in forest)
    from PIL import Image, ImageDraw
    bimg = Image.new("L", (int(round(W)), int(round(H))), 0); bdr = ImageDraw.Draw(bimg)
    for f in feats:
        if f["properties"]["hrot_kind"] in ("building", "roof"):
            rr = np.array(f["geometry"]["coordinates"][0], dtype=float) - [de, dn]
            bdr.polygon([((x - x0), (y0 + H - y)) for x, y in rr], fill=255)
    built = np.asarray(bimg) > 127
    water = np.asarray(layers["G"]) > 127
    def mask_px(X, Y):
        return np.clip(((X - x0) / mask_cell).astype(int), 0, mw - 1), np.clip(((y0 + H - Y) / mask_cell).astype(int), 0, mh - 1)
    def px1(ri, ci):   # mask (2 m) index -> 1 m index
        return np.clip(ri * int(mask_cell), 0, roads.shape[0] - 1), np.clip(ci * int(mask_cell), 0, roads.shape[1] - 1)
    def open_ok(ri, ci):
        r1, c1 = px1(ri, ci)
        return ~forest[ri, ci] & ~water[ri, ci] & ~sand[ri, ci] & ~roads[r1, c1] & ~built[r1, c1]
    def forest_ok(ri, ci):
        r1, c1 = px1(ri, ci)
        return forest[ri, ci] & ~roads[r1, c1]
    def zs(X, Y):
        fx = np.clip((X - x0) / cell, 0, cols - 1.000001); fy = np.clip((Y - y0) / cell, 0, rows - 1.000001)
        c_ = fx.astype(int); r_ = fy.astype(int); u_ = fx - c_; v_ = fy - r_
        z00, z10, z01, z11 = z[r_, c_], z[r_, c_ + 1], z[r_ + 1, c_], z[r_ + 1, c_ + 1]
        return refine(X, Y, np.where(u_ >= v_, z00 + u_ * (z10 - z00) + v_ * (z11 - z10), z00 + v_ * (z01 - z00) + u_ * (z11 - z01)))
    near = [tuple((vw.get("eye") or vw["target"])[:2]) for vw in views if vw["name"] in ("street", "village-low")]
    # dense close to the cameras (0.45 m within 90 m), lighter beyond (0.9 m to 220 m) — the outer points inside 90 m are dropped
    if near:
        g_in = np.concatenate([tl.scatter_near(near, 60.0, 0.35, open_ok, zs, rng, mask_px),
                               tl.scatter_near(near, 90.0, 0.6, open_ok, zs, rng, mask_px)])
        g_out = tl.scatter_near(near, 220.0, 0.9, open_ok, zs, rng, mask_px)
        P = g_out[:, :2] / np.array([100.0, -100.0])
        far = np.ones(len(P), bool)
        for cx, cy in near: far &= (P[:, 0] - cx) ** 2 + (P[:, 1] - cy) ** 2 > 90.0 ** 2
        grass = np.concatenate([g_in, g_out[far]])
    else:
        grass = np.zeros((0, 6), "<f4")
    ferns = tl.scatter_near(near, 220.0, 2.5, forest_ok, zs, rng, mask_px) if near else np.zeros((0, 6), "<f4")
    grass.tofile(os.path.join(out, f"{name}.grass.bin")); ferns.tofile(os.path.join(out, f"{name}.ferns.bin"))
    for vw in views:
        if "eye" in vw and "unreal" not in vw:
            ex, ey, ez = vw["eye"]; vw["unreal"] = {"locationCm": [ex * 100, -ey * 100, ez * 100], "pitch": vw["pitch"], "yaw": vw["yaw"] - 90.0}
    with open(os.path.join(out, f"{name}.views.json"), "w", encoding="utf-8") as f:
        json.dump({"views": views, "mask": {"cell": mask_cell, "size": [mw, mh], "northWestCm": [x0 * 100, -(y0 + H) * 100], "extentCm": [W * 100, H * 100]},
                   "roads": {"lanes": sum(1 for l in lanes if not l[2].endswith("-area")), "junctions": sum(1 for l in lanes if l[2].endswith("-area")),
                             "cell": 1.0, "extentCm": [W * 100, H * 100]}, "grass": int(len(grass)), "ferns": int(len(ferns)),
                   "trees": int(n), "treeSpacing": tree_spacing}, f, indent=1)
    return {"trees": int(n), "views": [v["name"] for v in views], "mask": [mw, mh], "lanes": sum(1 for l in lanes if not l[2].endswith("-area")),
            "junctions": sum(1 for l in lanes if l[2].endswith("-area")), "grass": int(len(grass)), "ferns": int(len(ferns))}


def write_buildings(out, name, feats, z, x0, y0, cell, rows, cols, tile_m=500.0):
    """UL-11, OUR building shapes as meshes for HrotTerrain.BuildMesh — exact by construction: each footprint extruded from its base to
    its height (slot 0 = wall, slot 1 = roof cap), each imported roof volume ("<id>-roof", base = the eaves) extruded as a roof (slot 1).
    One file per tile_m × tile_m tile (culling), vertices relative to the tile's south-west corner at the tile's lowest base, Unreal cm.
    The base: a template's baseZ when it has one, else the LOWEST ground under the footprint (HROT's TerrainHeightGrid.LowestUnder rule)."""
    import mapbox_earcut as earcut
    def lowest(ring_):
        return min(refine(x, y, float(z[int(np.clip(round((y - y0) / cell), 0, rows - 1)), int(np.clip(round((x - x0) / cell), 0, cols - 1))])) for x, y in ring_)
    tiles = {}
    for f in feats:
        pr = f["properties"]
        if pr["hrot_kind"] not in ("building", "roof"): continue
        ring_ = np.array(f["geometry"]["coordinates"][0], dtype=float)[:, :2]
        if len(ring_) > 1 and np.allclose(ring_[0], ring_[-1]): ring_ = ring_[:-1]
        if len(ring_) < 3: continue
        area2 = np.sum(ring_[:, 0] * np.roll(ring_[:, 1], -1) - np.roll(ring_[:, 0], -1) * ring_[:, 1])
        if area2 < 0: ring_ = ring_[::-1]   # counter-clockwise in HROT (x east, y north)
        base = pr.get("base_z")
        base = float(base) if base is not None else lowest(ring_)
        top = base + float(pr.get("height") or 3.0)
        c = ring_.mean(0); key = (int((c[0] - x0) // tile_m), int((c[1] - y0) // tile_m))
        tiles.setdefault(key, []).append((ring_, base, top, pr["hrot_kind"]))
    written = []
    for (tx, ty), items in tiles.items():
        ox, oy = x0 + tx * tile_m, y0 + ty * tile_m
        oz = min(b for _, b, _, _ in items)
        V, T, M = [], [], []
        def vtx(x, y, h):
            V.append(((x - ox) * 100.0, -(y - oy) * 100.0, (h - oz) * 100.0)); return len(V) - 1
        for ring_, base, top, kind in items:
            n = len(ring_)
            wall_slot = 0 if kind == "building" else 1
            for i in range(n):   # walls: a quad per edge, outward-facing
                ax, ay = ring_[i]; bx, by = ring_[(i + 1) % n]
                a0, b0, b1, a1 = vtx(ax, ay, base), vtx(bx, by, base), vtx(bx, by, top), vtx(ax, ay, top)
                T += [(a0, b0, b1), (a0, b1, a1)]; M += [wall_slot, wall_slot]
            tri = earcut.triangulate_float64(ring_, np.array([n], dtype=np.uint32)).reshape(-1, 3)
            first = len(V)
            for x, y in ring_: vtx(x, y, top)
            for a_, b_, c_ in tri:   # the top cap (earcut is counter-clockwise like the ring)
                T.append((first + a_, first + b_, first + c_)); M.append(1)
        path = os.path.join(out, f"{name}.bld_{tx}_{ty}.bin")
        with open(path, "wb") as f:
            f.write(struct.pack("<ii", len(V), len(T)))
            f.write(np.array(V, dtype="<f4").tobytes()); f.write(np.array(T, dtype="<i4").tobytes()); f.write(np.array(M, dtype="u1").tobytes())
        written.append({"file": os.path.basename(path), "locationCm": [ox * 100.0, -oy * 100.0, oz * 100.0], "buildings": len(items),
                        "triangles": len(T), "tile": [tx, ty]})
    with open(os.path.join(out, f"{name}.buildings-mesh.json"), "w", encoding="utf-8") as f:
        json.dump({"tiles": written, "tileMetres": tile_m}, f, indent=1)
    return {"tiles": len(written), "buildings": sum(w["buildings"] for w in written), "triangles": sum(w["triangles"] for w in written)}


def _shift(c, de, dn):
    if isinstance(c[0], (int, float)): return [c[0] + de, c[1] + dn]
    return [_shift(x, de, dn) for x in c]


def offset_geometry(geom, de, dn):
    def m(c):
        if isinstance(c[0], (int, float)): return [round(c[0] + de, 3), round(c[1] + dn, 3)]
        return [m(x) for x in c]
    geom["coordinates"] = m(geom["coordinates"])


# ── U-29: HROT's ground as two landscapes (`hrot-ig-export ground`, CE-11121) ────────────────────────────────────────────────────
PIT = 30.0   # m below the lowest post: where a landscape must not be (it is also clipped out of sight there - this keeps it out of every trace)
SKIRT = 0.5   # m: the coarse part's first ring of posts inside a collar sits this far under the finest of the fine part around it (sink_collar)


def bilinear(z, x0, y0, cell, x, y):
    """the store's surface at (x, y) - bilinear between posts (on a grid line it is linear, so a landscape's edge there matches)"""
    rows, cols = z.shape
    fx = np.clip((np.asarray(x) - x0) / cell, 0, cols - 1); fy = np.clip((np.asarray(y) - y0) / cell, 0, rows - 1)
    i = np.minimum(np.floor(fx).astype(int), cols - 2); j = np.minimum(np.floor(fy).astype(int), rows - 2)
    tx = fx - i; ty = fy - j
    return ((z[j, i] * (1 - tx) + z[j, i + 1] * tx) * (1 - ty) + (z[j + 1, i] * (1 - tx) + z[j + 1, i + 1] * tx) * ty)


def grow_to_collar(cz, cx0, cy0, cell, over, collar):
    """a fine part grown to its COLLAR rectangle (HROT's apron rule: the coarse part it is drawn over starts on the collar's lattice lines).
    Posts: the part's own inside its extent; in the ring between its extent and the collar each post zips the part's edge point (straight out)
    to the coarse part on the collar line, as HROT's collar strip does - so the fine part's edge and the coarse part's inner edge are the same
    line with the same heights: no crack, no step. over = (z, x0, y0, cell) of the coarse part; collar = (x0, y0, x1, y1) m."""
    X0, Y0, X1, Y1 = collar
    ex0, ey0 = cx0, cy0; ex1 = cx0 + (cz.shape[1] - 1) * cell; ey1 = cy0 + (cz.shape[0] - 1) * cell   # the part's own extent
    n0 = int(round((cx0 - X0) / cell)); m0 = int(round((cy0 - Y0) / cell))
    if abs(X0 + n0 * cell - cx0) > 1e-6 or abs(Y0 + m0 * cell - cy0) > 1e-6: raise SystemExit("the collar is not on the part's grid")
    cols = int(round((X1 - X0) / cell)) + 1; rows = int(round((Y1 - Y0) / cell)) + 1
    xs = X0 + np.arange(cols) * cell; ys = Y0 + np.arange(rows) * cell
    gx, gy = np.meshgrid(xs, ys)
    qx = np.clip(gx, ex0, ex1); qy = np.clip(gy, ey0, ey1)
    z = bilinear(cz, cx0, cy0, cell, qx, qy).astype(np.float64)   # inside: the part itself (posts on posts)
    dx = gx - qx; dy = gy - qy
    ring = (dx != 0) | (dy != 0)
    with np.errstate(divide="ignore", invalid="ignore"):
        sx = np.where(dx > 0, (X1 - qx) / dx, np.where(dx < 0, (X0 - qx) / dx, np.inf))
        sy = np.where(dy > 0, (Y1 - qy) / dy, np.where(dy < 0, (Y0 - qy) / dy, np.inf))
    s_ = np.minimum(sx, sy)   # q + d·s is on the collar
    s_ = np.where(ring, s_, 1.0)
    oz, ox0, oy0, ocell = over
    edge = bilinear(oz, ox0, oy0, ocell, qx + dx * s_, qy + dy * s_)
    return np.where(ring, z + (edge - z) / s_, z)


def sink_collar(qz, qx0, qy0, c, collar, fine, low):
    """the coarse part (qz on its lattice from qx0, qy0 at c) under a fine part drawn over `collar` (on qz's lattice): the posts strictly inside
    sunk to `low` - EXCEPT the first ring inside the collar line, a SKIRT: SKIRT m under the lowest of the fine part within one coarse cell.
    ⚠ live 2026-12-24 (sparse-land-mini): Unreal's landscape LOD drops the fine edge's vertices at distance, so it no longer follows the coarse
    kinks on the collar line - with the inside sunk to the pit the cracks showed sky / pit as a dark notched line; over a skirt they show ground
    a little below. The clip hole is then the collar shrunk by one coarse cell (hole_of). Returns qz (changed in place)"""
    X0, Y0, X1, Y1 = collar
    i0 = int(round((X0 - qx0) / c)); i1 = int(round((X1 - qx0) / c)); j0 = int(round((Y0 - qy0) / c)); j1 = int(round((Y1 - qy0) / c))
    if abs(qx0 + i0 * c - X0) > 1e-6 or abs(qy0 + j0 * c - Y0) > 1e-6: raise SystemExit("a collar is not on the coarse part's lattice")
    fz, fx0, fy0, fc = fine
    ja, jb, ia, ib = max(j0 + 1, 0), min(j1, qz.shape[0]), max(i0 + 1, 0), min(i1, qz.shape[1])
    skirt = {}
    for j in range(ja, jb):
        for i in range(ia, ib):
            if not (j == j0 + 1 or j == j1 - 1 or i == i0 + 1 or i == i1 - 1): continue
            x = qx0 + i * c; y = qy0 + j * c
            a0 = max(int(np.floor((x - c - fx0) / fc)), 0); a1 = min(int(np.ceil((x + c - fx0) / fc)), fz.shape[1] - 1)
            b0 = max(int(np.floor((y - c - fy0) / fc)), 0); b1 = min(int(np.ceil((y + c - fy0) / fc)), fz.shape[0] - 1)
            skirt[(j, i)] = min(float(qz[j, i]), float(fz[b0:b1 + 1, a0:a1 + 1].min())) - SKIRT
    qz[ja:jb, ia:ib] = low
    for (j, i), v in skirt.items(): qz[j, i] = v
    return qz


def hole_of(collar, c):
    """the clip hole a coarse part leaves for a fine part over `collar`: the collar shrunk by one coarse cell (its skirt ring is kept)"""
    return (collar[0] + c, collar[1] + c, collar[2] - c, collar[3] - c)


def ground_parts(gdir):
    """v1 (one core + the band): the core grown to the collar (grow_to_collar), the band with the collar's inside sunk.
    Returns (core z, x0, y0, cell), (band z, x0, y0, cell), collar (x0, y0, x1, y1) m."""
    with open(os.path.join(gdir, "ground.json"), encoding="utf-8") as f:
        g = json.load(f)
    if g.get("schemaVersion", 1) != 1: raise SystemExit(f"ground.json schemaVersion {g.get('schemaVersion')}: use ground_parts_v2")
    cz, cx0, cy0, cell = read_heights(os.path.join(gdir, g["core"]["file"]))
    bz, bx0, by0, bcell = read_heights(os.path.join(gdir, g["band"]["file"]))
    b = g["band"]; X0, Y0, X1, Y1 = b["collarMinX"], b["collarMinY"], b["collarMaxX"], b["collarMaxY"]
    z = grow_to_collar(cz, cx0, cy0, cell, (bz, bx0, by0, bcell), (X0, Y0, X1, Y1))
    # the band: its posts strictly inside the collar sunk (the core is drawn there)
    bz = bz.astype(np.float64).copy()
    bi0, bi1 = b["skippedColumns"]; bj0, bj1 = b["skippedRows"]
    if (abs(bx0 + (bi0 - 1) * bcell - X0) > 1e-6 or abs(bx0 + (bi1 + 1) * bcell - X1) > 1e-6 or abs(by0 + (bj0 - 1) * bcell - Y0) > 1e-6
            or abs(by0 + (bj1 + 1) * bcell - Y1) > 1e-6): raise SystemExit("ground.json: the band's skipped posts are not the inside of its collar")
    low = min(float(z.min()), float(bz.min())) - PIT
    sink_collar(bz, bx0, by0, bcell, (X0, Y0, X1, Y1), (z, X0, Y0, cell), low)
    print(f"ground: core {cz.shape[1]} x {cz.shape[0]} at {cell} m grown to the collar {z.shape[1]} x {z.shape[0]}; band {bz.shape[1]} x {bz.shape[0]} at {bcell} m ({b['beyond']})")
    return (z.astype(np.float32), X0, Y0, cell), (bz.astype(np.float32), bx0, by0, bcell), (X0, Y0, X1, Y1), low, hole_of((X0, Y0, X1, Y1), bcell)


def ground_parts_v2(gdir):
    """v2 (sparse terrain, NOTE_Terrain_To_UnrealIG_Ground_Json_V2): a list of PARTS, each drawn over the coarser one it names (`over`) - an inset
    over the outer, the outer over the band. Every part that is drawn over another is grown to its collar (grow_to_collar, zipped to that
    part's own surface); every part's posts strictly inside a collar drawn over it are sunk. Returns [{name, kind, z, x0, y0, cell,
    keep: collar | None (the part keeps the inside), holes: [collar] (the parts drawn over it keep those)}], coarsest first, and the pit."""
    with open(os.path.join(gdir, "ground.json"), encoding="utf-8") as f:
        g = json.load(f)
    if g.get("schemaVersion") != 2: raise SystemExit(f"ground.json schemaVersion {g.get('schemaVersion')}: not v2")
    raw = {}
    for p in g["parts"]:
        z, x0, y0, cell = read_heights(os.path.join(gdir, p["file"]))
        if (z.shape[1], z.shape[0]) != (p["cols"], p["rows"]) or abs(x0 - p["origin"][0]) > 1e-6 or abs(y0 - p["origin"][1]) > 1e-6 or abs(cell - p["cell"]) > 1e-9:
            raise SystemExit(f"ground.json part {p['name']}: the file's grid differs from the entry")
        raw[p["name"]] = (z, x0, y0, cell)
    out = {}
    for p in g["parts"]:
        z, x0, y0, cell = raw[p["name"]]
        if p.get("over"):
            if p["over"] not in raw: raise SystemExit(f"ground.json part {p['name']}: over an unknown part {p['over']}")
            col = tuple(p["collar"])
            out[p["name"]] = {"name": p["name"], "kind": p["kind"], "z": grow_to_collar(z, x0, y0, cell, raw[p["over"]], col),
                              "x0": col[0], "y0": col[1], "cell": cell, "keep": col, "holes": []}
        else:
            out[p["name"]] = {"name": p["name"], "kind": p["kind"], "z": z.astype(np.float64).copy(), "x0": x0, "y0": y0, "cell": cell, "keep": None, "holes": []}
    low = min(float(q["z"].min()) for q in out.values()) - PIT
    for p in g["parts"]:
        if not p.get("over"): continue
        q = out[p["over"]]; f = out[p["name"]]
        sink_collar(q["z"], q["x0"], q["y0"], q["cell"], tuple(p["collar"]), (f["z"], f["x0"], f["y0"], f["cell"]), low)
        q["holes"].append(hole_of(tuple(p["collar"]), q["cell"]))
    order = sorted(out.values(), key=lambda q: -q["cell"])
    for q in order:
        q["z"] = q["z"].astype(np.float32)
        print(f"ground v2: {q['kind']} {q['name']} {q['z'].shape[1]} x {q['z'].shape[0]} at {q['cell']:g} m" + (f", grown to its collar {q['keep']}" if q["keep"] else "")
              + (f", {len(q['holes'])} hole(s)" if q["holes"] else ""))
    return order, low


def landscape_of(z, x0, y0, cell, comp, out, fname, pad_low=None):
    """the 16-bit heights + placement for HrotTerrainLibrary.import_heights (UL-9), padded east / north to whole components (UL-7) -
    by the edge posts, or sunk to pad_low (a part that is clipped out there)"""
    rows, cols = z.shape
    pad_c = (-(cols - 1)) % comp; pad_r = (-(rows - 1)) % comp
    if pad_c or pad_r:
        z = (np.pad(z, ((0, pad_r), (0, pad_c)), mode="edge") if pad_low is None
             else np.pad(z, ((0, pad_r), (0, pad_c)), mode="constant", constant_values=pad_low))
        rows, cols = z.shape
    zmin, zmax = float(z.min()), float(z.max())
    rng = max(zmax - zmin, 0.01)
    h16 = np.clip(np.rint((z - zmin) / rng * 65535.0), 0, 65535).astype("<u2")
    h16[::-1].tofile(os.path.join(out, fname))
    return z, {"r16": fname, "sizeX": cols, "sizeY": rows, "quadsPerSection": comp, "sectionsPerComponent": 1,
               "locationCm": [x0 * 100.0, -(y0 + (rows - 1) * cell) * 100.0, zmin * 100.0 + 32768.0 * rng * 100.0 / 65535.0],
               "scaleCm": [cell * 100.0, cell * 100.0, rng * 100.0 * 128.0 / 65535.0], "heightStep_m": rng / 65535.0}


def composite(order, extent, cell):
    """U-29 v2: ONE grid over `extent` (x0, y0, x1, y1 m) at `cell`, each post from the finest part drawn there (a part keeps the inside of
    its collar) - for the look inputs (cover mask, tree heights, views), which read one grid. Returns z, x0, y0, cell"""
    X0, Y0, X1, Y1 = extent
    xs = X0 + np.arange(int(round((X1 - X0) / cell)) + 1) * cell; ys = Y0 + np.arange(int(round((Y1 - Y0) / cell)) + 1) * cell
    gx, gy = np.meshgrid(xs, ys)
    z = np.zeros(gx.shape, dtype=np.float64)
    # ⭐ b17 (2026-12-26, sparse-land-mini on HROT's export): drawn-over order by KIND (band, outer, insets), then coarsest cell - by cell alone a
    #   band at the OUTER's cell (HROT's default since CE-5094) could paint after the outer, its sunk posts overwriting it (every tree 9.4 m, under the hill)
    rank = {"band": 0, "outer": 1, "inset": 2}
    order = sorted(order, key=lambda q: (rank.get(q.get("kind"), 2), -q["cell"]))
    for q in order:   # each finer part paints over the inside of its collar
        inside = np.ones(gx.shape, bool) if q["keep"] is None else (
            (gx >= q["keep"][0]) & (gx <= q["keep"][2]) & (gy >= q["keep"][1]) & (gy <= q["keep"][3]))
        z = np.where(inside, bilinear(q["z"], q["x0"], q["y0"], q["cell"], gx, gy), z)
    return z.astype(np.float32), X0, Y0, cell


def rect_cm(r):
    """a rectangle (x0, y0, x1, y1) m in Unreal cm (Y south): x0, y0, x1, y1"""
    return [r[0] * 100.0, -r[3] * 100.0, r[2] * 100.0, -r[1] * 100.0]


# ── main ─────────────────────────────────────────────────────────────────────────────────────────────────────────────────────
def main():
    ap = argparse.ArgumentParser(description=__doc__.split("\n")[0])
    ap.add_argument("terrain"); ap.add_argument("out")
    ap.add_argument("--crs", choices=("auto", "local"), default="auto")
    ap.add_argument("--component-quads", type=int, choices=(7, 15, 31, 63, 127, 255), default=None,
                    help="pad to whole components of this many quads (default: 255 above 2 000 quads, 127 above 400, else 63)")
    ap.add_argument("--tree-spacing", type=float, default=8.0, help="metres between trees in our forests (8 ⇒ one per ~64 m²)")
    ap.add_argument("--look", action="store_true", help="also the look inputs: the cover mask, the tree scatter, the views (UL-10)")
    ap.add_argument("--look-cell-max", type=float, default=2.0)   # the coarsest look grid allowed over a sparse terrain (m); 2 = the guard (trees / water in an inset on the wrong heights beyond it)
    ap.add_argument("--panels", default=None, help="U-20: `hrot-ig-export panels` output (panels.json); template houses are built from HROT's panels")
    ap.add_argument("--no-pad", action="store_true", help="write the grid as it is (Unreal may resample it - UL-7)")
    ap.add_argument("--sea-beyond", type=float, default=8000.0, help="U-59: a sparse sea terrain's look-only sea past its outer edge (m; HROT draws nothing there since CE-5507)")
    ap.add_argument("--surfaces", default=None, help="U-59: `hrot-ig-export surfaces` output (surfaces.geojson) - its paved polygons (a runway's strip and pads) drawn as asphalt")
    ap.add_argument("--ground", default=None, help="U-29: `hrot-ig-export ground` output folder - the core (1 m) + HROT's own band, two landscapes")
    a = ap.parse_args()
    import rasterio
    from rasterio.transform import from_origin

    folder = os.path.abspath(a.terrain)
    # the shared templates: the repo's assets/buildings, and the editor's data root (data/shared/assets/buildings) when it has one
    TEMPLATE_DIRS[:] = [os.path.join(folder, "buildings")] + [d for d in (os.path.join(os.path.dirname(os.path.dirname(folder)), "buildings"),
                        os.path.join(REPO, "data", "shared", "assets", "buildings"), os.path.join(REPO, "assets", "buildings")) if os.path.isdir(d)]
    with open(os.path.join(folder, "terrain.json"), encoding="utf-8") as f:
        terrain = json.load(f)
    name = terrain.get("name") or os.path.basename(folder)
    with open(os.path.join(folder, terrain["world"]), encoding="utf-8") as f:
        world = json.load(f)
    band = None; v2 = None
    gver = json.load(open(os.path.join(a.ground, "ground.json"), encoding="utf-8")).get("schemaVersion", 1) if a.ground else None
    if gver == 2:   # ⭐ U-29 v2 (sparse terrain): every part its own landscape; the look reads one composite grid
        v2, pit = ground_parts_v2(a.ground)
        outer = next(q for q in v2 if q["kind"] == "outer")
        ext = (outer["x0"], outer["y0"], outer["x0"] + (outer["z"].shape[1] - 1) * outer["cell"], outer["y0"] + (outer["z"].shape[0] - 1) * outer["cell"])
        fine = min(q["cell"] for q in v2)
        ccell = fine * max(1, int(np.ceil(max(ext[2] - ext[0], ext[3] - ext[1]) / fine / 4096)))
        if a.look and ccell > a.look_cell_max:   # --look-cell-max: a sea terrain whose inset holds little to place (sparse-sea-mini: no buildings) may take a coarser look grid
            raise SystemExit(f"--look over a sparse terrain this large needs a {ccell:g} m composite: the look over a large outer is open (DRAFT_Unreal_Image_Generator U-29 v2, item 2)")
        z, x0, y0, cell = composite(v2, ext, ccell)
        if ccell > fine: FINE[:] = [(q["z"], q["x0"], q["y0"], q["cell"]) for q in v2 if q["kind"] == "inset"]   # objects stand on the insets' own posts
        print(f"ground v2: the look's composite grid {z.shape[1]} x {z.shape[0]} at {cell:g} m over the outer")
    elif a.ground:   # ⭐ U-29: HROT's own ground - every terrain (a flat one too) at 1 m, and HROT's band beyond it
        (z, x0, y0, cell), band, collar, pit, bhole = ground_parts(a.ground)
    else:
        hg = (world.get("hrot") or {}).get("heightGrid")
        if not hg: raise SystemExit("the world names no heightGrid (a flat terrain) — export with --ground (hrot-ig-export ground)")
        hp = os.path.join(folder, hg)
        z, x0, y0, cell = read_heights(hp) if hp.endswith(".heights") else read_asc(hp)
    rows, cols = z.shape
    hrot_posts = [cols, rows]

    # ⭐ UL-7 (measured): Unreal builds a landscape from whole COMPONENTS of 7 · 15 · 31 · 63 · 127 · 255 quads. A grid that is not a whole
    # number of them is RESAMPLED by "Auto" (Stechovice 4 066 × 4 304 quads → stretched to 16 × 17 components of 255: heights off by up to
    # 1 m) or tiled into the smallest component that divides it (city-battle 1 500 = 100 × 15 ⇒ 10 000 components). ⇒ pad the east and
    # north edges up to whole components by REPEATING the edge posts — what HROT's own ground does past its edge (Sample clamps), so the
    # play area is untouched and the vertices stay on our posts.
    quads = max(cols, rows) - 1
    comp = a.component_quads or (255 if quads > 2000 else 127 if quads > 400 else 63)
    pad_c = (-(cols - 1)) % comp; pad_r = (-(rows - 1)) % comp
    if not a.no_pad and (pad_c or pad_r):
        z = (np.pad(z, ((0, pad_r), (0, pad_c)), mode="edge") if band is None
             else np.pad(z, ((0, pad_r), (0, pad_c)), mode="constant", constant_values=pit))   # U-29: beyond the collar the band is drawn - sunk   # row 0 = south ⇒ the added rows are NORTH, the added columns EAST
        rows, cols = z.shape

    crs, (de, dn), what = frame_of(terrain, a.crs)
    os.makedirs(a.out, exist_ok=True)
    tif = os.path.join(a.out, f"{name}.height.tif")
    # ⭐ UL-4 (measured): Landscape Combinator puts a landscape VERTEX on each pixel's north-west CORNER, not its centre — a pixel-is-area
    # GeoTIFF of our posts landed half a cell east and south (5 m on basic-desert). ⇒ the corner sits ON the post: the landscape's vertices
    # are then exactly HROT's posts. (A GIS tool reading this file as pixel-is-area sees the grid half a cell off — the file is for Unreal.)
    transform = from_origin(x0 + de, y0 + dn + (rows - 1) * cell, cell, cell)
    with rasterio.open(tif, "w", driver="GTiff", width=cols, height=rows, count=1, dtype="float32", crs=crs, transform=transform,
                       compress="deflate") as ds:
        ds.write(z[::-1], 1)   # north row first
        ds.update_tags(HROT_TERRAIN=name, HROT_VERTEX="pixel north-west corner = HROT post (UL-4)")

    # ⭐ our own Unreal import (tools/unreal/HrotTerrain, UL-9): the 16-bit heights and the exact placement, computed HERE so nothing is
    # resampled in Unreal. Unreal: X east, Y SOUTH, cm; a landscape vertex (i, j) sits at Location + (i·Sx, j·Sy) and its height is
    # Location.Z + (h − 32768) / 128 · Sz. ⇒ the NORTH row first; Sz spreads the height range over the 16 bits.
    zmin, zmax = float(z.min()), float(z.max())
    rng = max(zmax - zmin, 0.01)
    h16 = np.clip(np.rint((z - zmin) / rng * 65535.0), 0, 65535).astype("<u2")
    h16[::-1].tofile(os.path.join(a.out, f"{name}.height.r16"))   # row 0 = south in z ⇒ reversed: the north row first
    sz = rng * 100.0 * 128.0 / 65535.0
    unreal = {"r16": f"{name}.height.r16", "sizeX": cols, "sizeY": rows, "quadsPerSection": comp if not a.no_pad else None,
              "sectionsPerComponent": 1,
              "locationCm": [x0 * 100.0, -(y0 + (rows - 1) * cell) * 100.0, zmin * 100.0 + 32768.0 * rng * 100.0 / 65535.0],
              "scaleCm": [cell * 100.0, cell * 100.0, sz], "heightStep_m": rng / 65535.0}

    if band is not None:   # U-29: the band landscape, and the collar both are clipped at (Unreal cm: Y south)
        bz_, bx0_, by0_, bcell_ = band
        bq = max(bz_.shape) - 1
        _, unreal["band"] = landscape_of(bz_, bx0_, by0_, bcell_, 63 if bq > 100 else 31, a.out, f"{name}.band.r16", pad_low=None)
        unreal["clipCm"] = rect_cm(collar)   # x0, y0, x1, y1 (Unreal)
        unreal["bandHoleCm"] = rect_cm(bhole)   # the band's hole: the collar less its skirt ring (sink_collar)
    if v2 is not None:   # U-29 v2: the finest part is THE landscape (labelled <terrain>); every other part is <terrain>-<part>, each with the
        # rectangle it keeps (its collar) and the holes it leaves to the parts drawn over it - hrot_look clips each at them
        def qspec(q):
            qq = max(q["z"].shape) - 1   # the component size that pads least (<= 64 components a side): a part's pad is clipped ground
            qc = min((c_ for c_ in (127, 63, 31, 15) if -(-qq // c_) <= 64), key=lambda c_: ((-qq) % c_, -c_))
            _, sp = landscape_of(q["z"], q["x0"], q["y0"], q["cell"], qc, a.out, f"{name}.{q['name']}.r16",
                                 pad_low=pit if q["keep"] else None)
            sp.update({"part": q["name"], "kind": q["kind"], "keepCm": rect_cm(q["keep"]) if q["keep"] else None, "holesCm": [rect_cm(h) for h in q["holes"]]})
            return sp
        first = min(v2, key=lambda q: (q["cell"], -q["z"].size))
        unreal = qspec(first)
        unreal["parts"] = [qspec(q) for q in v2 if q is not first]

    feats, counts = features(folder, terrain, world)
    for f in feats: offset_geometry(f["geometry"], de, dn)
    # ⭐ U-59 (2026-12-27, CE-5505 / CE-5507): the SEA past the terrain's edge, for hrot_water_mesh (look only - HROT's sea polygon stays the terrain's).
    #   v1 (dense): HROT's band holds the edge's depth beyond a sea edge (band.seaLevel) - the sheet covers the band. v2 (sparse): nothing is drawn past
    #   the outer ("beyond": "edge-held") - the sheet goes --sea-beyond m past it, so the 20 km sea meets the sky at the horizon, not at an edge
    apron = None
    if a.ground:
        g_ = json.load(open(os.path.join(a.ground, "ground.json"), encoding="utf-8"))
        if g_.get("schemaVersion", 1) == 1 and (g_.get("band") or {}).get("seaLevel") is not None:
            c_, b_ = g_["core"], g_["band"]
            apron = {"level": float(b_["seaLevel"]), "cell": float(b_["cell"]) / 2,
                     "inner": [c_["boundsMinX"], c_["boundsMinY"], c_["boundsMaxX"], c_["boundsMaxY"]],
                     "outer": [b_["originX"], b_["originY"], b_["originX"] + (b_["cols"] - 1) * b_["cell"], b_["originY"] + (b_["rows"] - 1) * b_["cell"]]}
        elif g_.get("schemaVersion") == 2 and g_.get("seaLevel") is not None and not any(q_.get("kind") == "band" for q_ in g_["parts"]) and a.sea_beyond > 0:
            o_ = next(q_ for q_ in g_["parts"] if q_["kind"] == "outer")
            inner = [o_["origin"][0], o_["origin"][1], o_["origin"][0] + (o_["cols"] - 1) * o_["cell"], o_["origin"][1] + (o_["rows"] - 1) * o_["cell"]]
            apron = {"level": float(g_["seaLevel"]), "cell": float(o_["cell"]), "inner": inner,
                     "outer": [inner[0] - a.sea_beyond, inner[1] - a.sea_beyond, inner[2] + a.sea_beyond, inner[3] + a.sea_beyond]}
        if apron: print(f"sea apron: level {apron['level']:g} m, {apron['inner']} -> {apron['outer']} at {apron['cell']:g} m")
    look = write_look(a.out, name, feats, z, x0, y0, cell, rows, cols, unreal, de, dn, tree_spacing=a.tree_spacing, folder=folder, surfaces=a.surfaces,
                      terrain=terrain, apron=apron) if a.look else None
    if a.look:
        import terrain_look as tl
        local = [{**f, "geometry": {"type": f["geometry"]["type"], "coordinates": _shift(f["geometry"]["coordinates"], -de, -dn)}} for f in feats]
        def lowest(r_):
            return min(refine(x, y, float(z[int(np.clip(round((y - y0) / cell), 0, rows - 1)), int(np.clip(round((x - x0) / cell), 0, cols - 1))])) for x, y in r_)
        panels = json.load(open(a.panels, encoding="utf-8")) if a.panels else None
        look["buildingMeshes"] = tl.write_buildings(a.out, name, local, template, lowest, x0, y0, panels=panels)
    vec = {"type": "FeatureCollection", "name": name, "features": feats}
    if crs is not None:
        epsg = crs.to_epsg()
        vec["crs"] = {"type": "name", "properties": {"name": f"urn:ogc:def:crs:EPSG::{epsg}" if epsg else crs.to_wkt()}}
    with open(os.path.join(a.out, f"{name}.vectors.geojson"), "w", encoding="utf-8") as f:
        json.dump(vec, f)
    # one file per kind as well: Landscape Combinator's spline importer turns EVERY feature of a file into a spline, so each of its
    # importers (buildings, roads, walls, forests) is pointed at its own kind
    # ⭐ UL-5 (measured): its spline importer reads EVERY vector file as WGS84 lon / lat (EPSG:4326 — SplineImporter.cpp:231), whatever
    # CRS the file declares ⇒ these per-kind files are in lon / lat (RFC 7946's own CRS); the plugin projects them into the level's CRS
    to_ll = None
    if crs is not None:
        from pyproj import Transformer
        to_ll = Transformer.from_crs(crs, "EPSG:4326", always_xy=True)
    def ll(c):
        if isinstance(c[0], (int, float)):
            lon, lat = to_ll.transform(c[0], c[1]); return [round(lon, 9), round(lat, 9)]
        return [ll(x) for x in c]
    for kind in sorted({f["properties"]["hrot_kind"] for f in feats}):
        sub = [x for x in feats if x["properties"]["hrot_kind"] == kind]
        if to_ll is not None:
            sub = [{**x, "geometry": {"type": x["geometry"]["type"], "coordinates": ll(x["geometry"]["coordinates"])}} for x in sub]
        with open(os.path.join(a.out, f"{name}.{kind}s.geojson"), "w", encoding="utf-8") as f:
            json.dump({"type": "FeatureCollection", "name": f"{name}.{kind}s", "features": sub}, f)
    # U-71 (CE-13336, night): HROT's road net beside the export, for the client's street lamps (look.py copies it into <project>/Data/<terrain>)
    for rn in ("roads.json", f"{name}.roads.json", f"{name}-ground.roads.json"):
        if os.path.exists(os.path.join(folder, rn)):
            import shutil
            shutil.copyfile(os.path.join(folder, rn), os.path.join(a.out, f"{name}.roads.json")); break
    if a.look and look.get("buildingMeshes") and os.path.exists(os.path.join(a.out, f"{name}.buildings-index.json")):
        import terrain_furniture   # U-24: furniture along the inside walls, Unreal only (reads the index + buildings.geojson just written)
        look["furniture"] = terrain_furniture.place(a.out, name, terrain_furniture.load_templates(TEMPLATE_DIRS))

    # ⭐ the SHORT form Landscape Combinator needs (UL-3): it names a working folder after the CRS (only ':' replaced), so a WKT string
    # (quotes, brackets) is an invalid path and its Reproject phase fails ⇒ "EPSG:n", or the PROJ string for the transverse Mercator
    user_input = (f"EPSG:{crs.to_epsg()}" if crs.to_epsg() else crs.to_proj4().replace(" +type=crs", "")) if crs else None
    info = {"terrain": name, "frame": what, "seaApron": apron, "crsUserInput": user_input, "crs": crs.to_wkt() if crs else None, "epsg": crs.to_epsg() if crs else None,
            "localToProjected": [de, dn], "posts": [cols, rows], "hrotPosts": hrot_posts, "componentQuads": None if a.no_pad else comp,
            "components": None if a.no_pad else [(cols - 1) // comp, (rows - 1) // comp], "cell": cell, "southWestPost": [x0, y0],
            "zMin": float(z.min()), "zMax": float(z.max()), "unreal": unreal, "features": counts, "look": look,
            # ⭐ CE-4662 (TD-9) — the ground material map's legend: every feature carries "thermal_class" (one of these); bare ground is "ground"
            "thermal": {"classes": THERMAL_CLASSES, "ground": thermal_library(folder)[1].get("ground")}}
    with open(os.path.join(a.out, f"{name}.frame.json"), "w", encoding="utf-8") as f:
        json.dump(info, f, indent=1)
    print(json.dumps(info, indent=1)[:1500] if crs is None else json.dumps({k: v for k, v in info.items() if k != "crs"}, indent=1))


if __name__ == "__main__":
    main()
