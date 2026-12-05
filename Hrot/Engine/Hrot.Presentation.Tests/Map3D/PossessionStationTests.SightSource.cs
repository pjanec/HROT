using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Possession;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Input;
using Fdp.Toolkit.Replication.Services;
using Hrot.UI.Common.Map3D;
using Xunit;

namespace Hrot.Presentation.Tests.Map3D;

public sealed partial class PossessionStationTests
{
    /// <summary>A possessed rifleman: slot 0 an iron-sight rifle, slot 1 a 4x scope (8 degrees) — the CE-1211 fixture — in a station on the eye (not over the shoulder).</summary>
    private static (EntityRepository World, Entity Unit, PossessionStation Station, Fdp.Toolkit.Vis3D.MapViewSwitch View, FpsCameraDriver Driver) SightStation(bool overShoulder = false)
    {
        var (w, unit, _) = World();
        w.AddComponent(unit, new PossessedBy { StationNodeId = (Fdp.Core.StationId)(0), Mode = PossessionMode.Fps, Epoch = 1 });
        var ammo = new WeaponAmmo { Count = 2 };
        ammo.Set(0, new WeaponState { Ammo = 40, MaxAmmo = 42 });
        ammo.Set(1, new WeaponState { Ammo = 10, MaxAmmo = 10 });
        w.AddComponent(unit, ammo);
        w.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
        var db = new Fdp.Toolkit.Tkb.TkbDatabase();
        var type = new Fdp.Interfaces.TkbTemplate("Marksman", 4712);
        type.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts =
        {
            new Fdp.Toolkit.Tkb.Domain.WeaponMountDto { Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.SmallArms, TurretIndex = -1 },
            new Fdp.Toolkit.Tkb.Domain.WeaponMountDto { Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.SmallArms, TurretIndex = -1, ScopeMagnification = 4f, ScopeFovDegrees = 8f },
        } });
        db.Register(type);
        w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
        w.AddComponent(unit, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(4712) });
        var (_, sw, _) = Map();
        var station = new PossessionStation(sw, () => w) { Keymap = new Keymap(), OverShoulder = overShoulder };
        station.Update(0.016f);
        sw.Camera3D.Update(0.016f);
        return (w, unit, station, sw, Assert.IsType<FpsCameraDriver>(sw.Camera3D.Driver));
    }

    private static void Hold(Fdp.Toolkit.Vis3D.MapViewSwitch sw, bool rmb, params Raylib_cs.KeyboardKey[] pressed)
    {
        var input = new Input { RightDown = rmb };
        foreach (var k in pressed) input.Pressed.Add((int)k);
        sw.Camera3D.HandleInput(input);
        sw.Camera3D.Update(0.016f);
    }

    /// <summary>
    /// ⭐⭐ B-5 (CE-4786; DESIGN_Simulated_Devices §3v-B S8-1 / S8-4 / S8-8) — the station's ONE <see cref="ViewSource"/> rule: at the eyes, RMB aims ⇒ the weapon's SIGHT (iron: 30 degrees, a scope: its own field of view; its run is kept
    /// under the weapon's network id), and ONLY the eye draws the station's crosshair; letting go is the eye again; over the shoulder RMB is the zoom only (the eye, no sight HUD).
    /// 🔴 Red-proof (compiles): <c>Source</c> returning the eye while zooming ⇒ the first and fourth assertions go red.
    /// </summary>
    [Fact]
    public void B5_AimedAtTheEyes_TheSourceIsTheWeaponSight_AndOnlyTheEyeDrawsTheStationReticle()
    {
        var (w, unit, station, sw, driver) = SightStation();
        using (w)
        {
            Assert.Equal(ViewSourceKind.Eye, station.Source.Kind);
            Assert.True(station.DrawsStationReticle);

            Hold(sw, rmb: true);                                                          // the iron rifle, aimed
            var s = station.Source;
            Assert.Equal(ViewSourceKind.WeaponSight, s.Kind);
            Assert.Equal(unit, s.Entity);
            Assert.Equal(4242L, s.ScopeKey);                                              // the run of the weapon platform's network id is the one kept
            Assert.Equal(FpsZoom.IronSightsFovDegrees, driver.ZoomFovDegrees);            // 30
            Assert.Equal(FpsZoom.IronSightsFovDegrees, sw.Camera3D.FovyDegrees);
            Assert.False(station.DrawsStationReticle);                                    // the sight draws its own reticle: never two

            Hold(sw, rmb: true, Raylib_cs.KeyboardKey.Two);                               // the scoped rifle
            Assert.Equal(ViewSourceKind.WeaponSight, station.Source.Kind);
            Assert.Equal(1, station.Source.Mount);
            Assert.Equal(8f, driver.ZoomFovDegrees);                                      // the scope's own field of view
            Assert.False(station.DrawsStationReticle);

            Hold(sw, rmb: false);                                                         // released: the eye again, by the same rule
            Assert.Equal(ViewSourceKind.Eye, station.Source.Kind);
            Assert.True(station.DrawsStationReticle);
        }
    }

    [Fact]
    public void B5_OverTheShoulder_RmbIsTheZoomOnly_TheSourceStaysTheEye()
    {
        var (w, _, station, sw, driver) = SightStation(overShoulder: true);
        using (w)
        {
            Hold(sw, rmb: true);
            Assert.True(driver.Zooming);
            Assert.Equal(ViewSourceKind.Eye, station.Source.Kind);
            Assert.True(station.DrawsStationReticle);
        }
    }

    [Fact]
    public void B5_ABoundDevice_StillWins_OverTheAimedWeaponSight()
    {
        var (w, unit, station, sw, _) = SightStation();
        using (w)
        {
            w.RegisterComponent<Fdp.Toolkit.Behavior.Devices.DeviceInfo>();
            w.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            var dev = w.CreateEntity();
            w.AddComponent(dev, new SimTransform { Position = new Vector3(100f, 50f, 1.2f), Rotation = Quaternion.Identity });
            w.AddComponent(dev, new Fdp.Toolkit.Behavior.Devices.DeviceInfo { DeviceType = 649, Behavior = new FixedString64(Hrot.Map.Definitions.Behavior.BehaviorNames.DeviceRifle) });
            w.AddComponent(dev, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 7003 });
            w.AddComponent(dev, new PossessedBy { StationNodeId = (Fdp.Core.StationId)(0), Mode = PossessionMode.Operated, Epoch = 1 });
            ((NetworkEntityMap)w.GetSingletonManaged<NetworkEntityMap>()!).Register(7003, dev);
            station.Update(0.016f);
            station.CycleView(1);
            Assert.Equal(dev, station.BoundDevice);
            Hold(sw, rmb: true);
            var s = station.Source;
            Assert.Equal(ViewSourceKind.Device, s.Kind);
            Assert.Equal(dev, s.Entity);
            Assert.Equal(7003L, s.ScopeKey);
            Assert.False(station.DrawsStationReticle);
        }
    }

    /// <summary>⭐ B-5 (S8-6) — a possessed FIXED-WING aircraft is the COCKPIT source (its HUD run is kept under the aircraft's network id) and the station draws no crosshair of its own; the eye on a man is unchanged.</summary>
    [Fact]
    public void B5_APossessedFighter_IsTheCockpitSource()
    {
        var (w, unit, station, sw, _) = SightStation();
        using (w)
        {
            Assert.Equal(ViewSourceKind.Eye, station.Source.Kind);
            w.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
            w.AddComponent(unit, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.FixedWing });
            sw.Camera3D.Update(0.016f);
            var s = station.Source;
            Assert.Equal(ViewSourceKind.Cockpit, s.Kind);
            Assert.Equal(unit, s.Entity);
            Assert.Equal(4242L, s.ScopeKey);
            Assert.False(station.DrawsStationReticle);
        }
    }
}
