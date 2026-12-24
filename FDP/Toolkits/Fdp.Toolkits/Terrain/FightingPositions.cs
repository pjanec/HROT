using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices;
using Fdp.Core;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>⭐ <c>CE-13010</c> (MF-1 B-3, FP-3) — what kind of hole a fighting position is.</summary>
    public enum FightingPositionKind : byte { None = 0, Foxhole = 1, Trench = 2 }

    /// <summary>⭐ <c>CE-13010</c> (MF-1 B-3, FP-2) — one place a man fights from in a hole: on its floor at <paramref name="At"/>, the lip he faces
    /// (<paramref name="LipFacing"/>, a horizontal unit vector), the hole's depth below the ground round it.</summary>
    public readonly record struct FightingPosition(Vector3 At, Vector2 LipFacing, float Depth, FightingPositionKind Kind);

    /// <summary>
    /// ⭐⭐ <c>CE-13010</c> (MF-1 B-3, FP-3 / FP-4; R-4405; 📄 docs/designs/modern-front/DESIGN_Fighting_Position.md) — the man is IN a fighting position: its point (the hole's floor), the lip
    /// he faces, its depth, its kind. Written ONLY by the muscle (<c>FightingPositionOccupancySystem</c>, where the terrain is), replicated to the brain's node and recorded: the
    /// brain's one view of a hole — it never reads the terrain (R-4405). Absent ⇒ not in one. Unmanaged (CLAUDE.md "NEW COMPONENTS"): it changes only on entering / leaving.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.FightingPositionOccupant)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct FightingPositionOccupant
    {
        /// <summary>The position's point on the hole's floor (world metres).</summary>
        public Vector3 At;
        /// <summary>The lip he faces (horizontal unit vector): where his fire goes and his head comes up.</summary>
        public Vector2 LipFacing;
        /// <summary>The hole's depth below the ground round it (m).</summary>
        public float Depth;
        /// <summary>Foxhole or trench.</summary>
        public FightingPositionKind Kind;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13010</c> (MF-1 B-3, D-4; 📄 docs/designs/modern-front/DESIGN_Fighting_Position.md FP-1 / FP-2) — THE one derivation of fighting positions: an earthwork IS
    /// its fighting position (a Ditch-mode ground shape, a foxhole or a ditch / trench, deep enough to fight from and not too deep to fire out of). The cover
    /// database's <c>FightingPosition</c> points (the brain's EQS search) and the occupancy test (the muscle) both read THIS list — never a second model of a hole.
    /// A foxhole gives its centre, facing each long side (a pair); a trench a bay every <see cref="BaySpacing"/> m along its floor, facing each bank.
    /// </summary>
    public static class FightingPositions
    {
        /// <summary>The shallowest hole a man fights from (m): a crouch's cover (the ground-cover stance rule, CE-4593).</summary>
        public const float MinDepth = 0.9f;

        /// <summary>The deepest (m): past it he cannot fire over the lip (an anti-tank ditch is an obstacle, not a position).</summary>
        public const float MaxDepth = 1.8f;

        /// <summary>One man's frontage along a trench (m).</summary>
        public const float BaySpacing = 2.5f;

        /// <summary>A man whose feet are within this (m, horizontal) of a position stands in it.</summary>
        public const float OccupantRadius = 0.8f;

        /// <summary>⭐ <c>CE-13016</c> (DESIGN_Terrain_Height §10.2 TR-1) — THE trench rule, read by the fighting positions below AND the navmesh bake (its floor is
        /// <c>TrenchArea</c>, cheaper ground for infantry): a Ditch-mode OBSTACLE quad 0.9–1.8 m deep. One definition — never a copy.</summary>
        public static bool IsTrench(GroundShape s)
            => (s.Mode == GroundShapeMode.V && s.Obstacle)   // ⭐ CE-13036 (VT-9) — a V trench: its depth for people is its board floor's 1.5 m (inside 0.9–1.8), not the V's 4 m
               || s.Mode == GroundShapeMode.Ditch && s.Obstacle && s.Polygon.Length == 4 && MathF.Abs(s.Value) >= MinDepth && MathF.Abs(s.Value) <= MaxDepth;

        /// <summary>The fighting positions of <paramref name="world"/>'s earthworks, appended to <paramref name="into"/>.</summary>
        public static void Of(TerrainWorld world, List<FightingPosition> into)
        {
            foreach (var s in world.GroundShapes)
            {
                if (s.Mode == GroundShapeMode.V) { AddV(world, s, into); continue; }
                if (s.Mode != GroundShapeMode.Ditch || s.Polygon.Length != 4) continue;
                float depth = MathF.Abs(s.Value);
                if (depth < MinDepth || depth > MaxDepth) continue;
                var q = s.Polygon;
                var along = q[3] - q[0]; var across = q[1] - q[0];   // the quad's long axis q0→q3 and short axis q0→q1 (the ditch strip's and the foxhole's)
                float len = along.Length(), wide = across.Length();
                if (len < 1e-3f || wide < 1e-3f) continue;
                along /= len; across /= wide;
                if (!s.Obstacle)
                {
                    var c = (q[0] + q[2]) * 0.5f;
                    Add(world, into, c, across, depth, FightingPositionKind.Foxhole);
                    Add(world, into, c, -across, depth, FightingPositionKind.Foxhole);
                    continue;
                }
                var mid = (q[0] + q[1]) * 0.5f;   // the floor's centre line starts mid-way across the strip
                int n = Math.Max(1, (int)MathF.Ceiling(len / BaySpacing - 1e-3f));
                for (int k = 0; k < n; k++)
                {
                    var p = mid + along * ((k + 0.5f) * len / n);
                    Add(world, into, p, across, depth, FightingPositionKind.Trench);
                    Add(world, into, p, -across, depth, FightingPositionKind.Trench);
                }
            }
        }

        /// <summary>
        /// ⭐ <c>CE-13036</c> (VT-9) — a V earthwork's positions: the depth for people is its BOARD floor's (<see cref="DitchPresets.BoardDepth"/> = 1.5 m, inside <see cref="MinDepth"/>…<see cref="MaxDepth"/>), each position stands ON the boards
        /// (their surface), facing a bank: a trench a bay every <see cref="BaySpacing"/> m along its centreline, a foxhole (no obstacle) a pair at the middle of its segment.
        /// </summary>
        private static void AddV(TerrainWorld world, GroundShape s, List<FightingPosition> into)
        {
            var line = s.Polygon;
            if (line.Length < 2) return;
            if (!s.Obstacle)
            {
                var d = line[^1] - line[0]; if (d.LengthSquared() < 1e-6f) return;
                d = Vector2.Normalize(d); var across = new Vector2(-d.Y, d.X);
                var c = (line[0] + line[^1]) * 0.5f;
                AddOnBoards(world, into, c, across, FightingPositionKind.Foxhole);
                AddOnBoards(world, into, c, -across, FightingPositionKind.Foxhole);
                return;
            }
            for (int i = 0; i + 1 < line.Length; i++)
            {
                var a = line[i]; var d = line[i + 1] - a; float len = d.Length(); if (len < 1e-3f) continue;
                d /= len; var across = new Vector2(-d.Y, d.X);
                int n = Math.Max(1, (int)MathF.Ceiling(len / BaySpacing - 1e-3f));
                for (int k = 0; k < n; k++)
                {
                    var p = a + d * ((k + 0.5f) * len / n);
                    AddOnBoards(world, into, p, across, FightingPositionKind.Trench);
                    AddOnBoards(world, into, p, -across, FightingPositionKind.Trench);
                }
            }
        }

        /// <summary>⭐ CE-13036 — the BOARD surface at <paramref name="p"/>: the highest surface within reach of a hint 2.8 m over the V's ground — the boards (1.5 m down), not the V's own floor below them and not a screen overhead.</summary>
        public static float BoardZ(TerrainWorld world, Vector2 p) => world.SurfaceZ(p.X, p.Y, world.GroundHeightAt(p.X, p.Y) + 2.8f);

        /// <summary>
        /// ⭐ <c>VT-14</c> (📄 docs/designs/modern-front/DESIGN_Earthworks_V_Trench.md §9 VT-14, VT-19; backend `2026-12-21`) — is <paramref name="p"/> inside a V earthwork (within <see cref="GroundShapes.VHalfWidth"/>
        /// of its line)? Then <paramref name="onBoards"/> is the NEAREST BOARD POINT: across the line, kept <see cref="BoardRescueMarginM"/> inside the boards' edge, at <see cref="BoardZ"/>. The walker puts a man
        /// there instead of letting him drop into the slot beside / under the boards. Loops only, no allocation (the walker's step calls it on a drop).
        /// </summary>
        public static bool TryBoardPoint(TerrainWorld world, Vector2 p, out Vector3 onBoards)
        {
            onBoards = default;
            float best = float.MaxValue; Vector2 at = default;
            var shapes = world.GroundShapes;
            for (int k = 0; k < shapes.Count; k++)
            {
                var s = shapes[k];
                if (s.Mode != GroundShapeMode.V || s.Polygon.Length < 2) continue;
                for (int i = 0; i + 1 < s.Polygon.Length; i++)
                {
                    var a = s.Polygon[i]; var d = s.Polygon[i + 1] - a; float len = d.Length(); if (len < 1e-3f) continue;
                    d /= len;
                    float along = Math.Clamp(Vector2.Dot(p - a, d), 0f, len);
                    var c = a + d * along;
                    var n = new Vector2(-d.Y, d.X);
                    float across = Vector2.Dot(p - c, n);
                    float dist = Vector2.Distance(p, c);
                    if (dist > GroundShapes.VHalfWidth || dist >= best) continue;
                    best = dist;
                    float half = DitchPresets.BoardWidth * 0.5f - BoardRescueMarginM;
                    at = c + n * Math.Clamp(across, -half, half);
                }
            }
            if (best == float.MaxValue) return false;
            onBoards = new Vector3(at, BoardZ(world, at));
            return true;
        }

        /// <summary>
        /// ⭐ <c>CE-6604</c> (ui; found walking tutorial T9; 📄 docs/DESIGN_Add_Entity_Picker.md §2k K-7) — the bays a unit PLACED IN A TRENCH fills, nearest <paramref name="at"/> first: of
        /// <paramref name="all"/> (THE one derivation, <see cref="Of"/>), each within <paramref name="maxDistance"/> m and facing the bank the unit faces (<paramref name="facing"/>,
        /// the unit's forward: <c>LipFacing · facing &gt; 0</c>), at most <paramref name="count"/>, appended to <paramref name="into"/> in order. A unit facing ALONG the trench
        /// (neither bank ahead) takes one bank, the one left of its facing. Cold (a placement): a selection sort over the candidates.
        /// </summary>
        public static int NearestFacing(IReadOnlyList<FightingPosition> all, Vector2 at, Vector2 facing, float maxDistance, int count, List<FightingPosition> into)
        {
            var left = new Vector2(-facing.Y, facing.X);
            var pool = new List<FightingPosition>();
            for (int i = 0; i < all.Count; i++)
            {
                var p = all[i];
                if (p.Kind != FightingPositionKind.Trench || Vector2.Distance(new Vector2(p.At.X, p.At.Y), at) > maxDistance) continue;
                float dot = Vector2.Dot(p.LipFacing, facing);
                if (dot > 0.1f || (MathF.Abs(dot) <= 0.1f && Vector2.Dot(p.LipFacing, left) > 0f)) pool.Add(p);
            }
            int added = 0;
            while (added < count && pool.Count > 0)
            {
                int best = 0; float bestD = float.MaxValue;
                for (int i = 0; i < pool.Count; i++)
                {
                    float d = Vector2.DistanceSquared(new Vector2(pool[i].At.X, pool[i].At.Y), at);
                    if (d < bestD) { bestD = d; best = i; }
                }
                into.Add(pool[best]); pool.RemoveAt(best); added++;
            }
            return added;
        }

        /// <summary>⭐ VT-14 — how far inside the boards' edge the rescue puts a man (m): clear of the edge he stepped off.</summary>
        public const float BoardRescueMarginM = 0.15f;

        private static void AddOnBoards(TerrainWorld world, List<FightingPosition> into, Vector2 p, Vector2 facing, FightingPositionKind kind)
            => into.Add(new FightingPosition(new Vector3(p, BoardZ(world, p)), facing, DitchPresets.BoardDepth, kind));

        private static void Add(TerrainWorld world, List<FightingPosition> into, Vector2 p, Vector2 facing, float depth, FightingPositionKind kind)
            => into.Add(new FightingPosition(new Vector3(p, world.GroundHeightAt(p.X, p.Y)), facing, depth, kind));

        /// <summary>The position <paramref name="feet"/> stands in — within <see cref="OccupantRadius"/> of its point and at least half its depth below the
        /// ground round it (on its floor, not walking over its edge) — facing the lip nearest <paramref name="facing"/>; false when none.</summary>
        public static bool TryStandingIn(IReadOnlyList<FightingPosition> positions, Vector3 feet, Vector2 facing, out FightingPosition position)
        {
            position = default;
            float best = float.MaxValue, bestDot = float.MinValue;
            for (int i = 0; i < positions.Count; i++)
            {
                var p = positions[i];
                float d = Vector2.DistanceSquared(new Vector2(feet.X, feet.Y), new Vector2(p.At.X, p.At.Y));
                if (d > OccupantRadius * OccupantRadius || feet.Z > p.At.Z + p.Depth * 0.5f) continue;
                float dot = Vector2.Dot(facing, p.LipFacing);
                if (d < best - 1e-4f || (MathF.Abs(d - best) <= 1e-4f && dot > bestDot)) { best = d; bestDot = dot; position = p; }
            }
            return best < float.MaxValue;
        }
    }
}
