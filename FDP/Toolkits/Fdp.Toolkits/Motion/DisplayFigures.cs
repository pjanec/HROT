using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Numerics;
using System.Runtime.InteropServices;
using Fdp.Toolkit.Navigation;

namespace Fdp.Toolkit.Motion
{
    /// <summary>⭐ CE-19000 — the coloured smoke goes on or off where the aircraft crosses <see cref="S"/> of its path.</summary>
    public struct AirSmokeSwitch
    {
        /// <summary>Metres along the path.</summary>
        public float S;
        public bool On;
        /// <summary>0xRRGGBBAA; 0 = the aircraft's own colour.</summary>
        public uint Rgba;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-19000</c> (📄 docs/designs/air-show/DESIGN_Air_Show.md §2) — a route with aerobatic FIGURES (<see cref="RouteFigure"/> on a waypoint), or with smoke, → one exact 3-D line: at every sample the point, the nose and the
    /// wings' up, the speed flown there, all by the TRUE length along it (a loop has no length on the map). Every waypoint is passed exactly, heading for the next one; a figure starts at its waypoint and ends flying level.
    /// <para>The shapes are strings of lines and circular arcs, as a pilot's sequence card writes them. The speed follows from them: a figure trades it for height and back, between figures the engine works toward the leg's speed. A figure asking more g than the type stands, or
    /// flown slower than it can fly, or into the ground, is REFUSED with the reason — exact does not mean impossible.</para>
    /// </summary>
    public static class DisplayFigures
    {
        /// <summary>The line's sample spacing (m).</summary>
        public const float StepM = 5f;
        /// <summary>The bank a level turn between figures is flown at (deg): 2 g.</summary>
        public const float TurnBankDeg = 60f;
        /// <summary>The bank a team turns back at for its next item (deg): 3 g.</summary>
        public const float JoinBankDeg = 70f;
        /// <summary>The g a loop of no stated size starts with.</summary>
        public const float DefaultLoopG = 5f;
        /// <summary>The most a display pilot pushes (negative g).</summary>
        public const float MinG = -3.5f;
        /// <summary>No part of a display is flown lower than this over the ground (m).</summary>
        public const float FloorM = 30f;
        /// <summary>The seconds of straight flight on each side of a figure, in which the wings settle.</summary>
        public const float SettleSeconds = 1.2f;
        /// <summary>The way in: straight on first for this long, and straight in at the end for this long (s).</summary>
        public const float OutSeconds = 6f, FinalSeconds = 10f;
        /// <summary>What the airbrakes take off (m/s²).</summary>
        public const float BrakeMps2 = 5f;
        private const float G = 9.81f;

        /// <summary>Does the route need the 3-D line? (Else it is flown as any route.)</summary>
        public static bool Wanted(IReadOnlyList<NavRouteWaypoint> waypoints)
        {
            for (int i = 0; i < waypoints.Count; i++) if (waypoints[i].Figure != RouteFigure.None || waypoints[i].Smoke != RouteSmoke.Keep) return true;
            return false;
        }

        /// <summary>The line of <paramref name="waypoints"/>, flown from <paramref name="start"/> (heading <paramref name="nose"/>; joined by a turn when it is not at the first waypoint; null = the line begins at the first waypoint). Null with <paramref name="why"/> when it cannot be flown.</summary>
        public static AirPath? Compile(Vector3? start, Vector3 nose, IReadOnlyList<NavRouteWaypoint> waypoints, bool loop, in FlightParams p, Func<float, float, float>? ground, out string why)
        {
            why = "";
            ground ??= static (_, _) => 0f;
            int n = waypoints.Count;
            if (n < 2) { why = "a display route needs at least two waypoints"; return null; }
            var at = new Vector3[n];
            for (int i = 0; i < n; i++) { var w = waypoints[i]; float under = ground(w.Position.X, w.Position.Y); at[i] = w.HeightAgl > 0f ? w.Position with { Z = under + w.HeightAgl } : w.Position.Z > under + 0.5f ? w.Position : w.Position with { Z = under + (p.HoverHeightM > 0f ? p.HoverHeightM : 300f) }; }

            var line = new Line();
            var smoke = new List<AirSmokeSwitch>();
            var legSpeed = new List<(float S, float V)>();
            var inFigure = new List<(float From, float To)>();
            float cruise = p.CruiseSpeedMps > 0f ? p.CruiseSpeedMps : p.MaxSpeedMps;
            float V(int i) => waypoints[i].TargetSpeed > 0f ? waypoints[i].TargetSpeed : cruise;
            // the heading at each waypoint: at the next one; at a figure, and at the last, as it came (a figure is flown on in the line it is met on)
            Vector2 Head(int i) => waypoints[i].Figure != RouteFigure.None && (i > 0 || loop) ? Dir(at[(i + n - 1) % n], at[i]) : i < n - 1 ? Dir(at[i], at[i + 1]) : loop ? Dir(at[i], at[0]) : Dir(at[i - 1], at[i]);

            var pos = at[0]; var head = Head(0);
            var from = start ?? pos; var flat = start == null ? head : new Vector2(nose.X, nose.Y);
            line.Add(from, new Vector3(flat.LengthSquared() > 1e-6f ? Vector2.Normalize(flat) : head, 0f), Vector3.UnitZ);
            legSpeed.Add((0f, V(0)));
            if (Vector2.Distance(Xy(from), Xy(at[0])) > StepM) Leg(line, at[0], head, TurnRadius(V(0)), V(0));
            else line.Restart(at[0], head);

            int last = loop ? n : n - 1;
            for (int i = 0; i <= last; i++)
            {
                var w = waypoints[i % n];
                float v = V(i % n);
                legSpeed.Add((line.Length, v));
                if (i < n)
                {
                    if (w.Smoke != RouteSmoke.Keep) smoke.Add(new AirSmokeSwitch { S = line.Length, On = w.Smoke == RouteSmoke.On, Rgba = w.SmokeRgba });
                    if (w.Figure != RouteFigure.None)
                    {
                        line.EndRun(v);
                        float began = line.Length;
                        Fly(line, w.Figure, w.FigureSizeM, w.FigureAngleDeg, v);
                        inFigure.Add((began, line.Length));
                        if (line.Notch > began && smoke.Count > 0 && smoke[^1] is { On: true } lit && lit.S == began) smoke[^1] = lit with { S = line.Tip };
                        if (line.Notch > began) smoke.Add(new AirSmokeSwitch { S = line.Notch, On = false });   // the heart is drawn: the way out of it is not part of it
                        line.Straight(v * SettleSeconds, StepM);
                    }
                }
                if (i == last) break;
                Leg(line, at[(i + 1) % n], Head((i + 1) % n), TurnRadius(V((i + 1) % n)), v);
            }
            line.EndRun(V(last % n));
            return Finish(line, smoke, legSpeed, inFigure, loop, in p, ground, out why);
        }

        /// <summary>The radius of a level turn between figures at <paramref name="v"/> m/s.</summary>
        public static float TurnRadius(float v, float bankDeg = TurnBankDeg) => MathF.Max(50f, v * v / (G * MathF.Tan(bankDeg * MathF.PI / 180f)));

        /// <summary>The radius of a loop entered at <paramref name="v"/>: half the stated height, else the one <see cref="DefaultLoopG"/> gives.</summary>
        public static float LoopRadius(float v, float sizeM) => sizeM > 0f ? sizeM * 0.5f : v * v / (G * (DefaultLoopG - 1f));

        /// <summary>
        /// ⭐ CE-19004 — the way in: from <paramref name="from"/> heading <paramref name="nose"/> to a formation place at the line's start, about <paramref name="seconds"/> long at <paramref name="v"/>: straight on for <see cref="OutSeconds"/> (longer when there is time to spend), a turn - straight - turn, and the last <see cref="FinalSeconds"/> straight in.
        /// <paramref name="seconds"/> 0 = the shortest. It climbs <paramref name="upM"/> on the first straight and comes down on the last: whoever changes places does it in between, each at its own height.
        /// </summary>
        public static AirPath LeadIn(Vector3 from, Vector3 nose, Vector3 to, Vector2 head, float v, float seconds, float upM = 0f)
        {
            var h0 = new Vector2(nose.X, nose.Y); h0 = h0.LengthSquared() > 1e-6f ? Vector2.Normalize(h0) : head;
            float want = v * seconds, r = TurnRadius(v, JoinBankDeg), first = OutSeconds * v, last = FinalSeconds * v;
            float Length(float on, float k) { var t = Dubins(Xy(from) + h0 * on, h0, Xy(to) - head * (last * k), head, r); return on + (MathF.Abs(t.A) + MathF.Abs(t.B)) * r + t.Mid + last * k; }
            // near its start already: no round trip only to have the two straights
            float part = Length(first, 1f) <= Length(0f, 0f) + 30f * v ? 1f : Length(0.5f * first, 0.5f) <= Length(0f, 0f) + 30f * v ? 0.5f : 0f, best = first * part;
            last *= part; first = best;
            if (seconds > 0f)
            {
                float off = MathF.Abs(Length(best, 1f) - want);
                for (float on = first; on <= want; on += 25f) if (MathF.Abs(Length(on, 1f) - want) is var o && o < off) { off = o; best = on; }
                for (float on = MathF.Max(first, best - 25f), end = best + 25f; on <= end; on += 1f) if (MathF.Abs(Length(on, 1f) - want) is var o && o < off) { off = o; best = on; }
            }
            var l = new Line();
            l.Add(from, new Vector3(h0, 0f), Vector3.UnitZ);
            l.Straight(best, StepM);
            Leg(l, to - new Vector3(head * last, 0f), head, r, v);
            l.EndRun(v);
            l.Straight(last, StepM);
            l.Lift(upM, first, last);
            var speed = new float[l.P.Count]; Array.Fill(speed, v);
            var load = new float[l.P.Count]; Array.Fill(load, 1f);
            return new AirPath
            {
                Points = l.P.ToImmutableArray(), S = l.S.ToImmutableArray(), Speed = ImmutableCollectionsMarshal.AsImmutableArray(speed), Curvature = ImmutableCollectionsMarshal.AsImmutableArray(load),
                Noses = l.F.ToImmutableArray(), Ups = l.U.ToImmutableArray(),
            };
        }

        // ── the figures ──

        private static void Fly(Line l, RouteFigure figure, float size, float angleDeg, float v)
        {
            float r = LoopRadius(v, size), roll = v * RollSeconds;
            switch (figure)
            {
                case RouteFigure.AileronRoll: l.Rolling(size > 0f ? size : roll * 2f, 360f); break;
                case RouteFigure.BarrelRoll: l.Barrel(size > 0f ? size * 0.5f : v * 0.35f, v); break;
                case RouteFigure.Loop: l.Arc(r, 360f); break;
                case RouteFigure.Immelmann: l.Arc(r, 180f); l.Rolling(roll, 180f); break;
                case RouteFigure.SplitS: l.Rolling(roll, 180f); l.Arc(r, 180f); break;
                case RouteFigure.HalfCuban:   // up and over to 45° down, half a roll on that line, then level at the height it began
                {
                    float down = 2f * r;
                    l.Arc(r, 225f); l.Straight(MathF.Max(0f, (down - roll) * 0.5f), StepM); l.Rolling(MathF.Min(roll, down), 180f); l.Straight(MathF.Max(0f, (down - roll) * 0.5f), StepM); l.Arc(r, 45f);
                    break;
                }
                case RouteFigure.KnifeEdge:
                {
                    float side = angleDeg < 0f ? -90f : 90f;
                    l.Rolling(roll * 0.5f, side); l.Straight(size > 0f ? size : v * 4f, StepM); l.Rolling(roll * 0.5f, -side);
                    break;
                }
                case RouteFigure.Inverted: l.Rolling(roll, 180f); l.Straight(size > 0f ? size : v * 4f, StepM); l.Rolling(roll, 180f); break;
                case RouteFigure.Burst:   // straight up, turned to its own direction on the way, over the top and away upright
                    l.Arc(r, 90f); l.Rolling(MathF.Max(roll, r * 0.5f), angleDeg); l.Arc(r * 0.6f, 90f); l.Rolling(roll, 180f);
                    break;
                case RouteFigure.HalfHeart:   // one side of a heart: pull up to 45° BEFORE its tip (no smoke yet: that would round it), through the tip, round the lobe and straight down into the notch over it (the other side is flown the opposite way), then out level
                {
                    // a wide pull at each end where it is fast, a tight lobe where it is slow: one radius all round either breaks the wings below or stalls above
                    float wide = HeartPullM(v), lobe = (size > 0f ? size : 1000f) / 3.4142f;
                    l.Arc(wide, 45f); l.Tip = l.Length; l.Straight(2.4142f * lobe, StepM); l.Arc(lobe, 225f); l.Notch = l.Length; l.Arc(wide, 90f);
                    break;
                }
            }
        }

        /// <summary>The radius of a heart's two wide pulls at <paramref name="v"/>. Its tip is 0.707 of this past the waypoint: about 390 m at 165 m/s.</summary>
        public static float HeartPullM(float v) => v * v / (5f * G);

        /// <summary>How long half a roll takes (s).</summary>
        public const float RollSeconds = 1.4f;

        // ── the level legs ──

        /// <summary>From where the line ends to <paramref name="to"/>, arriving with heading <paramref name="head"/>: the shortest turn - straight - turn, the height eased between them.</summary>
        private static void Leg(Line l, Vector3 to, Vector2 head, float r, float v)
        {
            var from = l.At; var h0 = Vector2.Normalize(Xy(l.Nose));
            var legs = Dubins(Xy(from), h0, Xy(to), head, r);
            float total = MathF.Abs(legs.A) * r + legs.Mid + MathF.Abs(legs.B) * r;
            if (total < 0.5f) return;
            int steps = Math.Max(1, (int)MathF.Ceiling(total / StepM));
            for (int k = 1; k <= steps; k++)
            {
                float s = total * k / steps;
                var (q, h, bend) = OnDubins(Xy(from), h0, legs, r, s);
                float t = s / total, ease = t * t * (3f - 2f * t), slope = (to.Z - from.Z) * 6f * t * (1f - t) / total;
                l.Level(new Vector3(q, from.Z + (to.Z - from.Z) * ease), h, slope, bend, v);
            }
        }

        private readonly record struct Turns(float A, float Mid, float B);   // signed turn angles (+ left), the straight between

        /// <summary>The shortest of the four turn-straight-turn ways from one pose to another.</summary>
        private static Turns Dubins(Vector2 p0, Vector2 h0, Vector2 p1, Vector2 h1, float r)
        {
            var best = new Turns(0f, float.MaxValue, 0f); float bestLen = float.MaxValue;
            for (int k = 0; k < 4; k++)
            {
                float s0 = (k & 1) == 0 ? 1f : -1f, s1 = (k & 2) == 0 ? 1f : -1f;   // + = left
                var c0 = p0 + Left(h0) * (r * s0); var c1 = p1 + Left(h1) * (r * s1);
                var d = c1 - c0; float len = d.Length();
                float mid, theta;
                if (s0 == s1)
                {
                    mid = len;
                    theta = len > 1e-3f ? MathF.Atan2(d.Y, d.X) : MathF.Atan2(h0.Y, h0.X);
                }
                else
                {
                    if (len < 2f * r) continue;
                    mid = MathF.Sqrt(len * len - 4f * r * r);
                    theta = MathF.Atan2(d.Y, d.X) + s0 * MathF.Asin(2f * r / len);
                }
                float a = Turn(MathF.Atan2(h0.Y, h0.X), theta, s0), b = Turn(theta, MathF.Atan2(h1.Y, h1.X), s1);
                float total = (MathF.Abs(a) + MathF.Abs(b)) * r + mid;
                if (total < bestLen) { bestLen = total; best = new Turns(a, mid, b); }
            }
            return best;
        }

        private static float Turn(float from, float to, float side)
        {
            float a = (to - from) * side % (2f * MathF.PI);
            if (a < 0f) a += 2f * MathF.PI;
            if (a > 2f * MathF.PI - 1e-3f) a = 0f;   // (a full circle is no turn)
            return a * side;
        }

        private static (Vector2 At, Vector2 Head, float Bend) OnDubins(Vector2 p, Vector2 h, Turns t, float r, float s)
        {
            float la = MathF.Abs(t.A) * r;
            if (s <= la) return Along(p, h, MathF.Sign(t.A), r, s);
            if (la > 0f) (p, h, _) = Along(p, h, MathF.Sign(t.A), r, la);
            s -= la;
            if (s <= t.Mid) return (p + h * s, h, 0f);
            p += h * t.Mid;
            return Along(p, h, MathF.Sign(t.B), r, s - t.Mid);
        }

        private static (Vector2, Vector2, float) Along(Vector2 p, Vector2 h, float side, float r, float s)
        {
            if (side == 0f) return (p + h * s, h, 0f);
            float a = s / r; var left = Left(h) * side;
            var c = p + left * r;
            return (c + h * (r * MathF.Sin(a)) - left * (r * MathF.Cos(a)), h * MathF.Cos(a) + left * MathF.Sin(a), side / r);
        }

        // ── speed, g and the checks ──

        private static AirPath? Finish(Line l, List<AirSmokeSwitch> smoke, List<(float S, float V)> legs, List<(float From, float To)> figures, bool loop, in FlightParams p, Func<float, float, float> ground, out string why)
        {
            why = "";
            int m = l.P.Count;
            var speed = new float[m];
            float accel = p.AccelMps2 > 0f ? p.AccelMps2 : FixedWingModel.AccelMps2, v = legs[0].V, maxG = p.MaxG > 0f ? p.MaxG : 6f;
            int leg = 0, fig = 0;
            speed[0] = v;
            for (int j = 1; j < m; j++)
            {
                while (leg < legs.Count - 1 && l.S[j] >= legs[leg + 1].S) leg++;
                float want = MathF.Min(legs[leg].V, p.MaxSpeedMps), ds = l.S[j] - l.S[j - 1];
                // in a figure the engine only makes up for the drag: speed is paid for height and given back; too fast on the way down, the airbrakes come out
                while (fig < figures.Count && l.S[j] > figures[fig].To) fig++;
                bool figure = fig < figures.Count && l.S[j] > figures[fig].From;
                float a = Math.Clamp((want - v) / 1.5f, -BrakeMps2, figure ? 0f : accel) - G * 0.5f * (l.F[j].Z + l.F[j - 1].Z);
                v = MathF.Sqrt(MathF.Max(1f, v * v + 2f * a * ds));
                speed[j] = v;
            }
            var load = new float[m];
            for (int j = 1; j < m - 1; j++)
            {
                float ds = l.S[j + 1] - l.S[j - 1];
                if (ds < 1e-3f) continue;
                var bend = (l.F[j + 1] - l.F[j - 1]) / ds * (speed[j] * speed[j]);
                float g = load[j] = Vector3.Dot(bend + new Vector3(0f, 0f, G), l.U[j]) / G;
                if (g > maxG + 0.05f) { why = Say($"{g:0.0} g at {speed[j]:0} m/s, {l.S[j]:0} m along: this aircraft stands {maxG:0.0} g — a bigger figure or a slower entry"); return null; }
                if (g < MinG - 0.05f) { why = Say($"{g:0.0} g at {l.S[j]:0} m along: a pilot pushes no more than {MinG:0.0} g"); return null; }
                if (speed[j] < p.StallSpeedMps) { why = Say($"{speed[j]:0} m/s at {l.S[j]:0} m along, {l.P[j].Z:0} m up: under its stall speed {p.StallSpeedMps:0} m/s — a smaller figure or a faster entry"); return null; }
                float agl = l.P[j].Z - ground(l.P[j].X, l.P[j].Y);
                if (agl < FloorM) { why = Say($"{agl:0} m over the ground at {l.S[j]:0} m along: not under {FloorM:0} m"); return null; }
            }
            load[0] = m > 1 ? load[1] : 1f; load[m - 1] = m > 1 ? load[m - 2] : 1f;
            var points = l.P.ToArray(); var s = l.S.ToArray();
            return new AirPath
            {
                Loop = loop,
                Points = ImmutableCollectionsMarshal.AsImmutableArray(points), S = ImmutableCollectionsMarshal.AsImmutableArray(s),
                Speed = ImmutableCollectionsMarshal.AsImmutableArray(speed), Curvature = ImmutableCollectionsMarshal.AsImmutableArray(load),
                Noses = ImmutableCollectionsMarshal.AsImmutableArray(l.F.ToArray()), Ups = ImmutableCollectionsMarshal.AsImmutableArray(l.U.ToArray()), OwnRoll = ImmutableCollectionsMarshal.AsImmutableArray(l.Own.ToArray()),
                Smoke = smoke.ToImmutableArray(),
            };
        }

        private static string Say(FormattableString s) => FormattableString.Invariant(s);

        /// <summary>The line at <paramref name="s"/> metres: the point, the nose, the wings' up, the speed and the g. Before its start or past its end it goes straight on.</summary>
        public static (Vector3 At, Vector3 Nose, Vector3 Up, float Speed, float LoadG) Sample(AirPath path, float s)
        {
            var S = path.S; int last = S.Length - 1;
            if (s <= 0f) return (path.Points[0] + path.Noses[0] * s, path.Noses[0], path.Ups[0], path.Speed[0], path.Curvature[0]);
            if (s >= S[last]) return (path.Points[last] + path.Noses[last] * (s - S[last]), path.Noses[last], path.Ups[last], path.Speed[last], path.Curvature[last]);
            int hi = ImmutableArray.BinarySearch(S, s);
            if (hi < 0) hi = ~hi;
            hi = Math.Clamp(hi, 1, last);
            int lo = hi - 1;
            float span = S[hi] - S[lo], t = span > 1e-5f ? (s - S[lo]) / span : 0f;
            var nose = Vector3.Normalize(Vector3.Lerp(path.Noses[lo], path.Noses[hi], t));
            var up = Vector3.Lerp(path.Ups[lo], path.Ups[hi], t);
            up = Vector3.Normalize(up - nose * Vector3.Dot(up, nose));
            // the chord bulged onto the arc (cubic through both ends with their noses)
            float h = t * t * (3f - 2f * t);
            var at = path.Points[lo] * (1f - h) + path.Points[hi] * h + path.Noses[lo] * (span * t * (1f - t) * (1f - t)) - path.Noses[hi] * (span * t * t * (1f - t));
            return (at, nose, up, path.Speed[lo] + (path.Speed[hi] - path.Speed[lo]) * t, path.Curvature[lo] + (path.Curvature[hi] - path.Curvature[lo]) * t);
        }

        /// <summary>⭐ CE-19004 — a formation place at <paramref name="own"/> metres along the line (its <c>BackM</c> already taken off): beside it in the frame that bends and banks with the line but not in the one each aircraft rolls in about its own nose — so nobody is swung round the leader.</summary>
        public static Vector3 Place(AirPath path, float own, float leftM, float upM, out Vector3 nose, out Vector3 up, out float g)
        {
            Vector3 at; (at, nose, up, _, g) = Sample(path, own);
            if (leftM == 0f && upM == 0f) return at;
            int i = ImmutableArray.BinarySearch(path.S, own), last = path.S.Length - 1;
            if (i < 0) i = ~i;
            float roll = i <= 0 ? path.OwnRoll[0] : i > last ? path.OwnRoll[last] : path.OwnRoll[i - 1] + (path.OwnRoll[i] - path.OwnRoll[i - 1]) * (path.S[i] > path.S[i - 1] ? (own - path.S[i - 1]) / (path.S[i] - path.S[i - 1]) : 0f);
            var left = Vector3.Cross(up, nose); (float sin, float cos) = MathF.SinCos(roll);
            return at + (left * cos - up * sin) * leftM + (up * cos + left * sin) * upM;
        }

        private static Vector2 Xy(Vector3 v) => new(v.X, v.Y);
        private static Vector2 Left(Vector2 h) => new(-h.Y, h.X);
        private static Vector2 Dir(Vector3 a, Vector3 b) { var d = Xy(b) - Xy(a); return d.LengthSquared() > 1e-6f ? Vector2.Normalize(d) : Vector2.UnitX; }

        /// <summary>The line being drawn.</summary>
        private sealed class Line
        {
            public readonly List<Vector3> P = new(), F = new(), U = new();
            public readonly List<float> S = new();
            /// <summary>The roll about its own nose so far (rad).</summary>
            public readonly List<float> Own = new();
            private readonly List<float> _bank = new();   // the level run's wanted bank (rad, + = left wing down), from _run on
            private int _run;
            /// <summary>Where a heart's side begins and ends (m along).</summary>
            public float Tip, Notch;

            public Vector3 At => P[^1];
            public Vector3 Nose => F[^1];
            public float Length => S[^1];

            public void Add(Vector3 p, Vector3 f, Vector3 u)
            {
                S.Add(P.Count == 0 ? 0f : S[^1] + Vector3.Distance(P[^1], p));
                P.Add(p); F.Add(f); U.Add(u); _bank.Add(0f); Own.Add(Own.Count > 0 ? Own[^1] : 0f);
            }

            public void Restart(Vector3 p, Vector2 head) { P[0] = p; F[0] = new Vector3(head, 0f); U[0] = Vector3.UnitZ; }

            /// <summary>One sample of a level leg, its wings set when the run ends.</summary>
            public void Level(Vector3 p, Vector2 h, float slope, float bend, float v)
            {
                Add(p, Vector3.Normalize(new Vector3(h, slope)), Vector3.UnitZ);
                _bank[^1] = MathF.Atan(v * v * bend / G);
            }

            /// <summary>The level run is over: its bank, smoothed over the time a roll takes, becomes the wings' up. Level at both ends.</summary>
            public void EndRun(float v)
            {
                float half = v * SettleSeconds * 0.5f;
                int n = P.Count, lo = _run, hi = _run; double sum = 0;
                for (int j = _run; j < n; j++)
                {
                    while (hi < n && S[hi] <= S[j] + half) sum += _bank[hi++];
                    while (S[lo] < S[j] - half) sum -= _bank[lo++];
                    float edge = MathF.Min(S[j] - S[_run], S[n - 1] - S[j]) + half;                      // (outside the run the wings are level)
                    float share = Math.Clamp(edge / (2f * half), 0f, 1f), bank = (float)(sum / Math.Max(1, hi - lo)) * share;
                    share = Math.Clamp(MathF.Min(S[j] - S[_run], S[n - 1] - S[j]) / MathF.Max(1f, half), 0f, 1f);
                    var f = F[j]; var left = Vector3.Normalize(Vector3.Cross(Vector3.UnitZ, f)); var up = Vector3.Cross(f, left);
                    (float sin, float cos) = MathF.SinCos(bank * share);
                    U[j] = Vector3.Normalize(up * cos + left * sin);
                }
                _run = n - 1;
            }

            /// <summary>The line <paramref name="up"/> metres higher, climbing to it over the <paramref name="first"/> metres and back over the <paramref name="last"/>.</summary>
            public void Lift(float up, float first, float last)
            {
                float total = Length;
                if (up == 0f || total < 1f) return;
                if (first <= 0f) first = 0.1f * total;
                if (last <= 0f) last = 0.1f * total;
                for (int j = 0; j < P.Count; j++)
                {
                    bool climbs = S[j] < first; float over = climbs ? first : last, end = Math.Clamp(climbs ? S[j] / first : (total - S[j]) / last, 0f, 1f), slope = up * 6f * end * (1f - end) / over * (climbs ? 1f : -1f);
                    P[j] += new Vector3(0f, 0f, up * end * end * (3f - 2f * end));
                    var f = F[j] = Vector3.Normalize(F[j] + new Vector3(0f, 0f, slope));
                    U[j] = Vector3.Normalize(U[j] - f * Vector3.Dot(U[j], f));
                }
                for (int j = 1; j < P.Count; j++) S[j] = S[j - 1] + Vector3.Distance(P[j - 1], P[j]);
            }

            private void Begin() => _run = P.Count;

            /// <summary>Straight on along the nose.</summary>
            public void Straight(float length, float step)
            {
                if (length <= 0f) return;
                var p = At; var f = Nose; var u = U[^1]; int k = Math.Max(1, (int)MathF.Ceiling(length / step));
                for (int i = 1; i <= k; i++) Add(p + f * (length * i / k), f, u);
                Begin(); _run--;
            }

            /// <summary>Straight on while rolling by <paramref name="degrees"/> (+ = to the right), easing in and out.</summary>
            public void Rolling(float length, float degrees)
            {
                var p = At; var f = Nose; var u = U[^1]; var right = Vector3.Cross(f, u); int k = Math.Max(4, (int)MathF.Ceiling(length / StepM)); float own = Own[^1];
                for (int i = 1; i <= k; i++)
                {
                    float t = i / (float)k, a = degrees * MathF.PI / 180f * t * t * (3f - 2f * t);
                    Add(p + f * (length * t), f, Vector3.Normalize(u * MathF.Cos(a) + right * MathF.Sin(a))); Own[^1] = own + a;
                }
                Begin(); _run--;
            }

            /// <summary>Pulling toward the wings' up round a circle.</summary>
            public void Arc(float r, float degrees)
            {
                var p = At; var f = Nose; var u = U[^1]; float a = degrees * MathF.PI / 180f; int k = Math.Max(4, (int)MathF.Ceiling(r * a / StepM));
                for (int i = 1; i <= k; i++)
                {
                    (float sin, float cos) = MathF.SinCos(a * i / k);
                    Add(p + f * (r * sin) + u * (r * (1f - cos)), f * cos + u * sin, u * cos - f * sin);
                }
                if (degrees == 360f) { F[^1] = f; U[^1] = u; }
                Begin(); _run--;
            }

            /// <summary>Once round a line <paramref name="r"/> m above, the canopy toward it: long enough to need about 3 g.</summary>
            public void Barrel(float r, float v)
            {
                float length = MathF.Max(8f * r, 2f * MathF.PI * v * MathF.Sqrt(r / (1.2f * G)));
                var p = At; var f = Nose; var u = U[^1]; var right = Vector3.Cross(f, u); int k = (int)MathF.Ceiling(length / StepM), first = P.Count;
                Vector3 Pt(float t) { float a = Angle(t); return p + f * (length * t) + u * (r * (1f - MathF.Cos(a))) + right * (r * MathF.Sin(a)); }
                for (int i = 1; i <= k; i++)
                {
                    float t = i / (float)k, a = Angle(t);
                    var nose = i == k ? f : Vector3.Normalize(Pt(t + 0.0005f) - Pt(t - 0.0005f));
                    var up = u * MathF.Cos(a) - right * MathF.Sin(a);
                    Add(Pt(t), nose, Vector3.Normalize(up - nose * Vector3.Dot(up, nose)));
                }
                Begin(); _run--;
            }

            /// <summary>The barrel's angle at <paramref name="t"/> of its length: it starts and ends with no turn rate, and none of its change (the 5th-order ease).</summary>
            private static float Angle(float t) { t = Math.Clamp(t, 0f, 1f); return 2f * MathF.PI * t * t * t * (t * (t * 6f - 15f) + 10f); }
        }
    }
}
