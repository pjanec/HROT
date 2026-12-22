using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Perception;
using Fdp.Toolkit.Perception.Components;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐ <c>CE-2165</c> V8 / <c>CE-2191</c> (Air Ops §7f) — the ONE "an aircraft is about" sense and the ONE aimed fire at it, shared by
    /// <see cref="ShelterFromAirNodes"/> (a vehicle that shelters and shoots back) and <see cref="AirDefenceNodes"/> (a unit that stands
    /// and engages).
    /// </summary>
    public static class AirSense
    {
        /// <summary>A failed fire (out of arc, no weapon for it) is retried after this (s) — not every frame.</summary>
        public const double RetryFireSeconds = 2.0;

        /// <summary>
        /// The newest air contact in memory (<see cref="AirContacts"/>: a flyer by its <c>Locomotion</c>, heard rotors — the sense's own rule):
        /// its position and slot out, and a newer sighting / hearing than <paramref name="airTick"/> moves <paramref name="lastAirAt"/> to
        /// now. Returns the aircraft when it is an identified one (Null for heard rotors, or nothing in the air).
        /// </summary>
        public static unsafe Entity Newest(EntityRepository world, Entity self, double now, ref uint airTick, ref SimInstant lastAirAt,
                                           out Vector3 at, out long slot)
        {
            at = default; slot = 0;
            if (!world.HasComponent<TargetMemory>(self)) return Entity.Null;
            ref readonly var mem = ref world.GetComponentRO<TargetMemory>(self);
            uint newest = 0; int found = -1;
            for (int i = 0; i < mem.Count; i++)
            {
                if (!AirContacts.IsAir(world, in mem, i) || mem.LastSeenTick[i] < newest) continue;
                // ⭐ CE-2191 — a downed aircraft (Health ≤ 0: it falls and rests as a wreck, AT3) is no longer about: nobody shelters from
                //   it or fires at it (rail-found: EngageAircraft kept the ZU-23 on a dead helicopter)
                if (!TargetMemory.IsAnonymous(in mem, i) && !Injury.IsInTheFight(world, new Entity((ulong)mem.EntityIds[i]))) continue;
                newest = mem.LastSeenTick[i];
                found = i;
            }
            if (found < 0) return Entity.Null;
            at = new Vector3(mem.PositionsX[found], mem.PositionsY[found], mem.PositionsZ[found]);
            slot = mem.EntityIds[found];
            if (newest > airTick || airTick == 0) { airTick = newest; lastAirAt = (SimInstant)now; }
            return TargetMemory.IsAnonymous(in mem, found) ? Entity.Null : new Entity((ulong)mem.EntityIds[found]);
        }

        /// <summary>
        /// ⭐ <c>CE-2436</c> AU-7 (A-10b) — may <paramref name="self"/> fire at a drone at <paramref name="droneAt"/>
        /// (<see cref="AirDefenceWeapons.CanEngageDrone"/> at that range)? A unit whose weapons the type does not describe (no mount data)
        /// leaves it to the weapon brain, as before.
        /// </summary>
        public static bool MayFireAtDrone(EntityRepository world, Entity self, Vector3 droneAt)
            => AirDefenceWeapons.MayFireAtDrone(world, self, RangeTo(world, self, droneAt));   // ⭐ CE-2529 — the rule lives in the toolkit

        internal static float RangeTo(EntityRepository world, Entity self, Vector3 at)
            => world.HasComponent<SimTransform>(self) ? Vector3.Distance((Vector3)world.GetComponentRO<SimTransform>(self).Position, at) : 0f;

        /// <summary>
        /// ⭐ <c>CE-4869</c> — may <paramref name="self"/> fire at the aircraft at <paramref name="airAt"/> at all: a real air-defence weapon with a
        /// round left (<see cref="AirDefenceWeapons.CanEngageAir"/>), else only what the drone rule allows at that range (<see cref="MayFireAtDrone"/>:
        /// a shotgun or an MG in range, any small arm inside 50 m — CE-13081, R-4427). 📐 ac-sam-dodge: after his one Stinger the gunner fired ≈47 rifle rounds at
        /// the F-16 passing 120 m up.
        /// </summary>
        public static bool MayFireAtAircraft(EntityRepository world, Entity self, float minElevationDeg, Vector3 airAt)
            => AirDefenceWeapons.MayFireAtAircraft(world, self, minElevationDeg, RangeTo(world, self, airAt));   // ⭐ CE-2529 — the one rule (toolkit)

        /// <summary>Aimed fire at <paramref name="air"/> while it is SEEN — the weapon brain picks the mount (a MANPADS at an aircraft,
        /// the ZU-23, an HMG on a pintle); a failure (out of arc) waits <see cref="RetryFireSeconds"/> before the next try; unseen ⇒ stop.</summary>
        public static void FireAt(EntityRepository world, Entity self, ref EngageState fire, ref SimInstant retryAt, Entity air, double now)
        {
            if (!world.HasComponent<WeaponChannel>(self)) return;
            // ⭐⭐ CE-4699 (user: "build the remaining three too") — the aircraft ALREADY ENGAGED is kept while it is still seen and in the fight:
            //   the newest contact flips between two aircraft seen on the same tick (equal LastSeenTick, memory order by score), and every flip
            //   restarted the aim. 📐 ua-air-defence: the Stinger's 6.33 s aim at the Apache reset to 0.05 every tick from 36 s, never finished,
            //   and the one missile went to the UH-60 — the Apache was never warned.
            if (!fire.Threat.IsNull && !fire.Threat.Equals(air) && Injury.IsInTheFight(world, fire.Threat)
                && FireControlSight.SeesForAnyMount(world, self, fire.Threat))
                air = fire.Threat;
            bool seen = !air.IsNull && FireControlSight.SeesForAnyMount(world, self, air);   // ⭐ CE-4617 (RV-1) — the one fire-control rule
            if (!seen) { PostureNodes.StopFiring(world, self, ref fire); return; }
            ref readonly var channel = ref world.GetComponentRO<WeaponChannel>(self);
            bool mine = !fire.Threat.IsNull && channel.ActiveAction == CombatConstants.ActionIdAimAndFire;
            if (mine && channel.Status == NodeStatus.Failure)
            {
                PostureNodes.StopFiring(world, self, ref fire);
                retryAt = (SimInstant)(now + RetryFireSeconds);
                return;
            }
            if (now < retryAt) return;
            PostureNodes.Fire(world, self, ref fire, 0f, 0, air);
        }
    }

    /// <summary>⭐ <c>CE-2191</c> (Air Ops §7f) — the parameters of <see cref="AirDefenceNodes"/>; a zero means the default.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct EngageAircraftParams
    {
        /// <summary>Done once no air contact has been sensed for this long (s; default 10).</summary>
        public SimDuration ClearSeconds;
        /// <summary>A gun counts as an air-defence gun from this elevation up (degrees; default 80 — the ZU-23-2's 90°, not an M2's 70°).</summary>
        public float MinElevationDeg;
    }

    /// <summary>⭐ <c>CE-2191</c> — the working state of <see cref="AirDefenceNodes.EngageAircraft"/> (scratch, lost on every exit).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct EngageAircraftState
    {
        public uint AirTick;
        public long AirSlot;
        public Vector3 AirAt;
        public SimInstant StartedAt, LastAirAt, RetryFireAt;
        public EngageState Fire;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-2191</c> (📄 docs/designs/air-attack/DESIGN_Air_Operations.md §7f) — AIR DEFENCE on the ground: a unit that carries or
    /// controls an air-defence weapon (<see cref="CanEngageAir(EntityRepository, Entity, float)"/>) and has an aircraft about STANDS and fires at the newest one it SEES
    /// (<see cref="AirSense"/> — the weapon brain picks the launcher or the gun; a MANPADS locks on its aim time while the gunner keeps it in
    /// sight). It never moves. Success once no air contact has been sensed for <c>ClearSeconds</c>.
    /// </summary>
    public static class AirDefenceNodes
    {
        public static readonly EngageAircraftParams Defaults = new() { ClearSeconds = 10f, MinElevationDeg = 80f };

        public static EngageAircraftParams Effective(in EngageAircraftParams a)
        {
            var e = a;
            if (e.ClearSeconds <= 0f) e.ClearSeconds = Defaults.ClearSeconds;
            if (e.MinElevationDeg <= 0f) e.MinElevationDeg = Defaults.MinElevationDeg;
            return e;
        }

        /// <summary>The SOP row's gate: can this unit fire at an aircraft with an air-defence weapon?</summary>
        [SharedAiCondition]
        public static bool CanEngageAir(ref EngageAircraftParams p, Entity self, EntityRepository world)
            => CanEngageAir(world, self, Effective(in p).MinElevationDeg);

        /// <summary>True when <paramref name="unit"/> can fire at an aircraft — ⭐ <c>CE-2309</c>: the rule lives in the toolkit now
        /// (<see cref="AirDefenceWeapons.CanEngageAir"/>), so the staff's SPOT reads the same one.</summary>
        public static bool CanEngageAir(EntityRepository world, Entity unit, float minElevationDeg)
            => AirDefenceWeapons.CanEngageAir(world, unit, minElevationDeg);

        /// <summary>Running while an aircraft is about (Success when the sky has been clear for <c>ClearSeconds</c>).</summary>
        [SharedAiAction]
        public static NodeStatus EngageAircraft(ref EngageAircraftParams authored, ref EngageAircraftState ws, Entity self, EntityRepository world)
        {
            var p = Effective(in authored);
            double now = world.HasSingleton<GlobalTime>() ? world.GetSingleton<GlobalTime>().TotalTime : 0d;
            if (ws.StartedAt == 0d) { ws.StartedAt = (SimInstant)now; ws.LastAirAt = (SimInstant)now; }
            var air = AirSense.Newest(world, self, now, ref ws.AirTick, ref ws.LastAirAt, out ws.AirAt, out ws.AirSlot);
            // ⭐ CE-2530 — the sky is clear only once no LIVE aircraft is remembered (G1: an AA crew's job is the aircraft): 📐 ua-air-defence — the
            //   ZU-23 lost sight of the UH-60 for 10 s, ended, and sat Idle 64 s with it 450 m off and seen again; the SOP's air row fires only
            //   when the COUNT of remembered air contacts rises, so a re-sighting never woke it. It fires only while the aircraft is SEEN, as before.
            if (ws.AirSlot != 0) ws.LastAirAt = (SimInstant)now;
            if (now - ws.LastAirAt >= p.ClearSeconds)
            {
                Release(ref ws, self, world);
                return NodeStatus.Success;   // the sky is clear
            }
            // ⭐ CE-4869 — the launcher spent, a rifle does not take over against an aircraft out of its reach: he holds his fire
            // ⭐⭐ CE-13029 — the one gate, by the aircraft itself: a drone only while it attacks him (AirThreat.AttackingMe), in the drone reach
            if (air.IsNull ? !AirSense.MayFireAtAircraft(world, self, p.MinElevationDeg, ws.AirAt)
                           : AirDefenceWeapons.MayNotFireAtAircraft(world, self, air, p.MinElevationDeg, AirSense.RangeTo(world, self, ws.AirAt))) { PostureNodes.StopFiring(world, self, ref ws.Fire); return NodeStatus.Running; }
            AirSense.FireAt(world, self, ref ws.Fire, ref ws.RetryFireAt, air, now);
            return NodeStatus.Running;
        }

        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.AirDefenceNodes.EngageAircraft")]
        public static void Deactivate_EngageAircraft(ref EngageAircraftParams p, ref EngageAircraftState ws, Entity self, EntityRepository world)
            => Release(ref ws, self, world);

        private static void Release(ref EngageAircraftState ws, Entity self, EntityRepository world)
        {
            PostureNodes.StopFiring(world, self, ref ws.Fire);
            ws = default;
        }
    }

    /// <summary>⭐ <c>CE-2191</c> — the library behaviour <c>EngageAircraft</c> (a reaction: the SOPs' air-defence row).</summary>
    public static class EngageAircraftBehavior
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct EngageAircraftBlackboard
        {
            public EngageAircraftParams Engage;
            public EngageAircraftState EngageState;
        }

        [BehaviorResolver(BehaviorNames.EngageAircraft)]
        public static void Resolve(in NoParams authored, ref EngageAircraftBlackboard block, EntityRepository world, Entity self)
            => block = default;

        [Behavior(BehaviorNames.EngageAircraft, Classes = new[] { "Infantry", "SecurityForce", "Armor", "WheeledUtility", "SelfPropelledArtillery", "AirDefenceVehicle" } /* CE-6558 */, Params = typeof(NoParams), Categories = BehaviorCategory.AllMilitary, Description = "Engages hostile aircraft with the weapons it has.")]   // it takes nothing: the defaults
        [BTreeDefinition(BehaviorNames.EngageAircraft, Curated = true, Group = "Library/Combat", ParamsType = typeof(EngageAircraftBlackboard))]
        public static BTreeBuilder<EngageAircraftBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<EngageAircraftBlackboard, BTreeContext>()
                .StatefulAction(bb => bb.Engage, bb => bb.EngageState, AirDefenceNodes.EngageAircraft);
    }
}
