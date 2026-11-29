using System;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Hrot.AI.Behaviors.Brains;
using Hrot.CGF.Configuration;
using Hrot.Map.Common;
using Hrot.Map.Definitions.Behavior;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// Simulated devices SD-S4e (docs/designs/devices/DESIGN_Simulated_Devices.md sec 3.13f D-147 / D-149) - <c>RemoteOperated</c>, the brain of an UNCREWED weapon commanded by a console: it acts only while its
    /// console SELECTS it (the console's <c>ControlledEntities</c> slot named by <c>FireControl.Selected</c>); unpaired, or with another weapon selected, it HOLDS - its turret goes back to holding the pose, its operator
    /// action ends and a press made meanwhile is never carried to it. The order itself is the gunner's controller's own routine (<c>OperatorControlBehavior.OperateWeaponWith</c>), judged end to end by the scenarios
    /// <c>dv-rws-remote</c> / <c>dv-rws-two-guns</c>.
    /// </summary>
    public sealed class RemoteOperatedTests : IDisposable
    {
        private readonly EntityRepository _w = new();
        private readonly Fdp.Toolkit.Replication.Services.NetworkEntityMap _map = new();

        public RemoteOperatedTests()
        {
            SimHostComponentRegistry.RegisterAll(_w);
            CognitiveComponentRegistry.RegisterAll(_w);
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(HrotEnvironment.CreateTkb());
            _w.SetSingletonManaged(_map);
        }

        public void Dispose() => _w.Dispose();

        private Entity Weapon(int netId)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = netId });
            _w.AddComponent(e, new WeaponChannel());
            _map.Register(netId, e);
            return e;
        }

        private Entity Console(byte selected, params int[] slots)
        {
            var c = _w.CreateEntity();
            _w.AddComponent(c, new FireControl { Selected = selected });
            var pair = new ControlledEntities();
            if (slots.Length > 0) pair.Entity0 = new Fdp.Toolkit.Replication.EntityLink(new Fdp.Toolkit.Replication.EntityRef(slots[0]));
            if (slots.Length > 1) pair.Entity1 = new Fdp.Toolkit.Replication.EntityLink(new Fdp.Toolkit.Replication.EntityRef(slots[1]));
            _w.AddComponent(c, pair);
            ControlledBy.PrepareFrame(_w);
            return c;
        }

        /// <summary>The weapon acts only while its console selects it: slot 0 selected - the first; slot 1 selected - the second; an UNPAIRED weapon never.
        /// Red-proof (compiles): the selection ignored ==> the unselected gun is commanded too ==> red.</summary>
        [Fact]
        public void SDS4e_AWeaponIsCommandedOnlyWhileItsConsoleSelectsIt_AnUnpairedOneNever()
        {
            var a = Weapon(6001); var b = Weapon(6002); var loose = Weapon(6003);
            var console = Console(0, 6001, 6002);
            Assert.True(RemoteOperatedBehavior.CommandedNow(_w, a));
            Assert.False(RemoteOperatedBehavior.CommandedNow(_w, b));
            Assert.False(RemoteOperatedBehavior.CommandedNow(_w, loose));       // no console names it
            _w.SetComponent(console, new FireControl { Selected = 1 });
            Assert.False(RemoteOperatedBehavior.CommandedNow(_w, a));
            Assert.True(RemoteOperatedBehavior.CommandedNow(_w, b));
        }

        /// <summary>HOLD: an operator action running on the weapon ends (its channel is no longer AimAndFire) and its turret's order goes back to Idle; the press bookkeeping is cleared so the next selection
        /// re-bases the launch seq (no remembered press). A weapon with no running action is left alone.
        /// Red-proof (compiles): <c>HoldWeapon</c> a no-op ==> the action keeps running ==> red.</summary>
        [Fact]
        public void SDS4e_HoldWeapon_EndsTheOperatorAction_ReleasesTheTurret_AndForgetsTheStandingPress()
        {
            var a = Weapon(6001);
            var turret = TurretParts.Ensure(_w, a, 0);
            _w.AddComponent(turret, new WeaponTask { Mode = WeaponTaskMode.Track, AimMode = AimModes.Line, Direction = System.Numerics.Vector3.UnitX, Epoch = 3 });
            _w.AddComponent(turret, new TurretPose());
            ref var channel = ref _w.GetComponentRW<WeaponChannel>(a);
            channel.ActiveAction = CombatConstants.ActionIdAimAndFire;
            var ws = new OperatorControlBehavior.ManualControlState { Pending = 1, DeviceSeen = a, DeviceSeq = 9 };

            OperatorControlBehavior.HoldWeapon(_w, a, ref ws);

            Assert.Equal((ushort)0, _w.GetComponentRO<WeaponChannel>(a).ActiveAction);
            Assert.Equal(WeaponTaskMode.Idle, _w.GetComponentRO<WeaponTask>(turret).Mode);
            Assert.Equal(3u, _w.GetComponentRO<WeaponTask>(turret).Epoch);       // the epoch is kept: the next order is a new one
            Assert.Equal(0, ws.Pending);
            Assert.True(ws.DeviceSeen.IsNull);                                    // the next selection re-bases the seq

            var other = Weapon(6004);                                             // idle: nothing to end
            var ws2 = new OperatorControlBehavior.ManualControlState();
            OperatorControlBehavior.HoldWeapon(_w, other, ref ws2);
            Assert.Equal((ushort)0, _w.GetComponentRO<WeaponChannel>(other).ActiveAction);
        }
    }
}
