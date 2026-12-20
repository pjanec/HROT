using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.World
{
    /// <summary>
    /// ⭐ The one place a caller obtains an <see cref="IWorldQuery"/> (<c>docs/DESIGN_World_Query_Seam.md</c> WQ-A). Today it answers
    /// from the terrain stand-in; a second implementation (Stride, a production engine — slice Q5) plugs in HERE and nowhere else.
    /// </summary>
    public static class WorldQuery
    {
        /// <summary>
        /// The world query for <paramref name="view"/>, bound to that view's dynamic state (its doors — R-219: a background view's
        /// snapshot, never a live value), or null when the view has no world. Allocation-free while nothing changed (R-220).
        /// </summary>
        public static IWorldQuery? Of(ISimulationView view)
        {
            if (view is not EntityRepository repo || !repo.HasSingletonManaged<TerrainWorld>()) return null;
            var world = repo.GetSingletonManaged<TerrainWorld>();
            return world == null ? null : TerrainWorldQuery.ForView(view, world);   // ⭐ CE-3219 part 3 — doors AND clouds
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3713</c> (R-3150) — THE shared answer for an order point whose height may not be given: <paramref name="z"/> as it is when given; else
        /// (<see cref="WorldPoint.HeightNotGiven"/>) the SURFACE at (<paramref name="x"/>, <paramref name="y"/>) nearest <paramref name="referenceZ"/> (the
        /// ordered unit's own level, usually) — a floor, a deck or the ground, as a man standing there would be; no world ⇒ <paramref name="referenceZ"/>.
        /// ⭐ An order type whose meaning differs (the move keeps "not given" to the mover's surface rule) resolves it its own way — 🔒 user, <c>2026-12-20</c>:
        /// <i>"the interpretation might depend on the type of the order."</i>
        /// </summary>
        public static float HeightOr(ISimulationView view, float x, float y, float z, float referenceZ)
        {
            if (WorldPoint.IsHeightGiven(z)) return z;
            return Of(view) is { } q ? q.SurfaceZ(x, y, referenceZ) : referenceZ;
        }

        /// <summary>⭐ CE-3713 — <see cref="HeightOr(ISimulationView, float, float, float, float)"/> for a point, the reference being <paramref name="self"/>'s own height
        /// (its <see cref="SimTransform"/>; none ⇒ 0).</summary>
        public static System.Numerics.Vector3 HeightOr(ISimulationView view, System.Numerics.Vector3 point, Entity self)
        {
            if (WorldPoint.IsHeightGiven(point.Z)) return point;
            float reference = !self.IsNull && view.HasComponent<SimTransform>(self) ? view.GetComponentRO<SimTransform>(self).Position.Z : 0f;
            return new System.Numerics.Vector3(point.X, point.Y, HeightOr(view, point.X, point.Y, point.Z, reference));
        }

        /// <summary>⭐ CE-1033 S1 (WQ-G) — the terrain's drawable triangles for <paramref name="view"/>, or null when it has no world.</summary>
        public static ITerrainRenderGeometry? RenderGeometryOf(ISimulationView view)
            => view is EntityRepository repo && repo.HasSingletonManaged<TerrainWorld>() && repo.GetSingletonManaged<TerrainWorld>() is { } w
                ? TerrainWorldQuery.ForView(repo, w)   // ⭐ CE-4392 — the view's doors and building damage ride along (the layer draws the damage; Identity stays the world)
                : null;
    }
}
