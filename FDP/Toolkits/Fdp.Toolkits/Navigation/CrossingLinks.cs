#nullable enable
using System;
using System.Collections.Generic;
using System.Numerics;
using CarKinem.Road;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Navigation
{
    /// <summary>
    /// ⭐⭐ <c>CE-5096</c> (sparse terrain B5 ③, 📄 docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §16 "Crossings") — the CROSSING links of the outer mesh, one rule
    /// with nothing classified: along every road, a run of samples over CUT outer cells (water today; steep later) becomes ONE bidirectional off-mesh link from the
    /// last open sample before the run to the first after it — a bridge, a causeway, a ford, a pass alike. A run over water that no deck carries is a FORD
    /// (<see cref="NavPolyFlags.Ford"/>, gated); every other is <see cref="NavPolyFlags.Cross"/>. The road's own polyline between the ends is kept with it:
    /// a path that takes the link is driven along the ROAD, never its straight chord (§19.1: a link can be 730 m long).
    /// </summary>
    public static class CrossingLinks
    {
        /// <summary>The first off-mesh user id of a crossing link (jump from 0, climb 1 000 000, ladder 2 000 000, lift 3 000 000, shore 4 000 000).</summary>
        public const int FirstUserId = 5_000_000;
        /// <summary>The widest spacing of the samples along a road (m).</summary>
        public const float SampleM = 5f;

        /// <summary>One crossing: its link (Recast space), the road between its ends (engine space, both ends included, heights on the deck or the ground) and the
        /// <see cref="OverlayBridge.Key"/> of every bridge that carries a road segment of that run (empty: nothing to fall — a ford, a pass).</summary>
        public sealed record Crossing(JumpLinks.Link Link, Vector3[] Path, float Length, string[] Bridges);

        /// <summary>One road chain: its polyline and, per point, the road segment the edge ending there belongs to (point 0: the first segment).</summary>
        public sealed record RoadChain(Vector2[] Line, int[] Segment);

        /// <summary>
        /// The road graph as polylines: maximal chains through the nodes that join exactly two segments (a road between junctions, however many shape points it has),
        /// each segment sampled every <see cref="SampleM"/> at most. In segment order, so the same graph gives the same chains.
        /// </summary>
        public static List<RoadChain> Chains(in RoadNetworkBlob roads)
        {
            int count = roads.Segments.Length;
            var at = new Dictionary<int, List<int>>();
            for (int s = 0; s < count; s++)
            {
                var seg = roads.Segments[s];
                foreach (int node in new[] { seg.StartNodeIndex, seg.EndNodeIndex })
                {
                    if (!at.TryGetValue(node, out var list)) at[node] = list = new List<int>();
                    list.Add(s);
                }
            }
            var chains = new List<RoadChain>();
            var used = new bool[count];
            for (int first = 0; first < count; first++)
            {
                if (used[first]) continue;
                int cur = first, node = roads.Segments[first].StartNodeIndex;
                while (at[node].Count == 2)   // back to the chain's end (or once round a loop)
                {
                    int prev = at[node][0] == cur ? at[node][1] : at[node][0];
                    if (prev == first || prev == cur) break;
                    cur = prev; node = Other(roads.Segments[prev], node);
                }
                var line = new List<Vector2>();
                var of = new List<int>();
                while (true)
                {
                    used[cur] = true;
                    var seg = roads.Segments[cur];
                    bool forward = seg.StartNodeIndex == node;
                    int n = Math.Max(1, (int)MathF.Ceiling(seg.Length / SampleM));
                    for (int k = line.Count == 0 ? 0 : 1; k <= n; k++)
                    {
                        line.Add(RoadGraphNavigator.EvaluateHermite(forward ? (float)k / n : 1f - (float)k / n, seg.P0, seg.T0, seg.P1, seg.T1));
                        of.Add(cur);
                    }
                    node = Other(seg, node);
                    if (at[node].Count != 2) break;
                    int next = at[node][0] == cur ? at[node][1] : at[node][0];
                    if (used[next]) break;
                    cur = next;
                }
                chains.Add(new RoadChain(line.ToArray(), of.ToArray()));
            }
            return chains;
        }

        private static int Other(in RoadSegment s, int node) => s.StartNodeIndex == node ? s.EndNodeIndex : s.StartNodeIndex;

        /// <summary>
        /// Every crossing of <paramref name="world"/>'s outer along <paramref name="chains"/> (<see cref="Chains"/>). A run that leaves the outer, enters an inset (the
        /// fine mesh's own ground) or reaches a junction before the road is open again gets no link. <paramref name="bridges"/>: the terrain's bridge rows, whose
        /// <see cref="OverlayBridge.Segments"/> index the same road graph as the chains (null = no bridge is known).
        /// </summary>
        public static List<Crossing> For(TerrainWorld world, IReadOnlyList<RoadChain> chains, IReadOnlyList<OverlayBridge>? bridges)
        {
            var list = new List<Crossing>();
            if (world.Outer is not { } outer) return list;
            var g = outer.Grid; float cell = g.CellSize;
            var water = TerrainWater.Of(world);
            foreach (var (chain, segmentOf) in chains)
            {
                int open = -1; bool run = false, wet = false;
                for (int i = 0; i < chain.Length; i++)
                {
                    var p = chain[i];
                    int c = (int)MathF.Floor((p.X - g.Origin.X) / cell), r = (int)MathF.Floor((p.Y - g.Origin.Y) / cell);
                    bool away = c < 0 || r < 0 || c >= g.Cols - 1 || r >= g.Rows - 1 || InAnInset(world, p);
                    if (away) { open = -1; run = false; wet = false; continue; }
                    // ⭐ CE-5095 — a cell steeper than a vehicle's limit is closed to vehicles whatever its posts say: the road over it needs a link too
                    //   (measured: the pass road at 20 m posts is over 20° and no area stamp brings a dropped span back)
                    if (TerrainWorldMesh.OuterCellCut(world, c, r) || (outer.Steep is { } steep && steep[c, r] > TerrainSteepGrid.VehicleLimitDegrees))
                    {
                        run = open >= 0;
                        var corner = g.Origin + new Vector2(c * cell, r * cell);
                        wet |= run && water.Any && water.Overlaps(corner, corner + new Vector2(cell));
                        continue;
                    }
                    if (run)
                    {
                        var path = new Vector3[i - open + 1];
                        float length = 0f;
                        bool decked = false;
                        for (int k = 0; k < path.Length; k++)
                        {
                            var q = chain[open + k];
                            float deck = world.DeckSurfaceAt(q.X, q.Y, null);
                            decked |= !float.IsNaN(deck);
                            path[k] = new Vector3(q.X, q.Y, float.IsNaN(deck) ? world.GroundHeightAt(q.X, q.Y) : deck);
                            if (k > 0) length += Vector3.Distance(path[k - 1], path[k]);
                        }
                        Vector3 a = path[0], b = path[^1];
                        var carriers = CarriedBy(bridges, segmentOf, open + 1, i);
                        int flag = wet && !decked && carriers.Length == 0 ? NavPolyFlags.Ford : NavPolyFlags.Cross;
                        // ⭐⭐ CE-3853 (backend, R-3134) — a FORD link carries its water's depth band as its area: the deepest water along the road run (RoadWater.DeepestAlong,
                        //   the V-6 rule on the road's own line), so the vehicle filter opens it exactly as a fine-mesh road ford (WaterCrossing.OpensRoadFordArea)
                        int area = flag == NavPolyFlags.Ford ? WaterCrossing.AreaOf(RoadWater.DeepestAlong(world, path), brook: false) : 63;
                        list.Add(new Crossing(new JumpLinks.Link(a.X, a.Z, a.Y, b.X, b.Z, b.Y, FirstUserId + list.Count, flag, Area: area), path, length, carriers));
                        run = false; wet = false;
                    }
                    open = i;
                }
            }
            return list;
        }

        /// <summary>The keys of the bridges one of whose road segments is among <paramref name="segmentOf"/>[<paramref name="from"/>..<paramref name="to"/>].</summary>
        private static string[] CarriedBy(IReadOnlyList<OverlayBridge>? bridges, int[] segmentOf, int from, int to)
        {
            if (bridges == null || bridges.Count == 0) return Array.Empty<string>();
            var keys = new List<string>();
            foreach (var b in bridges)
                for (int k = from; k <= to; k++)
                    if (Array.IndexOf(b.Segments, segmentOf[k]) >= 0) { keys.Add(b.Key); break; }
            return keys.ToArray();
        }

        private static bool InAnInset(TerrainWorld world, Vector2 p)
        {
            var insets = world.Insets;
            for (int i = 0; i < insets.Count; i++) if (!insets[i].Whole && insets[i].InRect(p.X, p.Y)) return true;
            return false;
        }
    }
}
