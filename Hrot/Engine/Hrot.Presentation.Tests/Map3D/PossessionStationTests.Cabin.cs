using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Possession;
using Fdp.Toolkit.Input;
using Hrot.UI.Common.Map3D;
using Xunit;

namespace Hrot.Presentation.Tests.Map3D;

public sealed partial class PossessionStationTests
{
    /// <summary>
    /// ⭐⭐ <c>CE-4771</c> (DESIGN_Scenario_Regression.md §16 part ②, option A, user-approved `2026-11-30`; training stations TST-10) — the interactive station at a training CABIN seat: it holds
    /// NO body, and the man whose seat names this station (<c>CabinPosition</c>) is OPERATED — the station's own id (<c>OwnStation</c>) through the ONE rule (<c>OperatedDevices.StationOf</c>) lists
    /// ITS device and not another station's, binds it at once, and B / the panel / the device frames go out through the same driver code — ⛔ with NO body frame. Esc goes back to the
    /// map and the seat is not re-entered until it stops naming this station. No own station (a replay host) ⇒ nothing is operated.
    /// 🔴 Red-proof (compiles): <c>RefreshSources</c> back to the body's station only ⇒ the cabin device is never listed ⇒ red.
    /// </summary>
    [Fact]
    public void CE4771_NoBody_TheCabinSeatsOwnDevice_IsListedBoundAndDriven_AnotherStationsIsNot_AndNoBodyFrameGoesOut()
    {
        var (w, unit, map) = World();
        using (w)
        {
            w.RegisterComponent<Hrot.Common.CabinPosition>();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Devices.DeviceInfo>();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Devices.DevicePose>();
            w.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            w.Bus.Register<Fdp.Toolkit.Behavior.Devices.DeviceInputEvent>();
            w.Bus.Register<OperatorControlFrameEvent>();
            var probe = new DeviceInputProbe();
            var own = StationId.Of((NodeId)3, 1);
            var other = StationId.Of((NodeId)3, 2);
            Entity Device(int netId, StationId station)
            {
                var d = w.CreateEntity();
                w.AddComponent(d, new SimTransform { Position = new Vector3(100f, 50f, 1.5f), Rotation = Quaternion.Identity });
                w.AddComponent(d, new Fdp.Toolkit.Behavior.Devices.DeviceInfo { DeviceType = 650, Behavior = new FixedString64(Hrot.Map.Definitions.Behavior.BehaviorNames.DeviceBinoculars) });
                w.AddComponent(d, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = netId });
                w.AddComponent(d, new PossessedBy { StationNodeId = station, Mode = PossessionMode.Operated, Epoch = 1 });
                w.AddComponent(d, new Fdp.Toolkit.Behavior.Devices.DevicePose { Orientation = Quaternion.Identity, FovDegrees = 40f });
                map.Register(netId, d);
                return d;
            }
            var wheel = Device(7001, own);                 // the driver's seat device (DriverControls)
            var designator = Device(7002, other);          // the gunner position's — another station's
            var man = w.CreateEntity();                    // the trainee, seated, NOT possessed (TST-10)
            w.AddComponent(man, new SimTransform { Position = new Vector3(104f, 50f, 1.2f), Rotation = Quaternion.Identity });
            w.AddComponent(man, new Hrot.Common.CabinPosition { Station = own });
            map.Register(601, man);

            var (_, sw, _) = Map();
            var layer = new Fdp.Toolkit.Vis2D.Layers.DebugGizmoLayer(31, new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer(64), new FdpEventBus());
            var station = new PossessionStation(sw, () => w) { ViewLayer = layer, OverShoulder = false, OwnStation = () => own };
            (OperatorControlFrameEvent[] Body, Fdp.Toolkit.Behavior.Devices.DeviceInputEvent[] Devices) Frame(Input input)
            {
                station.Update(0.016f);
                sw.Camera3D.Update(0.016f);
                sw.Camera3D.HandleInput(input);
                w.Bus.SwapBuffers();
                return (w.Bus.Read<OperatorControlFrameEvent>().ToArray(), probe.Read(w));
            }

            var first = Frame(new Input());
            Assert.True(station.Operating, "no body held, his seat names this station: OPERATE-ONLY");
            Assert.False(station.Operating && unit == station.Unit);
            Assert.Equal(man, station.Unit);
            Assert.Equal(new[] { wheel }, station.ViewSources.ToArray());   // ⭐ its own station's device — not the designator
            Assert.Equal(wheel, station.BoundDevice);                       // bound at once
            Assert.Equal(7001, layer.BoundSource);
            Assert.IsType<FpsCameraDriver>(sw.Camera3D.Driver);
            var driverBefore = sw.Camera3D.Driver;
            var frame = Frame(new Input());
            Assert.Same(driverBefore, sw.Camera3D.Driver);                  // ⭐ one driver, kept frame to frame (🔴 found: the body branch's "released" Leave caught it every frame)
            Assert.Empty(frame.Body);                                       // ⛔ never a body frame
            Assert.Equal(0, station.FramesSent);
            Assert.Single(first.Devices);                                   // ⭐ its device's frame goes out (the encoder is sparse: sent when something changes — here Viewed)
            Assert.Equal(1, probe.Of(wheel).Viewed);
            Assert.Equal(0, probe.Of(designator).Viewed);
            Assert.True(((FpsCameraDriver)sw.Camera3D.Driver!).DeviceFramesSent > 0);

            // B: the plain eye, then the device again — the same cycle as the body path
            Input B() { var i = new Input(); i.Pressed.Add((int)Raylib_cs.KeyboardKey.B); return i; }
            Frame(B());
            Assert.True(station.BoundDevice.IsNull);
            Frame(new Input());
            Frame(B());
            Assert.Equal(wheel, station.BoundDevice);
            Assert.True(station.Operating);                                 // ⭐ the operate driver is kept frame to frame (never left and re-entered)

            // Esc: back to the map, and the seat is NOT re-entered while it still names this station
            var esc = new Input(); esc.Pressed.Add((int)Raylib_cs.KeyboardKey.Escape);
            var released = Frame(esc);
            Assert.Empty(released.Body);                                    // ⛔ no release order: nothing was possessed
            Assert.False(station.Operating);
            Frame(new Input());
            Assert.False(station.Operating);
            // the seat stops naming the station, then names it again ⇒ operated again
            w.RemoveComponent<Hrot.Common.CabinPosition>(man);
            Frame(new Input());
            w.AddComponent(man, new Hrot.Common.CabinPosition { Station = own });
            Frame(new Input());
            Assert.True(station.Operating);
            // his seat handed to ANOTHER station ⇒ this one lets him go
            w.SetComponent(man, new Hrot.Common.CabinPosition { Station = other });
            Frame(new Input());
            Assert.False(station.Operating);
            Assert.True(station.BoundDevice.IsNull);

            // a host with NO own station (a replay) operates nothing
            w.SetComponent(man, new Hrot.Common.CabinPosition { Station = own });
            var (_, sw2, _) = Map();
            var replay = new PossessionStation(sw2, () => w) { Keymap = new Keymap(), OverShoulder = false };
            replay.Update(0.016f);
            Assert.False(replay.Operating);
            Assert.Empty(replay.ViewSources.ToArray());
        }
    }

    /// <summary>⭐ <c>CE-4771</c> — WITH a body the station's devices are the body's station's, as before, whatever its own id says (the one rule: the same id with a body), and it is not
    /// operate-only. 🔴 Red-proof (compiles): the own id preferred over the body's ⇒ the body's device drops out ⇒ red.</summary>
    [Fact]
    public void CE4771_WithABody_TheSourcesAreTheBodysStations_AsBefore_EvenWithAnOwnStation()
    {
        var (w, unit, map) = World();
        using (w)
        {
            w.RegisterComponent<Hrot.Common.CabinPosition>();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Devices.DeviceInfo>();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Devices.DevicePose>();
            w.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            w.Bus.Register<Fdp.Toolkit.Behavior.Devices.DeviceInputEvent>();
            w.AddComponent(unit, new PossessedBy { StationNodeId = (StationId)0, Mode = PossessionMode.Fps, Epoch = 1 });
            var d = w.CreateEntity();
            w.AddComponent(d, new SimTransform { Position = new Vector3(100f, 50f, 1.5f), Rotation = Quaternion.Identity });
            w.AddComponent(d, new Fdp.Toolkit.Behavior.Devices.DeviceInfo { DeviceType = 78, Behavior = new FixedString64(Hrot.Map.Definitions.Behavior.BehaviorNames.DeviceBinoculars) });
            w.AddComponent(d, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 7001 });
            w.AddComponent(d, new PossessedBy { StationNodeId = (StationId)0, Mode = PossessionMode.Operated, Epoch = 1 });
            w.AddComponent(d, new Fdp.Toolkit.Behavior.Devices.DevicePose { Orientation = Quaternion.Identity, FovDegrees = 5f });
            map.Register(7001, d);
            var (_, sw, _) = Map();
            var station = new PossessionStation(sw, () => w) { Keymap = new Keymap(), OverShoulder = false, OwnStation = () => StationId.Of((NodeId)9, 4) };
            station.Update(0.016f);
            sw.Camera3D.Update(0.016f);
            Assert.True(station.InFps);
            Assert.False(station.Operating);
            Assert.Equal(unit, station.Unit);
            Assert.Equal(new[] { d }, station.ViewSources.ToArray());
        }
    }
}
