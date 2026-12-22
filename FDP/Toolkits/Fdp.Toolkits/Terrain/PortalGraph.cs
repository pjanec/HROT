using System;
using System.Collections.Generic;
using System.Numerics;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐ <c>CE-13076</c> — one opening of a building's room graph as a search node: where it is crossed, the building, the two rooms it joins
    /// (<see cref="PortalGraph.Outside"/> = outside) and the extra cost of passing it (<see cref="float.PositiveInfinity"/> = it cannot be passed).
    /// </summary>
    public readonly record struct PortalNode(Vector3 At, int Building, int RoomA, int RoomB, float Penalty, int Portal = -1);

    /// <summary>
    /// ⭐⭐ <c>CE-13076</c> (docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md §13.9) — THE room-to-room search over buildings' room / portal
    /// graphs (<see cref="BuildingLayout"/>): Dijkstra over the openings, the corner at an opening charged when the path leaves it. ⭐ ONE search
    /// (ruling 9): hearing (<c>SoundPaths</c>, AQ106 — a closed door or an intact pane costs its sound loss) and a drone flying indoors
    /// (<c>IndoorFlight</c> — a closed door, an intact pane cannot be passed) differ only in each node's <see cref="PortalNode.Penalty"/>.
    /// Extracted unchanged from <c>SoundPaths.ThroughOpenings</c>. ⛔ No allocation in the steady state (per-thread scratch, R-2084).
    /// </summary>
    public static class PortalGraph
    {
        /// <summary>A room index of −1, and a building index of −1: outside every building.</summary>
        public const int Outside = -1;

        [ThreadStatic] private static float[]? t_cost;
        [ThreadStatic] private static int[]? t_pred;
        [ThreadStatic] private static bool[]? t_done;

        /// <summary>Where <paramref name="p"/> is: (building, room) of building <paramref name="b"/>, or (<see cref="Outside"/>, <see cref="Outside"/>).</summary>
        public static (int Building, int Room) Locate(TerrainWorld world, int b, Vector3 p)
        {
            if (b < 0) return (Outside, Outside);
            var layout = BuildingLayoutCache.Of(world, b);
            int level = Math.Max(0, layout.LevelAt(p.Z));
            var xy = new Vector2(p.X, p.Y);
            int room = layout.RoomAt(xy, level);
            if (room < 0) room = layout.RoomNear(xy, level, 1f);
            return room < 0 ? (Outside, Outside) : (b, room);
        }

        /// <summary>Can a point at <paramref name="loc"/> reach opening <paramref name="n"/> without passing another opening?</summary>
        public static bool Reaches((int Building, int Room) loc, in PortalNode n)
            => loc.Building == Outside ? n.RoomB == Outside
             : n.Building == loc.Building && (n.RoomA == loc.Room || n.RoomB == loc.Room);

        /// <summary>Are two openings in one space (a room they share, or OUTSIDE)?</summary>
        public static bool Adjacent(in PortalNode a, in PortalNode b)
        {
            if (a.RoomB == Outside && b.RoomB == Outside) return true;   // through OUTSIDE (any buildings)
            if (a.Building != b.Building) return false;
            return a.RoomA == b.RoomA || a.RoomA == b.RoomB && b.RoomB != Outside || a.RoomB != Outside && (a.RoomB == b.RoomA || a.RoomB == b.RoomB);
        }

        /// <summary>Does the path turn a corner at <paramref name="b"/> (in plan, sharper than <paramref name="cosCorner"/>)?</summary>
        public static bool Turns(Vector3 a, Vector3 b, Vector3 c, float cosCorner)
        {
            var u = new Vector2(b.X - a.X, b.Y - a.Y); var v = new Vector2(c.X - b.X, c.Y - b.Y);
            float lu = u.Length(), lv = v.Length();
            if (lu < 1e-3f || lv < 1e-3f) return false;   // a vertical step (a stair) or a point on the opening: no turn in plan
            return Vector2.Dot(u, v) / (lu * lv) < cosCorner;
        }

        /// <summary>
        /// The cheapest way from <paramref name="source"/> (at <paramref name="from"/>) to <paramref name="target"/> (at <paramref name="to"/>) through
        /// <paramref name="nodes"/>: false when none; else <paramref name="chain"/> holds the openings passed, SOURCE FIRST (indices into
        /// <paramref name="nodes"/>), and <paramref name="cost"/> the path's metres + penalties + corners.
        /// </summary>
        public static bool Search(List<PortalNode> nodes, (int Building, int Room) from, (int Building, int Room) to, Vector3 source, Vector3 target,
                                  float cornerPenalty, float cosCorner, List<int> chain, out float cost)
        {
            chain.Clear();
            cost = float.PositiveInfinity;
            int n = nodes.Count;
            if (n == 0) return false;
            var c = t_cost is { } c0 && c0.Length >= n ? c0 : (t_cost = new float[Math.Max(n, 64)]);
            var pred = t_pred is { } p0 && p0.Length >= n ? p0 : (t_pred = new int[Math.Max(n, 64)]);
            var done = t_done is { } q0 && q0.Length >= n ? q0 : (t_done = new bool[Math.Max(n, 64)]);
            for (int i = 0; i < n; i++)
            {
                done[i] = false; pred[i] = -2;
                c[i] = Reaches(from, nodes[i]) ? Vector3.Distance(source, nodes[i].At) + nodes[i].Penalty : float.PositiveInfinity;
                if (!float.IsPositiveInfinity(c[i])) pred[i] = -1;   // −1 = the source
            }
            // Dijkstra over ~10–50 nodes; the corner at a node is charged when the path leaves it (its turn needs the next point)
            int best = -1; float bestCost = float.PositiveInfinity;
            for (int round = 0; round < n; round++)
            {
                int u = -1; float cu = float.PositiveInfinity;
                for (int i = 0; i < n; i++) if (!done[i] && c[i] < cu) { cu = c[i]; u = i; }
                if (u < 0) break;
                done[u] = true;
                var prevAt = pred[u] >= 0 ? nodes[pred[u]].At : source;
                if (Reaches(to, nodes[u]))
                {
                    float total = cu + Vector3.Distance(nodes[u].At, target) + (Turns(prevAt, nodes[u].At, target, cosCorner) ? cornerPenalty : 0f);
                    if (total < bestCost) { bestCost = total; best = u; }
                }
                for (int v = 0; v < n; v++)
                {
                    if (done[v] || v == u || !Adjacent(nodes[u], nodes[v])) continue;
                    float cv = cu + Vector3.Distance(nodes[u].At, nodes[v].At) + nodes[v].Penalty
                             + (Turns(prevAt, nodes[u].At, nodes[v].At, cosCorner) ? cornerPenalty : 0f);
                    if (cv < c[v]) { c[v] = cv; pred[v] = u; }
                }
            }
            if (best < 0) return false;
            for (int i = best; i >= 0; i = pred[i]) chain.Add(i);
            chain.Reverse();
            cost = bestCost;
            return true;
        }
    }
}
