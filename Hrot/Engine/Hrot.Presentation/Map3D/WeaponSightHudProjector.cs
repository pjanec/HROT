using System;
using System.Globalization;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Behavior.Possession;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Fdp.Toolkit.Replication.Components;
using GText = Fdp.Toolkit.Diagnostics.Gizmos.FixedString32;

namespace Hrot.UI.Common.Map3D;

/// <summary>
/// ⭐⭐ B-5 (CE-4786; docs/designs/devices/DESIGN_Simulated_Devices.md §3v-B S8-3, mockup <c>devices-hud-weapon-sight.svg</c> panels 34 / 35) — THE WEAPON SIGHT's HUD: one stateless <c>Hud</c> projector that publishes, for every POSSESSED man, the sight run of
/// the weapon he aims with, scoped to that weapon platform's network id (a man's own weapon: his; a carried or manned weapon: its own) — so the 3-D layer keeps it when the station's <see cref="ViewSource"/> is the <see cref="ViewSourceKind.WeaponSight"/>
/// and a headless verify run judges the SAME run with the <c>hud</c> cue. It draws the reticle (IRON: the front post in the rear aperture · SCOPE, <c>ScopeMagnification &gt; 1</c>: the scope's circle and a duplex crosshair), the source label
/// (<c>SIGHT: &lt;weapon&gt; IRON / SCOPE n×</c>), RDS (rounds in the magazine) / magazines left, and the fire MODE.
/// <para>The mode is the rifle DEVICE's effective lever (SAFE / SINGLE / AUTO, <see cref="WeaponDeviceAim.Mode"/>) when he operates one, else the fire preference his frame carries (<c>OperatorInput.FirePref</c>: SIGHT / LOCK) — ⚠ the station's own
/// <c>FireModeLine</c> reads station-only state (its preference array, the note, the key chord); the frame field IS what the station sends, so the two agree.</para>
/// <para>⭐ 0 B per steady frame: constant texts built once, numbers formatted on the stack and kept until they change, every number invariant (R-4221). Layout: the mockup's own numbers (a 640 × 360 frame) × <see cref="K"/> on the <see cref="ViewCanvas"/>.</para>
/// </summary>
[GizmoProjector(typeof(WeaponState), Hud = true)]
public sealed class WeaponSightHudProjector : IStatelessGizmo, IGizmoVisibilityPolicy
{
    public const float MockupWidth = 640f, MockupHeight = 360f;
    public const float K = ViewCanvas.Width / MockupWidth;
    private const byte L = DebugTraceLayers.DeviceHud;

    public static readonly Rgba32 Gold = new(255, 215, 0), Red = new(255, 59, 48), Good = new(91, 208, 106), Warn = new(242, 192, 51);
    private static readonly Rgba32 Dark = new(17, 17, 17), DarkSoft = new(17, 17, 17, 217), Halo = new(0, 0, 0, 153), Panel = new(0, 0, 0, 140), Rim = new(138, 138, 150), Label = new(160, 160, 170), White = new(255, 255, 255);
    private static readonly Rgba32 Black = new(0, 0, 0, 235), Clear = new(0, 0, 0, 0);

    private static readonly GText RdsLabel = new("RDS"), ModeLabel = new("MODE");
    private static readonly GText[] RifleModes = { new("SAFE"), new("SINGLE"), new("AUTO") };
    private static readonly GText SightMode = new("SIGHT"), LockMode = new("LOCK");

    private static Vector2 P(float x, float y) => new(x * K, y * K);

    public bool IsGloballyEnabled(ISimulationView view) => true;

    /// <summary>The platform <paramref name="man"/> aims with and its mount (his selected slot; a man with no weapon of his own: his primary controlled weapon); false when none.</summary>
    public static bool PlatformOf(EntityRepository w, Entity man, out Entity platform, out int mount)
    {
        platform = Entity.Null; mount = 0;
        int slot = w.IsComponentTypeRegistered<OperatorInput>() && w.HasComponent<OperatorInput>(man) ? w.GetComponentRO<OperatorInput>(man).Mount : 0;
        (platform, mount) = FpsZoom.PlatformOf(w, man, slot);
        return !platform.IsNull && w.IsAlive(platform) && w.HasComponent<WeaponState>(platform);
    }

    /// <summary>The possessed man whose sight run <paramref name="entity"/> (a weapon platform) publishes, or Null.</summary>
    private static Entity ManOf(EntityRepository w, Entity entity)
    {
        if (!w.IsComponentTypeRegistered<PossessedBy>()) return Entity.Null;
        Entity man = entity;
        if (WeaponSystems.IsWeaponSystem(w, entity))
        {
            man = WeaponSystems.ControllerOf(w, entity);   // the host carrying it / the man in its gunner seat: the ONE controller rule
            if (man.IsNull || man == entity || !w.IsAlive(man)) return Entity.Null;
        }
        return w.HasComponent<PossessedBy>(man) && w.GetComponentRO<PossessedBy>(man).Mode == PossessionMode.Fps ? man : Entity.Null;
    }

    public bool IsEntityVisible(ISimulationView view, Entity entity)
    {
        if (view is not EntityRepository w) return false;
        var man = ManOf(w, entity);
        return !man.IsNull && PlatformOf(w, man, out var platform, out _) && platform == entity;
    }

    private long _scopeType = -1; private int _scopeMount = -1; private float _scopeMag;

    /// <summary>The scope magnification of <paramref name="platform"/>'s mount (0 = iron), looked up in the TKB once per (type, mount) and kept — a steady frame reads no template (0 B).</summary>
    private float ScopeOf(EntityRepository w, Entity platform, int mount)
    {
        long type = w.IsComponentTypeRegistered<TkbIdentity>() && w.HasComponent<TkbIdentity>(platform) ? (long)w.GetComponentRO<TkbIdentity>(platform).TkbType : 0;
        if (type == _scopeType && mount == _scopeMount) return _scopeMag;
        _scopeType = type; _scopeMount = mount;
        return _scopeMag = CombatTkb.MountOf(w, platform, mount) is { ScopeMagnification: > 1f } m ? m.ScopeMagnification : 0f;
    }

    private struct Cached { public int Key, Key2; public bool Set; public GText Text; }
    private Cached _rounds, _mags, _label;

    public void Draw(ISimulationView view, Entity entity, IDebugDrawBuilder draw)
    {
        if (view is not EntityRepository w) return;
        var man = ManOf(w, entity);
        if (man.IsNull || !PlatformOf(w, man, out var platform, out int mount)) return;
        float magnification = ScopeOf(w, platform, mount);
        bool scope = magnification > 1f;
        ref readonly var ws = ref w.GetComponentRO<WeaponState>(platform);

        if (scope) DrawScope(draw); else DrawIron(draw);
        DrawSourceLabel(draw, w, platform, magnification);
        DrawAmmoMode(draw, w, man, in ws);
    }

    private static void DrawIron(IDebugDrawBuilder draw)
    {
        const float cx = MockupWidth / 2f, cy = MockupHeight / 2f;
        draw.EmitRaw(ViewCanvas.Disc(P(cx, cy), 83f * K, Clear, DarkSoft, 26f * K, L));          // the rear aperture: a dark ring (r 70, 26 wide)
        draw.EmitRaw(ViewCanvas.Rect(P(cx - 6, cy + 2), new Vector2(12, 158) * K, Dark, Clear, 0f, L));   // the front post, its tip in the aperture
        draw.EmitRaw(ViewCanvas.Triangle(P(cx - 6, cy + 2), P(cx + 6, cy + 2), P(cx, cy - 4), Dark, L));
    }

    private static void DrawScope(IDebugDrawBuilder draw)
    {
        const float cx = MockupWidth / 2f, cy = MockupHeight / 2f, r = MockupHeight * 0.46f;
        const float outer = 1500f;   // a ring is drawn INWARD from its radius (as the aperture's): the black from the scope's circle out past the frame's corners
        draw.EmitRaw(ViewCanvas.Disc(P(cx, cy), outer, Clear, Black, outer - r * K, L));        // the scope's black: everything outside its circle
        draw.EmitRaw(ViewCanvas.Disc(P(cx, cy), r * K, Clear, new Rgba32(17, 17, 17), 3f * K, L));
        Line(draw, cx - 150, cy, cx - 8, cy); Line(draw, cx + 8, cy, cx + 150, cy); Line(draw, cx, cy - 150, cx, cy - 8); Line(draw, cx, cy + 8, cx, cy + 150);
        draw.EmitRaw(ViewCanvas.Rect(P(cx - 160, cy - 2), new Vector2(70, 4) * K, Dark, Clear, 0f, L)); draw.EmitRaw(ViewCanvas.Rect(P(cx + 90, cy - 2), new Vector2(70, 4) * K, Dark, Clear, 0f, L));
        draw.EmitRaw(ViewCanvas.Rect(P(cx - 2, cy + 90), new Vector2(4, 70) * K, Dark, Clear, 0f, L));
    }

    private static void Line(IDebugDrawBuilder draw, float x1, float y1, float x2, float y2) => draw.EmitRaw(ViewCanvas.Line(P(x1, y1), P(x2, y2), Dark, 1.2f * K, L));

    private void DrawSourceLabel(IDebugDrawBuilder draw, EntityRepository w, Entity platform, float magnification)
    {
        int key = (int)(magnification * 10f);
        long type = w.IsComponentTypeRegistered<TkbIdentity>() && w.HasComponent<TkbIdentity>(platform) ? w.GetComponentRO<TkbIdentity>(platform).TkbType : 0;
        int key2 = (int)type;
        if (!_label.Set || _label.Key != key || _label.Key2 != key2)
        {
            string name = w.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>() && w.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>() is { } db && db.TryGetByType(type, out var t) && t != null ? t.Name : "WEAPON";
            string text = "SIGHT: " + name + (magnification > 1f ? " SCOPE " + (magnification).ToString("0.#", CultureInfo.InvariantCulture) + "x" : " IRON");
            _label = new Cached { Key = key, Key2 = key2, Set = true, Text = new GText(text.Length > 31 ? text[..31] : text) };
        }
        float width = _label.Text.Length * 7.4f + 40f;
        draw.EmitRaw(ViewCanvas.Rect(P(MockupWidth - 20 - width, 34), new Vector2(width, 24) * K, Panel, Gold, 1.2f * K, L));
        draw.EmitRaw(ViewCanvas.Text((MockupWidth - 20 - width + 14) * K, 50.5f * K, _label.Text, Gold, 11.5f * K, L, style: GizmoTextStyle.HaloBold));
    }

    private void DrawAmmoMode(IDebugDrawBuilder draw, EntityRepository w, Entity man, in WeaponState ws)
    {
        const float bx = MockupWidth - 160, by = MockupHeight - 70;
        draw.EmitRaw(ViewCanvas.Rect(P(bx, by), new Vector2(140, 50) * K, Panel, Rim, 0.8f * K, L));
        draw.EmitRaw(ViewCanvas.Text((bx + 10) * K, (by + 20) * K, RdsLabel, Label, 10.5f * K, L));
        draw.EmitRaw(ViewCanvas.Text((bx + 44) * K, (by + 21) * K, RoundsText(ws.MagazineRounds), Gold, 15f * K, L, style: GizmoTextStyle.HaloBold));
        draw.EmitRaw(ViewCanvas.Text((bx + 72) * K, (by + 21) * K, MagsText(ws), White, 11f * K, L));
        draw.EmitRaw(ViewCanvas.Text((bx + 10) * K, (by + 40) * K, ModeLabel, Label, 10.5f * K, L));
        ModeOf(w, man, out var mode, out var colour);
        draw.EmitRaw(ViewCanvas.Text((bx + 52) * K, (by + 41) * K, mode, colour, 12.5f * K, L, style: GizmoTextStyle.HaloBold));
    }

    private static void ModeOf(EntityRepository w, Entity man, out GText text, out Rgba32 colour)
    {
        var device = RifleDevices.Of(w, man);
        if (!device.IsNull)
        {
            byte m = w.GetComponentRO<WeaponDeviceAim>(device).Mode;
            m = m < RifleModes.Length ? m : (byte)0;
            text = RifleModes[m]; colour = m == Fdp.Toolkit.Behavior.Devices.RifleModes.Single ? Good : m == Fdp.Toolkit.Behavior.Devices.RifleModes.Auto ? Red : Warn;
            return;
        }
        bool lockMode = w.IsComponentTypeRegistered<OperatorInput>() && w.HasComponent<OperatorInput>(man) && w.GetComponentRO<OperatorInput>(man).FirePref == 2;
        text = lockMode ? LockMode : SightMode; colour = Good;
    }

    private GText RoundsText(int rounds)
    {
        int n = Math.Clamp(rounds, 0, 99999);
        if (_rounds.Set && _rounds.Key == n) return _rounds.Text;
        Span<char> s = stackalloc char[8];
        if (!n.TryFormat(s, out int len, default, CultureInfo.InvariantCulture)) len = 0;
        _rounds = new Cached { Key = n, Set = true, Text = new GText(s[..len]) };
        return _rounds.Text;
    }

    /// <summary>"/ n mag" — the magazines left after the one in the weapon.</summary>
    private GText MagsText(in WeaponState ws)
    {
        int left = ws.MagazineSize > 0 ? Math.Max(0, (ws.Ammo - ws.MagazineRounds + ws.MagazineSize - 1) / ws.MagazineSize) : 0;
        left = Math.Clamp(left, 0, 999);
        if (_mags.Set && _mags.Key == left) return _mags.Text;
        Span<char> s = stackalloc char[16];
        "/ ".AsSpan().CopyTo(s); int len = 2;
        if (!left.TryFormat(s[len..], out int n, default, CultureInfo.InvariantCulture)) n = 0;
        len += n; " mag".AsSpan().CopyTo(s[len..]); len += 4;
        _mags = new Cached { Key = left, Set = true, Text = new GText(s[..len]) };
        return _mags.Text;
    }
}
