using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using Fdp.Toolkit.Spatial.Eqs;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐⭐ <c>CE-13043</c> (📄 docs/designs/modern-front/DESIGN_Trench_Fighting.md §9.1 TF-1′, §11.2 R-2 / R-3 / R-8) — THE one derivation of a world's TRENCH NETWORK, as
    /// <see cref="FightingPositions"/> is of its bays: every V earthwork that is a trench (<see cref="FightingPositions.IsTrench"/>) as a graph of its centreline vertices on the boards
    /// (<see cref="FightingPositions.BoardZ"/>) and its segments. Shared vertices merge; a trench ending within <see cref="JoinM"/> of another's line splits that line (a T);
    /// a bunker's door within <see cref="DoorReachM"/> of a trench joins it by a spur (<see cref="CoverKind.BunkerDoor"/>). A vertex is an END (one leg), a JUNCTION (three or more)
    /// or a CORNER (two legs turning more than <see cref="CornerMinDegrees"/>); a straight vertex is walked through and never answered.
    /// Built once per world object (a bake makes a new one) and read by the trench EQS templates on the solver's thread (<see cref="TrenchPointsGenerator"/>) — the brain never
    /// reads the terrain (R-4405). ⛔ Only V trenches: the older Ditch-mode quads (one quad per segment) carry no line to join.
    /// </summary>
    public sealed class TrenchSections
    {
        /// <summary>Vertices nearer than this (m) are one vertex.</summary>
        public const float MergeM = 0.75f;
        /// <summary>A trench END within this (m) of another trench's line joins it there (a T junction): half a trench's width and a margin.</summary>
        public const float JoinM = 1.25f;
        /// <summary>A bend sharper than this (degrees) is a corner.</summary>
        public const float CornerMinDegrees = 15f;
        /// <summary>A bunker's door within this (m) of a trench's line is on that trench.</summary>
        public const float DoorReachM = 3f;
        /// <summary>A man within this (m, horizontal) of a trench's line is IN it (a query snaps him onto it).</summary>
        public const float SnapM = 2.5f;

        private static readonly ConditionalWeakTable<TerrainWorld, TrenchSections> s_cache = new();

        /// <summary>The vertices (on the boards; a door at its sill).</summary>
        public Vector3[] Nodes { get; }
        /// <summary>Each vertex's kind; <see cref="CoverKind.Cover"/> = a straight vertex (not an answer).</summary>
        public CoverKind[] Kinds { get; }
        /// <summary>The segments' end vertices.</summary>
        public int[] EdgeA { get; }
        /// <inheritdoc cref="EdgeA"/>
        public int[] EdgeB { get; }
        /// <summary>The segments' lengths (m, horizontal).</summary>
        public float[] EdgeLength { get; }
        /// <summary>A <see cref="CoverKind.BunkerDoor"/> vertex's heading INTO its bunker (from the door towards the bunker's centre); zero for every other vertex.</summary>
        public Vector2[] Into { get; }
        private readonly int[] _adjStart, _adjEdge;   // CSR: the edges of vertex v are _adjEdge[_adjStart[v] .. _adjStart[v + 1])

        private TrenchSections(Vector3[] nodes, CoverKind[] kinds, Vector2[] into, int[] a, int[] b, float[] len, int[] adjStart, int[] adjEdge)
        {
            Nodes = nodes; Kinds = kinds; Into = into; EdgeA = a; EdgeB = b; EdgeLength = len; _adjStart = adjStart; _adjEdge = adjEdge;
        }

        /// <summary>The number of legs (segments) at vertex <paramref name="v"/>.</summary>
        public int Degree(int v) => _adjStart[v + 1] - _adjStart[v];
        /// <summary>The <paramref name="k"/>-th leg (edge index) at vertex <paramref name="v"/>.</summary>
        public int Leg(int v, int k) => _adjEdge[_adjStart[v] + k];
        /// <summary>The other end of edge <paramref name="e"/> from <paramref name="v"/>.</summary>
        public int Other(int e, int v) => EdgeA[e] == v ? EdgeB[e] : EdgeA[e];

        /// <summary>The heading (horizontal unit vector) of leg <paramref name="e"/> leaving vertex <paramref name="v"/>.</summary>
        public Vector2 HeadingOf(int v, int e)
        {
            var d = new Vector2(Nodes[Other(e, v)].X - Nodes[v].X, Nodes[Other(e, v)].Y - Nodes[v].Y);
            return d.LengthSquared() > 1e-8f ? Vector2.Normalize(d) : Vector2.UnitX;
        }

        /// <summary>⭐ R-2 — a leg's heading packed for <see cref="EqsResult.SignatureToken"/>: the angle from +X, counter-clockwise, in 65 536 steps (≈ 0.0055°).</summary>
        public static ushort EncodeHeading(Vector2 heading)
        {
            float a = MathF.Atan2(heading.Y, heading.X);
            if (a < 0f) a += 2f * MathF.PI;
            return (ushort)((int)MathF.Round(a / (2f * MathF.PI) * 65536f) & 0xFFFF);
        }

        /// <summary>The heading a trench answer's <see cref="EqsResult.SignatureToken"/> carries (unit vector).</summary>
        public static Vector2 DecodeHeading(ushort token)
        {
            float a = token / 65536f * 2f * MathF.PI;
            return new Vector2(MathF.Cos(a), MathF.Sin(a));
        }

        /// <summary>The trench network of <paramref name="world"/> — built on the first ask, then cached for that world object.</summary>
        public static TrenchSections Of(TerrainWorld world) => s_cache.GetValue(world, Build);

        /// <summary>The nearest point ON a trench's line to <paramref name="p"/> within <paramref name="maxM"/>: its edge and the fraction along it (from <see cref="EdgeA"/>).</summary>
        public bool Snap(Vector2 p, float maxM, out int edge, out float t)
        {
            edge = -1; t = 0f; float best = maxM * maxM;
            for (int e = 0; e < EdgeA.Length; e++)
            {
                var a = new Vector2(Nodes[EdgeA[e]].X, Nodes[EdgeA[e]].Y); var b = new Vector2(Nodes[EdgeB[e]].X, Nodes[EdgeB[e]].Y);
                var ab = b - a; float l2 = ab.LengthSquared();
                float u = l2 > 1e-8f ? Math.Clamp(Vector2.Dot(p - a, ab) / l2, 0f, 1f) : 0f;
                float d2 = Vector2.DistanceSquared(p, a + ab * u);
                if (d2 <= best) { best = d2; edge = e; t = u; }
            }
            return edge >= 0;
        }

        // ── the build (once per world) ─────────────────────────────────────────────────────────────

        private static TrenchSections Build(TerrainWorld world)
        {
            var pts = new List<Vector2>();            // vertices (2-D) while building
            var edges = new List<(int A, int B)>();
            int Vertex(Vector2 p)
            {
                for (int i = 0; i < pts.Count; i++) if (Vector2.DistanceSquared(pts[i], p) < MergeM * MergeM) return i;
                pts.Add(p); return pts.Count - 1;
            }
            foreach (var s in world.GroundShapes)
            {
                if (s.Mode != GroundShapeMode.V || !FightingPositions.IsTrench(s) || s.Polygon.Length < 2) continue;
                int prev = Vertex(s.Polygon[0]);
                for (int i = 1; i < s.Polygon.Length; i++)
                {
                    int v = Vertex(s.Polygon[i]);
                    if (v != prev && !edges.Contains((prev, v)) && !edges.Contains((v, prev))) edges.Add((prev, v));
                    prev = v;
                }
            }
            // a T: an end vertex near another edge's line splits that edge there
            for (int v = 0; v < pts.Count; v++)
            {
                if (DegreeOf(edges, v) != 1) continue;
                for (int e = 0; e < edges.Count; e++)
                {
                    var (a, b) = edges[e];
                    if (a == v || b == v) continue;
                    var ab = pts[b] - pts[a]; float l2 = ab.LengthSquared(); if (l2 < 1e-6f) continue;
                    float u = Vector2.Dot(pts[v] - pts[a], ab) / l2;
                    if (u <= 0.02f || u >= 0.98f) continue;   // near a vertex: the merge took it, or it is a corner
                    if (Vector2.Distance(pts[v], pts[a] + ab * u) > JoinM) continue;
                    pts[v] = pts[a] + ab * u;               // the end itself becomes the tee, on the other trench's line
                    edges[e] = (a, v); edges.Add((v, b));
                    break;
                }
            }
            int trenchVertices = pts.Count;
            // a bunker's door on a trench: a spur from the nearest point of the trench's line
            var doorAt = new Dictionary<int, (Vector2 Door, float SillZ, Vector2 Into)>();
            foreach (var door in world.Doors)
            {
                var bunker = BunkerOf(world, door.Center);
                if (bunker == null) continue;
                int best = -1; float bestU = 0f, bestD = DoorReachM;
                for (int e = 0; e < edges.Count; e++)
                {
                    var (a, b) = edges[e];
                    if (a >= trenchVertices || b >= trenchVertices) continue;
                    var ab = pts[b] - pts[a]; float l2 = ab.LengthSquared(); if (l2 < 1e-6f) continue;
                    float u = Math.Clamp(Vector2.Dot(door.Center - pts[a], ab) / l2, 0f, 1f);
                    float d = Vector2.Distance(door.Center, pts[a] + ab * u);
                    if (d < bestD) { bestD = d; best = e; bestU = u; }
                }
                if (best < 0) continue;
                var (ea, eb) = edges[best];
                var at = pts[ea] + (pts[eb] - pts[ea]) * bestU;
                int on = Vertex(at);
                if (on == pts.Count - 1 && on != ea && on != eb) { edges[best] = (ea, on); edges.Add((on, eb)); }
                int dv = pts.Count; pts.Add(door.Center);
                edges.Add((on, dv));
                var into = bunker.Position - door.Center;
                doorAt[dv] = (door.Center, door.SillZ, into.LengthSquared() > 1e-6f ? Vector2.Normalize(into) : Vector2.UnitX);
            }
            // CSR adjacency, kinds, heights
            int n = pts.Count;
            var adjStart = new int[n + 1];
            foreach (var (a, b) in edges) { adjStart[a + 1]++; adjStart[b + 1]++; }
            for (int i = 0; i < n; i++) adjStart[i + 1] += adjStart[i];
            var fill = new int[n]; var adjEdge = new int[edges.Count * 2];
            var ea2 = new int[edges.Count]; var eb2 = new int[edges.Count]; var len = new float[edges.Count];
            for (int e = 0; e < edges.Count; e++)
            {
                var (a, b) = edges[e];
                ea2[e] = a; eb2[e] = b; len[e] = Vector2.Distance(pts[a], pts[b]);
                adjEdge[adjStart[a] + fill[a]++] = e; adjEdge[adjStart[b] + fill[b]++] = e;
            }
            var nodes = new Vector3[n]; var kinds = new CoverKind[n]; var intoOf = new Vector2[n];
            for (int v = 0; v < n; v++)
            {
                if (doorAt.TryGetValue(v, out var door)) { nodes[v] = new Vector3(door.Door, door.SillZ); kinds[v] = CoverKind.BunkerDoor; intoOf[v] = door.Into; continue; }
                nodes[v] = new Vector3(pts[v], FightingPositions.BoardZ(world, pts[v]));
                int deg = adjStart[v + 1] - adjStart[v];
                int trenchLegs = 0; for (int k = adjStart[v]; k < adjStart[v + 1]; k++) if (!doorAt.ContainsKey(ea2[adjEdge[k]] == v ? eb2[adjEdge[k]] : ea2[adjEdge[k]])) trenchLegs++;
                kinds[v] = trenchLegs <= 1 ? CoverKind.TrenchEnd
                         : trenchLegs >= 3 ? CoverKind.TrenchJunction
                         : Turn(pts, ea2, eb2, adjEdge, adjStart, doorAt, v) > CornerMinDegrees ? CoverKind.TrenchCorner
                         : CoverKind.Cover;   // straight (a door's spur on a straight stretch leaves it straight)
                _ = deg;
            }
            return new TrenchSections(nodes, kinds, intoOf, ea2, eb2, len, adjStart, adjEdge);
        }

        private static int DegreeOf(List<(int A, int B)> edges, int v)
        {
            int d = 0; foreach (var (a, b) in edges) if (a == v || b == v) d++;
            return d;
        }

        /// <summary>The bend (degrees) between a two-leg vertex's trench legs (a door's spur not counted).</summary>
        private static float Turn(List<Vector2> pts, int[] ea, int[] eb, int[] adjEdge, int[] adjStart, Dictionary<int, (Vector2, float, Vector2)> doors, int v)
        {
            Span<Vector2> dir = stackalloc Vector2[2]; int k = 0;
            for (int i = adjStart[v]; i < adjStart[v + 1] && k < 2; i++)
            {
                int e = adjEdge[i]; int o = ea[e] == v ? eb[e] : ea[e];
                if (doors.ContainsKey(o)) continue;
                var d = pts[o] - pts[v]; if (d.LengthSquared() < 1e-8f) continue;
                dir[k++] = Vector2.Normalize(d);
            }
            if (k < 2) return 0f;
            float straight = MathF.Acos(Math.Clamp(Vector2.Dot(dir[0], -dir[1]), -1f, 1f));   // 0 = the two legs run on as one line
            return straight * 180f / MathF.PI;
        }

        /// <summary>The bunker (a <see cref="DitchPresets.BunkerTemplate"/> building) whose footprint holds or touches <paramref name="door"/>; null when none.</summary>
        private static TerrainBuilding? BunkerOf(TerrainWorld world, Vector2 door)
        {
            foreach (var b in world.Buildings)
            {
                if (!string.Equals(b.Template, DitchPresets.BunkerTemplate, StringComparison.Ordinal)) continue;
                if (Vector2.Distance(b.Position, door) <= BunkerReachM) return b;
            }
            return null;
        }

        /// <summary>A door this near (m) a bunker's centre is that bunker's (the bunker is a 4 × 3 m room).</summary>
        public const float BunkerReachM = 4f;
    }
}
