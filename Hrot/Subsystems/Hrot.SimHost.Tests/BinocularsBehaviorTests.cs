using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Behavior.Possession;
using Fdp.Toolkit.Behavior.Systems;
using Fdp.Toolkit.Blueprints.Partitioning;
using Hrot.AI.Behaviors.Devices.Binoculars;
using Hrot.CGF.Configuration;
using Hrot.Map.Definitions.Behavior;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐ Simulated devices S1d-3 (docs/designs/devices/DESIGN_Simulated_Devices.md §3.10 D-42 / D-75, §3.1 D-48 / R5-13, §3.5 R-4300) — THE BINOCULARS'
    /// logic: a press on ZOOM IN / OUT steps the zoom (clamped), re-reading a frame never presses twice, a new operator epoch re-bases the counters; its
    /// own <see cref="DevicePose"/> takes the step's field of view and the frame's look; end to end through the production registry and the device tick,
    /// in pause (dt = 0), and 0 B per steady frame. 🔴 Red-proof (compiles): <c>DeviceLooks.Follow</c> given a constant field ⇒ the FOV rail fails.
    /// </summary>
    public sealed class BinocularsBehaviorTests
    {
        private sealed class Node : IDisposable
        {
            public readonly EntityRepository W = new();
            public readonly Entity D;
            public BinocularsBehavior.BinocularsParams P;
            public BinocularsBehavior.BinocularsWork Ws;

            public Node()
            {
                SimHostComponentRegistry.RegisterAll(W);
                CognitiveComponentRegistry.RegisterAll(W);
                BlueprintTierTable.RegisterAll(W);
                D = W.CreateEntity();
                W.AddComponent(D, new BehaviorState());
                W.AddComponent(D, new DeviceInfo { DeviceType = 78, Behavior = new FixedString64(BehaviorNames.DeviceBinoculars) });
            }

            public BinocularsState State => UnitMemory.Get<BinocularsState>(W, D);
            public DevicePose Pose => W.HasComponent<DevicePose>(D) ? W.GetComponentRO<DevicePose>(D) : default;

            public void Input(byte zoomIn = 0, byte zoomOut = 0, Quaternion? look = null, byte sensor = 0)
            {
                var c = new DeviceControl();
                c.Presses[BinocularsChannels.ZoomIn] = zoomIn; c.Presses[BinocularsChannels.ZoomOut] = zoomOut; c.Presses[BinocularsChannels.Sensor] = sensor;
                if (look is { } q) { c.Orientation = q; c.Trackers = DeviceControl.OrientationPresent; }
                var input = new DeviceInput { Control = c };
                if (W.HasComponent<DeviceInput>(D)) W.SetComponent(D, input); else W.AddComponent(D, input);
            }

            public void Operated(uint epoch)
            {
                var row = new PossessedBy { StationNodeId = (StationId)5, Mode = PossessionMode.Operated, Epoch = epoch };
                if (W.HasComponent<PossessedBy>(D)) W.SetComponent(D, row); else W.AddComponent(D, row);
            }

            public void Tick() => Assert.Equal(Fbt.NodeStatus.Running, BinocularsBehavior.Tick(ref P, ref Ws, D, W));
            public void Dispose() => W.Dispose();
        }

        /// <summary>
        /// ⭐⭐ CE-11081 + user `2026-11-30` (*"merge the binoculars and thermal binoculars into one single device"*) — THE binoculars (641: <c>Sensors = Day, Thermal</c>,
        /// a SENSOR button) start in DAY with no <see cref="DeviceSensor"/> (absent reads as the type's first mode — a device nobody switches records nothing new), write
        /// THERMAL after a SENSOR press and DAY after the next; a re-read frame does not step it; a device whose type has no modes is untouched; <see cref="DeviceSensors.TryViewOf"/>
        /// answers what a view through it shows; 0 B steady. 🔴 Red-proof: <c>DeviceSensors.Step</c> ignoring the presses ⇒ stays Eye ⇒ red.
        /// </summary>
        [Fact]
        public void CE11081_TheBinoculars_WriteThermalAfterTheirSensorPress_AndDayAfterTheNext_0B()
        {
            using var n = new Node();
            n.W.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(Hrot.Map.Common.HrotEnvironment.CreateTkb());
            n.Operated(1);
            n.Input(sensor: 0);
            n.Tick();                                                                   // a type with no TKB entry (78): no modes
            n.Input(sensor: 1);
            n.Tick();
            Assert.False(n.W.HasComponent<DeviceSensor>(n.D));
            Assert.False(DeviceSensors.TryViewOf(n.W, n.D, out _));                    // the view keeps its own setting

            var info = n.W.GetComponentRO<DeviceInfo>(n.D);
            n.W.SetComponent(n.D, new DeviceInfo { DeviceType = Hrot.Map.Common.TkbEntityTypes.Device_Binoculars, Behavior = info.Behavior });
            n.Tick();                                                                   // no press since the last frame: DAY, nothing written
            Assert.False(n.W.HasComponent<DeviceSensor>(n.D));
            Assert.True(DeviceSensors.TryViewOf(n.W, n.D, out var view));
            Assert.Equal(ViewSensor.Eye, view);
            n.Input(sensor: 2);
            n.Tick();
            Assert.Equal(ViewSensor.Thermal, DeviceSensors.Of(n.W, n.D));             // its SENSOR press ⇒ THERMAL
            n.Tick();                                                                   // the same frame re-read: no press
            Assert.Equal(ViewSensor.Thermal, DeviceSensors.Of(n.W, n.D));
            n.Input(sensor: 3);
            n.Tick();
            Assert.Equal(ViewSensor.Eye, DeviceSensors.Of(n.W, n.D));                 // the next ⇒ DAY
            for (int i = 0; i < 3; i++) n.Tick();
            Span<int> moved = stackalloc int[DevicePresses.Count];
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 50; i++) DeviceSensors.Follow(n.W, n.D, moved);
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);        // the rule itself
            before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 50; i++) BinocularsBehavior.Tick(ref n.P, ref n.Ws, n.D, n.W);   // the behaviour's own tick (⛔ not the harness's Tick: its Assert.Equal allocates)
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        /// <summary>
        /// ⭐ user `2026-11-30` (*"the parameters of the binocular could define whether the binocular supports different … sensor modes"*) — the binoculars' params name
        /// THEIR modes: <c>"sensors": "DayNightVisionThermal"</c> (parsed by the params' one JSON read, accepted by the validator) steps DAY → NV → THERMAL on the same type
        /// that defaults to DAY ⇄ THERMAL; <c>"Day"</c> takes the switch away (no view mode, no chip — <see cref="DeviceSensors.TryViewOf"/> false — and a press does
        /// nothing). 🔴 Red-proof: <c>Follow</c> ignoring the params' set ⇒ the type's DAY → THERMAL ⇒ red.
        /// </summary>
        [Fact]
        public void Sensor_TheBinocularsParams_NameTheirModes_OverTheTypes()
        {
            var dto = System.Text.Json.JsonSerializer.Deserialize<BinocularsParamsJsonDto>("""{"zoom":7,"sensors":"DayNightVisionThermal"}""", BehaviorParams.JsonOptions);
            Assert.Equal(SensorSet.DayNightVisionThermal, dto.Sensors);
            Assert.Empty(BinocularsBehavior.Validate("""{"sensors":"Day"}"""));

            using var n = new Node();
            n.W.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(Hrot.Map.Common.HrotEnvironment.CreateTkb());
            var info = n.W.GetComponentRO<DeviceInfo>(n.D);
            n.W.SetComponent(n.D, new DeviceInfo { DeviceType = Hrot.Map.Common.TkbEntityTypes.Device_Binoculars, Behavior = info.Behavior });
            n.P.Sensors = dto.Sensors;
            n.Operated(1);
            n.Input(sensor: 0); n.Tick();
            Assert.Equal(ViewSensor.Eye, DeviceSensors.Of(n.W, n.D));
            n.Input(sensor: 1); n.Tick();
            Assert.Equal(ViewSensor.NightVision, DeviceSensors.Of(n.W, n.D));        // the params' second mode — not the type's THERMAL
            n.Input(sensor: 2); n.Tick();
            Assert.Equal(ViewSensor.Thermal, DeviceSensors.Of(n.W, n.D));

            n.P.Sensors = SensorSet.Day;                                               // the same binoculars, re-authored DAY only
            n.Input(sensor: 3); n.Tick();
            Assert.Equal(ViewSensor.Eye, DeviceSensors.Of(n.W, n.D));
            Assert.False(DeviceSensors.TryViewOf(n.W, n.D, out _));                   // no view mode, no chip
            n.Input(sensor: 4); n.Tick();
            Assert.Equal(ViewSensor.Eye, DeviceSensors.Of(n.W, n.D));                 // a press does nothing
        }

        [Fact]
        public void S1d3_ZoomPresses_StepTheZoom_Clamped_AndThePoseTakesTheStepsFieldOfView()
        {
            using var n = new Node();
            n.Operated(1);
            n.Input();
            n.Tick();                                                                   // based; the default step
            Assert.Equal(BinocularsZoom.DefaultStep, n.State.Zoom);
            Assert.Equal(DeviceOptics.FovDegrees(7f), n.Pose.FovDegrees, 4);            // 7× ⇒ 50° / 7
            n.Input(zoomIn: 1);
            n.Tick();
            Assert.Equal(2, n.State.Zoom);
            Assert.Equal(5f, n.Pose.FovDegrees, 4);                                     // 10× ⇒ 5°
            n.Input(zoomIn: 3);                                                         // two more presses at the top: clamped
            n.Tick();
            Assert.Equal(2, n.State.Zoom);
            for (int i = 0; i < 3; i++) n.Tick();                                       // the same frame re-read: no press
            Assert.Equal(2, n.State.Zoom);
            n.Input(zoomIn: 3, zoomOut: 2);
            n.Tick();
            Assert.Equal(0, n.State.Zoom);                                              // two steps down
            Assert.Equal(10f, n.Pose.FovDegrees, 4);                                    // 5× ⇒ 10° — CE-1219's old view
            n.Operated(2);                                                              // another operator: the counters re-base
            n.Input(zoomIn: 9, zoomOut: 2);
            n.Tick();
            Assert.Equal(0, n.State.Zoom);
        }

        [Fact]
        public void S1d3_ThePoseFollowsTheFramesLook_RelativeToItsMount_AndIdentityWithoutOne()
        {
            using var n = new Node();
            n.Input();
            n.Tick();
            Assert.Equal(Quaternion.Identity, n.Pose.Orientation);                      // no look: it points as its mount
            var left = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI / 4f) * Quaternion.CreateFromAxisAngle(Vector3.UnitY, -0.1f);
            n.Input(look: left);
            n.Tick();
            var fwd = Vector3.Transform(Vector3.UnitX, n.Pose.Orientation);
            Assert.Equal(Vector3.Transform(Vector3.UnitX, left).X, fwd.X, 4);
            Assert.True(fwd.Y > 0.6f && fwd.Z > 0.05f, "45° left and a little up");
        }

        // ── end to end: the production registry and the device tick (paused) ────────────────────────────────────────────────────────────

        [Fact]
        public void S1d3_EndToEnd_InPause_TheDeviceTickStartsTheBinoculars_AZoomPressSteps_AndASteadyFrameAllocatesNothing()
        {
            using var w = new EntityRepository();
            SimHostComponentRegistry.RegisterAll(w);
            CognitiveComponentRegistry.RegisterAll(w);
            BlueprintTierTable.RegisterAll(w);
            var registry = new BehaviorRegistry();
            CgfBehaviorSetup.LoadFromAiAssembly(registry);
            var ingress = new BehaviorIngressSystem(registry);
            var devices = new DeviceTickSystem(registry, ingress);
            var d = w.CreateEntity();
            w.AddComponent(d, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            w.AddComponent(d, new BehaviorState());
            w.AddComponent(d, new DeviceInfo { DeviceType = 78, Behavior = new FixedString64(BehaviorNames.DeviceBinoculars) });
            void Press(byte zoomIn)
            {
                var c = new DeviceControl();
                c.Presses[BinocularsChannels.ZoomIn] = zoomIn;
                var input = new DeviceInput { Control = c };
                if (w.HasComponent<DeviceInput>(d)) w.SetComponent(d, input); else w.AddComponent(d, input);
            }
            void Frame() { w.Bus.SwapBuffers(); devices.Execute(w, 0f); }
            Press(0);
            for (int i = 0; i < 3; i++) Frame();
            Assert.Equal(1, devices.Starts);
            Assert.Equal(BinocularsZoom.DefaultStep, UnitMemory.Get<BinocularsState>(w, d).Zoom);
            Press(1);
            Frame();
            Assert.Equal(2, UnitMemory.Get<BinocularsState>(w, d).Zoom);                 // paused: the zoom still steps (its own state, R-4300)
            Assert.Equal(5f, w.GetComponentRO<DevicePose>(d).FovDegrees, 4);
            for (int i = 0; i < 30; i++) Frame();
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 50; i++) Frame();
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        /// <summary>⭐⭐ CE-6672 (DESIGN_Simulated_Devices §3.10c P-4) — a REPLACED <c>DeviceParams</c> record restarts the running device with the new values (through the
        /// same ingress start); an unchanged record restarts nothing and a steady frame allocates nothing; a refused value leaves the old run going; a device refused at
        /// its start runs once its record is fixed. 🔴 Red-proof: the record compare dropped from <c>RestartIfReconfigured</c> ⇒ red.</summary>
        [Fact]
        public void CE6672_AReplacedParamsRecord_RestartsTheDevice_AnUnchangedOneDoesNot()
        {
            using var w = new EntityRepository();
            SimHostComponentRegistry.RegisterAll(w);
            CognitiveComponentRegistry.RegisterAll(w);
            BlueprintTierTable.RegisterAll(w);
            var registry = new BehaviorRegistry();
            CgfBehaviorSetup.LoadFromAiAssembly(registry);
            var devices = new DeviceTickSystem(registry, new BehaviorIngressSystem(registry));
            Entity Device(string json)
            {
                var e = w.CreateEntity();
                w.AddComponent(e, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
                w.AddComponent(e, new BehaviorState());
                w.AddComponent(e, new DeviceInfo { DeviceType = 78, Behavior = new FixedString64(BehaviorNames.DeviceBinoculars) });
                w.SetManagedComponent(e, new DeviceParams { Json = json });
                return e;
            }
            var d = Device("{\"zoom\":5}");
            void Frame() { w.Bus.SwapBuffers(); devices.Execute(w, 0f); }
            for (int i = 0; i < 3; i++) Frame();
            Assert.Equal(1, devices.Starts);
            Assert.Equal(0, UnitMemory.Get<BinocularsState>(w, d).Zoom);                  // 5× is the lowest step
            Assert.Equal(10f, w.GetComponentRO<DevicePose>(d).FovDegrees, 4);
            uint run = w.GetComponentRO<BehaviorState>(d).InstanceId;
            for (int i = 0; i < 30; i++) Frame();
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 50; i++) Frame();
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
            Assert.Equal(0, devices.Restarts);                                           // the same record: no restart
            Assert.Equal(run, w.GetComponentRO<BehaviorState>(d).InstanceId);

            // ⭐ CE-6671 — a restore (a review return) gives a NEW record object with the SAME params: no restart, the run keeps its id. 🔴 Red-proof: compare by reference ⇒ red.
            w.SetManagedComponent(d, new DeviceParams { Json = "{\"zoom\":5}" });
            Frame(); Frame();
            Assert.Equal(0, devices.Restarts);
            Assert.Equal(run, w.GetComponentRO<BehaviorState>(d).InstanceId);

            w.SetManagedComponent(d, new DeviceParams { Json = "{\"zoom\":10}" });
            Frame(); Frame();
            Assert.Equal(1, devices.Restarts);
            Assert.NotEqual(run, w.GetComponentRO<BehaviorState>(d).InstanceId);
            Assert.Equal(2, UnitMemory.Get<BinocularsState>(w, d).Zoom);                  // it starts again at 10×
            Assert.Equal(1, devices.Starts);

            w.SetManagedComponent(d, new DeviceParams { Json = "{\"zoom\":6}" });          // refused: the old run goes on, judged once
            uint run2 = w.GetComponentRO<BehaviorState>(d).InstanceId;
            for (int i = 0; i < 5; i++) Frame();
            Assert.Equal(1, devices.Restarts);
            Assert.Equal(1, devices.Refused);
            Assert.Equal(run2, w.GetComponentRO<BehaviorState>(d).InstanceId);

            var bad = Device("{\"zoom\":6}");                                               // refused at its start...
            for (int i = 0; i < 3; i++) Frame();
            Assert.Equal(1, devices.Starts);
            w.SetManagedComponent(bad, new DeviceParams { Json = "{\"zoom\":7}" });         // ...and runs once fixed
            for (int i = 0; i < 2; i++) Frame();
            Assert.Equal(2, devices.Starts);
        }
    }
}
