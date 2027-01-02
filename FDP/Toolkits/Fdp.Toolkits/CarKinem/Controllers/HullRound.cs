using System;
using System.Numerics;
using Fdp.Toolkit.Navigation;

namespace CarKinem.Controllers
{
    /// <summary>
    /// ⭐⭐ <c>CE-16047</c> (📄 docs/designs/motion-models/DESIGN_Motion_Domains.md §5n) — A PERSON ON FOOT GOES ROUND A VEHICLE THAT STANDS. A live vehicle is not in the walking mesh and avoidance knows only its middle,
    /// so a walker's path may lead through it: here the point he heads for NOW moves to the corner he rounds it by, on the SHORTEST way round; his path stays what it was. Pure; allocation-free; no state
    /// (the shortest way keeps itself: every step along it shortens it).
    /// </summary>
    public static class HullRound
    {
        /// <summary>How far off the hull (m, along each axis) the corners he goes by are; the tight one where the wide one has no room; his own half width.</summary>
        public const float CornerOffM = 1.05f, TightCornerOffM = 0.45f, HalfManM = 0.25f;
        /// <summary>He turns off for a hull his path enters within this (m).</summary>
        public const float LookM = 6f;
        /// <summary>A hull whose base is farther than this above or below his feet (m) is on another level.</summary>
        public const float LevelM = 2.5f;

        /// <summary>Into how many parts a side is cut to see whether the way along it is open.</summary>
        private const int SideSamples = 4;

        /// <summary>Is there ground to walk on at a point (the walking mesh); a world without one says yes.</summary>
        public interface IGround { bool Walkable(Vector2 at); }

        /// <summary>
        /// Where he heads now: <paramref name="path"/> is his way from where he is on it. False: nothing stands in it, or what does cannot be gone round (his goal is inside it, every way is closed) — he walks as before.
        /// </summary>
        public static bool Steer<TGround>(ReadOnlySpan<VesselBox> boxes, Vector2 here, float z, ReadOnlySpan<Vector2> path, in TGround ground, out Vector2 to) where TGround : struct, IGround
        {
            to = default;
            int box = FirstAcross(boxes, z, path, -1, out var goal);
            if (box < 0) return false;
            // ⭐ CE-13470 — hulls with no room between them (a crash, a bumper-to-bumper queue) are ONE obstacle
            Span<int> group = stackalloc int[GroupMax];
            int together = Group(boxes, box, group);
            if (together > 1) return RoundGroup(boxes, group[..together], here, path, in ground, out to);
            to = Round(boxes, box, here, goal, in ground);
            if (to == goal && Crosses(boxes[box], here, goal, 0f)) return false;   // ⛔ every way closed: as before. Else he is past its corner: straight on
            // another hull on the way to that corner (a row of parked cars) is rounded first
            Span<Vector2> leg = stackalloc Vector2[2];
            for (int k = 0; k < 3; k++)
            {
                leg[0] = here; leg[1] = to;
                int next = FirstAcross(boxes, z, leg, box, out var end);
                if (next < 0) break;
                var by = Round(boxes, next, here, end, in ground);
                if (by == end) break;
                to = by; box = next;
            }
            return true;
        }

        /// <summary>The most hulls gone round as one.</summary>
        private const int GroupMax = 6;

        /// <summary>The hull <paramref name="first"/> and every one he cannot pass between it and (each grown by half his width they overlap), and so on from those.</summary>
        private static int Group(ReadOnlySpan<VesselBox> boxes, int first, Span<int> into)
        {
            into[0] = first;
            int n = 1;
            for (int k = 0; k < n; k++)
                for (int b = 0; b < boxes.Length && n < into.Length; b++)
                {
                    if (into[..n].Contains(b) || MathF.Abs(boxes[b].Z - boxes[first].Z) > LevelM || !Touch(in boxes[into[k]], in boxes[b])) continue;
                    into[n++] = b;
                }
            return n;
        }

        private static bool Touch(in VesselBox a, in VesselBox b) => !Apart(in a, in b) && !Apart(in b, in a);

        /// <summary>Is there an axis of <paramref name="a"/> along which the two, grown, do not overlap?</summary>
        private static bool Apart(in VesselBox a, in VesselBox b)
        {
            var d = Local(in a, b.Centre);
            float c = MathF.Abs(Vector2.Dot(a.Axis, b.Axis)), s = MathF.Abs(a.Axis.X * b.Axis.Y - a.Axis.Y * b.Axis.X), h = HalfManM;
            return MathF.Abs(d.X) > a.HalfLength + h + (b.HalfLength + h) * c + (b.HalfWidth + h) * s || MathF.Abs(d.Y) > a.HalfWidth + h + (b.HalfLength + h) * s + (b.HalfWidth + h) * c;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13470</c> — the shortest way round a GROUP of hulls: over the corners of all of them (wide and close by), each leg clear of every one. 📐 lc-showcase-traffic-accident: one at a time, the short way round
        /// the crashed car led into the one behind it and the short way round that one back again: two bearers with a dying man stood at the spot where they touch for 200 s.
        /// </summary>
        private static bool RoundGroup<TGround>(ReadOnlySpan<VesselBox> boxes, ReadOnlySpan<int> group, Vector2 here, ReadOnlySpan<Vector2> path, in TGround ground, out Vector2 to) where TGround : struct, IGround
        {
            to = default;
            // the path's next corner clear of them all, behind the last of them it crosses
            int leaves = -1;
            for (int i = path.Length - 1; i >= 1; i--)
            {
                if (Clear(boxes, group, path[i]) >= (i == path.Length - 1 ? 0f : HalfManM)) leaves = i;
                if (!Free(boxes, group, path[i - 1], path[i], 0f)) break;
            }
            if (leaves < 0) return false;
            var goal = path[leaves];
            float there = MathF.Max(0f, MathF.Min(HalfManM, Clear(boxes, group, goal)) - 0.01f), at = MathF.Min(there, MathF.Max(0f, Clear(boxes, group, here) - 0.01f));
            if (Free(boxes, group, here, goal, at)) { to = goal; return true; }

            Span<Vector2> node = stackalloc Vector2[GroupMax * 8];
            int n = 0;
            foreach (int b in group)
                for (int k = 0; k < 8; k++)
                {
                    float off = k < 4 ? CornerOffM : TightCornerOffM;
                    var c = World(in boxes[b], new Vector2(((k & 3) is 0 or 3 ? 1f : -1f) * (boxes[b].HalfLength + off), ((k & 3) < 2 ? 1f : -1f) * (boxes[b].HalfWidth + off)));
                    if (InAnother(boxes, b, c) || !ground.Walkable(c)) continue;
                    node[n++] = c;
                }
            // from the goal back (Dijkstra): the way on from each corner; then the best one he can walk to
            Span<float> rest = stackalloc float[GroupMax * 8];
            Span<bool> done = stackalloc bool[GroupMax * 8];
            for (int i = 0; i < n; i++) { rest[i] = Leg(boxes, group, node[i], goal, there, in ground) ? Vector2.Distance(node[i], goal) : float.MaxValue; done[i] = false; }
            while (true)
            {
                int near = -1;
                for (int i = 0; i < n; i++) if (!done[i] && rest[i] < float.MaxValue && (near < 0 || rest[i] < rest[near])) near = i;
                if (near < 0) break;
                done[near] = true;
                for (int i = 0; i < n; i++)
                {
                    float d = rest[near] + Vector2.Distance(node[i], node[near]);
                    if (!done[i] && d < rest[i] && Leg(boxes, group, node[i], node[near], HalfManM, in ground)) rest[i] = d;
                }
            }
            int best = -1;
            float shortest = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (rest[i] == float.MaxValue) continue;
                float d = Vector2.Distance(here, node[i]);
                if (d < 0.05f || d + rest[i] >= shortest || !Free(boxes, group, here, node[i], at)) continue;
                shortest = d + rest[i]; best = i;
            }
            if (best < 0) return false;
            to = node[best];
            return true;
        }

        private static bool Leg<TGround>(ReadOnlySpan<VesselBox> boxes, ReadOnlySpan<int> group, Vector2 a, Vector2 b, float room, in TGround ground) where TGround : struct, IGround
        {
            if (!Free(boxes, group, a, b, room)) return false;
            int steps = (int)(Vector2.Distance(a, b) / 1.5f) + 1;
            for (int k = 1; k < steps; k++) if (!ground.Walkable(Vector2.Lerp(a, b, (float)k / steps))) return false;
            return true;
        }

        private static bool Free(ReadOnlySpan<VesselBox> boxes, ReadOnlySpan<int> group, Vector2 a, Vector2 b, float room)
        {
            foreach (int i in group) if (Crosses(in boxes[i], a, b, room)) return false;
            return true;
        }

        private static float Clear(ReadOnlySpan<VesselBox> boxes, ReadOnlySpan<int> group, Vector2 p)
        {
            float least = float.MaxValue;
            foreach (int i in group) least = MathF.Min(least, Out(Local(in boxes[i], p), Half(in boxes[i])));
            return least;
        }

        /// <summary>The first hull the path enters within <see cref="LookM"/> (−1: none), and the next corner of the path outside it. A path that ENDS inside one is no reason to go round it (a seat, a body under it).</summary>
        private static int FirstAcross(ReadOnlySpan<VesselBox> boxes, float z, ReadOnlySpan<Vector2> path, int except, out Vector2 leaves)
        {
            leaves = default;
            int found = -1;
            float nearest = LookM;
            for (int b = 0; b < boxes.Length; b++)
            {
                ref readonly var box = ref boxes[b];
                float reach = LookM + box.HalfLength + box.HalfWidth;
                if (b == except || MathF.Abs(box.Z - z) > LevelM || Vector2.DistanceSquared(box.Centre, path[0]) > reach * reach) continue;
                float gone = 0f;
                for (int i = 0; i + 1 < path.Length && gone < nearest; i++)
                {
                    Vector2 a = Local(in box, path[i]), c = Local(in box, path[i + 1]);
                    float len = Vector2.Distance(a, c);
                    if (Across(a, c, Half(in box), 0f, out float t0, out _) && gone + t0 * len < nearest)
                    {
                        if (Leaves(in box, path, i, out var at)) { nearest = gone + t0 * len; found = b; leaves = at; }
                        break;
                    }
                    gone += len;
                }
            }
            return found;
        }

        private static bool Leaves(in VesselBox box, ReadOnlySpan<Vector2> path, int from, out Vector2 at)
        {
            var half = Half(in box);
            for (int i = from; i + 1 < path.Length; i++)
            {
                at = path[i + 1];   // ⭐ the path's own corner, never the spot where the line leaves the hull: that one wanders with him when he has no path but a line
                if (Out(Local(in box, at), half) >= HalfManM) return true;
            }
            at = path[^1];
            return Out(Local(in box, at), half) >= 0f;   // it ends right beside the hull (a door, cover behind it)
        }

        private static Vector2 Round<TGround>(ReadOnlySpan<VesselBox> boxes, int b, Vector2 here, Vector2 goal, in TGround ground) where TGround : struct, IGround
        {
            ref readonly var box = ref boxes[b];
            var half = Half(in box);
            // ⭐ how far off each side he walks: wide where it is open, close by where it is not (between two parked cars), shut where a wall stands up to it. Side i lies between corner i and the next
            int shut = 0;
            Span<float> off = stackalloc float[4];
            for (int i = 0; i < 4; i++)
            {
                off[i] = CornerOffM;
                if (Open(boxes, b, half, i, CornerOffM, in ground)) continue;
                off[i] = TightCornerOffM;
                if (!Open(boxes, b, half, i, TightCornerOffM, in ground)) shut |= 1 << i;
            }
            Span<Vector2> corner = stackalloc Vector2[4];
            for (int i = 0; i < 4; i++)
            {
                int before = (i + 3) & 3;   // corner i: between side i-1 and side i; the even sides are the long ones
                float x = (i & 1) == 0 ? off[before] : off[i], y = (i & 1) == 0 ? off[i] : off[before];
                corner[i] = new Vector2((i is 0 or 3 ? 1f : -1f) * (half.X + x), (i < 2 ? 1f : -1f) * (half.Y + y));
                var at = World(in box, corner[i]);
                if (InAnother(boxes, b, at) || !ground.Walkable(at)) corner[i] = new Vector2(float.NaN);
            }
            Vector2 from = Local(in box, here), to = Local(in box, goal), next = Next(from, to, half, corner, shut);
            return next == to ? goal : World(in box, next);
        }

        /// <summary>Can he walk along side <paramref name="i"/> of a hull, <paramref name="off"/> m from it, as far as the hull reaches?</summary>
        private static bool Open<TGround>(ReadOnlySpan<VesselBox> boxes, int b, Vector2 half, int i, float off, in TGround ground) where TGround : struct, IGround
        {
            for (int k = 0; k <= SideSamples; k++)
            {
                float f = 2f * k / SideSamples - 1f;
                var p = i switch { 0 => new Vector2(f * half.X, half.Y + off), 1 => new Vector2(-half.X - off, f * half.Y), 2 => new Vector2(f * half.X, -half.Y - off), _ => new Vector2(half.X + off, f * half.Y) };
                var at = World(in boxes[b], p);
                if (InAnother(boxes, b, at) || !ground.Walkable(at)) return false;
            }
            return true;
        }

        private static bool InAnother(ReadOnlySpan<VesselBox> boxes, int b, Vector2 at)
        {
            for (int i = 0; i < boxes.Length; i++)
                if (i != b && MathF.Abs(boxes[i].Z - boxes[b].Z) <= LevelM && Out(Local(in boxes[i], at), Half(in boxes[i])) < HalfManM) return true;
            return false;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13421</c> — the next point on the SHORTEST way from <paramref name="from"/> to <paramref name="goal"/> round a box of half extents <paramref name="half"/> (all in the box's frame): the goal when the
        /// straight line clears it or no way is open, else one of the four corners (in order round it; NaN = closed; bit i of <paramref name="shut"/>: no way from corner i to the next).
        /// 📐 The swimmers' detour (<c>OpenWaterSteer</c>, built here first) picks its side by bearing and keeps it by the mover's state or motion; asked afresh beside the hull it named two corners in turn, and a medic
        /// 6 cm off an ambulance never boarded (drone, <c>ir-traffic-accident</c>).
        /// </summary>
        public static Vector2 Next(Vector2 from, Vector2 goal, Vector2 half, ReadOnlySpan<Vector2> corner, int shut = 0)
        {
            if (Out(from, half) < 0f)   // pressed into its side: he starts at the nearest face
            {
                if (half.X - MathF.Abs(from.X) < half.Y - MathF.Abs(from.Y)) from.X = from.X < 0f ? -half.X : half.X;
                else from.Y = from.Y < 0f ? -half.Y : half.Y;
            }
            // his own width is kept off the hull, as far as where he stands and where he goes leave it
            float there = MathF.Max(0f, MathF.Min(HalfManM, Out(goal, half)) - 0.01f), here = MathF.Min(there, MathF.Max(0f, Out(from, half) - 0.01f));
            if (!Across(from, goal, half, here, out _, out _)) return goal;
            Span<float> rest = stackalloc float[4];   // from each corner on to the goal
            for (int i = 0; i < 4; i++)
                rest[i] = float.IsNaN(corner[i].X) || Across(corner[i], goal, half, there, out _, out _) ? float.MaxValue : Vector2.Distance(corner[i], goal);
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < 4; i++)
                    for (int side = 1; side <= 3; side += 2)
                    {
                        int n = (i + side) & 3;
                        if ((shut & 1 << (side == 1 ? i : n)) == 0 && rest[n] < float.MaxValue && !float.IsNaN(corner[i].X)) rest[i] = MathF.Min(rest[i], Vector2.Distance(corner[i], corner[n]) + rest[n]);
                    }
            int best = -1;
            float shortest = float.MaxValue;
            for (int i = 0; i < 4; i++)
            {
                if (rest[i] == float.MaxValue) continue;
                float d = Vector2.Distance(from, corner[i]);
                if (d < 0.05f || Across(from, corner[i], half, here, out _, out _) || d + rest[i] >= shortest) continue;   // the one he stands on is behind him
                shortest = d + rest[i]; best = i;
            }
            return best < 0 ? goal : corner[best];
        }

        private static Vector2 Half(in VesselBox box) => new(box.HalfLength, box.HalfWidth);
        private static Vector2 Local(in VesselBox box, Vector2 p) { var d = p - box.Centre; return new Vector2(Vector2.Dot(d, box.Axis), d.Y * box.Axis.X - d.X * box.Axis.Y); }
        private static Vector2 World(in VesselBox box, Vector2 p) => box.Centre + box.Axis * p.X + new Vector2(-box.Axis.Y, box.Axis.X) * p.Y;
        private static bool Crosses(in VesselBox box, Vector2 a, Vector2 b, float room) => Across(Local(in box, a), Local(in box, b), Half(in box), room, out _, out _);

        /// <summary>How far outside the box a point is (negative: inside).</summary>
        private static float Out(Vector2 p, Vector2 half) => MathF.Max(MathF.Abs(p.X) - half.X, MathF.Abs(p.Y) - half.Y);

        /// <summary>Does the line from a to b pass through the box grown by <paramref name="room"/>, and from where to where along it (0…1)?</summary>
        private static bool Across(Vector2 a, Vector2 b, Vector2 half, float room, out float t0, out float t1)
        {
            t0 = 0f; t1 = 1f;
            return Slab(a.X, b.X - a.X, half.X + room, ref t0, ref t1) && Slab(a.Y, b.Y - a.Y, half.Y + room, ref t0, ref t1) && t1 - t0 > 1e-4f;
        }

        private static bool Slab(float o, float d, float h, ref float t0, ref float t1)
        {
            if (MathF.Abs(d) < 1e-6f) return MathF.Abs(o) < h - 1e-4f;
            float a = (-h - o) / d, b = (h - o) / d;
            if (a > b) (a, b) = (b, a);
            t0 = MathF.Max(t0, a); t1 = MathF.Min(t1, b);
            return t0 < t1;
        }
    }
}
