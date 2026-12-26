using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Threading;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐⭐ <b>The terrain world as a triangle soup, in ENGINE space (Z-up)</b> — what a navmesh baker voxelises
    /// (docs/DESIGN_Terrain_World.md §3, §4.1). Pure geometry, no navmesh dependency: the Recast-side geometry
    /// source swizzles it to Recast's Y-up INSIDE the Recast implementation (W7).
    /// <list type="bullet">
    ///   <item><b>Ground</b> — a grid of quads over the world bounds at <see cref="TerrainWorld.GroundZ"/>, minus the
    ///     cells whose centre lies inside a building/wall footprint; a cell a WATER area crosses is cut at its edge (CE-6614), not dropped.</item>
    ///   <item><b>Prisms</b> — the roof (walkable when reachable) and the side walls (vertical, so they block).</item>
    ///   <item><b>Slabs and ramps</b> — their own triangles at their own Z: garage decks and the ramps between them.</item>
    /// </list>
    /// <para>⭐ Every triangle faces UP (+Z normal, counter-clockwise seen from above); side walls face outward.</para>
    /// </summary>
    public static partial class TerrainWorldMesh   // ⭐ CE-3423 — partial: the per-chunk builds live in TerrainWorldMesh.Chunks.cs
    {
        /// <summary>The ground grid's cell size for a world of the given extent: 2 m, coarser for a large world
        /// so the soup stays near 256×256 cells.</summary>
        public static float DefaultCellSize(TerrainWorld world)
        {
            var size = world.BoundsMax - world.BoundsMin;
            return MathF.Max(2f, MathF.Max(size.X, size.Y) / 256f);
        }

        /// <summary>Builds the soup. <paramref name="verts"/> are engine-space points; <paramref name="indices"/>
        /// three per triangle.</summary>
        public static void Build(TerrainWorld world, out Vector3[] verts, out int[] indices, float cellSize = 0f)
            => Build(world, out verts, out indices, out _, cellSize);

        /// <summary>
        /// ⭐ CE-1033 S4 (docs/DESIGN_Map_3D_Mode.md §4 — "an OPTIONAL per-triangle tag output … verts and indices unchanged, so the
        /// navmesh is unaffected") — the same soup, and for each triangle what it IS: <see cref="TerrainTriangleTag"/> (ground, a
        /// roof, a wall, a floor slab) and its material (a prism's material name; <c>"forest"</c> for ground under a forest surface;
        /// null for plain ground). The 3-D map colours by it; nothing else reads it.
        /// </summary>
        public static void Build(TerrainWorld world, out Vector3[] verts, out int[] indices, out TerrainTriangleTag[] tags, float cellSize = 0f)
        {
            // ⭐ CE-1452 — ONE build per terrain world at the default cell size: the 3-D mesh, its tags and the picker's grid all ask
            //   for the same soup (the build took 45–60 s on demo-city, three times over). The arrays are SHARED — read-only for every
            //   caller (measured: none mutates them). A non-default cell size builds directly, uncached.
            if (cellSize <= 0f)
            {
                var m = Memo.GetValue(world, w => new Lazy<Result>(() => BuildCore(w, DefaultCellSize(w), drawnOnly: false), LazyThreadSafetyMode.ExecutionAndPublication)).Value;
                verts = m.Verts; indices = m.Indices; tags = m.Tags;
                return;
            }
            var r = BuildCore(world, cellSize, drawnOnly: false);
            verts = r.Verts; indices = r.Indices; tags = r.Tags;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-8309</c> — the soup as it is DRAWN: <see cref="Build(TerrainWorld, out Vector3[], out int[], out TerrainTriangleTag[], float)"/>
        /// without the prisms the terrain mesh does not draw (<see cref="IsDrawn"/>: a volume effect, ⭐ a baked entity that draws its own body —
        /// CE-4656's parked car). The 3-D terrain layer and its picker read THIS (<see cref="TerrainWorldQuery"/>'s render geometry); the navmesh,
        /// the sight and the collision read <see cref="Build(TerrainWorld, out Vector3[], out int[], float)"/>, where the car stays SOLID.
        /// ⛔ Was (CE-4656, 2026-11-18): the one soup skipped the self-drawn car for everyone, so it left the NAVMESH too — 📐 live ts-aggression /
        /// ia-house-hunt / bt-window-duel: a walker's path ran straight through a parked car and he ended on its roof.
        /// </summary>
        public static void BuildDrawn(TerrainWorld world, out Vector3[] verts, out int[] indices, out TerrainTriangleTag[] tags)
        {
            bool any = IsSparse(world);   // ⭐ CE-5103 — never the navmesh's soup for a terrain with insets (it has no whole one)
            foreach (var prism in world.Prisms) if (prism.DrawnByEntity) { any = true; break; }
            if (!any) { Build(world, out verts, out indices, out tags); return; }   // nothing self-drawn: the very same (memoised) soup
            var m = DrawnMemo.GetValue(world, w => new Lazy<Result>(() => BuildCore(w, DefaultCellSize(w), drawnOnly: true), LazyThreadSafetyMode.ExecutionAndPublication)).Value;
            verts = m.Verts; indices = m.Indices; tags = m.Tags;
        }

        private sealed record Result(Vector3[] Verts, int[] Indices, TerrainTriangleTag[] Tags);

        private static readonly ConditionalWeakTable<TerrainWorld, Lazy<Result>> Memo = new();
        private static readonly ConditionalWeakTable<TerrainWorld, Lazy<Result>> DrawnMemo = new();   // ⭐ CE-8309 — the drawn soup, built only when a prism draws itself
        private static readonly ConditionalWeakTable<TerrainWorld, StrongBox<int>> CoreBuilds = new();

        /// <summary>How many times THIS world's soup has really been built (a rail counts it — the memo must make it one per world).</summary>
        internal static int CoreBuildCount(TerrainWorld world) => CoreBuilds.TryGetValue(world, out var n) ? Volatile.Read(ref n.Value) : 0;

        private static Result BuildCore(TerrainWorld world, float cellSize, bool drawnOnly)
        {
            Interlocked.Increment(ref CoreBuilds.GetOrCreateValue(world).Value);
            var v = new List<Vector3>();
            var t = new List<int>();
            var g = new List<TerrainTriangleTag>();

            if (drawnOnly && IsSparse(world)) AddOuterGroundOnly(world, v, t, g);
            else AddGround(world, cellSize, v, t, g);
            int built = 0;
            foreach (var prism in world.Prisms)
            {
                if ((++built & 255) == 0) Fdp.Core.LoadProgress.Report();   // ⭐ CE-2417 — the load advances (docs/DESIGN_Cluster_Load_Phase.md §12)
                if (drawnOnly ? IsDrawn(prism) : IsSolid(prism)) AddPrism(prism, v, t, g);   // ⭐ CE-8309 — the navmesh soup keeps a self-drawn car SOLID
            }
            foreach (var w in world.Walkables)
            {
                Fdp.Core.LoadProgress.Report();
                if (drawnOnly && w.DrawnByEntity) continue;   // ⭐ CE-4692 BL-13 — the entity draws this deck; the navmesh soup keeps it
                AddWalkable(w, v, t, g);
            }

            return new Result(v.ToArray(), t.ToArray(), g.ToArray());
        }

        private static void AddWalkable(TerrainWalkable w, List<Vector3> v, List<int> t, List<TerrainTriangleTag>? g)
        {
            int b = v.Count;
            v.AddRange(w.Vertices);
            for (int i = 0; i + 2 < w.Triangles.Length; i += 3)
            {
                AddUp(v, t, b + w.Triangles[i], b + w.Triangles[i + 1], b + w.Triangles[i + 2]);
                g?.Add(new TerrainTriangleTag(TerrainTriangleKind.Slab, w.Material));
            }
        }

        /// <summary>
        /// ⭐ <c>CE-4366</c> (L-4, docs/DESIGN_Scale_Rig.md §5) — the soup's pieces that can reach the rectangle [<paramref name="min"/>,
        /// <paramref name="max"/>] (engine x/y): the default-cell ground cells over it, the prisms and walkables whose box overlaps it — each
        /// piece built by the SAME code as <see cref="Build"/>, appended in the SAME order (ground row by row, prisms, walkables). A superset:
        /// the caller keeps the triangles its own test admits, and gets exactly the triangles the whole soup would give it. The navmesh bake
        /// asks per tile, so a 5.5 km terrain at 1 m never builds its 61 M-triangle soup (7 GB peak) on a sim node.
        /// </summary>
        public static void BuildRegion(TerrainWorld world, Vector2 min, Vector2 max, List<Vector3> v, List<int> t)
        {
            var ix = RegionIndex.For(world);
            // ground: the cells whose square overlaps the rectangle (one cell of slack: the caller's test decides) — ⭐ CE-5094 (B3 ③) of EACH ground layout (one per inset)
            for (int li = 0; li < ix.Layouts.Count; li++)   // ⭐ the warm-load gather: an index loop (a foreach over the interface boxed its enumerator per tile)
            {
                var (gmin, gmax, cell, nx, ny) = ix.Layouts[li];
                if (max.X < gmin.X - cell || min.X > gmax.X + cell || max.Y < gmin.Y - cell || min.Y > gmax.Y + cell) continue;
                int ix0 = Math.Max(0, (int)MathF.Floor((min.X - gmin.X) / cell) - 1), ix1 = Math.Min(nx - 1, (int)MathF.Floor((max.X - gmin.X) / cell) + 1);
                int iy0 = Math.Max(0, (int)MathF.Floor((min.Y - gmin.Y) / cell) - 1), iy1 = Math.Min(ny - 1, (int)MathF.Floor((max.Y - gmin.Y) / cell) + 1);
                for (int iy = iy0; iy <= iy1; iy++)
                    for (int jx = ix0; jx <= ix1; jx++)
                        AddGroundCell(world, gmin, gmax, cell, jx, iy, ix.Bins, v, t, null);
            }
            foreach (int k in ix.Pieces(ix.Prisms, min, max))
            {
                var prism = world.Prisms[k];
                if (IsSolid(prism)) AddPrism(prism, v, t, null);   // ⭐ CE-8309 — the navmesh's tiles: a self-drawn car is still solid (CE-4656 skipped it ⇒ no car in the navmesh)
            }
            foreach (int k in ix.Pieces(ix.Walkables, min, max))
                AddWalkable(world.Walkables[k], v, t, null);
        }

        /// <summary>
        /// ⭐ CE-4366 — the x/y extent of the whole soup (the ground layout, every non-volume prism, every walkable) and its height range,
        /// without building it: the navmesh bake lays its tile grid over this. <paramref name="any"/> false ⇒ nothing to bake.
        /// </summary>
        public static (Vector2 Min, Vector2 Max) SoupExtent(TerrainWorld world, out float zLo, out float zHi, out bool any)
        {
            var layouts = RegionIndex.For(world).Layouts;
            var min = layouts[0].Min; var max = layouts[0].Max;
            for (int i = 1; i < layouts.Count; i++) { min = Vector2.Min(min, layouts[i].Min); max = Vector2.Max(max, layouts[i].Max); }   // ⭐ CE-5094 — every inset's
            (zLo, zHi) = world.GroundZRange();   // ⭐ CE-5094 — over every inset
            foreach (var p in world.Prisms)
            {
                if (IsVolumeEffect(p)) continue;
                min = Vector2.Min(min, p.Min); max = Vector2.Max(max, p.Max);
                zLo = MathF.Min(zLo, p.BaseZ); zHi = MathF.Max(zHi, p.TopZ);
            }
            foreach (var w in world.Walkables)
            {
                min = Vector2.Min(min, w.Min); max = Vector2.Max(max, w.Max);
                zLo = MathF.Min(zLo, w.MinZ); zHi = MathF.Max(zHi, w.MaxZ);
            }
            any = true;
            return (min, max);
        }

        /// <summary>A world's ground layout, ground bins and piece bins — built once per world (the regions of one bake share them).</summary>
        private sealed class RegionIndex
        {
            private const float Bin = 24f;
            private static readonly ConditionalWeakTable<TerrainWorld, RegionIndex> Memo = new();
            public static RegionIndex For(TerrainWorld world) => Memo.GetValue(world, w => new RegionIndex(w));

            /// <summary>⭐ CE-5094 (B3 ③) — the ground layouts: ONE for a one-grid or flat terrain (<see cref="GroundLayout"/>), else one per inset ⊕ its ring.</summary>
            public readonly IReadOnlyList<(Vector2 Min, Vector2 Max, float Cell, int Nx, int Ny)> Layouts;
            private readonly bool _oneLayout;
            private readonly string? _name;

            /// <summary>The ONE layout of a terrain with no insets (its one chunk set lies on it); a terrain with insets has one per inset (<see cref="Layouts"/>).</summary>
            public (Vector2 Min, Vector2 Max, float Cell, int Nx, int Ny) Layout
                => _oneLayout ? Layouts[0] : throw new InvalidOperationException($"Terrain '{_name}' has insets: it has no ONE ground layout.");
            public readonly GroundBins Bins;
            public readonly Dictionary<(int, int), List<int>> Prisms = new(), Walkables = new();

            private RegionIndex(TerrainWorld world)
            {
                Layouts = GroundLayouts(world, DefaultCellSize(world));
                _oneLayout = world.Insets is { Count: 0 } || world.Insets[0].Whole; _name = world.Name;
                Bins = new GroundBins(world);
                for (int k = 0; k < world.Prisms.Count; k++) File(Prisms, world.Prisms[k].Min, world.Prisms[k].Max, k);
                for (int k = 0; k < world.Walkables.Count; k++) File(Walkables, world.Walkables[k].Min, world.Walkables[k].Max, k);
            }

            private static void File(Dictionary<(int, int), List<int>> bins, Vector2 a, Vector2 b, int k)
            {
                for (int y = (int)MathF.Floor(a.Y / Bin); y <= (int)MathF.Floor(b.Y / Bin); y++)
                    for (int x = (int)MathF.Floor(a.X / Bin); x <= (int)MathF.Floor(b.X / Bin); x++)
                    {
                        if (!bins.TryGetValue((x, y), out var l)) bins[(x, y)] = l = new List<int>();
                        l.Add(k);
                    }
            }

            /// <summary>The pieces filed in a bin the rectangle touches, ascending (the soup's order), each once.</summary>
            /// ⭐ the warm-load gather — the thread's ONE list, sorted and de-duplicated in place (⛔ was a SortedSet and a new list per call): read it before the next call.
            public List<int> Pieces(Dictionary<(int, int), List<int>> bins, Vector2 min, Vector2 max)
            {
                var list = _pieces ??= new List<int>();
                list.Clear();
                for (int y = (int)MathF.Floor(min.Y / Bin) - 1; y <= (int)MathF.Floor(max.Y / Bin) + 1; y++)
                    for (int x = (int)MathF.Floor(min.X / Bin) - 1; x <= (int)MathF.Floor(max.X / Bin) + 1; x++)
                        if (bins.TryGetValue((x, y), out var l)) list.AddRange(l);
                list.Sort();
                int n = 0;
                for (int k = 0; k < list.Count; k++) if (n == 0 || list[k] != list[n - 1]) list[n++] = list[k];
                list.RemoveRange(n, list.Count - n);
                return list;
            }

            [ThreadStatic] private static List<int>? _pieces;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-5094</c> (sparse terrain B3 ③, §2.1) — the ground layouts the navmesh soup lays: a terrain with no insets of its own (one grid, or flat) has exactly
        /// <see cref="GroundLayout"/>'s one; a terrain with insets has one PER INSET, on its grid's cells, widened by its RING (<see cref="InsetRingMetres"/>: the
        /// outer's seam — the band where the inset's edge blends into the outer). Every vertex is <see cref="TerrainWorld.GroundHeightAt(float, float)"/> — inside an
        /// inset its grid's post, in the ring the blend. ⛔ Never a layout over the union: the outer is the coarse bake's (B5), so the tiles between insets get no
        /// fine ground and the bake skips them.
        /// </summary>
        internal static IReadOnlyList<(Vector2 Min, Vector2 Max, float Cell, int Nx, int Ny)> GroundLayouts(TerrainWorld world, float cell)
        {
            var insets = world.Insets;
            if (insets.Count == 0 || insets[0].Whole) return new[] { GroundLayout(world, cell) };
            float ring = InsetRingMetres(world);
            var list = new (Vector2, Vector2, float, int, int)[insets.Count];
            for (int i = 0; i < insets.Count; i++)
            {
                var s = insets[i]; float c = s.Cell; var o = s.Height.Origin;
                var min = new Vector2(MathF.Floor((s.Min.X - ring - o.X) / c) * c + o.X, MathF.Floor((s.Min.Y - ring - o.Y) / c) * c + o.Y);
                var max = s.Max + new Vector2(ring);
                list[i] = (min, max, c, Math.Max(1, (int)MathF.Ceiling((max.X - min.X) / c)), Math.Max(1, (int)MathF.Ceiling((max.Y - min.Y) / c)));
            }
            return list;
        }

        /// <summary>⭐ CE-5094 — the ring an inset's fine ground reaches past its edge: the outer's seam (one outer cell), or none without an outer.</summary>
        public static float InsetRingMetres(TerrainWorld world) => world.Outer?.SeamM ?? 0f;

        /// <summary>
        /// ⭐ <c>CE-5094</c> (B3 ②) — the rectangles the FINE bake visits for a terrain with insets (each inset ⊕ its ring), or null for a terrain with none (the bake
        /// visits its whole window, as always).
        /// </summary>
        public static IReadOnlyList<(Vector2 Min, Vector2 Max)>? FineRegions(TerrainWorld world)
        {
            var layouts = RegionIndex.For(world).Layouts;
            var insets = world.Insets;
            if (insets.Count == 0 || insets[0].Whole) return null;
            var list = new (Vector2, Vector2)[layouts.Count];
            for (int i = 0; i < layouts.Count; i++) list[i] = (layouts[i].Min, layouts[i].Max);
            return list;
        }

        /// <summary>The ground grid's layout: its corner, its far corner, its cell and its cell counts — the ONE rule <see cref="AddGround"/> lays the
        /// ground out by and <see cref="BuildApron"/> meets its edge by (same edge vertices ⇒ no crack between them).</summary>
        /// <summary>⭐ <c>CE-3824</c> (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §1 R1) — the ground grid exactly as the ground mesh lays it (origin, extent, cell, counts): the shore
        /// band's water fills the very cells the water cut out of the ground, so the two meet with no gap and no overlap.</summary>
        public static (Vector2 Min, Vector2 Max, float Cell, int Nx, int Ny) GroundCells(TerrainWorld world) => GroundLayout(world, DefaultCellSize(world));

        /// <summary>
        /// ⭐ <c>CE-5096</c> — the ground cells of the FINE mesh, part by part: <see cref="GroundCells"/> alone for a one-grid or flat terrain, else one layout per
        /// inset (⊕ its ring). A reader that fills the fine ground's cells (the band water, the shore links) walks these.
        /// </summary>
        public static IReadOnlyList<(Vector2 Min, Vector2 Max, float Cell, int Nx, int Ny)> FineGroundCells(TerrainWorld world) => GroundLayouts(world, DefaultCellSize(world));

        private static (Vector2 Min, Vector2 Max, float Cell, int Nx, int Ny) GroundLayout(TerrainWorld world, float cell)
        {
            var min = world.BoundsMin;
            var max = world.BoundsMax;
            // ⭐ CE-1034 H1 — with a height grid the cells ARE the grid's cells (origin and size), so the triangles here, the navmesh
            //   baked from them and TerrainWorld.GroundHeightAt describe one surface; without one, the flat cells as before.
            var insets = world.Insets;
            if (insets.Count > 1 || (insets.Count == 1 && !insets[0].Whole))
                throw new NotSupportedException($"Terrain '{world.Name}': the ground mesh of a terrain with insets is laid per inset — sparse terrain B3 step 3 (CE-5094), not built yet.");
            if (insets.Count == 1)
            {
                var grid = insets[0].Height;
                cell = grid.CellSize;
                min = new Vector2(MathF.Floor((min.X - grid.Origin.X) / cell) * cell + grid.Origin.X,
                                  MathF.Floor((min.Y - grid.Origin.Y) / cell) * cell + grid.Origin.Y);
            }
            int nx = Math.Max(1, (int)MathF.Ceiling((max.X - min.X) / cell));
            int ny = Math.Max(1, (int)MathF.Ceiling((max.Y - min.Y) / cell));
            return (min, max, cell, nx, ny);
        }

        /// <summary>The material tag of the <see cref="BuildApron"/> ground.</summary>
        public const string ApronMaterial = "apron";

        /// <summary>⭐ CE-4122 (HB3) — the apron's coarse cell (m): SUMO's own lattice size.</summary>
        public const float ApronCoarseCell = 40f;
        /// <summary>The apron's default reach (m) beyond the collar.</summary>
        public const float ApronDefaultExtent = 4000f;

        /// <summary>
        /// ⭐ <c>CE-11121</c> — the apron's COARSE LATTICE in lattice indices (a vertex at <c>i·cell, j·cell</c>): the collar's outer rectangle (coarse lines 20..60 m clear of the terrain's
        /// edge) <c>[Ci0..Ci1] × [Cj0..Cj1]</c> and the whole grid <c>[Gi0..Gi1] × [Gj0..Gj1]</c> out to <c>extent</c> beyond it. Split out of <see cref="BuildApron"/> so the ground export lays its band on the SAME lattice.
        /// </summary>
        public readonly record struct ApronLattice(int Ci0, int Ci1, int Cj0, int Cj1, int Gi0, int Gi1, int Gj0, int Gj1);

        /// <summary>The apron's lattice for a terrain spanning <paramref name="min"/>..<paramref name="max"/> (the ground layout's corners) with coarse cell <paramref name="c"/> out to <paramref name="extent"/>.</summary>
        public static ApronLattice ApronLatticeOf(Vector2 min, Vector2 max, float extent, float c = ApronCoarseCell)
        {
            int ci0 = (int)MathF.Floor((min.X - 20f) / c), ci1 = (int)MathF.Ceiling((max.X + 20f) / c);
            int cj0 = (int)MathF.Floor((min.Y - 20f) / c), cj1 = (int)MathF.Ceiling((max.Y + 20f) / c);
            int ring = (int)MathF.Ceiling(extent / c);
            return new ApronLattice(ci0, ci1, cj0, cj1, ci0 - ring, ci1 + ring, cj0 - ring, cj1 + ring);
        }

        /// <summary>The apron lattice of <paramref name="world"/> as <see cref="BuildApron"/> lays it out (default cell size, <see cref="ApronCoarseCell"/>).</summary>
        public static ApronLattice ApronLatticeOf(TerrainWorld world, float extent = ApronDefaultExtent, float c = ApronCoarseCell)
        {
            var (min, max, _, _, _) = GroundLayout(world, DefaultCellSize(world));
            return ApronLatticeOf(min, max, extent, c);
        }

        /// <summary>⭐ CE-4122 (HB3) — how far (m) an apron vertex under the SUMO net's ground is sunk, so SUMO's own mesh wins without a gap.</summary>
        public const float ApronOverlapDrop = 0.3f;

        /// <summary>
        /// ⭐ The APRON — fake ground round the terrain, for DRAWING only. 🔒 User, 2026-10-30: <i>"The empty space around our terrain is now shown really
        /// empty. Which looks extra weird when the cars are placed there and moving there … draw there some fake terrain surface, in some cheap and fast
        /// way"</i> · <i>"there needs to be some basic texture on it so when we move the camera we see that something is moving"</i> · <i>"could it be made a bit
        /// hilly? … still smoothly connected to our and SUMO terrain"</i>.
        /// <para>⭐ CE-4122 (§6ad-2, HB3) — a COARSE grid (<see cref="ApronCoarseCell"/>) out to <paramref name="extent"/> metres, a COLLAR zipping the
        /// terrain's own fine edge vertices (exactly <see cref="GroundLayout"/>'s — no crack) to the coarse grid's first lines, and every vertex at
        /// <see cref="TerrainWorld.GroundHeightAt"/> — the height a unit out there stands at ⇒ the cars sit on it by construction. Under the attached SUMO
        /// field's footprint the cells are skipped but one ring, and those ring vertices are sunk <see cref="ApronOverlapDrop"/> so SUMO's own ground mesh
        /// (its footprint may be rotated) wins without a gap.
        /// ⛔ Never in <see cref="Build"/>: the navmesh is baked from that soup, and units must not path onto the apron.</para>
        /// </summary>
        public static void BuildApron(TerrainWorld world, out Vector3[] verts, out int[] indices, float cellSize = 0f, float extent = ApronDefaultExtent)
        {
            if (cellSize <= 0f) cellSize = DefaultCellSize(world);
            float coarse = ApronCoarseCell;
            (Vector2 Min, Vector2 Max, float Cell, int Nx, int Ny) layout;
            if (IsSparse(world) && world.Outer is { } outerGround)
            {
                // ⭐ CE-5103 — a sparse terrain's apron goes round its OUTER, on a coarser lattice (the outer is kilometres wide)
                var og = outerGround.Grid;
                layout = (og.Origin, og.Origin + new Vector2((og.Cols - 1) * og.CellSize, (og.Rows - 1) * og.CellSize), og.CellSize, og.Cols - 1, og.Rows - 1);
                coarse = MathF.Max(coarse, og.CellSize * 8f);
            }
            else layout = GroundLayout(world, cellSize);
            var (min, max, cell, nx, ny) = layout;
            // the edge's coordinates, exactly AddGround's: min + i·cell, the last one clipped to max
            float X(int i) => MathF.Min(min.X + i * cell, max.X);
            float Y(int j) => MathF.Min(min.Y + j * cell, max.Y);
            float C = coarse;
            float x0 = min.X, x1 = max.X, y0 = min.Y, y1 = max.Y;
            var lat = ApronLatticeOf(min, max, extent, C);   // ⭐ CE-11121 — the ONE lattice rule, shared with GroundExport.Band
            int ci0 = lat.Ci0, ci1 = lat.Ci1, cj0 = lat.Cj0, cj1 = lat.Cj1, gi0 = lat.Gi0, gi1 = lat.Gi1, gj0 = lat.Gj0, gj1 = lat.Gj1;
            int w = gi1 - gi0 + 1, h = gj1 - gj0 + 1;
            var beyond = world.Beyond is { HasField: true } bg ? bg : null;

            var v = new List<Vector3>();
            var t = new List<int>();
            var latIdx = new int[w * h];
            Array.Fill(latIdx, -1);
            var latIn = new bool[w * h];   // inside the SUMO field's footprint
            if (beyond != null)
                for (int j = 0; j < h; j++)
                    for (int i = 0; i < w; i++)
                        latIn[j * w + i] = beyond.InField((gi0 + i) * C, (gj0 + j) * C);
            int Lat(int i, int j)   // a coarse-lattice vertex, shared by every cell and the collar
            {
                int k = (j - gj0) * w + (i - gi0);
                if (latIdx[k] >= 0) return latIdx[k];
                float x = i * C, y = j * C;
                float z = world.GroundHeightAt(x, y) - (latIn[k] ? ApronOverlapDrop : 0f);
                v.Add(new Vector3(x, y, z));
                return latIdx[k] = v.Count - 1;
            }
            int Fine(float x, float y) { v.Add(new Vector3(x, y, world.GroundHeightAt(x, y))); return v.Count - 1; }
            void Tri(int a, int b, int c)   // counter-clockwise seen from above
            {
                float area = (v[b].X - v[a].X) * (v[c].Y - v[a].Y) - (v[c].X - v[a].X) * (v[b].Y - v[a].Y);
                if (MathF.Abs(area) < 1e-6f) return;
                if (area > 0f) { t.Add(a); t.Add(b); t.Add(c); } else { t.Add(a); t.Add(c); t.Add(b); }
            }

            // ── the coarse grid: every cell outside the collar's rectangle, minus the SUMO field's interior (all four corners in, and so are the 4 neighbours)
            bool CellAllIn(int i, int j)
            {
                if (i < gi0 || i >= gi1 || j < gj0 || j >= gj1) return false;
                int k = (j - gj0) * w + (i - gi0);
                return latIn[k] && latIn[k + 1] && latIn[k + w] && latIn[k + w + 1];
            }
            for (int j = gj0; j < gj1; j++)
                for (int i = gi0; i < gi1; i++)
                {
                    if (i >= ci0 && i < ci1 && j >= cj0 && j < cj1) continue;   // under the collar and the terrain
                    if (beyond != null && CellAllIn(i, j) && CellAllIn(i - 1, j) && CellAllIn(i + 1, j) && CellAllIn(i, j - 1) && CellAllIn(i, j + 1)) continue;
                    int a = Lat(i, j), b = Lat(i + 1, j), c = Lat(i + 1, j + 1), d = Lat(i, j + 1);
                    Tri(a, b, c); Tri(a, c, d);
                }

            // ── the collar: four trapezoids, each zipping the terrain's fine edge vertices to the coarse line opposite
            var inS = new List<int>(); var inN = new List<int>(); var inW = new List<int>(); var inE = new List<int>();
            for (int i = 0; i <= nx; i++) { inS.Add(Fine(X(i), y0)); inN.Add(Fine(X(i), y1)); }
            for (int j = 0; j <= ny; j++) { inW.Add(Fine(x0, Y(j))); inE.Add(Fine(x1, Y(j))); }
            var outS = new List<int>(); var outN = new List<int>(); var outW = new List<int>(); var outE = new List<int>();
            for (int i = ci0; i <= ci1; i++) { outS.Add(Lat(i, cj0)); outN.Add(Lat(i, cj1)); }
            for (int j = cj0; j <= cj1; j++) { outW.Add(Lat(ci0, j)); outE.Add(Lat(ci1, j)); }
            Zip(v, t, inS, outS, true); Zip(v, t, inN, outN, true); Zip(v, t, inW, outW, false); Zip(v, t, inE, outE, false);

            verts = v.ToArray();
            indices = t.ToArray();
        }

        /// <summary>A terrain with insets of its own (the sparse layout: insets in an outer).</summary>
        public static bool IsSparse(TerrainWorld world) => world.Insets.Count > 1 || (world.Insets.Count == 1 && !world.Insets[0].Whole);

        private static readonly ConditionalWeakTable<TerrainWorld, object> OuterOnlyWarned = new();

        /// <summary>⭐ <c>CE-5103</c> — a WHOLE drawn mesh of a terrain with insets (nothing in the map asks for one: it is drawn by chunk sets) draws the outer only, said once.</summary>
        private static void AddOuterGroundOnly(TerrainWorld world, List<Vector3> v, List<int> t, List<TerrainTriangleTag> g)
        {
            if (!OuterOnlyWarned.TryGetValue(world, out _))
            {
                OuterOnlyWarned.AddOrUpdate(world, world);
                Fdp.Core.Logging.FdpLog<TerrainWorld>.Warn($"[Terrain] '{world.Name}': a whole drawn mesh of a terrain with insets draws the outer only (CE-5103).");
            }
            if (world.Outer is not { } outer) return;
            var grid = outer.Grid; float cell = grid.CellSize; int nx = grid.Cols - 1, ny = grid.Rows - 1;
            var min = grid.Origin; var max = min + new Vector2(nx * cell, ny * cell);
            var excl = new GroundBins(world);
            for (int iy = 0; iy < ny; iy++)
                for (int ix = 0; ix < nx; ix++) AddGroundCell(world, min, max, cell, ix, iy, excl, v, t, g);
        }

        /// <summary>
        /// ⭐ <c>CE-5103</c> (DESIGN_Sparse_Terrain_Build §13) — what is drawn OUTSIDE chunk set <paramref name="set"/>'s chunks: for the outer (or the only) set, the apron round it;
        /// for an inset's set, its COLLAR — the inset's fine edge vertices zipped to the outer lattice line the outer set stops at (the apron's own rule), with a skirt
        /// down that line. Ground only; drawn, never baked.
        /// </summary>
        public static void BuildSetOutside(TerrainWorld world, int set, out Vector3[] verts, out int[] indices)
        {
            var ch = Chunks.For(world, set);
            if (ch.Collar is not { } col)
            {
                if (!IsSparse(world) || ch.Holes != null) { BuildApron(world, out verts, out indices); return; }
                verts = Array.Empty<Vector3>(); indices = Array.Empty<int>();   // insets with no outer: nothing round them
                return;
            }
            var (min, max, cell, nx, ny) = (ch.Min, ch.Max, ch.Cell, ch.Nx, ch.Ny);
            var v = new List<Vector3>(); var t = new List<int>(); var g = new List<TerrainTriangleTag>();
            float X(int i) => MathF.Min(min.X + i * cell, max.X);
            float Y(int j) => MathF.Min(min.Y + j * cell, max.Y);
            float Lx(int i) => col.Origin.X + i * col.Cell;
            float Ly(int j) => col.Origin.Y + j * col.Cell;
            int Add(float x, float y) { v.Add(new Vector3(x, y, world.GroundHeightAt(x, y))); return v.Count - 1; }
            var inS = new List<int>(); var inN = new List<int>(); var inW = new List<int>(); var inE = new List<int>();
            for (int i = 0; i <= nx; i++) { inS.Add(Add(X(i), min.Y)); inN.Add(Add(X(i), max.Y)); }
            for (int j = 0; j <= ny; j++) { inW.Add(Add(min.X, Y(j))); inE.Add(Add(max.X, Y(j))); }
            var outS = new List<int>(); var outN = new List<int>(); var outW = new List<int>(); var outE = new List<int>();
            for (int i = col.I0; i <= col.I1; i++) { outS.Add(Add(Lx(i), Ly(col.J0))); outN.Add(Add(Lx(i), Ly(col.J1))); }
            for (int j = col.J0; j <= col.J1; j++) { outW.Add(Add(Lx(col.I0), Ly(j))); outE.Add(Add(Lx(col.I1), Ly(j))); }
            Zip(v, t, inS, outS, true); Zip(v, t, inN, outN, true); Zip(v, t, inW, outW, false); Zip(v, t, inE, outE, false);
            float depth = 16f * col.Cell + 1f;   // the outer's coarsest level beside it
            for (int i = col.I0; i < col.I1; i++)
            {
                Skirt(world, new Vector2(Lx(i), Ly(col.J0)), new Vector2(Lx(i + 1), Ly(col.J0)), depth, v, t, g);
                Skirt(world, new Vector2(Lx(i), Ly(col.J1)), new Vector2(Lx(i + 1), Ly(col.J1)), depth, v, t, g);
            }
            for (int j = col.J0; j < col.J1; j++)
            {
                Skirt(world, new Vector2(Lx(col.I0), Ly(j)), new Vector2(Lx(col.I0), Ly(j + 1)), depth, v, t, g);
                Skirt(world, new Vector2(Lx(col.I1), Ly(j)), new Vector2(Lx(col.I1), Ly(j + 1)), depth, v, t, g);
            }
            verts = v.ToArray();
            indices = t.ToArray();
        }

        /// <summary>A triangle wound counter-clockwise seen from above (a degenerate one dropped).</summary>
        private static void UpTriangle(List<Vector3> v, List<int> t, int a, int b, int c)
        {
            float area = (v[b].X - v[a].X) * (v[c].Y - v[a].Y) - (v[c].X - v[a].X) * (v[b].Y - v[a].Y);
            if (MathF.Abs(area) < 1e-6f) return;
            if (area > 0f) { t.Add(a); t.Add(b); t.Add(c); } else { t.Add(a); t.Add(c); t.Add(b); }
        }

        /// <summary>Zips two lines of vertices running the same way (along x, or along y) into triangles — the apron's collar and an inset's (CE-5103).</summary>
        private static void Zip(List<Vector3> v, List<int> t, List<int> inner, List<int> outer, bool alongX)
        {
            float T(int vi, int first, int last) => alongX ? (v[vi].X - v[first].X) / (v[last].X - v[first].X) : (v[vi].Y - v[first].Y) / (v[last].Y - v[first].Y);
            int n = inner.Count, m = outer.Count, p = 0, q = 0;
            while (p < n - 1 || q < m - 1)
            {
                bool advanceInner = q >= m - 1 || (p < n - 1 && T(inner[p + 1], inner[0], inner[n - 1]) <= T(outer[q + 1], outer[0], outer[m - 1]));
                if (advanceInner) { UpTriangle(v, t, inner[p], inner[p + 1], outer[q]); p++; }
                else { UpTriangle(v, t, inner[p], outer[q + 1], outer[q]); q++; }
            }
        }

        private static void AddGround(TerrainWorld world, float cell, List<Vector3> v, List<int> t, List<TerrainTriangleTag> g)
        {
            var (min, max, cellSize, nx, ny) = GroundLayout(world, cell);
            cell = cellSize;
            // ⭐ CE-4363 — the solids, water and woods binned ONCE: scanning every prism per ground cell never finished on the scale
            //   terrain (7.5 M cells × 1 650 houses' prisms); the answers are the same predicates on a candidate superset
            var excl = new GroundBins(world);

            for (int iy = 0; iy < ny; iy++)
            {
                Fdp.Core.LoadProgress.Report();   // ⭐ CE-2417 — one per ground row (docs/DESIGN_Cluster_Load_Phase.md §12)
                for (int ix = 0; ix < nx; ix++) AddGroundCell(world, min, max, cell, ix, iy, excl, v, t, g);
            }
        }

        /// <summary>One ground cell's two triangles — the ONE place a ground cell is made. A solid over its CENTRE drops the cell; a buried volume or
        /// WATER (CE-6614) CLIPS it, so the dry part of a cell a shoreline crosses is kept.</summary>
        private static void AddGroundCell(TerrainWorld world, Vector2 min, Vector2 max, float cell, int ix, int iy, GroundBins excl,
                                          List<Vector3> v, List<int> t, List<TerrainTriangleTag>? g)
        {
            float x0 = min.X + (ix * cell), y0 = min.Y + (iy * cell);
            float x1 = MathF.Min(x0 + cell, max.X), y1 = MathF.Min(y0 + cell, max.Y);
            if (excl.Excluded(new Vector2((x0 + x1) * 0.5f, (y0 + y1) * 0.5f))) return;
            if (excl.WaterCoversCell(x0, y0, x1, y1)) return;   // ⭐ CE-3851 — wholly under water: no ground, and no clipping needed to say so

            var p00 = new Vector3(x0, y0, world.GroundHeightAt(x0, y0)); var p10 = new Vector3(x1, y0, world.GroundHeightAt(x1, y0));
            var p11 = new Vector3(x1, y1, world.GroundHeightAt(x1, y1)); var p01 = new Vector3(x0, y1, world.GroundHeightAt(x0, y1));
            // ⭐ CE-3599 (underground A7) — a cell over a BURIED volume is CLIPPED, not dropped: the part of each of its two triangles where the ground lies inside the volume (its footprint, between floor and ceiling) is cut away
            //   (the ground passing through a room or a tunnel mouth is no ground), the rest kept — a whole-cell drop would open a hole wider than the doorway. The SAME cut mechanism as the solids' and the water's.
            if (excl.CutsCell(x0, y0, x1, y1))
            {
                var tagC = g == null ? default : new TerrainTriangleTag(TerrainTriangleKind.Ground, excl.CellMaterial(p00, p10, p11, p01));
                excl.AddClipped(p00, p10, p11, v, t, g, tagC);
                excl.AddClipped(p00, p11, p01, v, t, g, tagC);
                return;
            }
            int b = v.Count;
            v.Add(p00); v.Add(p10); v.Add(p11); v.Add(p01);
            t.Add(b); t.Add(b + 1); t.Add(b + 2);
            t.Add(b); t.Add(b + 2); t.Add(b + 3);
            if (g == null) return;
            var tag = new TerrainTriangleTag(TerrainTriangleKind.Ground, excl.CellMaterial(p00, p10, p11, p01));
            g.Add(tag); g.Add(tag);
        }

        /// <summary>The material tag of ground under a forest surface.</summary>
        public const string ForestMaterial = "forest";

        /// <summary>⭐ CE-13133 — the material tag of ground under a <c>paved</c> surface (a runway).</summary>
        public const string PavedMaterial = "paved";

        /// <summary>⭐ CE-11111 (G-39) — the ground-material prefix of dug soil: <c>soil-1</c> … <c>soil-4</c> = a quarter … all of the way from grass to bare soil (the 3-D layer blends the colour by it).</summary>
        public const string SoilMaterialPrefix = "soil-";

        /// <summary>The soil material of a soil value (<see cref="GroundPatches.SoilOf"/>), or null when it is too little to show (below 32).</summary>
        public static string? SoilMaterialOf(byte soil) => soil < 32 ? null : soil < 96 ? "soil-1" : soil < 160 ? "soil-2" : soil < 224 ? "soil-3" : "soil-4";

        /// <summary>
        /// ⭐ CE-4363 — what the ground mesh asks per cell, answered from bins: a cell is cut where a SOLID prism (a block building; a wall
        /// panel never — Buildings 5d) or water covers its centre, and tagged forest under a forest surface. Each polygon is filed in every
        /// bin its box touches, so a point's bin holds every polygon that can contain it.
        /// </summary>
        private sealed class GroundBins
        {
            /// <summary>
            /// ⭐ <c>CE-5056</c> — a prism that starts ABOVE the ground (base more than <see cref="TerrainWorld.StepHeight"/> over the ground at its footprint's
            /// centre — a pitched roof's cap at the eaves) is OVERHEAD: it takes no ground away, the rule <c>SurfaceZ</c> already applies to a point (Terrain
            /// World §6, "an overhead piece does not take the ground away"). 📐 It used to: every capped house (village-street, Stechovice) lost the ground under
            /// it AND, the grid's cells being coarse, a strip outside its walls — a door's threshold over a hole in the navmesh, no path in (25 doors of
            /// village-street, both doors of each such house).
            /// </summary>
            private static bool Overhead(TerrainWorld world, TerrainPrism prism)
            {
                var c = (prism.Min + prism.Max) * 0.5f;
                return prism.BaseZ > world.GroundHeightAt(c.X, c.Y) + TerrainWorld.StepHeight;
            }

            private const float Bin = 32f;
            private readonly Vector2 _min;
            private readonly int _nx, _ny;
            private readonly List<int>?[] _cut, _forest;
            private readonly List<int>?[]? _paved;   // ⭐ CE-13133 — null when the world has no runway: no cost per cell
            private readonly List<(Vector2 Min, Vector2 Max, IReadOnlyList<Vector2> Poly)> _cutPolys = new(), _forestPolys = new(), _pavedPolys = new();
            private readonly TerrainWater _water;   // ⭐ CE-4695 — the ONE water index (it was a second copy of these bins)

            private readonly GroundSoil? _soil;
            private readonly List<(Vector2 Min, Vector2 Max, IReadOnlyList<Vector2> Poly)> _waterPolys = new();   // ⭐ CE-6614
            private Vector2[][] _waterTris = Array.Empty<Vector2[]>();                                             // ⭐ CE-3840 — each water triangle, CCW
            private Vector2[] _waterTriMin = Array.Empty<Vector2>(), _waterTriMax = Array.Empty<Vector2>();
            // ⭐⭐ CE-5119 — a bin's triangle list is made ON ITS FIRST ASK (only a cell the clip reaches asks: shores, buried volumes). ⛔ Filed up front, a sea's
            //   triangles filled a list in EVERY bin of the map: on a 40 km sea 1.57 M lists a world, four worlds, ~400 MB live.
            private List<int>?[]? _waterBins;
            // ⭐⭐ CE-3851 — the water polygons' EDGES, binned. 📌 Binning the fan TRIANGLES (CE-3840) was not enough: PolygonMath.Triangulate ear-clips a big
            //   ring into long slivers whose boxes overlap hugely — measured on coast, the sea's 200 triangles' boxes sum to ×40.5 the polygon's own box (one
            //   covers 1.42 km², nearly the whole sea) — so EVERY bin held nearly every sliver and a cell far from any shore still subtracted the whole fan.
            //   ⇒ coast's navmesh load stayed 21.8 s → 119.7 s for both layers, the gather ×86 (backend's CE-3851 probe).
            // ⭐ The edges answer the only question that matters per cell: does a SHORELINE cross it? A cell no edge crosses is wholly wet or wholly dry, and
            //   one point test settles which — no subtraction at all. Only the few cells a shoreline really crosses reach the clip.
            private Vector2[] _edgeA = Array.Empty<Vector2>(), _edgeB = Array.Empty<Vector2>();
            private List<int>?[]? _edgeBins;                                                                      // bin → the triangles whose box touches it
            [ThreadStatic] private static List<int>? _waterNear;                                                   // the per-call candidate list (bake time, one per thread)
            // ⭐ CE-3849 (backend, cross-lane) — the dedupe stamps are PER THREAD: one GroundBins is shared by the parallel tile gather, and instance stamps raced
            //   (a triangle stamped by another thread's call was skipped ⇒ the ground cut differed run to run: tile keys of two identical bakes disagreed)
            [ThreadStatic] private static int[]? _waterStamp; [ThreadStatic] private static int _waterGen;
            private readonly BuriedVolume[] _volumes;   // ⭐ CE-3599 — the buried volumes (a short list: a cell asks by its box)
            private readonly Vector2[][][] _volumeTris;   // each volume's footprint triangulated, every triangle counter-clockwise
            private readonly (Vector2 Min, Vector2 Max)[][] _volumeTriBoxes;   // ⭐ CE-5096 — each footprint triangle's box (AddClipped skips the ones that miss a piece)

            public GroundBins(TerrainWorld world)
            {
                // ⭐⭐ CE-6614 (R-4438) — the ground is cut at the WATER'S EDGE, not dropped by the cell whose centre is wet. The CUT is CE-3599's one
                //   mechanism (SubtractBand, with no floor and no ceiling so the whole wet part goes); ⭐⭐ the LOOKUP is binned, exactly as CE-4363 binned
                //   the cut polygons — 📌 CE-3840: binning it per POLYGON is not enough. coast's sea is ONE ring of thousands of vertices whose box covers
                //   half the map, so "does this cell meet the water" was true for every cell in that box and each one then subtracted the WHOLE ring:
                //   the vehicle bake went 11.0 s → 167.6 s and the tile gather 15.6 s → 1 428 s (backend's V-0 probe). ⇒ the water's footprint TRIANGLES
                //   are filed individually, and a cell subtracts only the few whose box it meets.
                _volumes = new BuriedVolume[world.Buried.Count];
                _volumeTris = new Vector2[_volumes.Length][][];
                _volumeTriBoxes = new (Vector2, Vector2)[_volumes.Length][];
                for (int i = 0; i < _volumes.Length; i++)
                {
                    _volumes[i] = world.Buried[i];
                    var f = _volumes[i].Footprint; var idx = PolygonMath.Triangulate(f);
                    var tris = new Vector2[idx.Length / 3][];
                    for (int k = 0; k < tris.Length; k++)
                    {
                        var a = f[idx[3 * k]]; var b = f[idx[3 * k + 1]]; var c = f[idx[3 * k + 2]];
                        tris[k] = ((b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X)) >= 0f ? new[] { a, b, c } : new[] { a, c, b };
                    }
                    _volumeTris[i] = tris;
                    var bx = new (Vector2, Vector2)[tris.Length];
                    for (int k = 0; k < tris.Length; k++) bx[k] = (Vector2.Min(tris[k][0], Vector2.Min(tris[k][1], tris[k][2])), Vector2.Max(tris[k][0], Vector2.Max(tris[k][1], tris[k][2])));
                    _volumeTriBoxes[i] = bx;
                }
                _soil = GroundSoil.Of(world);   // ⭐ CE-11111 — null when nothing is dug: no cost per cell
                foreach (var prism in world.Prisms)
                    if (prism.Panel < 0 && !prism.DrawnByEntity && !Overhead(world, prism)) _cutPolys.Add((prism.Min, prism.Max, prism.Footprint));   // ⭐ CE-4656 — no hole under a self-drawn entity
                foreach (var s in world.Surfaces)
                {
                    if (s.Type == TerrainSurfaceType.Water) _waterPolys.Add((s.Min, s.Max, s.Polygon));   // ⭐ CE-6614 — CUT at its edge (binned below), ⛔ never dropped by the centre
                    else if (s.Type == TerrainSurfaceType.Forest) _forestPolys.Add((s.Min, s.Max, s.Polygon));
                    else if (s.Type == TerrainSurfaceType.Paved) _pavedPolys.Add((s.Min, s.Max, s.Polygon));
                }
                var lo = world.BoundsMin; var hi = world.BoundsMax;
                foreach (var (a, b, _) in _cutPolys) { lo = Vector2.Min(lo, a); hi = Vector2.Max(hi, b); }
                foreach (var (a, b, _) in _forestPolys) { lo = Vector2.Min(lo, a); hi = Vector2.Max(hi, b); }
                foreach (var (a, b, _) in _pavedPolys) { lo = Vector2.Min(lo, a); hi = Vector2.Max(hi, b); }
                foreach (var (a, b, _) in _waterPolys) { lo = Vector2.Min(lo, a); hi = Vector2.Max(hi, b); }   // ⭐ CE-6614 — water is no longer in _cutPolys, so its box must still size the grid
                _min = lo;
                _nx = Math.Max(1, (int)MathF.Ceiling((hi.X - lo.X) / Bin) + 1);
                _ny = Math.Max(1, (int)MathF.Ceiling((hi.Y - lo.Y) / Bin) + 1);
                _cut = File(_cutPolys);
                _forest = File(_forestPolys);
                _paved = _pavedPolys.Count > 0 ? File(_pavedPolys) : null;
                _water = TerrainWater.Of(world);
                FileWaterTriangles();   // ⭐ CE-3840 — after the bin grid exists
            }

            /// <summary>
            /// ⭐⭐ <c>CE-3840</c> — every water polygon's footprint triangulated ONCE and each triangle filed in the bins its own box touches, so a ground cell
            /// subtracts only the handful of triangles near it. ⛔ Filing the POLYGON (as <see cref="File"/> does) is useless for a sea: one ring's box is the map.
            /// </summary>
            private void FileWaterTriangles()
            {
                if (_waterPolys.Count == 0) { _waterTris = Array.Empty<Vector2[]>(); _waterTriMin = Array.Empty<Vector2>(); _waterTriMax = Array.Empty<Vector2>(); return; }
                var tris = new List<Vector2[]>(); var mins = new List<Vector2>(); var maxs = new List<Vector2>();
                foreach (var (_, _, poly) in _waterPolys)
                {
                    if (poly.Count < 3) continue;
                    var ring = new Vector2[poly.Count];
                    for (int k = 0; k < ring.Length; k++) ring[k] = poly[k];
                    var idx = PolygonMath.Triangulate(ring);
                    for (int k = 0; k + 2 < idx.Length; k += 3)
                    {
                        var a = ring[idx[k]]; var b = ring[idx[k + 1]]; var c = ring[idx[k + 2]];
                        var tri = ((b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X)) >= 0f ? new[] { a, b, c } : new[] { a, c, b };
                        tris.Add(tri);
                        mins.Add(Vector2.Min(a, Vector2.Min(b, c)));
                        maxs.Add(Vector2.Max(a, Vector2.Max(b, c)));
                    }
                }
                _waterTris = tris.ToArray(); _waterTriMin = mins.ToArray(); _waterTriMax = maxs.ToArray();
                var ea = new List<Vector2>(); var eb = new List<Vector2>();
                foreach (var (_, _, poly) in _waterPolys)
                    for (int k = 0; k < poly.Count; k++) { ea.Add(poly[k]); eb.Add(poly[(k + 1) % poly.Count]); }
                _edgeA = ea.ToArray(); _edgeB = eb.ToArray();
                _edgeBins = new List<int>?[_nx * _ny];
                for (int i = 0; i < _edgeA.Length; i++)
                {
                    var lo2 = Vector2.Min(_edgeA[i], _edgeB[i]); var hi2 = Vector2.Max(_edgeA[i], _edgeB[i]);
                    int ex0 = Col(lo2.X), ex1 = Col(hi2.X), ey0 = Row(lo2.Y), ey1 = Row(hi2.Y);
                    for (int y = ey0; y <= ey1; y++)
                        for (int x = ex0; x <= ex1; x++)
                            (_edgeBins[y * _nx + x] ??= new List<int>()).Add(i);
                }
                _waterBins = new List<int>?[_nx * _ny];
            }

            private static readonly List<int> s_noTriangles = new();

            /// <summary>The water triangles whose box touches bin (<paramref name="x"/>, <paramref name="y"/>), in triangle order; made once, published atomically
            /// (the parallel gather shares this index: two threads make the same list, one wins).</summary>
            private List<int> WaterBin(int x, int y)
            {
                ref var slot = ref _waterBins![y * _nx + x];
                if (System.Threading.Volatile.Read(ref slot) is { } made) return made;
                List<int>? list = null;
                for (int i = 0; i < _waterTris.Length; i++)
                    if (x >= Col(_waterTriMin[i].X) && x <= Col(_waterTriMax[i].X) && y >= Row(_waterTriMin[i].Y) && y <= Row(_waterTriMax[i].Y))
                        (list ??= new List<int>()).Add(i);
                return System.Threading.Interlocked.CompareExchange(ref slot, list ?? s_noTriangles, null) ?? list ?? s_noTriangles;
            }

            /// <summary>⭐⭐ CE-3851 — does a water polygon's EDGE meet the box (x0,y0)-(x1,y1)? Only then can the box be part wet and part dry.</summary>
            private bool AWaterEdgeCrosses(float x0, float y0, float x1, float y1)
            {
                if (_edgeBins == null || _edgeA.Length == 0) return false;
                int cx0 = Col(x0), cx1 = Col(x1), ry0 = Row(y0), ry1 = Row(y1);
                for (int y = ry0; y <= ry1; y++)
                    for (int x = cx0; x <= cx1; x++)
                    {
                        var bin = _edgeBins[y * _nx + x];
                        if (bin == null) continue;
                        foreach (int i in bin)
                        {
                            var lo2 = Vector2.Min(_edgeA[i], _edgeB[i]); var hi2 = Vector2.Max(_edgeA[i], _edgeB[i]);
                            if (x1 >= lo2.X && x0 <= hi2.X && y1 >= lo2.Y && y0 <= hi2.Y) return true;
                        }
                    }
                return false;
            }

            /// <summary>
            /// ⭐⭐ <c>CE-3851</c> — is the whole cell UNDER WATER? True when no shoreline crosses it and its centre is wet ⇒ it has no ground at all and is
            /// dropped without any clipping. ⛔ This is NOT the old centre rule (CE-6614): a cell a shoreline DOES cross never answers true here — it goes to
            /// the clip and keeps its dry part. The centre is consulted only once the edges have said the cell is all of one kind.
            /// </summary>
            public bool WaterCoversCell(float x0, float y0, float x1, float y1)
                => _edgeA.Length != 0 && !AWaterEdgeCrosses(x0, y0, x1, y1) && _water.InPolygon(new Vector2((x0 + x1) * 0.5f, (y0 + y1) * 0.5f));   // merge: a POLYGON's interior — ⛔ not InWater, which also answers the outer sea (no edges ⇒ a shore cell would be dropped whole)

            /// <summary>⭐ CE-3840 — the water triangles whose box meets (x0,y0)-(x1,y1), gathered from the bins (each at most once). Returns the count written into <paramref name="into"/>.</summary>
            private int WaterTrianglesNear(float x0, float y0, float x1, float y1, List<int> into)
            {
                into.Clear();
                if (_waterBins == null) return 0;
                int cx0 = Col(x0), cx1 = Col(x1), ry0 = Row(y0), ry1 = Row(y1);
                if (_waterStamp == null || _waterStamp.Length < _waterTris.Length) _waterStamp = new int[Math.Max(_waterTris.Length, 2 * (_waterStamp?.Length ?? 0))];
                unchecked { if (++_waterGen == 0) { Array.Clear(_waterStamp); _waterGen = 1; } }   // per thread, across every GroundBins: a stamp equals the gen only if THIS call set it
                for (int y = ry0; y <= ry1; y++)
                    for (int x = cx0; x <= cx1; x++)
                    {
                        foreach (int i in WaterBin(x, y))
                        {
                            if (_waterStamp[i] == _waterGen) continue;
                            _waterStamp[i] = _waterGen;
                            if (x1 > _waterTriMin[i].X && x0 < _waterTriMax[i].X && y1 > _waterTriMin[i].Y && y0 < _waterTriMax[i].Y) into.Add(i);
                        }
                    }
                return into.Count;
            }

            private List<int>?[] File(List<(Vector2 Min, Vector2 Max, IReadOnlyList<Vector2> Poly)> polys)
            {
                var bins = new List<int>?[_nx * _ny];
                for (int i = 0; i < polys.Count; i++)
                {
                    int x0 = Col(polys[i].Min.X), x1 = Col(polys[i].Max.X), y0 = Row(polys[i].Min.Y), y1 = Row(polys[i].Max.Y);
                    for (int y = y0; y <= y1; y++)
                        for (int x = x0; x <= x1; x++)
                            (bins[y * _nx + x] ??= new List<int>()).Add(i);
                }
                return bins;
            }

            private int Col(float x) => Math.Clamp((int)MathF.Floor((x - _min.X) / Bin), 0, _nx - 1);
            private int Row(float y) => Math.Clamp((int)MathF.Floor((y - _min.Y) / Bin), 0, _ny - 1);

            private static bool Any(List<int>? bin, List<(Vector2 Min, Vector2 Max, IReadOnlyList<Vector2> Poly)> polys, Vector2 p)
            {
                if (bin == null) return false;
                foreach (int i in bin)
                    if (InBox(p, polys[i].Min, polys[i].Max) && PolygonMath.Contains(polys[i].Poly, p)) return true;
                return false;
            }

            public bool Excluded(Vector2 p) => Any(_cut[Row(p.Y) * _nx + Col(p.X)], _cutPolys, p);
            public bool InForest(Vector2 p) => Any(_forest[Row(p.Y) * _nx + Col(p.X)], _forestPolys, p);

            /// <summary>⭐ CE-11111 (G-39) — the ground's material at <paramref name="p"/>: dug soil (<see cref="SoilMaterialOf"/>) where the ground was dug, else forest floor under a forest surface, else plain (null).</summary>
            public string? GroundMaterialAt(Vector2 p)
            {
                if (_soil != null && SoilMaterialOf(_soil.At(p.X, p.Y)) is { } soil) return soil;
                if (_paved != null && Any(_paved[Row(p.Y) * _nx + Col(p.X)], _pavedPolys, p)) return PavedMaterial;   // ⭐ CE-13133
                return InForest(p) ? ForestMaterial : null;
            }
            /// <summary>
            /// ⭐ CE-6574 — a ground cell's material: <see cref="GroundMaterialAt"/> at its centre; a STEEP cell (a cut face — a V's side, over 56° across the cell) whose centre is off the dug mask takes the dug soil of its
            /// most-dug corner, so no cut face of a trench that runs off the grid is left untagged (📐 the trench-move frame: every other wall triangle stayed white).
            /// </summary>
            public string? CellMaterial(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                var material = GroundMaterialAt(new Vector2((a.X + c.X) * 0.5f, (a.Y + c.Y) * 0.5f));
                if (_soil == null || (material != null && material.StartsWith(SoilMaterialPrefix, StringComparison.Ordinal))) return material;
                float rise = MathF.Max(MathF.Max(a.Z, b.Z), MathF.Max(c.Z, d.Z)) - MathF.Min(MathF.Min(a.Z, b.Z), MathF.Min(c.Z, d.Z));
                if (rise < 1.5f * MathF.Max(c.X - a.X, c.Y - a.Y)) return material;
                byte dug = Math.Max(Math.Max(_soil.At(a.X, a.Y), _soil.At(b.X, b.Y)), Math.Max(_soil.At(c.X, c.Y), _soil.At(d.X, d.Y)));
                return SoilMaterialOf(dug) ?? material;
            }
            /// <summary>⭐ CE-3599 — does a buried volume's box overlap the cell (x0, y0)–(x1, y1)? No volumes ⇒ false at the cost of one comparison.</summary>
            public bool CutsCell(float x0, float y0, float x1, float y1)
            {
                // ⭐ CE-5096 (zones: a water BOX admitted every cell of a meandering river) — merged into drone's binned lookup (CE-3840) below, which asks the water
                //   per footprint triangle, never by the body's box; the buried volumes (a short list) keep their box test.
                for (int i = 0; i < _volumes.Length; i++)   // merge (backend): drone's binned water is not in _volumes, so every entry is a buried volume
                    if (x1 > _volumes[i].Min.X && x0 < _volumes[i].Max.X && y1 > _volumes[i].Min.Y && y0 < _volumes[i].Max.Y) return true;
                // ⭐ CE-6614 / CE-3851 — water CLIPS only where a shoreline crosses the cell; wholly wet cells are dropped by WaterCoversCell and wholly dry
                //   ones are kept untouched, so the fan is subtracted for the few cells on the bank alone.
                //   ⭐ CE-5098 (backend; merged at the coordinator with CE-3851) — and the OUTER SEA, which has no polygon and so no edge
                return AWaterEdgeCrosses(x0, y0, x1, y1)
                    || _water.SeaOverlaps(new Vector2(x0, y0), new Vector2(x1, y1), out _);
            }

            /// <summary>
            /// ⭐ CE-3599 — adds the ground triangle <paramref name="a"/>, <paramref name="b"/>, <paramref name="c"/> (counter-clockwise from above, planar) MINUS every buried volume's footprint where the triangle's plane lies between the
            /// volume's floor and ceiling: convex pieces are split off the triangle (outside the footprint's triangle; inside it but above the ceiling or below the floor) and fanned into the soup. Allocates only for a cell a volume touches.
            /// </summary>
            public void AddClipped(Vector3 a, Vector3 b, Vector3 c, List<Vector3> v, List<int> t, List<TerrainTriangleTag>? g, TerrainTriangleTag tag)
            {
                // ⭐ the warm-load gather, step 2 (DESIGN_Sparse_Terrain_Build §20) — every list the clip makes is RENTED from this thread's pool and handed back at the end
                //   (nothing the clip makes outlives the call: its corners are copied into v); ⛔ before, each clipped cell allocated its pieces, every SubtractBand step,
                //   every ClipBy result and a closure per edge (📐 sparse-land-mini: ≈ 1.66 GB per warm load). Same lists, same order, same arithmetic ⇒ same soup.
                var pool = ClipPool.Mine;
                long mark = pool.Mark();
                try { AddClippedPooled(a, b, c, v, t, g, tag, pool); }
                finally { pool.Release(mark); }
            }

            private void AddClippedPooled(Vector3 a, Vector3 b, Vector3 c, List<Vector3> v, List<int> t, List<TerrainTriangleTag>? g, TerrainTriangleTag tag, ClipPool pool)
            {
                var pieces = pool.Set();
                var first = pool.Poly(); first.Add(a); first.Add(b); first.Add(c);
                pieces.Add(first);
                for (int vi = 0; vi < _volumes.Length; vi++)
                {
                    var vol = _volumes[vi];
                    var next = pool.Set();
                    foreach (var piece in pieces)
                    {
                        var min = new Vector2(float.MaxValue); var max = new Vector2(float.MinValue);
                        foreach (var q in piece) { min = Vector2.Min(min, new Vector2(q.X, q.Y)); max = Vector2.Max(max, new Vector2(q.X, q.Y)); }
                        if (max.X <= vol.Min.X || min.X >= vol.Max.X || max.Y <= vol.Min.Y || min.Y >= vol.Max.Y) { next.Add(piece); continue; }
                        // the footprint's triangles are disjoint: subtract each in turn from what is left of the piece
                        var rest = pool.Set(); rest.Add(piece);
                        var boxes = _volumeTriBoxes[vi];
                        var tris = _volumeTris[vi];
                        for (int ti = 0; ti < tris.Length; ti++)
                        {
                            // ⭐ CE-5096 (measured: a river tile's gather 333 ms, a dry tile's 1-2 ms) — a footprint triangle whose box misses the piece removes NOTHING:
                            //   skip it. Subtracting it anyway split the piece along its edge lines for nothing, hundreds of times per cell along a long river.
                            var (bmn, bmx) = boxes[ti];
                            if (bmx.X <= min.X || bmn.X >= max.X || bmx.Y <= min.Y || bmn.Y >= max.Y) continue;
                            var tri = tris[ti];
                            var after = pool.Set();
                            foreach (var r in rest) SubtractBand(r, tri, vol.FloorZ, vol.CeilingZ, after, pool);
                            rest = after;
                        }
                        next.AddRange(rest);
                    }
                    pieces = next;
                }
                // ⭐ CE-6614 / CE-3840 — then the WATER, with no floor and no ceiling so the whole wet part goes; only the triangles whose box meets this one
                if (_waterTris.Length > 0)
                {
                    var box0 = new Vector2(float.MaxValue); var box1 = new Vector2(float.MinValue);
                    box0 = Vector2.Min(box0, new Vector2(a.X, a.Y)); box1 = Vector2.Max(box1, new Vector2(a.X, a.Y));   // ⭐ the warm-load gather: no array per call
                    box0 = Vector2.Min(box0, new Vector2(b.X, b.Y)); box1 = Vector2.Max(box1, new Vector2(b.X, b.Y));
                    box0 = Vector2.Min(box0, new Vector2(c.X, c.Y)); box1 = Vector2.Max(box1, new Vector2(c.X, c.Y));
                    var near = _waterNear ??= new List<int>();
                    if (WaterTrianglesNear(box0.X, box0.Y, box1.X, box1.Y, near) > 0)
                    {
                        var next = pool.Set();
                        foreach (var piece0 in pieces)
                        {
                            var rest = pool.Set(); rest.Add(piece0);
                            foreach (int wi in near)
                            {
                                var after = pool.Set();
                                foreach (var r in rest) SubtractBand(r, _waterTris[wi], NoFloorZ, NoCeilingZ, after, pool);
                                rest = after;
                                if (rest.Count == 0) break;
                            }
                            next.AddRange(rest);
                        }
                        pieces = next;
                    }
                }
                foreach (var raw in pieces)
                {
                    var piece = AboveSea(Merged(raw, pool), pool);   // ⭐ CE-3714 — near-equal corners merged · ⭐ CE-5098 — the outer sea has no polygon: its wet part is what lies below its level
                    if (piece.Count < 3) continue;
                    float area = 0f; for (int i = 1; i + 1 < piece.Count; i++) area += (piece[i].X - piece[0].X) * (piece[i + 1].Y - piece[0].Y) - (piece[i + 1].X - piece[0].X) * (piece[i].Y - piece[0].Y);
                    if (MathF.Abs(area) < 1e-6f) continue;
                    int b0 = v.Count; foreach (var q in piece) v.Add(q);
                    for (int i = 1; i + 1 < piece.Count; i++)
                    {
                        // ⭐ CE-3714 — a fan triangle with no area (two corners the same) is skipped: Recast still rasterises such a sliver, and one left at the
                        //   ground's height inside a buried volume put a hairline ceiling over the post's stair (no route, at most positions off the origin)
                        float tri = (piece[i].X - piece[0].X) * (piece[i + 1].Y - piece[0].Y) - (piece[i + 1].X - piece[0].X) * (piece[i].Y - piece[0].Y);
                        if (MathF.Abs(tri) < MinFanArea2) continue;
                        t.Add(b0); t.Add(b0 + i); t.Add(b0 + i + 1); g?.Add(tag);
                    }
                }
            }

            private List<Vector3> AboveSea(List<Vector3> piece, ClipPool pool)
            {
                var min = new Vector2(float.MaxValue); var max = new Vector2(float.MinValue);
                for (int i = 0; i < piece.Count; i++) { var q = piece[i]; min = Vector2.Min(min, new Vector2(q.X, q.Y)); max = Vector2.Max(max, new Vector2(q.X, q.Y)); }
                return piece.Count >= 3 && _water.SeaOverlaps(min, max, out float level) ? ClipBy(piece, new Over(level), pool) : piece;   // pt.Z − level, as its lambda was (pooled)
            }

            /// <summary>Appends to <paramref name="into"/> what remains of the convex 3-D polygon <paramref name="p"/> after removing (the counter-clockwise 2-D triangle <paramref name="tri"/> ∩ the band floor ≤ z ≤ ceiling).</summary>
            private static void SubtractBand(List<Vector3> p, Vector2[] tri, float floor, float ceiling, List<List<Vector3>> into, ClipPool pool)
            {
                var inside = p;
                for (int e = 0; e < 3; e++)
                {
                    var q0 = tri[e]; var q1 = tri[(e + 1) % 3];
                    var outside = ClipBy(inside, new RightOf(q0, q1), pool);   // right of the edge = outside the triangle
                    if (outside.Count >= 3) into.Add(outside);
                    inside = ClipBy(inside, new LeftOf(q0, q1), pool);
                    if (inside.Count < 3) return;
                }
                var low = ClipBy(inside, new Under(floor), pool);       // under the floor: kept
                if (low.Count >= 3) into.Add(low);
                var high = ClipBy(inside, new Over(ceiling), pool);    // over the ceiling: kept
                if (high.Count >= 3) into.Add(high);
            }

            /// <summary>⭐ CE-6614 — a water volume's floor and ceiling: finite sentinels far outside any terrain's height, so SubtractBand keeps
            /// NOTHING of a wet piece (no ±infinity, which would put a NaN through the clip's edge interpolation).</summary>
            private const float NoFloorZ = -1e6f, NoCeilingZ = 1e6f;

            /// <summary>Twice the smallest fan triangle area kept (m²): a clip's sliver below it (0.5 cm²) is no surface.</summary>
            private const float MinFanArea2 = 1e-4f;

            /// <summary>⭐ CE-3714 — <paramref name="p"/> with consecutive corners closer than 1 mm merged (the closing pair included).</summary>
            private static List<Vector3> Merged(List<Vector3> p, ClipPool pool)
            {
                const float Eps2 = 1e-6f;
                bool any = false;
                for (int i = 0; i < p.Count && !any; i++) any = Vector2.DistanceSquared(new Vector2(p[i].X, p[i].Y), new Vector2(p[(i + 1) % p.Count].X, p[(i + 1) % p.Count].Y)) < Eps2;
                if (!any) return p;
                var r = pool.Poly();
                foreach (var q in p)
                    if (r.Count == 0 || Vector2.DistanceSquared(new Vector2(r[^1].X, r[^1].Y), new Vector2(q.X, q.Y)) >= Eps2) r.Add(q);
                while (r.Count > 1 && Vector2.DistanceSquared(new Vector2(r[0].X, r[0].Y), new Vector2(r[^1].X, r[^1].Y)) < Eps2) r.RemoveAt(r.Count - 1);
                return r;
            }

            /// <summary>The part of the convex polygon where <paramref name="f"/> ≥ 0 (Sutherland–Hodgman against one half-plane; f is linear).
            /// ⭐ CE-3714 — an edge is cut only on a STRICT sign change: a corner exactly ON the line is kept once (it used to be added again as the
            /// "crossing" at t = 0 — a duplicate corner, so a zero-area fan triangle).</summary>
            private static List<Vector3> ClipBy<TF>(List<Vector3> poly, TF f, ClipPool pool) where TF : struct, IClipSide
            {
                var r = pool.Poly();
                for (int i = 0; i < poly.Count; i++)
                {
                    var a = poly[i]; var b = poly[(i + 1) % poly.Count]; float fa = f.At(a), fb = f.At(b);
                    if (fa >= 0f) r.Add(a);
                    if ((fa > 0f && fb < 0f) || (fa < 0f && fb > 0f)) r.Add(Vector3.Lerp(a, b, fa / (fa - fb)));
                }
                return r;
            }

            // the clip's half-planes as structs (no closure per edge) — each the very expression its lambda was, so the soup is bit-identical
            private interface IClipSide { float At(Vector3 pt); }
            private readonly struct RightOf : IClipSide
            {
                private readonly Vector2 q0, q1;
                public RightOf(Vector2 a, Vector2 b) { q0 = a; q1 = b; }
                public float At(Vector3 pt) => -((q1.X - q0.X) * (pt.Y - q0.Y) - (q1.Y - q0.Y) * (pt.X - q0.X));
            }
            private readonly struct LeftOf : IClipSide
            {
                private readonly Vector2 q0, q1;
                public LeftOf(Vector2 a, Vector2 b) { q0 = a; q1 = b; }
                public float At(Vector3 pt) => (q1.X - q0.X) * (pt.Y - q0.Y) - (q1.Y - q0.Y) * (pt.X - q0.X);
            }
            private readonly struct Under : IClipSide
            {
                private readonly float floor;
                public Under(float f) => floor = f;
                public float At(Vector3 pt) => floor - pt.Z;
            }
            private readonly struct Over : IClipSide
            {
                private readonly float ceiling;
                public Over(float c) => ceiling = c;
                public float At(Vector3 pt) => pt.Z - ceiling;
            }

            /// <summary>One thread's lists for the clip: rented in order, all handed back at once (<see cref="Release"/> to a <see cref="Mark"/>); grown, never shrunk.</summary>
            private sealed class ClipPool
            {
                [ThreadStatic] private static ClipPool? _mine;
                public static ClipPool Mine => _mine ??= new ClipPool();
                private readonly List<List<Vector3>> _polys = new();
                private readonly List<List<List<Vector3>>> _sets = new();
                private int _polyUsed, _setUsed;
                public long Mark() => ((long)_polyUsed << 32) | (uint)_setUsed;
                public void Release(long mark) { _polyUsed = (int)(mark >> 32); _setUsed = (int)(uint)mark; }
                public List<Vector3> Poly()
                {
                    if (_polyUsed == _polys.Count) _polys.Add(new List<Vector3>(8));
                    var l = _polys[_polyUsed++]; l.Clear(); return l;
                }
                public List<List<Vector3>> Set()
                {
                    if (_setUsed == _sets.Count) _sets.Add(new List<List<Vector3>>(4));
                    var l = _sets[_setUsed++]; l.Clear(); return l;
                }
            }

            /// <summary>⭐ CE-3423 L-3 — under water only (a coarse level cuts nothing else).</summary>
            public bool InWater(Vector2 p) => _water.Contains(p);
        }

        /// <summary>
        /// ⭐ <c>CE-1165</c> (civilian U-4, docs/DESIGN_Civilians_And_Crowd_Control.md §8 U4-b) — a prism of a material that lets sight through
        /// AND does not block movement (a tear-gas or smoke cloud's obstacle, B1-c) is a VOLUME, not a solid: it is left out of the mesh — so
        /// it neither renders as a block nor enters the navmesh (it blocks nothing) — and its own layer draws it. Sight still reads the
        /// prism itself. ⚠ Every built-in see-through material today (glass, hedge, chain-link fence) blocks movement, so none is affected.
        /// </summary>
        public static bool IsVolumeEffect(TerrainPrism prism) => prism.Material is { SightTransmittance: > 0f, BlocksMovement: false, CatchesFlyers: false };   // ⭐ CE-13021 (NR-1) — a net is DRAWN: a catcher is never a cloud

        /// <summary>⭐ <c>CE-8309</c> — whether <paramref name="prism"/> is in the SOLID soup (the navmesh's): everything but a volume effect — a self-drawn
        /// entity (a parked car) included. ⚠ Not <see cref="IsDrawn"/>, which is the DRAWN soup's test.</summary>
        public static bool IsSolid(TerrainPrism prism) => !IsVolumeEffect(prism);

        /// <summary>⭐ CE-4656 — the ONE test of whether the terrain mesh draws <paramref name="prism"/>: not a volume effect, and not a baked entity that draws itself.</summary>
        public static bool IsDrawn(TerrainPrism prism) => (!IsVolumeEffect(prism) || IsRoofOfBranches(prism)) && !prism.DrawnByEntity;

        /// <summary>⭐ <c>CE-13060</c> (ui; a cross-lane edit — Trench_Fighting §14 VS-5) — a foxhole's thin roof (<see cref="DitchPresets.DugoutRoofMaterial"/>: sight 0.1, blocks no movement) passes <see cref="IsVolumeEffect"/> — so it is out of the
        /// navmesh soup (the boards under it stay walkable, as designed) — but it is NOT a cloud: it is a roof, and the map must show it. 📐 Found drawing the earthworks: the roof was in no mesh and in no layer, so a roofed foxhole drew OPEN.</summary>
        public static bool IsRoofOfBranches(TerrainPrism prism) => prism.Material?.Name == DitchPresets.DugoutRoofMaterial;

        private static void AddPrism(TerrainPrism prism, List<Vector3> v, List<int> t, List<TerrainTriangleTag>? g)
        {
            var fp = prism.Footprint;
            int n = fp.Length;
            if (n < 3) return;
            string material = prism.Material?.Name ?? TerrainMaterialLibrary.DefaultMaterial;

            // Roof.
            int roof = v.Count;
            foreach (var p in fp) v.Add(new Vector3(p, prism.TopZ));
            for (int i = 0; i + 2 < prism.Triangles.Length; i += 3)
            {
                AddUp(v, t, roof + prism.Triangles[i], roof + prism.Triangles[i + 1], roof + prism.Triangles[i + 2]);
                g?.Add(new TerrainTriangleTag(TerrainTriangleKind.Roof, material));
            }

            // Side walls, one quad per edge, facing outward.
            bool ccw = PolygonMath.SignedArea2(fp) > 0f;
            for (int i = 0; i < n; i++)
            {
                var a = fp[i];
                var c = fp[(i + 1) % n];
                if (!ccw) (a, c) = (c, a);          // walk CCW so the outward side is to the right
                int b = v.Count;
                v.Add(new Vector3(a, prism.BaseZ));
                v.Add(new Vector3(c, prism.BaseZ));
                v.Add(new Vector3(c, prism.TopZ));
                v.Add(new Vector3(a, prism.TopZ));
                t.Add(b); t.Add(b + 1); t.Add(b + 2);
                t.Add(b); t.Add(b + 2); t.Add(b + 3);
                if (g == null) continue;
                var wall = new TerrainTriangleTag(TerrainTriangleKind.Wall, material);
                g.Add(wall); g.Add(wall);
            }
        }

        /// <summary>Adds a triangle wound so its normal points up (+Z).</summary>
        private static void AddUp(List<Vector3> v, List<int> t, int i0, int i1, int i2)
        {
            var n = Vector3.Cross(v[i1] - v[i0], v[i2] - v[i0]);
            t.Add(i0);
            if (n.Z >= 0f) { t.Add(i1); t.Add(i2); }
            else           { t.Add(i2); t.Add(i1); }
        }

        private static bool InBox(Vector2 p, Vector2 min, Vector2 max)
            => p.X >= min.X && p.X <= max.X && p.Y >= min.Y && p.Y <= max.Y;
    }

    /// <summary>⭐ CE-1033 S4 — what a terrain mesh triangle is.</summary>
    public enum TerrainTriangleKind : byte { Ground = 0, Wall = 1, Roof = 2, Slab = 3 }

    /// <summary>⭐ CE-1033 S4 — a terrain mesh triangle's kind and material name (null = plain ground).</summary>
    public readonly record struct TerrainTriangleTag(TerrainTriangleKind Kind, string? Material);
}
