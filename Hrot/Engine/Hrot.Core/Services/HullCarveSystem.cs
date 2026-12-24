using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading.Tasks;
using Fdp.Core;
using Fdp.Core.Jobs;
using Fdp.Core.Logging;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Terrain;

namespace Hrot.Map.Common.Services;

/// <summary>
/// ⭐⭐ <c>CE-3829</c> (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §1 R5, §3 the module diagram) — a SLOW VESSEL IS CUT FROM THE INFANTRY MESH, on its OWN sim-time loop:
/// at sim times k · <see cref="CarveRefreshS"/> every vessel slower than <see cref="CarveSpeedMps"/> is cut where its LAST PUBLISHED sample stamped at or before
/// k · <see cref="CarveRefreshS"/> − <see cref="CarveDelayS"/> put it (<see cref="NetworkTransform"/>: every node holds the same bytes — ⛔ never
/// <c>ReplicatedMotion.Project</c>, which depends on when each node heard the sample, §9 T4), quantised: a framed vessel by its template's SHELL pieces (the openings — the ramp, the
/// doors — are not pieces), an unframed one by its body box; swept AFT and ABEAM by its velocity × the refresh, ⛔ never ahead of the bow. The pieces go to the node's
/// <see cref="INavmeshCarver"/> (copy-on-write at the mesh level, §4 ①) OFF the frame thread; the carved provider lands by <see cref="StepLanding"/> (the step the change happens at is
/// the sim's) and is published through the node's <see cref="SwitchableNavmeshProvider"/> (one reference swap, R-218). A new base navmesh (a terrain load, an obstacle bake) is carved again.
/// <para>⭐ A serial pre-pass on every node (registered by the entity-creation pack beside the obstacle bake, which it never goes through: that bake is whole-world and wall-clock paced).
/// It touches only the navmesh — sight, cover and the drawn terrain never see a hull cut.</para>
/// <para>⚠ A node with no published sample of a vessel (the editor: one node, no replication) cuts it from its live pose sampled at the same delayed instant.</para>
/// </summary>
[UpdateInPhase(SystemPhase.BeforeSync)]
[SingleInstance]
[TickMode(TickPolicy.EveryFrame)]   // a new base navmesh is carved again even while paused; the refresh itself is paced by sim time
public sealed class HullCarveSystem : IEcsModuleSystem
{
    /// <summary>The refresh (s of sim time).</summary>
    public const float CarveRefreshS = 20f;
    /// <summary>How far before the refresh the pose is taken (s): every node has heard the sample by then.</summary>
    public const float CarveDelayS = 2f;
    /// <summary>A vessel at or above this speed (m/s) is not cut: it is gone before the cut lands (S-5's steering is its answer).</summary>
    public const float CarveSpeedMps = 1f;
    /// <summary>The pose quantum (m) and the heading quantum (°).</summary>
    public const float PositionQuantumM = 0.25f, YawQuantumDeg = 1f;
    /// <summary>The hull's cut reaches this far under its lowest piece (m): the band's water lies under the deck, the bed under the keel.</summary>
    public const float BelowKeelM = 3f;
    /// <summary>The height of an unframed vessel's body box when its collider says none (m).</summary>
    public const float DefaultHullHeightM = 3f;

    /// <summary>One vessel's pose as a cut takes it: the sample, its velocity, its stamp.</summary>
    internal struct Sample { public bool Has; public Vector3 Position; public Quaternion Rotation; public Vector3 Velocity; public double Stamp; }

    /// <summary>⭐ The settle rule: a published sample stamped at or before <paramref name="cutoff"/> replaces the settled one (the newest such sample is the one every node holds at the
    /// refresh — samples arrive in order); a later one is ignored until the next refresh's cutoff. False when not taken.</summary>
    internal static bool Settle(ref Sample settled, in NetworkTransform nt, Vector3 velocity, double cutoff)
    {
        if (nt.SimStamp > cutoff) return false;
        settled = new Sample { Has = true, Position = nt.LastPosition, Rotation = nt.LastRotation, Velocity = velocity, Stamp = nt.SimStamp };
        return true;
    }

    [Fdp.Core.WorldDerived("the last published sample at or before the next cut instant, per vessel; refilled from the replicated samples")]
    private readonly Dictionary<Entity, Sample> _settled = new();
    [Fdp.Core.WorldDerived("the cached query over the bodies a vessel may be; rebuilt for another world")]
    private EntityQuery? _query;
    [Fdp.Core.WorldDerived("the world the cached query was built on")]
    private EntityRepository? _queryWorld;
    [Fdp.Core.FrameScratch("the vessels seen this tick")]
    private readonly List<Entity> _seen = new();
    [Fdp.Core.FrameScratch("settled samples of vessels gone this tick")]
    private readonly List<Entity> _gone = new();

    [Fdp.Core.WorldDerived("the cut the published provider carries; re-derived at the next refresh")]
    private List<HullCut> _applied = new();
    [Fdp.Core.WorldDerived("the cut the vessels ask for (last refresh); re-derived at the next refresh")]
    private List<HullCut> _wanted = new();
    [Fdp.Core.WorldDerived("the next refresh index k (sim time k x CarveRefreshS)")]
    private long _next;   // k = 0: the first tick cuts from the poses the world was loaded with (no sample is published yet; every node loaded the same)
    [Fdp.Core.WorldDerived("background carve")]
    private Task<INavmeshProvider?>? _running;
    [Fdp.Core.ProtocolCache("frame the in-flight carve was started on (it lands by the next step, StepLanding)")]
    private long _runningFrame = -1;
    [Fdp.Core.WorldDerived("the provider the in-flight carve was made from")]
    private INavmeshProvider? _runningBasis;
    [Fdp.Core.WorldDerived("the cut the in-flight carve makes")]
    private List<HullCut> _runningCuts = new();
    [Fdp.Core.WorldDerived("the provider this system last published (its own carve)")]
    private INavmeshProvider? _published;
    private int _epoch;   // the world the state above describes (WorldEpoch)

    /// <summary>Carves published (diagnostics / rails).</summary>
    [field: Fdp.Core.WorldDerived("diagnostics counter of carves")]
    public int Carves { get; private set; }
    /// <summary>The last carve's measurements.</summary>
    [field: Fdp.Core.WorldDerived("diagnostics: the last carve's measurements")]
    public CarveStats LastStats { get; private set; }
    /// <summary>The cut the published navmesh carries (rails).</summary>
    public IReadOnlyList<HullCut> Applied => _applied;

    public void Execute(ISimulationView view, float dt)
    {
        if (view is not EntityRepository world) return;
        if (Fdp.Toolkit.Replication.Services.WorldEpoch.Moved(view, ref _epoch))
        {
            _settled.Clear(); _applied = new(); _wanted = new(); _next = 0; _published = null; _running = null;
        }
        var bakery = world.HasSingletonManaged<StaticObstacleBakery>() ? world.GetSingletonManaged<StaticObstacleBakery>() : null;
        if (bakery?.Residency.NavmeshCarver is not { } carver || bakery.Residency.Navmesh is not { } switchable) return;
        if (!world.HasSingletonManaged<TerrainWorld>() || world.GetSingletonManaged<TerrainWorld>() is not { } terrain) return;
        double now = Fdp.Toolkit.Time.SimClock.Of(world).TotalTime;

        Capture(world, now);

        if (_running != null)
        {
            if (!StepLanding.MayLand(_running, _runningFrame, world)) return;
            var task = _running; _running = null;
            INavmeshProvider? carved = null;
            if (task.IsFaulted) FdpLog<HullCarveSystem>.Warn($"[HullCarve] the carve failed: {task.Exception?.GetBaseException().Message}");
            else carved = task.Result;
            if (carved != null && ReferenceEquals(switchable.Current, _runningBasis))
            {
                switchable.Publish(carved);
                carver.Published(carved);
                _published = carved; _applied = _runningCuts; Carves++;
                var st = LastStats;
                FdpLog<HullCarveSystem>.Info($"[HullCarve] t {now:0.0} s: {_applied.Count} piece(s) cut — {st.TilesRebaked} tile(s) re-baked, {st.TilesCopied} copied, {st.TotalMs} ms (bake {st.BakeMs}, assemble {st.AssembleMs})");
            }
        }

        // a new base navmesh (a terrain load, an obstacle bake) carries no cut: carve it again
        var current = switchable.Current;
        bool rebased = !ReferenceEquals(current, _published);
        if (rebased) { _published = null; _applied = new(); }

        // k = 0 waits for the FIRST ADVANCING frame (sim time > 0): before it the scenario's entities may still be arriving (a load, edit mode)
        if (now > 0d && now >= _next * (double)CarveRefreshS)
        {
            _wanted = CutsNow(world, terrain);
            _next = (long)Math.Floor(now / CarveRefreshS) + 1;
            if (!Same(_wanted, _applied)) FdpLog<HullCarveSystem>.Info($"[HullCarve] t {now:0.0} s: {_settled.Count} vessel(s) seen, {_wanted.Count} piece(s) to cut");
        }
        if (_wanted.Count == 0 && _applied.Count == 0) return;
        if (Same(_wanted, _applied)) return;
        var basis = current; var cuts = _wanted; var previous = _applied;
        _runningBasis = basis; _runningCuts = cuts; _runningFrame = StepLanding.FrameOf(world);
        _running = StepLanding.Start(world, () =>
        {
            var made = carver.Carve(basis, terrain, cuts, previous, out var stats);
            LastStats = stats;
            return made;
        });
    }

    /// <summary>The instant the next cut's poses are taken at (s of sim time).</summary>
    private double Cutoff => _next * (double)CarveRefreshS - CarveDelayS;

    // each tick: every vessel's last published sample at or before the cutoff (samples arrive in order, so the newest one not past it is the one every node holds at the refresh)
    internal void Capture(EntityRepository world, double now)
    {
        if (!world.IsComponentTypeRegistered<TkbIdentity>()) return;
        bool net = world.IsComponentTypeRegistered<NetworkTransform>();
        bool netVel = world.IsComponentTypeRegistered<NetworkVelocity>();
        double cutoff = Cutoff;
        _seen.Clear();
        if (!ReferenceEquals(_queryWorld, world)) { _query = world.Query().With<SimTransform>().With<TkbIdentity>().Build(); _queryWorld = world; }   // R-2084 — built once per world, never per frame
        foreach (var e in _query!)
        {
            if (Fdp.Toolkit.Motion.Locomotions.DomainOf(Fdp.Toolkit.Motion.Locomotions.Of(world, e)) != Fdp.Toolkit.Motion.MotionDomain.Naval) continue;   // a few component reads, no allocation
            _seen.Add(e);
            _settled.TryGetValue(e, out var s);
            if (_next == 0)
            {
                // k = 0 — the first refresh cuts every hull where the world was LOADED (every node loaded the same; no sample is published yet)
                ref readonly var t0 = ref world.GetComponentRO<SimTransform>(e);
                _settled[e] = new Sample { Has = true, Position = t0.Position, Rotation = t0.Rotation, Velocity = Vector3.Zero, Stamp = now };
                continue;
            }
            if (net && world.HasComponent<NetworkTransform>(e) && world.GetComponentRO<NetworkTransform>(e) is var nt && nt.SimStamp > 0d)
            {
                var v = world.HasAuthority<SimTransform>(e) ? nt.LastVelocity
                      : netVel && world.HasComponent<NetworkVelocity>(e) ? world.GetComponentRO<NetworkVelocity>(e).Value : Vector3.Zero;
                if (Settle(ref s, in nt, v, cutoff)) _settled[e] = s;
            }
            else if (now <= cutoff || !s.Has)
            {
                // ⚠ no published sample (one node, no replication): the live pose at the same delayed instant
                ref readonly var t = ref world.GetComponentRO<SimTransform>(e);
                Fdp.Toolkit.Replication.ReplicatedMotion.Of(world, e, out _, out var v);
                float speed = Fdp.Toolkit.Motion.Locomotions.SpeedOf(world, e);
                if (v.LengthSquared() < 1e-6f && speed > 0f) v = new Vector3(Forward(TerrainObstacles.Yaw(t.Rotation)) * speed, 0f);
                _settled[e] = new Sample { Has = true, Position = t.Position, Rotation = t.Rotation, Velocity = v, Stamp = now };
            }
        }
        if (_settled.Count > _seen.Count)
        {
            _gone.Clear();
            foreach (var k in _settled.Keys) if (!_seen.Contains(k)) _gone.Add(k);
            foreach (var k in _gone) _settled.Remove(k);
        }
    }

    // the pieces of every slow vessel, from its settled sample, quantised (a list per refresh: not every frame)
    private List<HullCut> CutsNow(EntityRepository world, TerrainWorld terrain)
    {
        var cuts = new List<HullCut>();
        var order = new List<Entity>(_settled.Keys);
        order.Sort(static (a, b) => a.Index.CompareTo(b.Index));
        foreach (var e in order)
        {
            var s = _settled[e];
            if (!s.Has || !world.IsAlive(e)) continue;
            FramePieces? pieces = world.IsComponentTypeRegistered<FramedBuilding>() && world.HasComponent<FramedBuilding>(e)
                ? FramePieces.Of(terrain.FrameAssets, world.GetComponentRO<FramedBuilding>(e).Template.ToString()) : null;
            PiecesOf(in s, e.Index, pieces, BodyOf(world, e), cuts);
        }
        return cuts;
    }

    /// <summary>
    /// ⭐ The pieces one vessel cuts, from its settled sample: none at or above <see cref="CarveSpeedMps"/>; else its pose quantised, each piece (the template's shell prisms of a framed
    /// vessel — <paramref name="pieces"/> —, else the body box <paramref name="body"/>: length, width, height) posed there and swept by its drift over the refresh, AFT and ABEAM only.
    /// A pure function of the sample: two nodes holding the same sample cut the same pieces.
    /// </summary>
    internal static void PiecesOf(in Sample s, int hull, FramePieces? pieces, Vector3 body, List<HullCut> into)
    {
        var v2 = new Vector2(s.Velocity.X, s.Velocity.Y);
        if (v2.Length() >= CarveSpeedMps) return;
        float yaw = Quantise(TerrainObstacles.Yaw(s.Rotation), YawQuantumDeg * MathF.PI / 180f);
        var at = new Vector3(Quantise(s.Position.X, PositionQuantumM), Quantise(s.Position.Y, PositionQuantumM), Quantise(s.Position.Z, PositionQuantumM));
        var fwd = Forward(yaw); var abeam = new Vector2(-fwd.Y, fwd.X);
        var drift = v2 * CarveRefreshS;
        float ahead = Vector2.Dot(drift, fwd), side = Vector2.Dot(drift, abeam);
        var sweep = MathF.Min(ahead, 0f) * fwd + side * abeam;   // aft and abeam; ⛔ never ahead of the bow
        sweep = new Vector2(Quantise(sweep.X, PositionQuantumM), Quantise(sweep.Y, PositionQuantumM));
        float c = MathF.Cos(yaw), sn = MathF.Sin(yaw);
        Vector2 ToWorld(Vector2 l) => new(at.X + l.X * c - l.Y * sn, at.Y + l.X * sn + l.Y * c);
        if (pieces != null)
        {
            float floor = pieces.Min.Z;
            foreach (var p in pieces.Local.Prisms)
            {
                if (p.Footprint.Length < 3 || p.TopZ < floor - 0.5f) continue;   // the scratch ground far below is never a piece
                var pts = new List<Vector2>(p.Footprint.Length * 2);
                foreach (var l in p.Footprint) { var w = ToWorld(l); pts.Add(w); if (sweep != Vector2.Zero) pts.Add(w + sweep); }
                into.Add(new HullCut(hull, ConvexHull(pts), at.Z + MathF.Min(p.BaseZ, floor) - BelowKeelM, at.Z + p.TopZ));
            }
            return;
        }
        if (body.X <= 0f || body.Y <= 0f) return;
        // an unframed vessel: its TKB body box (the obstacle pipeline's own box → footprint, TerrainObstacles.PrismOf)
        var box = TerrainObstacles.PrismOf(at, yaw, new ObstacleShape { Length = body.X, Width = body.Y, Height = body.Z }, BoxMaterial);
        var all = new List<Vector2>(box.Footprint.Length * 2);
        foreach (var w in box.Footprint) { all.Add(w); if (sweep != Vector2.Zero) all.Add(w + sweep); }
        into.Add(new HullCut(hull, ConvexHull(all), at.Z - BelowKeelM, at.Z + body.Z));
    }

    private static readonly TerrainMaterial BoxMaterial = TerrainObstacles.MaterialOf(TerrainMaterialLibrary.Shared, "steel", out _);

    // an unframed vessel's body: its kinematic length and width (else the square in its collider's circle), its collider's height
    private static Vector3 BodyOf(EntityRepository world, Entity e)
    {
        float length = 0f, width = 0f, height = DefaultHullHeightM;
        if (world.IsComponentTypeRegistered<global::CarKinem.Core.VehicleParams>() && world.HasComponent<global::CarKinem.Core.VehicleParams>(e))
        {
            ref readonly var vp = ref world.GetComponentRO<global::CarKinem.Core.VehicleParams>(e);
            length = vp.Length; width = vp.Width;
        }
        if (world.IsComponentTypeRegistered<Fdp.Toolkit.Physics.Components.PhysicsCollider>() && world.HasComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>(e))
        {
            ref readonly var col = ref world.GetComponentRO<Fdp.Toolkit.Physics.Components.PhysicsCollider>(e);
            if (col.Height > 0f) height = col.Height;
            if (length <= 0f || width <= 0f) length = width = col.Radius * MathF.Sqrt(2f);
        }
        return new Vector3(length, width, height);
    }

    private static Vector2 Forward(float yaw) => new(MathF.Cos(yaw), MathF.Sin(yaw));
    private static float Quantise(float v, float q) => MathF.Round(v / q) * q;

    /// <summary>The convex hull of <paramref name="pts"/> (Andrew's monotone chain), counter-clockwise.</summary>
    internal static Vector2[] ConvexHull(List<Vector2> pts)
    {
        pts.Sort(static (a, b) => a.X != b.X ? a.X.CompareTo(b.X) : a.Y.CompareTo(b.Y));
        var h = new Vector2[pts.Count * 2];
        int k = 0;
        static float Cross(Vector2 o, Vector2 a, Vector2 b) => (a.X - o.X) * (b.Y - o.Y) - (a.Y - o.Y) * (b.X - o.X);
        for (int i = 0; i < pts.Count; i++) { while (k >= 2 && Cross(h[k - 2], h[k - 1], pts[i]) <= 0f) k--; h[k++] = pts[i]; }
        for (int i = pts.Count - 2, t = k + 1; i >= 0; i--) { while (k >= t && Cross(h[k - 2], h[k - 1], pts[i]) <= 0f) k--; h[k++] = pts[i]; }
        return h.AsSpan(0, Math.Max(0, k - 1)).ToArray();
    }

    private static bool Same(List<HullCut> a, List<HullCut> b)
    {
        if (a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++)
        {
            if (a[i].Hull != b[i].Hull || a[i].MinZ != b[i].MinZ || a[i].MaxZ != b[i].MaxZ || a[i].Footprint.Length != b[i].Footprint.Length) return false;
            for (int j = 0; j < a[i].Footprint.Length; j++) if (a[i].Footprint[j] != b[i].Footprint[j]) return false;
        }
        return true;
    }
}
