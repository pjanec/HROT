using System;
using System.Collections.Generic;
using System.Numerics;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>What a <see cref="GroundPatch"/> does to the ground.</summary>
    public enum GroundPatchMode : byte
    {
        /// <summary>⭐ G-2 / G-3 — a house's PAD: the ground under the footprint is CUT down to <see cref="GroundPatch.Z"/> (never filled), a skirt
        /// blends it up to the natural ground; the cut is capped at <see cref="GroundPatch.MaxCut"/>.</summary>
        Pad = 0,
    }

    /// <summary>
    /// ⭐ <c>CE-4403</c> (P-1; 📄 docs/DESIGN_Ground_Patches_And_Road_Blockage.md §3.1, §4 G-1…G-4, §9.2 V-16) — one change to the ground, in the terrain's
    /// local metres: a polygon, the level it sets, the skirt that blends it into the natural ground and the deepest cut it may make. Immutable data; the
    /// rule that applies it is <see cref="GroundPatches"/> — ONE function for import, load and runtime (G-1).
    /// </summary>
    public readonly record struct GroundPatch(GroundPatchMode Mode, Vector2[] Polygon, float Z, float Skirt, float MaxCut)
    {
        /// <summary>The plan box the patch can change: the polygon's box grown by the skirt.</summary>
        public (Vector2 Min, Vector2 Max) Bounds
        {
            get
            {
                var min = new Vector2(float.MaxValue); var max = new Vector2(float.MinValue);
                foreach (var p in Polygon) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
                var s = new Vector2(Skirt);
                return (min - s, max + s);
            }
        }
    }

    /// <summary>
    /// ⭐⭐ <c>CE-4403</c> (P-1; 📄 docs/DESIGN_Ground_Patches_And_Road_Blockage.md §4 G-1…G-4, §9.2 V-16, R-4228) — THE ground-patch rule. A patch only
    /// LOWERS the ground (a pad cuts, never fills — G-3), so several patches combine by the minimum: commutative, the same result in any order, on every
    /// node. Two entry points over ONE per-post rule (<see cref="Target"/>): <see cref="ApplyTo"/> rewrites a row-major height array in place (the importer,
    /// before the store is written — thousands of houses, no tile copies) and <see cref="Apply"/> returns a new grid sharing every untouched tile
    /// (<see cref="TerrainHeightGrid.Patched"/> — a scenario pad, a crater).
    /// </summary>
    public static class GroundPatches
    {
        /// <summary>G-3 — the pad's skirt at least this wide (m).</summary>
        public const float MinSkirt = 4f;

        /// <summary>G-3 — the deepest a pad cuts into a slope (m): a steeper site stays partly cut into it.</summary>
        public const float DefaultMaxCut = 3f;

        /// <summary>
        /// ⭐ <c>CE-11111</c> (G-39) — the DUG SOIL at a point of <paramref name="world"/>, 0 (untouched ground) … 255 (bare dug soil): a ditch's or foxhole's footprint and spoil, a lowered area's cut, a crater's bowl and rim
        /// (<see cref="GroundSoil"/> says how). THE rule HROT's 3-D map colours the ground by and the gateway sends with its height patches (DD-036 P-9).
        /// </summary>
        public static byte SoilOf(TerrainWorld world, float x, float y) => GroundSoil.Of(world)?.At(x, y) ?? 0;

        /// <summary>⭐ V-16 — a skirt is at least this many times the cut it blends out: the smoothstep's steepest slope is 1.5 × depth ÷ width, so 1.5 keeps
        /// it at ≤ 45° (infantry walk 60°). ⛔ A 4 m skirt under a 3 m cut was 48° — and 72° under a 6 m corridor.</summary>
        public const float SkirtPerMetreOfCut = 1.5f;

        /// <summary>
        /// ⭐ G-2 / G-3 — the PAD of a house standing at <paramref name="baseZ"/> on <paramref name="footprint"/>: its level is the house's own base (the lowest
        /// ground under it — TH-C, so no house, door or saved scenario moves), its skirt wide enough to stay walkable for the deepest cut under the footprint
        /// (<paramref name="ground"/>, capped by <see cref="DefaultMaxCut"/>).
        /// </summary>
        public static GroundPatch PadOf(IReadOnlyList<Vector2> footprint, float baseZ, Func<float, float, float> ground)
        {
            var poly = new Vector2[footprint.Count];
            float highest = baseZ;
            for (int i = 0; i < poly.Length; i++) { poly[i] = footprint[i]; highest = MathF.Max(highest, ground(poly[i].X, poly[i].Y)); }
            float cut = MathF.Min(highest - baseZ, DefaultMaxCut);
            return new GroundPatch(GroundPatchMode.Pad, poly, baseZ, MathF.Max(MinSkirt, SkirtPerMetreOfCut * cut), DefaultMaxCut);
        }

        /// <summary>
        /// The height <paramref name="patch"/> asks for at (<paramref name="x"/>, <paramref name="y"/>) where the ground is <paramref name="z"/> — never above
        /// <paramref name="z"/>. Inside the polygon: the pad level, but no deeper than <see cref="GroundPatch.MaxCut"/>; in the skirt: a smoothstep from it to the
        /// natural ground; beyond: <paramref name="z"/>. Pure, allocation-free: + − × ÷ and √ only (V-10 — the same answer on every machine).
        /// </summary>
        public static float Target(in GroundPatch patch, float x, float y, float z)
        {
            if (z <= patch.Z) return z;   // never fill
            float d = BreachRule.DistanceToFootprint(patch.Polygon, new Vector2(x, y));
            if (d >= patch.Skirt) return z;
            float floor = MathF.Max(patch.Z, z - patch.MaxCut);
            if (d <= 0f) return floor;
            float t = d / patch.Skirt;
            float s = t * t * (3f - 2f * t);   // smoothstep: 0 at the footprint, 1 at the skirt's edge
            return MathF.Min(z, floor + (z - floor) * s);
        }

        /// <summary>
        /// Applies <paramref name="patches"/> IN PLACE to the row-major heights <paramref name="z"/> (<paramref name="cols"/> × <paramref name="rows"/>, row 0 =
        /// south, post (c, r) at <paramref name="origin"/> + (c, r) × <paramref name="cell"/>). Each patch visits only the posts of its box. Returns the posts
        /// lowered.
        /// </summary>
        public static long ApplyTo(float[] z, int cols, int rows, Vector2 origin, float cell, IReadOnlyList<GroundPatch> patches)
            => ApplyTo(z, cols, rows, origin, cell, patches, null);

        /// <inheritdoc cref="ApplyTo(float[], int, int, Vector2, float, IReadOnlyList{GroundPatch})"/>
        /// <param name="locked">⭐ G-24 — posts no patch may change (a road corridor's), or null.</param>
        public static long ApplyTo(float[] z, int cols, int rows, Vector2 origin, float cell, IReadOnlyList<GroundPatch> patches, bool[]? locked)
        {
            // ⭐ every patch is measured against the NATURAL ground, never against one already applied: min over the patches is then order-free
            //   (📌 measured: applied one after another, a skirt blended toward the ground the other pad had already cut — 0.11 m apart by order)
            var natural = patches.Count > 1 ? (float[])z.Clone() : z;   // 4 B a post (a dictionary of the touched posts cost ~6×)
            long changed = 0;
            for (int k = 0; k < patches.Count; k++)
            {
                var p = patches[k];
                var (c0, r0, c1, r1) = Posts(p, cols, rows, origin, cell);
                for (int r = r0; r <= r1; r++)
                {
                    float y = origin.Y + r * cell;
                    for (int c = c0; c <= c1; c++)
                    {
                        long i = (long)r * cols + c;
                        if (locked != null && locked[i]) continue;   // ⭐ G-24 — a road corridor is never altered by a later patch
                        float n = natural[i];
                        float t = Target(in p, origin.X + c * cell, y, n);
                        if (t < z[i]) { if (z[i] == n) changed++; z[i] = t; }
                    }
                }
            }
            return changed;
        }

        /// <summary>A NEW grid with <paramref name="patches"/> applied; <paramref name="grid"/> is unchanged and shares every tile no patch touches (G-6).</summary>
        public static TerrainHeightGrid Apply(TerrainHeightGrid grid, IReadOnlyList<GroundPatch> patches)
        {
            var g = grid;
            var origin = grid.Origin; float cell = grid.CellSize;
            for (int k = 0; k < patches.Count; k++)
            {
                var p = patches[k];
                var (c0, r0, c1, r1) = Posts(p, g.Cols, g.Rows, g.Origin, g.CellSize);
                if (c0 > c1 || r0 > r1) continue;
                // against the NATURAL ground (the grid passed in), the minimum with what earlier patches made — order-free, as ApplyTo
                g = g.Patched(c0, r0, c1, r1, (c, r, z) => MathF.Min(z, Target(in p, origin.X + c * cell, origin.Y + r * cell, grid[c, r])));
            }
            return g;
        }

        private static (int C0, int R0, int C1, int R1) Posts(in GroundPatch p, int cols, int rows, Vector2 origin, float cell)
        {
            var (min, max) = p.Bounds;
            int c0 = Math.Max(0, (int)MathF.Floor((min.X - origin.X) / cell)), r0 = Math.Max(0, (int)MathF.Floor((min.Y - origin.Y) / cell));
            int c1 = Math.Min(cols - 1, (int)MathF.Ceiling((max.X - origin.X) / cell)), r1 = Math.Min(rows - 1, (int)MathF.Ceiling((max.Y - origin.Y) / cell));
            return (c0, r0, c1, r1);
        }
    }
}

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐ <c>CE-4403</c> (P-1 part 2; 📄 docs/DESIGN_Ground_Patches_And_Road_Blockage.md §4b G-21…G-25, D-3, R-4231, R-4234) — one road EDGE's corridor:
    /// its reference line (terrain-local), the half-width it levels (all its lanes + a 1 m shoulder) and its two end heights (the junctions' — V-22).
    /// </summary>
    public readonly record struct RoadCorridor(Vector2[] Line, float HalfWidth, float StartZ, float EndZ);

    /// <summary>What <see cref="RoadCorridors.Level"/> did (the importer's report).</summary>
    public sealed class CorridorReport
    {
        public int Corridors, Junctions;
        public long PostsLevelled, PostsKeptNatural, PostsUnderHouses;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-4403</c> (P-1 part 2; 📄 §4b G-21…G-25, §9.2 V-16, V-22, §9.4 D-3; R-4231, R-4234) — roads LEVEL the ground under them at import: per edge
    /// the ground along its line SMOOTHED over <see cref="SmoothMetres"/> (the DEM's ripple out, the grade kept), pinned to its junctions at both ends (V-22),
    /// LEVEL ACROSS its half-width; a <see cref="Skirt"/> blends it into the natural ground (a cut uphill, a fill downhill); a cut or fill deeper than
    /// <see cref="MaxDepth"/> keeps the natural ground (G-23 — and the guard against filling the valley under a bridge the net does not mark, V-15); a junction
    /// outline is a plane at its height, tilted with the ground (G-21b, <see cref="JunctionPlate"/>). Where corridors overlap the NEAREST road wins (a junction over every corridor). ⭐ D-3 — a post inside a house footprint
    /// is never levelled (the road keeps its natural cross-slope there; counted, never an error). Returns the LOCK mask (G-24): the posts a road levelled,
    /// which no later patch (a pad's skirt) may change. In place, + − × ÷ √ only.
    /// </summary>
    public static class RoadCorridors
    {
        /// <summary>G-21 — the profile's smoothing window (m).</summary>
        public const float SmoothMetres = 30f;
        /// <summary>G-21 — the corridor's skirt (m); widened to keep the bank ≤ 45° (V-16).</summary>
        public const float Skirt = 3f;
        /// <summary>G-23 — the deepest cut / highest fill a corridor makes (m).</summary>
        public const float MaxDepth = 6f;
        /// <summary>G-21 — the shoulder beyond the lanes (m).</summary>
        public const float Shoulder = 1f;

        /// <summary>⭐ <c>CE-5066</c> — the progress steps each corridor's rows report in (a corridor is <c>RowSteps</c> of the count, so one long road moves it per row).</summary>
        public const long RowSteps = 1000;

        /// <summary>⭐ <c>CE-5523</c> (G-21b, R-5086) — the steepest a junction's plate tilts (degrees).</summary>
        public const float MaxJunctionTiltDeg = 8f;

        /// <summary>⭐ <c>CE-5523</c> (G-21b) — a junction's outline levelled to a TILTED PLANE: height <see cref="Z"/> at <see cref="At"/>, rising <see cref="Grad"/> per metre.</summary>
        public readonly record struct JunctionPlate(Vector2[] Polygon, Vector2 At, float Z, Vector2 Grad)
        {
            public float HeightAt(Vector2 p) => Z + Vector2.Dot(Grad, p - At);
        }

        /// <summary>
        /// ⭐ <c>CE-5523</c> (G-21b) — the least-squares gradient of the plane through (<paramref name="at"/>, <paramref name="z"/>) over the ground
        /// <paramref name="samples"/> (x, y, height), capped at <see cref="MaxJunctionTiltDeg"/>; fewer than 3 samples, or all on one line ⇒ level.
        /// </summary>
        public static Vector2 FitTilt(IReadOnlyList<Vector3> samples, Vector2 at, float z)
        {
            if (samples.Count < 3) return Vector2.Zero;
            double xx = 0, xy = 0, yy = 0, xz = 0, yz = 0;
            for (int i = 0; i < samples.Count; i++)
            {
                double dx = samples[i].X - at.X, dy = samples[i].Y - at.Y, dz = samples[i].Z - z;
                xx += dx * dx; xy += dx * dy; yy += dy * dy; xz += dx * dz; yz += dy * dz;
            }
            double det = xx * yy - xy * xy;
            if (det <= 1e-9 * xx * yy) return Vector2.Zero;
            var g = new Vector2((float)((xz * yy - yz * xy) / det), (float)((yz * xx - xz * xy) / det));
            float max = MathF.Tan(MaxJunctionTiltDeg * MathF.PI / 180f), len = g.Length();
            return len > max ? g * (max / len) : g;
        }

        public static bool[] Level(float[] z, int cols, int rows, Vector2 origin, float cell, IReadOnlyList<RoadCorridor> corridors,
                                   IReadOnlyList<JunctionPlate> junctions, IReadOnlyList<Vector2[]> houses, CorridorReport report)
        {
            var natural = (float[])z.Clone();
            float Ground(float x, float y)
            {
                int c = Math.Clamp((int)MathF.Round((x - origin.X) / cell), 0, cols - 1), r = Math.Clamp((int)MathF.Round((y - origin.Y) / cell), 0, rows - 1);
                return natural[(long)r * cols + c];
            }
            var best = new float[z.Length];             // the distance to the road that decided the post (+∞ none, −1 a junction)
            Array.Fill(best, float.PositiveInfinity);
            var locked = new bool[z.Length];
            var underHouse = HouseMask(cols, rows, origin, cell, houses);

            foreach (var plate in junctions)
            {
                var poly = plate.Polygon;
                if (poly.Length < 3) continue;
                report.Junctions++;
                var (c0, r0, c1, r1) = Box(poly, 0f, cols, rows, origin, cell);
                for (int r = r0; r <= r1; r++)
                    for (int c = c0; c <= c1; c++)
                    {
                        long i = (long)r * cols + c;
                        var p = new Vector2(origin.X + c * cell, origin.Y + r * cell);
                        if (!PolygonMath.Contains(poly, p)) continue;
                        if (underHouse[i]) { report.PostsUnderHouses++; continue; }
                        float jz = plate.HeightAt(p);
                        if (MathF.Abs(jz - natural[i]) > MaxDepth) { report.PostsKeptNatural++; continue; }
                        z[i] = jz; best[i] = -1f; locked[i] = true;
                    }
            }

            for (int ci = 0; ci < corridors.Count; ci++)
            {
                var road = corridors[ci];
                // ⭐ CE-11040 — 28 s on Stechovice (2 526 corridors, 4 cores): a load that imports on first use sees it move (throttled, 0 B; free with no load)
                Fdp.Core.LoadProgress.ReportDetail("import corridors", (long)ci * RowSteps, (long)corridors.Count * RowSteps);
                if (road.Line.Length < 2) continue;
                report.Corridors++;
                var (sAt, prof) = Profile(road, Ground);
                float depth = 0f;
                for (int k = 0; k < sAt.Length; k++) depth = MathF.Max(depth, MathF.Abs(prof[k] - Ground(PointAt(road.Line, sAt[k]).X, PointAt(road.Line, sAt[k]).Y)));
                float skirt = MathF.Max(Skirt, GroundPatches.SkirtPerMetreOfCut * MathF.Min(depth, MaxDepth));
                var (c0, r0, c1, r1) = Box(road.Line, road.HalfWidth + skirt, cols, rows, origin, cell);
                long span = r1 - r0 + 1;
                for (int r = r0; r <= r1; r++)
                {
                    // ⭐⭐ CE-5066 — and WITHIN a corridor, per row: one long road's box is millions of posts (📐 front-line: 78 corridors, 24.8 s, a single one past the
                    //   master's 5 s heartbeat timeout ⇒ the node ejected mid-import). A changing count is what keeps the node beating (CE-2417: beats only while it moves)
                    Fdp.Core.LoadProgress.ReportDetail("import corridors", (long)ci * RowSteps + (r - r0) * RowSteps / span, (long)corridors.Count * RowSteps);
                    for (int c = c0; c <= c1; c++)
                    {
                        long i = (long)r * cols + c;
                        var p = new Vector2(origin.X + c * cell, origin.Y + r * cell);
                        float d = Nearest(road.Line, p, out float s);
                        if (d >= road.HalfWidth + skirt || d >= best[i]) continue;
                        float level = Interp(sAt, prof, s);
                        float n = natural[i];
                        if (underHouse[i]) { if (d <= road.HalfWidth) report.PostsUnderHouses++; continue; }
                        if (MathF.Abs(level - n) > MaxDepth) { if (d <= road.HalfWidth) report.PostsKeptNatural++; continue; }
                        if (d <= road.HalfWidth)
                        {
                            z[i] = level; locked[i] = true;
                        }
                        else
                        {
                            float t = (d - road.HalfWidth) / skirt, sm = t * t * (3f - 2f * t);
                            z[i] = level + (n - level) * sm; locked[i] = false;
                        }
                        best[i] = d;
                    }
                }
            }
            for (long i = 0; i < z.Length; i++) if (locked[i]) report.PostsLevelled++;
            return locked;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4592</c> (P-5, G-24 / G-29; 📄 §4b G-24, §9.12) — a scenario's ground change RE-LEVELS the road corridors it touched, with the import's profile
        /// (<see cref="Profile"/>: smoothed along, level across, pinned at both ends to the ground there now — so two edges meeting at a junction agree) on the CHANGED
        /// ground; the <see cref="Skirt"/> blends back to it; a post inside an island (a house + its margin) or deeper than <see cref="MaxDepth"/> is kept. A ditch
        /// strip under the corridor is therefore filled back: the ditch stops at the road (G-29). Null / none ⇒ <paramref name="grid"/> itself. + − × ÷ √ only.
        /// </summary>
        public static TerrainHeightGrid? Relevel(TerrainHeightGrid? grid, IReadOnlyList<RoadCorridor> corridors, IReadOnlyList<Vector2[]>? islands)
        {
            if (grid == null || corridors.Count == 0) return grid;
            var g = grid;
            foreach (var c in corridors)
            {
                if (c.Line.Length < 2) continue;
                var cur = g;
                var road = c with { StartZ = cur.Sample(c.Line[0].X, c.Line[0].Y), EndZ = cur.Sample(c.Line[^1].X, c.Line[^1].Y) };
                var (sAt, prof) = Profile(road, cur.Sample);
                var origin = cur.Origin; float cell = cur.CellSize;
                var (c0, r0, c1, r1) = Box(road.Line, road.HalfWidth + Skirt, cur.Cols, cur.Rows, origin, cell);
                var lo = new Vector2(origin.X + c0 * cell, origin.Y + r0 * cell) - new Vector2(GroundShapes.IslandMargin);
                var hi = new Vector2(origin.X + c1 * cell, origin.Y + r1 * cell) + new Vector2(GroundShapes.IslandMargin);
                List<Vector2[]>? near = null;   // only the houses this corridor's box reaches (a large terrain has thousands)
                if (islands != null)
                    foreach (var h in islands)
                    {
                        if (h.Length < 3) continue;
                        var hmin = new Vector2(float.MaxValue); var hmax = new Vector2(float.MinValue);
                        foreach (var q in h) { hmin = Vector2.Min(hmin, q); hmax = Vector2.Max(hmax, q); }
                        if (hmax.X >= lo.X && hmin.X <= hi.X && hmax.Y >= lo.Y && hmin.Y <= hi.Y) (near ??= new List<Vector2[]>()).Add(h);
                    }
                g = cur.Patched(c0, r0, c1, r1, (col, row, z) =>
                {
                    var p = new Vector2(origin.X + col * cell, origin.Y + row * cell);
                    float d = Nearest(road.Line, p, out float s);
                    if (d >= road.HalfWidth + Skirt) return z;
                    if (near != null)
                        foreach (var h in near)
                            if (PolygonMath.Contains(h, p) || GroundShapes.DistanceTo(h, p) <= GroundShapes.IslandMargin) return z;
                    float level = Interp(sAt, prof, s);
                    if (MathF.Abs(level - z) > MaxDepth) return z;
                    if (d <= road.HalfWidth) return level;
                    float t = (d - road.HalfWidth) / Skirt, sm = t * t * (3f - 2f * t);
                    return level + (z - level) * sm;
                });
            }
            return g;
        }

        /// <summary>The smoothed, end-pinned profile along <paramref name="road"/>'s line, sampled every metre: (arc length, z).</summary>
        internal static (float[] S, float[] Z) Profile(in RoadCorridor road, Func<float, float, float> ground)
        {
            float total = 0f;
            for (int i = 0; i + 1 < road.Line.Length; i++) total += Vector2.Distance(road.Line[i], road.Line[i + 1]);
            int n = Math.Max(2, (int)MathF.Ceiling(total) + 1);
            var s = new float[n]; var raw = new float[n];
            for (int k = 0; k < n; k++)
            {
                s[k] = total * k / (n - 1);
                var p = PointAt(road.Line, s[k]);
                raw[k] = ground(p.X, p.Y);
            }
            // a moving average over SmoothMetres (prefix sums), then the ends pulled to the junctions over half the window (V-22)
            var prefix = new double[n + 1];
            for (int k = 0; k < n; k++) prefix[k + 1] = prefix[k] + raw[k];
            int half = Math.Max(1, (int)(SmoothMetres / 2f * (n - 1) / MathF.Max(total, 1e-3f)));
            var z = new float[n];
            for (int k = 0; k < n; k++)
            {
                int a = Math.Max(0, k - half), b = Math.Min(n - 1, k + half);
                z[k] = (float)((prefix[b + 1] - prefix[a]) / (b - a + 1));
            }
            float ramp = MathF.Min(SmoothMetres / 2f, total / 2f);
            float e0 = road.StartZ - z[0], e1 = road.EndZ - z[n - 1];
            for (int k = 0; k < n; k++)
            {
                float w0 = ramp > 0f ? MathF.Max(0f, 1f - s[k] / ramp) : 0f, w1 = ramp > 0f ? MathF.Max(0f, 1f - (total - s[k]) / ramp) : 0f;
                z[k] += e0 * w0 + e1 * w1;
            }
            return (s, z);
        }

        private static float Interp(float[] s, float[] z, float at)
        {
            if (at <= s[0]) return z[0];
            if (at >= s[^1]) return z[^1];
            float step = s[1] - s[0];
            int k = Math.Min(s.Length - 2, (int)(at / step));
            float t = (at - s[k]) / MathF.Max(s[k + 1] - s[k], 1e-6f);
            return z[k] + (z[k + 1] - z[k]) * t;
        }

        internal static Vector2 PointAt(Vector2[] line, float s)
        {
            for (int i = 0; i + 1 < line.Length; i++)
            {
                float len = Vector2.Distance(line[i], line[i + 1]);
                if (s <= len || i + 2 == line.Length) return len > 1e-6f ? line[i] + (line[i + 1] - line[i]) * MathF.Min(1f, s / len) : line[i];
                s -= len;
            }
            return line[^1];
        }

        /// <summary>The distance from <paramref name="p"/> to the polyline and the arc length <paramref name="s"/> of its nearest point.</summary>
        internal static float Nearest(Vector2[] line, Vector2 p, out float s)
        {
            float best = float.MaxValue, acc = 0f; s = 0f;
            for (int i = 0; i + 1 < line.Length; i++)
            {
                var a = line[i]; var ab = line[i + 1] - a;
                float len2 = ab.LengthSquared(), len = MathF.Sqrt(len2);
                float t = len2 > 1e-12f ? Math.Clamp(Vector2.Dot(p - a, ab) / len2, 0f, 1f) : 0f;
                float d = Vector2.Distance(p, a + ab * t);
                if (d < best) { best = d; s = acc + t * len; }
                acc += len;
            }
            return best;
        }

        private static bool[] HouseMask(int cols, int rows, Vector2 origin, float cell, IReadOnlyList<Vector2[]> houses)
        {
            var m = new bool[(long)cols * rows];
            foreach (var h in houses)
            {
                if (h.Length < 3) continue;
                var (c0, r0, c1, r1) = Box(h, 0f, cols, rows, origin, cell);
                for (int r = r0; r <= r1; r++)
                    for (int c = c0; c <= c1; c++)
                        if (PolygonMath.Contains(h, new Vector2(origin.X + c * cell, origin.Y + r * cell))) m[(long)r * cols + c] = true;
            }
            return m;
        }

        private static (int C0, int R0, int C1, int R1) Box(Vector2[] pts, float grow, int cols, int rows, Vector2 origin, float cell)
        {
            var min = new Vector2(float.MaxValue); var max = new Vector2(float.MinValue);
            foreach (var p in pts) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
            min -= new Vector2(grow); max += new Vector2(grow);
            return (Math.Max(0, (int)MathF.Floor((min.X - origin.X) / cell)), Math.Max(0, (int)MathF.Floor((min.Y - origin.Y) / cell)),
                    Math.Min(cols - 1, (int)MathF.Ceiling((max.X - origin.X) / cell)), Math.Min(rows - 1, (int)MathF.Ceiling((max.Y - origin.Y) / cell)));
        }
    }
}

namespace Fdp.Toolkit.Terrain
{
    /// <summary>⭐ <c>CE-4592</c> (P-5, G-14) — what a ground shape does inside its polygon.</summary>
    public enum GroundShapeMode : byte
    {
        /// <summary>The ground at <see cref="GroundShape.Value"/> (cut and fill).</summary>
        Level = 0,
        /// <summary>The natural ground + <see cref="GroundShape.Value"/>.</summary>
        Raise = 1,
        /// <summary>The natural ground − <see cref="GroundShape.Value"/>.</summary>
        Lower = 2,
        /// <summary>⭐ CE-4593 (P-6, G-26) — a DITCH / foxhole strip: the natural ground − <see cref="GroundShape.Value"/> with banks of 1.5 × the depth (⭐ CE-13002: ≤ 45°, a man scrambles them, a vehicle cannot; ⛔ SUPERSEDED CE-4593's 0.6 × depth + 0.3 m — 63° at-ditch walls).</summary>
        Ditch = 3,
        /// <summary>
        /// ⭐⭐ <c>CE-13036</c> (V-1; docs/designs/modern-front/DESIGN_Earthworks_V_Trench.md VT-1) — a V earthwork for people: the shape's <see cref="GroundShape.Polygon"/> is its CENTRELINE (a polyline, a foxhole's is one short
        /// segment); the ground is <c>natural − Value × max(0, 1 − distance ÷ <see cref="GroundShapes.VHalfWidth"/>)</c> — <see cref="GroundShape.Value"/> deep at the line (4.0 m), 0 one cell (1 m) each side. The deeper of
        /// the V shapes of one <see cref="GroundShape.Group"/> wins. The floor a man stands on is the board deck the compile lays 1.5 m down (VT-2), never this ground.
        /// </summary>
        V = 4,
        /// <summary>⭐ <c>CE-13133</c> (AF-16) — a GRADED area: the plane that is <see cref="GroundShape.AxisZ"/>.X at the axis' first point and .Y at its last, level across it (a runway's strip and pads share one axis).</summary>
        Grade = 5,
    }

    /// <summary>⭐ <c>CE-4592</c> — one authored ground shape: its mode, polygon (terrain-local), value and DRAW ORDER (the newest wins where shapes overlap, V-28).</summary>
    public readonly record struct GroundShape(GroundShapeMode Mode, Vector2[] Polygon, float Value, uint Order, string Label)
    {
        /// <summary>⭐ CE-4593 (G-28, D-2) — an OBSTACLE-class shape (a ditch): a navmesh area every vehicle keeps out of.</summary>
        public bool Obstacle { get; init; }

        /// <summary>⭐ CE-13020 — shapes sharing a non-null group are ONE union: at a post the DEEPEST of them (depth × weight) wins, instead of the newest overriding (a dugout's two holes).</summary>
        public string? Group { get; init; }

        /// <summary>⭐ CE-13133 — a <see cref="GroundShapeMode.Grade"/>'s axis (first point X, Y · last point Z, W) and the plane's height at each.</summary>
        public Vector4 Axis { get; init; }
        public Vector2 AxisZ { get; init; }
    }

    /// <summary>
    /// ⭐ <c>CE-4593</c> (P-6; 📄 docs/DESIGN_Ground_Patches_And_Road_Blockage.md §4c G-26…G-28, §4c-1 G-36…G-38) — the ditch PRESETS: a ditch 2 m wide × 1 m deep, an anti-tank
    /// ditch 4 m × 2 m, a foxhole 2 m long × 1.5 m wide × 1 m deep (a click and a heading). A shape's own depth (its <c>Pad</c>) overrides the preset's; the width is the
    /// preset's (R-5027: no width field until the sibling component).
    /// </summary>
    public static class DitchPresets
    {
        /// <remarks>⭐ CE-5012 (docs/DESIGN_Terrain_Editor_UX.md §5 TE-12; §8 R-11) — and the BERM, a LINE preset that RAISES: 3 m wide, 1.5 m high (<c>Depth</c> is its height,
        /// <c>Raise</c> true), a terrain-class line (no obstacle area — its slopes are what the navmesh sees), drawn on the ditch's strip in the ground-shape slot of the G-32 stack.</remarks>
        public static (float Width, float Depth, bool Obstacle, bool Raise)? Of(string mode) => mode switch
        {
            "ditch" => (2f, 1f, true, false),
            "at-ditch" => (4f, 2f, true, false),
            "foxhole" => (1.5f, 1f, false, false),
            "berm" => (3f, 1.5f, false, true),
            _ => null,
        };

        /// <summary>The foxhole's length along its heading (m).</summary>
        public const float FoxholeLength = 2f;

        // ⭐ CE-13036 (V-1; docs/designs/modern-front/DESIGN_Earthworks_V_Trench.md, R-4410) — EARTHWORKS FOR PEOPLE: every one is a V (<see cref="GroundShapeMode.V"/>) of its line, with a BOARD floor.
        //   ⛔ SUPERSEDES CE-13020's ramp, 2 m shelter and 0.7 m log-earth roof (DESIGN_Ground_Patches §4c-2): the dugout is a foxhole with a thin branch roof over part of it (VT-6).
        /// <summary>The template name of a dugout pick.</summary>
        public const string Dugout = "dugout";
        /// <summary>A V's depth at its line (m), the board floor's depth below the natural ground (m) and its width (m) — VT-1 / VT-2.</summary>
        public const float VDepth = 4f, BoardDepth = 1.5f, BoardWidth = 1f, BoardPieceM = 2f;
        /// <summary>⭐ CE-11126 — the board floor's material name on its slab (sent to an image generator as the part's material; the walkable slab itself ignores it).</summary>
        public const string BoardMaterial = "boards";
        /// <summary>A foxhole's V is a segment this long along its heading (m): the 2.25…3.75 of the layout.</summary>
        public const float FoxholeVLength = 1.5f;
        /// <summary>The dugout's thin roof, in the foxhole's frame (u along its heading from the centre, v across), m: over most of the hole, the end toward +u left open (the layout's ROOF).</summary>
        public const float DugoutRoofU0 = -1.7f, DugoutRoofU1 = 0.2f, DugoutRoofHalfWidth = 1.4f;
        /// <summary>The roof's thickness (m) and its material (VT-10: sight ≈ 0.1, ≈ 5 mm/m, stops nothing) — a SCREEN (<see cref="TerrainWorld.IsScreen"/>), laid on the natural ground.</summary>
        public const float DugoutRoofThickness = 0.05f;
        public const string DugoutRoofMaterial = "branches";
        /// <summary>The label prefix of a dugout's thin roof part.</summary>
        public const string DugoutThinRoofLabel = "foxhole-roof";

        /// <summary>⭐⭐ <c>CE-3590</c> (📄 docs/designs/modern-front/DESIGN_Earthworks_V_Trench.md §11) — the SIDE DUGOUT pick (a Ground template): ⭐ CE-3602 — a buried ROOM beside a trench, a stepped passage from its boards (<see cref="FeatureExpander"/> SideDugout; the v1 carve + thin roof is gone). 🔒 User, `2026-12-19`: <i>"It is just a
        /// dugout which is next to the trench and side entry from trench. It's not fortified … doable in the trenches and doesn't look out of it. Leveled."</i> (The fortified one is the BUNKER.)</summary>
        public const string SideDugout = "side-dugout";
        /// <summary>⭐ CE-3583 — the label prefix of a HEAVY (log-earth) roof: the fire crossing reads it as a CLOSED barrier (<c>IsClosedBarrier</c>); the dugout no longer builds one — the drone team post (R-4409) will.</summary>
        public const string DugoutRoofLabel = "dugout-roof";

        /// <summary>⭐⭐ <c>CE-13045</c> (📄 docs/designs/modern-front/DESIGN_Trench_Fighting.md §14 VS-1, §14.4; TF-11) — the BUNKER pick (a Ground template, like the dugout): a ONE-ROOM building
        /// (<c>assets/buildings/bunker.building.json</c>) sunk so its floor is the trench's board level (<see cref="BoardDepth"/> below the ground), its door facing the heading, under a heavy
        /// <c>log-earth</c> roof labelled <see cref="DugoutRoofLabel"/> (a closed barrier: the burst is on the roof, the man under it — CE-3583). The drone team post (R-4409) is one.</summary>
        public const string Bunker = "bunker";
        /// <summary>The bunker's building template, its heavy roof's thickness (m) and how far the roof reaches past the room's footprint (m).</summary>
        public const string BunkerTemplate = "bunker";
        /// <summary>⭐ CE-3593 — the Ground template of a BURIED room, and its default floor depth under the lowest ground (the 2 m room + 1.5 m of earth).</summary>
        public const string BuriedRoom = "buried-room";
        public const float BuriedDepth = 3.5f;
        public const float BunkerRoofThickness = 0.7f, BunkerRoofMargin = 0.5f;
        /// <summary>⭐ CE-13045 — the bunker's APPROACH: a board slab at its floor from its door this far out (m), this wide (m) — the boards' continuation into a trench whose line runs up to that far
        /// from the door wall (📐 measured: a bunker set ON the board band cuts the trench with its wall; set beside it, its door opens onto the V's side, too steep to walk).</summary>
        public const float BunkerApproachLength = 2f, BunkerApproachWidth = 1.0f;
        /// <summary>⭐ CE-13045 — how wide the ground over the approach is dug to the floor (m): wider than the boards, because the height grid is 1 m — a 1 m strip holds ONE column of posts
        /// at the floor and its edges interpolate back up to the natural ground, i.e. earth beside a walker on the boards (📐 measured: he stopped at the door wall).</summary>
        public const float BunkerApproachDigWidth = 3f;

        /// <summary>The quads of a ditch <paramref name="width"/> wide along <paramref name="line"/> (one per segment, squared ends a half width past each joint so they overlap).</summary>
        public static List<Vector2[]> Strip(IReadOnlyList<Vector2> line, float width)
        {
            var quads = new List<Vector2[]>();
            float h = width * 0.5f;
            for (int i = 0; i + 1 < line.Count; i++)
            {
                var a = line[i]; var b = line[i + 1];
                var d = b - a; float len = d.Length();
                if (len < 1e-3f) continue;
                d /= len;
                var n = new Vector2(-d.Y, d.X) * h;
                var a2 = i > 0 ? a - d * h : a; var b2 = i + 2 < line.Count ? b + d * h : b;
                quads.Add(new[] { a2 + n, a2 - n, b2 - n, b2 + n });
            }
            return quads;
        }
    }

    /// <summary>
    /// ⭐⭐ <c>CE-4592</c> (P-5; 📄 docs/DESIGN_Ground_Patches_And_Road_Blockage.md §4a G-14, G-18, §9.3 V-28) — THE ground-shape rule, beside the pads' (<see cref="GroundPatches"/>,
    /// which only cut): a shape LEVELS, RAISES or LOWERS the ground inside its polygon and blends back to the natural ground over a skirt (G-3's walkable rule: at least
    /// <see cref="GroundPatches.MinSkirt"/>, 1.5 × the largest change); shapes apply in DRAW ORDER (the newest wins where they overlap — V-28: the author sees which); every
    /// building footprint (+ <see cref="IslandMargin"/>) is an ISLAND the shape leaves alone (it never pushes the ground into a house — G-18). Returns a new grid sharing every
    /// untouched tile. + − × ÷ √ only (V-10).
    /// </summary>
    public static class GroundShapes
    {
        /// <summary>The margin round a building a shape leaves at the natural ground (m).</summary>
        public const float IslandMargin = 1f;

        public static GroundShapeMode ModeOf(string mode, string where) => mode switch
        {
            "level" => GroundShapeMode.Level,
            "raise" or "" => GroundShapeMode.Raise,
            "lower" => GroundShapeMode.Lower,
            "ditch" or "at-ditch" or "foxhole" => GroundShapeMode.Ditch,   // ⭐ CE-4593 (P-6)
            "v" => GroundShapeMode.V,                                       // ⭐ CE-13036 (V-1, VT-1)
            "berm" => GroundShapeMode.Raise,                               // ⭐ CE-5012 (TE-12) — a raised line on the ditch's strip
            "grade" => GroundShapeMode.Grade,                               // ⭐ CE-13133 (AF-16) — a runway's plane
            _ => throw new ArgumentException($"[Terrain] {where}: unknown ground mode '{mode}' (level, raise, lower, ditch, at-ditch, foxhole, berm)."),
        };

        /// <summary>The target height a shape gives a post whose natural ground is <paramref name="natural"/>.</summary>
        public static float Target(in GroundShape s, float natural) => s.Mode switch
        {
            GroundShapeMode.Level => s.Value,
            GroundShapeMode.Raise => natural + s.Value,
            _ => natural - s.Value,   // lower, ditch
        };

        /// <summary>⭐ CE-13133 — <see cref="Target(in GroundShape, float)"/> at a PLACE: a <see cref="GroundShapeMode.Grade"/>'s height depends on where along its axis the post is.</summary>
        public static float Target(in GroundShape s, float natural, Vector2 p)
        {
            if (s.Mode != GroundShapeMode.Grade) return Target(in s, natural);
            var a = new Vector2(s.Axis.X, s.Axis.Y); var d = new Vector2(s.Axis.Z, s.Axis.W) - a;
            float len2 = d.LengthSquared();
            return len2 > 0f ? s.AxisZ.X + (s.AxisZ.Y - s.AxisZ.X) * (Vector2.Dot(p - a, d) / len2) : s.AxisZ.X;
        }

        /// <summary>The shape's skirt over <paramref name="grid"/>: ≥ 4 m and 1.5 × the largest change inside it.</summary>
        /// <summary>⭐ CE-11111 — the skirt of a shape whose depth is its own value (every mode but <see cref="GroundShapeMode.Level"/>, which needs the ground under it): ONE rule for the height and the soil mask.</summary>
        public static float SkirtOf(in GroundShape s)
        {
            if (s.Mode == GroundShapeMode.V) return VHalfWidth;   // ⭐ CE-13036 — one grid cell each side of the line
            // ⭐ CE-13002 (MF-1a SL-5; 📄 docs/DESIGN_Terrain_Height.md §10) — a ditch's banks are ≤ 45° like any cut (V-16): a man scrambles them, a vehicle
            //   (≤ 30°) cannot. ⛔ SUPERSEDED CE-4593's 0.6·d + 0.3 — an at-ditch's banks were 63°, above every walker's limit (G-38 says "~45°, walkable").
            if (s.Mode == GroundShapeMode.Ditch) return GroundPatches.SkirtPerMetreOfCut * MathF.Abs(s.Value);
            return MathF.Max(GroundPatches.MinSkirt, GroundPatches.SkirtPerMetreOfCut * MathF.Abs(s.Value));
        }

        public static float SkirtOf(in GroundShape s, TerrainHeightGrid grid)
        {
            if (s.Mode != GroundShapeMode.Level && s.Mode != GroundShapeMode.Grade) return SkirtOf(s);
            var (min, max) = Box(s.Polygon);
            float change = 0f;
            for (float y = min.Y; y <= max.Y; y += grid.CellSize)
                for (float x = min.X; x <= max.X; x += grid.CellSize)
                    if (PolygonMath.Contains(s.Polygon, new Vector2(x, y))) change = MathF.Max(change, MathF.Abs(grid.Sample(x, y) - Target(in s, 0f, new Vector2(x, y))));
            return MathF.Max(GroundPatches.MinSkirt, GroundPatches.SkirtPerMetreOfCut * change);
        }

        /// <summary>A NEW grid with <paramref name="shapes"/> applied in draw order (null / none ⇒ <paramref name="grid"/> itself).</summary>
        public static TerrainHeightGrid? Apply(TerrainHeightGrid? grid, IReadOnlyList<GroundShape> shapes, IReadOnlyList<Vector2[]>? islands)
        {
            if (grid == null || shapes.Count == 0) return grid;
            var ordered = new List<GroundShape>(shapes);
            ordered.Sort((a, b) => a.Order != b.Order ? a.Order.CompareTo(b.Order) : string.CompareOrdinal(a.Label, b.Label));
            var skirts = new float[ordered.Count];
            var min = new Vector2(float.MaxValue); var max = new Vector2(float.MinValue);
            for (int i = 0; i < ordered.Count; i++)
            {
                skirts[i] = SkirtOf(ordered[i], grid);
                var (a, b) = Box(ordered[i].Polygon);
                min = Vector2.Min(min, a - new Vector2(skirts[i])); max = Vector2.Max(max, b + new Vector2(skirts[i]));
            }
            var origin = grid.Origin; float cell = grid.CellSize;
            int c0 = (int)MathF.Floor((min.X - origin.X) / cell), r0 = (int)MathF.Floor((min.Y - origin.Y) / cell);
            int c1 = (int)MathF.Ceiling((max.X - origin.X) / cell), r1 = (int)MathF.Ceiling((max.Y - origin.Y) / cell);
            // ⭐ CE-12021 — a BUCKET CULL (64 m cells): a post tests only the shapes whose box + skirt and the houses whose box + IslandMargin reach its cell —
            //   the same answer by construction (outside that box a shape's Weight is 0 and a house is no island), at a cost that no longer scales with
            //   (the union box's posts × every shape × every house). 📌 front-line's 81 earthworks span the whole 4 × 4 km: ~1000 strip pieces × 16 M posts,
            //   ~2.5 min of carve on every load with no progress report ⇒ the node was ejected (heartbeat) before the scenario could start.
            float bucket = BucketSize;
            int bx = Math.Max(1, (int)MathF.Ceiling((max.X - min.X) / bucket)), by = Math.Max(1, (int)MathF.Ceiling((max.Y - min.Y) / bucket));
            var shapeBuckets = new List<int>?[bx * by];
            var islandBuckets = new List<Vector2[]>?[bx * by];
            void Add<T>(List<T>?[] into, Vector2 a, Vector2 b, T item)
            {
                int x0 = Math.Clamp((int)MathF.Floor((a.X - min.X) / bucket), 0, bx - 1), x1 = Math.Clamp((int)MathF.Floor((b.X - min.X) / bucket), 0, bx - 1);
                int y0 = Math.Clamp((int)MathF.Floor((a.Y - min.Y) / bucket), 0, by - 1), y1 = Math.Clamp((int)MathF.Floor((b.Y - min.Y) / bucket), 0, by - 1);
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++) (into[y * bx + x] ??= new List<T>()).Add(item);
            }
            for (int i = 0; i < ordered.Count; i++)   // ascending ⇒ every bucket keeps the draw order
            {
                var (a, b) = Box(ordered[i].Polygon);
                Add(shapeBuckets, a - new Vector2(skirts[i]), b + new Vector2(skirts[i]), i);
            }
            if (islands != null)
                foreach (var f in islands)
                {
                    var (a, b) = Box(f);
                    if (b.X + IslandMargin >= min.X && a.X - IslandMargin <= max.X && b.Y + IslandMargin >= min.Y && a.Y - IslandMargin <= max.Y)
                        Add(islandBuckets, a - new Vector2(IslandMargin), b + new Vector2(IslandMargin), f);
                }
            long done = 0, total = (long)(c1 - c0 + 1) * (r1 - r0 + 1);
            return grid.Patched(c0, r0, c1, r1, (c, r, z) =>
            {
                if ((++done & 0xFFFF) == 0) Fdp.Core.LoadProgress.ReportDetail("ground shapes", done, total);   // ⭐ CE-12021 — a long carve says how far it has got
                var p = new Vector2(origin.X + c * cell, origin.Y + r * cell);
                int k = Math.Clamp((int)MathF.Floor((p.Y - min.Y) / bucket), 0, by - 1) * bx + Math.Clamp((int)MathF.Floor((p.X - min.X) / bucket), 0, bx - 1);
                var here = shapeBuckets[k];
                if (here == null) return z;   // no shape reaches this cell ⇒ the ground stays (as every shape's Weight would be 0)
                if (islandBuckets[k] is { } near)
                    foreach (var f in near)
                        if (PolygonMath.Contains(f, p) || DistanceToPolygon(f, p) <= IslandMargin) return z;   // an island: the house's ground stays
                float natural = z, h = z;
                int unionBest = -1; float unionDepth = 0f, unionW = 0f;   // ⭐ CE-13020 — a Group is ONE union: the deepest (depth × weight) of its shapes
                foreach (int i in here)
                {
                    var s = ordered[i];
                    float w = WeightOf(in s, p, skirts[i]);
                    if (w <= 0f) continue;
                    if (s.Group != null)
                    {
                        float dw = MathF.Abs(s.Value) * w;
                        if (unionBest < 0 || dw > unionDepth) { unionBest = i; unionDepth = dw; unionW = w; }
                        continue;
                    }
                    h = h + (Target(in s, natural, p) - h) * w;   // newest last: it overrides where it reaches fully
                }
                if (unionBest >= 0) { var u = ordered[unionBest]; h = h + (Target(in u, natural, p) - h) * unionW; }
                return h;
            });
        }

        /// <summary>⭐ CE-12021 — the cell (m) of <see cref="Apply"/>'s bucket cull.</summary>
        public const float BucketSize = 64f;

        /// <summary>The distance from <paramref name="p"/> to <paramref name="poly"/>'s edges (0 on an edge).</summary>
        public static float DistanceTo(Vector2[] poly, Vector2 p) => DistanceToPolygon(poly, p);

        /// <summary>
        /// ⭐ <c>CE-4593</c> (P-6, G-29) — a ditch NEVER cuts a road corridor: every ditch / foxhole strip that reaches a corridor (its half-width + the ditch's banks) is cut
        /// into 1 m slices and the slices that reach are dropped — so neither its height nor its vehicle-closing area crosses the road. A strip clear of every
        /// corridor stays whole; any other shape is returned as it is (the corridor re-level, <see cref="RoadCorridors.Relevel"/>, keeps the road level under it).
        /// </summary>
        public static IReadOnlyList<GroundShape> OffCorridors(IReadOnlyList<GroundShape> shapes, IReadOnlyList<RoadCorridor> corridors)
        {
            if (corridors.Count == 0 || shapes.Count == 0) return shapes;
            List<GroundShape>? kept = null;
            for (int i = 0; i < shapes.Count; i++)
            {
                var s = shapes[i];
                if (s.Mode == GroundShapeMode.V && s.Polygon.Length >= 2)
                {
                    // ⭐ CE-13036 — a V's centreline is cut into 1 m slices too; the slices that reach a corridor are dropped, the runs between them stay (one polyline each)
                    var runs = VRunsOffCorridors(s, corridors);
                    if (runs == null) { kept?.Add(s); continue; }
                    if (kept == null) { kept = new List<GroundShape>(shapes.Count); for (int k = 0; k < i; k++) kept.Add(shapes[k]); }
                    foreach (var r in runs) kept.Add(s with { Polygon = r });
                    continue;
                }
                if (s.Mode != GroundShapeMode.Ditch || s.Polygon.Length != 4 || !Reaches(s.Polygon, s, corridors)) { kept?.Add(s); continue; }
                if (kept == null) { kept = new List<GroundShape>(shapes.Count); for (int k = 0; k < i; k++) kept.Add(shapes[k]); }
                var q = s.Polygon;
                float len = Vector2.Distance(q[0], q[3]);
                int n = Math.Max(1, (int)MathF.Ceiling(len));
                for (int k = 0; k < n; k++)
                {
                    float t0 = k / (float)n, t1 = (k + 1) / (float)n;
                    var slice = new[] { Vector2.Lerp(q[0], q[3], t0), Vector2.Lerp(q[1], q[2], t0), Vector2.Lerp(q[1], q[2], t1), Vector2.Lerp(q[0], q[3], t1) };
                    if (!Reaches(slice, s, corridors)) kept.Add(s with { Polygon = slice });
                }
            }
            return (IReadOnlyList<GroundShape>?)kept ?? shapes;
        }

        /// <summary>⭐ CE-13036 — the polylines of a V's centreline that stay clear of every corridor (1 m slices, a slice dropped when its centre is within the road's half-width + the V's bank + half a slice); null when no slice reaches (keep the shape whole).</summary>
        private static List<Vector2[]>? VRunsOffCorridors(in GroundShape s, IReadOnlyList<RoadCorridor> corridors)
        {
            var line = s.Polygon; bool any = false; var runs = new List<Vector2[]>(); var cur = new List<Vector2>();
            for (int i = 0; i + 1 < line.Length; i++)
            {
                float len = Vector2.Distance(line[i], line[i + 1]); int n = Math.Max(1, (int)MathF.Ceiling(len));
                for (int k = 0; k < n; k++)
                {
                    var a = Vector2.Lerp(line[i], line[i + 1], k / (float)n); var b = Vector2.Lerp(line[i], line[i + 1], (k + 1) / (float)n);
                    var c = (a + b) * 0.5f; bool reach = false;
                    foreach (var cr in corridors)
                        if (cr.Line.Length >= 2 && RoadCorridors.Nearest(cr.Line, c, out _) < cr.HalfWidth + VHalfWidth + 0.5f * Vector2.Distance(a, b)) { reach = true; break; }
                    if (reach) { any = true; if (cur.Count >= 2) runs.Add(cur.ToArray()); cur.Clear(); continue; }
                    if (cur.Count == 0) cur.Add(a);
                    cur.Add(b);
                }
            }
            if (cur.Count >= 2) runs.Add(cur.ToArray());
            return any ? runs : null;
        }

        private static bool Reaches(Vector2[] quad, in GroundShape s, IReadOnlyList<RoadCorridor> corridors)
        {
            float half = 0.5f * MathF.Max(Vector2.Distance(quad[0], quad[1]), Vector2.Distance(quad[0], quad[3])), bank = SkirtOf(s);   // ⭐ CE-13002 — the ditch's own banks (one rule)
            var centre = (quad[0] + quad[2]) * 0.5f;
            foreach (var c in corridors)
                if (c.Line.Length >= 2 && RoadCorridors.Nearest(c.Line, centre, out _) < c.HalfWidth + bank + half) return true;
            return false;
        }

        /// <summary>⭐ CE-4592 (G-19) — a road grade above this (a fraction) is warned about: SUMO ignores slope, but our off-road vehicles meet the navmesh's limit.</summary>
        public const float GradeWarning = 0.15f;

        /// <summary>
        /// ⭐⭐ <c>CE-4592</c> (P-5; 📄 §4a G-19) — STEEPNESS IS SHOWN, NOT ENFORCED: the steepest grade (rise ÷ run) along any road segment of <paramref name="roads"/> that passes
        /// within <paramref name="shape"/>'s reach (its polygon + skirt), measured on <paramref name="world"/>'s ground (the merged world WITH the shape) every
        /// <paramref name="stepMetres"/> m. 0 when no road passes. The Details read-out shows it and warns over <see cref="GradeWarning"/>.
        /// </summary>
        public static float SteepestRoadGrade(TerrainWorld world, in global::CarKinem.Road.RoadNetworkBlob roads, in GroundShape shape, float stepMetres = 2f)
        {
            if (!roads.Segments.IsCreated || world.InsetUnder(shape.Polygon) is not { } inset) return 0f;   // ⭐ CE-5094 — the inset the shape carves
            float skirt = SkirtOf(shape, inset.Height);
            var (min, max) = Box(shape.Polygon);
            min -= new Vector2(skirt); max += new Vector2(skirt);
            float steepest = 0f;
            for (int i = 0; i < roads.Segments.Length; i++)
            {
                var seg = roads.Segments[i];
                var lo = Vector2.Min(seg.P0, seg.P1); var hi = Vector2.Max(seg.P0, seg.P1);
                if (hi.X < min.X || lo.X > max.X || hi.Y < min.Y || lo.Y > max.Y) continue;
                float length = MathF.Max(seg.Length, Vector2.Distance(seg.P0, seg.P1));
                int n = Math.Max(1, (int)MathF.Ceiling(length / stepMetres));
                var prev = global::CarKinem.Road.RoadGraphNavigator.EvaluateHermite(0f, seg.P0, seg.T0, seg.P1, seg.T1);
                float prevZ = world.GroundHeightAt(prev.X, prev.Y);
                for (int k = 1; k <= n; k++)
                {
                    var p = global::CarKinem.Road.RoadGraphNavigator.EvaluateHermite((float)k / n, seg.P0, seg.T0, seg.P1, seg.T1);
                    float z = world.GroundHeightAt(p.X, p.Y);
                    float run = Vector2.Distance(p, prev);
                    bool inReach = p.X >= min.X && p.X <= max.X && p.Y >= min.Y && p.Y <= max.Y;
                    if (run > 1e-3f && inReach) steepest = MathF.Max(steepest, MathF.Abs(z - prevZ) / run);
                    prev = p; prevZ = z;
                }
            }
            return steepest;
        }

        /// <summary>
        /// ⭐ <c>CE-4592</c> (G-19) — the same read-out over road CORRIDOR lines (<see cref="TerrainRoads.Corridors"/> — what the editor holds while drawing, no road blob):
        /// the steepest rise ÷ run, every <paramref name="stepMetres"/> m, along every line that passes within the shape's reach, on <paramref name="world"/>'s ground.
        /// </summary>
        public static float SteepestRoadGrade(TerrainWorld world, IReadOnlyList<RoadCorridor> roads, in GroundShape shape, float stepMetres = 2f)
        {
            if (roads.Count == 0 || world.InsetUnder(shape.Polygon) is not { } inset) return 0f;   // ⭐ CE-5094
            float skirt = SkirtOf(shape, inset.Height);
            var (min, max) = Box(shape.Polygon);
            min -= new Vector2(skirt); max += new Vector2(skirt);
            float steepest = 0f;
            for (int i = 0; i < roads.Count; i++)
            {
                var line = roads[i].Line;
                for (int j = 0; j + 1 < line.Length; j++)
                {
                    var a = line[j]; var b = line[j + 1];
                    var lo = Vector2.Min(a, b); var hi = Vector2.Max(a, b);
                    if (hi.X < min.X || lo.X > max.X || hi.Y < min.Y || lo.Y > max.Y) continue;
                    int n = Math.Max(1, (int)MathF.Ceiling(Vector2.Distance(a, b) / stepMetres));
                    var prev = a; float prevZ = world.GroundHeightAt(a.X, a.Y);
                    for (int k = 1; k <= n; k++)
                    {
                        var p = Vector2.Lerp(a, b, (float)k / n);
                        float z = world.GroundHeightAt(p.X, p.Y), run = Vector2.Distance(p, prev);
                        if (run > 1e-3f && p.X >= min.X && p.X <= max.X && p.Y >= min.Y && p.Y <= max.Y) steepest = MathF.Max(steepest, MathF.Abs(z - prevZ) / run);
                        prev = p; prevZ = z;
                    }
                }
            }
            return steepest;
        }

        /// <summary>⭐ CE-13036 — the weight of <paramref name="s"/> at <paramref name="p"/>: the V rule for a V, else the uniform polygon + skirt rule.</summary>
        internal static float WeightOf(in GroundShape s, Vector2 p, float skirt)
            => s.Mode == GroundShapeMode.V ? VWeight(s.Polygon, p) : Weight(s.Polygon, p, skirt);

        /// <summary>⭐ CE-13036 (VT-1) — the half width of a V earthwork's cut: one 1 m grid cell each side of its line.</summary>
        public const float VHalfWidth = 1f;

        /// <summary>⭐ CE-13036 — the V's weight at <paramref name="p"/>: <c>max(0, 1 − distance-to-the-polyline ÷ <see cref="VHalfWidth"/>)</c> (LINEAR: the generator's rule, <c>V_TRENCH_Geometry.py</c> <c>post</c>).</summary>
        internal static float VWeight(Vector2[] line, Vector2 p)
        {
            float best = float.MaxValue;
            for (int i = 0; i + 1 < line.Length; i++)
            {
                var a = line[i]; var d = line[i + 1] - a; float l2 = d.LengthSquared();
                float t = l2 > 1e-9f ? Math.Clamp(Vector2.Dot(p - a, d) / l2, 0f, 1f) : 0f;
                best = MathF.Min(best, Vector2.Distance(p, a + d * t));
            }
            if (line.Length == 1) best = Vector2.Distance(p, line[0]);
            return MathF.Max(0f, 1f - best / VHalfWidth);
        }

        /// <summary>1 inside the polygon, a smoothstep down to 0 over <paramref name="skirt"/> outside it.</summary>
        internal static float Weight(Vector2[] poly, Vector2 p, float skirt)
        {
            if (PolygonMath.Contains(poly, p)) return 1f;
            float d = DistanceToPolygon(poly, p);
            if (d >= skirt) return 0f;
            float t = 1f - d / skirt;
            return t * t * (3f - 2f * t);
        }

        private static float DistanceToPolygon(Vector2[] poly, Vector2 p)
        {
            float best = float.MaxValue;
            for (int i = 0; i < poly.Length; i++)
            {
                var a = poly[i]; var b = poly[(i + 1) % poly.Length];
                var ab = b - a; float l2 = ab.LengthSquared();
                float t = l2 > 1e-9f ? Math.Clamp(Vector2.Dot(p - a, ab) / l2, 0f, 1f) : 0f;
                best = MathF.Min(best, Vector2.Distance(p, a + ab * t));
            }
            return best;
        }

        internal static (Vector2 Min, Vector2 Max) Box(Vector2[] poly)
        {
            var min = new Vector2(float.MaxValue); var max = new Vector2(float.MinValue);
            foreach (var v in poly) { min = Vector2.Min(min, v); max = Vector2.Max(max, v); }
            return (min, max);
        }
    }
}
