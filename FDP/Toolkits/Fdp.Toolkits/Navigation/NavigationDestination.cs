using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.World;

namespace Fdp.Toolkit.Navigation
{
    /// <summary>
    /// ⭐ CE-1035 Q0b (<c>docs/DESIGN_World_Query_Seam.md</c> WQ-H) — where an intent's destination really is. The brain sends a real
    /// 3-D point when its source has one (an EQS sample, an entity, a waypoint), and a 2-D intent with
    /// <see cref="NavigationIntent.OnSurface"/> when it has only (x, y). This is the ONE place the motion side turns the second into a
    /// point: on the surface at (x, y) nearest the mover's own level (the ground, a deck, a floor) — so the brain never has to know
    /// what the terrain looks like (R-252), and nothing reads Z = 0 as "the ground".
    /// </summary>
    public static class NavigationDestination
    {
        /// <summary>The destination of <paramref name="intent"/> for <paramref name="mover"/>, as a real 3-D point.</summary>
        public static Vector3 Of(ISimulationView view, Entity mover, in NavigationIntent intent)
        {
            // ⭐ Q94 C (R-3018) — a path to a DOOR (RouteEntityId names it): the near side of the wall from where the mover stands,
            //   resolved here, on the node that has the door geometry. A name that is not a door here falls through to the point.
            if (intent.Mode == NavigationMode.PathToPoint && intent.RouteEntityId != 0 && view is EntityRepository repo
                && view.HasComponent<SimTransform>(mover)
                && Fdp.Toolkit.Terrain.DoorApproach.TryPoint(repo, intent.RouteEntityId, view.GetComponentRO<SimTransform>(mover).Position, out var side))
                return side;
            if (TryFrame(view, in intent, out var frame)) return frame.Position.AsVector3 + Vector3.Transform(intent.FinalDestination, Normal(frame.Rotation));   // ⭐ CE-16000 — where that place is NOW
            var d = intent.FinalDestination;
            if (!intent.OnSurface) return d;
            var world = WorldQuery.Of(view);
            if (world == null) return d;   // no world: the stand-in's flat ground at the authored Z, as before
            float level = view.HasComponent<SimTransform>(mover) ? view.GetComponentRO<SimTransform>(mover).Position.Z : d.Z;
            return new Vector3(d.X, d.Y, world.SurfaceZ(d.X, d.Y, level));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-16000</c> (📄 docs/designs/naval/DESIGN_Fighting_Aboard.md §11e B) — is <paramref name="intent"/>'s goal a place IN A VEHICLE's frame: <see cref="NavigationIntent.RouteEntityId"/> names an
        /// entity carrying a layout (<see cref="Fdp.Toolkit.Terrain.FramedBuilding"/>) ⇒ its pose now, and <see cref="NavigationIntent.FinalDestination"/> is LOCAL to it. 0 B.
        /// </summary>
        public static bool TryFrame(ISimulationView view, in NavigationIntent intent, out SimTransform frame)
        {
            frame = default;
            if (intent.Mode != NavigationMode.PathToPoint || intent.RouteEntityId == 0 || view is not EntityRepository repo
                || !repo.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.FramedBuilding>()) return false;
            var vehicle = new Fdp.Toolkit.Replication.EntityRef(intent.RouteEntityId).Resolve(repo);
            if (vehicle.IsNull || !repo.HasComponent<Fdp.Toolkit.Terrain.FramedBuilding>(vehicle) || !repo.HasComponent<SimTransform>(vehicle)) return false;
            frame = repo.GetComponentRO<SimTransform>(vehicle);
            return true;
        }

        /// <summary><paramref name="world"/> in the frame of <paramref name="frame"/>.</summary>
        internal static Vector3 ToLocal(in SimTransform frame, Vector3 world)
            => Vector3.Transform(world - frame.Position.AsVector3, Quaternion.Conjugate(Normal(frame.Rotation)));

        private static Quaternion Normal(Quaternion q) => q.LengthSquared() < 1e-12f ? Quaternion.Identity : Quaternion.Normalize(q);
    }
}
