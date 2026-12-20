using Fdp.Core;
using Fdp.Core.CommandHierarchy;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Perception.Events;

namespace Fdp.Toolkit.Squad.Systems
{
    /// <summary>
    /// ⭐⭐ <c>CE-2123</c> S2 — the SQUAD's sensing edges, published on the COMMANDER so its standing orders (SOP), its
    /// <see cref="RecentSenses"/> and an HSM's reserved events react exactly as a soldier's do to its own edges — they all key on
    /// <see cref="SensorChangedEvent.Unit"/>. 📄 <c>docs/designs/group-maneuvers/DESIGN_Squad_Tactics.md</c> §4.4.
    /// <list type="bullet">
    /// <item><see cref="SensorChange.SquadContact"/> / <see cref="SensorChange.SquadAllClear"/> — the pool's count crossed zero on a
    ///   merge (<see cref="PoolEdges"/>, called by <see cref="SquadCoordinationSystem"/> right after it merges).</item>
    /// <item><see cref="SensorChange.SquadUnderFire"/> — a member's (or the commander's own) <c>Hit</c> / <c>NearMiss</c> edge of
    ///   last frame (<see cref="UnderFire"/>), one per edge, the same grain as the soldier's own.</item>
    /// </list>
    /// <para>⭐ Published straight on the bus (the driver already requires the repository): visible next frame, like every edge.</para>
    /// </summary>
    public static class SquadSensing
    {
        /// <summary>Publish <see cref="SensorChange.SquadContact"/> / <see cref="SensorChange.SquadAllClear"/> when the merge just
        /// took <paramref name="commander"/>'s pool across zero (<paramref name="countBefore"/> → its count now).</summary>
        public static void PoolEdges(EntityRepository repo, Entity commander, int countBefore)
        {
            int now = repo.GetComponentRO<SquadCognitiveState>(commander).Contacts.Count;
            if (countBefore == 0 && now > 0) Publish(repo, commander, SensorChange.SquadContact);
            else if (countBefore > 0 && now == 0) Publish(repo, commander, SensorChange.SquadAllClear);
        }

        /// <summary>
        /// Publish <see cref="SensorChange.SquadUnderFire"/> on the commander of every MEMBER that had a <c>Hit</c> or <c>NearMiss</c>
        /// edge last frame (its <see cref="UnitSubordinate.Commander"/>). <paramref name="gateOnAuthority"/>: only commanders whose <see cref="BehaviorState"/> this node owns —
        /// the driver's own gate.
        /// </summary>
        public static void UnderFire(EntityRepository repo, bool gateOnAuthority)
        {
            foreach (var evt in repo.ReadEvents<SensorChangedEvent>())
            {
                // ⭐ CE-5068 B — a round on a man's cover (FiredOn) puts his squad under fire too: he knows he is shot at
                if (evt.What != SensorChange.Hit && evt.What != SensorChange.NearMiss && evt.What != SensorChange.FiredOn) continue;
                if (!repo.IsAlive(evt.Unit)) continue;
                // ⭐ CE-1056 I-2d (Squad Tactics §5a) — a CARRIER under fire puts every squad it carries under fire: an enclosed
                //   passenger is never hit itself (I-2c, R-271), so without this a mounted squad cannot feel an ambush.
                if (repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.PassengerBuffer>()
                    && repo.HasComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(evt.Unit))
                {
                    CarriedUnderFire(repo, evt.Unit, gateOnAuthority);   // ⛔ no `continue`: a carrier may itself be a member
                }
                // ⭐ CE-2152 R-e — a man who is DOWN bleeds, and every drop of his health is a Hit edge (ThreatEvaluationSystem reads any
                //   drop as a hit): 📐 measured live (ua-casualty-care) — the bleeding casualty kept his squad "under fire" for as long as
                //   he lived, so it was never quiet and the medic was called back on every try. His own hits do not put the squad under
                //   fire; near misses, and hits on men still in the fight, do.
                if (evt.What == SensorChange.Hit && !Fdp.Toolkit.Combat.Injury.IsInTheFight(repo, evt.Unit)) continue;
                // ⭐ CE-2125 (R-272) — only MEMBERS: the commander is body-less now and the leader soldier is a member.
                //   ⛔ SUPERSEDED: "or the commander itself (a soldier-leader is in the fight)" (CE-2123 S2).
                var commander = repo.HasComponent<UnitSubordinate>(evt.Unit) ? repo.GetComponentRO<UnitSubordinate>(evt.Unit).Commander
                              : Entity.Null;
                if (commander.IsNull || !repo.IsAlive(commander) || !IsCommander(repo, commander)) continue;
                if (gateOnAuthority && (!repo.HasComponent<BehaviorState>(commander) || !repo.HasAuthority<BehaviorState>(commander))) continue;
                Publish(repo, commander, SensorChange.SquadUnderFire);
            }
        }

        /// <summary>
        /// ⭐ <c>CE-7029</c> (City Battle §11 R-1d) — a MEMBER's <c>AirThreat</c> edge of last frame is his squad's too: re-published on his commander
        /// (the same kind — the commander has no body to sense a drone itself), once per commander per frame, so the squad's standing orders shelter
        /// the men (a man under command does not shelter on his own, R-2062). A member aboard a vehicle is skipped: the vehicle shelters.
        /// <paramref name="gateOnAuthority"/> as <see cref="UnderFire"/>. No allocation (a stack list of the told commanders).
        /// </summary>
        public static void AirThreat(EntityRepository repo, bool gateOnAuthority)
        {
            System.Span<Entity> told = stackalloc Entity[16];
            int n = 0;
            foreach (var evt in repo.ReadEvents<SensorChangedEvent>())
            {
                if (evt.What != SensorChange.AirThreat || !repo.IsAlive(evt.Unit) || !repo.HasComponent<UnitSubordinate>(evt.Unit)) continue;
                if (repo.IsComponentTypeRegistered<IsEmbarkedTag>() && repo.HasComponent<IsEmbarkedTag>(evt.Unit)) continue;
                var commander = repo.GetComponentRO<UnitSubordinate>(evt.Unit).Commander;
                if (commander.IsNull || !repo.IsAlive(commander) || !IsCommander(repo, commander)) continue;
                if (gateOnAuthority && (!repo.HasComponent<BehaviorState>(commander) || !repo.HasAuthority<BehaviorState>(commander))) continue;
                bool already = false;
                for (int k = 0; k < n; k++) if (told[k] == commander) { already = true; break; }
                if (already) continue;
                if (n < told.Length) told[n++] = commander;
                Publish(repo, commander, SensorChange.AirThreat);
            }
        }

        /// <summary>⭐ <c>CE-1056</c> — <see cref="SensorChange.SquadUnderFire"/> once on the commander of each member <paramref name="carrier"/>
        /// carries (a squad riding in it is under fire with it).</summary>
        private static void CarriedUnderFire(EntityRepository repo, Entity carrier, bool gateOnAuthority)
        {
            ref readonly var buffer = ref repo.GetComponentRO<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(carrier);
            System.Span<Entity> told = stackalloc Entity[Fdp.Toolkit.Behavior.Components.PassengerBuffer.Capacity];
            int n = 0;
            for (int i = 0; i < Fdp.Toolkit.Behavior.Components.PassengerBuffer.Capacity; i++)   // ⭐ CE-2151 B-b — every seat
            {
                var passenger = buffer.Passengers[i];
                if (passenger.IsNull || !repo.IsAlive(passenger) || !repo.HasComponent<UnitSubordinate>(passenger)) continue;
                var commander = repo.GetComponentRO<UnitSubordinate>(passenger).Commander;
                if (commander.IsNull || !repo.IsAlive(commander) || !IsCommander(repo, commander)) continue;
                if (gateOnAuthority && (!repo.HasComponent<BehaviorState>(commander) || !repo.HasAuthority<BehaviorState>(commander))) continue;
                bool already = false;
                for (int k = 0; k < n; k++) if (told[k] == commander) { already = true; break; }
                if (already) continue;
                told[n++] = commander;
                Publish(repo, commander, SensorChange.SquadUnderFire);
            }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2125</c> (§7.2 L1–L3) — the leader soldier fell ⇒ the next man takes over: the first live <c>TeamLeader</c>, else
        /// the first live member, in roster order, becomes <c>SquadLeader</c> (CGF-local — only CGF reads it); the commander goes
        /// SILENT for its unit type's <see cref="UnitEntity.CommandDisruptionSeconds"/> (6 s without a type); and
        /// <see cref="SensorChange.SquadLeaderDown"/> is published on it. A squad that never had a designated leader has none to lose.
        /// </summary>
        /// <summary>The <c>EntityInfo</c> descriptor ordinal (1) — the one that carries a man's designation.</summary>
        private const long EntityInfoDescriptorOrdinal = 1L;

        public static void Succession(EntityRepository repo, Entity commander, double now)
        {
            if (!repo.IsComponentTypeRegistered<SquadLeadership>()) return;
            ref var roster = ref repo.GetComponentRW<UnitRoster>(commander);
            if (!repo.HasComponent<SquadLeadership>(commander))
            {
                int first = Designated(repo, in roster, TacticalDesignation.SquadLeader);
                repo.AddComponent(commander, new SquadLeadership { Leader = first < 0 ? Entity.Null : roster.SubordinateEntities[first] });
                return;
            }
            ref var leadership = ref repo.GetComponentRW<SquadLeadership>(commander);
            if (leadership.Leader.IsNull)
            {
                int first = Designated(repo, in roster, TacticalDesignation.SquadLeader);
                if (first >= 0) leadership.Leader = roster.SubordinateEntities[first];
                return;
            }
            // ⭐ CE-2152 C-c (R-2012 K6) — a DOWN leader hands over like a dead one: he cannot lead from the ground.
            if (Fdp.Toolkit.Combat.Injury.IsInTheFight(repo, leadership.Leader)) return;

            int next = Designated(repo, in roster, TacticalDesignation.TeamLeader);
            if (next < 0) next = FirstLive(repo, in roster);
            if (next < 0) { leadership.Leader = Entity.Null; return; }   // nobody left to lead
            var successor = roster.SubordinateEntities[next];
            roster.TacticalDesignations[next] = (ushort)TacticalDesignation.SquadLeader;
            if (repo.HasComponent<UnitSubordinate>(successor))
            {
                repo.GetComponentRW<UnitSubordinate>(successor).Designation = TacticalDesignation.SquadLeader;
                // ⭐ CE-3263 (behaviors' sectors note ⑤) — the new designation reaches the other nodes on his EntityInfo (descriptor 1); their
                //   assign updates the roster entry in place (UnitHierarchySystem's duplicate guard), never a second entry
                Fdp.Toolkit.Replication.Utilities.SmartEgressUtil.MarkDirty(repo, successor, EntityInfoDescriptorOrdinal);
            }
            leadership.Leader = successor;
            float lull = repo.HasComponent<UnitEntity>(commander) ? repo.GetComponentRO<UnitEntity>(commander).CommandDisruptionSeconds : 6f;
            leadership.SilentUntil = (SimInstant)(now + (lull > 0f ? lull : 6f));
            Publish(repo, commander, SensorChange.SquadLeaderDown);
        }

        /// <summary>
        /// ⭐ <c>CE-2152</c> C-c (R-2012 K1, Squad Tactics §7.5) — publish <see cref="SensorChange.SquadMemberDown"/> on
        /// <paramref name="commander"/> once for each member that is DOWN (incapacitated: alive, bleeding, out of the fight), with the man
        /// as <see cref="SensorChangedEvent.Target"/>. Members never hear squad edges — the commander decides who goes (§7.5.1).
        /// Remembered in <see cref="SquadLeadership.DownReported"/>; a squad with no leadership record (an unregistered type) has none.
        /// </summary>
        public static void MemberDown(EntityRepository repo, Entity commander)
        {
            if (!repo.IsComponentTypeRegistered<SquadLeadership>() || !repo.HasComponent<SquadLeadership>(commander)) return;
            ref readonly var roster = ref repo.GetComponentRO<UnitRoster>(commander);
            ref var leadership = ref repo.GetComponentRW<SquadLeadership>(commander);
            for (int i = 0; i < roster.Count && i < 16; i++)
            {
                ushort bit = (ushort)(1 << i);
                if ((leadership.DownReported & bit) != 0) continue;
                var m = roster.SubordinateEntities[i];
                if (m.IsNull || !Fdp.Toolkit.Combat.Injury.IsIncapacitated(repo, m)) continue;
                leadership.DownReported |= bit;
                repo.Bus.Publish(new SensorChangedEvent { Unit = commander, What = SensorChange.SquadMemberDown, Target = m });
            }
        }

        /// <summary>The first LIVE member carrying <paramref name="designation"/>, in roster order; −1 when none.</summary>
        private static int Designated(EntityRepository repo, in UnitRoster roster, TacticalDesignation designation)
        {
            for (int i = 0; i < roster.Count; i++)
            {
                var m = roster.SubordinateEntities[i];
                var d = SquadRoles.Of(repo, in roster, i);   // ⭐ CE-2281 — the one role reader
                if (d == designation && Fdp.Toolkit.Combat.Injury.IsInTheFight(repo, m)) return i;
            }
            return -1;
        }

        /// <summary>The first member in the fight, in roster order — ⭐ <c>CE-2152</c> R-e: passing over a <c>Medic</c> while anyone else can
        /// lead (📐 measured live, <c>ua-casualty-care-leader</c>: the Medic, second in the roster, took command, and a leader is never the
        /// one sent for a casualty, so a rifleman went instead). A Medic still leads when nobody else is left.</summary>
        private static int FirstLive(EntityRepository repo, in UnitRoster roster)
        {
            int medic = -1;
            for (int i = 0; i < roster.Count; i++)
            {
                var m = roster.SubordinateEntities[i];
                if (!Fdp.Toolkit.Combat.Injury.IsInTheFight(repo, m)) continue;
                var d = SquadRoles.Of(repo, in roster, i);   // ⭐ CE-2281 — the one role reader
                if (d != TacticalDesignation.Medic) return i;
                if (medic < 0) medic = i;
            }
            return medic;
        }

        private static bool IsCommander(EntityRepository repo, Entity e)
            => repo.HasComponent<SquadCognitiveState>(e) && repo.HasComponent<UnitRoster>(e);

        private static void Publish(EntityRepository repo, Entity commander, SensorChange what)
            => repo.Bus.Publish(new SensorChangedEvent { Unit = commander, What = what });
    }
}
