using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Events;

namespace Hrot.Common.Orders
{
    /// <summary>
    /// ⭐ <c>CE-1230</c> (docs/designs/gizmos-1/canvas-context-menu-design.md §11 OM-2, OM-3, R-1019) — THE ONE way a person at a map or the
    /// ORBAT tree embarks a unit into a vehicle or disembarks it: one bus command each, applied by the vehicle's owner (Entity Interactions
    /// §7.3, I-2a). The map menu's Embark… / Disembark and the ORBAT tree's drag-and-drop all end here.
    /// </summary>
    public static class EmbarkOrders
    {
        /// <summary><paramref name="passenger"/> boards <paramref name="vehicle"/>. False when either is not alive or they are one.</summary>
        public static bool Embark(EntityRepository world, Entity passenger, Entity vehicle)
            => Embark(world, passenger, vehicle, CarryMode.Seated);

        /// <summary>⭐ CE-15032 — the SAME order for a named crew seat (<see cref="SeatRole"/>: the driver's, the gunner's, the commander's).</summary>
        public static bool Embark(EntityRepository world, Entity passenger, Entity vehicle, SeatRole role)
            => Embark(world, passenger, vehicle, CarryMode.Seated, default, role);

        /// <summary>⭐ U-24 / S5 — the SAME order with how he rides (<see cref="CarryMode"/>: Carried · Dragged · Stretcher) and his named second man (a stretcher only): <c>EmbarkationSystem</c> passes both to <c>Embarkation.TryEmbark</c>. ONE path; the 3-argument form is this with the default mode.</summary>
        public static bool Embark(EntityRepository world, Entity passenger, Entity vehicle, CarryMode mode, Entity assistant = default,
                                  SeatRole role = SeatRole.Passenger)   // ⭐ CE-18042 — the seat ROLE asked for: a crew seat takes only its own (Entity Interactions B4)
        {
            if (passenger == vehicle || !world.IsAlive(passenger) || !world.IsAlive(vehicle)) return false;
            // ⭐ edit framework F4 — a journalled interaction: the vehicle's owner answers accepted or refused + why
            // ⭐ CE-6667 — boarding a crew-served WEAPON mans it: the gunner's seat (his sight / lock unit is operated from it), else the next free one. A vehicle
            //   keeps CE-2151's rule (a plain boarding takes a passenger seat only).
            //   ⭐ CE-18042 (ship) — a seat role asked for by name wins; only a plain boarding is turned into manning the gun.
            if (role == SeatRole.Passenger && mode == CarryMode.Seated && IsCrewedWeapon(world, vehicle)) role = SeatRole.Gunner;
            Fdp.Toolkit.Replication.Edits.Edits.Submit(world, Fdp.Toolkit.Replication.Edits.EditOp.Interact(vehicle,
                id => world.Bus.Publish(new EmbarkEntityCommand { Passenger = passenger, Vehicle = vehicle, Mode = mode, Assistant = assistant, Role = role, RequestId = id }), "Embark"));
            return true;
        }

        /// <summary><paramref name="passenger"/> leaves the vehicle it is aboard (named: the command goes to that vehicle's owner). False when it
        /// is not alive.</summary>
        public static bool Disembark(EntityRepository world, Entity passenger)
        {
            if (!world.IsAlive(passenger)) return false;
            var vehicle = VehicleOf(world, passenger);
            Fdp.Toolkit.Replication.Edits.Edits.Submit(world, Fdp.Toolkit.Replication.Edits.EditOp.Interact(vehicle.IsNull ? passenger : vehicle,
                id => world.Bus.Publish(new DisembarkEntityCommand { Passenger = passenger, Vehicle = vehicle, RequestId = id }), "Disembark"));   // ⭐ F4
            return true;
        }

        /// <summary>Is <paramref name="entity"/> aboard a vehicle (or carried)?</summary>
        public static bool IsAboard(EntityRepository world, Entity entity)
            => world.IsComponentTypeRegistered<IsEmbarkedTag>() && world.HasComponent<IsEmbarkedTag>(entity);

        /// <summary>
        /// May <paramref name="entity"/> be offered "Embark…": a unit that is not aboard, not a vehicle (a carrier of passengers that is not a
        /// person) and not a weapon (a weapon is taken or mounted, never embarked by an order).
        /// </summary>
        public static bool CanOffer(EntityRepository world, Entity entity)
        {
            if (!world.IsAlive(entity) || IsAboard(world, entity)) return false;
            bool carrier = world.IsComponentTypeRegistered<PassengerBuffer>() && world.HasComponent<PassengerBuffer>(entity);
            bool person = world.IsComponentTypeRegistered<PersonCarrier>() && world.HasComponent<PersonCarrier>(entity);
            if (carrier && !person) return false;
            return !Fdp.Toolkit.Combat.Items.IsMountable(world, entity);
        }

        /// <summary>Is <paramref name="e"/> a weapon a man crews (its type is a weapon system that needs an operator)?</summary>
        private static bool IsCrewedWeapon(EntityRepository world, Entity e)
            => world.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>() && world.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.TkbIdentity>()
               && world.HasComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>(e)
               && world.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>()!.GetByType((long)world.GetComponentRO<Fdp.Toolkit.Replication.Components.TkbIdentity>(e).TkbType)
                       ?.GetDescriptor<Fdp.Toolkit.Tkb.Domain.WeaponSystemDto>() is { NeedsOperator: true };

        private static Entity VehicleOf(EntityRepository world, Entity passenger)
            => IsAboard(world, passenger) ? world.GetComponentRO<IsEmbarkedTag>(passenger).VehicleEntity : Entity.Null;
    }
}
