using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Motion;

namespace Fdp.Toolkit.Civilians
{
    /// <summary>
    /// ⭐⭐ <c>CE-13375</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md § CE-13375, D5) — THE HAND-OVER: a police station is <c>Home</c> with an unload, the shape of
    /// <see cref="HospitalAdmission"/> (a prisoner is not a patient: its own concept). Every man IN CUSTODY aboard a carrier at a police station is put out and leaves the scene
    /// (he is in the station's care), tallied in the station's <see cref="DroneStock"/> under <see cref="HeldKey"/>. ⛔ No new component; the crew are never handed over.
    /// <para>⚠ It destroys another entity: from inside a parallel phase call it as a follow-up.</para>
    /// </summary>
    public static class CustodyHandover
    {
        /// <summary>How near a police station a carrier must be (m).</summary>
        public const float AtStationM = 25f;

        /// <summary>The station stock's key for the prisoners it has taken in — a tally, never a capacity. ⚠ Beside the hospital's negative keys (−1…−4).</summary>
        public const long HeldKey = -5;

        /// <summary>The police station within <see cref="AtStationM"/> of <paramref name="at"/>, or Null. ⛔ No allocation in the walk.</summary>
        public static Entity StationAt(EntityRepository world, Vector3 at)
        {
            if (!world.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>() || world.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>() is not { } db) return Entity.Null;
            float best = AtStationM * AtStationM;
            var found = Entity.Null;
            foreach (var e in world.Query().With<Fdp.Toolkit.Replication.Components.TkbIdentity>().With<SimTransform>().Build())
            {
                if (!db.TryGetByType((long)world.GetComponentRO<Fdp.Toolkit.Replication.Components.TkbIdentity>(e).TkbType, out var t)
                    || t?.GetDescriptor<Fdp.Toolkit.Tkb.Domain.StationDto>() is not { } station || station.Service != Fdp.Toolkit.Tkb.Domain.EmergencyService.Police) continue;
                var p = world.GetComponentRO<SimTransform>(e).Position.AsVector3;
                float dx = p.X - at.X, dy = p.Y - at.Y;
                float d = dx * dx + dy * dy;
                if (d < best) { best = d; found = e; }
            }
            return found;
        }

        /// <summary>True when a man in custody is aboard <paramref name="carrier"/>. Allocation-free.</summary>
        public static bool CarriesPrisoner(EntityRepository world, Entity carrier)
        {
            if (!world.IsComponentTypeRegistered<PassengerBuffer>() || !world.HasComponent<PassengerBuffer>(carrier)) return false;
            ref readonly var buffer = ref world.GetComponentRO<PassengerBuffer>(carrier);
            for (int i = 0; i < PassengerBuffer.Capacity; i++)
            {
                var man = buffer.Passengers[i];
                if (!man.IsNull && world.IsAlive(man) && CustodyRules.InCustody(world, man)) return true;
            }
            return false;
        }

        /// <summary>Hands every man in custody aboard <paramref name="carrier"/> over to <paramref name="station"/>; returns how many.</summary>
        public static int HandOverFrom(EntityRepository world, Entity carrier, Entity station)
        {
            if (!world.IsAlive(carrier) || !world.IsAlive(station)) return 0;
            if (!world.IsComponentTypeRegistered<PassengerBuffer>() || !world.HasComponent<PassengerBuffer>(carrier)) return 0;
            bool tally = world.IsComponentTypeRegistered<DroneStock>();
            bool had = tally && world.HasComponent<DroneStock>(station);
            var stock = had ? world.GetComponentRO<DroneStock>(station) : default;
            int handed = 0;
            for (int i = 0; i < PassengerBuffer.Capacity; i++)
            {
                var man = world.GetComponentRO<PassengerBuffer>(carrier).Passengers[i];
                if (man.IsNull || !world.IsAlive(man) || !CustodyRules.InCustody(world, man)) continue;
                if (tally) DroneStocks.Put(ref stock, HeldKey, recovered: false);
                Embarkation.Disembark(world, man, carrier);
                world.DestroyEntity(man);
                handed++;
            }
            if (handed > 0 && tally)
            {
                if (had) world.SetComponent(station, stock);
                else world.AddComponent(station, stock);   // added WITH its final value (the parallel rule)
            }
            return handed;
        }
    }
}
