using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Events;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Behavior
{
    /// <summary>
    /// ⭐⭐ <c>CE-13410</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §19) — pulling a driver out of his car: who he is, whether he can be pulled out from where the attacker stands, and the pull itself. One call
    /// for the robber (<c>StealCar</c>) and the player's use key. ⭐ Nothing new happens to him: he is struck down (<see cref="Melee"/>) and leaves through his door (<see cref="DisembarkEntityCommand"/> → the <c>ExitVehicle</c>
    /// crossing), both applied by their owners. A forced exit is therefore told from an ordinary one by his knock-down. No allocation.
    /// </summary>
    public static class Carjacking
    {
        /// <summary>The attacker stands within this of the driver's door point (m).</summary>
        public const float AtDoorM = 2f;

        /// <summary>He lies this long once he is out (s).</summary>
        public const float LiesSeconds = 3f;

        /// <summary>⭐ <c>CE-13491</c> — and this long when a policeman took him out: held down until he is cuffed (s). A policeman takes a PLAYER's man out too.</summary>
        public const float PinnedSeconds = 8f;

        /// <summary>The pull hurts this much: bruises.</summary>
        public const float PullDamage = 3f;

        /// <summary>A blow through the open door: the seat is farther than a man's arm from the car's centre, where a seated man is held.</summary>
        private const float PullReachM = 4f;

        /// <summary>The seat <paramref name="car"/> is driven from: its Driver seat, else — a car with an abstract driver — the one at its front left door; −1 = none.</summary>
        public static int DriverSeat(EntityRepository world, Entity car)
        {
            if (!world.IsAlive(car) || !CombatTkb.TryGetTemplate(world, car, out var type) || type.GetDescriptor<CarrierDefDto>() is not { } carrier) return -1;
            for (int i = 0; i < carrier.Seats.Count && i < PassengerBuffer.Capacity; i++) if (carrier.Seats[i].Role == SeatRole.Driver) return i;
            var doors = VehicleOpeningsCatalog.Of(type);
            for (int i = 0; i < doors.Length; i++) if (doors[i].Name == DoorName.FrontLeft && doors[i].Seats.Count > 0) return doors[i].Seats[0];
            return -1;
        }

        /// <summary>The living person driving <paramref name="car"/>, or Null.</summary>
        public static Entity DriverOf(EntityRepository world, Entity car)
        {
            if (!world.IsAlive(car) || !world.HasComponent<PassengerBuffer>(car)) return Entity.Null;
            int seat = DriverSeat(world, car);
            if (seat < 0) return Entity.Null;
            var man = world.GetComponentRO<PassengerBuffer>(car).Passengers[seat];
            return !man.IsNull && world.IsAlive(man) && Injury.IsInTheFight(world, man) ? man : Entity.Null;
        }

        /// <summary>Where the attacker stands: the driver's door; false when the type has none to stand at.</summary>
        public static bool TryDoor(EntityRepository world, Entity car, out Vector3 at)
        {
            at = default;
            if (!world.HasComponent<SimTransform>(car) || !BoardingDoors.Of(world, car, DriverSeat(world, car), out var door, out _)) return false;
            at = BoardingDoors.PointOf(world, car, door);
            return true;
        }

        /// <summary>It stands: nobody is pulled out of a moving car.</summary>
        public static bool Stands(EntityRepository world, Entity car)
            => Fdp.Toolkit.Replication.ReplicatedMotion.Of(world, car, out _, out var v) && v.LengthSquared() < BoardingDoors.StandsMps * BoardingDoors.StandsMps;

        /// <summary>Can <paramref name="attacker"/> pull the driver of <paramref name="car"/> out now: a man on his feet at the driver's door of a standing car. ⛔ Never a player's man.</summary>
        public static bool CanPullOut(EntityRepository world, Entity attacker, Entity car, bool police = false)
        {
            var driver = DriverOf(world, car);
            if (driver.IsNull || driver == attacker || (!police && Possession.PossessionSystem.HolderOf(world, driver) != null) || !Injury.IsInTheFight(world, attacker) || Effects.IsKnockedDown(world, attacker)
                || !world.HasComponent<SimTransform>(attacker) || !Stands(world, car) || !TryDoor(world, car, out var door)) return false;
            var at = (Vector3)world.GetComponentRO<SimTransform>(attacker).Position;
            return new Vector2(at.X - door.X, at.Y - door.Y).LengthSquared() <= AtDoorM * AtDoorM;
        }

        /// <summary>Pulls the driver out, struck down until he has lain <see cref="LiesSeconds"/> on the ground, and tells the others aboard to get out. False when he cannot be pulled out (<see cref="CanPullOut"/>).</summary>
        public static bool PullOut(EntityRepository world, Entity attacker, Entity car, bool police = false)
        {
            if (!world.Bus.IsRegistered<DisembarkEntityCommand>() || !CanPullOut(world, attacker, car, police)) return false;
            var driver = DriverOf(world, car);
            Melee.Strike(world, attacker, driver, PullDamage, BoardingDoors.SecondsOut(world, car, DriverSeat(world, car)) + (police ? PinnedSeconds : LiesSeconds), reach: PullReachM);
            world.Bus.Publish(new DisembarkEntityCommand { Passenger = driver, Vehicle = car });
            ref readonly var aboard = ref world.GetComponentRO<PassengerBuffer>(car);
            for (int i = 0; i < PassengerBuffer.Capacity; i++)
            {
                var other = aboard.Passengers[i];
                if (other.IsNull || other == driver || !world.IsAlive(other) || Items.IsMountable(world, other) || !Injury.IsInTheFight(world, other)) continue;
                world.Bus.Publish(new DisembarkEntityCommand { Passenger = other, Vehicle = car });
            }
            return true;
        }

        /// <summary>Is a living person still aboard <paramref name="car"/>, or on his way out of it?</summary>
        public static bool SomebodyInIt(EntityRepository world, Entity car, Entity but)
        {
            if (!world.HasComponent<PassengerBuffer>(car)) return false;
            ref readonly var aboard = ref world.GetComponentRO<PassengerBuffer>(car);
            for (int i = 0; i < PassengerBuffer.Capacity; i++)
            {
                var man = aboard.Passengers[i];
                if (!man.IsNull && man != but && world.IsAlive(man) && !Items.IsMountable(world, man) && Injury.IsInTheFight(world, man)) return true;
            }
            return BoardingDoors.InUse(world, car, but);
        }
    }
}
