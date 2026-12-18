using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐ <c>CE-13021</c> (NR-5; docs/DESIGN_Ground_Patches_And_Road_Blockage.md §4c-3) — the anti-drone NET's bays of a world: the prisms of a material that <see cref="TerrainMaterial.CatchesFlyers"/>, grouped by BAY (their
    /// label up to the last <c>/</c>: <c>&lt;key&gt;/&lt;bay&gt;</c>), built once per world. A burst on a bay TEARS it — every prism of the bay is "felled" through the existing <see cref="TreeFellEvent"/> /
    /// <see cref="TreeDamage"/> record (<see cref="FelledTrees.Felled"/> accepts a catcher prism by its centre key), so a torn bay catches nothing and reduces no sight, on every node, with no new wire type.
    /// </summary>
    public sealed class NetBays
    {
        private readonly TerrainWorld _world;
        private readonly Dictionary<string, int[]> _bays;
        private readonly (Vector3 Centre, string Bay)[] _canopies;
        private static readonly ConditionalWeakTable<TerrainWorld, NetBays> s_of = new();

        private NetBays(TerrainWorld world)
        {
            _world = world;
            var groups = new Dictionary<string, List<int>>(StringComparer.Ordinal);
            var canopies = new List<(Vector3, string)>();
            for (int i = 0; i < world.Prisms.Count; i++)
            {
                var p = world.Prisms[i];
                if (p.Material is not { CatchesFlyers: true }) continue;
                string label = p.Label ?? ""; int slash = label.LastIndexOf('/');
                string bay = slash > 0 ? label[..slash] : label;
                if (!groups.TryGetValue(bay, out var list)) groups[bay] = list = new List<int>();
                list.Add(i);
                if (label.EndsWith("/canopy", StringComparison.Ordinal)) canopies.Add((new Vector3((p.Min.X + p.Max.X) * 0.5f, (p.Min.Y + p.Max.Y) * 0.5f, p.TopZ), bay));
            }
            _bays = new Dictionary<string, int[]>(groups.Count, StringComparer.Ordinal);
            foreach (var kv in groups) _bays[kv.Key] = kv.Value.ToArray();
            _canopies = canopies.ToArray();
        }

        /// <summary>The bays of <paramref name="world"/>; null when it has no catcher.</summary>
        public static NetBays? Of(TerrainWorld world) => world.HasFlyerCatchers ? s_of.GetValue(world, w => new NetBays(w)) : null;

        /// <summary>A burst this close to a bay's canopy centre (horizontal, m) and within <see cref="TearHeight"/> of it tears it: a bay is 10 m long × the net's width (half-diagonal ≈ 6 m).</summary>
        public const float TearRadius = 6.5f, TearHeight = 4f;

        /// <summary>Appends to <paramref name="into"/> the prism indices of every bay a burst at <paramref name="burst"/> tears (each prism of the bay: its canopy and curtains).</summary>
        public void Torn(Vector3 burst, List<int> into)
        {
            for (int i = 0; i < _canopies.Length; i++)
            {
                var c = _canopies[i];
                if (MathF.Abs(burst.Z - c.Centre.Z) > TearHeight) continue;
                if (Vector2.Distance(new Vector2(burst.X, burst.Y), new Vector2(c.Centre.X, c.Centre.Y)) > TearRadius) continue;
                into.AddRange(_bays[c.Bay]);
            }
        }
    }
}
