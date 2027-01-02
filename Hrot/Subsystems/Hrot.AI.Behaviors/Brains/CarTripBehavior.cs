using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Traffic;
using Fdp.Toolkit.Terrain;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>⭐ <c>CE-13446</c> B-5 — <c>CarTrip</c>'s authored params: none (the car's work is its own <see cref="TripLeg"/>).</summary>
    [ParamsDto]
    [StructLayout(LayoutKind.Sequential)]
    public struct CarTripParams { public byte Unused; }

    /// <summary>⭐ <c>CE-13446</c> — the state of one household car's brain.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct CarTripState
    {
        /// <summary>The leg this state was started for (a new <see cref="TripLeg.Leg"/> starts over).</summary>
        public TripLegKind Doing;
        public byte Step;
        public GarageState Garage;
        public CgfNodes.OrderMoveParams Move;
        public VanishState Vanish;
        public ReserveBayParams Reserve;
        public ParkInBayState Park;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13446</c> B-5 / B-6 (📄 docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md §8.5) — <c>CarTrip</c>, the HOUSEHOLD CAR type's default task: it does what its own <see cref="TripLeg"/>
    /// says, built of the nodes that exist — ⛔ no step of its own. <see cref="TripLegKind.Switch"/>: out of its garage if it stands in one (<see cref="GarageNodes.Out"/>: the door opens, it drives
    /// out, the door shuts behind), then in traffic to the end (the move; on the road the traffic node makes it a plain SUMO car — §8.4). <see cref="TripLegKind.GarageIn"/>: into the garage, the
    /// door shut, put away (<see cref="GarageNodes.In"/>). <see cref="TripLegKind.ParkHidden"/>: to the spot, then gone there if nobody sees it (<see cref="HiddenPlaceNodes.VanishWhereHidden"/>).
    /// <see cref="TripLegKind.Awaiting"/> (a car back from SUMO): it waits for its planner to give it its last leg (B-6).
    /// </summary>
    public static class CarTripBehavior
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct Blackboard { public CarTripState Trip; }

        [BehaviorResolver(BehaviorNames.CarTrip)]
        public static void Resolve(in CarTripParams authored, ref Blackboard block, EntityRepository world, Entity self) => block.Trip = default;

        [Behavior(BehaviorNames.CarTrip, Classes = new[] { "LandPlatform" }, Params = typeof(CarTripParams), Categories = BehaviorCategory.Civilian,
                  Description = "A household car: out of its garage and away in the traffic, into a garage, or parked where nobody sees it — as its trip says.")]
        [BTreeDefinition(BehaviorNames.CarTrip, Curated = true, Group = "Library/Orders", ParamsType = typeof(Blackboard))]
        public static BTreeBuilder<Blackboard, BTreeContext> BuildTree() => new BTreeBuilder<Blackboard, BTreeContext>().Action(bb => bb.Trip, Drive);

        /// <summary>The speed off the road (m/s): a garage, a ramp, a deck.</summary>
        public const float OffRoadSpeed = 4f;

        [SharedAiAction]
        public static NodeStatus Drive(ref CarTripState s, Entity self, EntityRepository world)
        {
            if (!world.IsComponentTypeRegistered<TripLeg>() || !world.HasComponent<TripLeg>(self) || !world.HasComponent<SimTransform>(self)) return NodeStatus.Running;   // nothing to do yet
            var leg = world.GetComponentRO<TripLeg>(self);
            if (leg.Leg != s.Doing) { s = default; s.Doing = leg.Leg; }
            var end = (Vector3)leg.End;
            switch (leg.Leg)
            {
                case TripLegKind.Switch:
                    if (s.Step == 0)
                    {
                        if (s.Garage.Step == 0) s.Garage.Garage = world.GetComponentRO<SimTransform>(self).Position;   // the garage it stands in, if any
                        var outOf = GarageNodes.Out(ref s.Garage, self, world);
                        if (outOf == NodeStatus.Running) return NodeStatus.Running;
                        s.Step = 1;   // out (or it stood in no garage)
                        s.Move = new CgfNodes.OrderMoveParams { X = end.X, Y = end.Y, Z = end.Z, ArrivalRadius = 3f, RoadUse = RoadUse.InTraffic };
                    }
                    return CgfNodes.Action_WriteOrderMoveToChannel(ref s.Move, self, world) == NodeStatus.Failure ? NodeStatus.Failure : NodeStatus.Running;   // ended by the switch, never by itself

                case TripLegKind.GarageIn:
                    if (s.Garage.Step == 0) { s.Garage.Garage = end; s.Garage.Speed = OffRoadSpeed; }
                    return GarageNodes.In(ref s.Garage, self, world);

                case TripLegKind.ParkHidden:
                    if (s.Step == 0)
                    {
                        s.Move = new CgfNodes.OrderMoveParams { X = end.X, Y = end.Y, Z = end.Z, Speed = OffRoadSpeed, ArrivalRadius = 2f, RoadUse = RoadUse.Unspecified };
                        s.Step = 1;
                    }
                    if (s.Step == 1)
                    {
                        var move = CgfNodes.Action_WriteOrderMoveToChannel(ref s.Move, self, world);
                        if (move != NodeStatus.Success) return move;
                        s.Step = 2;
                    }
                    return HiddenPlaceNodes.VanishWhereHidden(ref s.Vanish, self, world);

                case TripLegKind.ParkInLot:   // ⭐ CE-13446 (pl-rush-hour ⑤) — the bay its planner holds for its row (asked under the planner's key, B-3), then in nose first; the trip is over
                {
                    if (s.Step == 0) { s.Reserve = new ReserveBayParams { Lot = leg.Lot, For = leg.Row, OnBehalfOf = leg.Taker }; s.Step = 1; }
                    if (s.Step == 1)
                    {
                        var got = BayNodes.ReserveBay(ref s.Reserve, self, world);
                        if (got != NodeStatus.Success) return got;
                        s.Step = 2;
                    }
                    var parked = ParkInBayNodes.ParkInBay(ref s.Park, self, world);
                    if (parked != NodeStatus.Success) return parked;
                    var done = leg; done.Leg = TripLegKind.Done;
                    world.SetComponent(self, done);   // its own leg: the planner reads it and closes the row
                    return NodeStatus.Running;
                }

                case TripLegKind.Done:   // parked: it STAYS — 📐 pl-rush-hour: finishing (Success) let the transient car be cleared away from its bay
                    return NodeStatus.Running;

                default:
                    return NodeStatus.Running;   // Awaiting: its planner gives it its last leg
            }
        }
    }
}
