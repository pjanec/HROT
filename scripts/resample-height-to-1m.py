#!/usr/bin/env python3
"""CE-11123 (R-11027) — re-store a terrain's height grid at 1 m, the SURFACE UNCHANGED, where no generator exists (highway-rest).

Every 1 m post is HROT's own TerrainHeightGrid.Sample rule (two triangles per cell, the south-east one when u >= v) of the source grid. A 10 m cell's diagonal runs through the corners of the
1 m cells inside it, so the 1 m grid's own triangles are exactly the old planes: GroundHeightAt answers the same everywhere (up to float rounding).

Usage: python3 scripts/resample-height-to-1m.py <in.asc | in.heights> <out.heights> [cell=1]
"""
import os
import sys
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from hrth import read_asc, read_hrth, sample, write_hrth


def main():
    src, dst = sys.argv[1], sys.argv[2]
    cell = float(sys.argv[3]) if len(sys.argv) > 3 else 1.0
    z, ox, oy, c0 = read_hrth(src) if src.endswith(".heights") else read_asc(src)
    rows, cols = z.shape
    nx, ny = int(round((cols - 1) * c0 / cell)) + 1, int(round((rows - 1) * c0 / cell)) + 1
    xs = ox + np.arange(nx) * cell
    ys = oy + np.arange(ny) * cell
    gx, gy = np.meshgrid(xs, ys)
    out = sample(z, ox, oy, c0, gx, gy).astype(np.float32)
    write_hrth(dst, out, ox, oy, cell)
    print(f"{src}: {cols}x{rows} at {c0:g} m -> {dst}: {nx}x{ny} at {cell:g} m ({os.path.getsize(dst)} bytes)")


if __name__ == "__main__":
    main()
