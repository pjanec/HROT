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
    /// ⭐ CE-3538 (docs/designs/devices/DESIGN_Simulated_Devices.md §3.8 LS-14, R7-8) — THE LASER'S WIRE ACROSS TWO NODES: a device's <see cref="LaserPointing"/> and
    /// <see cref="DevicePose"/> (the Brain group: its logic writes them) reach the node that traces the beam, keyed by the device's network id; the <see cref="LaserSpot"/>
    /// the muscle writes ON the device comes back to the brain with the body hit as a network id. A node that does not own a descriptor sends nothing; a sample for an
    /// entity this node has not built is dropped. Two worlds, one participant, the real translators (the <c>EntityFireControlTranslatorTests</c> shape).
    /// ⛔ Before CE-3538 no translator carried either, so on a split the rangefinder's request never reached the muscle and its range never came back.
    /// </summary>
    [Trait("Category", "Integration")]
    [Collection("SimHostDds")]
    public sealed class EntityLaserTranslatorTests
    {
        private const int DeviceId = 7200, TargetId = 7201;

        private static EntityRepository Node(int local, out NetworkEntityMap map, out Entity device, out Entity target)
        {
            var w = new EntityRepository();
            w.RegisterComponent<NetworkIdentity>();
            w.RegisterComponent<NetworkAuthority>();
            w.RegisterComponent<LaserPointing>();
            w.RegisterComponent<LaserSpot>();
            w.RegisterComponent<DevicePose>();
            w.RegisterManagedComponent<DescriptorOwnership>();
            var entityMap = new NetworkEntityMap();
            map = entityMap;
            Entity Make(int netId)
            {
                var e = w.CreateEntity();
                w.AddComponent(e, new NetworkIdentity(netId));
                w.AddComponent(e, new NetworkAuthority(primaryOwnerId: 1, localNodeId: local));
                entityMap.Register(netId, e);
                return e;
            }
            device = Make(DeviceId);
            target = Make(TargetId);
            w.AddComponent(device, new LaserPointing());
            w.AddComponent(device, new DevicePose { Orientation = Quaternion.Identity });
            // the grants: the brain (1) keeps the pointing and the pose, the muscle (2) owns the spot (the device's Muscle group, R7-8)
            w.SetManagedComponent(device, new DescriptorOwnership { Map = new System.Collections.Generic.Dictionary<long, int>
            {
                [OwnershipExtensions.PackKey((long)EDescriptorType.dtLaserPointing, 0)] = 1,
                [OwnershipExtensions.PackKey((long)EDescriptorType.dtDevicePose, 0)] = 1,
                [OwnershipExtensions.PackKey((long)EDescriptorType.dtLaserSpot, 0)] = 2,
            } });
            return w;
        }

        [Fact]
        public void CE3538_ThePointingAndPoseReachTheMuscle_AndTheSpotComesBackToTheBrain_OnChangeOnly()
        {
            using var participant = new DdsParticipant(232u);
            using var brain = Node(1, out var brainMap, out var brainDevice, out var brainTarget);
            using var muscle = Node(2, out var muscleMap, out var muscleDevice, out var muscleTarget);
            var pointOut = new EntityLaserPointingEgressTranslator(participant);
            var pointIn = new EntityLaserPointingIngressTranslator(participant, muscleMap);
            var poseOut = new EntityDevicePoseEgressTranslator(participant);
            var poseIn = new EntityDevicePoseIngressTranslator(participant, muscleMap);
            var spotOut = new EntityLaserSpotEgressTranslator(participant);
            var spotIn = new EntityLaserSpotIngressTranslator(participant, brainMap);

            void Hop(EntityRepository to, Action scan, Action<IEntityCommandBuffer> poll)
            {
                scan();
                Thread.Sleep(300);
                using var cmd = new EntityCommandBuffer();
                poll(cmd);
                cmd.Playback(to);
            }

            Thread.Sleep(200);
            var pointing = new LaserPointing { On = 1, Band = 2, Power = 0.75f, Direction = new Vector3(0.9f, 0.1f, 0f), Seq = 5, Code = 1688 };
            brain.SetComponent(brainDevice, pointing);
            var pose = new DevicePose { Orientation = Quaternion.Normalize(new Quaternion(0f, 0f, 0.3826834f, 0.9238795f)), Offset = new Vector3(0.1f, 0f, 1.6f), FovDegrees = 7.1f };
            brain.SetComponent(brainDevice, pose);
            Hop(muscle, () => pointOut.ScanAndPublish(brain), cmd => pointIn.PollIngress(cmd, muscle));
            Hop(muscle, () => poseOut.ScanAndPublish(brain), cmd => poseIn.PollIngress(cmd, muscle));
            Assert.Equal(pointing, muscle.GetComponentRO<LaserPointing>(muscleDevice));   // every field: the request seq and the code included
            Assert.Equal(pose, muscle.GetComponentRO<DevicePose>(muscleDevice));
            Assert.Equal(1, pointOut.SentSampleCount);
            Assert.Equal(1, poseOut.SentSampleCount);

            Hop(muscle, () => pointOut.ScanAndPublish(brain), cmd => pointIn.PollIngress(cmd, muscle));
            Assert.Equal(1, pointOut.SentSampleCount);   // unchanged: not sent again
            pointOut.ScanAndPublish(muscle);             // the muscle does not own the pointing: nothing from it
            poseOut.ScanAndPublish(muscle);
            Assert.Equal(1, pointOut.SentSampleCount);
            Assert.Equal(1, poseOut.SentSampleCount);

            // the muscle answers request 5 ON THE DEVICE; the brain's copy gets it, the body as the brain's own handle
            var spot = new LaserSpot { Count = 1, PointingSeq = 5 };
            spot.Points[0] = new LaserSpotPoint { Point = new Vector3(300f, 40f, 2f), Range = 302.5f, Strength = 0.6f, Hit = muscleTarget, Part = 3 };
            muscle.AddComponent(muscleDevice, spot);
            Hop(brain, () => spotOut.ScanAndPublish(muscle), cmd => spotIn.PollIngress(cmd, brain));
            var back = brain.GetComponentRO<LaserSpot>(brainDevice);
            Assert.Equal((byte)1, back.Count);
            Assert.Equal(5u, back.PointingSeq);
            Assert.Equal(302.5f, back.Points[0].Range);
            Assert.Equal(new Vector3(300f, 40f, 2f), back.Points[0].Point);
            Assert.Equal(brainTarget, back.Points[0].Hit);   // travelled as its network id, resolved here
            Assert.Equal(3, back.Points[0].Part);
            Assert.Equal(1, spotOut.SentSampleCount);

            spotOut.ScanAndPublish(brain);   // the brain does not own the spot: nothing back from it
            Assert.Equal(1, spotOut.SentSampleCount);
        }

        /// <summary>A sample for a device this node has not built is dropped and counted; the shared pack carries the three pairs (every role runs it).</summary>
        [Fact]
        public void CE3538_ASampleForAnUnknownEntity_IsDropped_AndTheSharedPackCarriesTheThreePairs()
        {
            using var w = new EntityRepository();
            w.RegisterComponent<NetworkIdentity>();
            w.RegisterComponent<LaserPointing>();
            w.RegisterComponent<LaserSpot>();
            w.RegisterComponent<DevicePose>();
            var map = new NetworkEntityMap();
            var pointIn = new EntityLaserPointingIngressTranslator(null, map);
            var poseIn = new EntityDevicePoseIngressTranslator(null, map);
            var spotIn = new EntityLaserSpotIngressTranslator(null, map);
            using (var cmd = new EntityCommandBuffer())
            {
                pointIn.Apply(new EntityLaserPointing { EntityId = 999, On = 1 }, cmd, w);
                poseIn.Apply(new EntityDevicePose { EntityId = 999, OrientW = 1f }, cmd, w);
                spotIn.Apply(new EntityLaserSpot { EntityId = 999, Count = 1 }, cmd, w);
                cmd.Playback(w);
            }
            Assert.Equal(1, pointIn.DroppedSampleCount);
            Assert.Equal(1, poseIn.DroppedSampleCount);
            Assert.Equal(1, spotIn.DroppedSampleCount);

            using var participant = new DdsParticipant(232u);
            var pack = Hrot.Map.Common.Translators.SharedTranslatorPack.Create(participant, map, 1, w.Bus, new Fdp.Toolkit.Replication.Systems.GhostCreationSystem(map)).ToList();
            Assert.Single(Enumerable.OfType<EntityLaserPointingEgressTranslator>(pack));
            Assert.Single(Enumerable.OfType<EntityLaserPointingIngressTranslator>(pack));
            Assert.Single(Enumerable.OfType<EntityDevicePoseEgressTranslator>(pack));
            Assert.Single(Enumerable.OfType<EntityDevicePoseIngressTranslator>(pack));
            Assert.Single(Enumerable.OfType<EntityLaserSpotEgressTranslator>(pack));
            Assert.Single(Enumerable.OfType<EntityLaserSpotIngressTranslator>(pack));
        }
    }
}
