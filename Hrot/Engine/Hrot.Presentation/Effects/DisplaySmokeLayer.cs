using System.Numerics;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Tkb.Domain;
using Fdp.Toolkit.Vis2D.Abstractions;
using Fdp.Toolkit.Vis3D;
using Raylib_cs;

namespace Hrot.UI.Common.Effects;

/// <summary>
/// ⭐⭐ <c>CE-19002</c> (docs/designs/air-show/DESIGN_Air_Show.md) — coloured DISPLAY SMOKE in 3-D and 2-D: behind every entity whose <see cref="DisplaySmoke"/> is on, a ribbon along where its tail was, widening and thinning until it is gone after <see cref="FadeSeconds"/> (the IG's figure).
/// <para>The trail is remembered on each host as the entity is seen flying (the <see cref="ProjectileLayer.RoundPath"/> rule): it follows the sim clock, so a pause freezes it; after a jump in time it begins anew.</para>
/// </summary>
public sealed class DisplaySmokeLayer : ISceneLayer
{
    /// <summary>How long a puff is seen (s).</summary>
    public const float FadeSeconds = 45f;
    /// <summary>A point of the trail every this many metres.</summary>
    public const float SpacingM = 15f;
    /// <summary>The trail's points at most: 45 s at 250 m/s and 20 frames a second.</summary>
    public const int Points = 1024;
    /// <summary>A gap in the sim clock longer than this breaks the trail (s): a jump, not a slow frame.</summary>
    public const double BreakSeconds = 1.0;

    private struct Puff { public Vector3 At; public double T; public uint Rgba; public bool Begins; }

    /// <summary>One entity's trail: a ring of puffs, the newest at the tail itself.</summary>
    private sealed class Trail
    {
        private readonly Puff[] _ring = new Puff[Points];
        private int _first;
        public int Count;
        public double Seen;
        public bool Was;

        public ref Puff this[int i] => ref _ring[(_first + i) % Points];

        public void Add(Vector3 at, double t, uint rgba)
        {
            bool begins = !Was || Count == 0 || this[Count - 1].Rgba != rgba;
            if (!begins && Count >= 2 && !this[Count - 1].Begins && Vector3.Distance(this[Count - 2].At, at) < SpacingM) { ref var last = ref this[Count - 1]; last.At = at; last.T = t; return; }
            if (begins && Was && Count > 0) at = this[Count - 1].At;   // a new colour starts where the old one ended
            if (Count == Points) { _first = (_first + 1) % Points; Count--; }
            Count++;
            this[Count - 1] = new Puff { At = at, T = t, Rgba = rgba, Begins = begins };
        }

        public void Forget(double before) { while (Count > 0 && this[0].T < before) { _first = (_first + 1) % Points; Count--; } }
        public void Clear() { Count = 0; Was = false; }
    }

    private readonly Func<EntityRepository?> _world;
    private readonly Func<ITkbDatabase?> _tkb;
    private readonly Func<Vector3>? _eye;
    private readonly Dictionary<Entity, Trail> _trails = new();
    private readonly List<Entity> _gone = new();
    private EntityRepository? _queryWorld;
    private EntityQuery? _query;
    private double _now;

    public DisplaySmokeLayer(Func<EntityRepository?> world, Func<ITkbDatabase?> tkb, Func<Vector3>? eye = null) { _world = world; _tkb = tkb; _eye = eye; }

    public string Name => "Display smoke";
    public int LayerBitIndex => -1;
    public bool Has3D => true;

    /// <summary>Pieces of ribbon drawn in the last frame (rails).</summary>
    public int Drawn { get; private set; }

    /// <summary>The trail of <paramref name="e"/>: its points now, and the stretches of smoke they form (rails).</summary>
    public (int Points, int Stretches) TrailOf(Entity e)
    {
        if (!_trails.TryGetValue(e, out var t)) return default;
        int stretches = 0;
        for (int i = 0; i < t.Count; i++) if (i == 0 || t[i].Begins) stretches++;
        return (t.Count, stretches);
    }

    public void Update(float dt) => Remember();
    public bool HandleInput(Vector2 worldPos, MapMouseButton button, bool isPressed) => false;
    public Entity? PickEntity(Vector2 worldPos) => null;

    /// <summary>Every emitting entity's trail grows to where its tail is now; the old ends fade away.</summary>
    public void Remember()
    {
        var w = _world();
        if (w == null || !w.IsComponentTypeRegistered<DisplaySmoke>()) { _trails.Clear(); return; }
        if (!ReferenceEquals(w, _queryWorld)) { _queryWorld = w; _query = w.Query().With<DisplaySmoke>().With<SimTransform>().Build(); _trails.Clear(); }
        double now = Fdp.Toolkit.Time.SimClock.Of(w).TotalTime;
        if (now < _now) foreach (var t in _trails.Values) t.Clear();   // back in time
        _now = now;
        foreach (var e in _query!)
        {
            ref readonly var s = ref w.GetComponentRO<DisplaySmoke>(e);
            bool known = _trails.TryGetValue(e, out var trail);
            if (s.On == 0) { if (known) { trail!.Was = false; trail.Seen = now; } continue; }
            if (!known) _trails[e] = trail = new Trail();
            if (now - trail!.Seen > BreakSeconds) trail.Was = false;
            if (now > trail.Seen || trail.Count == 0) trail.Add(Tail(w, e), now, s.Rgba);
            trail.Was = true; trail.Seen = now;
        }
        _gone.Clear();
        foreach (var (e, t) in _trails) { t.Forget(now - FadeSeconds); if (t.Count == 0 && now - t.Seen > BreakSeconds) _gone.Add(e); }
        for (int i = 0; i < _gone.Count; i++) _trails.Remove(_gone[i]);
    }

    /// <summary>Where the smoke comes out: the end of its body, a little under its middle (the MB-339's nozzle: 5.3 m aft, 1.3 m up).</summary>
    private Vector3 Tail(EntityRepository w, Entity e)
    {
        ref readonly var tf = ref w.GetComponentRO<SimTransform>(e);
        var g = w.IsComponentTypeRegistered<TkbIdentity>() && w.HasComponent<TkbIdentity>(e) ? _tkb()?.GetByType(w.GetComponentRO<TkbIdentity>(e).TkbType)?.GetDescriptor<BodyGeometryDto>() : null;
        if (g == null) return tf.Position;
        return (Vector3)tf.Position + Vector3.Transform(new Vector3(g.BodyCentreX - 0.483f * g.Length, 0f, g.BodyCentreZ - 0.17f * g.Height), tf.Rotation);
    }

    /// <summary>A puff's half width (m) and strength (0…1) at <paramref name="age"/> seconds.</summary>
    public static (float HalfWidth, float Strength) At(float age)
    {
        float k = Math.Clamp(age / FadeSeconds, 0f, 1f);
        return (0.5f + 1.6f * MathF.Sqrt(age), (1f - k) * (1f - k) * 0.85f);
    }

    public void Draw3D(RenderContext ctx)
    {
        Drawn = 0;
        if (_trails.Count == 0) return;
        var eye = _eye?.Invoke() ?? new Vector3(0f, 0f, 1000f);
        Rlgl.DrawRenderBatchActive(); Rlgl.DisableDepthMask();   // translucent: it never hides what is behind it
        foreach (var t in _trails.Values)
        {
            Vector3 side = default; (float Half, float Strength) old = default; Color was = default;
            for (int i = 0; i < t.Count; i++)
            {
                ref var p = ref t[i];
                bool open = i > 0 && !p.Begins;
                var along = i + 1 < t.Count && !t[i + 1].Begins ? t[i + 1].At - (open ? t[i - 1].At : p.At) : open ? p.At - t[i - 1].At : default;
                var across = Vector3.Cross(along, eye - p.At);
                across = across.LengthSquared() > 1e-6f ? Vector3.Normalize(across) : Vector3.UnitZ;
                var (half, strength) = At((float)(_now - p.T));
                var colour = Colour(p.Rgba, strength);
                if (open)
                {
                    if (Vector3.Dot(across, side) < 0f) across = -across;
                    Ribbon(t[i - 1].At, side * old.Half, was, p.At, across * half, colour);
                    Ribbon(t[i - 1].At, side * (old.Half * 0.5f), was, p.At, across * (half * 0.5f), colour);   // denser in the middle
                    Drawn++;
                }
                side = across; old = (half, strength); was = colour;
            }
        }
        Rlgl.DrawRenderBatchActive(); Rlgl.EnableDepthMask();
    }

    private static void Ribbon(Vector3 a, Vector3 sa, Color ca, Vector3 b, Vector3 sb, Color cb)
    {
        Vector3 a0 = HrotToRaylib.Position(a - sa), a1 = HrotToRaylib.Position(a + sa), b0 = HrotToRaylib.Position(b - sb), b1 = HrotToRaylib.Position(b + sb);
        Rlgl.Begin(DrawMode.Triangles);
        Vertex(a0, ca); Vertex(b0, cb); Vertex(b1, cb); Vertex(a0, ca); Vertex(b1, cb); Vertex(a1, ca);
        Vertex(a0, ca); Vertex(b1, cb); Vertex(b0, cb); Vertex(a0, ca); Vertex(a1, ca); Vertex(b1, cb);   // seen from the other side
        Rlgl.End();
    }

    private static void Vertex(Vector3 v, Color c) { Rlgl.Color4ub(c.R, c.G, c.B, c.A); Rlgl.Vertex3f(v.X, v.Y, v.Z); }

    private static Color Colour(uint rgba, float strength)
        => new((byte)(rgba >> 24), (byte)(rgba >> 16), (byte)(rgba >> 8), (byte)((rgba & 0xFF) * strength * 0.6f));

    public void Draw(RenderContext ctx)
    {
        Drawn = 0;
        float px = 1f / (ctx.Zoom > 0f ? ctx.Zoom : 1f);
        foreach (var t in _trails.Values)
            for (int i = 1; i < t.Count; i++)
            {
                ref var p = ref t[i];
                if (p.Begins) continue;
                var (half, strength) = At((float)(_now - p.T)); var a = t[i - 1].At;
                Raylib.DrawLineEx(new Vector2(a.X, a.Y), new Vector2(p.At.X, p.At.Y), MathF.Max(2f * px, 2f * half), Colour(p.Rgba, MathF.Min(1f, strength * 1.6f)));
                Drawn++;
            }
    }
}
