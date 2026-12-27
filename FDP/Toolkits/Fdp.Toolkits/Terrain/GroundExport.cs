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
            => world.FinestCell(cell);   // ⭐ CE-5094 — the finest inset's cell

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
            return BandOn(world, TerrainWorldMesh.ApronLatticeOf(world, extent, cell), world.BoundsMin, world.BoundsMax, cell);
        }

        /// <summary>The band on lattice <paramref name="lat"/>, its collar's posts holding the edge height of the rectangle it goes round.</summary>
        private static Part BandOn(TerrainWorld world, TerrainWorldMesh.ApronLattice lat, Vector2 min, Vector2 max, float cell)
        {
            int cols = lat.Gi1 - lat.Gi0 + 1, rows = lat.Gj1 - lat.Gj0 + 1;
            var z = new float[cols * rows];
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

        // ── ⭐ CE-5094 (sparse terrain §13) — a terrain with INSETS: parts, each with its own cell (ground.json schemaVersion 2) ─────────────────────────────

        /// <summary>One part of a sparse terrain's ground: an inset, the outer, or the band. <see cref="Over"/> = the part it is drawn over, <see cref="Collar"/> = where the two
        /// meet (minX, minY, maxX, maxY), on both parts' lattices; both null for the band.</summary>
        public sealed class SparsePart
        {
            private readonly TerrainHeightGrid? _grid;
            private readonly Part? _band;

            internal SparsePart(string name, string kind, TerrainHeightGrid grid, string over, (Vector2 Min, Vector2 Max) collar)
            {
                Name = name; Kind = kind; _grid = grid; Over = over; Collar = collar;
                Origin = grid.Origin; Cell = grid.CellSize; Cols = grid.Cols; Rows = grid.Rows;
            }

            internal SparsePart(Part band)
            {
                Name = "band"; Kind = "band"; _band = band;
                Origin = band.Origin; Cell = band.Cell; Cols = band.Cols; Rows = band.Rows;
            }

            public string Name { get; }
            public string Kind { get; }
            public string File => Name + ".heights";
            public Vector2 Origin { get; }
            public float Cell { get; }
            public int Cols { get; }
            public int Rows { get; }
            public string? Over { get; }
            public (Vector2 Min, Vector2 Max)? Collar { get; }

            /// <summary>The part's posts as an HRTH store: the compiled terrain's own grid (inset, outer) or the computed band.</summary>
            public void Write(Stream s) { if (_grid != null) _grid.WriteStore(s); else _band!.Write(s); }
        }

        /// <summary>
        /// The parts of a terrain with insets, in drawing order: each inset (its own posts over its rect), the outer (the outer store's posts; those inside an inset's collar
        /// are drawn under it), the band beyond the outer. ⭐ Frame: the compiled terrain's. <paramref name="bandCell"/> 0 = the outer's cell.
        /// <para>⭐ Fails loudly unless every collar lies on the lattice of BOTH parts that meet there: each inset's origin on its own lattice, the outer's cell a whole
        /// multiple of every inset's cell, the outer's origin on its own lattice, and the band's cell dividing the outer's.</para>
        /// </summary>
        public static System.Collections.Generic.IReadOnlyList<SparsePart> Parts(TerrainWorld world, float bandCell, float extent)
        {
            if (world.Outer is not { } outer) throw new InvalidOperationException($"Terrain '{world.Name}' has insets and no outer ground: the export of parts needs the outer.");
            var og = outer.Grid;
            float c = og.CellSize, b = bandCell > 0f ? bandCell : c;
            Require(Multiple(og.Origin.X, c) && Multiple(og.Origin.Y, c), string.Create(CultureInfo.InvariantCulture, $"the outer's origin ({og.Origin.X}, {og.Origin.Y}) is off its own {c} m lattice"));
            Require(Multiple(c, b), string.Create(CultureInfo.InvariantCulture, $"the band's cell ({b} m) does not divide the outer's ({c} m): the outer's collar would be off one of their lattices"));

            var parts = new System.Collections.Generic.List<SparsePart>();
            foreach (var inset in world.Insets)
            {
                var g = inset.Height; float ic = g.CellSize;
                Require(Multiple(g.Origin.X, ic) && Multiple(g.Origin.Y, ic), string.Create(CultureInfo.InvariantCulture, $"inset '{inset.Name}': origin ({g.Origin.X}, {g.Origin.Y}) is off its own {ic} m lattice"));
                Require(Multiple(c, ic), string.Create(CultureInfo.InvariantCulture, $"inset '{inset.Name}': the outer's cell ({c} m) is not a whole multiple of its cell ({ic} m)"));
                parts.Add(new SparsePart(inset.Name, "inset", g, "outer", CollarOf(g.Origin, g.Max, c)));
            }

            var outerCollar = CollarOf(og.Origin, og.Max, c);
            parts.Add(new SparsePart("outer", "outer", og, "band", outerCollar));
            int ci0 = (int)MathF.Round(outerCollar.Min.X / b), ci1 = (int)MathF.Round(outerCollar.Max.X / b), cj0 = (int)MathF.Round(outerCollar.Min.Y / b), cj1 = (int)MathF.Round(outerCollar.Max.Y / b);
            int ring = (int)MathF.Ceiling(extent / b);
            parts.Add(new SparsePart(BandOn(world, new TerrainWorldMesh.ApronLattice(ci0, ci1, cj0, cj1, ci0 - ring, ci1 + ring, cj0 - ring, cj1 + ring), og.Origin, og.Max, b)));
            return parts;
        }

        /// <summary>The apron's collar rule (the rect + 20 m, out to the lattice of <paramref name="cell"/>) as a rectangle.</summary>
        private static (Vector2 Min, Vector2 Max) CollarOf(Vector2 min, Vector2 max, float cell)
        {
            var lat = TerrainWorldMesh.ApronLatticeOf(min, max, 0f, cell);
            return (new Vector2(lat.Ci0 * cell, lat.Cj0 * cell), new Vector2(lat.Ci1 * cell, lat.Cj1 * cell));
        }

        private static bool Multiple(float value, float cell) => MathF.Abs(value / cell - MathF.Round(value / cell)) < 1e-4f;

        private static void Require(bool ok, string what) { if (!ok) throw new InvalidOperationException("The ground export's lattices do not fit: " + what + "."); }

        /// <summary>The manifest of <see cref="Parts"/>: <c>ground.json</c> schemaVersion 2. Indented, invariant, deterministic.</summary>
        public static string PartsManifest(TerrainWorld world, System.Collections.Generic.IReadOnlyList<SparsePart> parts, string commit)
        {
            var list = new System.Collections.Generic.List<System.Collections.Generic.Dictionary<string, object>>();
            foreach (var p in parts)
            {
                var o = new System.Collections.Generic.Dictionary<string, object>
                {
                    ["name"] = p.Name, ["kind"] = p.Kind, ["file"] = p.File, ["origin"] = new[] { (double)p.Origin.X, (double)p.Origin.Y },
                    ["cell"] = (double)p.Cell, ["cols"] = p.Cols, ["rows"] = p.Rows,
                };
                if (p.Over != null) o["over"] = p.Over;
                if (p.Kind == "band" && BandSeaLevel(world) is { } seaLevel) o["seaLevel"] = seaLevel;
                if (p.Collar is { } k) o["collar"] = new[] { (double)k.Min.X, (double)k.Min.Y, (double)k.Max.X, (double)k.Max.Y };
                list.Add(o);
            }
            var obj = new
            {
                format = "hrot-ground/2", schemaVersion = 2, terrain = world.Name ?? "", commit,
                units = "metres, x east, y north, z up, row 0 = south; the compiled terrain's frame", parts = list,
            };
            return JsonSerializer.Serialize(obj, new JsonSerializerOptions { WriteIndented = true }).Replace("\r\n", "\n") + "\n";
        }

        /// <summary>⭐ CE-5505 — the sea level the band continues, as the manifests name it; null (omitted) for a terrain with no sea.</summary>
        private static double? BandSeaLevel(TerrainWorld world) => float.IsFinite(world.SeaLevel) ? world.SeaLevel : null;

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
                    seaLevel = BandSeaLevel(world),   // ⭐ CE-5505 — beyond a sea edge the band is the sea bed: the IG may lay its water sheet over it (omitted: no sea)
                },
            };
            var options = new JsonSerializerOptions { WriteIndented = true, DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull };
            return JsonSerializer.Serialize(obj, options).Replace("\r\n", "\n") + "\n";
        }
    }
}
