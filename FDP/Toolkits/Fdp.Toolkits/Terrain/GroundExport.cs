using System;
using System.Globalization;
using System.IO;
using System.Numerics;
using System.Text.Json;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐ <c>CE-11121</c> (📄 docs/designs/IG/DESIGN_IG_Export_Tool.md §5) — HROT's GROUND as a package an external image generator draws: the CORE (the terrain's bounds at a fine cell, every post the world's own
    /// <see cref="TerrainWorld.GroundHeightAt"/> — the surface HROT stands men on) and the BAND (the apron's coarse lattice out beyond it, <see cref="TerrainWorldMesh.ApronLatticeOf(Vector2, Vector2, float, float)"/>'s rule), each as an HRTH v1
    /// store (<see cref="TerrainHeightTiles"/>), plus a small manifest. ⭐ Nothing is re-derived: heights, the triangle rule, the hilly <see cref="TerrainWorld.Beyond"/> band and the lattice all come from the code a node runs;
    /// the executable (<c>hrot-ig-export ground</c>) only loads a folder and writes the files. Culture-invariant; the same world gives the same bytes.
    /// </summary>
    public static class GroundExport
    {
        /// <summary>One exported grid: an HRTH store with its placement (the south-west post and the cell).</summary>
        public sealed class Part
        {
            public Part(TerrainHeightTiles tiles, Vector2 origin, float cell, int cols, int rows) { Tiles = tiles; Origin = origin; Cell = cell; Cols = cols; Rows = rows; }
            public TerrainHeightTiles Tiles { get; }
            public Vector2 Origin { get; }
            public float Cell { get; }
            public int Cols { get; }
            public int Rows { get; }
            public float X(int c) => Origin.X + c * Cell;
            public float Y(int r) => Origin.Y + r * Cell;
            public void Write(Stream s) => Tiles.Write(s, Origin, Cell);
        }

        /// <summary>The cell the core is laid at: the finest of <paramref name="cell"/> and the terrain's own height cell (a flat terrain has none, so <paramref name="cell"/>).</summary>
        public static float CoreCellOf(TerrainWorld world, float cell)
            => world.Height is { } grid ? MathF.Min(cell, grid.CellSize) : cell;

        /// <summary>
        /// The CORE: the terrain's bounds (<see cref="TerrainWorld.BoundsMin"/>..<see cref="TerrainWorld.BoundsMax"/>) on a grid of <see cref="CoreCellOf"/> — column c, row r (row 0 = south) at
        /// <c>BoundsMin + (c, r)·cell</c>, enough posts to cover the far corner — each post <see cref="TerrainWorld.GroundHeightAt"/> of the world as given (a node's merged ground when the caller merged an overlay).
        /// </summary>
        public static Part Core(TerrainWorld world, float cell)
        {
            if (!(cell > 0f)) throw new ArgumentOutOfRangeException(nameof(cell));
            cell = CoreCellOf(world, cell);
            var min = world.BoundsMin;
            int cols = Math.Max(2, (int)MathF.Ceiling((world.BoundsMax.X - min.X) / cell) + 1);
            int rows = Math.Max(2, (int)MathF.Ceiling((world.BoundsMax.Y - min.Y) / cell) + 1);
            var z = new float[cols * rows];
            for (int r = 0; r < rows; r++)
            {
                float y = min.Y + r * cell;
                for (int c = 0; c < cols; c++) z[r * cols + c] = world.GroundHeightAt(min.X + c * cell, y);
            }

            return new Part(TerrainHeightTiles.FromRows(z, cols, rows), min, cell, cols, rows);
        }

        /// <summary>
        /// The BAND: the apron's lattice (<see cref="TerrainWorldMesh.ApronLatticeOf(TerrainWorld, float, float)"/>: posts at multiples of <paramref name="cell"/>, the collar's outer rectangle and <paramref name="extent"/> metres beyond it),
        /// every post <see cref="TerrainWorld.GroundHeightAt"/> — the height a unit out there stands at, the hills of <see cref="TerrainWorld.Beyond"/> included. The posts STRICTLY INSIDE the collar rectangle belong to the core and
        /// the collar (the apron draws no coarse cell there): they are SKIPPED — an HRTH store is a rectangle, so they hold the CORE'S EDGE height (the ground at the nearest point of the terrain's bounds), which is the
        /// apron collar's rule (the band meets the core on the core's own edge heights, no step); <see cref="IsSkipped"/> says which they are.
        /// </summary>
        public static Part Band(TerrainWorld world, float cell, float extent)
        {
            if (!(cell > 0f)) throw new ArgumentOutOfRangeException(nameof(cell));
            var lat = TerrainWorldMesh.ApronLatticeOf(world, extent, cell);
            int cols = lat.Gi1 - lat.Gi0 + 1, rows = lat.Gj1 - lat.Gj0 + 1;
            var z = new float[cols * rows];
            var min = world.BoundsMin; var max = world.BoundsMax;
            for (int r = 0; r < rows; r++)
            {
                int j = lat.Gj0 + r;
                float y = j * cell;
                for (int c = 0; c < cols; c++)
                {
                    int i = lat.Gi0 + c;
                    float x = i * cell;
                    z[r * cols + c] = IsSkipped(lat, i, j)
                        ? world.GroundHeightAt(Math.Clamp(x, min.X, max.X), Math.Clamp(y, min.Y, max.Y))   // under the core: its edge height
                        : world.GroundHeightAt(x, y);
                }
            }

            return new Part(TerrainHeightTiles.FromRows(z, cols, rows), new Vector2(lat.Gi0 * cell, lat.Gj0 * cell), cell, cols, rows);
        }

        /// <summary>True when the band post at lattice index (<paramref name="i"/>, <paramref name="j"/>) lies strictly inside the collar rectangle (the apron skips it: the core and the collar are there).</summary>
        public static bool IsSkipped(TerrainWorldMesh.ApronLattice lat, int i, int j) => i > lat.Ci0 && i < lat.Ci1 && j > lat.Cj0 && j < lat.Cj1;

        /// <summary>The manifest <c>ground.json</c>: what the two stores are and where they sit. Indented, invariant, deterministic (no clock); <paramref name="commit"/> is the HROT commit the export was made at ("unknown" when none).</summary>
        public static string Manifest(TerrainWorld world, Part core, Part band, float bandExtent, string commit, string coreFile = "core.heights", string bandFile = "band.heights")
        {
            var lat = TerrainWorldMesh.ApronLatticeOf(world, bandExtent, band.Cell);
            float c = band.Cell;
            var obj = new
            {
                format = "hrot-ground/1",
                terrain = world.Name ?? "",
                commit,
                units = "metres, x east, y north, z up, row 0 = south",
                core = new
                {
                    file = coreFile, originX = (double)core.Origin.X, originY = (double)core.Origin.Y, cell = (double)core.Cell, cols = core.Cols, rows = core.Rows,
                    boundsMinX = (double)world.BoundsMin.X, boundsMinY = (double)world.BoundsMin.Y, boundsMaxX = (double)world.BoundsMax.X, boundsMaxY = (double)world.BoundsMax.Y,
                },
                band = new
                {
                    beyond = world.Beyond is { HasField: true } ? "sumo-field" : "default-hills",   // what lies beyond the terrain: the SUMO net's own ground (a node with a net) or the default hilly band
                    file = bandFile, originX = (double)band.Origin.X, originY = (double)band.Origin.Y, cell = (double)band.Cell, cols = band.Cols, rows = band.Rows, extent = (double)bandExtent,
                    // the collar's outer rectangle (lattice lines): posts strictly inside it are skipped and hold the core's edge height
                    collarMinX = lat.Ci0 * (double)c, collarMinY = lat.Cj0 * (double)c, collarMaxX = lat.Ci1 * (double)c, collarMaxY = lat.Cj1 * (double)c,
                    skippedColumns = new[] { lat.Ci0 + 1 - lat.Gi0, lat.Ci1 - 1 - lat.Gi0 },
                    skippedRows = new[] { lat.Cj0 + 1 - lat.Gj0, lat.Cj1 - 1 - lat.Gj0 },
                },
            };
            return JsonSerializer.Serialize(obj, new JsonSerializerOptions { WriteIndented = true }).Replace("\r\n", "\n") + "\n";
        }
    }
}
