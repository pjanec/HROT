using System;
using System.Numerics;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Spatial.Eqs
{
    /// <summary>
    /// ⭐⭐ <c>CE-13445</c> G2 (📄 docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md §8.4, §8.1 G2) — <b>where a car comes in from the road</b> for a destination inside something it drives into: a
    /// destination in a garage ⇒ the apron before its Garage door (<see cref="GarageEnds"/>); a destination on a deck or below ground ⇒ the ground foot of its building's vehicle ramp; anything else ⇒
    /// the destination itself. ⭐ BOTH sides of a SUMO hand-over take the end through this one function (the traffic node's request and the body's arrival test), so they agree by construction; the
    /// road point SUMO is sent is then the one nearest THIS point — ⛔ never the road nearest the bay, which can be the wrong street.
    /// <para>Allocation-free: index loops over the terrain's doors and walkables.</para>
    /// </summary>
    public static class VehicleEntrances
    {
        /// <summary>A destination this far above or below the ground (m) is on a deck or an underground level.</summary>
        public const float OffGroundM = 1.5f;
        /// <summary>How near the ground (m) a ramp vertex must be to be the ramp's foot.</summary>
        public const float FootToleranceM = 0.6f;

        /// <summary>The point a car enters toward <paramref name="dest"/> from the road (see the type).</summary>
        public static Vector3 Of(TerrainWorld? world, Vector3 dest)
        {
            if (world == null) return dest;
            var xy = new Vector2(dest.X, dest.Y);
            if (GarageEnds.TryFind(world, xy, 0f, out var end) && GarageEnds.DepthInside(end.DoorAt, end.Out, xy, 0f) > 0f)
            {
                int panel = world.Doors[end.Door].Panel;
                int b = panel >= 0 && panel < world.Panels.Count ? world.Panels[panel].Building : -1;
                if (b >= 0 && b < world.Buildings.Count && PolygonMath.Contains(world.Buildings[b].Footprint, xy))   // IN the garage's building, behind its door
                    return new Vector3(end.Outside, world.GroundHeightAt(end.Outside.X, end.Outside.Y));
            }
            if (MathF.Abs(dest.Z - world.GroundHeightAt(dest.X, dest.Y)) >= OffGroundM && TryRampFoot(world, dest, out var foot)) return foot;
            return dest;
        }

        /// <summary>The ground foot of the vehicle ramp of the building whose floor <paramref name="dest"/> stands on.</summary>
        public static bool TryRampFoot(TerrainWorld world, Vector3 dest, out Vector3 foot)
        {
            foot = default;
            int building = -1;
            float bestZ = float.MaxValue;
            var walk = world.Walkables;
            for (int i = 0; i < walk.Count; i++)
            {
                var w = walk[i];
                if (w.Building < 0 || dest.X < w.Min.X || dest.Y < w.Min.Y || dest.X > w.Max.X || dest.Y > w.Max.Y) continue;
                float dz = MathF.Min(MathF.Abs(dest.Z - w.MinZ), MathF.Abs(dest.Z - w.MaxZ));
                if (dz < bestZ) { bestZ = dz; building = w.Building; }
            }
            if (building >= 0 && Nearest(world, dest, building, out foot)) return true;
            return Nearest(world, dest, -1, out foot);   // ⭐ a ramp built as its own building (the underground garage's shaft, UndergroundFeatures): the one whose far end is at this level
        }

        /// <summary>How far from the destination (m) a ramp of ANOTHER building may reach its level.</summary>
        public const float OtherRampM = 80f;

        private static bool Nearest(TerrainWorld world, Vector3 dest, int building, out Vector3 foot)
        {
            foot = default;
            float best = building >= 0 ? float.MaxValue : OtherRampM * OtherRampM;
            bool found = false;
            var walk = world.Walkables;
            for (int i = 0; i < walk.Count; i++)
            {
                var w = walk[i];
                if (w.Kind != TerrainWalkableKind.Ramp || building >= 0 && w.Building != building) continue;
                if (building < 0 && MathF.Abs(dest.Z - w.MinZ) >= OffGroundM && MathF.Abs(dest.Z - w.MaxZ) >= OffGroundM) continue;   // it reaches another level
                Vector3 sum = default;
                int n = 0;
                var v = w.Vertices;
                for (int k = 0; k < v.Length; k++)
                    if (MathF.Abs(v[k].Z - world.GroundHeightAt(v[k].X, v[k].Y)) <= FootToleranceM) { sum += v[k]; n++; }
                if (n == 0) continue;
                var at = sum / n;
                float d2 = Vector2.DistanceSquared(new Vector2(at.X, at.Y), new Vector2(dest.X, dest.Y));
                if (d2 >= best) continue;
                best = d2; foot = at; found = true;
            }
            return found;
        }
    }
}
