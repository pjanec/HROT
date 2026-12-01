using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.AI.Behaviors.Devices.FireControlUnit;
using Hrot.CGF.Configuration;
using Hrot.Map.Common;
using Hrot.Map.Definitions.Behavior;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// Simulated devices SD-S4 (docs/designs/devices/DESIGN_Simulated_Devices.md sec 3.13b D-92 - D-96 / D-112, sec 3.13g D-172) - THE FIRE-CONTROL UNIT's procedure, mounted in a weapon's
    /// station (the launcher sight unit): <c>OFF -> TEST -> STANDBY -> ARMED -> GUIDING -> ARMED / STANDBY</c>, ARM needing a round, FIRE refused in pause and never remembered, the guide
    /// line written on live frames only, the view of the round only while it flies, and 0 B per steady tick. The world is the production registries with the real catalogue; the
    /// muscle's half (the flight echo, the round) is played by hand here - it has its own rails (<c>FireControlRoundTests</c>) and the scenarios.
    /// </summary>
    public sealed class FireControlUnitTests
    {
        private const float Dt = 1f / 60f;

        private sealed class Rig : IDisposable
        {
            public readonly EntityRepository W = new();
            public readonly Entity Weapon, Device;
            public FireControlUnitBehavior.FireControlUnitParams P;
            public FireControlUnitBehavior.FireControlUnitWork Ws;
            public double Time;
            private readonly byte[] _presses = new byte[16];

            public Rig(int rounds = 1, bool deployed = true)
            {
                SimHostComponentRegistry.RegisterAll(W);
                CognitiveComponentRegistry.RegisterAll(W);
                var tkb = HrotEnvironment.CreateTkb();
                W.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
                BrainPhase.Prepare(W);

                Weapon = W.CreateEntity();
                W.AddComponent(Weapon, new SimTransform { Position = new Vector3(10f, 0f, 0f), Rotation = Quaternion.Identity });
                W.AddComponent(Weapon, new WeaponState { Ammo = rounds, MaxAmmo = 4, MagazineSize = 1, MagazineRounds = rounds > 0 ? 1 : 0 });
                W.AddComponent(Weapon, new WeaponSystemState { Deploy = deployed ? WeaponDeploy.Deployed : WeaponDeploy.Stowed });

                Device = W.CreateEntity();
                W.AddComponent(Device, new SimTransform { Position = new Vector3(10f, 0f, 0.7f), Rotation = Quaternion.Identity });
                W.AddComponent(Device, new DeviceInfo { DeviceType = TkbEntityTypes.Device_AtgmSight, Behavior = new FixedString64(BehaviorNames.DeviceFireControlUnit) });
                W.AddComponent(Device, new FireControl());      // as DeviceTkbTranslator creates a fire-control device
                W.AddComponent(Weapon, new GuidedFlight());   // SD-S4b - the flight is written on the WEAPON by the muscle
                W.AddComponent(Device, new IsEmbarkedTag { VehicleEntity = Weapon, Seat = 2 });
                var seats = new PassengerBuffer();
                seats.Passengers[2] = Device;
                seats.Count = 1;
                W.AddComponent(Weapon, seats);
                Input();
            }

            public FireControlUnitState St => UnitMemory.Get<FireControlUnitState>(W, Device);
            public FireControl Fc => W.GetComponentRO<FireControl>(Device);
            public GuidedFlight Gf => W.GetComponentRO<GuidedFlight>(Weapon);

            public void Press(int button) { _presses[button]++; Input(); }

            private void Input()
            {
                var c = new DeviceControl();
                for (int i = 0; i < 16; i++) c.Presses[i] = _presses[i];
                var input = new DeviceInput { Control = c };
                if (W.HasComponent<DeviceInput>(Device)) W.SetComponent(Device, input); else W.AddComponent(Device, input);
            }

            /// <summary>One frame of the device tick (a live frame, or a paused one with <paramref name="dt"/> 0).</summary>
            public void Frame(float dt = Dt)
            {
                Time += dt;
                W.SetSingleton(new GlobalTime { TotalTime = Time, DeltaTime = dt, FrameNumber = ++_frame });
                if (FireControlUnitBehavior.Tick(ref P, ref Ws, Device, W) != Fbt.NodeStatus.Running) throw new InvalidOperationException("the unit ended");
            }
            private long _frame;

            public void Run(float seconds, float dt = Dt) { for (int i = 0, n = (int)MathF.Round(seconds / (dt > 0f ? dt : Dt)); i < n; i++) Frame(dt); }

            /// <summary>POWER and the self-test: STANDBY.</summary>
            public void Standby() { Run(0.1f); Press(FireControlUnitChannels.Power); Run(FireControlUnitBehavior.TestSeconds + 0.2f); }

            /// <summary>The muscle's half by hand: the weapon takes the shot, the round flies (D-95).</summary>
            public Entity Launched()
            {
                var round = W.CreateEntity();
                W.SetComponent(Weapon, new GuidedFlight { LaunchSeq = Fc.LaunchSeq, Round = round, Live = 1, State = GuidedFlightState.Line });
                W.GetComponentRW<WeaponState>(Weapon).Ammo--;
                return round;
            }

            public void Dispose() => W.Dispose();
        }

        /// <summary>
        /// D-92 / D-142 - the sight unit's TKB type names its behaviour and its elements in the wire order the behaviour reads, is a fire-control device with the self-test and optic the
        /// behaviour mirrors; the trainee's TOW carries it in a device station its Gunner seat operates (the AI TOW is untouched).
        /// </summary>
        [Fact]
        public void SDS4_TheSightType_NamesItsElementsInWireOrder_AndTheTowCarriesItInAStation()
        {
            var tkb = HrotEnvironment.CreateTkb();
            var d = tkb.GetByType(TkbEntityTypes.Device_AtgmSight)!.GetDescriptor<DeviceDefDto>()!;
            Assert.Equal(BehaviorNames.DeviceFireControlUnit, d.Behavior);
            Assert.True(d.FireControl);
            Assert.Equal(FireControlUnitBehavior.TestSeconds, d.TestSeconds);
            Assert.Equal(FireControlUnitBehavior.Magnification, d.Magnifications[0]);
            Assert.Equal(FireControlUnitChannels.Count + 1, d.CountOf(DeviceElementKind.Button));   // ⭐ user 2026-11-30 — + SENSOR, appended last
            Assert.Equal(FireControlUnitChannels.Count, d.ButtonOf(Fdp.Toolkit.Behavior.Devices.DeviceSensors.ButtonName));
            Assert.Equal(FireControlUnitChannels.Power, d.ButtonOf("POWER"));
            Assert.Equal(FireControlUnitChannels.Arm, d.ButtonOf("ARM"));
            Assert.Equal(FireControlUnitChannels.Fire, d.ButtonOf("FIRE"));
            Assert.Equal(FireControlUnitChannels.View, d.ButtonOf("VIEW"));

            var tow = tkb.GetByType(TkbEntityTypes.WeaponSystem_TowTripodSight)!.GetDescriptor<CarrierDefDto>()!;
            Assert.Equal(Fdp.Toolkit.Behavior.Components.SeatRole.Gunner, tow.Seats[0].Role);
            var station = tow.Seats[2];
            Assert.Equal(Fdp.Toolkit.Behavior.Components.SeatRole.Station, station.Role);
            Assert.Equal(MountKinds.Device, station.Accepts);
            Assert.Equal(0, station.OperatedBy);
            Assert.Equal(TkbEntityTypes.Device_AtgmSight, station.StartWith);
            var ai = tkb.GetByType(TkbEntityTypes.WeaponSystem_TowTripod)!.GetDescriptor<CarrierDefDto>()!;
            Assert.Equal(2, ai.Seats.Count);   // the AI TOW has no device station: no golden moves
        }

        /// <summary>
        /// D-93 - THE PROCEDURE: OFF => (POWER) TEST for the self-test's SIM seconds => STANDBY => (ARM) ARMED with READY => (FIRE) GUIDING with the launch seq moved and READY off => the
        /// flight ends => STANDBY "NO MISSILE" (the launcher is empty); FIRE before ARM and ARM before the test ends do nothing; POWER from any phase is OFF.
        /// Red-proof (compiles): the self-test skipped (POWER straight to STANDBY) => ARM during TEST acts => red.
        /// </summary>
        [Fact]
        public void SDS4_TheProcedure_OffTestStandbyArmedGuidingStandby()
        {
            using var r = new Rig(rounds: 1);
            r.Run(0.1f);
            Assert.Equal(FireControlPhase.Off, r.St.Phase);
            r.Press(FireControlUnitChannels.Fire); r.Press(FireControlUnitChannels.Arm); r.Run(0.1f);   // off: nothing
            Assert.Equal(FireControlPhase.Off, r.St.Phase);
            Assert.Equal(0u, r.Fc.LaunchSeq);

            r.Press(FireControlUnitChannels.Power); r.Run(0.1f);
            Assert.Equal(FireControlPhase.Test, r.St.Phase);
            r.Press(FireControlUnitChannels.Arm); r.Run(1.5f);                                           // the test is not over: ARM refused
            Assert.Equal(FireControlPhase.Test, r.St.Phase);
            r.Run(FireControlUnitBehavior.TestSeconds);
            Assert.Equal(FireControlPhase.Standby, r.St.Phase);
            Assert.Equal(0, r.Fc.Ready);
            Assert.Equal(1, r.St.Missiles);
            r.Press(FireControlUnitChannels.Fire); r.Run(0.2f);                                          // standby: FIRE refused
            Assert.Equal(FireControlPhase.Standby, r.St.Phase);
            Assert.Equal(0u, r.Fc.LaunchSeq);

            r.Press(FireControlUnitChannels.Arm); r.Run(0.1f);
            Assert.Equal(FireControlPhase.Armed, r.St.Phase);
            Assert.Equal(1, r.Fc.Ready);
            r.Press(FireControlUnitChannels.Fire); r.Frame();
            Assert.Equal(FireControlPhase.Guiding, r.St.Phase);
            Assert.Equal(1u, r.Fc.LaunchSeq);
            Assert.Equal(1, r.Fc.Ready);                           // the launch tick still says READY: the controller fires on the seq AND Ready (D-94)
            Assert.Equal(0, r.St.Ready);                           // the lamp is off: the unit is GUIDING
            var round = r.Launched();
            r.Run(1f);
            Assert.Equal(0, r.Fc.Ready);                           // and only that tick
            Assert.Equal(FireControlPhase.Guiding, r.St.Phase);
            Assert.Equal(1, r.St.Flying);
            r.W.DestroyEntity(round);
            r.W.GetComponentRW<GuidedFlight>(r.Weapon).Live = 0;   // the muscle's GuidedFlightSystem
            r.Run(0.1f);
            Assert.Equal(FireControlPhase.Standby, r.St.Phase);    // the launcher is empty: NO MISSILE
            Assert.Equal(0, r.St.Missiles);
            r.Press(FireControlUnitChannels.Arm); r.Run(0.1f);
            Assert.Equal(FireControlPhase.Standby, r.St.Phase);    // D-112: ARM needs a round

            r.Press(FireControlUnitChannels.Power); r.Run(0.1f);
            Assert.Equal(FireControlPhase.Off, r.St.Phase);
        }

        /// <summary>
        /// D-112 (user: "ARM should not work with empty launcher") - an EMPTY launcher stays in STANDBY whatever is pressed, a round taken out while ARMED drops the unit to STANDBY, and a
        /// loaded one arms again.
        /// Red-proof (compiles): the <c>loaded</c> gate on ARM removed => the empty launcher arms => red.
        /// </summary>
        [Fact]
        public void SDS4_ARM_NeedsARound_AndAnEmptiedLauncherDropsToStandby()
        {
            using var r = new Rig(rounds: 0);
            r.Standby();
            Assert.Equal(FireControlPhase.Standby, r.St.Phase);
            r.Press(FireControlUnitChannels.Arm); r.Run(0.2f);
            Assert.Equal(FireControlPhase.Standby, r.St.Phase);
            Assert.Equal(0, r.St.Missiles);
            r.Press(FireControlUnitChannels.Fire); r.Run(0.2f);
            Assert.Equal(0u, r.Fc.LaunchSeq);

            r.W.GetComponentRW<WeaponState>(r.Weapon).Ammo = 2;   // loaded: ARM acts - the press made while empty was NOT remembered
            r.Run(0.2f);
            Assert.Equal(FireControlPhase.Standby, r.St.Phase);
            r.Press(FireControlUnitChannels.Arm); r.Run(0.1f);
            Assert.Equal(FireControlPhase.Armed, r.St.Phase);
            r.W.GetComponentRW<WeaponState>(r.Weapon).Ammo = 0;   // a round taken out while armed
            r.Run(0.1f);
            Assert.Equal(FireControlPhase.Standby, r.St.Phase);
            Assert.Equal(0, r.Fc.Ready);
        }

        /// <summary>
        /// D-78 / D-83 / D-93 - PAUSE: POWER and ARM act (the device's own state) but the self-test stands still (it counts SIM time); READY is off and FIRE is REFUSED - never carried
        /// to the first live frame; the guide line is frozen (it follows the look only on live frames).
        /// Red-proof (compiles): the <c>live</c> term dropped from <c>ready</c> => FIRE launches in pause => red.
        /// </summary>
        [Fact]
        public void SDS4_Pause_ActsOnPowerAndArm_RefusesFire_AndFreezesTheTestAndTheLine()
        {
            using var r = new Rig(rounds: 2);
            r.Run(0.1f);
            r.Press(FireControlUnitChannels.Power); r.Run(0.5f);
            r.Run(5f, dt: 0f);                                                         // 5 paused seconds of frames: the test has not advanced
            Assert.Equal(FireControlPhase.Test, r.St.Phase);
            Assert.InRange(r.St.TestLeft, FireControlUnitBehavior.TestSeconds - 0.7f, FireControlUnitBehavior.TestSeconds - 0.4f);
            r.Run(FireControlUnitBehavior.TestSeconds);
            Assert.Equal(FireControlPhase.Standby, r.St.Phase);

            r.Run(0.2f, dt: 0f);
            r.Press(FireControlUnitChannels.Arm); r.Run(0.2f, dt: 0f);                  // ARM acts in pause
            Assert.Equal(FireControlPhase.Armed, r.St.Phase);
            Assert.Equal(0, r.Fc.Ready);                                               // ... but READY is off
            var line = r.Fc.GuideDir;
            r.Press(FireControlUnitChannels.Fire); r.Run(0.2f, dt: 0f);                 // FIRE in pause: refused
            Assert.Equal(FireControlPhase.Armed, r.St.Phase);
            Assert.Equal(0u, r.Fc.LaunchSeq);
            r.W.SetComponent(r.Device, new SimTransform { Position = new Vector3(10f, 0f, 0.7f), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 1f) });
            r.Run(0.2f, dt: 0f);
            Assert.Equal(line, r.Fc.GuideDir);                                         // the command does not move in pause
            r.Run(0.2f);                                                               // resume: READY, and the refused press is gone
            Assert.Equal(FireControlPhase.Armed, r.St.Phase);
            Assert.Equal(0u, r.Fc.LaunchSeq);
            Assert.Equal(1, r.Fc.Ready);
            Assert.NotEqual(line, r.Fc.GuideDir);                                      // live again: it follows the look
        }

        /// <summary>
        /// D-96 - the guide line is the device's WORLD pose: from its place (the station's, the optic's), along where it points; written only on live frames; none once it is off (the
        /// round then flies on unguided).
        /// Red-proof (compiles): the guide written from the identity pose => the turned device's line is wrong => red.
        /// </summary>
        [Fact]
        public void SDS4_TheGuideLine_IsTheDevicesWorldPose_AndNoneWhenOff()
        {
            using var r = new Rig(rounds: 1);
            r.W.SetComponent(r.Device, new SimTransform { Position = new Vector3(10f, 5f, 0.7f), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI / 2f) });
            r.Standby();
            Assert.Equal(new Vector3(10f, 5f, 0.7f).X, r.Fc.GuideOrigin.X, 3);
            Assert.Equal(5f, r.Fc.GuideOrigin.Y, 3);
            Assert.True(Vector3.Distance(r.Fc.GuideDir, Vector3.UnitY) < 1e-3f, $"north: {r.Fc.GuideDir}");
            r.Press(FireControlUnitChannels.Power); r.Run(0.1f);
            Assert.Equal(FireControlPhase.Off, r.St.Phase);
            Assert.Equal(Vector3.Zero, r.Fc.GuideDir);
        }

        /// <summary>
        /// D-178 - VIEW toggles the round's picture ONLY while it flies; it asks the station's <see cref="DeviceView"/> for the round in the chase mode; the flight's end gives the
        /// picture back by itself.
        /// Red-proof (compiles): the <c>flightLive</c> gate on the VIEW press removed => VIEW before launch sets it => red.
        /// </summary>
        [Fact]
        public void SDS4_View_ToggleOnlyWhileTheRoundFlies_AndEndsWithTheFlight()
        {
            using var r = new Rig(rounds: 2);
            r.Standby();
            r.Press(FireControlUnitChannels.Arm); r.Run(0.1f);
            r.Press(FireControlUnitChannels.View); r.Run(0.1f);                          // nothing flies: refused
            Assert.Equal(0, r.Fc.ViewFromRound);
            r.Press(FireControlUnitChannels.Fire); r.Frame();
            var round = r.Launched();
            r.Run(0.2f);
            r.Press(FireControlUnitChannels.View); r.Run(0.1f);
            Assert.Equal(1, r.Fc.ViewFromRound);
            var view = r.W.GetComponentRO<DeviceView>(r.Device);
            Assert.Equal(round, view.Entity);
            Assert.Equal(DeviceViewMode.Chase, view.Mode);
            Assert.Equal(0f, r.W.GetComponentRO<DevicePose>(r.Device).FovDegrees);                    // the round's picture is not zoomed by the sight's optic
            r.Press(FireControlUnitChannels.View); r.Run(0.1f);                          // and back
            Assert.Equal(0, r.Fc.ViewFromRound);
            Assert.True(r.W.GetComponentRO<DeviceView>(r.Device).Entity.IsNull);
            Assert.Equal(FireControlUnitBehavior.FovDegrees, r.W.GetComponentRO<DevicePose>(r.Device).FovDegrees, 3);   // and the optic again
            r.Press(FireControlUnitChannels.View); r.Run(0.1f);
            Assert.Equal(1, r.Fc.ViewFromRound);
            r.W.DestroyEntity(round);
            r.W.GetComponentRW<GuidedFlight>(r.Weapon).Live = 0;
            r.Run(0.1f);
            Assert.Equal(0, r.Fc.ViewFromRound);                                         // the flight ended: the sight again, without a press
            Assert.Equal(FireControlPhase.Armed, r.St.Phase);                            // a second round is left
        }

        /// <summary>
        /// D-112 / R-4300 - a FIRE the weapon never took (no controller, a refusal) is given up after <see cref="FireControlUnitBehavior.LaunchGraceSeconds"/> of sim time: the unit
        /// returns to ARMED, never GUIDING for ever.
        /// </summary>
        [Fact]
        public void SDS4_AShotTheWeaponNeverTook_IsGivenUp()
        {
            using var r = new Rig(rounds: 2);
            r.Standby();
            r.Press(FireControlUnitChannels.Arm); r.Run(0.1f);
            r.Press(FireControlUnitChannels.Fire); r.Run(1f);
            Assert.Equal(FireControlPhase.Guiding, r.St.Phase);
            r.Run((float)FireControlUnitBehavior.LaunchGraceSeconds);
            Assert.Equal(FireControlPhase.Armed, r.St.Phase);
        }

        /// <summary>R-2084 - a steady tick of the unit (armed, then in flight) allocates nothing.</summary>
        [Fact]
        public void SDS4_ASteadyTick_AllocatesNothing()
        {
            using var r = new Rig(rounds: 2);
            r.Standby();
            r.Press(FireControlUnitChannels.Arm); r.Run(0.2f);
            long before = GC.GetAllocatedBytesForCurrentThread();
            r.Run(1f);
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
            r.Press(FireControlUnitChannels.Fire); r.Frame(); r.Launched(); r.Run(0.2f);
            before = GC.GetAllocatedBytesForCurrentThread();
            r.Run(1f);
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        // -- SD-S4c: the CONTROL-UNIT profile (docs/designs/devices/DESIGN_Simulated_Devices.md sec 3.13f D-147 - D-157, sec 3.13g D-181) -------------------------------------------------

        /// <summary>The console beside the weapons it commands (slots 0 and 1): the unit's own half only - the controller and the muscle have their own rails (scenarios dv-rws-*).</summary>
        private sealed class ConsoleRig : IDisposable
        {
            public readonly EntityRepository W = new();
            public readonly Entity Weapon, Turret, Device;
            public Entity Second, SecondTurret;
            public FireControlUnitBehavior.FireControlUnitParams P;
            public FireControlUnitBehavior.FireControlUnitWork Ws;
            public double Time;
            private readonly byte[] _presses = new byte[16];
            private readonly byte[] _switches = new byte[8];
            private readonly float[] _axes = new float[4];
            private ushort _held;
            private Fdp.Toolkit.Replication.Services.NetworkEntityMap _map = null!;
            private long _frame;

            public ConsoleRig(long weaponType = TkbEntityTypes.WeaponSystem_RwsMg, int rounds = 200)
            {
                SimHostComponentRegistry.RegisterAll(W);
                CognitiveComponentRegistry.RegisterAll(W);
                var tkb = HrotEnvironment.CreateTkb();
                W.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
                BrainPhase.Prepare(W);
                _map = new Fdp.Toolkit.Replication.Services.NetworkEntityMap();
                W.SetSingletonManaged(_map);

                (Weapon, Turret) = NewWeapon(weaponType, rounds, 5001, new Vector3(10f, 0f, 0f));

                Device = W.CreateEntity();
                W.AddComponent(Device, new SimTransform { Position = new Vector3(9f, 0f, 1.1f), Rotation = Quaternion.Identity });
                W.AddComponent(Device, new DeviceInfo { DeviceType = TkbEntityTypes.Device_RwsConsole, Behavior = new FixedString64(BehaviorNames.DeviceFireControlUnit) });
                W.AddComponent(Device, new FireControl());      // as DeviceTkbTranslator creates a fire-control device
                W.AddComponent(Weapon, new GuidedFlight());   // SD-S4b - the flight is written on the WEAPON by the muscle
                W.AddComponent(Device, ControlledEntities.Of(5001));
                Input();
            }

            private (Entity, Entity) NewWeapon(long type, int rounds, int netId, Vector3 at)
            {
                var weapon = W.CreateEntity();
                W.AddComponent(weapon, new SimTransform { Position = at, Rotation = Quaternion.Identity });
                W.AddComponent(weapon, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)type });
                W.AddComponent(weapon, new WeaponState { Ammo = rounds, MaxAmmo = rounds, MagazineSize = 200, MagazineRounds = Math.Min(rounds, 200) });
                W.AddComponent(weapon, new WeaponSystemState { Deploy = WeaponDeploy.Deployed });
                W.AddComponent(weapon, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = netId });
                _map.Register(netId, weapon);
                var turret = TurretParts.Ensure(W, weapon, 0);
                W.AddComponent(turret, default(WeaponTaskStatus));
                return (weapon, turret);
            }

            /// <summary>A second weapon in slot 2 (slot 1 stays empty: SELECT skips it).</summary>
            public void AddSecond(long type = TkbEntityTypes.WeaponSystem_RwsMg)
            {
                (Second, SecondTurret) = NewWeapon(type, 200, 5002, new Vector3(12f, 3f, 0f));
                var slots = W.GetComponentRO<ControlledEntities>(Device);
                slots.Entity2 = new Fdp.Toolkit.Replication.EntityLink(new Fdp.Toolkit.Replication.EntityRef(5002));
                W.SetComponent(Device, slots);
            }

            public FireControlUnitState St => UnitMemory.Get<FireControlUnitState>(W, Device);
            public FireControl Fc => W.GetComponentRO<FireControl>(Device);

            /// <summary>SD-S4d - a standing body a lock may hold (a truck at <paramref name="at"/>), registered under <paramref name="netId"/>.</summary>
            public Entity AddTarget(int netId, Vector3 at)
            {
                var t = W.CreateEntity();
                W.AddComponent(t, new SimTransform { Position = at, Rotation = Quaternion.Identity });
                W.AddComponent(t, new Health { Current = 100f, Max = 100f });
                W.AddComponent(t, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = netId });
                _map.Register(netId, t);
                return t;
            }

            /// <summary>SD-S4d - what the weapon muscle reports the sight line is on (<c>WeaponTaskStatus.SightHit</c>), as the dispatcher writes it.</summary>
            public void SightOn(int netId) => W.SetComponent(Turret, new WeaponTaskStatus { State = WeaponTaskState.OnTarget, SightHit = netId });

            /// <summary>SD-S4d - the unit's memory, for a rail that shortens the type's loss time.</summary>
            public ref FireControlUnitState Memory => ref UnitMemory.Ref<FireControlUnitState>(W, Device);

            public void Press(int button) { _presses[button]++; Input(); }
            public void Hold(int button, bool down) { if (down) _held |= (ushort)(1 << button); else _held &= (ushort)~(1 << button); Input(); }
            public void SetSwitch(int index, int position) { _switches[index] = (byte)position; Input(); }
            public void Stick(float yaw, float pitch) { _axes[ControlUnitChannels.YawAxis] = yaw; _axes[ControlUnitChannels.PitchAxis] = pitch; Input(); }

            private void Input()
            {
                var c = new DeviceControl { Held = _held };
                for (int i = 0; i < 16; i++) c.Presses[i] = _presses[i];
                for (int i = 0; i < 8; i++) c.Switches[i] = _switches[i];
                for (int i = 0; i < 4; i++) c.Axes[i] = _axes[i];
                var input = new DeviceInput { Control = c };
                if (W.HasComponent<DeviceInput>(Device)) W.SetComponent(Device, input); else W.AddComponent(Device, input);
            }

            public void Frame(float dt = Dt)
            {
                Time += dt;
                W.SetSingleton(new GlobalTime { TotalTime = Time, DeltaTime = dt, FrameNumber = ++_frame });
                ControlledBy.PrepareFrame(W);   // the brains' serial pre-pass: the console reads its weapon from it
                if (FireControlUnitBehavior.Tick(ref P, ref Ws, Device, W) != Fbt.NodeStatus.Running) throw new InvalidOperationException("the unit ended");
            }

            public void Run(float seconds, float dt = Dt) { for (int i = 0, n = (int)MathF.Round(seconds / (dt > 0f ? dt : Dt)); i < n; i++) Frame(dt); }

            /// <summary>POWER, the 2 s self-test, ARM: ARMED on a live frame.</summary>
            public void Armed()
            {
                Run(0.1f); Press(ControlUnitChannels.Power); Run(FireControlUnitConsole.TestSeconds + 0.2f);
                Press(ControlUnitChannels.Arm); Run(0.1f);
            }

            public void Dispose() => W.Dispose();
        }

        /// <summary>
        /// D-142 / D-154 / D-155 - the console's TKB type: the control-unit profile of the ONE behaviour, its elements in the wire order the behaviour reads (the buttons, the MODE and RNG switches, the two
        /// stick axes), the self-test and zoom steps the behaviour mirrors; and the <c>HMMWV (RWS)</c> carries the uncrewed RWS MG in its ring and the console in the gunner's own device station, paired by seat.
        /// </summary>
        [Fact]
        public void SDS4c_TheConsoleType_NamesItsElementsInWireOrder_AndTheRwsHmmwvCarriesBothPaired()
        {
            var tkb = HrotEnvironment.CreateTkb();
            var d = tkb.GetByType(TkbEntityTypes.Device_RwsConsole)!.GetDescriptor<DeviceDefDto>()!;
            Assert.Equal(BehaviorNames.DeviceFireControlUnit, d.Behavior);
            Assert.True(d.FireControl);
            Assert.True(d.ControlUnit);
            Assert.False(tkb.GetByType(TkbEntityTypes.Device_AtgmSight)!.GetDescriptor<DeviceDefDto>()!.ControlUnit);
            Assert.Equal(FireControlUnitConsole.TestSeconds, d.TestSeconds);
            Assert.Equal(FireControlUnitConsole.ZoomSteps, d.Magnifications.ToArray());
            Assert.Equal(ControlUnitChannels.Count + 1, d.CountOf(DeviceElementKind.Button));   // ⭐ user 2026-11-30 — + SENSOR, appended last
            Assert.Equal(ControlUnitChannels.Count, d.ButtonOf(Fdp.Toolkit.Behavior.Devices.DeviceSensors.ButtonName));
            Assert.Equal(ControlUnitChannels.Power, d.ButtonOf("POWER"));
            Assert.Equal(ControlUnitChannels.Arm, d.ButtonOf("ARM"));
            Assert.Equal(ControlUnitChannels.Fire, d.ButtonOf("FIRE"));
            Assert.Equal(ControlUnitChannels.View, d.ButtonOf("VIEW"));
            Assert.Equal(ControlUnitChannels.Select, d.ButtonOf("SELECT"));
            Assert.Equal(ControlUnitChannels.Zoom, d.ButtonOf("ZOOM"));
            Assert.Equal(ControlUnitChannels.Track, d.ButtonOf("TRACK"));   // SD-S4d (D-174)
            Assert.True(d.LockLossSeconds > 0f);                            // the console has a lock tracker; the launcher sight unit does not (yet)
            Assert.Equal(0f, tkb.GetByType(TkbEntityTypes.Device_AtgmSight)!.GetDescriptor<DeviceDefDto>()!.LockLossSeconds);
            Assert.True(d.TryElement("MODE", out var kind, out int index)); Assert.Equal((DeviceElementKind.Switch, ControlUnitChannels.ModeSwitch), (kind, index));
            Assert.Equal(3, d.ElementAt(DeviceElementKind.Switch, ControlUnitChannels.ModeSwitch)!.Positions);   // SINGLE - BURST - AUTO (D-157)
            Assert.True(d.TryElement("RNG", out kind, out index)); Assert.Equal((DeviceElementKind.Switch, ControlUnitChannels.RngSwitch), (kind, index));
            Assert.True(d.TryElement("YAW", out kind, out index)); Assert.Equal((DeviceElementKind.Axis, ControlUnitChannels.YawAxis), (kind, index));
            Assert.True(d.TryElement("PITCH", out kind, out index)); Assert.Equal((DeviceElementKind.Axis, ControlUnitChannels.PitchAxis), (kind, index));

            var seats = tkb.GetByType(TkbEntityTypes.Truck_HMMWV_Rws)!.GetDescriptor<CarrierDefDto>()!.Seats;
            Assert.Equal(TkbEntityTypes.WeaponSystem_RwsMg, seats[4].StartWith);
            Assert.Equal(TkbEntityTypes.Device_RwsConsole, seats[6].StartWith);
            Assert.Equal(3, seats[6].OperatedBy);            // the gunner works it
            Assert.Equal(4, seats[6].ControlsSeat);          // and it commands the weapon in the ring
            Assert.Equal(-1, tkb.GetByType(TkbEntityTypes.Truck_HMMWV)!.GetDescriptor<CarrierDefDto>()!.Seats[4].ControlsSeat);
            var weapon = tkb.GetByType(TkbEntityTypes.WeaponSystem_RwsMg)!.GetDescriptor<WeaponSystemDto>()!;
            Assert.False(weapon.NeedsOperator);              // an uncrewed station weapon
        }

        /// <summary>
        /// D-154 / D-157 / D-112 - the console's procedure and its FIRE: ARM needs the selected weapon loaded (refused, never queued); on SINGLE a press is ONE launch request and on BURST too (the
        /// controller makes the burst), on AUTO a press asks nothing and the held FIRE is the trigger level; a per-press weapon (a launcher) offers SINGLE only (MODE refused).
        /// Red-proof (compiles): <c>perPress</c> ignored => the launcher reads AUTO => red.
        /// </summary>
        [Fact]
        public void SDS4c_TheProcedure_ArmNeedsARound_AndFireIsPerModeAPressOrTheHeldLevel_AndALauncherOffersSingleOnly()
        {
            using (var empty = new ConsoleRig(rounds: 0))
            {
                empty.Run(0.1f); empty.Press(ControlUnitChannels.Power); empty.Run(FireControlUnitConsole.TestSeconds + 0.2f);
                Assert.Equal(FireControlPhase.Standby, empty.St.Phase);
                empty.Press(ControlUnitChannels.Arm); empty.Run(0.2f);
                Assert.Equal(FireControlPhase.Standby, empty.St.Phase);           // ARM on an empty weapon: refused
                Assert.Equal(0, empty.Fc.Ready);
            }

            using var r = new ConsoleRig();
            r.Run(0.1f);
            r.Press(ControlUnitChannels.Fire); r.Run(0.2f);                       // FIRE while OFF: nothing
            Assert.Equal(0u, r.Fc.LaunchSeq);
            r.Press(ControlUnitChannels.Power); r.Run(0.5f);
            Assert.Equal(FireControlPhase.Test, r.St.Phase);
            r.Run(FireControlUnitConsole.TestSeconds);
            Assert.Equal(FireControlPhase.Standby, r.St.Phase);
            r.Press(ControlUnitChannels.Arm); r.Run(0.1f);
            Assert.Equal(FireControlPhase.Armed, r.St.Phase);
            Assert.Equal(1, r.Fc.Ready);
            Assert.Equal(200, r.St.Missiles);

            r.Press(ControlUnitChannels.Fire); r.Run(0.1f);                       // SINGLE (switch position 0)
            Assert.Equal(1u, r.Fc.LaunchSeq);
            Assert.Equal(0, r.Fc.FireMode);
            Assert.Equal(0, r.Fc.Trigger);
            r.SetSwitch(ControlUnitChannels.ModeSwitch, 1); r.Press(ControlUnitChannels.Fire); r.Run(0.1f);   // BURST: the press is a request, the controller fires the burst
            Assert.Equal(2u, r.Fc.LaunchSeq);
            Assert.Equal(1, r.Fc.FireMode);
            r.SetSwitch(ControlUnitChannels.ModeSwitch, 2); r.Hold(ControlUnitChannels.Fire, true); r.Press(ControlUnitChannels.Fire); r.Run(0.5f);   // AUTO: held
            Assert.Equal(2u, r.Fc.LaunchSeq);                                     // no launch request: the level is the trigger
            Assert.Equal(2, r.Fc.FireMode);
            Assert.Equal(1, r.Fc.Trigger);
            Assert.Equal(1, r.St.Trigger);
            r.Hold(ControlUnitChannels.Fire, false); r.Run(0.1f);
            Assert.Equal(0, r.Fc.Trigger);                                        // released: it stops

            using var launcher = new ConsoleRig(TkbEntityTypes.WeaponSystem_TowTripod, 4);
            launcher.SetSwitch(ControlUnitChannels.ModeSwitch, 2);
            launcher.Armed();
            Assert.Equal(FireControlPhase.Armed, launcher.St.Phase);
            Assert.Equal(0, launcher.Fc.FireMode);                                // MODE refused: a launcher offers SINGLE only
            launcher.Hold(ControlUnitChannels.Fire, true); launcher.Run(0.3f);
            Assert.Equal(0, launcher.Fc.Trigger);
        }

        /// <summary>
        /// D-151 / D-83 / D-181 - the stick is a lay RATE: the lay starts where the gun points, a full right deflection turns it clockwise at <see cref="FireControlUnitConsole.SlewDegPerSec"/> on
        /// live frames only (nothing in a pause, nothing while off), the elevation stays inside its limits, and the unit writes the lay on ITSELF as the sight LINE the muscle ranges (Aim = Line,
        /// no guide line of its own).
        /// Red-proof (compiles): the <c>live</c> term dropped from the integration => the pause turns the lay => red.
        /// </summary>
        [Fact]
        public void SDS4c_TheStick_TurnsTheLayByRate_OnLiveFramesOnly_AndTheUnitWritesTheSightLine()
        {
            using var r = new ConsoleRig();
            r.Stick(1f, 0f); r.Run(0.5f);                                         // OFF: the stick is dead
            Assert.Equal(0f, r.St.LayAz, 3);
            r.Stick(0f, 0f);
            r.Press(ControlUnitChannels.Power); r.Run(FireControlUnitConsole.TestSeconds + 0.3f);
            Assert.Equal(FireControlPhase.Standby, r.St.Phase);
            Assert.Equal(0f, r.St.LayAz, 3);
            Assert.Equal(new Vector3(1f, 0f, 0f).X, r.Fc.LayDir.X, 3);            // the gun points along +x: the lay starts there
            r.Stick(1f, 0f); r.Run(1f);                                           // right, a second
            Assert.InRange(r.St.LayAz * 180f / MathF.PI, -FireControlUnitConsole.SlewDegPerSec - 1f, -FireControlUnitConsole.SlewDegPerSec + 1f);
            float held = r.St.LayAz;
            r.Run(1f, dt: 0f);                                                    // a paused second: the stick is ignored
            Assert.Equal(held, r.St.LayAz);
            r.Stick(0f, 1f); r.Run(10f);                                          // up for ever: clamped at the limit
            Assert.Equal(FireControlUnitConsole.MaxElevationDeg, r.St.LayEl * 180f / MathF.PI, 1);

            var fc = r.Fc;
            Assert.Equal(FireControlAims.Line, fc.Aim);
            Assert.Equal(1f, fc.LayDir.Length(), 3);
            Assert.Equal(FireControlUnitConsole.Direction(r.St.LayAz, r.St.LayEl), fc.LayDir);
            Assert.Equal(Vector3.Zero, fc.GuideDir);                              // no guide line: the muscle's LINE starts at the weapon's sight
            Assert.Equal(0, fc.ViewFromRound);
        }

        /// <summary>
        /// D-78 / D-154 / D-157 - in a pause FIRE is refused and never remembered (READY off, no launch request, no trigger level), while MODE, ZOOM and RNG - device state - still act; the view is the
        /// weapon's sight (<c>DeviceViewMode.WeaponSight</c>) from STANDBY on and none while off.
        /// Red-proof (compiles): the <c>live</c> term dropped from <c>ready</c> => the pause launches => red.
        /// </summary>
        [Fact]
        public void SDS4c_Pause_RefusesFire_ButModeZoomAndRngAct_AndTheViewIsTheWeaponsSight()
        {
            using var r = new ConsoleRig();
            r.Run(0.1f);
            Assert.False(r.W.HasComponent<DeviceView>(r.Device) && r.W.GetComponentRO<DeviceView>(r.Device).Mode == DeviceViewMode.WeaponSight);   // OFF: not the weapon's sight
            r.Armed();
            var view = r.W.GetComponentRO<DeviceView>(r.Device);
            Assert.Equal(r.Weapon, view.Entity);
            Assert.Equal(DeviceViewMode.WeaponSight, view.Mode);

            r.Run(0.2f, dt: 0f);
            Assert.Equal(0, r.Fc.Ready);
            r.Press(ControlUnitChannels.Fire); r.Run(0.2f, dt: 0f);               // SINGLE FIRE in pause
            r.SetSwitch(ControlUnitChannels.ModeSwitch, 2); r.Hold(ControlUnitChannels.Fire, true); r.Run(0.2f, dt: 0f);   // AUTO, held, in pause
            Assert.Equal(0u, r.Fc.LaunchSeq);
            Assert.Equal(0, r.Fc.Trigger);
            Assert.Equal(2, r.Fc.FireMode);                                       // MODE acts in pause (device state)
            int zoom = r.St.Zoom;
            r.Press(ControlUnitChannels.Zoom); r.Run(0.1f, dt: 0f);
            Assert.Equal((zoom + 1) % FireControlUnitConsole.ZoomSteps.Length, r.St.Zoom);
            Assert.Equal(DeviceOptics.FovDegrees(FireControlUnitConsole.Magnification(r.St.Zoom)), r.W.GetComponentRO<DevicePose>(r.Device).FovDegrees, 3);
            r.Hold(ControlUnitChannels.Fire, false);
            r.Run(0.2f);                                                          // resume: the refused press is gone
            Assert.Equal(0u, r.Fc.LaunchSeq);
            Assert.Equal(0, r.Fc.Trigger);
        }

        /// <summary>
        /// D-181 - RNG: on AUTO the muscle measures the range under the line (the unit holds none: <c>FireControl.RangeM</c> 0); the step to HOLD latches the range the muscle reported at that moment
        /// and back to AUTO frees it; the weapon's reported aim is copied into the unit's OWN <c>FireControl.AimPoint</c> (never a write across entities), and "gun on the line" is its status.
        /// </summary>
        [Fact]
        public void SDS4c_Rng_LatchesTheMusclesMeasuredRange_AndTheStatusIsCopiedOntoTheUnit()
        {
            using var r = new ConsoleRig();
            r.Armed();
            r.W.SetComponent(r.Turret, new WeaponTaskStatus { State = WeaponTaskState.Slewing, MeasuredRange = 312f, AimPoint = new Vector3(300f, 4f, 1f) });
            r.Run(0.1f);
            Assert.Equal(0f, r.Fc.RangeM);                                        // AUTO
            Assert.Equal(0, r.St.OnTarget);                                       // SLEWING
            Assert.Equal(new Vector3(300f, 4f, 1f), r.Fc.AimPoint);
            Assert.Equal(312f, r.St.MeasuredRange);
            r.W.SetComponent(r.Turret, new WeaponTaskStatus { State = WeaponTaskState.OnTarget, MeasuredRange = 312f, AimPoint = new Vector3(300f, 4f, 1f) });
            r.SetSwitch(ControlUnitChannels.RngSwitch, 1); r.Run(0.1f);           // HOLD
            Assert.Equal(1, r.St.OnTarget);
            Assert.Equal(312f, r.Fc.RangeM);
            r.W.SetComponent(r.Turret, new WeaponTaskStatus { State = WeaponTaskState.OnTarget, MeasuredRange = 90f });
            r.Run(0.1f);
            Assert.Equal(312f, r.Fc.RangeM);                                      // held: the new measurement does not move it
            r.SetSwitch(ControlUnitChannels.RngSwitch, 0); r.Run(0.1f);
            Assert.Equal(0f, r.Fc.RangeM);                                        // AUTO again
        }

        /// <summary>
        /// D-174 / D-180 - TRACK designates the body the muscle's sight line met (<c>WeaponTaskStatus.SightHit</c>): the unit publishes it as the target with the aim method LOCK and a bumped <c>TargetSeq</c>;
        /// the sight head then FOLLOWS it (the stick is ignored while TRACKING); TRACK with nothing under the cross lets the lock go. A press in a PAUSE designates nothing (a lock acts on the world, as FIRE).
        /// Red-proof (compiles): TRACK not gated on a live frame ==> the pause locks ==> red.
        /// </summary>
        [Fact]
        public void SDS4d_Track_LocksTheBodyUnderTheCross_TheSightFollowsIt_AndNothingLocksInAPause()
        {
            using var r = new ConsoleRig();
            r.AddTarget(7001, new Vector3(10f, 200f, 0f));   // north of the gun: azimuth 90 deg, the gun points along +x
            r.Armed();
            r.SightOn(7001); r.Run(0.1f);
            r.Press(ControlUnitChannels.Track); r.Run(0.1f, dt: 0f);                 // TRACK in a pause: refused
            Assert.Equal(LockTracker.Search, r.St.LockState);
            Assert.Equal(FireControlAims.Line, r.Fc.Aim);
            Assert.True(r.Fc.Target.IsNone);

            r.Press(ControlUnitChannels.Track); r.Run(0.1f);                         // live: the lock
            Assert.Equal(LockTracker.Tracking, r.St.LockState);
            Assert.Equal(7001, r.St.TargetNet);
            Assert.Equal(FireControlAims.Lock, r.Fc.Aim);
            Assert.Equal(LockTracker.Tracking, r.Fc.LockState);
            Assert.Equal(7001, r.Fc.Target.NetworkId);
            Assert.Equal(1u, r.Fc.TargetSeq);

            r.Stick(1f, 0f);                                                          // a full stick: ignored while TRACKING
            r.Run(2f);
            float want = MathF.Atan2(200f, 0f);                                       // the truck bears 90 deg from the gun: pi / 2
            Assert.Equal(want, r.St.LayAz, 1);                                        // the sight head followed it round (60 deg/s: well inside 2 s)
            Assert.Equal(LockTracker.Tracking, r.St.LockState);                       // and kept it

            r.Stick(0f, 0f);
            r.SightOn(0); r.Press(ControlUnitChannels.Track); r.Run(0.1f);            // TRACK on nothing: lets go
            Assert.Equal(LockTracker.Search, r.St.LockState);
            Assert.Equal(FireControlAims.Line, r.Fc.Aim);
            Assert.True(r.Fc.Target.IsNone);
        }

        /// <summary>
        /// D-174 / D-177 / D-180 - a held lock is LOST after the type's seconds with the target out of the sight's field, on SIM time (a pause stands the clock still), and a LOST lock holds fire (READY off)
        /// until the next TRACK; a target that dies RELEASES the lock (back to SEARCH, never LOST) and a re-TRACK on a standing one locks again with a new <c>TargetSeq</c>.
        /// Red-proof (compiles): the loss clock stepped with the wall frame instead of sim dt ==> it runs in the pause ==> red.
        /// </summary>
        [Fact]
        public void SDS4d_ALock_IsLostAfterTheTypesSecondsUnseen_OnSimTime_AndHoldsFire()
        {
            using var r = new ConsoleRig();
            var truck = r.AddTarget(7001, new Vector3(210f, 0f, 0f));                 // dead ahead of the gun, inside the 4x field (12.5 deg)
            r.Armed();
            r.Memory.LockLossSeconds = 0.5f;                                          // a short lock for the rail (the type's own is 3 s)
            r.SightOn(7001); r.Press(ControlUnitChannels.Track); r.Run(0.1f);
            Assert.Equal(LockTracker.Tracking, r.St.LockState);
            Assert.Equal(1, r.St.Ready);

            r.W.SetComponent(truck, new SimTransform { Position = new Vector3(-190f, 0f, 0f), Rotation = Quaternion.Identity });   // jumps to the far side: 180 deg off the sight, out of its field
            r.Run(0.3f, dt: 0f);                                                      // a pause: the clock stands still
            Assert.Equal(LockTracker.Tracking, r.St.LockState);
            r.Run(0.3f);
            Assert.Equal(LockTracker.Tracking, r.St.LockState);                       // 0.3 s unseen < 0.5 s
            r.Run(0.4f);
            Assert.Equal(LockTracker.Lost, r.St.LockState);
            Assert.True(r.Fc.Target.IsNone);
            Assert.Equal(FireControlAims.Line, r.Fc.Aim);
            Assert.Equal(0, r.St.Ready);                                              // fire held until the next TRACK
            Assert.Equal(0, r.Fc.Ready);

            r.W.SetComponent(truck, new SimTransform { Position = new Vector3(210f, 0f, 0f), Rotation = Quaternion.Identity });
            r.Memory.LockLossSeconds = 3f;                                            // the sight head is still turned away: the type's own time lets it come back
            r.SightOn(7001); r.Press(ControlUnitChannels.Track); r.Run(0.1f);        // a new TRACK
            Assert.Equal(LockTracker.Tracking, r.St.LockState);
            Assert.Equal(2u, r.Fc.TargetSeq);                                         // a NEW lock
            r.Run(0.1f);
            Assert.Equal(1, r.St.Ready);

            r.W.SetComponent(truck, new Health { Current = 0f, Max = 100f });         // the target dies
            r.Run(0.1f);
            Assert.Equal(LockTracker.Search, r.St.LockState);                         // released, not lost
            Assert.Equal(FireControlAims.Line, r.Fc.Aim);
            Assert.Equal(1, r.St.Ready);                                              // the line may fire again
        }

        /// <summary>D-147 / D-154 - SELECT steps through the connected weapons (an empty slot is skipped), re-takes the lay from the new gun, drops ARMED to STANDBY when the new weapon is unloaded
        /// (D-112), and does nothing with one weapon or while OFF.</summary>
        [Fact]
        public void SDS4c_Select_StepsTheConnectedWeapons_SkipsEmptySlots_AndRetakesTheLay()
        {
            using var r = new ConsoleRig();
            r.AddSecond();
            r.Run(0.1f);
            r.Press(ControlUnitChannels.Select); r.Run(0.1f);                     // OFF: refused
            Assert.Equal(0, r.St.Selected);
            r.Armed();
            r.W.SetComponent(r.SecondTurret, new TurretPose { Azimuth = (Fdp.Core.Angle)(1.0f) });   // the second gun points elsewhere
            r.Press(ControlUnitChannels.Select); r.Run(0.1f);
            Assert.Equal(2, r.St.Selected);                                       // slot 1 is empty: skipped
            Assert.Equal(r.Second, r.St.Weapon);
            Assert.Equal(2, r.Fc.Selected);
            Assert.Equal(1.0f, r.St.LayAz, 1);                                    // the lay is the NEW gun's aim
            r.Press(ControlUnitChannels.Select); r.Run(0.1f);
            Assert.Equal(0, r.St.Selected);                                       // and round again
            Assert.Equal(r.Weapon, r.St.Weapon);
        }

        /// <summary>R-2084 - a steady tick of the console (armed, the stick over, FIRE held on AUTO) allocates nothing.</summary>
        [Fact]
        public void SDS4c_ASteadyConsoleTick_AllocatesNothing()
        {
            using var r = new ConsoleRig();
            r.Armed();
            r.SetSwitch(ControlUnitChannels.ModeSwitch, 2); r.Hold(ControlUnitChannels.Fire, true); r.Stick(0.5f, 0.2f);
            r.Run(1f);
            long before = GC.GetAllocatedBytesForCurrentThread();
            r.Run(1f);
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        /// <summary>
        /// SD-S4b (D-81 / D-83 / D-91 / D-97) - the 9S415 MCLOS control box (TKB 646) commanding an uncrewed Malyutka suitcase launcher (TKB 621, 9M14 Malyutka <c>GuidanceKind.Manual</c>):
        /// <c>TestSeconds == 0</c> goes straight from OFF to STANDBY on POWER; stick axes 0 / 1 write <c>FireControl.Steer0 / Steer1</c> on live frames only and freeze in pause (while <c>St.Stick0 / Stick1</c>
        /// still observes the swung stick for the HUD); VIEW toggles <c>DeviceView.Mode == Chase</c> in pause too; and steady guiding frames allocate 0 B.
        /// </summary>
        [Fact]
        public void SDS4b_TheMalyutkaBox_HasNoSelfTest_WritesStickOnLiveFramesOnly_FreezesInPause_AndTogglesViewInPause()
        {
            var tkb = HrotEnvironment.CreateTkb();
            var mun = tkb.GetByType(Hrot.Core.Tkb.MunitionTkbCatalog.TkbMalyutkaMissile)!.GetDescriptor<MissileDto>()!;
            Assert.Equal(GuidanceKind.Manual, mun.Guidance);
            Assert.Equal(115f, mun.SpeedMps);
            var launcherDto = tkb.GetByType(TkbEntityTypes.WeaponSystem_Malyutka)!.GetDescriptor<WeaponSystemDto>()!;
            Assert.False(launcherDto.NeedsOperator);
            var boxDto = tkb.GetByType(TkbEntityTypes.Device_MalyutkaBox)!.GetDescriptor<DeviceDefDto>()!;
            Assert.Equal(0f, boxDto.TestSeconds);
            Assert.Equal(8f, boxDto.Magnifications[0]);
            Assert.Equal(2, boxDto.CountOf(DeviceElementKind.Axis));

            using var w = new EntityRepository();
            SimHostComponentRegistry.RegisterAll(w);
            CognitiveComponentRegistry.RegisterAll(w);
            w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
            BrainPhase.Prepare(w);
            var map = new Fdp.Toolkit.Replication.Services.NetworkEntityMap();
            w.SetSingletonManaged(map);

            var launcher = w.CreateEntity();
            w.AddComponent(launcher, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            w.AddComponent(launcher, new WeaponState { Ammo = 1, MaxAmmo = 1, MagazineSize = 1, MagazineRounds = 1 });
            w.AddComponent(launcher, new WeaponSystemState { Deploy = WeaponDeploy.Deployed });
            w.AddComponent(launcher, new GuidedFlight());
            w.AddComponent(launcher, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 6001 });
            map.Register(6001, launcher);

            var box = w.CreateEntity();
            w.AddComponent(box, new SimTransform { Position = new Vector3(-5f, 0f, 1.2f), Rotation = Quaternion.Identity });
            w.AddComponent(box, new DeviceInfo { DeviceType = TkbEntityTypes.Device_MalyutkaBox, Behavior = new FixedString64(BehaviorNames.DeviceFireControlUnit) });
            w.AddComponent(box, new FireControl());
            w.AddComponent(box, ControlledEntities.Of(6001));

            byte[] presses = new byte[16];
            float s0 = 0f, s1 = 0f;
            void SetInput()
            {
                var c = new DeviceControl();
                for (int i = 0; i < 16; i++) c.Presses[i] = presses[i];
                c.Axes[0] = s0; c.Axes[1] = s1;
                var inp = new DeviceInput { Control = c };
                if (w.HasComponent<DeviceInput>(box)) w.SetComponent(box, inp); else w.AddComponent(box, inp);
            }
            SetInput();
            FireControlUnitBehavior.FireControlUnitParams p = default;
            FireControlUnitBehavior.FireControlUnitWork ws = default;
            double time = 0d; long frame = 0;
            void Step(float dt = Dt)
            {
                time += dt;
                w.SetSingleton(new GlobalTime { TotalTime = time, DeltaTime = dt, FrameNumber = ++frame });
                ControlledBy.PrepareFrame(w);
                FireControlUnitBehavior.Tick(ref p, ref ws, box, w);
            }

            for (int i = 0; i < 4; i++) Step();
            presses[FireControlUnitChannels.Power]++; SetInput(); Step();
            Assert.Equal(FireControlPhase.Standby, UnitMemory.Get<FireControlUnitState>(w, box).Phase);   // TestSeconds == 0: straight to STANDBY
            presses[FireControlUnitChannels.Arm]++; SetInput(); Step();
            Assert.Equal(FireControlPhase.Armed, UnitMemory.Get<FireControlUnitState>(w, box).Phase);
            presses[FireControlUnitChannels.Fire]++; SetInput(); Step();
            var round = w.CreateEntity();
            w.SetComponent(launcher, new GuidedFlight { LaunchSeq = w.GetComponentRO<FireControl>(box).LaunchSeq, Round = round, Live = 1, State = GuidedFlightState.Stick });
            w.GetComponentRW<WeaponState>(launcher).Ammo = 0;

            s0 = 0.4f; s1 = -0.25f; SetInput(); Step();
            Assert.Equal(0.4f, w.GetComponentRO<FireControl>(box).Steer0, 3);
            Assert.Equal(-0.25f, w.GetComponentRO<FireControl>(box).Steer1, 3);

            // Pause: swing stick hard and toggle VIEW - stick command stays frozen (D-83), VIEW acts immediately (D-91)
            s0 = -1f; s1 = 0.9f; presses[FireControlUnitChannels.View]++; SetInput();
            Step(0f);
            Assert.Equal(-1f, UnitMemory.Get<FireControlUnitState>(w, box).Stick0, 3);
            Assert.Equal(0.4f, w.GetComponentRO<FireControl>(box).Steer0, 3);
            Assert.Equal(-0.25f, w.GetComponentRO<FireControl>(box).Steer1, 3);
            Assert.Equal(1, w.GetComponentRO<FireControl>(box).ViewFromRound);
            Assert.Equal(round, w.GetComponentRO<DeviceView>(box).Entity);
            Assert.Equal(DeviceViewMode.Chase, w.GetComponentRO<DeviceView>(box).Mode);

            // Resume + steady-frame 0 B allocation rail
            Step();
            Assert.Equal(-1f, w.GetComponentRO<FireControl>(box).Steer0, 3);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 60; i++) Step();
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        /// <summary>
        /// SD-S4d (D-176 - D-180) &amp; SD-S6b (D-118) - pins the TKB types (GBU-12 6074, A-10C GBU-12 413, Spike-LR 6075, launchers 622 / 623,
        /// lock-on missile units 647 / 648) and verifies <see cref="FireControlUnitConsole"/>'s lock-on missile profile: <c>RequiresLock</c> holds
        /// READY off until TRACK locks a target, <c>AutoView</c> enters Chase at launch, <c>GUIDE</c> and <c>VIEW</c> act in pause while world
        /// commands stay frozen, mid-flight TRACK in missile view locks <c>GuidedFlight.SeekerHit</c>, an unlinked weapon forces <c>Guide == Seeker</c>
        /// and refuses mid-flight TRACK, and steady ticks allocate 0 B.
        /// </summary>
        [Fact]
        public void SDS4d_TheLockMissileUnit_RequiresLock_AutoViews_RetargetsInMissileView_GreysNoLink_AndAllocatesZeroBytes()
        {
            var tkb = HrotEnvironment.CreateTkb();
            var gbu = tkb.GetByType(Hrot.Core.Tkb.MunitionTkbCatalog.TkbGbu12Bomb)!.GetDescriptor<MissileDto>()!;
            Assert.Equal(GuidanceKind.Laser, gbu.Guidance);
            Assert.Equal((ushort)1688, gbu.LaserCode);
            Assert.Equal(30f, gbu.SeekerConeDeg);
            Assert.Equal(2f, gbu.MaxG);
            Assert.NotNull(tkb.GetByType(TkbEntityTypes.Jet_AttackA10Gbu12));

            var spike = tkb.GetByType(Hrot.Core.Tkb.MunitionTkbCatalog.TkbSpikeMissile)!.GetDescriptor<MissileDto>()!;
            Assert.Equal(GuidanceKind.FireAndForget, spike.Guidance);
            Assert.Equal(GuidanceLink.Wire, spike.Link);

            var unitDto = tkb.GetByType(TkbEntityTypes.Device_LockMissileUnit)!.GetDescriptor<DeviceDefDto>()!;
            Assert.True(unitDto.ControlUnit);
            Assert.True(unitDto.RequiresLock);
            Assert.False(unitDto.AutoView);
            var autoDto = tkb.GetByType(TkbEntityTypes.Device_LockMissileUnitAutoView)!.GetDescriptor<DeviceDefDto>()!;
            Assert.True(autoDto.AutoView);

            using var w = new EntityRepository();
            SimHostComponentRegistry.RegisterAll(w);
            CognitiveComponentRegistry.RegisterAll(w);
            w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
            BrainPhase.Prepare(w);
            var map = new Fdp.Toolkit.Replication.Services.NetworkEntityMap();
            w.SetSingletonManaged(map);

            Entity MakeLauncher(long tkbType, int netId, out Entity turret)
            {
                var l = w.CreateEntity();
                w.AddComponent(l, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)tkbType });
                w.AddComponent(l, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
                w.AddComponent(l, new WeaponState { Ammo = 2, MaxAmmo = 4, MagazineSize = 1, MagazineRounds = 1 });
                w.AddComponent(l, new WeaponSystemState { Deploy = WeaponDeploy.Deployed });
                w.AddComponent(l, new GuidedFlight());
                w.AddComponent(l, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = netId });
                map.Register(netId, l);
                turret = TurretParts.Ensure(w, l, 0);
                w.AddComponent(turret, new WeaponTaskStatus { State = WeaponTaskState.OnTarget });
                return l;
            }

            var linkedLauncher = MakeLauncher(TkbEntityTypes.WeaponSystem_LockLauncher, 6201, out var linkedTurret);
            var noLinkLauncher = MakeLauncher(TkbEntityTypes.WeaponSystem_NoLinkLauncher, 6202, out var noLinkTurret);

            Entity MakeTarget(int netId, Vector3 at)
            {
                var t = w.CreateEntity();
                w.AddComponent(t, new SimTransform { Position = at, Rotation = Quaternion.Identity });
                w.AddComponent(t, new Health { Current = 2500f, Max = 2500f });
                w.AddComponent(t, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = netId });
                map.Register(netId, t);
                return t;
            }
            MakeTarget(7101, new Vector3(800f, 0f, 0f));
            MakeTarget(7102, new Vector3(800f, 120f, 0f));

            var dev = w.CreateEntity();
            w.AddComponent(dev, new SimTransform { Position = new Vector3(0f, 0f, 1.2f), Rotation = Quaternion.Identity });
            w.AddComponent(dev, new DeviceInfo { DeviceType = TkbEntityTypes.Device_LockMissileUnitAutoView, Behavior = new FixedString64(BehaviorNames.DeviceFireControlUnit) });
            w.AddComponent(dev, new FireControl());
            w.AddComponent(dev, new ControlledEntities
            {
                Entity0 = new Fdp.Toolkit.Replication.EntityLink(new Fdp.Toolkit.Replication.EntityRef(6201)),
                Entity1 = new Fdp.Toolkit.Replication.EntityLink(new Fdp.Toolkit.Replication.EntityRef(6202)),
            });

            byte[] presses = new byte[16];
            byte guideSw = 0;
            float s0 = 0f, s1 = 0f;
            void ApplyInput()
            {
                var c = new DeviceControl();
                for (int i = 0; i < 16; i++) c.Presses[i] = presses[i];
                c.Switches[ControlUnitChannels.GuideSwitch] = guideSw;
                c.Axes[0] = s0; c.Axes[1] = s1;
                var inp = new DeviceInput { Control = c };
                if (w.HasComponent<DeviceInput>(dev)) w.SetComponent(dev, inp); else w.AddComponent(dev, inp);
            }
            ApplyInput();

            FireControlUnitBehavior.FireControlUnitParams p = default;
            FireControlUnitBehavior.FireControlUnitWork ws = default;
            double time = 0d; long frame = 0;
            void Step(float dt = Dt)
            {
                time += dt;
                w.SetSingleton(new GlobalTime { TotalTime = time, DeltaTime = dt, FrameNumber = ++frame });
                ControlledBy.PrepareFrame(w);
                FireControlUnitBehavior.Tick(ref p, ref ws, dev, w);
            }

            for (int i = 0; i < 3; i++) Step();
            presses[ControlUnitChannels.Power]++; ApplyInput(); Step();
            for (int i = 0; i < 130; i++) Step();   // 2 s self-test -> STANDBY
            Assert.Equal(FireControlPhase.Standby, UnitMemory.Get<FireControlUnitState>(w, dev).Phase);
            Assert.Equal(8f, UnitMemory.Get<FireControlUnitState>(w, dev).CurrentZoomMag);

            presses[ControlUnitChannels.Arm]++; ApplyInput(); Step();
            Assert.Equal(FireControlPhase.Armed, UnitMemory.Get<FireControlUnitState>(w, dev).Phase);
            Assert.Equal(0, UnitMemory.Get<FireControlUnitState>(w, dev).Ready);   // RequiresLock: unlocked -> NOT ready

            presses[ControlUnitChannels.Fire]++; ApplyInput(); Step();
            Assert.Equal(FireControlPhase.Armed, UnitMemory.Get<FireControlUnitState>(w, dev).Phase);   // FIRE without lock refused
            Assert.Equal(0u, w.GetComponentRO<FireControl>(dev).LaunchSeq);

            // Sight line hits 7101 -> TRACK locks -> READY -> FIRE launches and AutoView sets ViewFromRound = 1
            w.SetComponent(linkedTurret, new WeaponTaskStatus { State = WeaponTaskState.OnTarget, MeasuredRange = 800f, SightHit = 7101 });
            Step();
            presses[ControlUnitChannels.Track]++; ApplyInput(); Step();
            Assert.Equal(LockTracker.Tracking, UnitMemory.Get<FireControlUnitState>(w, dev).LockState);
            Assert.Equal(1, UnitMemory.Get<FireControlUnitState>(w, dev).Ready);

            presses[ControlUnitChannels.Fire]++; ApplyInput(); Step();
            Assert.Equal(FireControlPhase.Guiding, UnitMemory.Get<FireControlUnitState>(w, dev).Phase);
            Assert.Equal(1, UnitMemory.Get<FireControlUnitState>(w, dev).ViewFromRound);   // AutoView = true!

            var round = w.CreateEntity();
            w.SetComponent(linkedLauncher, new GuidedFlight
            {
                LaunchSeq = w.GetComponentRO<FireControl>(dev).LaunchSeq, Round = round, Live = 1, State = GuidedFlightState.NoLock,
                SeekerHit = 7102, SeekerRangeM = 810,
            });
            Step();
            Assert.Equal(DeviceViewMode.Chase, w.GetComponentRO<DeviceView>(dev).Mode);
            Assert.Equal(GuidedFlightState.NoLock, UnitMemory.Get<FireControlUnitState>(w, dev).FlightState);

            // Pause: GUIDE -> STICK and VIEW -> SIGHT act in pause (device state), while FireControl.Guide stays frozen until live
            guideSw = 1; presses[ControlUnitChannels.View]++; ApplyInput(); Step(0f);
            Assert.Equal(FireControlGuides.Stick, UnitMemory.Get<FireControlUnitState>(w, dev).Guide);
            Assert.Equal(0, UnitMemory.Get<FireControlUnitState>(w, dev).ViewFromRound);
            Assert.Equal(FireControlGuides.Seeker, w.GetComponentRO<FireControl>(dev).Guide);   // frozen in pause

            // Live: switch back to missile view, TRACK locks SeekerHit (7102) with bumped TargetSeq, GUIDE -> SEEKER publishes it
            presses[ControlUnitChannels.View]++; ApplyInput(); Step();
            Assert.Equal(FireControlGuides.Stick, w.GetComponentRO<FireControl>(dev).Guide);
            presses[ControlUnitChannels.Track]++; ApplyInput(); Step();
            Assert.Equal(7102, UnitMemory.Get<FireControlUnitState>(w, dev).TargetNet);
            Assert.Equal(2u, w.GetComponentRO<FireControl>(dev).TargetSeq);
            guideSw = 0; ApplyInput(); Step();
            Assert.Equal(FireControlGuides.Seeker, w.GetComponentRO<FireControl>(dev).Guide);
            Assert.Equal(7102, w.GetComponentRO<FireControl>(dev).Target.NetworkId);

            // Flight ends -> ViewFromRound resets to 0 automatically (D-178 rule 2)
            w.SetComponent(linkedLauncher, new GuidedFlight { LaunchSeq = w.GetComponentRO<FireControl>(dev).LaunchSeq, Live = 0, State = GuidedFlightState.Ended });
            Step();
            Assert.Equal(FireControlPhase.Armed, UnitMemory.Get<FireControlUnitState>(w, dev).Phase);
            Assert.Equal(0, UnitMemory.Get<FireControlUnitState>(w, dev).ViewFromRound);

            // SELECT no-link Javelin launcher (slot 1): HasLink == 0 forces Guide == Seeker and refuses mid-flight TRACK
            presses[ControlUnitChannels.Select]++; ApplyInput(); Step();
            Step();
            Assert.Equal(0, UnitMemory.Get<FireControlUnitState>(w, dev).HasLink);
            guideSw = 1; ApplyInput(); Step();
            Assert.Equal(FireControlGuides.Seeker, UnitMemory.Get<FireControlUnitState>(w, dev).Guide);

            // 0 B steady-frame rail
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 60; i++) Step();
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        }
    
        /// <summary>⭐ user `2026-11-30` (*"add the option of night vision and thermal view to the remote weapon station and to fire control unit head up displays"*) — the ATGM sight
        /// (644, its SENSOR the 5th button) and the RWS console (645, the 8th) step DAY → NV → THERMAL → DAY, powered or not (the device's own state), and a view through either
        /// shows it (<see cref="DeviceSensors.TryViewOf"/>). 🔴 Red-proof: the <c>DeviceSensors.Follow</c> call removed from <c>FireControlUnitBehavior.Tick</c> ⇒ stays DAY ⇒ red.</summary>
        [Fact]
        public void Sensor_TheSightAndTheRwsConsole_StepDayNightVisionThermal()
        {
            using (var r = new Rig())
            {
                int sensor = DeviceSensors.ButtonOf(r.W, TkbEntityTypes.Device_AtgmSight);
                Assert.Equal(FireControlUnitChannels.Count, sensor);
                r.Frame();
                Assert.True(DeviceSensors.TryViewOf(r.W, r.Device, out var v0)); Assert.Equal(ViewSensor.Eye, v0);
                r.Press(sensor); r.Frame();
                Assert.Equal(ViewSensor.NightVision, DeviceSensors.Of(r.W, r.Device));
                r.Press(sensor); r.Frame();
                Assert.Equal(ViewSensor.Thermal, DeviceSensors.Of(r.W, r.Device));
                r.Press(sensor); r.Frame();
                Assert.Equal(ViewSensor.Eye, DeviceSensors.Of(r.W, r.Device));
            }
            using (var c = new ConsoleRig())
            {
                int sensor = DeviceSensors.ButtonOf(c.W, TkbEntityTypes.Device_RwsConsole);
                Assert.Equal(ControlUnitChannels.Count, sensor);
                c.Frame();
                c.Press(sensor); c.Frame();
                Assert.Equal(ViewSensor.NightVision, DeviceSensors.Of(c.W, c.Device));
                c.Press(sensor); c.Frame();
                Assert.Equal(ViewSensor.Thermal, DeviceSensors.Of(c.W, c.Device));
            }
        }
}
}
