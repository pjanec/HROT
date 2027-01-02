using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-13333</c> (PL-8, WC-2; 📄 docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md §9) — WHO A WITNESS CALLS, and what he can tell them.
    /// <para>⭐ The dispatch HQ is not linked to a civilian (a drone has its <c>DroneHqLink</c>; a passer-by has nothing), so it is RECOGNISED: the
    /// LC-1 macro gives its HQ the <c>SupportCommand</c> SOP, so an entity running that behaviour IS a dispatch HQ. With several, the NEAREST.</para>
    /// <para>⚠ The scan is per CALL, not per frame — a witness calls once in his life — and the query is per thread (R-4212).</para>
    /// </summary>
    public static class EmergencyDispatch
    {
        private static readonly int SupportCommandHash = BehaviorHash.FromName(BehaviorNames.SupportCommand);

        [ThreadStatic] private static EntityQuery? t_hqs;
        [ThreadStatic] private static EntityRepository? t_hqsFor;

        /// <summary>⭐ The dispatch HQ for <paramref name="self"/>: the nearest entity running <c>SupportCommand</c>. <c>Entity.Null</c> when the city has none
        /// (a scenario with no services — the witness still stands and tries, he simply reaches nobody).</summary>
        public static Entity HqFor(EntityRepository world, Entity self) => HqFor(world, self, SupportCommandHash);

        /// <summary>⭐ <c>CE-13444</c> (T-3) — the nearest entity running <paramref name="behaviour"/>: the one lookup of "whom do I call" (the services' HQ, a taxi station).</summary>
        public static Entity HqFor(EntityRepository world, Entity self, int behaviour)
        {
            if (!world.IsComponentTypeRegistered<BehaviorState>() || !world.HasComponent<SimTransform>(self)) return Entity.Null;
            if (!ReferenceEquals(t_hqsFor, world) || t_hqs == null)
            {
                t_hqs = world.Query().With<BehaviorState>().With<SimTransform>().Build();
                t_hqsFor = world;
            }
            var at = (Vector3)world.GetComponentRO<SimTransform>(self).Position;
            Entity best = Entity.Null;
            float bestM = float.MaxValue;
            foreach (var e in t_hqs)
            {
                if (!world.IsAlive(e) || !Runs(world, e, behaviour)) continue;
                var p = (Vector3)world.GetComponentRO<SimTransform>(e).Position;
                float m = new Vector2(at.X - p.X, at.Y - p.Y).LengthSquared();
                if (m < bestM) { bestM = m; best = e; }
            }
            return best;
        }

        /// <summary>Ordered to it, or as its standing behaviour (a taxi station dispatches by its type's SOP).</summary>
        private static bool Runs(EntityRepository world, Entity e, int behaviour)
            => world.GetComponentRO<BehaviorState>(e).ActiveBehaviorHash == behaviour
               || world.IsComponentTypeRegistered<SopState>() && world.HasComponent<SopState>(e) && world.GetComponentRO<SopState>(e).SopHash == behaviour;

        /// <summary>
        /// ⭐ <c>CE-13375</c> — THE CALL: <paramref name="self"/> reports a request at <paramref name="at"/> to his dispatch HQ, after the phase he is ticking in. False when
        /// there is no HQ (nobody to reach). The one way a person calls the services (a witness, a guard holding a man).
        /// </summary>
        public static bool Call(EntityRepository world, Entity self, Fdp.Toolkit.Squad.Command.RequestKind kind, Vector3 at, byte wia = 0, Entity subject = default)
        {
            var hq = HqFor(world, self);
            if (hq.IsNull) return false;
            var report = new Fdp.Toolkit.Squad.Command.CommandReport
            {
                Kind = Fdp.Toolkit.Squad.Command.ReportKind.Request, Subtype = (byte)kind, At = at, Count = 1, Wia = wia,
            };
            Objectives.RuleAfterPhase.Run(world, self, w => Fdp.Toolkit.Squad.Command.ReportInjection.InjectTo(w, self, hq, report, subject: subject));
            return true;
        }

        /// <summary>
        /// ⭐ <c>CE-13333</c> (WC-2) — what he can TELL them: how many people he can see lying hurt near the place he is reporting. Counted within
        /// <paramref name="radiusM"/> of <paramref name="from"/>, capped at 255. ⚠ It is what HE knows, not the truth: a man inside a building is not counted,
        /// and the count decides whether the call is a <c>Casevac</c> or just <c>Police</c>.
        /// </summary>
        public static byte WoundedHeNoticed(EntityRepository world, Entity self, Vector3 from, float radiusM)
            => Noticed(world, self, from, radiusM, walkingToo: false);

        /// <summary>⭐ <c>CE-13364</c> — as <see cref="WoundedHeNoticed"/>, the walking wounded counted too: at a car crash he says who is hurt, not only who is down.</summary>
        public static byte HurtHeNoticed(EntityRepository world, Entity self, Vector3 from, float radiusM)
            => Noticed(world, self, from, radiusM, walkingToo: true);

        private static byte Noticed(EntityRepository world, Entity self, Vector3 from, float radiusM, bool walkingToo)
        {
            if (!world.IsComponentTypeRegistered<Health>() || radiusM <= 0f) return 0;
            int n = 0;
            float r2 = radiusM * radiusM;
            foreach (var e in Brained(world))
            {
                if (e == self || !world.IsAlive(e) || !world.HasComponent<Health>(e) || Fdp.Toolkit.Animals.Animals.IsAnimal(world, e)) continue;   // ⭐ CE-13379 — a shot animal is not a wounded man
                if (!Injury.IsIncapacitated(world, e) && !(walkingToo && Injury.StateOf(world, e) == InjuryState.Wounded)) continue;
                var p = (Vector3)world.GetComponentRO<SimTransform>(e).Position;
                if (new Vector2(from.X - p.X, from.Y - p.Y).LengthSquared() <= r2 && ++n >= byte.MaxValue) break;
            }
            return (byte)Math.Clamp(n, 0, byte.MaxValue);
        }

        private static EntityQuery Brained(EntityRepository world)
        {
            if (!ReferenceEquals(t_hqsFor, world) || t_hqs == null)
            {
                t_hqs = world.Query().With<BehaviorState>().With<SimTransform>().Build();
                t_hqsFor = world;
            }
            return t_hqs;
        }

        /// <summary>⭐ <c>CE-13472</c> ⑥ (R-4484) — the nearest man within <paramref name="radiusM"/> of <paramref name="from"/> who is hurt (wounded on his feet, or down), alive, on the ground and
        /// not stabilised yet; ⛔ not one who still fights, nor one in custody (his escort has him). Null = nobody.</summary>
        public static Entity NearestHurt(EntityRepository world, Entity self, Vector3 from, float radiusM)
        {
            var found = Entity.Null;
            if (!world.IsComponentTypeRegistered<Health>()) return found;
            bool effects = world.IsComponentTypeRegistered<EffectState>(), seats = world.IsComponentTypeRegistered<IsEmbarkedTag>();
            float best = radiusM * radiusM;
            foreach (var e in Brained(world))
            {
                if (e == self || !world.IsAlive(e) || !world.HasComponent<Health>(e) || Fdp.Toolkit.Animals.Animals.IsAnimal(world, e)) continue;
                if (Injury.StateOf(world, e) is not (InjuryState.Wounded or InjuryState.Incapacitated)) continue;
                var p = (Vector3)world.GetComponentRO<SimTransform>(e).Position;
                float d = new Vector2(from.X - p.X, from.Y - p.Y).LengthSquared();
                if (d > best || seats && world.HasComponent<IsEmbarkedTag>(e) || effects && world.HasComponent<EffectState>(e) && world.GetComponentRO<EffectState>(e).Stabilised != 0
                    || Gestures.Of(world, e) == GestureKind.FistRaised || Fdp.Toolkit.Civilians.CustodyRules.InCustody(world, e)) continue;
                best = d; found = e;
            }
            return found;
        }
    }
}
