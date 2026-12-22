using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Combat
{
    /// <summary>⭐ <c>CE-13028</c> (DW-5) — what an air contact is, as a soldier can tell it.</summary>
    public enum AirThreatKind : byte
    {
        /// <summary>Not an aircraft (or nothing).</summary>
        None = 0,
        /// <summary>Heard only, never identified — a soldier hides from it, he cannot judge it.</summary>
        Unknown = 1,
        /// <summary>An unmanned quadcopter with no weapon: it watches.</summary>
        Recon = 2,
        /// <summary>An FPV: it flies into its target (its flight detonates on impact).</summary>
        Fpv = 3,
        /// <summary>A bomber drone: it hovers over its target and drops (a Bomb mount).</summary>
        Bomber = 4,
        /// <summary>A manned aircraft (a helicopter, a jet): the air-defence rule's, not the drone rule's.</summary>
        Manned = 5,
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13028</c> (DW-5, R-4408; 📄 docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md §3, §6.1, §6.4) — THE ONE RULE for an air contact,
    /// read by every soldier behaviour that meets a drone (<c>ShelterFromAir</c>, <c>SkyWatch</c>, the drone gunner, the fire gate
    /// <see cref="AirDefenceWeapons.MayNotFireAtAircraft"/>) so no two of them judge a drone differently.
    /// <para><see cref="Kind"/> — from the TYPE's data, never a list of type ids: an FPV detonates on impact; a bomber carries a Bomb mount; a recon
    /// drone is flown by radio and carries no weapon; any other aircraft is manned.</para>
    /// <para><see cref="AttackingMe"/> — from positions and the drone's velocity as this node knows them (<c>ReplicatedMotion.Of</c>: the network
    /// sample on a brain node, the owned motion on the muscle): an FPV closing on him with its line of flight passing within
    /// <see cref="FpvMissMetres"/> (diving at HIM — a bait pass beside him is not), or a bomber hovering over him. A recon drone never attacks
    /// (🔒 user, R-4420: <i>"Those drones are quadrocopters, pretty small and almost impossible to hit at larger distances"</i>).</para>
    /// <para>Positions and one TKB read only (R-2037: no geometry); allocation-free.</para>
    /// </summary>
    public static class AirThreat
    {
        /// <summary>An FPV this far (m, 3-D) or nearer may be attacking him.</summary>
        public const float FpvAttackMetres = 150f;
        /// <summary>…closing on him at least this fast (m/s).</summary>
        public const float ClosingMps = 3f;
        /// <summary>…with its line of flight passing this close to him (m): diving at HIM, not passing by.</summary>
        public const float FpvMissMetres = 10f;
        /// <summary>A bomber within this horizontal distance (m) of him…</summary>
        public const float BomberOverMetres = 20f;
        /// <summary>…moving slower than this horizontally (m/s) is hovering over him.</summary>
        public const float HoverMps = 3f;

        /// <summary>The kind of <paramref name="aircraft"/> from its type; <see cref="AirThreatKind.None"/> when it is not an aircraft.</summary>
        public static AirThreatKind Kind(EntityRepository world, Entity aircraft)
        {
            if (aircraft.IsNull || !world.IsAlive(aircraft) || !Fdp.Toolkit.Motion.Locomotions.IsAircraft(world, aircraft)) return AirThreatKind.None;
            if (!CombatTkb.TryGetTemplate(world, aircraft, out var template)) return AirThreatKind.Manned;
            var flight = template.GetDescriptor<FlightParamsDto>();
            if (flight != null && flight.DetonatesOnImpact) return AirThreatKind.Fpv;
            var suite = template.GetDescriptor<WeaponSuiteDto>();
            if (suite != null)
                for (int i = 0; i < suite.Mounts.Count; i++)
                    if (suite.Mounts[i].Category == WeaponCategory.Bomb) return AirThreatKind.Bomber;
            bool armed = suite != null && suite.Mounts.Count > 0;
            if (!armed && template.GetDescriptor<RemoteLinkDto>() != null) return AirThreatKind.Recon;
            return AirThreatKind.Manned;
        }

        /// <summary>The kind of a contact as <paramref name="self"/> knows it: <see cref="AirThreatKind.Unknown"/> when it is only HEARD (anonymous in
        /// his memory, <paramref name="anonymous"/>), else <see cref="Kind(EntityRepository, Entity)"/>.</summary>
        public static AirThreatKind Kind(EntityRepository world, Entity contact, bool anonymous)
            => anonymous ? AirThreatKind.Unknown : Kind(world, contact);

        /// <summary>⭐ <c>CE-13053</c> (R-15000) — is an FPV CLOSING on <paramref name="self"/> inside <see cref="FpvAttackMetres"/>, whatever its line of flight? What a
        /// hand jammer answers: an FPV flies in level and its line meets him only once it noses down, a second before it strikes. ⛔ Never the fire gate's question
        /// — that is <see cref="AttackingMe"/>.</summary>
        public static bool FpvClosing(EntityRepository world, Entity self, Entity drone)
        {
            if (Kind(world, drone) != AirThreatKind.Fpv
                || !Fdp.Toolkit.Replication.ReplicatedMotion.Of(world, self, out var me, out _)
                || !Fdp.Toolkit.Replication.ReplicatedMotion.Of(world, drone, out var at, out var v)) return false;
            return Closing(me - at, v);
        }

        /// <summary>Inside the attack distance and closing (<paramref name="rel"/>: from the drone to him; <paramref name="v"/>: the drone's velocity).</summary>
        private static bool Closing(Vector3 rel, Vector3 v)
        {
            float dist = rel.Length();
            return dist <= FpvAttackMetres && (dist < 1e-3f || Vector3.Dot(v, rel / dist) >= ClosingMps);
        }

        /// <summary>Is <paramref name="drone"/> ATTACKING <paramref name="self"/> right now (see the type)? False for a recon drone, a contact of
        /// unknown kind and a manned aircraft.</summary>
        public static bool AttackingMe(EntityRepository world, Entity self, Entity drone)
        {
            var kind = Kind(world, drone);
            if (kind is not (AirThreatKind.Fpv or AirThreatKind.Bomber)) return false;
            if (!Fdp.Toolkit.Replication.ReplicatedMotion.Of(world, self, out var me, out _)
                || !Fdp.Toolkit.Replication.ReplicatedMotion.Of(world, drone, out var at, out var v)) return false;
            var rel = me - at;
            if (kind == AirThreatKind.Bomber)
            {
                var flat = new Vector2(rel.X, rel.Y);
                return flat.Length() <= BomberOverMetres && new Vector2(v.X, v.Y).Length() < HoverMps;
            }
            float dist = rel.Length();
            if (!Closing(rel, v)) return false;
            if (dist < 1e-3f) return true;
            float speed = v.Length();
            float miss = speed > 1e-3f ? Vector3.Cross(rel, v / speed).Length() : dist;   // how close its line of flight passes him
            return miss <= FpvMissMetres;
        }
    }
}
