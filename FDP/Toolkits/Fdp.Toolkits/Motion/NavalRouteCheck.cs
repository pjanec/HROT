using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Motion
{
    /// <summary>A leg of an authored route a hull cannot float along: the waypoint it ends at (0-based), where it first gets too shallow, and the depth there
    /// (NaN = dry land).</summary>
    public readonly record struct ShallowLeg(int Waypoint, Vector2 At, float DepthM);

    /// <summary>
    /// ⭐ <c>CE-5115</c> (docs/designs/naval/DESIGN_Open_Sea_Navigation.md OS-R4) — THE check of an authored route against the water, for one hull: the first
    /// leg whose centre line meets water shallower than the draught plus <see cref="Fdp.Toolkit.Navigation.NavalClasses.UnderKeelM"/>. ⭐ The legs are the ones
    /// SAILED: from the hull to the first waypoint, then on; after a Moor the hull backs to the approach point, so the next leg starts THERE (OS-R7). A leg into
    /// or out of a Ground waypoint is a beaching and is not judged. ⚠ A straight centre line: it does not sweep the hull's beam or its turns.
    /// </summary>
    public static class NavalRouteCheck
    {
        private const float StepM = 10f;

        public static bool TryFindShallow(TerrainWorld world, Vector3 from, IReadOnlyList<NavRouteWaypoint> waypoints, bool loop, float draughtM, out ShallowLeg found)
        {
            found = default;
            int n = waypoints.Count, legs = loop && n > 1 ? n + 1 : n;
            float need = draughtM + NavalClasses.UnderKeelM;
            var water = TerrainWater.Of(world);
            for (int k = 0; k < legs; k++)
            {
                int i = k % n;
                var to = waypoints[i];
                var start = new Vector2(from.X, from.Y);
                if (k > 0)
                {
                    var prev = waypoints[(k - 1) % n];
                    if (prev.Kind == RouteWaypointKind.Ground) continue;
                    if (prev.Kind == RouteWaypointKind.Moor)   // backed out: the leg starts at the berth's approach point
                        prev = k >= 2 ? waypoints[(k - 2) % n] : new NavRouteWaypoint(from, 0f, RouteWaypointKind.Pass, 0f, RouteHold.None, 0f, 0);
                    start = new Vector2(prev.Position.X, prev.Position.Y);
                }
                if (to.Kind == RouteWaypointKind.Ground) continue;
                var end = new Vector2(to.Position.X, to.Position.Y);
                int steps = Math.Max(1, (int)MathF.Ceiling(Vector2.Distance(start, end) / StepM));
                for (int s = 0; s <= steps; s++)
                {
                    var at = Vector2.Lerp(start, end, s / (float)steps);
                    float depth = water.Contains(at) ? water.DepthAt(world, at) : float.NaN;
                    if (depth >= need) continue;
                    found = new ShallowLeg(i, at, depth);
                    return true;
                }
            }
            return false;
        }

        /// <summary>The one sentence both warnings say (allocates).</summary>
        public static string Text(in ShallowLeg leg, float draughtM) => FormattableString.Invariant(
            $"route leg to waypoint {leg.Waypoint + 1} is {(float.IsNaN(leg.DepthM) ? "over dry land" : FormattableString.Invariant($"only {leg.DepthM:0.0} m deep"))} at ({leg.At.X:0}, {leg.At.Y:0}), too shallow for a draught of {draughtM:0.0} m");
    }
}
