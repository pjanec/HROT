#!/usr/bin/env python3
"""CE-5502 - the archipelago's real source data, fetched once and committed (docs/designs/terrain/DESIGN_Archipelago_Showcase.md §0).
For each island: the OSM API /map answer (ODbL) as <island>.osm, a window of the Copernicus GLO-30 DEM (DSM) and of ESA WorldCover 10 m 2021 v200
(CC-BY 4.0), each written as a small uncompressed tiled GeoTIFF the OSM pipeline's CogReader reads. Run from the repo root: scripts/archipelago-sources.py [island ...]"""
import os, struct, urllib.request, zlib
import xml.etree.ElementTree as ET

OUT = os.path.join("assets", "terrain-input", "archipelago-sources")
AGENT = "hrot-terrain-tool"
# island: (its whole EXTENT: south, west, north, east; extra OSM relations to fetch whole). The inset boxes are the composer's (ArchipelagoSynth).
# Peleliu's outline is a place=island MULTIPOLYGON (13843144), not coastline ways: fetched with all its members.
ISLANDS = {"peleliu": ((6.970, 134.212, 7.056, 134.284), (13843144,)), "phawt": ((10.800, 98.160, 10.875, 98.230), ()),
           "kolipe": ((6.475, 99.280, 6.505, 99.320), ())}
MARGIN = 0.002

def get(url, first=None, last=None):
    headers = {"User-Agent": AGENT}
    if first is not None:
        headers["Range"] = "bytes=%d-%d" % (first, last)
    with urllib.request.urlopen(urllib.request.Request(url, headers=headers), timeout=300) as r:
        return r.read()

class Tiff:
    """The first IFD of a little-endian tiled TIFF, read by ranges (classic or BigTIFF)."""
    def __init__(self, url):
        self.url = url
        head = get(url, 0, 1 << 20)
        assert head[:2] == b"II"
        big = struct.unpack_from("<H", head, 2)[0] == 43
        ifd = struct.unpack_from("<Q" if big else "<I", head, 8 if big else 4)[0]
        def at(off, n):
            return head[off:off + n] if off + n <= len(head) else get(url, off, off + n - 1)
        count = struct.unpack_from("<Q" if big else "<H", at(ifd, 8 if big else 2))[0]
        esize, skip = (20, 8) if big else (12, 2)
        entries = at(ifd + skip, count * esize)
        self.tags = {}
        for i in range(count):
            e = i * esize
            tag, typ = struct.unpack_from("<HH", entries, e)
            n = struct.unpack_from("<Q" if big else "<I", entries, e + 4)[0]
            size = {1: 1, 2: 1, 3: 2, 4: 4, 12: 8, 16: 8}.get(typ, 1) * n
            field = entries[e + (12 if big else 8):e + esize]
            data = field[:size] if size <= (8 if big else 4) else at(struct.unpack_from("<Q" if big else "<I", field)[0], size)
            fmt = {3: "H", 4: "I", 12: "d", 16: "Q"}.get(typ)
            self.tags[tag] = struct.unpack("<%d%s" % (n, fmt), data[:size]) if fmt else data
        t = self.tags
        self.width, self.height, self.tw, self.th = t[256][0], t[257][0], t[322][0], t[323][0]
        self.bits, self.compression, self.predictor = t[258][0], t[259][0], t.get(317, (1,))[0]
        scale, tie = t[33550], t[33922]
        point = False
        keys = t.get(34735, ())
        for k in range(4, len(keys) - 3, 4):
            if keys[k] == 1025:
                point = keys[k + 3] == 2
        half = 0 if point else 0.5
        self.step = (scale[0], scale[1])
        self.origin = (tie[3] + (half - tie[0]) * scale[0], tie[4] - (half - tie[1]) * scale[1])   # pixel (0,0)'s centre
        self.cache = {}

    def tile(self, index):
        if index not in self.cache:
            off, n = self.tags[324][index], self.tags[325][index]
            raw = get(self.url, off, off + n - 1)
            if self.compression in (8, 32946):
                raw = zlib.decompress(raw)
            w, h, b = self.tw, self.th, self.bits // 8
            if self.predictor == 3:
                out = bytearray(w * h * 4)
                for y in range(h):
                    row = bytearray(raw[y * w * 4:(y + 1) * w * 4])
                    for i in range(1, len(row)):
                        row[i] = (row[i] + row[i - 1]) & 255
                    for k in range(4):
                        out[y * w * 4 + k:(y + 1) * w * 4:4] = row[(3 - k) * w:(4 - k) * w]
                raw = bytes(out)
            elif self.predictor == 2 and b == 1:
                rows = bytearray(raw)
                for y in range(h):
                    for i in range(y * w + 1, (y + 1) * w):
                        rows[i] = (rows[i] + rows[i - 1]) & 255
                raw = bytes(rows)
            else:
                assert self.predictor == 1, "predictor %d" % self.predictor
            self.cache[index] = raw
        return self.cache[index]

    def window(self, south, west, north, east):
        """The posts covering the box: (bytes, cols, rows, (lon, lat) of the north-west post's centre)."""
        c0 = int((west - self.origin[0]) / self.step[0]) - 2
        c1 = int((east - self.origin[0]) / self.step[0]) + 3
        r0 = int((self.origin[1] - north) / self.step[1]) - 2
        r1 = int((self.origin[1] - south) / self.step[1]) + 3
        c0, c1, r0, r1 = max(c0, 0), min(c1, self.width - 1), max(r0, 0), min(r1, self.height - 1)   # a box over a tile's edge: this tile's part
        b, across = self.bits // 8, (self.width + self.tw - 1) // self.tw
        out = bytearray()
        for r in range(r0, r1 + 1):
            c = c0
            while c <= c1:
                tx, ty = c // self.tw, r // self.th
                take = min(c1 + 1, (tx + 1) * self.tw) - c
                start = ((r % self.th) * self.tw + c % self.tw) * b
                out += self.tile(ty * across + tx)[start:start + take * b]
                c += take
        return bytes(out), c1 - c0 + 1, r1 - r0 + 1, (self.origin[0] + c0 * self.step[0], self.origin[1] - r0 * self.step[1])

def write_tiff(path, data, cols, rows, corner, step, floating):
    """An uncompressed, tiled (256) little-endian TIFF, PixelIsPoint, with ModelPixelScale / Tiepoint: what CogReader reads."""
    b, tile = 4 if floating else 1, 256
    across, down = (cols + tile - 1) // tile, (rows + tile - 1) // tile
    tiles = []
    for ty in range(down):
        for tx in range(across):
            t = bytearray(tile * tile * b)
            for y in range(tile):
                r = ty * tile + y
                if r >= rows:
                    break
                n = min(tile, cols - tx * tile)
                src = (r * cols + tx * tile) * b
                t[y * tile * b:(y * tile + n) * b] = data[src:src + n * b]
            tiles.append(bytes(t))
    entries = []
    def entry(tag, typ, values):
        fmt = {3: "H", 4: "I", 12: "d"}[typ]
        entries.append((tag, typ, len(values), struct.pack("<%d%s" % (len(values), fmt), *values)))
    entry(256, 4, [cols]); entry(257, 4, [rows]); entry(258, 3, [8 * b]); entry(259, 3, [1]); entry(277, 3, [1])
    entry(322, 3, [tile]); entry(323, 3, [tile])
    entry(324, 4, [0] * len(tiles)); entry(325, 4, [tile * tile * b] * len(tiles))
    entry(339, 3, [3 if floating else 1])
    entry(33550, 12, [step[0], step[1], 0.0]); entry(33922, 12, [0.0, 0.0, 0.0, corner[0], corner[1], 0.0])
    entry(34735, 3, [1, 1, 0, 1, 1025, 0, 1, 2])
    ifd_size = 2 + 12 * len(entries) + 4
    extra = 8 + ifd_size
    blobs = bytearray()
    offsets = {}
    for tag, typ, n, payload in entries:
        if len(payload) > 4:
            offsets[tag] = extra + len(blobs)
            blobs += payload
    tile_at = extra + len(blobs)
    tile_offsets = [tile_at + i * tile * tile * b for i in range(len(tiles))]
    with open(path, "wb") as f:
        f.write(b"II" + struct.pack("<HI", 42, 8) + struct.pack("<H", len(entries)))
        for tag, typ, n, payload in entries:
            if tag == 324:
                payload = struct.pack("<%dI" % n, *tile_offsets)
                if n > 1:
                    blobs[offsets[tag] - extra:offsets[tag] - extra + len(payload)] = payload
            value = struct.pack("<I", offsets[tag]) if tag in offsets else payload.ljust(4, b"\0")
            f.write(struct.pack("<HHI", tag, typ, n) + value)
        f.write(struct.pack("<I", 0) + bytes(blobs))
        for t in tiles:
            f.write(t)

def dem_name(lat, lon):
    return "Copernicus_DSM_COG_10_%s%02d_00_%s%03d_00_DEM" % ("S" if lat < 0 else "N", abs(lat), "W" if lon < 0 else "E", abs(lon))

def cover_name(lat, lon):
    la, lo = (lat // 3) * 3, (lon // 3) * 3
    return "ESA_WorldCover_10m_2021_v200_N%02dE%03d_Map" % (la, lo)

def merge(parts, path):
    """Several OSM API answers as one file: every node, way and relation once (nodes first, as OSM files are)."""
    seen = {"node": {}, "way": {}, "relation": {}}
    for part in parts:
        for e in ET.fromstring(part):
            if e.tag in seen:
                seen[e.tag].setdefault(e.get("id"), e)
    root = ET.Element("osm", version="0.6", generator="openstreetmap API /map", copyright="OpenStreetMap contributors", license="ODbL 1.0")
    for kind in ("node", "way", "relation"):
        for e in seen[kind].values():
            for a in ("changeset", "user", "uid"):   # who edited it is not terrain data
                e.attrib.pop(a, None)
            root.append(e)
    ET.ElementTree(root).write(path, encoding="utf-8", xml_declaration=True)

def main():
    import sys
    only = set(sys.argv[1:])   # CE-5510: fetch only the named islands (none = all); the others' committed bytes are left alone
    os.makedirs(OUT, exist_ok=True)
    for name, (box, relations) in ISLANDS.items():
        if only and name not in only:
            continue
        box = (box[0] - MARGIN, box[1] - MARGIN, box[2] + MARGIN, box[3] + MARGIN)
        osm = os.path.join(OUT, name + ".osm")
        if not os.path.exists(osm):
            parts = [get("https://api.openstreetmap.org/api/0.6/map?bbox=%f,%f,%f,%f" % (box[1], box[0], box[3], box[2]))]
            parts += [get("https://api.openstreetmap.org/api/0.6/relation/%d/full" % r) for r in relations]
            merge(parts, osm)
        os.makedirs(os.path.join(OUT, name), exist_ok=True)
        for lat in range(int(box[0]), int(box[2]) + 1):   # one DEM file per degree square, as Copernicus publishes them
            for lon in range(int(box[1]), int(box[3]) + 1):
                d = dem_name(lat, lon)
                tif = Tiff("https://copernicus-dem-30m.s3.amazonaws.com/%s/%s.tif" % (d, d))
                data, cols, rows, corner = tif.window(max(box[0], lat), max(box[1], lon), min(box[2], lat + 1), min(box[3], lon + 1))
                write_tiff(os.path.join(OUT, name, d + ".tif"), data, cols, rows, corner, tif.step, True)
                print(name, d, cols, rows)
        c = cover_name(int(box[0]), int(box[1]))
        tif = Tiff("https://esa-worldcover.s3.eu-central-1.amazonaws.com/v200/2021/map/%s.tif" % c)
        data, cols2, rows2, corner2 = tif.window(*box)
        write_tiff(os.path.join(OUT, name, "worldcover.tif"), data, cols2, rows2, corner2, tif.step, False)
        print(name, "worldcover", cols2, rows2, "osm", os.path.getsize(osm))

if __name__ == "__main__":
    main()
