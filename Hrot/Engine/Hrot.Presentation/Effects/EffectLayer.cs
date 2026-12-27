using System.Numerics;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Tkb.Domain;
using Fdp.Toolkit.Vis2D.Abstractions;
using Fdp.Toolkit.Vis3D;
using Hrot.Core.Tkb;
using Hrot.Map.Common.Components;
using Hrot.UI.Common.Map3D;
using Raylib_cs;
using Hrot.Map.Common;

namespace Hrot.UI.Common.Effects;

/// <summary>
/// ⭐⭐ CE-1042 E3 — draws the realism EFFECT entities on the map, in BOTH modes, from their TKB type (docs/DESIGN_Visual_Effects.md
/// VE-F): <b>2-D</b> a star (muzzle flash), an expanding disc (explosion), a dark blot (decal), a short streak (tracer); <b>3-D</b>
/// glowing spheres for flash and fireball (additive), a dark disc DRAPED on the ground for the decal (R-248), a glowing streak for
/// the tracer. Every look — size, colour, duration, fade — is the type's <see cref="EffectVisualDto"/>, drawn at the phase
/// <c>Age / Duration</c>. Attached by <c>MapInteractionPack.AttachMapLayers</c>, so every map host has it (R-254). No gizmos (U2).
/// <para>⚠ The muzzle (VE-E): until <c>Muzzle.Of</c> (E4, VE-K) a flash and a tracer start at the FRONT of the shooter's drawn box,
/// in its upper half — the same box in 2-D and 3-D, so the two modes agree.</para>
/// <para>⚠ Deviation, argued: ONE layer with both passes rather than <c>EffectLayer2D</c> + <c>EffectLayer3D</c> — the query, the TKB
/// lookups and the muzzle are shared, as in the gizmo layer.</para>
/// </summary>
public sealed class EffectLayer : ISceneLayer   // ⭐ CE-3289 — the world: filmed
{
    private readonly Func<EntityRepository?> _world;
    private readonly Func<ITkbDatabase?> _tkb;
    private readonly EntityBodyLayer3D? _bodies;
    private EntityRepository? _queryWorld;
    private EntityQuery? _query;
    private EntityRepository? _cloudWorld;
    private EntityQuery? _cloudQuery;

    public EffectLayer(Func<EntityRepository?> world, Func<ITkbDatabase?> tkb, EntityBodyLayer3D? bodies = null)
    {
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _tkb = tkb ?? throw new ArgumentNullException(nameof(tkb));
        _bodies = bodies;
    }

    public string Name => "Effects";
    public int LayerBitIndex => -1;
    public bool Has3D => true;

    /// <summary>The ground height at (x, y) — where a decal is draped in 3-D. Null ⇒ the decal's own height.</summary>
    public Func<float, float, float>? GroundHeight { get; set; }

    /// <summary>Effects drawn in the last frame (either mode) — the rail's counter.</summary>
    public int Drawn { get; private set; }

    /// <summary>⭐ CE-1165 — gas / smoke clouds drawn in the last frame (either mode) — the rail's counter.</summary>
    public int CloudsDrawn { get; private set; }

    public void Update(float dt) { }
    public bool HandleInput(Vector2 worldPos, MapMouseButton button, bool isPressed) => false;
    public Entity? PickEntity(Vector2 worldPos) => null;

    /// <summary>One effect, resolved for drawing: what it is, where, how far through its life, how opaque — and (W3) its own seed and
    /// age in seconds, from which its particles are derived (stateless, VE-P).</summary>
    public readonly record struct Resolved(EffectVisualDto Look, Vector3 At, Vector3 Toward, float Phase, float Opacity, Color Colour,
                                           int Seed = 0, float Age = 0f, Vector3 Forward = default, EffectFlight? Flight = null)
    {
        /// <summary>⭐ CE-1129 (VE §10 IM-6) — the surface a decal lies on: its rotation's +Z (up for a ground mark and a burst's scorch).</summary>
        public Vector3 Normal { get; init; } = Vector3.UnitZ;
        /// <summary>⭐ CE-1146 PR-2 (Map 3-D §6aa.next SW) — the wind at a smoke column (m/s, toward; X east, Y north), from the world's
        /// weather; null where the world models no weather (the old light breeze).</summary>
        public Vector2? Wind { get; init; }
        /// <summary>⭐ CE-4635 (flame weapons §8) — the size this item draws at (m), when it is not the look's own (a burning spot sized by its radius): 0 ⇒ <c>Look.Size</c>.
        /// Presentation only — a state item shares ONE cached look, so its size cannot ride on a per-item copy of the look (that would allocate).</summary>
        public float Extent { get; init; }
        /// <summary>⭐ CE-4635 — a flame jet's half-angle (radians): it widens from the muzzle (<see cref="At"/>) to <see cref="Toward"/> by this much.</summary>
        public float HalfAngle { get; init; }
        /// <summary>⭐ §9.7 — a water stream's launch velocity (m/s), its time in the air (s) and its splash radius (m).</summary>
        public Vector3 Velocity { get; init; }
        public float FlightSeconds { get; init; }
        public float Splash { get; init; }
        /// <summary>⭐ CE-4635 (U-4) — a scorch mark's length × width (m); (0, 0) ⇒ an ordinary round decal. Lies at <see cref="At"/>, turned <see cref="Heading"/> (radians).</summary>
        public Vector2 Rect { get; init; }
        public float Heading { get; init; }
    }

    public static float SizeOf(in Resolved r) => r.Extent > 0f ? r.Extent : r.Look.Size;

    /// <summary>Every live effect resolved for drawing — railable without a GL context.</summary>
    public List<Resolved> Resolve()
    {
        var list = new List<Resolved>();
        ResolveInto(list);
        return list;
    }

    /// <summary>⭐ CE-4432 (R-2084) — <see cref="Resolve"/> into the caller's list (cleared first): the draw passes reuse one, 0 B per frame.</summary>
    public void ResolveInto(List<Resolved> list)
    {
        list.Clear();
        var world = _world();
        if (world == null || !world.IsComponentTypeRegistered<Fdp.Toolkit.Time.Lifespan>() || !world.IsComponentTypeRegistered<TkbIdentity>()) return;
        if (!ReferenceEquals(world, _queryWorld))
        {
            _queryWorld = world;
            _query = world.Query().With<Fdp.Toolkit.Time.Lifespan>().With<TkbIdentity>().With<SimTransform>().Build();
        }
        var tkb = _tkb();
        bool anchored = world.IsComponentTypeRegistered<EffectAnchor>();
        bool flying = world.IsComponentTypeRegistered<EffectFlight>();   // ⭐ CE-1115
        bool weather = world.IsComponentTypeRegistered<Fdp.Toolkit.Weather.WeatherConditions>();   // ⭐ CE-1146 PR-2
        // ⭐ W1 (VE-Q, VE-G) — the phase is the SIM clock's: paused ⇒ frozen; in a replay, the recording's own time (VE-R).
        double now = Fdp.Toolkit.Time.SimClock.TotalTimeOf(world);   // ⭐ CE-4635 — no boxed clock per frame
        foreach (var e in _query!)
        {
            if (EffectTkbCatalog.VisualOf(tkb, world.GetComponentRO<TkbIdentity>(e).TkbType) is not { } look) continue;
            var life = world.GetComponentRO<Fdp.Toolkit.Time.Lifespan>(e);
            var at = world.GetComponentRO<SimTransform>(e).Position;
            var toward = Vector3.Zero;
            var forward = Vector3.Zero;   // ⭐ CE-1070 — the weapon's pointing direction at the muzzle, for a flash
            if (anchored && world.HasComponent<EffectAnchor>(e))
            {
                var a = world.GetComponentRO<EffectAnchor>(e);
                if (a.Shooter == Entity.Null || !world.IsAlive(a.Shooter)) continue;   // VE-J: the shooter gone ⇒ the effect ends
                if (a.Kind == EffectAnchorKind.Body)
                {
                    // ⭐ W3 (VE-P) — flames and smoke sit on the wreck's top and scale with its footprint (a car burns smaller than a tank).
                    at = BodyTopOf(world, a.Shooter, tkb, out float scale);
                    look = look with { Size = look.Size * scale };
                }
                else
                {
                    at = MuzzleOf(world, a.Shooter, a.WeaponIndex, tkb, out forward);
                    toward = a.Toward;
                }
            }
            if (life.IsOver(now)) continue;   // its time passed this frame; LifespanSystem removes it (or the replay already did)
            float remaining = life.Remaining(now);
            float opacity = look.FadeSeconds > 0f && remaining < look.FadeSeconds ? Math.Clamp(remaining / look.FadeSeconds, 0f, 1f) : 1f;
            var colour = ParseRgba(look.ColorHex);
            EffectFlight? flight = flying && world.HasComponent<EffectFlight>(e) ? world.GetComponentRO<EffectFlight>(e) : null;
            list.Add(new Resolved(look, at, toward, life.Phase(now), opacity, colour, Seed: e.Index * 7919 + e.Generation, Age: life.Age(now),
                                  Forward: forward, Flight: flight)
                     {
                         Normal = Vector3.Transform(Vector3.UnitZ, world.GetComponentRO<SimTransform>(e).Rotation),
                         // ⭐ CE-1146 PR-2 — the wind half way up the column (it rises six sizes)
                         Wind = weather && look.Kind == EffectKind.Smoke
                             ? Fdp.Toolkit.Weather.WeatherField.WindAt(world, at + new Vector3(0f, 0f, look.Size * 3f)) : null,
                     });
        }
        // decals underneath, then bursts, then fire, then smoke over it, then flashes and tracers
        list.Sort(ByOrder);
    }

    /// <summary>The draw passes' order over BOTH sources (entities, then state): decals underneath … (a rail may call it too).</summary>
    public static void SortForDraw(List<Resolved> list) => list.Sort(ByOrder);

    // ---- the STATE as a second source (CE-4635, docs/designs/weapons/DESIGN_Flame_Weapons.md §8) --------------------------------------------

    private ITkbDatabase? _looksTkb;
    private bool _looksSet;
    private EffectVisualDto? _fireLook, _smokeLook, _jetLook, _scorchLook, _waterLook;
    private Color _fireColour, _smokeColour, _jetColour, _scorchColour, _waterColour;
    /// <summary>⭐ §9.7 V-4 — steam's white.</summary>
    public static readonly Color SteamColour = new(236, 238, 240, 190);

    /// <summary>The smoke a burning spot sends up, as a fraction of its flame size (a small plume: a napalm strike's big smoke is its cloud entity).</summary>
    public const float SpotSmokeShare = Hrot.Look.Effects.FlameLook.SpotSmokeShare;   // ⭐ CE-11004 (RR-4) — the shared rule

    /// <summary>The slot a burning MAN's one fire takes in its seed (a holder's FireState has slots 0..<see cref="Fdp.Toolkit.Perception.Signatures.FireState.Capacity"/>-1).</summary>
    public const int ManFireSlot = Hrot.Look.Effects.FlameLook.ManFireSlot;

    /// <summary>How big a spot's flames are (m, the Fire look's <c>Size</c>) from its radius: <see cref="SpotSizePerRadius"/> of it — a tank wreck (half-length 3.5 m + the
    /// burn's reach, radius ≈ 4.5) keeps the 3.2 m flames its old effect entity had — within 0.3–8 m.</summary>
    public static float SpotSize(float radius) => Hrot.Look.Effects.FlameLook.SpotSize(radius);
    public const float SpotSizePerRadius = Hrot.Look.Effects.FlameLook.SpotSizePerRadius;

    private void EnsureStateLooks(ITkbDatabase? tkb)
    {
        if (_looksSet && ReferenceEquals(tkb, _looksTkb)) return;
        _looksSet = true; _looksTkb = tkb;
        _fireLook = EffectTkbCatalog.VisualOf(tkb, TkbEntityTypes.Effect_Fire);
        _smokeLook = EffectTkbCatalog.VisualOf(tkb, TkbEntityTypes.Effect_Smoke);
        _jetLook = EffectTkbCatalog.VisualOf(tkb, TkbEntityTypes.Effect_FlameJet);
        _scorchLook = EffectTkbCatalog.VisualOf(tkb, TkbEntityTypes.Effect_DecalLarge);
        _waterLook = EffectTkbCatalog.VisualOf(tkb, TkbEntityTypes.Effect_WaterStream);
        _waterColour = ParseRgba(_waterLook?.ColorHex);
        _fireColour = ParseRgba(_fireLook?.ColorHex); _smokeColour = ParseRgba(_smokeLook?.ColorHex);
        _jetColour = ParseRgba(_jetLook?.ColorHex);
        _scorchColour = Fade(ParseRgba(_scorchLook?.ColorHex), 0.8f);   // a charred patch, the ground's grain still showing through
    }

    /// <summary>A holder's point <c>(x, y, z)</c> in the world: a vehicle's spots are in ITS frame (rotated by its <c>SimTransform</c>, then offset); a building's or a
    /// cell's record entity has an identity rotation, so the same rule is an offset (§6). A holder with no transform: the point as it is.</summary>
    public static Vector3 HolderPoint(EntityRepository world, Entity holder, float x, float y, float z) => Hrot.Look.Effects.FlameLook.HolderPoint(world, holder, x, y, z);

    /// <summary>
    /// ⭐⭐ CE-4635 / CE-4637 (flame weapons §8) — the STATE as a second source of <see cref="Resolved"/> items, APPENDED to <paramref name="list"/> (not cleared — call
    /// <see cref="ResolveInto"/> first): every burning <c>FireState</c> spot (flames + a small smoke; vehicle, wagon, building, cell), every lit flame jet
    /// (<c>FlameJets.TryGet</c>), every burning man (<c>PersonLook.IsBurning</c>: one body-sized fire) and every <c>BurnedArea</c> ground mark (a dark decal). They
    /// are drawn by the same Fire / Smoke / Decal code as effect entities, in 2-D and 3-D. Stateless: the sim clock and the replicated state only, so a replay, a
    /// pause and a second node draw the same. ⭐ 0 B in the steady frame (the lists and queries are reused; looks cached per TKB).
    /// </summary>
    public void ResolveStateInto(List<Resolved> list)
    {
        var world = _world();
        if (world == null) return;
        var tkb = _tkb();
        EnsureStateLooks(tkb);
        if (!ReferenceEquals(world, _stateWorld))
        {
            _stateWorld = world;   // the thermal pass's heat-mark query (CE-1985) — the flame rule keeps its own
            _markQuery = world.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.GroundHeatMarks>()
                ? world.Query().With<Fdp.Toolkit.Terrain.GroundHeatMarks>().Build() : null;
        }
        double now = Fdp.Toolkit.Time.SimClock.TotalTimeOf(world);   // ⭐ CE-4635 — no boxed clock per frame
        bool weather = world.IsComponentTypeRegistered<Fdp.Toolkit.Weather.WeatherConditions>();
        // ⭐ CE-11004 (RR-4) — WHERE and HOW BIG every fire is comes from the SHARED rule (Hrot.Look.Effects.FlameLook); the map adds its looks and colours
        int kinds = (_fireLook != null ? 1 << (int)Hrot.Look.Effects.FlameKind.Spot | 1 << (int)Hrot.Look.Effects.FlameKind.BurningPerson | 1 << (int)Hrot.Look.Effects.FlameKind.Vent : 0)
                  | (_jetLook != null ? 1 << (int)Hrot.Look.Effects.FlameKind.Jet : 0)
                  | (_scorchLook != null ? 1 << (int)Hrot.Look.Effects.FlameKind.Scorch : 0)
                  | (_waterLook != null ? 1 << (int)Hrot.Look.Effects.FlameKind.Water : 0)
                  | (_smokeLook != null ? 1 << (int)Hrot.Look.Effects.FlameKind.Steam : 0);
        _flameSpecs.Clear();
        _flameMuzzle ??= (EntityRepository w, Entity e, int mount, out Vector3 forward) => MuzzleOf(w, e, mount, _tkb(), out forward);
        _flameBody ??= (EntityRepository w, Entity e, out Vector3 feet, out float height) =>
        {
            feet = default; height = 1.8f;
            if (_bodies == null || !_bodies.TryGetBox(w, e, _tkb(), out var centre, out var rotation, out var half)) return false;
            feet = centre + Vector3.Transform(new Vector3(0f, 0f, -half.Z), rotation);
            height = 2f * half.Z;
            return true;
        };
        _flames.Resolve(world, now, _flameSpecs, _flameMuzzle, _flameBody, kinds);
        foreach (var f in _flameSpecs)
            switch (f.Kind)
            {
                case Hrot.Look.Effects.FlameKind.Spot:
                    AddSpot(list, world, f, weather);
                    break;
                case Hrot.Look.Effects.FlameKind.BurningPerson:
                case Hrot.Look.Effects.FlameKind.Vent:   // ⭐ CE-6682 — a room fire out of its windows, doors and roof
                    AddSpot(list, world, f, weather);
                    break;
                case Hrot.Look.Effects.FlameKind.Jet:
                    list.Add(new Resolved(_jetLook!, f.At, f.To, 0f, f.Intensity, _jetColour, Seed: f.Seed, Age: f.Age) { HalfAngle = f.HalfAngle });
                    break;
                case Hrot.Look.Effects.FlameKind.Scorch:
                    list.Add(new Resolved(_scorchLook!, f.At, Vector3.Zero, 0f, 1f, _scorchColour, Seed: f.Seed) { Rect = f.Rect, Heading = f.Heading });
                    break;
                case Hrot.Look.Effects.FlameKind.Water:
                    list.Add(new Resolved(_waterLook!, f.At, f.To, 0f, f.Intensity, _waterColour, Seed: f.Seed, Age: f.Age) { Velocity = f.Velocity, FlightSeconds = f.FlightSeconds, Splash = f.Size });
                    break;
                case Hrot.Look.Effects.FlameKind.Steam:
                    list.Add(new Resolved(_smokeLook!, f.At, Vector3.Zero, 0f, 0.8f * f.Intensity, SteamColour, Seed: f.Seed, Age: f.Age) { Extent = f.Size });
                    break;
            }
    }

    private EntityRepository? _stateWorld;
    private EntityQuery? _markQuery;
    private readonly Hrot.Look.Effects.FlameLook _flames = new();
    [Fdp.Core.FrameScratch("flame specs: cleared before each frame's rule output")]
    private readonly List<Hrot.Look.Effects.FlameSpec> _flameSpecs = new();
    private Hrot.Look.Effects.FlameLook.MuzzleOf? _flameMuzzle;
    private Hrot.Look.Effects.FlameLook.BodyOf? _flameBody;

    /// <summary>One burning spot (or a burning man) as its Fire item and, when the rule says so, its small Smoke above it (<see cref="Hrot.Look.Effects.FlameLook.SpotSmoke"/>).</summary>
    private void AddSpot(List<Resolved> list, EntityRepository world, in Hrot.Look.Effects.FlameSpec f, bool weather)
    {
        list.Add(new Resolved(_fireLook!, f.At, Vector3.Zero, f.Phase, f.Intensity, _fireColour, Seed: f.Seed, Age: f.Age) { Extent = f.Size });
        if (!f.Smoke || _smokeLook == null) return;
        Hrot.Look.Effects.FlameLook.SpotSmoke(in f, out float smokeSize, out float opacity, out int seed);
        list.Add(new Resolved(_smokeLook, f.At, Vector3.Zero, f.Phase, opacity, _smokeColour, Seed: seed, Age: f.Age)
                 {
                     Extent = smokeSize,
                     Wind = weather ? Fdp.Toolkit.Weather.WeatherField.WindAt(world, f.At + new Vector3(0f, 0f, smokeSize * 3f)) : null,
                 });
    }

    /// <summary>⭐ CE-4635 (U-4) — the four corners of a scorch rectangle (<paramref name="length"/> along <paramref name="heading"/>, <paramref name="width"/> across), world XY.</summary>
    public static (Vector2 A, Vector2 B, Vector2 C, Vector2 D) RectCorners(Vector3 centre, Vector2 rect, float heading)
    {
        var f = new Vector2(MathF.Cos(heading), MathF.Sin(heading)) * (rect.X / 2f);
        var l = new Vector2(-MathF.Sin(heading), MathF.Cos(heading)) * (rect.Y / 2f);
        var c = new Vector2(centre.X, centre.Y);
        return (c + f + l, c - f + l, c - f - l, c + f - l);
    }

    private static void DrawRect2D(in Resolved r, Color c)
    {
        var (a, b, d, e) = RectCorners(r.At, r.Rect, r.Heading);
        // both windings: the 2-D camera may flip Y, and a triangle facing away is culled
        Raylib.DrawTriangle(a, b, d, c); Raylib.DrawTriangle(a, d, b, c);
        Raylib.DrawTriangle(a, d, e, c); Raylib.DrawTriangle(a, e, d, c);
    }

    /// <summary>⭐ CE-4635 (U-4) — a dark rectangle laid on the ground: a grid of at most 8 × 8 cells whose corners follow <see cref="GroundHeight"/> (a hair above it), like
    /// <see cref="DrawDrapedDisc"/>.</summary>
    private void DrawDrapedRect(Vector3 centre, Vector2 rect, float heading, Color colour)
    {
        int nx = Math.Clamp((int)MathF.Ceiling(rect.X / 4f), 1, 8), ny = Math.Clamp((int)MathF.Ceiling(rect.Y / 4f), 1, 8);
        var f = new Vector2(MathF.Cos(heading), MathF.Sin(heading));
        var l = new Vector2(-MathF.Sin(heading), MathF.Cos(heading));
        for (int ix = 0; ix < nx; ix++)
            for (int iy = 0; iy < ny; iy++)
            {
                var p00 = RectPoint(centre, f, l, rect, ix, iy, nx, ny);
                var p10 = RectPoint(centre, f, l, rect, ix + 1, iy, nx, ny);
                var p11 = RectPoint(centre, f, l, rect, ix + 1, iy + 1, nx, ny);
                var p01 = RectPoint(centre, f, l, rect, ix, iy + 1, nx, ny);
                Raylib.DrawTriangle3D(p00, p10, p11, colour); Raylib.DrawTriangle3D(p00, p11, p10, colour);
                Raylib.DrawTriangle3D(p00, p11, p01, colour); Raylib.DrawTriangle3D(p00, p01, p11, colour);
            }
    }

    private Vector3 RectPoint(Vector3 centre, Vector2 f, Vector2 l, Vector2 rect, int ix, int iy, int nx, int ny)
    {
        float u = (ix / (float)nx - 0.5f) * rect.X, v = (iy / (float)ny - 0.5f) * rect.Y;
        float x = centre.X + f.X * u + l.X * v, y = centre.Y + f.Y * u + l.Y * v;
        return HrotToRaylib.Position(new Vector3(x, y, (GroundHeight?.Invoke(x, y) ?? centre.Z) + 0.06f));
    }

    // ⭐ CE-4635 (U-4) — a scorch mark lies UNDER the impact decals on it (they are drawn after it)
    private static readonly Comparison<Resolved> ByOrder = (x, y) =>
    {
        int c = Order(x.Look.Kind).CompareTo(Order(y.Look.Kind));
        return c != 0 ? c : (y.Rect.X > 0f).CompareTo(x.Rect.X > 0f);
    };
    private static readonly Comparison<Resolved> FireLast = (x, y) => TopRank(x.Look.Kind).CompareTo(TopRank(y.Look.Kind));
    private static int TopRank(EffectKind k) => k == EffectKind.WaterStream ? 2 : IsFlame(k) ? 1 : 0;   // ⭐ §9.7 — from above: the water over the flames it lands on
    private static bool IsFlame(EffectKind k) => k == EffectKind.Fire || k == EffectKind.FlameJet;

    // ⭐ CE-4432 — the draw passes' buffers (grown, never shrunk)
    private readonly List<Resolved> _effects = new();
    private readonly List<CloudLook> _clouds = new();
    private readonly List<Puff> _puffs = new();

    private static int Order(EffectKind k) => k switch
    {
        EffectKind.Decal => 0, EffectKind.Explosion => 1, EffectKind.Fire => 2, EffectKind.FlameJet => 2, EffectKind.Smoke => 3, _ => 4,   // water (4) over the fire it lands on
    };

    /// <summary>
    /// ⭐ CE-1165 (civilian U-4, docs/DESIGN_Civilians_And_Crowd_Control.md §8.8 U4-e) — one gas or smoke cloud, resolved for drawing: the
    /// cylinder (<see cref="Radius"/> × <see cref="Height"/> standing on <see cref="Centre"/>), what it is, how dense it looks now
    /// (<c>1 − TransmittanceAt(now)</c>: dense for two thirds of its life, then thinning to nothing), its seed and age (for the puffs).
    /// </summary>
    public readonly record struct CloudLook(Vector3 Centre, float Radius, float Height, Fdp.Toolkit.Combat.CloudKind Kind, float Density,
                                            int Seed, float Age);

    /// <summary>⭐ CE-1165 (U4-a′) — every live cloud resolved for drawing; read every frame (its owner drifts it on the wind, CE-3219), and
    /// faded on <c>Fraction(now)</c> — a cloud has no <c>Lifespan</c>. Railable without a GL context.</summary>
    public List<CloudLook> ResolveClouds()
    {
        var list = new List<CloudLook>();
        ResolveCloudsInto(list);
        return list;
    }

    /// <summary>⭐ CE-4432 — <see cref="ResolveClouds"/> into the caller's list (cleared first).</summary>
    public void ResolveCloudsInto(List<CloudLook> list)
    {
        list.Clear();
        var world = _world();
        if (world == null || !world.IsComponentTypeRegistered<Fdp.Toolkit.Combat.AreaEffectCloud>()) return;
        if (!ReferenceEquals(world, _cloudWorld))
        {
            _cloudWorld = world;
            _cloudQuery = world.Query().With<Fdp.Toolkit.Combat.AreaEffectCloud>().With<SimTransform>().Build();
        }
        double now = Fdp.Toolkit.Time.SimClock.TotalTimeOf(world);   // ⭐ CE-4635 — no boxed clock per frame
        foreach (var e in _cloudQuery!)
        {
            var c = world.GetComponentRO<Fdp.Toolkit.Combat.AreaEffectCloud>(e);
            if (c.Radius <= 0f || c.IsOver(now)) continue;
            float density = Math.Clamp(1f - c.TransmittanceAt(now), 0f, 1f);
            if (density <= 0.01f) continue;
            list.Add(new CloudLook(world.GetComponentRO<SimTransform>(e).Position, c.Radius, MathF.Max(c.Height, 0.5f), c.Kind, density,
                                   e.Index * 7919 + e.Generation, (float)Math.Max(0.0, now - c.BornAtSimSeconds)));
        }
    }

    /// <summary>⭐ CE-1165 (U4-e) — a cloud's colour: tear gas off-white with a yellow cast, smoke grey.</summary>
    public static Color CloudColour(Fdp.Toolkit.Combat.CloudKind kind)
        => kind == Fdp.Toolkit.Combat.CloudKind.TearGas ? new Color(236, 232, 196, 255) : new Color(168, 168, 166, 255);

    /// <summary>⭐ CE-1165 — the most puffs one cloud draws in 3-D (a big cloud, not a field of spheres).</summary>
    public const int MaxCloudPuffs = 36;

    /// <summary>
    /// ⭐ CE-1165 (U4-e) — the 3-D puffs of a cloud, the chaff cloud's precedent: hashed per entity (stateless, the same on every node),
    /// spread evenly over its disc and between a fifth and four fifths of its height, each bobbing slowly; their number grows with the
    /// cloud's size; each faint, so their overlap is the density. Every puff lies INSIDE the cylinder.
    /// </summary>
    public static List<Puff> CloudPuffs(in CloudLook c)
    {
        var list = new List<Puff>();
        CloudPuffsInto(c, list);
        return list;
    }

    /// <summary>⭐ CE-4432 — <see cref="CloudPuffs"/> into the caller's list (cleared first).</summary>
    public static void CloudPuffsInto(in CloudLook c, List<Puff> list)
    {
        list.Clear();
        int n = Math.Clamp((int)MathF.Round(c.Radius * c.Radius * 0.4f), 8, MaxCloudPuffs);
        var colour = CloudColour(c.Kind);
        float puff = MathF.Min(MathF.Max(c.Radius * 0.42f, 0.8f), c.Height * 0.5f);
        for (int i = 0; i < n; i++)
        {
            float r = MathF.Sqrt(Hash(c.Seed, i)) * MathF.Max(c.Radius - puff, 0f);
            float a = Hash(c.Seed, i + 131) * MathF.Tau;
            float bob = MathF.Sin(c.Age * 0.35f + i * 1.7f) * 0.08f;
            float z = puff + (Hash(c.Seed, i + 263) + bob) * MathF.Max(c.Height - 2f * puff, 0f);
            float size = puff * (0.8f + 0.2f * Hash(c.Seed, i + 397));   // never more than the inset ⇒ inside the cylinder
            var at = c.Centre + new Vector3(MathF.Cos(a) * r, MathF.Sin(a) * r, Math.Clamp(z, puff, MathF.Max(c.Height - puff, puff)));
            list.Add(new Puff(at, size, Fade(colour, 0.32f * c.Density)));
        }
    }

    /// <summary>The tank-sized footprint the Fire / Smoke sizes are written for (m, the longer side).</summary>
    public const float ReferenceWreckLength = 7f;

    /// <summary>⭐ W3 (VE-P) — the top centre of an entity's drawn body, and how much bigger or smaller than a tank it is (0.4–2).</summary>
    public Vector3 BodyTopOf(EntityRepository world, Entity body, ITkbDatabase? tkb, out float scale)
    {
        scale = 1f;
        if (_bodies != null && _bodies.TryGetBox(world, body, tkb, out var centre, out var rotation, out var half))
        {
            scale = Math.Clamp(2f * MathF.Max(half.X, half.Y) / ReferenceWreckLength, 0.4f, 2f);
            return centre + Vector3.Transform(new Vector3(0f, 0f, half.Z), rotation);
        }
        return world.HasComponent<SimTransform>(body) ? world.GetComponentRO<SimTransform>(body).Position + new Vector3(0, 0, 2f) : Vector3.Zero;
    }

    /// <summary>One particle of a fire or a smoke column: where, how big, what colour (alpha included).</summary>
    public readonly record struct Puff(Vector3 At, float Radius, Color Colour);

    /// <summary>The puffs fire burns with, and that smoke is drawn from.</summary>
    public const int FirePuffs = 16, SmokePuffs = 14;

    /// <summary>
    /// ⭐ W3 (VE-P) — the particles of a <see cref="EffectKind.Fire"/> or <see cref="EffectKind.Smoke"/>, derived from nothing but the
    /// effect's seed and age (no particle entities, no per-frame state): puff i runs a loop of its own period, phase-shifted by a hash
    /// of (seed, i), rising from the anchor; so a replay jump, a pause or a second host draws exactly the same puffs.
    /// <list type="bullet">
    ///   <item>Fire: short tongues (0.9 s) spread over the hull, rising 1.3 sizes and shrinking, yellow → orange → soot; they die down over
    ///   the last 30 % of its life.</item>
    ///   <item>Smoke: slow puffs (6 s) rising six sizes, growing, drifting downwind, thinning out; the effect's fade dims the column.</item>
    /// </list>
    /// </summary>
    public static List<Puff> Puffs(in Resolved r)
    {
        var list = new List<Puff>();
        PuffsInto(r, list);
        return list;
    }

    /// <summary>⭐ CE-4432 — <see cref="Puffs"/> into the caller's list (cleared first).</summary>
    public static void PuffsInto(in Resolved r, List<Puff> list)
    {
        list.Clear();
        float size = SizeOf(r);
        if (r.Look.Kind == EffectKind.Fire)
        {
            // ⭐ tuned on the Xvfb frame rail (2026-10-11): ALPHA-blended orange → red → soot tongues spread over the hull — additive
            //   yellow puffs saturated to a white ball and read as a lamp, not a fire.
            float strength = r.Phase < 0.7f ? 1f : Math.Clamp(1f - (r.Phase - 0.7f) / 0.3f, 0f, 1f);
            for (int i = 0; i < FirePuffs; i++)
            {
                float t = Frac(r.Age / 0.9f + Hash(r.Seed, i));
                float jx = (Hash(r.Seed, i + 101) - 0.5f) * size * 0.9f, jy = (Hash(r.Seed, i + 211) - 0.5f) * size * 0.6f;
                var at = r.At + new Vector3(jx * (1f - 0.6f * t), jy * (1f - 0.6f * t), t * size * 1.3f * strength);
                float radius = size * 0.20f * (1f - 0.5f * t) * (0.4f + 0.6f * strength);
                var colour = t < 0.5f ? Lerp(new Color(255, 200, 70, 255), new Color(240, 90, 20, 255), t * 2f)
                                      : Lerp(new Color(240, 90, 20, 255), new Color(80, 36, 24, 255), (t - 0.5f) * 2f);
                list.Add(new Puff(at, radius, Fade(colour, 0.9f * MathF.Pow(1f - t, 0.6f) * strength * r.Opacity)));
            }
        }
        else if (r.Look.Kind == EffectKind.WaterStream)
        {
            // ⭐ CE-3901 look (flame §9.7 V-3) — droplets flowing along the SIM's arc (StreamArc.Point) from the nozzle to where it comes down, a loop of the flight
            //   time each, spreading as they go; then the spray at the splash. Stateless like the fire (seed + age only).
            float flight = r.FlightSeconds;
            if (flight <= 0f) return;
            for (int i = 0; i < WaterPuffs; i++)
            {
                float t = Frac(r.Age / flight + Hash(r.Seed, i));
                var at = Fdp.Toolkit.Combat.StreamArc.Point(r.At, r.Velocity, t * flight);
                float spread = 0.03f + 0.35f * t;
                at += new Vector3(Hash(r.Seed, i + 101) - 0.5f, Hash(r.Seed, i + 211) - 0.5f, Hash(r.Seed, i + 307) - 0.5f) * spread;
                list.Add(new Puff(at, size * 0.25f + 0.09f * t, Fade(r.Colour, r.Opacity)));
            }
            for (int i = 0; i < SplashPuffs; i++)
            {
                float t = Frac(r.Age / 0.45f + Hash(r.Seed, i + 401));
                float a = Hash(r.Seed, i + 503) * MathF.Tau, rr = MathF.Sqrt(Hash(r.Seed, i + 601)) * r.Splash;
                float height = 4f * t * (1f - t) * r.Splash * 0.5f * Hash(r.Seed, i + 701);
                list.Add(new Puff(r.Toward + new Vector3(MathF.Cos(a) * rr * (0.4f + 0.6f * t), MathF.Sin(a) * rr * (0.4f + 0.6f * t), 0.05f + height),
                                  0.07f + 0.05f * (1f - t), Fade(r.Colour, r.Opacity * (1f - 0.5f * t))));
            }
        }
        else if (r.Look.Kind == EffectKind.FlameJet)
        {
            // ⭐ CE-4635 (flame weapons §8 U-1) — a STREAM of tongues from the muzzle (At) to the end of the reach (Toward), widening to the cone's half-angle: each puff
            //   runs its own loop along the jet (0.35 s end to end), offset round the axis by a hash of (seed, i); the stream's head races out over the first 0.2 s of
            //   the burst. Yellow at the muzzle → orange → soot at the far end. Stateless like the fire (seed + age only).
            var path = r.Toward - r.At;
            float length = path.Length();
            if (length < 0.1f) return;
            var dir = path / length;
            var u = Vector3.Normalize(Vector3.Cross(dir, MathF.Abs(dir.Z) < 0.95f ? Vector3.UnitZ : Vector3.UnitX));
            var v = Vector3.Cross(dir, u);
            float reach = length * Math.Clamp(r.Age / JetRampSeconds, 0.1f, 1f);
            float tan = MathF.Tan(Math.Clamp(r.HalfAngle, 0.02f, 1.2f));
            for (int i = 0; i < JetPuffs; i++)
            {
                float t = Frac(r.Age / 0.35f + Hash(r.Seed, i));
                float dist = t * reach;
                float a = Hash(r.Seed, i + 101) * MathF.Tau, rr = MathF.Sqrt(Hash(r.Seed, i + 211));
                var at = r.At + dir * dist + (u * MathF.Cos(a) + v * MathF.Sin(a)) * (dist * tan * rr);
                float radius = (size * 0.3f + dist * tan * 0.45f) * (1f - 0.3f * t);
                var colour = t < 0.35f ? Lerp(new Color(255, 214, 90, 255), new Color(240, 100, 24, 255), t / 0.35f)
                                       : Lerp(new Color(240, 100, 24, 255), new Color(84, 40, 26, 255), (t - 0.35f) / 0.65f);
                list.Add(new Puff(at, radius, Fade(colour, 0.9f * MathF.Pow(1f - t, 0.5f) * r.Opacity)));
            }
        }
        else if (r.Look.Kind == EffectKind.Flare && r.Flight is { } f)
        {
            // ⭐ CE-1115 (§9 DV-4) — the smoke the flare leaves: grey puffs at where it WAS along its own path, older ones bigger and fainter
            for (int i = 1; i <= FlareTrailPuffs; i++)
            {
                float back = r.Age - i * FlareTrailStep;
                if (back < 0f) break;
                var at = Fdp.Toolkit.Combat.DecoyFlight.At(f.Origin, f.Velocity, f.SinkMps, back);
                float k = i / (float)FlareTrailPuffs;
                list.Add(new Puff(at, size * (0.15f + 0.45f * k), Fade(new Color(150, 146, 138, 255), 0.75f * (1f - k) * r.Opacity)));
            }
        }
        else if (r.Look.Kind == EffectKind.Chaff)
        {
            // ⭐ CE-1115 (§9 DV-4) — the cloud blooms over its first 1.5 s and thins as it sinks
            float bloom = Math.Clamp(r.Age / 1.5f, 0.15f, 1f);
            for (int i = 0; i < ChaffPuffs; i++)
            {
                var off = new Vector3(Hash(r.Seed, i) - 0.5f, Hash(r.Seed, i + 51) - 0.5f, (Hash(r.Seed, i + 97) - 0.5f) * 0.6f) * size * bloom;
                list.Add(new Puff(r.At + off, size * 0.22f * bloom, Fade(r.Colour, 0.75f * r.Opacity)));
            }
        }
        else if (r.Look.Kind == EffectKind.Smoke)
        {
            // ⭐ CE-1146 PR-2 (Map 3-D §6aa.next SW) — downwind by the world's wind: a 4 m/s breeze is the old drift, calm rises straight,
            //   a gale leans it at most three times as far; no weather modelled ⇒ the old fixed light breeze
            var downwind = r.Wind is { } w ? SmokeDrift(w) : new Vector3(0.8f, 0.6f, 0f);
            for (int i = 0; i < SmokePuffs; i++)
            {
                float t = Frac(r.Age / 6f + Hash(r.Seed, i));
                float jx = (Hash(r.Seed, i + 307) - 0.5f) * size * 0.5f, jy = (Hash(r.Seed, i + 401) - 0.5f) * size * 0.5f;
                var at = r.At + new Vector3(jx, jy, size * 0.3f + t * size * 6f) + downwind * (t * t * size * 3f);
                float radius = size * (0.35f + 1.2f * t);
                list.Add(new Puff(at, radius, Fade(r.Colour, (1f - t) * r.Opacity)));
            }
        }
    }

    /// <summary>⭐ §9.7 — the droplets along a water stream and in its spray; the core tube's pieces (the sim's own arc sampling).</summary>
    public const int WaterPuffs = 56, SplashPuffs = 24;
    public const int WaterCorePieces = Fdp.Toolkit.Combat.StreamArc.Segments;

    /// <summary>⭐ §9.7 V-3 — piece <paramref name="i"/> (0…<see cref="WaterCorePieces"/> − 1) of a water stream's core, on the sim's arc.</summary>
    public static void WaterPiece(in Resolved r, int i, out Vector3 from, out Vector3 to)
    {
        from = Fdp.Toolkit.Combat.StreamArc.Point(r.At, r.Velocity, r.FlightSeconds * i / WaterCorePieces);
        to = Fdp.Toolkit.Combat.StreamArc.Point(r.At, r.Velocity, r.FlightSeconds * (i + 1) / WaterCorePieces);
    }

    /// <summary>⭐ CE-4635 — the puffs of a flame jet, and how long the head of the stream takes to reach the end of the reach (s).</summary>
    public const int JetPuffs = 64;
    public const float JetRampSeconds = 0.2f;

    private static float Frac(float x) => x - MathF.Floor(x);

    /// <summary>⭐ CE-1146 PR-2 — the smoke column's drift per unit (the puffs' t² · size · 3 multiplies it): the wind / 4 m/s, at most 3.</summary>
    public static Vector3 SmokeDrift(Vector2 wind)
    {
        var d = wind / 4f;
        float len = d.Length();
        if (!float.IsFinite(len)) return Vector3.Zero;
        if (len > 3f) d *= 3f / len;
        return new Vector3(d, 0f);
    }

    /// <summary>⭐ CE-1115 — a flare's smoke trail: this many puffs, one every <see cref="FlareTrailStep"/> s back along its path.</summary>
    public const int FlareTrailPuffs = 8;
    public const float FlareTrailStep = 0.12f;
    /// <summary>⭐ CE-1115 — the puffs of a chaff cloud.</summary>
    public const int ChaffPuffs = 10;

    /// <summary>A stable hash of (seed, i) in [0, 1).</summary>
    private static float Hash(int seed, int i)
    {
        unchecked
        {
            uint h = (uint)seed * 0x9E3779B1u ^ (uint)i * 0x85EBCA77u;
            h ^= h >> 15; h *= 0x2C1B3C6Du; h ^= h >> 12; h *= 0x297A2D39u; h ^= h >> 15;
            return (h & 0xFFFFFF) / (float)0x1000000;
        }
    }

    private static Color Lerp(Color a, Color b, float t)
        => new((byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t), (byte)(a.A + (b.A - a.A) * t));


    /// <summary>Where a flash and a tracer start: ⭐ E4 — <see cref="Fdp.Toolkit.Combat.Muzzle.TryOf"/> (the same point the round
    /// left from and the drawn barrel tip); a type with no muzzle data: the front of the shooter's drawn box, in its upper half.</summary>
    public Vector3 MuzzleOf(EntityRepository world, Entity shooter, ITkbDatabase? tkb) => MuzzleOf(world, shooter, 0, tkb);

    /// <inheritdoc cref="MuzzleOf(EntityRepository, Entity, ITkbDatabase?)"/>
    public Vector3 MuzzleOf(EntityRepository world, Entity shooter, int weaponIndex, ITkbDatabase? tkb)
        => MuzzleOf(world, shooter, weaponIndex, tkb, out _);

    /// <summary>
    /// ⭐ CE-1070 (docs/DESIGN_Visual_Effects.md §6c) — the muzzle and the way the weapon points there, in this order: ① the TKB muzzle
    /// (<see cref="Fdp.Toolkit.Combat.Muzzle.TryOf(EntityRepository, Entity, int, out Vector3, out Vector3)"/> — a tank's barrel, posed);
    /// ② the end of the rifle the 3-D figure was DRAWN holding (<see cref="EntityBodyLayer3D.TryGetWeaponTip"/> — posture, stance, lean
    /// and aim included); ③ the front of the drawn box, in its upper half; ④ 1.5 m above the shooter.
    /// ⛔ ① then ③ was the old order: a rifleman has no TKB muzzle, so his flash sat 0.55 m in front of his PICK box at 1.35 m — above
    /// a crouched man's head, nowhere near the rifle he is drawn holding.
    /// </summary>
    public Vector3 MuzzleOf(EntityRepository world, Entity shooter, int weaponIndex, ITkbDatabase? tkb, out Vector3 forward)
    {
        if (Fdp.Toolkit.Combat.Muzzle.TryOf(world, shooter, weaponIndex, out var barrel, out forward)) return barrel;
        if (_bodies != null && _bodies.TryGetWeaponTip(shooter, out var tip, out forward)) return tip;
        if (_bodies != null && _bodies.TryGetBox(world, shooter, tkb, out var centre, out var rotation, out var half))
        {
            forward = Vector3.Transform(Vector3.UnitX, rotation);
            return centre + Vector3.Transform(new Vector3(half.X + 0.15f, 0f, half.Z * 0.5f), rotation);
        }
        forward = Vector3.Zero;
        return world.HasComponent<SimTransform>(shooter) ? world.GetComponentRO<SimTransform>(shooter).Position + new Vector3(0, 0, 1.5f) : Vector3.Zero;
    }

    /// <summary>⭐ CE-1070 — how far forward of the muzzle a flash's centre sits, as a fraction of its radius: the fireball blooms OUT of
    /// the barrel (its back just behind the muzzle), instead of being centred on the tip — a 4 m tank flash centred there swallowed the
    /// barrel and the turret front and stood 2 m above the gun.</summary>
    public const float FlashForwardOfMuzzle = 0.8f;

    /// <summary>⭐ CE-1070 — where a flash's fireball is centred this frame: its radius × <see cref="FlashForwardOfMuzzle"/> along the
    /// weapon, from the muzzle (at the muzzle when the direction is unknown).</summary>
    public static Vector3 FlashCentre(in Resolved r, float radius)
        => r.Forward == Vector3.Zero ? r.At : r.At + Vector3.Normalize(r.Forward) * (radius * FlashForwardOfMuzzle);

    /// <summary>⭐ CE-1231 (docs/DESIGN_Visual_Effects.md §11 CH-1) — a burst this big and up (the huge one: an IED, a vest, a car bomb, a
    /// heavy shell, a bomb) is an orange CORE inside a grey-brown CLOUD of dust and smoke that outlasts it.</summary>
    public const float DustFromSizeM = 15f;

    /// <summary>The core's share of the burst's size when it raises dust (the cloud is the full size).</summary>
    public const float CoreShare = 0.6f;

    public static readonly Color DustColour = new(122, 106, 88, 255);

    /// <summary>⭐ CE-1231 — does this explosion look raise a dust cloud?</summary>
    public static bool RaisesDust(EffectVisualDto look) => look.Kind == EffectKind.Explosion && look.Size >= DustFromSizeM;

    /// <summary>⭐ CE-1231 — the dust cloud of a burst of <paramref name="size"/> at <paramref name="phase"/> (0..1): it is up at once and
    /// keeps spreading, thick for the first half, fading after. Railable without a GL context.</summary>
    public static (float Radius, float Alpha) Dust(float size, float phase)
        => (size / 2f * (0.55f + 0.45f * phase), 0.75f * (phase < 0.5f ? 1f : 1f - (phase - 0.5f) * 2f));

    // ---- 2-D --------------------------------------------------------------------------------------------

    public void Draw(RenderContext ctx)
    {
        float zoom = ctx.Zoom > 0f ? ctx.Zoom : 1f;
        float px = 1f / zoom;   // one screen pixel in metres
        // ⭐ CE-1165 (U4-e) — clouds first, under every other effect: a filled disc of their radius and a thin rim, as dense as they look
        var clouds = _clouds; ResolveCloudsInto(clouds);   // ⭐ CE-4432 — reused
        foreach (var cl in clouds)
        {
            var colour = CloudColour(cl.Kind);
            var p = new Vector2(cl.Centre.X, cl.Centre.Y);
            Raylib.DrawCircleV(p, cl.Radius, Fade(colour, 0.55f * cl.Density));
            Raylib.DrawRing(p, MathF.Max(0f, cl.Radius - 1.5f * px), cl.Radius, 0f, 360f, 48, Fade(colour, 0.85f * cl.Density));
        }
        CloudsDrawn = clouds.Count;
        var effects = _effects; ResolveInto(effects); ResolveStateInto(effects); SortForDraw(effects);
        // ⭐ W3 — seen from above the smoke would hide the flames, so in 2-D the flames are drawn LAST (on top).
        effects.Sort(FireLast);
        foreach (var r in effects)
        {
            var c = Fade(r.Colour, r.Opacity);
            var p = new Vector2(r.At.X, r.At.Y);
            float size = SizeOf(r);
            switch (r.Look.Kind)
            {
                case EffectKind.Decal:
                    if (r.Rect.X > 0f) DrawRect2D(r, c);   // ⭐ CE-4635 (U-4) — scorched ground: a dark rectangle
                    else Raylib.DrawCircleV(p, MathF.Max(size / 2f, 1.5f * px), c);
                    break;
                case EffectKind.Explosion:
                {
                    if (RaisesDust(r.Look))   // ⭐ CE-1231 — the dust cloud first, under the core
                    {
                        var (dustRadius, dustAlpha) = Dust(size, r.Phase);
                        Raylib.DrawCircleV(p, dustRadius, Fade(DustColour, dustAlpha * r.Opacity));
                        size *= CoreShare;
                    }
                    float radius = MathF.Max(size / 2f * (0.3f + 0.7f * r.Phase), 2f * px);
                    Raylib.DrawCircleV(p, radius, Fade(c, 1f - 0.6f * r.Phase));
                    Raylib.DrawRing(p, MathF.Max(0f, radius - px), radius, 0f, 360f, 32, Fade(c, 1f - r.Phase));
                    break;
                }
                case EffectKind.MuzzleFlash:
                {
                    float radius = MathF.Max(size / 2f * (1f - 0.5f * r.Phase), 3f * px);
                    var bright = Fade(c, 1f - r.Phase);
                    for (int i = 0; i < 4; i++)
                    {
                        float a = i * MathF.PI / 4f;
                        var d = new Vector2(MathF.Cos(a), MathF.Sin(a)) * radius;
                        Raylib.DrawLineEx(p - d, p + d, MathF.Max(1.5f * px, radius * 0.25f), bright);
                    }
                    Raylib.DrawCircleV(p, radius * 0.45f, bright);
                    break;
                }
                case EffectKind.Tracer:
                    if (TracerSpan(r, out var t0, out var t1))
                        Raylib.DrawLineEx(new Vector2(t0.X, t0.Y), new Vector2(t1.X, t1.Y), MathF.Max(r.Look.Size, 1.5f * px), c);
                    break;
                case EffectKind.Flare:
                    // ⭐ CE-1115 — a bright dot (a few pixels at least) with its trail
                    PuffsInto(r, _puffs); foreach (var puff in _puffs)
                        Raylib.DrawCircleV(new Vector2(puff.At.X, puff.At.Y), MathF.Max(puff.Radius, 1.5f * px), Fade(puff.Colour, 0.6f));
                    Raylib.DrawCircleV(p, MathF.Max(size / 2f, 3f * px), c);
                    break;
                case EffectKind.Chaff:
                    Raylib.DrawCircleV(p, MathF.Max(size / 2f * Math.Clamp(r.Age / 1.5f, 0.15f, 1f), 3f * px), Fade(c, 0.45f));
                    break;
                case EffectKind.WaterStream:   // ⭐ §9.7 — from above: the splash disc and rim, the arc's core, the droplets
                {
                    var down = new Vector2(r.Toward.X, r.Toward.Y);
                    float radius = MathF.Max(r.Splash, 3f * px);
                    Raylib.DrawCircleV(down, radius, Fade(c, 0.45f));
                    Raylib.DrawRing(down, MathF.Max(0f, radius - 1.5f * px), radius, 0f, 360f, 32, c);
                    for (int i = 0; i < WaterCorePieces; i++)
                    {
                        WaterPiece(r, i, out var from, out var to);
                        Raylib.DrawLineEx(new Vector2(from.X, from.Y), new Vector2(to.X, to.Y), MathF.Max(size, 3f * px), Fade(c, 0.6f));
                    }
                    PuffsInto(r, _puffs); foreach (var puff in _puffs)
                        Raylib.DrawCircleV(new Vector2(puff.At.X, puff.At.Y), MathF.Max(puff.Radius, 1.5f * px), puff.Colour);
                    break;
                }
                case EffectKind.Fire:
                case EffectKind.FlameJet:   // ⭐ CE-4635 — a jet: the same tongues, laid along its cone
                case EffectKind.Smoke:
                    // ⭐ W3 (VE-P) — seen from above: the smoke column drifts downwind as a trail of thinning puffs, the flames
                    //   flicker over the wreck; at least a few pixels each, so a far wreck still shows it is burning.
                    PuffsInto(r, _puffs); foreach (var puff in _puffs)
                        Raylib.DrawCircleV(new Vector2(puff.At.X, puff.At.Y),
                                           MathF.Max(puff.Radius, (r.Look.Kind == EffectKind.Smoke ? 2f : 3f) * px),
                                           r.Look.Kind == EffectKind.Smoke ? Fade(puff.Colour, 0.6f) : puff.Colour);
                    break;
            }
        }
        Drawn = effects.Count;
    }

    // ---- 3-D --------------------------------------------------------------------------------------------

    /// <summary>⭐ CE-1984 (DESIGN_Sensor_View D-4) — a fire's puff under a sensor view: the hot part (yellow → orange) is self-luminous
    /// (<see cref="SceneSensors.Emissive"/>), the soot that ends the ramp is not.</summary>
    private static Color Glow(in RenderContext ctx, Color c) => c.R >= 200 ? ctx.Emissive(c) : ctx.Heat(c, ctx.AirC + Fdp.Toolkit.Perception.Signatures.ThermalScene.SootRiseK);   // ⭐ CE-1985 — the soot is hot gas

    public void Draw3D(RenderContext ctx)
    {
        // ⭐ CE-1165 (U4-e) — each cloud as faint puffs filling its cylinder
        var clouds = _clouds; ResolveCloudsInto(clouds);   // ⭐ CE-4432 — reused
        foreach (var cl in clouds)
        {
            CloudPuffsInto(cl, _puffs);
            foreach (var puff in _puffs)
                Raylib.DrawSphereEx(HrotToRaylib.Position(puff.At), MathF.Max(0.1f, puff.Radius), 6, 10, ctx.Heat(puff.Colour, ctx.AirC + Fdp.Toolkit.Perception.Signatures.ThermalScene.CloudRiseK));   // ⭐ CE-1985
        }
        CloudsDrawn = clouds.Count;
        var effects = _effects; ResolveInto(effects); ResolveStateInto(effects); SortForDraw(effects);
        foreach (var r in effects)
        {
            var c = Fade(r.Colour, r.Opacity);
            float size = SizeOf(r);
            var cool = ctx.Heat(c, ctx.AirC + Fdp.Toolkit.Perception.Signatures.ThermalScene.DecalRiseK);   // ⭐ CE-1985 — a mark, a smoke: about the air's °C in the heat picture
            switch (r.Look.Kind)
            {
                case EffectKind.Decal:
                    // ⭐ CE-1129 (VE §10 IM-6) — on the ground: draped; on a wall or a roof: a disc in the face's plane, a hair off it
                    if (r.Rect.X > 0f) { if (ctx.Sensor != SceneSensor.Thermal) DrawDrapedRect(r.At, r.Rect, r.Heading, cool); }   // ⭐ CE-4635 (U-4) — scorched ground, draped; in thermal its warmth is DrawHeatMarks3D's
                    else if (IsOnGround(r)) DrawDrapedDisc(r.At, size / 2f, cool);
                    else DrawSurfaceDisc(r.At, r.Normal, size / 2f, cool);
                    break;
                case EffectKind.Explosion:
                    if (RaisesDust(r.Look))   // ⭐ CE-1231 — the grey-brown cloud round the orange core, rising with it
                    {
                        var (dustRadius, dustAlpha) = Dust(size, r.Phase);
                        Raylib.DrawSphereEx(HrotToRaylib.Position(r.At + new Vector3(0, 0, dustRadius * 0.6f)), dustRadius, 8, 12,
                                            ctx.Heat(Fade(DustColour, dustAlpha * r.Opacity), ctx.AirC + Fdp.Toolkit.Perception.Signatures.ThermalScene.DustRiseK));
                        size *= CoreShare;
                    }
                    Raylib.BeginBlendMode(BlendMode.Additive);
                    Raylib.DrawSphereEx(HrotToRaylib.Position(r.At + new Vector3(0, 0, size * 0.25f * r.Phase)),
                                        MathF.Max(0.05f, size / 2f * (0.3f + 0.7f * r.Phase)), 8, 12, ctx.Emissive(Fade(c, 1f - 0.7f * r.Phase)));   // ⭐ CE-1984
                    Raylib.EndBlendMode();
                    break;
                case EffectKind.MuzzleFlash:
                {
                    float radius = MathF.Max(0.05f, size / 2f * (1f - 0.5f * r.Phase));
                    Raylib.BeginBlendMode(BlendMode.Additive);
                    Raylib.DrawSphereEx(HrotToRaylib.Position(FlashCentre(r, radius)), radius, 6, 10, ctx.Emissive(Fade(c, 1f - r.Phase)));   // ⭐ CE-1070 · CE-1984
                    Raylib.EndBlendMode();
                    break;
                }
                case EffectKind.Tracer:
                    if (TracerSpan(r, out var t0, out var t1))
                        Raylib.DrawCylinderEx(HrotToRaylib.Position(t0), HrotToRaylib.Position(t1), size / 2f, size / 2f, 4, ctx.Emissive(c));   // ⭐ CE-1984
                    break;
                case EffectKind.WaterStream:   // ⭐ §9.7 V-3 — the translucent core along the sim's arc, the droplets and spray, the splash disc
                {
                    var water = ctx.Heat(c, ctx.AirC + Fdp.Toolkit.Perception.Signatures.ThermalScene.DecalRiseK);
                    var core = ctx.Heat(Fade(c, 0.55f), ctx.AirC + Fdp.Toolkit.Perception.Signatures.ThermalScene.DecalRiseK);
                    for (int i = 0; i < WaterCorePieces; i++)
                    {
                        WaterPiece(r, i, out var from, out var to);
                        float k0 = 0.5f + 0.5f * i / WaterCorePieces, k1 = 0.5f + 0.5f * (i + 1) / WaterCorePieces;
                        Raylib.DrawCylinderEx(HrotToRaylib.Position(from), HrotToRaylib.Position(to), size * k0, size * k1, 6, core);
                    }
                    PuffsInto(r, _puffs); foreach (var puff in _puffs)
                        Raylib.DrawSphereEx(HrotToRaylib.Position(puff.At), MathF.Max(0.04f, puff.Radius), 4, 6, water);
                    var disc = Fade(water, 0.55f);
                    if (IsOnGround(r.Toward)) DrawDrapedDisc(r.Toward, r.Splash, disc);
                    else DrawSurfaceDisc(r.Toward, Vector3.UnitZ, r.Splash, disc);
                    break;
                }
                case EffectKind.Fire:
                case EffectKind.FlameJet:   // ⭐ CE-4635
                    PuffsInto(r, _puffs); foreach (var puff in _puffs)
                        Raylib.DrawSphereEx(HrotToRaylib.Position(puff.At), MathF.Max(0.05f, puff.Radius), 5, 8, Glow(in ctx, puff.Colour));   // ⭐ CE-1984
                    break;
                case EffectKind.Smoke:
                case EffectKind.Chaff:
                    PuffsInto(r, _puffs); foreach (var puff in _puffs)
                        Raylib.DrawSphereEx(HrotToRaylib.Position(puff.At), MathF.Max(0.05f, puff.Radius), 6, 10, ctx.Heat(puff.Colour, ctx.AirC + Fdp.Toolkit.Perception.Signatures.ThermalScene.SmokeRiseK));   // ⭐ CE-1985
                    break;
                case EffectKind.Flare:
                {
                    // ⭐ CE-1115 (§9 DV-4) — the trail first, then the burning star (additive, flickering), a hot core inside it
                    PuffsInto(r, _puffs); foreach (var puff in _puffs)
                        Raylib.DrawSphereEx(HrotToRaylib.Position(puff.At), MathF.Max(0.05f, puff.Radius), 5, 8, ctx.Heat(puff.Colour, ctx.AirC + Fdp.Toolkit.Perception.Signatures.ThermalScene.FlareTrailRiseK));   // ⭐ CE-1985
                    float flicker = 0.85f + 0.15f * MathF.Sin(r.Age * 37f + r.Seed);
                    Raylib.BeginBlendMode(BlendMode.Additive);
                    Raylib.DrawSphereEx(HrotToRaylib.Position(r.At), MathF.Max(0.05f, size / 2f * flicker), 6, 10, ctx.Emissive(c));   // ⭐ CE-1984
                    Raylib.DrawSphereEx(HrotToRaylib.Position(r.At), MathF.Max(0.03f, size / 5f), 5, 8, ctx.Emissive(Fade(Color.White, r.Opacity)));
                    Raylib.EndBlendMode();
                    break;
                }
            }
        }
        Drawn = effects.Count;
        if (ctx.Sensor == SceneSensor.Thermal) DrawHeatMarks3D();
    }

    // ⭐ CE-11082 ③ — the marks' K and the stand's cool share are ThermalScene's (StandMarkK · BurnedMarkK · ImprintMarkK · StandCoolShare · MarkRiseK), out of the raylib layer

    /// <summary>Marks drawn in the last thermal frame (rails).</summary>
    public int HeatMarksDrawn { get; private set; }

    /// <summary>
    /// ⭐⭐ <c>CE-1985</c> (DESIGN_Sensor_View §5b, TH-5 — TD-14's instructor layer) — every warm ground heat mark in the thermal pass: its rise
    /// (<see cref="Fdp.Toolkit.Perception.Signatures.ThermalDriversOps.MarkWarmth"/> × the kind's K) blended ADDITIVELY in the pass' linear code
    /// (<see cref="LitShader.EncodeDeltaK"/>), so it reads as the surface under it + the rise — on grass, soil or asphalt alike, with no class lookup. A stand's
    /// hot third (its <c>HotEnd</c>) carries the whole rise, the rest <see cref="Fdp.Toolkit.Perception.Signatures.ThermalScene.StandCoolShare"/> of it. ⛔ Never drawn in the normal views (the mark entity
    /// is a driver). 0 B: the query is the state resolve's, the weather a struct copy.
    /// </summary>
    private void DrawHeatMarks3D()
    {
        HeatMarksDrawn = 0;
        var world = _world();
        if (world == null || _markQuery == null || !ReferenceEquals(world, _stateWorld)) return;
        double now = Fdp.Toolkit.Time.SimClock.TotalTimeOf(world);
        var weather = Fdp.Toolkit.Weather.WeatherField.GlobalOf(world, out _);
        bool blending = false;
        foreach (var e in _markQuery)
        {
            ref readonly var marks = ref world.GetComponentRO<Fdp.Toolkit.Terrain.GroundHeatMarks>(e);
            int n = Math.Min((int)marks.Count, Fdp.Toolkit.Terrain.GroundHeatMarks.Capacity);
            for (int i = 0; i < n; i++)
            {
                var m = marks.Get(i);
                if (m.Length <= 0f || m.Width <= 0f) continue;
                float warmth = Fdp.Toolkit.Perception.Signatures.ThermalDriversOps.MarkWarmth(in m, now, in weather);
                float k = Fdp.Toolkit.Perception.Signatures.ThermalScene.MarkRiseK(m.Kind);   // ⭐ CE-11082 ③
                float rise = warmth * k;
                if (rise < 0.3f) continue;
                // additive, and no depth WRITES: the hot third lies exactly on its stand, so a written depth would reject it (📐 measured: front = rear)
                if (!blending) { Rlgl.DrawRenderBatchActive(); Raylib.BeginBlendMode(BlendMode.Additive); Rlgl.DisableDepthMask(); blending = true; }
                var centre = new Vector3(m.At.X, m.At.Y, 0f);
                var rect = new Vector2(m.Length, m.Width);
                bool hotEnd = m.Kind == Fdp.Toolkit.Terrain.HeatMarkKind.VehicleStand && m.HotEnd != Fdp.Toolkit.Terrain.HeatMarkEnd.NoHotEnd;
                DrawDrapedRect(centre, rect, m.Heading, LitShader.EncodeDeltaK(hotEnd ? rise * Fdp.Toolkit.Perception.Signatures.ThermalScene.StandCoolShare : rise));
                if (hotEnd)
                {
                    // the engine's third: the rest of the rise on top (additive) ⇒ the whole rise there
                    float side = m.HotEnd == Fdp.Toolkit.Terrain.HeatMarkEnd.Front ? 1f : -1f;
                    var f = new Vector2(MathF.Cos(m.Heading), MathF.Sin(m.Heading));
                    var third = m.At + f * (side * m.Length / 3f);
                    DrawDrapedRect(new Vector3(third.X, third.Y, 0f), new Vector2(m.Length / 3f, m.Width), m.Heading,
                                   LitShader.EncodeDeltaK(rise * (1f - Fdp.Toolkit.Perception.Signatures.ThermalScene.StandCoolShare)));
                }
                HeatMarksDrawn++;
            }
        }
        if (blending) { Rlgl.DrawRenderBatchActive(); Rlgl.EnableDepthMask(); Raylib.EndBlendMode(); }
    }

    /// <summary>The visible streak of a tracer at its phase: a piece of the muzzle → target line, a third of it long (≤ 60 m),
    /// travelling from the muzzle to the target over the effect's life.</summary>
    public static bool TracerSpan(in Resolved r, out Vector3 from, out Vector3 to)
    {
        from = to = r.At;
        if (r.Toward == Vector3.Zero) return false;
        var path = r.Toward - r.At;
        float length = path.Length();
        if (length < 0.5f) return false;
        float streak = MathF.Min(length / 3f, 60f) / length;
        float head = Math.Clamp(r.Phase * (1f + streak), 0f, 1f);
        float tail = Math.Clamp(head - streak, 0f, 1f);
        from = r.At + path * tail;
        to = r.At + path * head;
        return head > tail;
    }

    /// <summary>⭐ CE-1129 — a mark lies on the GROUND (draped) when it faces up and sits within <see cref="GroundMarkBand"/> of it; a roof
    /// faces up too, but stands above the ground.</summary>
    public bool IsOnGround(in Resolved r)
        => r.Normal.Z > 0.9f && IsOnGround(r.At);

    /// <summary>⭐ CE-1129 / §9.7 — is <paramref name="at"/> on the ground (within <see cref="GroundMarkBand"/>)?</summary>
    public bool IsOnGround(Vector3 at) => MathF.Abs(at.Z - (GroundHeight?.Invoke(at.X, at.Y) ?? at.Z)) <= GroundMarkBand;

    /// <summary>⭐ CE-1129 — how far off the ground (m) a mark facing up still counts as on it.</summary>
    public const float GroundMarkBand = 0.3f;

    /// <summary>⭐ CE-1129 — how far a mark on a wall or a roof stands off its face (m), so it does not flicker into it.</summary>
    public const float SurfaceMarkLift = 0.02f;

    /// <summary>⭐ CE-1129 (VE §10 IM-6) — the disc a mark on a wall or a roof is: in the plane of <paramref name="normal"/>, lifted
    /// <see cref="SurfaceMarkLift"/> off it, both sides drawn.</summary>
    public static (Vector3 Centre, Vector3 U, Vector3 V) SurfaceDiscFrame(Vector3 at, Vector3 normal)
    {
        var n = normal.LengthSquared() > 1e-8f ? Vector3.Normalize(normal) : Vector3.UnitZ;
        var u = Vector3.Cross(n, MathF.Abs(n.Z) < 0.9f ? Vector3.UnitZ : Vector3.UnitX);
        u = Vector3.Normalize(u);
        return (at + n * SurfaceMarkLift, u, Vector3.Cross(n, u));
    }

    private static void DrawSurfaceDisc(Vector3 at, Vector3 normal, float radius, Color colour)
    {
        const int n = 16;
        var (centre, u, v) = SurfaceDiscFrame(at, normal);
        var mid = HrotToRaylib.Position(centre);
        for (int i = 0; i < n; i++)
        {
            float a0 = i * MathF.PI * 2f / n, a1 = (i + 1) * MathF.PI * 2f / n;
            var p0 = HrotToRaylib.Position(centre + (u * MathF.Cos(a0) + v * MathF.Sin(a0)) * radius);
            var p1 = HrotToRaylib.Position(centre + (u * MathF.Cos(a1) + v * MathF.Sin(a1)) * radius);
            Raylib.DrawTriangle3D(mid, p0, p1, colour);
            Raylib.DrawTriangle3D(mid, p1, p0, colour);
        }
    }

    private void DrawDrapedDisc(Vector3 centre, float radius, Color colour)
    {
        const int n = 20;
        float Ground(float x, float y) => (GroundHeight?.Invoke(x, y) ?? centre.Z) + 0.06f;
        var mid = HrotToRaylib.Position(new Vector3(centre.X, centre.Y, Ground(centre.X, centre.Y)));
        for (int i = 0; i < n; i++)
        {
            float a0 = i * MathF.PI * 2f / n, a1 = (i + 1) * MathF.PI * 2f / n;
            float x0 = centre.X + MathF.Cos(a0) * radius, y0 = centre.Y + MathF.Sin(a0) * radius;
            float x1 = centre.X + MathF.Cos(a1) * radius, y1 = centre.Y + MathF.Sin(a1) * radius;
            var p0 = HrotToRaylib.Position(new Vector3(x0, y0, Ground(x0, y0)));
            var p1 = HrotToRaylib.Position(new Vector3(x1, y1, Ground(x1, y1)));
            Raylib.DrawTriangle3D(mid, p0, p1, colour);
            Raylib.DrawTriangle3D(mid, p1, p0, colour);
        }
    }

    /// <summary><c>#RRGGBB</c> or <c>#RRGGBBAA</c> WITH its alpha (a decal is translucent); white for anything else.</summary>
    public static Color ParseRgba(string? hex)
    {
        var s = (hex ?? "").AsSpan().Trim().TrimStart('#');   // ⭐ CE-4432 — a span: 0 B (it was a string per effect per frame)
        if ((s.Length != 6 && s.Length != 8)
            || !uint.TryParse(s, System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out var v))
            return Color.White;
        return s.Length == 6 ? new Color((byte)(v >> 16), (byte)(v >> 8), (byte)v, (byte)255)
                             : new Color((byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v);
    }

    private static Color Fade(Color c, float k) => new(c.R, c.G, c.B, (byte)Math.Clamp(c.A * k, 0f, 255f));
}
