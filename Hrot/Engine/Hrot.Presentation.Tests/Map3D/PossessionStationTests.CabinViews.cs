using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Possession;
using Hrot.UI.Common.Map3D;
using Xunit;

namespace Hrot.Presentation.Tests.Map3D;

public sealed partial class PossessionStationTests
{
    /// <summary>
    /// ⭐ <c>CE-4751</c> (devices §3v-C SV-4 / SV-5) — a cabin position's two displays on the STATION's state: <c>CabinViews.Own</c> is the device its seat operates, labelled as the view source and at the device's pose; with NO vehicle under
    /// the man the SHARED display does not resolve (<c>Shared</c> false), so the toggle refuses and the station's source stays what it was (the own device). A station with no <c>CabinDisplaySource</c> has no shared display at all.
    /// The full path (vehicle, TKB seat, hull turn) is judged by <c>tr-cabin-shared-view</c> / <c>tr-cabin-own-monitor</c>. 🔴 Red-proof (compiles): <c>ToggleSharedView</c> flipping without checking the pose ⇒ the toggle row red.
    /// </summary>
    [Fact]
    public void CE4751_TheOwnDisplay_IsTheOperatedDevice_AndTheSharedOneNeedsAVehicle()
    {
        var (w, _, map) = World();
        using (w)
        {
            w.RegisterComponent<Hrot.Common.CabinPosition>();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Devices.DeviceInfo>();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Devices.DevicePose>();
            w.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            var own = StationId.Of((NodeId)3, 1);
            var device = w.CreateEntity();
            w.AddComponent(device, new SimTransform { Position = new Vector3(100f, 50f, 1.5f), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 0.5f) });
            w.AddComponent(device, new Fdp.Toolkit.Behavior.Devices.DeviceInfo { DeviceType = 650, Behavior = new FixedString64(Hrot.Map.Definitions.Behavior.BehaviorNames.DeviceBinoculars) });
            w.AddComponent(device, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 7001 });
            w.AddComponent(device, new PossessedBy { StationNodeId = own, Mode = PossessionMode.Operated, Epoch = 1 });
            w.AddComponent(device, new Fdp.Toolkit.Behavior.Devices.DevicePose { Orientation = Quaternion.Identity, FovDegrees = 40f });
            map.Register(7001, device);
            var man = w.CreateEntity();
            w.AddComponent(man, new SimTransform { Position = new Vector3(104f, 50f, 1.2f), Rotation = Quaternion.Identity });
            w.AddComponent(man, new Hrot.Common.CabinPosition { Station = own });
            map.Register(601, man);

            Assert.True(CabinViews.Own(w, own, out var pose));
            Assert.Equal(("BINOCULARS", device), (pose.Label, pose.Device));
            Assert.Equal(new Vector3(100f, 50f, 1.5f).X, pose.Position.X, 3);
            Assert.False(CabinViews.Own(w, StationId.Of((NodeId)3, 2), out _));                       // another position: none
            Assert.False(CabinViews.Shared(w, own, "Commander", "hatch", out _));                     // the man is in no vehicle
            Assert.Equal(man, CabinViews.ManOf(w, own)); Assert.True(CabinViews.ManOf(w, StationId.Of((NodeId)3, 2)).IsNull);

            var (_, sw, _) = Map();
            var station = new PossessionStation(sw, () => w) { OwnStation = () => own };
            Assert.False(station.ToggleSharedView());                                                  // no CabinDisplaySource: no shared display
            station.CabinDisplaySource = (_, _) => ("Commander", "hatch");
            Assert.False(station.ToggleSharedView());                                                  // a source, but no vehicle: nothing to show
            Assert.False(station.CabinSharedOn);
            Assert.False(station.Source.Kind == ViewSourceKind.VehicleSeat);
        }
    }
}
