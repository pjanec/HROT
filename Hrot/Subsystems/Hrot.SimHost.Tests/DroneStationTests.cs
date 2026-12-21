using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Behavior.Systems;
using Fdp.Toolkit.Blueprints.Partitioning;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.AI.Behaviors.Brains;
using Hrot.AI.Behaviors.Devices.DroneStation;
using Hrot.CGF.Configuration;
using Hrot.Map.Common;
using Hrot.Map.Definitions.Behavior;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐⭐ Simulated devices SD-S2c (docs/designs/devices/DESIGN_Simulated_Devices.md §3.13c D-104 – D-110, §3.13f D-147) — THE DRONE GROUND STATION and the drone
    /// flown THROUGH it: the pairing (<see cref="ControlledEntities"/> + the pre-pass index <see cref="ControlledBy"/>), the link (<see cref="DroneLink"/>: range falloff,
    /// a jammer's bubble, lost), the station's modes and the press queued in pause, the remote pilot's phases and its failsafe, and the camera's
    /// <see cref="DeviceView"/>. The world is the production registries with the real catalogue (the recon / bomber types, the jammer), flown by the real
    /// <see cref="AirMotionSystem"/>; the last rails run the brain tick and the device tick themselves (the parallel checks, 0 B).
    /// </summary>
    public sealed class DroneStationTests
    {
        private const float Dt = 1f / 60f;
        private const int DroneNetId = 5001;

        private sealed class Rig : IDisposable
        {
            public readonly EntityRepository W = new();
            public readonly Entity Station, Drone;
            public readonly AirMotionSystem Air = new();
            public readonly DroneImpactSystem Impact = new();   // ⭐ the take-off from its feet and the touch-down are not crashes (ManualTouch)
            public RemotePilotBehavior.PilotParams Pp;
            public DroneStationBehavior.DroneStationParams Sp;
            public DroneStationBehavior.DroneStationWork Sw;
            public double Time;
            public readonly Vector3 Launch;
            private readonly byte[] _presses = new byte[16];
            private readonly float[] _axes = new float[4];

            public Rig(long droneType = TkbEntityTypes.Drone_Recon, float battery = 1f)
            {
                SimHostComponentRegistry.RegisterAll(W);
                CognitiveComponentRegistry.RegisterAll(W);
                BlueprintTierTable.RegisterAll(W);
                var tkb = HrotEnvironment.CreateTkb();
                W.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
                BrainPhase.Prepare(W);   // the types brain code needs (ManualDrive …)
                // a flat ground (the terrain the impact system meets, the pilot's height above it)
                W.SetSingletonManaged(new Fdp.Toolkit.Terrain.TerrainWorld { BoundsMin = new Vector2(-7000f, -7000f), BoundsMax = new Vector2(7000f, 7000f) });

                Launch = new Vector3(4f, 0f, 0.08f);
                Drone = W.CreateEntity();
                var north = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI / 2f);
                W.AddComponent(Drone, new SimTransform { Position = Launch, Rotation = north });
                W.AddComponent(Drone, new SimVelocity());
                W.AddComponent(Drone, new TkbIdentity { TkbType = (TkbTypeId)droneType });
                W.AddComponent(Drone, new Locomotion { Class = LocomotionClass.Rotorcraft });
                W.AddComponent(Drone, FlightParams.From(tkb.GetByType(droneType)!.GetDescriptor<FlightParamsDto>()!));
                W.AddComponent(Drone, new FlightState { Airborne = 1 });
                W.AddComponent(Drone, new NavigationIntent());
                W.AddComponent(Drone, new NavigationStatus());
                W.AddComponent(Drone, new Health { Current = 10, Max = 10 });
                W.AddComponent(Drone, new EntityInfo { ForceId = ForceId.Friend });
                W.AddComponent(Drone, new DroneBattery { Remaining01 = battery });
                W.AddComponent(Drone, new DroneLink());                 // as FlightTkbTranslator creates a radio-flown type: its telemetry …
                W.AddComponent(Drone, new RadioLink { Lost = 1 });      // … and ⭐ CE-13077 its radio, lost until the motion node models it
                W.SetAuthority<SimTransform>(Drone, true);
                var map = new Fdp.Toolkit.Replication.Services.NetworkEntityMap();
                W.SetSingletonManaged(map);
                W.AddComponent(Drone, new NetworkIdentity { Value = DroneNetId });
                map.Register(DroneNetId, Drone);

                Station = W.CreateEntity();
                W.AddComponent(Station, new SimTransform { Position = new Vector3(0f, 0f, 1.2f), Rotation = Quaternion.Identity });
                W.AddComponent(Station, new DeviceInfo { DeviceType = TkbEntityTypes.Device_DroneStation, Behavior = new FixedString64(BehaviorNames.DeviceDroneStation) });
                W.AddComponent(Station, ControlledEntities.Of(DroneNetId));   // authored as the drone's GUID, resolved to its network id by the loader
                W.AddComponent(Station, new RemoteControl());          // as DeviceTkbTranslator creates a ground station
                Input();
            }

            public DroneStationState Gs => UnitMemory.Get<DroneStationState>(W, Station);
            public RemotePilotState Pilot => UnitMemory.Get<RemotePilotState>(W, Drone);
            public DroneLink Link => W.HasComponent<DroneLink>(Drone) ? W.GetComponentRO<DroneLink>(Drone) : default;
            /// <summary>⭐ CE-13077 — the drone's radio, as the motion node modelled it (the brain reads it next frame).</summary>
            public RadioLink Radio => RadioLinks.Read(W, Drone);
            public Vector3 At => W.GetComponentRO<SimTransform>(Drone).Position;

            /// <summary>Press the station's button (its counter moves, as the merged device input holds it).</summary>
            public void Press(int button) { _presses[button]++; Input(); }

            /// <summary>The sticks (Mode 2 axes 0-3).</summary>
            public void Sticks(float yaw = 0f, float throttle = 0f, float roll = 0f, float pitch = 0f)
            {
                _axes[0] = yaw; _axes[1] = throttle; _axes[2] = roll; _axes[3] = pitch;
                Input();
            }

            private void Input()
            {
                var c = new DeviceControl();
                for (int i = 0; i < 16; i++) c.Presses[i] = _presses[i];
                for (int i = 0; i < 4; i++) c.Axes[i] = _axes[i];
                var input = new DeviceInput { Control = c };
                if (W.HasComponent<DeviceInput>(Station)) W.SetComponent(Station, input); else W.AddComponent(Station, input);
            }

            /// <summary>One frame: the brains' pre-pass and the drone's brain on a live frame, the station every frame (paused or not), then the muscle.</summary>
            public void Frame(float dt = Dt)
            {
                Time += dt;
                W.SetSingleton(new GlobalTime { TotalTime = Time, DeltaTime = dt });
                if (dt > 0f)
                {
                    BrainPhase.Prepare(W);
                    Assert.Equal(Fbt.NodeStatus.Running, RemotePilotBehavior.Pilot(ref Pp, Drone, W));
                }
                Assert.Equal(Fbt.NodeStatus.Running, DroneStationBehavior.Tick(ref Sp, ref Sw, Station, W));
                if (dt > 0f) { Air.Execute(W, dt); Impact.Execute(W, dt); DroneBatterySystem.Drain(W, Drone, dt); RadioLinkSystem.Update(W, Drone, Fdp.Toolkit.World.WorldQuery.Of(W)); }   // ⭐ CE-13077 — the muscle models the radio
            }

            public void Run(float seconds, float dt = Dt) { for (int i = 0, n = (int)MathF.Round(seconds / dt); i < n; i++) Frame(dt); }

            /// <summary>POWER, ARM, TAKEOFF and the climb to the hover.</summary>
            public void Launch_()
            {
                Run(0.1f);
                Press(DroneStationChannels.Power); Run(0.2f);
                Press(DroneStationChannels.Arm); Run(0.2f);
                Press(DroneStationChannels.TakeOff); Run(5f);
            }

            /// <summary>⭐ CE-2509 — a live malfunction row on the drone (as its own step leaves one: the request path is MF-1's, rails <c>MalfunctionStepTests</c>).</summary>
            public void Fault(string kind, float severity = 1f, float within = 0f)
            {
                if (!W.HasComponent<Fdp.Toolkit.Malfunctions.Malfunctions>(Drone)) W.AddComponent(Drone, new Fdp.Toolkit.Malfunctions.Malfunctions { NextRowId = 1 });
                if (!W.HasComponent<Fdp.Toolkit.Malfunctions.MalfunctionReactions>(Drone)) W.AddComponent(Drone, default(Fdp.Toolkit.Malfunctions.MalfunctionReactions));   // as the catalog gives a judged type
                ref var m = ref W.GetComponentRW<Fdp.Toolkit.Malfunctions.Malfunctions>(Drone);
                int slot = 0;
                while (m.Rows[slot].Kind != 0) slot++;
                m.Rows[slot] = new Fdp.Toolkit.Malfunctions.MalfunctionRow
                {
                    Kind = Fdp.Toolkit.Malfunctions.MalfunctionKinds.HashOf(kind), RowId = m.NextRowId++, State = Fdp.Toolkit.Malfunctions.MalfunctionState.Active,
                    Severity = severity, StartedAt = Time, WithinSeconds = within,
                };
                m.Count++;
            }

            /// <summary>⭐ CE-2509 — ends every live row (the instructor's repair).</summary>
            public void Repair()
            {
                ref var m = ref W.GetComponentRW<Fdp.Toolkit.Malfunctions.Malfunctions>(Drone);
                for (int i = 0; i < Fdp.Toolkit.Malfunctions.Malfunctions.Capacity; i++)
                    while (m.Rows[i].IsLive) Fdp.Toolkit.Malfunctions.MalfunctionOps.End(ref m, m.Rows[i].Kind, Fdp.Toolkit.Malfunctions.MalfunctionExit.Repaired, Time);
            }

            /// <summary>⭐ CE-2510 — the fault ends by itself (its time ran out): <c>Passed</c>.</summary>
            public void Pass(string kind)
                => Fdp.Toolkit.Malfunctions.MalfunctionOps.End(ref W.GetComponentRW<Fdp.Toolkit.Malfunctions.Malfunctions>(Drone), Fdp.Toolkit.Malfunctions.MalfunctionKinds.HashOf(kind),
                                                               Fdp.Toolkit.Malfunctions.MalfunctionExit.Passed, Time);

            /// <summary>⭐ CE-2510 — the drone's reaction to its first (only) malfunction row.</summary>
            public Fdp.Toolkit.Malfunctions.MalfunctionReaction Reaction => W.GetComponentRO<Fdp.Toolkit.Malfunctions.MalfunctionReactions>(Drone).Rows[0];

            public bool HasAirframe => W.HasComponent<AirframeCondition>(Drone);
            /// <summary>⭐ CE-13077 — the airframe flies as a healthy one (thrust, yaw, gust): a radio / GPS / drain fault travels in the condition (to the muscle's models) but changes no flight.</summary>
            public bool FliesHealthy => !HasAirframe || W.GetComponentRO<AirframeCondition>(Drone) is { ThrustFactor: >= 1f, YawDriftDegS: 0f } c && c.GustMps == Vector2.Zero;
            public AirframeCondition Airframe => HasAirframe ? W.GetComponentRO<AirframeCondition>(Drone) : AirframeCondition.Healthy;
            public ManualDrive Drive => W.GetComponentRO<ManualDrive>(Drone);

            public void Dispose() => W.Dispose();
        }

        /// <summary>⭐ D-110 / D-142 — the ground station's TKB type names its behaviour and its elements in the wire order the behaviour reads; the drone types
        /// carry their radio link (D-106: recon 5 km, FPV and bomber 3 km, 5 s).</summary>
        [Fact]
        public void SDS2c_TheStationType_NamesItsElementsInWireOrder_AndTheDronesCarryTheirLink()
        {
            var tkb = HrotEnvironment.CreateTkb();
            var gs = tkb.GetByType(TkbEntityTypes.Device_DroneStation)!.GetDescriptor<DeviceDefDto>()!;
            Assert.Equal(BehaviorNames.DeviceDroneStation, gs.Behavior);
            Assert.Equal(DroneStationChannels.Count, gs.CountOf(DeviceElementKind.Button));
            Assert.Equal(DroneStationChannels.Power, gs.ButtonOf("POWER"));
            Assert.Equal(DroneStationChannels.Arm, gs.ButtonOf("ARM"));
            Assert.Equal(DroneStationChannels.TakeOff, gs.ButtonOf("TAKEOFF"));
            Assert.Equal(DroneStationChannels.Land, gs.ButtonOf("LAND"));
            Assert.Equal(DroneStationChannels.Rth, gs.ButtonOf("RTH"));
            Assert.Equal(DroneStationChannels.CamUp, gs.ButtonOf("CAM UP"));
            Assert.Equal(DroneStationChannels.CamDown, gs.ButtonOf("CAM DOWN"));
            Assert.True(gs.TryElement("YAW", out var k, out int yaw) && k == DeviceElementKind.Axis && yaw == DroneStationChannels.AxisYaw);
            Assert.True(gs.TryElement("THROTTLE", out _, out int thr) && thr == DroneStationChannels.AxisThrottle);
            Assert.True(gs.TryElement("ROLL", out _, out int roll) && roll == DroneStationChannels.AxisRoll);
            Assert.True(gs.TryElement("PITCH", out _, out int pitch) && pitch == DroneStationChannels.AxisPitch);
            Assert.Equal(5000f, tkb.GetByType(TkbEntityTypes.Drone_Recon)!.GetDescriptor<RemoteLinkDto>()!.RangeM);
            Assert.Equal(3000f, tkb.GetByType(TkbEntityTypes.Drone_Fpv)!.GetDescriptor<RemoteLinkDto>()!.RangeM);
            Assert.Equal(3000f, tkb.GetByType(TkbEntityTypes.Drone_Bomber)!.GetDescriptor<RemoteLinkDto>()!.RangeM);
            Assert.Equal(5f, tkb.GetByType(TkbEntityTypes.Drone_Bomber)!.GetDescriptor<RemoteLinkDto>()!.FailsafeSeconds);
        }

        /// <summary>
        /// ⭐⭐ D-147 — THE PAIRING INDEX: built in the brains' serial pre-pass from every device's <see cref="ControlledEntities"/>; an entity no device names, a
        /// removed pairing and a dead device answer nothing; a steady frame allocates nothing.
        /// 🔴 Red-proof (compiles): <c>ControlledBy.PrepareFrame</c> dropped from <c>BrainPhase.PrepareToolkitFrame</c> ⇒ the drone has no station ⇒ red.
        /// </summary>
        [Fact]
        public void SDS2c_ControlledBy_IsTheSerialPrePassIndex_AndAllocatesNothing()
        {
            using var r = new Rig();
            var other = r.W.CreateEntity();
            BrainPhase.Prepare(r.W);
            Assert.Equal(r.Station, ControlledBy.Of(r.W, r.Drone));
            Assert.True(ControlledBy.Of(r.W, other).IsNull);
            for (int i = 0; i < 20; i++) BrainPhase.Prepare(r.W);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 50; i++) { BrainPhase.Prepare(r.W); _ = ControlledBy.Of(r.W, r.Drone); }
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
            r.W.RemoveComponent<ControlledEntities>(r.Station);
            BrainPhase.Prepare(r.W);
            Assert.True(ControlledBy.Of(r.W, r.Drone).IsNull);
        }

        /// <summary>
        /// ⭐⭐ D-106 — THE LINK: quality 1 inside 80 % of the range, falling linearly to 0 at it; no station ⇒ lost; inside the bubble of a jammer of another
        /// force ⇒ jammed and lost — ⭐ whatever the fibre-optic share says (a radio link, not the AI's optical fibre).
        /// 🔴 Red-proof (compiles): <c>RadioLinks.Of</c> reading <c>DroneJamming.Jammed</c> (the share-aware rule) instead of <c>InBubble</c> ⇒ never jammed ⇒ red.
        /// </summary>
        [Fact]
        public void SDS2c_TheLink_FallsOverTheLastFifth_IsLostWithNoStation_AndAJammerCutsIt()
        {
            Assert.Equal(1f, RemoteLinks.Quality(3999f, 5000f));
            Assert.Equal(0.5f, RemoteLinks.Quality(4500f, 5000f), 4);
            Assert.Equal(0f, RemoteLinks.Quality(5000f, 5000f));
            using var r = new Rig();
            Assert.Equal(1, RadioLinks.Of(r.W, r.Drone, Vector3.Zero, null, 5000f, AirframeCondition.Healthy, null).Lost);
            Assert.Equal(0, RadioLinks.Of(r.W, r.Drone, Vector3.Zero, new Vector3(100f, 0f, 0f), 5000f, AirframeCondition.Healthy, null).Lost);
            var jammer = r.W.CreateEntity();
            r.W.AddComponent(jammer, new SimTransform { Position = new Vector3(0f, 300f, 0f), Rotation = Quaternion.Identity });
            r.W.AddComponent(jammer, new TkbIdentity { TkbType = (TkbTypeId)TkbEntityTypes.Ew_DroneJammer });
            r.W.AddComponent(jammer, new EntityInfo { ForceId = ForceId.Neutral });
            new JammerEmissionSystem().Execute(r.W, 0f);   // ⭐ CE-13044 — a vehicle jammer transmits through its emission record, started by its system
            BrainPhase.Prepare(r.W);
            Assert.True(DroneJamming.IsFibre(r.W, r.Drone));   // no FibreOpticShare ⇒ 1.0: the AI drones are fibre, the radio link above is still cut
            var inBubble = RadioLinks.Of(r.W, r.Drone, new Vector3(0f, 0f, 20f), new Vector3(1f, 0f, 0f), 5000f, AirframeCondition.Healthy, null);
            Assert.Equal(1, inBubble.Jammed);
            Assert.Equal(1, inBubble.Lost);
            Assert.Equal(0, RadioLinks.Of(r.W, r.Drone, new Vector3(0f, -200f, 20f), new Vector3(1f, 0f, 0f), 5000f, AirframeCondition.Healthy, null).Jammed);
        }

        /// <summary>
        /// ⭐⭐⭐ D-104 / D-110 — THE STATION FLIES THE DRONE: POWER ⇒ LINKED (the drone answers), ARM ⇒ ARMED, TAKEOFF ⇒ it climbs to its hover height (HOVER),
        /// the right stick flies it north (FLYING — through the one mapping, <see cref="ManualFlight"/>), LAND ⇒ it touches down (LANDED). The drone is never
        /// possessed: the station's command is on the station, the drone writes only itself.
        /// 🔴 Red-proof (compiles): the station's <c>WriteCommand</c> skipped ⇒ the drone never hears it ⇒ never LINKED ⇒ red; and
        /// <c>DroneImpactSystem.ManualTouch</c> false ⇒ the take-off from its feet is a ground impact (found by <c>dv-drone-fly</c>) ⇒ red.
        /// </summary>
        [Fact]
        public void SDS2c_TheStation_FliesTheDrone_OffLinkedArmedHoverFlyingLanded()
        {
            using var r = new Rig();
            r.Run(0.2f);
            Assert.Equal(DroneStationMode.Off, r.Gs.Mode);
            Assert.Equal(PilotPhase.Grounded, r.Link.Phase);
            r.Press(DroneStationChannels.Power); r.Run(0.2f);
            Assert.Equal(DroneStationMode.Linked, r.Gs.Mode);
            Assert.Equal(0, r.Radio.Lost);
            r.Press(DroneStationChannels.TakeOff); r.Run(0.5f);                     // not armed: refused
            Assert.Equal(PilotPhase.Grounded, r.Link.Phase);
            r.Press(DroneStationChannels.Arm); r.Run(0.2f);
            Assert.Equal(DroneStationMode.Armed, r.Gs.Mode);
            r.Press(DroneStationChannels.TakeOff);
            for (int i = 0; i < 300; i++)                                             // 5 s: off its feet through its 0.8 m contact band
            {
                r.Frame();
                Assert.Equal(1, r.W.GetComponentRO<FlightState>(r.Drone).Airborne);   // ⭐ never read as a ground impact (DroneImpactSystem.ManualTouch)
            }
            Assert.Equal(PilotPhase.Manual, r.Link.Phase);
            Assert.InRange(r.At.Z, RemotePilotBehavior.HoverHeightM - 0.5f, RemotePilotBehavior.HoverHeightM + 3f);
            Assert.Equal(DroneStationMode.Hover, r.Gs.Mode);
            Assert.InRange(r.At.Y, -0.5f, 0.5f);                                      // a vertical climb
            r.Sticks(pitch: 1f); r.Run(4f);
            Assert.Equal(DroneStationMode.Flying, r.Gs.Mode);
            Assert.True(r.At.Y > 60f, $"flew north: y {r.At.Y}");
            Assert.InRange(r.At.X, 2f, 6f);                                           // straight: its nose north, no drift
            r.Sticks(); r.Run(2f);
            float y = r.At.Y;
            r.Run(1f);
            Assert.InRange(r.At.Y - y, -0.3f, 0.3f);                                  // released: it holds its hover
            r.Press(DroneStationChannels.Land); r.Run(10f);
            Assert.Equal(PilotPhase.Grounded, r.Link.Phase);
            Assert.Equal(0, r.W.GetComponentRO<FlightState>(r.Drone).Airborne);
            Assert.Equal(DroneStationMode.Landed, r.Gs.Mode);
            Assert.InRange(r.At.Y - y, -1f, 1f);                                      // where it was
            Assert.True(r.W.GetComponentRO<DroneBattery>(r.Drone).Remaining01 < 1f);
            Assert.False(r.W.HasComponent<Fdp.Toolkit.Behavior.Possession.PossessedBy>(r.Drone));
            Assert.Equal(10f, r.W.GetComponentRO<Health>(r.Drone).Current);                // ⭐ the take-off and the touch-down on its feet: no crash
        }

        /// <summary>
        /// ⭐⭐ CE-2508 (drone §9.2 DR-0) — THE FLIGHT MODE SWITCH through the station, in a 6 m/s wind: hovering in POS (the default) it holds its point; ATTI
        /// toggles the station's own state, rides <c>RemoteControl.Stabilise</c> and the pilot's <c>ManualDrive.Flags</c>, and the wind carries it; ATTI again is POS
        /// again; LAND flies POS whatever the switch says (the landing needs the position).
        /// 🔴 Red-proof (compiles): the pilot's Manual drive without the flag ⇒ ATTI holds like POS ⇒ red.
        /// </summary>
        [Fact]
        public void CE2508_TheAttiSwitch_ReachesTheDrive_AndTheWindCarriesIt_PosHolds()
        {
            using var r = new Rig();
            var env = r.W.CreateEntity();
            r.W.AddComponent(env, new Fdp.Toolkit.Weather.ScenarioClock { StartUtcTicks = Fdp.Toolkit.Weather.ScenarioClock.DefaultStartUtc.Ticks });
            r.W.AddComponent(env, Fdp.Toolkit.Weather.WeatherConditions.SteadyWind(new Vector2(6f, 0f)));   // toward the east
            r.Launch_();
            Assert.Equal(DroneStationMode.Hover, r.Gs.Mode);
            var hold = r.At;
            r.Run(5f);
            Assert.True(Vector2.Distance(new Vector2(hold.X, hold.Y), new Vector2(r.At.X, r.At.Y)) < 1f, $"POS drifted to {r.At}");
            Assert.Equal(RemoteStabilise.Pos, r.Gs.Stabilise);

            r.Press(DroneStationChannels.Atti); r.Run(0.2f);
            Assert.Equal(RemoteStabilise.Atti, r.Gs.Stabilise);
            Assert.Equal(RemoteStabilise.Atti, r.W.GetComponentRO<RemoteControl>(r.Station).Stabilise);
            Assert.Equal(ManualDrive.FlagAtti, r.W.GetComponentRO<ManualDrive>(r.Drone).Flags);
            float x = r.At.X;
            r.Run(10f);
            Assert.True(r.At.X - x > 10f, $"ATTI: the wind carried it only {r.At.X - x:F1} m");

            r.Press(DroneStationChannels.Atti); r.Run(0.2f);
            Assert.Equal(RemoteStabilise.Pos, r.Gs.Stabilise);
            Assert.Equal(0, r.W.GetComponentRO<ManualDrive>(r.Drone).Flags);

            r.Press(DroneStationChannels.Atti); r.Run(0.2f);                     // ATTI again, then LAND: the landing flies POS
            r.Press(DroneStationChannels.Land); r.Run(0.2f);
            Assert.Equal(0, r.W.GetComponentRO<ManualDrive>(r.Drone).Flags);
        }

        /// <summary>
        /// ⭐⭐⭐ D-107 — THE FAILSAFE: the station out of range ⇒ lost: the sticks are ignored, it hovers <c>FailsafeSeconds</c>, then flies home and lands — and the
        /// link coming back during the RETURN does not stop it (no new command); a link back during the HOVER gives the station's mode again; RTH flies home.
        /// 🔴 Red-proof (compiles): the lost branch leaves the phase Manual ⇒ the held stick flies it on ⇒ red.
        /// </summary>
        [Fact]
        public void SDS2c_LinkLost_HoversThenReturnsHomeAndLands_TheSticksIgnored_ALinkBackInTheHoverResumes()
        {
            using var r = new Rig();
            r.Launch_();
            r.Sticks(pitch: 1f); r.Run(3f);
            var out1 = r.At;
            ref var st = ref r.W.GetComponentRW<SimTransform>(r.Station);
            st.Position = new Vector3(0f, -6000f, 1.2f);                                // the station beyond 5 km: lost
            r.Run(2.5f);                                                              // it brakes out of its 30 m/s (2 s at 15 m/s²)
            Assert.Equal(PilotPhase.FailsafeHover, r.Link.Phase);
            Assert.Equal(1, r.Radio.Lost);
            Assert.Equal(DroneStationMode.Failsafe, r.Gs.Mode);
            float y = r.At.Y;
            r.Run(2f);
            Assert.InRange(r.At.Y - y, -0.5f, 0.5f);                                  // the stick still forward: ignored
            r.W.GetComponentRW<SimTransform>(r.Station).Position = new Vector3(0f, 0f, 1.2f);   // back in range during the hover
            r.Run(0.5f);
            Assert.Equal(PilotPhase.Manual, r.Link.Phase);                            // the station's mode again
            Assert.True(r.At.Y > y + 1f);                                             // and its stick flies it

            r.Sticks();
            r.W.GetComponentRW<SimTransform>(r.Station).Position = new Vector3(0f, -6000f, 1.2f);
            r.Run(6f);                                                                // 5 s hover, then home
            Assert.Equal(PilotPhase.FailsafeReturn, r.Link.Phase);
            r.W.GetComponentRW<SimTransform>(r.Station).Position = new Vector3(0f, 0f, 1.2f);   // the link back: the return goes on
            r.Run(20f);
            Assert.Equal(PilotPhase.Grounded, r.Link.Phase);
            Assert.InRange(new Vector2(r.At.X - r.Launch.X, r.At.Y - r.Launch.Y).Length(), 0f, RemotePilotBehavior.ArriveM + 0.5f);
            Assert.True(out1.Y > 30f);
        }

        /// <summary>
        /// ⭐ SD-S2c — <see cref="DroneImpactSystem.ManualTouch"/>: a live flyer with gear on the Manual axes, climbing or coming down no faster than a landing and
        /// nearly still, meets the ground ON PURPOSE; a fast descent, a drifting one, an autonomous flyer or a dead one is still an impact.
        /// 🔴 Red-proof (compiles): <c>ManualTouch</c> always false ⇒ red.
        /// </summary>
        [Fact]
        public void SDS2c_AManualTakeOffOrTouchDown_IsNotAGroundImpact()
        {
            using var r = new Rig();
            r.W.GetComponentRW<NavigationIntent>(r.Drone).Mode = NavigationMode.Manual;
            Assert.True(DroneImpactSystem.ManualTouch(r.W, r.Drone, new Vector3(0f, 0f, 0.25f), alive: true));                       // climbing off its feet
            Assert.True(DroneImpactSystem.ManualTouch(r.W, r.Drone, new Vector3(0.5f, 0f, -2f), alive: true));                       // a touch-down
            Assert.False(DroneImpactSystem.ManualTouch(r.W, r.Drone, new Vector3(0f, 0f, -8f), alive: true));                        // a plunge
            Assert.False(DroneImpactSystem.ManualTouch(r.W, r.Drone, new Vector3(10f, 0f, -1f), alive: true));                       // flying into it
            Assert.False(DroneImpactSystem.ManualTouch(r.W, r.Drone, new Vector3(0f, 0f, 0.25f), alive: false));                     // dead
            r.W.GetComponentRW<NavigationIntent>(r.Drone).Mode = NavigationMode.None;
            Assert.False(DroneImpactSystem.ManualTouch(r.W, r.Drone, new Vector3(0f, 0f, 0.25f), alive: true));                      // autonomous: unchanged
        }

        /// <summary>⭐ D-110 — RTH any time: it flies to the launch point and lands; ⭐ D-108 / D-107 the battery out ⇒ down WHERE IT IS (not home) and it stays down.</summary>
        [Fact]
        public void SDS2c_Rth_FliesHomeAndLands_TheBatteryOut_DownWhereItIs()
        {
            using (var r = new Rig())
            {
                r.Launch_();
                r.Sticks(pitch: 1f); r.Run(3f); r.Sticks();
                r.Press(DroneStationChannels.Rth); r.Run(1f);
                Assert.Equal(DroneStationMode.Returning, r.Gs.Mode);
                r.Run(25f);
                Assert.Equal(PilotPhase.Grounded, r.Link.Phase);
                Assert.InRange(new Vector2(r.At.X - r.Launch.X, r.At.Y - r.Launch.Y).Length(), 0f, RemotePilotBehavior.ArriveM + 0.5f);
            }
            using (var r = new Rig(TkbEntityTypes.Drone_Bomber, battery: 0.01f))      // 12 s of flight
            {
                r.Launch_();
                r.Sticks(pitch: 1f); r.Run(2f); r.Sticks();
                r.Run(12f);
                Assert.Equal(0f, r.W.GetComponentRO<DroneBattery>(r.Drone).Remaining01);
                Assert.Equal(PilotPhase.BatteryDown, r.Link.Phase);
                Assert.Equal(0, r.W.GetComponentRO<FlightState>(r.Drone).Airborne);
                Assert.True(r.At.Y > 20f);                                            // came down where it was, not at home
                r.Press(DroneStationChannels.TakeOff); r.Run(2f);
                Assert.Equal(0, r.W.GetComponentRO<FlightState>(r.Drone).Airborne);   // and it stays down
            }
        }

        /// <summary>
        /// ⭐⭐ R-4300 / D-110 — IN PAUSE the station answers: CAM DOWN tilts the gimbal (the view's pitch) at once, LAND is QUEUED (the command unchanged, nothing
        /// written) and becomes the command on the first live frame; nothing moves.
        /// 🔴 Red-proof (compiles): the pause branch applying the press at once ⇒ Command Land inside the pause ⇒ red.
        /// </summary>
        [Fact]
        public void SDS2c_InPause_TheGimbalTilts_AModePressIsQueuedForTheFirstLiveFrame()
        {
            using var r = new Rig();
            r.Launch_();
            var at = r.At;
            uint seq = r.W.GetComponentRO<RemoteControl>(r.Station).Seq;
            r.Press(DroneStationChannels.CamDown); r.Frame(0f);
            Assert.Equal(-DroneStationBehavior.PitchStep, r.W.GetComponentRO<DeviceView>(r.Station).Pitch, 4);
            Assert.Equal(r.Drone, r.W.GetComponentRO<DeviceView>(r.Station).Entity);
            r.Press(DroneStationChannels.Land);
            for (int i = 0; i < 30; i++) r.Frame(0f);
            Assert.Equal(DroneStationChannels.Bit(DroneStationChannels.Land), r.Gs.Queued);
            Assert.Equal(RemoteMode.Fly, r.Gs.Command);
            Assert.Equal(seq, r.W.GetComponentRO<RemoteControl>(r.Station).Seq);
            Assert.Equal(at, r.At);
            r.Frame();                                                                // the first live frame
            Assert.Equal(RemoteMode.Land, r.W.GetComponentRO<RemoteControl>(r.Station).Mode);
            Assert.Equal(seq + 1, r.W.GetComponentRO<RemoteControl>(r.Station).Seq);
            Assert.Equal(0, r.Gs.Queued);
            r.Run(8f);
            Assert.Equal(PilotPhase.Grounded, r.Link.Phase);
        }

        /// <summary>
        /// ⭐ D-109 — the station's VIEW: off ⇒ nothing; powered ⇒ its drone at its eye; CAM UP / DOWN step the pitch 15° between level and straight down.
        /// </summary>
        [Fact]
        public void SDS2c_ThePoweredStation_FilmsThroughItsDrone_CamUpDownStepThePitch()
        {
            using var r = new Rig();
            r.Run(0.1f);
            Assert.False(DeviceViews.TryTarget(r.W, r.Station, out _, out _, out _));
            r.Press(DroneStationChannels.Power); r.Run(0.1f);
            Assert.True(DeviceViews.TryTarget(r.W, r.Station, out var e, out var mode, out float pitch));
            Assert.Equal(r.Drone, e); Assert.Equal(DeviceViewMode.Eyes, mode); Assert.Equal(0f, pitch);
            r.Press(DroneStationChannels.CamUp); r.Run(0.1f);
            Assert.Equal(0f, r.W.GetComponentRO<DeviceView>(r.Station).Pitch);         // level is the top
            for (int i = 0; i < 8; i++) { r.Press(DroneStationChannels.CamDown); r.Frame(); }
            Assert.Equal(DroneStationBehavior.PitchMin, r.W.GetComponentRO<DeviceView>(r.Station).Pitch, 4);
            r.Press(DroneStationChannels.Power); r.Run(0.1f);
            Assert.False(DeviceViews.TryTarget(r.W, r.Station, out _, out _, out _));
        }

        // ── end to end: the brain tick and the device tick themselves (the parallel checks run them under HROT_PARALLEL_SIM / HROT_READ_CHECK) ─────────

        /// <summary>
        /// ⭐⭐ The production ticks: the brain tick runs the drone's RemotePilot (assigned like any task), the device tick the station — paired, it takes off, the
        /// stick flies it — through the possession system's rule that Manual motion lives only under a possession (a device-commanded unit is its second
        /// owner) — and a steady flying frame of both ticks (and the pre-pass) allocates NOTHING. Run with the parallel checks on (R-4212):
        /// <c>HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1</c> — an undeclared cross-entity read throws.
        /// 🔴 Red-proof (compiles): the <c>ControlledBy</c> skip removed from <c>PossessionSystem.LetGoOfManual</c> ⇒ the take-off is undone every frame ⇒ red
        /// (found by <c>dv-drone-fly</c>, not by a rail — this one now pins it).
        /// </summary>
        [Fact]
        public void SDS2c_EndToEnd_TheTicksFlyIt_AndASteadyFrameAllocatesNothing()
        {
            using var r = new Rig();
            var registry = new BehaviorRegistry();
            CgfBehaviorSetup.LoadFromAiAssembly(registry);
            var ingress = new BehaviorIngressSystem(registry);
            var brains = new BrainTickSystem(registry);
            var devices = new DeviceTickSystem(registry, ingress);
            var possession = new Fdp.Toolkit.Behavior.Possession.PossessionSystem(BehaviorNames.OperatorControl);   // its "Manual only under a possession" rule (LetGoOfManual)
            r.W.AddComponent(r.Drone, new BehaviorState());
            r.W.AddComponent(r.Station, new BehaviorState());
            r.W.SetAuthority<BehaviorState>(r.Drone, true);   // this node runs the drone's brain (the possession system's OwnsBrain)
            Assert.True(ingress.AssignNow(r.W, r.Drone, BehaviorNames.RemotePilot, "{}", BehaviorOrigin.Superior));
            long measured = 0;
            void Frame(bool measure)
            {
                r.Time += Dt;
                r.W.SetSingleton(new GlobalTime { TotalTime = r.Time, DeltaTime = Dt });
                r.W.Tick();                                       // a new tick (as the kernel): the tick-start view is taken again
                r.W.Bus.SwapBuffers();
                possession.Execute(r.W, Dt);                      // before the brains, as the CGF pack (⭐ a paired drone keeps its Manual axes)
                long before = GC.GetAllocatedBytesForCurrentThread();
                brains.Execute(r.W, Dt);
                devices.Execute(r.W, Dt);
                if (measure) measured += GC.GetAllocatedBytesForCurrentThread() - before;
                r.Air.Execute(r.W, Dt);
                r.Impact.Execute(r.W, Dt);
                RadioLinkSystem.Update(r.W, r.Drone, Fdp.Toolkit.World.WorldQuery.Of(r.W));   // ⭐ CE-13077 — the motion node models the radio
                DroneBatterySystem.Drain(r.W, r.Drone, Dt);
            }
            void Run(float s) { for (int i = 0; i < (int)(s / Dt); i++) Frame(false); }
            Run(0.2f);
            r.Press(DroneStationChannels.Power); Run(0.3f);
            Assert.Equal(DroneStationMode.Linked, r.Gs.Mode);
            r.Press(DroneStationChannels.Arm); Run(0.3f);
            r.Press(DroneStationChannels.TakeOff); Run(5f);
            Assert.Equal(PilotPhase.Manual, r.Link.Phase);
            r.Sticks(pitch: 0.5f); Run(2f);
            Assert.True(r.At.Y > 10f, $"flew north: y {r.At.Y}");
            Assert.Equal(DroneStationMode.Flying, r.Gs.Mode);
            for (int i = 0; i < 60; i++) Frame(true);
            Assert.Equal(0, measured);
        }

        // ── ⭐ CE-2515 (docs/designs/training/DESIGN_Drone_Operator_Training.md §9.6) — the drone's FLIGHT HISTORY: a current segment + sealed segment records ───────────────────

        /// <summary>A bare drone for <see cref="FlightLogs.Step"/> alone: the log, its records, the battery, the malfunction registry, the exercise result and a network id — every input of a point is set by the rail.</summary>
        private sealed class LogRig : IDisposable
        {
            public readonly EntityRepository W = new();
            public readonly Entity Drone;
            public double Now;
            public bool Air = true;
            public RadioLink Link = new() { Quality = 1f, GpsSats = RemoteLinks.GpsSatsHealthy };   // ⭐ CE-13077 — the log records the motion node's radio
            public Vector3 At = new(100f, 200f, 30f);
            public LogRig()
            {
                W.RegisterComponent<FlightLog>(); W.RegisterComponent<FlightSegment>(); W.RegisterComponent<DroneBattery>();
                W.RegisterComponent<Fdp.Toolkit.Malfunctions.Malfunctions>(); W.RegisterComponent<NetworkIdentity>();
                Drone = W.CreateEntity();
                W.AddComponent(Drone, new DroneBattery { Remaining01 = 0.8f });
                W.AddComponent(Drone, new NetworkIdentity { Value = DroneNetId });
                W.SetSingleton(new GlobalTime { TotalTime = 0d, DeltaTime = 0.1f });
            }
            public bool Has => W.HasComponent<FlightLog>(Drone);
            public FlightLog Log => W.GetComponentRO<FlightLog>(Drone);
            /// <summary>One tick of <paramref name="dt"/> s (the sim time moves, the drone is where <see cref="At"/> says).</summary>
            public void Step(double dt = 0.1) { Now += dt; FlightLogs.Step(W, Drone, At, Now, Air, in Link, (byte)PilotPhase.Manual); }
            public void Run(double seconds, double dt = 0.1) { for (int i = 0, n = (int)Math.Round(seconds / dt); i < n; i++) Step(dt); }
            public System.Collections.Generic.List<FlightSegment> Segments()
            {
                var l = new System.Collections.Generic.List<FlightSegment>();
                foreach (var e in W.Query().With<FlightSegment>().Build()) l.Add(W.GetComponentRO<FlightSegment>(e));
                l.Sort((a, b) => a.Index.CompareTo(b.Index));
                return l;
            }
            public void Dispose() => W.Dispose();
        }

        /// <summary>
        /// ⭐ CE-2515 ① — the point rule: the first point is the TAKE-OFF (the log starts with the flight; nothing before it); then a point every 2 s, or after 20 m, and EXACTLY on an event frame (each event bit, on the
        /// frame it fell); the 64th point SEALS (<c>Sealed</c> = 1 and the record exists WITH its final value), the next tick clears (<c>Segment</c> + 1, <c>Count</c> 0, <c>Sealed</c> 0); a TOUCHDOWN seals the partial segment.
        /// 🔴 Red-proof (compiles): the touchdown not sealing (<c>EvTouchdown</c> dropped from <c>Append</c>'s seal test) ⇒ no record at the landing ⇒ red.
        /// </summary>
        [Fact]
        public void CE2515_APointEveryTwoSeconds_Or20Metres_AndOnEveryEventFrame_The64thSeals_ATouchdownSeals_TheNextTickClears()
        {
            using var r = new LogRig();
            r.Air = false; r.Run(1.0);
            Assert.False(r.Has);                                                                    // nothing is logged before the first take-off
            r.Air = true; r.Step();
            Assert.Equal(1, r.Log.Count);
            Assert.Equal(FlightLogs.EvTakeOff, r.Log.Points[0].Events & FlightLogs.EvTakeOff);     // the first point carries the take-off bit
            Assert.Equal(0f, r.Log.Points[0].T);
            Assert.Equal((byte)80, r.Log.Points[0].Battery);
            r.Run(1.7); Assert.Equal(1, r.Log.Count);                                               // 1.7 s: not yet due
            r.Run(0.4); Assert.Equal(2, r.Log.Count);                                               // 2.1 s: the 2 s point
            r.At += new Vector3(25f, 0f, 0f); r.Step(); Assert.Equal(3, r.Log.Count);              // 25 m at once: a distance point
            r.Step(); Assert.Equal(3, r.Log.Count);                                                 // and not again
            // each event: exactly the frame it fell on, exactly its bit
            void EventFrame(string what, Action cause, byte bit)
            {
                int n = r.Log.Count; r.Step(); Assert.Equal(n, r.Log.Count);                        // a quiet frame first: no point
                cause(); r.Step();
                Assert.True(r.Log.Count == n + 1, what + ": a point on the event frame");
                var p = r.Log.Points[r.Log.Count - 1];
                Assert.Equal(bit, (byte)(p.Events & bit));
                Assert.Equal((float)(r.Now - r.Log.Origin), p.T, 3);
            }
            EventFrame("link lost", () => r.Link.Lost = 1, FlightLogs.EvLinkLost);
            Assert.Equal(FlightLogs.LinkLostByte, r.Log.Points[r.Log.Count - 1].Link);
            EventFrame("link back", () => { r.Link.Lost = 0; r.Link.Quality = 0.5f; }, FlightLogs.EvLinkBack);
            Assert.Equal((byte)50, r.Log.Points[r.Log.Count - 1].Link);
            EventFrame("gps lost", () => r.Link.GpsSats = 0, FlightLogs.EvGpsLost);
            EventFrame("gps back", () => r.Link.GpsSats = RemoteLinks.GpsSatsHealthy, FlightLogs.EvGpsBack);
            EventFrame("malfunction start", () => r.W.AddComponent(r.Drone, MalfunctionOn()), FlightLogs.EvMalfunctionStart);
            EventFrame("malfunction end", () => r.W.SetComponent(r.Drone, new Fdp.Toolkit.Malfunctions.Malfunctions { NextRowId = 2 }), FlightLogs.EvMalfunctionEnd);
            // fill the segment: the 64th point seals
            while (r.Log.Count < FlightLog.Capacity - 1) { r.Run(2.1); }
            Assert.Equal(0, r.Log.Sealed); Assert.Empty(r.Segments());
            while (r.Log.Sealed == 0) r.Step();                                                     // the 64th point seals on its own frame
            Assert.Equal((byte)64, r.Log.Count); Assert.Equal((byte)1, r.Log.Sealed);
            var rec = Assert.Single(r.Segments());
            Assert.Equal((0, (byte)64, DroneNetId), ((int)rec.Index, rec.Count, rec.DroneNetId));
            for (int i = 0; i < 64; i++) Assert.Equal(r.Log.Points[i].T, rec.At(i).T);             // the record is the segment, whole
            r.Step();                                                                               // the next tick clears (and a quiet frame adds no point)
            Assert.Equal((1, 0, 0), ((int)r.Log.Segment, (int)r.Log.Count, (int)r.Log.Sealed));
            // a touchdown seals the PARTIAL segment: the touchdown point is the last of segment 1
            r.Run(2.1); r.Run(2.1);
            int partial = r.Log.Count;
            r.Air = false; r.Step();
            Assert.Equal((byte)(partial + 1), r.Log.Count);
            Assert.Equal(FlightLogs.EvTouchdown, r.Log.Points[r.Log.Count - 1].Events & FlightLogs.EvTouchdown);
            var segs = r.Segments();
            Assert.Equal(2, segs.Count);
            Assert.Equal((1, (byte)(partial + 1)), ((int)segs[1].Index, segs[1].Count));
            r.Run(3.0);                                                                             // on the ground: nothing more is logged; the log was cleared once
            Assert.Equal((2, 0, 0), ((int)r.Log.Segment, (int)r.Log.Count, (int)r.Log.Sealed));
            Assert.Equal(2, r.Segments().Count);
        }

        private static Fdp.Toolkit.Malfunctions.Malfunctions MalfunctionOn()
        {
            var m = new Fdp.Toolkit.Malfunctions.Malfunctions { NextRowId = 2, Count = 1 };
            m.Rows[0] = new Fdp.Toolkit.Malfunctions.MalfunctionRow { Kind = 77, RowId = 1, State = Fdp.Toolkit.Malfunctions.MalfunctionState.Active, StartedAt = 1 };
            return m;
        }

        /// <summary>⭐ CE-2515 ② — a 30-minute simulated flight keeps EVERY point: the sealed segments are contiguous (Index 0 … n − 1), then the current log; times strictly increase across every boundary and no gap exceeds the cadence.</summary>
        [Fact]
        public void CE2515_A30MinuteFlight_KeepsEveryPoint_ContiguousSegmentsThenTheCurrentLog()
        {
            using var r = new LogRig();
            r.Run(1800.0);
            var segs = r.Segments();
            Assert.True(segs.Count >= 13, "30 min at 2 s ≈ 900 points ≈ 14 sealed segments: " + segs.Count);
            for (int i = 0; i < segs.Count; i++) { Assert.Equal(i, segs[i].Index); Assert.Equal((byte)64, segs[i].Count); }   // contiguous, each full
            Assert.Equal(segs.Count, (int)r.Log.Segment);
            double total = segs.Count * 64 + r.Log.Count;
            Assert.InRange(total, 840.0, 905.0);                                                    // one point per 2.0 … 2.1 s over 1800 s (the cadence is checked on 0.1 s ticks)
            double last = -1d; int points = 0;
            void Take(float t) { Assert.True(t > last, $"time increases ({t} after {last})"); if (last >= 0d) Assert.True(t - last <= 2.25, $"no gap: {t - last} s before {t}"); last = t; points++; }
            foreach (var sg in segs) for (int i = 0; i < sg.Count; i++) Take(sg.At(i).T);
            for (int i = 0; i < r.Log.Count; i++) Take(r.Log.Points[i].T);
            Assert.Equal((int)total, points);
        }

        /// <summary>⭐ CE-2515 ③ — a sealed segment NEVER changes: its chunk version and its bytes are the same after hundreds of later ticks (no other record made in between).</summary>
        [Fact]
        public void CE2515_ASealedSegment_NeverChanges()
        {
            using var r = new LogRig();
            while (r.Segments().Count == 0) r.Run(2.1);
            r.Step();                                                                               // the clear
            Entity rec = default; foreach (var e in r.W.Query().With<FlightSegment>().Build()) rec = e;
            uint version = r.W.GetComponentTable<FlightSegment>().GetVersionForEntity(rec.Index);
            var before = r.W.GetComponentRO<FlightSegment>(rec);
            r.Run(60.0);                                                                            // 30 more points: not another seal (64)
            Assert.Single(r.Segments());
            Assert.Equal(version, r.W.GetComponentTable<FlightSegment>().GetVersionForEntity(rec.Index));
            var after = r.W.GetComponentRO<FlightSegment>(rec);
            Assert.True(System.Runtime.InteropServices.MemoryMarshal.AsBytes(System.Runtime.InteropServices.MemoryMarshal.CreateReadOnlySpan(ref before, 1))
                .SequenceEqual(System.Runtime.InteropServices.MemoryMarshal.AsBytes(System.Runtime.InteropServices.MemoryMarshal.CreateReadOnlySpan(ref after, 1))));
        }

        /// <summary>⭐ CE-2515 ④ — 0 B: a steady tick, a point tick and a SEAL (a record created, the log cleared) allocate nothing once warm.</summary>
        [Fact]
        public void CE2515_TheStep_AllocatesNothing_SteadyOrAcrossASeal()
        {
            using var r = new LogRig();
            r.Run(400.0);                                                                           // warm: three seals, the entity table has room
            long before = GC.GetAllocatedBytesForCurrentThread();
            r.Run(400.0);                                                                           // three more seals
            long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.True(r.Segments().Count >= 6, "seals happened inside the measured window");
            Assert.Equal(0L, bytes);
        }

        /// <summary>⭐ CE-2515 — the exercise leaving Running SEALS the partial segment (a debrief opens after the landing: it reads only sealed records).</summary>
        [Fact]
        public void CE2515_TheExerciseLeavingRunning_SealsThePartialSegment()
        {
            using var r = new LogRig();
            r.W.RegisterComponent<Fdp.Toolkit.ScenarioRules.ExerciseResult>();
            var env = r.W.CreateEntity();
            r.W.AddComponent(env, new Fdp.Toolkit.ScenarioRules.ExerciseResult { Phase = Fdp.Toolkit.ScenarioRules.ExercisePhase.Running });
            r.Run(30.0);
            Assert.Empty(r.Segments());                                                             // flying, running: nothing sealed
            r.W.SetComponent(env, new Fdp.Toolkit.ScenarioRules.ExerciseResult { Phase = Fdp.Toolkit.ScenarioRules.ExercisePhase.Closing });
            Fdp.Toolkit.ScenarioRules.ClosePhaseIndex.Invalidate(r.W);
            r.Step();
            var rec = Assert.Single(r.Segments());
            Assert.Equal(0, rec.Index); Assert.True(rec.Count >= 15);
            r.Step();
            Assert.Equal((1, 0), ((int)r.Log.Segment, (int)r.Log.Count));                           // cleared; nothing more while the exercise is not running and nothing is flying new
        }

        /// <summary>
        /// ⭐ CE-2515 ①–③ through the REAL pilot tick (the station, the link, the malfunction registry): the first point is the take-off; a link-loss malfunction writes an event point with the link-lost bit within one frame of the
        /// loss; the repair writes the link-back point; the failsafe lands it and the touchdown seals the segment into a record (the drone's network id) whose last point carries the touchdown bit.
        /// </summary>
        [Fact]
        public void CE2515_ThePilotsTick_WritesTheHistory_TakeOff_LinkLossWithinAFrame_AndTheTouchdownSeals()
        {
            using var r = new Rig();
            r.Launch_();
            Assert.True(r.W.HasComponent<FlightLog>(r.Drone));
            Assert.Equal(FlightLogs.EvTakeOff, r.W.GetComponentRO<FlightLog>(r.Drone).Points[0].Events & FlightLogs.EvTakeOff);
            double lossAt = r.Time;
            r.Fault("drone.link-loss");
            r.Run(0.5f);
            var log = r.W.GetComponentRO<FlightLog>(r.Drone);
            int k = -1;
            for (int i = 0; i < log.Count; i++) if ((log.Points[i].Events & FlightLogs.EvLinkLost) != 0) k = i;   // the LAST one: the first point may carry it too (the radio is not up yet at take-off)
            Assert.True(k > 0, "an event point carries the link-lost bit");
            Assert.InRange(log.Origin + log.Points[k].T, lossAt, lossAt + 2d * Dt + 1e-6);          // within a frame of the fault
            Assert.Equal(FlightLogs.LinkLostByte, log.Points[k].Link);
            r.Repair(); r.Run(0.2f);
            log = r.W.GetComponentRO<FlightLog>(r.Drone);
            bool back = false; for (int i = 0; i < log.Count; i++) back |= (log.Points[i].Events & FlightLogs.EvLinkBack) != 0;
            Assert.True(back, "the link-back event is a point too");
            // the failsafe hovers, returns home and lands: the touchdown seals
            r.Fault("drone.link-loss");
            r.Run(40f);
            Assert.Equal(0, r.W.GetComponentRO<FlightState>(r.Drone).Airborne);
            var segs = new System.Collections.Generic.List<FlightSegment>();
            foreach (var e in r.W.Query().With<FlightSegment>().Build()) segs.Add(r.W.GetComponentRO<FlightSegment>(e));
            Assert.NotEmpty(segs);
            segs.Sort((a, b) => a.Index.CompareTo(b.Index));
            for (int i = 0; i < segs.Count; i++) { Assert.Equal(i, segs[i].Index); Assert.Equal(DroneNetId, segs[i].DroneNetId); }
            Assert.Equal(FlightLogs.EvTouchdown, segs[^1].At(segs[^1].Count - 1).Events & FlightLogs.EvTouchdown);
        }

        /// <summary>⭐ CE-2515 ⑤ (the parallel rule) — the SEAL is a follow-up inside the brain tick's phase: run through <c>BrainTickSystem</c> (the parallel checks on with <c>HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1</c>), the drone writes only its own log, the record is created WITH its value,
        /// and a steady frame allocates nothing.</summary>
        [Fact]
        public void CE2515_UnderTheBrainTick_TheSealIsAFollowUp_AndASteadyFrameAllocatesNothing()
        {
            using var r = new Rig();
            var registry = new BehaviorRegistry();
            CgfBehaviorSetup.LoadFromAiAssembly(registry);
            var ingress = new BehaviorIngressSystem(registry);
            var brains = new BrainTickSystem(registry);
            var devices = new DeviceTickSystem(registry, ingress);
            var possession = new Fdp.Toolkit.Behavior.Possession.PossessionSystem(BehaviorNames.OperatorControl);
            r.W.AddComponent(r.Drone, new BehaviorState());
            r.W.AddComponent(r.Station, new BehaviorState());
            r.W.SetAuthority<BehaviorState>(r.Drone, true);
            Assert.True(ingress.AssignNow(r.W, r.Drone, BehaviorNames.RemotePilot, "{}", BehaviorOrigin.Superior));
            long measured = 0;
            void Frame(bool measure)
            {
                r.Time += Dt;
                r.W.SetSingleton(new GlobalTime { TotalTime = r.Time, DeltaTime = Dt });
                r.W.Tick(); r.W.Bus.SwapBuffers();
                possession.Execute(r.W, Dt);
                long before = GC.GetAllocatedBytesForCurrentThread();
                brains.Execute(r.W, Dt);
                devices.Execute(r.W, Dt);
                if (measure) measured += GC.GetAllocatedBytesForCurrentThread() - before;
                r.Air.Execute(r.W, Dt); r.Impact.Execute(r.W, Dt); DroneBatterySystem.Drain(r.W, r.Drone, Dt); RadioLinkSystem.Update(r.W, r.Drone, Fdp.Toolkit.World.WorldQuery.Of(r.W));   // ⭐ CE-13077
            }
            void Run(float s) { for (int i = 0; i < (int)(s / Dt); i++) Frame(false); }
            Run(0.2f); r.Press(DroneStationChannels.Power); Run(0.3f);
            r.Press(DroneStationChannels.Arm); Run(0.3f);
            r.Press(DroneStationChannels.TakeOff); Run(5f);
            Assert.True(r.W.HasComponent<FlightLog>(r.Drone), "the brain-ticked pilot made the log");
            r.Fault("drone.link-loss"); Run(40f);                                                   // the failsafe lands it: the touchdown seals
            Assert.Equal(0, r.W.GetComponentRO<FlightState>(r.Drone).Airborne);
            int records = 0; foreach (var e in r.W.Query().With<FlightSegment>().Build()) { records++; Assert.Equal(DroneNetId, r.W.GetComponentRO<FlightSegment>(e).DroneNetId); }
            Assert.True(records >= 1, "the touchdown sealed a record through the follow-up");
            for (int i = 0; i < 60; i++) Frame(true);
            Assert.Equal(0, measured);
        }

        // ── ⭐ CE-2509 (docs/designs/training/DESIGN_Drone_Operator_Training.md §10.2, §13.3, MF-3) — the drone's own malfunctions ─────────────────────

        /// <summary>⭐ CE-2509 ① LINK LOSS — the drone's radio down (in range, not jammed): the link is lost and the BUILT failsafe runs (hover, then home); the airframe and its
        /// warnings are untouched; repaired, the link is back. 🔴 Red-proof (compiles): <c>RadioLinks.Of</c> ignoring <c>AirframeCondition.RadioFault</c> ⇒ it never loses the link ⇒ red.</summary>
        [Fact]
        public void CE2509_ALinkLoss_LosesTheLinkInRange_TheFailsafeRuns_NothingElseChanges()
        {
            using var r = new Rig();
            r.Launch_();
            Assert.Equal(PilotPhase.Manual, r.Pilot.Phase);
            r.Fault("drone.link-loss");
            r.Run(0.5f);
            Assert.Equal(1, r.Radio.Lost);
            Assert.Equal(0, r.Radio.Jammed);
            Assert.True(r.Radio.Quality > 0.9f, "in range: the quality is the range's — the radio itself failed");
            Assert.Equal(PilotPhase.FailsafeHover, r.Pilot.Phase);
            Assert.Equal(DroneAlerts.None, r.Link.Alerts);
            Assert.True(r.FliesHealthy, "the fault changes no flight (⭐ CE-13077: it travels in the airframe condition to the muscle's radio / GPS / battery only)");
            r.Run(5f);
            Assert.Contains(r.Pilot.Phase, new[] { PilotPhase.FailsafeReturn, PilotPhase.FailsafeLand });   // the hover ended: home (it hovers over its launch point: at once a landing)
            r.Repair();
            r.Run(0.2f);
            Assert.Equal(0, r.Radio.Lost);
        }

        /// <summary>⭐ CE-2509 ② GPS LOSS — no satellites: the telemetry says <c>GpsSats</c> 0 and <see cref="DroneAlerts.Gps"/>, every drive flies ATTI, an RTH is REFUSED (it stays
        /// in the sticks' phase and the sticks still fly it), and a link loss under it LANDS WHERE IT IS (no failsafe return). 🔴 Red-proof (compiles): the RTH refusal removed
        /// (<c>PhaseFor</c> ignoring <c>gpsLost</c>) ⇒ ReturnHome ⇒ red.</summary>
        [Fact]
        public void CE2509_AGpsLoss_ForcesAtti_RefusesRth_AndTheFailsafeLandsWhereItIs()
        {
            using var r = new Rig();
            r.Launch_();
            Assert.Equal(RemoteLinks.GpsSatsHealthy, r.Radio.GpsSats);
            r.Fault("drone.gps-loss");
            r.Run(0.2f);
            Assert.Equal(0, r.Radio.GpsSats);
            Assert.Equal(DroneAlerts.Gps, r.Link.Alerts);
            Assert.Equal(ManualDrive.FlagAtti, r.Drive.Flags & ManualDrive.FlagAtti);
            Assert.True(r.FliesHealthy, "the fault changes no flight (⭐ CE-13077: it travels in the airframe condition to the muscle's radio / GPS / battery only)");
            r.Press(DroneStationChannels.Rth); r.Run(0.5f);
            Assert.Equal(PilotPhase.Manual, r.Pilot.Phase);
            Assert.Equal(r.Gs.Seq, r.Link.AckSeq);   // the command arrived — and was refused
            var before = r.At;
            r.Sticks(pitch: 1f); r.Run(2f); r.Sticks();
            Assert.True(r.At.Y - before.Y > 3f, $"the sticks still fly it after a refused RTH: moved {r.At.Y - before.Y:F1} m north");   // ATTI: the tilt gathers speed (a hold would be 0)
            r.Fault("drone.link-loss");
            r.Run(6f);
            Assert.Equal(PilotPhase.FailsafeLand, r.Pilot.Phase);
        }

        /// <summary>⭐ CE-2509 ③ FAST DRAIN — the battery's one writer drains × the severity (20 ×), and nothing else changes. 🔴 Red-proof (compiles): the factor dropped ⇒ red.</summary>
        [Fact]
        public void CE2509_AFastDrain_DrainsTheBatteryBySeverity_NothingElseChanges()
        {
            using var healthy = new Rig();
            using var r = new Rig();
            healthy.Launch_(); r.Launch_();
            r.Fault("drone.fast-drain", 20f);
            float h0 = healthy.W.GetComponentRO<DroneBattery>(healthy.Drone).Remaining01, f0 = r.W.GetComponentRO<DroneBattery>(r.Drone).Remaining01;
            healthy.Run(10f); r.Run(10f);
            float hUsed = h0 - healthy.W.GetComponentRO<DroneBattery>(healthy.Drone).Remaining01, fUsed = f0 - r.W.GetComponentRO<DroneBattery>(r.Drone).Remaining01;
            Assert.Equal(20f, fUsed / hUsed, 1);
            Assert.Equal(DroneAlerts.None, r.Link.Alerts);
            Assert.True(r.FliesHealthy, "the fault changes no flight (⭐ CE-13077: it travels in the airframe condition to the muscle's radio / GPS / battery only)");
            Assert.Equal(0, r.Radio.Lost);
        }

        /// <summary>⭐ CE-2509 ④ MOTOR FAILURE — the pilot hands the muscle a PHYSICAL condition (thrust 1 − severity, a yaw drift) and warns MOTOR; the drone sinks to the ground;
        /// repaired, the condition goes back to healthy. ⭐ The muscle reads only <see cref="AirframeCondition"/> (§13.10). 🔴 Red-proof (compiles): <c>WriteAirframe</c> not
        /// called ⇒ no condition ⇒ red.</summary>
        [Fact]
        public void CE2509_AMotorFailure_BecomesTheAirframeCondition_ItSinksAndYaws()
        {
            using var r = new Rig();
            r.Launch_();
            float z0 = r.At.Z;
            float hdg0 = RemotePilotBehavior.HeadingOf(r.W.GetComponentRO<SimTransform>(r.Drone).Rotation);
            r.Fault("drone.motor-failure", 0.5f);
            r.Run(2f);
            var c = r.W.GetComponentRO<AirframeCondition>(r.Drone);
            Assert.Equal(0.5f, c.ThrustFactor, 3);
            Assert.Equal(Fdp.Toolkit.Malfunctions.DroneMalfunctions.MotorYawDegS * 0.5f, c.YawDriftDegS, 3);
            Assert.Equal(DroneAlerts.Motor, r.Link.Alerts);
            Assert.True(r.At.Z < z0 - 1f, $"sank only {z0 - r.At.Z:F2} m in 2 s");
            float hdg = RemotePilotBehavior.HeadingOf(r.W.GetComponentRO<SimTransform>(r.Drone).Rotation);
            Assert.True(MathF.Abs(MathF.IEEERemainder(hdg - hdg0, 2f * MathF.PI)) > 0.3f, "a failed motor yaws it (no heading hold)");
            r.Run(15f);
            Assert.Equal(0, r.W.GetComponentRO<FlightState>(r.Drone).Airborne);
            r.Repair();
            r.Run(0.2f);
            Assert.True(r.W.GetComponentRO<AirframeCondition>(r.Drone).IsHealthy);
            Assert.Equal(DroneAlerts.None, r.Link.Alerts);
        }

        /// <summary>⭐ CE-2509 ⑤ WIND GUST — a gust of the severity's m/s, blowing the way the wind blows (calm: east), in the airframe condition; the telemetry warns WIND n;
        /// POS is pushed off its point while it blows and stays there. 🔴 Red-proof (compiles): the gust left out of the condition ⇒ it holds ⇒ red.</summary>
        [Fact]
        public void CE2509_AWindGust_PushesItOff_AndWarnsWind()
        {
            using var r = new Rig();
            r.Launch_();
            var before = r.At;
            r.Fault("drone.wind-gust", 10f);
            r.Run(4f);
            var c = r.W.GetComponentRO<AirframeCondition>(r.Drone);
            Assert.Equal(new Vector2(10f, 0f), c.GustMps);
            Assert.Equal(1f, c.ThrustFactor);
            Assert.Equal(DroneAlerts.Wind, r.Link.Alerts);
            Assert.Equal(10, r.Link.WindMps);
            Assert.True(r.At.X - before.X > 3f, $"pushed only {r.At.X - before.X:F1} m");
            r.Repair();
            r.Run(0.5f);
            var pushed = r.At;
            r.Run(3f);
            Assert.True(Vector2.Distance(new Vector2(pushed.X, pushed.Y), new Vector2(r.At.X, r.At.Y)) < 0.5f, "the hold stops it where it is; flying back is the trainee's");
        }

        /// <summary>⭐ CE-2509 ⑥ (R-2084) — the faults allocate NOTHING: a steady frame of a drone with no GPS and a gust allocates exactly what a healthy drone's frame does in the
        /// same rig (the rig's own pre-pass is not the subject — <c>SDS2c_EndToEnd_…</c> proves the production ticks at 0 B). 🔴 Red-proof (compiles): a <c>new</c> list per tick
        /// in <c>DroneMalfunctions.Of</c> ⇒ more ⇒ red.</summary>
        [Fact]
        public void CE2509_ASteadyFaultyFrame_AllocatesNoMoreThanAHealthyOne()
        {
            using var healthy = new Rig();
            using var r = new Rig();
            healthy.Launch_(); r.Launch_();
            r.Fault("drone.gps-loss");
            r.Fault("drone.wind-gust", 6f);
            healthy.Run(1f); r.Run(1f);
            long before = GC.GetAllocatedBytesForCurrentThread();
            healthy.Run(0.5f);
            long healthyBytes = GC.GetAllocatedBytesForCurrentThread() - before;
            before = GC.GetAllocatedBytesForCurrentThread();
            r.Run(0.5f);
            Assert.Equal(healthyBytes, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        // ── ⭐ CE-2510 (docs/designs/training/DESIGN_Drone_Operator_Training.md §10.3, §13.4, MF-4) — the reaction judge, a step of the pilot's own tick ─────────

        private static readonly byte Met = (byte)Fdp.Toolkit.Malfunctions.ReactionVerdict.Met, Missed = (byte)Fdp.Toolkit.Malfunctions.ReactionVerdict.Missed,
                                     Pending = (byte)Fdp.Toolkit.Malfunctions.ReactionVerdict.Pending;

        /// <summary>⭐ CE-2510 ① GPS LOSS — LAND within the standard is MET (its seconds from the fault's start); with a 2 s standard and no reaction it is MISSED. 🔴 Red-proof (compiles):
        /// the Land phase not counted ⇒ pending ⇒ red.</summary>
        [Fact]
        public void CE2510_GpsLoss_LandIsMet_NoneIsMissed()
        {
            using var r = new Rig();
            r.Launch_();
            r.Fault("drone.gps-loss");
            r.Run(3f);
            Assert.Equal(Pending, r.Reaction.Met);
            Assert.Equal(Fdp.Toolkit.Malfunctions.DroneReactions.GpsLossWithin, r.Reaction.Within);
            r.Press(DroneStationChannels.Land); r.Run(0.5f);
            Assert.Equal(Met, r.Reaction.Met);
            Assert.InRange(r.Reaction.Seconds, 3f, 3.6f);
            using var late = new Rig();
            late.Launch_();
            late.Fault("drone.gps-loss", within: 2f);
            late.Run(2.5f);
            Assert.Equal(Missed, late.Reaction.Met);
        }

        /// <summary>⭐ CE-2510 ② LINK LOSS — the clock starts when the link is BACK; a NEW command then is MET; none within 15 s is MISSED. 🔴 Red-proof (compiles): the clock
        /// started at the fault's start ⇒ 6 s, not 1 ⇒ red.</summary>
        [Fact]
        public void CE2510_LinkLoss_ANewCommandAfterTheLinkIsBack_IsMet()
        {
            using var r = new Rig();
            r.Launch_();
            r.Fault("drone.link-loss");
            r.Run(5f);
            Assert.Equal(Pending, r.Reaction.Met);
            r.Pass("drone.link-loss");
            r.Run(1f);
            r.Press(DroneStationChannels.Land); r.Run(0.3f);
            Assert.Equal(Met, r.Reaction.Met);
            Assert.InRange(r.Reaction.Seconds, 1f, 1.4f);
            using var none = new Rig();
            none.Launch_();
            none.Fault("drone.link-loss");
            none.Run(2f);
            none.Pass("drone.link-loss");
            none.Run(16f);
            Assert.Equal(Missed, none.Reaction.Met);
        }

        /// <summary>⭐ CE-2510 ③ FAST DRAIN — RTH within 20 s is MET.</summary>
        [Fact]
        public void CE2510_FastDrain_RthIsMet()
        {
            using var r = new Rig();
            r.Launch_();
            r.Sticks(pitch: 0.5f); r.Run(2f); r.Sticks();   // away from home, so the RTH is a flight
            r.Fault("drone.fast-drain", 4f);
            r.Run(4f);
            r.Press(DroneStationChannels.Rth); r.Run(0.3f);
            Assert.Equal(Met, r.Reaction.Met);
            Assert.InRange(r.Reaction.Seconds, 4f, 4.4f);
        }

        /// <summary>⭐ CE-2510 ④ MOTOR FAILURE — touchdown within 10 s is MET (it sinks; LAND hurries it); with a 1 s standard it is MISSED.</summary>
        [Fact]
        public void CE2510_MotorFailure_TouchdownIsMet()
        {
            using var r = new Rig();
            r.Launch_();
            r.Fault("drone.motor-failure", 0.5f);
            r.Press(DroneStationChannels.Land);
            r.Run(10f);
            Assert.Equal(Met, r.Reaction.Met);
            using var late = new Rig();
            late.Launch_();
            late.Fault("drone.motor-failure", 0.5f, within: 1f);
            late.Run(2f);
            Assert.Equal(Missed, late.Reaction.Met);
        }

        /// <summary>⭐ CE-2510 ⑤ WIND GUST — the clock starts when the gust ENDS: a gust that pushed it under 5 m is MET at once; one that pushed it further and nobody flies it
        /// back is MISSED 5 s after it ends.</summary>
        [Fact]
        public void CE2510_WindGust_BackWithin5m_IsMet_NotBackIsMissed()
        {
            using var r = new Rig();
            r.Launch_();
            r.Fault("drone.wind-gust", 5f);
            r.Run(1f);
            r.Pass("drone.wind-gust");
            r.Run(0.2f);
            Assert.Equal(Met, r.Reaction.Met);
            using var far = new Rig();
            far.Launch_();
            far.Fault("drone.wind-gust", 15f);
            far.Run(4f);
            far.Pass("drone.wind-gust");
            far.Run(3f);
            Assert.Equal(Pending, far.Reaction.Met);
            far.Run(3f);
            Assert.Equal(Missed, far.Reaction.Met);
        }

        /// <summary>⭐ CE-2510 ⑥ — a malfunction the instructor ends (Repaired) before any reaction is NOT met, even though the trainee could no longer react.</summary>
        [Fact]
        public void CE2510_ARepairedRowBeforeAReaction_IsMissed()
        {
            using var r = new Rig();
            r.Launch_();
            r.Fault("drone.gps-loss");
            r.Run(1f);
            r.Repair();
            r.Run(0.2f);
            Assert.Equal(Missed, r.Reaction.Met);
        }

        /// <summary>⭐ CE-2510 ⑦ (MD-7) — the measure's subject is the MAN: through the station device he operates (its <c>Operated</c> row names his station) it reaches the drone the
        /// device controls; a drone subject is read directly; a man operating nothing reaches none. And the tally counts a pending reaction as judged, not met.</summary>
        [Fact]
        public void CE2510_TheMeasureReachesTheMansDrone_AndTalliesPendingAsNotMet()
        {
            using var r = new Rig();
            r.Launch_();
            r.Fault("drone.gps-loss");
            r.Fault("drone.motor-failure", 0.5f);
            r.Run(0.2f);
            Assert.Equal((0, 2), r.W.GetComponentRO<Fdp.Toolkit.Malfunctions.MalfunctionReactions>(r.Drone).Tally());   // both pending: judged, not met
            r.Press(DroneStationChannels.Land); r.Run(0.3f);
            Assert.Equal((1, 2), r.W.GetComponentRO<Fdp.Toolkit.Malfunctions.MalfunctionReactions>(r.Drone).Tally());   // LAND answers the GPS loss; the motor waits for touchdown
            // the measure's path: the man → the station his station operates → its drone (the rows as the possession walk writes them)
            var man = r.W.CreateEntity();
            Assert.True(Hrot.AI.Behaviors.Brains.Objectives.MalfunctionReactionBehavior.JudgedOf(r.W, man).IsNull);   // operates nothing
            r.W.AddComponent(man, new Fdp.Toolkit.Behavior.Possession.PossessedBy { StationNodeId = (Fdp.Core.StationId)3, Mode = Fdp.Toolkit.Behavior.Possession.PossessionMode.Fps, Epoch = 1 });
            r.W.AddComponent(r.Station, new Fdp.Toolkit.Behavior.Possession.PossessedBy { StationNodeId = (Fdp.Core.StationId)3, Mode = Fdp.Toolkit.Behavior.Possession.PossessionMode.Operated, Epoch = 1 });
            Assert.Equal(r.Drone, Hrot.AI.Behaviors.Brains.Objectives.MalfunctionReactionBehavior.JudgedOf(r.W, man));
            Assert.Equal(r.Drone, Hrot.AI.Behaviors.Brains.Objectives.MalfunctionReactionBehavior.JudgedOf(r.W, r.Drone));
        }

        /// <summary>⭐ CE-2510 ⑧ — a judged type gets its reactions from CREATION (the catalog): the station-flown drones list a drone kind; a rangefinder lists none.</summary>
        [Fact]
        public void CE2510_ADroneType_IsJudged_ARangefinderIsNot()
        {
            var tkb = HrotEnvironment.CreateTkb();
            Assert.True(Fdp.Toolkit.Malfunctions.MalfunctionTkbTranslator.Judged(tkb.GetByType(TkbEntityTypes.Drone_Recon)!.GetDescriptor<MalfunctionsDto>()!));
            Assert.False(Fdp.Toolkit.Malfunctions.MalfunctionTkbTranslator.Judged(tkb.GetByType(TkbEntityTypes.Device_LaserRangefinder)!.GetDescriptor<MalfunctionsDto>()!));
        }

        // ── ⭐ CE-2512 (docs/designs/training/DESIGN_Drone_Operator_Training.md §9 DR-8) — the man → drone path and the battery input ─────────────────────

        /// <summary>⭐ CE-2512 ① — <c>OperatedDrones.Of</c>, the ONE man → drone path: a drone subject is itself; a man reaches the drone his station operates; a man operating nothing reaches
        /// none. And <c>BatteryLeft</c> reads its charge — NaN (does not apply) once the drone has had a <c>drone.fast-drain</c>. 🔴 Red-proof (compiles): the drain check removed ⇒ a number ⇒ red.</summary>
        [Fact]
        public void CE2512_TheManReachesHisDrone_AndBatteryLeftIsNaAfterAFastDrain()
        {
            Fdp.Toolkit.Utility.StandardInputs.RegisterAll();
            using var r = new Rig(battery: 0.8f);
            r.Launch_();
            var man = r.W.CreateEntity();
            Assert.True(OperatedDrones.Of(r.W, man).IsNull);   // operates nothing
            r.W.AddComponent(man, new Fdp.Toolkit.Behavior.Possession.PossessedBy { StationNodeId = (Fdp.Core.StationId)3, Mode = Fdp.Toolkit.Behavior.Possession.PossessionMode.Fps, Epoch = 1 });
            r.W.AddComponent(r.Station, new Fdp.Toolkit.Behavior.Possession.PossessedBy { StationNodeId = (Fdp.Core.StationId)3, Mode = Fdp.Toolkit.Behavior.Possession.PossessionMode.Operated, Epoch = 1 });
            Assert.Equal(r.Drone, OperatedDrones.Of(r.W, man));
            Assert.Equal(r.Drone, OperatedDrones.Of(r.W, r.Drone));
            Assert.True(Fdp.Toolkit.Utility.UtilityInputReaderStore.TryRead(r.W, "BatteryLeft", man, Entity.Null, out float left));
            Assert.InRange(left, 0.7f, 0.8f);
            r.Fault("drone.fast-drain", 4f);
            Assert.True(Fdp.Toolkit.Utility.UtilityInputReaderStore.TryRead(r.W, "BatteryLeft", man, Entity.Null, out float na));
            Assert.True(float.IsNaN(na), $"after a fast drain the margin does not apply, read {na}");
        }
    }
}
