using Fdp.Core;

namespace Fdp.Toolkit.Civilians
{
    /// <summary>
    /// ⭐⭐ <c>CE-13444</c> (📄 docs/designs/city-life/DESIGN_Taxi_Service.md §9.6) — A PERSON WHO HAS PHONED FOR A TAXI, on the person himself: which station, from where, to where, since when. ⭐ The claim pattern
    /// (<c>CasualtyClaim</c>): the station reads its callers, it keeps no queue — so a fare is never lost or served twice, and it goes with the man who made it. <see cref="Station"/> Null = no call.
    /// </summary>
    [ComponentId(GlobalComponentIds.TaxiCall)]
    [DataPolicy(DataPolicy.NoScenario)]   // recorded with the world, never saved in a scenario
    public struct TaxiCall
    {
        public Entity Station;
        /// <summary>The road points: where he waits, where he wants to go.</summary>
        public WorldPoint Pickup, Dropoff;
        /// <summary>Sim time (s) of the call: the station serves the oldest first.</summary>
        public double Since;

        public static bool Of(EntityRepository repo, Entity person, out TaxiCall call)
        {
            call = default;
            if (person.IsNull || !repo.IsAlive(person) || !repo.IsComponentTypeRegistered<TaxiCall>() || !repo.HasComponent<TaxiCall>(person)) return false;
            call = repo.GetComponentRO<TaxiCall>(person);
            return !call.Station.IsNull;
        }
    }
}
