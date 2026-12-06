using System;
using System.Collections.Generic;
using System.Threading;
using CycloneDDS.Runtime;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Motion;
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
    /// ⭐ CE-2502 (docs/designs/training/DESIGN_Drone_Operator_Training.md §13.5 / §13.10, DT-0b) — THE DRONE AND ITS STATION ACROSS THREE NODES: the station on brain A, the drone's brain on
    /// brain B, its motion on the muscle M. The station's <see cref="RemoteControl"/> reaches B; the drone's <see cref="DroneLink"/> and <see cref="DroneBattery"/> reach A; the muscle's
    /// <see cref="FlightState.Airborne"/> reaches B (only the flag — the copy's other fields are kept). ⭐ Descriptors 256 … 259: the FIRST ordinals past 255 on the wire, through the real DDS
    /// participant, the real translators and the authority key (<c>PackKey</c>). Before this, every one of these stayed on the node that wrote it.
    /// </summary>
    [Trait("Category", "Integration")]
    [Collection("SimHostDds")]
    public sealed class EntityDroneTranslatorTests
    {
        private const int StationId = 7200, DroneId = 7201;
        private const int A = 1, B = 2, M = 3;

        private static EntityRepository Node(int local, out NetworkEntityMap map, out Entity station, out Entity drone)
        {
            var w = new EntityRepository();
            w.RegisterComponent<NetworkIdentity>();
            w.RegisterComponent<NetworkAuthority>();
            w.RegisterComponent<RemoteControl>();
            w.RegisterComponent<DroneLink>();
            w.RegisterComponent<DroneBattery>();
            w.RegisterComponent<FlightState>();
            w.RegisterComponent<AirframeCondition>();   // ⭐ CE-2509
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
            station = Make(StationId, A);
            drone = Make(DroneId, B);
            w.AddComponent(station, new RemoteControl());
            w.AddComponent(drone, new DroneLink { Lost = 1 });
            w.AddComponent(drone, new DroneBattery { Remaining01 = 1f });
            w.AddComponent(drone, new FlightState { Airborne = 0, VerticalSpeed = 0f });
            // the descriptor owners, as the ownership grants make them: A owns the station's command, B the drone's link and battery, M the drone's flight state
            w.SetManagedComponent(station, new DescriptorOwnership { Map = new Dictionary<long, int> { [OwnershipExtensions.PackKey((long)EDescriptorType.dtRemoteControl, 0)] = A } });
            w.SetManagedComponent(drone, new DescriptorOwnership
            {
                Map = new Dictionary<long, int>
                {
                    [OwnershipExtensions.PackKey((long)EDescriptorType.dtDroneLink, 0)] = B,
                    [OwnershipExtensions.PackKey((long)EDescriptorType.dtDroneBattery, 0)] = B,
                    [OwnershipExtensions.PackKey((long)EDescriptorType.dtFlightState, 0)] = M,
                    [OwnershipExtensions.PackKey((long)EDescriptorType.dtAirframeCondition, 0)] = B,   // ⭐ CE-2509 — the drone's brain decides it
                },
            });
            return w;
        }

        private static void Hop(Action scan, Action<IEntityCommandBuffer> poll, EntityRepository to)
        {
            scan();
            Thread.Sleep(300);
            using var cmd = new EntityCommandBuffer();
            poll(cmd);
            cmd.Playback(to);
        }

        [Fact]
        public void CE2502_TheStationAndItsDrone_OnTwoBrainsAndAMuscle_ExchangeTheirState_Ordinals256To259()
        {
            Assert.True((long)EDescriptorType.dtRemoteControl >= 256 && (long)EDescriptorType.dtFlightState <= 263);   // behaviors' reservation
            using var participant = new DdsParticipant(178u);
            using var a = Node(A, out var aMap, out var aStation, out var aDrone);
            using var b = Node(B, out var bMap, out var bStation, out var bDrone);
            using var m = Node(M, out var mMap, out _, out var mDrone);
            var rcOut = new EntityRemoteControlEgressTranslator(participant);
            var rcIn = new EntityRemoteControlIngressTranslator(participant, bMap);
            var linkOut = new EntityDroneLinkEgressTranslator(participant);
            var linkIn = new EntityDroneLinkIngressTranslator(participant, aMap);
            var battOut = new EntityDroneBatteryEgressTranslator(participant);
            var battIn = new EntityDroneBatteryIngressTranslator(participant, aMap);
            var flightOut = new EntityFlightStateEgressTranslator(participant);
            var flightIn = new EntityFlightStateIngressTranslator(participant, bMap);
            var airOut = new EntityAirframeConditionEgressTranslator(participant);   // ⭐ CE-2509
            var airIn = new EntityAirframeConditionIngressTranslator(participant, mMap);
            Thread.Sleep(200);

            // ① the station on A presses LAND: the command reaches the drone's brain on B
            var rc = new RemoteControl { Mode = RemoteMode.Land, Forward = 0.25f, Lateral = -0.5f, Yaw = 1.5f, Vertical = -1f, CameraPitch = -20f, Seq = 7, Stabilise = RemoteStabilise.Atti };   // ⭐ CE-2508 — the flight mode switch travels
            a.SetComponent(aStation, rc);
            Hop(() => rcOut.ScanAndPublish(a), cmd => rcIn.PollIngress(cmd, b), b);
            Assert.Equal(rc, b.GetComponentRO<RemoteControl>(bStation));
            Assert.Equal(1, rcOut.SentSampleCount);
            Hop(() => rcOut.ScanAndPublish(a), cmd => rcIn.PollIngress(cmd, b), b);
            Assert.Equal(1, rcOut.SentSampleCount);   // unchanged: not sent again
            rcOut.ScanAndPublish(b);
            Assert.Equal(1, rcOut.SentSampleCount);   // B does not own the command: it never echoes it

            // ② the drone's brain on B acknowledges and reports: link and battery reach the station on A
            var link = new DroneLink { Quality = 0.75f, Jammed = 0, Lost = 0, Phase = PilotPhase.Land, AckSeq = 7,
                                       GpsSats = 0, Alerts = DroneAlerts.Gps | DroneAlerts.Wind, WindMps = 11 };   // ⭐ CE-2509 — the GPS status and the warnings travel
            b.SetComponent(bDrone, link);
            b.SetComponent(bDrone, new DroneBattery { Remaining01 = 0.42f });
            Hop(() => { linkOut.ScanAndPublish(b); battOut.ScanAndPublish(b); }, cmd => { linkIn.PollIngress(cmd, a); battIn.PollIngress(cmd, a); }, a);
            Assert.Equal(link, a.GetComponentRO<DroneLink>(aDrone));
            Assert.Equal(0.42f, a.GetComponentRO<DroneBattery>(aDrone).Remaining01);
            linkOut.ScanAndPublish(a);
            Assert.Equal(1, linkOut.SentSampleCount);   // A does not own the link

            // ③ the muscle lands it: ONLY the Airborne flag reaches B — B's copy keeps its own VerticalSpeed
            m.SetComponent(mDrone, new FlightState { Airborne = 1, VerticalSpeed = -3f });
            b.SetComponent(bDrone, new FlightState { Airborne = 0, VerticalSpeed = 9f });
            Hop(() => flightOut.ScanAndPublish(m), cmd => flightIn.PollIngress(cmd, b), b);
            Assert.Equal((byte)1, b.GetComponentRO<FlightState>(bDrone).Airborne);
            Assert.Equal(9f, b.GetComponentRO<FlightState>(bDrone).VerticalSpeed);
            m.SetComponent(mDrone, new FlightState { Airborne = 0, VerticalSpeed = -2.9f });
            Hop(() => flightOut.ScanAndPublish(m), cmd => flightIn.PollIngress(cmd, b), b);
            Assert.Equal((byte)0, b.GetComponentRO<FlightState>(bDrone).Airborne);   // the touchdown reached the drone's brain
            m.SetComponent(mDrone, new FlightState { Airborne = 0, VerticalSpeed = -0.1f });
            flightOut.ScanAndPublish(m);
            Assert.Equal(2, flightOut.SentSampleCount);   // only the flag travels: a changed vertical speed sends nothing
            flightOut.ScanAndPublish(b);
            Assert.Equal(2, flightOut.SentSampleCount);   // the brain does not own the flight state

            // ④ ⭐ CE-2509 (§13.10) — a motor fails and a gust blows: the drone's brain on B hands the muscle M its PHYSICAL condition (dtAirframeCondition 261); M's model
            //   reads only that (never the registry); the muscle does not own it and never echoes it
            Assert.Equal(261L, (long)EDescriptorType.dtAirframeCondition);
            var air = new AirframeCondition { ThrustFactor = 0.5f, YawDriftDegS = 20f, GustMps = new System.Numerics.Vector2(10f, -2f) };
            b.AddComponent(bDrone, air);
            Hop(() => airOut.ScanAndPublish(b), cmd => airIn.PollIngress(cmd, m), m);
            Assert.Equal(air, m.GetComponentRO<AirframeCondition>(mDrone));   // added on the muscle WITH its value
            b.SetComponent(bDrone, AirframeCondition.Healthy);
            Hop(() => airOut.ScanAndPublish(b), cmd => airIn.PollIngress(cmd, m), m);
            Assert.True(m.GetComponentRO<AirframeCondition>(mDrone).IsHealthy);   // repaired: healthy again
            airOut.ScanAndPublish(m);
            Assert.Equal(2, airOut.SentSampleCount);
        }

        /// <summary>
        /// ⭐ CE-2505 (DESIGN_Malfunctions.md §3c) — the malfunction registry (dtMalfunctions 260) crosses on the same on-change base: every field of every one of the eight rows,
        /// the row count and the next row id arrive EQUAL (the forwarding rail of the wire form — a dropped field is the silent-default shape).
        /// </summary>
        [Fact]
        public void CE2505_TheMalfunctionRegistry_RoundTripsEveryFieldOfEveryRow()
        {
            var m = new Fdp.Toolkit.Malfunctions.Malfunctions { NextRowId = 13, Count = 8 };
            for (int i = 0; i < Fdp.Toolkit.Malfunctions.Malfunctions.Capacity; i++)
                m.Rows[i] = new Fdp.Toolkit.Malfunctions.MalfunctionRow
                {
                    Kind = 1000 + i, RequestSeq = (uint)(20 + i), RowId = (ushort)(5 + i), State = (Fdp.Toolkit.Malfunctions.MalfunctionState)(1 + i % 3),
                    EndedBy = (Fdp.Toolkit.Malfunctions.MalfunctionExit)(i % 6), Source = (Fdp.Toolkit.Malfunctions.MalfunctionSource)(1 + i % 4),
                    Expected = (Fdp.Toolkit.Malfunctions.MalfunctionExit)(i % 2 == 0 ? 3 : 5), Mistakes = (byte)i, Severity = 0.1f * i, WithinSeconds = 2f * i,
                    StartedAt = 10.5 + i, EndsAt = 40.25 + i, EndedAt = 50.125 + i,
                };
            var back = EntityMalfunctionsIngressTranslator.Component(EntityMalfunctionsEgressTranslator.Sample(DroneId, in m));
            Assert.Equal(m.NextRowId, back.NextRowId);
            Assert.Equal(m.Count, back.Count);
            for (int i = 0; i < Fdp.Toolkit.Malfunctions.Malfunctions.Capacity; i++) Assert.Equal(m.Rows[i], back.Rows[i]);
            Assert.Equal(DroneId, EntityMalfunctionsEgressTranslator.Sample(DroneId, in m).EntityId);
        }

        /// <summary>⭐ CE-2510 (drone §13.4) — the reactions (dtMalfunctionReactions 262) cross whole: every field of every one of the eight rows arrives EQUAL (a dropped field is the
        /// silent-default shape).</summary>
        [Fact]
        public void CE2510_TheReactions_RoundTripEveryFieldOfEveryRow()
        {
            Assert.Equal(262L, (long)EDescriptorType.dtMalfunctionReactions);
            var m = new Fdp.Toolkit.Malfunctions.MalfunctionReactions();
            for (int i = 0; i < Fdp.Toolkit.Malfunctions.MalfunctionReactions.Capacity; i++)
                m.Rows[i] = new Fdp.Toolkit.Malfunctions.MalfunctionReaction
                {
                    RowId = (ushort)(3 + i), Met = (byte)(i % 3), Reserved = (byte)i, Seconds = 1.5f * i, ReactedAt = 20.25 + i, Since = 10.5 + i, AnchorSeq = (uint)(7 + i),
                    AnchorX = -300f + i, AnchorY = 400f - i, Within = 5f + i,
                };
            var back = EntityMalfunctionReactionsIngressTranslator.Component(EntityMalfunctionReactionsEgressTranslator.Sample(DroneId, in m));
            for (int i = 0; i < Fdp.Toolkit.Malfunctions.MalfunctionReactions.Capacity; i++) Assert.Equal(m.Rows[i], back.Rows[i]);
        }

        /// <summary>A sample for an entity this node has not built is dropped and counted, never invented; the owner never takes its own sample back.</summary>
        [Fact]
        public void CE2502_AnUnknownEntityIsDropped_AndTheOwnerIgnoresItsOwnSample()
        {
            using var w = Node(B, out var map, out _, out var drone);
            var rcIn = new EntityRemoteControlIngressTranslator(null, map);
            var flightIn = new EntityFlightStateIngressTranslator(null, map);
            using (var cmd = new EntityCommandBuffer())
            {
                rcIn.Apply(new EntityRemoteControl { EntityId = 999, Seq = 1 }, cmd, w);
                cmd.Playback(w);
            }
            Assert.Equal(1, rcIn.DroppedSampleCount);
            // B is not the flight state's owner here (M is) ⇒ it applies; were B the recorded owner it would not
            w.SetManagedComponent(drone, new DescriptorOwnership { Map = new Dictionary<long, int> { [OwnershipExtensions.PackKey((long)EDescriptorType.dtFlightState, 0)] = B } });
            w.SetComponent(drone, new FlightState { Airborne = 1 });
            using (var cmd = new EntityCommandBuffer())
            {
                flightIn.Apply(new EntityFlightState { EntityId = DroneId, Airborne = 0 }, cmd, w);
                cmd.Playback(w);
            }
            Assert.Equal((byte)1, w.GetComponentRO<FlightState>(drone).Airborne);   // the owner keeps its own state
        }
    }
}
