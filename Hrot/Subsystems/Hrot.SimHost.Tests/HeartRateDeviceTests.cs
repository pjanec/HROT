using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Blueprints.Partitioning;
using Hrot.AI.Behaviors.Devices.HeartRate;
using Hrot.CGF.Configuration;
using Hrot.Map.Definitions.Behavior;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐ CE-4810 G-4b (marksmanship design §28; training design T-10 / T-17) — the HEART-RATE BELT and the ONE reader of a device's named output (<see cref="DeviceOutputs"/>).
    /// <para>DERIVED (scripts/derive-hr-lag.py, an independent Euler integration of d(bpm)/dt = (target - bpm)/tau checked against the closed form): rest 70, the scripted walk is Gait 1 = 1.5 m/s ⇒ target 70 + 80 x 1.5/5 = 94 bpm;
    /// the lag is tau = 15 s ⇒ at t = tau the response is 63.2 % of the step: 70 + 0.632 x 24 = 85.17 bpm; at 60 s 93.56 bpm; stress 0.5 adds 25 bpm to the target.</para>
    /// </summary>
    public sealed class HeartRateDeviceTests : IDisposable
    {
        private readonly EntityRepository _w = new();
        private readonly Entity _man, _belt;
        private HeartRateSensorBehavior.HeartRateParams _p;
        private HeartRateSensorBehavior.HeartRateWork _ws;
        private double _now;

        public HeartRateDeviceTests() : this("Fake") { }

        private HeartRateDeviceTests(string source)
        {
            SimHostComponentRegistry.RegisterAll(_w);
            CognitiveComponentRegistry.RegisterAll(_w);
            BlueprintTierTable.RegisterAll(_w);
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(Hrot.Map.Common.HrotEnvironment.CreateTkb());
            _w.SetSingleton(new GlobalTime { TotalTime = 0d, DeltaTime = 0.1f });
            _man = _w.CreateEntity();
            _w.AddComponent(_man, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            _w.AddComponent(_man, new SimVelocity());
            _w.AddComponent(_man, new Stress());
            _w.AddComponent(_man, new PersonCarrier());
            _w.AddComponent(_man, new PassengerBuffer());
            _belt = _w.CreateEntity();
            _w.AddComponent(_belt, new BehaviorState());
            _w.AddComponent(_belt, new DeviceInfo { DeviceType = Hrot.Map.Common.TkbEntityTypes.Device_HeartRateBelt, Behavior = new FixedString64(BehaviorNames.DeviceHeartRate) });
            _w.AddComponent(_belt, new IsEmbarkedTag { VehicleEntity = _man, Seat = 4 });
            _w.GetComponentRW<PassengerBuffer>(_man).Passengers[4] = _belt;
            var bb = default(HeartRateSensorBehavior.HeartRateBlackboard);
            HeartRateSensorBehavior.Resolve(new HeartRateSensorParamsJsonDto { Source = source }, ref bb, _w, _belt);
            _p = bb.Params;
        }

        public void Dispose() => _w.Dispose();

        private void Tick(double dt = 0.1)
        {
            _now += dt;
            _w.SetSingleton(new GlobalTime { TotalTime = _now, DeltaTime = (float)dt });
            Assert.Equal(Fbt.NodeStatus.Running, HeartRateSensorBehavior.Tick(ref _p, ref _ws, _belt, _w));
        }

        /// <summary>The same tick with no assertion machinery in the measured window (xUnit's Assert.Equal on an enum boxes).</summary>
        private void TickRaw(double dt = 0.1)
        {
            _now += dt;
            _w.SetSingleton(new GlobalTime { TotalTime = _now, DeltaTime = (float)dt });
            HeartRateSensorBehavior.Tick(ref _p, ref _ws, _belt, _w);
        }

        private float Bpm => UnitMemory.Get<HeartRateState>(_w, _belt).Bpm;
        private void Walk(float speed) => _w.GetComponentRW<SimVelocity>(_man).Linear = new Vector3(speed, 0f, 0f);
        private void Stressed(float level) => _w.GetComponentRW<Stress>(_man).Level = level;

        /// <summary>The type names its output (T-17): "HeartRate" is panel slot 0, in bpm; its axis is 40…220.</summary>
        [Fact]
        public void G4b_TheBeltType_NamesItsBehaviourAndItsOneOutput()
        {
            var tkb = Hrot.Map.Common.HrotEnvironment.CreateTkb();
            var d = tkb.GetByType(Hrot.Map.Common.TkbEntityTypes.Device_HeartRateBelt).GetDescriptor<Fdp.Toolkit.Tkb.Domain.DeviceDefDto>()!;
            Assert.Equal(BehaviorNames.DeviceHeartRate, d.Behavior);
            Assert.Equal(HeartRateSensorBehavior.ValueBpm, DeviceOutputs.IndexOf(d, "HeartRate"));
            Assert.Equal(HeartRateSensorBehavior.ValueBpm, DeviceOutputs.IndexOf(d, "heartrate"));   // any case
            Assert.Equal(-1, DeviceOutputs.IndexOf(d, "Pulse"));
            Assert.Equal(-1, DeviceOutputs.IndexOf(null, "HeartRate"));
            Assert.Equal("bpm", d.Outputs[0].Unit);
        }

        /// <summary>
        /// The ONE reader: the device itself, or the first device in a man's kit naming the output; an unknown name, a man with no kit and a device with no panel yet read false. 🔴 Red-proof (compiles): the kit walk
        /// returning false (a measure reading the TRAINEE finds nothing) ⇒ the man's read fails ⇒ red.
        /// </summary>
        [Fact]
        public void G4b_DeviceOutputs_ReadsByTheDevice_ByAMansKit_AndRefusesAnUnknownName()
        {
            Assert.False(DeviceOutputs.TryRead(_w, _belt, "HeartRate", out _));   // no panel yet
            Walk(1.5f);
            Tick();
            Assert.True(DeviceOutputs.TryRead(_w, _belt, "HeartRate", out var viaDevice));
            Assert.True(DeviceOutputs.TryRead(_w, _man, "HeartRate", out var viaMan));
            Assert.Equal(viaDevice, viaMan);
            Assert.InRange(viaMan, 93.9f, 94.1f);   // a fake starts AT its target: 94
            Assert.False(DeviceOutputs.TryRead(_w, _man, "Pulse", out _));
            Assert.False(DeviceOutputs.TryRead(_w, Entity.Null, "HeartRate", out _));
            var bare = _w.CreateEntity();
            Assert.False(DeviceOutputs.TryRead(_w, bare, "HeartRate", out _));
        }

        /// <summary>
        /// ⭐ The fake's step response against the DERIVED curve: at rest 70 (a fake starts at its target); the man walks (1.5 m/s ⇒ target 94): at t = tau 15 s the output is 85.17 (63.2 % of the 24 bpm step), at 60 s 93.56;
        /// then stress 0.5 lifts the target by 25 to 119: after another tau the output has covered 63.2 % of THAT step from where it stood. 🔴 Red-proof (compiles): the lag factor (1 - exp(-dt/tau)) replaced by 1 ⇒
        /// the output jumps to the target ⇒ the 15 s row reads 94 ⇒ red.
        /// </summary>
        [Fact]
        public void G4b_TheFakeBelt_FollowsTheDerivedFirstOrderLag_OnWalkingAndOnStress()
        {
            Tick();                                                                          // at rest: target 70
            Assert.Equal(70f, Bpm, 1);
            Walk(1.5f);
            for (int i = 0; i < 150; i++) Tick();                                            // 15 s
            Assert.Equal(85.17f, Bpm, 0.1f);
            for (int i = 0; i < 450; i++) Tick();                                            // 60 s
            Assert.Equal(93.56f, Bpm, 0.1f);
            float before = Bpm;
            Stressed(0.5f);                                                                   // target 119
            for (int i = 0; i < 150; i++) Tick();
            float expected = 119f + (before - 119f) * MathF.Exp(-1f);
            Assert.Equal(expected, Bpm, 0.1f);
            Assert.InRange(Bpm, 109.5f, 109.8f);   // derived: 119 + (93.56 - 119) x e^-1 = 109.64
        }

        /// <summary>A pause (dt 0) stands the belt still — sim time only; the ceiling at running pace and full stress is rest + exertion + stressGain = 200.</summary>
        [Fact]
        public void G4b_TheFakeBelt_StandsStillInAPause_AndNeverExceedsItsCeiling()
        {
            Walk(1.5f);
            for (int i = 0; i < 100; i++) Tick();
            float held = Bpm;
            for (int i = 0; i < 100; i++) Tick(0d);
            Assert.Equal(held, Bpm);
            Walk(12f); Stressed(1f);                                                          // faster than runSpeed, stress beyond 1 is clamped
            for (int i = 0; i < 3000; i++) Tick();
            Assert.InRange(Bpm, 199.5f, 200.0001f);
        }

        /// <summary>Real: the adapter's axis (-1…1) maps onto 40…220 bpm (0 ⇒ 130).</summary>
        [Fact]
        public void G4b_TheRealBelt_PassesTheAdapterAxisThrough()
        {
            using var real = new HeartRateDeviceTests("Real");
            var c = new DeviceControl(); c.Axes[0] = -1f;
            real._w.AddComponent(real._belt, new DeviceInput { Control = c });
            real.Tick(); Assert.Equal(40f, real.Bpm, 1);
            c.Axes[0] = 1f; real._w.SetComponent(real._belt, new DeviceInput { Control = c });
            real.Tick(); Assert.Equal(220f, real.Bpm, 1);
            c.Axes[0] = 0f; real._w.SetComponent(real._belt, new DeviceInput { Control = c });
            real.Tick(); Assert.Equal(130f, real.Bpm, 1);
        }

        /// <summary>HOT PATH — a steady tick (the lag still converging, the panel still writing, then settled) allocates NOTHING (two windows after warm-up).</summary>
        [Fact]
        public void G4b_TheFakeBelt_AllocatesNothing_InASteadyTick()
        {
            Walk(1.5f); Stressed(0.2f);
            for (int i = 0; i < 6000; i++) TickRaw();   // settled: the panel's write-on-change has nothing to write
            long a0 = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 400; i++) TickRaw();
            long a1 = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 400; i++) TickRaw();
            long a2 = GC.GetAllocatedBytesForCurrentThread();
            Assert.Equal((0L, 0L), (a1 - a0, a2 - a1));
        }

        /// <summary>The params check: a source other than Real / Fake, and negative numbers, are refused.</summary>
        [Fact]
        public void G4b_TheParamsCheck_RefusesAnUnknownSourceAndNegativeNumbers()
        {
            Assert.Empty(HeartRateSensorBehavior.Validate("{\"source\":\"Fake\"}"));
            Assert.Empty(HeartRateSensorBehavior.Validate("{}"));
            Assert.NotEmpty(HeartRateSensorBehavior.Validate("{\"source\":\"Pulse\"}"));
            Assert.NotEmpty(HeartRateSensorBehavior.Validate("{\"tauSeconds\":-1}"));
        }
    }
}
