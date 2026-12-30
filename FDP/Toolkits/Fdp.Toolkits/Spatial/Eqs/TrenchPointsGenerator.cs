using System;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Spatial.Eqs
{
    /// <summary>⭐ <c>CE-13043</c> — which trench question a <see cref="TrenchPointsGenerator"/> answers.</summary>
    public enum TrenchQuestion : byte
    {
        /// <summary>The vertices ALONG the trench ahead of the self — towards the ask's point 1 when set, else the way he faces — branches included (the attacker's file).</summary>
        Ahead = 0,
        /// <summary>Every vertex within the radius ALONG the trench, both ways (the defender's corners).</summary>
        Near = 1,
        /// <summary>ONE result at the ask's point 1 (snapped onto the trench): the distance along the trench from the self, as <c>SearchRadius − Score</c> (R-8).</summary>
        Distance = 2,
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13043</c> (📄 docs/designs/modern-front/DESIGN_Trench_Fighting.md §9.1 TF-1′, §11.2 R-2 / R-3 / R-8) — trench vertices as EQS answers, from the ONE trench network
    /// (<see cref="TrenchSections.Of"/>). The self is snapped onto the trench line (within <see cref="TrenchSections.SnapM"/>; not in a trench ⇒ no answer); distances are ALONG the trench
    /// (a walk over its legs, never straight-line). One result per LEG leaving a vertex — <see cref="EqsResult.Kind"/> its kind (corner, junction, end, bunker door),
    /// <see cref="EqsResult.SignatureToken"/> the leg's heading (<see cref="TrenchSections.EncodeHeading"/>; R-2: never in <c>Flags</c>), <see cref="EqsResult.Score"/> =
    /// SearchRadius − the distance along the trench, so the NEAREST ranks first (R-3). <see cref="TrenchQuestion.Ahead"/> leaves out the leg he came along (except at an END, its only
    /// leg). A walk of the small graph with per-thread buffers: no allocation once warm.
    /// </summary>
    public sealed class TrenchPointsGenerator : IEqsGenerator
    {
        /// <summary>What it answers.</summary>
        public TrenchQuestion Question { get; set; }

        /// <summary>A self within this (m) of a vertex stands AT it: <see cref="TrenchQuestion.Ahead"/> leaves by its legs that face his way.</summary>
        public const float AtVertexM = 0.75f;

        [ThreadStatic] private static float[]? t_dist;
        [ThreadStatic] private static int[]? t_via;
        [ThreadStatic] private static bool[]? t_done;

        /// <inheritdoc/>
        public int Generate(Entity observer, ref EqsSensor sensor, ISimulationView view, Span<EqsResult> candidates)
        {
            if (view is not EntityRepository repo || candidates.Length == 0) return 0;
            if (!EqsContext.SelfPosition(repo, observer, sensor, out var selfPos)) return 0;
            if (EqsTerrainSight.World(repo) is not { } world) return 0;
            var net = TrenchSections.Of(world);
            if (net.Nodes.Length == 0) return 0;
            var self2 = new Vector2(selfPos.X, selfPos.Y);
            if (!net.Snap(self2, TrenchSections.SnapM, out int e0, out float t0)) return 0;
            bool hasPoint = (sensor.ContextPointMask & EqsSensor.Point1Bit) != 0;
            float reach = sensor.SearchRadius;

            int n = net.Nodes.Length;
            var dist = t_dist is { } d0 && d0.Length >= n ? d0 : (t_dist = new float[Math.Max(n, 64)]);
            var via = t_via is { } v0 && v0.Length >= n ? v0 : (t_via = new int[Math.Max(n, 64)]);
            var done = t_done is { } b0 && b0.Length >= n ? b0 : (t_done = new bool[Math.Max(n, 64)]);
            for (int i = 0; i < n; i++) { dist[i] = float.PositiveInfinity; via[i] = -1; done[i] = false; }

            int a0 = net.EdgeA[e0], b0e = net.EdgeB[e0];
            float len0 = net.EdgeLength[e0];
            if (Question == TrenchQuestion.Ahead)
            {
                var way = hasPoint ? new Vector2(sensor.ContextPoint1.X, sensor.ContextPoint1.Y) - self2 : Facing(repo, EqsContext.Self(repo, observer, sensor));
                if (way.LengthSquared() < 1e-6f) return 0;
                way = Vector2.Normalize(way);
                float toA = t0 * len0, toB = (1f - t0) * len0;
                int at = toA <= AtVertexM ? a0 : toB <= AtVertexM ? b0e : -1;
                // ⭐ the walk never comes BACK through where he stands (📐 the golden: from a corner up the north leg it walked on from the tee, back down through his own
                //   corner, and answered the end behind him): his own vertex, or the end of his leg behind him, is closed before the walk
                if (at >= 0)
                {
                    done[at] = true;
                    // standing at a vertex: leave by each of its legs that faces his way
                    for (int k = 0; k < net.Degree(at); k++)
                    {
                        int leg = net.Leg(at, k);
                        if (Vector2.Dot(net.HeadingOf(at, leg), way) <= 0f) continue;
                        int o = net.Other(leg, at);
                        Seed(dist, via, o, net.EdgeLength[leg], leg);
                    }
                }
                else
                {
                    var ab = new Vector2(net.Nodes[b0e].X - net.Nodes[a0].X, net.Nodes[b0e].Y - net.Nodes[a0].Y);
                    if (Vector2.Dot(ab, way) >= 0f) { Seed(dist, via, b0e, toB, e0); done[a0] = true; }
                    else { Seed(dist, via, a0, toA, e0); done[b0e] = true; }
                }
            }
            else
            {
                Seed(dist, via, a0, t0 * len0, e0);
                Seed(dist, via, b0e, (1f - t0) * len0, e0);
            }
            Walk(net, dist, via, done, n, reach);

            if (Question == TrenchQuestion.Distance)
            {
                if (!hasPoint) return 0;
                var p1 = new Vector2(sensor.ContextPoint1.X, sensor.ContextPoint1.Y);
                if (!net.Snap(p1, TrenchSections.SnapM, out int e1, out float t1)) return 0;
                float along = e1 == e0 ? MathF.Abs(t1 - t0) * net.EdgeLength[e0]
                    : MathF.Min(dist[net.EdgeA[e1]] + t1 * net.EdgeLength[e1], dist[net.EdgeB[e1]] + (1f - t1) * net.EdgeLength[e1]);
                if (!(along <= reach)) return 0;
                var a = net.Nodes[net.EdgeA[e1]]; var b = net.Nodes[net.EdgeB[e1]];
                var on = a + (b - a) * t1;
                candidates[0] = new EqsResult { EntityId = 0, PositionX = on.X, PositionY = on.Y, PositionZ = on.Z, Score = reach - along };
                return 1;
            }

            int count = 0;
            for (int v = 0; v < n && count < candidates.Length; v++)
            {
                if (!(dist[v] <= reach) || net.Kinds[v] == CoverKind.Cover) continue;
                int deg = net.Degree(v);
                for (int k = 0; k < deg && count < candidates.Length; k++)
                {
                    int leg = net.Leg(v, k);
                    if (Question == TrenchQuestion.Ahead && leg == via[v] && deg > 1) continue;   // not back the way he came (an end's only leg stays)
                    var heading = net.Kinds[v] == CoverKind.BunkerDoor ? net.Into[v] : net.HeadingOf(v, leg);
                    var at = net.Nodes[v];
                    candidates[count++] = new EqsResult
                    {
                        EntityId = 0, PositionX = at.X, PositionY = at.Y, PositionZ = at.Z,
                        Score = reach - dist[v],
                        Kind = EqsResult.EncodeKind(net.Kinds[v]),
                        SignatureToken = TrenchSections.EncodeHeading(heading),
                    };
                }
            }
            return count;
        }

        private static void Seed(float[] dist, int[] via, int v, float d, int edge)
        {
            if (d < dist[v]) { dist[v] = d; via[v] = edge; }
        }

        /// <summary>The walk over the legs (a small graph: a scan, no heap).</summary>
        private static void Walk(TrenchSections net, float[] dist, int[] via, bool[] done, int n, float reach)
        {
            while (true)
            {
                int u = -1; float best = float.PositiveInfinity;
                for (int i = 0; i < n; i++) if (!done[i] && dist[i] < best) { best = dist[i]; u = i; }
                if (u < 0 || best > reach) return;
                done[u] = true;
                for (int k = 0; k < net.Degree(u); k++)
                {
                    int leg = net.Leg(u, k); int o = net.Other(leg, u);
                    if (done[o]) continue;   // walked already, or closed behind him (TrenchQuestion.Ahead)
                    float nd = best + net.EdgeLength[leg];
                    if (nd < dist[o]) { dist[o] = nd; via[o] = leg; }
                }
            }
        }

        private static Vector2 Facing(EntityRepository repo, Entity self)
        {
            if (self.IsNull || !repo.HasComponent<SimTransform>(self)) return Vector2.Zero;
            var f = Vector3.Transform(Vector3.UnitX, (Quaternion)repo.GetComponentRO<SimTransform>(self).Rotation);
            return new Vector2(f.X, f.Y);
        }
    }
}
