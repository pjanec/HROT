using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Behavior.Possession;
using Fdp.Toolkit.Behavior.Translators;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Combat.Executors;
using Fdp.Toolkit.Combat.Systems;
using Fdp.Toolkit.Combat.Translators;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.AI.Behaviors.Brains;
using Hrot.Map.Common;
using Hrot.SimHost;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-11107</c> / <c>CE-11108</c> / <c>CE-11109</c> (DESIGN_Simulated_Devices D-150 as-built; DESIGN_Entity_Control §8n MS-8; user <c>2026-12-12</c>: "yes go") on the REAL type 121 (<c>HMMWV (RWS)</c>): the ring
    /// station (4) holds the RWS MG, the device station (6) the console (645) the Gunner seat (3) operates. A POSSESSED man in that seat — boarded with his rifle — fires the gun THROUGH THE CONSOLE: his rifle
    /// is not offered (a closed seat), Mount 0 names the gun, the turret slews onto the console's <c>LayDir</c> and the gun fires; the M2 HMMWV's EXPOSED gunner keeps his rifle slot; leaving the seat releases the turret;
    /// the console's view is at the GUN's sight. The parallel rule: the brain writes only its own order (OperateWeaponWith), the muscle writes the pose.
    /// </summary>
    public sealed class RwsGunnerSeatTests : IDisposable
    {
        private const float Dt = 1f / 60f;
        private readonly EntityRepository _w = new();
        private readonly Fdp.Toolkit.Replication.Services.NetworkEntityMap _map = new();
        private readonly Fdp.Interfaces.ITkbDatabase _tkb;
        private readonly AimAndFireExecutor _task = new();
        private readonly WeaponTaskDispatcherSystem _muscle = new();
        private OperatorControlBehavior.ManualControlState _brain;
        private uint _seq;

        public RwsGunnerSeatTests()
        {
            SimHostComponentRegistry.RegisterAll(_w);
            CognitiveComponentRegistry.RegisterAll(_w);
            _tkb = HrotEnvironment.CreateTkb();
            _w.SetSingletonManaged(_tkb);
            _w.SetSingletonManaged(_map);
            if (!_w.IsComponentTypeRegistered<OperatorInput>()) _w.RegisterComponent<OperatorInput>();   // the possession registers the frame component when it first holds a unit
            if (!_w.Bus.IsRegistered<ReleasePossessionEvent>()) _w.Bus.Register<ReleasePossessionEvent>();
            BrainPhase.Prepare(_w);
            _w.SetSingleton(new GlobalTime { TotalTime = 1.0, DeltaTime = Dt, FrameNumber = 1 });
        }

        public void Dispose() => _w.Dispose();

        private sealed record Rig(Entity Vehicle, Entity Gun, Entity Console, Entity Man, Entity Turret);

        /// <summary>A type-121 (or 102) vehicle with its preset weapon and console boarded as the preset system does, and a rifleman in the Gunner seat, possessed.</summary>
        private Rig Build(long hostType, long gunType, bool withConsole)
        {
            var vehicle = _w.CreateEntity();
            _w.AddComponent(vehicle, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            new CarrierTkbTranslator().Inject(_w, vehicle, _tkb.GetByType(hostType)!);
            _w.AddComponent(vehicle, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 900 });
            _map.Register(900, vehicle);

            var gun = _w.CreateEntity();
            _w.AddComponent(gun, new SimTransform { Position = new Vector3(0f, 0f, 2f), Rotation = Quaternion.Identity });
            new WeaponSystemTkbTranslator().Inject(_w, gun, _tkb.GetByType(gunType)!);
            _w.AddComponent(gun, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)gunType });
            _w.AddComponent(gun, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 901 });
            _map.Register(901, gun);
            if (!_w.HasComponent<WeaponState>(gun)) _w.AddComponent(gun, new WeaponState { Ammo = 200, MaxAmmo = 200, MagazineSize = 200, MagazineRounds = 200 });
            if (!_w.HasComponent<WeaponSystemState>(gun)) _w.AddComponent(gun, new WeaponSystemState { Deploy = WeaponDeploy.Deployed });
            _w.AddComponent(gun, new Fdp.Toolkit.Behavior.Components.PresetSeatIntent { HostNetworkId = 900, Seat = 4 });
            var turret = TurretParts.Ensure(_w, gun, 0);
            _w.AddComponent(turret, default(WeaponTaskStatus));

            var console = Entity.Null;
            if (withConsole)
            {
                console = _w.CreateEntity();
                _w.AddComponent(console, new SimTransform { Position = new Vector3(-0.2f, 0f, 1.1f), Rotation = Quaternion.Identity });
                _w.AddComponent(console, new DeviceInfo { DeviceType = TkbEntityTypes.Device_RwsConsole, Behavior = new FixedString64(Hrot.Map.Definitions.Behavior.BehaviorNames.DeviceFireControlUnit) });
                _w.AddComponent(console, new FireControl());
                _w.AddComponent(console, ControlledEntities.Of(901));   // as CreateEntityRequestSystem creates the preset console (ControlsSeat = 4)
                _w.AddComponent(console, new Fdp.Toolkit.Behavior.Components.PresetSeatIntent { HostNetworkId = 900, Seat = 6 });
            }
            new Hrot.Common.EntityCreation.SeatPresetSystem(_map).Execute(_w, 0f);
            ControlledBy.PrepareFrame(_w);

            var man = _w.CreateEntity();
            _w.AddComponent(man, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            _w.AddComponent(man, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)TkbEntityTypes.Infantry_Rifleman });
            new CombatTkbTranslator().Inject(_w, man, _tkb.GetByType(TkbEntityTypes.Infantry_Rifleman)!);
            _w.AddComponent(man, new ActorCapabilityState { Capabilities = ActorCapabilities.CanMove | ActorCapabilities.CanShoot | ActorCapabilities.CanInteract });
            _w.AddComponent(man, new WeaponChannel());
            if (!_w.HasComponent<WeaponState>(man)) _w.AddComponent(man, new WeaponState { Ammo = 30, MaxAmmo = 30, MagazineSize = 30, MagazineRounds = 30 });   // his rifle (mount 0)
            var own = WeaponAmmo.Empty(); own.Count = 1; own.Set(0, _w.GetComponentRO<WeaponState>(man));
            if (_w.HasComponent<WeaponAmmo>(man)) _w.SetComponent(man, own); else _w.AddComponent(man, own);
            _w.AddComponent(man, new OperatorInput { Seq = 1 });
            if (!_w.HasComponent<BehaviorState>(man)) _w.AddComponent(man, new BehaviorState());
            _w.SetAuthority<BehaviorState>(man, true);   // a brain the possession core can release (OwnsBrain)
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_w, man, vehicle, SeatRole.Gunner));
            _w.AddComponent(man, new PossessedBy { StationNodeId = StationId.Of((NodeId)7, 1), Mode = PossessionMode.Fps, Epoch = 1 });
            return new Rig(vehicle, gun, console, man, turret);
        }

        private void Frame(Rig r, byte mount, bool trigger = false)
        {
            ref var input = ref _w.GetComponentRW<OperatorInput>(r.Man);
            input.Seq++; input.Mount = mount; input.Trigger = (byte)(trigger ? 1 : 0);
            OperatorControlBehavior.OperateWeaponWith(_w, r.Man, ref _brain, _seq++, in input);
            _task.Execute(r.Man, ref _w.GetComponentRW<WeaponChannel>(r.Man), _w, Dt);
            _muscle.Execute(_w, Dt);
        }

        private void Press(Rig r, Vector3 lay)
        {
            ref var fc = ref _w.GetComponentRW<FireControl>(r.Console);
            fc.Ready = 1; fc.Aim = Hrot.AI.Behaviors.Devices.FireControlUnit.FireControlAims.Line; fc.LayDir = Vector3.Normalize(lay); fc.RangeM = 0f;
            unchecked { fc.LaunchSeq++; }
        }

        [Fact]
        public void CE11106_Type121_OffersExactlyOneMan_NamedAfterTheGun_NotTheConsole()
        {
            // the man on foot beside an EMPTY-seat 121: build the vehicle without the gunner
            var vehicle = _w.CreateEntity();
            _w.AddComponent(vehicle, new SimTransform { Position = new Vector3(1f, 0f, 0f), Rotation = Quaternion.Identity });
            new CarrierTkbTranslator().Inject(_w, vehicle, _tkb.GetByType(TkbEntityTypes.Truck_HMMWV_Rws)!);
            _w.AddComponent(vehicle, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 900 });
            _map.Register(900, vehicle);
            foreach (var (type, seat) in new[] { (TkbEntityTypes.WeaponSystem_RwsMg, 4), (TkbEntityTypes.Device_RwsConsole, 6) })
            {
                var e = _w.CreateEntity();
                _w.AddComponent(e, new SimTransform { Position = new Vector3(1f, 0f, 1f), Rotation = Quaternion.Identity });
                _w.AddComponent(e, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)type });
                if (type == TkbEntityTypes.WeaponSystem_RwsMg) new WeaponSystemTkbTranslator().Inject(_w, e, _tkb.GetByType(type)!);
                else { _w.AddComponent(e, new DeviceInfo { DeviceType = type }); _w.AddComponent(e, new FireControl()); }
                _w.AddComponent(e, new Fdp.Toolkit.Behavior.Components.PresetSeatIntent { HostNetworkId = 900, Seat = (byte)seat });
            }
            new Hrot.Common.EntityCreation.SeatPresetSystem(_map).Execute(_w, 0f);
            var me = _w.CreateEntity();
            _w.AddComponent(me, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            _w.AddComponent(me, new EntityInfo { Name = "Me", ForceId = ForceId.Friend });
            _w.AddComponent(me, new ActorCapabilityState { Capabilities = ActorCapabilities.CanMove | ActorCapabilities.CanShoot | ActorCapabilities.CanInteract });
            var buffer = new UseAction[16];
            int n = OperatorUseActions.For(_w, me, vehicle, buffer);
            var men = buffer.Take(n).Where(a => a.Verb == UseVerbKind.Man).ToArray();
            Assert.Single(men);
            Assert.Equal(TkbEntityTypes.WeaponSystem_RwsMg, (long)_w.GetComponentRO<Fdp.Toolkit.Replication.Components.TkbIdentity>(men[0].Gun).TkbType);
            Assert.Equal("Man " + Hrot.Look.Hud.HudWords.TypeName(_w, men[0].Gun), Hrot.Look.Hud.HudWords.Label(_w, in men[0]));
        }

        /// <summary>🔴 Mutation: the weapon predicate dropped from <c>ManStations</c> ⇒ an empty RWS HMMWV whose ring gun is gone still offers a Man for its CONSOLE ⇒ red.</summary>
        [Fact]
        public void CE11106_AConsoleAlone_IsNothingToMan()
        {
            var vehicle = _w.CreateEntity();
            _w.AddComponent(vehicle, new SimTransform { Position = new Vector3(1f, 0f, 0f), Rotation = Quaternion.Identity });
            new CarrierTkbTranslator().Inject(_w, vehicle, _tkb.GetByType(TkbEntityTypes.Truck_HMMWV_Rws)!);
            _w.AddComponent(vehicle, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 900 });
            _map.Register(900, vehicle);
            var console = _w.CreateEntity();
            _w.AddComponent(console, new SimTransform { Position = new Vector3(1f, 0f, 1f), Rotation = Quaternion.Identity });
            _w.AddComponent(console, new DeviceInfo { DeviceType = TkbEntityTypes.Device_RwsConsole });
            _w.AddComponent(console, new FireControl());
            _w.AddComponent(console, new Fdp.Toolkit.Behavior.Components.PresetSeatIntent { HostNetworkId = 900, Seat = 6 });
            new Hrot.Common.EntityCreation.SeatPresetSystem(_map).Execute(_w, 0f);
            var me = _w.CreateEntity();
            _w.AddComponent(me, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            _w.AddComponent(me, new EntityInfo { Name = "Me", ForceId = ForceId.Friend });
            _w.AddComponent(me, new ActorCapabilityState { Capabilities = ActorCapabilities.CanMove | ActorCapabilities.CanShoot | ActorCapabilities.CanInteract });
            var buffer = new UseAction[16];
            int n = OperatorUseActions.For(_w, me, vehicle, buffer);
            Assert.DoesNotContain(buffer.Take(n), a => a.Verb == UseVerbKind.Man);
        }

        [Fact]
        public void CE11107_TheRwsGunner_SitsInside_HisRifleIsNotOffered_AndMountZeroSlewsAndFiresTheGun()
        {
            var r = Build(TkbEntityTypes.Truck_HMMWV_Rws, TkbEntityTypes.WeaponSystem_RwsMg, withConsole: true);
            Assert.Equal(0, _w.GetComponentRO<IsEmbarkedTag>(r.Man).Exposed);                                  // the seat is inside (RwsSeats)
            Assert.Equal(r.Man, WeaponSystems.ControllerOf(_w, r.Gun));
            Assert.Equal(r.Console, FireControls.Of(_w, r.Gun));                                               // the console finds the gun's link (ControlledEntities)
            Span<int> slots = stackalloc int[OperatorSlots.MaxSlots];
            int n = OperatorSlots.Slots(_w, r.Man, slots);
            Assert.Equal([WeaponSystems.ControlledMountBase], slots[..n].ToArray());                           // his rifle is not offered
            Assert.Equal(WeaponSystems.ControlledMountBase, OperatorSlots.SeatDefault(slots[..n]));
            Assert.Equal(WeaponSystems.ControlledMountBase, OperatorSlots.Effective(_w, r.Man, 0));            // Mount 0 names the gun

            // POWER/ARM/LayDir/FIRE on the console, the gunner's frames say Mount 0: the gun slews onto the lay and fires
            var lay = new Vector3(0.7f, 0.6f, 0.15f);
            Frame(r, mount: 0);                                                                                // the brain sees the console first (a standing LaunchSeq is not a press)
            Press(r, lay);
            for (int i = 0; i < 400; i++) Frame(r, mount: 0);
            Assert.Equal(WeaponTaskState.OnTarget, _w.GetComponentRO<WeaponTaskStatus>(r.Turret).State);
            Assert.True(MathF.Abs(MathF.Abs((float)_w.GetComponentRO<TurretPose>(r.Turret).Azimuth) - MathF.Atan2(lay.Y, lay.X)) < 0.05f);
            Assert.True(_w.GetComponentRO<WeaponState>(r.Gun).LastRequestId > 0 || _w.GetComponentRO<WeaponState>(r.Gun).Ammo < 200, "the gun fired");
            Assert.NotEqual(WeaponTaskMode.Idle, _w.GetComponentRO<WeaponTask>(r.Turret).Mode);   // laid on the console's line
        }

        [Fact]
        public void CE11107_AnExposedGunner_KeepsHisRifleSlot_AsToday()
        {
            var r = Build(TkbEntityTypes.Truck_HMMWV, TkbEntityTypes.WeaponSystem_M2Hmg, withConsole: false);
            Assert.Equal(1, _w.GetComponentRO<IsEmbarkedTag>(r.Man).Exposed);
            Span<int> slots = stackalloc int[OperatorSlots.MaxSlots];
            int n = OperatorSlots.Slots(_w, r.Man, slots);
            Assert.Equal(0, slots[0]);                                                                         // his own mount first, then the gun
            Assert.Contains(WeaponSystems.ControlledMountBase, slots[..n].ToArray());
            Assert.Equal(0, OperatorSlots.Effective(_w, r.Man, 0));
        }

        [Fact]
        public void CE11108_LeavingTheSeat_ReleasesTheGunsTurret_ItStaysHullRelative()
        {
            var r = Build(TkbEntityTypes.Truck_HMMWV_Rws, TkbEntityTypes.WeaponSystem_RwsMg, withConsole: true);
            Frame(r, mount: 0);
            Press(r, new Vector3(0.7f, 0.6f, 0.15f));
            for (int i = 0; i < 100; i++) Frame(r, mount: 0);
            Assert.NotEqual(WeaponTaskMode.Idle, _w.GetComponentRO<WeaponTask>(r.Turret).Mode);               // laid on the line
            // G to the driver: he is released (the possession core's own release path)
            _w.Bus.Publish(new ReleasePossessionEvent { Unit = r.Man, StationNodeId = StationId.Of((NodeId)7, 1) });
            _w.Bus.SwapBuffers();
            new PossessionSystem(Hrot.Map.Definitions.Behavior.BehaviorNames.OperatorControl).Execute(_w, Dt);
            Assert.False(_w.HasComponent<PossessedBy>(r.Man), "released");
            Assert.Equal(WeaponTaskMode.Idle, _w.GetComponentRO<WeaponTask>(r.Turret).Mode);
            var az = _w.GetComponentRO<TurretPose>(r.Turret).Azimuth;
            ref var t = ref _w.GetComponentRW<SimTransform>(r.Vehicle);
            t.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 1.2f);                                  // the hull turns
            for (int i = 0; i < 60; i++) _muscle.Execute(_w, Dt);
            Assert.Equal(az, _w.GetComponentRO<TurretPose>(r.Turret).Azimuth);                                  // the pose is hull-relative: it did not chase a world point
        }

        [Fact]
        public void CE11109_TheConsolesView_IsAtTheGunsSight_LookingAlongTheLay()
        {
            var r = Build(TkbEntityTypes.Truck_HMMWV_Rws, TkbEntityTypes.WeaponSystem_RwsMg, withConsole: true);
            Press(r, new Vector3(0.7f, 0.6f, 0.15f));
            _w.AddComponent(r.Console, new DeviceView { Entity = r.Gun, Mode = DeviceViewMode.WeaponSight });
            Assert.True(DeviceViews.WeaponSightPose(_w, r.Console, out var eye, out var dir));
            var consolePos = _w.GetComponentRO<SimTransform>(r.Console).Position;
            Assert.True(eye.Z > consolePos.Z + 0.3f, $"the eye {eye} is the gun's sight, not the console in the cab {consolePos}");
            Assert.Equal(Vector3.Normalize(new Vector3(0.7f, 0.6f, 0.15f)), dir);
            var q = DeviceViews.LookRotation(dir);
            Assert.True(Vector3.Distance(Vector3.Transform(Vector3.UnitX, q), dir) < 1e-4f);
        }
    }
}
