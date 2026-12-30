using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Replication.Components;
using Hrot.Map.Common;
using Hrot.Map.Definitions.Tkb;
using Hrot.Presentation.Forms;
using Xunit;

namespace Hrot.Presentation.Tests.Forms;

/// <summary>⭐ <c>CE-15017</c> (found walking tutorial T69) — an aircraft's height above the ground is set on its Unit page; its place on the map stays, and nothing that is not an aircraft shows the row.
/// 🔴 Red-proof (compiles): <c>FlightHeight.Set</c> writing the metres as X ⇒ red.</summary>
public sealed class FlightHeightTests
{
    [Fact]
    public void CE15017_AnAircraftsHeightIsSet_ItsPlaceStays_AndASoldierHasNoSuchRow()
    {
        using var w = new EntityRepository();
        Hrot.Map.Common.HrotSharedComponentRegistry.RegisterAll(w);
        var heli = Make(w, 101, Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft, 30f);
        var man = Make(w, 102, Fdp.Toolkit.Tkb.Domain.LocomotionClass.Pedestrian, 0f);
        // the ground is 5 m up all over: the row counts from the ground, never from 0
        var land = new float[] { 5f, 5f, 5f, 5f, 5f, 5f, 5f, 5f, 5f };
        w.SetSingletonManaged(new Fdp.Toolkit.Terrain.TerrainWorld { Name = "t", BoundsMin = new Vector2(0), BoundsMax = new Vector2(600), Height = new Fdp.Toolkit.Terrain.TerrainHeightGrid(new Vector2(0), 300f, 3, 3, land) });
        w.Tick();
        HrotForms.EnsureRegistered();
        var row = HrotForms.Unit.Fields.Single(f => f.Label == "Height");

        Assert.False(row.Has!(w, man));
        Assert.True(row.Has!(w, heli));
        Assert.Equal(25, row.ReadNumber!(w, heli));
        Assert.Null(row.Apply!(w, heli, 4000, null));
        w.Bus.SwapBuffers();
        var sent = Assert.Single(w.Bus.ReadManaged<Fdp.Toolkit.Replication.Events.UpdateEntityAttributeCommand>().ToArray());   // no write handlers in this bare world: the ask goes to the owner, one change and only this
        Assert.Equal(101, sent.NetworkId);
        var change = Assert.Single(sent.AttributeChanges!);
        Assert.Equal((Fdp.Toolkit.Replication.Patching.AttributeIds.PositionZ, 4005.0), (change.AttributeId, change.Value.DoubleValue));
        Assert.NotNull(row.Apply!(w, heli, -5, null));
    }

    private static Entity Make(EntityRepository w, int nid, Fdp.Toolkit.Tkb.Domain.LocomotionClass cls, float z)
    {
        var e = w.CreateEntity();
        w.AddComponent(e, new SimTransform { Position = new Vector3(60, 450, z), Rotation = Quaternion.Identity });
        w.AddComponent(e, new NetworkIdentity(nid));
        w.AddComponent(e, new Fdp.Toolkit.Motion.Locomotion { Class = cls });
        return e;
    }
}
