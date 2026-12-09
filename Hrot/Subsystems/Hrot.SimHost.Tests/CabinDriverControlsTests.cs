using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Behavior.Possession;
using Fdp.Toolkit.Behavior.Systems;
using Fdp.Toolkit.Blueprints.Partitioning;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.AI.Behaviors.Brains;
using Hrot.AI.Behaviors.Devices.DriverControls;
using Hrot.CGF.Configuration;
using Hrot.Map.Common;
using Hrot.Map.Definitions.Behavior;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐⭐ CE-4748 (docs/designs/training/DESIGN_Training_Stations_And_Equipment.md §21 E-63 – E-65, §19 TST-10) — THE DRIVER DEVICE and the CABIN VEHICLE driven
    /// through it: the types (the device's elements in channel order; the cabin HMMWV's two device stations and its brain), the device's logic (axes, the GEAR
    /// switch, ENGINE, <c>Operated</c>) and the vehicle's brain (its own <c>ManualDrive</c> from the device only while operated; only the driver's device drives),
    /// end to end through the production possession, brain and device ticks (the parallel checks, 0 B). The motion itself is CE-4747's kinematics rails.
    /// </summary>
    public sealed class CabinDriverControlsTests
    {
        private const float Dt = 1f / 60f;
        private const int Station = 20;

        private sealed class Rig : IDisposable
        {
            public readonly EntityRepository W = new();
            public readonly Entity Vehicle, Driver, Device, GunnerDevice;
            public DriverControlsBehavior.DriverControlsParams Dp;
            public DriverControlsBehavior.DriverControlsWork Dw;
            public CabinVehicleBehavior.CabinParams Cp;
            public double Time;
            private readonly byte[] _presses = new byte[16];
            private readonly byte[] _switches = new byte[8];
            private readonly float[] _axes = new float[4];

            public Rig()
            {
                SimHostComponentRegistry.RegisterAll(W);
                CognitiveComponentRegistry.RegisterAll(W);
                BlueprintTierTable.RegisterAll(W);
                W.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(HrotEnvironment.CreateTkb());
                BrainPhase.Prepare(W);

                // the cabin HMMWV as its type builds it: the driver device in station 6 (operated by the Driver seat 5), a designator-like device in station 7
                Vehicle = W.CreateEntity();
                W.AddComponent(Vehicle, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
                W.AddComponent(Vehicle, new NavigationIntent());
                var stations = new CarrierStations { StationMask = (ushort)((1 << 6) | (1 << 7)) };
                stations.Seats[6] = new StationSeat { OperatedBy = 5 };
                stations.Seats[7] = new StationSeat { OperatedBy = 3 };
                W.AddComponent(Vehicle, stations);

                Device = NewDevice(TkbEntityTypes.Device_DriverControls, BehaviorNames.DeviceDriverControls, seat: 6);
                W.AddComponent(Device, new DriveControl { Engine = 1 });   // as DeviceTkbTranslator creates a driver device (DriverControls = true)
                GunnerDevice = NewDevice(TkbEntityTypes.Device_LaserDesignator, BehaviorNames.DeviceDesignator, seat: 7);

                Driver = W.CreateEntity();   // the trainee's man in the Driver seat, his body held by the station (the device's operator, DeviceOperators ③)
                W.AddComponent(Driver, new IsEmbarkedTag { VehicleEntity = Vehicle, Seat = 5 });
                W.AddComponent(Driver, new PossessedBy { StationNodeId = (StationId)Station, Mode = PossessionMode.Fps, Epoch = 1 });

                var seats = new PassengerBuffer { Count = 3 };
                seats.Passengers[5] = Driver; seats.Passengers[6] = Device; seats.Passengers[7] = GunnerDevice;
                W.AddComponent(Vehicle, seats);
                Input();
            }

            private Entity NewDevice(long type, string behavior, int seat)
            {
                var d = W.CreateEntity();
                W.AddComponent(d, new SimTransform { Position = new Vector3(0.75f, 0.45f, 0.9f), Rotation = Quaternion.Identity });
                W.AddComponent(d, new DeviceInfo { DeviceType = type, Behavior = new FixedString64(behavior) });
                W.AddComponent(d, new IsEmbarkedTag { VehicleEntity = Vehicle, Seat = (byte)seat });
                return d;
            }

            public DriveControl Dc => W.GetComponentRO<DriveControl>(Device);
            public ManualDrive Drive => W.HasComponent<ManualDrive>(Vehicle) ? W.GetComponentRO<ManualDrive>(Vehicle) : default;

            public void Operated(bool on)
            {
                if (on) { if (!W.HasComponent<PossessedBy>(Device)) W.AddComponent(Device, new PossessedBy { StationNodeId = (StationId)Station, Mode = PossessionMode.Operated, Epoch = 1 }); }
                else if (W.HasComponent<PossessedBy>(Device)) W.RemoveComponent<PossessedBy>(Device);
            }

            public void Press(int button) { _presses[button]++; Input(); }
            public void Gear(int position) { _switches[DriverControlsChannels.SwitchGear] = (byte)position; Input(); }
            public void Axes(float steer = 0f, float throttle = 0f, float brake = 0f, float clutch = 0f)
            {
                _axes[0] = steer; _axes[1] = throttle; _axes[2] = brake; _axes[3] = clutch;
                Input();
            }

            private void Input()
            {
                var c = new DeviceControl();
                for (int i = 0; i < 16; i++) c.Presses[i] = _presses[i];
                for (int i = 0; i < 8; i++) c.Switches[i] = _switches[i];
                for (int i = 0; i < 4; i++) c.Axes[i] = _axes[i];
                var input = new DeviceInput { Control = c };
                if (W.HasComponent<DeviceInput>(Device)) W.SetComponent(Device, input); else W.AddComponent(Device, input);
            }

            /// <summary>One frame: the device's logic, then the vehicle's brain (it reads the device's command).</summary>
            public void Frame()
            {
                Time += Dt;
                W.SetSingleton(new GlobalTime { TotalTime = Time, DeltaTime = Dt });
                Assert.Equal(Fbt.NodeStatus.Running, DriverControlsBehavior.Tick(ref Dp, ref Dw, Device, W));
                Assert.Equal(Fbt.NodeStatus.Running, CabinVehicleBehavior.Drive(ref Cp, Vehicle, W));
            }

            public void Dispose() => W.Dispose();
        }

        /// <summary>The driver device's type names its behaviour and its elements in the channel order the behaviour reads (3 buttons, the 6-position GEAR switch, 4 axes,
        /// its command created with it); the cabin HMMWV holds it in station 6 operated by the Driver seat (5), the laser designator in station 7 operated by the Gunner
        /// (3), its roof ring empty, and its brain is <c>CabinVehicle</c>. 🔴 Mutation: an element reordered ⇒ red.</summary>
        [Fact]
        public void CE4748_TheTypes_TheDeviceElementsInChannelOrder_AndTheCabinHmmwvsTwoStations()
        {
            var tkb = HrotEnvironment.CreateTkb();
            var d = tkb.GetByType(TkbEntityTypes.Device_DriverControls)!.GetDescriptor<DeviceDefDto>()!;
            Assert.Equal(BehaviorNames.DeviceDriverControls, d.Behavior);
            Assert.True(d.DriverControls);
            Assert.Equal(DriverControlsChannels.Count, d.CountOf(DeviceElementKind.Button));
            Assert.Equal(DriverControlsChannels.Engine, d.ButtonOf("ENGINE"));
            Assert.Equal(DriverControlsChannels.Lights, d.ButtonOf("LIGHTS"));
            Assert.Equal(DriverControlsChannels.Horn, d.ButtonOf("HORN"));
            Assert.True(d.TryElement("GEAR", out var kind, out int index)); Assert.Equal((DeviceElementKind.Switch, DriverControlsChannels.SwitchGear), (kind, index));
            Assert.Equal(DriveGears.Positions, d.ElementAt(DeviceElementKind.Switch, DriverControlsChannels.SwitchGear)!.Positions);
            foreach (var (name, axis) in new[] { ("STEER", DriverControlsChannels.AxisSteer), ("THROTTLE", DriverControlsChannels.AxisThrottle),
                                                 ("BRAKE", DriverControlsChannels.AxisBrake), ("CLUTCH", DriverControlsChannels.AxisClutch) })
            {
                Assert.True(d.TryElement(name, out kind, out index)); Assert.Equal((DeviceElementKind.Axis, axis), (kind, index));
            }

            var cabin = tkb.GetByType(TkbEntityTypes.Truck_HMMWV_Cabin)!;
            var seats = cabin.GetDescriptor<CarrierDefDto>()!.Seats;
            Assert.Equal(SeatRole.Driver, seats[5].Role);
            Assert.Equal((TkbEntityTypes.Device_DriverControls, 5), (seats[6].StartWith, (int)seats[6].OperatedBy));
            Assert.Equal((TkbEntityTypes.Device_LaserDesignator, 3), (seats[7].StartWith, (int)seats[7].OperatedBy));
            Assert.Equal(0L, seats[4].StartWith);   // no weapon in the roof ring (R-4302)
            Assert.Equal(BehaviorNames.CabinVehicle, cabin.GetDescriptor<BehaviorProfileDto>()?.DefaultSop);
        }

        /// <summary>⭐ CE-4827 (training stations §20a E-4798, R-4313) — the FIRE-CONTROL cabin HMMWV (123): the designator cabin's indices (the driver device at 6 ← Driver 5, the Commander seat 8), the roof ring (4) holding the uncrewed
        /// RWS MG, the RWS console at 7 ← Gunner 3 commanding seat 4, NO laser designator anywhere, the Gunner seat NOT crewed (a trainee takes it), the same brain; the designator cabin (122) keeps its designator at 7.
        /// 🔴 Mutation: station 7 starting the laser designator instead of the console ⇒ red.</summary>
        [Fact]
        public void CE4827_TheFireControlCabin_HasTheRwsConsoleOnTheGunnerSeat_AndNoDesignator()
        {
            var tkb = HrotEnvironment.CreateTkb();
            var cabin = tkb.GetByType(TkbEntityTypes.Truck_HMMWV_CabinRws)!;
            var seats = cabin.GetDescriptor<CarrierDefDto>()!.Seats;
            Assert.Equal(9, seats.Count);
            Assert.Equal(TkbEntityTypes.WeaponSystem_RwsMg, seats[4].StartWith);                    // the uncrewed RWS MG in the roof ring
            Assert.Equal((SeatRole.Gunner, 0L), (seats[3].Role, seats[3].StartWith));                // the gunner seat is EMPTY: a trainee takes it
            Assert.Equal(SeatRole.Driver, seats[5].Role); Assert.Equal(0L, seats[5].StartWith);
            Assert.Equal((TkbEntityTypes.Device_DriverControls, 5), (seats[6].StartWith, (int)seats[6].OperatedBy));
            Assert.Equal((TkbEntityTypes.Device_RwsConsole, 3, 4), (seats[7].StartWith, (int)seats[7].OperatedBy, (int)seats[7].ControlsSeat));
            Assert.Equal(SeatRole.Commander, seats[8].Role);
            foreach (var seat in seats) Assert.NotEqual(TkbEntityTypes.Device_LaserDesignator, seat.StartWith);
            Assert.Equal(BehaviorNames.CabinVehicle, cabin.GetDescriptor<BehaviorProfileDto>()?.DefaultSop);

            // the designator cabin is unchanged: its designator at 7, its roof ring empty, its Commander seat the same place
            var old = tkb.GetByType(TkbEntityTypes.Truck_HMMWV_Cabin)!.GetDescriptor<CarrierDefDto>()!.Seats;
            Assert.Equal((TkbEntityTypes.Device_LaserDesignator, 3, -1), (old[7].StartWith, (int)old[7].OperatedBy, (int)old[7].ControlsSeat));
            Assert.Equal(0L, old[4].StartWith);
            Assert.Equal((old[8].X, old[8].Y, old[8].Z), (seats[8].X, seats[8].Y, seats[8].Z));
            Assert.Equal((old[6].X, old[6].Y, old[6].Z), (seats[6].X, seats[6].Y, seats[6].Z));
        }

        /// <summary>The device's logic: the axes become its command (brake clamped 0…1), the GEAR switch's positions map D · R · N · 1 (E-64), ENGINE off zeroes the
        /// throttle, LIGHTS toggles, and <c>Operated</c> follows its operator row. 🔴 Mutation: the gear map shifted (position 0 = R) ⇒ red.</summary>
        [Fact]
        public void CE4748_TheDeviceLogic_AxesGearEngineAndOperated_BecomeItsCommand()
        {
            using var r = new Rig();
            r.Frame();
            Assert.Equal(0, r.Dc.Operated);
            r.Operated(true);
            r.Axes(steer: 0.5f, throttle: 0.6f, brake: -0.3f, clutch: 0.2f);
            r.Frame();
            Assert.Equal((1, 0.5f, 0.6f, 0f, 0.2f, (sbyte)0), (r.Dc.Operated, r.Dc.Steer, r.Dc.Throttle, r.Dc.Brake, r.Dc.Clutch, r.Dc.Gear));
            foreach (var (pos, gear) in new[] { (0, (sbyte)0), (1, ManualDrive.GearReverse), (2, ManualDrive.GearNeutral), (3, (sbyte)1), (5, (sbyte)3) })
            {
                r.Gear(pos); r.Frame();
                Assert.Equal(gear, r.Dc.Gear);
            }
            r.Press(DriverControlsChannels.Engine); r.Frame();
            Assert.Equal((0, 0f), (r.Dc.Engine, r.Dc.Throttle));   // the engine off pulls nothing
            r.Press(DriverControlsChannels.Engine); r.Press(DriverControlsChannels.Lights); r.Frame();
            Assert.Equal((1, 1, 0.6f), (r.Dc.Engine, r.Dc.Lights, r.Dc.Throttle));
        }

        /// <summary>The vehicle's brain drives from the device ONLY while it is operated: throttle / steer / brake / gear become its own <c>ManualDrive</c> with the Manual
        /// motion mode; the device not operated ⇒ a neutral drive (it coasts to a stop); the GUNNER's device's input never reaches the drive. 🔴 Mutation: the Operated
        /// check dropped ⇒ the unoperated assert red.</summary>
        [Fact]
        public void CE4748_TheVehicleDrivesFromItsDriverDevice_OnlyWhileOperated_AndNeverFromTheGunnersDevice()
        {
            using var r = new Rig();
            r.Axes(steer: -0.4f, throttle: 0.8f, brake: 0.25f);
            r.Gear(1);   // R
            r.Frame();
            Assert.Equal(0f, r.Drive.Forward);   // not operated yet: neutral
            r.Operated(true); r.Frame();
            Assert.Equal((0.8f, -0.4f, 0.25f, ManualDrive.GearReverse), (r.Drive.Forward, r.Drive.Steer, r.Drive.Brake, r.Drive.Gear));
            Assert.Equal(NavigationMode.Manual, r.W.GetComponentRO<NavigationIntent>(r.Vehicle).Mode);
            Assert.Equal(r.Device, DriverDevices.Of(r.W, r.Vehicle));

            // the gunner's station sends movement on HIS device: nothing reaches the drive
            var gunnerInput = new DeviceControl(); gunnerInput.Axes[0] = 1f; gunnerInput.Axes[1] = 1f;
            r.W.AddComponent(r.GunnerDevice, new DeviceInput { Control = gunnerInput });
            r.Axes(); r.Frame();
            Assert.Equal((0f, 0f, 0f), (r.Drive.Forward, r.Drive.Steer, r.Drive.Brake));

            r.Axes(throttle: 1f); r.Frame();
            r.Operated(false); r.Frame();
            Assert.Equal(0f, r.Drive.Forward);   // released: it coasts
        }

        /// <summary>
        /// ⭐ CE-4749 (§20 E-59, `tr-cabin-ltd-slew`) — the gunner's HANDLES: full traverse right for 2 s slews the look 60° right (30°/s), elevation clamps at +60° / −20°;
        /// the adapter OWNS the look (the virtual RMB-look steps back). Its look is RELATIVE TO THE MOUNT: put on the designator (<c>DeviceLooks.Follow</c>), the
        /// device's world yaw is the hull's plus the handles' — the hull turned 90° with the handles still ⇒ the designator turned 90° with it, its own look unchanged.
        /// 🔴 Mutation: the traverse sign flipped ⇒ red.
        /// </summary>
        /// <summary>
        /// ⭐ CE-4750 (stations §21 E-67, TST-10) — a cabin position's man is seated and NOT held as a body: his <c>CabinPosition</c> names his station, and
        /// <c>DeviceOperators</c> gives that station the Operated row of the device his seat operates (the driver device in station 6 ← seat 5) — and nothing of
        /// the gunner's station. Without <c>CabinPosition</c> (and no body hold) the device has no row. 🔴 Mutation: the cabin rule dropped from
        /// <c>DeviceOperators.StationOf</c> ⇒ no row ⇒ red.
        /// </summary>
        [Fact]
        public void CE4750_ACabinPositionsStation_OperatesItsSeatsDevice_WithoutABody()
        {
            using var r = new Rig();
            r.W.RemoveComponent<PossessedBy>(r.Driver);   // a cabin position: no body hold
            DeviceOperators.Sync(r.W, r.Device);
            Assert.False(r.W.HasComponent<PossessedBy>(r.Device));   // nobody operates it yet

            r.W.AddComponent(r.Driver, new Hrot.Common.CabinPosition { Station = (StationId)Station });
            DeviceOperators.Sync(r.W, r.Device); DeviceOperators.Sync(r.W, r.GunnerDevice);
            var row = r.W.GetComponentRO<PossessedBy>(r.Device);
            Assert.Equal(((StationId)Station, PossessionMode.Operated), (row.StationNodeId, row.Mode));
            Assert.False(r.W.HasComponent<PossessedBy>(r.GunnerDevice));   // the gunner seat (3) is empty
        }

        [Fact]
        public void CE4749_TheHandles_SlewTheLookRelativeToTheMount_AndItTurnsWithTheHull()
        {
            using var r = new Rig();
            var adapter = new HandlesLookAdapter(() => 0d);
            Assert.True(adapter.OwnsLook);
            Assert.Equal(DeviceInputSource.Replica, adapter.Source);
            for (int i = 0; i < 120; i++) adapter.Handles(r.GunnerDevice, traverse: 1f, elevation: 0f, dt: Dt);
            Assert.Equal(-MathF.PI / 3f, adapter.Yaw, 3);                     // 60° right
            for (int i = 0; i < 300; i++) adapter.Handles(r.GunnerDevice, 0f, 1f, Dt);
            Assert.Equal(HandlesLookAdapter.PitchMax, adapter.Pitch, 4);
            for (int i = 0; i < 600; i++) adapter.Handles(r.GunnerDevice, 0f, -1f, Dt);
            Assert.Equal(HandlesLookAdapter.PitchMin, adapter.Pitch, 4);
            for (int i = 0; i < 240; i++) adapter.Handles(r.GunnerDevice, 0f, 1f, Dt);   // back to level-ish (+100° of travel clamps at +60°, then −80°)

            // the look the adapter stages, on the designator in the hull's station
            float handlesYaw = adapter.Yaw;
            var look = DeviceInputEncoder.Look(handlesYaw, 0f);
            var c = new DeviceControl { Orientation = look, Trackers = DeviceControl.OrientationPresent };
            r.W.AddComponent(r.GunnerDevice, new DeviceInput { Control = c });
            static float YawOf(Quaternion q) { var f = Vector3.Transform(Vector3.UnitX, q); return MathF.Atan2(f.Y, f.X); }
            foreach (float hull in new[] { 0f, MathF.PI / 2f })
            {
                var tf = r.W.GetComponentRO<SimTransform>(r.GunnerDevice);
                tf.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, hull);   // the station's place follows the hull (as it is placed each frame)
                r.W.SetComponent(r.GunnerDevice, tf);
                DeviceLooks.Follow(r.W, r.GunnerDevice, 10f);
                Assert.True(DevicePoses.TryWorld(r.W, r.GunnerDevice, out _, out var world));
                float expected = hull + handlesYaw;
                float diff = MathF.IEEERemainder(YawOf(world) - expected, 2f * MathF.PI);
                Assert.True(MathF.Abs(diff) < 1e-3f, $"hull {hull:0.00}: the designator's world yaw {YawOf(world):0.000} ≠ hull + handles {expected:0.000}");
            }
        }

        /// <summary>
        /// ⭐⭐ The production ticks: the possession system (its "Manual only under a possession" rule — a cabin vehicle is its THIRD owner, beside a held body and a
        /// device-commanded drone), the brain tick running the vehicle's <c>CabinVehicle</c> (assigned like any task) and the device tick running the driver controls
        /// (whose operator row it derives from the man in the Driver seat). The throttle reaches the vehicle's drive, and a steady frame allocates NOTHING. Run with the
        /// parallel checks (R-4212): <c>HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1</c>. 🔴 Mutation (compiles): the <c>DriverDevices</c> skip removed from
        /// <c>PossessionSystem.LetGoOfManual</c> ⇒ the Manual mode is let go and re-asked every frame (a new IntentId each frame) ⇒ red.
        /// </summary>
        [Fact]
        public void CE4748_EndToEnd_TheTicksDriveIt_AndASteadyFrameAllocatesNothing()
        {
            using var r = new Rig();
            var registry = new BehaviorRegistry();
            CgfBehaviorSetup.LoadFromAiAssembly(registry);
            var ingress = new BehaviorIngressSystem(registry);
            var brains = new BrainTickSystem(registry);
            var devices = new DeviceTickSystem(registry, ingress);
            var possession = new PossessionSystem(BehaviorNames.OperatorControl);
            r.W.AddComponent(r.Vehicle, new BehaviorState());
            r.W.AddComponent(r.Device, new BehaviorState());
            r.W.SetAuthority<BehaviorState>(r.Vehicle, true);
            r.W.SetAuthority<BehaviorState>(r.Device, true);
            Assert.True(ingress.AssignNow(r.W, r.Vehicle, BehaviorNames.CabinVehicle, "{}", BehaviorOrigin.Superior));
            long measured = 0;
            void Frame(bool measure)
            {
                r.Time += Dt;
                r.W.SetSingleton(new GlobalTime { TotalTime = r.Time, DeltaTime = Dt });
                r.W.Tick();
                r.W.Bus.SwapBuffers();
                possession.Execute(r.W, Dt);
                long before = GC.GetAllocatedBytesForCurrentThread();
                brains.Execute(r.W, Dt);
                devices.Execute(r.W, Dt);
                if (measure) measured += GC.GetAllocatedBytesForCurrentThread() - before;
            }
            for (int i = 0; i < 10; i++) Frame(false);
            Assert.Equal(PossessionMode.Operated, r.W.GetComponentRO<PossessedBy>(r.Device).Mode);   // operated through the man in the Driver seat (DeviceOperators ③)
            r.Axes(throttle: 0.6f, steer: 0.5f);
            for (int i = 0; i < 10; i++) Frame(false);
            Assert.Equal((0.6f, 0.5f), (r.Drive.Forward, r.Drive.Steer));
            Assert.Equal(NavigationMode.Manual, r.W.GetComponentRO<NavigationIntent>(r.Vehicle).Mode);
            uint intentId = r.W.GetComponentRO<NavigationIntent>(r.Vehicle).IntentId;
            for (int i = 0; i < 60; i++) Frame(true);
            Assert.Equal(0, measured);
            Assert.Equal((0.6f, 0.5f), (r.Drive.Forward, r.Drive.Steer));
            Assert.Equal(intentId, r.W.GetComponentRO<NavigationIntent>(r.Vehicle).IntentId);   // the Manual request is STEADY — never let go and re-asked (a new IntentId each frame)
        }
    }
}
