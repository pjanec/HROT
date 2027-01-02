using Fdp.Core;
using Fdp.Toolkit.Perception.Modules;
using Hrot.SimHost.Modules;
using Xunit;

namespace Hrot.SimHost.Tests;

/// <summary>
/// <b><c>B3</c> — the point of splitting the resource out: two capabilities, ONE allocation.</b>
///
/// <para>This is the rail the whole split exists for, and it needs both assemblies:
/// <c>PerceptionGridProvider</c> is in <c>Fdp.Toolkits</c> and <c>EqsModule</c> (which owns the perception grid since
/// <c>CE-3038</c>; <c>CognitiveSpatialModule</c> was deleted) is in <c>Hrot.SimHost</c>. A node whose role union selects both perception capabilities used to allocate a
/// persistent <c>SpatialHashGrid</c> twice — the memory-owning form of the double-registration hazard
/// <c>[SingleInstance]</c> catches on the system axis.</para>
/// </summary>
public sealed class PerceptionGridSharingTests
{
    [Fact]
    public void TwoCapabilitiesHandedOneProviderShareOneAllocation()
    {
        using var world    = new EntityRepository();
        var provider = new PerceptionGridProvider();

        // ⭐ CE-3052 — EqsModule is the only grid capability left (the toolkit's AutonomousPerceptionModule is retired);
        //   two borrowers still prove the rule: the provider frees, a borrower never does.
        var cognitive  = new EqsModule(provider, terrainSource: null);
        var autonomous = new EqsModule(provider, terrainSource: null);

        // Disposing both capabilities must be safe and must not free the borrowed grid: it belongs to the
        // provider, which is disposed by its owner afterwards. ⚠ "The memory is still live" cannot be
        // asserted directly — SpatialHashGrid is a struct and every read of Grid is a copy sharing the same
        // pointers — so what this pins is that two borrowers plus the owner produce exactly ONE free, with
        // no allocator complaint. A borrower that wrongly freed the grid would make the owner's Dispose a
        // double free.
        cognitive.Dispose();
        autonomous.Dispose();
        provider.Dispose();
    }

    /// <summary>
    /// And the pre-B3 shape still works: with no provider the capability owns its own grid and frees it,
    /// so every existing host and test is unaffected by the split.
    /// </summary>
    [Fact]
    public void AnEqsModuleWithNoProviderStillOwnsAndFreesItsOwnGrid()
    {
        using var world = new EntityRepository();

        var module = new EqsModule();
        module.Dispose();
        module.Dispose();   // idempotent
    }

    /// <summary>
    /// ⭐ CE-3018 — the factory every terrain host uses (SimHost, editor ≡ CGF, Stride) composes a perception grid that
    /// FOLLOWS the resident terrain. A module built with the bare constructor does not — that is the silent default
    /// the factory exists to remove (`AX-012`).
    /// </summary>
    [Fact]
    public void TheTerrainHostFactory_ComposesAGridThatFollowsTheTerrain_CE3018()
    {
        using var world = new EntityRepository();
        using var module = EqsModule.ForTerrainHost(world);
        Assert.True(module.FollowsTerrain);
        using var bare = new EqsModule();
        Assert.False(bare.FollowsTerrain);
    }

    /// <summary>
    /// ⭐ CE-13486 (docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §17.3c) — the eyes and the thermal sight of a host read its LIVE TKB: the solver's snapshot has none, so a buffalo that had
    /// calmed down was seen by nobody. 🔴 Red-proof: the TKB not passed in <c>ForTerrainHost</c> ⇒ null.
    /// </summary>
    [Fact]
    public void TheTerrainHostFactory_HandsTheSensorsTheLiveTkb_CE13486()
    {
        using var world = new EntityRepository();
        using var module = EqsModule.ForTerrainHost(world);
        var db = new Fdp.Toolkit.Tkb.TkbDatabase();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
        var registry = (Fdp.Toolkit.Spatial.Eqs.EqsTemplateRegistry)Fdp.Toolkit.Spatial.Eqs.EqsTemplateRegistry.InstallDefault(world);
        foreach (uint id in new[] { Fdp.Toolkit.Perception.Sensors.VisualPerception.BlueprintId, Fdp.Toolkit.Perception.Sensors.ThermalPerception.BlueprintId })
        {
            Assert.True(registry.TryGetTemplate(id, out var template));
            Assert.Same(db, Assert.IsType<Fdp.Toolkit.Perception.Sensors.VisualSensorGenerator>(template.Generator).Tkb);
        }
    }
}
