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
            w.RegisterComponent<RadioLink>();   // ⭐ CE-13077
            w.RegisterComponent<DroneHqLink>();  // ⭐ CE-13088
            w.RegisterComponent<DroneStock>();   // ⭐ CE-13088
            w.RegisterComponent<Fdp.Toolkit.Terrain.StationPadSurface>();   // ⭐ CE-3922
            w.RegisterComponent<Fdp.Toolkit.Squad.Components.StowedAboard>();   // ⭐ CE-13110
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
            w.AddComponent(drone, new DroneLink());
            w.AddComponent(drone, new RadioLink { Lost = 1 });
            w.AddComponent(drone, new DroneBattery { Remaining01 = 1f });
            w.AddComponent(drone, new FlightState { Airborne = 0, VerticalSpeed = 0f });
            // the descriptor owners, as the ownership grants make them: A owns the station's command, B the drone's link and battery, M the drone's flight state
            w.SetManagedComponent(station, new DescriptorOwnership { Map = new Dictionary<long, int> { [OwnershipExtensions.PackKey((long)EDescriptorType.dtRemoteControl, 0)] = A,
                [OwnershipExtensions.PackKey((long)EDescriptorType.dtDroneStock, 0)] = A,
                [OwnershipExtensions.PackKey((long)EDescriptorType.dtStationPad, 0)] = M } });   // ⭐ CE-3922 — the muscle resolves the pad   // ⭐ CE-13088 — here the station stands in for a drone HQ
            w.SetManagedComponent(drone, new DescriptorOwnership
            {
                Map = new Dictionary<long, int>
                {
                    [OwnershipExtensions.PackKey((long)EDescriptorType.dtDroneLink, 0)] = B,
                    [OwnershipExtensions.PackKey((long)EDescriptorType.dtDroneHqLink, 0)] = B,    // ⭐ CE-13088 — its HQ's brain names the HQ
                    [OwnershipExtensions.PackKey((long)EDescriptorType.dtDroneBattery, 0)] = M,   // ⭐ CE-13077 (R-4) — the muscle drains it
                    [OwnershipExtensions.PackKey((long)EDescriptorType.dtRadioLink, 0)] = M,      // ⭐ CE-13077 — the muscle models the radio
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
            var radioOut = new EntityRadioLinkEgressTranslator(participant);   // ⭐ CE-13077
            var radioIn = new EntityRadioLinkIngressTranslator(participant, aMap);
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

            // ② the drone's brain on B acknowledges and reports its telemetry; ⭐ CE-13077 the MUSCLE M reports its radio and its battery — all reach the station on A
            var link = new DroneLink { Phase = PilotPhase.Land, AckSeq = 7, Alerts = DroneAlerts.Gps | DroneAlerts.Wind, WindMps = 11 };   // ⭐ CE-2509 — the warnings travel
            b.SetComponent(bDrone, link);
            var radio = new RadioLink { Quality = 0.75f, Jammed = 0, Lost = 0, GpsSats = 0, Walls = 2, TerrainBlocked = 1 };
            m.SetComponent(mDrone, radio);
            m.SetComponent(mDrone, new DroneBattery { Remaining01 = 0.42f });
            Hop(() => { linkOut.ScanAndPublish(b); battOut.ScanAndPublish(m); radioOut.ScanAndPublish(m); },
                cmd => { linkIn.PollIngress(cmd, a); battIn.PollIngress(cmd, a); radioIn.PollIngress(cmd, a); }, a);
            Assert.Equal(link, a.GetComponentRO<DroneLink>(aDrone));
            Assert.Equal(radio, a.GetComponentRO<RadioLink>(aDrone));
            Assert.Equal(0.42f, a.GetComponentRO<DroneBattery>(aDrone).Remaining01);
            radioOut.ScanAndPublish(b);
            Assert.Equal(1, radioOut.SentSampleCount);   // the brain does not own the radio: it never sends it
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
            var air = new AirframeCondition { ThrustFactor = 0.5f, YawDriftDegS = 20f, GustMps = new System.Numerics.Vector2(10f, -2f),
                                              RadioFault = 1, GpsLost = 1, DrainFactor = 2f };   // ⭐ CE-13077 — the radio, GPS and battery faults travel to the muscle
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

        private static FlightSegment SampleSegment()
        {
            var seg = new FlightSegment { DroneNetId = DroneId, Index = 3, Count = 40, Origin = 125.5 };
            for (int i = 0; i < 40; i++)
                seg.Points[i] = new FlightPoint { T = 2.5f * i, X = 100f + i, Y = -300f + 2 * i, Alt = 30f + i * 0.5f, Battery = (byte)(100 - i), Link = (byte)(i % 3 == 0 ? FlightLogs.LinkLostByte : 90), Phase = (byte)(i % 7), Events = (byte)(i % 2 == 0 ? 1 << (i % 8) : 0) };
            return seg;
        }

        private static EntityRepository SegmentWorld() { var w = new EntityRepository(); w.RegisterComponent<FlightSegment>(); return w; }

        /// <summary>
        /// ⭐ CE-2515 (drone §9.6) — a SEALED flight segment (dtFlightSegment 263) crosses whole: every field of every point arrives EQUAL (the forwarding rail of the wire form — the four small fields are packed, so the high event bit is the
        /// case); the key is the sender's node + a sequence; a copy ignores a sample of its own node.
        /// </summary>
        [Fact]
        public void CE2515_ASealedFlightSegment_RoundTripsEveryPointFieldForField()
        {
            Assert.Equal(263L, (long)EDescriptorType.dtFlightSegment);
            var seg = SampleSegment();
            var wire = FlightSegmentEgressTranslator.ToSample(A, 5, in seg);
            Assert.Equal((A, 5, DroneId, (ushort)3, (byte)40, 125.5), (wire.OriginNode, wire.RecordSeq, wire.DroneNet, wire.Index, wire.Count, wire.Origin));
            using var w = SegmentWorld();
            var ing = new FlightSegmentIngressTranslator(null, B);
            using (var cmd = new EntityCommandBuffer()) { ing.Apply(in wire, cmd, w); ing.Apply(in wire, cmd, w); cmd.Playback(w); }   // twice in one poll: one copy
            FlightSegment got = default; int n = 0;
            foreach (var e in w.Query().With<FlightSegment>().Build()) { got = w.GetComponentRO<FlightSegment>(e); n++; }
            Assert.Equal(1, n);
            Assert.Equal((DroneId, (ushort)3, (byte)40, A, 5, 125.5), (got.DroneNetId, got.Index, got.Count, got.OriginNode, got.RecordSeq, got.Origin));
            for (int i = 0; i < 40; i++) Assert.Equal(seg.At(i), got.At(i));
            using (var cmd = new EntityCommandBuffer()) { ing.Apply(in wire, cmd, w); cmd.Playback(w); }   // a repeat in a later poll: still one
            n = 0; foreach (var _ in w.Query().With<FlightSegment>().Build()) n++;
            Assert.Equal(1, n);
            var own = FlightSegmentEgressTranslator.ToSample(B, 9, in seg);
            using (var cmd = new EntityCommandBuffer()) { ing.Apply(in own, cmd, w); cmd.Playback(w); }
            n = 0; foreach (var _ in w.Query().With<FlightSegment>().Build()) n++;
            Assert.Equal(1, n);                                                                      // this node's own id builds no copy
        }

        /// <summary>⭐ CE-2515 ③ — over a real DDS participant: A's sealed segment is published ONCE however often the scan runs, B builds ONE copy (the sender's node on it), and B never sends that copy on.</summary>
        [Fact]
        public void CE2515_TheSealedSegmentIsSentOnce_TheCopyIsBuiltOnTheOtherNode_AndNeverSentOn()
        {
            using var participant = new DdsParticipant(179u);
            using var a = SegmentWorld(); using var b = SegmentWorld();
            var seg = SampleSegment();
            var e = a.CreateEntity(); a.AddComponent(e, seg);
            var outA = new FlightSegmentEgressTranslator(participant, A);
            var inB = new FlightSegmentIngressTranslator(participant, B);
            var outB = new FlightSegmentEgressTranslator(participant, B);
            Thread.Sleep(200);
            Hop(() => outA.ScanAndPublish(a), cmd => inB.PollIngress(cmd, b), b);
            Assert.Equal(1, outA.SentSampleCount);
            Hop(() => outA.ScanAndPublish(a), cmd => inB.PollIngress(cmd, b), b);
            outA.ScanAndPublish(a);
            Assert.Equal(1, outA.SentSampleCount);                                                  // sealed ⇒ sent once, never again
            FlightSegment got = default; int n = 0;
            foreach (var x in b.Query().With<FlightSegment>().Build()) { got = b.GetComponentRO<FlightSegment>(x); n++; }
            Assert.Equal(1, n);
            Assert.Equal((A, 1, DroneId, (ushort)3), (got.OriginNode, got.RecordSeq, got.DroneNetId, got.Index));
            for (int i = 0; i < 40; i++) Assert.Equal(seg.At(i), got.At(i));
            outB.ScanAndPublish(b);
            Assert.Equal(0, outB.SentSampleCount);                                                  // a copy is never sent on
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
    
        /// <summary>
        /// ⭐ <c>CE-13110</c> (naval §10.10) — a stowed squad's ship (<c>dtStowedAboard</c> = 278, component 102) reaches the other nodes, and a node that does not own it
        /// never echoes it. 🔴 Red-proof: the ingress keeps no ship id ⇒ red.
        /// </summary>
        [Fact]
        public void CE13110_AStowedSquadsShip_ReachesTheOtherNodes()
        {
            Assert.Equal(278L, (long)EDescriptorType.dtStowedAboard);
            Assert.Equal(102, GlobalComponentIds.StowedAboard);
            using var participant = new DdsParticipant(178u);
            using var a = Node(A, out _, out var aSquad, out _);   // the station stands in for the squad: its primary owner is A
            using var b = Node(B, out var bMap, out var bSquad, out _);
            var shipOut = new EntityStowedAboardEgressTranslator(participant);
            var shipIn = new EntityStowedAboardIngressTranslator(participant, bMap);
            Thread.Sleep(200);
            a.AddComponent(aSquad, new Fdp.Toolkit.Squad.Components.StowedAboard { Ship = new Fdp.Toolkit.Replication.EntityLink(new Fdp.Toolkit.Replication.EntityRef(13110)) });
            Hop(() => shipOut.ScanAndPublish(a), cmd => shipIn.PollIngress(cmd, b), b);
            Assert.Equal(13110, b.GetComponentRO<Fdp.Toolkit.Squad.Components.StowedAboard>(bSquad).Ship.Ref.NetworkId);
            shipOut.ScanAndPublish(b);
            Assert.Equal(1, shipOut.SentSampleCount);
        }

        /// <summary>⭐ <c>CE-3922</c> (R-2037) — the roof under a station's pad (286), resolved by the muscle, reaches the brain; a node that does not own it never echoes it.</summary>
        [Fact]
        public void CE3922_TheStationsPadSurface_ReachesTheBrain()
        {
            Assert.Equal(286L, (long)EDescriptorType.dtStationPad);
            using var participant = new DdsParticipant(179u);
            using var b = Node(B, out var bMap, out var bStation, out _);
            using var m = Node(M, out _, out var mStation, out _);
            var padOut = new EntityStationPadEgressTranslator(participant);
            var padIn = new EntityStationPadIngressTranslator(participant, bMap);
            Thread.Sleep(200);
            var pad = new Fdp.Toolkit.Terrain.StationPadSurface { At = new System.Numerics.Vector3(1f, 2f, 3f), SurfaceZ = 7f, Raised = 1 };
            m.AddComponent(mStation, pad);
            Hop(() => padOut.ScanAndPublish(m), cmd => padIn.PollIngress(cmd, b), b);
            Assert.Equal(pad, b.GetComponentRO<Fdp.Toolkit.Terrain.StationPadSurface>(bStation));
            padOut.ScanAndPublish(b);
            Assert.Equal(1L, padOut.SentSampleCount);
        }

        /// <summary>
        /// ⭐ <c>CE-13088</c> (Drone_War §14.10) — which HQ a drone belongs to (273) reaches the MUSCLE (its radio model needs the station — CE-13077 broke without it on a split
        /// cluster), and an HQ's live stock (274) reaches every node; neither is echoed by a node that does not own it.
        /// </summary>
        [Fact]
        public void CE13088_TheDronesHq_ReachesTheMuscle_AndTheStockEveryNode()
        {
            Assert.Equal(273L, (long)EDescriptorType.dtDroneHqLink);
            Assert.Equal(274L, (long)EDescriptorType.dtDroneStock);
            using var participant = new DdsParticipant(178u);
            using var a = Node(A, out _, out var aStation, out _);
            using var b = Node(B, out var bMap, out var bStation, out var bDrone);
            using var m = Node(M, out var mMap, out _, out var mDrone);
            var hqOut = new EntityDroneHqLinkEgressTranslator(participant);
            var hqIn = new EntityDroneHqLinkIngressTranslator(participant, mMap);
            var stockOut = new EntityDroneStockEgressTranslator(participant);
            var stockIn = new EntityDroneStockIngressTranslator(participant, bMap);
            Thread.Sleep(200);
            b.AddComponent(bDrone, new DroneHqLink { Hq = new Fdp.Toolkit.Replication.EntityLink(new Fdp.Toolkit.Replication.EntityRef(StationId)) });
            var stock = default(DroneStock);
            stock.Set(0, 403, 5); stock.Set(1, 407, 2); stock.Launched = 3; stock.Recovered = 1;
            stock.Set(6, 9301, 4);   // ⭐ CE-13109 — a ship's boats in an appended slot cross the wire too
            a.AddComponent(aStation, stock);
            Hop(() => hqOut.ScanAndPublish(b), cmd => hqIn.PollIngress(cmd, m), m);
            Assert.Equal(StationId, m.GetComponentRO<DroneHqLink>(mDrone).Hq.Ref.NetworkId);
            Hop(() => stockOut.ScanAndPublish(a), cmd => stockIn.PollIngress(cmd, b), b);
            Assert.Equal(stock, b.GetComponentRO<DroneStock>(bStation));
            Assert.Equal(1, hqOut.SentSampleCount);
            hqOut.ScanAndPublish(m);
            stockOut.ScanAndPublish(b);
            Assert.Equal((1L, 1L), (hqOut.SentSampleCount, stockOut.SentSampleCount));   // not the owners: never echoed
        }
    }
}
