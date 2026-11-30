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

            public Rig()
            {
                SimHostComponentRegistry.RegisterAll(W);
                Hrot.SimHost.CognitiveComponentRegistry.RegisterAll(W);
                Fdp.Toolkit.Blueprints.Partitioning.BlueprintTierTable.RegisterAll(W);
                if (!W.Bus.IsRegistered<DeviceInputEvent>()) W.Bus.Register<DeviceInputEvent>();
                var registry = new BehaviorRegistry();
                Tick = new DeviceTickSystem(registry, new BehaviorIngressSystem(registry));
                Tick.Merge.Clock = () => Now;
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
    }
}
