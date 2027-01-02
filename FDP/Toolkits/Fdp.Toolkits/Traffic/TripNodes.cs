using System.Numerics;
using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using Fbt;
using Fbt.Kernel;
using Fdp.Core;

namespace Fdp.Toolkit.Traffic
{
    /// <summary>⭐ <c>CE-13445</c> Q1 — the params of <see cref="TripNodes.AskTheSwitch"/>: where the trip ends, and who takes the car back.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct AskTheSwitchParams
    {
        public Vector3 End;
        /// <summary>The network id of the brain entity that takes the car back at its end (0 = none).</summary>
        public int Taker;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13445</c> Q1 (📄 docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md §8.4 Q1–Q3; C-2) — the brain's half of the switch: it puts a <see cref="TripLeg"/> on its OWN car (written with its
    /// final value, never added then written) — the ask "on the road, become a plain SUMO car to here". The move in traffic that follows (the order-move node, <c>RoadUse.InTraffic</c>) is what the
    /// traffic node hands over; the switch is then the traffic node's (<c>TrafficSwitchSystem</c>). Succeeds at once.
    /// </summary>
    public static class TripNodes
    {
        [SharedAiAction]
        public static NodeStatus AskTheSwitch(ref AskTheSwitchParams p, Entity self, EntityRepository world)
        {
            if (!world.IsComponentTypeRegistered<TripLeg>()) return NodeStatus.Failure;
            world.SetComponent(self, new TripLeg { State = TripLegState.Asked, Leg = TripLegKind.Switch, End = p.End, Taker = p.Taker });
            return NodeStatus.Success;
        }
    }
}
