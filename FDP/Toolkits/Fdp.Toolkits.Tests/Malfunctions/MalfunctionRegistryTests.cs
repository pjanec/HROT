using System;
using System.Collections.Generic;
using Fbt;
using Fbt.Runtime;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Behavior.Systems;
using Fdp.Toolkit.Behavior.Tests;
using Fdp.Toolkit.Malfunctions;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Edits;
using Fdp.Toolkit.Tkb.Domain;
using Xunit;

namespace Fdp.Toolkit.Malfunctions.Tests
{
    [CollectionDefinition(Name, DisableParallelization = true)]
    public sealed class MalfunctionSerialCollection { public const string Name = "Malfunctions (flips the static parallel-brain switch)"; }

    /// <summary>
    /// ⭐ CE-2503 (docs/designs/malfunctions/DESIGN_Malfunctions.md §3–§8a; MF-1a) — THE MALFUNCTION REGISTRY AND ITS REQUEST PATH, one world: a request through the ONE path
    /// (<see cref="MalfunctionCommands"/> → <c>EditRequests</c> → the owner's <see cref="MalfunctionControl"/> ring) is handled by the entity's OWN step in its tick (the brain tick
    /// and the device tick, serial and parallel), once and in order; the type's catalogue accepts or refuses; every request gets a verdict in the outcome log; rows pass by
    /// duration, end Repaired on an End, and the entity's own logic heals / clears / isolates; a steady frame allocates nothing and writes nothing.
    /// </summary>
    [Collection(MalfunctionSerialCollection.Name)]
    public sealed class MalfunctionRegistryTests
    {
        private const long Type = 9_001;
        private const string KindA = "test.kind-a", KindB = "test.kind-b", NotListed = "test.not-listed", DeviceKind = "device.test-fault";
        private const int UnitRunId = 9811, DeviceRunId = 9812;

        static MalfunctionRegistryTests()
        {
            MalfunctionKinds.Register(KindA);
            MalfunctionKinds.Register(KindB);
            MalfunctionKinds.Register(NotListed);
            MalfunctionKinds.Register(DeviceKind);
        }

        private sealed class Rig : IDisposable
        {
            public readonly EntityRepository W = TestWorldFactory.Create();
            public readonly BehaviorRegistry Registry = new();
            public readonly BehaviorIngressSystem Ingress;
            public readonly BrainTickSystem Brains;
            public readonly DeviceTickSystem Devices;
            public double Now;

            public Rig()
            {
                if (!W.IsComponentTypeRegistered<DeviceInfo>()) W.RegisterComponent<DeviceInfo>();
                if (!W.IsComponentTypeRegistered<TkbIdentity>()) W.RegisterComponent<TkbIdentity>();
                W.RegisterComponent<Malfunctions>();
                W.RegisterComponent<MalfunctionControl>();
                W.SetSingleton(new GlobalTime());
                Register(UnitRunId, "MfUnitRun");
                Register(DeviceRunId, "MfDeviceRun");
                Ingress = new BehaviorIngressSystem(Registry);
                Brains = new BrainTickSystem(Registry);
                Devices = new DeviceTickSystem(Registry, Ingress);
                MalfunctionCatalog.Of(W).Set(Type, new[]
                {
                    new MalfunctionSupport(MalfunctionKinds.HashOf(KindA), 0.2f, 0.8f, 5f, 10f, MalfunctionExit.Cleared, 30f),
                    new MalfunctionSupport(MalfunctionKinds.HashOf(KindB), 1f, 1f, 0f, 0f, MalfunctionExit.None, 0f),
                });
            }

            private void Register(int id, string name)
            {
                var actions = new ActionRegistry<byte, BTreeContext>();
                actions.Register(name, (ref byte _, ref BehaviorTreeState _, ref BTreeContext _, int _) => NodeStatus.Running);
                var blob = new BehaviorTreeBlob
                {
                    TreeName = name, Nodes = new[] { new NodeDefinition { Type = NodeType.Action, RawPayloadIndex = 0, SubtreeOffset = 1 } },
                    MethodNames = new[] { name }, FloatParams = Array.Empty<float>(), IntParams = Array.Empty<int>(),
                };
                Registry.Register(id, name, new BehaviorDefinition
                {
                    Name = name, BrainTier = BehaviorConstants.BrainTierBTree, BTreeInterpreter = new Interpreter<byte, BTreeContext>(blob, actions),
                });
            }

            private void Malfunctioning(Entity e)
            {
                W.AddComponent(e, new TkbIdentity { TkbType = new TkbTypeId(Type) });
                W.AddComponent(e, new Malfunctions { NextRowId = 1 });
                W.AddComponent(e, default(MalfunctionControl));
                // the brain node owns both (HrotOwnershipGroups' brain group) — so a request applies here directly
                W.SetAuthority<Malfunctions>(e, true);
                W.SetAuthority<MalfunctionControl>(e, true);
            }

            /// <summary>A brain-hosted entity, already running.</summary>
            public Entity Unit()
            {
                var u = W.CreateEntity();
                W.AddComponent(u, new BehaviorState { ActiveBehaviorHash = UnitRunId, BrainTier = BehaviorConstants.BrainTierBTree, InstanceId = 1 });
                RootStateAccess.EnsureRootState(W, u);
                Malfunctioning(u);
                return u;
            }

            /// <summary>A device (started by the device tick from its type).</summary>
            public Entity Device()
            {
                var d = W.CreateEntity();
                W.AddComponent(d, new BehaviorState());
                W.AddComponent(d, new DeviceInfo { DeviceType = 77, Behavior = new FixedString64("MfDeviceRun") });
                Malfunctioning(d);
                return d;
            }

            public void Frame(float dt)
            {
                Now += dt;
                W.SetSingleton(new GlobalTime { TotalTime = Now, DeltaTime = dt });
                W.Bus.SwapBuffers();
                if (dt > 0f) { Ingress.Execute(W, dt); Brains.Execute(W, dt); }
                Devices.Execute(W, dt);
            }

            public ref readonly Malfunctions M(Entity e) => ref W.GetComponentRO<Malfunctions>(e);
            public EditOutcome Outcome(Guid id) { Assert.True(EditOutcomeLog.Of(W).TryGet(id, out var o), "no outcome for the request"); return o; }
            public void Dispose() => W.Dispose();
        }

        // ── ⭐ CE-2506 (DESIGN_Malfunctions.md §5a, MF-2) — the generic device kinds in the ONE press reader and the ONE HUD rule ─────────────────────────

        private const int PowerChannel = 2;

        /// <summary>A device of <see cref="Type"/> with a press counter set (<see cref="DeviceInput"/>), its POWER button at <see cref="PowerChannel"/>.</summary>
        private static Entity PressDevice(Rig r)
        {
            if (!r.W.IsComponentTypeRegistered<DeviceInput>()) r.W.RegisterComponent<DeviceInput>();
            MalfunctionCatalog.Of(r.W).SetPowerChannel(Type, PowerChannel);
            var d = r.Device();
            r.W.AddComponent(d, default(DeviceInput));
            return d;
        }

        private static void Press(Rig r, Entity d, int channel)
        {
            ref var input = ref r.W.GetComponentRW<DeviceInput>(d);
            input.Control.Presses[channel]++;
        }

        /// <summary>The device's own logic gives itself a live row of <paramref name="kind"/> (what an applied Start makes).</summary>
        private static void Live(Rig r, Entity d, string kind)
        {
            ref var m = ref r.W.GetComponentRW<Malfunctions>(d);
            int i = m.Count;
            m.Rows[i] = new MalfunctionRow { Kind = MalfunctionKinds.HashOf(kind), RowId = m.NextRowId++, State = MalfunctionState.Active, StartedAt = r.Now };
            m.Count++;
        }

        private static int[] Read(Rig r, Entity d, ref DevicePressTracker t)
        {
            var moved = new int[DevicePresses.Count];
            DevicePressReader.Read(r.W, d, ref t, moved);
            return moved;
        }

        /// <summary>⭐ An INPUT FAULT drops every press — ⛔ never queued: a press after the fault ends counts once, not with the ones made during it. 🔴 Red-proof: the
        /// <c>FilterPresses</c> call out of <c>DevicePressReader.Read</c> ⇒ the presses during the fault reach the device.</summary>
        [Fact]
        public void CE2506_AnInputFault_DropsEveryPress_AndNeverQueuesThem()
        {
            using var r = new Rig();
            var d = PressDevice(r);
            var t = default(DevicePressTracker);
            Read(r, d, ref t);                                        // based
            Live(r, d, "device.input-fault");
            Press(r, d, 0); Press(r, d, 0); Press(r, d, PowerChannel);
            Assert.All(Read(r, d, ref t), n => Assert.Equal(0, n));   // nothing reaches the device, POWER neither
            ref var m = ref r.W.GetComponentRW<Malfunctions>(d);
            MalfunctionOps.EndRow(ref m.Rows[0], MalfunctionExit.Repaired, r.Now, 0);
            Press(r, d, 0);
            Assert.Equal(1, Read(r, d, ref t)[0]);                     // one press — the dropped two are gone
        }

        /// <summary>⭐ A POWER LOSS drops every press but POWER; the second POWER press of the loss (the cycle: off, on) ends it CLEARED. 🔴 Red-proof: the Progress count
        /// removed ⇒ the row never clears.</summary>
        [Fact]
        public void CE2506_APowerLoss_PassesOnlyPower_AndItsPowerCycleClearsIt()
        {
            using var r = new Rig();
            var d = PressDevice(r);
            var t = default(DevicePressTracker);
            Read(r, d, ref t);
            Live(r, d, "device.power-loss");
            Press(r, d, 0); Press(r, d, PowerChannel);
            var moved = Read(r, d, ref t);
            Assert.Equal(0, moved[0]);
            Assert.Equal(1, moved[PowerChannel]);                       // the device turns itself off
            Assert.True(MalfunctionOps.IsLive(in r.M(d), DeviceMalfunctions.PowerLoss));
            Press(r, d, PowerChannel);
            Assert.Equal(1, Read(r, d, ref t)[PowerChannel]);           // … and on again
            var row = Row(r.M(d), DeviceMalfunctions.PowerLoss);
            Assert.Equal(MalfunctionState.Ended, row.State);
            Assert.Equal(MalfunctionExit.Cleared, row.EndedBy);
            Press(r, d, 0);
            Assert.Equal(1, Read(r, d, ref t)[0]);                      // power back: presses act again
        }

        /// <summary>⭐ A type with NO POWER button has no power cycle: every press is dropped and the loss stays (time or the instructor ends it).</summary>
        [Fact]
        public void CE2506_APowerLossOnATypeWithNoPowerButton_DropsEverything_AndStays()
        {
            using var r = new Rig();
            var d = PressDevice(r);
            MalfunctionCatalog.Of(r.W).SetPowerChannel(Type, -1);
            var t = default(DevicePressTracker);
            Read(r, d, ref t);
            Live(r, d, "device.power-loss");
            Press(r, d, PowerChannel); Press(r, d, PowerChannel); Press(r, d, 1);
            Assert.All(Read(r, d, ref t), n => Assert.Equal(0, n));
            Assert.True(MalfunctionOps.IsLive(in r.M(d), DeviceMalfunctions.PowerLoss));
        }

        /// <summary>⭐ The HUD rule: power loss, display fault and video loss hide the device's own HUD; an input fault does not; the NO VIDEO banner shows only for a video
        /// loss with power (a dead device is dark).</summary>
        [Fact]
        public void CE2506_TheHudRule_HidesTheHudForPowerDisplayAndVideo_AndTheBannerOnlyForVideoWithPower()
        {
            using var r = new Rig();
            var d = PressDevice(r);
            Assert.False(DeviceMalfunctions.HidesHud(r.W, d));
            Live(r, d, "device.input-fault");
            Assert.False(DeviceMalfunctions.HidesHud(r.W, d));
            Live(r, d, "device.display-fault");
            Assert.True(DeviceMalfunctions.HidesHud(r.W, d));
            Assert.False(DeviceMalfunctions.VideoLost(r.W, d));
            Live(r, d, "device.video-loss");
            Assert.True(DeviceMalfunctions.VideoLost(r.W, d));
            Live(r, d, "device.power-loss");
            Assert.True(DeviceMalfunctions.HidesHud(r.W, d));
            Assert.True(DeviceMalfunctions.PowerLost(r.W, d));
            Assert.False(DeviceMalfunctions.VideoLost(r.W, d));         // dark: not even the banner
        }

        /// <summary>⭐ 0 B: a press read and the HUD rule on a device with live malfunctions allocate nothing.</summary>
        [Fact]
        public void CE2506_TheEffects_AllocateNothing()
        {
            using var r = new Rig();
            var d = PressDevice(r);
            var t = default(DevicePressTracker);
            Span<int> moved = stackalloc int[DevicePresses.Count];
            DevicePressReader.Read(r.W, d, ref t, moved);
            Live(r, d, "device.input-fault");
            Live(r, d, "device.video-loss");
            for (int i = 0; i < 3; i++) { Press(r, d, 0); DevicePressReader.Read(r.W, d, ref t, moved); DeviceMalfunctions.HidesHud(r.W, d); DeviceMalfunctions.VideoLost(r.W, d); }
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++) { Press(r, d, 0); DevicePressReader.Read(r.W, d, ref t, moved); DeviceMalfunctions.HidesHud(r.W, d); DeviceMalfunctions.VideoLost(r.W, d); }
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        private static MalfunctionRow Row(in Malfunctions m, int kindHash)
        {
            for (int i = 0; i < Malfunctions.Capacity; i++) if (m.Rows[i].Kind == kindHash) return m.Rows[i];
            throw new Xunit.Sdk.XunitException("no row of that kind");
        }

        [Fact]
        public void CE2503_AStart_IsCommittedByTheOwner_HandledInTheEntitysOwnTick_AndAppliedWithItsRow()
        {
            using var r = new Rig();
            var u = r.Unit();
            r.Frame(0.1f);
            var t = MalfunctionCommands.Start(r.W, u, KindA, severity: 5f, durationSeconds: 1f, source: MalfunctionSource.Instructor);
            Assert.Equal(1, r.W.GetComponentRO<MalfunctionControl>(u).Seq);   // committed into the ring on the owner
            Assert.Equal(EditStatus.Pending, r.Outcome(t.RequestId).Status);   // judged later, by the entity
            r.Frame(0.1f);
            var row = Row(r.M(u), MalfunctionKinds.HashOf(KindA));
            Assert.Equal(MalfunctionState.Active, row.State);
            Assert.Equal(MalfunctionSource.Instructor, row.Source);
            Assert.Equal(0.8f, row.Severity);                 // the type's range clamps it (asked 5)
            Assert.Equal(5.0, row.EndsAt - row.StartedAt, 3); // narrowed, never widened (asked 1, the type's minimum is 5)
            Assert.Equal(MalfunctionExit.Cleared, row.Expected);
            Assert.Equal(30f, row.WithinSeconds);
            Assert.Equal(EditStatus.Applied, r.Outcome(t.RequestId).Status);
            Assert.Contains("row #1", r.Outcome(t.RequestId).Reason);
            Assert.Equal(1, r.W.GetComponentRO<MalfunctionControl>(u).Done);
        }

        /// <summary>⑦ the forwarding rail (the silent-default rule): every field a request writes arrives EQUAL in the committed ring entry — no attribute is dropped on the way.</summary>
        [Fact]
        public void CE2503_EveryRequestFieldWritten_ArrivesEqualInTheRing()
        {
            using var r = new Rig();
            var u = r.Unit();
            r.Frame(0.1f);
            MalfunctionCommands.Start(r.W, u, KindB, severity: 0.25f, durationSeconds: 7.5f, expected: MalfunctionExit.Isolated, withinSeconds: 12.5f, source: MalfunctionSource.Instructor);
            MalfunctionCommands.End(r.W, u, rowId: 3, kind: KindA, source: MalfunctionSource.Api);
            var c = r.W.GetComponentRO<MalfunctionControl>(u);
            Assert.Equal(2, c.Seq);
            var start = c.Ring[1 % MalfunctionControl.RingSize];
            Assert.Equal(1, start.Seq);
            Assert.Equal(MalfunctionOp.Start, start.Op);
            Assert.Equal(MalfunctionKinds.HashOf(KindB), start.Kind);
            Assert.Equal(0.25f, start.Severity);
            Assert.Equal(7.5f, start.DurationSeconds);
            Assert.Equal(MalfunctionExit.Isolated, start.Expected);
            Assert.Equal(12.5f, start.WithinSeconds);
            Assert.Equal(MalfunctionSource.Instructor, start.Source);
            var end = c.Ring[2 % MalfunctionControl.RingSize];
            Assert.Equal(2, end.Seq);
            Assert.Equal(MalfunctionOp.End, end.Op);
            Assert.Equal((ushort)3, end.RowId);
            Assert.Equal(MalfunctionKinds.HashOf(KindA), end.Kind);
            Assert.Equal(MalfunctionSource.Api, end.Source);
        }

        [Fact]
        public void CE2503_TwoRequestsInOneFrame_AreBothHandled_InOrder_AndAFifthWaitingOneIsRefusedAtOnce()
        {
            using var r = new Rig();
            var u = r.Unit();
            r.Frame(0.1f);
            var ids = new List<Guid>();
            for (int i = 0; i < MalfunctionControl.RingSize; i++) ids.Add(MalfunctionCommands.Start(r.W, u, i % 2 == 0 ? KindA : KindB).RequestId);
            var fifth = MalfunctionCommands.Start(r.W, u, KindB).RequestId;
            Assert.Equal(EditStatus.Refused, r.Outcome(fifth).Status);   // a full ring answers at once — never silently dropped
            Assert.Contains("waiting", r.Outcome(fifth).Reason);
            r.Frame(0.1f);
            foreach (var id in ids) Assert.Equal(EditStatus.Applied, r.Outcome(id).Status);
            Assert.Equal(4, r.M(u).Count);
            Assert.Equal((ushort)5, r.M(u).NextRowId);   // rows 1..4, numbered in the order asked
        }

        [Fact]
        public void CE2503_AKindTheTypeDoesNotList_IsRefused_WithTheReason_AndMakesNoRow()
        {
            using var r = new Rig();
            var u = r.Unit();
            r.Frame(0.1f);
            var t = MalfunctionCommands.Start(r.W, u, NotListed);
            r.Frame(0.1f);
            Assert.Equal(EditStatus.Refused, r.Outcome(t.RequestId).Status);
            Assert.Contains("not in this type's list", r.Outcome(t.RequestId).Reason);
            Assert.Equal(0, r.M(u).Count);
        }

        [Fact]
        public void CE2503_ARowPassesWhenItsDurationRunsOut_AndAnEndRepairsIt_AlwaysHonoured()
        {
            using var r = new Rig();
            var u = r.Unit();
            r.Frame(0.1f);
            MalfunctionCommands.Start(r.W, u, KindA, durationSeconds: 6f);
            MalfunctionCommands.Start(r.W, u, KindB, durationSeconds: 0f);   // until something ends it
            r.Frame(0.1f);
            for (int i = 0; i < 70; i++) r.Frame(0.1f);   // 7 s
            var a = Row(r.M(u), MalfunctionKinds.HashOf(KindA));
            Assert.Equal(MalfunctionState.Ended, a.State);
            Assert.Equal(MalfunctionExit.Passed, a.EndedBy);
            Assert.Equal(MalfunctionState.Active, Row(r.M(u), MalfunctionKinds.HashOf(KindB)).State);   // no duration: still on
            var end = MalfunctionCommands.End(r.W, u, 0, KindB, MalfunctionSource.Instructor);
            r.Frame(0.1f);
            Assert.Equal(MalfunctionExit.Repaired, Row(r.M(u), MalfunctionKinds.HashOf(KindB)).EndedBy);
            Assert.Equal(EditStatus.Applied, r.Outcome(end.RequestId).Status);
            var none = MalfunctionCommands.End(r.W, u, 0, KindB);
            r.Frame(0.1f);
            Assert.Equal(EditStatus.Refused, r.Outcome(none.RequestId).Status);   // nothing live of that kind
        }

        [Fact]
        public void CE2503_TheEntitysOwnLogic_Heals_Clears_AndIsolates_ItsOwnRows()
        {
            using var r = new Rig();
            var u = r.Unit();
            r.Frame(0.1f);
            MalfunctionCommands.Start(r.W, u, KindA, durationSeconds: 0f);
            MalfunctionCommands.Start(r.W, u, KindB, durationSeconds: 0f);
            r.Frame(0.1f);
            ref var m = ref r.W.GetComponentRW<Malfunctions>(u);
            int a = MalfunctionKinds.HashOf(KindA), b = MalfunctionKinds.HashOf(KindB);
            Assert.True(MalfunctionOps.IsActive(in m, a));
            Assert.True(MalfunctionOps.Isolate(ref m, b));
            Assert.False(MalfunctionOps.IsActive(in m, b));
            Assert.True(MalfunctionOps.IsLive(in m, b));   // isolated: the function stays lost
            MalfunctionOps.Mistake(ref m, a);
            Assert.True(MalfunctionOps.End(ref m, a, MalfunctionExit.Cleared, r.Now));
            var row = Row(in m, a);
            Assert.Equal(MalfunctionExit.Cleared, row.EndedBy);
            Assert.Equal((byte)1, row.Mistakes);
        }

        [Fact]
        public void CE2503_EightLiveRowsRefuseANinth_AndAFullRegistryOfEndedRowsMakesRoomByEvictingTheOldest()
        {
            using var r = new Rig();
            var u = r.Unit();
            r.Frame(0.1f);
            for (int round = 0; round < 2; round++)
                for (int i = 0; i < MalfunctionControl.RingSize; i++) { MalfunctionCommands.Start(r.W, u, KindB, durationSeconds: 0f); if (i == MalfunctionControl.RingSize - 1) r.Frame(0.1f); }
            Assert.Equal(8, r.M(u).Count);
            var ninth = MalfunctionCommands.Start(r.W, u, KindB, durationSeconds: 0f);
            r.Frame(0.1f);
            Assert.Equal(EditStatus.Refused, r.Outcome(ninth.RequestId).Status);
            Assert.Contains("8 active", r.Outcome(ninth.RequestId).Reason);
            ref var m = ref r.W.GetComponentRW<Malfunctions>(u);
            for (int i = 0; i < Malfunctions.Capacity; i++) MalfunctionOps.EndRow(ref m.Rows[i], MalfunctionExit.Healed, i, 0);   // row i ended at t = i
            var next = MalfunctionCommands.Start(r.W, u, KindA);
            r.Frame(0.1f);
            Assert.Equal(EditStatus.Applied, r.Outcome(next.RequestId).Status);
            Assert.Equal(MalfunctionKinds.HashOf(KindA), r.M(u).Rows[0].Kind);   // the oldest ended row (t = 0) made room
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void CE2503_TheStepRidesTheBrainTickAndTheDeviceTick_SerialAndParallel(bool parallel)
        {
            bool was = BrainTickSystem.Parallel;
            BrainTickSystem.Parallel = parallel;
            try
            {
                using var r = new Rig();
                var u = r.Unit();
                var d = r.Device();
                r.Frame(0.1f);
                var tu = MalfunctionCommands.Start(r.W, u, KindB);
                var td = MalfunctionCommands.Start(r.W, d, KindB);
                r.Frame(0.1f);
                Assert.Equal(MalfunctionState.Active, Row(r.M(u), MalfunctionKinds.HashOf(KindB)).State);
                Assert.Equal(MalfunctionState.Active, Row(r.M(d), MalfunctionKinds.HashOf(KindB)).State);
                Assert.Equal(EditStatus.Applied, r.Outcome(tu.RequestId).Status);   // the verdict played after the phase
                Assert.Equal(EditStatus.Applied, r.Outcome(td.RequestId).Status);
                // a paused frame: the device takes a request at once, the brain waits for time to advance
                var pu = MalfunctionCommands.Start(r.W, u, KindA);
                var pd = MalfunctionCommands.Start(r.W, d, KindA);
                r.Frame(0f);
                Assert.Equal(EditStatus.Applied, r.Outcome(pd.RequestId).Status);
                Assert.Equal(EditStatus.Pending, r.Outcome(pu.RequestId).Status);
                r.Frame(0.1f);
                Assert.Equal(EditStatus.Applied, r.Outcome(pu.RequestId).Status);
            }
            finally { BrainTickSystem.Parallel = was; }
        }

        [Fact]
        public void CE2503_ASteadyFrame_AllocatesNothing_AndWritesNoComponent()
        {
            using var r = new Rig();
            var u = r.Unit();
            r.Frame(0.1f);
            MalfunctionCommands.Start(r.W, u, KindB, durationSeconds: 0f);
            for (int i = 0; i < 5; i++) r.Frame(0.1f);   // warm
            uint since = r.W.GlobalVersion;
            long bytes = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 20; i++) MalfunctionStep.Before(r.W, u, r.Now + i * 0.1);
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - bytes);
            Assert.False(r.W.HasComponentChanged(typeof(Malfunctions), since));   // nothing pending, nothing due: not written, so nothing recorded
        }

        [Fact]
        public void CE2503_TheTkbLoad_RefusesATypeWithNoBrainOrDevice_AnUnimplementedKind_AndADeviceKindOnANonDevice()
        {
            static TkbTemplate Template(string name, MalfunctionsDto dto, bool brain, bool device)
            {
                var t = new TkbTemplate(name, 9_100);
                t.AddDescriptor(dto);
                if (brain) t.AddDescriptor(new BehaviorProfileDto());
                if (device) t.AddDescriptor(new DeviceDefDto());
                return t;
            }
            using var r = new Rig();
            var e = r.W.CreateEntity();
            var tr = new MalfunctionTkbTranslator();
            var ok = new MalfunctionsDto { Kinds = { new MalfunctionSupportDto { Kind = KindA } } };
            Assert.Throws<InvalidOperationException>(() => tr.Inject(r.W, e, Template("a rock", ok, brain: false, device: false)));
            Assert.Throws<InvalidOperationException>(() => tr.Inject(r.W, e, Template("typo", new MalfunctionsDto { Kinds = { new MalfunctionSupportDto { Kind = "test.never-registered" } } }, brain: true, device: false)));
            Assert.Throws<InvalidOperationException>(() => tr.Inject(r.W, e, Template("a man", new MalfunctionsDto { Kinds = { new MalfunctionSupportDto { Kind = DeviceKind } } }, brain: true, device: false)));
            tr.Inject(r.W, e, Template("a device", new MalfunctionsDto { Kinds = { new MalfunctionSupportDto { Kind = DeviceKind } } }, brain: false, device: true));
            Assert.True(r.W.HasComponent<Malfunctions>(e) && r.W.HasComponent<MalfunctionControl>(e));
        }

        [Fact]
        public void CE2503_AKindRegisteredTwiceIsOne_AndTheNameResolvesBack()
        {
            Assert.Equal(MalfunctionKinds.Register(KindA), MalfunctionKinds.Register(KindA));
            Assert.Equal(KindA, MalfunctionKinds.NameOf(MalfunctionKinds.HashOf(KindA)));
        }
    }
}
