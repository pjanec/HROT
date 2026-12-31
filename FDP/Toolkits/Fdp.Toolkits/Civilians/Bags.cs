using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;

namespace Fdp.Toolkit.Civilians
{
    /// <summary>
    /// ⭐⭐ <c>CE-13381</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §12) — a BAG is what a person holds in his hand (<see cref="HeldItemKind.Bag"/>, replicated with the weapon posture) and this is the ONE
    /// way it changes hands: a robber's behaviour and a player's use key both call it.
    /// </summary>
    public static class Bags
    {
        /// <summary>How near he must be to take it (m): both arms held out. ⚠ Not less: two people on their feet keep about 2 m apart by themselves. 📐 s6-street-robbery at 1.6 m: he pressed after her down the street and never reached the bag.</summary>
        public const float ReachM = 2.2f;

        /// <summary>Can <paramref name="taker"/> take <paramref name="from"/>'s bag now: he has one, he is in reach, and he does not hold on to it (his hands are up, or he is down).</summary>
        public static bool CanTake(EntityRepository world, Entity taker, Entity from)
        {
            if (!world.IsAlive(taker) || !world.IsAlive(from) || taker == from || HeldItems.Of(world, from) != HeldItemKind.Bag) return false;
            if (!world.HasComponent<SimTransform>(taker) || !world.HasComponent<SimTransform>(from)) return false;
            var a = (Vector3)world.GetComponentRO<SimTransform>(taker).Position;
            var b = (Vector3)world.GetComponentRO<SimTransform>(from).Position;
            return Vector3.DistanceSquared(a, b) <= ReachM * ReachM && (Gestures.Of(world, from) == GestureKind.HandsUp || Injury.IsIncapacitated(world, from));
        }

        /// <summary>The bag goes from <paramref name="from"/>'s hand to <paramref name="taker"/>'s; false when it cannot (<see cref="CanTake"/>, asked again here). ⛔ Writes BOTH men: serial code only (a behaviour
        /// asks for it after its phase). ⚠ On the node that owns both brains.</summary>
        public static bool Take(EntityRepository world, Entity taker, Entity from)
            => CanTake(world, taker, from) && HeldItems.Set(world, taker, HeldItemKind.Bag) && HeldItems.Set(world, from, HeldItemKind.None);
    }
}
