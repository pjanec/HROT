using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior.Possession;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Fdp.Toolkit.Replication.Components;
using GText = Fdp.Toolkit.Diagnostics.Gizmos.FixedString32;

namespace Hrot.UI.Common.Map3D;

/// <summary>
/// ⭐⭐ B-5 (CE-4786; docs/designs/devices/DESIGN_Simulated_Devices.md §3v-B S8-6 / D-69, mockup <c>devices-hud-weapon-sight.svg</c> panel 37) — THE COCKPIT's HUD: the fighter HUD (<see cref="FighterHud"/>'s model: lock diamond, gun pipper, IN ZONE / SEARCH tag, radar warning ring,
/// g read-out) as ONE stateless <c>Hud</c> projector on the possessed jet, scoped to its network id — so the 3-D layer keeps it when the station's <see cref="ViewSource"/> is <see cref="ViewSourceKind.Cockpit"/> and a headless run judges the same run (the <c>hud</c> cue).
/// The Raylib <c>FighterHud.Draw</c> it replaces drew the same picture straight on the station; the MODEL (<see cref="FighterHud.Build"/>) is unchanged.
/// <para>The look is the aircraft's NOSE (a cockpit looks where the jet points) over a pinhole of <see cref="FovYDegrees"/> on the 16:9 <see cref="ViewCanvas"/>. ⭐ 0 B per steady frame (the model's texts are cached per value).</para>
/// </summary>
[GizmoProjector(typeof(PossessedBy), typeof(SimTransform), Hud = true)]
public sealed class CockpitHudProjector : IStatelessGizmo, IGizmoVisibilityPolicy
{
    public const float FovYDegrees = 45f;
    private const byte L = DebugTraceLayers.DeviceHud;
    private static readonly Rgba32 Green = new(124, 245, 138), Amber = new(255, 200, 60), Red = new(255, 90, 80), Grey = new(160, 160, 170), White = new(215, 215, 215), Panel = new(16, 19, 26, 140), Clear = new(0, 0, 0, 0);
    private static readonly GText Lock = new("LOCK"), InZone = new("IN ZONE"), Search = new("SEARCH");

    [ThreadStatic] private static FighterHud? _hud;

    /// <summary>The fighter HUD of <paramref name="unit"/> looking along its nose (the station's rails read the same model).</summary>
    public static FighterHudModel ModelOf(EntityRepository w, Entity unit)
    {
        if (unit.IsNull || !w.IsAlive(unit) || !w.HasComponent<SimTransform>(unit)) return default;
        _hud ??= new FighterHud();
        var look = Vector3.Transform(Vector3.UnitX, w.GetComponentRO<SimTransform>(unit).Rotation);
        int mount = w.IsComponentTypeRegistered<OperatorInput>() && w.HasComponent<OperatorInput>(unit) ? w.GetComponentRO<OperatorInput>(unit).Mount : 0;
        var tkb = w.HasSingletonManaged<ITkbDatabase>() ? w.GetSingletonManaged<ITkbDatabase>() : null;
        if (!FighterHud.Applies(w, unit, tkb)) return default;   // not a fighter: nothing (and no clock read)
        return _hud.Build(w, unit, look, mount, tkb, Fdp.Toolkit.Time.SimClock.TotalTimeOf(w));
    }

    // the model's texts are one cached string per value (FighterHud), so a text is converted to its fixed form only when the string CHANGES (0 B per steady frame)
    private (string? Str, GText Text) _range, _warn, _g;
    private static GText Cached(ref (string? Str, GText Text) slot, string s)
    {
        if (!ReferenceEquals(slot.Str, s)) slot = (s, new GText(s));
        return slot.Text;
    }

    public bool IsGloballyEnabled(ISimulationView view) => true;

    public bool IsEntityVisible(ISimulationView view, Entity entity)
        => view is EntityRepository w && w.HasComponent<PossessedBy>(entity) && FighterHud.Applies(w, entity, w.HasSingletonManaged<ITkbDatabase>() ? w.GetSingletonManaged<ITkbDatabase>() : null);

    /// <summary>Where <paramref name="world"/> falls on the 1280 × 720 canvas for an eye at <paramref name="eye"/> looking along <paramref name="rotation"/>'s nose; false behind the eye.</summary>
    public static bool Project(Vector3 eye, Quaternion rotation, Vector3 world, out Vector2 canvas)
    {
        canvas = default;
        var f = Vector3.Transform(Vector3.UnitX, rotation); var u = Vector3.Transform(Vector3.UnitZ, rotation); var r = Vector3.Cross(f, u);
        var d = world - eye; float z = Vector3.Dot(d, f);
        if (z <= 0.1f) return false;
        float t = 1f / MathF.Tan(FovYDegrees * MathF.PI / 360f);
        canvas = new Vector2(ViewCanvas.Width / 2f + Vector3.Dot(d, r) / z * t * ViewCanvas.Height / 2f, ViewCanvas.Height / 2f - Vector3.Dot(d, u) / z * t * ViewCanvas.Height / 2f);
        return float.IsFinite(canvas.X) && float.IsFinite(canvas.Y);
    }

    public void Draw(ISimulationView view, Entity entity, IDebugDrawBuilder draw)
    {
        if (view is not EntityRepository w) return;
        var m = ModelOf(w, entity);
        if (!m.Active) return;
        var tf = w.GetComponentRO<SimTransform>(entity);
        float cx = ViewCanvas.Width / 2f;

        if (m.HasTarget && m.Missile is MissileCue.Lock or MissileCue.LockInZone && Project(tf.Position, tf.Rotation, m.TargetAt, out var t))
        {
            var col = m.Missile == MissileCue.LockInZone ? Green : Amber;
            Vector2 a = new(t.X, t.Y - 34), b = new(t.X + 34, t.Y), c = new(t.X, t.Y + 34), d = new(t.X - 34, t.Y);
            draw.EmitRaw(ViewCanvas.Line(a, b, col, 2f, L)); draw.EmitRaw(ViewCanvas.Line(b, c, col, 2f, L));
            draw.EmitRaw(ViewCanvas.Line(c, d, col, 2f, L)); draw.EmitRaw(ViewCanvas.Line(d, a, col, 2f, L));
            draw.EmitRaw(ViewCanvas.Text(t.X + 40, t.Y - 4, Lock, col, 14f, L));
            if (m.RangeText.Length > 0) draw.EmitRaw(ViewCanvas.Text(t.X + 40, t.Y + 12, Cached(ref _range, m.RangeText), col, 13f, L));
        }
        if (m.HasPipper && Project(tf.Position, tf.Rotation, m.PipperAt, out var p))
        {
            draw.EmitRaw(ViewCanvas.Disc(p, 19f, Clear, Amber, 2f, L)); draw.EmitRaw(ViewCanvas.Disc(p, 2.4f, Amber, Clear, 0f, L));
            if (Project(tf.Position, tf.Rotation, m.TargetAt, out var tt)) draw.EmitRaw(ViewCanvas.Line(tt, p, Amber, 1.5f, L));
        }
        if (m.Missile != MissileCue.None)
        {
            bool inz = m.Missile is MissileCue.InZone or MissileCue.LockInZone;
            var col = inz ? Green : m.Missile == MissileCue.Lock ? Amber : Grey;
            float zy = ViewCanvas.Height - 70f;
            draw.EmitRaw(ViewCanvas.Rect(new Vector2(cx - 80, zy - 22), new Vector2(160, 36), Panel, Clear, 0f, L));
            draw.EmitRaw(ViewCanvas.Text(cx, zy + 2, inz ? InZone : m.Missile == MissileCue.Lock ? Lock : Search, col, 20f, L, align: ViewCanvasAlign.Centre));
        }
        if (m.Warning != WarningCue.None)
        {
            Vector2 c = new(90f, ViewCanvas.Height * 0.59f); var col = m.Warning == WarningCue.Launch ? Red : Amber;
            draw.EmitRaw(ViewCanvas.Disc(c, FighterHud.RwrRadius, Panel, Grey, 1.5f, L));
            float a = m.WarningBearingDeg * MathF.PI / 180f;
            var tip = c + new Vector2(MathF.Sin(a), -MathF.Cos(a)) * (FighterHud.RwrRadius - 6f);
            draw.EmitRaw(ViewCanvas.Disc(tip, 5f, col, Clear, 0f, L));
            if (m.Warning == WarningCue.Launch) draw.EmitRaw(ViewCanvas.Text(c.X + FighterHud.RwrRadius + 12, c.Y + 6, Cached(ref _warn, m.WarningText), col, 16f, L));
        }
        float gx = ViewCanvas.Width - 106f, gy = ViewCanvas.Height - 52f;
        draw.EmitRaw(ViewCanvas.Rect(new Vector2(gx, gy), new Vector2(90, 28), Panel, Clear, 0f, L));
        draw.EmitRaw(ViewCanvas.Text(gx + 45f, gy + 21f, Cached(ref _g, m.GText), m.G == GColour.Limit ? Red : m.G == GColour.High ? Amber : White, 18f, L, align: ViewCanvasAlign.Centre));
    }
}
