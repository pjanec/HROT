using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Combat.Systems;
using Fdp.Toolkit.Perception.Signatures;
using Fdp.Toolkit.Replication.Components;

namespace Hrot.Look.Effects;

/// <summary>⭐ CE-11004 (RR-4) — what a <see cref="FlameSpec"/> is.</summary>
public enum FlameKind : byte
{
    /// <summary>A burning spot of a holder (a vehicle, a wagon, a building, a cell): flames of <see cref="FlameSpec.Size"/> at <see cref="FlameSpec.At"/>, a small smoke when <see cref="FlameSpec.Smoke"/>.</summary>
    Spot = 0,
    /// <summary>A lit flame jet: from the muzzle <see cref="FlameSpec.At"/> to <see cref="FlameSpec.To"/>, a cone of <see cref="FlameSpec.HalfAngle"/>.</summary>
    Jet,
    /// <summary>A burning person: one body-sized fire at his feet (no smoke).</summary>
    BurningPerson,
    /// <summary>Scorched ground: a dark rectangle <see cref="FlameSpec.Rect"/> (length × width) along <see cref="FlameSpec.Heading"/>, centred at <see cref="FlameSpec.At"/> (z 0: lay it on the ground).</summary>
    Scorch,
    /// <summary>⭐ CE-3901 look (flame §9.7) — a lit water stream: from the nozzle <see cref="FlameSpec.At"/> it flies at <see cref="FlameSpec.Velocity"/> under gravity
    /// (<c>StreamArc.Point</c>) for <see cref="FlameSpec.FlightSeconds"/> and comes down at <see cref="FlameSpec.To"/>, splashing over <see cref="FlameSpec.Size"/> metres.</summary>
    Water,
    /// <summary>⭐ §9.7 V-4 — steam off a burning spot the water reaches: white puffs at <see cref="FlameSpec.At"/>, <see cref="FlameSpec.Size"/> wide, as strong as the spot.</summary>
    Steam,
}

/// <summary>⭐ CE-11004 (RR-4) — one fire the map draws from STATE (not from an effect entity): its kind, where, how big, how far through its burn, how strong,
/// its seed (the flicker's), and per kind the jet's end and cone or the scorch's rectangle.</summary>
public struct FlameSpec
{
    public FlameKind Kind;
    /// <summary>The entity the fire belongs to (the holder, the jet's shooter, the burning man, the marks' record).</summary>
    public Entity Holder;
    public Vector3 At;
    /// <summary>A jet's end (<see cref="FlameKind.Jet"/>); where a water stream comes down (<see cref="FlameKind.Water"/>).</summary>
    public Vector3 To;
    /// <summary>A water stream's launch velocity (m/s).</summary>
    public Vector3 Velocity;
    /// <summary>A water stream's time in the air (s), to where it comes down.</summary>
    public float FlightSeconds;
    /// <summary>The flames' size, metres (<see cref="FlameKind.Spot"/> / <see cref="FlameKind.BurningPerson"/>); a splash's radius (<see cref="FlameKind.Water"/>); a steam's width.</summary>
    public float Size;
    /// <summary>How far through its burn, 0…1 (a spot); 0 otherwise.</summary>
    public float Phase;
    /// <summary>Seconds since it started (sim time).</summary>
    public float Age;
    /// <summary>0…1.</summary>
    public float Intensity;
    public int Seed;
    /// <summary>A jet's cone half-angle, radians.</summary>
    public float HalfAngle;
    /// <summary>A scorch's length (X) and width (Y), metres.</summary>
    public Vector2 Rect;
    /// <summary>A scorch's heading, radians.</summary>
    public float Heading;
    /// <summary>A spot sends up a small smoke (<see cref="FlameLook.SpotSmoke"/>).</summary>
    public bool Smoke;
}

/// <summary>
/// ⭐ CE-11004 (RR-4, docs/designs/vehicle-appearance/DESIGN_Look_Rules_For_Renderers.md) — THE FLAME LOOK from replicated state: every burning
/// <c>FireState</c> spot, every lit flame jet (<see cref="FlameJets.TryGet"/>), every burning person (<see cref="Hrot.Look.People.PersonLook.IsBurning"/>) and every
/// <c>BurnedArea</c> mark. Moved from the map (<c>EffectLayer.ResolveStateInto</c>, CE-4635 / CE-4637, flame weapons §8 U-1…U-4), which now draws these specs
/// (adding its own colours and looks) — so a renderer and the map burn the same places, the same size, on the same clock. Stateless (sim time and the
/// replicated state; a replay and a second node agree); the queries are cached per world; 0 B steady (the caller's list).
/// </summary>
public sealed class FlameLook
{
    /// <summary>The smoke a burning spot sends up, as a fraction of its flame size.</summary>
    public const float SpotSmokeShare = 0.3f;

    /// <summary>The slot a burning MAN's one fire takes in its seed (a holder's FireState has slots 0…Capacity−1).</summary>
    public const int ManFireSlot = 7;

    /// <summary>How big a spot's flames are from its radius: <see cref="SpotSizePerRadius"/> of it, within 0.3–8 m.</summary>
    public const float SpotSizePerRadius = 0.7f;

    /// <inheritdoc cref="SpotSizePerRadius"/>
    public static float SpotSize(float radius) => Math.Clamp(radius * SpotSizePerRadius, 0.3f, 8f);

    /// <summary>Where a jet starts: the shooter's muzzle on mount <paramref name="mount"/> and the way it points. A host that draws bodies passes its own (the
    /// map: the TKB barrel, else the rifle it drew); null ⇒ <see cref="DefaultMuzzle"/>.</summary>
    public delegate Vector3 MuzzleOf(EntityRepository world, Entity shooter, int mount, out Vector3 forward);

    /// <summary>A burning person's feet and height as the host draws him; false ⇒ his position and 1.8 m.</summary>
    public delegate bool BodyOf(EntityRepository world, Entity person, out Vector3 feet, out float height);

    /// <summary>⭐ §9.7 V-2 — a water stream's trace is taken again when its nozzle or aim has moved this far (m)…</summary>
    public const float StreamMovedM = 0.25f;
    /// <summary>… and in any case after this much sim time (s): a wall may have gone. ⛔ Not every frame — the sim's sight service is built per tick (R-2084).</summary>
    public const double StreamStaleSeconds = 1.0;

    private readonly Dictionary<Entity, (Vector3 Origin, Vector3 Aim, float Speed, double At, WaterJetSystem.StreamTrace Trace)> _streams = new();
    private EntityRepository? _world;
    private EntityQuery? _fireQuery, _jetQuery, _burnQuery, _markQuery;

    /// <summary>The engine's muzzle (<c>Muzzle.TryOf</c>), else 1.5 m above the shooter with no direction.</summary>
    public static Vector3 DefaultMuzzle(EntityRepository world, Entity shooter, int mount, out Vector3 forward)
    {
        if (Muzzle.TryOf(world, shooter, mount, out var barrel, out forward)) return barrel;
        forward = Vector3.Zero;
        return world.HasComponent<SimTransform>(shooter) ? world.GetComponentRO<SimTransform>(shooter).Position + new Vector3(0, 0, 1.5f) : Vector3.Zero;
    }

    /// <summary>A holder's point <c>(x, y, z)</c> in the world: a vehicle's spots are in ITS frame; a building's or a cell's record has an identity rotation.</summary>
    public static Vector3 HolderPoint(EntityRepository world, Entity holder, float x, float y, float z)
    {
        var p = new Vector3(x, y, z);
        if (!world.HasComponent<SimTransform>(holder)) return p;
        ref readonly var t = ref world.GetComponentRO<SimTransform>(holder);
        Quaternion q = t.Rotation;
        if (q.LengthSquared() < 0.5f) q = Quaternion.Identity;
        return t.Position + Vector3.Transform(p, q);
    }

    /// <summary>A spot's small smoke: its size, opacity (fading over the last 30 % of the burn) and seed.</summary>
    public static void SpotSmoke(in FlameSpec spot, out float size, out float opacity, out int seed)
    {
        float fadeOut = spot.Phase < 0.7f ? 1f : Math.Clamp(1f - (spot.Phase - 0.7f) / 0.3f, 0f, 1f);
        size = MathF.Max(spot.Size * SpotSmokeShare, 0.25f);
        opacity = fadeOut * spot.Intensity * 0.7f;
        seed = spot.Seed ^ 0x5BD1E995;
    }

    /// <summary>⭐ §9.7 — one lit water stream: its (cached) trace, its splash, and steam off every burning spot the landing reaches (<see cref="FireDousing.Reaches"/>,
    /// the douse's own test).</summary>
    private void Water(EntityRepository world, Entity shooter, in FlameJets.Jet jet, double now, List<FlameSpec> into, bool stream, bool steam)
    {
        // ⭐ CE-3909 (backend, cross-lane: ui's Hrot.Look; R-3136) — the stream as its owner traced it (LiquidStream, replicated): the SAME arc and end every node and the IG
        //   read; the look's own trace below is kept only for a world with no component (an old recording)
        if (world.IsComponentTypeRegistered<LiquidStream>() && world.HasComponent<LiquidStream>(shooter) && world.GetComponentRO<LiquidStream>(shooter) is { IsActive: true, IsWater: true } ls)
        {
            var landing = (Vector3)ls.Landing;
            if (stream)
                into.Add(new FlameSpec
                {
                    Kind = FlameKind.Water, Holder = shooter, At = (Vector3)ls.Origin, To = landing, Velocity = ls.Velocity, FlightSeconds = ls.FlightSeconds,
                    Size = ls.SplashRadiusM, Intensity = 1f, Seed = shooter.Index * 8, Age = (float)MathF.Max(0f, (float)(now - jet.BurstStartedAt)),
                });
            if (steam) Steam(world, landing, ls.SplashRadiusM, shooter, now, into);
            return;
        }
        var origin = FlameJets.Origin(world, shooter, in jet);
        var aim = (Vector3)jet.AimPoint;
        if (!_streams.TryGetValue(shooter, out var cached) || cached.Speed != jet.StreamSpeedMps || Math.Abs(now - cached.At) >= StreamStaleSeconds
            || Vector3.DistanceSquared(cached.Origin, origin) > StreamMovedM * StreamMovedM || Vector3.DistanceSquared(cached.Aim, aim) > StreamMovedM * StreamMovedM)
        {
            var sight = Fdp.Toolkit.Spatial.Eqs.EqsTerrainSight.Sight(world, null);
            cached = (origin, aim, jet.StreamSpeedMps, now, WaterJetSystem.Trace(origin, aim, jet.StreamSpeedMps, sight));
            _streams[shooter] = cached;
        }
        var trace = cached.Trace;
        float splash = jet.SplashRadiusM;
        if (stream)
            into.Add(new FlameSpec
            {
                Kind = FlameKind.Water, Holder = shooter, At = trace.Origin, To = trace.Landing, Velocity = trace.Velocity, FlightSeconds = trace.FlightSeconds,
                Size = splash, Intensity = 1f, Seed = shooter.Index * 8, Age = (float)MathF.Max(0f, (float)(now - jet.BurstStartedAt)),
            });
        if (steam) Steam(world, trace.Landing, splash, shooter, now, into);
    }

    /// <summary>Steam off every burning spot a landing reaches (<see cref="FireDousing.Reaches"/>, the douse's own test).</summary>
    private void Steam(EntityRepository world, Vector3 landing, float splash, Entity shooter, double now, List<FlameSpec> into)
    {
        if (_fireQuery == null) return;
        foreach (var e in _fireQuery)
        {
            ref readonly var fire = ref world.GetComponentRO<FireState>(e);
            int n = Math.Min((int)fire.Count, FireState.Capacity);
            for (int i = 0; i < n; i++)
            {
                var spot = fire.Get(i);
                if (!spot.IsBurning(now)) continue;
                var centre = HolderPoint(world, e, spot.X, spot.Y, spot.Z);
                if (!FireDousing.Reaches(centre, spot.Radius, landing.X, landing.Y, splash)) continue;
                into.Add(new FlameSpec
                {
                    Kind = FlameKind.Steam, Holder = e, At = centre, Size = SpotSize(spot.Radius) * SteamShare,
                    Intensity = spot.Intensity > 0f ? MathF.Min(spot.Intensity, 1f) : 1f, Seed = (e.Index * 8 + i) ^ 0x2F63, Age = (float)(now - spot.Since.Seconds),
                });
            }
        }
    }

    /// <summary>A steam puff column as a fraction of the flames it rises off.</summary>
    public const float SteamShare = 0.5f;

    /// <summary>
    /// Every fire of the world at sim time <paramref name="now"/>, APPENDED to <paramref name="into"/> in the map's order: spots, jets and water (with its steam), burning people, scorch.
    /// <paramref name="kinds"/> masks what is wanted (1 &lt;&lt; (int)<see cref="FlameKind"/>; the map asks only for the kinds whose TKB look exists).
    /// </summary>
    public void Resolve(EntityRepository world, double now, List<FlameSpec> into, MuzzleOf? muzzleOf = null, BodyOf? bodyOf = null, int kinds = 0x3F)
    {
        if (!ReferenceEquals(world, _world))
        {
            _world = world;
            _fireQuery = world.IsComponentTypeRegistered<FireState>() ? world.Query().With<FireState>().Build() : null;
            _jetQuery = world.IsComponentTypeRegistered<WeaponPosture>() && world.IsComponentTypeRegistered<WeaponAmmo>()
                ? world.Query().With<WeaponPosture>().With<WeaponAmmo>().With<SimTransform>().Build() : null;
            _burnQuery = world.IsComponentTypeRegistered<EffectState>() ? world.Query().With<EffectState>().With<SimTransform>().Build() : null;
            _markQuery = world.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.GroundHeatMarks>()
                ? world.Query().With<Fdp.Toolkit.Terrain.GroundHeatMarks>().Build() : null;
            _streams.Clear();
        }

        // ---- U-2 — every burning spot of every holder ----
        if (_fireQuery != null && (kinds & (1 << (int)FlameKind.Spot)) != 0)
            foreach (var e in _fireQuery)
            {
                ref readonly var fs = ref world.GetComponentRO<FireState>(e);
                int n = Math.Min((int)fs.Count, FireState.Capacity);
                for (int i = 0; i < n; i++)
                {
                    var spot = fs.Get(i);
                    if (!spot.IsBurning(now)) continue;
                    into.Add(new FlameSpec
                    {
                        Kind = FlameKind.Spot, Holder = e, At = HolderPoint(world, e, spot.X, spot.Y, spot.Z), Size = SpotSize(spot.Radius),
                        Phase = (float)((now - spot.Since.Seconds) / spot.Seconds), Age = (float)(now - spot.Since.Seconds),
                        Intensity = spot.Intensity > 0f ? MathF.Min(spot.Intensity, 1f) : 1f, Seed = e.Index * 8 + i, Smoke = true,
                    });
                }
            }

        // ---- U-1 — every lit stream: a flame jet, or (§9.7) water ----
        bool wantJet = (kinds & (1 << (int)FlameKind.Jet)) != 0, wantWater = (kinds & (1 << (int)FlameKind.Water)) != 0;
        bool wantSteam = (kinds & (1 << (int)FlameKind.Steam)) != 0;
        if (_jetQuery != null && (wantJet || wantWater || wantSteam))
            foreach (var e in _jetQuery)
            {
                if (!FlameJets.TryGetStream(world, e, now, out var jet)) continue;
                if (jet.Kind == FlameJets.StreamKind.Water)
                {
                    if (wantWater || wantSteam) Water(world, e, in jet, now, into, wantWater, wantSteam);
                    continue;
                }
                if (!wantJet) continue;
                var muzzle = muzzleOf != null ? muzzleOf(world, e, jet.Mount, out var forward) : DefaultMuzzle(world, e, jet.Mount, out forward);
                Vector3 aim = jet.AimPoint;
                var to = aim - muzzle;
                float dist = to.Length();
                Vector3 dir = dist > 0.5f ? to / dist : (forward.LengthSquared() > 1e-6f ? Vector3.Normalize(forward) : Vector3.UnitX);
                float length = dist > 0.5f ? MathF.Min(dist, jet.RangeM) : jet.RangeM;   // ⚠ v1: no wall clipping — the simulation shortens the jet (FL-1)
                into.Add(new FlameSpec
                {
                    Kind = FlameKind.Jet, Holder = e, At = muzzle, To = muzzle + dir * length, Intensity = jet.Intensity, Seed = e.Index * 8,
                    Age = (float)MathF.Max(0f, (float)(now - jet.BurstStartedAt)), HalfAngle = jet.HalfAngleRad,
                });
            }

        // ---- U-3 — every burning man: one body-sized fire ----
        if (_burnQuery != null && (kinds & (1 << (int)FlameKind.BurningPerson)) != 0)
            foreach (var e in _burnQuery)
            {
                if (!Hrot.Look.People.PersonLook.IsBurning(world, e, now)) continue;
                if (bodyOf == null || !bodyOf(world, e, out var feet, out float height))
                {
                    feet = world.GetComponentRO<SimTransform>(e).Position;
                    height = 1.8f;
                }
                into.Add(new FlameSpec
                {
                    Kind = FlameKind.BurningPerson, Holder = e, At = feet, Size = Math.Clamp(height * 0.8f, 0.6f, 2.4f), Age = (float)(now % 3600.0),
                    Intensity = 1f, Seed = e.Index * 8 + ManFireSlot,
                });
            }

        // ---- U-4 — scorched ground ----
        if (_markQuery != null && (kinds & (1 << (int)FlameKind.Scorch)) != 0)
            foreach (var e in _markQuery)
            {
                ref readonly var marks = ref world.GetComponentRO<Fdp.Toolkit.Terrain.GroundHeatMarks>(e);
                int n = Math.Min((int)marks.Count, Fdp.Toolkit.Terrain.GroundHeatMarks.Capacity);
                for (int i = 0; i < n; i++)
                {
                    var m = marks.Get(i);
                    if (m.Kind != Fdp.Toolkit.Terrain.HeatMarkKind.BurnedArea || m.Length <= 0f || m.Width <= 0f) continue;
                    into.Add(new FlameSpec
                    {
                        Kind = FlameKind.Scorch, Holder = e, At = new Vector3(m.At.X, m.At.Y, 0f), Intensity = 1f, Seed = e.Index * 16 + i,
                        Rect = new Vector2(m.Length, m.Width), Heading = m.Heading,
                    });
                }
            }
    }
}
