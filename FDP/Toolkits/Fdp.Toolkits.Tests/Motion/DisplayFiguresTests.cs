using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Tkb.Domain;
using Xunit;

namespace Fdp.Toolkit.Tests.Motion
{
    /// <summary>⭐⭐ CE-19000 / CE-19001 / CE-19004 (docs/designs/air-show/DESIGN_Air_Show.md) — aerobatic figures on route waypoints: the exact line, its checks, and an aircraft flying it, alone or in a slot, with its smoke.</summary>
    public sealed class DisplayFiguresTests : IDisposable
    {
        private const float Dt = 1f / 60f, V = 170f;
        private static readonly FlightParams Jet = FlightParams.From(new FlightParamsDto { MaxSpeedMps = 240f, CruiseSpeedMps = 170f, StallSpeedMps = 45f, MaxBankDeg = 75f, ClimbMps = 30f, HoverHeightM = 300f, MaxG = 7f, AccelMps2 = 5f, RollRateDeg = 200f });
        private readonly EntityRepository _w = new();
        private sealed class Routes : IRouteSource
        {
            public NavRouteWaypoint[] Way = Array.Empty<NavRouteWaypoint>(); public bool Loop;
            public bool TryGetTrajectory(EntityRepository repo, int id, out int trajectoryId) { trajectoryId = 0; return false; }
            public bool TryGetRoute(EntityRepository repo, int id, List<NavRouteWaypoint> into, out bool loop, out int version) { into.Clear(); into.AddRange(Way); loop = Loop; version = 1; return into.Count > 0; }
        }
        private readonly Routes _routes = new();
        private readonly AirMotionSystem _air;
        private double _t;

        public DisplayFiguresTests()
        {
            _w.RegisterComponent<SimTransform>(); _w.RegisterComponent<SimVelocity>(); _w.RegisterComponent<Locomotion>(); _w.RegisterComponent<FlightParams>(); _w.RegisterComponent<FlightState>();
            _w.RegisterComponent<NavigationIntent>(); _w.RegisterComponent<NavigationStatus>(); _w.RegisterComponent<Health>(); _w.RegisterComponent<DisplaySmoke>(); _w.RegisterComponent<DisplaySlot>();
            _air = new AirMotionSystem { RouteSource = _routes };
        }
        public void Dispose() => _w.Dispose();

        private static NavRouteWaypoint Wp(float x, float y, float z, RouteFigure figure = RouteFigure.None, float size = 0f, float angle = 0f, RouteSmoke smoke = RouteSmoke.Keep, uint rgba = 0)
            => new(new Vector3(x, y, z), V, RouteWaypointKind.Pass, 0f, RouteHold.None, 0f, 0) { Figure = figure, FigureSizeM = size, FigureAngleDeg = angle, Smoke = smoke, SmokeRgba = rgba };

        private static AirPath Line(out string why, params NavRouteWaypoint[] way) => DisplayFigures.Compile(way[0].Position, Vector3.UnitX, way, false, in Jet, null, out why)!;

        /// <summary>
        /// Every figure, entered east at 170 m/s, 2 000 m up at x 3 000: where it ends (its height against the entry's), which way it then goes, always upright and level; the line is one smooth curve (each step goes where the nose points, the wings' up square to it), its length the true one,
        /// and within 7 g. 🔴 Red-proofs: the half Cuban's line half as long (<c>down = 2r</c> → r) ⇒ it ends 350 m high · the Immelmann's roll left out ⇒ it ends inverted.
        /// </summary>
        [Theory]
        [InlineData(RouteFigure.AileronRoll, 0f, 0f, 0f, 1f)]
        [InlineData(RouteFigure.BarrelRoll, 0f, 0f, 0f, 1f)]
        [InlineData(RouteFigure.Loop, 1000f, 0f, 0f, 1f)]
        [InlineData(RouteFigure.Immelmann, 1000f, 0f, 1000f, -1f)]
        [InlineData(RouteFigure.SplitS, 1400f, 0f, -1400f, -1f)]
        [InlineData(RouteFigure.HalfCuban, 1000f, 0f, 0f, -1f)]
        [InlineData(RouteFigure.KnifeEdge, 0f, -1f, 0f, 1f)]
        [InlineData(RouteFigure.Inverted, 0f, 0f, 0f, 1f)]
        [InlineData(RouteFigure.Burst, 1000f, 0f, 1050f, -1f)]
        [InlineData(RouteFigure.HalfHeart, 1000f, 0f, 291f, 1f)]
        public void CE19000_AFigure_EndsAsItShould(RouteFigure figure, float size, float angle, float rise, float heading)
        {
            var path = Line(out string why, Wp(0, 0, 2000), Wp(3000, 0, 2000, figure, size, angle), Wp(3000 + 6000 * heading, 0, 2000 + rise));
            Assert.True(path != null, why);
            float maxG = 0f, minG = 9f, gone = 0f; int end = -1; bool started = false;
            for (int j = 1; j < path!.Points.Length; j++)
            {
                var step = path.Points[j] - path.Points[j - 1]; float d = step.Length();
                gone += d;
                Assert.True(d < 1e-3f || Vector3.Dot(Vector3.Normalize(step), Vector3.Normalize(path.Noses[j] + path.Noses[j - 1])) > 0.999f, $"it slides sideways {path.S[j]:0} m along");
                Assert.True(MathF.Abs(Vector3.Dot(path.Noses[j], path.Ups[j])) < 1e-3f);
                Assert.True(Vector3.Dot(path.Ups[j], path.Ups[j - 1]) > 0.97f, $"its wings snap over {path.S[j]:0} m along");
                maxG = MathF.Max(maxG, path.Curvature[j]); minG = MathF.Min(minG, path.Curvature[j]);
                bool level = path.Ups[j].Z > 0.9999f && MathF.Abs(path.Noses[j].Z) < 0.01f;
                if (!level) started = true; else if (started && end < 0) end = j;   // the first moment it is level and upright again: the figure is over
            }
            Assert.Equal(gone, path.Length, 0);
            Assert.True(end > 0, "it never came out level and upright");
            Assert.InRange(path.Points[end].Z, 2000f + rise - 5f, 2000f + rise + 5f); Assert.True(path.Noses[end].X * heading > 0.999f, "it comes out the wrong way");
            Assert.InRange(maxG, 1f, 7.05f); Assert.InRange(minG, -3.55f, 1.05f);
            var last = path.Points[^1];
            Assert.True(Vector3.Distance(last, new Vector3(3000 + 6000 * heading, 0, 2000 + rise)) < 1f, $"it ends at {last}");
        }

        /// <summary>A loop comes back to where it began, and is round. The heart's side comes down into the notch right over its tip.</summary>
        [Fact]
        public void CE19000_TheLoopCloses_AndTheHeartsNotchIsOverItsTip()
        {
            var loop = Line(out _, Wp(0, 0, 1000), Wp(3000, 0, 1000, RouteFigure.Loop, 1000f), Wp(9000, 0, 1000));
            float top = 0f, nearest = 9999f;
            for (int j = 0; j < loop.Points.Length; j++)
            {
                top = MathF.Max(top, loop.Points[j].Z);
                if (loop.S[j] > 3000f + 3000f && loop.S[j] < 3000f + 3200f) nearest = MathF.Min(nearest, Vector3.Distance(loop.Points[j], new Vector3(3000, 0, 1000)));
            }
            Assert.Equal(2000f, top, 0);
            Assert.True(nearest < 3f, $"{nearest:0.0} m from where it began");
            var heart = Line(out _, Wp(0, 0, 1000), Wp(3000, 0, 1000, RouteFigure.HalfHeart, 1000f, smoke: RouteSmoke.On), Wp(9000, 0, 1291));
            for (int j = 0; j < heart.Points.Length; j++) if (heart.Noses[j].Z < -0.99999f)
            {
                var tip = DisplayFigures.Sample(heart, heart.Smoke[0].S);
                Assert.InRange(tip.At.X, 3000f + 0.70f * DisplayFigures.HeartPullM(V), 3000f + 0.72f * DisplayFigures.HeartPullM(V)); Assert.InRange(tip.Nose.Z, 0.70f, 0.72f);   // the smoke begins at the tip, already climbing at 45°
                Assert.InRange(heart.Points[j].X, tip.At.X - 10f, tip.At.X + 10f); return;
            }
            Assert.Fail("it never points straight down");
        }

        /// <summary>⭐ CE-19004 — an aircraft 32 m to the leader's left flies where its nose points through every figure: it rolls about itself and is not swung round the leader (seen as kinks in the burst's smoke). 🔴 Red-proof: the place turned with the roll ⇒ it slides sideways.</summary>
        [Theory]
        [InlineData(RouteFigure.AileronRoll, 0f, 0f)] [InlineData(RouteFigure.Loop, 1000f, 0f)] [InlineData(RouteFigure.Immelmann, 1000f, 1000f)] [InlineData(RouteFigure.HalfCuban, 1000f, 0f)] [InlineData(RouteFigure.KnifeEdge, 0f, 0f)] [InlineData(RouteFigure.Burst, 1000f, 1050f)]
        public void CE19004_AWingman_FliesWhereItsNosePoints(RouteFigure figure, float size, float rise)
        {
            float back = figure is RouteFigure.Immelmann or RouteFigure.HalfCuban or RouteFigure.Burst ? -1f : 1f;
            var path = Line(out string why, Wp(0, 0, 2000), Wp(3000, 0, 2000, figure, size), Wp(3000 + 6000 * back, 0, 2000 + rise));
            Assert.True(path != null, why);
            var was = DisplayFigures.Place(path!, 0f, 32f, -4f, out _, out _, out _);
            for (float s = 5f; s < path!.Length; s += 5f)
            {
                var at = DisplayFigures.Place(path, s, 32f, -4f, out var nose, out _, out _); float d = Vector3.Distance(at, was);
                Assert.True(d < 0.5f || Vector3.Dot(at - was, nose) / d > 0.995f, $"it slides sideways {s:0} m along");
                was = at;
            }
        }

        /// <summary>What it could not fly is refused, with the reason. 🔴 Red-proof: the checks off ⇒ a 12 g loop is accepted.</summary>
        [Theory]
        [InlineData(RouteFigure.Loop, 400f, 1000f, "g at")]
        [InlineData(RouteFigure.Loop, 2400f, 1000f, "stall")]
        [InlineData(RouteFigure.SplitS, 1300f, 1200f, "over the ground")]
        public void CE19000_WhatItCannotFly_IsRefused(RouteFigure figure, float size, float height, string says)
        {
            Assert.Null(Line(out string why, Wp(0, 0, height), Wp(3000, 0, height, figure, size), Wp(9000, 0, height)));
            Assert.Contains(says, why);
        }

        /// <summary>Every air-show scenario's routes can be flown by the MB-339 as they are written (over ground at 100 m). 🔴 Red-proof: a loop of 600 m in one ⇒ refused, with its g.</summary>
        [Fact]
        public void CE19000_TheAirShowScenarios_CanBeFlown()
        {
            var dir = new System.IO.DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !System.IO.Directory.Exists(System.IO.Path.Combine(dir.FullName, "scenarios", "demos", "air"))) dir = dir.Parent;
            var mb339 = FlightParams.From(new FlightParamsDto { MaxSpeedMps = 245f, CruiseSpeedMps = 165f, StallSpeedMps = 42f, MaxBankDeg = 60f, ClimbMps = 33f, HoverHeightM = 300f, AccelMps2 = 4f, MaxG = 7.3f, RollRateDeg = 200f });
            int routes = 0;
            foreach (string folder in System.IO.Directory.GetDirectories(System.IO.Path.Combine(dir!.FullName, "scenarios", "demos", "air"), "as-*"))
            {
                using var doc = System.Text.Json.JsonDocument.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(folder, "scenario.json")));
                foreach (var e in doc.RootElement.GetProperty("entities").EnumerateObject())
                {
                    if (!e.Value.TryGetProperty("RoutePlan", out var plan)) continue;
                    var way = new List<NavRouteWaypoint>();
                    foreach (var w in plan.GetProperty("Waypoints").EnumerateArray())
                    {
                        float F(string n) => w.TryGetProperty(n, out var v) ? v.GetSingle() : 0f;
                        way.Add(new NavRouteWaypoint(new Vector3(F("X"), F("Y"), F("Z")), F("TargetSpeed"), RouteWaypointKind.Pass, F("HeightAgl"), RouteHold.None, 0f, 0)
                            { Figure = w.TryGetProperty("Figure", out var f) ? Enum.Parse<RouteFigure>(f.GetString()!) : default, FigureSizeM = F("FigureSizeM"), FigureAngleDeg = F("FigureAngleDeg") });
                    }
                    Assert.True(DisplayFigures.Compile(null, Vector3.UnitX, way, false, in mb339, static (_, _) => 100f, out string why) != null, $"{System.IO.Path.GetFileName(folder)}: {why}");
                    routes++;
                }
            }
            Assert.True(routes > 0);
        }

        private Entity Plane(Vector3 at, DisplaySlot? slot = null, uint own = 0)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity }); _w.AddComponent(e, new SimVelocity { Linear = new Vector3(V, 0f, 0f) });
            _w.AddComponent(e, new Locomotion { Class = LocomotionClass.FixedWing }); _w.AddComponent(e, Jet); _w.AddComponent(e, new FlightState { Airborne = 1 });
            _w.AddComponent(e, new NavigationIntent { Mode = NavigationMode.FollowRoute, IntentId = 1, RouteEntityId = 77 }); _w.AddComponent(e, new NavigationStatus()); _w.AddComponent(e, new Health { Current = 600, Max = 600 });
            if (slot is { } s) _w.AddComponent(e, s);
            if (own != 0) _w.AddComponent(e, new DisplaySmoke { OwnRgba = own });
            _w.SetAuthority<SimTransform>(e, true);
            return e;
        }

        private void Step() { _t += Dt; _w.SetSingleton(new GlobalTime { TotalTime = _t, DeltaTime = Dt }); _air.Execute(_w, Dt); }

        /// <summary>
        /// An aircraft flies it: over the top of the loop inverted, no jump in place, velocity or attitude, the angular velocity it reports turning it from frame to frame; its smoke on at the figure's waypoint in the waypoint's colour, off at the next; at the end it circles, Arrived. A steady frame allocates nothing.
        /// 🔴 Red-proof: the recovery reflex left in the way (the display branch after it) ⇒ it takes the stick on the way down.
        /// </summary>
        [Fact]
        public void CE19000_AnAircraft_FliesTheLoop_AndSwitchesItsSmoke()
        {
            _routes.Way = new[] { Wp(0, 0, 400), Wp(2000, 0, 400, RouteFigure.Loop, 1000f, smoke: RouteSmoke.On, rgba: 0x00FF00FF), Wp(6000, 0, 400, smoke: RouteSmoke.Off), Wp(9000, 0, 400) };
            var jet = Plane(new Vector3(0, 0, 400));
            bool over = false; double on = 0, off = 0; long bytes = 0; var was = _w.GetComponent<SimTransform>(jet); Vector3 v0 = new(V, 0, 0);
            for (int i = 0; i < 60 * 120 && _w.GetComponent<NavigationStatus>(jet).Result != NavigationResult.Arrived; i++)
            {
                long b = GC.GetAllocatedBytesForCurrentThread();
                Step();
                if (i == 900) bytes = GC.GetAllocatedBytesForCurrentThread() - b;
                var tf = _w.GetComponent<SimTransform>(jet); var v = _w.GetComponent<SimVelocity>(jet);
                Assert.True((v.Linear - v0).Length() < 1.6f, $"its velocity jumps by {(v.Linear - v0).Length():0.0} m/s at {_t:0.00} s");
                var spin = v.Angular; float a = spin.Length() * Dt;
                var turned = a > 1e-7f ? Quaternion.CreateFromAxisAngle(Vector3.Normalize(spin), a) * (Quaternion)was.Rotation : (Quaternion)was.Rotation;
                Assert.True(MathF.Abs(Quaternion.Dot(turned, tf.Rotation)) > 0.9999f, $"spin {spin} at {_t:0.00} s");
                if (((Vector3)tf.Position).Z > 1395f && Steer3D.Up(tf.Rotation).Z < -0.99f) over = true;
                if (_w.HasComponent<DisplaySmoke>(jet)) { var s = _w.GetComponent<DisplaySmoke>(jet); if (s.On != 0 && on == 0) { on = _t; Assert.Equal(0x00FF00FFu, s.Rgba); Assert.InRange(((Vector3)tf.Position).X, 1995f, 2005f); } if (s.On == 0 && on > 0 && off == 0) { off = _t; Assert.InRange(((Vector3)tf.Position).X, 5990f, 6010f); } }
                was = tf; v0 = v.Linear;
            }
            Assert.True(over, "never inverted over the top");
            Assert.True(on > 0 && off > on + 15, $"smoke on {on:0.0} s, off {off:0.0} s");
            Assert.Equal(NavigationResult.Arrived, _w.GetComponent<NavigationStatus>(jet).Result);
            Assert.Equal(0, bytes);
            float z = ((Vector3)_w.GetComponent<SimTransform>(jet).Position).Z;
            for (int i = 0; i < 600; i++) Step();
            Assert.InRange(((Vector3)_w.GetComponent<SimTransform>(jet).Position).Z, z - 1f, z + 1f);
        }

        /// <summary>
        /// ⭐ CE-19004 — three scattered aircraft, one flying the other way, are given one start time: each flies in by itself, never over 1.2 × the display's speed or jumping, and at that second all are in their places; then the loop, in formation.
        /// 🔴 Red-proof: the way in always the shortest (<c>best = 0</c>) ⇒ the near one is there early and hangs in the air until the others come.
        /// </summary>
        [Fact]
        public void CE19004_Scattered_TheyAreInTheirPlacesAtTheStart()
        {
            _routes.Way = new[] { Wp(0, 0, 500), Wp(3000, 0, 500, RouteFigure.Loop, 1000f), Wp(8000, 0, 500) };
            const double start = 100;
            var jets = new[]
            {
                Plane(new Vector3(-5000, 300, 450), new DisplaySlot { StartAt = start }), Plane(new Vector3(-3000, -900, 600), new DisplaySlot { BackM = 15, LeftM = 15, StartAt = start }),
                Plane(new Vector3(2000, 2500, 500), new DisplaySlot { BackM = 15, LeftM = -15, StartAt = start }),
            };
            _w.SetComponent(jets[2], new SimTransform { Position = new Vector3(2000, 2500, 500), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI) });
            var was = new Vector3[3]; for (int k = 0; k < 3; k++) was[k] = _w.GetComponent<SimTransform>(jets[k]).Position;
            float least = 999f, most = 0f; bool over = false;
            for (int i = 0; i < 60 * 150; i++)
            {
                Step();
                for (int k = 0; k < 3; k++)
                {
                    Vector3 at = _w.GetComponent<SimTransform>(jets[k]).Position;
                    Assert.True(Vector3.Distance(at, was[k]) < 1.3f * V * Dt, $"jet {k} leaps {Vector3.Distance(at, was[k]):0.0} m at {_t:0.0} s");
                    Assert.True(_t > start || Vector3.Distance(at, was[k]) > 0.75f * V * Dt, $"jet {k} hangs in the air at {_t:0.0} s");
                    was[k] = at;
                }
                if (_t < start + 1) continue;
                foreach (float d in new[] { Vector3.Distance(was[0], was[1]), Vector3.Distance(was[0], was[2]) }) { least = MathF.Min(least, d); most = MathF.Max(most, d); }
                over |= was[0].Z > 1490f;
            }
            Assert.True(over); Assert.InRange(least, 18f, 21.3f); Assert.InRange(most, 21.1f, 26f);
        }

        /// <summary>⭐ CE-19004 — from a V flying east, round into a line one behind the other flying west: on the way they change places and never come within 9 m (found by <c>as-trio</c>: two collided). 🔴 Red-proof: no <c>JoinUpM</c> (the second case) ⇒ they do.</summary>
        [Theory]
        [InlineData(20f, true)]
        [InlineData(0f, false)]
        public void CE19004_ChangingFormation_TheyDoNotMeet(float step, bool apart)
        {
            _routes.Way = new[] { Wp(6000, 0, 600), Wp(4600, 0, 600, smoke: RouteSmoke.On), Wp(0, 0, 600) };
            var jets = new Entity[3];
            for (int i = 0; i < 3; i++)
                jets[i] = Plane(new Vector3(7000 - (i == 0 ? 0 : 16), i == 0 ? 0 : i == 1 ? 16 : -16, 500), new DisplaySlot { BackM = 32 * i, UpM = -6 * i, StartAt = 75, JoinUpM = step * i });
            float least = 999f;
            for (int i = 0; i < 60 * 95; i++)
            {
                Step();
                Vector3 a = _w.GetComponent<SimTransform>(jets[0]).Position, b = _w.GetComponent<SimTransform>(jets[1]).Position, c = _w.GetComponent<SimTransform>(jets[2]).Position;
                least = MathF.Min(least, MathF.Min(Vector3.Distance(a, b), MathF.Min(Vector3.Distance(a, c), Vector3.Distance(b, c))));
            }
            Assert.True(least > 9f == apart, $"{least:0.0} m");
        }

        /// <summary>⭐ CE-19004 — three in a V fly one loop and a barrel roll: their distances never change by more than the line's bend allows, one starting 60 m off its place closes on it; each smokes in its own colour. 🔴 Red-proof: each compiling the line from where IT is ⇒ the wingmen's lines differ.</summary>
        [Fact]
        public void CE19004_AFormation_KeepsItsPlaces_ThroughALoopAndABarrelRoll()
        {
            _routes.Way = new[] { Wp(0, 0, 500), Wp(3000, 0, 500, RouteFigure.Loop, 1000f, smoke: RouteSmoke.On), Wp(7000, 0, 500, RouteFigure.BarrelRoll), Wp(12000, 0, 500) };
            var lead = Plane(new Vector3(0, 0, 500), new DisplaySlot(), 0xFFFFFFFF);
            var left = Plane(new Vector3(-15, 15, 500), new DisplaySlot { BackM = 15, LeftM = 15 }, 0x00FF00FF);
            var right = Plane(new Vector3(-15, -75, 500), new DisplaySlot { BackM = 15, LeftM = -15 }, 0xFF0000FF);
            float least = 999f, most = 0f;
            for (int i = 0; i < 60 * 70; i++)
            {
                Step();
                Vector3 a = _w.GetComponent<SimTransform>(lead).Position, b = _w.GetComponent<SimTransform>(left).Position, c = _w.GetComponent<SimTransform>(right).Position;
                if (i < 60 * 15) continue;
                foreach (float d in new[] { Vector3.Distance(a, b), Vector3.Distance(a, c) }) { least = MathF.Min(least, d); most = MathF.Max(most, d); }
            }
            Assert.InRange(least, 19.5f, 21.3f); Assert.InRange(most, 21.1f, 22.9f);
            Assert.Equal((0xFFFFFFFFu, 0x00FF00FFu, 0xFF0000FFu), (_w.GetComponent<DisplaySmoke>(lead).Rgba, _w.GetComponent<DisplaySmoke>(left).Rgba, _w.GetComponent<DisplaySmoke>(right).Rgba));
        }
    }
}
