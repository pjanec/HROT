using System;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Reflection;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Possession;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Fdp.Toolkit.Diagnostics.Gizmos.Systems;
using Fdp.Toolkit.Replication.Components;
using Hrot.UI.Common.Map3D;
using Xunit;

namespace Hrot.Presentation.Tests.Map3D;

/// <summary>
/// ⭐⭐ B-5 (CE-4786; DESIGN_Simulated_Devices §3v-B S8-3 / S8-6) — the weapon-sight and cockpit HUD projectors through the production path (<see cref="StatelessGizmoRegistry"/> + <see cref="StatelessGizmoSystem"/>): a possessed man's
/// weapon publishes its sight run scoped to ITS network id (iron: the aperture ring and the front post; a scope: the black surround and the duplex crosshair) with the source label, RDS / mags / MODE; a possessed jet publishes the cockpit run (the g tag);
/// ⭐ 0 B per steady frame for both; every number invariant under cs-CZ.
/// 🔴 Red-proof (compiles): <c>RoundsText</c> rebuilt every frame (the cache dropped) ⇒ <see cref="B5_TheSightRun_AllocatesNothing_InASteadyFrame"/> goes red.
/// </summary>
public sealed class SightHudProjectorTests : IDisposable
{
    private const int NetId = 5151;
    private readonly EntityRepository _w = new();
    private readonly DebugPrimitiveBuffer _buf = new(4096);
    private readonly StatelessGizmoSystem _sys;
    private readonly Entity _man;

    public SightHudProjectorTests()
    {
        _w.RegisterComponent<SimTransform>();
        _w.RegisterComponent<PossessedBy>();
        _w.RegisterComponent<NetworkIdentity>();
        _w.RegisterComponent<WeaponState>();
        _w.RegisterComponent<TkbIdentity>();
        _w.SetSingleton(new GlobalTime { DeltaTime = 1f / 60f, TotalTime = 100 });
        var db = new Fdp.Toolkit.Tkb.TkbDatabase();
        var iron = new Fdp.Interfaces.TkbTemplate("Iron rifle", 4801);
        iron.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts = { new Fdp.Toolkit.Tkb.Domain.WeaponMountDto { Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.SmallArms, TurretIndex = -1 } } });
        var scoped = new Fdp.Interfaces.TkbTemplate("Scoped rifle", 4802);
        scoped.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts = { new Fdp.Toolkit.Tkb.Domain.WeaponMountDto { Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.SmallArms, TurretIndex = -1, ScopeMagnification = 4f, ScopeFovDegrees = 8f } } });
        db.Register(iron); db.Register(scoped);
        _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
        var registry = new StatelessGizmoRegistry();
        var attr = typeof(WeaponSightHudProjector).GetCustomAttribute<GizmoProjectorAttribute>()!;
        registry.Register(new WeaponSightHudProjector(), attr.RequiredComponents);
        var cattr = typeof(CockpitHudProjector).GetCustomAttribute<GizmoProjectorAttribute>()!;
        registry.Register(new CockpitHudProjector(), cattr.RequiredComponents);
        _sys = new StatelessGizmoSystem(registry, _buf);

        _man = _w.CreateEntity();
        _w.AddComponent(_man, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
        _w.AddComponent(_man, new NetworkIdentity { Value = NetId });
        _w.AddComponent(_man, new PossessedBy { StationNodeId = (StationId)5, Mode = PossessionMode.Fps, Epoch = 1 });
        _w.AddComponent(_man, new WeaponState { Ammo = 37, MaxAmmo = 90, MagazineRounds = 12, MagazineSize = 30 });
        _w.AddComponent(_man, new TkbIdentity { TkbType = (TkbTypeId)4801 });
    }

    public void Dispose() => _w.Dispose();

    private DebugPrimitive[] Frame()
    {
        _buf.EndFrame(0f);
        _sys.Execute(_w, 0f);
        var frame = _buf.GetFrame();
        for (int i = 0; i < frame.Length; i++)
            if (HudScopes.IsScope(in frame[i]))
            {
                Assert.Equal(NetId, frame[i].HudScopeSource);
                return frame.Slice(i + 1, frame[i].HudScopeCount).ToArray();
            }
        return Array.Empty<DebugPrimitive>();
    }

    private static string[] Texts(DebugPrimitive[] run) => run.Where(p => p.Shape == DebugPrimitiveShape.Text).Select(p => p.TextContent.ToString()).ToArray();

    [Fact]
    public void B5_AnIronRifle_PublishesItsSightRun_ScopedToTheWeaponsNetworkId()
    {
        var texts = Texts(Frame());
        Assert.Contains(texts, t => t.StartsWith("SIGHT: ") && t.EndsWith(" IRON"));
        Assert.Contains("RDS", texts);
        Assert.Contains("12", texts);
        Assert.Contains("MODE", texts);
        Assert.Contains("SIGHT", texts);          // the sight fire preference (no rifle device operated)
        Assert.DoesNotContain(texts, t => t.Contains("SCOPE"));
    }

    [Fact]
    public void B5_AScopedRifle_ShowsTheScopeLabel_AndMoreReticlePrimitivesThanIron()
    {
        int iron = Frame().Length;
        _w.SetComponent(_man, new TkbIdentity { TkbType = (TkbTypeId)4802 });
        var run = Frame();
        Assert.Contains(Texts(run), t => t.StartsWith("SIGHT: ") && t.Contains("SCOPE 4x"));
        Assert.True(run.Length > iron, $"the scope's circle and duplex cross add primitives ({run.Length} vs {iron})");
    }

    [Fact]
    public void B5_AManNobodyPossesses_PublishesNoSightRun()
    {
        _w.SetComponent(_man, new PossessedBy { StationNodeId = (StationId)5, Mode = PossessionMode.None, Epoch = 1 });
        Assert.Empty(Frame());
    }

    [Fact]
    public void B5_TheSightRun_AllocatesNothing_InASteadyFrame()
    {
        for (int i = 0; i < 300; i++) Frame();   // warm
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 30; i++) { _buf.EndFrame(0f); _sys.Execute(_w, 0f); }
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [Fact]
    public void B5_TheSightRun_IsLanguageNeutral_UnderCsCz()
    {
        var before = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo("cs-CZ");
        try
        {
            _w.SetComponent(_man, new TkbIdentity { TkbType = (TkbTypeId)4802 });
            var texts = Texts(Frame());
            Assert.DoesNotContain(texts, t => t.Contains(','));
        }
        finally { CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = before; }
    }

    /// <summary>⭐ B-5 (S8-6) — a possessed F-16 publishes the cockpit run (the g tag) under its network id, and a steady cockpit frame allocates nothing.</summary>
    [Fact]
    public void B5_APossessedFighter_PublishesTheCockpitRun_AllocatingNothing()
    {
        using var w = new EntityRepository();
        Hrot.Map.Common.HrotSharedComponentRegistry.RegisterAll(w);
        w.RegisterComponent<SimTransform>(); w.RegisterComponent<TkbIdentity>(); w.RegisterComponent<PossessedBy>(); w.RegisterComponent<NetworkIdentity>();
        w.SetSingleton(new GlobalTime { DeltaTime = 1f / 60f, TotalTime = 100 });
        w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(Hrot.Map.Common.HrotEnvironment.CreateTkb());
        var jet = w.CreateEntity();
        w.AddComponent(jet, new SimTransform { Position = new Vector3(0f, 0f, 2000f), Rotation = Quaternion.Identity });
        w.AddComponent(jet, new TkbIdentity { TkbType = (TkbTypeId)Hrot.Map.Common.TkbEntityTypes.Jet_F16 });
        w.AddComponent(jet, new NetworkIdentity { Value = NetId });
        w.AddComponent(jet, new PossessedBy { StationNodeId = (StationId)5, Mode = PossessionMode.Fps, Epoch = 1 });
        var buf = new DebugPrimitiveBuffer(4096);
        var registry = new StatelessGizmoRegistry();
        registry.Register(new CockpitHudProjector(), typeof(CockpitHudProjector).GetCustomAttribute<GizmoProjectorAttribute>()!.RequiredComponents);
        var sys = new StatelessGizmoSystem(registry, buf);
        DebugPrimitive[] Run()
        {
            buf.EndFrame(0f); sys.Execute(w, 0f);
            var f = buf.GetFrame();
            for (int k = 0; k < f.Length; k++) if (HudScopes.IsScope(in f[k])) { Assert.Equal(NetId, f[k].HudScopeSource); return f.Slice(k + 1, f[k].HudScopeCount).ToArray(); }
            return Array.Empty<DebugPrimitive>();
        }
        Assert.Contains(Texts(Run()), t => t.StartsWith("G  "));
        for (int k = 0; k < 300; k++) Run();
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int k = 0; k < 30; k++) { buf.EndFrame(0f); sys.Execute(w, 0f); }
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }
}
