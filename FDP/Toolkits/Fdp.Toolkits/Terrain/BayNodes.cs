using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using Fbt;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>⭐ <c>CE-13445</c> Q4 — the params of <see cref="BayNodes.ReserveBay"/>: which open lot (its index in <see cref="OpenLots.Of"/>).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct ReserveBayParams
    {
        public short Lot;
        /// <summary>⭐ CE-13446 B-3 — the row the bay is FOR and the network id it is held under (0 = the asker's own): a car inherits its planner's bay by asking with the planner's key.</summary>
        [JsonIgnore] public short For;
        [JsonIgnore] public int OnBehalfOf;
        /// <summary>Runtime: the request this node is waiting on (0 = none) — never authored.</summary>
        [JsonIgnore] public uint Asked;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13445</c> Q4 (📄 docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md §8.4 Q4; R-180) — an open-lot bay, asked from the brain: the node writes its OWN <see cref="BayRequest"/> (added with
    /// its final value when absent — never added then written) and waits for the muscle's <see cref="BayGrant"/> of that request. Granted ⇒ Success; refused with a next lot ⇒ asks there; refused with
    /// none ⇒ Failure. ⛔ The node never touches the table — only <see cref="BayGrantSystem"/> does.
    /// </summary>
    public static class BayNodes
    {
        [SharedAiAction]
        public static NodeStatus ReserveBay(ref ReserveBayParams p, Entity self, EntityRepository world)
        {
            if (!world.IsComponentTypeRegistered<BayRequest>() || !world.IsComponentTypeRegistered<BayGrant>()) return NodeStatus.Failure;
            if (p.Asked == 0) return Ask(ref p, p.Lot, self, world);
            if (!world.HasComponent<BayGrant>(self)) return NodeStatus.Running;
            var grant = world.GetComponentRO<BayGrant>(self);
            if (grant.Seq != p.Asked) return NodeStatus.Running;
            if (grant.Result == BayResult.Granted) { p.Asked = 0; return NodeStatus.Success; }
            if (grant.Result == BayResult.Refused && grant.NextLot >= 0 && grant.NextLot != p.Lot) { p.Lot = grant.NextLot; return Ask(ref p, grant.NextLot, self, world); }
            p.Asked = 0;
            return NodeStatus.Failure;
        }

        /// <summary>
        /// ⭐ <c>CE-13446</c> (pl-open-lot ⑤) — the car gives its bay back as it leaves: its OWN <see cref="BayRequest"/> (a new <see cref="BayRequest.Seq"/>, <see cref="BayOp.Release"/>, the granted
        /// lot and bay), then waits for <see cref="BayResult.Released"/>. No bay held ⇒ Success at once. <paramref name="p"/>.<see cref="ReserveBayParams.Asked"/> is the request it waits on.
        /// </summary>
        [SharedAiAction]
        public static NodeStatus ReleaseBay(ref ReserveBayParams p, Entity self, EntityRepository world)
        {
            if (!world.IsComponentTypeRegistered<BayRequest>() || !world.IsComponentTypeRegistered<BayGrant>() || !world.HasComponent<BayGrant>(self)) return NodeStatus.Success;
            var grant = world.GetComponentRO<BayGrant>(self);
            if (p.Asked == 0)
            {
                if (grant.Result != BayResult.Granted) return NodeStatus.Success;   // nothing held
                uint seq = (world.HasComponent<BayRequest>(self) ? world.GetComponentRO<BayRequest>(self).Seq : 0u) + 1u;
                if (seq == 0) seq = 1;
                world.SetComponent(self, new BayRequest { Seq = seq, Lot = grant.Lot, Bay = grant.Bay, Op = BayOp.Release });
                p.Asked = seq;
                return NodeStatus.Running;
            }
            if (grant.Seq != p.Asked) return NodeStatus.Running;
            p.Asked = 0;
            return NodeStatus.Success;   // Released (or refused: not ours any more) — either way the car goes
        }

        private static NodeStatus Ask(ref ReserveBayParams p, short lot, Entity self, EntityRepository world)
        {
            uint seq = (world.HasComponent<BayRequest>(self) ? world.GetComponentRO<BayRequest>(self).Seq : 0u) + 1u;
            if (seq == 0) seq = 1;
            world.SetComponent(self, new BayRequest { Seq = seq, Lot = lot, Op = BayOp.Reserve, For = p.For, OnBehalfOf = p.OnBehalfOf });
            p.Asked = seq;
            return NodeStatus.Running;
        }
    }
}
