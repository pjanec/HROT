using System.Numerics;
using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;

namespace Fdp.Toolkit.Civilians
{
    /// <summary>⭐ <c>CE-13395</c> (📄 docs/DESIGN_Civilians_And_Crowd_Control.md §7.14c) — whose bag a man holds, on the node that runs his brain. Absent, the bag in his hand is his own.</summary>
    [ComponentId(GlobalComponentIds.HeldBag)]
    [DataPolicy(DataPolicy.NoScenario)]
    [StructLayout(LayoutKind.Sequential)]
    public struct HeldBag
    {
        /// <summary>Whose bag he holds; <see cref="Entity.Null"/> = his own, or he holds none.</summary>
        public Entity Owner;
        /// <summary>1 = his own bag was taken from him and he has not got it back.</summary>
        public byte Lost;
    }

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
        {
            if (!CanTake(world, taker, from) || !HeldItems.Set(world, taker, HeldItemKind.Bag)) return false;
            var owner = OwnerOf(world, from);
            HeldItems.Set(world, from, HeldItemKind.None);
            Note(world, taker, owner == taker ? Entity.Null : owner, owner == taker ? (byte)0 : null);
            Note(world, from, Entity.Null, owner == from ? (byte)1 : null);
            return true;
        }

        // ── ⭐⭐ CE-13395 (📄 docs/DESIGN_Civilians_And_Crowd_Control.md §7.14c) — a bag is dropped, lies on the ground, and is picked up ──

        /// <summary>The munition type a bag is while it LIES (<c>Hrot … TkbEntityTypes.Munition_Handbag</c>): the lying-item path is keyed by munition.</summary>
        public const long LyingType = 6085;

        /// <summary>Has <paramref name="man"/> a hand for a bag: he is a person with a posture and holds no bag.</summary>
        public static bool CanHold(EntityRepository world, Entity man)
            => world.IsAlive(man) && world.IsComponentTypeRegistered<WeaponPosture>() && world.HasComponent<WeaponPosture>(man) && HeldItems.Of(world, man) != HeldItemKind.Bag;

        /// <summary>Whose bag <paramref name="man"/> holds (himself when nobody else's).</summary>
        public static Entity OwnerOf(EntityRepository world, Entity man)
            => world.IsComponentTypeRegistered<HeldBag>() && world.HasComponent<HeldBag>(man) && world.GetComponentRO<HeldBag>(man).Owner is { IsNull: false } owner ? owner : man;

        /// <summary>Was <paramref name="man"/>'s own bag taken, and he has not got it back?</summary>
        public static bool LostHis(EntityRepository world, Entity man)
            => world.IsComponentTypeRegistered<HeldBag>() && world.HasComponent<HeldBag>(man) && world.GetComponentRO<HeldBag>(man).Lost != 0;

        /// <summary><paramref name="man"/> lets go of the bag he holds: it lies at his feet, with its owner's name on it. He writes only himself (the node that flies rounds lays it). False when he
        /// holds none or nothing here knows what a lying bag is.</summary>
        public static bool Drop(EntityRepository world, Entity man)
        {
            if (HeldItems.Of(world, man) != HeldItemKind.Bag || !world.HasComponent<SimTransform>(man) || !world.Bus.IsRegistered<Combat.Events.WeaponFireIntent>()
                || !RoundPickUp.IsLaid(world, LyingType)) return false;
            var owner = OwnerOf(world, man);
            world.Bus.Publish(new Combat.Events.WeaponFireIntent
            {
                Shooter = man, Target = Entity.Null, AtPoint = true, TargetPoint = world.GetComponentRO<SimTransform>(man).Position, AmmoGuid = LyingType,
                RaisedAt = (SimInstant)HitModel.Now(world), OriginalShooter = owner,
            });
            HeldItems.Set(world, man, CarryStations.WeaponInHands(world, man).IsNull ? HeldItemKind.None : HeldItemKind.Weapon);
            Note(world, man, Entity.Null, owner == man ? (byte)1 : null);
            return true;
        }

        /// <summary>A lying bag was granted to <paramref name="man"/> (<see cref="RoundPickUp.Receive"/>): he holds it, and whose it is.</summary>
        public static bool Receive(EntityRepository world, Entity man, Entity owner)
        {
            if (!CanHold(world, man) || !HeldItems.Set(world, man, HeldItemKind.Bag)) return false;
            bool his = owner == man || owner.IsNull;
            Note(world, man, his ? Entity.Null : owner, his ? (byte)0 : null);
            return true;
        }

        /// <summary>The nearest lying bag within <paramref name="radius"/> m of <paramref name="at"/>, or <see cref="Entity.Null"/>.</summary>
        public static Entity Nearest(EntityRepository world, Vector3 at, float radius)
        {
            var found = Entity.Null;
            float best = radius * radius;
            if (world.IsComponentTypeRegistered<Replication.Components.LightweightRound>())
                foreach (var e in world.Query().With<Replication.Components.LightweightRound>().With<SimTransform>().Build()) Consider(world, at, e, ref best, ref found);
            if (world.IsComponentTypeRegistered<BallisticProjectile>())
                foreach (var e in world.Query().With<BallisticProjectile>().With<SimTransform>().Build()) Consider(world, at, e, ref best, ref found);
            return found;
        }

        private static void Consider(EntityRepository world, Vector3 at, Entity e, ref float best, ref Entity found)
        {
            float d2 = Vector3.DistanceSquared(world.GetComponentRO<SimTransform>(e).Position, at);
            if (d2 > best || !RoundPickUp.IsLaid(world, RoundPickUp.AmmoOf(world, e)) || !RoundPickUp.IsLying(world, e)) return;
            best = d2;
            found = e;
        }

        /// <summary>Remembers whose bag <paramref name="man"/> holds; <paramref name="lost"/> null leaves that as it is. Added with its final value (the parallel phase defers an add).</summary>
        private static void Note(EntityRepository world, Entity man, Entity owner, byte? lost)
        {
            if (!world.IsComponentTypeRegistered<HeldBag>()) return;
            if (world.HasComponent<HeldBag>(man))
            {
                ref var held = ref world.GetComponentRW<HeldBag>(man);
                held.Owner = owner;
                if (lost is { } l) held.Lost = l;
            }
            else if (!owner.IsNull || lost is > 0) world.AddComponent(man, new HeldBag { Owner = owner, Lost = lost ?? 0 });
        }
    }
}
