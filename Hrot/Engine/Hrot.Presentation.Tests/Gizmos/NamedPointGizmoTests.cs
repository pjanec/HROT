using System;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Fdp.Toolkit.Replication.Components;
using Hrot.Map.Common;
using Hrot.ScenarioEditor.Gizmos;
using Xunit;

namespace Hrot.Presentation.Tests.Gizmos;

/// <summary>
/// ⭐ U-25 / S4 (docs/UX/DESIGN_Initial_State.md §4.3) — a named <b>Point</b> (8816) on the map: a diamond (4 lines), its name, a clickable pick box; an ORIENTED
/// point adds its heading tick; any other TKB type draws nothing. 🔴 Red-proof (compiles): the type check against <c>TkbEntityTypes.DeployRole</c> ⇒ nothing drawn ⇒ red.
/// </summary>
public sealed class NamedPointGizmoTests : IDisposable
{
    private readonly EntityRepository _repo = new();

    public NamedPointGizmoTests()
    {
        _repo.RegisterComponent<SimTransform>(); _repo.RegisterComponent<NetworkIdentity>();
        _repo.RegisterComponent<TkbIdentity>(); _repo.RegisterComponent<EntityInfo>();
    }

    public void Dispose() => _repo.Dispose();

    private Entity Point(long type, WorldRotation rotation, int net)
    {
        var e = _repo.CreateEntity();
        _repo.AddComponent(e, new TkbIdentity { TkbType = (TkbTypeId)type });
        _repo.AddComponent(e, new SimTransform { Position = new WorldPoint(100, 200, 0), Rotation = rotation });
        _repo.AddComponent(e, new NetworkIdentity(net));
        _repo.AddComponent(e, new EntityInfo { Name = new FixedString64("LZ Alpha") });
        return e;
    }

    [Fact]
    public void U25_ANamedPoint_DrawsADiamondItsNameAndAPickBox_AnOrientedOneItsHeading()
    {
        var gizmo = new NamedPointGizmo();
        var plain = Point(TkbEntityTypes.Point, WorldRotation.Identity, 41);
        var buffer = new DebugPrimitiveBuffer();
        gizmo.Draw(_repo, plain, buffer);
        var prims = buffer.GetFrame().ToArray();
        Assert.Equal(4, prims.Count(p => p.Shape == DebugPrimitiveShape.Line));   // the diamond, no heading
        Assert.Single(prims, p => p.Shape == DebugPrimitiveShape.Text);
        Assert.Single(prims, p => DebugPrimitiveBuffer.IsPickTarget(p) && p.BoxAnchorId == 41);

        var oriented = Point(TkbEntityTypes.Point, WorldRotation.FromHeadingDeg(45f), 42);
        var b2 = new DebugPrimitiveBuffer();
        gizmo.Draw(_repo, oriented, b2);
        Assert.Equal(5, b2.GetFrame().ToArray().Count(p => p.Shape == DebugPrimitiveShape.Line));   // + the heading tick

        var other = Point(TkbEntityTypes.DeployRole, WorldRotation.Identity, 43);
        var b3 = new DebugPrimitiveBuffer();
        gizmo.Draw(_repo, other, b3);
        Assert.Empty(b3.GetFrame().ToArray());
    }

    /// <summary>⭐ U-25 acceptance — <i>"a rule's point picked from LZ Alpha resolves"</i>: a location pick that lands on a named Point stores the POINT
    /// (its position, its GUID — the chip's exact form, resolved once, SR-130); a pick elsewhere stays coordinates. 🔴 Red-proof (compiles): the broker's
    /// snap returning the coordinates always ⇒ red.</summary>
    [Fact]
    public void U25_ALocationPickOnANamedPoint_StoresThePointsReference()
    {
        _repo.RegisterComponent<Fdp.Toolkit.Scenario.EntityGuid>();
        var g = Guid.NewGuid();
        var lz = Point(TkbEntityTypes.Point, WorldRotation.Identity, 41);
        _repo.AddComponent(lz, new Fdp.Toolkit.Scenario.EntityGuid(g));
        var svc = new PointsAt(41);
        var broker = new Hrot.Presentation.Facades.MapPickBroker(svc) { References = new Fdp.Toolkit.Scenario.LiveRefScope(_repo) };

        var onIt = broker.SnapToNamedPoint(new WorldPoint(101, 199, 0));
        Assert.Equal(Fdp.Core.RefSpec.ByExact(g), onIt.Spec);
        Assert.Equal(100f, onIt.Local.X); Assert.Equal(200f, onIt.Local.Y);   // the POINT's position, not the click's

        svc.Net = -1;   // nothing named under the click
        var elsewhere = broker.SnapToNamedPoint(new WorldPoint(500, 500, 0));
        Assert.True(elsewhere.Spec.IsNone);
        Assert.Equal(500f, elsewhere.Local.X);
    }

    /// <summary>⭐ CE-15019 (found walking tutorial T67) — a click on the 2-D map (Z 0) where the land lies higher picks the place ON the ground, not a point inside the hill; a lower ground (a sea bed) and a
    /// 3-D hit above it are left as picked. 🔴 Red-proof (compiles): the broker returning the click as it is ⇒ red.</summary>
    [Fact]
    public void CE15019_APickedPlaceIsNeverUnderTheGround()
    {
        var land = new float[] { 5f, 5f, 5f, 5f, 5f, 5f, 5f, 5f, 5f };
        _repo.SetSingletonManaged(new Fdp.Toolkit.Terrain.TerrainWorld { Name = "t", BoundsMin = new Vector2(0), BoundsMax = new Vector2(200), Height = new Fdp.Toolkit.Terrain.TerrainHeightGrid(new Vector2(0), 100f, 3, 3, land) });
        var broker = new Hrot.Presentation.Facades.MapPickBroker(new PointsAt(-1)) { References = new Fdp.Toolkit.Scenario.LiveRefScope(_repo) };

        Assert.Equal(new Vector3(50, 60, 5), (Vector3)broker.SnapToNamedPoint(new WorldPoint(50, 60, 0)).Local);
        Assert.Equal(new Vector3(50, 60, 12), (Vector3)broker.SnapToNamedPoint(new WorldPoint(50, 60, 12)).Local);
    }

    /// <summary>⭐ U-25 / S4 — a location pick offers <i>List…</i> with the scenario's named POINTS: the list is narrowed to TKB 8816 (the <c>tkb:8816</c> preset — a unit and a deploy role are not offered), and choosing one comes back through
    /// <c>TryConsumeLocationPick</c> as the SAME <c>PointLink</c> (the point's position + its GUID) a map click on it gives (<c>SnapToNamedPoint</c>); a choice that is not in the world is not consumed.
    /// 🔴 Red-proof (compiles): the broker not consuming a listed choice as a location ⇒ red.</summary>
    [Fact]
    public void U25_ChoosingANamedPointFromTheList_GivesThePointLinkAClickGives()
    {
        _repo.RegisterComponent<Fdp.Toolkit.Scenario.EntityGuid>();
        var g = Guid.NewGuid();
        var lz = Point(TkbEntityTypes.Point, WorldRotation.Identity, 41);
        _repo.AddComponent(lz, new Fdp.Toolkit.Scenario.EntityGuid(g));
        Point(TkbEntityTypes.DeployRole, WorldRotation.Identity, 43);   // a role, not a point

        var entries = Hrot.Presentation.Orders.EntityListSource.Entries(_repo, new[] { Fdp.Presentation.Editing.IMapPickContext.NamedPointsPreset });
        Assert.Equal(new object?[] { 41 }, entries.Select(e => e.Tag).ToArray());   // only the named Point

        var broker = new Hrot.Presentation.Facades.MapPickBroker(new PointsAt(41)) { References = new Fdp.Toolkit.Scenario.LiveRefScope(_repo) };
        string[]? asked = null; int choose = 41;
        broker.EntityList = (presets, chosen) => { asked = presets; chosen(new[] { choose }); return true; };
        Assert.True(broker.CanListEntities);

        broker.RequestEntityListPick("$.at", new[] { Fdp.Presentation.Editing.IMapPickContext.NamedPointsPreset });
        Assert.Equal(new[] { "tkb:8816" }, asked);
        Assert.False(broker.TryConsumeLocationPick("$.other", out _));   // another field's path is untouched
        Assert.True(broker.TryConsumeLocationPick("$.at", out var listed));
        var clicked = broker.SnapToNamedPoint(new WorldPoint(101, 199, 0));
        Assert.Equal(Fdp.Core.RefSpec.ByExact(g), listed.Spec);
        Assert.Equal(clicked.Spec, listed.Spec);
        Assert.Equal(clicked.Local.X, listed.Local.X); Assert.Equal(clicked.Local.Y, listed.Local.Y);   // the SAME PointLink as a click on it
        Assert.False(broker.TryConsumeLocationPick("$.at", out _));      // consumed once

        choose = 77;   // an entity the world does not have
        broker.RequestEntityListPick("$.at", null);
        Assert.False(broker.TryConsumeLocationPick("$.at", out _));
    }

    private sealed class PointsAt : Hrot.UI.Common.Facades.IMapPickService
    {
        public int Net;
        public PointsAt(int net) => Net = net;
        public int NamedPointAt(System.Numerics.Vector2 worldXY) => Net;
        public System.Threading.Tasks.Task<Hrot.Core.Mission.GeoPoint> PickLocationAsync(System.Threading.CancellationToken ct = default) => throw new NotSupportedException();
        public System.Threading.Tasks.Task<int> PickEntityAsync(string[]? filterPresets = null, System.Threading.CancellationToken ct = default) => throw new NotSupportedException();
        public System.Threading.Tasks.Task<System.Collections.Generic.IReadOnlyList<int>> PickAreaEntitiesAsync(string[]? filterPresets = null, System.Threading.CancellationToken ct = default) => throw new NotSupportedException();
    }
}
