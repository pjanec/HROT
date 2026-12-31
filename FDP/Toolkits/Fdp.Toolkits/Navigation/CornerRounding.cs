using System;
using System.Collections.Generic;
using System.Numerics;

namespace Fdp.Toolkit.Navigation
{
    /// <summary>
    /// ⭐⭐ <c>CE-3029</c> / R-3006 — a VEHICLE's planned path gets its corners rounded for its turn radius.
    /// 📄 docs/designs/navig-2/Navigation_Design_v2_0.md §5.2b (C3–C6).
    ///
    /// <para>Detour's straight path puts a vertex ON the eroded mesh corner; a car's tightest arc (radius R) tangent to both legs passes
    /// R·(1/cos(φ/2) − 1) inside it — into the clearance the bake bought. So each interior vertex turning ≥ <see cref="MinTurnDeg"/> is
    /// shifted OUT along its bisector by that amount (C3) — when the navmesh has room there (C4: the full shift, else ½, else ¼, else the
    /// vertex stays) — and replaced by an arc of radius R tangent to both new legs, whose innermost point is the original vertex. The
    /// tangent length is clamped to half of each adjacent leg (C5); a vertex with a non-Walk traversal (a door) is kept exactly (C6).</para>
    /// </summary>
    public static class CornerRounding
    {
        /// <summary>A vertex turning less than this is left alone — road legs are sampled a few degrees at a time (§5.2a D4).</summary>
        public const float MinTurnDeg = 10f;

        /// <summary>A hairpin past this is left alone: an arc tangent to two nearly opposite legs has no sensible shape.</summary>
        public const float MaxTurnDeg = 170f;

        /// <summary>The arc is sampled at most this many degrees apart.</summary>
        public const float ArcStepDeg = 15f;

        /// <summary>C4 — a shifted vertex counts as on the mesh when it projects within one Vehicle-layer cell (0.3 m, §14).</summary>
        public const float OnMeshTolerance = 0.3f;

        /// <summary>The radius a vehicle's corners are rounded for: WheelBase / tan(MaxSteerAngle) — 0 (do not round) when either is unset.</summary>
        public static float TurnRadius(float wheelBase, float maxSteerAngle)
            => wheelBase > 0f && maxSteerAngle > 0.01f ? wheelBase / MathF.Tan(maxSteerAngle) : 0f;

        /// <summary>
        /// Rounds <paramref name="points"/> (with optional per-point <paramref name="traversals"/>) for <paramref name="radius"/> into
        /// <paramref name="outPoints"/> / <paramref name="outTraversals"/> (cleared first). <paramref name="navmesh"/> null ⇒ every shift
        /// has room. Returns how many corners were rounded (⭐ CE-3850: + 1 when a run of close vertices was collapsed into one corner — the output differs from the input).
        /// <para>⭐ Air Ops slice 2 — <paramref name="shiftOut"/> false skips C3 (the shift is a GROUND clearance rule): a plain fillet
        /// tangent to the original legs, so consecutive arcs join their shared leg without a kink. An aircraft's path
        /// (<c>AirRoute.Compile</c>) uses it; every ground caller keeps the default.</para>
        /// </summary>
        public static int Round(IReadOnlyList<Vector3> points, byte[]? traversals, float radius, INavmeshProvider? navmesh, uint layerMask,
                                List<Vector3> outPoints, List<byte> outTraversals, bool shiftOut = true)
        {
            // ⭐⭐ CE-3850 — ONE corner, however many vertices Detour put on it: a straight path round an eroded mesh corner (📐 vf-convoy-takes-bridge: a bridge's foot) came
            //   as six vertices within 3 m, each leg under a metre, so C5 clamped every arc's tangent to half a leg — no rounding at all, and a truck (R 11.8 m) overshot the
            //   90° turn onto the deck by ~30 m. Consecutive Walk vertices each within MergeM of the last (a run within MaxRunM) become the one corner where the leg in meets the leg out.
            int collapsed = 0;   // ⚠ counted in the return: a caller that keeps its input when nothing was "rounded" must take a collapsed corner too
            if (radius > 0f && points.Count >= 4)
            {
                var merged = t_merged ??= new List<Vector3>(); var mergedT = t_mergedT ??= new List<byte>();
                if (Collapse(points, traversals, merged, mergedT)) { points = merged; traversals = t_mergedTArray = ToArray(mergedT, t_mergedTArray); collapsed = 1; }
            }
            outPoints.Clear(); outTraversals.Clear();
            int n = points.Count;
            byte Trav(int i) => traversals != null && i < traversals.Length ? traversals[i] : (byte)0;
            if (n == 0) return 0;
            outPoints.Add(points[0]); outTraversals.Add(Trav(0));
            if (n < 3 || radius <= 0f)
            {
                for (int i = 1; i < n; i++) { outPoints.Add(points[i]); outTraversals.Add(Trav(i)); }
                return 0;
            }

            int rounded = 0;
            float minTurn = MinTurnDeg * MathF.PI / 180f, maxTurn = MaxTurnDeg * MathF.PI / 180f;
            var pts = points;
            bool Free(int k)
            {
                if (k <= 0 || k >= n - 1 || Trav(k) != 0) return true;
                var a = Xy(pts[k] - pts[k - 1]); var b = Xy(pts[k + 1] - pts[k]);
                float la = a.Length(), lb = b.Length();
                if (la < 1e-3f || lb < 1e-3f) return false;
                float turn = MathF.Acos(Math.Clamp(Vector2.Dot(a / la, b / lb), -1f, 1f));
                return turn < minTurn || turn > maxTurn;
            }
            for (int i = 1; i < n - 1; i++)
            {
                Vector3 p0 = points[i - 1], v = points[i], p1 = points[i + 1];
                // ⭐ CE-3850 — a leg whose other end will NOT be rounded (the path's end, a door, a turn under MinTurnDeg) lends this arc its WHOLE length (C5's half is so two arcs
                //   never overlap): 📐 a truck's 90° turn onto a bridge 10 m past the last kink got a 5 m arc for its 11.8 m radius and overshot the deck
                float shareIn = Free(i - 1) ? FreeShare : 0.5f, shareOut = Free(i + 1) ? FreeShare : 0.5f;
                if (Trav(i) != 0 || !TryRound(p0, v, p1, radius, minTurn, maxTurn, navmesh, layerMask, outPoints, shiftOut, shareIn, shareOut))
                {
                    outPoints.Add(v);
                    outTraversals.Add(Trav(i));
                    continue;
                }
                rounded++;
                while (outTraversals.Count < outPoints.Count) outTraversals.Add(0);
            }
            outPoints.Add(points[n - 1]); outTraversals.Add(Trav(n - 1));
            return rounded + collapsed;
        }

        /// <summary>⭐ CE-3850 — consecutive vertices this close (m) to each other belong to one corner (📐 Detour put a bridge foot's corner as steps of 1.2 and 1.7 m).</summary>
        public const float MergeM = 3f;

        /// <summary>⭐ CE-3850 — a run of close vertices is one corner only while it stays within this of its first (m).</summary>
        public const float MaxRunM = 8f;

        [ThreadStatic] private static List<Vector3>? t_merged;
        [ThreadStatic] private static List<byte>? t_mergedT;
        [ThreadStatic] private static byte[]? t_mergedTArray;

        private static byte[] ToArray(List<byte> src, byte[]? buffer)
        {
            if (buffer == null || buffer.Length < src.Count) buffer = new byte[Math.Max(src.Count, 2 * (buffer?.Length ?? 0))];
            for (int i = 0; i < src.Count; i++) buffer[i] = src[i];
            for (int i = src.Count; i < buffer.Length; i++) buffer[i] = 0;
            return buffer;
        }

        /// <summary>⭐ CE-3850 — collapses each run of interior Walk vertices within <see cref="MergeM"/> into one corner (the legs' intersection, or the run's mean when the
        /// legs do not meet near it). False when nothing collapsed (the caller keeps the input).</summary>
        private static bool Collapse(IReadOnlyList<Vector3> points, byte[]? traversals, List<Vector3> merged, List<byte> mergedT)
        {
            byte Trav(int i) => traversals != null && i < traversals.Length ? traversals[i] : (byte)0;
            merged.Clear(); mergedT.Clear();
            int n = points.Count; bool any = false;
            merged.Add(points[0]); mergedT.Add(Trav(0));
            for (int i = 1; i < n - 1; i++)
            {
                int j = i;
                if (Trav(i) == 0)
                    while (j + 1 < n - 1 && Trav(j + 1) == 0 && Vector2.Distance(Xy(points[j + 1]), Xy(points[j])) <= MergeM
                           && Vector2.Distance(Xy(points[j + 1]), Xy(points[i])) <= MaxRunM) j++;
                if (j == i) { merged.Add(points[i]); mergedT.Add(Trav(i)); continue; }
                any = true;
                var mean = Vector3.Zero; for (int k = i; k <= j; k++) mean += points[k]; mean /= (j - i + 1);
                var corner = mean;
                // the leg in (p[i-1] → p[i]) meets the leg out (p[j] → p[j+1])
                Vector2 a0 = Xy(points[i - 1]), a1 = Xy(points[i]), b0 = Xy(points[j]), b1 = Xy(points[j + 1]);
                Vector2 da = a1 - a0, db = b1 - b0; float den = da.X * db.Y - da.Y * db.X;
                if (MathF.Abs(den) > 1e-6f * da.Length() * db.Length())
                {
                    float t = ((b0.X - a0.X) * db.Y - (b0.Y - a0.Y) * db.X) / den;
                    var x = a0 + da * t;
                    if (Vector2.Distance(x, Xy(mean)) <= 2f * MergeM) corner = new Vector3(x, mean.Z);
                }
                merged.Add(corner); mergedT.Add(0);
                i = j;
            }
            merged.Add(points[n - 1]); mergedT.Add(Trav(n - 1));
            return any;
        }

        /// <summary>⭐ CE-3850 — the share of a leg an arc may take when the leg's other end is not rounded (a little short of all of it).</summary>
        private const float FreeShare = 0.9f;

        private static bool TryRound(Vector3 p0, Vector3 v, Vector3 p1, float radius, float minTurn, float maxTurn,
                                     INavmeshProvider? navmesh, uint layerMask, List<Vector3> outPoints, bool shiftOut, float shareIn = 0.5f, float shareOut = 0.5f)
        {
            var a = Xy(v - p0); var b = Xy(p1 - v);
            float la = a.Length(), lb = b.Length();
            if (la < 1e-3f || lb < 1e-3f) return false;
            var da = a / la; var db = b / lb;
            float turn = MathF.Acos(Math.Clamp(Vector2.Dot(da, db), -1f, 1f));
            if (turn < minTurn || turn > maxTurn) return false;

            var inner = db - da;
            if (inner.LengthSquared() < 1e-8f) return false;
            inner = Vector2.Normalize(inner);

            // ⭐⭐ CE-3850 — A SHARP TURN ONTO A LONG STRAIGHT ENDS ON ITS AXIS AT ITS START: a bridge's deck, a gate, a street's mouth — the arc is laid on the APPROACH side,
            //   finishing exactly at the vertex (the straight's start) heading along it, so the hull is aligned before it gets there; the turn starts earlier on the approach.
            //   📌 vf-convoy-takes-bridge: the C3 arc's tail ran 10 m along the deck from its SIDE (the corner cut over the bank beside it), and an 11.8 m-radius truck never
            //   got on. Only where the whole arc has room on the mesh; else the C3 rounding below, as before.
            //   Only where the C3 arc's tail along the straight (R·tan(turn/2)) is longer than EarlyTurnTailM: a tail within a street's width (a Bradley's 3.8 m, a 10 m radius) keeps C3's outward shift and its clearance.
            if (shiftOut && turn >= EarlyTurnMinRad && radius * MathF.Tan(turn * 0.5f) > EarlyTurnTailM && TryEarlyTurn(p0, v, p1, da, db, la, lb, turn, radius, navmesh, layerMask, outPoints)) return true;

            // ⭐⭐ CE-18136 — the shift is a clearance (a metre or two at a street corner); at a hairpin its formula runs away (10 R at 170°), so it is never more than R (what a 120° turn asks).
            //   📐 lc-showcase-square: a 5 m hop to the road's middle and back made a 165° corner, shifted 10 m out onto a house front; the ambulance drove at the house for good
            float shift = radius * (1f / MathF.Cos(turn * 0.5f) - 1f);
            bool capped = shift > radius;
            if (capped) shift = radius;

            // C4 — room for the shift on the request's layer: full, ½, ¼, else keep the vertex as planned.
            Vector3 shifted = v;
            float shiftFraction = 0f;
            if (shiftOut)
            {
                foreach (float fraction in Fractions)
                {
                    var c = v - new Vector3(inner * (shift * fraction), 0f);
                    if (HasRoom(navmesh, c, layerMask)) { shifted = c; shiftFraction = fraction; break; }
                }
                if (shiftFraction == 0f) return false;
            }

            // C3 / C5 — the arc of radius R tangent to P0→V' and V'→P1, its tangent length clamped to half of each leg. ⚠ The
            //   neighbours stay put, so shifting V tilts both legs and the turn at V' grows: with the full shift the shift is
            //   re-solved (a few fixed-point steps, each re-checked for room) until the arc's innermost point sits ON the original
            //   vertex — else a large radius ends up inside it (measured: R 10 m cut 0.7 m inside V before).
            if (!Fillet(p0, shifted, p1, radius, out var f, shareIn, shareOut)) return false;
            if (shiftFraction == 1f && !capped)
            {
                for (int iter = 0; iter < 4; iter++)
                {
                    float inside = Vector2.Dot(f.Apex - Xy(v), inner);   // > 0 ⇒ the apex is inside the corner
                    if (MathF.Abs(inside) < 0.01f) break;
                    var candidate = shifted - new Vector3(inner * inside, 0f);
                    if (!HasRoom(navmesh, candidate, layerMask) || !Fillet(p0, candidate, p1, radius, out var fc, shareIn, shareOut)) break;
                    shifted = candidate; f = fc;
                }
            }

            float start = MathF.Atan2(f.T1.Y - f.Centre.Y, f.T1.X - f.Centre.X);
            float sweep = f.LeftTurn ? f.Turn : -f.Turn;
            int steps = Math.Max(1, (int)MathF.Ceiling(f.Turn / (ArcStepDeg * MathF.PI / 180f)));
            float r = f.Radius, t = f.Tangent;
            var centre = f.Centre;

            // Z: along the legs to the tangent points, then linearly across the arc.
            float la3 = Vector2.Distance(Xy(p0), Xy(shifted)), lb3 = Vector2.Distance(Xy(shifted), Xy(p1));
            float z1 = Lerp(p0.Z, shifted.Z, 1f - t / la3), z2 = Lerp(shifted.Z, p1.Z, t / lb3);
            for (int j = 0; j <= steps; j++)
            {
                float u = j / (float)steps;
                float ang = start + sweep * u;
                outPoints.Add(new Vector3(centre.X + r * MathF.Cos(ang), centre.Y + r * MathF.Sin(ang), Lerp(z1, z2, u)));
            }
            return true;
        }

        private static readonly float[] Fractions = { 1f, 0.5f, 0.25f };

        /// <summary>⭐ CE-3850 — a turn at least this sharp onto a straight at least <see cref="EarlyTurnStraightRadii"/> radii long ends on the straight's axis at its start.</summary>
        private const float EarlyTurnMinRad = 60f * MathF.PI / 180f;
        private const float EarlyTurnStraightRadii = 2f;
        /// <summary>⭐ CE-3850 — a C3 arc whose tail runs further than this (m) along the straight it turns onto enters it from the side: the early turn instead.</summary>
        private const float EarlyTurnTailM = 12f;

        /// <summary>
        /// ⭐ CE-3850 — the arc of <paramref name="radius"/> tangent to the departure line AT <paramref name="v"/> and to a line from <paramref name="p0"/>: its centre is R off the
        /// departure line at v, on the turn's inner side; the approach becomes p0 → the tangent point on the circle. False when the straight is short, p0 is inside the circle,
        /// or a sample of the arc has no room on the mesh.
        /// </summary>
        private static bool TryEarlyTurn(Vector3 p0, Vector3 v, Vector3 p1, Vector2 da, Vector2 db, float la, float lb, float turn, float radius,
                                         INavmeshProvider? navmesh, uint layerMask, List<Vector3> outPoints)
        {
            if (lb < EarlyTurnStraightRadii * radius) return false;
            bool left = da.X * db.Y - da.Y * db.X >= 0f;
            var normal = left ? new Vector2(-db.Y, db.X) : new Vector2(db.Y, -db.X);   // toward the turn's centre
            var centre = Xy(v) + normal * radius;
            var q = Xy(p0) - centre; float dq = q.Length();
            if (dq <= radius * 1.05f) return false;
            // the tangent point from p0 on the side that leaves along the travel direction
            float alpha = MathF.Acos(radius / dq), baseAng = MathF.Atan2(q.Y, q.X);
            float ang = left ? baseAng + alpha : baseAng - alpha;   // a left (CCW) turn runs down the circle's far side from p0, a right one the near
            var t1 = centre + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * radius;
            float end = MathF.Atan2(Xy(v).Y - centre.Y, Xy(v).X - centre.X);
            float sweep = end - ang;
            if (left) { while (sweep < 0f) sweep += 2f * MathF.PI; } else { while (sweep > 0f) sweep -= 2f * MathF.PI; }
            if (MathF.Abs(sweep) > turn + 0.6f) return false;   // a loop, not a turn
            if (Vector2.Distance(Xy(p0), t1) < 0.5f) return false;
            int steps = Math.Max(1, (int)MathF.Ceiling(MathF.Abs(sweep) / (ArcStepDeg * MathF.PI / 180f)));
            float z0 = p0.Z, zv = v.Z;
            for (int j = 0; j <= steps; j++)
            {
                float a = ang + sweep * j / steps;
                var pt = new Vector3(centre.X + radius * MathF.Cos(a), centre.Y + radius * MathF.Sin(a), zv);
                if (j > 0 && j < steps && !HasRoom(navmesh, pt, layerMask)) return false;
            }
            float zt1 = Lerp(z0, zv, Math.Clamp(1f - Vector2.Distance(t1, Xy(v)) / MathF.Max(la, 1e-3f), 0f, 1f));
            for (int j = 0; j <= steps; j++)
            {
                float a = ang + sweep * j / steps, u = j / (float)steps;
                outPoints.Add(new Vector3(centre.X + radius * MathF.Cos(a), centre.Y + radius * MathF.Sin(a), Lerp(zt1, zv, u)));
            }
            return true;
        }

        private struct Arc { public Vector2 T1, Centre, Apex; public float Turn, Radius, Tangent; public bool LeftTurn; }

        /// <summary>The arc of radius ≤ <paramref name="radius"/> tangent to P0→V and V→P1 (C5: tangent length ≤ half of each leg).</summary>
        private static bool Fillet(Vector3 p0, Vector3 v, Vector3 p1, float radius, out Arc arc, float shareIn = 0.5f, float shareOut = 0.5f)
        {
            arc = default;
            var a = Xy(v - p0); var b = Xy(p1 - v);
            float la = a.Length(), lb = b.Length();
            if (la < 1e-3f || lb < 1e-3f) return false;
            var da = a / la; var db = b / lb;
            float turn = MathF.Acos(Math.Clamp(Vector2.Dot(da, db), -1f, 1f));
            if (turn < 1e-3f || (db - da).LengthSquared() < 1e-8f) return false;
            float half = turn * 0.5f;
            float r = radius, t = r * MathF.Tan(half);
            float tMax = MathF.Min(shareIn * la, shareOut * lb);
            if (t > tMax) { t = tMax; r = t / MathF.Tan(half); }
            var inner = Vector2.Normalize(db - da);
            var s = Xy(v);
            var centre = s + inner * (r / MathF.Cos(half));
            arc = new Arc
            {
                T1 = s - da * t, Centre = centre, Apex = centre - inner * r,
                Turn = turn, Radius = r, Tangent = t, LeftTurn = da.X * db.Y - da.Y * db.X >= 0f,
            };
            return true;
        }

        private static bool HasRoom(INavmeshProvider? navmesh, Vector3 p, uint layerMask)
        {
            if (navmesh == null) return true;
            if (!navmesh.ProjectToNavmesh(p, out var snapped, layerMask)) return false;
            return Vector2.DistanceSquared(Xy(snapped), Xy(p)) <= OnMeshTolerance * OnMeshTolerance;
        }

        private static Vector2 Xy(Vector3 v) => new(v.X, v.Y);
        private static float Lerp(float a, float b, float u) => a + (b - a) * u;
    }
}
