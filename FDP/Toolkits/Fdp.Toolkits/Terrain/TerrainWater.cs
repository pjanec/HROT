using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐⭐ <c>CE-4695</c> (backend, cross-lane — user "fix yourself") — THE ONE "is this point under authored water?" answer: the terrain's
    /// <see cref="TerrainSurfaceType.Water"/> polygons (and, ⭐ CE-5098, the outer sea) — the polygons filed in 32 m bins (a point's bin holds every polygon that can contain it). Read by the ground mesh (a cell
    /// under water is cut — it held its own copy of these bins until now), the bridge plan (<see cref="BridgeLaying"/>), and a walker's step (a man never wades
    /// into a river from dry ground — <c>CarKinematicsSystem.FinishMove</c>). Built once per surface LIST (a derived world shares its parent's surfaces, so it
    /// shares the index too); a query allocates nothing.
    /// </summary>
    [Fdp.Core.WorldDerived("a pure function of the terrain's water polygons, rebuilt on demand (TerrainWater.Of); holds no entity and no run state")]
    public sealed partial class TerrainWater
    {
        private const float Bin = 32f;
        private static readonly ConditionalWeakTable<IReadOnlyList<TerrainSurface>, TerrainWater> Cache = new();

        // ⭐ CE-5098 — a sparse terrain with a sea round its insets: keyed on its outer ground AND its surface list
        private static readonly ConditionalWeakTable<OuterGround, ConditionalWeakTable<IReadOnlyList<TerrainSurface>, TerrainWater>> SeaCache = new();

        private readonly OuterSea? _sea;
        private readonly Vector2 _min;
        private readonly int _nx, _ny;
        private readonly int[]?[] _bins;
        private readonly TerrainSurface[] _water;

        /// <summary>The index of <paramref name="world"/>'s water (built on first ask, then shared by every world with the same surface list — and, ⭐ CE-5098, the
        /// same outer ground when that carries a sea).</summary>
        public static TerrainWater Of(TerrainWorld world)
        {
            var outer = world.Outer;
            if (outer == null || !float.IsFinite(outer.SeaLevel)) return Cache.GetValue(world.Surfaces, static s => new TerrainWater(s, null));
            var bySurfaces = SeaCache.GetValue(outer, static _ => new ConditionalWeakTable<IReadOnlyList<TerrainSurface>, TerrainWater>());
            return bySurfaces.TryGetValue(world.Surfaces, out var water) ? water : Build(bySurfaces, world, outer);
        }

        private static TerrainWater Build(ConditionalWeakTable<IReadOnlyList<TerrainSurface>, TerrainWater> bySurfaces, TerrainWorld world, OuterGround outer)
        {
            var insets = world.Insets;
            return bySurfaces.GetValue(world.Surfaces, s => new TerrainWater(s, new OuterSea(outer, insets)));
        }

        /// <summary>⭐ CE-11074 (gateway DD-036 P-3, R-157) — how far below the lowest bank a water surface lies (m).</summary>
        public const float BelowBank = 0.15f;

        /// <summary>
        /// ⭐⭐ <c>CE-11074</c> — THE water level: a water polygon's surface is flat at the LOWEST ground height round its edge, a little (<see cref="BelowBank"/>) below the bank; the ground is cut out under it,
        /// water never lowers it. The drawn mesh (<see cref="TerrainWorldMesh.AppendWater"/>) and the parts the gateway sends to a client both call this, so a client's water agrees with HROT's by construction.
        /// </summary>
        public static float LevelOf(TerrainWorld world, TerrainSurface surface)
            => float.IsFinite(surface.WaterLevel) ? surface.WaterLevel : LevelOf(world, surface.Polygon);   // ⭐ CE-13092 — the level the import stored (taken before it carved the bed)

        /// <summary>The level of a water polygon (terrain-local ring); NaN for fewer than three points.</summary>
        public static float LevelOf(TerrainWorld world, Vector2[] polygon)
        {
            if (polygon.Length < 3) return float.NaN;
            float level = float.MaxValue;
            foreach (var p in polygon) level = MathF.Min(level, world.GroundHeightAt(p.X, p.Y));
            return level - BelowBank;
        }

        private TerrainWater(IReadOnlyList<TerrainSurface> surfaces, OuterSea? sea)
        {
            _sea = sea is { Any: true } ? sea : null;
            var water = new List<TerrainSurface>();
            for (int i = 0; i < surfaces.Count; i++) if (surfaces[i].Type == TerrainSurfaceType.Water) water.Add(surfaces[i]);
            _water = water.ToArray();
            if (_water.Length == 0) { _bins = Array.Empty<int[]?>(); return; }
            var lo = _water[0].Min; var hi = _water[0].Max;
            foreach (var s in _water) { lo = Vector2.Min(lo, s.Min); hi = Vector2.Max(hi, s.Max); }
            _min = lo;
            _nx = Math.Max(1, (int)MathF.Ceiling((hi.X - lo.X) / Bin) + 1);
            _ny = Math.Max(1, (int)MathF.Ceiling((hi.Y - lo.Y) / Bin) + 1);
            var bins = new List<int>?[_nx * _ny];
            for (int i = 0; i < _water.Length; i++)
            {
                int x0 = Col(_water[i].Min.X), x1 = Col(_water[i].Max.X), y0 = Row(_water[i].Min.Y), y1 = Row(_water[i].Max.Y);
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                        (bins[y * _nx + x] ??= new List<int>()).Add(i);
            }
            _bins = new int[]?[bins.Length];
            for (int i = 0; i < bins.Length; i++) _bins[i] = bins[i]?.ToArray();
        }

        /// <summary>Whether the terrain has any water at all (a dry terrain answers every query at once).</summary>
        public bool Any => _water.Length > 0 || _sea != null;

        /// <summary>Whether <paramref name="p"/> lies under authored water.</summary>
        public bool Contains(Vector2 p) => At(p) != null;

        /// <summary>
        /// ⭐ <c>CE-5096</c> (sparse terrain B5 ②, §16) — does any water polygon OVERLAP the rectangle [<paramref name="min"/>, <paramref name="max"/>] (a corner inside a polygon,
        /// a polygon vertex inside the rectangle, or an edge crossing it)? The coarse outer soup cuts such a cell: a cell cut only when its CENTRE is wet lets a 15 m brook
        /// leak through 20 m posts. No allocation.
        /// </summary>
        public bool Overlaps(Vector2 min, Vector2 max) => PolygonsOverlap(min, max) || (_sea != null && _sea.Overlaps(min, max));

        private bool PolygonsOverlap(Vector2 min, Vector2 max)
        {
            if (_water.Length == 0) return false;
            int x0 = Col(min.X), x1 = Col(max.X), y0 = Row(min.Y), y1 = Row(max.Y);
            for (int by = y0; by <= y1; by++)
                for (int bx = x0; bx <= x1; bx++)
                {
                    var bin = _bins[by * _nx + bx];
                    if (bin == null) continue;
                    foreach (int i in bin)
                    {
                        var s = _water[i];
                        if (s.Max.X < min.X || s.Min.X > max.X || s.Max.Y < min.Y || s.Min.Y > max.Y) continue;
                        if (RectOverlapsPolygon(min, max, s.Polygon)) return true;
                    }
                }
            return false;
        }

        /// <summary>
        /// ⭐ <c>CE-5098</c> — is the whole rectangle inside ONE water polygon (no edge of it through the rectangle)? Such a ground cell has nothing dry to keep,
        /// so the soup drops it without clipping it (📐 <c>sparse-sea-mini</c>: ~26 ms of clipping per 32 m tile of sea). No allocation.
        /// </summary>
        public bool Drowns(Vector2 min, Vector2 max)
        {
            if (_water.Length == 0) return false;
            var bin = _bins[Row(min.Y) * _nx + Col(min.X)];
            if (bin == null) return false;
            foreach (int i in bin)
            {
                var s = _water[i];
                if (min.X <= s.Min.X || min.Y <= s.Min.Y || max.X >= s.Max.X || max.Y >= s.Max.Y || s.Polygon.Length < 3) continue;
                if (!PolygonMath.Contains(s.Polygon, min) || !PolygonMath.Contains(s.Polygon, max)
                    || !PolygonMath.Contains(s.Polygon, new Vector2(min.X, max.Y)) || !PolygonMath.Contains(s.Polygon, new Vector2(max.X, min.Y))) continue;
                bool crossed = false;
                for (int k = 0; k < s.Polygon.Length && !crossed; k++) crossed = SegmentCrossesRect(s.Polygon[k], s.Polygon[(k + 1) % s.Polygon.Length], min, max);
                if (!crossed) return true;
            }
            return false;
        }

        /// <summary>⭐ <c>CE-5098</c> — does the outer sea reach into the rectangle, and at what level? (The fine soup cuts its ground below that level: the sea has
        /// no polygon.)</summary>
        public bool SeaOverlaps(Vector2 min, Vector2 max, out float level)
        {
            level = _sea?.Level ?? float.NaN;
            return _sea != null && _sea.Overlaps(min, max);
        }

        private static bool RectOverlapsPolygon(Vector2 min, Vector2 max, Vector2[] poly)
        {
            if (poly.Length < 3) return false;
            if (PolygonMath.Contains(poly, (min + max) * 0.5f) || PolygonMath.Contains(poly, min) || PolygonMath.Contains(poly, max)
                || PolygonMath.Contains(poly, new Vector2(min.X, max.Y)) || PolygonMath.Contains(poly, new Vector2(max.X, min.Y))) return true;
            for (int i = 0; i < poly.Length; i++)
            {
                var a = poly[i]; var b = poly[(i + 1) % poly.Length];
                if (a.X >= min.X && a.X <= max.X && a.Y >= min.Y && a.Y <= max.Y) return true;
                if (SegmentCrossesRect(a, b, min, max)) return true;
            }
            return false;
        }

        // Liang-Barsky clip: does the segment a-b pass through the rectangle?
        private static bool SegmentCrossesRect(Vector2 a, Vector2 b, Vector2 min, Vector2 max)
        {
            float t0 = 0f, t1 = 1f, dx = b.X - a.X, dy = b.Y - a.Y;
            bool Clip(float p, float q, ref float lo, ref float hi)
            {
                if (MathF.Abs(p) < 1e-12f) return q >= 0f;
                float r = q / p;
                if (p < 0f) { if (r > hi) return false; if (r > lo) lo = r; }
                else { if (r < lo) return false; if (r < hi) hi = r; }
                return true;
            }
            return Clip(-dx, a.X - min.X, ref t0, ref t1) && Clip(dx, max.X - a.X, ref t0, ref t1)
                && Clip(-dy, a.Y - min.Y, ref t0, ref t1) && Clip(dy, max.Y - a.Y, ref t0, ref t1);
        }

        /// <summary>⭐ <c>CE-13092</c> — the water body <paramref name="p"/> lies in (the first that contains it), or null on dry land. Allocation-free.</summary>
        public TerrainSurface? At(Vector2 p) => PolygonAt(p) ?? (_sea != null && _sea.Contains(p) ? _sea.Body : null);

        /// <summary>Is <paramref name="p"/> inside a water POLYGON (the outer sea not counted)?</summary>
        public bool InPolygon(Vector2 p) => PolygonAt(p) != null;

        private TerrainSurface? PolygonAt(Vector2 p)
        {
            if (_water.Length == 0) return null;
            if (p.X < _min.X || p.Y < _min.Y) return null;
            int cx = (int)MathF.Floor((p.X - _min.X) / Bin), cy = (int)MathF.Floor((p.Y - _min.Y) / Bin);
            if (cx >= _nx || cy >= _ny) return null;
            var bin = _bins[cy * _nx + cx];
            if (bin == null) return null;
            for (int k = 0; k < bin.Length; k++)
            {
                var s = _water[bin[k]];
                if (p.X < s.Min.X || p.Y < s.Min.Y || p.X > s.Max.X || p.Y > s.Max.Y) continue;
                if (PolygonMath.Contains(s.Polygon, p)) return s;
            }
            return null;
        }

        /// <summary>⭐⭐ <c>CE-13092</c> (NV-6) — the still water level at <paramref name="p"/> (m, absolute); NaN on dry land.</summary>
        public float LevelAt(TerrainWorld world, Vector2 p) => At(p) is { } s ? LevelOf(world, s) : float.NaN;

        /// <summary>⭐⭐ <c>CE-13092</c> — the bed under <paramref name="p"/>: the GROUND there, which the import carved (§3a: the bed has no other
        /// representation, so every reader sees one bed).</summary>
        public static float BedAt(TerrainWorld world, Vector2 p) => world.GroundHeightAt(p.X, p.Y);

        /// <summary>⭐⭐ <c>CE-13092</c> (NV-6) — the water's depth at <paramref name="p"/>: the level − the bed, never below 0; 0 on dry land.</summary>
        public float DepthAt(TerrainWorld world, Vector2 p)
        {
            if (At(p) is not { } s) return 0f;
            return MathF.Max(0f, LevelOf(world, s) - BedAt(world, p));
        }

        private int Col(float x) => Math.Clamp((int)MathF.Floor((x - _min.X) / Bin), 0, _nx - 1);
        private int Row(float y) => Math.Clamp((int)MathF.Floor((y - _min.Y) / Bin), 0, _ny - 1);
    }
}
