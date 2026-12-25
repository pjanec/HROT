using System;
using System.Collections.Generic;
using System.Numerics;

namespace Fdp.Toolkit.Navigation
{
    /// <summary>
    /// ⭐⭐ <c>CE-3879</c> (fixes <c>CE-4697</c>; 📄 docs/designs/engineering/DESIGN_Bridge_Laying.md §12f row 13) — A HULL'S PATH ONTO A NARROW DECK RUNS ALONG THE DECK'S AXIS.
    /// A vehicle path that crosses a laid or placed span (a ramp up, the deck, a ramp down) is rewritten there as: an APPROACH point on the
    /// axis <c>approach</c> metres short of the near ramp's foot, the near foot, the near top, the far top, the far foot, and an EXIT point on the axis beyond the far foot.
    /// The solver's corner rounding (CE-3029) then rounds the corner at the approach point, so the hull is in line before its tracks touch the ramp.
    /// 📐 Before: the string-pulled path ran diagonally onto the ramp. A 7.9 m hull could not swing into line on a 4 m deck without its corners leaving the side, the kerb
    /// (BL-12 <c>HullClearance</c>) held it at the ramp's top, and the move ended <c>FailedBlocked</c> (CE-4697; ui's T32, a tank on a laid span). The same tank on the axis crossed.
    /// ⭐ Pure and allocation-free in a steady state (the caller's lists); the ramps come from the baked world (<see cref="Of"/>), so it serves every host that plans. Authored (road) bridges are left alone (<see cref="Of"/>).
    /// </summary>
    public static class DeckApproach
    {
        /// <summary>One ramp of a deck: its key (the deck it belongs to), the middle of its FOOT (on the ground) and of its TOP (at the deck), and its half width.</summary>
        public readonly record struct Ramp(int Deck, Vector3 Foot, Vector3 Top, float HalfWidth);

        /// <summary>The axis approach is never shorter than this (m): the line-up run plus room for the corner's arc.</summary>
        public const float MinApproachM = 20f;

        /// <summary>
        /// A LINE-UP point on the axis this far short of the near foot (m), between the approach and the foot. The corner rounding may set the approach's arc out from the
        /// axis (its clearance shift), and the leg from the arc's end straight to the foot then entered the ramp ~12° off (📐 measured live, T32). With this point, the last
        /// 10 m before the ramp are exactly on the axis. ⚠ An M1 (3.66 m) on a 4 m assault span has 0.17 m each side: at 7.9 m long, 1.2° of yaw puts a corner off the deck.
        /// </summary>
        public const float LineUpM = 10f;

        /// <summary>A path point already this close to the axis line, and behind the foot, needs no approach point (m).</summary>
        public const float OnAxisM = 0.5f;

        /// <summary>
        /// The ramps of every laid or placed span in <paramref name="world"/> (a <see cref="Fdp.Toolkit.Terrain.ObstacleKind.WalkableDeck"/> obstacle's walkables), into <paramref name="into"/> (cleared).
        /// ⛔ Not an authored bridge's deck: it carries a ROAD, and the road path's own shape and its corner rounding already bring a hull onto it (📐 measured: with authored decks
        /// included, <c>vf-convoy-takes-bridge</c>'s trucks missed their objective, F1 red; without them it passes).
        /// A ramp's foot is the middle of its lowest vertices, its top the middle of its highest. Call it when the world changes (it allocates nothing but the list's growth).
        /// </summary>
        public static void Of(Fdp.Toolkit.Terrain.TerrainWorld world, List<Ramp> into)
        {
            into.Clear();
            var walkables = world.Walkables;
            for (int i = 0; i < walkables.Count; i++)
            {
                var w = walkables[i];
                if (w.Kind != Fdp.Toolkit.Terrain.TerrainWalkableKind.Ramp || w.Obstacle < 0 || w.Vertices.Length < 4) continue;   // a laid / placed span only (see the summary)
                float lo = w.MinZ, hi = w.MaxZ, band = (hi - lo) * 0.25f;
                if (hi - lo < 0.05f) continue;
                Vector3 foot = default, top = default; int nf = 0, nt = 0;
                for (int v = 0; v < w.Vertices.Length; v++)
                {
                    var p = w.Vertices[v];
                    if (p.Z <= lo + band) { foot += p; nf++; }
                    else if (p.Z >= hi - band) { top += p; nt++; }
                }
                if (nf < 2 || nt < 2) continue;
                foot /= nf; top /= nt;
                float half = 0f;
                for (int v = 0; v < w.Vertices.Length; v++)
                    if (w.Vertices[v].Z <= lo + band) half = MathF.Max(half, Vector2.Distance(new Vector2(w.Vertices[v].X, w.Vertices[v].Y), new Vector2(foot.X, foot.Y)));
                int deck = w.Obstacle;
                into.Add(new Ramp(deck, foot, top, half));
            }
        }

        /// <summary>
        /// <paramref name="points"/> (with optional <paramref name="traversals"/>) with each deck crossing laid along its axis, into <paramref name="outPoints"/> / <paramref name="outTraversals"/>
        /// (cleared). <paramref name="approach"/> is the straight run before the near foot and after the far foot (≥ <see cref="MinApproachM"/>); <paramref name="isOpen"/> says whether a
        /// point is drivable ground (an approach or exit point that is not is left out). Returns how many deck crossings were laid along their axis (0 ⇒ the output equals the input).
        /// </summary>
        public static int Apply(IReadOnlyList<Vector3> points, byte[]? traversals, IReadOnlyList<Ramp> ramps, float approach, Func<Vector3, bool>? isOpen,
                                List<Vector3> outPoints, List<byte> outTraversals)
        {
            outPoints.Clear(); outTraversals.Clear();
            byte Trav(int i) => traversals != null && i < traversals.Length ? traversals[i] : (byte)0;
            approach = MathF.Max(approach, MinApproachM);
            int laid = 0, k = 0, n = points.Count;
            while (k < n)
            {
                outPoints.Add(points[k]); outTraversals.Add(Trav(k));
                if (k + 1 >= n || ramps.Count == 0) { k++; continue; }
                // the first ramp this segment goes UP (its axis and the segment agree)
                int up = -1;
                for (int r = 0; r < ramps.Count && up < 0; r++)
                    if (Crosses(points[k], points[k + 1], ramps[r]) && Along(points[k], points[k + 1], ramps[r]) > 0f) up = r;
                if (up < 0) { k++; continue; }
                // the same deck's other ramp, gone DOWN by a later segment (the last one that touches it)
                int down = -1, m = -1;
                for (int s = k; s + 1 < n; s++)
                    for (int r = 0; r < ramps.Count; r++)
                        if (r != up && ramps[r].Deck == ramps[up].Deck && Crosses(points[s], points[s + 1], ramps[r]) && Along(points[s], points[s + 1], ramps[r]) < 0f) { down = r; m = s; }
                if (down < 0) { k++; continue; }

                var a = ramps[up]; var b = ramps[down];
                var dirIn = Flat(Flat(a.Top) - Flat(a.Foot)); var dirOut = Flat(Flat(b.Foot) - Flat(b.Top));
                // the path's own vertices close in front of the near ramp are dropped (never the path's start): a path that runs along the bank right up to the ramp's
                //   side (📐 T32: the tank came along the near bank at y ≈ 52 and turned onto the ramp 2 m short of its foot) would leave no room to line up
                while (outPoints.Count > 1 && Vector2.Distance(Flat(outPoints[^1]), Flat(a.Foot)) < approach)
                {
                    outPoints.RemoveAt(outPoints.Count - 1); outTraversals.RemoveAt(outTraversals.Count - 1);
                }
                var before = outPoints[^1];
                var toFoot = Flat(a.Foot) - Flat(before);
                float off = MathF.Abs(Cross(dirIn, toFoot));
                if (off > OnAxisM)   // off the axis: line up on it (a path already on the axis needs nothing)
                {
                    // the approach, or a shorter one where the full one is not drivable; then the line-up point
                    var full = a.Foot - new Vector3(dirIn * approach, 0f);
                    var shorter = a.Foot - new Vector3(dirIn * MathF.Max(LineUpM + 4f, approach * 0.6f), 0f);
                    if (isOpen == null || isOpen(full)) Add(outPoints, outTraversals, full);
                    else if (isOpen(shorter)) Add(outPoints, outTraversals, shorter);
                    var line = a.Foot - new Vector3(dirIn * LineUpM, 0f);
                    if (isOpen == null || isOpen(line)) Add(outPoints, outTraversals, line);
                }
                Add(outPoints, outTraversals, a.Foot);
                Add(outPoints, outTraversals, a.Top);
                Add(outPoints, outTraversals, b.Top);
                Add(outPoints, outTraversals, b.Foot);
                var after = points[m + 1];
                if (Vector2.Dot(Flat(after) - Flat(b.Foot), dirOut) > approach * 0.5f)
                {
                    var p = b.Foot + new Vector3(dirOut * approach, 0f);
                    if (isOpen == null || isOpen(p)) Add(outPoints, outTraversals, p);
                }
                laid++;
                k = m + 1;   // the point after the far ramp goes on from here
            }
            return laid;
        }

        private static void Add(List<Vector3> pts, List<byte> trav, Vector3 p) { pts.Add(p); trav.Add(0); }

        private static Vector2 Flat(Vector3 v) => new(v.X, v.Y);

        private static Vector2 Flat(Vector2 v) { float l = v.Length(); return l < 1e-6f ? Vector2.UnitX : v / l; }

        private static float Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;

        /// <summary>The segment's travel along the ramp's up-axis (positive: going up).</summary>
        private static float Along(Vector3 p, Vector3 q, in Ramp r) => Vector2.Dot(Flat(q) - Flat(p), Flat(Flat(r.Top) - Flat(r.Foot)));

        /// <summary>Does the segment p→q touch the ramp's plan rectangle (foot to top, <see cref="Ramp.HalfWidth"/> each side)?</summary>
        private static bool Crosses(Vector3 p, Vector3 q, in Ramp r)
        {
            var o = Flat(r.Foot); var axis = Flat(r.Top) - o; float len = axis.Length();
            if (len < 1e-3f) return false;
            var u = axis / len; var nrm = new Vector2(-u.Y, u.X);
            // the segment in the ramp's frame: x along the axis [0, len], y across [−hw, hw] — clip it (Liang–Barsky)
            var a = Flat(p) - o; var b = Flat(q) - o;
            float ax = Vector2.Dot(a, u), ay = Vector2.Dot(a, nrm), dx = Vector2.Dot(b, u) - ax, dy = Vector2.Dot(b, nrm) - ay;
            float t0 = 0f, t1 = 1f;
            return Clip(-dx, ax, ref t0, ref t1) && Clip(dx, len - ax, ref t0, ref t1)
                && Clip(-dy, ay + r.HalfWidth, ref t0, ref t1) && Clip(dy, r.HalfWidth - ay, ref t0, ref t1);
        }

        private static bool Clip(float p, float q, ref float t0, ref float t1)
        {
            if (MathF.Abs(p) < 1e-9f) return q >= 0f;
            float t = q / p;
            if (p < 0f) { if (t > t1) return false; if (t > t0) t0 = t; }
            else { if (t < t0) return false; if (t < t1) t1 = t; }
            return true;
        }
    }
}
