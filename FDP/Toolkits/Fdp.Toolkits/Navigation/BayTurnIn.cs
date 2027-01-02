using System;
using System.Collections.Generic;
using System.Numerics;

namespace Fdp.Toolkit.Navigation
{
    /// <summary>
    /// ⭐⭐ <c>CE-13446</c> B-7 (📄 docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md §8.5 "G4 the park move"; the coordinator's STEER B-7 `2027-01-02`: lean A) — THE TURN-IN
    /// CURVE into a straight bay, the proven shape (Dubins: straight · an arc at the minimum radius · straight): along the aisle to a SET-UP point, ONE quarter arc of radius
    /// <c>r</c> onto the bay's axis, straight in to its centre.
    /// <para>Geometry — the bay's <c>axis</c> points from the aisle INTO the bay, its mouth <c>E = centre − axis · depth/2</c>; the car comes along the aisle in direction
    /// <c>a</c> (⟂ axis, the side its path arrives from). The arc's centre is <c>O = E − r·a</c>; it starts at <c>S = O − r·axis</c> (heading <c>a</c>, on the aisle's far side)
    /// and ends at <c>E</c> (heading <c>axis</c>): <c>p(t) = O + r(−cos t · axis + sin t · a)</c>, t ∈ [0, π/2]. The lead point is <c>S − a · (setUp + 2r)</c>.</para>
    /// ⛔ Forward-in only (the reverse-in mirror is not built: every bay OpenLots derives leaves a full aisle in front of it). Pure: no world, no allocation past the caller's list.
    /// </summary>
    public static class BayTurnIn
    {
        /// <summary>The straight run before the arc (m), so the hull is in line along the aisle when the arc begins.</summary>
        public const float SetUpM = 2f;
        /// <summary>How much wider than the hull's tightest turn the arc is drawn, as far as the aisle allows.</summary>
        public const float WiderArc = 1.25f;
        /// <summary>How far inside the aisle's far side the arc's start stays (m) — a car's half-width and a little.</summary>
        public const float AisleMarginM = 1f;
        /// <summary>The arc's samples (the quarter turn in this many steps).</summary>
        public const int ArcSteps = 6;

        /// <summary>
        /// The turn-in from a car moving in <paramref name="along"/> (any direction; only its side along the aisle counts) into the bay at <paramref name="centre"/> /
        /// <paramref name="axis"/>: set-up, arc, mouth, centre — at height <paramref name="z"/>. Returns the number of points written (0: the approach is along the axis already ⇒
        /// nothing to turn; the caller keeps its straight leg).
        /// </summary>
        public static int Plan(Vector2 along, Vector2 centre, Vector2 axis, float depth, float radius, float z, List<Vector3> into, float stopShort = 0f)
        {
            if (radius <= 0f || axis.LengthSquared() < 1e-6f) return 0;
            axis = Vector2.Normalize(axis);
            var perp = new Vector2(-axis.Y, axis.X);
            float side = Vector2.Dot(along, perp);
            if (MathF.Abs(side) < 1e-3f) return 0;   // coming straight down the axis: no turn
            var a = side > 0f ? perp : -perp;
            var mouth = centre - axis * (depth * 0.5f);
            var o = mouth - a * radius;
            var s = o - axis * radius;
            // ⭐ the lead: 2r + SetUpM of aisle before the arc — 📐 pl-open-lot: a car that came up across the bay row met the aisle beside the arc's start and could not
            //   swing onto it (it looped through the lot); with the lead it enters the aisle upstream, as a driver does, and is in line when the arc begins
            into.Add(new Vector3(s - a * (SetUpM + 2f * radius), z));
            for (int k = 0; k <= ArcSteps; k++)
            {
                float t = MathF.PI * 0.5f * k / ArcSteps;
                var p = o + radius * (-MathF.Cos(t) * axis + MathF.Sin(t) * a);
                into.Add(new Vector3(p, z));
            }
            into.Add(new Vector3(centre - axis * stopShort, z));   // ⭐ the path ends `stopShort` before the centre: the hull's roll after its arrival brings it there
            return ArcSteps + 3;
        }

        /// <summary>
        /// A vehicle's PATH that ends at a bay's centre, its last stretch replaced by <see cref="Plan"/>: the path is kept up to its last point that lies outside the turn's box
        /// (farther than <c>2r + depth</c> from the centre), then the set-up, the arc and the bay. <paramref name="isOpen"/> (null = all open) must hold for the set-up and the
        /// arc's start, else the path is left as it is (0). Returns the new count, written to <paramref name="into"/> (cleared first), or 0.
        /// </summary>
        public static int Apply(IReadOnlyList<Vector3> points, Vector2 centre, Vector2 axis, float depth, float radius, Func<Vector3, bool>? isOpen, List<Vector3> into, float aisle = float.MaxValue, float stopShort = 0f)
        {
            into.Clear();
            if (points.Count < 2 || radius <= 0f) return 0;
            // ⭐ the arc a little WIDER than the hull's tightest, as the aisle allows: 📐 pl-open-lot — drawn at the minimum radius, the follower's lookahead cut it (it turned
            //   before the arc began and entered the bay 40° off its axis); the arc's start lies r across the aisle, so r is kept a metre inside it
            radius = MathF.Max(radius, MathF.Min(radius * WiderArc, aisle - AisleMarginM));
            float reach = 2f * radius + depth;
            int keep = points.Count - 2;   // the last point is the bay centre itself
            while (keep > 0 && Vector2.Distance(new Vector2(points[keep].X, points[keep].Y), centre) < reach) keep--;
            var from = new Vector2(points[keep].X, points[keep].Y);
            // ⭐ the car comes along the aisle FROM ITS OWN SIDE of the bay (toward the bay) — 📐 pl-rush-hour: the side taken from the kept point's next segment put the lead
            //   beyond the bay for a car that came from the other side; it had to turn about in a 6 m aisle and parked 20–45° off the axis
            var along = centre - from;
            float z = points[^1].Z;
            for (int k = 0; k <= keep; k++) into.Add(points[k]);
            int start = into.Count;
            if (Plan(along, centre, axis, depth, radius, z, into, stopShort) == 0) { into.Clear(); return 0; }
            if (isOpen != null && (!isOpen(into[start]) || !isOpen(into[start + 1]))) { into.Clear(); return 0; }
            return into.Count;
        }
    }
}
