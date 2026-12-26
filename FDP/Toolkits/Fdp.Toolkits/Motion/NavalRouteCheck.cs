using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Motion
{
    /// <summary>A leg of an authored route a hull cannot float along: the waypoint it ends at (0-based; for a turn, the corner's), where it first gets too shallow,
    /// the depth there (NaN = dry land), and whether it is a turn's sweep that meets it.</summary>
    public readonly record struct ShallowLeg(int Waypoint, Vector2 At, float DepthM, bool Turn = false);

    /// <summary>
    /// ⭐ <c>CE-5115</c> / <c>CE-5116</c> (docs/designs/naval/DESIGN_Open_Sea_Navigation.md OS-R4) — THE check of an authored route against the water, for one hull:
    /// the first place with water shallower than the draught plus <see cref="Fdp.Toolkit.Navigation.NavalClasses.UnderKeelM"/>. ⭐ The legs are the ones SAILED:
    /// from the hull to the first waypoint, then on; after a Moor the hull backs to the approach point, so the next leg starts THERE (OS-R7). A leg into or out of
    /// a Ground waypoint is a beaching and is not judged. Each leg's centre line is sampled every 10 m; each CORNER's turn is swept at the hard-turn circle
    /// (<see cref="NavalMotionModel.HardTurnRadiusM"/>), centre line ± half the beam: a fillet inside the corner; where no fillet fits (a sharp turn, short legs,
    /// or a hull that stands at the corner, backed out of a berth) an arc starting at the corner — both ways round when it turns right about.
    /// </summary>
    public static class NavalRouteCheck
    {
        private const float StepM = 10f;
        private const float FilletUpToRad = 150f * MathF.PI / 180f, EitherWayFromRad = 170f * MathF.PI / 180f;

        public static bool TryFindShallow(TerrainWorld world, Vector3 from, IReadOnlyList<NavRouteWaypoint> waypoints, bool loop, float draughtM, float beamM,
                                          float turnRateDeg, out ShallowLeg found, float sternToLengthM = 0f)
        {
            found = default;
            int n = waypoints.Count, legs = loop && n > 1 ? n + 1 : n;
            float need = draughtM + NavalClasses.UnderKeelM;
            var water = TerrainWater.Of(world);
            float radius = NavalMotionModel.HardTurnRadiusM(turnRateDeg), half = 0.5f * beamM;
            bool sailed = false;
            Vector2 lastStart = default, lastEnd = default;
            int lastTo = 0;
            for (int k = 0; k < legs; k++)
            {
                int i = k % n;
                var to = waypoints[i];
                var start = new Vector2(from.X, from.Y);
                bool backedOut = false;
                if (k > 0)
                {
                    var prev = waypoints[(k - 1) % n];
                    if (prev.Kind == RouteWaypointKind.Ground) { sailed = false; continue; }
                    if (prev.Kind == RouteWaypointKind.Moor)   // backed out: the leg starts at the berth's approach point
                    {
                        prev = k >= 2 ? waypoints[(k - 2) % n] : new NavRouteWaypoint(from, 0f, RouteWaypointKind.Pass, 0f, RouteHold.None, 0f, 0);
                        backedOut = true;
                    }
                    start = new Vector2(prev.Position.X, prev.Position.Y);
                }
                if (to.Kind == RouteWaypointKind.Ground) { sailed = false; continue; }
                var end = new Vector2(to.Position.X, to.Position.Y);

                // the turn onto this leg: at the last leg's end — or, backed out of a berth, at the last (berth) leg's start, heading still the berth's
                if (sailed && Turn(world, water, need, half, radius, lastStart, lastEnd, backedOut ? lastStart : lastEnd, start, end, backedOut,
                                   backedOut ? (lastTo + n - 1) % n : lastTo, out found))
                    return true;

                int steps = Math.Max(1, (int)MathF.Ceiling(Vector2.Distance(start, end) / StepM));
                for (int s = 0; s <= steps; s++)
                {
                    var at = Vector2.Lerp(start, end, s / (float)steps);
                    if (Deep(world, water, at, need, out float depth)) continue;
                    found = new ShallowLeg(i, at, depth);
                    return true;
                }
                sailed = true; lastStart = start; lastEnd = end; lastTo = i;
                if (sternToLengthM > 0f && to.Kind == RouteWaypointKind.Moor)
                {
                    // ⭐ CE-5132 (OS-R5a) — a ship that berths stern-first swings on the spot at the approach point (the whole hull sweeps a circle there), and leaves it AHEAD: her way out is the leg reversed
                    for (int s = 0; s < 16; s++)
                    {
                        float a = s * MathF.PI / 8f;
                        var rim = start + new Vector2(MathF.Cos(a), MathF.Sin(a)) * (0.5f * sternToLengthM);
                        if (Deep(world, water, rim, need, out float depth)) continue;
                        found = new ShallowLeg((i + n - 1) % n, rim, depth, Turn: true);
                        return true;
                    }
                    lastStart = start; lastEnd = start + (start - end);
                }
            }
            return false;
        }

        private static bool Deep(TerrainWorld world, TerrainWater water, Vector2 at, float need, out float depth)
        {
            depth = water.Contains(at) ? water.DepthAt(world, at) : float.NaN;
            return depth >= need;
        }

        /// <summary>The sweep of one turn, from the incoming leg's heading onto the outgoing one.</summary>
        private static bool Turn(TerrainWorld world, TerrainWater water, float need, float half, float radius, Vector2 inFrom, Vector2 inTo, Vector2 corner,
                                 Vector2 outFrom, Vector2 outTo, bool standing, int waypoint, out ShallowLeg found)
        {
            found = default;
            var h = inTo - inFrom; var o = outTo - outFrom;
            float inLen = h.Length(), outLen = o.Length();
            if (inLen < 1f || outLen < 1f) return false;
            h /= inLen; o /= outLen;
            float turn = MathF.Atan2(h.X * o.Y - h.Y * o.X, Vector2.Dot(h, o));   // + to the left
            float size = MathF.Abs(turn);
            if (size < 0.05f) return false;
            var start = corner;
            if (!standing && size <= FilletUpToRad)
            {
                float tangent = radius * MathF.Tan(0.5f * size);
                if (tangent <= MathF.Min(inLen, outLen)) start = corner - h * tangent;
            }
            if (Arc(world, water, need, half, radius, start, h, turn, waypoint, out found)) return true;
            return size >= EitherWayFromRad && Arc(world, water, need, half, radius, start, h, -MathF.Sign(turn) * size, waypoint, out found);
        }

        private static bool Arc(TerrainWorld world, TerrainWater water, float need, float half, float radius, Vector2 start, Vector2 heading, float turn,
                                int waypoint, out ShallowLeg found)
        {
            found = default;
            float side = MathF.Sign(turn), size = MathF.Abs(turn);
            var toCentre = new Vector2(-heading.Y, heading.X) * (side * radius);
            var centre = start + toCentre;
            int steps = Math.Max(1, (int)MathF.Ceiling(size * radius / StepM));
            for (int s = 0; s <= steps; s++)
            {
                float a = side * size * s / steps, c = MathF.Cos(a), sn = MathF.Sin(a);
                var r = -toCentre;
                var at = centre + new Vector2(r.X * c - r.Y * sn, r.X * sn + r.Y * c);
                var abeam = new Vector2(-(heading.X * sn + heading.Y * c), heading.X * c - heading.Y * sn) * half;
                for (int e = -1; e <= 1; e++)
                {
                    var p = at + abeam * e;
                    if (Deep(world, water, p, need, out float depth)) continue;
                    found = new ShallowLeg(waypoint, p, depth, Turn: true);
                    return true;
                }
            }
            return false;
        }

        /// <summary>The one sentence both warnings say (allocates).</summary>
        public static string Text(in ShallowLeg leg, float draughtM) => FormattableString.Invariant(
            $"{(leg.Turn ? "the turn at waypoint" : "route leg to waypoint")} {leg.Waypoint + 1} is {(float.IsNaN(leg.DepthM) ? "over dry land" : FormattableString.Invariant($"only {leg.DepthM:0.0} m deep"))} at ({leg.At.X:0}, {leg.At.Y:0}), too shallow for a draught of {draughtM:0.0} m");
    }
}
