using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Services;
using Fdp.Toolkit.Replication.Systems;
using Hrot.Map.Common.Replication.Egress;
using Hrot.Map.Common.Replication.Ingress;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>⭐ <c>CE-3909</c> (DESIGN_Flame_Weapons §9.8; R-3136) — a unit's <see cref="LiquidStream"/> crosses the wire whole: the arc and where it ends, every field.</summary>
    public sealed class EntityLiquidStreamTranslatorTests
    {
        private static EntityRepository World()
        {
            var w = new EntityRepository();
            w.RegisterComponent<NetworkIdentity>(); w.RegisterComponent<NetworkAuthority>(); w.RegisterComponent<GhostStateTracker>();
            w.RegisterComponent<LiquidStream>();
            return w;
        }

        private static LiquidStream Hose() => new()
        {
            Active = 1, Kind = 1, Mount = 0, LandedOn = (byte)StreamLanding.Inside, Origin = new WorldPoint(118f, 103.6f, 1.7f), Velocity = new Vector3(-19.1f, 0f, 2.3f),
            FlightSeconds = 0.52f, Landing = new WorldPoint(108.1f, 103.6f, 1.6f), Building = 0, Room = 1, FlowLps = 8f, SplashRadiusM = 1.5f, Intensity = 0f, BurnSeconds = 0f,
            HalfAngleRad = 0.05f,
        };

        [Fact]
        public void CE3909_TheOrdinal_AndTheComponentId()
        {
            Assert.Equal(284L, (long)Hrot.NED.Descriptors.EDescriptorType.dtLiquidStream);
            Assert.Equal(510, GlobalComponentIds.LiquidStream);
        }

        /// <summary>🔴 Red-proof: <c>FromSample</c> dropping the landing's room ⇒ Room reads 0.</summary>
        [Fact]
        public void CE3909_AStream_ReachesAReceiver_WithEveryField_AndItsStopFlipsActive()
        {
            using var late = World();
            var sample = EntityLiquidStreamEgressTranslator.ToSample(7600, Hose());
            var map = new NetworkEntityMap();
            var ingress = new EntityLiquidStreamIngressTranslator(participant: null, map, new GhostCreationSystem(map), localNodeId: 3);
            using (var cmd = new EntityCommandBuffer()) { ingress.Receive(in sample, cmd, late); cmd.Playback(late); }
            Assert.True(map.TryGetEntity(7600, out var ghost));
            Assert.True(Hose().SameAs(late.GetComponentRO<LiquidStream>(ghost)), "every field crosses");

            var off = sample; off.Active = 0;
            using (var cmd = new EntityCommandBuffer()) { ingress.Receive(in off, cmd, late); cmd.Playback(late); }
            var got = late.GetComponentRO<LiquidStream>(ghost);
            Assert.False(got.IsActive);
            Assert.Equal(1, got.Room);   // the last stream is kept, only flipped off
        }
    }
}
