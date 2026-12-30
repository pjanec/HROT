using System;
using System.Numerics;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Perception.Sensors
{
    /// <summary>
    /// ⭐⭐ <c>CE-13358</c> (TrenchDefend; 📄 docs/designs/modern-front/DESIGN_Trench_Fighting.md §9.3a) — the trench's "sixth sense", the same shape as the
    /// building's <see cref="RoomAlert"/> and answered through the same hearing path. 🔒 User <c>2026-12-30</c>: <i>"The defenders should be active, even in case
    /// when the attackers simply jump in to their range … they should respond and fight the attacker"</i> · <i>"they simply hear the fight that is happening
    /// in another segment of the trench … if the attacker jumps in the trench behind their back … they should turn, they should feel him"</i>.
    /// <para>A listener standing ON THE BOARDS of a trench (on its line, his feet at the boards' height) hears an enemy who is on the boards too:
    /// B — within <see cref="FeelMetres"/>: clearly, at his TRUE position (he lands beside him, even behind); A — MOVING within <see cref="ReachMetres"/> ALONG the
    /// trench, round a bend: at the corner of the listener's own leg he will come round (the expected point of arrival), marked heard round a corner.</para>
    /// <para>⛔ TRENCH ONLY (user, <c>2026-12-30</c>: "make sure it works for the trenches only"): a listener off a trench's boards gets an inactive alert,
    /// and nothing in a building changes. Muscle-side, from the derived <see cref="TrenchSections"/> (the brain never reads the terrain, R-4405). ⭐ No
    /// allocation (R-2084): a struct, index loops, a stack buffer for the walk.</para>
    /// </summary>
    public readonly struct TrenchAlert
    {
        /// <summary>How far off a trench's line (m) a man still stands on its boards (the boards are 2 m wide).</summary>
        public const float OnBoardsMetres = 1.2f;
        /// <summary>How near the boards' height (m, <see cref="FightingPositions.BoardZ"/>) his feet must be to stand ON them. ⛔ Not "below the ground
        /// here": 📐 measured on the CE-13043 trench, the heightfield carries the V itself (−0.89 m at the line) while the boards lie at 0.5 m and the
        /// ground round the trench at 2.0 m.</summary>
        public const float BoardToleranceMetres = 0.5f;
        /// <summary>B — within this (m) he FEELS him, whatever the bends and whether he moves: the man who lands beside him.</summary>
        public const float FeelMetres = 6f;
        /// <summary>A — how far along the trench (m) the steps of a man coming are heard.</summary>
        public const float ReachMetres = 30f;
        /// <summary>Below this speed (m/s) a man further than <see cref="FeelMetres"/> is not coming.</summary>
        public const float MinSpeed = 0.3f;
        /// <summary>The walk's node budget (a trench network larger than this is walked only up to it).</summary>
        public const int MaxNodes = 256;

        private readonly TrenchSections? _t;
        private readonly TerrainWorld? _w;
        private readonly int _edge;
        private readonly float _u;
        private readonly Vector3 _at;

        private TrenchAlert(TrenchSections t, TerrainWorld w, int edge, float u, Vector3 at) { _t = t; _w = w; _edge = edge; _u = u; _at = at; }

        /// <summary>Is the listener on a trench's boards (else nothing is ever <see cref="Alerts"/>)?</summary>
        public bool Active => _t != null;

        /// <summary>The listener with his feet at <paramref name="feet"/>: active only ON THE BOARDS of a trench.</summary>
        public static TrenchAlert At(TerrainWorld? world, Vector3 feet)
        {
            if (world == null || world.GroundShapes.Count == 0) return default;
            var t = TrenchSections.Of(world);
            if (t.EdgeA.Length == 0 || !OnBoards(world, t, feet, out int e, out float u)) return default;
            return new TrenchAlert(t, world, e, u, feet);
        }

        private static bool OnBoards(TerrainWorld w, TrenchSections t, Vector3 p, out int edge, out float u)
            => t.Snap(new Vector2(p.X, p.Y), OnBoardsMetres, out edge, out u)
               && MathF.Abs(p.Z - FightingPositions.BoardZ(w, new Vector2(p.X, p.Y))) <= BoardToleranceMetres;

        /// <summary>
        /// Is an enemy with his feet at <paramref name="at"/>, moving at <paramref name="velocity"/>, heard by this listener — and where: B his true position
        /// (<paramref name="roundACorner"/> false), A the corner he will come round (true)?
        /// </summary>
        public bool Alerts(Vector3 at, Vector3 velocity, out Vector3 point, out bool roundACorner)
        {
            point = default; roundACorner = false;
            var t = _t; var w = _w;
            if (t == null || w == null || !OnBoards(w, t, at, out int e2, out float u2)) return false;
            if (Vector3.Distance(at, _at) <= FeelMetres) { point = at; return true; }                 // B — he feels him
            if (velocity.LengthSquared() < MinSpeed * MinSpeed) return false;
            if (e2 == _edge)                                                                           // the same straight leg: he SEES along it
            {
                if (MathF.Abs(u2 - _u) * t.EdgeLength[_edge] > ReachMetres) return false;
                point = at; return true;
            }
            // A — walk the trench from the two ends of the listener's own leg; the end the shortest way leaves by is where he will appear
            int n = t.Nodes.Length;
            if (n > MaxNodes) n = MaxNodes;
            Span<float> dist = stackalloc float[n];
            Span<int> first = stackalloc int[n];
            Span<bool> done = stackalloc bool[n];
            for (int i = 0; i < n; i++) { dist[i] = float.MaxValue; first[i] = -1; }
            int a = t.EdgeA[_edge], b = t.EdgeB[_edge];
            float len = t.EdgeLength[_edge];
            if (a < n) { dist[a] = _u * len; first[a] = a; }
            if (b < n && (1f - _u) * len < dist[b]) { dist[b] = (1f - _u) * len; first[b] = b; }
            for (int round = 0; round < n; round++)
            {
                int v = -1; float best = float.MaxValue;
                for (int i = 0; i < n; i++) if (!done[i] && dist[i] < best) { best = dist[i]; v = i; }
                if (v < 0 || best > ReachMetres) break;
                done[v] = true;
                for (int k = 0; k < t.Degree(v); k++)
                {
                    int edge = t.Leg(v, k);
                    if (edge == _edge) continue;
                    int o = t.Other(edge, v);
                    if (o >= n) continue;
                    float d = best + t.EdgeLength[edge];
                    if (d < dist[o]) { dist[o] = d; first[o] = first[v]; }
                }
            }
            int a2 = t.EdgeA[e2], b2 = t.EdgeB[e2];
            float len2 = t.EdgeLength[e2];
            float viaA = a2 < n && dist[a2] < float.MaxValue ? dist[a2] + u2 * len2 : float.MaxValue;
            float viaB = b2 < n && dist[b2] < float.MaxValue ? dist[b2] + (1f - u2) * len2 : float.MaxValue;
            float along = MathF.Min(viaA, viaB);
            if (along > ReachMetres) return false;
            int corner = viaA <= viaB ? first[a2] : first[b2];
            if (corner < 0) return false;
            point = t.Nodes[corner];
            roundACorner = true;
            return true;
        }
    }
}
