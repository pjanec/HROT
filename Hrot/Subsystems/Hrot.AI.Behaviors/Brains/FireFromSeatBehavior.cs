using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Perception;
using Fdp.Toolkit.Perception.Components;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-3454</c> (📄 docs/designs/vehicle-tactics/DESIGN_Motorcycle.md PF-3: "the passenger's own weapon brain decides to fire") —
    /// <c>FireFromSeat</c>, the reaction of a man in an open FIRING seat (<see cref="Embarkation.IsFiringSeat"/>: the pillion, a mounted
    /// archer, a pickup-bed rifleman): he fires at the enemy he sees INSIDE his seat's arc, from the seat — no cover search, no move (the
    /// vehicle's driver decides where they go). The weapon path still bounds every shot: the arc, the ROE, the stopped-only rider seat
    /// (<c>AimAndFireExecutor.SeatHold</c> / <c>HoldOf</c>). Ends (Success) after <see cref="QuietSeconds"/> with no enemy seen in the arc,
    /// so the SOP's idle resumes. 📐 Before: the SOP's "Aboard → the vehicle decides" row stood every passenger aside — the war-horse rider
    /// held two targets in memory for 45 s and never fired (<c>ua-animal-horse-rider</c>); the swarm-raid pillions never fired.
    /// </summary>
    public static class FireFromSeatBehavior
    {
        /// <summary>Seconds with no enemy seen in the arc before the reaction ends.</summary>
        public const float QuietSeconds = 3f;
        /// <summary>Seconds between shots (the AimAndFire executor's cooldown) — the posture's own number.</summary>
        public const float CooldownSeconds = 1f;
        /// <summary>⭐ R-2136 — the farthest he opens fire ON HIS OWN (m): a target of opportunity at close range — from a moving vehicle his spread doubles
        /// (PF-2), so farther out the vehicle's play decides (a drive-by orders the burst at the pass). 📐 Unbounded, the drive-by's pillion fired at the
        /// post from the start line (~170 m, the bike still waiting) and the swarm raid's from the approach; at 100 m the drive-by's pillion, his ordered
        /// target down, took on the second sentry ~70 m off the road, lost the duel and the bike never escaped. A tuning value, set against
        /// <c>ua-animal-horse-rider</c> (targets 25 m off the line), <c>ua-moto-swarm-raid</c> (the bikes close to 30 m) and <c>ua-moto-drive-by</c>.</summary>
        public const float OwnInitiativeRangeM = 60f;

        [StructLayout(LayoutKind.Sequential)]
        public struct FireFromSeatState
        {
            public EngageState Fire;
            /// <summary>When an enemy was last seen in the arc (sim s).</summary>
            public SimInstant LastSeen;
            /// <summary>⭐ CE-13148 — a man STANDING aboard: down until, then up at least until; and, once crouched he saw nobody, whether the side is above his crouched eyes (1: he stands to look; 2: it is not — he stays crouched; 0: not yet asked, CE-2612).</summary>
            public SimInstant DownUntil, UpUntil;
            public byte Tall;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct FireFromSeatBlackboard
        {
            public EngageParams Engage;
            public FireFromSeatState State;
        }

        /// <summary>No params (CE-2132): a payload with fields is refused.</summary>
        [BehaviorResolver(BehaviorNames.FireFromSeat)]
        public static unsafe void Resolve(string json, byte* memory, int capacity, EntityRepository world, Entity self)
            => BehaviorParams.RequireNoStoredFields(json, BehaviorNames.FireFromSeat, typeof(NoParams).FullName!);

        [Behavior(BehaviorNames.FireFromSeat, Classes = new[] { "Infantry", "SecurityForce" } /* CE-6558 */, Params = typeof(NoParams), Categories = BehaviorCategory.AllMilitary,
            Description = "From a firing seat, fires at an enemy it sees inside the seat's arc.")]
        [BTreeDefinition(BehaviorNames.FireFromSeat, Curated = true, Group = "Library/Combat", ParamsType = typeof(FireFromSeatBlackboard))]
        public static BTreeBuilder<FireFromSeatBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<FireFromSeatBlackboard, BTreeContext>()
                .StatefulAction(bb => bb.Engage, bb => bb.State, Run);

        /// <summary>One tick: the target in the arc (kept while it qualifies), fired at; Success once quiet. Failure off a firing seat.</summary>
        [SharedAiAction]
        public static NodeStatus Run(ref EngageParams p, ref FireFromSeatState ws, Entity self, EntityRepository world)
        {
            bool onDeck = StandsAboard(self, world);
            if (!onDeck && !OnFiringSeat(self, world) && GunOf(self, world).IsNull) { PostureNodes.StopFiring(world, self, ref ws.Fire); return NodeStatus.Failure; }
            double now = world.SimulationTime > 0 ? world.SimulationTime : 1e-6;
            if (ws.LastSeen <= 0) ws.LastSeen = (SimInstant)now;
            var target = TargetInArc(self, world, ws.Fire.Threat);
            if (onDeck && !Up(ref ws, self, world, now, !target.IsNull)) { PostureNodes.StopFiring(world, self, ref ws.Fire); return NodeStatus.Running; }
            if (target.IsNull)
            {
                PostureNodes.StopFiring(world, self, ref ws.Fire);
                return now - ws.LastSeen >= QuietSeconds ? NodeStatus.Success : NodeStatus.Running;
            }
            ws.LastSeen = (SimInstant)now;
            return PostureNodes.Fire(world, self, ref ws.Fire, CooldownSeconds, 0, target) ? NodeStatus.Running : NodeStatus.Failure;
        }

        /// <summary>⭐ CE-13148 — how long (s) a man on a deck keeps his head down when rounds come close, how long he then stays up at the least, and how long he looks over the side crouched before he
        /// stands to look.</summary>
        public const float DuckSeconds = 2f, UpSeconds = 3f, LookSeconds = 2f;

        /// <summary>
        /// ⭐⭐ <c>CE-13148</c> (📄 docs/designs/naval/DESIGN_Fighting_Aboard.md §11e K) — a man standing on a deck or in a cabin has no other cover than the side he stands behind, and nowhere to go: he fights
        /// CROUCHED behind it (standing only when it is too high to see over), drops flat when rounds come close, and comes up again — never for good. True while he is up. 📐 Before, the fight-from-cover
        /// reaction laid him flat behind the 0.6 m gunwale, from where he saw nothing and never fired again.
        /// </summary>
        private static bool Up(ref FireFromSeatState ws, Entity self, EntityRepository world, double now, bool sees)
        {
            if (now >= ws.UpUntil && now >= ws.DownUntil
                && (RecentSensesOf.Within(world, self, Fdp.Toolkit.Perception.Events.SensorChange.NearMiss, 0.5f) || RecentSensesOf.Within(world, self, Fdp.Toolkit.Perception.Events.SensorChange.Hit, 0.5f)))
            {
                ws.DownUntil = (SimInstant)(now + DuckSeconds * (1f + 0.5f * HitModel.Sequence((uint)self.Index + (uint)(now * 2d))));   // 1–3 s, not all of them together
                ws.UpUntil = (SimInstant)(ws.DownUntil + UpSeconds);
            }
            bool down = now < ws.DownUntil;
            // ⭐ crouched he sees nobody: he stands to look ONLY when the side in front of him is higher than his crouched eyes (a landing craft's well).
            // ⛔ CE-2612 — "sees nobody" alone also means "the enemy is beyond my reach" (a gunboat duel at 400–500 m): he then stood up for good under fire.
            if (!sees && !down && ws.Tall == 0 && now - ws.LastSeen > LookSeconds) ws.Tall = SideAboveCrouchedEyes(world, self) ? (byte)1 : (byte)2;
            Hrot.MuscleCharacter.Animation.Stance.StanceRequest.Set(world, self, down ? Fdp.Toolkit.Tkb.Domain.StanceId.Prone : ws.Tall == 1 ? Fdp.Toolkit.Tkb.Domain.StanceId.Standing : Fdp.Toolkit.Tkb.Domain.StanceId.Crouched, 0.3f);
            return !down;
        }

        /// <summary>How far ahead of a man aboard the side he looks over is sought (m): a deck's gunwale or a well's wall is at arm's length.</summary>
        public const float SideLookMetres = 1.5f;

        /// <summary>⭐ <c>CE-2612</c> — the side in front of him (along his facing, <see cref="SideLookMetres"/>) blocks his CROUCHED eyes and not his standing ones:
        /// a landing craft's well, a bus's window. ⛔ Not a 0.6 m gunwale, not the pilot house (it blocks standing too). No world query ⇒ false (he stays crouched).</summary>
        public static bool SideAboveCrouchedEyes(EntityRepository world, Entity self)
        {
            if (!world.HasComponent<SimTransform>(self)) return false;
            var query = Fdp.Toolkit.World.WorldQuery.Of(world);
            if (query == null) return false;
            ref readonly var t = ref world.GetComponentRO<SimTransform>(self);
            var ahead = Vector3.Transform(Vector3.UnitX, t.Rotation);
            ahead.Z = 0f;
            if (ahead.LengthSquared() < 1e-6f) return false;
            ahead = Vector3.Normalize(ahead) * SideLookMetres;
            var low = t.Position + new Vector3(0f, 0f, Fdp.Toolkit.Perception.LineOfSight.TerrainWorldLosStrategy.EyeHeightFor(world, self, Fdp.Toolkit.Tkb.Domain.StanceId.Crouched));
            var high = t.Position + new Vector3(0f, 0f, Fdp.Toolkit.Perception.LineOfSight.TerrainWorldLosStrategy.EyeHeightFor(world, self, Fdp.Toolkit.Tkb.Domain.StanceId.Standing));
            return query.SightBlocked(low, low + ahead) && !query.SightBlocked(high, high + ahead);
        }

        /// <summary>He STANDS on a vehicle's deck or in its cabin (not in a seat).</summary>
        [SharedAiCondition]
        public static bool StandsAboard(Entity self, EntityRepository world)
            => world.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.Aboard>() && world.HasComponent<Fdp.Toolkit.Terrain.Aboard>(self) && !Aboard(self, world);

        /// <summary>⭐ CE-13148 — nobody gave him anything to do: no task, or what runs is a REACTION (an SOP's own answer — a man already firing from the deck, or lying in fight-from-cover, keeps this row).</summary>
        [SharedAiCondition]
        public static bool NoTaskButAReaction(Entity self, EntityRepository world)
            => CoverFightConditions.NoTask(self, world)
               || (world.HasComponent<BehaviorState>(self) && world.GetComponentRO<BehaviorState>(self).Urgency != ReactionUrgency.NotAReaction);

        /// <summary>⭐ CE-13148 — the SOP row of a man standing aboard: he sees an enemy in reach, or rounds came close, struck him, or an enemy was noticed within 3 s.</summary>
        [SharedAiCondition]
        public static bool FightFromDeck(Entity self, EntityRepository world)
            => StandsAboard(self, world) && (!TargetInArc(self, world, Entity.Null).IsNull
                                             || RecentSensesOf.Within(world, self, Fdp.Toolkit.Perception.Events.SensorChange.NearMiss, 3f) || RecentSensesOf.Within(world, self, Fdp.Toolkit.Perception.Events.SensorChange.Hit, 3f)
                                             || RecentSensesOf.Within(world, self, Fdp.Toolkit.Perception.Events.SensorChange.FirstThreat, 3f));   // heard, not seen yet: he comes to the side and looks

        /// <summary>Leaving the reaction (an order, the SOP's gate): the weapon it aimed stops.</summary>
        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.FireFromSeatBehavior.Run")]
        public static void Deactivate_Run(ref EngageParams p, ref FireFromSeatState ws, Entity self, EntityRepository world)
        {
            PostureNodes.StopFiring(world, self, ref ws.Fire);
            ws = default;
        }

        /// <summary>⭐ CE-13148 — the farthest a gunner opens fire with his own station's gun (m), and the share of the gun's range he uses: past it a burst from a moving boat hits nothing (Fighting_Aboard §7).</summary>
        public const float GunnerRangeM = 1000f, GunnerRangeShare = 0.8f;
        /// <summary>⭐ CE-13148 — the farthest a rifleman standing on a deck opens fire on his own (m): a man's eyes reach 500 m, his rifle about as far.</summary>
        public const float DeckRangeM = 450f;

        /// <summary>⭐⭐ <c>CE-13148</c> (📄 docs/designs/naval/DESIGN_Fighting_Aboard.md §11e G) — the station gun this man fires FOR HIMSELF (<c>SeatDto.GunnerFires</c>: a gunboat's mounts), or null: aboard, his
        /// own weapon hand taken by the crew seat, and the weapon systems he controls name one that may fire. ⚠ Reads his host's stations: ask only once an enemy is in his memory (see
        /// <see cref="OnFiringSeat"/>'s spawn-frame note). 0 B.</summary>
        public static Entity GunOf(Entity self, EntityRepository world)
        {
            if (!world.IsComponentTypeRegistered<IsEmbarkedTag>() || !world.HasComponent<IsEmbarkedTag>(self)
                || WeaponSystems.IsWeaponSystem(world, world.GetComponentRO<IsEmbarkedTag>(self).VehicleEntity) || !WeaponSystems.OperatesAStation(world, self)) return Entity.Null;
            System.Span<Entity> guns = stackalloc Entity[WeaponSystems.MaxControlled];
            int n = WeaponSystems.Controlled(world, self, guns);
            for (int k = 0; k < n; k++) if (WeaponSystems.CanFire(world, guns[k])) return guns[k];
            return Entity.Null;
        }

        /// <summary>He sits aboard in a FIRING seat (PF-1) — not a closed hull's passenger, not a weapon's gunner. ⭐ Read from HIS OWN state: boarding
        /// strips <c>CanShoot</c> everywhere but a firing seat or a weapon's gunner seat (<see cref="Embarkation.StrippedOn"/>), so a man aboard who
        /// can still shoot sits in one of those two; the weapon's gunner keeps his own rows (CE-4035 G-11). 📐 Reading the host's stations here
        /// threw under <c>HROT_READ_CHECK=1</c> on the spawn frame (the host is not yet in the tick-start view) — every scenario with a rider.</summary>
        [SharedAiCondition]
        public static bool OnFiringSeat(Entity self, EntityRepository world)
        {
            if (!world.IsComponentTypeRegistered<IsEmbarkedTag>() || !world.HasComponent<IsEmbarkedTag>(self)) return false;
            if (!world.HasComponent<ActorCapabilityState>(self)
                || (world.GetComponentRO<ActorCapabilityState>(self).Capabilities & ActorCapabilities.CanShoot) == 0) return false;
            return !WeaponSystems.IsWeaponSystem(world, world.GetComponentRO<IsEmbarkedTag>(self).VehicleEntity);
        }

        /// <summary>The SOP row's condition: on a firing seat AND an enemy seen (within 1 s) inside the seat's arc — and NOT the rider's seat that fires
        /// only stopped (PF-3 / PF-4: "the rider only drives"; 📐 the drive-by's rider engaged a sentry after the pass, drew its fire, the pillion was hit
        /// and the escape failed). ⚠ The host's stations are read only once an enemy qualifies — never on the spawn frame.</summary>
        [SharedAiCondition]
        public static bool EnemyInArc(Entity self, EntityRepository world)
            => Aboard(self, world) && !TargetInArc(self, world, Entity.Null).IsNull && (OnFiringSeat(self, world) ? !Embarkation.FiresStoppedOnly(world, self) : !GunOf(self, world).IsNull);

        private static bool Aboard(Entity self, EntityRepository world) => world.IsComponentTypeRegistered<IsEmbarkedTag>() && world.HasComponent<IsEmbarkedTag>(self);

        /// <summary>
        /// The enemy to fire at: <paramref name="current"/> while it still qualifies (no flip-flop), else the first qualifying memory slot
        /// (slots are score-ordered). Qualifies: identified, SEEN within <see cref="CoverFightConditions.InSightTicks"/>, alive, in the fight,
        /// hostile, his sector allows it, and — where his memory places it — within <see cref="OwnInitiativeRangeM"/> and inside his seat's arc. ⭐ Reads only his own memory and the
        /// seat's arc (his host's stations and transform, last tick). No allocation.
        /// </summary>
        public static unsafe Entity TargetInArc(Entity self, EntityRepository world, Entity current)
        {
            if (OnFiringSeat(self, world)) return Pick(self, self, world, current, self, OwnInitiativeRangeM);
            if (StandsAboard(self, world)) return Pick(self, self, world, current, Entity.Null, DeckRangeM);   // his own rifle, all round
            // ⭐⭐ CE-13148 (Fighting_Aboard §11e G) — a gunner at his own station: what HE sees, then what the BOAT's lookout sees (its own sensor reaches 2.5 km, a man's eyes 500 m — the crew calls targets to
            //   its guns); each gunner takes the first in HIS arc, so two guns fight two enemies
            var gun = GunOf(self, world);
            if (gun.IsNull) return Entity.Null;
            float reach = System.MathF.Min(GunnerRangeM, GunnerRangeShare * (CombatTkb.MountOf(world, gun, 0)?.Range ?? 0f));
            var own = Pick(self, self, world, current, gun, reach);
            if (!own.IsNull && own.Equals(current)) return own;
            var called = Pick(self, world.GetComponentRO<IsEmbarkedTag>(self).VehicleEntity, world, current, gun, reach);
            return !called.IsNull && called.Equals(current) ? called : own.IsNull ? called : own;
        }

        /// <summary>The first enemy in <paramref name="who"/>'s memory that <paramref name="self"/> may fire at with <paramref name="arcOf"/> (himself in a firing seat, his station's gun) within <paramref name="reach"/>.</summary>
        private static unsafe Entity Pick(Entity self, Entity who, EntityRepository world, Entity current, Entity arcOf, float reach)
        {
            if (!world.IsComponentTypeRegistered<TargetMemory>() || !world.IsAlive(who) || !world.HasComponent<TargetMemory>(who)) return Entity.Null;
            ref readonly var mem = ref world.GetComponentRO<TargetMemory>(who);
            uint now = PerceptionClock.Now(world);
            Entity first = Entity.Null;
            bool placed = world.HasComponent<SimTransform>(self);
            var at = placed ? (Vector3)world.GetComponentRO<SimTransform>(self).Position : default;
            for (int i = 0; i < mem.Count && i < PerceptionConstants.MaxTrackedTargets; i++)
            {
                if (mem.EntityIds[i] <= 0 || TargetMemory.IsAnonymous(in mem, i)) continue;
                if ((mem.Modalities[i] & (byte)SensorModality.Visual) == 0) continue;
                if (mem.LastSeenTick[i] <= now && now - mem.LastSeenTick[i] > CoverFightConditions.InSightTicks) continue;
                var e = new Entity((ulong)mem.EntityIds[i]);
                if (!world.IsAlive(e) || !Injury.IsInTheFight(world, e) || !KillZone.Hostile(world, self, e)) continue;
                if (!EngagementAreas.Allows(world, self, e)) continue;
                var where = new Vector3(mem.PositionsX[i], mem.PositionsY[i], mem.PositionsZ[i]);
                if (placed && Vector3.DistanceSquared(at, where) > reach * reach) continue;   // R-2136 — on his own initiative, close range only
                if (!arcOf.IsNull && !WeaponSystems.InStationArc(world, arcOf, where)) continue;
                if (e.Equals(current)) return e;
                if (first.IsNull) first = e;
            }
            return first;
        }
    }
}
