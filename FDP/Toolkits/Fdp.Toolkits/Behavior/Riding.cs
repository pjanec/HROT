using Fdp.Core;

namespace Fdp.Toolkit.Behavior
{
    /// <summary>
    /// ⭐⭐ <c>CE-3748</c> (📄 docs/designs/naval/DESIGN_Vehicles_With_Decks.md H-2 / C-1, slice B2) — WHO RIDES WITH WHOM, the ONE rule (it replaces the copies in
    /// <c>LineOfFire</c>, <c>FlameJets</c>, <c>Engagement</c>, <c>LosStrategies.RideGroups</c>, the mine trigger, the crush and avoidance). A body's CARRIER is the
    /// vehicle its seat is in (<see cref="Components.IsEmbarkedTag"/>), else the frame it STANDS in (<see cref="Fdp.Toolkit.Terrain.Aboard"/>); the chain goes on to
    /// the ROOT (a man in a jeep in a landing craft is carried by both). ⭐ C-1: a rider rides with his carriers and his SEAT-MATES only — two men standing in one
    /// frame are ordinary bodies to each other (an enemy boarding party is not untouchable). Allocation-free; reads only the bodies' own tags.
    /// </summary>
    public static class Riding
    {
        /// <summary>How deep a carrier chain is followed (a man · a jeep · a landing craft · a ship).</summary>
        public const int MaxDepth = 4;

        /// <summary>
        /// ⭐ <c>CE-3623</c> ② — how many carriers a body boarding <paramref name="carrier"/> would have: the carrier itself and every carrier above it, counted up to
        /// <see cref="MaxDepth"/> + 1. Allocation-free.
        /// </summary>
        public static int CarrierDepth(EntityRepository repo, Entity carrier)
        {
            int depth = 1;
            for (var c = carrier; depth <= MaxDepth && repo.IsAlive(c); depth++)
            {
                c = CarrierOf(repo, c);
                if (c.IsNull || !repo.IsAlive(c)) break;
            }
            return depth;
        }

        /// <summary>⭐ <c>CE-3623</c> ② (design §7.9) — THE boarding cap, one rule for a seat and for a step onto a deck: a body may board <paramref name="carrier"/>
        /// while it would have at most <see cref="MaxDepth"/> carriers.</summary>
        public static bool MayBoard(EntityRepository repo, Entity carrier) => CarrierDepth(repo, carrier) <= MaxDepth;

        /// <summary>The one refusal line (each caller logs it once per body and carrier).</summary>
        public static string TooDeepMessage(Entity body, Entity carrier)
            => $"[Boarding] refused: {body} into {carrier} would nest {MaxDepth + 1} deep (max {MaxDepth})";

        /// <summary>The body carrying <paramref name="e"/> directly: its seat's vehicle, else the frame it stands in; <see cref="Entity.Null"/> when none.</summary>
        public static Entity CarrierOf(EntityRepository repo, Entity e)
        {
            if (repo.IsComponentTypeRegistered<Components.IsEmbarkedTag>() && repo.HasComponent<Components.IsEmbarkedTag>(e))
                return repo.GetComponentRO<Components.IsEmbarkedTag>(e).VehicleEntity;
            if (repo.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.Aboard>() && repo.HasComponent<Fdp.Toolkit.Terrain.Aboard>(e))
                return repo.GetComponentRO<Fdp.Toolkit.Terrain.Aboard>(e).Frame.Resolve(repo);
            return Entity.Null;
        }

        /// <summary>True when <paramref name="carrier"/> carries <paramref name="e"/>, at any depth of its chain.</summary>
        public static bool CarriedBy(EntityRepository repo, Entity e, Entity carrier)
        {
            if (carrier.IsNull) return false;
            var c = e;
            for (int i = 0; i < MaxDepth; i++)
            {
                c = CarrierOf(repo, c);
                if (c.IsNull) return false;
                if (c == carrier) return true;
            }
            return false;
        }

        /// <summary>
        /// ⭐ CE-13148 — a FITTING of its vehicle: a gun on its mount (seated, and of no stated height). It is part of the vehicle to every man aboard, standing ones
        /// included: 📌 the aft gun's unknown height hid the enemy boat from all three riflemen beside it.
        /// </summary>
        public static bool IsFitting(EntityRepository repo, Entity e)
            => repo.IsComponentTypeRegistered<Components.IsEmbarkedTag>() && repo.HasComponent<Components.IsEmbarkedTag>(e)
               && repo.IsComponentTypeRegistered<Fdp.Toolkit.Physics.Components.PhysicsCollider>() && repo.HasComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>(e)
               && repo.GetComponentRO<Fdp.Toolkit.Physics.Components.PhysicsCollider>(e).Height <= 0f;

        /// <summary>
        /// True when <paramref name="a"/> and <paramref name="b"/> ride together: one carries the other (any depth), or they sit in the SAME vehicle (seat-mates —
        /// the pickup's gunner and its M2, a door gunner and his helicopter's crew). ⛔ Two men standing in one frame do NOT.
        /// </summary>
        public static bool RidesWith(EntityRepository repo, Entity a, Entity b)
        {
            if (a.IsNull || b.IsNull || a == b) return false;
            if (CarriedBy(repo, a, b) || CarriedBy(repo, b, a)) return true;
            if (IsFitting(repo, b) && CarriedBy(repo, a, CarrierOf(repo, b))) return true;
            if (!repo.IsComponentTypeRegistered<Components.IsEmbarkedTag>() || !repo.HasComponent<Components.IsEmbarkedTag>(a) || !repo.HasComponent<Components.IsEmbarkedTag>(b)) return false;
            var va = repo.GetComponentRO<Components.IsEmbarkedTag>(a).VehicleEntity;
            return !va.IsNull && va == repo.GetComponentRO<Components.IsEmbarkedTag>(b).VehicleEntity;
        }
    }
}
