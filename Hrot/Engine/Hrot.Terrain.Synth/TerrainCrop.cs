using Hrot.Terrain.InputSet;

namespace Hrot.Tools.TerrainSynth;

/// <summary>
/// ⭐ A LIGHT test terrain cut from a REAL input set (user, <c>2026-12-22</c>: <i>"stechovice is one the heaviest showcase terrain. for feature tests i
/// suggest using much lighter ones (create those if needed) to speed up all the tests"</i>). A box (the source's input frame) of the source's heights, its
/// water / woods / scrub areas clipped to the box (Sutherland–Hodgman — each area's kind, level, depth and slope kept), its lone trees inside; ⛔ no
/// buildings, walls or roads (a feature test that needs them names a richer terrain). The frame is the source's, so a point keeps its UTM place.
/// 📐 Štěchovice's whole input set: a 4 × 4.3 km box, 4 822 buildings — `nav-sea-to-lake-stechovice` ran 2 192 s; the coast's scenarios 38–124 s.
/// </summary>
public static class TerrainCrop
{
    /// <summary>The importer's still level below the lowest bank (m) — <c>TerrainWater.BelowBank</c> (the CE-11074 rule), restated: this project does not
    /// reference the toolkit.</summary>
    public const double BelowBank = 0.15;

    public static IReadOnlyList<string> Write(string source, string dir, string name, double minX, double minY, double maxX, double maxY, TextWriter log)
    {
        var src = InputSetReader.Open(source);
        var (info, z) = HeightsGrid.ReadAll(source);
        // the grid's own posts inside the box (whole cells)
        int c0 = Math.Max(0, (int)Math.Floor((minX - info.OriginX) / info.CellSize)), c1 = Math.Min(info.Cols - 1, (int)Math.Ceiling((maxX - info.OriginX) / info.CellSize));
        int r0 = Math.Max(0, (int)Math.Floor((minY - info.OriginY) / info.CellSize)), r1 = Math.Min(info.Rows - 1, (int)Math.Ceiling((maxY - info.OriginY) / info.CellSize));
        int cols = c1 - c0 + 1, rows = r1 - r0 + 1;
        double ox = info.OriginX + c0 * info.CellSize, oy = info.OriginY + r0 * info.CellSize;
        double ex = ox + (cols - 1) * info.CellSize, ey = oy + (rows - 1) * info.CellSize;
        Directory.CreateDirectory(dir);
        using (var hw = new HeightsWriter(Path.Combine(dir, "heights"), info with { OriginX = ox, OriginY = oy, Cols = cols, Rows = rows }))
        {
            var row = new float[cols];
            for (int r = r1; r >= r0; r--)   // the first row is the north one
            {
                Array.Copy(z, (long)r * info.Cols + c0, row, 0, cols);
                hw.WriteRow(row);
            }
        }
        List<AreaFeature> Clip(string layout)
        {
            if (!src.Has(layout)) return new List<AreaFeature>();
            var kept = new List<AreaFeature>();
            foreach (var a in src.ReadAreas(layout))
            {
                var ring = ClipToBox(a.Ring, ox, oy, ex, ey);
                if (ring.Count >= 4) kept.Add(a with { Ring = ring });
            }
            return kept;
        }
        // ⭐ each water body's LEVEL is taken from its ORIGINAL outline (the importer's rule: the lowest bank − 0.15 m), written as authored — ⛔ never left to
        //   the importer on the clipped ring: the box's edge adds rim points at other heights. 📐 vltava-reach cut without it: the reservoir 0.57 m higher than
        //   in the full import, and no boat path from the river's reach to it
        float Ground(double x, double y)
        {
            double fx = Math.Clamp((x - info.OriginX) / info.CellSize, 0, info.Cols - 1.001), fy = Math.Clamp((y - info.OriginY) / info.CellSize, 0, info.Rows - 1.001);
            int ix = (int)fx, iy = (int)fy; double tx = fx - ix, ty = fy - iy;
            float At(int cx, int cy) => z[(long)cy * info.Cols + cx];
            return (float)((At(ix, iy) * (1 - tx) + At(ix + 1, iy) * tx) * (1 - ty) + (At(ix, iy + 1) * (1 - tx) + At(ix + 1, iy + 1) * tx) * ty);
        }
        var water = new List<AreaFeature>();
        if (src.Has(InputSetLayout.Water))
            foreach (var a in src.ReadAreas(InputSetLayout.Water))
            {
                var ring = ClipToBox(a.Ring, ox, oy, ex, ey);
                if (ring.Count < 4) continue;
                double level = a.Level ?? (a.Kind == "sea" ? 0.0 : a.Ring.Min(p => Ground(p.X, p.Y)) - BelowBank);
                water.Add(a with { Ring = ring, Level = Math.Round(level, 3) });
            }
        GeoJsonWriter.WriteAreas(Path.Combine(dir, InputSetLayout.Water), water);
        GeoJsonWriter.WriteAreas(Path.Combine(dir, InputSetLayout.Woods), Clip(InputSetLayout.Woods));
        GeoJsonWriter.WriteAreas(Path.Combine(dir, InputSetLayout.Scrub), Clip(InputSetLayout.Scrub));
        TreesCsv.Write(Path.Combine(dir, InputSetLayout.Trees), src.ReadTrees().Where(t => t.X >= ox && t.X <= ex && t.Y >= oy && t.Y <= ey).ToList());
        GeoJsonWriter.WriteBuildings(Path.Combine(dir, InputSetLayout.Buildings), new List<Building>());
        GeoJsonWriter.WriteUnassigned(Path.Combine(dir, InputSetLayout.Unassigned), new List<Opening>());
        GeoJsonWriter.WriteWalls(Path.Combine(dir, InputSetLayout.Walls), new List<WallFeature>(), "none");
        var m = src.Manifest;
        Manifest.Write(dir, new ManifestHead(name, info.Frame, ox, oy, ex, ey), "generator", w =>
        {
            w.WriteString("name", "terrain-crop");
            w.WriteString("source", m.Name);
            w.WriteString("design", "docs/designs/naval/DESIGN_Water_And_Boats.md §9g.1 (a light real terrain for feature tests)");
        });
        log.WriteLine($"{name}: {cols} x {rows} posts ({ex - ox:0} x {ey - oy:0} m) cut from {m.Name}; {water.Count} water areas");
        return InputSetChecks.Check(dir);
    }

    /// <summary>A closed ring clipped to an axis-aligned box (Sutherland–Hodgman), closed again; fewer than 4 points ⇒ nothing left.</summary>
    internal static List<(double X, double Y)> ClipToBox(IReadOnlyList<(double X, double Y)> ring, double x0, double y0, double x1, double y1)
    {
        var poly = ring.Take(ring.Count > 1 && ring[0] == ring[^1] ? ring.Count - 1 : ring.Count).ToList();
        poly = Edge(poly, p => p.X >= x0, (a, b) => At(a, b, (x0 - a.X) / (b.X - a.X)));
        poly = Edge(poly, p => p.X <= x1, (a, b) => At(a, b, (x1 - a.X) / (b.X - a.X)));
        poly = Edge(poly, p => p.Y >= y0, (a, b) => At(a, b, (y0 - a.Y) / (b.Y - a.Y)));
        poly = Edge(poly, p => p.Y <= y1, (a, b) => At(a, b, (y1 - a.Y) / (b.Y - a.Y)));
        if (poly.Count < 3) return new List<(double, double)>();
        poly.Add(poly[0]);
        return poly;

        static (double X, double Y) At((double X, double Y) a, (double X, double Y) b, double t) => (Math.Round(a.X + (b.X - a.X) * t, 3), Math.Round(a.Y + (b.Y - a.Y) * t, 3));
        static List<(double X, double Y)> Edge(List<(double X, double Y)> pts, Func<(double X, double Y), bool> inside, Func<(double X, double Y), (double X, double Y), (double X, double Y)> cut)
        {
            var o = new List<(double X, double Y)>(pts.Count + 4);
            for (int i = 0; i < pts.Count; i++)
            {
                var cur = pts[i]; var prev = pts[(i + pts.Count - 1) % pts.Count];
                bool ci = inside(cur), pi = inside(prev);
                if (ci) { if (!pi) o.Add(cut(prev, cur)); o.Add(cur); }
                else if (pi) o.Add(cut(prev, cur));
            }
            return o;
        }
    }
}
