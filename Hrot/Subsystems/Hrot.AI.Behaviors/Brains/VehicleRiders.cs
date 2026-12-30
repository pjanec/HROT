using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Combat;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐ <c>CE-13355</c> — a vehicle's live riders, seat by seat. ⛔⛔ A <see cref="PassengerBuffer"/> slot IS a seat and never compacts
    /// (<c>Embarkation</c>: <i>"the seat empties in place"</i>), so <see cref="PassengerBuffer.Count"/> is how many sit, NOT the last seat: 📐 a loop
    /// to <c>Count</c> never reached the police car's DRIVER (seat 4, two aboard) — CE-3928's cordon counted one man of two. ⭐ Every seat, no
    /// allocation (<c>R-2084</c>).
    /// </summary>
    public static class VehicleRiders
    {
        /// <summary>The next live rider of <paramref name="vehicle"/> from seat <paramref name="seat"/> on (advanced past him); false when none is left.</summary>
        public static bool Next(EntityRepository world, Entity vehicle, ref int seat, out Entity man)
        {
            man = Entity.Null;
            if (!world.IsComponentTypeRegistered<PassengerBuffer>() || !world.HasComponent<PassengerBuffer>(vehicle)) return false;
            ref readonly var buf = ref world.GetComponentRO<PassengerBuffer>(vehicle);
            while (seat < PassengerBuffer.Capacity)
            {
                var rider = buf.Passengers[seat++];
                if (!rider.IsNull && world.IsAlive(rider) && CombatLife.IsAlive(world, rider)) { man = rider; return true; }
            }
            return false;
        }
    }
}
