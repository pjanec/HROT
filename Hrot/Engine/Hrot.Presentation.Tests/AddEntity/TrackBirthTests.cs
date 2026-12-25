using System.Collections.Generic;
using System.Numerics;
using Fdp.Toolkit.Tkb;
using Hrot.Map.Common;
using Hrot.Map.Definitions.Tkb;
using Hrot.UI.Common.AddEntity;
using Xunit;

namespace Hrot.Presentation.Tests.AddEntity;

/// <summary>
/// ⭐ <c>CE-6623</c> (docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.13 TE-3; found walking T17) — a placed TRAIN car is born with its route: two
/// stations, its origin and <see cref="TrackBirth.DefaultRouteM"/> along its heading (offsets from the origin — the frame Edit Shape and the track both read); a LIFT car gets none
/// (its stops are found); a route already given is kept. 🔴 Red-proof (compiles): the second point's sin/cos swapped ⇒ an east-facing car's route points north ⇒ red.
/// </summary>
public sealed class TrackBirthTests
{
    private static TkbDatabase Tkb() { var db = new TkbDatabase(); NedTkbCatalog.RegisterAll(db); return db; }

    [Fact]
    public void CE6623_ATrainCar_IsBornWithTwoStationsAlongItsHeading_ALiftCarWithNone()
    {
        var db = Tkb();
        var east = Quaternion.Identity;                                                             // yaw 0 = +X
        var comps = new List<object>();
        TrackBirth.BornWith(db, TkbEntityTypes.TrainCar, east, comps);
        var route = Assert.IsType<Hrot.Map.Common.Components.EditablePolyline>(Assert.Single(comps));
        Assert.Equal(2, route.Points.Count);
        Assert.Equal(Vector2.Zero, route.Points[0]);
        Assert.Equal(TrackBirth.DefaultRouteM, route.Points[1].X, 3);
        Assert.Equal(0f, route.Points[1].Y, 3);

        var north = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, System.MathF.PI / 2f);         // yaw 90° = +Y
        comps.Clear();
        TrackBirth.BornWith(db, TkbEntityTypes.TrainCar, north, comps);
        var r2 = (Hrot.Map.Common.Components.EditablePolyline)comps[0];
        Assert.Equal(0f, r2.Points[1].X, 3);
        Assert.Equal(TrackBirth.DefaultRouteM, r2.Points[1].Y, 3);

        TrackBirth.BornWith(db, TkbEntityTypes.TrainCar, north, comps);
        Assert.Single(comps);                                                                       // never twice

        comps.Clear();
        TrackBirth.BornWith(db, TkbEntityTypes.LiftCar, east, comps);
        Assert.Empty(comps);
    }
}
