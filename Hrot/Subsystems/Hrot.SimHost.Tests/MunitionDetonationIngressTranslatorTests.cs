using System;
using Hrot.NED.Messages;
using Hrot.Network.NED.SimHost;
using Fdp.Core;
using Fdp.Toolkit.Combat.Contracts;
using Fdp.Toolkit.Replication.Services;
using Fdp.ModuleHost.Abstractions;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// Unit tests for <see cref="MunitionDetonationIngressTranslator"/> (BS1-T012 / PACK-P003).
    ///
    /// PACK-P003: <see cref="DetonationNotification"/> now carries local ECS
    /// <see cref="Entity"/> handles. Tests verify that the translator resolves
    /// <c>long</c> network IDs from the DDS wire message to <see cref="Entity"/> handles
    /// via <see cref="NetworkEntityMap"/>.
    ///
    /// Tests use <see cref="MunitionDetonationIngressTranslator.ProcessSample"/> directly
    /// (internal visibility through <c>InternalsVisibleTo</c>) to verify DDS samples
    /// become <see cref="DetonationNotification"/> ECS events on the local bus.
    /// </summary>
    public class MunitionDetonationIngressTranslatorTests : IDisposable
    {
        private readonly EntityRepository _world;
        private readonly NetworkEntityMap _entityMap;

        public MunitionDetonationIngressTranslatorTests()
        {
            _world = new EntityRepository();
            _world.RegisterEvent<DetonationNotification>();

            _entityMap = new NetworkEntityMap();
        }

        public void Dispose() => _world.Dispose();

        // ── Helpers ───────────────────────────────────────────────────────────

        private MunitionDetonationIngressTranslator BuildTranslator()
            => new MunitionDetonationIngressTranslator(participant: null, _entityMap, localNodeId: 0);

        /// <summary>⭐ CE-1148 S2 (Node Roles §3.5, R-3015) — every node reads the bursts; its OWN detonation (already a local event there)
        /// comes back from the wire and is dropped by SourceNodeId, so nothing downstream counts it twice.</summary>
        [Fact]
        public void CE1148_ANodesOwnDetonation_IsDropped_AnotherNodesIsKept()
        {
            var ingress = new MunitionDetonationIngressTranslator(participant: null, _entityMap, localNodeId: 5);
            var view = (ISimulationView)_world;
            var cmd  = (EntityCommandBuffer)view.GetCommandBuffer();
            ingress.ProcessSample(new MunitionDetonation { HitX = 1f, SourceNodeId = 5 }, cmd, view);   // mine
            ingress.ProcessSample(new MunitionDetonation { HitX = 2f, SourceNodeId = 7 }, cmd, view);   // another node's
            cmd.Playback(_world);
            _world.Bus.SwapBuffers();

            var e = Assert.Single(_world.Bus.Read<DetonationNotification>().ToArray());
            Assert.Equal(2f, e.HitX);
            Assert.True(e.IsRemote);
        }

        private ReadOnlySpan<DetonationNotification> ProcessAndFlush(
            MunitionDetonationIngressTranslator translator,
            in MunitionDetonation msg)
        {
            var view = (ISimulationView)_world;
            var cmd  = (EntityCommandBuffer)view.GetCommandBuffer();

            translator.ProcessSample(in msg, cmd, view);
            cmd.Playback(_world);
            _world.Bus.SwapBuffers();

            return _world.Bus.Read<DetonationNotification>();
        }

        // ── SC-1: DDS message → DetonationNotification with Entity handles ────

        /// <summary>
        /// PACK-P003 SC-1 / BS1-T012 SC-1: A valid <see cref="MunitionDetonation"/> sample
        /// with a known target entity must produce one <see cref="DetonationNotification"/>
        /// on the local event bus with ECS <see cref="Entity"/> handles resolved from the map.
        /// </summary>
        [Fact]
        public void ProcessSample_PublishesDetonationNotification_WhenTargetKnown()
        {
            var translator = BuildTranslator();

            var shooterEntity = _world.CreateEntity();
            var targetEntity  = _world.CreateEntity();
            _entityMap.Register(1, shooterEntity);
            _entityMap.Register(5, targetEntity);

            var msg = new MunitionDetonation
            {
                ShooterEntityId = 1,
                HitEntityId     = 5,
                HitX            = 10f,
                HitY            = 20f,
                HitZ            = 5f,
            };

            var events = ProcessAndFlush(translator, in msg);

            Assert.Equal(1, events.Length);
            // PACK-P003: assert Entity handles, not raw long IDs.
            Assert.Equal(shooterEntity, events[0].Shooter);
            Assert.Equal(targetEntity,  events[0].Target);
            Assert.Equal(10f, events[0].HitX);
            Assert.Equal(20f, events[0].HitY);
            Assert.Equal(5f,  events[0].HitZ);
        }

        // ── SC-2: Unknown target → skipped ────────────────────────────────────

        /// <summary>
        /// PACK-P003 / BS1-T012: When the target entity ID is not in
        /// <see cref="NetworkEntityMap"/>, the sample must be silently skipped and no
        /// event published.
        /// </summary>
        [Fact]
        public void ProcessSample_SkipsSample_WhenTargetUnknown()
        {
            var translator = BuildTranslator();

            var msg = new MunitionDetonation
            {
                ShooterEntityId = 1,
                HitEntityId     = 9999,
            };

            var ex = Record.Exception(() =>
            {
                var view = (ISimulationView)_world;
                var cmd  = (EntityCommandBuffer)view.GetCommandBuffer();
                translator.ProcessSample(in msg, cmd, view);
            });
            Assert.Null(ex);

            _world.Bus.SwapBuffers();
            var events = _world.Bus.Read<DetonationNotification>();
            Assert.Equal(0, events.Length);
        }

        // ── SC-3: Unknown shooter → emitted with Entity.Null shooter ─────────

        /// <summary>
        /// PACK-P003: When the shooter entity ID is not in <see cref="NetworkEntityMap"/>
        /// but the target IS known, the event is still published with
        /// <c>Shooter == Entity.Null</c> (default).
        /// </summary>
        [Fact]
        public void ProcessSample_PublishesWithNullShooter_WhenShooterUnknown()
        {
            var translator    = BuildTranslator();
            var targetEntity  = _world.CreateEntity();
            _entityMap.Register(5, targetEntity);

            // Shooter (1L) is NOT registered.
            var msg = new MunitionDetonation
            {
                ShooterEntityId = 1,
                HitEntityId     = 5,
                HitX            = 1f,
            };

            var events = ProcessAndFlush(translator, in msg);

            Assert.Equal(1, events.Length);
            Assert.Equal(targetEntity,  events[0].Target);
            // Shooter not in map → Entity.Null (default struct).
            Assert.Equal(default(Entity), events[0].Shooter);
        }

        /// <summary>⭐ CE-3533 (marksmanship §26 D-2) — another node's strike lands on the bus with the SHOT, the part and the travel (and no round: it is not here), so the brain's shot record
        /// can join and score it. 🔴 Red-proof (compiles): the ingress not copying <c>BurstIndex</c> ⇒ 0 ⇒ red.</summary>
        [Fact]
        public void CE3533_AnotherNodesStrike_ArrivesWithTheShot_ThePart_AndTheTravel()
        {
            var shooter = _world.CreateEntity(); var target = _world.CreateEntity();
            _entityMap.Register(1, shooter); _entityMap.Register(5, target);
            var e = Assert.Single(ProcessAndFlush(BuildTranslator(), new MunitionDetonation
            {
                ShooterEntityId = 1, HitEntityId = 5, SourceNodeId = 7, RequestId = 41, BurstIndex = 2, HasBodyPart = 1, BodyPart = 4, Face = 3, TravelX = 0.6f, TravelY = 0.8f, TravelZ = -0.1f,
            }).ToArray());
            Assert.True(e.Round.IsNull);
            Assert.Equal((41u, (byte)2, (byte)1, (byte)4, (byte)3), (e.RequestId, e.BurstIndex, e.HasBodyPart, e.BodyPart, e.Face));
            Assert.Equal((0.6f, 0.8f, -0.1f), (e.TravelX, e.TravelY, e.TravelZ));
        }
    }
}
