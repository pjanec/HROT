using System.Numerics;
using Fbt;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Diagnostics;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Navigation.Executors;
using Fbt.Kernel;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Perception.Components;
using Fdp.Toolkit.Perception.Events;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.MuscleCharacter.Animation.Components;
using Hrot.MuscleCharacter.Animation.Stance;

namespace Hrot.AI.Behaviors.Brains
{

    /// <summary>⭐ <c>AQ88</c> B (R-265) — the ONE rule for the body a moving unit holds: <i>"run in slightly crouched pose whenever
    /// they feel threatened or are just cautious"</i>. The crouch also halves the top speed (<see cref="StanceSpeed"/>).</summary>
    public static class TacticalGait
    {
        /// <summary>How long a hit or a near miss keeps a unit threatened after it stops remembering anyone (s).</summary>
        public const double ShotAtSeconds = 10.0;

        /// <summary>The blend into the moving stance (s).</summary>
        public const float BlendSeconds = 0.3f;

        /// <summary>⭐ <c>CE-8328</c> — how far a squad-mate's contact still puts a man in contact (m): small-arms effective range, a rifle's
        /// area-fire reach (ATP 3-21.8 / FM 3-21.8: effective range of a rifleman against an area target ≈ 300 m). A contact beyond it is a
        /// report, not a fight he is in.</summary>
        public const float SquadContactMetres = 300f;

        /// <summary>Threatened = the unit remembers a live contact (seen or heard), or was hit / near-missed within
        /// <see cref="ShotAtSeconds"/>, or ⭐ <c>CE-8328</c> his SQUAD is in contact (<see cref="SquadInContact"/>): contact is a UNIT state — every
        /// member moves by rushes (ATP 3-21.8; Squad Tactics §7.6), also the man whose own memory is empty. Reuses the memory, <see cref="RecentSenses"/>
        /// and the squad's pool; adds no state.</summary>
        public static unsafe bool Threatened(EntityRepository world, Entity self)
        {
            if (RecentSensesOf.Within(world, self, SensorChange.NearMiss, ShotAtSeconds)) return true;
            // ⭐⭐ CE-13464 — a HIT is any drop in his health (ThreatEvaluationSystem), a BITE included: hurt while an animal he knows is at his side, with
            //   no round near him, he was bitten, not shot — no rushes for that. 📐 lc-showcase-dog-attack (a probe in this test): the bitten officer was
            //   "threatened" by the Hit alone from 111.8 s and lay prone at 120.5 s. A real shooter he knows still counts (the memory, below)
            if (RecentSensesOf.Within(world, self, SensorChange.Hit, ShotAtSeconds) && !BittenBy(world, self)) return true;
            // ⭐⭐ CE-13435 — a NEUTRAL man (a paramedic, a civilian) is nobody's enemy and has none: the men he knows are no threat to him —
            //   only being shot at (above) or hearing fire (an anonymous contact, below) is. 📐 ir-incident-medics: the ambulance crew (Neutral)
            //   remembered the police (Friendly) and read them as a threat, so every move was a bound — crouched, prone, crouched — on a secured scene.
            bool neutral = world.HasComponent<EntityInfo>(self) && world.GetComponentRO<EntityInfo>(self).ForceId == ForceId.Neutral
                           // ⭐⭐ CE-13492 — a CIVILIAN by his class is one, whatever he has done: a robbery made a carjacker Hostile, and the next footsteps had him crawl to the car (the user, live). Fire still is a threat
                           || Fdp.Toolkit.Combat.Armament.IsCivilianClass(world.GetDisType(self));
            // ⭐⭐ CE-13472 — a POLICEMAN works among people: what he hears and cannot name is the street, not an enemy — only FIRE is a threat, as for the neutral man. An enemy he KNOWS still is (below).
            //   ⛔ Before, the first footsteps he heard had him move by rushes: crouched, prone, crouched, to an arrest, to a fight, to his place beside an accident (the user, live, four showcases)
            bool amongPeople = neutral || Fdp.Toolkit.Combat.Armament.IsSecurityForce(world, self);
            if (world.HasComponent<TargetMemory>(self))
            {
                ref readonly var mem = ref world.GetComponentRO<TargetMemory>(self);
                for (int i = 0; i < mem.Count; i++)
                {
                    // heard — "something about here" is a threat; ⭐ CE-13435 to a NEUTRAL man only FIRE is (a shot, a blast, a flame): the footsteps of
                    //   the crowd round him are not — 📐 ir-incident-medics: every step a medic heard was an anonymous contact, and he bounded again
                    // ⭐ CE-13464 — an animal's growl or alarm is no fire either (the heard class Animal), to anyone
                    if (TargetMemory.IsAnonymous(in mem, i)) { if ((!amongPeople && (SoundSourceClass)mem.SourceClass[i] != SoundSourceClass.Animal) || IsFire(mem.SourceClass[i])) return true; continue; }
                    if (neutral) continue;
                    var e = new Entity((ulong)mem.EntityIds[i]);
                    // in the fight (CE-2120: a corpse is no threat; CE-2318: nor a man down) and ⭐ CE-13435 not NEUTRAL — the ONE enemy test's rule
                    //   (SquadContacts.IsEnemy, CE-2353: a neutral is no enemy; a covert man stays Neutral until he acts)
                    // ⭐⭐ CE-13464 — and NOT AN ANIMAL: a dangerous one is an enemy to everybody (IsNeutral says so, rightly, for engaging it) but it
                    //   cannot SHOOT, so it is no reason to move by rushes — he keeps his distance upright. 📐 lc-showcase-buffalo: the officers bounded
                    //   crouched → prone → running towards a goring buffalo as if under fire (the user, live)
                    if (Injury.IsInTheFight(world, e) && !Fdp.Toolkit.Perception.ThreatDanger.IsNeutral(world, e) && !Fdp.Toolkit.Animals.Animals.IsAnimal(world, e)) return true;
                }
            }
            if (neutral) return false;   // ⭐ CE-13435 — nor his "squad's" contacts (a crew with a commander is not a squad in contact)
            return SquadInContact(world, self);
        }

        /// <summary>⭐ <c>CE-13464</c> — within this of him (m) an animal he remembers is the one that went for him: an attacking animal runs in from its
        /// <c>AttackMetres</c> (6 m, AnimalBehavior), bites and backs off. 📐 lc-showcase-dog-attack: while the Hit was fresh the dog stood 4.0–4.6 m off him.</summary>
        public const float BiteReachMetres = 8f;

        /// <summary>⭐ <c>CE-13464</c> — a live animal he remembers stands within <see cref="BiteReachMetres"/> of him: his wound is its bite. No allocation.</summary>
        private static unsafe bool BittenBy(EntityRepository world, Entity self)
        {
            if (!world.HasComponent<TargetMemory>(self) || !world.HasComponent<SimTransform>(self)) return false;
            var at = world.GetComponentRO<SimTransform>(self).Position;
            ref readonly var mem = ref world.GetComponentRO<TargetMemory>(self);
            for (int i = 0; i < mem.Count; i++)
            {
                if (TargetMemory.IsAnonymous(in mem, i)) continue;
                var e = new Entity((ulong)mem.EntityIds[i]);
                if (!Fdp.Toolkit.Animals.Animals.IsAnimal(world, e) || !world.HasComponent<SimTransform>(e)) continue;
                var p = world.GetComponentRO<SimTransform>(e).Position;
                float dx = p.X - at.X, dy = p.Y - at.Y;
                if (dx * dx + dy * dy <= BiteReachMetres * BiteReachMetres) return true;
            }
            return false;
        }

        /// <summary>⭐ <c>CE-13435</c> — the heard classes that are FIRE: small arms, a heavy weapon, an explosion, a flamethrower.</summary>
        private static bool IsFire(byte sourceClass) => (SoundSourceClass)sourceClass is SoundSourceClass.SmallArms or SoundSourceClass.HeavyWeapon
                                                          or SoundSourceClass.Explosion or SoundSourceClass.Flame;

        /// <summary>⭐ <c>CE-8328</c> — his commander's squad pool holds an ENEMY (<see cref="Fdp.Toolkit.Squad.SquadContacts.IsEnemy"/>: alive, in the
        /// fight, not neutral; a heard one counts) within <see cref="SquadContactMetres"/> of him. 📐 The pool is rebuilt from the members' own
        /// memories at each merge, so a contact nobody remembers any more is already gone — its freshness rule is the memory's. No allocation.</summary>
        private static bool SquadInContact(EntityRepository world, Entity self)
        {
            if (!world.IsComponentTypeRegistered<Fdp.Core.CommandHierarchy.UnitSubordinate>() || !world.HasComponent<Fdp.Core.CommandHierarchy.UnitSubordinate>(self)) return false;
            var commander = world.GetComponentRO<Fdp.Core.CommandHierarchy.UnitSubordinate>(self).Commander;
            if (commander.IsNull || !world.IsAlive(commander) || !world.HasComponent<Fdp.Toolkit.Squad.SquadCognitiveState>(commander)) return false;
            ref readonly var pool = ref world.GetComponentRO<Fdp.Toolkit.Squad.SquadCognitiveState>(commander).Contacts;
            if (pool.Count == 0) return false;
            bool placed = world.HasComponent<SimTransform>(self);
            var at = placed ? world.GetComponentRO<SimTransform>(self).Position : default;
            var span = Fdp.Toolkit.Squad.SquadContacts.Slots(in pool);
            for (int i = 0; i < pool.Count && i < span.Length; i++)
            {
                ref readonly var c = ref span[i];
                if (!Fdp.Toolkit.Squad.SquadContacts.IsEnemy(world, in c)) continue;
                if (c.EntityId > 0 && Fdp.Toolkit.Animals.Animals.IsAnimal(world, new Entity((ulong)c.EntityId))) continue;   // ⭐ CE-13464 — an animal cannot shoot
                if (placed)
                {
                    float dx = c.PositionX - at.X, dy = c.PositionY - at.Y;
                    if (dx * dx + dy * dy > SquadContactMetres * SquadContactMetres) continue;
                }
                return true;
            }
            return false;
        }

        /// <summary>The stance <paramref name="gait"/> asks for, or null for <see cref="MoveGait.Keep"/>.</summary>
        public static StanceId? StanceFor(EntityRepository world, Entity self, MoveGait gait) => gait switch
        {
            MoveGait.Keep     => null,
            MoveGait.Upright  => StanceId.Standing,
            MoveGait.Crouched => StanceId.Crouched,
            _                 => Threatened(world, self) ? StanceId.Crouched : StanceId.Standing,
        };
    }

    /// <summary>⭐ <c>CE-13472</c> — on his feet: what a man with his hands up, in cuffs or at his post in the street does before anything else. ⛔ Each of them kept the stance he came in — a robber who hid
    /// crouched surrendered crouched.</summary>
    public static class OnHisFeet
    {
        public static void Stand(EntityRepository world, Entity self) => StanceRequest.Set(world, self, StanceId.Standing, TacticalGait.BlendSeconds);
    }

    /// <summary>
    /// ⭐ <c>CE-2092</c> — the ONE way a C# node moves its own unit: a <see cref="NavigationConstants.ActionIdMoveTo"/> on the
    /// unit's <see cref="LocomotionChannel"/>, which <c>MoveToExecutor</c> turns into a pathed move (<c>PathToPoint</c>,
    /// CE-3026). Factored out of <see cref="EqsCombatNodes.Action_MoveToOptimalCover"/> so the tactics nodes do not carry a
    /// second copy of the channel write. 📄 <c>docs/DESIGN_Eqs_Consuming_Behaviours.md</c> §2.1.
    /// </summary>
    public static class LocomotionMoveTo
    {
        /// <summary>Stamps the channel with the unit's running behaviour, so arbitration does not stomp the command.</summary>
        public static void StampOwner(EntityRepository world, Entity self, ref LocomotionChannel channel)
        {
            if (world.HasComponent<BehaviorState>(self))
                channel.BehaviorInstanceId = world.GetComponent<BehaviorState>(self).InstanceId;
        }

        /// <summary>Issues a NEW MoveTo to <paramref name="destination"/> (a new action instance, so the executor re-enters).
        /// False when the unit has no locomotion channel.</summary>
        /// <remarks>⭐ <c>AQ88</c> B (R-265) — <paramref name="gait"/> sets the body the move is made in (<see cref="TacticalGait"/>); a
        /// unit that cannot carry a stance just moves.</remarks>
        /// <remarks>⭐ <c>CE-2167</c> (V5) — <paramref name="reverseAllowed"/>: a vehicle may BACK to the destination (it keeps facing its
        /// way — out of a firing position and back into the hide, Exposure Cycle §4–§5); a person turns and walks as before.</remarks>
        /// <remarks>⭐ <c>CE-2230</c> — <paramref name="onSurface"/>: the destination is a place on the map (x, y), its height the surface's
        /// there (<c>FlagDestinationOnSurface</c>, R-252) — a commander's 2-D slot, not a 3-D point.</remarks>
        /// <remarks>⭐ <c>CE-1250</c> (Brain View BV-12) — <paramref name="source"/>: WHY the unit moves, noted in its brain journal for this
        /// command instance (the dispatcher's <c>MoveStarted</c> entry reads it). ⚠ Not on <c>MoveToParams</c> — that struct is full.</remarks>
        public static unsafe bool Issue(EntityRepository world, Entity self, Vector3 destination, float speed, float arrivalRadius,
                                        MoveGait gait = MoveGait.Tactical, bool reverseAllowed = false, bool onSurface = false,
                                        MoveSource source = MoveSource.SourceUnknown, RoadUse roadUse = RoadUse.Unspecified, uint layerMask = 0, bool indoors = false, bool landing = false, bool dropRun = false,
                                        bool allowReplan = false)
        {
            if (!world.HasComponent<LocomotionChannel>(self)) return false;
            if (TacticalGait.StanceFor(world, self, gait) is StanceId stance)
                StanceRequest.Set(world, self, stance, TacticalGait.BlendSeconds);
            // ⭐ AQ96 A (CE-2319) — a soldier's move under fire goes at least the rush speed (the crouched cap makes it 3 m/s); the asked speed
            //   is the pace out of contact. A person only — a vehicle's move is never re-paced.
            bool threatened = UnderFire.Keeps(gait) && StanceRequest.CanCarry(world, self) && TacticalGait.Threatened(world, self);
            float asked = speed;
            if (threatened) speed = UnderFire.Pace(speed, true);
            ref var channel = ref world.GetComponentRW<LocomotionChannel>(self);
            StampOwner(world, self, ref channel);
            unchecked { channel.ActionInstanceId++; }
            channel.ActiveAction = NavigationConstants.ActionIdMoveTo;
            channel.Status = NodeStatus.Running;
            BrainJournalOf.NoteMoveSource(world, self, channel.ActionInstanceId, source);   // ⭐ CE-1250
            var moveToParams = new MoveToParams
            {
                Destination    = destination,
                ArrivalRadius  = arrivalRadius,
                Speed          = speed,
                ReverseAllowed = reverseAllowed ? (byte)1 : (byte)0,
                // ⭐ CE-9004 — the road use rides the flag bits (a convoy's lead: StronglyPrefer on our route, InTraffic(Priority) to SUMO)
                // ⭐⭐⭐ CE-13394 — `allowReplan` sets bit 0 (`FlagBitAllowReplan`), WITHOUT which the mover can NEVER replan.
                //   📐 MEASURED 2026-12-31: the gate is `allowReplan && ReplanCount < max && !timeBudget` (`NavigationExecutionSystem.cs:556`), and
                //   this line set bit 0 for NOBODY — nothing in production did — so `RequestReplan` ("one implementation for the frustration watchdog
                //   and the door passage system") could never fire for a man: blocked once ⇒ `FailedBlocked` FOR GOOD, `ReplanCount: 0`.
                //   ⚠ The default stays FALSE on purpose: turning it on for every man's move is a separate, wider decision (ship's note to the
                //   coordinator, arm A). ⭐ The deck / ramp path opts in, which is where men were measured jamming.
                Flags          = (byte)(NavigationConstants.WithRoadUse(onSurface ? NavigationConstants.FlagDestinationOnSurface : (byte)0, roadUse)
                                        | (allowReplan ? (byte)(1 << NavigationConstants.FlagBitAllowReplan) : (byte)0)),
                // ⭐ CE-13040 (VT-4, LT-2) — THIS move's layer mask (0 = the mover's own): a move that may climb carries the ClimbModifier — ⛔ never a
                //   per-man default (a man in a trench must not wander out on an ordinary move)
                LayerMask      = layerMask,
                // ⭐ CE-13078 — a drone's move INSIDE buildings: the motion node flies it room to room through open ways (FlyIndoors, CE-13076)
                BackendForce   = indoors ? (byte)NavigationBackend.FlyerIndoors : landing ? (byte)NavigationBackend.AirfieldLanding : dropRun ? (byte)NavigationBackend.AirdropRun : (byte)0,   // ⭐ CE-13142 — landing: a plane's, at the parking spot
            };
            fixed (byte* dst = channel.Params)
            {
                *(MoveToParams*)dst = moveToParams;
            }
            // ⭐ CE-3810 — a move to cover that would keep him up in the fire longer than a rush is crawled
            bool crawl = source == MoveSource.CoverSearch && world.HasComponent<SimTransform>(self)
                         && UnderFire.CrawlsToCover(world, self, FlatMetres(world.GetComponentRO<SimTransform>(self).Position.AsVector3, destination), speed);
            if (crawl) StanceRequest.Set(world, self, StanceId.Prone, UnderFire.DropBlendSeconds);
            // ⭐ AQ96 B / C — the reflex keeps this move honest from here on (the gait, the pace, the drop): UnderFireMoveSystem
            UnderFire.Stamp(world, self, channel.ActionInstanceId, gait, asked, threatened, crawl);
            return true;
        }

        /// <summary>⭐ <c>CE-1250</c> (BV-12) — the source of a move a behaviour makes because it was TOLD to (an advance, an air order): an
        /// operator's task is an <see cref="MoveSource.Order"/>, a superior's is the unit's <see cref="MoveSource.SquadPost"/> when a
        /// commander above gave it, else an <see cref="MoveSource.Order"/> (a mission plan); its own SOP's or a reaction's is unknown here.</summary>
        public static MoveSource OrderSource(EntityRepository world, Entity self)
        {
            if (!world.HasComponent<BehaviorState>(self)) return MoveSource.SourceUnknown;
            return world.GetComponentRO<BehaviorState>(self).Origin switch
            {
                BehaviorOrigin.Operator or BehaviorOrigin.Unmarked => MoveSource.Order,
                BehaviorOrigin.Possession => MoveSource.Operator,
                BehaviorOrigin.Superior => world.IsComponentTypeRegistered<Fdp.Core.CommandHierarchy.UnitSubordinate>()
                                           && world.HasComponent<Fdp.Core.CommandHierarchy.UnitSubordinate>(self)
                                           && !world.GetComponentRO<Fdp.Core.CommandHierarchy.UnitSubordinate>(self).Commander.IsNull
                                               ? MoveSource.SquadPost : MoveSource.Order,
                _ => MoveSource.SourceUnknown,
            };
        }

        private static float FlatMetres(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.X, a.Y), new Vector2(b.X, b.Y));

        /// <summary>⭐ <c>CE-3079</c> H4 — stops the unit's MoveTo, if one is active (a new action instance so the executor lets go).
        /// The ONE stop: <see cref="EqsTacticsNodes"/>, <see cref="PostureNodes"/> and <see cref="DangerAreaNodes"/> route through it.</summary>
        public static void Stop(EntityRepository world, Entity self)
        {
            if (!world.HasComponent<LocomotionChannel>(self)) return;
            ref var loco = ref world.GetComponentRW<LocomotionChannel>(self);
            if (loco.ActiveAction != NavigationConstants.ActionIdMoveTo) return;
            loco.ActiveAction = 0;
            unchecked { loco.ActionInstanceId++; }
        }

        /// <summary>How far (m) past the arrival radius a man may be shoved from the place he reached before he walks to it again.</summary>
        private const float ShovedM = 0.6f;

        /// <summary>
        /// ⭐⭐ <c>CE-16000</c> (📄 docs/designs/naval/DESIGN_Fighting_Aboard.md §11e B) — walk to <paramref name="local"/>, a place in the frame of the vehicle <paramref name="vehicleNetworkId"/>, which moves with
        /// it: ticked until it answers Success (there) or Failure (no way there, the vehicle gone). The walk to one place is issued once; another place issues a new one.
        /// ⚠ The under-fire reflex (AQ96) does not touch this walk: it works on <c>MoveTo</c> only — a man on a deck has no cover to crawl to but the one he walks to.
        /// </summary>
        public static unsafe NodeStatus WalkAboard(EntityRepository world, Entity self, int vehicleNetworkId, Vector3 local, float speed, float arrivalRadius,
                                                   bool toCover = false)
        {
            if (!world.HasComponent<LocomotionChannel>(self)) return NodeStatus.Failure;
            uint owner = world.HasComponent<BehaviorState>(self) ? world.GetComponentRO<BehaviorState>(self).InstanceId : 0u;
            ref readonly var now = ref world.GetComponentRO<LocomotionChannel>(self);
            if (now.ActiveAction == NavigationConstants.ActionIdMoveAboard && now.BehaviorInstanceId == owner)
            {
                MoveAboardParams issued;
                fixed (byte* src = now.Params) issued = *(MoveAboardParams*)src;
                // the same place: how that walk goes — unless he arrived and was shoved off it since (📌 bus-under-fire: three men stood 1.5 m from the door they had once reached, "arrived"): then he walks again
                bool shoved = now.Status == NodeStatus.Success && world.HasComponent<Fdp.Toolkit.Terrain.Aboard>(self)
                              && Vector3.Distance(world.GetComponentRO<Fdp.Toolkit.Terrain.Aboard>(self).Local, local) > arrivalRadius + ShovedM;
                if (issued.VehicleNetworkId == vehicleNetworkId && issued.Local == local && !shoved) return now.Status;
            }
            if (toCover && world.HasComponent<Fdp.Toolkit.Terrain.Aboard>(self))
                // ⭐ CE-3810 — the walk to cover on a moving deck: crouched, or crawled when it is longer than a rush (the same test as on land; the walk
                //   already rides the frame, so the crawl follows it)
                // ⚠ a deck walk is no rush: he keeps his face to the enemy and walks at the strafing pace (📐 nv-deck-cover: 1.8 m/s, not 3)
                StanceRequest.Set(world, self, UnderFire.CrawlsToCover(world, self, FlatMetres(world.GetComponentRO<Fdp.Toolkit.Terrain.Aboard>(self).Local, local), speed,
                                                                       CarKinem.Controllers.ManualMotion.BackAndStrafeFactor)
                    ? StanceId.Prone : StanceId.Crouched, UnderFire.DropBlendSeconds);
            ref var channel = ref world.GetComponentRW<LocomotionChannel>(self);
            channel.BehaviorInstanceId = owner;
            unchecked { channel.ActionInstanceId++; }
            channel.ActiveAction = NavigationConstants.ActionIdMoveAboard;
            channel.Status = NodeStatus.Running;
            fixed (byte* dst = channel.Params)
                *(MoveAboardParams*)dst = new MoveAboardParams { Local = local, VehicleNetworkId = vehicleNetworkId, Speed = speed, ArrivalRadius = arrivalRadius };
            return NodeStatus.Running;
        }

        /// <summary>⭐ CE-3761 — stops the unit's walk aboard, if one is active.</summary>
        public static void StopAboard(EntityRepository world, Entity self)
        {
            if (!world.HasComponent<LocomotionChannel>(self) || world.GetComponentRO<LocomotionChannel>(self).ActiveAction != NavigationConstants.ActionIdMoveAboard) return;
            ref var loco = ref world.GetComponentRW<LocomotionChannel>(self);
            loco.ActiveAction = 0;
            unchecked { loco.ActionInstanceId++; }
        }

        /// <summary>The status of the unit's MoveTo: Running / Success (arrived) / Failure; Failure when no MoveTo is active.</summary>
        public static NodeStatus Status(EntityRepository world, Entity self)
        {
            if (!world.HasComponent<LocomotionChannel>(self)) return NodeStatus.Failure;
            ref readonly var channel = ref world.GetComponentRO<LocomotionChannel>(self);
            return channel.ActiveAction == NavigationConstants.ActionIdMoveTo ? channel.Status : NodeStatus.Failure;
        }
    }
}
