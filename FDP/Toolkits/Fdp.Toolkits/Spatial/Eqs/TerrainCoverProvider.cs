using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Spatial.Eqs
{
    /// <summary>
    /// ⭐ Cover points generated from the terrain world's buildings and walls — design §10.3's "auto-computed" cover database
    /// (docs/designs/eqs-2/EQS_Design_v1.3_final.md §19.5). Built once per terrain load by <c>TerrainResidency.Commit</c>.
    /// <list type="bullet">
    ///   <item>Along every prism edge, a point every <see cref="Spacing"/> m, <see cref="StandOff"/> m out from the wall,
    ///     facing it (the direction of protection).</item>
    ///   <item>Stance from the wall's height: ≥ 1.5 m stand · ≥ 0.9 m crouch · ≥ 0.45 m prone · lower is no cover.</item>
    ///   <item>Z = the surface the point stands on; a point that lands inside another solid is dropped.</item>
    ///   <item>Radius queries go through a <see cref="CellSize"/>-m bucket grid and return the NEAREST points when more match
    ///     than fit. Immutable after build ⇒ safe to read from the EQS solver's background thread.</item>
    /// </list>
    /// </summary>
    public sealed class TerrainCoverProvider : ICoverProvider
    {
        public const float Spacing = 2.5f;
        public const float StandOff = 0.75f;
        public const float CellSize = 10f;

        private readonly CoverPoint[] _points;
        private readonly Dictionary<(int, int), int[]> _cells;

        private TerrainCoverProvider(CoverPoint[] points)
        {
            _points = points;
            var buckets = new Dictionary<(int, int), List<int>>();
            for (int i = 0; i < points.Length; i++)
            {
                var key = Cell(points[i].PositionX, points[i].PositionY);
                if (!buckets.TryGetValue(key, out var list)) buckets[key] = list = new List<int>();
                list.Add(i);
            }
            _cells = new Dictionary<(int, int), int[]>(buckets.Count);
            foreach (var (k, v) in buckets) _cells[k] = v.ToArray();
        }

        /// <summary>Every cover point (diagnostics, tests).</summary>
        public IReadOnlyList<CoverPoint> Points => _points;

        /// <summary>Builds the cover database for <paramref name="world"/>.</summary>
        public static TerrainCoverProvider Build(TerrainWorld world)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            var points = new List<CoverPoint>();
            foreach (var prism in world.Prisms)
            {
                Fdp.Core.LoadProgress.Report();   // ⭐ CE-2417 — the load advances (docs/DESIGN_Cluster_Load_Phase.md §12)
                // ⭐ Stage 7a (§3l C1) — a BUILDING wall is read by its panel's faces below; its expanded pieces (jambs, sill strips,
                //   lintels) are not: they do not know their storey floor, and a lintel is not cover. Free walls/fences and solid
                //   prisms keep this rule unchanged.
                if (prism.Panel >= 0 && prism.Panel < world.Panels.Count && world.Panels[prism.Panel].Building >= 0) continue;
                PointsAround(world, prism, points);
            }
            foreach (var panel in world.Panels)
            {
                Fdp.Core.LoadProgress.Report();   // ⭐ CE-2417 — 📐 the building panels were the 6–16 s silent stretch of the stress terrain's load
                if (panel.Building >= 0) AddPanelFaces(world, panel, points);
            }
            AddGroundCover(world, points);   // ⭐ CE-4593 (P-6, G-27, G-36) — ditches and foxholes
            AddFightingPositions(world, points);   // ⭐ CE-13010 (MF-1 B-3, FP-2) — the same earthworks as fighting positions
            Fdp.Core.LoadProgress.Report();
            var built = new TerrainCoverProvider(points.ToArray());
            Fdp.Core.LoadProgress.Report();
            return built;
        }

        /// <summary>How far inside a ditch from its bank a cover point stands (m).</summary>
        public const float DitchInset = 0.4f;

        /// <summary>
        /// ⭐⭐ <c>CE-4593</c> (P-6; 📄 docs/DESIGN_Ground_Patches_And_Road_Blockage.md §4c G-27, §4c-1 G-36, §9.3 V-29/V-30) — GROUND cover: along both banks of a DITCH a point every
        /// <see cref="Spacing"/> m, <see cref="DitchInset"/> in from the bank, facing that bank (a pair facing each bank — V-30); a FOXHOLE's four ALL-ROUND points at its centre (V-29: a
        /// threat from any side finds one). The stance by depth — the wall rule: ≥ 1.5 m stand · ≥ 0.9 crouch · ≥ 0.45 prone, shallower no cover. The ground still hides the man (TH-D).
        /// </summary>
        public static void AddGroundCover(TerrainWorld world, List<CoverPoint> points)
        {
            foreach (var s in world.GroundShapes)
            {
                if (s.Mode == GroundShapeMode.V) continue;   // ⭐ CE-13036 (VT-9) — a V's cover IS its fighting positions (AddFightingPositions, on the boards): no second source
                if (s.Mode != GroundShapeMode.Ditch || s.Polygon.Length != 4) continue;
                float depth = MathF.Abs(s.Value);
                byte stance = depth >= 1.5f ? (byte)2 : depth >= 0.9f ? (byte)1 : depth >= 0.45f ? (byte)0 : byte.MaxValue;
                if (stance == byte.MaxValue) continue;
                var q = s.Polygon;
                var centre = (q[0] + q[2]) * 0.5f;
                if (!s.Obstacle)
                {
                    // a foxhole: its long axis q0→q3, its short axis q0→q1
                    var along = q[3] - q[0]; var across = q[1] - q[0];
                    if (along.LengthSquared() < 1e-6f || across.LengthSquared() < 1e-6f) continue;
                    along = Vector2.Normalize(along); across = Vector2.Normalize(across);
                    foreach (var d in new[] { along, -along, across, -across })
                        points.Add(Point(world, centre, d, stance));
                    continue;
                }
                // a ditch quad: its banks are the sides q0→q3 and q1→q2
                foreach (var (a, b, other) in new[] { (q[0], q[3], q[1]), (q[1], q[2], q[0]) })
                {
                    var side = b - a; float len = side.Length();
                    if (len < 1e-3f) continue;
                    var dir = side / len;
                    var toBank = Vector2.Normalize(a - other);   // across the ditch, towards this bank
                    int n = Math.Max(1, (int)MathF.Ceiling((len / Spacing) - 1e-3f));
                    for (int k = 0; k < n; k++)
                        points.Add(Point(world, a + dir * ((k + 0.5f) * len / n) - toBank * DitchInset, toBank, stance));
                }
            }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13010</c> (MF-1 B-3, FP-2 / FP-5; 📄 docs/designs/modern-front/DESIGN_Fighting_Position.md) — every fighting position (<see cref="FightingPositions.Of"/>, THE one
        /// derivation) as a <see cref="CoverKind.FightingPosition"/> point on the hole's floor facing its lip, at the stance its depth covers — what a brain's EQS search
        /// (<see cref="FindFightingPosition"/>) finds, answered by the SimHost solver. The earthwork's plain cover points (<see cref="AddGroundCover"/>) stay as they were.
        /// </summary>
        public static void AddFightingPositions(TerrainWorld world, List<CoverPoint> points)
        {
            var positions = new List<FightingPosition>();
            FightingPositions.Of(world, positions);
            foreach (var p in positions)
                points.Add(new CoverPoint
                {
                    PositionX = p.At.X, PositionY = p.At.Y, PositionZ = p.At.Z, DirectionX = p.LipFacing.X, DirectionY = p.LipFacing.Y, Quality = 1f,
                    StanceHeight = p.Depth >= 1.5f ? (byte)2 : (byte)1, Kind = CoverKind.FightingPosition,
                });
        }

        private static CoverPoint Point(TerrainWorld world, Vector2 p, Vector2 facing, byte stance) => new()
        {
            PositionX = p.X, PositionY = p.Y, PositionZ = world.GroundHeightAt(p.X, p.Y),
            DirectionX = facing.X, DirectionY = facing.Y, Quality = 1f, StanceHeight = stance, Kind = CoverKind.Cover,
        };

        /// <summary>
        /// The cover points round ONE solid piece: one per started <see cref="Spacing"/> along each footprint edge (rounded up, CE-3143), <see cref="StandOff"/> out,
        /// facing the piece, at the stance its height protects (<see cref="StanceFor"/>); none when it is too low to hide anyone.
        /// ⭐ <c>CE-3142</c> (P-7a O5) — the same rule for a standing vehicle's box (<see cref="VehicleCover"/>): one rule, two callers
        /// (R-174). <paramref name="world"/> null ⇒ no terrain to test against (a point inside a solid is then kept).
        /// </summary>
        public static void PointsAround(TerrainWorld? world, TerrainPrism prism, List<CoverPoint> points)
        {
            byte stance = StanceFor(prism.Height);
            if (stance == 255) return;

            var fp = prism.Footprint;
            bool ccw = PolygonMath.SignedArea2(fp) > 0f;
            for (int e = 0; e < fp.Length; e++)
            {
                var a = fp[e];
                var b = fp[(e + 1) % fp.Length];
                var edge = b - a;
                float len = edge.Length();
                if (len < 1e-3f) continue;
                var dir = edge / len;
                // Outward normal: right of the edge for a counter-clockwise footprint.
                var outward = ccw ? new Vector2(dir.Y, -dir.X) : new Vector2(-dir.Y, dir.X);
                // ⭐ CE-3143 — ROUNDED UP: a side gets a point for every started 2.5 m (a car's 4.5 m side: 2, one per man; was 1 in
                //   the middle). ⛔ SUPERSEDED: Math.Max(1, (int)(len / Spacing)) — rounded down.
                int n = Math.Max(1, (int)MathF.Ceiling((len / Spacing) - 1e-3f));
                for (int k = 0; k < n; k++)
                {
                    var p = a + (dir * ((k + 0.5f) * len / n)) + (outward * StandOff);
                    float pz = world?.SurfaceZ(p.X, p.Y, prism.BaseZ) ?? prism.BaseZ;
                    if (world != null && EqsTerrainSight.InsideSolid(world, p, pz)) continue;   // ⭐ CE-13020 — by his height band, so a roof over a hole is no solid he stands in
                    if (world != null && world.Buried.Count > 0 && world.InEarth(new Vector3(p.X, p.Y, pz + 0.3f))) continue;   // ⭐ CE-3598 (A6) — a point in EARTH (outside a buried room's wall, under the ground, outside every volume) is nobody's cover
                    points.Add(new CoverPoint
                    {
                        PositionX = p.X,
                        PositionY = p.Y,
                        PositionZ = pz,
                        DirectionX = -outward.X,
                        DirectionY = -outward.Y,
                        Quality = 1f,
                        StanceHeight = stance,
                    });
                }
            }
        }

        /// <summary>How far a point's floor may sit from the panel's storey floor and still count as that floor (m).</summary>
        public const float LevelTolerance = 0.3f;

        /// <summary>A window position needs the eye at least this far above the sill (m).</summary>
        public const float SillClearance = 0.1f;

        /// <summary>Today's rule (EQS §19.5): ≥ 1.5 m stand · ≥ 0.9 crouch · ≥ 0.45 prone · lower is no cover (255).</summary>
        private static byte StanceFor(float height)
            => height >= 1.5f ? (byte)2 : height >= 0.9f ? (byte)1 : height >= 0.45f ? (byte)0 : (byte)255;

        /// <summary>
        /// ⭐ Stage 7a (§3l C4) — the LOWEST stance whose eye clears the sill by <see cref="SillClearance"/> and stays below the head
        /// (eyes from <c>EngineFallbacks</c>: prone 0.35 · crouch 1.1 · stand 1.7 above the floor); 255 when none can fire from it.
        /// </summary>
        public static byte FiringStance(float sillAboveFloor, float headAboveFloor)
        {
            if (Fits(Fdp.Toolkit.Tkb.Parameters.EngineFallbacks.EyeHeightProne)) return 0;
            if (Fits(Fdp.Toolkit.Tkb.Parameters.EngineFallbacks.EyeHeightCrouched)) return 1;
            if (Fits(Fdp.Toolkit.Tkb.Parameters.EngineFallbacks.EyeHeightStanding)) return 2;
            return 255;
            bool Fits(float eye) => eye >= sillAboveFloor + SillClearance && eye <= headAboveFloor - 0.05f;
        }

        /// <summary>
        /// ⭐ Stage 7a (§3l C2–C4) — a building panel by FACE: both faces, a point every <see cref="Spacing"/> m along each solid span,
        /// <see cref="StandOff"/> m out, facing the wall, at the panel's STOREY FLOOR. A door or gap span gives nothing; a window
        /// span is a low wall of its sill's height (both faces) and, on the face inside the building, a window firing position.
        /// A point is kept only where that floor exists (<see cref="LevelTolerance"/>) and nothing solid stands where the unit would.
        /// </summary>
        private static void AddPanelFaces(TerrainWorld world, TerrainWallPanel panel, List<CoverPoint> points)
        {
            float len = panel.Length;
            if (len < 1e-3f) return;
            var dir = (panel.B - panel.A) / len;
            var normal = new Vector2(-dir.Y, dir.X);
            float floor = panel.BaseZ;
            float off = panel.Thickness * 0.5f + StandOff;
            var footprint = panel.Building < world.Buildings.Count ? world.Buildings[panel.Building].Footprint : null;

            var openings = new List<TerrainOpening>(panel.Openings);
            openings.Sort((x, y) => x.At.CompareTo(y.At));
            float cursor = 0f;
            foreach (var o in openings)
            {
                float s = Math.Clamp(o.At, 0f, len), e = Math.Clamp(o.At + o.Width, 0f, len);
                if (s > cursor) SolidSpan(cursor, s);
                if (o.Kind == TerrainOpeningKind.Window) WindowSpan(s, e, o);
                cursor = Math.Max(cursor, e);
            }
            if (len > cursor) SolidSpan(cursor, len);

            void SolidSpan(float a, float b)
            {
                byte stance = StanceFor(panel.TopZ - floor);
                if (stance == 255 || b - a < 1e-3f) return;
                int n = Math.Max(1, (int)((b - a) / Spacing));
                for (int k = 0; k < n; k++)
                {
                    float t = a + (k + 0.5f) * (b - a) / n;
                    Add(t, +1f, stance, CoverKind.Cover);
                    Add(t, -1f, stance, CoverKind.Cover);
                }
            }

            void WindowSpan(float a, float b, TerrainOpening o)
            {
                float mid = (a + b) * 0.5f;
                byte sill = StanceFor(o.SillZ - floor);
                if (sill != 255) { Add(mid, +1f, sill, CoverKind.Cover); Add(mid, -1f, sill, CoverKind.Cover); }
                byte fire = FiringStance(o.SillZ - floor, o.HeadZ - floor);
                if (fire == 255) return;
                bool inPlus = Inside(mid, +1f), inMinus = Inside(mid, -1f);
                // ⭐ CE-3598 (A6, design §7.12) — a window whose OUTSIDE is earth (a buried room's window in the earth) has nothing to fire at: the firing point is dropped
                if (inPlus && !EarthAt(mid, -1f)) Add(mid, +1f, fire, CoverKind.WindowFiring);
                if (inMinus && !EarthAt(mid, +1f)) Add(mid, -1f, fire, CoverKind.WindowFiring);
            }

            bool Inside(float t, float side)
                => footprint != null && footprint.Length >= 3 && PolygonMath.Contains(footprint, Point(t, side));

            Vector2 Point(float t, float side) => panel.A + dir * t + normal * (side * off);

            bool EarthAt(float t, float side) { if (world.Buried.Count == 0) return false; var q = Point(t, side); return world.InEarth(new Vector3(q.X, q.Y, floor + 1.0f)); }

            void Add(float t, float side, byte stance, CoverKind kind)
            {
                var p = Point(t, side);
                if (!HasFloor(world, p, floor) || Occupied(world, p, floor)) return;
                if (world.Buried.Count > 0 && world.InEarth(new Vector3(p.X, p.Y, floor + 0.3f))) return;   // ⭐ CE-3598 (A6) — a point in EARTH is nobody's cover
                points.Add(new CoverPoint
                {
                    PositionX = p.X,
                    PositionY = p.Y,
                    PositionZ = floor,
                    DirectionX = -normal.X * side,
                    DirectionY = -normal.Y * side,
                    Quality = 1f,
                    StanceHeight = stance,
                    Kind = kind,
                });
            }
        }

        /// <summary>
        /// ⭐ <c>CE-2275</c> D-2b (DA-6, DA-41) — the SET-BACK post of a window firing point: pushed back into the room along its own facing
        /// line by <paramref name="metres"/>, else <paramref name="minMetres"/>, kept only where the storey's floor continues, nothing stands
        /// and no wall lies between it and the window (1 m up); neither fits ⇒ the window point itself. Same storey, same stance.
        /// 📄 docs/designs/group-maneuvers/DESIGN_Defend_And_Attack_Position.md §8c D-2b.
        /// </summary>
        public static Vector3 SetBack(TerrainWorld world, in CoverPoint window, float metres, float minMetres)
        {
            var at = new Vector2(window.PositionX, window.PositionY);
            var facing = new Vector2(window.DirectionX, window.DirectionY);
            float floor = window.PositionZ;
            var sill = new Vector3(at, floor);
            if (facing.LengthSquared() < 1e-6f) return sill;
            facing = Vector2.Normalize(facing);
            if (Fits(metres, out var deep) || Fits(minMetres, out deep)) return new Vector3(deep, floor);
            return sill;

            bool Fits(float d, out Vector2 p)
            {
                p = at - facing * d;
                return d > 0f && HasFloor(world, p, floor) && !Occupied(world, p, floor)
                    && !world.SegmentBlocked(new Vector3(p, floor + 1f), new Vector3(at, floor + 1f));
            }
        }

        /// <summary>A walkable level within <see cref="LevelTolerance"/> of <paramref name="floor"/> at <paramref name="p"/>. ⭐ <c>CE-3568</c> — internal: ONE
        /// implementation of the floor / occupancy tests, shared by <see cref="SetBack"/> and <c>ProneClearance</c> (a lying body's push-back).</summary>
        internal static bool HasFloor(TerrainWorld world, Vector2 p, float floor)
        {
            foreach (float level in world.SurfacesAt(p.X, p.Y))
                if (MathF.Abs(level - floor) <= LevelTolerance) return true;
            return false;
        }

        /// <summary>Something solid stands where a unit on <paramref name="floor"/> at <paramref name="p"/> would (another wall's
        /// thickness, a solid block) — the 1 m above the floor.</summary>
        internal static bool Occupied(TerrainWorld world, Vector2 p, float floor)
            => world.InsideFootprint(p.X, p.Y, floor + 0.1f, floor + 1.0f);   // ⭐ CE-4366 — through the spatial index (was a scan of every prism)

        /// <inheritdoc/>
        public int GetCoverPointsInRadius(Vector2 center, float radius, Span<CoverPoint> results)
            => GetCoverPointsInRadius(center, radius, results, CoverKind.Cover);

        /// <inheritdoc/>
        public int GetCoverPointsInRadius(Vector2 center, float radius, Span<CoverPoint> results, CoverKind kind)
        {
            long t0 = Fdp.Toolkit.Diagnostics.QueryTimings.Begin();   // ⭐ CE-3427
            int n = GetCoverPointsInRadiusCore(center, radius, results, kind);
            Fdp.Toolkit.Diagnostics.QueryTimings.End(S_Cover, t0);
            return n;
        }
        private static readonly int S_Cover = Fdp.Toolkit.Diagnostics.QueryTimings.Slot("cover.PointsInRadius");

        private int GetCoverPointsInRadiusCore(Vector2 center, float radius, Span<CoverPoint> results, CoverKind kind)
        {
            if (results.Length == 0 || radius <= 0f) return 0;
            Span<float> dist = results.Length <= 256 ? stackalloc float[results.Length] : new float[results.Length];
            int count = 0;
            float r2 = radius * radius;
            var (x0, y0) = Cell(center.X - radius, center.Y - radius);
            var (x1, y1) = Cell(center.X + radius, center.Y + radius);
            for (int cx = x0; cx <= x1; cx++)
                for (int cy = y0; cy <= y1; cy++)
                {
                    if (!_cells.TryGetValue((cx, cy), out var idx)) continue;
                    foreach (int i in idx)
                    {
                        if (_points[i].Kind != kind) continue;   // ⭐ Stage 7a — one kind per query
                        float d2 = Vector2.DistanceSquared(center, new Vector2(_points[i].PositionX, _points[i].PositionY));
                        if (d2 > r2) continue;
                        if (count < results.Length) { results[count] = _points[i]; dist[count] = d2; count++; continue; }
                        // Full: replace the farthest kept point when this one is nearer.
                        int far = 0;
                        for (int j = 1; j < count; j++) if (dist[j] > dist[far]) far = j;
                        if (d2 < dist[far]) { results[far] = _points[i]; dist[far] = d2; }
                    }
                }
            return count;
        }

        private static (int, int) Cell(float x, float y) => ((int)MathF.Floor(x / CellSize), (int)MathF.Floor(y / CellSize));
    }
}
