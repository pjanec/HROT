using System;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Behavior.Possession;
using Fdp.Toolkit.Behavior.Systems;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐ CE-4737 (docs/designs/training/DESIGN_Training_Stations_And_Equipment.md §19 TST-16) — a replica-served device records WHO feeds it and whether its replica is
    /// heard (<see cref="DeviceInputBinding"/>), written by the device tick on the device itself. ⚠ Here, not in Fdp.Toolkits.Tests: that project's test structs claim
    /// ids 295–299 and the component registry is process-global (a second type on one id throws).
    /// </summary>
    public sealed class DeviceInputBindingTests
    {
        private static readonly StationId Five = (StationId)5;

        private sealed class Rig : IDisposable
        {
            public readonly EntityRepository W = new();
            public readonly DeviceTickSystem Tick;
            public readonly Entity D;
            public double Now;

            public Rig(bool ownClock = true)
            {
                SimHostComponentRegistry.RegisterAll(W);
                Hrot.SimHost.CognitiveComponentRegistry.RegisterAll(W);
                Fdp.Toolkit.Blueprints.Partitioning.BlueprintTierTable.RegisterAll(W);
                if (!W.Bus.IsRegistered<DeviceInputEvent>()) W.Bus.Register<DeviceInputEvent>();
                var registry = new BehaviorRegistry();
                Tick = new DeviceTickSystem(registry, new BehaviorIngressSystem(registry));
                if (ownClock) Tick.Merge.Clock = () => Now;   // ⭐ R-3120 — else the device tick binds the world's DeviceClock
                var man = W.CreateEntity();
                W.AddComponent(man, new PersonCarrier());
                W.AddComponent(man, new PassengerBuffer());
                W.AddComponent(man, new PossessedBy { StationNodeId = Five, Mode = PossessionMode.Fps, Epoch = 1 });
                D = W.CreateEntity();
                W.AddComponent(D, new BehaviorState());
                W.AddComponent(D, new DeviceInfo { DeviceType = 77 });
                W.SetAuthority<BehaviorState>(D, true);
                W.GetComponentRW<PassengerBuffer>(man).Passengers[3] = D;
                W.AddComponent(D, new IsEmbarkedTag { VehicleEntity = man, Seat = 3 });
                Tick.Execute(W, 0f);   // the walk writes the Operated row
            }

            public DeviceInputEncoder Encoder(DeviceInputSource source) => new(source) { Clock = () => Now };
            public void Flush(DeviceInputEncoder e) => e.Flush(W, Five, new[] { D });
            public void Frame() { W.Bus.SwapBuffers(); Tick.Execute(W, 0f); }
            public void Dispose() => W.Dispose();
        }

        /// <summary>
        /// No event yet ⇒ <i>no signal</i>; a replica's events ⇒ its id, source Replica, signal; a quiet LIVE replica (it re-sends only on its 1 s heal) stays heard;
        /// the feed stopping ⇒ <i>no signal</i> within <see cref="DeviceInputMerge.SignalSeconds"/> while a HUD click is heard (source Virtual, still no signal); the
        /// feed returning clears it. A device with no replica gets no binding. 🔴 Red-proofs (compile): the window = <see cref="DeviceInputMerge.HoldSeconds"/> ⇒ the
        /// quiet replica flickers to no signal; <c>physical</c> always true ⇒ the HUD click alone shows a signal.
        /// </summary>
        [Fact]
        public void CE4737_AReplicaServedDevice_RecordsItsFeed_AndNoSignalWhenItDrops()
        {
            using var r = new Rig();
            r.W.AddComponent(r.D, new ReplicaOf { ReplicaId = new FixedString32("R-0417") });
            DeviceInputBinding B() => r.W.GetComponentRO<DeviceInputBinding>(r.D);
            r.Frame();
            Assert.Equal("R-0417", B().ReplicaId.ToString()); Assert.True(B().NoSignal); Assert.Equal(0, B().Heard);

            var replica = r.Encoder(DeviceInputSource.Replica);
            replica.SetAxis(r.D, 0, 0.5f);
            r.Flush(replica); r.Frame();
            Assert.False(B().NoSignal); Assert.Equal(DeviceInputSource.Replica, B().Source);

            for (int i = 1; i <= 6; i++) { r.Now = i * 0.7; r.Flush(replica); r.Frame(); Assert.False(B().NoSignal); }   // quiet but live: the heal keeps it heard

            double dropped = r.Now;   // the feed stops
            var hud = r.Encoder(DeviceInputSource.Virtual);
            r.Now = dropped + DeviceInputMerge.SignalSeconds + 0.1;
            hud.Press(r.D, 0); r.Flush(hud); r.Frame();
            Assert.True(B().NoSignal); Assert.Equal(1, B().Heard); Assert.Equal(DeviceInputSource.Virtual, B().Source);

            r.Now += 0.5; replica.SetAxis(r.D, 0, -0.5f); r.Flush(replica); r.Frame();
            Assert.False(B().NoSignal); Assert.Equal(DeviceInputSource.Replica, B().Source);

            var plain = r.W.CreateEntity();
            r.W.AddComponent(plain, new BehaviorState());
            r.W.AddComponent(plain, new DeviceInfo { DeviceType = 77 });
            r.Frame();
            Assert.False(r.W.HasComponent<DeviceInputBinding>(plain));
        }
        // ── ⭐ R-3120 DCP-S2 — the DEVICE CLOCK (docs/designs/devices/DESIGN_Device_Clock_And_Pause.md) ──────────────────────────────────────────────

        private static void Time(EntityRepository w, double total, float dt, float scale = 1f)
            => w.SetSingleton(new GlobalTime { TotalTime = total, DeltaTime = dt, TimeScale = scale });

        /// <summary>
        /// ⭐ DCP-5 — a replica that drops INSIDE a pause reads <i>no signal</i> after <see cref="DeviceInputMerge.SignalSeconds"/> of PAUSED frames at the verify
        /// run's fixed step — at a reproducible frame (2 s × 60 = frame 120), never before. The station's encoder is on the same clock.
        /// 🔴 Mutation: the merge on sim time (the clock's paused step 0) ⇒ a dropped replica stays heard for the whole pause.
        /// </summary>
        [Fact]
        public void DCP5_AReplicaDroppedInAPause_ReadsNoSignal_AfterTwoSecondsOfPausedFrames()
        {
            using var r = new Rig(ownClock: false);
            var clock = DeviceClock.Of(r.W);
            clock.FixedPauseStep = 1.0 / 60.0;
            r.W.AddComponent(r.D, new ReplicaOf { ReplicaId = new FixedString32("R-0417") });
            DeviceInputBinding B() => r.W.GetComponentRO<DeviceInputBinding>(r.D);
            var replica = new DeviceInputEncoder(DeviceInputSource.Replica) { Clock = () => clock.Now };
            Time(r.W, 10.0, 0.016f);
            replica.SetAxis(r.D, 0, 0.5f); r.Flush(replica); r.Frame();
            Assert.False(B().NoSignal);

            Time(r.W, 10.0, 0f);   // paused; the feed stops
            int k = 0;
            for (; k < 119; k++) { r.Frame(); Assert.False(B().NoSignal, $"no signal too early, paused frame {k + 1}"); }
            for (; k < 125 && !B().NoSignal; k++) r.Frame();
            Assert.True(B().NoSignal);
            Assert.InRange(k, 120, 122);
            Assert.Equal(10.0 + k / 60.0, clock.Now, 6);   // the clock moved only by the paused steps
        }

        /// <summary>
        /// ⭐ DCP-6 — at 4× sim rate a remote replica that heals every WALL second (4 sim s apart) stays HEARD: the window is <c>SignalSeconds × Rate</c>.
        /// 🔴 Mutation: the window without the rate ⇒ no signal between heals.
        /// </summary>
        [Fact]
        public void DCP6_AtFourTimesTheRate_AReplicaHealingEveryWallSecond_StaysHeard()
        {
            using var r = new Rig(ownClock: false);
            r.W.AddComponent(r.D, new ReplicaOf { ReplicaId = new FixedString32("R-0417") });
            DeviceInputBinding B() => r.W.GetComponentRO<DeviceInputBinding>(r.D);
            double wall = 0;
            var replica = new DeviceInputEncoder(DeviceInputSource.Replica) { Clock = () => wall };   // ITS OWN wall clock (another process)
            replica.SetAxis(r.D, 0, 0.5f);
            for (int s = 0; s < 6; s++)   // six wall seconds, 4 sim s each, a heal each
            {
                wall = s; Time(r.W, 4.0 * s, 0.064f, 4f);
                r.Flush(replica); r.Frame();
                Time(r.W, 4.0 * s + 3.9, 0.064f, 4f); r.Frame();   // the frame just before the next heal
                Assert.False(B().NoSignal, $"no signal between heals, wall second {s}");
            }
            Assert.Equal(4.0, DeviceClock.Of(r.W).Rate);
        }

        /// <summary>
        /// ⭐ DCP-5 — a verify run's paused step reaches EVERY world's clock (<see cref="DeviceClock.RunPausedStep"/>), so the input world and the node's merge
        /// agree. 🔴 Red-proof: the step set on ONE clock only ⇒ the second world's clock follows the wall. 📌 coordinator `e1dede9f5`.
        /// </summary>
        [Fact]
        public void DCP5_TheVerifyRunsPausedStep_ReachesEveryWorldsClock()
        {
            using var a = new EntityRepository();
            using var s = new EntityRepository();
            var ca = DeviceClock.Of(a); var cs = DeviceClock.Of(s);
            ca.Wall = () => 0; cs.Wall = () => 0;   // a wall that never moves: only the run's step can move them
            Time(a, 3.0, 0f); Time(s, 3.0, 0f);
            try
            {
                DeviceClock.RunPausedStep = 0.5;
                for (int i = 0; i < 4; i++) { ca.Advance(a); cs.Advance(s); }
                Assert.Equal(5.0, ca.Now, 9);
                Assert.Equal(5.0, cs.Now, 9);
            }
            finally { DeviceClock.RunPausedStep = null; }
            cs.Advance(s);
            Assert.Equal(5.0, cs.Now, 9);   // cleared: the (still) wall again
        }

        /// <summary>⭐ DCP-4 — the clock: running it is sim time (+ what the pauses added); paused it moves by the wall delta (capped) or the fixed step;
        /// monotone over pause / resume; a load to an earlier time reports BACKWARDS.</summary>
        [Fact]
        public void DCP4_TheDeviceClock_SimTimeRunning_WallOrFixedStepPaused_Monotone_AndReportsGoingBack()
        {
            using var w = new EntityRepository();
            var c = DeviceClock.Of(w);
            Assert.Same(c, DeviceClock.Of(w));
            double wall = 100;
            c.Wall = () => wall;
            Time(w, 5.0, 0.1f); Assert.False(c.Advance(w)); Assert.Equal(5.0, c.Now, 9);
            Time(w, 5.0, 0f); wall += 0.2; c.Advance(w); Assert.Equal(5.2, c.Now, 9);        // live pause: the wall
            wall += 10; c.Advance(w); Assert.Equal(5.2 + DeviceClock.MaxPausedStep, c.Now, 9); // a stalled frame: capped
            c.FixedPauseStep = 0.5; wall += 3; c.Advance(w); Assert.Equal(5.95, c.Now, 9);     // verify run: the fixed step
            Time(w, 6.0, 0.1f); Assert.False(c.Advance(w)); Assert.Equal(6.95, c.Now, 9);      // resumed: sim time + the paused sum
            Time(w, 1.0, 0.1f); Assert.True(c.Advance(w));                                      // a load to an earlier time
        }
    }
}
