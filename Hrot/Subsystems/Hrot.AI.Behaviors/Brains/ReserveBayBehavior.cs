using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Terrain;
using Hrot.Map.Definitions.Behavior;
using FDP.Eqs;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐ <c>CE-13445</c> Q4 (📄 docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md §8.4 Q4; R-180) — <c>ReserveBay</c>, a curated tree of one node (<see cref="BayNodes.ReserveBay"/>): a car asks the
    /// muscle for a bay in an open lot and waits for the answer; a full lot sends it on to the next. The household trip (drone's <c>CarTrip</c>, CE-13446) asks it before it sets off; <c>pl-lot-full</c>
    /// uses it as the stub planner.
    /// </summary>
    public static class ReserveBayBehavior
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct ReserveBayBlackboard
        {
            public ReserveBayParams Reserve;
        }

        [BehaviorResolver(BehaviorNames.ReserveBay)]
        public static void Resolve(in ReserveBayParamsJsonDto authored, ref ReserveBayBlackboard block, EntityRepository world, Entity self)
            => block.Reserve = new ReserveBayParams { Lot = (short)authored.Lot };

        [Behavior(BehaviorNames.ReserveBay, Classes = new[] { "LandPlatform" }, Params = typeof(global::Hrot.Map.Definitions.Behavior.ReserveBayParamsJsonDto), Categories = BehaviorCategory.Civilian,
                  Description = "A car asks for a parking bay in an open lot and waits for it; a full lot sends it to the next one.")]
        [BTreeDefinition(BehaviorNames.ReserveBay, Curated = true, Group = "Library/Orders", ParamsType = typeof(ReserveBayBlackboard))]
        public static BTreeBuilder<ReserveBayBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<ReserveBayBlackboard, BTreeContext>()
                .Action(bb => bb.Reserve, BayNodes.ReserveBay);
    }

    /// <summary>
    /// ⭐ <c>CE-13445</c> Q4 — <c>ParkInLot</c>: reserve a bay FIRST (<see cref="BayNodes.ReserveBay"/>, a full lot sends it on), and only then drive to the lot (the order move). ⛔ Never set off for a lot
    /// that has no bay for it (the user: "so that we do not plan a trip to an already occupied parking lot"). The stub planner of <c>pl-open-lot</c>; drone's <c>CarTrip</c> uses the same two nodes.
    /// </summary>
    public static class ParkInLotBehavior
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct ParkInLotBlackboard
        {
            public ReserveBayParams Reserve;
            public CgfNodes.OrderMoveParams Move;
            public ParkInBayState Park;
            public VisitState Visit;
        }

        [BehaviorResolver(BehaviorNames.ParkInLot)]
        public static void Resolve(in ParkInLotParamsJsonDto authored, ref ParkInLotBlackboard block, EntityRepository world, Entity self)
        {
            block.Reserve = new ReserveBayParams { Lot = (short)authored.Lot };
            block.Visit = new VisitState { WalkTo = authored.WalkTo, Stay = authored.Stay, Leave = authored.Leave, Speed = authored.Speed };
            block.Move = new CgfNodes.OrderMoveParams { X = authored.To.X, Y = authored.To.Y, Z = authored.To.Z, Speed = authored.Speed, ArrivalRadius = 3f, RoadUse = Fdp.Toolkit.Navigation.RoadUse.Unspecified };
        }

        [Behavior(BehaviorNames.ParkInLot, Classes = new[] { "LandPlatform" }, Params = typeof(global::Hrot.Map.Definitions.Behavior.ParkInLotParamsJsonDto), Categories = BehaviorCategory.Civilian,
                  Description = "A car reserves a bay in an open lot first, and only then drives there.")]
        [BTreeDefinition(BehaviorNames.ParkInLot, Curated = true, Group = "Library/Orders", ParamsType = typeof(ParkInLotBlackboard))]
        public static BTreeBuilder<ParkInLotBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<ParkInLotBlackboard, BTreeContext>()
                .Sequence(seq => seq
                    .Action(bb => bb.Reserve, BayNodes.ReserveBay)
                    // ⭐ CE-13446 G4 — straight from the grant to the bay's own approach: 📐 a first leg to the authored lot point (radius 3) never ended (the cars crept 3.07 m from it),
                    //   and the bay's approach is the better target; `to` stays authored (where the lot is, for a reader) but no longer drives
                    .Action(bb => bb.Park, ParkInBayNodes.ParkInBay)
                    .Action(bb => bb.Visit, ParkInBayNodes.Visit));
    }

    /// <summary>⭐ <c>CE-13446</c> (pl-open-lot ③–⑤) — the visit after parking: the driver out and to the shop, the stay, the driver back, the bay freed, away.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct VisitState
    {
        public Vector3 WalkTo, Leave;
        public float Stay, Speed;
        public byte Step;   // 0 out · 1 waiting for him to be out · 2 the stay · 4 waiting for him aboard · 5 the bay freed · 8 backing out · 6 away · 7 gone
        public Entity Driver;
        public SimInstant Until;
        public byte Tries;
        public ReserveBayParams Release;
        public CgfNodes.OrderMoveParams Move;
    }

    /// <summary>⭐ <c>CE-13446</c> G4 — the park move's state: the ask for the bay's two points, then the two legs.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct ParkInBayState
    {
        public EqsSensorHandle Sensor;
        public uint LastAnswerTick;
        public byte Step;   // 0 ask · 1 into the bay (the turn-in curve) · 3 parked
        public CgfNodes.OrderMoveParams Move;
        public System.Numerics.Vector3 Centre;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13446</c> G4 (📄 docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md §8.1 G4, §8.3 pl-open-lot ②) — THE PARK MOVE: the car's own granted bay asked by EQS
    /// (<see cref="Fdp.Toolkit.Spatial.Eqs.MyBayPoints"/>, R-3151), then the order move to the bay's approach in the aisle, then a straight leg along the bay's axis to its centre
    /// (arrival 0.4 m). ⛔ No manoeuvre planner (G4: not needed for straight bays).
    /// </summary>
    public static class ParkInBayNodes
    {
        private sealed class ParkLog { }

        /// <summary>The EQS sensor's site of the ask.</summary>
        public const int BaySite = 0x13446001;
        private const float BayRadius = 0.4f, ParkSpeed = 1.5f;   // ⭐ B-7 — slow into the bay: a short lookahead keeps the turn-in's arc

        [SharedAiAction]
        public static NodeStatus ParkInBay(ref ParkInBayState s, Entity self, EntityRepository world)
        {
            if (s.Step == 3) return NodeStatus.Success;
            if (!world.HasComponent<SimTransform>(self)) return NodeStatus.Failure;
            if (s.Step == 0)
            {
                var at = world.GetComponentRO<SimTransform>(self).Position;
                if (!SquadManeuverRunner.AskTerrainAll(world, self, ref s.Sensor, ref s.LastAnswerTick, Fdp.Toolkit.Spatial.Eqs.MyBayPoints.BlueprintId, BaySite, 0f, self, at, out var answer)) return NodeStatus.Running;
                System.Numerics.Vector3 approach = default, centre = default;
                bool a = false, c = false;
                for (int i = 0; i < answer.Count; i++)
                {
                    var r = answer.Results[i];
                    if (r.EntityId == Fdp.Toolkit.Spatial.Eqs.BayPointsGenerator.ApproachTag) { approach = new(r.PositionX, r.PositionY, r.PositionZ); a = true; }
                    else if (r.EntityId == Fdp.Toolkit.Spatial.Eqs.BayPointsGenerator.CentreTag) { centre = new(r.PositionX, r.PositionY, r.PositionZ); c = true; }
                }
                if (!a || !c) return NodeStatus.Failure;   // no granted bay
                Fdp.Core.Logging.FdpLog<ParkLog>.Info(string.Create(System.Globalization.CultureInfo.InvariantCulture,
                    $"[Park] {self.Index}: into its bay — approach ({approach.X:0.0}, {approach.Y:0.0}), centre ({centre.X:0.0}, {centre.Y:0.0})"));   // cold: once per park
                // ⭐ CE-13446 B-7 — ONE move to the bay's centre: the path's last stretch is the turn-in curve (the solver, BayTurnIn), so the car enters along the bay's axis
                s.Move = new CgfNodes.OrderMoveParams { X = centre.X, Y = centre.Y, Z = centre.Z, Speed = ParkSpeed, ArrivalRadius = BayRadius, RoadUse = Fdp.Toolkit.Navigation.RoadUse.Unspecified };
                // the centre rides in the state until the approach is reached
                s.Centre = centre;
                s.Step = 1;
                Release(world, self);   // the drive to the lot's finished move is not this leg's answer
            }
            var status = CgfNodes.Action_WriteOrderMoveToChannel(ref s.Move, self, world);
            if (status == NodeStatus.Running) return NodeStatus.Running;
            if (status == NodeStatus.Failure) return NodeStatus.Failure;
            s.Step = 3;
            Release(world, self);
            LocomotionMoveTo.Stop(world, self);   // ⭐ held in the bay — 📐 released, the car coasted on 0.3–0.6 m past its centre
            return NodeStatus.Success;
        }

        /// <summary>⭐ <c>CE-13446</c> — a person told to walk to the shop once out (the same walk on, <see cref="AlightAndWalkBehavior"/>).</summary>
        private const float WalkSpeed = 1.3f;
        /// <summary>At the shop within this (m); a walk that has not got there in this long (s) counts as there.</summary>
        private const float AtShopM = 2.5f, GiveUpWalkSeconds = 120f;
        /// <summary>How far the car backs out of its bay before it drives away (m): a bay's depth and a half into the aisle.</summary>
        private const float BackOutM = 5.5f;
        /// <summary>From aboard to moving off (s); a leg held that long is tried again this many times.</summary>
        private const float SettleSeconds = 4f;
        private const byte MaxTries = 2;

        /// <summary>
        /// ⭐⭐ <c>CE-13446</c> (📄 docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md §8.3 pl-open-lot ③–⑤) — THE VISIT, built of the orders that exist: its driver is told
        /// <c>AlightAndWalk</c> to <see cref="VisitState.WalkTo"/> (out by his door, on foot), the car stands in its bay for <see cref="VisitState.Stay"/> s, the driver is told
        /// <c>Embark</c> (back to it, in), the bay is given back (<see cref="BayNodes.ReleaseBay"/>) and the car drives to <see cref="VisitState.Leave"/>. ⭐ R-4212: the orders to
        /// the driver go after the phase (<c>RuleAfterPhase</c>); the car writes only itself. No <c>walkTo</c> ⇒ the visit is over at once (the car stays parked).
        /// </summary>
        [SharedAiAction]
        public static NodeStatus Visit(ref VisitState s, Entity self, EntityRepository world)
        {
            if (s.WalkTo == Vector3.Zero) return NodeStatus.Success;
            byte was = s.Step;
            var r = VisitStep(ref s, self, world);
            if (s.Step != was) Fdp.Core.Logging.FdpLog<ParkLog>.Info($"[Park] {self.Index}: visit step {was} -> {s.Step} ({r})");   // cold: once per step
            return r;
        }

        private static NodeStatus VisitStep(ref VisitState s, Entity self, EntityRepository world)
        {
            double now = world.SimulationTime;
            switch (s.Step)
            {
                case 0:
                {
                    var driver = TrafficStopTalkBehavior.DriverOf(world, self);
                    if (driver.IsNull) return NodeStatus.Failure;   // nobody at the wheel to get out
                    s.Driver = driver;
                    string json = System.Text.Json.JsonSerializer.Serialize(new AlightAndWalkParams
                    {
                        Spot = new Fdp.Toolkit.Replication.PointLink(new WorldPoint(s.WalkTo.X, s.WalkTo.Y, s.WalkTo.Z)), Speed = WalkSpeed,
                    }, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);
                    Tell(world, self, driver, BehaviorNames.AlightAndWalk, json);
                    s.Step = 1;
                    return NodeStatus.Running;
                }
                case 1:   // he is out when the car has no driver any more — then he walks; the stay starts once he is at the shop (his time there, 📐: counted from his getting out, a 20 s stay turned him back before he arrived)
                    if (!TrafficStopTalkBehavior.DriverOf(world, self).IsNull) return NodeStatus.Running;
                    if (world.IsAlive(s.Driver) && world.HasComponent<SimTransform>(s.Driver)
                        && Vector2.Distance(new Vector2(world.GetComponentRO<SimTransform>(s.Driver).Position.X, world.GetComponentRO<SimTransform>(s.Driver).Position.Y), new Vector2(s.WalkTo.X, s.WalkTo.Y)) > AtShopM
                        && now < s.Until + GiveUpWalkSeconds) { if (s.Until == default) s.Until = (SimInstant)now; return NodeStatus.Running; }
                    s.Until = (SimInstant)(now + s.Stay);
                    s.Step = 2;
                    return NodeStatus.Running;
                case 2:
                    if (now < s.Until) return NodeStatus.Running;
                    if (!world.IsAlive(s.Driver)) { s.Step = 5; return NodeStatus.Running; }   // he is gone: the car is left (the bay freed, it stays)
                    int net = world.HasComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>(self) ? world.GetComponentRO<Fdp.Toolkit.Replication.Components.NetworkIdentity>(self).Value : 0;
                    Tell(world, self, s.Driver, BehaviorNames.Embark, "{\"vehicle\":" + net + ",\"speed\":" + WalkSpeed.ToString(System.Globalization.CultureInfo.InvariantCulture) + "}");
                    s.Step = 4;
                    return NodeStatus.Running;
                case 4:   // aboard — then a moment to shut the door and start (📐 driving at once, the car was held with him in its door and the move failed blocked in 1.5 s)
                    if (TrafficStopTalkBehavior.DriverOf(world, self) != s.Driver) return NodeStatus.Running;
                    if (s.Until < (SimInstant)now) { s.Until = (SimInstant)(now + SettleSeconds); return NodeStatus.Running; }
                    if (now < s.Until) return NodeStatus.Running;
                    s.Step = 5;
                    return NodeStatus.Running;
                case 5:
                    if (BayNodes.ReleaseBay(ref s.Release, self, world) == NodeStatus.Running) return NodeStatus.Running;
                    if (!world.IsAlive(s.Driver) || TrafficStopTalkBehavior.DriverOf(world, self) != s.Driver) { s.Step = 7; return NodeStatus.Success; }   // left behind: no driver, no drive
                {
                    // ⭐ out BACKWARDS first (G4: "the reverse is the same out") — 📐 nose in against the lot's edge, a forward leave failed blocked in 1 s
                    var tf = world.GetComponentRO<SimTransform>(self);
                    var fwd = Vector3.Transform(Vector3.UnitX, tf.Rotation);
                    var back = tf.Position - new Vector3(fwd.X, fwd.Y, 0f) * BackOutM;
                    Release(world, self);
                    LocomotionMoveTo.Issue(world, self, back, ParkSpeed, 0.8f, reverseAllowed: true);
                    s.Step = 8;
                    return NodeStatus.Running;
                }
                case 8:
                {
                    var st = LocomotionMoveTo.Status(world, self);
                    if (st == NodeStatus.Running) return NodeStatus.Running;
                    if (st == NodeStatus.Failure && s.Tries++ < MaxTries) { s.Step = 5; s.Release.Asked = 0; return NodeStatus.Running; }   // held a moment longer: again
                    { var at = world.GetComponentRO<SimTransform>(self).Position; Fdp.Core.Logging.FdpLog<ParkLog>.Info(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"[Park] {self.Index}: backed out {st} at ({at.X:0.0}, {at.Y:0.0}) — away to ({s.Leave.X:0.0}, {s.Leave.Y:0.0})")); }   // cold
                    s.Move = new CgfNodes.OrderMoveParams { X = s.Leave.X, Y = s.Leave.Y, Z = s.Leave.Z, Speed = s.Speed > 0f ? s.Speed : 3f, ArrivalRadius = 3f, RoadUse = Fdp.Toolkit.Navigation.RoadUse.Unspecified };
                    Release(world, self);
                    s.Step = 6;
                    return NodeStatus.Running;
                }
                case 6:
                {
                    var st = CgfNodes.Action_WriteOrderMoveToChannel(ref s.Move, self, world);
                    if (st == NodeStatus.Running) return NodeStatus.Running;
                    if (st == NodeStatus.Failure && s.Tries++ < MaxTries) { Release(world, self); return NodeStatus.Running; }   // held a moment longer: the same move again
                    if (st == NodeStatus.Failure && world.HasComponent<Fdp.Toolkit.Navigation.NavigationStatus>(self))
                    {
                        var ns = world.GetComponentRO<Fdp.Toolkit.Navigation.NavigationStatus>(self);
                        Fdp.Core.Logging.FdpLog<ParkLog>.Info($"[Park] {self.Index}: the leave failed — {ns.Result} {ns.LastFailureReason} {ns.Phase}");   // cold
                    }
                    s.Step = 7;
                    return st;
                }
                default:
                    return NodeStatus.Success;
            }
        }

        /// <summary>An order to another entity — after the phase (R-4212), at the superior's origin, as a checkpoint orders its occupants.</summary>
        private static void Tell(EntityRepository world, Entity self, Entity man, string behaviour, string json)
            => Objectives.RuleAfterPhase.Run(world, self, w => w.Bus.PublishManaged(new Fdp.Toolkit.Behavior.Events.AssignTacticalIntentEvent
            {
                Entity = man, IntentId = behaviour, JsonParams = json, Origin = Fdp.Toolkit.Behavior.Components.BehaviorOrigin.Superior,
            }));

        /// <summary>The <c>DoorNodes</c> rule (<c>EmbarkNodes.Release</c>): a finished move left on the channel would read as the next leg's answer.</summary>
        private static void Release(EntityRepository world, Entity self)
        {
            if (!world.HasComponent<Fdp.Toolkit.Behavior.Components.LocomotionChannel>(self)) return;
            ref var channel = ref world.GetComponentRW<Fdp.Toolkit.Behavior.Components.LocomotionChannel>(self);
            channel.ActiveAction = 0;
            unchecked { channel.ActionInstanceId++; if (channel.ActionInstanceId == 0) channel.ActionInstanceId = 1; }
        }
    }
}
