using Fdp.Core;
using Fdp.Toolkit.Civilians;
using Fdp.Toolkit.Combat;

namespace Fdp.Toolkit.Behavior
{
    /// <summary>
    /// ⭐⭐ <c>CE-13395</c> (📄 docs/DESIGN_Civilians_And_Crowd_Control.md §7.14c; R-4471) — a man lets go of what he HOLDS: the bag (<see cref="Bags.Drop"/>) and the weapon in his HANDS station, which is put
    /// down as any carried weapon is. Both then lie there for anyone. ⛔ Not the weapon on his back or hidden on him, nor a soldier's built-in one (that is laid down, <see cref="WeaponLaying"/>).
    /// </summary>
    public static class HeldThings
    {
        /// <summary>Drops both; true when there was something to drop. Call it on the node that runs his brain: it writes only himself and asks for the rest, so a behaviour may call it in the parallel phase.</summary>
        public static bool DropAll(EntityRepository world, Entity man) => Bags.Drop(world, man) | DropWeapon(world, man);

        /// <summary>He gives up: the weapon in his hands and a bag that is NOT his. His own he keeps: a passer-by the police stop does not throw hers away.</summary>
        public static bool GiveUp(EntityRepository world, Entity man)
            => (HeldItems.Of(world, man) == Combat.Components.HeldItemKind.Bag && Bags.OwnerOf(world, man) != man && Bags.Drop(world, man)) | DropWeapon(world, man);

        /// <summary>Only the weapon in his hands.</summary>
        public static bool DropWeapon(EntityRepository world, Entity man)
        {
            var weapon = CarryStations.WeaponInHands(world, man);
            if (weapon.IsNull || !world.Bus.IsRegistered<Events.DisembarkEntityCommand>()) return false;
            world.Bus.Publish(new Events.DisembarkEntityCommand { Passenger = weapon, Vehicle = man });
            return true;
        }
    }
}
