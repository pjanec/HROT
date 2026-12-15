using System;
using System.Linq;
using CycloneDDS.Runtime;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Combat.Contracts;
using Fdp.Toolkit.Replication.Services;
using Hrot.NED.Messages;
using Hrot.Network.NED.SimHost;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐ CE-1128 (docs/DESIGN_Visual_Effects.md §10 IM-3, the module diagram) — the marks rounds leave cross the wire as their OWN topic
    /// (<c>RoundImpact</c>, never the detonation): the muscle writes it, every viewer reads it back as a remote
    /// <see cref="RoundImpactNotification"/>, and a MuscleGround node never reads it (its own samples would draw every mark twice).
    /// </summary>
    [Collection("SimHostDds")]
    public class RoundImpactTranslatorTests
    {
        [Fact]
        public void CE1128_ARoundImpactSample_BecomesARemoteImpact_WithItsFace_AndTheShooterResolved()
        {
            using var world = new EntityRepository();
            world.RegisterEvent<RoundImpactNotification>();
            var map = new NetworkEntityMap();
            var shooter = world.CreateEntity();
            map.Register(7, shooter);
            var car = world.CreateEntity();
            map.Register(9, car);
            var view = (ISimulationView)world;
            var cmd = (EntityCommandBuffer)view.GetCommandBuffer();

            new RoundImpactIngressTranslator(participant: null, map, localNodeId: 0).ProcessSample(new RoundImpact
            {
                ShooterEntityId = 7, X = 1f, Y = 2f, Z = 3f, NormalY = -1f, TravelY = 4f, MunitionType = 6003L, Kind = 1, Material = (byte)Fdp.Toolkit.Combat.ImpactMaterial.Brick, ObstacleEntityId = 9,
            }, cmd);
            cmd.Playback(world);
            world.Bus.SwapBuffers();

            var e = Assert.Single(world.Bus.Read<RoundImpactNotification>().ToArray());
            Assert.True(e.IsRemote);
            Assert.Equal(shooter, e.Shooter);
            Assert.Equal((1f, 2f, 3f, -1f, 4f, 6003L, (byte)1), (e.X, e.Y, e.Z, e.NormalY, e.TravelY, e.Ammo, e.Kind));
            Assert.Equal((byte)Fdp.Toolkit.Combat.ImpactMaterial.Brick, e.Material);   // ⭐ CE-11009 (RR-9) — what it struck crosses the wire
            Assert.Equal(car, e.Obstacle);   // ⭐ CE-11119 — and WHICH entity: the parked car, as this node's entity
        }

        private sealed class Capture : Hrot.Map.Common.Dds.IDdsWriter<RoundImpact>
        {
            public System.Collections.Generic.List<RoundImpact> Written { get; } = new();
            public void Write(RoundImpact sample) => Written.Add(sample);
            public void DisposeInstance(RoundImpact key) { }
        }

        /// <summary>⭐ CE-11119 — the egress names the obstacle by its network id; a static-world impact (no obstacle) sends 0.</summary>
        [Fact]
        public void CE11119_TheEgress_NamesTheObstacleByItsNetworkId_AStaticImpactSendsZero()
        {
            using var world = new EntityRepository();
            world.RegisterEvent<RoundImpactNotification>();
            var map = new NetworkEntityMap();
            var car = world.CreateEntity();
            map.Register(9, car);
            world.Bus.Publish(new RoundImpactNotification { X = 1f, Obstacle = car });
            world.Bus.Publish(new RoundImpactNotification { X = 2f });
            world.Bus.SwapBuffers();
            var cap = new Capture();
            new RoundImpactEgressTranslator(cap, map, 1).ScanAndPublish((ISimulationView)world);
            Assert.Equal(new[] { 9, 0 }, cap.Written.Select(w => w.ObstacleEntityId).ToArray());
        }

        /// <summary>⭐ CE-1148 S2 (Node Roles §3.5) — every node reads the marks; its OWN mark comes back from the wire and is dropped by
        /// SourceNodeId, so a marking node draws each mark once. (Replaces the CE-1128 role rail: the pair is in the shared pack now.)</summary>
        [Fact]
        public void CE1148_ANodesOwnMark_IsDropped_AnotherNodesIsKept()
        {
            using var world = new EntityRepository();
            world.RegisterEvent<RoundImpactNotification>();
            var view = (ISimulationView)world;
            var cmd = (EntityCommandBuffer)view.GetCommandBuffer();
            var ingress = new RoundImpactIngressTranslator(participant: null, new NetworkEntityMap(), localNodeId: 5);

            ingress.ProcessSample(new RoundImpact { X = 1f, SourceNodeId = 5 }, cmd);   // mine
            ingress.ProcessSample(new RoundImpact { X = 2f, SourceNodeId = 7 }, cmd);   // another node's
            cmd.Playback(world);
            world.Bus.SwapBuffers();

            var e = Assert.Single(world.Bus.Read<RoundImpactNotification>().ToArray());
            Assert.Equal(2f, e.X);
        }
    }
}
