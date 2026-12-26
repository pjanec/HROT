using System;
using System.Numerics;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐⭐ <c>CE-19009</c> (📄 docs/designs/undersea/DESIGN_Undersea_Warfare.md US-5, §10 F-8) — what the WATER does to a sight line: every metre of it on the line dims it, so a hull just awash is seen and a dived one
    /// is not, from above or from the side. Read by <see cref="TerrainWorldQuery"/> in both its sight arms, beside the smoke clouds: every eye, camera, seeker and lock asks there. Pure, allocation-free. The
    /// surface is flat here (the waves change the length by less than the figure is good for).
    /// </summary>
    public static class WaterHaze
    {
        /// <summary>Through this much water (m) half the light is left: the verdict turns from seen to not seen (<see cref="TerrainWorld.SightThreshold"/>). ⚠ A design value: a clear sea.</summary>
        public const float ClearM = 8f;

        /// <summary>The metres of water on the line; 0 when both ends are above the surface.</summary>
        public static float MetresOn(TerrainWorld world, Vector3 from, Vector3 to)
        {
            var water = TerrainWater.Of(world);
            if (!water.Any) return 0f;
            var low = from.Z <= to.Z ? from : to;
            var high = from.Z <= to.Z ? to : from;
            float level = water.LevelAt(world, new Vector2(low.X, low.Y));
            if (float.IsNaN(level) || low.Z >= level) return 0f;
            float share = high.Z <= level ? 1f : (level - low.Z) / (high.Z - low.Z);
            return share * Vector3.Distance(from, to);
        }

        /// <summary>What the water on the line leaves of the sight (1 = all).</summary>
        public static float Transmittance(TerrainWorld world, Vector3 from, Vector3 to)
        {
            float m = MetresOn(world, from, to);
            return m <= 0f ? 1f : MathF.Pow(TerrainWorld.SightThreshold, m / ClearM);
        }

        /// <summary>Is <paramref name="top"/> — the highest point of a body — under the surface? A radar gets no echo from it.</summary>
        public static bool IsUnder(Fdp.Toolkit.World.IWorldQuery? world, Vector3 top)
        {
            if (world is not TerrainWorldQuery q) return false;
            var water = TerrainWater.Of(q.World);
            if (!water.Any) return false;
            float level = water.LevelAt(q.World, new Vector2(top.X, top.Y));
            return !float.IsNaN(level) && top.Z < level;
        }
    }
}
