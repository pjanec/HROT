using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Services;
using Fdp.Toolkit.Terrain;
using Hrot.Map.Common.Replication.Egress;
using Hrot.Map.Common.Replication.Ingress;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐ <c>CE-13010</c> (MF-1 B-3, FP-3 / FP-7; R-4405; 📄 docs/designs/modern-front/DESIGN_Fighting_Position.md) — a man's <see cref="FightingPositionOccupant"/> crosses the wire from
    /// the muscle to the brain's node (<c>dtFightingPosition</c>, 270): the brain holds the same hole, lip and depth — its only view of it — and the "over" sample (Kind 0) takes it
    /// away when he climbs out. 🔴 Red-proof: drop the Kind-0 branch in the ingress ⇒ the brain thinks he is still in the hole.
    /// </summary>
    public sealed class FightingPositionReplicationTests
    {
        private static (EntityRepository World, Entity Man, NetworkEntityMap Map) Node(int manId)
        {
            var w = new EntityRepository();
            w.RegisterComponent<NetworkIdentity>();
            w.RegisterComponent<FightingPositionOccupant>();
            var man = w.CreateEntity();
            w.AddComponent(man, new NetworkIdentity { Value = manId });
            var map = new NetworkEntityMap();
            map.Register(manId, man);
            return (w, man, map);
        }

        [Fact]
        public void AMansHole_ReachesTheBrainsNode_AndClimbingOutRemovesIt()
        {
            var (replica, man, map) = Node(61);
            using (replica)
            {
                var o = new FightingPositionOccupant { At = new Vector3(580f, 120f, 1f), LipFacing = new Vector2(0f, 1f), Depth = 1f, Kind = FightingPositionKind.Foxhole };
                var sample = EntityFightingPositionEgressTranslator.ToSample(61, in o);
                var ingress = new EntityFightingPositionIngressTranslator(participant: null, map);
                using (var cmd = new EntityCommandBuffer())
                {
                    ingress.Apply(in sample, cmd, replica);
                    cmd.Playback(replica);
                }
                var got = replica.GetComponentRO<FightingPositionOccupant>(man);
                Assert.Equal((o.At, o.LipFacing, o.Depth, o.Kind), (got.At, got.LipFacing, got.Depth, got.Kind));
                Assert.Equal(270L, (long)Hrot.NED.Descriptors.EDescriptorType.dtFightingPosition);

                using (var cmd = new EntityCommandBuffer())
                {
                    ingress.Apply(new Hrot.NED.Descriptors.EntityFightingPosition { EntityId = 61 }, cmd, replica);   // he climbed out
                    cmd.Playback(replica);
                }
                Assert.False(replica.HasComponent<FightingPositionOccupant>(man));
            }
        }
    }
}
