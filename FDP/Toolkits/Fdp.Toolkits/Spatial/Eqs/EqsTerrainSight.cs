using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Perception.Components;
using Fdp.Toolkit.Perception.LineOfSight;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Spatial.Eqs
{
    /// <summary>
    /// ⭐ Sight and placement over the resident terrain for EQS — the SAME occluder perception uses
    /// (<see cref="TerrainWorld.SegmentBlocked"/>, R-174: one source), with perception's eye heights
    /// (docs/designs/eqs-2/EQS_Design_v1.3_final.md §19.5).
    /// <para>⭐ Terrain, plus every live VEHICLE's box (<c>CE-3142</c>, P-7a O5 — read from the query's own view, <see cref="VehicleCover"/>);
    /// units are not cover. ⛔ SUPERSEDED `2026-10-09`: "Terrain only: vehicles and units are not cover (they move)" (EQS §19.5) — a
    /// standing car is, and a moving one hides what is behind it at that instant. ⭐ No terrain resident ⇒ sight is UNKNOWN —
    /// callers do nothing rather than guess (the retired <c>BlockedLosService</c> answered "always blocked").</para>
    /// </summary>
    public static class EqsTerrainSight
    {
        /// <summary>The resident terrain on <paramref name="view"/>, or null. ⭐ Synced into the solver snapshot
        /// (<c>EntityRepository.Sync</c>).</summary>
        public static TerrainWorld? World(ISimulationView view)
            => view is EntityRepository repo && repo.HasSingletonManaged<TerrainWorld>()
                ? repo.GetSingletonManaged<TerrainWorld>()
                : null;

        /// <summary>The eye heights of <paramref name="e"/> (its <see cref="SensorMount"/>, else a soldier's).</summary>
        public static SensorMount Mount(ISimulationView view, Entity e)
            => !e.IsNull && view.IsAlive(e) && view.HasComponent<SensorMount>(e)
                ? view.GetComponentRO<SensorMount>(e)
                : TerrainWorldLosStrategy.DefaultMount;

        /// <summary>The sight a test uses: the one it was given, else the resident terrain's; null when neither exists
        /// (sight unknown ⇒ the test does nothing).</summary>
        public static ILosService? Sight(ISimulationView view, ILosService? injected)
        {
            if (injected != null) return injected;
            // ⭐ CE-1035 Q1 — the world query is bound to the EQS solver's view (its snapshot's doors, R-219)
            var query = Fdp.Toolkit.World.WorldQuery.Of(view);
            if (query == null) return null;
            // ⚠ the vehicles' boxes still come from the terrain stand-in's material table — entities join the world query in WQ-F (Q5)
            // ⭐ CE-3425 — ONE sight per thread per world state, not per batch: the vehicles' boxes (a query, a list, a prism and a name per
            //   vehicle) were built for EVERY batch of every sight test — 📐 scale-1, 1 000 men, two sides: CheapLineOfSight + ThreatExposure
            //   ~385 KB / frame of SimHost's 1.69 MB EQS garbage. Same view, tick, version clock and world query ⇒ the same boxes: the solver
            //   reads a view that does not change within its tick (it runs WhenTimeAdvances), and a new tick builds them again. ⚠ The version
            //   clock is per frame, not per write: a caller that moves a vehicle and asks again IN THE SAME FRAME gets the boxes of that frame's
            //   first ask. Per thread: the batches run in parallel.
            uint tick = view.Tick, version = view is EntityRepository repo ? repo.GlobalVersion : 0u;
            if (t_sight != null && ReferenceEquals(t_view, view) && ReferenceEquals(t_query, query) && t_tick == tick && t_version == version)
                return t_sight;
            var materials = World(view)?.Materials ?? TerrainMaterialLibrary.Shared;
            t_sight = new TerrainLosService(query, VehicleCover.Collect(view, materials, standingOnly: false));   // ⭐ CE-3142 — the boxes, once
            t_view = view; t_query = query; t_tick = tick; t_version = version;
            return t_sight;
        }

        [System.ThreadStatic] private static ILosService? t_sight;
        [System.ThreadStatic] private static ISimulationView? t_view;
        [System.ThreadStatic] private static object? t_query;
        [System.ThreadStatic] private static uint t_tick, t_version;

        /// <summary>True when <paramref name="p"/> (XY) is inside a building or wall footprint.</summary>
        public static bool InsideSolid(TerrainWorld world, Vector2 p)
            // ⭐ CE-4366 (L-4) — the same predicate through the world's spatial index (TerrainWorld.InsideFootprint): the scan of every
            //   prism per cover point was the cover build's 52 s on the scale terrain (84 607 prisms)
            => world.InsideFootprint(p.X, p.Y);

        /// <summary>
        /// ⭐ <c>CE-13020</c> (DG-3, the reconcile note's EQS ask) — the Z-BAND form of <see cref="InsideSolid(TerrainWorld, Vector2)"/>: is a man standing at <paramref name="standingZ"/> at <paramref name="p"/> inside a solid
        /// (its band meets <c>standingZ − 0.05 … standingZ + 1.8</c>)? A dugout's roof 2 m over the shelter floor is not one; a block or a building he would stand ON or in is. Same rule as <c>TryStandAt</c>.
        /// </summary>
        public static bool InsideSolid(TerrainWorld world, Vector2 p, float standingZ)
            => world.InsideFootprint(p.X, p.Y, standingZ - TerrainWorldQuery.StandingTolerance, standingZ + TerrainWorldQuery.StandingHeight);

        /// <summary>
        /// Puts a sampled point on the ground: Z from <see cref="TerrainWorld.SurfaceZ"/> (the surface reachable from
        /// <paramref name="zHint"/>), rejected inside a solid. Without a terrain the point keeps <paramref name="zHint"/>.
        /// </summary>
        public static bool TryPlace(Fdp.Toolkit.World.IWorldQuery? world, Vector2 p, float zHint, out Vector3 placed)
        {
            if (world == null) { placed = new Vector3(p, zHint); return true; }
            if (!world.TryStandAt(p.X, p.Y, zHint, out float z)) { placed = default; return false; }   // ⭐ CE-1035 Q1
            placed = new Vector3(p, z);
            return true;
        }
    }
}
