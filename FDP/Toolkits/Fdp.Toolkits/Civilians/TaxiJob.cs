using Fdp.Core;

namespace Fdp.Toolkit.Civilians
{
    /// <summary>⭐ <c>CE-13444</c> — what a taxi is doing. Free and GoingHome take a fare; Parking is going in at its garage door and takes none.</summary>
    public enum TaxiPhase : byte { Free = 0, ToPickup = 1, Waiting = 2, ToDropoff = 3, Dropping = 4, GoingHome = 5, Parking = 6 }

    /// <summary>
    /// ⭐⭐ <c>CE-13444</c> (📄 docs/designs/city-life/DESIGN_Taxi_Service.md §9.5) — THE JOB OF A TAXI, on the taxi itself: for whom, from where, to where, and how far it is. Three read it and none of them is written to:
    /// the dispatcher (who is free), the customer (has MY taxi come), the light rule (the roof sign is lit while it is free). ⭐ Unmanaged: recorded with the world, never saved in a scenario.
    /// </summary>
    [ComponentId(GlobalComponentIds.TaxiJob)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct TaxiJob
    {
        /// <summary>Who rides (Null = nobody).</summary>
        public Entity Customer;
        /// <summary>The station whose taxi this is (Null = its own master).</summary>
        public Entity Station;
        /// <summary>Where he waits at the kerb, and where he wants to go (the road points).</summary>
        public WorldPoint Pickup, Dropoff;
        /// <summary>The fare's number at its station (0 = none): an order is known again by it.</summary>
        public uint Fare;
        public TaxiPhase Phase;

        /// <summary>It can take a fare: the sign is lit.</summary>
        public readonly bool IsFree => Phase is TaxiPhase.Free or TaxiPhase.GoingHome;

        /// <summary>A taxi on duty with no fare.</summary>
        public static bool FreeAt(EntityRepository repo, Entity taxi)
            => repo.IsComponentTypeRegistered<TaxiJob>() && repo.HasComponent<TaxiJob>(taxi) && repo.GetComponentRO<TaxiJob>(taxi).IsFree;
    }
}
