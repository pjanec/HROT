using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Services;
using Fdp.Toolkit.Replication.Systems;
using Hrot.Map.Common.Replication.Egress;
using Hrot.Map.Common.Replication.Ingress;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-3725</c> (📄 docs/designs/motion-models/DESIGN_Link_Traversal.md LT-8) — a body's crossing crosses the wire: <see cref="LinkTraversal"/> (<c>dtLinkTraversal</c> 271, the Muscle group),
    /// sent when it starts and when it ends — never per tick. A reader gets the same kind, ends and duration and its time on it from the sample's start; an ended crossing is removed;
    /// the recorded owner never takes its own sample back.
    /// </summary>
    public sealed class EntityLinkTraversalTranslatorTests
    {
        private static EntityRepository World()
        {
            var w = new EntityRepository();
            w.RegisterComponent<NetworkIdentity>(); w.RegisterComponent<NetworkAuthority>(); w.RegisterComponent<GhostStateTracker>();
            w.RegisterComponent<LinkTraversal>();
            return w;
        }

        private static LinkTraversal Ladder(float elapsed)
            => new() { Kind = TraversalKind.Ladder, Phase = 1, From = new Vector3(10.6f, 4f, 2f), To = new Vector3(9.4f, 4f, 8f), Duration = 14f, Elapsed = elapsed };

        /// <summary>The ordinal and the ownership: 271, and the Muscle group carries the component (the node that moves the body writes it).</summary>
        [Fact]
        public void CE3725_TheOrdinal_AndTheMuscleOwnsIt()
        {
            Assert.Equal(271L, (long)Hrot.NED.Descriptors.EDescriptorType.dtLinkTraversal);
            Assert.Equal(13, GlobalComponentIds.LinkTraversal);
        }

        /// <summary>
        /// ⭐ A man 5 s up a 14 s ladder reaches a late joiner as the same crossing, 5 s on it (its time from the sample's start); the end (Active 0) removes it; a newer local owner is never
        /// overwritten by its own old sample. 🔴 Red-proof: the time on it not derived from the start ⇒ a late joiner shows him at the ladder's foot.
        /// </summary>
        [Fact]
        public void CE3725_ACrossing_ReachesALateJoiner_AtItsTimeOnIt_AndItsEndRemovesIt()
        {
            using var late = World();
            var sample = EntityLinkTraversalEgressTranslator.ToSample(7300, Ladder(5f), now: 105.0);
            Assert.Equal(100.0, sample.Start, 3);
            var map = new NetworkEntityMap();
            var ingress = new EntityLinkTraversalIngressTranslator(participant: null, map, new GhostCreationSystem(map), localNodeId: 3);

            var got = EntityLinkTraversalIngressTranslator.FromSample(in sample, now: 105.0);
            var want = Ladder(5f);
            Assert.Equal(want.Kind, got.Kind); Assert.Equal(want.From, got.From); Assert.Equal(want.To, got.To); Assert.Equal(want.Duration, got.Duration);
            Assert.Equal(5f, got.Elapsed, 3);
            Assert.Equal(14f, EntityLinkTraversalIngressTranslator.FromSample(in sample, now: 200.0).Elapsed, 3);   // never past its end

            using (var cmd = new EntityCommandBuffer()) { ingress.Receive(in sample, cmd, late); cmd.Playback(late); }
            Assert.True(map.TryGetEntity(7300, out var ghost));
            Assert.Equal(TraversalKind.Ladder, late.GetComponentRO<LinkTraversal>(ghost).Kind);

            var ended = sample; ended.Active = 0;
            using (var cmd = new EntityCommandBuffer()) { ingress.Receive(in ended, cmd, late); cmd.Playback(late); }
            Assert.False(late.HasComponent<LinkTraversal>(ghost), "the end removes the crossing");

            late.AddComponent(ghost, new NetworkAuthority(primaryOwnerId: 3, localNodeId: 3));
            late.AddComponent(ghost, Ladder(1f));
            using (var cmd = new EntityCommandBuffer()) { ingress.Receive(in ended, cmd, late); cmd.Playback(late); }
            Assert.True(late.HasComponent<LinkTraversal>(ghost), "the owner's own crossing is never taken away by its own old sample");
        }

        /// <summary>⭐ <c>CE-13409</c> (Vehicle Appearance §6h DB-6) — the door and its side reach the other nodes: 1 the vehicle's left, 2 its right, 0 none. 🔴 Red-proof: the side read as it is sent ⇒ a right-hand door shown on the left.</summary>
        [Theory]
        [InlineData((sbyte)1, (byte)1)]
        [InlineData((sbyte)-1, (byte)2)]
        [InlineData((sbyte)0, (byte)0)]
        public void CE13409_TheDoor_AndItsSide_CrossTheWire(sbyte side, byte onTheWire)
        {
            var c = new LinkTraversal { Kind = TraversalKind.ExitVehicle, OpeningIdPlus1 = (byte)(side == 0 ? 0 : 3), Side = side, Duration = 4.5f };
            var sample = EntityLinkTraversalEgressTranslator.ToSample(7301, c, now: 10.0);
            Assert.Equal(onTheWire, sample.Side);
            var got = EntityLinkTraversalIngressTranslator.FromSample(in sample, now: 11.0);
            Assert.Equal((c.Kind, c.OpeningIdPlus1, c.Side), (got.Kind, got.OpeningIdPlus1, got.Side));
        }

        /// <summary>
        /// ⭐ <c>CE-13433</c> — getting in AND getting out, the crossing names its vehicle from the first sample to the last (the image generator plays the clip at that vehicle's door), and the other node knows it
        /// as its own entity; a climb names none. 🔴 Red-proofs: the id not sent ⇒ 0 · not resolved on arrival ⇒ Null.
        /// </summary>
        [Theory]
        [InlineData(TraversalKind.EnterVehicle)]
        [InlineData(TraversalKind.ExitVehicle)]
        public void CE13433_TheCrossing_NamesItsVehicle(TraversalKind kind)
        {
            using var w = World();
            var car = w.CreateEntity();
            w.AddComponent(car, new NetworkIdentity(7500));
            var man = w.CreateEntity();
            w.AddComponent(man, new NetworkIdentity(7501));
            w.AddComponent(man, new NetworkAuthority(primaryOwnerId: 1, localNodeId: 1));
            w.AddComponent(man, new LinkTraversal { Kind = kind, Duration = 4.5f, OpeningIdPlus1 = 1, Side = 1, Vehicle = car });
            var egress = new EntityLinkTraversalEgressTranslator(participant: null);
            egress.ScanAndPublish(w);
            Assert.True(egress.TryGetLast(7501, out var sent));
            Assert.Equal((1, 7500), ((int)sent.Active, sent.VehicleId));

            using var other = World();
            var map = new NetworkEntityMap();
            var there = other.CreateEntity();
            map.Register(7500, there);
            var ingress = new EntityLinkTraversalIngressTranslator(participant: null, map, new GhostCreationSystem(map), localNodeId: 3);
            using (var cmd = new EntityCommandBuffer()) { ingress.Receive(in sent, cmd, other); cmd.Playback(other); }
            Assert.True(map.TryGetEntity(7501, out var ghost));
            Assert.Equal(there, other.GetComponentRO<LinkTraversal>(ghost).Vehicle);

            w.RemoveComponent<LinkTraversal>(man);
            egress.ScanAndPublish(w);
            Assert.True(egress.TryGetLast(7501, out var ended));
            Assert.Equal((0, 7500), ((int)ended.Active, ended.VehicleId));
            Assert.Equal(0, EntityLinkTraversalEgressTranslator.ToSample(7300, Ladder(0f), now: 1.0).VehicleId);
        }

        /// <summary>
        /// ⭐ The sender writes a crossing ONCE while it goes on (the time on it is not resent: the same crossing a tick later is the same sample) and ONCE more when it ends (Active 0).
        /// 🔴 Red-proof: the time compared too ⇒ a sample every tick.
        /// </summary>
        [Fact]
        public void CE3725_TheSender_WritesTheStartOnce_AndTheEndOnce()
        {
            using var w = World();
            var e = w.CreateEntity();
            w.AddComponent(e, new NetworkIdentity(7400));
            w.AddComponent(e, new NetworkAuthority(primaryOwnerId: 1, localNodeId: 1));
            w.AddComponent(e, Ladder(0f));
            var egress = new EntityLinkTraversalEgressTranslator(participant: null);
            for (int i = 0; i < 30; i++)
            {
                var c = w.GetComponent<LinkTraversal>(e); c.Elapsed = i / 60f; w.SetComponent(e, c);
                w.SetSimulationTime(50f + i / 60f);                                                          // the sim clock runs with the time on it
                egress.ScanAndPublish(w);
            }
            Assert.Equal(1, egress.SentSampleCount);
            w.RemoveComponent<LinkTraversal>(e);
            egress.ScanAndPublish(w);
            egress.ScanAndPublish(w);
            Assert.Equal(2, egress.SentSampleCount);
        }
    }
}
