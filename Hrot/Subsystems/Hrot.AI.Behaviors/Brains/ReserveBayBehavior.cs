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
        }

        [BehaviorResolver(BehaviorNames.ParkInLot)]
        public static void Resolve(in ParkInLotParamsJsonDto authored, ref ParkInLotBlackboard block, EntityRepository world, Entity self)
        {
            block.Reserve = new ReserveBayParams { Lot = (short)authored.Lot };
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
                    .Action(bb => bb.Park, ParkInBayNodes.ParkInBay));
    }

    /// <summary>⭐ <c>CE-13446</c> G4 — the park move's state: the ask for the bay's two points, then the two legs.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct ParkInBayState
    {
        public EqsSensorHandle Sensor;
        public uint LastAnswerTick;
        public byte Step;   // 0 ask · 1 to the approach · 2 straight in · 3 parked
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
        private const float ApproachRadius = 1.5f, BayRadius = 0.4f, ParkSpeed = 2f;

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
                s.Move = new CgfNodes.OrderMoveParams { X = approach.X, Y = approach.Y, Z = approach.Z, Speed = ParkSpeed, ArrivalRadius = ApproachRadius, RoadUse = Fdp.Toolkit.Navigation.RoadUse.Unspecified };
                // the centre rides in the state until the approach is reached
                s.Centre = centre;
                s.Step = 1;
                Release(world, self);   // the drive to the lot's finished move is not this leg's answer
            }
            var status = CgfNodes.Action_WriteOrderMoveToChannel(ref s.Move, self, world);
            if (status == NodeStatus.Running) return NodeStatus.Running;
            if (status == NodeStatus.Failure) return NodeStatus.Failure;
            if (s.Step == 1)
            {
                s.Move = new CgfNodes.OrderMoveParams { X = s.Centre.X, Y = s.Centre.Y, Z = s.Centre.Z, Speed = ParkSpeed, ArrivalRadius = BayRadius, RoadUse = Fdp.Toolkit.Navigation.RoadUse.Unspecified };
                s.Step = 2;
                Release(world, self);
                return NodeStatus.Running;
            }
            s.Step = 3;
            Release(world, self);
            return NodeStatus.Success;
        }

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
