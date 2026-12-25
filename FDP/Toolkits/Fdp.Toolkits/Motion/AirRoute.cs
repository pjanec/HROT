using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Runtime.InteropServices;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Navigation;

namespace Fdp.Toolkit.Motion
{
    /// <summary>One place an aircraft stops on its route: a Ground waypoint, a hold, or the route's end.</summary>
    public struct AirStop
    {
        /// <summary>Where on the path (metres along it, XY).</summary>
        public float S;
        /// <summary>The route waypoint it is (index into the route's waypoints).</summary>
        public int Waypoint;
        public RouteWaypointKind Kind;
        public RouteHold Hold;
        public SimDuration HoldSeconds;
        public int HoldUnit;
        /// <summary>⭐ CE-5087 — the length (m) of the leg INTO this waypoint: a ship's berth approach is that leg.</summary>
        public float LegM;
        /// <summary>The route's end (a non-looping route): the order is done here.</summary>
        public bool Last;
    }

    /// <summary>What the follower is doing — the reported <see cref="NavigationPhase"/> derives from it.</summary>
    /// <remarks>⭐ CE-13107 (Water_And_Boats §9g NB-7) — a BOAT's follower adds <see cref="Beached"/> (its bow on the bed at the end of a beach leg, held) and
    /// <see cref="Refloating"/> (backing off astern after a later order, until it floats).</remarks>
    public enum AirStage : byte { Start, TakingOff, Flying, Landing, Holding, Done, Beached, Refloating }

    /// <summary>
    /// ⭐⭐ Air Ops slice 2 (docs/designs/air-attack/DESIGN_Air_Operations.md §5, as-built §5b) — an aircraft's route as the Muscle flies
    /// it: the route's waypoints with their corners rounded to the aircraft's turn radius (<see cref="CornerRounding.Round"/>), sampled
    /// densely, each point at its height over the terrain; the stops; and the follower's state. Compiled by <see cref="AirRoute.Compile"/>
    /// from the route entity the intent names (<see cref="NavigationIntent.RouteEntityId"/>). Muscle-local: never saved, never on the wire.
    /// </summary>
    [ComponentId(GlobalComponentIds.AirPath)]
    // ⭐ CE-3299 D1 — RECORDED (was Transient/NoReplay): sim state a restored run diverges without (restore design §6b, M4).
    [DataPolicy(DataPolicy.NoPreview | DataPolicy.NoScenario)]
    public sealed record AirPath
    {
        // ⭐⭐ CE-4046 ② (coordinator handoff "Replay Recording Fixes"; Air Operations §5b as-built) — SPLIT: this record is the ROUTE
        //   GEOMETRY, immutable and changed only when the route is (re)compiled (a new value + Set, so the recorder sees it); what changes
        //   every step — the follower — is the unmanaged AirFollower beside it. ⛔ A managed object changed in place never reached a delta
        //   frame (docs/DESIGN_Replay_Census_H0.md §2), and a record per step would allocate per aircraft per frame.

        // ── what it was compiled from ──
        public int RouteEntityId { get; init; }
        public int RouteVersion { get; init; }
        public uint IntentId { get; init; }
        public bool Loop { get; init; }

        // ── the path ──
        public ImmutableArray<Vector3> Points { get; init; } = ImmutableArray<Vector3>.Empty;
        /// <summary>Metres along the path (XY) at each point.</summary>
        public ImmutableArray<float> S { get; init; } = ImmutableArray<float>.Empty;
        /// <summary>The route speed from each point on (0 = the intent's or the top speed).</summary>
        public ImmutableArray<float> Speed { get; init; } = ImmutableArray<float>.Empty;
        /// <summary>Signed curvature (1/m, + = turning left) at each point.</summary>
        public ImmutableArray<float> Curvature { get; init; } = ImmutableArray<float>.Empty;
        public ImmutableArray<AirStop> Stops { get; init; } = ImmutableArray<AirStop>.Empty;

        /// <summary>⭐ CE-19000 (<see cref="DisplayFigures"/>) — a DISPLAY line: the nose and the wings' up at each point. Then <see cref="S"/> is the TRUE length, <see cref="Speed"/> the speed flown there and <see cref="Curvature"/> the g. Empty for a level route.</summary>
        public ImmutableArray<Vector3> Noses { get; init; } = ImmutableArray<Vector3>.Empty;
        public ImmutableArray<Vector3> Ups { get; init; } = ImmutableArray<Vector3>.Empty;
        /// <summary>⭐ CE-19004 — how far (rad, + = right) each aircraft has rolled about its OWN nose by here: the formation does not turn round its leader with it.</summary>
        public ImmutableArray<float> OwnRoll { get; init; } = ImmutableArray<float>.Empty;
        /// <summary>Where the smoke is switched along a display line.</summary>
        public ImmutableArray<AirSmokeSwitch> Smoke { get; init; } = ImmutableArray<AirSmokeSwitch>.Empty;
        /// <summary>⭐ CE-19004 — the way in to its place at the line's start (progress runs from −its length to 0), and the start it was planned for (<see cref="DisplaySlot.StartAt"/>).</summary>
        public AirPath? LeadIn { get; init; }
        public double StartAt { get; init; }
        public bool IsDisplay => !Ups.IsDefaultOrEmpty;

        public float Length => S.IsDefaultOrEmpty ? 0f : S[S.Length - 1];

        /// <summary>⭐ CE-13129 (Water_And_Boats §9g NB-1) — the point a BOAT's order named (a beach order's point ashore): a re-sent move to it keeps the path and
        /// the follower's place on it.</summary>
        public Vector3 Goal { get; init; }

        /// <summary>⭐ CE-13137 (DESIGN_Airfields_And_Runways §16c) — a PLANE's drawn route that ends on the ground by a runway: it lands there after the path's end and parks at <see cref="LandingSpot"/>; <see cref="LandingWaits"/> =
        /// its hold is <see cref="RouteHold.Clearance"/> (it waits at the gate for its Brain).</summary>
        public bool Lands { get; init; }
        public Vector3 LandingSpot { get; init; }
        public bool LandingWaits { get; init; }
    }

    /// <summary>
    /// ⭐⭐ CE-4046 ② — the follower's state on its <see cref="AirPath"/>: where along it, how fast, the stage, the hold, the attitude, a
    /// plane's orbit. Changes every step ⇒ an UNMANAGED struct (recorded as a raw copy, no allocation). Reset to <see cref="Start"/> each
    /// time the path is (re)compiled. Muscle-local: never saved, never on the wire.
    /// </summary>
    [ComponentId(GlobalComponentIds.AirFollower)]
    [DataPolicy(DataPolicy.NoPreview | DataPolicy.NoScenario)]
    public struct AirFollower
    {
        public AirStage Stage;
        public float Progress;
        public float SpeedNow;
        public int NextStop;
        public float HoldLeft;
        [MarshalAs(UnmanagedType.I1)] public bool ReleaseArmed;
        /// <summary>⭐ Airborne insertion B-3 — past a <see cref="RouteHold.Drop"/> waypoint and not released yet: the leg is flown
        /// reporting <see cref="NavigationPhase.Dropping"/>.</summary>
        [MarshalAs(UnmanagedType.I1)] public bool Dropping;
        public Angle Pitch;
        public Angle Roll;
        /// <summary>⭐ CE-13154 — a canopy that dropped its remaining waypoints (<see cref="NavigationPhase.RouteCut"/>); its <see cref="NextStop"/> is the waypoint it flies to.</summary>
        [MarshalAs(UnmanagedType.I1)] public bool Cut;
        /// <summary>⭐ Air Ops slice 4 — a plane's circle after its route's end (<see cref="FixedWingModel"/>).</summary>
        public Vector2 OrbitCenter;
        public float OrbitAngle;
        /// <summary>⭐ CE-5046 — the intent whose END this plane is holding over (its no-order orbit, <see cref="FixedWingModel"/>); a later
        /// end anchors a new circle where the plane is then.</summary>
        public uint HoldIntent;

        /// <summary>A fresh follower at the start of a newly compiled path (a held release is armed, as the managed path's default was).</summary>
        public static AirFollower Start => new() { ReleaseArmed = true };
    }

    /// <summary>
    /// ⭐⭐ Air Ops slice 2 (DESIGN_Air_Operations §5 B1/B2, as-built §5b) — the route → the path an aircraft flies. ONE smoother: the
    /// road-path <see cref="CornerRounding.Round"/> — WITHOUT its outward shift (C3 buys ground clearance from the navmesh; a shifted
    /// vertex also kinks the leg to the next arc), so each corner is a plain fillet of the turn radius passing the waypoint at
    /// R·(1/cos(φ/2) − 1) — and with the stops kept exactly. Heights:
    /// a waypoint's <c>HeightAgl</c> above the ground under each path point, else its <c>Position.Z</c> but never below the hover height
    /// over the ground; blended linearly between waypoints.
    /// </summary>
    public static class AirRoute
    {
        /// <summary>Straight legs are sampled this far apart, so the height follows the terrain under them.</summary>
        public const float SampleSpacingM = 20f;

        /// <summary>The body is put on the route through an approach leg when it is farther than this from the first waypoint.</summary>
        public const float ApproachMinM = 1f;

        private const byte StopMark = 1;

        /// <summary>True when the aircraft stops at <paramref name="w"/> (it lands there or holds).</summary>
        public static bool IsStop(in NavRouteWaypoint w) => w.Kind != RouteWaypointKind.Pass || w.Hold != RouteHold.None;

        /// <summary>⭐ Airborne insertion B-3 — a <see cref="RouteHold.Drop"/> stop is flown THROUGH (the DZ leg begins there), never stopped at.</summary>
        public static bool IsFlownThrough(in AirStop s) => s.Hold == RouteHold.Drop && s.Kind != RouteWaypointKind.Ground && !s.Last;

        /// <summary>
        /// ⭐ CE-10006 (R-10030) — the first waypoint of <paramref name="waypoints"/> that <paramref name="old"/>'s follower, at
        /// <paramref name="progress"/>, has not passed yet (each waypoint placed at the path's nearest sample, scanning forward). 0 when none
        /// is passed. A loop whose last waypoint is passed resumes at 0; a route resumes at its last waypoint at worst. Allocation-free.
        /// </summary>
        public static int ResumeIndex(AirPath old, IReadOnlyList<NavRouteWaypoint> waypoints, float progress)
        {
            var pts = old.Points; var s = old.S;
            int n = waypoints.Count, j = 0;
            if (n == 0 || pts.IsDefaultOrEmpty) return 0;
            for (int i = 0; i < n; i++)
            {
                var w = waypoints[i].Position;
                float best = float.MaxValue; int bj = j;
                for (int k = j; k < pts.Length; k++)
                {
                    float dx = pts[k].X - w.X, dy = pts[k].Y - w.Y, d = dx * dx + dy * dy;
                    if (d < best) { best = d; bj = k; }
                }
                j = bj;
                if (s[bj] > progress) return i;
            }
            return old.Loop ? 0 : n - 1;
        }

        /// <summary>⭐ CE-10006 (R-10030) — the route from waypoint <paramref name="from"/> on: a loop is ROTATED (the same circuit), a route
        /// drops the waypoints already passed. In place (the caller's scratch list).</summary>
        public static void ResumeAt(List<NavRouteWaypoint> waypoints, int from, bool loop)
        {
            int n = waypoints.Count;
            if (from <= 0 || from >= n) return;
            if (loop)
                for (int i = 0; i < from; i++) waypoints.Add(waypoints[i]);
            waypoints.RemoveRange(0, from);
        }

        /// <summary>⭐ CE-10006 (R-10030) — a resumed path's stops name their waypoint in the ROUTE's numbering again (holds key on it).</summary>
        public static AirPath RenumberStops(AirPath path, int from, int routeCount)
        {
            if (path.Stops.IsDefaultOrEmpty || routeCount <= 0) return path;
            var b = path.Stops.ToBuilder();
            for (int i = 0; i < b.Count; i++) { var st = b[i]; st.Waypoint = (st.Waypoint + from) % routeCount; b[i] = st; }
            return path with { Stops = b.ToImmutable() };
        }

        /// <summary>
        /// Compiles <paramref name="waypoints"/> into an <see cref="AirPath"/> flown from <paramref name="from"/> (an approach leg is added
        /// when the body is not at the first waypoint). <paramref name="ground"/> null ⇒ flat ground at 0.
        /// </summary>
        public static AirPath Compile(Vector3 from, IReadOnlyList<NavRouteWaypoint> waypoints, bool loop, float turnRadius, float hoverAgl,
                                      Func<float, float, float>? ground, float climbSlope = 0f, INavmeshProvider? navmesh = null, uint layerMask = 0u)
        {
            ground ??= static (_, _) => 0f;
            int n = waypoints.Count;
            if (n == 0) return new AirPath { Loop = loop };

            // the polyline to round: [approach] + waypoints + [the first again, closing a loop]; idx maps each to its waypoint (−1 = approach)
            var pts = new List<Vector3>(n + 2);
            var idx = new List<int>(n + 2);
            var heightAt = new List<Func<float, float, float>>(n + 2);
            float fromAgl = MathF.Max(from.Z - ground(from.X, from.Y), hoverAgl);
            if (Vector2.Distance(Xy(from), Xy(waypoints[0].Position)) > ApproachMinM)
            {
                pts.Add(from); idx.Add(-1);
                heightAt.Add((x, y) => ground(x, y) + fromAgl);
            }
            for (int i = 0; i < n; i++) { pts.Add(waypoints[i].Position); idx.Add(i); heightAt.Add(HeightOf(waypoints[i], hoverAgl, ground)); }
            if (loop && n >= 2) { pts.Add(waypoints[0].Position); idx.Add(0); heightAt.Add(HeightOf(waypoints[0], hoverAgl, ground)); }

            var marks = new byte[pts.Count];
            for (int k = 0; k < pts.Count; k++) if (idx[k] >= 0 && IsStop(waypoints[idx[k]])) marks[k] = StopMark;

            var rounded = new List<Vector3>();
            var roundedMarks = new List<byte>();
            // a plain fillet for a flyer (no ground clearance to buy); ⭐ CE-13130 — a BOAT passes its navmesh + layer: each corner is shifted OUT where the
            //   water has room (CornerRounding C3/C4), so the arc does not cut into the inside bank
            CornerRounding.Round(Flat(pts), marks, turnRadius, navmesh, layerMask, rounded, roundedMarks, shiftOut: navmesh != null);

            // each listed point's place along the rounded line (a kept vertex projects onto itself; a rounded one onto its arc's apex)
            var sAt = new float[pts.Count];
            {
                float cum = 0f; int seg = 0;
                var cumAt = new float[rounded.Count];
                for (int j = 1; j < rounded.Count; j++) cumAt[j] = cumAt[j - 1] + Vector2.Distance(Xy(rounded[j - 1]), Xy(rounded[j]));
                for (int k = 0; k < pts.Count; k++)
                {
                    if (k == 0) { sAt[k] = 0f; continue; }
                    if (k == pts.Count - 1) { sAt[k] = cumAt[^1]; continue; }
                    float best = float.MaxValue, bestS = cum; int bestSeg = seg;
                    for (int j = seg; j < rounded.Count - 1; j++)
                    {
                        var a = Xy(rounded[j]); var b = Xy(rounded[j + 1]);
                        float t = Project(Xy(pts[k]), a, b);
                        float d = Vector2.Distance(Xy(pts[k]), Vector2.Lerp(a, b, t));
                        if (d < best - 1e-4f) { best = d; bestS = cumAt[j] + t * (cumAt[j + 1] - cumAt[j]); bestSeg = j; }
                    }
                    sAt[k] = MathF.Max(bestS, cum); cum = sAt[k]; seg = bestSeg;
                }
            }

            // densify the straight legs, then put every point at its height
            var dense = new List<Vector2> { Xy(rounded[0]) };
            for (int j = 1; j < rounded.Count; j++)
            {
                var a = Xy(rounded[j - 1]); var b = Xy(rounded[j]);
                int parts = Math.Max(1, (int)MathF.Ceiling(Vector2.Distance(a, b) / SampleSpacingM));
                for (int q = 1; q <= parts; q++) dense.Add(Vector2.Lerp(a, b, q / (float)parts));
            }
            int m = dense.Count;
            var points = new Vector3[m];
            var sAlong = new float[m];
            var speed = new float[m];
            var curvature = new float[m];
            for (int j = 1; j < m; j++) sAlong[j] = sAlong[j - 1] + Vector2.Distance(dense[j - 1], dense[j]);
            int leg = 0;
            var legOf = new int[m];
            for (int j = 0; j < m; j++)
            {
                float s = sAlong[j];
                while (leg < pts.Count - 2 && s > sAt[leg + 1]) leg++;
                float span = sAt[leg + 1] - sAt[leg];
                float t = span > 1e-4f ? Math.Clamp((s - sAt[leg]) / span, 0f, 1f) : 1f;
                var p = dense[j];
                float z = heightAt[leg](p.X, p.Y) + (heightAt[leg + 1](p.X, p.Y) - heightAt[leg](p.X, p.Y)) * t;
                points[j] = new Vector3(p, z);
                legOf[j] = leg;
                int w = idx[leg] >= 0 ? idx[leg] : (idx[leg + 1] >= 0 ? idx[leg + 1] : 0);
                speed[j] = waypoints[w].TargetSpeed;
            }
            if (climbSlope > 0f) CruiseAltitudes(points, sAlong, legOf, pts, heightAt, ground, climbSlope);

            // the circle through each point and its neighbours: exact on an arc, gentler where an arc meets a straight leg
            for (int j = 1; j < m - 1; j++)
            {
                var d0 = dense[j] - dense[j - 1]; var d1 = dense[j + 1] - dense[j]; var d2 = dense[j + 1] - dense[j - 1];
                float l0 = d0.Length(), l1 = d1.Length(), l2 = d2.Length();
                if (l0 < 1e-4f || l1 < 1e-4f || l2 < 1e-4f) continue;
                float cross = d0.X * d1.Y - d0.Y * d1.X;   // twice the triangle's signed area
                curvature[j] = 2f * cross / (l0 * l1 * l2);
            }

            // the stops, in order along the path (a loop's first waypoint is the closing point, never s = 0 of the next lap)
            var stops = new List<AirStop>();
            for (int k = 0; k < pts.Count; k++)
            {
                if (idx[k] < 0) continue;
                if (loop && k == FirstListed(idx) && pts.Count > 1) continue;
                bool last = !loop && k == pts.Count - 1;
                var wp = waypoints[idx[k]];
                if (!IsStop(wp) && !last) continue;
                stops.Add(new AirStop { S = sAt[k], LegM = k > 0 ? Vector2.Distance(Xy(pts[k - 1]), Xy(pts[k])) : 0f, Waypoint = idx[k], Kind = wp.Kind, Hold = wp.Hold, HoldSeconds = wp.HoldSeconds, HoldUnit = wp.HoldUnit, Last = last });
            }
            // ⭐ CE-4046 ② — built once, then frozen (the arrays are handed over, not copied)
            return new AirPath
            {
                Loop = loop,
                Points = ImmutableCollectionsMarshal.AsImmutableArray(points),
                S = ImmutableCollectionsMarshal.AsImmutableArray(sAlong),
                Speed = ImmutableCollectionsMarshal.AsImmutableArray(speed),
                Curvature = ImmutableCollectionsMarshal.AsImmutableArray(curvature),
                Stops = stops.ToImmutableArray(),
            };
        }

        /// <summary>⭐ CE-10001 (AC-1) — an ordered height at or above this is a CRUISE leg (a fixed altitude); below it the leg follows the
        /// terrain (attack run-ins, helicopters, drones).</summary>
        public const float LowFlightAglM = 100f;

        /// <summary>
        /// ⭐⭐ CE-10001 (AC-1; docs/designs/air-attack/DESIGN_Air_Combat.md §3) — the user: <i>"the aircraft now follow the terrain height instead
        /// of keeping absolute height"</i>. A cruise leg (both ends ordered ≥ <see cref="LowFlightAglM"/>) flies at ONE altitude: the highest
        /// of its per-sample heights (= the highest ground under the leg + the ordered height). Then a climb STARTS EARLY — every point is raised
        /// to the next point's height less what the aircraft climbs over the gap (<paramref name="slope"/> = climb rate / speed) — and a descent
        /// starts LATE (the same, forward), so the aircraft is at a leg's altitude before the leg and leaves it only after. ⚠ Deviation from
        /// "the climb or descent starts early" (R-10005): an early DESCENT would leave the previous leg's clearance.
        /// </summary>
        private static void CruiseAltitudes(Vector3[] points, float[] s, int[] legOf, List<Vector3> pts, List<Func<float, float, float>> heightAt,
                                            Func<float, float, float> ground, float slope)
        {
            int m = points.Length;
            int legs = pts.Count - 1;
            for (int L = 0; L < legs; L++)
            {
                float aglA = heightAt[L](pts[L].X, pts[L].Y) - ground(pts[L].X, pts[L].Y);
                float aglB = heightAt[L + 1](pts[L + 1].X, pts[L + 1].Y) - ground(pts[L + 1].X, pts[L + 1].Y);
                if (aglA < LowFlightAglM || aglB < LowFlightAglM) continue;
                float top = float.MinValue;
                for (int j = 0; j < m; j++) if (legOf[j] == L) top = MathF.Max(top, points[j].Z);
                for (int j = 0; j < m; j++) if (legOf[j] == L) points[j].Z = top;
            }
            for (int j = m - 2; j >= 0; j--)   // climbs early
                points[j].Z = MathF.Max(points[j].Z, points[j + 1].Z - slope * (s[j + 1] - s[j]));
            for (int j = 1; j < m; j++)        // descents late
                points[j].Z = MathF.Max(points[j].Z, points[j - 1].Z - slope * (s[j] - s[j - 1]));
        }

        /// <summary>The path at <paramref name="s"/>: the point, the XY heading (unit), the signed curvature and the route speed.</summary>
        public static (Vector3 Point, Vector2 Heading, float Curvature, float Speed) Sample(AirPath path, float s)
        {
            var p = path.Points;
            if (p.Length == 0) return (Vector3.Zero, Vector2.UnitX, 0f, 0f);
            if (p.Length == 1) return (p[0], Vector2.UnitX, 0f, path.Speed[0]);
            s = Math.Clamp(s, 0f, path.Length);
            int hi = ImmutableArray.BinarySearch(path.S, s);
            if (hi < 0) hi = ~hi;
            hi = Math.Clamp(hi, 1, p.Length - 1);
            int lo = hi - 1;
            float span = path.S[hi] - path.S[lo];
            float t = span > 1e-5f ? (s - path.S[lo]) / span : 0f;
            var d = Xy(p[hi]) - Xy(p[lo]);
            var heading = d.LengthSquared() > 1e-8f ? Vector2.Normalize(d) : Vector2.UnitX;
            return (Vector3.Lerp(p[lo], p[hi], t), heading, path.Curvature[lo] + (path.Curvature[hi] - path.Curvature[lo]) * t, path.Speed[lo]);
        }

        /// <summary>The tightest |curvature| on the path between <paramref name="s0"/> and <paramref name="s1"/>.</summary>
        public static float MaxCurvature(AirPath path, float s0, float s1)
        {
            float k = 0f;
            for (int j = 0; j < path.S.Length; j++)
            {
                if (path.S[j] < s0) continue;
                if (path.S[j] > s1) break;
                k = MathF.Max(k, MathF.Abs(path.Curvature[j]));
            }
            return k;
        }

        private static Func<float, float, float> HeightOf(NavRouteWaypoint w, float hoverAgl, Func<float, float, float> ground)
        {
            if (w.HeightAgl > 0f) { float agl = w.HeightAgl; return (x, y) => ground(x, y) + agl; }
            if (w.Kind == RouteWaypointKind.Ground) return (x, y) => ground(x, y) + hoverAgl;   // the approach height; the landing descends
            float z = w.Position.Z;
            return (x, y) => MathF.Max(z, ground(x, y) + hoverAgl);
        }

        private static int FirstListed(List<int> idx) { for (int k = 0; k < idx.Count; k++) if (idx[k] >= 0) return k; return -1; }

        private static List<Vector3> Flat(List<Vector3> pts)
        {
            var flat = new List<Vector3>(pts.Count);
            foreach (var p in pts) flat.Add(new Vector3(p.X, p.Y, 0f));
            return flat;
        }

        private static float Project(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float l2 = ab.LengthSquared();
            return l2 < 1e-8f ? 0f : Math.Clamp(Vector2.Dot(p - a, ab) / l2, 0f, 1f);
        }

        private static Vector2 Xy(Vector3 v) => new(v.X, v.Y);
    }

    /// <summary>⭐ CE-4046 ② — the body's <see cref="AirFollower"/>, added fresh when a path arrives without one (an old recording).</summary>
    internal static class AirFollowers
    {
        public static ref AirFollower Of(ref MotionFrame f)
        {
            if (!f.World.IsComponentTypeRegistered<AirFollower>()) f.World.RegisterComponent<AirFollower>();
            if (!f.World.HasComponent<AirFollower>(f.Self)) f.World.AddComponent(f.Self, AirFollower.Start);
            return ref f.World.GetComponentRW<AirFollower>(f.Self);
        }
    }
}
