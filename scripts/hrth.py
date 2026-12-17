#!/usr/bin/env python3
"""HROT's tiled height store ("HRTH" v1, Fdp.Toolkit.Terrain.TerrainHeightTiles) — the writer and reader the terrain generators share (CE-11123, R-11027).

Layout (little-endian): "HRTH" u32 magic 0x48545248 - i32 version 1 - u32 cols - u32 rows - f64 originX - f64 originY - f64 cellSize - u32 tileSize (256) - u32 tilesX - u32 tilesY,
then tilesX*tilesY tiles (the south row of tiles first, west first), each tileSize^2 f32 row-major, row 0 = SOUTH; a tile past the east / north edge repeats the edge post.
`z` is a numpy float32 array shaped (rows, cols), row 0 = the SOUTH row; (originX, originY) is the south-west POST (an ESRI ASCII grid's xllcenter / yllcenter).
"""
import struct
import numpy as np

MAGIC, VERSION, TILE = 0x48545248, 1, 256


def write_hrth(path, z, origin_x, origin_y, cell):
    z = np.ascontiguousarray(z, dtype="<f4")
    rows, cols = z.shape
    tx, ty = (cols + TILE - 1) // TILE, (rows + TILE - 1) // TILE
    # pad by repeating the edge post, then cut into tiles
    padded = np.pad(z, ((0, ty * TILE - rows), (0, tx * TILE - cols)), mode="edge")
    with open(path, "wb") as f:
        f.write(struct.pack("<IiII", MAGIC, VERSION, cols, rows))
        f.write(struct.pack("<ddd", float(origin_x), float(origin_y), float(cell)))
        f.write(struct.pack("<III", TILE, tx, ty))
        for j in range(ty):
            for i in range(tx):
                f.write(padded[j * TILE:(j + 1) * TILE, i * TILE:(i + 1) * TILE].tobytes())


def read_hrth(path):
    """-> (z shaped (rows, cols) row 0 = south, origin_x, origin_y, cell)"""
    with open(path, "rb") as f:
        data = f.read()
    magic, version, cols, rows = struct.unpack_from("<IiII", data, 0)
    if magic != MAGIC or version != VERSION:
        raise SystemExit(f"{path}: not an HRTH v1 height store")
    ox, oy, cell = struct.unpack_from("<ddd", data, 16)
    tile, tx, ty = struct.unpack_from("<III", data, 40)
    tiles = np.frombuffer(data, dtype="<f4", offset=52, count=tx * ty * tile * tile).reshape(ty, tx, tile, tile)
    z = tiles.transpose(0, 2, 1, 3).reshape(ty * tile, tx * tile)[:rows, :cols]
    return np.ascontiguousarray(z, dtype=np.float32), ox, oy, cell


def read_asc(path):
    """An ESRI ASCII grid (north row first, xllcenter / yllcenter) -> (z row 0 = south, origin_x, origin_y, cell)."""
    with open(path) as f:
        head = {}
        for _ in range(6):
            k, v = f.readline().split()
            head[k.lower()] = float(v)
        z = np.loadtxt(f, dtype=np.float32, ndmin=2)
    if "xllcenter" not in head:
        raise SystemExit(f"{path}: needs xllcenter / yllcenter (the HROT convention)")
    return np.ascontiguousarray(z[::-1]), head["xllcenter"], head["yllcenter"], head["cellsize"]


def sample(z, ox, oy, cell, x, y):
    """TerrainHeightGrid.Sample, vectorised: bilinear on two triangles (south-east when u >= v), clamped to the grid."""
    rows, cols = z.shape
    fx = np.clip((np.asarray(x, dtype=np.float64) - ox) / cell, 0.0, cols - 1)
    fy = np.clip((np.asarray(y, dtype=np.float64) - oy) / cell, 0.0, rows - 1)
    c = np.minimum(fx.astype(np.int64), cols - 2)
    r = np.minimum(fy.astype(np.int64), rows - 2)
    u, v = fx - c, fy - r
    z00, z10, z01, z11 = (z[r, c].astype(np.float64), z[r, c + 1].astype(np.float64), z[r + 1, c].astype(np.float64), z[r + 1, c + 1].astype(np.float64))
    return np.where(u >= v, z00 + u * (z10 - z00) + v * (z11 - z10), z00 + v * (z01 - z00) + u * (z11 - z01))
