using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Toolkit.World;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐ The terrain stand-in's answer to <see cref="IWorldQuery"/> (<c>docs/DESIGN_World_Query_Seam.md</c> §3.2): a
    /// <see cref="TerrainWorld"/> bound to one view's door states. Every answer is the terrain's own (identical to calling it
    /// directly); what this class adds is the engine-neutral shape — crossings say <see cref="TraceCrossing.ClosedBarrier"/> instead of
    /// handing callers the terrain's piece kinds (R-252).
    /// </summary>
    public sealed class TerrainWorldQuery : IWorldQuery, ITerrainChunkedGeometry   // ⭐ CE-3423 — chunked (DESIGN_Map_3D_Mode §6ah)
    {
        public TerrainWorld World { get; }
        public DoorStates? Doors { get; }

        [ThreadStatic] private static TerrainWorldQuery? t_last;
        [ThreadStatic] private static List<TerrainWorld.FireCrossing>? t_fire;

        /// <summary>⭐ WQ-E Q3 — a piece whose material the library does not know stops this much sound (dB): concrete's.</summary>
        public const float DefaultSoundDb = 40f;

        /// <summary>⭐ AQ106 K — a solid piece crossed for at least this long (m) counts as two faces for sound, in and out.</summary>
        public const float SolidFacesMetres = 1f;

        /// <summary>⭐ CE-3701 — the material of the earth a sound crosses on its way into a buried room (<c>soundDb</c> 40 in materials.json).</summary>
        public const string EarthMaterial = "earth-berm";

        /// <summary>⭐ <c>CE-3219</c> part 3 — the gas / smoke clouds of the same view (null = none): sight through one is multiplied by its
        /// transmittance (docs/DESIGN_Civilians_And_Crowd_Control.md §7.3b). Fire and movement ignore them.</summary>
        public Fdp.Toolkit.Combat.CloudTable? Clouds { get; }

        public TerrainWorldQuery(TerrainWorld world, DoorStates? doors = null, Fdp.Toolkit.Combat.CloudTable? clouds = null)
        {
            World = world ?? throw new ArgumentNullException(nameof(world));
            Doors = doors;
            Clouds = clouds;
        }

        /// <summary>The query for <paramref name="world"/> under <paramref name="doors"/> — this thread's previous one when both are the
        /// same objects (⭐ R-220: <see cref="DoorStates.Of(Fdp.Core.ISimulationView, TerrainWorld)"/> hands back the same table while no
        /// door changed, so a per-tick lookup allocates nothing).</summary>
        public static TerrainWorldQuery For(TerrainWorld world, DoorStates? doors = null, Fdp.Toolkit.Combat.CloudTable? clouds = null)
        {
            var last = t_last;
            if (last != null && ReferenceEquals(last.World, world) && ReferenceEquals(last.Doors, doors) && ReferenceEquals(last.Clouds, clouds)) return last;
            return t_last = new TerrainWorldQuery(world, doors, clouds);
        }

        /// <summary>⭐ <c>CE-3219</c> part 3 — the query for <paramref name="world"/> as <paramref name="view"/> sees it: its doors (R-219) and
        /// its clouds. The one place both are read, so every sight caller gets the same answer.</summary>
        public static TerrainWorldQuery ForView(Fdp.ModuleHost.Abstractions.ISimulationView view, TerrainWorld world)
            => For(world, world.HasLiveState ? DoorStates.Of(view, world) : null, Fdp.Toolkit.Combat.AreaEffectClouds.Of(view));

        public float GroundHeightAt(float x, float y) => World.GroundHeightAt(x, y, Doors);   // ⭐ CE-1034 H1 — the height grid, else the flat ground; ⭐ CE-4591 (D-1) — with the view's craters
        /// <summary>⭐ CE-3593 — the world's buried volumes (the view's craters do not open one here: A4).</summary>
        public bool HasBuried => World.Buried.Count > 0;
        public bool InVolume(Vector3 p) => World.InVolume(p);
        public bool InEarth(Vector3 p) => World.InEarth(p, Doors);
        public float GroundCeiling(Vector3 from, Vector3 to) => World.GroundCeiling(from, to, Doors);   // ⭐ CE-3425 — GroundEntry's skip

        public bool OnDeck(float x, float y, float z) => World.OnDeck(x, y, z, Doors);   // ⭐ CE-4692 BL-12
        public float HullPointZ(float x, float y, float zHint) => World.DeckSurfaceAt(x, y, Doors) is var d && !float.IsNaN(d) ? d : HullSurfaceZ(x, y, zHint);   // ⭐ CE-4692 BL-12

        public float WoodDensityAt(float x, float y) => World.Woods?.DensityAt(x, y) ?? 0f;   // ⭐ CE-4649 part D

        public float SurfaceZ(float x, float y, float zHint) => Cratered(x, y, World.SurfaceZ(x, y, zHint, Doors));   // ⭐ CE-4692 — a fallen deck is no floor
        public float HullSurfaceZ(float x, float y, float zHint) => Cratered(x, y, World.HullSurfaceZ(x, y, zHint, Doors));   // ⭐ CE-4598 (D-4)

        /// <summary>
        /// ⭐ <c>CE-4591</c> (D-1) — a surface answer that IS the plain ground becomes the cratered ground (a floor, a roof or a deck is never cratered: a crater is
        /// never decided inside a footprint). One lookup when the view has craters; nothing otherwise.
        /// </summary>
        private float Cratered(float x, float y, float surface)
        {
            var craters = Doors?.Craters;
            float off = craters?.Offset(x, y) ?? 0f;
            if (off == 0f && (!World.HasBareGround || Doors == null)) return surface;   // nothing baked to undo, nothing to add
            float ground = World.GroundHeightAt(x, y);   // the ground as the world holds it (a baked crater included)
            return MathF.Abs(surface - ground) < 1e-3f ? World.BareGroundHeightAt(x, y) + off : surface;
        }

        public IReadOnlyList<float> SurfacesAt(float x, float y, out int groundIndex) => World.SurfacesAt(x, y, out groundIndex, Doors);

        public float ResolveLevel(float x, float y, int level) => Cratered(x, y, World.ResolveLevel(x, y, level));   // ⭐ CE-4591 — the ground level is the cratered ground

        /// <summary>⭐ CE-13020 — the height of a man's band for <see cref="TryStandAt"/> (m); the infantry navmesh's agent height.</summary>
        public const float StandingHeight = TerrainWorld.StandingClearance;

        /// <summary>⭐ CE-13020 — how far below his surface a solid's top may be and still count as the thing he stands on (m): a solid he would stand ON is no place to stand (as before DG-3).</summary>
        public const float StandingTolerance = 0.05f;

        /// <summary>The stand-in's rule: not inside any piece's footprint (a building is solid at every height), then the surface near the hint.</summary>
        public bool TryStandAt(float x, float y, float zHint, out float z)
        {
            // ⭐ CE-13020 (MF-1c, DG-3) — a solid blocks him only where its height band meets his (surface .. surface + 1.8 m): a building (its base on the ground) is solid at every standing
            //   height, a dugout's roof 2 m over the shelter floor is not. ⭐ CE-3279 (a) — the band form is narrowed through the spatial index too.
            float surface = SurfaceZ(x, y, zHint);   // ⭐ CE-4591 — the cratered ground
            if (World.InsideFootprint(x, y, surface - StandingTolerance, surface + StandingHeight)) { z = default; return false; }   // ⭐ the tolerance: a solid whose TOP is his surface is one he would stand ON (a block, a wall, a roof) — never a place to stand
            z = surface;
            return true;
        }

        /// <summary>
        /// ⭐ <c>CE-13021</c> (NR-3) — the first FIRE crossing of a material that <see cref="TerrainMaterial.CatchesFlyers"/> (an anti-drone net's canopy or curtain); the fire trace already carries the material and
        /// <c>T</c>. Allocation-free in the steady state (the thread's crossing list is reused).
        /// </summary>
        /// <remarks>⭐ <c>CE-13076</c> (Drone_War §13.9) — and an INTACT window PANE: a flyer meets the glass (the fire trace lists only an intact pane — a broken
        /// one is open, <c>LeafOpen</c>). ⛔ Before, the flyer's impact arm asked only the SIGHT question, which glass passes: a drone flew through a closed window.</remarks>
        public bool FlyerCaught(Vector3 p0, Vector3 p1, out float t)
        {
            t = 0f;
            if (!World.HasFlyerCatchers && World.PaneLeaves.Count == 0) return false;
            var fire = t_fire ??= new List<TerrainWorld.FireCrossing>();
            World.QueryFire(p0, p1, fire, Doors);
            float best = float.MaxValue;
            for (int i = 0; i < fire.Count; i++)
            {
                var c = fire[i];
                if (c.T >= best) continue;
                if (c.Kind == TerrainWorld.PaneKind || c.Material is { } name && World.Materials.TryGet(name, out var m) && m.CatchesFlyers) best = c.T;
            }
            if (best == float.MaxValue) return false;
            t = best;
            return true;
        }

        public bool SightBlocked(Vector3 from, Vector3 to)
        {
            // ⭐ CE-3219 part 3 — a cloud the line crosses multiplies in; with none crossed this is the terrain's own fast answer
            float cloud = (Clouds?.Transmittance(from, to) ?? 1f) * WaterHaze.Transmittance(World, from, to);   // ⭐ CE-19009 — and the water on the line
            if (cloud >= 1f) return World.SegmentBlocked(from, to, Doors);
            if (cloud < TerrainWorld.SightThreshold) return true;
            // ⭐ CE-3745 (Vehicles_With_Decks H-10, S9) — a moving building's walls block in smoke too: QuerySight has no frames, so with a cloud on the line
            //   a hull's walls stopped blocking sight (every frame's defect)
            if (Doors?.Frames is { } frames && TerrainWorld.FramesBlock(frames, from, to)) return true;
            return World.QuerySight(from, to, Doors).Transmittance * cloud < TerrainWorld.SightThreshold;
        }

        // ⭐ CE-3427 — the world query's cost per purpose (who asks is the caller's slot; the terrain primitives have their own)
        private static readonly int[] S_Trace =
        {
            Fdp.Toolkit.Diagnostics.QueryTimings.Slot("world.Trace.Sight"),
            Fdp.Toolkit.Diagnostics.QueryTimings.Slot("world.Trace.Fire"),
            Fdp.Toolkit.Diagnostics.QueryTimings.Slot("world.Trace.Sound"),
            Fdp.Toolkit.Diagnostics.QueryTimings.Slot("world.Trace.Hull"),   // ⭐ CE-4598
        };

        public void Trace(Vector3 from, Vector3 to, TracePurpose purpose, List<TraceCrossing> into)
        {
            long t0 = Fdp.Toolkit.Diagnostics.QueryTimings.Begin();
            TraceCore(from, to, purpose, into);
            Fdp.Toolkit.Diagnostics.QueryTimings.End(S_Trace[(int)purpose < S_Trace.Length ? (int)purpose : 0], t0);
        }

        private void TraceCore(Vector3 from, Vector3 to, TracePurpose purpose, List<TraceCrossing> into)
        {
            into.Clear();
            switch (purpose)
            {
                case TracePurpose.Fire:
                {
                    var fire = t_fire ??= new List<TerrainWorld.FireCrossing>();   // ⭐ R-220 — one list per thread
                    World.QueryFire(from, to, fire, Doors);
                    for (int i = 0; i < fire.Count; i++)
                    {
                        var c = fire[i];
                        into.Add(new TraceCrossing(c.T, c.PathMetres, c.ResistanceMmRha, c.TopZ, IsClosedBarrier(c.Kind, c.Building, c.Label),
                            c.Kind, c.Label, c.Material, c.Building, c.Storey) { EntryNormal = c.EntryNormal, ExitNormal = c.ExitNormal, Piece = c.Piece, Body = c.Body, Frame = c.Frame });   // ⭐ CE-3750 — the hull's vehicle   // ⭐ CE-1128; CE-5033 — the piece (a pane names its window)
                    }
                    // ⭐ CE-4369 (S4, R-4190 T-6) — the woods: ONE crossing where the line first enters a wood, stopping a share of rounds
                    //   whatever their penetration (no resistance, not a barrier). Only the FIRE purpose — the round path; QueryFire's other
                    //   readers (blasts, sound, door breaching) are unchanged.
                    if (World.Woods is { } woods)
                    {
                        float stop = woods.FireStop(from, to, World, out float tWood);
                        if (stop > 0f)
                        {
                            int at = 0;
                            while (at < into.Count && into[at].T <= tWood) at++;
                            into.Insert(at, new TraceCrossing(tWood, 0f, 0f, 0f, false, TerrainWorld.WoodsKind, null, "forest", null, -1) { Stop = stop });
                        }
                    }
                    break;
                }
                case TracePurpose.Sight:
                {
                    // ⚠ QuerySight is the terrain's DIAGNOSTIC form and allocates its answer; the per-frame question is SightBlocked
                    var r = World.QuerySight(from, to, Doors);
                    float length = Vector3.Distance(from, to);
                    foreach (var c in r.Crossed)
                        into.Add(new TraceCrossing(length > 0f ? c.Along / length : 0f, 0f, c.Transmittance, 0f, IsClosedBarrier(c.Kind, c.Building),
                            c.Kind, c.Label, c.Material, c.Building, c.Storey));
                    float haze = WaterHaze.Transmittance(World, from, to);   // ⭐ CE-19009 — the water on the line, as SightBlocked reads it
                    if (haze < 1f) into.Add(new TraceCrossing(from.Z <= to.Z ? 0f : 1f, 0f, haze, 0f, false, "water", null, "water", null, 0) { Obscurant = true });
                    if (Clouds is { } clouds)   // ⭐ CE-3219 part 3 — each cloud crossed, where the line enters it
                    {
                        for (int i = 0; i < clouds.Count; i++)
                        {
                            var cl = clouds[i];
                            if (!Fdp.Toolkit.Combat.CloudTable.Crosses(in cl, from, to, out float along)) continue;
                            into.Add(new TraceCrossing(along, 0f, cl.Transmittance, cl.TopZ, false, "cloud", null, "cloud", null, 0) { Obscurant = true });   // CE-3249 WS-6
                        }
                        into.Sort(static (x, y) => x.T.CompareTo(y.T));
                    }
                    break;
                }
                case TracePurpose.Sound:
                {
                    // ⭐ WQ-E Q3 v1 (AQ104 E ②) — the straight line through what it crosses, each piece's material dB (materials.json
                    //   soundDb; a slab is the default material). ⛔ The ground (a hill) is no crossing: bass bends round it and off the
                    //   terrain hearing is distance only (Q95 B) — the loss over terrain is WQ-E's v2, not this
                    var fire = t_fire ??= new List<TerrainWorld.FireCrossing>();
                    World.QueryFire(from, to, fire, Doors);
                    for (int i = 0; i < fire.Count; i++)
                    {
                        var c = fire[i];
                        if (c.Kind == TerrainWorld.GroundKind) continue;
                        float db = World.Materials.TryGet(c.Material, out var m) ? m.SoundAttenuationDb : DefaultSoundDb;
                        into.Add(new TraceCrossing(c.T, c.PathMetres, db, c.TopZ, IsClosedBarrier(c.Kind, c.Building),
                            c.Kind, c.Label, c.Material, c.Building, c.Storey) { EntryNormal = c.EntryNormal, ExitNormal = c.ExitNormal });
                        // ⭐ AQ106 K — a SOLID piece the line runs through for a metre or more (a solid block, a thick berm) is two faces: the
                        //   sound goes in through one and out through the other (a thin wall panel is one)
                        if (c.Kind == "prism" && c.PathMetres >= SolidFacesMetres)
                            into.Add(new TraceCrossing(c.T, 0f, db, c.TopZ, IsClosedBarrier(c.Kind, c.Building),
                                c.Kind, c.Label, c.Material, c.Building, c.Storey) { EntryNormal = c.ExitNormal, ExitNormal = c.ExitNormal });
                    }
                    // ⭐ CE-3701 (underground A) — a line from the open to a point INSIDE a buried volume that runs through EARTH (the buried-aware ground trace) is two faces of earth: the hill rule above (bass bends round a hill) is for two
                    //   above-ground ends only. A world with no volume, or two ends in the open, takes none of this.
                    if (World.Buried.Count > 0 && (World.InVolume(from) || World.InVolume(to)) && World.GroundCrosses(from, to, Doors, out float tEarth, out _))
                    {
                        float db = World.Materials.TryGet(EarthMaterial, out var em) ? em.SoundAttenuationDb : DefaultSoundDb;
                        int at = 0; while (at < into.Count && into[at].T <= tEarth) at++;
                        into.Insert(at, new TraceCrossing(tEarth, SolidFacesMetres, db, 0f, false, "earth", null, EarthMaterial, null, -1));
                        into.Insert(at + 1, new TraceCrossing(tEarth, 0f, db, 0f, false, "earth", null, EarthMaterial, null, -1));
                    }
                    break;
                }
                case TracePurpose.Hull:
                {
                    // ⭐ CE-4598 (B-1; 📄 docs/DESIGN_Vehicle_Breaching.md §7 V-1, V-5, D-4) — the hull guard's question: EVERY wall panel blocks
                    //   (a free wall too — the guard was blind to garden walls, fences and hedges, so every hull drove through them), within the
                    //   band below the line, and a building's breach never opens for a hull. ⛔ No woods, no clouds: a hull is not a round.
                    var fire = t_fire ??= new List<TerrainWorld.FireCrossing>();
                    World.QueryHull(from, to, fire, Doors, HullTrace.HullBandM);
                    for (int i = 0; i < fire.Count; i++)
                    {
                        var c = fire[i];
                        into.Add(new TraceCrossing(c.T, c.PathMetres, c.ResistanceMmRha, c.TopZ, IsHullBarrier(c.Kind),
                            c.Kind, c.Label, c.Material, c.Building, c.Storey) { EntryNormal = c.EntryNormal, ExitNormal = c.ExitNormal, Piece = c.Piece, Body = c.Body });   // ⭐ CE-3750 — the hull's vehicle
                    }
                    break;
                }
                default:
                    throw new NotSupportedException($"Trace({purpose}) is not built.");
            }
        }

        // ── ITerrainRenderGeometry (CE-1033 S1) ──

        object ITerrainRenderGeometry.Identity => World;

        /// <summary>The terrain mesh as DRAWN (⭐ CE-8309: the navmesh soup minus the self-drawn entities, TerrainWorldMesh.BuildDrawn), each triangle classed by its slope and its height over the ground.</summary>
        public void Build(out Vector3[] vertices, out int[] indices, out TerrainSurfaceKind[] kinds)
        {
            TerrainWorldMesh.BuildDrawn(World, out vertices, out indices, out _);   // ⭐ CE-8309 — what is DRAWN (no self-drawn car); the navmesh keeps the solid soup
            kinds = new TerrainSurfaceKind[indices.Length / 3];
            for (int t = 0; t < kinds.Length; t++)
                kinds[t] = Classify(vertices[indices[3 * t]], vertices[indices[3 * t + 1]], vertices[indices[3 * t + 2]]);
        }

        /// <summary>A triangle's kind by its slope and its height over the ground — ONE rule for the whole build and the chunks (CE-3423).</summary>
        private TerrainSurfaceKind Classify(Vector3 a, Vector3 b, Vector3 c)
        {
            var n = Vector3.Cross(b - a, c - a);
            float len = n.Length();
            if (len < 1e-9f || MathF.Abs(n.Z) / len < 0.5f) return TerrainSurfaceKind.Wall;
            var centre = (a + b + c) / 3f;
            return centre.Z > World.GroundHeightAt(centre.X, centre.Y) + 0.3f ? TerrainSurfaceKind.Roof : TerrainSurfaceKind.Ground;
        }

        // ── ITerrainChunkedGeometry (CE-3423, DESIGN_Map_3D_Mode §6ah) ──

        /// <inheritdoc/>
        public TerrainChunkLayout Chunks => TerrainWorldMesh.ChunkLayout(World);

        /// <summary>⭐ CE-4392 — this view's building damage (the table on its doors), opaque to the map.</summary>
        object? ITerrainChunkedGeometry.Damage => Doors?.Damage;

        /// <inheritdoc/>
        void ITerrainChunkedGeometry.ChunksTouchedBy(object? before, object? after, List<int> into) => ChunksTouchedBy(0, before, after, into);

        private void ChunksTouchedBy(int set, object? before, object? after, List<int> into)
        {
            var buildings = new HashSet<int>();
            DamagedBuildings.Touched(World, before as BuildingDamageTable, after as BuildingDamageTable, buildings);
            var seen = new HashSet<int>();
            foreach (int b in buildings)
                foreach (int k in TerrainWorldMesh.ChunksOfBuilding(World, set, b))
                    if (seen.Add(k)) into.Add(k);
        }

        /// <summary>⭐ <c>CE-5103</c> (DESIGN_Sparse_Terrain_Build §13.1) — a sparse terrain's chunk sets: each inset, then the outer; one (this query) otherwise.</summary>
        int ITerrainChunkedGeometry.ChunkSetCount => TerrainWorldMesh.ChunkSetCount(World);

        /// <summary>⭐ <c>CE-5103</c> — set 0 is this query; the others are made once per query (0 B on every later ask).</summary>
        ITerrainChunkedGeometry ITerrainChunkedGeometry.ChunkSet(int set)
        {
            if (set == 0) return this;
            var sets = _sets ??= MakeSets();
            return sets[set];
        }

        private ITerrainChunkedGeometry[]? _sets;

        private ITerrainChunkedGeometry[] MakeSets()
        {
            var a = new ITerrainChunkedGeometry[TerrainWorldMesh.ChunkSetCount(World)];
            a[0] = this;
            for (int i = 1; i < a.Length; i++) a[i] = new ChunkSetView(this, i);
            return a;
        }

        /// <summary>⭐ <c>CE-5103</c> — one chunk set of a sparse terrain, seen through its query (the same world identity, the same doors and damage).</summary>
        private sealed class ChunkSetView : ITerrainChunkedGeometry
        {
            private readonly TerrainWorldQuery _q;
            private readonly int _set;
            public ChunkSetView(TerrainWorldQuery q, int set) { _q = q; _set = set; }
            public object Identity => _q.World;
            public void Build(out Vector3[] vertices, out int[] indices, out TerrainSurfaceKind[] kinds) => _q.Build(out vertices, out indices, out kinds);
            public void BuildTagged(out Vector3[] vertices, out int[] indices, out TerrainSurfaceKind[] kinds, out string?[] materials) => _q.BuildTagged(out vertices, out indices, out kinds, out materials);
            public TerrainChunkLayout Chunks => TerrainWorldMesh.ChunkLayout(_q.World, _set);
            public object? Damage => _q.Doors?.Damage;
            public void ChunksTouchedBy(object? before, object? after, List<int> into) => _q.ChunksTouchedBy(_set, before, after, into);
            public void BuildChunk(int cx, int cy, int level, TerrainChunkPart part, out Vector3[] vertices, out int[] indices, out TerrainSurfaceKind[] kinds, out string?[] materials)
                => _q.BuildChunkIn(_set, cx, cy, level, part, null, out vertices, out indices, out kinds, out materials);
            public void BuildChunk(int cx, int cy, int level, TerrainChunkPart part, object? damage, out Vector3[] vertices, out int[] indices, out TerrainSurfaceKind[] kinds, out string?[] materials)
                => _q.BuildChunkIn(_set, cx, cy, level, part, damage, out vertices, out indices, out kinds, out materials);
            public void BuildOutside(out Vector3[] vertices, out int[] indices, out TerrainSurfaceKind[] kinds, out string?[] materials)
                => _q.BuildOutsideIn(_set, out vertices, out indices, out kinds, out materials);
            public int ChunkSetCount => 1;
            public ITerrainChunkedGeometry ChunkSet(int set) => this;
        }

        /// <inheritdoc/>
        public void BuildChunk(int cx, int cy, int level, TerrainChunkPart part, out Vector3[] vertices, out int[] indices, out TerrainSurfaceKind[] kinds, out string?[] materials)
            => BuildChunk(cx, cy, level, part, null, out vertices, out indices, out kinds, out materials);

        /// <summary>⭐ CE-4392 — the chunk under <paramref name="damage"/> (a <see cref="BuildingDamageTable"/>, or null): only the objects part differs.</summary>
        public void BuildChunk(int cx, int cy, int level, TerrainChunkPart part, object? damage, out Vector3[] vertices, out int[] indices, out TerrainSurfaceKind[] kinds, out string?[] materials)
            => BuildChunkIn(0, cx, cy, level, part, damage, out vertices, out indices, out kinds, out materials);

        private void BuildChunkIn(int set, int cx, int cy, int level, TerrainChunkPart part, object? damage, out Vector3[] vertices, out int[] indices, out TerrainSurfaceKind[] kinds, out string?[] materials)
        {
            var v = new List<Vector3>(); var t = new List<int>(); var g = new List<TerrainTriangleTag>();
            int water = 0;
            bool trees = part is TerrainChunkPart.ChunkTrees or TerrainChunkPart.ChunkCanopy;
            if (part == TerrainChunkPart.ChunkGround) TerrainWorldMesh.BuildChunkGround(World, set, cx, cy, level, v, t, g);
            else if (trees) TerrainWorldMesh.BuildChunkTrees(World, set, cx, cy, part == TerrainChunkPart.ChunkTrees, v, t, g);   // ⭐ CE-4377 §6ai
            else TerrainWorldMesh.BuildChunkObjects(World, set, cx, cy, damage as BuildingDamageTable, v, t, g, out water);
            vertices = v.ToArray(); indices = t.ToArray();
            int n = indices.Length / 3, solid = n - water;
            kinds = new TerrainSurfaceKind[n]; materials = new string?[n];
            for (int k = 0; k < n; k++)
            {
                if (k >= solid) { kinds[k] = TerrainSurfaceKind.Water; materials[k] = "water"; continue; }
                var tag = g[k];
                if (tag.Material == TerrainWorldMesh.SkirtMaterial) { kinds[k] = TerrainSurfaceKind.Ground; continue; }   // L-4: a skirt is ground, never a wall
                if (trees) { kinds[k] = TerrainSurfaceKind.Wall; materials[k] = tag.Material; continue; }                // T-4: a tree's colour is its material's
                kinds[k] = Classify(vertices[indices[3 * k]], vertices[indices[3 * k + 1]], vertices[indices[3 * k + 2]]);
                materials[k] = tag.Material;
            }
        }

        /// <inheritdoc/>
        public void BuildOutside(out Vector3[] vertices, out int[] indices, out TerrainSurfaceKind[] kinds, out string?[] materials)
            => BuildOutsideIn(0, out vertices, out indices, out kinds, out materials);

        /// <summary>⭐ CE-5103 — set <paramref name="set"/>'s outside (<see cref="TerrainWorldMesh.BuildChunkOutside"/>): the apron, an inset's collar, or the apron round the outer.</summary>
        private void BuildOutsideIn(int set, out Vector3[] vertices, out int[] indices, out TerrainSurfaceKind[] kinds, out string?[] materials)
        {
            TerrainWorldMesh.BuildChunkOutside(World, set, out vertices, out indices);
            kinds = new TerrainSurfaceKind[indices.Length / 3];   // Ground (0)
            materials = new string?[kinds.Length];
            bool collar = TerrainWorldMesh.ChunkSetCount(World) > 1 && set != TerrainWorldMesh.OuterChunkSet(World);
            if (!collar) Array.Fill(materials, TerrainWorldMesh.ApronMaterial);   // ⭐ CE-5103 — an inset's collar is real ground (the outer's), drawn as plain ground
        }

        /// <summary>⭐ CE-1033 S4 — <see cref="Build"/>, with each triangle's material from the mesh's tags (a prism's material,
        /// <c>"forest"</c> ground) and the water surfaces appended as flat <see cref="TerrainSurfaceKind.Water"/> triangles at the
        /// lowest ground height round their edge (the soup leaves a hole there — water is not walkable).</summary>
        public void BuildTagged(out Vector3[] vertices, out int[] indices, out TerrainSurfaceKind[] kinds, out string?[] materials)
        {
            Build(out var soupVerts, out var soupIndices, out var soupKinds);
            TerrainWorldMesh.BuildDrawn(World, out _, out _, out var tags);   // ⭐ CE-8309 — the same drawn soup as Build's triangles
            var v = new List<Vector3>(soupVerts);
            var idx = new List<int>(soupIndices);
            var k = new List<TerrainSurfaceKind>(soupKinds);
            var m = new List<string?>(soupKinds.Length);
            for (int t = 0; t < soupKinds.Length; t++) m.Add(t < tags.Length ? tags[t].Material : null);

            // ⭐ the APRON (TerrainWorldMesh.BuildApron) — fake ground round the terrain, drawn only: the navmesh reads TerrainWorldMesh.Build, never this
            TerrainWorldMesh.BuildApron(World, out var apronVerts, out var apronIndices);
            int apronBase = v.Count;
            v.AddRange(apronVerts);
            for (int i = 0; i < apronIndices.Length; i += 3)
            {
                idx.Add(apronBase + apronIndices[i]); idx.Add(apronBase + apronIndices[i + 1]); idx.Add(apronBase + apronIndices[i + 2]);
                k.Add(TerrainSurfaceKind.Ground);
                m.Add(TerrainWorldMesh.ApronMaterial);
            }
            foreach (var s in World.Surfaces)
            {
                int before = idx.Count;
                TerrainWorldMesh.AppendWater(World, s, v, idx);   // ⭐ CE-3423 — the ONE water builder, shared with the chunks
                for (int i = before; i < idx.Count; i += 3) { k.Add(TerrainSurfaceKind.Water); m.Add("water"); }
            }
            vertices = v.ToArray();
            indices = idx.ToArray();
            kinds = k.ToArray();
            materials = m.ToArray();
        }

        /// <summary>
        /// The stand-in's meaning of a closed barrier: a floor or stair (slab, ramp), a door leaf, or a wall panel of a building — the
        /// pieces that ENCLOSE a space, so a blast does not diffract round them (<c>DESIGN_Building_Interiors.md</c> W-7′). A free-standing
        /// wall or a solid block is not one.
        /// </summary>
        public static bool IsClosedBarrier(string kind, string? building, string? label = null)
            => kind is "slab" or "ramp" or "door" || (kind == "panel" && building != null)
               || (label != null && label.StartsWith(DitchPresets.DugoutRoofLabel, StringComparison.Ordinal));   // ⭐ CE-13020 (DG-4) — a dugout's roof ENCLOSES its shelter: the burst is on the roof, the man under it

        /// <summary>
        /// ⭐ <c>CE-4598</c> (B-1; 📄 docs/DESIGN_Vehicle_Breaching.md §7 V-1) — what stops a HULL: every wall PANEL, a building's or a free
        /// wall's, beside the closed barriers. ⛔ Not the blast meaning above (W-7′): a blast diffracts round a garden wall; a hull does not
        /// drive through one. A solid block is the guard's rise test, not this.
        /// </summary>
        public static bool IsHullBarrier(string kind) => kind is "slab" or "ramp" or "door" or "panel";
    }
}
