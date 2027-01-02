using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading;
using Fdp.Core;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>What a solid terrain prism is — drives only the default draw style and label.</summary>
    public enum TerrainPrismKind : byte { Building = 0, Wall = 1, Tree = 2 /* ⭐ CE-4369 — a lone tree trunk (R-4190 T-1) */ }

    /// <summary>What a walkable terrain surface with its own Z is.</summary>
    public enum TerrainWalkableKind : byte { Slab = 0, Ramp = 1 }

    /// <summary>The ground cover of a flat surface area.</summary>
    /// <summary>A ground surface's type. ⛔ <c>Road = 1</c> retired with CE-3128 (R-231): roads are the terrain's road graph.</summary>
    public enum TerrainSurfaceType : byte { Open = 0, Forest = 2, Water = 3, /* ⭐ T-2 (CE-4429) — low brush: drawn, walkable, no concealment (yet) */ Scrub = 4, /* ⭐ CE-13133 — a runway's strip and pads: driven as a road, drawn and sensed as asphalt */ Paved = 5, /* ⭐ CE-5503 — beach sand: drawn and walked, no concealment */ Sand = 6 }

    /// <summary>
    /// A SOLID extruded polygon — a building or a wall: blocks movement and sight from <see cref="BaseZ"/>
    /// to <see cref="TopZ"/>; its roof is walkable at <see cref="TopZ"/>.
    /// </summary>
    public sealed class TerrainPrism
    {
        public TerrainPrismKind Kind { get; init; }
        /// <summary>Footprint, counter-clockwise, no repeated closing point (engine X east / Y north).</summary>
        public Vector2[] Footprint { get; init; } = Array.Empty<Vector2>();
        public float BaseZ { get; init; }
        public float TopZ { get; init; }
        /// <summary>Storeys, for the label only in v1 (a prism is solid).</summary>
        public int Floors { get; init; }
        public string? Label { get; init; }
        /// <summary>Footprint triangulated once at parse (index triples into <see cref="Footprint"/>).</summary>
        public int[] Triangles { get; init; } = Array.Empty<int>();
        public Vector2 Min { get; init; }
        public Vector2 Max { get; init; }
        public float Height => TopZ - BaseZ;
        /// <summary>⭐ Stage 1 — what it is made of (§3c); null only for a prism built in code without one (read as concrete).</summary>
        public TerrainMaterial? Material { get; init; }
        /// <summary>⭐ Stage 1 — the <see cref="TerrainWallPanel"/> this prism is a piece of (index into
        /// <see cref="TerrainWorld.Panels"/>), −1 for a solid building/wall that is not a panel.</summary>
        public int Panel { get; init; } = -1;
        /// <summary>⭐ <c>CE-4391</c> S-2 (UTM §8.2 B-8) — the building (index into <see cref="TerrainWorld.Buildings"/>) this piece belongs to, −1 for none: set by
        /// <see cref="TerrainBuildingExpander"/> for every piece of a building (panel prisms, the solid prism) and for a door leaf. A COLLAPSED building's pieces
        /// are skipped by the traces and its rubble prism crossed instead.</summary>
        public int Building { get; init; } = -1;
        /// <summary>
        /// ⭐ CE-4656 — this prism came from an ENTITY that draws its own body (a baked static obstacle of a platform type: the parked car): it is collision,
        /// navmesh and sight only — the terrain mesh neither draws it nor cuts the ground under it. 📐 Before, the 3-D terrain drew a grey <c>car-body</c> box over
        /// the car the entity layer already drew, once the obstacle bake committed (user observation).
        /// </summary>
        public bool DrawnByEntity { get; init; }
        /// <summary>⭐ <c>CE-11119</c> — a KIT-SHAPED obstacle (a parked car baked as its kit's boxes) keeps the contact rule's strength of the WHOLE obstacle: its short side × its height, on every box of it (0 = this prism's own).</summary>
        public float ObstacleThin { get; init; }
        /// <summary>⭐ <c>CE-11119</c> — see <see cref="ObstacleThin"/>.</summary>
        public float ObstacleHeight { get; init; }
    }

    /// <summary>
    /// A walkable polygon with its own per-vertex Z — a floor slab (multi-level) or a ramp linking levels.
    /// Thin: it blocks a sight line that crosses it, and it is a surface an entity can stand on.
    /// </summary>
    public sealed class TerrainWalkable
    {
        public TerrainWalkableKind Kind { get; init; }
        /// <summary>⭐ <c>CE-6574</c> — the slab's authored <c>"material"</c> (a trench's <c>boards</c>), null = none: the drawn mesh is tagged with it; the sim never reads it.</summary>
        public string? Material { get; init; }
        /// <summary>Outline, counter-clockwise in plan view, each vertex carrying its Z.</summary>
        public Vector3[] Vertices { get; init; } = Array.Empty<Vector3>();
        public int[] Triangles { get; init; } = Array.Empty<int>();
        public Vector2 Min { get; init; }
        public Vector2 Max { get; init; }
        public float MinZ { get; init; }
        public float MaxZ { get; init; }
        /// <summary>⭐ <c>CE-4391</c> S-2 — the building this slab / ramp belongs to (index into <see cref="TerrainWorld.Buildings"/>), −1 for a free one.</summary>
        public int Building { get; init; } = -1;
        /// <summary>⭐ <c>CE-4692</c> BL-2/BL-3 — the static obstacle (entity index) whose WALKABLE DECK this is (a laid bridge), −1 for none. A view whose obstacle is gone
        /// skips it at once (<see cref="DeckTable"/>), before the rebake takes it out.</summary>
        public int Obstacle { get; init; } = -1;
        /// <summary>⭐ <c>CE-4692</c> BL-13 — drawn by the entity layer (as a prism's <see cref="TerrainPrism.DrawnByEntity"/>, CE-4656): the terrain mesh does not draw it.</summary>
        public bool DrawnByEntity { get; init; }
    }

    /// <summary>⭐ CE-6577 — a wood's foliage (<see cref="TerrainSurface.Look"/>).</summary>
    public enum TerrainWoodLook : byte { Summer = 0, Burnt = 1 }

    /// <summary>A flat ground-cover area at ground level (open, forest, water — roads are the road graph, CE-3128).</summary>
    public sealed class TerrainSurface
    {
        public TerrainSurfaceType Type { get; init; }
        /// <summary>⭐ <c>CE-13445</c> Q5 — the map's OSM tag (the world file's <c>tag</c>, as a POI's): <c>amenity=parking</c> makes this surface an open lot (<see cref="OpenLots"/>).</summary>
        public string? Tag { get; init; }
        public Vector2[] Polygon { get; init; } = Array.Empty<Vector2>();
        public int[] Triangles { get; init; } = Array.Empty<int>();
        public Vector2 Min { get; init; }
        public Vector2 Max { get; init; }
        /// <summary>⭐ <c>CE-6577</c> (DESIGN_Trench_Fighting §14 VS-4) — a wood's foliage as DRAWN (the world file's <c>look</c>, CE-12023; an authored wood's Look): a burnt wood stands as black trunks with no
        /// crowns. ⛔ The map's only: sight and fire read <see cref="Density"/> (the burnt sight factor and the season are CE-13048).</summary>
        public TerrainWoodLook Look { get; init; }
        /// <summary>⭐ CE-4369 (R-4190) — a forest's trees per hectare (the world file's <c>density</c>; <see cref="TerrainWoods.DefaultDensity"/>).</summary>
        public float Density { get; init; } = TerrainWoods.DefaultDensity;
        /// <summary>⭐ CE-4369 (R-4190 T-7) — a forest's canopy top above the ground, m (<c>canopy</c>; <see cref="TerrainWoods.DefaultCanopy"/>).</summary>
        public float Canopy { get; init; } = TerrainWoods.DefaultCanopy;
        /// <summary>⭐ <c>CE-5506</c> — the world file's <c>label</c> (a feature's part key, e.g. <c>runway-0/2</c>); null when it has none.</summary>
        public string? Label { get; init; }
        /// <summary>⭐ <c>CE-13092</c> (DESIGN_Water_And_Boats §3a) — a water body's kind (<c>river</c> · <c>lake</c> · <c>pond</c> · <c>sea</c>; the world file's <c>water</c>, else the
        /// label's first word); null on a non-water surface or an unknown kind.</summary>
        public string? WaterKind { get; init; }
        /// <summary>⭐ <c>CE-13092</c> — the still water level the import took (m, absolute; NaN ⇒ none stored: <see cref="TerrainWater.LevelOf(TerrainWorld, TerrainSurface)"/> uses the bank rule).</summary>
        public float WaterLevel { get; init; } = float.NaN;
        /// <summary>⭐ <c>CE-13092</c> — an AUTHORED deepest depth (m; NaN ⇒ the kind's default, <see cref="WaterBed.Defaults"/>).</summary>
        public float WaterDepth { get; init; } = float.NaN;
        /// <summary>⭐ <c>CE-13092</c> — an AUTHORED bank slope (depth per metre from the shore; NaN ⇒ the kind's default).</summary>
        public float WaterSlope { get; init; } = float.NaN;
    }

    /// <summary>
    /// ⭐⭐⭐ THE TERRAIN WORLD — the one in-memory model a terrain's world file is parsed into, on every
    /// ECS node. Navigation (the navmesh is built from it), movement (the surface Z), perception (sight lines)
    /// and the 2D map all read THIS, so they cannot disagree.
    ///
    /// <para>⭐ Engine space throughout: X east, Y north, Z up, local metres.</para>
    /// <para>⛔ Never persisted — <c>[DataPolicy(NoScenario | NoReplay)]</c>: it is re-derived from the
    /// named terrain asset on every load, like <see cref="TerrainDefinition"/>.</para>
    /// 📄 docs/DESIGN_Terrain_World.md §2–§4.
    /// </summary>
    // ⭐ G-7 / CE-4354 NodeLocal (DESIGN_Review_Perspective §6.4 I9): a per-node terrain service — never copied into a merged view.
    [DataPolicy(DataPolicy.NoScenario | DataPolicy.NoReplay | DataPolicy.NodeLocal)]
    [ComponentId(GlobalComponentIds.TerrainWorld)]
    [Fdp.Core.NotState("static authored terrain data")]
    public sealed partial class TerrainWorld
    {
        /// <summary>How far above its current Z an entity may step onto a surface (a kerb, a ramp start).</summary>
        public const float StepHeight = 0.6f;

        /// <summary>The terrain's catalog name (e.g. <c>test-town</c>), stamped at load; null for a world built in code.
        /// ⭐ CE-3028 — so a reader of the singleton (<c>GET /world/info</c>) can name what is resident.</summary>
        public string? Name { get; init; }

        /// <summary>⭐ CE-4393 (UTM §12.1 N-1a) — the terrain folder this world was read from (null for a world built in code); a derived world
        /// (obstacles, damage) keeps it. The navmesh bake reads the tiles the importer baked into <c>&lt;SourceFolder&gt;/navtiles</c>.</summary>
        public string? SourceFolder { get; init; }

        /// <summary>⭐ CE-5120 (DESIGN_Terrain_Import_UTM §14) — the <c>terrain.json</c> this world is EXACTLY the reading of: set by the one folder → world step,
        /// never copied to a derived world (an overlay merge, obstacles, damage), so only the folder's own world can take a stamped navmesh load.</summary>
        public string? BakeSource { get; internal set; }

        /// <summary>⭐ CE-5120 — the recipe / template files that reading used (<see cref="TerrainReadLog"/>); empty for a world with none.</summary>
        public IReadOnlyList<string> BakeRecipes { get; internal set; } = System.Array.Empty<string>();

        /// <summary>⭐ O-2 (CE-4416, DESIGN_Terrain_Authoring §18a) — every folder whose prefilled <c>navtiles/</c> seed this world's navmesh bake, in order
        /// (the base terrain's, then an overlay's): defaults to <see cref="SourceFolder"/> alone; <see cref="TerrainWorldMerge.Merge"/> sets the list.</summary>
        public IReadOnlyList<string> SeedFolders
        {
            get => _seedFolders ?? (SourceFolder is { } f ? new[] { f } : Array.Empty<string>());
            init => _seedFolders = value;
        }
        private readonly IReadOnlyList<string>? _seedFolders;

        public Vector2 BoundsMin { get; init; }
        public Vector2 BoundsMax { get; init; }
        public float GroundZ { get; init; }

        /// <summary>⭐ CE-1034 H5a — what the parser found questionable but loaded (e.g. a ramp too steep for vehicles), also logged.</summary>
        public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();

        /// <summary>
        /// ⭐ CE-1034 H1 (TH-B) — the ground's relief for a terrain of ONE grid (null = the flat ground at <see cref="GroundZ"/>, R-248). ⭐⭐ <c>CE-5094</c> (sparse
        /// terrain B3 ①): a CONSTRUCTION input only — it becomes the terrain's <see cref="TerrainInset.Whole"/> inset; ⛔ nothing outside this class reads it
        /// (its getter is private, so the compiler names every reader): a reader asks the composed functions, <see cref="InsetAt"/> or <see cref="Insets"/>.
        /// </summary>
        public TerrainHeightGrid? Height { private get; init; }

        /// <summary>⭐ CE-1034 H1 — the ground's height at (x, y): the inset under it, else the outer / the beyond (§2.1). Every question about "the ground"
        /// goes through this — never read <see cref="GroundZ"/> as the ground (R-248).</summary>
        public float GroundHeightAt(float x, float y) => GroundOf(bare: false, x, y);

        /// <summary>
        /// ⭐⭐ <c>CE-4591</c> (P-4 part 2, D-1) — with <see cref="Height"/>: the grid WITHOUT the craters a bake laid into it (null = it holds none). The bake writes the
        /// craters into the grid as a CACHE for the navmesh, the 3-D mesh and every reader that has no view; the simulation's truth is the bare ground + the craters of
        /// the caller's view (<see cref="DoorStates.Craters"/>). ⭐ <c>CE-5094</c>: a construction input like <see cref="Height"/> (its inset's <see cref="TerrainInset.BareHeight"/>).
        /// </summary>
        public TerrainHeightGrid? BareHeight { private get; init; }

        /// <summary>⭐ <c>CE-4591</c> — the craters the obstacle bake laid into every inset's grid (null = none): one table for the whole terrain (the navmesh's crater
        /// areas, the bake's dirty rectangles and the soot read it).</summary>
        public CraterTable? HeightCraters { get; init; }

        /// <summary>⭐ <c>CE-5094</c> — does any inset keep a bare grid beside its cache (the bake laid craters in)?</summary>
        public bool HasBareGround
        {
            get { var ins = Insets; for (int i = 0; i < ins.Count; i++) if (ins[i].BareHeight != null) return true; return false; }
        }

        /// <summary>⭐ <c>CE-4591</c> — <see cref="GroundHeightAt(float, float)"/> over each inset's <see cref="TerrainInset.SimHeight"/>: the ground without any baked crater.</summary>
        public float BareGroundHeightAt(float x, float y) => GroundOf(bare: true, x, y);

        // ── ⭐⭐ CE-5094 (sparse terrain B3 ①, DESIGN_Sparse_Terrain_Build §2, §2.1) — the INSETS ─────────────────────────────────────────────────────────────────

        private readonly IReadOnlyList<TerrainInset>? _insetsIn;
        private TerrainInset[]? _insets;

        /// <summary>
        /// ⭐⭐ <c>CE-5094</c> — the terrain's FINE parts, each with its own rectangle and grid: given at construction, or — for a terrain built from one
        /// <see cref="Height"/> — that grid as the ONE <see cref="TerrainInset.Whole"/> inset (re-homed to this world's ground rectangle); empty for a flat terrain.
        /// ⭐ A DENSE consumer (mesh, soup, export, relief) walks these, never a union; a point reader asks the composed functions or <see cref="InsetAt"/>.
        /// ⭐ Every copier forwards them (<c>Insets = world.Insets</c>).
        /// </summary>
        public IReadOnlyList<TerrainInset> Insets
        {
            get => _insets ?? ResolveInsets();
            init => _insetsIn = value;
        }

        private TerrainInset[] ResolveInsets()
        {
            TerrainInset[] list;
            if (_insetsIn != null)
            {
                if (Height != null || BareHeight != null)
                    throw new InvalidOperationException($"Terrain '{Name}': give its ground as Insets OR as Height (+ BareHeight), not both (CE-5094).");
                list = new TerrainInset[_insetsIn.Count];
                bool same = _insetsIn is TerrainInset[];
                for (int i = 0; i < list.Length; i++)
                {
                    var s = _insetsIn[i] ?? throw new InvalidOperationException($"Terrain '{Name}': inset {i} is null.");
                    if (s.Height == null) throw new InvalidOperationException($"Terrain '{Name}': inset '{s.Name}' has no height grid.");
                    if (s.Whole)
                    {
                        if (_insetsIn.Count != 1) throw new InvalidOperationException($"Terrain '{Name}': a whole-terrain inset stands alone (CE-5094).");
                        s = Rehome(s);
                    }
                    same &= ReferenceEquals(s, _insetsIn[i]);
                    list[i] = s;
                }
                if (same) list = (TerrainInset[])_insetsIn;   // ⭐ a copy that changed nothing keeps the SAME list: caches keyed on the ground (GroundKey) still hit
            }
            else if (Height is { } h)
                list = new[] { Rehome(new TerrainInset { Whole = true, Height = h, BareHeight = BareHeight }) };
            else if (BareHeight != null)
                throw new InvalidOperationException($"Terrain '{Name}': a BareHeight without a Height (CE-5094).");
            else list = Array.Empty<TerrainInset>();
            Interlocked.CompareExchange(ref _insets, list, null);
            return _insets!;
        }

        /// <summary>The whole-terrain inset's rectangle is ALWAYS its world's ground rectangle (a copier that widens the bounds widens it); with no valid
        /// bounds, its grid's own extent.</summary>
        private TerrainInset Rehome(TerrainInset s)
        {
            var r = Rect;
            Vector2 min = r.Valid ? new Vector2(r.MinX, r.MinY) : s.Height.Origin, max = r.Valid ? new Vector2(r.MaxX, r.MaxY) : s.Height.Max;
            return s.Min == min && s.Max == max ? s : s.Rehomed(min, max);
        }

        /// <summary>
        /// ⭐ <c>CE-5094</c> — the ground's IDENTITY for a cache keyed on it (it changes exactly when a grid changes): a one-grid terrain's grid (what <c>Height</c> was),
        /// a terrain with insets its inset list (a copy that changed nothing keeps the same list), null for a flat terrain.
        /// </summary>
        public object? GroundKey => Insets switch { { Count: 0 } => null, { Count: 1 } one when one[0].Whole => one[0].Height, var many => many };

        /// <summary>The grid the ground rectangle snaps to: <see cref="Height"/>, or a given whole-terrain inset's.</summary>
        private TerrainHeightGrid? LegacyGrid => Height ?? (_insetsIn is { Count: 1 } l && l[0] is { Whole: true } w ? w.Height : null);

        /// <summary>
        /// ⭐ <c>CE-5094</c> — the inset whose rectangle holds (x, y) (the first, if two overlap); the whole-terrain inset for every point (it always answered for every
        /// point, clamped at its edge); null between insets and over a flat terrain.
        /// </summary>
        public TerrainInset? InsetAt(float x, float y)
        {
            var ins = Insets;
            for (int i = 0; i < ins.Count; i++) if (ins[i].Whole || ins[i].InRect(x, y)) return ins[i];
            return null;
        }

        /// <summary>⭐ <c>CE-5094</c> — the inset under a footprint or a line: the one holding its box's centre (<see cref="InsetAt"/>).</summary>
        public TerrainInset? InsetUnder(IReadOnlyList<Vector2> points)
        {
            if (points.Count == 0) return null;
            Vector2 lo = points[0], hi = points[0];
            for (int i = 1; i < points.Count; i++) { lo = Vector2.Min(lo, points[i]); hi = Vector2.Max(hi, points[i]); }
            var c = (lo + hi) * 0.5f;
            return InsetAt(c.X, c.Y);
        }

        /// <summary>
        /// ⭐ <c>CE-5094</c> — the LOWEST ground under a footprint (a piece stands on it, TH-C): its inset's grid's answer; over a flat terrain <see cref="GroundZ"/>;
        /// out on the outer, the lowest composed ground at its corners.
        /// </summary>
        public float LowestGroundUnder(IReadOnlyList<Vector2> footprint)
        {
            if (InsetUnder(footprint) is { } inset) return inset.Height.LowestUnder(footprint);
            if (Insets.Count == 0 && _outer == null) return GroundZ;
            float lo = float.PositiveInfinity;
            for (int i = 0; i < footprint.Count; i++) lo = MathF.Min(lo, GroundHeightAt(footprint[i].X, footprint[i].Y));
            return float.IsPositiveInfinity(lo) ? GroundZ : lo;
        }

        /// <summary>⭐ <c>CE-5094</c> — the lowest ground ALONG a line (a wall's foot): its inset's grid's answer, else as <see cref="LowestGroundUnder"/>.</summary>
        public float LowestGroundAlong(IReadOnlyList<Vector2> line)
        {
            if (InsetUnder(line) is { } inset) return inset.Height.LowestAlong(line);
            return LowestGroundUnder(line);
        }

        /// <summary>⭐ <c>CE-5094</c> — the cell (m) of the ground at (x, y): its inset's, else the outer's, else 1 m.</summary>
        public float FineCellAt(float x, float y) => InsetAt(x, y)?.Cell ?? _outer?.Grid.CellSize ?? 1f;

        /// <summary>⭐ <c>CE-5094</c> — the finest cell (m) of any inset, or <paramref name="fallback"/> for a flat terrain.</summary>
        public float FinestCell(float fallback)
        {
            float c = fallback;
            var ins = Insets;
            for (int i = 0; i < ins.Count; i++) c = MathF.Min(c, ins[i].Cell);
            return c;
        }

        /// <summary>
        /// ⭐ <c>CE-5094</c> — for a step that is ONE grid by nature (the terrain's single <c>heightGrid</c> file — a save that rewrites it, a net re-elevated from it):
        /// the one grid, or null over a flat terrain. ⛔ A terrain with insets THROWS (its stores are per inset, sparse terrain B4) — never its first inset.
        /// </summary>
        public TerrainHeightGrid? OneGridOrFlat(string step)
        {
            var ins = Insets;
            if (ins.Count == 0) return null;
            if (ins.Count == 1 && ins[0].Whole) return ins[0].Height;
            throw new NotSupportedException($"Terrain '{Name}': {step} is one grid by nature, and this terrain has {ins.Count} insets (sparse terrain B4, CE-5095).");
        }

        /// <summary>⭐ <c>CE-5094</c> — the lowest and highest post of every inset (a flat terrain: <see cref="GroundZ"/>).</summary>
        public (float Min, float Max) GroundZRange()
        {
            var ins = Insets;
            if (ins.Count == 0) return (GroundZ, GroundZ);
            float lo = float.PositiveInfinity, hi = float.NegativeInfinity;
            for (int i = 0; i < ins.Count; i++) { lo = MathF.Min(lo, ins[i].Height.MinZ); hi = MathF.Max(hi, ins[i].Height.MaxZ); }
            return (lo, hi);
        }

        private bool OneGrid => Insets is { Count: <= 1 } ins && (ins.Count == 0 || ins[0].Whole);

        private float GroundOf(bool bare, float x, float y)
        {
            var ins = Insets;
            if (ins.Count == 0) return GroundHeightOf(null, x, y);
            if (ins[0].Whole) return GroundHeightOf(bare ? ins[0].SimHeight : ins[0].Height, x, y);   // one grid: exactly as it always was
            TerrainInset? near = null; float nd = float.MaxValue;
            for (int i = 0; i < ins.Count; i++)
            {
                var s = ins[i];
                if (s.InRect(x, y)) return (bare ? s.SimHeight : s.Height).Sample(x, y);
                float d = s.DistanceTo(x, y);
                if (d < nd) { nd = d; near = s; }
            }
            var g = bare ? near!.SimHeight : near!.Height;
            float edge = g.Sample(Math.Clamp(x, near.Min.X, near.Max.X), Math.Clamp(y, near.Min.Y, near.Max.Y));
            if (_outer is { } outer) return OuterHeightAt(outer, x, y, edge, nd);   // ⭐ CE-5093 — between and round the insets: the coarse ground, blended over the seam
            return (_beyond ?? BeyondGround.Default).HeightAt(x, y, edge, nd, SeaLevel);
        }

        private float GroundHeightOf(TerrainHeightGrid? grid, float x, float y)
        {
            var r = Rect;
            if (!r.Valid) return grid?.Sample(x, y) ?? GroundZ;   // no rectangle (a world built in code with no bounds): the ground as it always was
            if (x >= r.MinX && x <= r.MaxX && y >= r.MinY && y <= r.MaxY) return grid?.Sample(x, y) ?? GroundZ;   // inside: unchanged
            // ⭐ CE-4122 (§6ad-2) — outside the terrain: the edge height + the hills (+ an attached outside field, e.g. the SUMO net's)
            float cx = Math.Clamp(x, r.MinX, r.MaxX), cy = Math.Clamp(y, r.MinY, r.MaxY);
            float edge = grid?.Sample(cx, cy) ?? GroundZ;
            float dx = x - cx, dy = y - cy;
            if (_outer is { } outer) return OuterHeightAt(outer, x, y, edge, MathF.Sqrt(dx * dx + dy * dy));   // ⭐ CE-5093 — the coarse ground round the rectangle
            return (_beyond ?? BeyondGround.Default).HeightAt(x, y, edge, MathF.Sqrt(dx * dx + dy * dy), SeaLevel);
        }

        /// <summary>
        /// ⭐ <c>CE-5093</c> (sparse terrain B2 ①, §2.1) — outside the fine rectangle with an <see cref="OuterGround"/>: within ONE outer cell of the rectangle the fine
        /// edge blends into the outer (so the ground never steps at the edge); then the outer grid; ⭐ CE-5507 (R-5081) past the outer's own rectangle, the outer's
        /// EDGE height held — the outer is the end of the world (⛔ before: <see cref="BeyondGround"/>'s invented hills, 4 km of them round a 20–40 km outer).
        /// </summary>
        private float OuterHeightAt(OuterGround outer, float x, float y, float fineEdge, float distanceFromFine)
        {
            if (!outer.Covers(x, y))
                return outer.Grid.Sample(Math.Clamp(x, outer.Min.X, outer.Max.X), Math.Clamp(y, outer.Min.Y, outer.Max.Y));
            float o = outer.Grid.Sample(x, y);
            if (distanceFromFine >= outer.SeamM) return o;
            float t = distanceFromFine / outer.SeamM;
            return fineEdge + (o - fineEdge) * t;
        }

        /// <summary>
        /// ⭐ <c>CE-5505</c> — the terrain's SEA level (m): the highest stored level of its <c>sea</c> water surfaces, or the outer ground's sea; NaN = no sea. The ground
        /// beyond the terrain (<see cref="BeyondGround"/>) holds the sea bed where the edge is under it.
        /// </summary>
        public float SeaLevel
        {
            get
            {
                if (_surfaceSea is not { } sea)
                {
                    sea = float.NaN;
                    for (int i = 0; i < Surfaces.Count; i++)
                        if (Surfaces[i] is { Type: TerrainSurfaceType.Water, WaterKind: WaterBed.Sea } s && float.IsFinite(s.WaterLevel) && !(s.WaterLevel <= sea))
                            sea = s.WaterLevel;
                    _surfaceSea = sea;
                }
                float outer = _outer?.SeaLevel ?? float.NaN;
                return float.IsNaN(outer) || sea >= outer ? sea : outer;
            }
        }
        private float? _surfaceSea;

        private BeyondGround? _beyond;
        private OuterGround? _outer;

        /// <summary>⭐ CE-5093 — the coarse ground round this terrain's rectangle as attached by <see cref="AttachOuter"/>, or null (none: the ground as before).</summary>
        public OuterGround? Outer => _outer;

        /// <summary>
        /// ⭐ CE-5093 (sparse terrain B2 ①) — attach the OUTER ground (§2.1). Set ONCE, before the world is published (as <see cref="AttachBeyond"/>): a second call
        /// throws. ⭐ Every place that copies a world forwards it (merge, removal, obstacle derive — rails per copier).
        /// </summary>
        public void AttachOuter(OuterGround outer)
        {
            if (outer == null) throw new ArgumentNullException(nameof(outer));
            if (Interlocked.CompareExchange(ref _outer, outer, null) != null)
                throw new InvalidOperationException("The outer ground of this terrain is already attached (set once).");
        }

        /// <summary>⭐ CE-4122 — the ground beyond this terrain's rectangle as attached by <see cref="AttachBeyond"/>, or null (edge + hills).</summary>
        public BeyondGround? Beyond => _beyond;

        /// <summary>
        /// ⭐ CE-4122 (HB2) — attach the ground beyond the terrain (the SUMO net's height field). Set ONCE, before the world is published: the world
        /// stays immutable after commit. A second call throws.
        /// </summary>
        public void AttachBeyond(BeyondGround beyond)
        {
            if (beyond == null) throw new ArgumentNullException(nameof(beyond));
            if (Interlocked.CompareExchange(ref _beyond, beyond, null) != null)
                throw new InvalidOperationException("The ground beyond this terrain is already attached (set once).");
        }

        private IRoadNetSnap? _roadNet;

        /// <summary>⭐ <c>CE-13309</c> — the terrain's road net as a move asks it (<see cref="AttachRoadNet"/>), or null (no net). Forwarded by every copy of the world.</summary>
        public IRoadNetSnap? RoadNet => _roadNet;

        /// <summary>Attach the road net (set once, before the world is published; a second call is ignored).</summary>
        public void AttachRoadNet(IRoadNetSnap roadNet) => Interlocked.CompareExchange(ref _roadNet, roadNet ?? throw new ArgumentNullException(nameof(roadNet)), null);

        private string? _overlayJson;

        /// <summary>
        /// ⭐ CE-11074 (DD-036 P-4) — for a world parsed from a scenario's OVERLAY document: that document's text (the features the expansion wrote, <c>OverlayExpansion.WorldDocument</c>),
        /// attached once by whoever parsed it (the compiled overlay's reader, the editor's live overlay) so ONE rule (<see cref="ScenarioTerrain"/>) reads the scenario's parts whichever way the overlay arrived.
        /// </summary>
        public string? OverlayJson => _overlayJson;

        /// <summary>Attach the overlay document's text (set once; a second call is ignored).</summary>
        public void AttachOverlayJson(string json) => Interlocked.CompareExchange(ref _overlayJson, json, null);

        private TerrainWorld? _featureWorld;

        /// <summary>
        /// ⭐ CE-11128 (gateway R-175) — the BASE terrain's own features (<c>hrot.features</c>, CE-13038) as the world their ONE expansion wrote, set once by <see cref="BaseFeatures.Expand"/> and carried by
        /// every copy of the world (the merge, a removal, the bake). <see cref="ScenarioTerrain.PartsOf"/> reads it beside <see cref="OverlayWorld"/>, so the parts a terrain's own trench, roof or net expands to reach an
        /// image generator on the same wire as a scenario's. Null = the terrain declares no features.
        /// </summary>
        public TerrainWorld? FeatureWorld => _featureWorld;

        /// <summary>Attach the base features' expanded world (set once; a second call is ignored).</summary>
        public void AttachFeatureWorld(TerrainWorld features) => Interlocked.CompareExchange(ref _featureWorld, features, null);

        /// <summary>⭐ CE-11074 — the scenario's overlay world a MERGED world was made with (<see cref="TerrainWorldMerge"/> keeps it beside the merge; null = no overlay): its parts and ground shapes are the scenario's own.</summary>
        public TerrainWorld? OverlayWorld { get; init; }

        /// <summary>⭐ CE-4122 — the rectangle the terrain's own ground covers (the ONE rule <c>TerrainWorldMesh</c> lays its ground out by): the
        /// bounds, their minimum snapped down to the height grid's cells. Valid is false for degenerate bounds.</summary>
        public (Vector2 Min, Vector2 Max, bool Valid) GroundRect => (new Vector2(Rect.MinX, Rect.MinY), new Vector2(Rect.MaxX, Rect.MaxY), Rect.Valid);

        /// <summary>⭐ CE-18058 ② — whether (x, y) is on this terrain: its own rectangle, or the outer ground round it. A terrain with no rectangle has no edge ⇒ true.</summary>
        public bool OnTerrain(float x, float y)
        {
            var r = Rect;
            return !r.Valid || (x >= r.MinX && x <= r.MaxX && y >= r.MinY && y <= r.MaxY) || (_outer?.Covers(x, y) ?? false);
        }

        private GroundRectInfo Rect => _rect ??= ComputeRect();
        private GroundRectInfo? _rect;

        private GroundRectInfo ComputeRect()
        {
            var min = BoundsMin; var max = BoundsMax;
            if (!(max.X > min.X && max.Y > min.Y)) return new GroundRectInfo(0, 0, 0, 0, false);
            if (LegacyGrid is { } g)
            {
                float cell = g.CellSize;
                min = new Vector2(MathF.Floor((min.X - g.Origin.X) / cell) * cell + g.Origin.X,
                                  MathF.Floor((min.Y - g.Origin.Y) / cell) * cell + g.Origin.Y);
            }
            return new GroundRectInfo(min.X, min.Y, max.X, max.Y, true);
        }

        private sealed record GroundRectInfo(float MinX, float MinY, float MaxX, float MaxY, bool Valid);
        public IReadOnlyList<TerrainPrism> Prisms { get; init; } = Array.Empty<TerrainPrism>();
        public IReadOnlyList<TerrainWalkable> Walkables { get; init; } = Array.Empty<TerrainWalkable>();
        public IReadOnlyList<TerrainSurface> Surfaces { get; init; } = Array.Empty<TerrainSurface>();

        /// <summary>⭐ <c>CE-4592</c> (P-5, G-14) — the authored GROUND shapes of this world (an overlay's), applied to the height grid where it is merged (before the pads, G-18).</summary>
        public IReadOnlyList<GroundShape> GroundShapes { get; init; } = Array.Empty<GroundShape>();

        /// <summary>⭐ <c>CE-13133</c> (AF-16) — the RUNWAY TABLE: every runway of the base and of the scenario's overlay, by label (<see cref="TerrainRunway"/>). Terrain data: the muscle and the EQS solver read it; the brain asks EQS (AF-17, R-4405).</summary>
        public IReadOnlyList<TerrainRunway> Runways { get; init; } = Array.Empty<TerrainRunway>();

        /// <summary>⭐ <c>CE-13304</c> (R-4453) — the terrain's points of interest (the <c>poi</c> features).</summary>
        public IReadOnlyList<TerrainPoi> Pois { get; init; } = Array.Empty<TerrainPoi>();

        /// <summary>⭐ <c>CE-4592</c> (P-5, G-24) — the base's road corridors an overlay's ground change touches (its <c>corridor</c> parts): re-levelled where the world is merged, after the shapes and the pads.</summary>
        public IReadOnlyList<RoadCorridor> RoadCorridors { get; init; } = Array.Empty<RoadCorridor>();

        /// <summary>⭐ Stage 1 — every wall/fence panel with its openings and material; each is ALSO expanded into
        /// <see cref="Prisms"/> (its solid pieces), so consumers that only know prisms see doorways and windows as gaps.
        /// 📄 docs/DESIGN_Building_Interiors.md §2, §3a, §3c.</summary>
        public IReadOnlyList<TerrainWallPanel> Panels { get; init; } = Array.Empty<TerrainWallPanel>();
        /// <summary>⭐ Stage 1 — the placed buildings (template, position, storey floors).</summary>
        public IReadOnlyList<TerrainBuilding> Buildings { get; init; } = Array.Empty<TerrainBuilding>();
        /// <summary>⭐ Stage 1 — the doors the terrain defines, by terrain-object key (§3b); door ENTITIES come with Stage 5.</summary>
        public IReadOnlyList<TerrainDoorDef> Doors { get; init; } = Array.Empty<TerrainDoorDef>();
        /// <summary>⭐ Stage 1 — the material library this world was parsed with (shared + terrain overrides).</summary>
        public TerrainMaterialLibrary Materials { get; init; } = TerrainMaterialLibrary.Shared;

        /// <summary>⭐ <c>CE-4391</c> S-3 — the buildings whose COLLAPSE is already baked into this world's geometry (a derived world from <see cref="TerrainObstacles.With(TerrainWorld, IReadOnlyList{TerrainPrism}, BuildingDamageTable?)"/>:
        /// their pieces are gone and their rubble prism is among the <see cref="Prisms"/>), so the damage view does not skip or add them again. Empty on a content world.</summary>
        public IReadOnlyList<int> BakedCollapsed { get; init; } = Array.Empty<int>();

        /// <summary>⭐ <c>CE-4599</c> (B-2, V-10) — the plan boxes of the PASSAGE breaches baked into this world's geometry (a derived world), each padded by a metre: where the
        /// navmesh bakes FINE cells, so a 0.8–1 m gap in a garden wall is resolved (CE-3111 measured a 0.8–0.9 m opening failing at the coarse cell). Empty on a content world.</summary>
        public IReadOnlyList<(Vector2 Min, Vector2 Max)> BakedPassages { get; init; } = Array.Empty<(Vector2, Vector2)>();

        /// <summary>⭐ <c>CE-4624</c> MS-T3 (DESIGN_Minefields.md MR-3) — the minefields of the world this bake was made for (a derived world from <see cref="TerrainObstacles.With(TerrainWorld, IReadOnlyList{TerrainPrism}, BuildingDamageTable?, CraterTable?, FelledTrees?, MinefieldSet?)"/>):
        /// each with its outline and lanes. The navmesh bake stamps them as composite areas (<c>NavDoorways.Minefields</c>); who may USE a polygon is the query filter's job, by what the mover's side knows. Empty on a content world.</summary>
        public IReadOnlyList<TerrainMinefield> Minefields { get; init; } = Array.Empty<TerrainMinefield>();

        /// <summary>⭐ <c>CE-4391</c> S-1 — the breach table this world was parsed with (the shared one overlaid by the terrain folder's own <c>breaches.json</c>; §8.2 B-6).</summary>
        public BreachTable Breaches { get; init; } = BreachTable.Shared;

        /// <summary>⭐ <c>CE-11116</c> — the solid-collapse table this world was parsed with (the shared <c>solids.json</c> overlaid by the terrain folder's own).</summary>
        public SolidCollapseTable Solids { get; init; } = SolidCollapseTable.Shared;

        /// <summary>⭐ <c>CE-5025</c> BE-1 (📄 docs/DESIGN_Terrain_Base_Edits.md D-2) — an OVERLAY's removals: the labels of BASE buildings it takes away (its <c>"remove"</c>
        /// parts). <see cref="TerrainWorldMerge.Merge"/> drops them from the base before it appends the overlay; empty on a base world.</summary>
        public IReadOnlyList<string> RemovedBuildings { get; init; } = Array.Empty<string>();

        /// <summary>⭐ <c>CE-5030</c> BE-4 part 2 (📄 docs/DESIGN_Terrain_Base_Edits.md §5) — on a MERGED world, the base buildings the merge took away: each one's label, footprint and
        /// floor height, as the base had them (the editor's "removed" ghost and the edit's Details read them — the merged world no longer holds the building). Empty elsewhere.</summary>
        public IReadOnlyList<TerrainRemovedBuilding> Removed { get; init; } = Array.Empty<TerrainRemovedBuilding>();

        /// <summary>
        /// ⭐ <c>CE-4391</c> S-1 — true when this terrain can have LIVE state a view's <see cref="DoorStates"/> must carry: it has doors, or buildings
        /// whose walls can be breached. The gate every "build a <see cref="DoorStates"/> only when it matters" site reads (was <c>Doors.Count &gt; 0</c>).
        /// </summary>
        private TerrainAssets? _frameAssets;

        /// <summary>
        /// ⭐ <c>CE-3606</c> (underground C2) — the assets a framed entity's template is read from in this world: the terrain's own folder (its templates, then
        /// the shared ones), else the shared buildings. ONE instance per world (the <see cref="FramePoses"/> table is keyed on it), made on first ask.
        /// </summary>
        public TerrainAssets FrameAssets
        {
            get
            {
                if (_frameAssets is { } a) return a;
                var made = !string.IsNullOrEmpty(SourceFolder) && System.IO.Directory.Exists(SourceFolder) ? TerrainAssets.ForFolder(SourceFolder)
                    : TerrainAssets.ForFolder(TerrainAssets.DefaultSharedBuildingsRoot);
                return System.Threading.Interlocked.CompareExchange(ref _frameAssets, made, null) ?? made;
            }
        }

        public bool HasLiveState => true;   // ⭐ CE-4591 (P-4, D-1) — a crater can land on ANY ground, so every world's view carries live state (doors, breaches, craters); DoorStates.Of is O(1) while nothing changed

        /// <summary>⭐ <c>CE-4391</c> S-1 (§8.2 B-5) — the lazy grid of this world's BUILDING wall panels, for "the panels near this burst"; built on first use.</summary>
        public BuildingPanelGrid BuildingPanels
        {
            get
            {
                if (_panelGrid is { } g) return g;
                lock (_woodsGate) return _panelGrid ??= BuildingPanelGrid.Build(this);
            }
        }
        private volatile BuildingPanelGrid? _panelGrid;

        /// <summary>⭐ <c>CE-4391</c> S-2 — the lazy grid of the buildings' footprint boxes (the collapse test's candidates).</summary>
        public BuildingFootprintGrid BuildingFootprints
        {
            get
            {
                if (_footGrid is { } g) return g;
                lock (_woodsGate) return _footGrid ??= BuildingFootprintGrid.Build(this);
            }
        }
        private volatile BuildingFootprintGrid? _footGrid;

        // ── ⭐ Stage 5 (doors) — the door LEAVES and their live state ─────────────────────────────────────────────

        /// <summary>The material a closed door leaf is (sight 0; a wooden door — a rifle round goes through).</summary>
        public const string DoorMaterial = "door-wood";
        /// <summary>A door leaf's thickness (m), centred in its wall.</summary>
        public const float DoorLeafThickness = 0.05f;

        /// <summary>
        /// ⭐ Stage 5 (📄 docs/DESIGN_Building_Interiors.md §3a, §3j) — one closing leaf per door (index-aligned with <see cref="Doors"/>):
        /// a thin piece across the doorway, from its sill to its head. ⛔ NOT in <see cref="Prisms"/> — the navmesh is baked with every
        /// door OPEN (§3a), so nothing that reads prisms ever sees a leaf; the sight and fire queries add the leaves of doors that are
        /// not open (in the caller's <see cref="DoorStates"/>).
        /// </summary>
        public IReadOnlyList<TerrainPrism> DoorLeaves => _doorLeaves.Value;

        /// <summary>The material a window pane is (sight 1.0 — no visibility change, a round loses ≈ 0.3 mm through 1 cm, 20 dB of sound).</summary>
        public const string PaneMaterial = "glass";
        /// <summary>A pane's thickness (m), centred in its wall.</summary>
        public const float PaneThickness = 0.01f;

        /// <summary>
        /// ⭐ <c>CE-5032</c> GW-1 (📄 docs/DESIGN_Glass_Windows.md D-2) — one thin PANE per GLAZED window (<see cref="TerrainOpening.Glazed"/>), index-aligned with
        /// <see cref="Panes"/>: across the opening from its sill to its head, in the window's wall. ⛔ NOT in <see cref="Prisms"/> — exactly as the door leaves: the navmesh,
        /// physics, cover and every other reader of prisms never see it; only the sight / fire / sound queries do (<see cref="QueryLeaves"/>). A pane is gone where its wall is
        /// breached or its building collapsed (D-10), and — GW-2 — once its window is broken.
        /// </summary>
        public IReadOnlyList<TerrainPrism> PaneLeaves => _paneLeaves.Value;

        /// <summary>The window of each pane: (its panel, the opening on it) — index-aligned with <see cref="PaneLeaves"/>.</summary>
        public IReadOnlyList<(int Panel, int Opening)> Panes { get { _ = _paneLeaves.Value; return _panes!; } }

        /// <summary>The extra thin pieces the sight / fire / sound queries add after the prisms: the door leaves, then the panes (the order the spatial index uses).</summary>
        public IReadOnlyList<TerrainPrism> QueryLeaves => _queryLeaves.Value;

        private Lazy<IReadOnlyList<TerrainPrism>> _paneLeaves => _paneLeavesLazy ??= new Lazy<IReadOnlyList<TerrainPrism>>(BuildPaneLeaves);
        private Lazy<IReadOnlyList<TerrainPrism>>? _paneLeavesLazy;
        private List<(int Panel, int Opening)>? _panes;
        private Lazy<IReadOnlyList<TerrainPrism>> _queryLeaves => _queryLeavesLazy ??= new Lazy<IReadOnlyList<TerrainPrism>>(() =>
        {
            var doors = Doors.Count > 0 ? DoorLeaves : Array.Empty<TerrainPrism>();
            var panes = PaneLeaves;
            if (panes.Count == 0) return doors;
            var all = new List<TerrainPrism>(doors.Count + panes.Count); all.AddRange(doors); all.AddRange(panes); return all;
        });
        private Lazy<IReadOnlyList<TerrainPrism>>? _queryLeavesLazy;

        private IReadOnlyList<TerrainPrism> BuildPaneLeaves()
        {
            var leaves = new List<TerrainPrism>();
            var panes = new List<(int Panel, int Opening)>();
            Materials.TryGet(PaneMaterial, out var material);
            for (int pi = 0; pi < Panels.Count; pi++)
            {
                var panel = Panels[pi];
                for (int oi = 0; oi < panel.Openings.Count; oi++)
                {
                    var o = panel.Openings[oi];
                    if (!o.Glazed) continue;
                    var dir = panel.B - panel.A;
                    float len = dir.Length();
                    dir = len > 0f ? dir / len : Vector2.UnitX;
                    var n = new Vector2(-dir.Y, dir.X) * (PaneThickness * 0.5f);
                    var (p0, p1) = WallGroups.OpeningSpan(this, pi, oi);   // ⭐ CE-11058 — the one rule that places an opening
                    var fp = new[] { p0 - n, p1 - n, p1 + n, p0 + n };
                    leaves.Add(new TerrainPrism
                    {
                        Kind = TerrainPrismKind.Wall, Footprint = fp, BaseZ = o.SillZ, TopZ = o.HeadZ, Label = $"{panel.Label}/pane{oi}",
                        Min = Vector2.Min(Vector2.Min(fp[0], fp[1]), Vector2.Min(fp[2], fp[3])),
                        Max = Vector2.Max(Vector2.Max(fp[0], fp[1]), Vector2.Max(fp[2], fp[3])),
                        Material = material, Panel = pi, Building = panel.Building, Triangles = new[] { 0, 1, 2, 0, 2, 3 },
                    });
                    panes.Add((pi, oi));
                }
            }
            _panes = panes;
            return leaves;
        }

        /// <summary>True when query leaf <paramref name="leaf"/> (an index into <see cref="QueryLeaves"/>) is a pane, not a door leaf.</summary>
        private bool IsPaneLeaf(int leaf) => leaf >= (Doors.Count > 0 ? DoorLeaves.Count : 0);

        /// <summary>
        /// A query leaf the query passes: a door leaf whose door is not closed (R-219: the caller's <paramref name="doors"/>), or — ⭐ CE-5033 GW-2 (D-7) — a pane
        /// whose window is broken in the caller's view (<see cref="DoorStates.Windows"/>). ⛔ No allocation.
        /// </summary>
        private bool LeafOpen(int leaf, DoorStates? doors)
        {
            if (!IsPaneLeaf(leaf)) return !DoorBlocks(leaf, doors);
            if (doors?.Windows is not { } windows) return false;
            var (panel, opening) = _panes![leaf - (Doors.Count > 0 ? DoorLeaves.Count : 0)];
            return windows.PaneBroken(panel, opening);
        }

        /// <summary>⭐ CE-5033 — the window (panel, opening) of a query leaf that is a pane, else (−1, −1).</summary>
        public (int Panel, int Opening) PaneOf(int leaf)
            => leaf >= 0 && leaf < QueryLeaves.Count && IsPaneLeaf(leaf) ? Panes[leaf - (Doors.Count > 0 ? DoorLeaves.Count : 0)] : (-1, -1);

        /// <summary>⭐ R-220 — the most vertices any prism or door leaf has: sizes the queries' stack scratch, computed once.</summary>
        private int MaxFootprintVertices => _maxFootprintVertices >= 0 ? _maxFootprintVertices : (_maxFootprintVertices = ComputeMaxFootprintVertices());
        private int _maxFootprintVertices = -1;
        private int ComputeMaxFootprintVertices()
        {
            int m = 4;   // a door leaf
            for (int i = 0; i < Prisms.Count; i++) m = Math.Max(m, Prisms[i].Footprint.Length);
            return m;
        }

        /// <summary>⭐ <c>CE-13291</c> — door <paramref name="door"/>'s kind, read from its opening (the one source).</summary>
        public TerrainDoorKind DoorKindOf(int door) => Panels[Doors[door].Panel].Openings[Doors[door].Opening].DoorKind;

        /// <summary>The index of the door whose terrain-object key is <paramref name="key"/>, or −1.</summary>
        public int DoorIndexOf(string key) => _doorIndex.Value.TryGetValue(key, out int i) ? i : -1;

        private Lazy<Dictionary<string, int>> _doorIndex => _doorIndexLazy ??= new Lazy<Dictionary<string, int>>(() =>
        {
            var d = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < Doors.Count; i++) d[Doors[i].Key] = i;
            return d;
        });
        private Lazy<Dictionary<string, int>>? _doorIndexLazy;

        /// <summary>
        /// A door blocks when it is closed or locked (an open or destroyed door is a gap). ⭐ R-219: the state comes from the CALLER's
        /// <paramref name="doors"/> — the table built from the view it runs on; with none, the door is as the terrain authored it.
        /// ⛔ <see cref="TerrainWorld"/> holds NO live state: it is shared by reference into every background snapshot.
        /// </summary>
        private bool DoorBlocks(int index, DoorStates? doors)
            => (doors != null ? doors[index] : Doors[index].Initial) is TerrainDoorState.Closed or TerrainDoorState.Locked;

        private Lazy<IReadOnlyList<TerrainPrism>> _doorLeaves => _doorLeavesLazy ??= new Lazy<IReadOnlyList<TerrainPrism>>(BuildDoorLeaves);
        private Lazy<IReadOnlyList<TerrainPrism>>? _doorLeavesLazy;

        private IReadOnlyList<TerrainPrism> BuildDoorLeaves()
        {
            var leaves = new List<TerrainPrism>(Doors.Count);
            Materials.TryGet(DoorMaterial, out var material);
            foreach (var d in Doors)
            {
                var panel = Panels[d.Panel];
                var o = panel.Openings[d.Opening];
                var dir = panel.B - panel.A;
                float len = dir.Length();
                dir = len > 0f ? dir / len : Vector2.UnitX;
                var n = new Vector2(-dir.Y, dir.X) * (DoorLeafThickness * 0.5f);
                var p0 = panel.A + dir * o.At;
                var p1 = panel.A + dir * (o.At + o.Width);
                var fp = new[] { p0 - n, p1 - n, p1 + n, p0 + n };
                leaves.Add(new TerrainPrism
                {
                    Kind = TerrainPrismKind.Wall, Footprint = fp, BaseZ = o.SillZ, TopZ = o.HeadZ, Label = d.Key,
                    Min = Vector2.Min(Vector2.Min(fp[0], fp[1]), Vector2.Min(fp[2], fp[3])),
                    Max = Vector2.Max(Vector2.Max(fp[0], fp[1]), Vector2.Max(fp[2], fp[3])),
                    Material = material, Panel = d.Panel, Building = Panels[d.Panel].Building, Triangles = new[] { 0, 1, 2, 0, 2, 3 },
                });
            }
            return leaves;
        }

        /// <summary>
        /// ⭐ The Z an entity at (<paramref name="x"/>, <paramref name="y"/>) stands on — the ground, a roof or
        /// a floor. <paramref name="zHint"/> is the entity's current Z: the highest surface no more than
        /// <see cref="StepHeight"/> above it wins, so a unit on the second deck of a garage stays on that deck
        /// and a unit walking under it stays on the ground. When every candidate is above the reach (a unit
        /// spawned at Z=0 inside a building footprint), the LOWEST candidate wins.
        /// </summary>
        public float SurfaceZ(float x, float y, float zHint) => SurfaceZCore(x, y, zHint, hull: false, null);

        /// <summary>⭐ <c>CE-4692</c> BL-3 — <see cref="SurfaceZ(float, float, float)"/> as <paramref name="doors"/>' view sees it: a laid bridge's deck that has fallen there is no floor (<see cref="DeckGone"/>).</summary>
        public float SurfaceZ(float x, float y, float zHint, DoorStates? doors) => SurfaceZCore(x, y, zHint, hull: false, doors);

        /// <summary>
        /// ⭐ <c>CE-4598</c> (B-1; 📄 docs/DESIGN_Vehicle_Breaching.md §7 D-4) — the surface a vehicle's HULL rests on: <see cref="SurfaceZ"/>
        /// with no wall panel's top as a candidate. 📌 A panel's top within <see cref="StepHeight"/> was a surface, so a hull drove up onto a
        /// 0.4 m garden wall and over it; a low wall is MET (the hull trace stops it), never climbed. A kerb (ground) and a slab are unchanged.
        /// </summary>
        public float HullSurfaceZ(float x, float y, float zHint) => SurfaceZCore(x, y, zHint, hull: true, null);

        /// <summary>⭐ <c>CE-4692</c> BL-3 — <see cref="HullSurfaceZ(float, float, float)"/> as <paramref name="doors"/>' view sees it.</summary>
        public float HullSurfaceZ(float x, float y, float zHint, DoorStates? doors) => SurfaceZCore(x, y, zHint, hull: true, doors);

        /// <summary>
        /// ⭐⭐ <c>CE-4692</c> BL-3 (📄 docs/designs/engineering/DESIGN_Bridge_Laying.md §3) — true when <paramref name="w"/> is a laid bridge's deck (<see cref="TerrainWalkable.Obstacle"/>) whose obstacle
        /// no longer stands in the view of <paramref name="doors"/> (<see cref="DoorStates.Decks"/>): it has FALLEN, and is skipped at once — the rebake takes it out of the world later
        /// (R-244 paces that by the wall clock). ⛔ No allocation; false for every other walkable and for a view with no obstacles.
        /// </summary>
        public static bool DeckGone(TerrainWalkable w, DoorStates? doors)
            => w.Obstacle >= 0 && doors?.Decks is { } decks && !decks.Standing(w.Obstacle);

        /// <summary>
        /// ⭐ <c>CE-4692</c> BL-12 — true when (<paramref name="x"/>, <paramref name="y"/>) lies on a STANDING laid-bridge deck walkable whose surface there is within <see cref="LevelMergeDistance"/>
        /// of <paramref name="z"/> (what a hull at that height rests on). Allocation-free; false at once in a world with no decks.
        /// </summary>
        public bool OnDeck(float x, float y, float z, DoorStates? doors) => !float.IsNaN(DeckHeight(x, y, z, doors));

        /// <summary>
        /// ⭐ <c>CE-4692</c> BL-9 — the laid bridge (its obstacle's entity index) whose deck walkable lies under (<paramref name="x"/>, <paramref name="y"/>) with its surface within
        /// <see cref="LevelMergeDistance"/> of <paramref name="z"/> — the SLAB only when <paramref name="slabOnly"/> (the span over the water; a ramp runs onto the bank); −1 for none.
        /// <paramref name="doors"/> null ⇒ every deck the world holds, fallen or not (who stood on a deck as it fell); <paramref name="z"/> NaN ⇒ at any height (the plan footprint). Allocation-free.
        /// </summary>
        public int DeckUnder(float x, float y, float z, DoorStates? doors, bool slabOnly)
        {
            if (!HasObstacleDecks) return -1;
            var p = new Vector2(x, y);
            using var cand = PointCandidates(x, y);
            for (int k = 0; k < cand.WalkableCount; k++)
            {
                var w = Walkables[cand.Walkable(k)];
                if (w.Obstacle < 0 || (slabOnly && w.Kind != TerrainWalkableKind.Slab) || DeckGone(w, doors) || !InBox(p, w.Min, w.Max)) continue;
                for (int t = 0; t + 2 < w.Triangles.Length; t += 3)
                {
                    float? h = PolygonMath.HeightOnTriangle(x, y, w.Vertices[w.Triangles[t]], w.Vertices[w.Triangles[t + 1]], w.Vertices[w.Triangles[t + 2]]);
                    if (h.HasValue && (float.IsNaN(z) || MathF.Abs(h.Value - z) <= LevelMergeDistance)) return w.Obstacle;   // NaN ⇒ at any height (in plan)
                }
            }
            return -1;
        }

        /// <summary>
        /// ⭐ <c>CE-4692</c> BL-12 — the height of the STANDING laid-bridge deck (slab or ramp) whose plan footprint holds (<paramref name="x"/>, <paramref name="y"/>), the highest
        /// if several; NaN for none. What a HULL POINT there rests on: a vehicle is never under a deck, so a corner inside one is on it — 📐 measured live (bl-placed-bridge): a tank's
        /// front corner 0.75 m up the ramp, read with the hull centre's height as the hint, was "out of reach", read the ground, and its trace ran through the ramp. Allocation-free.
        /// </summary>
        public float DeckSurfaceAt(float x, float y, DoorStates? doors) => DeckHeight(x, y, float.NaN, doors);

        /// <summary>
        /// ⭐ <c>CE-4694</c> ② — a BRIDGE DECK walkable: a laid bridge's (<see cref="TerrainWalkable.Obstacle"/>) or an AUTHORED bridge's (a part of a STRUCTURE building, O-2 — no
        /// storeys; a house's slabs belong to a building with storeys). 📐 Found live (stechovice-battle): the hull-point rule (CE-4692) held only for laid decks, so a tank met an
        /// authored bridge's ramp as a wall at its foot (FailedBlocked) — the same defect, the other kind of bridge.
        /// </summary>
        public bool IsDeck(TerrainWalkable w) => w.Obstacle >= 0 || ((uint)w.Building < (uint)Buildings.Count && Buildings[w.Building].Structure);

        /// <summary>The height of the highest STANDING deck (laid or authored: <see cref="IsDeck"/>; a fallen laid one, a collapsed authored one skipped) whose plan footprint holds
        /// (x, y) — within <see cref="LevelMergeDistance"/> of <paramref name="z"/>, or at any height when it is NaN; NaN for none. Allocation-free.</summary>
        private float DeckHeight(float x, float y, float z, DoorStates? doors)
        {
            if (!HasObstacleDecks) return float.NaN;
            var p = new Vector2(x, y);
            float best = float.NaN;
            var dmg = doors?.Damage;
            using var cand = PointCandidates(x, y);
            for (int k = 0; k < cand.WalkableCount; k++)
            {
                var w = Walkables[cand.Walkable(k)];
                if (!IsDeck(w) || DeckGone(w, doors) || (dmg != null && w.Building >= 0 && dmg.Collapsed(w.Building)) || !InBox(p, w.Min, w.Max)) continue;
                for (int t = 0; t + 2 < w.Triangles.Length; t += 3)
                {
                    float? h = PolygonMath.HeightOnTriangle(x, y, w.Vertices[w.Triangles[t]], w.Vertices[w.Triangles[t + 1]], w.Vertices[w.Triangles[t + 2]]);
                    if (!h.HasValue) continue;
                    if ((float.IsNaN(z) || MathF.Abs(h.Value - z) <= LevelMergeDistance) && (float.IsNaN(best) || h.Value > best)) best = h.Value;
                    break;
                }
            }
            return best;
        }

        /// <summary>⭐ <c>CE-4692</c> — true when this world holds a laid bridge's deck (a view then builds its <see cref="DeckTable"/>).</summary>
        public bool HasObstacleDecks
        {
            get
            {
                if (_hasDecks == 0) { _hasDecks = 2; foreach (var w in Walkables) if (IsDeck(w)) { _hasDecks = 1; break; } }   // ⭐ CE-4694 — an authored bridge's deck too
                return _hasDecks == 1;
            }
        }
        private int _hasDecks;   // 0 unknown, 1 yes, 2 no — the world is immutable, so computed once

        /// <summary>
        /// ⭐ <c>CE-4600</c> (B-3; 📄 docs/DESIGN_Vehicle_Breaching.md §3.1 <c>BarrierHit</c>) — the SOLID piece (not a wall panel) that stands over (<paramref name="x"/>,
        /// <paramref name="y"/>) and rises above <paramref name="zHint"/> + a few cm from no higher than a step above it: what a hull's step that "rose like a wall"
        /// met (an obstacle's box, a trunk, a solid building); the tallest such, −1 for none. Allocation-free.
        /// </summary>
        public int SolidUnder(float x, float y, float zHint)
        {
            var p = new Vector2(x, y);
            int best = -1; float top = float.NegativeInfinity;
            using var cand = PointCandidates(x, y);
            for (int k = 0; k < cand.PieceCount; k++)
            {
                int i = cand.Piece(k);
                if (i >= Prisms.Count) continue;
                var prism = Prisms[i];
                if (prism.Panel >= 0 || prism.BaseZ > zHint + StepHeight || prism.TopZ <= zHint + 0.05f) continue;
                if (!InBox(p, prism.Min, prism.Max) || !PolygonMath.Contains(prism.Footprint, p)) continue;
                if (prism.TopZ > top) { top = prism.TopZ; best = i; }
            }
            return best;
        }

        private float SurfaceZCore(float x, float y, float zHint, bool hull, DoorStates? doors)
        {
            var p = new Vector2(x, y);
            float best = float.NegativeInfinity;
            float lowest = float.PositiveInfinity;
            float reach = zHint + StepHeight;
            bool insideSolid = false;

            ConsiderPieces(x, y, reach, hull, doors, ref best, ref lowest, ref insideSolid);
            if (doors?.Frames is { } frames) ConsiderFrames(frames, x, y, zHint, reach, hull, ref best, ref lowest, ref insideSolid);   // ⭐ CE-3606 (C2) — the moving buildings' floors

            // ⭐ CE-4695 — a WALKER within DeckEdgeMargin OUTSIDE a laid deck / ramp stands on it when it is within his step (BL-12's hull rule, for a man). Laid decks
            //   are few: their own short list, not the spatial index (whose point query returns only the pieces over the point).
            if (!hull && HasObstacleDecks)
            {
                var decks = DeckWalkables;
                for (int k = 0; k < decks.Length; k++)
                {
                    var w = Walkables[decks[k]];
                    if (DeckGone(w, doors) || InBox(p, w.Min, w.Max) && InsideWalkable(w, x, y)) continue;   // inside: the loop above has it
                    if (!InBox(p, w.Min - new Vector2(DeckEdgeMargin), w.Max + new Vector2(DeckEdgeMargin))) continue;
                    float? near = null;
                    for (int t = 0; t + 2 < w.Triangles.Length && near == null; t += 3)
                        near = HeightNearTriangleEdge(p, w.Vertices[w.Triangles[t]], w.Vertices[w.Triangles[t + 1]], w.Vertices[w.Triangles[t + 2]], DeckEdgeMargin);
                    if (near.HasValue) Consider(near.Value, reach, ref best, ref lowest);
                }
            }

            // The ground is a candidate unless the point is inside a solid prism (you cannot stand under a
            // building's footprint at ground level — it is solid in v1).
            float ground = GroundHeightAt(x, y);   // ⭐ CE-1034 H1 — the ground HERE, not one flat height
            // ⭐ CE-3593 (A3) — and not where the ground lies INSIDE a buried volume: the ground passing through a room (or a tunnel mouth) is not a floor to stand on
            if (!insideSolid && !(Buried.Count > 0 && InVolume(new Vector3(x, y, ground)))) Consider(ground, reach, ref best, ref lowest);

            if (!float.IsNegativeInfinity(best)) return best;
            return float.IsPositiveInfinity(lowest) ? ground : lowest;
        }

        /// <summary>
        /// The floors and solids of this world's PIECES over (x, y) (no ground, no laid-deck margin): each piece top or walkable within reach is a
        /// candidate (<see cref="Consider"/>); a solid the point stands in sets <paramref name="insideSolid"/>. ⭐ <c>CE-3606</c> — extracted from
        /// <see cref="SurfaceZCore"/> unchanged, so a frame's local world answers by the same rule.
        /// </summary>
        private void ConsiderPieces(float x, float y, float reach, bool hull, DoorStates? doors, ref float best, ref float lowest, ref bool insideSolid)
        {
            var p = new Vector2(x, y);
            using var cand = PointCandidates(x, y);   // ⭐ CE-3279 (a) — every prism, or the index's candidates over (x, y)
            for (int k = 0; k < cand.PieceCount; k++)
            {
                int i = cand.Piece(k);
                if (i >= Prisms.Count) continue;   // a door leaf: the point queries read the prisms only
                var prism = Prisms[i];
                if (!InBox(p, prism.Min, prism.Max) || !PolygonMath.Contains(prism.Footprint, p)) continue;
                // ⭐⭐ CE-13469 (the user, live: "some crowd members got on top of a tree") — a TREE TRUNK is as thin as a wall panel (CE-3111's rule): it never takes the ground away, and its top is nowhere to stand. 📐 A crowd pressed
                //   31 of 196 people a few centimetres into six park trees: the ground was gone there, the trunk's top (15 m) the only surface left, and they stood on it. A felled one's stump and log are low: within reach, as before
                if (prism.Kind == TerrainPrismKind.Tree && prism.TopZ > reach) continue;
                if (IsScreen(prism)) continue;   // ⭐ CE-13036 — a thin screen (a net, a branch roof) is no surface and no solid to stand on or in
                // ⭐ Buildings 5d-2 (live, bt-doors) — a piece that STARTS above reach (a door's lintel at 2.1 m, a window's head)
                //   is OVERHEAD: you stand under it, so it does not take the ground away. ⛔ It did, and an agent walking through a
                //   doorway under an upper floor came out at that floor's height (3 m).
                // ⭐ CE-3111 (live, bt-doors with real 0.9 m doors) — a WALL PANEL (Panel ≥ 0) never takes the ground away: it is thin,
                //   nobody stands inside it, and a mover turning through a narrow doorway clips a jamb by centimetres. ⛔ It did: the
                //   wall's top (3 m) became the only surface, and the agent's Z hint then held it on the upper floor's slab. The same
                //   rule as the ground mesh (TerrainWorldMesh: a panel keeps its ground). Its top is still a candidate surface.
                // ⭐ CE-13020 (MF-1c) — a free-standing solid RAISED a man's height over the ground under it (a dugout's roof, 2 m over the shelter floor) leaves the ground a place to stand: the ground stays a candidate
                //   (⛔ not a building — its base IS the ground, and nobody stands in it). 📌 Found live: a man spawned in the shelter was lifted to 2.0 (the not-yet-carved ground), then onto the roof's top for good.
                if (prism.BaseZ <= reach && prism.Panel < 0 && !(prism.Kind != TerrainPrismKind.Building && GroundHeightAt(x, y) <= prism.BaseZ - StandingClearance)) insideSolid = true;
                if (hull && prism.Panel >= 0) continue;   // ⭐ CE-4598 (D-4) — a panel's top is never a hull's surface
                Consider(prism.TopZ, reach, ref best, ref lowest);
            }

            for (int k = 0; k < cand.WalkableCount; k++)
            {
                var w = Walkables[cand.Walkable(k)];
                if (DeckGone(w, doors)) continue;   // ⭐ CE-4692 BL-3 — a fallen laid bridge carries nobody
                if (!InBox(p, w.Min, w.Max)) continue;
                for (int t = 0; t + 2 < w.Triangles.Length; t += 3)
                {
                    float? z = PolygonMath.HeightOnTriangle(x, y,
                        w.Vertices[w.Triangles[t]], w.Vertices[w.Triangles[t + 1]], w.Vertices[w.Triangles[t + 2]]);
                    if (z.HasValue) { Consider(z.Value, reach, ref best, ref lowest); break; }
                }
            }

        }

        /// <summary>
        /// ⭐⭐ <c>CE-3606</c> (underground C2, design §7.2a) — the moving buildings' floors over (x, y): for each frame whose box holds the point, the world's
        /// vertical through (x, y, zHint) is taken into the frame (where its decks are flat), the frame's own pieces answer there by the same rule
        /// (<see cref="ConsiderPieces"/>), and each local floor height h is returned as the world height where that vertical meets the plane z = h —
        /// so a deck rolled 10° gives the TILTED deck's height under (x, y). The local copy's scratch ground is never asked.
        /// </summary>
        private static void ConsiderFrames(FramePoses frames, float x, float y, float zHint, float reach, bool hull, ref float best, ref float lowest, ref bool insideSolid)
        {
            var at = new Vector3(x, y, zHint);
            for (int i = 0; i < frames.Count; i++)
            {
                ref readonly var f = ref frames[i];
                if (Skipped(in f)) continue;   // ⭐ CE-3753 (H-5) — never its own layout
                if (!f.BoxHolds(at, StepHeight + FrameReachMargin)) continue;
                var o = f.ToLocal(at);
                var d = Vector3.Transform(Vector3.UnitZ, f.Inverse);   // the world's vertical, in the frame
                if (d.Z < 0.2f) continue;   // a frame on its side has no deck under a vertical (beyond ~78°)
                float lb = float.NegativeInfinity, ll = float.PositiveInfinity; bool ls = false;
                // the local reach: the world step, measured along the frame's tilted vertical
                f.Pieces.Local.ConsiderPieces(o.X, o.Y, o.Z + (reach - zHint) * d.Z, hull, f.Doors, ref lb, ref ll, ref ls);
                if (!float.IsNegativeInfinity(lb))
                {
                    // re-ask once where the world vertical meets that floor's plane (a tilted frame moves the point along the deck)
                    float t = (lb - o.Z) / d.Z;
                    var hit = o + t * d;
                    float lb2 = float.NegativeInfinity, ll2 = float.PositiveInfinity; bool ls2 = false;
                    f.Pieces.Local.ConsiderPieces(hit.X, hit.Y, hit.Z + StepHeight, hull, f.Doors, ref lb2, ref ll2, ref ls2);
                    if (!float.IsNegativeInfinity(lb2)) lb = lb2;
                    Consider(zHint + (lb - o.Z) / d.Z, reach, ref best, ref lowest);
                }
                else if (!float.IsPositiveInfinity(ll)) Consider(zHint + (ll - o.Z) / d.Z, reach, ref best, ref lowest);
                insideSolid |= ls;
                if (f.RampDown != 0 && f.RampFloorAt(o, out float rz)) Consider(zHint + (rz - o.Z) / d.Z, reach, ref best, ref lowest);   // ⭐ CE-3749 — down, the ramp is a floor
            }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3607</c> (C3) — the frame whose FLOOR <paramref name="at"/> stands on (within <paramref name="tolerance"/> of its deck, in the frame's
        /// coordinates), or −1: a body standing at that point is aboard it. Asks each frame's own pieces by the floor rule (<see cref="ConsiderPieces"/>);
        /// the first frame in the table wins (frames do not overlap — nesting is C4's). 0 B.
        /// </summary>
        public static int FloorFrameAt(FramePoses frames, Vector3 at, float tolerance)
        {
            for (int i = 0; i < frames.Count; i++)
            {
                ref readonly var f = ref frames[i];
                if (Skipped(in f)) continue;   // ⭐ CE-3753 (H-5) — never its own layout
                if (!f.BoxHolds(at, StepHeight + FrameReachMargin)) continue;
                var o = f.ToLocal(at);
                float lb = float.NegativeInfinity, ll = float.PositiveInfinity; bool ls = false;
                f.Pieces.Local.ConsiderPieces(o.X, o.Y, o.Z + tolerance, false, f.Doors, ref lb, ref ll, ref ls);
                if (!float.IsNegativeInfinity(lb) && MathF.Abs(lb - o.Z) <= tolerance) return i;
                if (f.RampDown != 0 && f.RampFloorAt(o, out float rz) && MathF.Abs(rz - o.Z) <= tolerance) return i;   // ⭐ CE-3749 — on the lowered ramp: still aboard
            }
            return -1;
        }

        /// <summary>⭐ <c>CE-3607</c> — true when a frame's box comes within a step of the line <paramref name="a"/> → <paramref name="b"/>: a body's step there is
        /// traced against the frame's walls (the navmesh knows no moving building, so nothing else keeps him off them).</summary>
        public static bool NearAFrame(FramePoses frames, Vector3 a, Vector3 b)
        {
            const float m = StepHeight + FrameReachMargin;
            for (int i = 0; i < frames.Count; i++)
            {
                ref readonly var f = ref frames[i];
                if (Skipped(in f)) continue;   // ⭐ CE-3753 (H-5) — never its own layout
                if (MathF.Max(a.X, b.X) < f.WorldMin.X - m || MathF.Min(a.X, b.X) > f.WorldMax.X + m
                    || MathF.Max(a.Y, b.Y) < f.WorldMin.Y - m || MathF.Min(a.Y, b.Y) > f.WorldMax.Y + m
                    || MathF.Max(a.Z, b.Z) < f.WorldMin.Z - m || MathF.Min(a.Z, b.Z) > f.WorldMax.Z + m) continue;
                return true;
            }
            return false;
        }

        /// <summary>⭐ <c>CE-3606</c> — how far outside a frame's box (beyond a step) its floors are still asked (m): its walls' thickness and a body's reach.</summary>
        private const float FrameReachMargin = 0.5f;

        /// <summary>
        /// ⭐ <c>CE-4695</c> (backend, cross-lane — user "fix yourself") — how far OUTSIDE a laid deck's / ramp's plan a WALKER still stands on it (m): more than a
        /// man's navmesh radius (0.3 m). 📐 bl-assault-crossing / bl-placed-bridge (measured live): a man's path ran on the ramp's raw edge (x = 78.000, the
        /// ramp's side joins the ground near its foot, so nothing erodes it); a hair outside the triangles the floor was the ground, so he walked BESIDE the ramp
        /// and the deck instead of up them. A floor is still taken only within his step (<see cref="StepHeight"/>), so a man beside the 1.2 m deck stays on the ground.
        /// </summary>
        public const float DeckEdgeMargin = 0.35f;

        /// <summary>⭐ CE-13020 — the headroom a man needs under a raised solid to stand under it (m): a man's height (the infantry navmesh's agent height).</summary>
        public const float StandingClearance = 1.8f;

        private int[]? _deckWalkables;

        /// <summary>⭐ CE-4695 — the indices of the LAID-deck walkables (<see cref="TerrainWalkable.Obstacle"/> ≥ 0), built once (a world's walkables never change).</summary>
        private int[] DeckWalkables
        {
            get
            {
                var cached = System.Threading.Volatile.Read(ref _deckWalkables);
                if (cached != null) return cached;
                var list = new List<int>();
                for (int i = 0; i < Walkables.Count; i++) if (Walkables[i].Obstacle >= 0) list.Add(i);
                var built = list.ToArray();
                System.Threading.Volatile.Write(ref _deckWalkables, built);   // a benign race: every builder makes the same array
                return built;
            }
        }

        private static bool InsideWalkable(TerrainWalkable w, float x, float y)
        {
            for (int t = 0; t + 2 < w.Triangles.Length; t += 3)
                if (PolygonMath.HeightOnTriangle(x, y, w.Vertices[w.Triangles[t]], w.Vertices[w.Triangles[t + 1]], w.Vertices[w.Triangles[t + 2]]).HasValue) return true;
            return false;
        }

        /// <summary>The height of triangle (<paramref name="a"/>, <paramref name="b"/>, <paramref name="c"/>) at its edge point nearest <paramref name="p"/> (plan), when that
        /// point is within <paramref name="margin"/>; else null. Allocation-free.</summary>
        private static float? HeightNearTriangleEdge(Vector2 p, Vector3 a, Vector3 b, Vector3 c, float margin)
        {
            float bestD = margin * margin; float? z = null;
            Edge(a, b); Edge(b, c); Edge(c, a);
            return z;

            void Edge(Vector3 u, Vector3 v)
            {
                var u2 = new Vector2(u.X, u.Y); var d = new Vector2(v.X, v.Y) - u2;
                float len2 = d.LengthSquared();
                float t = len2 > 1e-9f ? Math.Clamp(Vector2.Dot(p - u2, d) / len2, 0f, 1f) : 0f;
                float dist2 = Vector2.DistanceSquared(p, u2 + d * t);
                if (dist2 <= bestD) { bestD = dist2; z = u.Z + (v.Z - u.Z) * t; }
            }
        }

        /// <summary>Surfaces closer than this merge into one LEVEL (a ramp foot meeting the ground is not a second level).</summary>
        public const float LevelMergeDistance = 0.3f;

        /// <summary>
        /// ⭐ <c>CE-1017</c> S2 — the LEVELS at (<paramref name="x"/>, <paramref name="y"/>): every surface there, ascending,
        /// merged within <see cref="LevelMergeDistance"/>. 🔒 Level 0 is ALWAYS <see cref="GroundZ"/> — in the open AND inside
        /// a building footprint (the roof is an explicit +n); <paramref name="groundIndex"/> is its index in the result, so
        /// level <c>n</c> is <c>result[groundIndex + n]</c>. A surface within the merge distance of the ground merges INTO
        /// level 0; any other cluster stands at its HIGHEST member (so an entity never lands inside the thicker one).
        /// 📄 docs/DESIGN_Add_Entity_Picker.md §2b–§2c (D6b rev 4/5).
        /// </summary>
        public float[] SurfacesAt(float x, float y, out int groundIndex) => SurfacesAt(x, y, out groundIndex, null);

        /// <summary>⭐ <c>CE-4692</c> BL-3 — <see cref="SurfacesAt(float, float, out int)"/> as <paramref name="doors"/>' view sees it (a fallen deck is no level).</summary>
        public float[] SurfacesAt(float x, float y, out int groundIndex, DoorStates? doors)
        {
            float ground = GroundHeightAt(x, y);   // ⭐ CE-1034 H1 — level 0 is the ground at (x, y)
            var p = new Vector2(x, y);
            var below = new List<float>();
            var above = new List<float>();
            void Add(float z)
            {
                if (z < ground - LevelMergeDistance) below.Add(z);
                else if (z > ground + LevelMergeDistance) above.Add(z);
                // else: merges into the ground level
            }

            using var cand = PointCandidates(x, y);   // ⭐ CE-3279 (a)
            for (int k = 0; k < cand.PieceCount; k++)
            {
                int i = cand.Piece(k);
                if (i >= Prisms.Count) continue;   // a door leaf
                var prism = Prisms[i];
                if (InBox(p, prism.Min, prism.Max) && PolygonMath.Contains(prism.Footprint, p) && !IsScreen(prism)) Add(prism.TopZ);
            }

            for (int k = 0; k < cand.WalkableCount; k++)
            {
                var w = Walkables[cand.Walkable(k)];
                if (DeckGone(w, doors)) continue;   // ⭐ CE-4692 BL-3
                if (!InBox(p, w.Min, w.Max)) continue;
                for (int t = 0; t + 2 < w.Triangles.Length; t += 3)
                {
                    float? z = PolygonMath.HeightOnTriangle(x, y,
                        w.Vertices[w.Triangles[t]], w.Vertices[w.Triangles[t + 1]], w.Vertices[w.Triangles[t + 2]]);
                    if (z.HasValue) { Add(z.Value); break; }
                }
            }

            var levels = new List<float>(below.Count + above.Count + 1);
            MergeAscending(below, levels);
            groundIndex = levels.Count;
            levels.Add(ground);
            MergeAscending(above, levels);
            return levels.ToArray();
        }

        /// <inheritdoc cref="SurfacesAt(float, float, out int)"/>
        public float[] SurfacesAt(float x, float y) => SurfacesAt(x, y, out _);

        /// <summary>
        /// ⭐ <c>CE-1017</c> S2 — the Z of <paramref name="level"/> at (<paramref name="x"/>, <paramref name="y"/>): 0 = the
        /// ground, +n = the n-th level above, −n = the n-th below; past the top ⇒ the HIGHEST, past the bottom ⇒ the LOWEST.
        /// The one function the creating node, the placement ghost and "move to level" share.
        /// </summary>
        public float ResolveLevel(float x, float y, int level)
        {
            var levels = SurfacesAt(x, y, out int ground);
            long i = (long)ground + level;
            if (i < 0) i = 0;
            if (i >= levels.Length) i = levels.Length - 1;
            return levels[i];
        }

        private static void MergeAscending(List<float> zs, List<float> into)
        {
            zs.Sort();
            int start = 0;
            for (int i = 1; i <= zs.Count; i++)
            {
                if (i < zs.Count && zs[i] - zs[start] <= LevelMergeDistance) continue;
                if (i > start) into.Add(zs[i - 1]);   // the cluster's highest member
                start = i;
            }
        }

        /// <summary>
        /// ⭐ <c>CE-3279</c> (a) — true when (<paramref name="x"/>, <paramref name="y"/>) is inside ANY prism's footprint (a building is
        /// solid at every height): the stand-in's "nobody stands here" rule (<see cref="TerrainWorldQuery.TryStandAt"/>), narrowed
        /// through <see cref="SpatialIndex"/> like every point query.
        /// </summary>
        /// <summary>⭐ CE-13021 (NR-3) — whether any prism of this world is of a material that catches flyers (an anti-drone net): a world with none answers <c>FlyerCaught</c> false at no cost. Computed once.</summary>
        public bool HasFlyerCatchers => _hasCatchers ??= ComputeHasCatchers();
        private bool? _hasCatchers;
        private bool ComputeHasCatchers()
        {
            foreach (var p in Prisms) if (p.Material is { CatchesFlyers: true }) return true;
            return false;
        }

        /// <summary>⭐ <c>CE-13036</c> (VT-10) — a SCREEN: a prism thinner than this vertically (m) — an anti-drone net's canopy, a foxhole's branch roof — is overhead concealment, not a floor and not a solid: nobody stands on it or in it.</summary>
        public const float ScreenThickness = 0.3f;
        public static bool IsScreen(TerrainPrism prism) => prism.TopZ - prism.BaseZ < ScreenThickness && prism.Kind != TerrainPrismKind.Building;

        public bool InsideFootprint(float x, float y)
        {
            var p = new Vector2(x, y);
            using var cand = PointCandidates(x, y);
            for (int k = 0; k < cand.PieceCount; k++)
            {
                int i = cand.Piece(k);
                if (i >= Prisms.Count) continue;   // a door leaf
                var prism = Prisms[i];
                if (InBox(p, prism.Min, prism.Max) && PolygonMath.Contains(prism.Footprint, p)) return true;
            }
            return false;
        }

        /// <summary>
        /// ⭐ <c>CE-4366</c> (L-4) — true when (<paramref name="x"/>, <paramref name="y"/>) is inside a prism's footprint whose height band
        /// overlaps the open interval (<paramref name="zLo"/>, <paramref name="zHi"/>) — <c>TopZ &gt; zLo</c> and <c>BaseZ &lt; zHi</c>. Through
        /// <see cref="SpatialIndex"/> like <see cref="InsideFootprint(float, float)"/>; the cover build's "something stands here" asked it by
        /// scanning every prism (52 s on the scale terrain).
        /// </summary>
        public bool InsideFootprint(float x, float y, float zLo, float zHi)
        {
            var p = new Vector2(x, y);
            using var cand = PointCandidates(x, y);
            for (int k = 0; k < cand.PieceCount; k++)
            {
                int i = cand.Piece(k);
                if (i >= Prisms.Count) continue;   // a door leaf
                var prism = Prisms[i];
                if (!InBox(p, prism.Min, prism.Max) || prism.TopZ <= zLo || prism.BaseZ >= zHi || IsScreen(prism)) continue;
                if (PolygonMath.Contains(prism.Footprint, p)) return true;
            }
            return false;
        }

        /// <summary>How far above and below a point query's vertical segment reaches (m) — past any terrain's height.</summary>
        private const float PointQueryReach = 1e4f;

        /// <summary>
        /// ⭐ <c>CE-3279</c> (a) — the pieces and walkables a POINT query visits: a vertical segment through (x, y) touches every box
        /// that covers it, so the index's candidates are a superset of the pieces over the point, in ascending order — the same
        /// construction as the segment queries, so the answers are identical. 📐 Without it a point placement on demo-city scanned
        /// every prism (0.4 ms a point, 0.7 s of an EQS solve).
        /// </summary>
        private CandidateSet PointCandidates(float x, float y)
            => new(this, new Vector3(x, y, -PointQueryReach), new Vector3(x, y, PointQueryReach),
                   Prisms.Count + QueryLeaves.Count);

        /// <summary>
        /// ⭐ CE-1035 Q0 (<c>docs/DESIGN_World_Query_Seam.md</c> WQ-D) — an optional spatial index that narrows the pieces and
        /// walkables a segment query (and, since CE-3279, a point query) examines. Null (the default) = every piece, exactly as before. It only ever NARROWS: the
        /// per-piece maths below is unchanged, so an index that returns a superset of the true crossings, in ascending order,
        /// gives identical answers. Set once after the world is built; a derived world (<see cref="StaticObstacles"/>) has none.
        /// </summary>
        public ITerrainSpatialIndex? SpatialIndex { get; set; }

        /// <summary>The pieces (prisms, then door leaves when doors exist) and walkables one segment query visits.</summary>
        private ref struct CandidateSet
        {
            private readonly int[]? _pieces;
            private readonly int[]? _walkables;
            public readonly int PieceCount;
            public readonly int WalkableCount;

            public CandidateSet(TerrainWorld world, Vector3 from, Vector3 to, int pieceTotal)
            {
                var index = world.SpatialIndex;
                if (index == null)
                {
                    _pieces = null; _walkables = null;
                    PieceCount = pieceTotal; WalkableCount = world.Walkables.Count;
                    return;
                }
                _pieces = System.Buffers.ArrayPool<int>.Shared.Rent(Math.Max(1, pieceTotal));   // ⭐ R-220 — pooled, no allocation once warm
                _walkables = System.Buffers.ArrayPool<int>.Shared.Rent(Math.Max(1, world.Walkables.Count));
                index.Candidates(from, to, pieceTotal, _pieces, out int pc, _walkables, out int wc);
                PieceCount = pc; WalkableCount = wc;
            }

            public readonly int Piece(int k) => _pieces == null ? k : _pieces[k];
            public readonly int Walkable(int k) => _walkables == null ? k : _walkables[k];

            public readonly void Dispose()
            {
                if (_pieces != null) System.Buffers.ArrayPool<int>.Shared.Return(_pieces);
                if (_walkables != null) System.Buffers.ArrayPool<int>.Shared.Return(_walkables);
            }
        }

        /// <summary>
        /// ⭐ True when the straight sight line <paramref name="from"/>→<paramref name="to"/> is blocked by the
        /// terrain: its SIGHT TRANSMITTANCE is below <see cref="SightThreshold"/> — the product of the materials of the
        /// solid pieces it passes within their height (concrete/brick 0, chain-link 0.85, hedge 0.3, §3c M3), with any
        /// slab/ramp it crosses opaque. Dynamic obstacles (entities) are not part of the world — the LOS strategy adds them.
        /// <para>⭐ Buildings programme Stage 3 (sight half): the SAME rule <see cref="QuerySight"/> reports, so
        /// <c>GET /terrain/query</c> and perception agree. A prism with no material reads as opaque (concrete), so every
        /// world built before materials behaves exactly as before.</para>
        /// </summary>
        /// <param name="doors">⭐ R-219 — the door states of the caller's view (<see cref="DoorStates.Of(Fdp.Core.ISimulationView, TerrainWorld)"/>); null = as authored.</param>
        /// <summary>
        /// ⭐⭐ <c>CE-4591</c> (P-4, D-1) — does the line dip under the GROUND as <paramref name="doors"/>' view sees it: the height grid, lowered and rimmed by
        /// the view's craters (<see cref="DoorStates.Craters"/>). With no crater near the line this is the grid's own answer, unchanged. The yes/no form.
        /// </summary>
        public bool GroundCrosses(Vector3 from, Vector3 to, DoorStates? doors)
        {
            if (IsFar(from, to)) return GroundCrossesFar(from, to, doors, wholeCrest: false, out _, out _);   // ⭐ CE-5100 — the bulge and the sea horizon
            if (Buried.Count == 0) return GroundCrossesCore(from, to, doors);
            return GroundCrossesBuried(from, to, doors, out _, out _, wholeCrest: false);
        }

        /// <summary>⭐ <c>CE-4591</c> — <see cref="GroundCrosses(Vector3, Vector3, DoorStates?)"/> with where the line enters the ground and the crest over its crossing.</summary>
        public bool GroundCrosses(Vector3 from, Vector3 to, DoorStates? doors, out float t, out float crest)
        {
            if (IsFar(from, to)) return GroundCrossesFar(from, to, doors, wholeCrest: true, out t, out crest);
            if (Buried.Count == 0) return GroundCrossesCore(from, to, doors, out t, out crest);
            return GroundCrossesBuried(from, to, doors, out t, out crest, wholeCrest: true);
        }

        private bool GroundCrossesCore(Vector3 from, Vector3 to, DoorStates? doors)
        {
            if (doors?.Craters is { } craters && !craters.Misses(from, to)) return craters.GroundCrosses(this, from, to, wholeCrest: false, out _, out _);
            if (_outer != null || !OneGrid) return GroundCrossesComposed(from, to, doors, wholeCrest: false, bare: false, out _, out _);   // ⭐ CE-5093 (B2 ②), CE-5094 (B3 ①)
            var grid = OneGridFor(bare: doors != null);   // ⭐ CE-4591 — a view's truth is the bare ground + ITS craters; no view reads the cache
            return grid != null && grid.Crosses(from, to);
        }

        private bool GroundCrossesCore(Vector3 from, Vector3 to, DoorStates? doors, out float t, out float crest)
        {
            if (doors?.Craters is { } craters && !craters.Misses(from, to)) return craters.GroundCrosses(this, from, to, wholeCrest: true, out t, out crest);
            t = 1f; crest = float.NegativeInfinity;
            if (_outer != null || !OneGrid) return GroundCrossesComposed(from, to, doors, wholeCrest: true, bare: false, out t, out crest);   // ⭐ CE-5093 (B2 ②), CE-5094 (B3 ①)
            var grid = OneGridFor(bare: doors != null);
            return grid != null && grid.Crosses(from, to, out t, out crest);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-5093</c> (sparse terrain B2 ②, docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §15.1; spike Z4: 0 misses against a brute-force march) — the
        /// ground trace over the COMPOSED ground: the ray's shadow is split where it crosses the fine rectangle, the seam band (one outer cell) and the outer's own
        /// rectangle; each piece is traced on ITS ground — the fine grid inside, a 1 m march in the seam (so the trace and <see cref="InEarth"/> agree there), the
        /// outer grid beyond, nothing past the outer (beyond is scenery, untraced); a piece BOUNDARY under the ground is a crossing there (the joint rule —
        /// ⛔ today's <c>Crosses</c> per grid alone would miss a hill entered exactly at a grid's edge: an end under the ground is its malformed query).
        /// An END under the ground stays the malformed query it always was (no crossing). No allocation.
        /// </summary>
        private bool GroundCrossesComposed(Vector3 from, Vector3 to, DoorStates? doors, bool wholeCrest, bool bare, out float tHit, out float crest)
        {
            tHit = 1f; crest = float.NegativeInfinity;
            if (Under(from, doors, bare) || Under(to, doors, bare)) return false;
            var ins = Insets;
            var outer = _outer;
            bool useBare = bare || doors != null;
            float seam = outer?.SeamM ?? 0f;
            int cap = 6 + 8 * ins.Count;
            Span<float> ts = cap <= 128 ? stackalloc float[128] : new float[cap];   // ⚠ allocates only past 15 insets
            int n = 0;
            ts[n++] = 0f; ts[n++] = 1f;
            for (int k = 0; k < ins.Count; k++)
            {
                var s = ins[k];
                Cuts(from, to, s.Min.X, s.Min.Y, s.Max.X, s.Max.Y, ts, ref n);
                if (seam > 0f) Cuts(from, to, s.Min.X - seam, s.Min.Y - seam, s.Max.X + seam, s.Max.Y + seam, ts, ref n);
            }
            if (outer != null) Cuts(from, to, outer.Min.X, outer.Min.Y, outer.Max.X, outer.Max.Y, ts, ref n);
            for (int i = 1; i < n; i++) { float v = ts[i]; int k = i - 1; while (k >= 0 && ts[k] > v) { ts[k + 1] = ts[k]; k--; } ts[k + 1] = v; }   // insertion sort: deterministic
            for (int i = 0; i + 1 < n; i++)
            {
                float ta = ts[i], tb = ts[i + 1];
                if (tb - ta < 1e-6f) continue;
                var pa = Vector3.Lerp(from, to, ta); var pb = Vector3.Lerp(from, to, tb);
                if (ta > 0f && Under(pa, doors, bare)) { tHit = ta; crest = Ground(pa.X, pa.Y, doors, bare); return true; }   // the joint rule
                var mid = Vector3.Lerp(pa, pb, 0.5f);
                float t = 1f, c = float.NegativeInfinity;
                bool hit;
                TerrainInset? holder = null; float nd = float.MaxValue;
                for (int k = 0; k < ins.Count; k++)
                {
                    if (ins[k].InRect(mid.X, mid.Y)) { holder = ins[k]; break; }
                    nd = MathF.Min(nd, ins[k].DistanceTo(mid.X, mid.Y));
                }
                if (holder != null)
                {
                    var grid = useBare ? holder.SimHeight : holder.Height;
                    hit = wholeCrest ? grid.Crosses(pa, pb, out t, out c) : grid.Crosses(pa, pb);
                }
                else if (nd < seam) hit = SeamCrosses(pa, pb, doors, bare, out t, out c);
                else if (outer != null && outer.Covers(mid.X, mid.Y)) hit = wholeCrest ? outer.Grid.Crosses(pa, pb, out t, out c) : outer.Grid.Crosses(pa, pb);
                else continue;   // between insets with no outer, or past the outer: untraced (the beyond is scenery)
                if (hit) { if (wholeCrest) { tHit = ta + (tb - ta) * t; crest = c; } return true; }
            }
            return false;
        }

        /// <summary>⭐ <c>CE-5094</c> — the one-grid terrain's grid (null over a flat one): the cache, or the bare grid for a view.</summary>
        private TerrainHeightGrid? OneGridFor(bool bare) => Insets is { Count: 1 } ins ? (bare ? ins[0].SimHeight : ins[0].Height) : null;

        private bool Under(Vector3 p, DoorStates? doors, bool bare) => p.Z < Ground(p.X, p.Y, doors, bare) - TerrainHeightGrid.EndTolerance;
        private float Ground(float x, float y, DoorStates? doors, bool bare) => bare ? BareGroundHeightAt(x, y) : GroundHeightAt(x, y, doors);

        /// <summary>
        /// ⭐ <c>CE-5093</c> (B2 ②b) — the trace over the BARE ground (no crater, the bake's cache excluded): the crater trace's plain pieces ask this. With an outer it is the
        /// composed walk over the bare ground; without one it is <see cref="SimHeight"/>'s own walk, exactly as before.
        /// </summary>
        internal bool BareCrosses(Vector3 a, Vector3 b, bool wholeCrest, out float t, out float crest)
        {
            t = 1f; crest = float.NegativeInfinity;
            if (_outer != null || !OneGrid) return GroundCrossesComposed(a, b, null, wholeCrest, bare: true, out t, out crest);
            var grid = OneGridFor(bare: true);
            return grid != null && (wholeCrest ? grid.Crosses(a, b, out t, out crest) : grid.Crosses(a, b));
        }

        /// <summary>⭐ CE-5093 — the seam band's piece: marched every metre against the composed ground (≤ one outer cell ⇒ ≤ ~30 samples).</summary>
        private bool SeamCrosses(Vector3 a, Vector3 b, DoorStates? doors, bool bare, out float t, out float crest)
        {
            t = 1f; crest = float.NegativeInfinity;
            float len = MathF.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Y - a.Y) * (b.Y - a.Y));
            int steps = Math.Max(1, (int)MathF.Ceiling(len));
            for (int i = 1; i < steps; i++)
            {
                float u = i / (float)steps;
                var q = Vector3.Lerp(a, b, u);
                float g = Ground(q.X, q.Y, doors, bare);
                crest = MathF.Max(crest, g);
                if (q.Z < g - TerrainHeightGrid.EndTolerance) { t = u; return true; }
            }
            return false;
        }

        /// <summary>⭐ CE-5093 — the parameters (0..1) where the segment's shadow crosses the edges of a rectangle, appended to <paramref name="ts"/>.</summary>
        private static void Cuts(Vector3 a, Vector3 b, float x0, float y0, float x1, float y1, Span<float> ts, ref int n)
        {
            float dx = b.X - a.X, dy = b.Y - a.Y;
            if (MathF.Abs(dx) > 1e-6f)
            {
                for (int e = 0; e < 2; e++)
                {
                    float x = e == 0 ? x0 : x1, t = (x - a.X) / dx;
                    if (t > 0f && t < 1f && n < ts.Length) { float y = a.Y + t * dy; if (y >= y0 && y <= y1) ts[n++] = t; }
                }
            }
            if (MathF.Abs(dy) > 1e-6f)
            {
                for (int e = 0; e < 2; e++)
                {
                    float y = e == 0 ? y0 : y1, t = (y - a.Y) / dy;
                    if (t > 0f && t < 1f && n < ts.Length) { float x = a.X + t * dx; if (x >= x0 && x <= x1) ts[n++] = t; }
                }
            }
        }

        // ── ⭐⭐ CE-3593 (underground stage A, DESIGN_Buried_Buildings_And_Moving_Rooms §4) — the ground rule: earth is solid everywhere EXCEPT inside a buried volume ───────────────

        /// <summary>The buried volumes (one per storey whose space reaches under the ground); empty ⇒ every query below is the plain ground's, with no extra work.</summary>
        public IReadOnlyList<BuriedVolume> Buried { get; init; } = Array.Empty<BuriedVolume>();

        /// <summary>⭐ <c>CE-3723</c> (LT-12 B) — the PLACED ladders (ladder entities), laid in by the obstacle bake (<see cref="TerrainObstacles.With(TerrainWorld, IReadOnlyList{TerrainPrism}, BuildingDamageTable?, CraterTable?, FelledTrees?, MinefieldSet?, IReadOnlyList{TerrainWalkable}?, CollapsedSolids?, IReadOnlyList{TerrainPlacedLadder}?)"/>); the navmesh's <see cref="Fdp.Toolkit.Navigation.LadderLinks"/> reads them beside the buildings' ladders.</summary>
        public IReadOnlyList<TerrainPlacedLadder> PlacedLadders { get; init; } = Array.Empty<TerrainPlacedLadder>();

        /// <summary>⭐ Is <paramref name="p"/> inside some buried volume (its space — NOT earth though the ground lies above it)? No allocation.</summary>
        public bool InVolume(Vector3 p)
        {
            var list = Buried;
            for (int i = 0; i < list.Count; i++) if (list[i].Contains(p)) return true;
            return false;
        }

        /// <summary>
        /// ⭐⭐ THE ONE TEST — a point is IN EARTH when it is under the ground (as <paramref name="doors"/>' view sees it, craters included) AND outside every buried volume. Every reader of "is it solid ground
        /// here" asks this; ⛔ none re-derives it. Read-only over immutable data, no allocation: parallel-safe.
        /// </summary>
        public bool InEarth(Vector3 p, DoorStates? doors = null)
            => p.Z < GroundHeightAt(p.X, p.Y, doors) - TerrainHeightGrid.EndTolerance && !InVolume(p);

        /// <summary>
        /// ⭐ CE-3425 — an UPPER BOUND of <see cref="GroundHeightAt(float, float, DoorStates?)"/> over the ground shadow of <paramref name="a"/>→<paramref name="b"/> (its bounding box): a point above it is
        /// never <see cref="InEarth"/>. ONE grid, the box inside the terrain's rectangle and no crater under the segment ⇒ the grid's block maxima; any other case (several insets, the outer / beyond
        /// ground, a crater) ⇒ +∞ (no bound — the caller samples as before). No allocation.
        /// </summary>
        public float GroundCeiling(Vector3 a, Vector3 b, DoorStates? doors)
        {
            if (doors?.Craters is { } craters && !craters.Misses(a, b)) return float.PositiveInfinity;
            var r = Rect;
            if (r.Valid && (MathF.Min(a.X, b.X) < r.MinX || MathF.Max(a.X, b.X) > r.MaxX || MathF.Min(a.Y, b.Y) < r.MinY || MathF.Max(a.Y, b.Y) > r.MaxY)) return float.PositiveInfinity;
            var ins = Insets;
            if (ins.Count == 0) return GroundZ;
            if (!ins[0].Whole) return float.PositiveInfinity;
            var grid = doors == null ? ins[0].Height : ins[0].SimHeight;   // the grid GroundHeightAt(x, y, doors) samples: no view ⇒ the cache, a view ⇒ the bare ground
            return grid.HighestIn(a.X, a.Y, b.X, b.Y);
        }

        private bool GroundCrossesBuried(Vector3 from, Vector3 to, DoorStates? doors, out float tHit, out float crest, bool wholeCrest)
        {
            tHit = 1f; crest = float.NegativeInfinity;
            // 1. the parts of the line inside a volume (air), merged
            Span<float> iv = stackalloc float[2 * 24];
            int n = 0;
            var list = Buried;
            for (int i = 0; i < list.Count; i++) list[i].InsideIntervals(from, to, iv, ref n);
            if (n == 0) return wholeCrest ? GroundCrossesCore(from, to, doors, out tHit, out crest) : GroundCrossesCore(from, to, doors);
            for (int i = 2; i < n; i += 2)   // sort pairs by start (insertion), then merge
            {
                float s = iv[i], e = iv[i + 1]; int k = i - 2;
                while (k >= 0 && iv[k] > s) { iv[k + 2] = iv[k]; iv[k + 3] = iv[k + 1]; k -= 2; }
                iv[k + 2] = s; iv[k + 3] = e;
            }
            int m = 0;
            for (int i = 0; i < n; i += 2)
            {
                if (m >= 2 && iv[i] <= iv[m - 1] + 1e-6f) { iv[m - 1] = MathF.Max(iv[m - 1], iv[i + 1]); continue; }
                iv[m++] = iv[i]; iv[m++] = iv[i + 1];
            }
            // 2. the pieces OUTSIDE the volumes: a piece end that is a volume's boundary lies in earth when it is under the ground (the line goes on into earth); a piece end that is a real end under the
            //    ground stays the malformed query it was (no crossing)
            float cur = 0f;
            for (int i = 0; i <= m; i += 2)
            {
                float ta = cur, tb = i < m ? iv[i] : 1f;
                if (tb - ta > 1e-5f)
                {
                    var pa = Vector3.Lerp(from, to, ta); var pb = Vector3.Lerp(from, to, tb);
                    if (ta > 0f && pa.Z < GroundHeightAt(pa.X, pa.Y, doors) - TerrainHeightGrid.EndTolerance) { tHit = ta; crest = GroundHeightAt(pa.X, pa.Y, doors); return true; }
                    if (tb < 1f && pb.Z < GroundHeightAt(pb.X, pb.Y, doors) - TerrainHeightGrid.EndTolerance) { tHit = ta + (tb - ta) * 0.5f; crest = GroundHeightAt(pb.X, pb.Y, doors); return true; }
                    float t = 1f, c = float.NegativeInfinity;
                    bool hit = wholeCrest ? GroundCrossesCore(pa, pb, doors, out t, out c) : GroundCrossesCore(pa, pb, doors);
                    if (hit) { if (wholeCrest) { tHit = ta + (tb - ta) * t; crest = c; } return true; }
                }
                if (i < m) cur = iv[i + 1];
            }
            return false;
        }

        /// <summary>⭐ <c>CE-4591</c> (D-1) — the ground at (<paramref name="x"/>, <paramref name="y"/>) as <paramref name="doors"/>' view sees it: the bare ground + its craters (no view: the cache).</summary>
        public float GroundHeightAt(float x, float y, DoorStates? doors)
            => doors == null ? GroundHeightAt(x, y)
               : doors.Craters is { } craters ? BareGroundHeightAt(x, y) + craters.Offset(x, y) : BareGroundHeightAt(x, y);

        public bool SegmentBlocked(Vector3 from, Vector3 to, DoorStates? doors = null)
        {
            long t0 = Fdp.Toolkit.Diagnostics.QueryTimings.Begin();
            var r = SegmentBlockedCore(from, to, doors) || (doors?.Frames is { } frames && FramesBlock(frames, from, to));   // ⭐ CE-3606 (C2) — a moving building's walls block too
            Fdp.Toolkit.Diagnostics.QueryTimings.End(S_SegmentBlocked, t0);
            return r;
        }
        /// <summary>⭐⭐ <c>CE-3606</c> (C2) — true when a frame's pieces block the segment: each frame whose box the segment's box meets asks its own pieces
        /// in its own coordinates (its openings let sight through, its walls and shut doors do not — the static rule). The local copy has no height
        /// grid, so its flat ground never blocks (a line below it is "malformed" and ignored by the ground trace).</summary>
        internal static bool FramesBlock(FramePoses frames, Vector3 from, Vector3 to)   // ⭐ CE-3745 (H-10) — internal: the smoke path asks it too
        {
            var lo = Vector3.Min(from, to); var hi = Vector3.Max(from, to);
            for (int i = 0; i < frames.Count; i++)
            {
                ref readonly var f = ref frames[i];
                if (Skipped(in f)) continue;   // ⭐ CE-3753 (H-5) — never its own layout
                if (hi.X < f.WorldMin.X || lo.X > f.WorldMax.X || hi.Y < f.WorldMin.Y || lo.Y > f.WorldMax.Y || hi.Z < f.WorldMin.Z || lo.Z > f.WorldMax.Z) continue;
                var lf = f.ToLocal(from); var lt = f.ToLocal(to);
                if (f.Pieces.Local.SegmentBlockedCore(lf, lt, f.Doors)) return true;   // ⭐ CE-3609 (C5) — its own doors as this view sees them
                if (f.RampOn != 0 && f.RampSegment(lf, lt, out _, out _)) return true;   // ⭐ CE-3749 — the ramp's steel slab
            }
            return false;
        }

        private static readonly int S_SegmentBlocked = Fdp.Toolkit.Diagnostics.QueryTimings.Slot("terrain.SegmentBlocked");   // ⭐ CE-3427

        private bool SegmentBlockedCore(Vector3 from, Vector3 to, DoorStates? doors = null)
        {
            float transmittance = 1f;
            // ⭐ CE-1034 H2 (TH-D) — a HILL blocks sight: the ground trace over the height grid (opaque). Without a grid the ground is
            //   flat and no line between two points above it can dip under it. Under the ground at either end = malformed, ignored.
            if (GroundCrosses(from, to, doors)) return true;   // ⭐ CE-4591 (D-1) — over the craters of the caller's view
            // ⭐ CE-4369 (L-7, R-4190 T-2) — the WOODS: visibility lost per metre below the canopy, scaled by the trees per hectare
            if (Woods is { } woods)
            {
                transmittance *= woods.Transmittance(from, to, this, out _);
                if (transmittance < SightThreshold) return true;
            }
            var a = new Vector2(from.X, from.Y);
            var b = new Vector2(to.X, to.Y);
            var segMin = Vector2.Min(a, b);
            var segMax = Vector2.Max(a, b);

            // ⭐ Stage 5 — the prisms, then the leaves of doors that are shut (a closed/locked door is a panel; open = a gap)
            var leaves = QueryLeaves;   // ⭐ CE-5032 GW-1 — the door leaves, then the panes
            int maxV = MaxFootprintVertices;
            Span<float> ts = maxV + 2 <= 256 ? stackalloc float[maxV + 2] : new float[maxV + 2];
            Span<(float T0, float T1)> iv = maxV + 1 <= 256 ? stackalloc (float, float)[maxV + 1] : new (float, float)[maxV + 1];
            var dmg = doors?.Damage;   // ⭐ CE-4391 S-2 — collapsed buildings: their pieces are skipped, their rubble crossed
            var felled = doors?.Trees;
            var solids = doors?.Solids;   // ⭐ CE-11116
            int rubbleCount = dmg?.RubbleArray.Length ?? 0;
            var fallen = felled?.PiecesStandingIn(this);   // ⭐ CE-13046 — before the rebake: a felled trunk is its stump and its log for this view
            int fallenCount = fallen?.Length ?? 0;
            using var cand = new CandidateSet(this, from, to, Prisms.Count + leaves.Count);   // ⭐ CE-1035 Q0 — every piece, or the index's candidates
            for (int k = 0; k < cand.PieceCount + rubbleCount + fallenCount; k++)
            {
                int pi = k < cand.PieceCount ? cand.Piece(k) : -1;
                TerrainPrism prism;
                if (pi < 0) prism = k - cand.PieceCount < rubbleCount ? dmg!.RubbleArray[k - cand.PieceCount] : fallen![k - cand.PieceCount - rubbleCount];
                else
                {
                    if (pi >= Prisms.Count && LeafOpen(pi - Prisms.Count, doors)) continue;
                    prism = pi < Prisms.Count ? Prisms[pi] : leaves[pi - Prisms.Count];
                    if (dmg != null && prism.Building >= 0 && dmg.Collapsed(prism.Building)) continue;
                    if (felled != null && felled.Felled(prism)) continue;   // ⭐ CE-4603 (B-6) — a felled trunk is gone for this view
                    if (solids != null && solids.Collapsed(prism)) { if (SolidBuildings.RubbleOf(this, prism) is not { } heap) continue; prism = heap; }   // ⭐ CE-11116 (R-4232) — a collapsed solid is its rubble mound for this view; its roof cap is gone
                }
                if (!BoxesOverlap(segMin, segMax, prism.Min, prism.Max)) continue;
                foreach (var (t0, t1) in iv.Slice(0, PolygonMath.InsideIntervals(prism.Footprint, a, b, ts, iv)))   // ⭐ R-220 — no allocation
                {
                    float z0 = from.Z + ((to.Z - from.Z) * t0);
                    float z1 = from.Z + ((to.Z - from.Z) * t1);
                    if (MathF.Min(z0, z1) < prism.TopZ && MathF.Max(z0, z1) > prism.BaseZ)
                    {
                        if (pi >= 0 && (pi < Prisms.Count || IsPaneLeaf(pi - Prisms.Count)) && prism.Panel >= 0 && doors?.Damage != null)   // ⭐ CE-4391 B-8 — a breach in this wall: the line passes
                        {
                            float blo = t0, bhi = t1;
                            ClipToHeight(prism, from.Z, to.Z - from.Z, ref blo, ref bhi);
                            if (CrossingBreached(doors, prism.Panel, from, to, blo, bhi)) break;
                        }
                        transmittance *= prism.Material?.SightTransmittance ?? 0f;
                        if (transmittance < SightThreshold) return true;
                        break;   // one crossing per piece — as QuerySight counts it
                    }
                }
            }

            for (int kw = 0; kw < cand.WalkableCount; kw++)   // ⭐ R-220 — an index loop: no interface enumerator
            {
                var w = Walkables[cand.Walkable(kw)];
                if (dmg != null && w.Building >= 0 && dmg.Collapsed(w.Building)) continue;   // ⭐ CE-4391 S-2
                if (DeckGone(w, doors)) continue;   // ⭐ CE-4692 BL-3 — a fallen laid bridge, before its rebake
                if (!BoxesOverlap(segMin, segMax, w.Min, w.Max)) continue;
                for (int t = 0; t + 2 < w.Triangles.Length; t += 3)
                {
                    if (PolygonMath.SegmentCrossesTriangle(from, to,
                            w.Vertices[w.Triangles[t]], w.Vertices[w.Triangles[t + 1]], w.Vertices[w.Triangles[t + 2]]))
                        return true;
                }
            }
            return false;
        }

        /// <summary>
        /// ⭐ <c>CE-4391</c> S-1 (§8.2 B-8) — true when a crossing of the WALL-PANEL piece <paramref name="panel"/> over the segment's parameter
        /// interval [<paramref name="lo"/>, <paramref name="hi"/>] (already clipped to the piece's height) lies inside a breach of that panel in the
        /// caller's view: its mid-point's along-panel coordinate and Z are tested. One bit lookup when the panel has no breach; ⛔ no allocation.
        /// </summary>
        private bool CrossingBreached(DoorStates? doors, int panel, Vector3 from, Vector3 to, float lo, float hi)
        {
            var damage = doors?.Damage;
            if (damage == null || panel < 0 || panel >= Panels.Count || !damage.HasBreaches(panel)) return false;
            var p = Panels[panel];
            var d = p.B - p.A;
            float len = d.Length();
            if (len <= 1e-6f) return false;
            float tm = (lo + hi) * 0.5f;
            float x = from.X + (to.X - from.X) * tm, y = from.Y + (to.Y - from.Y) * tm, z = from.Z + (to.Z - from.Z) * tm;
            float along = ((x - p.A.X) * d.X + (y - p.A.Y) * d.Y) / len;
            return damage.Opens(panel, along, z);
        }

        /// <summary>
        /// ⭐ <c>CE-4598</c> (B-1; 📄 docs/DESIGN_Vehicle_Breaching.md §7 V-5) — does a breach let a HULL through this panel crossing? ⛔ Never in a
        /// building's panel (a hull never enters a building — the tank stays out of its own bump, R-3025). In a free wall: when the breach is
        /// open at the crossing's mid-point both just above the wall's base and at the line's height (clamped under the wall's top) — a gap a
        /// hull drives through, not a hole above its wheels. Whether it is WIDE enough is the cut's size (B-3, V-9).
        /// </summary>
        private bool HullBreachOpen(DoorStates? doors, TerrainPrism prism, Vector3 from, Vector3 to, float lo, float hi)
        {
            var damage = doors?.Damage;
            int panel = prism.Panel;
            if (damage == null || panel < 0 || panel >= Panels.Count || !damage.HasBreaches(panel)) return false;
            var p = Panels[panel];
            if (p.Building >= 0) return false;
            var d = p.B - p.A;
            float len = d.Length();
            if (len <= 1e-6f) return false;
            float tm = (lo + hi) * 0.5f;
            float x = from.X + (to.X - from.X) * tm, y = from.Y + (to.Y - from.Y) * tm, z = from.Z + (to.Z - from.Z) * tm;
            float along = ((x - p.A.X) * d.X + (y - p.A.Y) * d.Y) / len;
            const float inside = 0.05f;
            return damage.Opens(panel, along, prism.BaseZ + inside)
                && damage.Opens(panel, along, MathF.Max(prism.BaseZ + inside, MathF.Min(z, prism.TopZ - inside)));
        }

        /// <summary>Clips the parameter interval [<paramref name="lo"/>, <paramref name="hi"/>] to where the line is within <paramref name="prism"/>'s height.</summary>
        private static void ClipToHeight(TerrainPrism prism, float fromZ, float dz, ref float lo, ref float hi)
        {
            if (MathF.Abs(dz) < 1e-6f) return;
            float ta = (prism.BaseZ - fromZ) / dz, tb = (prism.TopZ - fromZ) / dz;
            lo = MathF.Max(lo, MathF.Min(ta, tb));
            hi = MathF.Min(hi, MathF.Max(ta, tb));
        }

        /// <summary>⭐ CE-4369 — the crossing kind the woods report in a sight trace.</summary>
        public const string WoodsKind = "woods";

        /// <summary>
        /// ⭐ CE-4369 (L-7, R-4190) — the woods grid of this world's forest surfaces; null when it has none. Built once, on first use
        /// (the terrain load's cover build or the first sight line), then read without allocation.
        /// </summary>
        public TerrainWoods? Woods
        {
            get
            {
                if (!System.Threading.Volatile.Read(ref _woodsBuilt))
                {
                    lock (_woodsGate)
                    {
                        if (!_woodsBuilt) { _woods = TerrainWoods.Build(this); System.Threading.Volatile.Write(ref _woodsBuilt, true); }
                    }
                }
                return _woods;
            }
        }
        private TerrainWoods? _woods;
        private bool _woodsBuilt;
        private readonly object _woodsGate = new();

        /// <summary>⭐ Stage 1 — a line SEES THROUGH when its sight transmittance is at least this (§3c M3, v1).</summary>
        public const float SightThreshold = 0.5f;

        /// <summary>⭐ CE-1034 H2 — the crossing kind and material name a hill in the way reports (descriptive).</summary>
        public const string GroundKind = "ground", GroundMaterial = "earth";
        /// <summary>⭐ <c>CE-5032</c> GW-1 — the crossing kind of a window pane: no barrier, no blast shadow, no decal (its cracks are its window's state).</summary>
        public const string PaneKind = "pane";

        /// <summary>⭐ CE-1034 H2 — the resistance a hill presents to a round or a fragment: it stops anything.</summary>
        public const float GroundResistanceMmRha = 1_000_000f;

        /// <summary>One occluder a trace crossed.</summary>
        public readonly record struct Crossing(float Along, string Kind, string? Label, string? Material, float Transmittance,
            string? Building, int Storey);

        /// <summary>A trace's answer: the product of the crossed transmittances, and the crossings in order along the line.</summary>
        public readonly record struct TraceResult(float Transmittance, IReadOnlyList<Crossing> Crossed);

        /// <summary>
        /// ⭐ Buildings programme Stage 1 — the SIGHT trace with its evidence (📄 docs/DESIGN_Building_Interiors.md §3a "one
        /// query, a solver per purpose", §3c M3): every solid piece the line passes within its height, at its material's
        /// sight transmittance; every slab/ramp it crosses, opaque. Transmittance multiplies along the line.
        /// <para>⚠ Stage 1 serves it for diagnostics (<c>GET /terrain/query</c>); perception still asks
        /// <see cref="SegmentBlocked"/> until Stage 3 makes that <c>QuerySight(...) &lt; threshold</c>.</para>
        /// </summary>
        /// <param name="doors">⭐ R-219 — the door states of the caller's view; null = as authored.</param>
        /// <remarks>⚠ R-220 — allocates its answer (the crossing list): a DIAGNOSTIC trace, not a per-tick query. Perception
        /// asks <see cref="SegmentBlocked"/>, which allocates nothing.</remarks>
        public TraceResult QuerySight(Vector3 from, Vector3 to, DoorStates? doors = null)
        {
            long t0 = Fdp.Toolkit.Diagnostics.QueryTimings.Begin();
            var r = QuerySightCore(from, to, doors);
            Fdp.Toolkit.Diagnostics.QueryTimings.End(S_QuerySight, t0);
            return r;
        }
        private static readonly int S_QuerySight = Fdp.Toolkit.Diagnostics.QueryTimings.Slot("terrain.QuerySight");   // ⭐ CE-3427

        private TraceResult QuerySightCore(Vector3 from, Vector3 to, DoorStates? doors = null)
        {
            var crossed = new List<Crossing>();
            var a = new Vector2(from.X, from.Y);
            var b = new Vector2(to.X, to.Y);
            var segMin = Vector2.Min(a, b);
            var segMax = Vector2.Max(a, b);
            float length = Vector3.Distance(from, to);
            // ⭐ CE-1034 H2 — a hill in the way is an opaque crossing where the line enters the ground
            if (GroundCrosses(from, to, doors, out float groundT, out _))   // ⭐ CE-4591 (D-1) — over the craters of the caller's view
                crossed.Add(new Crossing(groundT * length, GroundKind, null, GroundMaterial, 0f, null, -1));
            // ⭐ CE-4369 (L-7) — the woods as ONE crossing (their whole loss), where the line meets its first wooded cell's canopy
            if (Woods is { } woods)
            {
                float tw = woods.Transmittance(from, to, this, out float metres);
                if (metres > 0f) crossed.Add(new Crossing(0f, WoodsKind, null, TerrainWorldMesh.ForestMaterial, tw, null, -1));
            }

            // ⭐ Stage 5 — the prisms, then the leaves of doors that are shut (a closed/locked door is a panel; open = a gap)
            var leaves = QueryLeaves;   // ⭐ CE-5032 GW-1 — the door leaves, then the panes
            int maxV = MaxFootprintVertices;
            Span<float> ts = maxV + 2 <= 256 ? stackalloc float[maxV + 2] : new float[maxV + 2];
            Span<(float T0, float T1)> iv = maxV + 1 <= 256 ? stackalloc (float, float)[maxV + 1] : new (float, float)[maxV + 1];
            var dmg = doors?.Damage;   // ⭐ CE-4391 S-2 — collapsed buildings: their pieces are skipped, their rubble crossed
            var felled = doors?.Trees;
            var solids = doors?.Solids;   // ⭐ CE-11116
            int rubbleCount = dmg?.RubbleArray.Length ?? 0;
            var fallen = felled?.PiecesStandingIn(this);   // ⭐ CE-13046 — before the rebake: a felled trunk is its stump and its log for this view
            int fallenCount = fallen?.Length ?? 0;
            using var cand = new CandidateSet(this, from, to, Prisms.Count + leaves.Count);   // ⭐ CE-1035 Q0 — every piece, or the index's candidates
            for (int k = 0; k < cand.PieceCount + rubbleCount + fallenCount; k++)
            {
                int pi = k < cand.PieceCount ? cand.Piece(k) : -1;
                TerrainPrism prism;
                if (pi < 0) prism = k - cand.PieceCount < rubbleCount ? dmg!.RubbleArray[k - cand.PieceCount] : fallen![k - cand.PieceCount - rubbleCount];
                else
                {
                    if (pi >= Prisms.Count && LeafOpen(pi - Prisms.Count, doors)) continue;
                    prism = pi < Prisms.Count ? Prisms[pi] : leaves[pi - Prisms.Count];
                    if (dmg != null && prism.Building >= 0 && dmg.Collapsed(prism.Building)) continue;
                    if (felled != null && felled.Felled(prism)) continue;   // ⭐ CE-4603 (B-6) — a felled trunk is gone for this view
                    if (solids != null && solids.Collapsed(prism)) { if (SolidBuildings.RubbleOf(this, prism) is not { } heap) continue; prism = heap; }   // ⭐ CE-11116 (R-4232) — a collapsed solid is its rubble mound for this view; its roof cap is gone
                }
                if (!BoxesOverlap(segMin, segMax, prism.Min, prism.Max)) continue;
                foreach (var (t0, t1) in iv.Slice(0, PolygonMath.InsideIntervals(prism.Footprint, a, b, ts, iv)))   // ⭐ R-220 — no allocation
                {
                    float z0 = from.Z + ((to.Z - from.Z) * t0);
                    float z1 = from.Z + ((to.Z - from.Z) * t1);
                    if (!(MathF.Min(z0, z1) < prism.TopZ && MathF.Max(z0, z1) > prism.BaseZ)) continue;
                    if (pi >= 0 && (pi < Prisms.Count || IsPaneLeaf(pi - Prisms.Count)) && prism.Panel >= 0 && doors?.Damage != null)   // ⭐ CE-4391 B-8 — a breach in this wall: no crossing
                    {
                        float blo = t0, bhi = t1;
                        ClipToHeight(prism, from.Z, to.Z - from.Z, ref blo, ref bhi);
                        if (CrossingBreached(doors, prism.Panel, from, to, blo, bhi)) break;
                    }
                    var panel = prism.Panel >= 0 && prism.Panel < Panels.Count ? Panels[prism.Panel] : null;
                    string? building = panel != null && panel.Building >= 0 && panel.Building < Buildings.Count ? Buildings[panel.Building].Label : null;
                    crossed.Add(new Crossing(t0 * length, pi >= Prisms.Count ? (IsPaneLeaf(pi - Prisms.Count) ? PaneKind : "door") : panel != null ? "panel" : "prism", prism.Label,
                        prism.Material?.Name ?? TerrainMaterialLibrary.DefaultMaterial, prism.Material?.SightTransmittance ?? 0f,
                        building, panel?.Storey ?? -1));
                    break;   // one entry per piece
                }
            }

            for (int kw = 0; kw < cand.WalkableCount; kw++)   // ⭐ R-220 — an index loop: no interface enumerator
            {
                var w = Walkables[cand.Walkable(kw)];
                if (dmg != null && w.Building >= 0 && dmg.Collapsed(w.Building)) continue;   // ⭐ CE-4391 S-2
                if (DeckGone(w, doors)) continue;   // ⭐ CE-4692 BL-3 — a fallen laid bridge, before its rebake
                if (!BoxesOverlap(segMin, segMax, w.Min, w.Max)) continue;
                for (int t = 0; t + 2 < w.Triangles.Length; t += 3)
                {
                    var p0 = w.Vertices[w.Triangles[t]]; var p1 = w.Vertices[w.Triangles[t + 1]]; var p2 = w.Vertices[w.Triangles[t + 2]];
                    if (!PolygonMath.SegmentCrossesTriangle(from, to, p0, p1, p2)) continue;
                    var n = Vector3.Cross(p1 - p0, p2 - p0);
                    float denom = Vector3.Dot(n, to - from);
                    float along = MathF.Abs(denom) < 1e-9f ? 0f : Vector3.Dot(n, p0 - from) / denom * length;
                    crossed.Add(new Crossing(along, w.Kind == TerrainWalkableKind.Ramp ? "ramp" : "slab", null, null, 0f, null, -1));
                    break;
                }
            }

            crossed.Sort((x, y) => x.Along.CompareTo(y.Along));
            float transmittance = 1f;
            foreach (var c in crossed) transmittance *= c.Transmittance;
            return new TraceResult(transmittance, crossed);
        }

        /// <summary>⭐ §3d P2 — the thickness (m) a floor slab or stair ramp presents to a round, of the default material (concrete):
        /// a walkable is a surface with no thickness of its own. 0.2 m of concrete = 300 mm RHA with the starter table.</summary>
        public const float SlabThicknessMetres = 0.2f;

        /// <summary>
        /// One piece a FIRE trace crossed: where the round enters it (<see cref="T"/>, 0..1 along the segment), the length of its
        /// path inside (m), and the ballistic resistance that path presents (mm RHA = the material's per-metre value × the path).
        /// </summary>
        public readonly record struct FireCrossing(float T, float PathMetres, float ResistanceMmRha, string Kind, string? Label,
            string Material, string? Building, int Storey)
        {
            /// <summary>⭐ <c>CE-3754</c> — the moving building this crossing is a piece of (default: the world's). <see cref="Piece"/> of a frame's pane is then an index in that
            /// building's own world.</summary>
            public Entity Frame { get; init; }

            /// <summary>⭐ <c>CE-1032</c> (W-7′) — the top of the piece crossed (a wall's top, a slab's level): how tall an obstacle a
            /// blast wave diffracts over.</summary>
            public float TopZ { get; init; }

            /// <summary>⭐ <c>CE-1128</c> (docs/DESIGN_Visual_Effects.md §10 IM-4) — the outward normal of the face the line ENTERS (a prism's
            /// side, its top or base, a slab's triangle, the ground's up); zero = unknown.</summary>
            public Vector3 EntryNormal { get; init; }

            /// <summary>⭐ <c>CE-1128</c> — the outward normal of the face the line LEAVES through; zero = unknown (it does not leave the ground).</summary>
            public Vector3 ExitNormal { get; init; }

            /// <summary>⭐ <c>CE-4600</c> (B-3) — the piece crossed: an index into <see cref="Prisms"/>, or <c>Prisms.Count + i</c> for door leaf i; −1 for the
            /// ground, a slab, a rubble mound.</summary>
            public int Piece { get; init; } = -1;

            /// <summary>⭐ <c>CE-3750</c> (Vehicles_With_Decks §3a, H-3) — the VEHICLE whose hull this piece is (a frame's shell piece or its ramp); null for every other
            /// piece. A round crossing it is a hit on that vehicle.</summary>
            public Entity Body { get; init; }
        }

        /// <summary>⭐ <c>CE-3750</c> (§3a "one strength — the TKB's") — a SHELL piece names its face by its material: <c>hull-front</c>, <c>hull-side</c>, <c>hull-rear</c>,
        /// <c>hull-top</c>, <c>hull-bottom</c>; on a frame it resists by its vehicle's armour for that face (<see cref="FramePose"/>), never by its thickness.</summary>
        public const string HullMaterialPrefix = "hull-";

        /// <summary>The face a hull material names (0 front · 1 side · 2 rear · 3 top · 4 bottom, the <c>Facing</c> order), or −1.</summary>
        public static int HullFaceOf(string? material) => material switch
        {
            "hull-front" => 0, "hull-side" => 1, "hull-rear" => 2, "hull-top" => 3, "hull-bottom" => 4, _ => -1,
        };

        /// <summary>
        /// ⭐⭐ Buildings §3d P2 (R-217) — the FIRE purpose of the one terrain query (§3a "one query, a solver per purpose"): every
        /// solid piece the segment passes within its height, with the length of the path INSIDE it (so a wall crossed obliquely
        /// resists more than its thickness — the same rule as armour), and every slab/ramp it passes through as
        /// <see cref="SlabThicknessMetres"/> of the default material. A piece with no material is the default material
        /// (concrete — a solid building stops any round). Ordered along the line. ⛔ The ground is not an occluder (flat ground;
        /// a shot line never dips below it between two points above it). What a round DOES with this is the combat rule
        /// (<c>TerrainPenetration</c>), not the terrain's.
        /// </summary>
        public IReadOnlyList<FireCrossing> QueryFire(Vector3 from, Vector3 to, DoorStates? doors = null)
        {
            var list = new List<FireCrossing>();
            QueryFire(from, to, list, doors);
            return list;
        }

        /// <inheritdoc cref="QueryFire(Vector3, Vector3, DoorStates?)"/>
        /// <param name="into">Cleared, then filled — a caller tracing every round each tick reuses one list.</param>
        public void QueryFire(Vector3 from, Vector3 to, List<FireCrossing> into, DoorStates? doors = null)
        {
            long t0 = Fdp.Toolkit.Diagnostics.QueryTimings.Begin();
            QueryFireCore(from, to, into, doors);
            Fdp.Toolkit.Diagnostics.QueryTimings.End(S_QueryFire, t0);
        }
        private static readonly int S_QueryFire = Fdp.Toolkit.Diagnostics.QueryTimings.Slot("terrain.QueryFire");   // ⭐ CE-3427

        /// <summary>
        /// ⭐ <c>CE-4598</c> (B-1; 📄 docs/DESIGN_Vehicle_Breaching.md §7 V-1, V-5, D-4) — the HULL form of <see cref="QueryFire(Vector3, Vector3, List{FireCrossing}, DoorStates?)"/>:
        /// the same crossings, except that ① a wall panel or a shut door leaf is met when the line runs up to <paramref name="bandM"/> above its
        /// top (the hull's body below the probe line), and ② a breach in a BUILDING's panel never opens (a hull never enters a building, R-3025)
        /// while a breach in a free wall opens when it is open from the wall's base to the line (or its top). ⛔ No allocation.
        /// </summary>
        public void QueryHull(Vector3 from, Vector3 to, List<FireCrossing> into, DoorStates? doors, float bandM)
        {
            long t0 = Fdp.Toolkit.Diagnostics.QueryTimings.Begin();
            QueryFireCore(from, to, into, doors, bandM > 0f ? bandM : 1e-4f);
            Fdp.Toolkit.Diagnostics.QueryTimings.End(S_QueryHull, t0);
        }
        private static readonly int S_QueryHull = Fdp.Toolkit.Diagnostics.QueryTimings.Slot("terrain.QueryHull");   // ⭐ CE-4598

        private void QueryFireCore(Vector3 from, Vector3 to, List<FireCrossing> into, DoorStates? doors = null, float hullBand = 0f)
        {
            bool hull = hullBand > 0f;
            into.Clear();
            var a = new Vector2(from.X, from.Y);
            var b = new Vector2(to.X, to.Y);
            var segMin = Vector2.Min(a, b);
            var segMax = Vector2.Max(a, b);
            float length = Vector3.Distance(from, to);
            if (length <= 0f) return;
            float dz = to.Z - from.Z;
            Materials.TryGet(TerrainMaterialLibrary.DefaultMaterial, out var fallback);
            float fallbackPerMetre = fallback?.ResistanceMmRhaPerMetre ?? 1500f;
            // ⭐ CE-1034 H2 — a hill in the way stops any round: one crossing where the line enters the ground, its TopZ the crest
            //   (a blast diffracts over the hill like over a wall — AreaEffect.TerrainShadow)
            if (GroundCrosses(from, to, doors, out float groundT, out float crest))   // ⭐ CE-4591 (D-1) — over the craters of the caller's view
                into.Add(new FireCrossing(groundT, (1f - groundT) * length, GroundResistanceMmRha, GroundKind, null, GroundMaterial, null, -1)
                    { TopZ = crest, EntryNormal = Vector3.UnitZ });

            // ⭐ Stage 5 — the prisms, then the leaves of doors that are shut (a closed/locked door is a panel; open = a gap)
            var leaves = QueryLeaves;   // ⭐ CE-5032 GW-1 — the door leaves, then the panes
            int maxV = MaxFootprintVertices;
            Span<float> ts = maxV + 2 <= 256 ? stackalloc float[maxV + 2] : new float[maxV + 2];
            Span<(float T0, float T1)> iv = maxV + 1 <= 256 ? stackalloc (float, float)[maxV + 1] : new (float, float)[maxV + 1];
            var dmg = doors?.Damage;   // ⭐ CE-4391 S-2 — collapsed buildings: their pieces are skipped, their rubble crossed
            var felled = doors?.Trees;
            var solids = doors?.Solids;   // ⭐ CE-11116
            int rubbleCount = dmg?.RubbleArray.Length ?? 0;
            var fallen = felled?.PiecesStandingIn(this);   // ⭐ CE-13046 — before the rebake: a felled trunk is its stump and its log for this view
            int fallenCount = fallen?.Length ?? 0;
            using var cand = new CandidateSet(this, from, to, Prisms.Count + leaves.Count);   // ⭐ CE-1035 Q0 — every piece, or the index's candidates
            for (int k = 0; k < cand.PieceCount + rubbleCount + fallenCount; k++)
            {
                int pi = k < cand.PieceCount ? cand.Piece(k) : -1;
                TerrainPrism prism;
                if (pi < 0) prism = k - cand.PieceCount < rubbleCount ? dmg!.RubbleArray[k - cand.PieceCount] : fallen![k - cand.PieceCount - rubbleCount];
                else
                {
                    if (pi >= Prisms.Count && LeafOpen(pi - Prisms.Count, doors)) continue;
                    prism = pi < Prisms.Count ? Prisms[pi] : leaves[pi - Prisms.Count];
                    if (dmg != null && prism.Building >= 0 && dmg.Collapsed(prism.Building)) continue;
                    if (felled != null && felled.Felled(prism)) continue;   // ⭐ CE-4603 (B-6) — a felled trunk is gone for this view
                    if (solids != null && solids.Collapsed(prism)) { if (SolidBuildings.RubbleOf(this, prism) is not { } heap) continue; prism = heap; }   // ⭐ CE-11116 (R-4232) — a collapsed solid is its rubble mound for this view; its roof cap is gone
                }
                if (!BoxesOverlap(segMin, segMax, prism.Min, prism.Max)) continue;
                foreach (var (t0, t1) in iv.Slice(0, PolygonMath.InsideIntervals(prism.Footprint, a, b, ts, iv)))   // ⭐ R-220 — no allocation
                {
                    // the part of [t0, t1] where the line is also within the piece's height
                    float lo = t0, hi = t1;
                    // ⭐ CE-4598 (D-4) — for a HULL a wall panel or a door leaf reaches the band above its top: the hull's body under the line
                    bool banded = hull && pi >= 0 && (pi >= Prisms.Count || prism.Panel >= 0);
                    // ⭐ R-4280 (R-5000 changed) — a panel lower than a kerb never meets a hull: it rolls over it
                    if (hull && pi >= 0 && pi < Prisms.Count && prism.Panel >= 0 && prism.TopZ - prism.BaseZ < Fdp.Toolkit.World.HullTrace.MinPanelHeightM) continue;
                    float top = banded ? prism.TopZ + hullBand : prism.TopZ;
                    if (MathF.Abs(dz) < 1e-6f)
                    {
                        if (!(from.Z > prism.BaseZ && from.Z < top)) continue;
                    }
                    else
                    {
                        float ta = (prism.BaseZ - from.Z) / dz, tb = (top - from.Z) / dz;
                        lo = MathF.Max(lo, MathF.Min(ta, tb));
                        hi = MathF.Min(hi, MathF.Max(ta, tb));
                    }
                    if (hi <= lo) continue;
                    if (hull && pi >= Prisms.Count && IsPaneLeaf(pi - Prisms.Count)) continue;   // ⭐ CE-5032 GW-1 — glass never stops a hull (its wall does)
                    if (pi >= 0 && (pi < Prisms.Count || (!hull && IsPaneLeaf(pi - Prisms.Count))) && prism.Panel >= 0)
                    {
                        if (!hull) { if (CrossingBreached(doors, prism.Panel, from, to, lo, hi)) continue; }   // ⭐ CE-4391 B-8
                        else if (HullBreachOpen(doors, prism, from, to, lo, hi)) continue;                    // ⭐ CE-4598 (V-5)
                    }
                    var panel = prism.Panel >= 0 && prism.Panel < Panels.Count ? Panels[prism.Panel] : null;
                    string? building = panel != null && panel.Building >= 0 && panel.Building < Buildings.Count ? Buildings[panel.Building].Label : null;
                    float path = (hi - lo) * length;
                    float perMetre = prism.Material?.ResistanceMmRhaPerMetre ?? fallbackPerMetre;
                    // ⭐ CE-1128 (IM-4) — the faces: a side where the footprint interval begins / ends, else the top or the base
                    var dir = to - from;
                    var entryN = lo > t0 + 1e-6f ? new Vector3(0f, 0f, dz > 0f ? -1f : 1f) : SideNormal(prism.Footprint, a + (b - a) * lo, dir, entering: true);
                    var exitN = hi < t1 - 1e-6f ? new Vector3(0f, 0f, dz > 0f ? 1f : -1f) : SideNormal(prism.Footprint, a + (b - a) * hi, dir, entering: false);
                    into.Add(new FireCrossing(lo, path, perMetre * path, pi >= Prisms.Count ? (IsPaneLeaf(pi - Prisms.Count) ? PaneKind : "door") : panel != null ? "panel" : "prism", prism.Label,
                        prism.Material?.Name ?? TerrainMaterialLibrary.DefaultMaterial, building, panel?.Storey ?? -1)
                        { TopZ = prism.TopZ, EntryNormal = entryN, ExitNormal = exitN, Piece = pi });
                }
            }

            for (int kw = 0; kw < cand.WalkableCount; kw++)   // ⭐ R-220 — an index loop: no interface enumerator
            {
                var w = Walkables[cand.Walkable(kw)];
                if (dmg != null && w.Building >= 0 && dmg.Collapsed(w.Building)) continue;   // ⭐ CE-4391 S-2
                if (DeckGone(w, doors)) continue;   // ⭐ CE-4692 BL-3 — a fallen laid bridge, before its rebake
                if (!BoxesOverlap(segMin, segMax, w.Min, w.Max)) continue;
                for (int t = 0; t + 2 < w.Triangles.Length; t += 3)
                {
                    var p0 = w.Vertices[w.Triangles[t]]; var p1 = w.Vertices[w.Triangles[t + 1]]; var p2 = w.Vertices[w.Triangles[t + 2]];
                    if (!PolygonMath.SegmentCrossesTriangle(from, to, p0, p1, p2)) continue;
                    var n = Vector3.Cross(p1 - p0, p2 - p0);
                    float denom = Vector3.Dot(n, to - from);
                    float along = MathF.Abs(denom) < 1e-9f ? 0f : Vector3.Dot(n, p0 - from) / denom;
                    // ⭐ CE-1128 (IM-4) — a slab's faces: its triangle's normal, toward where the line comes from, and away on the far side
                    var nn = n.LengthSquared() > 1e-12f ? Vector3.Normalize(n) : Vector3.UnitZ;
                    if (Vector3.Dot(nn, to - from) > 0f) nn = -nn;
                    into.Add(new FireCrossing(along, SlabThicknessMetres, fallbackPerMetre * SlabThicknessMetres,
                        w.Kind == TerrainWalkableKind.Ramp ? "ramp" : "slab", null, TerrainMaterialLibrary.DefaultMaterial, null, -1)
                        { TopZ = MathF.Max(p0.Z, MathF.Max(p1.Z, p2.Z)), EntryNormal = nn, ExitNormal = -nn });
                    break;
                }
            }

            if (doors?.Frames is { } frames) AddFrameCrossings(frames, from, to, into);   // ⭐ CE-3606 (C2) — the moving buildings' walls and decks
            into.Sort(ByT);   // a cached static comparison — no delegate per call
        }

        [ThreadStatic] private static List<FireCrossing>? t_frameCrossings;

        /// <summary>⭐⭐ <c>CE-3606</c> (C2) — the crossings of the frames the segment's box meets: each asked in its own coordinates (T is the same along a
        /// rigidly moved segment), its normals and tops turned back into the world. <see cref="FireCrossing.Piece"/> is −1 (a frame's piece is keyed
        /// (frame, index) — C5). 0 B once warm (a per-thread scratch list).</summary>
        private static void AddFrameCrossings(FramePoses frames, Vector3 from, Vector3 to, List<FireCrossing> into)
        {
            var lo = Vector3.Min(from, to); var hi = Vector3.Max(from, to);
            for (int i = 0; i < frames.Count; i++)
            {
                ref readonly var f = ref frames[i];
                if (Skipped(in f)) continue;   // ⭐ CE-3753 (H-5) — never its own layout
                if (hi.X < f.WorldMin.X || lo.X > f.WorldMax.X || hi.Y < f.WorldMin.Y || lo.Y > f.WorldMax.Y || hi.Z < f.WorldMin.Z || lo.Z > f.WorldMax.Z) continue;
                var lf = f.ToLocal(from); var lt = f.ToLocal(to);
                var scratch = t_frameCrossings ??= new List<FireCrossing>(16);
                f.Pieces.Local.QueryFire(lf, lt, scratch, f.Doors);
                for (int k = 0; k < scratch.Count; k++)
                {
                    var c = scratch[k];
                    var at = Vector3.Lerp(lf, lt, c.T);
                    int face = HullFaceOf(c.Material);   // ⭐ CE-3750 — a shell piece: its vehicle's armour for the face (C-7), and the vehicle hit
                    into.Add(c with
                    {
                        ResistanceMmRha = face >= 0 && f.HasArmour != 0 ? f.ArmourOf(face) : c.ResistanceMmRha,
                        Body = face >= 0 ? f.Entity : default,
                        Piece = c.Kind == PaneKind ? c.Piece : -1,   // ⭐ CE-3754 — a pane keeps its index (in the frame's own world)
                        Frame = f.Entity,
                        TopZ = f.ToWorld(new Vector3(at.X, at.Y, c.TopZ)).Z,
                        EntryNormal = Vector3.Transform(c.EntryNormal, f.Rotation),
                        ExitNormal = Vector3.Transform(c.ExitNormal, f.Rotation),
                    });
                }
                if (f.RampOn != 0 && f.RampSegment(lf, lt, out float rt, out var rn))
                {
                    // ⭐⭐ CE-3749 (H-7) — the ramp: up or part-way a DOOR (a closed barrier — nobody passes the bow, a round meets steel), down a SLAB (walked on, still steel)
                    float perMetre = f.Pieces.Local.Materials.TryGet(RampMaterial, out var steel) ? steel.ResistanceMmRhaPerMetre : 1500f;
                    into.Add(new FireCrossing(rt, FramePose.RampThickness, f.HasArmour != 0 ? f.ArmourOf(f.RampDirX > 0.7f ? 0 : f.RampDirX < -0.7f ? 2 : 1) : perMetre * FramePose.RampThickness, f.RampDown != 0 ? "slab" : "door", "ramp", RampMaterial, null, 0)
                    {
                        Body = f.Entity,   // ⭐ CE-3750 — the bow ramp is the hull's front (⭐ CE-3785 — a rear ramp its rear: the face by the way it opens)
                        TopZ = f.ToWorld(f.RampHinge + f.RampLength * f.RampOut(f.RampSin, f.RampCos)).Z,
                        EntryNormal = Vector3.Transform(rn, f.Rotation),
                        ExitNormal = Vector3.Transform(-rn, f.Rotation),
                    });
                }
            }
        }

        /// <summary>
        /// ⭐⭐ CE-3753 (Vehicles_With_Decks H-5) — the entity asking the frame readers on THIS thread: the frame it carries is skipped (a carrier never stands on,
        /// rides or is traced by its own layout). Set around a carrier's own step by its mover (<c>CarKinematicsSystem</c>), null otherwise. Per thread, so the
        /// parallel walkers never see each other's.
        /// </summary>
        public static Entity Asker { get => t_asker; set => t_asker = value; }
        [ThreadStatic] private static Entity t_asker;

        /// <summary>
        /// ⭐⭐ CE-3786 — the entity a sight line on THIS thread is AIMED AT: the frame it carries is skipped too, so a sensor looking at a carrier sees the carrier,
        /// not the inside of its own hull. 📐 A closed hull (the C-130's hold, CE-3621) would otherwise hide the aircraft from every sensor, its aim points being inside
        /// it. Set around a sensor's checks of one target (<c>TerrainWorldLosStrategy</c>), null otherwise; a man standing INSIDE a frame is not its carrier, so his
        /// cover (the gunwale) still counts. Per thread.
        /// </summary>
        public static Entity Target { get => t_target; set => t_target = value; }
        [ThreadStatic] private static Entity t_target;

        private static bool Skipped(in FramePose f) => (!t_asker.IsNull && f.Entity == t_asker) || (!t_target.IsNull && f.Entity == t_target);

        /// <summary>⭐ CE-3749 — a ramp's material (a landing craft's steel bow ramp).</summary>
        public const string RampMaterial = "steel-plate";

        private static readonly Comparison<FireCrossing> ByT = (x, y) => x.T.CompareTo(y.T);

        /// <summary>
        /// ⭐ <c>CE-1128</c> — the outward normal (horizontal) of the footprint edge nearest <paramref name="p"/>, turned to face the line
        /// (against <paramref name="dir"/> where it <paramref name="entering"/>, along it where it leaves). A prism's sides are vertical.
        /// </summary>
        internal static Vector3 SideNormal(Vector2[] footprint, Vector2 p, Vector3 dir, bool entering)
        {
            int n = footprint.Length;
            if (n < 2) return Vector3.Zero;
            float best = float.MaxValue;
            Vector2 edge = Vector2.Zero;
            for (int i = 0; i < n; i++)
            {
                var e0 = footprint[i];
                var e1 = footprint[(i + 1) % n];
                var e = e1 - e0;
                float len2 = e.LengthSquared();
                float t = len2 > 1e-12f ? Math.Clamp(Vector2.Dot(p - e0, e) / len2, 0f, 1f) : 0f;
                float d = Vector2.DistanceSquared(p, e0 + e * t);
                if (d < best) { best = d; edge = e; }
            }
            if (edge.LengthSquared() < 1e-12f) return Vector3.Zero;
            var normal = Vector2.Normalize(new Vector2(edge.Y, -edge.X));
            float along = normal.X * dir.X + normal.Y * dir.Y;
            if (entering ? along > 0f : along < 0f) normal = -normal;
            return new Vector3(normal, 0f);
        }

        /// <summary>The surface type at a point (the last-listed surface wins on overlap), Open by default.</summary>
        public TerrainSurfaceType SurfaceTypeAt(float x, float y)
        {
            var p = new Vector2(x, y);
            var result = TerrainSurfaceType.Open;
            foreach (var s in Surfaces)
                if (InBox(p, s.Min, s.Max) && PolygonMath.Contains(s.Polygon, p)) result = s.Type;
            return result;
        }

        private static void Consider(float z, float reach, ref float best, ref float lowest)
        {
            if (z <= reach && z > best) best = z;
            if (z < lowest) lowest = z;
        }

        private static bool InBox(Vector2 p, Vector2 min, Vector2 max)
            => p.X >= min.X && p.X <= max.X && p.Y >= min.Y && p.Y <= max.Y;

        private static bool BoxesOverlap(Vector2 aMin, Vector2 aMax, Vector2 bMin, Vector2 bMax)
            => aMin.X <= bMax.X && aMax.X >= bMin.X && aMin.Y <= bMax.Y && aMax.Y >= bMin.Y;
    }
}
