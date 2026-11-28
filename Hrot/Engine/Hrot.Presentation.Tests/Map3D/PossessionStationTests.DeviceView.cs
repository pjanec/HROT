using System;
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
    /// ⭐⭐ SD-S2c (docs/designs/devices/DESIGN_Simulated_Devices.md §3.13c D-109) — ONE "a view follows an entity" rule: a view bound to a device whose
    /// <c>DeviceView</c> names a live entity (a ground station's drone) puts the 3-D camera ON it — the existing <see cref="FollowCameraDriver"/> at its eye, along its
    /// heading at the gimbal's pitch — and the camera suggestion is that follow (Follow, Eyes, bound to the drone); the operator's own view again once the device
    /// names nothing or the view is the eye.
    /// 🔴 Red-proof (compiles): <c>DeviceFilm</c> returning false ⇒ the camera stays at his eyes ⇒ red.
    /// </summary>
    [Fact]
    public void SDS2c_AViewBoundToADeviceFilmingADrone_RidesTheDroneAtTheGimbalPitch()
    {
        var (w, unit, map) = World();
        using (w)
        {
            w.AddComponent(unit, new PossessedBy { StationNodeId = (Fdp.Core.StationId)(0), Mode = PossessionMode.Fps, Epoch = 1 });
            w.RegisterComponent<Fdp.Toolkit.Behavior.Devices.DeviceInfo>();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Devices.DevicePose>();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Devices.DeviceView>();
            w.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            w.Bus.Register<Fdp.Toolkit.Behavior.Devices.DeviceInputEvent>();
            var gs = w.CreateEntity();
            w.AddComponent(gs, new SimTransform { Position = new Vector3(100f, 50f, 1.2f), Rotation = Quaternion.Identity });
            w.AddComponent(gs, new Fdp.Toolkit.Behavior.Devices.DeviceInfo { DeviceType = 642, Behavior = new FixedString64(Hrot.Map.Definitions.Behavior.BehaviorNames.DeviceDroneStation) });
            w.AddComponent(gs, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 7002 });
            w.AddComponent(gs, new PossessedBy { StationNodeId = (Fdp.Core.StationId)(0), Mode = PossessionMode.Operated, Epoch = 1 });
            w.AddComponent(gs, new Fdp.Toolkit.Behavior.Devices.DevicePose { Orientation = Quaternion.Identity });
            map.Register(7002, gs);
            var drone = w.CreateEntity();   // 300 m north, 40 m up, its nose north
            w.AddComponent(drone, new SimTransform { Position = new Vector3(100f, 350f, 40f), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI / 2f) });
            var (_, sw, _) = Map();
            var station = new PossessionStation(sw, () => w) { Keymap = new Keymap(), OverShoulder = false };
            station.Update(0.016f);
            sw.Camera3D.Update(0.016f);
            station.CycleView(1);
            Assert.Equal(gs, station.BoundDevice);
            sw.Camera3D.Update(0.016f);
            Assert.True(sw.Camera3D.Eye.Y < 60f, $"no DeviceView yet: his own eyes ({sw.Camera3D.Eye})");

            float gimbal = -30f * MathF.PI / 180f;
            w.AddComponent(gs, new Fdp.Toolkit.Behavior.Devices.DeviceView { Entity = drone, Mode = Fdp.Toolkit.Behavior.Devices.DeviceViewMode.Eyes, Pitch = gimbal });
            sw.Camera3D.Update(0.016f);
            Assert.True(Vector3.Distance(sw.Camera3D.Eye, new Vector3(100f, 350f, 40f)) < 3f, $"the camera rides the drone ({sw.Camera3D.Eye})");
            Assert.Equal(gimbal, sw.Camera3D.Pitch, 3);
            Assert.True(Vector3.Dot(Vector3.Normalize(new Vector3(sw.Camera3D.Forward.X, sw.Camera3D.Forward.Y, 0f)), Vector3.UnitY) > 0.99f, "along its heading");
            var driver = Assert.IsType<FpsCameraDriver>(sw.Camera3D.Driver);
            Assert.Equal(drone, driver.FilmedEntity);
            var s = new Hrot.Map.Common.Components.CameraSuggestion();
            driver.Describe(w, ref s);
            Assert.Equal(Hrot.Map.Common.Components.CameraSource.Follow, s.Source);
            Assert.Equal(Hrot.Map.Common.Components.CameraMode.Eyes, s.Mode);
            Assert.Equal(drone, s.Bound);

            w.SetComponent(gs, new Fdp.Toolkit.Behavior.Devices.DeviceView { Entity = drone, Mode = Fdp.Toolkit.Behavior.Devices.DeviceViewMode.Eyes, Pitch = 2f * gimbal });   // CAM DOWN
            sw.Camera3D.Update(0.016f);
            Assert.Equal(2f * gimbal, sw.Camera3D.Pitch, 3);

            w.SetComponent(gs, default(Fdp.Toolkit.Behavior.Devices.DeviceView));   // the station off: names nothing
            sw.Camera3D.Update(0.016f);
            Assert.True(sw.Camera3D.Eye.Y < 60f, $"his own view again ({sw.Camera3D.Eye})");
            Assert.True(driver.FilmedEntity.IsNull);
        }
    }

    /// <summary>
    /// ⭐⭐ SD-S4c (DESIGN_Simulated_Devices sec 3.13f D-152, sec 3.13g D-181) - a view bound to a CONTROL UNIT whose <c>DeviceView</c> is <c>WeaponSight</c> is the weapon's SLAVED sight head: the camera at the
    /// weapon's sight origin looking along the console's commanded line (<c>FireControl.LayDir</c>) at once, whatever the barrel does (the HUD's GUN marker lags); no lay yet it looks along the barrel; no
    /// <c>WeaponSight</c> (the view names nothing) it is the operator's own view again.
    /// 🔴 Red-proof (compiles): the camera taken from the weapon's own heading instead of <c>LayDir</c> => the turned lay does not turn the picture => red.
    /// </summary>
    [Fact]
    public void SDS4c_AViewBoundToAControlUnit_IsTheWeaponsSlavedSightHead_AlongTheCommandedLine()
    {
        var (w, unit, map) = World();
        using (w)
        {
            w.AddComponent(unit, new PossessedBy { StationNodeId = (Fdp.Core.StationId)(0), Mode = PossessionMode.Fps, Epoch = 1 });
            w.RegisterComponent<Fdp.Toolkit.Behavior.Devices.DeviceInfo>();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Devices.DevicePose>();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Devices.DeviceView>();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Devices.FireControl>();
            w.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            w.Bus.Register<Fdp.Toolkit.Behavior.Devices.DeviceInputEvent>();
            var console = w.CreateEntity();
            w.AddComponent(console, new SimTransform { Position = new Vector3(100f, 50f, 1.2f), Rotation = Quaternion.Identity });
            w.AddComponent(console, new Fdp.Toolkit.Behavior.Devices.DeviceInfo { DeviceType = 645, Behavior = new FixedString64(Hrot.Map.Definitions.Behavior.BehaviorNames.DeviceFireControlUnit) });
            w.AddComponent(console, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 7003 });
            w.AddComponent(console, new PossessedBy { StationNodeId = (Fdp.Core.StationId)(0), Mode = PossessionMode.Operated, Epoch = 1 });
            w.AddComponent(console, new Fdp.Toolkit.Behavior.Devices.DevicePose { Orientation = Quaternion.Identity });
            w.AddComponent(console, new Fdp.Toolkit.Behavior.Devices.FireControl());
            map.Register(7003, console);
            var gun = w.CreateEntity();   // 300 m north of him, its barrel pointing +x
            w.AddComponent(gun, new SimTransform { Position = new Vector3(100f, 350f, 0f), Rotation = Quaternion.Identity });
            var (_, sw, _) = Map();
            var station = new PossessionStation(sw, () => w) { Keymap = new Keymap(), OverShoulder = false };
            station.Update(0.016f);
            sw.Camera3D.Update(0.016f);
            station.CycleView(1);
            Assert.Equal(console, station.BoundDevice);

            w.AddComponent(console, new Fdp.Toolkit.Behavior.Devices.DeviceView { Entity = gun, Mode = Fdp.Toolkit.Behavior.Devices.DeviceViewMode.WeaponSight });
            sw.Camera3D.Update(0.016f);
            Assert.True(Vector3.Distance(sw.Camera3D.Eye, new Vector3(100f, 350f, 0f)) < 4f, $"the camera is at the weapon's sight ({sw.Camera3D.Eye})");
            Assert.True(Vector3.Dot(sw.Camera3D.Forward, Vector3.UnitX) > 0.99f, "no lay yet: along the barrel");

            var lay = Vector3.Normalize(new Vector3(0f, 1f, 0.1f));
            w.SetComponent(console, new Fdp.Toolkit.Behavior.Devices.FireControl { LayDir = lay });   // the stick turned the lay; the barrel has not moved
            sw.Camera3D.Update(0.016f);
            Assert.True(Vector3.Dot(sw.Camera3D.Forward, lay) > 0.999f, $"the picture is along the commanded line ({sw.Camera3D.Forward})");
            Assert.True(Vector3.Distance(sw.Camera3D.Eye, new Vector3(100f, 350f, 0f)) < 4f);

            w.SetComponent(console, default(Fdp.Toolkit.Behavior.Devices.DeviceView));
            sw.Camera3D.Update(0.016f);
            Assert.True(sw.Camera3D.Eye.Y < 60f, $"his own view again ({sw.Camera3D.Eye})");
        }
    }
}
