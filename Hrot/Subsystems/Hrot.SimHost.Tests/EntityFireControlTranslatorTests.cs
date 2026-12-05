using System;
using System.Linq;
using System.Numerics;
using System.Threading;
using CycloneDDS.Runtime;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Extensions;
using Fdp.Toolkit.Replication.Services;
using Hrot.Map.Common.Replication.Egress;
using Hrot.Map.Common.Replication.Ingress;
using Hrot.NED.Descriptors;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// SD-S4b (docs/designs/devices/DESIGN_Simulated_Devices.md sec 3.13b D-82 / D-88 / D-96; user, 2026-11-29: "the projectiles are flying on the muscle node ... in cluster mode the muscle is on another node") - THE
    /// FIRE-CONTROL PATH ACROSS TWO NODES: a device's <see cref="FireControl"/> (the Brain group: the guide line, the stick, the launch seq) reaches the node that flies the round, keyed by the device's network id; the
    /// flight of the round (<see cref="GuidedFlight"/>, the Muscle group, written ON THE WEAPON) comes back to the device's brain with the round as a network id and the sight line's offset computed where the round is.
    /// A node that does not own a descriptor sends nothing; a sample for an entity this node has not built is dropped, never invented. Two worlds, one participant, the real translators.
    /// </summary>
    [Trait("Category", "Integration")]
    [Collection("SimHostDds")]
    public sealed class EntityFireControlTranslatorTests
    {
        private const int DeviceId = 7100, WeaponId = 7101, RoundId = 7102;

        private static EntityRepository Node(int local, out NetworkEntityMap map, out Entity device, out Entity weapon, out Entity round, long fireControlOwner, long flightOwner)
        {
            var w = new EntityRepository();
            w.RegisterComponent<NetworkIdentity>();
            w.RegisterComponent<NetworkAuthority>();
            w.RegisterComponent<FireControl>();
            w.RegisterComponent<GuidedFlight>();
            w.RegisterManagedComponent<DescriptorOwnership>();
            var entityMap = new NetworkEntityMap();
            map = entityMap;
            Entity Make(int netId, int primary)
            {
                var e = w.CreateEntity();
                w.AddComponent(e, new NetworkIdentity(netId));
                w.AddComponent(e, new NetworkAuthority(primaryOwnerId: primary, localNodeId: local));
                entityMap.Register(netId, e);
                return e;
            }
            device = Make(DeviceId, 1);
            weapon = Make(WeaponId, 1);
            round = Make(RoundId, 2);
            w.AddComponent(device, new FireControl());
            w.AddComponent(weapon, new GuidedFlight());
            // the descriptor owners, as the ownership grants make them: the device's brain node (1) owns dtFireControl, the muscle node (2) owns dtGuidedFlight (on the weapon)
            w.SetManagedComponent(device, new DescriptorOwnership { Map = new System.Collections.Generic.Dictionary<long, int> { [OwnershipExtensions.PackKey((long)EDescriptorType.dtFireControl, 0)] = (int)fireControlOwner } });
            w.SetManagedComponent(weapon, new DescriptorOwnership { Map = new System.Collections.Generic.Dictionary<long, int> { [OwnershipExtensions.PackKey((long)EDescriptorType.dtGuidedFlight, 0)] = (int)flightOwner } });
            return w;
        }

        [Fact]
        public void SDS4b_TheDevicesFireControl_ReachesTheMuscle_AndTheFlightComesBackToTheBrain_OnChangeOnly()
        {
            using var participant = new DdsParticipant(231u);
            using var brain = Node(1, out var brainMap, out var brainDevice, out var brainWeapon, out _, fireControlOwner: 1, flightOwner: 2);
            using var muscle = Node(2, out var muscleMap, out var muscleDevice, out var muscleWeapon, out var muscleRound, fireControlOwner: 1, flightOwner: 2);
            var fcOut = new EntityFireControlEgressTranslator(participant);
            var fcIn = new EntityFireControlIngressTranslator(participant, muscleMap);
            var flightOut = new EntityGuidedFlightEgressTranslator(participant);
            var flightIn = new EntityGuidedFlightIngressTranslator(participant, brainMap);

            void Hop(EntityRepository from, EntityRepository to, Action scan, Action<IEntityCommandBuffer> poll)
            {
                scan();
                Thread.Sleep(300);
                using var cmd = new EntityCommandBuffer();
                poll(cmd);
                cmd.Playback(to);
            }

            Thread.Sleep(200);
            var fc = new FireControl
            {
                Ready = 1, Selected = 2, Trigger = 1, FireMode = 2, Aim = 1, LaunchSeq = 3, TargetSeq = 4, Target = new Fdp.Toolkit.Replication.EntityRef(RoundId),
                GuideOrigin = new Vector3(1f, 2f, 3f), GuideDir = new Vector3(0f, 1f, 0f), LayDir = new Vector3(0.6f, 0.8f, 0f), AimPoint = new Vector3(5f, 6f, 7f),
                Steer0 = -0.5f, Steer1 = 0.25f, Zoom = 2f, RangeM = 312f,
            };
            brain.SetComponent(brainDevice, fc);
            Hop(brain, muscle, () => fcOut.ScanAndPublish(brain), cmd => fcIn.PollIngress(cmd, muscle));
            Assert.Equal(fc, muscle.GetComponentRO<FireControl>(muscleDevice));   // every field crossed: the launch seq, the guide line, the stick
            Assert.Equal(1, fcOut.SentSampleCount);

            Hop(brain, muscle, () => fcOut.ScanAndPublish(brain), cmd => fcIn.PollIngress(cmd, muscle));
            Assert.Equal(1, fcOut.SentSampleCount);   // unchanged: not sent again

            // the muscle does not own dtFireControl: it publishes nothing, and takes nothing of its own back
            fcOut.ScanAndPublish(muscle);
            Assert.Equal(1, fcOut.SentSampleCount);

            // the muscle writes the flight ON THE WEAPON; the brain's copy of the weapon receives it, the round as the brain's handle (the round is not on the brain here: null) and the aim offset
            muscle.SetComponent(muscleWeapon, new GuidedFlight { LaunchSeq = 3, Round = muscleRound, Live = 1, State = GuidedFlightState.Line, AimBearing10 = -18, AimElevation10 = 6 });
            Hop(muscle, brain, () => flightOut.ScanAndPublish(muscle), cmd => flightIn.PollIngress(cmd, brain));
            var back = brain.GetComponentRO<GuidedFlight>(brainWeapon);
            Assert.Equal(3u, back.LaunchSeq);
            Assert.Equal((byte)1, back.Live);
            Assert.Equal(GuidedFlightState.Line, back.State);
            Assert.Equal((short)-18, back.AimBearing10);
            Assert.Equal((short)6, back.AimElevation10);
            Assert.True(brainMap.TryGetEntity(RoundId, out var brainRound));
            Assert.Equal(brainRound, back.Round);   // the round travelled as its network id and was found here
            Assert.Equal(1, flightOut.SentSampleCount);

            // the brain does not own dtGuidedFlight: nothing back from it
            flightOut.ScanAndPublish(brain);
            Assert.Equal(1, flightOut.SentSampleCount);

            muscle.SetComponent(muscleWeapon, new GuidedFlight { LaunchSeq = 3, Round = muscleRound, Live = 0, State = GuidedFlightState.Ended, AimBearing10 = -18, AimElevation10 = 6 });
            Hop(muscle, brain, () => flightOut.ScanAndPublish(muscle), cmd => flightIn.PollIngress(cmd, brain));
            Assert.Equal((byte)0, brain.GetComponentRO<GuidedFlight>(brainWeapon).Live);
            Assert.Equal(GuidedFlightState.Ended, brain.GetComponentRO<GuidedFlight>(brainWeapon).State);
        }

        /// <summary>A sample for a device this node has not built is dropped and counted, never invented; the pack registers the two pairs (every role runs it).</summary>
        [Fact]
        public void SDS4b_ASampleForAnUnknownEntity_IsDropped_AndTheSharedPackCarriesBothPairs()
        {
            using var w = new EntityRepository();
            w.RegisterComponent<NetworkIdentity>();
            w.RegisterComponent<FireControl>();
            w.RegisterComponent<GuidedFlight>();
            var map = new NetworkEntityMap();
            var fcIn = new EntityFireControlIngressTranslator(null, map);
            var flightIn = new EntityGuidedFlightIngressTranslator(null, map);
            using (var cmd = new EntityCommandBuffer())
            {
                fcIn.Apply(new EntityFireControl { EntityId = 999, LaunchSeq = 1 }, cmd, w);
                flightIn.Apply(new EntityGuidedFlight { EntityId = 999, LaunchSeq = 1, Live = 1 }, cmd, w);
                cmd.Playback(w);
            }
            Assert.Equal(1, fcIn.DroppedSampleCount);
            Assert.Equal(1, flightIn.DroppedSampleCount);

            using var participant = new DdsParticipant(231u);
            var pack = Hrot.Map.Common.Translators.SharedTranslatorPack.Create(participant, map, 1, w.Bus, new Fdp.Toolkit.Replication.Systems.GhostCreationSystem(map)).ToList();
            Assert.Single(Enumerable.OfType<EntityFireControlEgressTranslator>(pack));
            Assert.Single(Enumerable.OfType<EntityFireControlIngressTranslator>(pack));
            Assert.Single(Enumerable.OfType<EntityGuidedFlightEgressTranslator>(pack));
            Assert.Single(Enumerable.OfType<EntityGuidedFlightIngressTranslator>(pack));
        }
    }
}
