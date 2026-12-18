using System;
using System.Collections.Generic;
using System.Numerics;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐⭐ <c>CE-13046</c> (📄 docs/designs/modern-front/DESIGN_Trench_Fighting.md §14 VS-2, §14.3; TF-12) — what a FELLED lone trunk leaves: a STUMP where it stood and a LOG lying
    /// from it along its fall. ⭐ ONE placement rule, read by the rebaked world (<see cref="TerrainObstacles"/> — the navmesh, the 3-D map, the cover build), by the query loops
    /// before that rebake (<see cref="FelledTrees.PiecesStandingIn"/> — sight, fire, the hull) and by nothing else. Unreal draws the same trunk from the gateway's
    /// <c>FelledTrees</c> (CE-11110: the same key and yaw) ⇒ the log is never sent as a part.
    /// <para>The log: as long as the tree stood (its trunk prism's height), as thick as its trunk (high = wide), from the stump's centre along the fall, on the lowest
    /// ground under it — cover for a man lying or crouching behind it, an obstacle a walker goes round (above the infantry step) and a hull drives over or round.</para>
    /// </summary>
    public static class FallenTrunks
    {
        /// <summary>The stump's height above the trunk's base (m).</summary>
        public const float StumpHeight = 0.5f;

        /// <summary>The thinnest log (m): a thin sapling still lies as something a man can hide behind.</summary>
        public const float MinLogThickness = 0.3f;

        /// <summary>The label suffixes: a piece of a fallen trunk is labelled after the trunk it was.</summary>
        public const string StumpSuffix = "/stump", LogSuffix = "/log";

        /// <summary>The stump of <paramref name="trunk"/>: its own footprint, <see cref="StumpHeight"/> high, kind <see cref="TerrainPrismKind.Wall"/> (no longer a tree: nothing fells it again).</summary>
        public static TerrainPrism StumpOf(TerrainPrism trunk)
            => Make(trunk.Footprint, trunk.BaseZ, trunk.BaseZ + MathF.Min(StumpHeight, trunk.TopZ - trunk.BaseZ), trunk.Material, (trunk.Label ?? "tree") + StumpSuffix);

        /// <summary>The log of <paramref name="trunk"/> fallen toward <paramref name="yaw"/> (rad, ENU, ccw from east), laid on <paramref name="world"/>'s ground.</summary>
        public static TerrainPrism LogOf(TerrainPrism trunk, float yaw, TerrainWorld world)
        {
            var foot = (trunk.Min + trunk.Max) * 0.5f;
            float length = MathF.Max(trunk.TopZ - trunk.BaseZ, 1f);
            float thick = MathF.Max(MathF.Min(trunk.Max.X - trunk.Min.X, trunk.Max.Y - trunk.Min.Y), MinLogThickness);
            var dir = new Vector2(MathF.Cos(yaw), MathF.Sin(yaw));
            var ring = OrientedBox.Ring(foot + (dir * (length * 0.5f)), yaw, length, thick);
            float baseZ = float.MaxValue;
            foreach (var p in ring) baseZ = MathF.Min(baseZ, world.GroundHeightAt(p.X, p.Y));
            baseZ = MathF.Min(baseZ, trunk.BaseZ);
            return Make(ring, baseZ, baseZ + thick, trunk.Material, (trunk.Label ?? "tree") + LogSuffix);
        }

        /// <summary>
        /// The stump and log of every felled lone trunk of <paramref name="world"/> (<see cref="TerrainPrismKind.Tree"/> pieces whose key <paramref name="felled"/> holds) —
        /// only those whose trunk is still a piece of <paramref name="world"/> (always so for the base a rebake starts from; never for the rebaked world, which holds the
        /// pieces instead ⇒ nothing is tested twice). Ordered by the felled set (by key) ⇒ the same pieces in the same order on every node. A torn net bay (also "felled")
        /// leaves nothing.
        /// </summary>
        public static TerrainPrism[] PiecesOf(TerrainWorld world, FelledTrees felled)
        {
            var into = new List<TerrainPrism>();
            var near = new List<int>(4);
            for (int i = 0; i < felled.Count; i++)
            {
                var key = felled[i];
                near.Clear();
                LoneTrees.Near(world, TreeDamages.CentreOf(key), 0.05f, near);
                foreach (int pi in near)
                {
                    var trunk = world.Prisms[pi];
                    if (trunk.Kind != TerrainPrismKind.Tree || TreeDamages.KeyOf(trunk) != key) continue;
                    into.Add(StumpOf(trunk));
                    into.Add(LogOf(trunk, felled.YawAt(i), world));
                    break;
                }
            }
            return into.ToArray();
        }

        private static TerrainPrism Make(Vector2[] ring, float baseZ, float topZ, TerrainMaterial? material, string label)
        {
            var p = TerrainWorldParser.MakePrismForExpander(TerrainPrismKind.Wall, ring, baseZ, topZ, 0, label, label);
            return new TerrainPrism
            {
                Kind = p.Kind, Footprint = p.Footprint, BaseZ = p.BaseZ, TopZ = p.TopZ, Floors = p.Floors, Label = p.Label, Triangles = p.Triangles, Min = p.Min, Max = p.Max,
                Material = material,
            };
        }
    }

    /// <summary>⭐ <c>CE-13046</c> — the ONE oriented box footprint (a clutter item's, a fallen log's): <paramref name="length"/> along <paramref name="yaw"/>, <paramref name="width"/> across,
    /// centred on <paramref name="centre"/>, counter-clockwise.</summary>
    public static class OrientedBox
    {
        public static Vector2[] Ring(Vector2 centre, float yaw, float length, float width)
        {
            float c = MathF.Cos(yaw), s = MathF.Sin(yaw), hl = length / 2f, hw = width / 2f;
            Vector2 P(float lx, float ly) => new(centre.X + lx * c - ly * s, centre.Y + lx * s + ly * c);
            return new[] { P(-hl, -hw), P(hl, -hw), P(hl, hw), P(-hl, hw) };
        }
    }
}
