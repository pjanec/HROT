using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Services;
using Fdp.Toolkit.Replication.Systems;
using Fdp.Toolkit.Terrain;
using Hrot.Map.Common.Replication.Egress;
using Hrot.Map.Common.Replication.Ingress;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-3611</c> (C7; 📄 docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.7; unreal-ig's CE-11133 rule 1) — which moving building a body stands in crosses the wire:
    /// <see cref="Aboard"/> (<c>dtAboard</c> 275, the Muscle group), sent when he boards, moves in it beyond 5 cm / 2°, and leaves — never while he stands still. A reader gets the same frame (by its
    /// network id) and the same place in it (to the float); a leave removes it; the recorded owner never takes its own sample back.
    /// </summary>
    public sealed class EntityAboardTranslatorTests
    {
        private static EntityRepository World()
        {
            var w = new EntityRepository();
            w.RegisterComponent<NetworkIdentity>(); w.RegisterComponent<NetworkAuthority>(); w.RegisterComponent<GhostStateTracker>();
            w.RegisterComponent<Aboard>();
            return w;
        }

        private static Aboard OnDeck(float x, float yaw = 0.3f)
            => new() { Frame = new Fdp.Toolkit.Replication.EntityRef(4200), Local = new Vector3(x, -0.8f, 0.27f), LocalYaw = yaw };

        /// <summary>The ordinal and the ownership: 275, and the Muscle group carries the component (the node that moves the body writes it).</summary>
        [Fact]
        public void CE3611_TheOrdinal_AndTheMuscleOwnsIt()
        {
            Assert.Equal(275L, (long)Hrot.NED.Descriptors.EDescriptorType.dtAboard);
            Assert.Equal(196, GlobalComponentIds.Aboard);
        }

        /// <summary>
        /// ⭐ ① (the wire half) — a rider on another node's frame reaches a receiver (a late joiner: a ghost is made) with the SAME frame and the SAME place in it, to the float (the success
        /// condition's ±1 cm); his leave removes it; the receiver's own body is never overwritten by its own old sample. 🔴 Red-proof: the frame id not carried ⇒ the frame row.
        /// </summary>
        [Fact]
        public void CE3611_ARider_ReachesAReceiver_WithTheSameFrameAndPlace_AndHisLeaveRemovesIt()
        {
            using var late = World();
            var sample = EntityAboardEgressTranslator.ToSample(7500, OnDeck(3.4f));
            var map = new NetworkEntityMap();
            var ingress = new EntityAboardIngressTranslator(participant: null, map, new GhostCreationSystem(map), localNodeId: 3);
            using (var cmd = new EntityCommandBuffer()) { ingress.Receive(in sample, cmd, late); cmd.Playback(late); }
            Assert.True(map.TryGetEntity(7500, out var ghost));
            var got = late.GetComponentRO<Aboard>(ghost);
            Assert.Equal(4200, got.Frame.NetworkId);
            Assert.Equal(OnDeck(3.4f).Local, got.Local);
            Assert.Equal(0.3f, got.LocalYaw);

            var left = sample; left.Active = 0;
            using (var cmd = new EntityCommandBuffer()) { ingress.Receive(in left, cmd, late); cmd.Playback(late); }
            Assert.False(late.HasComponent<Aboard>(ghost), "his leave removes it");

            late.AddComponent(ghost, new NetworkAuthority(primaryOwnerId: 3, localNodeId: 3));
            late.AddComponent(ghost, OnDeck(1f));
            using (var cmd = new EntityCommandBuffer()) { ingress.Receive(in left, cmd, late); cmd.Playback(late); }
            Assert.True(late.HasComponent<Aboard>(ghost), "the owner's own Aboard is never taken by its own old sample");
        }

        /// <summary>⭐ <c>CE-3803</c> — after a world replacement the published instances are deleted and the handles reused: no leave is written for last world's riders.
        /// 🔴 Red-proof: the list not cleared ⇒ a stale Active 0 sample is written.</summary>
        [Fact]
        public void CE3803_AfterAWorldReplacement_NoStaleLeaveIsSent()
        {
            using var w = World();
            var e = w.CreateEntity();
            w.AddComponent(e, new NetworkIdentity(7601));
            w.AddComponent(e, new NetworkAuthority(primaryOwnerId: 1, localNodeId: 1));
            w.AddComponent(e, OnDeck(2f));
            var egress = new EntityAboardEgressTranslator(participant: null);
            egress.ScanAndPublish(w);
            Assert.Equal(1, egress.SentSampleCount);
            WorldEpoch.Advance(w);
            w.RemoveComponent<Aboard>(e);
            egress.ScanAndPublish(w);
            Assert.Equal(1, egress.SentSampleCount);
        }

        /// <summary>
        /// ⭐ The sender writes when he BOARDS, NOT while he stands still (30 ticks: one sample) nor for a 2 cm shuffle, AGAIN when he has walked 10 cm, and ONCE more when he leaves (Active 0).
        /// 🔴 Red-proofs: the place compared exactly ⇒ a sample for the shuffle; the leave not published ⇒ a receiver keeps him aboard.
        /// </summary>
        [Fact]
        public void CE3611_TheSender_WritesTheBoarding_AMoveBeyond5cm_AndTheLeave_NotTheStandingStill()
        {
            using var w = World();
            var e = w.CreateEntity();
            w.AddComponent(e, new NetworkIdentity(7600));
            w.AddComponent(e, new NetworkAuthority(primaryOwnerId: 1, localNodeId: 1));
            w.AddComponent(e, OnDeck(2f));
            var egress = new EntityAboardEgressTranslator(participant: null);
            for (int i = 0; i < 30; i++) egress.ScanAndPublish(w);
            Assert.Equal(1, egress.SentSampleCount);
            w.SetComponent(e, OnDeck(2.02f)); egress.ScanAndPublish(w);
            Assert.Equal(1, egress.SentSampleCount);   // a 2 cm shuffle: nothing
            w.SetComponent(e, OnDeck(2.12f)); egress.ScanAndPublish(w);
            Assert.Equal(2, egress.SentSampleCount);   // 10 cm from the last sent: again
            w.RemoveComponent<Aboard>(e); egress.ScanAndPublish(w);
            Assert.Equal(3, egress.SentSampleCount);   // the leave
            egress.ScanAndPublish(w);
            Assert.Equal(3, egress.SentSampleCount);   // once
        }
    }
}
