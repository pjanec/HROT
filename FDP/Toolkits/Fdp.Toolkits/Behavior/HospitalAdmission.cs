using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Motion;

namespace Fdp.Toolkit.Behavior
{
    /// <summary>
    /// ⭐⭐ <c>CE-13348</c> (<c>R-4456</c>; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md **§10 admission**, §16) — **THE ONE
    /// ADMISSION**, called by every carrier: the ambulance's <c>EmergencyRun</c> Home leg and the air ambulance alike.
    /// 🔒 §21.8: *"a hospital is <c>Home</c> with an unload"* — ⛔ never a second unload per vehicle kind, never a second hospital concept.
    /// <para>⭐⭐ <b>A HOSPITAL COUNTS ITS BEDS THE WAY EVERY OTHER STATION COUNTS ITS VEHICLES</b> (🔒 user, <c>2026-12-29</c>: <i>"Can't we do it the
    /// same way like the drone station counts its drone and how police station counts its police cars?"</i>). ⭐ <see cref="StationDto"/>'s own words:
    /// <i>"What it holds is its <c>Gen.DroneStock</c>"</i> — so a hospital's free beds are a <see cref="DroneStock"/> keyed by PRIORITY
    /// (<see cref="BedKeyP1"/> / <c>P2</c> / <c>P3</c>), taken with <see cref="DroneStocks.TryTake"/> and given back with <see cref="DroneStocks.Put"/>.
    /// ⛔ A first build added a <c>HospitalBeds</c> component and spent a component id on it: that was a SECOND counting mechanism for what the stock
    /// already does (ruling 9), and the id has been given back.</para>
    /// <para>⚠ A FULL hospital (no free bed of his priority): the casualty STAYS ABOARD and nobody is admitted, which is what lets the run drive on to
    /// the next hospital. ⛔ He is never admitted into a bed that does not exist, and never silently dropped.</para>
    /// </summary>
    public static class HospitalAdmission
    {
        /// <summary>How near a hospital a carrier must be for its load to be admitted (m).</summary>
        public const float AtHospitalM = 25f;

        /// <summary>⭐ The stock KEYS a hospital's beds are held under — a priority, where a vehicle station holds a TKB type. ⛔ Never a TKB type: a bed
        /// is not a vehicle, and the keys must not collide with one.</summary>
        public const long BedKeyP1 = -1, BedKeyP2 = -2, BedKeyP3 = -3;

        /// <summary>
        /// ⭐⭐ <c>CE-13354</c> (R-4462) — the hospital's count of the DEAD ON ARRIVAL, kept in the same station stock as the beds, under its own
        /// negative key. ⛔ It is a TALLY, never a capacity: bodies are PUT, never taken, so a hospital never refuses one.
        /// ⭐ No new component id (🔒 user: <i>"we need to save component IDs"</i>) — the station already carries its <c>DroneStock</c>.
        /// </summary>
        public const long DeadOnArrivalKey = -4;

        /// <summary>The stock key for <paramref name="priority"/> (1 / 2 / 3).</summary>
        public static long BedKey(int priority) => priority switch { 1 => BedKeyP1, 2 => BedKeyP2, _ => BedKeyP3 };

        /// <summary>A casualty's priority: 1 = incapacitated, 2 = wounded, 3 = walking (0 = not a casualty, and the dead are never admitted).</summary>
        public static int PriorityOf(EntityRepository world, Entity man)
            => Fdp.Toolkit.Combat.Injury.StateOf(world, man) switch
            {
                Fdp.Toolkit.Combat.InjuryState.Incapacitated => 1,
                Fdp.Toolkit.Combat.InjuryState.Wounded => 2,
                Fdp.Toolkit.Combat.InjuryState.Ok => 3,
                _ => 0,
            };

        /// <summary>⭐ The beds a hospital STARTS with, from its type (<see cref="Fdp.Toolkit.Tkb.Domain.HospitalDto"/>, <c>CE-13294</c>) — the stock a
        /// hospital entity is given, exactly as a vehicle station is given its own. ⛔ Null when the type is no hospital.</summary>
        public static DroneStock? BedsOf(EntityRepository world, Entity hospital)
        {
            if (!world.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>() || !world.HasComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>(hospital)) return null;
            var db = world.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>();
            if (db == null || !db.TryGetByType((long)world.GetComponentRO<Fdp.Toolkit.Replication.Components.TkbIdentity>(hospital).TkbType, out var t)
                || t?.GetDescriptor<Fdp.Toolkit.Tkb.Domain.HospitalDto>() is not { } beds) return null;
            var stock = default(DroneStock);
            stock.Type0 = BedKeyP1; stock.Count0 = (ushort)beds.BedsP1;
            stock.Type1 = BedKeyP2; stock.Count1 = (ushort)beds.BedsP2;
            stock.Type2 = BedKeyP3; stock.Count2 = (ushort)beds.BedsP3;
            return stock;
        }

        /// <summary>
        /// ⭐ Admit every casualty aboard <paramref name="carrier"/> into <paramref name="hospital"/>; returns how many were admitted.
        /// ⛔ One left aboard means the hospital is full for his priority — the caller drives on.
        /// </summary>
        public static int AdmitFrom(EntityRepository world, Entity carrier, Entity hospital)
        {
            if (!world.IsAlive(carrier) || !world.IsAlive(hospital)) return 0;
            if (!world.IsComponentTypeRegistered<PassengerBuffer>() || !world.HasComponent<PassengerBuffer>(carrier)) return 0;
            if (!world.IsComponentTypeRegistered<DroneStock>()) return 0;

            // ⭐⭐ ONE STOCK PER STATION, holding BOTH its vehicles and its beds. 📌 MEASURED on ir-hospital-admission: a hospital is a STATION, so it
            //   already carries a DroneStock — ITS AMBULANCES (slot 0 held 4). A first build only seeded beds when the entity had NO stock, so the bed
            //   keys were never in it, TryTake failed and nobody was ever admitted. ⭐ The beds are now SEEDED INTO the stock it has.
            bool had = world.HasComponent<DroneStock>(hospital);
            if (BedsOf(world, hospital) is not { } fromType) return 0;          // not a hospital at all
            var beds = had ? world.GetComponentRO<DroneStock>(hospital) : default;
            if (DroneStocks.SlotOf(in beds, BedKeyP1) < 0 && DroneStocks.SlotOf(in beds, BedKeyP2) < 0 && DroneStocks.SlotOf(in beds, BedKeyP3) < 0)
            {
                // ⭐ seed each bed class beside whatever vehicles the station already holds — different keys, one map (the user's model)
                for (int k = 0; k < DroneStock.Slots; k++)
                {
                    long key = fromType.TypeAt(k);
                    if (key == 0) continue;
                    for (int n = 0; n < fromType.CountAt(k); n++) DroneStocks.Put(ref beds, key, recovered: false);
                }
                had = true;                                                     // it now has one either way
            }

            int admitted = 0, deadOnArrival = 0;
            for (int i = 0; i < PassengerBuffer.Capacity; i++)
            {
                var man = world.GetComponentRO<PassengerBuffer>(carrier).Passengers[i];
                if (man.IsNull || !world.IsAlive(man)) continue;
                int p = PriorityOf(world, man);
                // ⛔⛔ CE-13348 (`2026-12-30`) — ONLY CASUALTIES ARE ADMITTED. 📐 MEASURED in a live run: a first build admitted every live passenger
                //   (`p != 0`), and `PriorityOf` maps `Ok` to 3 ⇒ the ambulance's HEALTHY CREW were disembarked, DESTROYED and given beds —
                //   `admitted=3` from a vehicle carrying ONE casualty. ⚠ The rails missed it because they staged only casualties.
                // ⭐ A man who is not hurt is not a patient: `Incapacitated` (P1), `Wounded` (P2), and ⭐ CE-13354 the DEAD (0).
                // ⭐⭐ CE-13354 (R-4462) — THE DEAD ARE TAKEN IN TOO (p == 0), but they take NO BED: beds are for the living, so a hospital full
                //   of patients still receives bodies. ⚠ Was: the dead stayed aboard forever (C4, "the dead stay for police").
                // ⛔⛔ THE HEALTHY ARE STILL REFUSED (`Ok` is p == 3). 📌 Adding the dead arm, I DROPPED this guard and the crew rail went red at
                //   once — the same defect as the morning, reintroduced within the hour. ⭐ That rail is why it cost a minute, not a day.
                if (p == 3) continue;
                if (p == 0)
                {
                    DroneStocks.Put(ref beds, DeadOnArrivalKey, recovered: false);   // ⭐ a TALLY, not a bed: never refused
                    Embarkation.Disembark(world, man, carrier);
                    world.DestroyEntity(man);
                    deadOnArrival++;
                    continue;
                }
                if (!DroneStocks.TryTake(ref beds, BedKey(p), 1)) continue;      // ⛔ full for his priority: he stays aboard
                Embarkation.Disembark(world, man, carrier);
                world.DestroyEntity(man);                                        // ⭐ he leaves the scene: he is in the hospital's care
                admitted++;
            }
            // ⭐ CE-13354 — the DEAD count too: a run that brings ONLY bodies must still write the tally back, or it is lost.
            if (admitted > 0 || deadOnArrival > 0)
            {
                if (had) world.SetComponent(hospital, beds);
                else world.AddComponent(hospital, beds);                         // ⭐ added WITH its final value (the parallel rule)
            }
            return admitted;
        }

        /// <summary>Free beds of <paramref name="priority"/> at <paramref name="hospital"/> — its stock if it has one, else what its type starts it with.</summary>
        public static int FreeBeds(EntityRepository world, Entity hospital, int priority)
        {
            if (world.IsComponentTypeRegistered<DroneStock>() && world.HasComponent<DroneStock>(hospital))
                return DroneStocks.CountOf(world.GetComponentRO<DroneStock>(hospital), BedKey(priority));
            return BedsOf(world, hospital) is { } s ? DroneStocks.CountOf(in s, BedKey(priority)) : 0;
        }

        /// <summary>⭐ The hospital within <see cref="AtHospitalM"/> of <paramref name="at"/>, or a null entity. ⛔ No allocation (<c>R-2084</c>).</summary>
        public static Entity HospitalAt(EntityRepository world, Vector3 at)
        {
            if (!world.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>()) return default;
            var db = world.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>();
            if (db == null) return default;
            float best = AtHospitalM * AtHospitalM; Entity found = default;
            foreach (var e in world.Query().With<Fdp.Toolkit.Replication.Components.TkbIdentity>().With<SimTransform>().Build())
            {
                if (!db.TryGetByType((long)world.GetComponentRO<Fdp.Toolkit.Replication.Components.TkbIdentity>(e).TkbType, out var t)
                    || t?.GetDescriptor<Fdp.Toolkit.Tkb.Domain.HospitalDto>() is null) continue;
                var p = world.GetComponentRO<SimTransform>(e).Position.AsVector3;
                float dx = p.X - at.X, dy = p.Y - at.Y;
                float d = dx * dx + dy * dy;
                // ⭐⭐ CE-13456 — OR AT ITS ROOF PAD (StationDto.Pad, the one "where a station's aircraft lands" — DroneStrikeGroups.TryPadOf): the air ambulance
                //   sets down on the roof, which can stand farther from the station's point than a ground ambulance's bay (📐 lc-showcase-air-ambulance: 31 m
                //   from the station, 21 m from its pad)
                if (t!.GetDescriptor<Fdp.Toolkit.Tkb.Domain.StationDto>()?.Pad is { } pad)
                {
                    var q = DroneHqs.LaunchPointOf(world, e, pad.ForwardM, pad.LeftM);
                    float px = q.X - at.X, py = q.Y - at.Y;
                    d = System.MathF.Min(d, px * px + py * py);
                }
                if (d < best) { best = d; found = e; }
            }
            return found;
        }
    }
}
