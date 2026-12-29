using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;

namespace Fdp.Toolkit.Behavior
{
    /// <summary>
    /// ⭐⭐ <c>CE-13348</c> (<c>R-4456</c>; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md **§10 admission**) — a hospital's LIVE beds
    /// and its admissions, by priority. ⭐ The type's <see cref="Fdp.Toolkit.Tkb.Domain.HospitalDto"/> says how many beds it HAS (<c>CE-13294</c>);
    /// this says how many are TAKEN and how many have been admitted — what the debrief and the next ambulance read.
    /// <para>⭐ Unmanaged and fixed-size, so it is recorded as bytes (CLAUDE.md "NEW COMPONENTS").</para>
    /// </summary>
    [ComponentId(GlobalComponentIds.HospitalBeds)]
    [DataPolicy(DataPolicy.Default)]
    public struct HospitalBeds
    {
        /// <summary>Beds in use, by priority (P1 = <c>Incapacitated</c>, P2 = <c>Wounded</c>, P3 = the walking wounded).</summary>
        public ushort TakenP1, TakenP2, TakenP3;
        /// <summary>How many have been admitted, by priority — ⛔ never decremented: it is the count, not the occupancy.</summary>
        public ushort AdmittedP1, AdmittedP2, AdmittedP3;

        public readonly ushort TakenAt(int priority) => priority switch { 1 => TakenP1, 2 => TakenP2, _ => TakenP3 };
        public readonly ushort AdmittedAt(int priority) => priority switch { 1 => AdmittedP1, 2 => AdmittedP2, _ => AdmittedP3 };
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13348</c> — **THE ONE ADMISSION**, called by every carrier: the ambulance's <c>EmergencyRun</c> Home leg and the air ambulance alike.
    /// 🔒 §21.8: *"a hospital is <c>Home</c> with an unload"* — ⛔ never a second unload per vehicle kind, never a second hospital concept.
    /// <para>⭐ What it does: for each casualty aboard <paramref name="carrier"/>, take a bed of his priority at the hospital, count the admission, and
    /// put him out of the scene (<see cref="Embarkation.Disembark"/> then removed — he is in the hospital's care, not standing in the car park).</para>
    /// <para>⚠ A FULL hospital (no bed of his priority): the casualty STAYS ABOARD and the carrier is told so, which is what lets its run drive on to
    /// the next hospital. ⛔ He is never admitted into a bed that does not exist, and never silently dropped.</para>
    /// </summary>
    public static class HospitalAdmission
    {
        /// <summary>How near a hospital a carrier must be for its load to be admitted (m).</summary>
        public const float AtHospitalM = 25f;

        /// <summary>A casualty's priority: 1 = incapacitated, 2 = wounded, 3 = walking (or 0 — not a casualty at all).</summary>
        public static int PriorityOf(EntityRepository world, Entity man)
            => Fdp.Toolkit.Combat.Injury.StateOf(world, man) switch
            {
                Fdp.Toolkit.Combat.InjuryState.Incapacitated => 1,
                Fdp.Toolkit.Combat.InjuryState.Wounded => 2,
                Fdp.Toolkit.Combat.InjuryState.Ok => 3,
                _ => 0,                                   // the dead are not admitted
            };

        /// <summary>Has the hospital a free bed of <paramref name="priority"/>? Its type says how many it has; its <see cref="HospitalBeds"/> how many are taken.</summary>
        public static bool HasBed(EntityRepository world, Entity hospital, int priority)
        {
            if (!world.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>() || !world.HasComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>(hospital)) return false;
            var db = world.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>();
            if (db == null || !db.TryGetByType((long)world.GetComponentRO<Fdp.Toolkit.Replication.Components.TkbIdentity>(hospital).TkbType, out var t)
                || t?.GetDescriptor<Fdp.Toolkit.Tkb.Domain.HospitalDto>() is not { } beds) return false;
            int has = priority switch { 1 => beds.BedsP1, 2 => beds.BedsP2, _ => beds.BedsP3 };
            int taken = world.HasComponent<HospitalBeds>(hospital) ? world.GetComponentRO<HospitalBeds>(hospital).TakenAt(priority) : 0;
            return taken < has;
        }

        /// <summary>
        /// ⭐ Admit every casualty aboard <paramref name="carrier"/> into <paramref name="hospital"/>. Returns how many were admitted.
        /// ⛔ One left aboard means the hospital is full for his priority — the caller drives on.
        /// </summary>
        public static int AdmitFrom(EntityRepository world, Entity carrier, Entity hospital)
        {
            if (!world.IsAlive(carrier) || !world.IsAlive(hospital)) return 0;
            if (!world.IsComponentTypeRegistered<PassengerBuffer>() || !world.HasComponent<PassengerBuffer>(carrier)) return 0;
            if (!world.IsComponentTypeRegistered<HospitalBeds>()) return 0;

            int admitted = 0;
            var beds = world.HasComponent<HospitalBeds>(hospital) ? world.GetComponentRO<HospitalBeds>(hospital) : default;
            for (int i = 0; i < PassengerBuffer.Capacity; i++)
            {
                var man = world.GetComponentRO<PassengerBuffer>(carrier).Passengers[i];
                if (man.IsNull || !world.IsAlive(man)) continue;
                int p = PriorityOf(world, man);
                if (p == 0) continue;                                        // the dead stay aboard; they are not admissions
                if (!HasBedWith(world, hospital, p, in beds)) continue;       // ⛔ full for his priority: he stays aboard
                Embarkation.Disembark(world, man, carrier);
                world.DestroyEntity(man);                                     // ⭐ he leaves the scene: he is in the hospital's care
                switch (p)
                {
                    case 1: beds.TakenP1++; beds.AdmittedP1++; break;
                    case 2: beds.TakenP2++; beds.AdmittedP2++; break;
                    default: beds.TakenP3++; beds.AdmittedP3++; break;
                }
                admitted++;
            }
            if (admitted > 0)
            {
                if (world.HasComponent<HospitalBeds>(hospital)) world.SetComponent(hospital, beds);
                else world.AddComponent(hospital, beds);                      // ⭐ added WITH its final value (the parallel rule)
            }
            return admitted;
        }

        /// <summary>The bed test against a value already in hand (so one admission run does not re-read the component per man).</summary>
        private static bool HasBedWith(EntityRepository world, Entity hospital, int priority, in HospitalBeds taken)
        {
            if (!world.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>() || !world.HasComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>(hospital)) return false;
            var db = world.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>();
            if (db == null || !db.TryGetByType((long)world.GetComponentRO<Fdp.Toolkit.Replication.Components.TkbIdentity>(hospital).TkbType, out var t)
                || t?.GetDescriptor<Fdp.Toolkit.Tkb.Domain.HospitalDto>() is not { } has) return false;
            int capacity = priority switch { 1 => has.BedsP1, 2 => has.BedsP2, _ => has.BedsP3 };
            return taken.TakenAt(priority) < capacity;
        }

        /// <summary>⭐ The hospital within <see cref="AtHospitalM"/> of <paramref name="at"/>, or a null entity. ⭐ An index-free query, no allocation (<c>R-2084</c>).</summary>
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
                if (d < best) { best = d; found = e; }
            }
            return found;
        }
    }
}
