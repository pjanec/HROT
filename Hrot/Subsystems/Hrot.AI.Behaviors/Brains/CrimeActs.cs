using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Possession;
using Fdp.Toolkit.Terrain;
using Hrot.Map.Common.Components;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-13384</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §14; S6 §8) — THE ONE TABLE of which use press is a CRIME, the mark the
    /// actor puts on himself (<see cref="CrimeAct"/>), and what a witness can see of one. 🔒 User, <c>2026-12-30</c>: <i>"A human player can probably switch the
    /// weapon and threaten someone, or trying to using his use key something that induces the crime scene situation."</i>
    /// <para>⛔ No act system of its own: the verbs are the use key's (<see cref="OperatorUseActions"/>); this only says which of them is a crime. ⭐ An AI act
    /// (aero's robber, a thief) can mark the same act through <see cref="Mark"/>.</para>
    /// <para>⭐ Parallel (R-4212): <see cref="Mark"/> writes only the actor (his own brain); <see cref="SeenBy"/> reads other men's acts from the last tick's view
    /// (declared in <see cref="AiBrainReads"/>).</para>
    /// </summary>
    public static class CrimeActs
    {
        /// <summary>How long a car theft can be seen (s): forcing the door, getting in, pulling away.</summary>
        public const float CarTheftSeconds = 8f;

        /// <summary>How long a forced door can be seen (s).</summary>
        public const float BreakInSeconds = 6f;

        /// <summary>How long a bag snatch can be seen (s): the grab and the first steps away.</summary>
        public const float MuggingSeconds = 6f;

        /// <summary>
        /// The crime <paramref name="action"/> (a use press of <paramref name="actor"/>) is, or <see cref="CrimeActKind.NoCrime"/>:
        /// <list type="bullet">
        ///   <item>⭐ <b>a car theft</b> — Drive / Pilot a CIVILIAN vehicle (side Neutral, the default), or get into an EMPTY one by any verb (Board), by anyone not on
        ///     the Friend side. ⚠ No owner exists in any scenario, so "not his" is by side: a policeman boarding a police car is not a theft; a civilian, a criminal
        ///     turned hostile by an earlier blow (<c>HostileActs</c>, CE-13377 measured) or an insurgent taking a civilian car is. 📐 Board counts because the civilian
        ///     car (1002) has NO driver seat (four seats beside an abstract driver): boarding it empty is how it is taken — s6-player-car-theft's first run marked
        ///     nothing. ⛔ Boarding a civilian vehicle with people already in it (a taxi, a lift) is not a theft.</item>
        ///   <item>⭐ <b>a break-in</b> — Breach a LOCKED door.</item>
        ///   <item>⭐ <b>a mugging</b> — Take the bag.</item>
        /// </list>
        /// </summary>
        public static CrimeActKind Of(EntityRepository world, Entity actor, in UseAction action)
        {
            switch (action.Verb)
            {
                case UseVerbKind.TakeBag:
                    return CrimeActKind.Mugging;
                case UseVerbKind.BreachDoor:
                    return world.HasComponent<DoorState>(action.Target) && world.GetComponentRO<DoorState>(action.Target).State == TerrainDoorState.Locked
                        ? CrimeActKind.BreakIn : CrimeActKind.NoCrime;
                case UseVerbKind.PullOut:   // ⭐ CE-13410 — the driver of a civilian car thrown out of it
                case UseVerbKind.Drive:
                case UseVerbKind.Pilot:
                    return SideOf(world, action.Target) == ForceId.Neutral && SideOf(world, actor) != ForceId.Friend ? CrimeActKind.CarTheft : CrimeActKind.NoCrime;
                case UseVerbKind.Board:
                    return SideOf(world, action.Target) == ForceId.Neutral && SideOf(world, actor) != ForceId.Friend && Empty(world, action.Target)
                        ? CrimeActKind.CarTheft : CrimeActKind.NoCrime;
                default:
                    return CrimeActKind.NoCrime;
            }
        }

        /// <summary>The seconds an act of <paramref name="kind"/> can be seen.</summary>
        public static float SecondsOf(CrimeActKind kind) => kind switch
        {
            CrimeActKind.CarTheft => CarTheftSeconds,
            CrimeActKind.BreakIn => BreakInSeconds,
            CrimeActKind.Mugging => MuggingSeconds,
            _ => 0f,
        };

        /// <summary>
        /// <paramref name="self"/> does a crime of <paramref name="kind"/> at <paramref name="at"/>, from now for <see cref="SecondsOf"/>. ⭐ Written on HIMSELF only;
        /// added WITH its final value (the parallel rule, D-31). False when the world has no <see cref="CrimeAct"/> type or the kind is none.
        /// </summary>
        public static bool Mark(EntityRepository world, Entity self, CrimeActKind kind, Vector3 at)
        {
            if (kind == CrimeActKind.NoCrime || !world.IsComponentTypeRegistered<CrimeAct>() || !world.IsAlive(self)) return false;
            var act = new CrimeAct { Kind = kind, At = at, Until = (SimInstant)(world.SimulationTime + SecondsOf(kind)) };
            if (world.HasComponent<CrimeAct>(self)) world.SetComponent(self, act);
            else world.AddComponent(self, act);
            return true;
        }

        /// <summary>Where <paramref name="target"/> is (the car, the door, the man robbed), else where <paramref name="actor"/> stands.</summary>
        public static Vector3 PlaceOf(EntityRepository world, Entity actor, Entity target)
        {
            if (!target.IsNull && world.IsAlive(target) && world.HasComponent<SimTransform>(target)) return (Vector3)world.GetComponentRO<SimTransform>(target).Position;
            return world.HasComponent<SimTransform>(actor) ? (Vector3)world.GetComponentRO<SimTransform>(actor).Position : default;
        }

        [System.ThreadStatic] private static EntityQuery? t_acts;
        [System.ThreadStatic] private static EntityRepository? t_actsFor;

        /// <summary>
        /// ⭐ The witness's side: is a crime being done within <paramref name="radiusM"/> of <paramref name="at"/> by someone other than <paramref name="self"/>?
        /// <paramref name="from"/> is where the nearest one is done. ⭐ The radius scan the seen arm already uses (<c>EmergencyDispatch</c>), with its cached query —
        /// ⛔ not a perception system (the noticing fence, CE-13372). No allocation in the steady state.
        /// </summary>
        public static bool SeenBy(EntityRepository world, Entity self, Vector3 at, float radiusM, out Vector3 from, out Entity who)
        {
            from = default;
            who = Entity.Null;
            if (radiusM <= 0f || !world.IsComponentTypeRegistered<CrimeAct>()) return false;
            if (!ReferenceEquals(t_actsFor, world) || t_acts == null)
            {
                t_acts = world.Query().With<CrimeAct>().Build();
                t_actsFor = world;
            }
            double now = world.SimulationTime;
            float best = radiusM * radiusM;
            bool found = false;
            foreach (var e in t_acts)
            {
                if (e == self || !world.IsAlive(e)) continue;
                ref readonly var act = ref world.GetComponentRO<CrimeAct>(e);
                if (act.Kind == CrimeActKind.NoCrime || (double)act.Until <= now) continue;
                float d = new Vector2(at.X - act.At.X, at.Y - act.At.Y).LengthSquared();
                if (d > best) continue;
                best = d;
                from = act.At;
                who = e;
                found = true;
            }
            return found;
        }

        private static bool Empty(EntityRepository world, Entity vehicle)
            => !world.HasComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(vehicle) || world.GetComponentRO<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(vehicle).Count == 0;

        private static ForceId SideOf(EntityRepository world, Entity e)
            => world.IsComponentTypeRegistered<EntityInfo>() && world.HasComponent<EntityInfo>(e) ? world.GetComponentRO<EntityInfo>(e).ForceId : ForceId.Neutral;
    }
}
