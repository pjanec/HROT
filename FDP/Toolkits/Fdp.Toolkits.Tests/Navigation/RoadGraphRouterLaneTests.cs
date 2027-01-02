using System;
using System.Collections.Generic;
using System.Numerics;
using CarKinem.Road;
using Fdp.Toolkit.Navigation;
using Xunit;

namespace Fdp.Toolkit.Navigation.Tests
{
    /// <summary>
    /// ⭐ <c>CE-9003</c> (C-7, R-9006; 📄 docs/designs/vehicle-tactics/DESIGN_Road_Convoy.md) — a road leg drives its LANE: on a two-lane road (one lane each way) the
    /// emitted points (when the planner asks — <c>RoadUse.StronglyPrefer</c>, the convoy's) sit half a lane right of the centre line in the direction of travel — east-bound on the south side, west-bound on the north side; a
    /// one-lane road keeps the centre line. 🔴 Red-proof: <c>LaneOffset</c> returning 0 ⇒ both directions on the centre line ⇒ red.
    /// </summary>
    public sealed class RoadGraphRouterLaneTests
    {
        private static RoadNetworkBlob Road(int lanes, bool centres = true)
        {
            var b = new RoadNetworkBuilder();
            b.AddNode(new Vector2(0, 0)); b.AddNode(new Vector2(200, 0));
            b.AddSegment(new Vector2(0, 0), new Vector2(200, 0), new Vector2(200, 0), new Vector2(200, 0), 13.9f, 3.5f, lanes, 0, 1);
            var blob = b.Build(50f, 8, 8);
            blob.LinesAreCentres = centres;
            return blob;
        }

        private static List<Vector3> Leg(in RoadNetworkBlob road, Vector2 from, Vector2 to, bool keepLane = true)
        {
            var router = new RoadGraphRouter { KeepLane = keepLane };
            var a = RoadGraphRouter.NearestAccess(road, from, 30f); var b = RoadGraphRouter.NearestAccess(road, to, 30f);
            Assert.True(router.Route(road, a, b, out _));
            var pts = new List<Vector3>();
            router.EmitLeg(road, pts, (_, _, _) => 0f);
            return pts;
        }

        [Fact]
        public void ATwoLaneRoad_IsDrivenInTheRightLane_EachWay_AOneLaneRoad_OnItsCentreLine()
        {
            var two = Road(2);
            try
            {
                var east = Leg(two, new Vector2(20, 0), new Vector2(180, 0));
                var west = Leg(two, new Vector2(180, 0), new Vector2(20, 0));
                Assert.All(east.GetRange(1, east.Count - 2), p => Assert.Equal(-1.75f, p.Y, 2));   // east-bound: south of the centre line
                Assert.All(west.GetRange(1, west.Count - 2), p => Assert.Equal(1.75f, p.Y, 2));    // west-bound: north of it
                Assert.All(Leg(two, new Vector2(20, 0), new Vector2(180, 0), keepLane: false), p => Assert.Equal(0f, p.Y, 2));   // not asked: the centre line, as before
            }
            finally { two.Dispose(); }
            var laneLines = Road(2, centres: false);   // a net whose lines ARE lanes (imported from SUMO): driven as drawn
            try { Assert.All(Leg(laneLines, new Vector2(20, 0), new Vector2(180, 0)), p => Assert.Equal(0f, p.Y, 2)); }
            finally { laneLines.Dispose(); }
            var one = Road(1);
            try { Assert.All(Leg(one, new Vector2(20, 0), new Vector2(180, 0)), p => Assert.Equal(0f, p.Y, 2)); }
            finally { one.Dispose(); }
        }

        /// <summary>⭐⭐⭐ <c>CE-13461</c> — at the crossing of a four-lane street and a two-lane one the route goes from the lane it comes in by to the lane it leaves by where they CROSS, turning once, the short way, by 90° (0° straight on):
        /// never up to the middle of the junction and back. 📐 <c>lc-showcase-armed-response</c>, east → south (row 1): a hairpin there; the ambulance drove 270° to the left. 🔴 Red-proof: the lanes not joined ⇒ every right and left turn.</summary>
        [Theory]
        [InlineData(1, 0, 0, -1, -1.75f, -5.25f)]
        [InlineData(1, 0, 0, 1, 1.75f, -5.25f)]
        [InlineData(-1, 0, 0, 1, 1.75f, 5.25f)]
        [InlineData(-1, 0, 0, -1, -1.75f, 5.25f)]
        [InlineData(0, 1, 1, 0, 1.75f, -5.25f)]
        [InlineData(0, 1, -1, 0, 1.75f, 5.25f)]
        [InlineData(0, -1, -1, 0, -1.75f, 5.25f)]
        [InlineData(0, -1, 1, 0, -1.75f, -5.25f)]
        [InlineData(1, 0, 1, 0, float.NaN, -5.25f)]
        public void CE13461_AtACrossing_TheLanesAreJoinedWhereTheyCross(int inX, int inY, int outX, int outY, float cornerX, float cornerY)
        {
            var b = new RoadNetworkBuilder();
            var ends = new[] { new Vector2(0, 0), new Vector2(-200, 0), new Vector2(200, 0), new Vector2(0, -200), new Vector2(0, 200) };
            foreach (var n in ends) b.AddNode(n);
            for (int i = 1; i < 5; i++) b.AddSegment(ends[i], -ends[i], Vector2.Zero, -ends[i], 13.9f, 3.5f, i < 3 ? 4 : 2, i, 0);
            var road = b.Build(50f, 16, 16);
            road.LinesAreCentres = true;
            try
            {
                Vector2 din = new(inX, inY), dout = new(outX, outY);
                var pts = Leg(road, -150f * din, 150f * dout);
                float turned = 0f;
                for (int i = 1; i < pts.Count - 1; i++)
                {
                    Vector3 p = Vector3.Normalize(pts[i] - pts[i - 1]), q = Vector3.Normalize(pts[i + 1] - pts[i]);
                    turned += MathF.Abs(MathF.Atan2(p.X * q.Y - p.Y * q.X, Vector3.Dot(p, q))) * 57.29578f;
                }
                Assert.InRange(turned, 0f, din == dout ? 1f : 91f);
                if (!float.IsNaN(cornerX)) Assert.Contains(pts, p => Vector2.Distance(new Vector2(p.X, p.Y), new Vector2(cornerX, cornerY)) < 0.05f);
            }
            finally { road.Dispose(); }
        }

        /// <summary>⭐⭐ <c>CE-13461</c> — a VEHICLE beside its lane joins it ahead, on a slant: no corner sharper than 40° there, and nothing of its path lies behind where it stands. A short road leg is joined
        /// within a third of it; before a bend it joins before the bend. 🔴 Red-proof: joined at the point beside it ⇒ a right angle.</summary>
        [Theory]
        [InlineData(20f, 180f)]
        [InlineData(180f, 20f)]
        [InlineData(60f, 90f)]
        public void CE13461_AVehicleJoinsItsLaneAhead_OnASlant(float from, float to)
        {
            var road = Road(4);
            try
            {
                float way = MathF.Sign(to - from);
                var planner = new RoutePlanner();
                Assert.NotNull(planner.Plan(new RouteQuery(new Vector3(from, -way * 1f, 0f), new Vector3(to, -way * 1f, 0f), RoadUse.StronglyPrefer, layerMask: (uint)NavLayerMask.Vehicle), road, null, null, out _));
                var pts = planner.Points;
                for (int i = 0; i < pts.Count; i++) Assert.True((pts[i].X - from) * way > -0.01f, $"{pts[i]} lies behind it");
                for (int i = 1; i < pts.Count - 2; i++)   // its last corner is where it leaves the road, beside its goal
                    Assert.True(Vector3.Dot(Vector3.Normalize(pts[i] - pts[i - 1]), Vector3.Normalize(pts[i + 1] - pts[i])) > 0.766f, $"a sharp corner at {pts[i]}");
                Assert.Contains(pts, p => MathF.Abs(p.Y + way * 5.25f) < 0.01f);   // and it does drive its lane
            }
            finally { road.Dispose(); }
        }

        /// <summary>⭐⭐ <c>CE-18136</c> — 📌 lc-showcase-square: a vehicle beside the middle of a four-lane street, its lane 4.8 m the other side of it. Its route joins the road in its lane and leaves it from
        /// there: nowhere does it turn back on itself. 🔴 Red-proof: joined at the centre line ⇒ red.</summary>
        [Fact]
        public void CE18136_ARouteJoinsTheRoadInItsLane_AndLeavesItFromThere()
        {
            var road = Road(4);
            try
            {
                var planner = new RoutePlanner();
                Assert.NotNull(planner.Plan(new RouteQuery(new Vector3(20f, -3.7f, 0f), new Vector3(180f, -3.7f, 0f), RoadUse.StronglyPrefer), road, null, null, out _));
                var pts = planner.Points;
                for (int i = 1; i < pts.Count - 1; i++)
                {
                    Vector3 a = pts[i] - pts[i - 1], b = pts[i + 1] - pts[i];
                    Assert.True(Vector3.Dot(Vector3.Normalize(a), Vector3.Normalize(b)) > -0.5f, $"it turns back on itself at {pts[i]}");   // more than 120°
                }
                Assert.DoesNotContain(pts, p => p.Y > -3f);   // never at the middle of the street
            }
            finally { road.Dispose(); }
        }

        /// <summary>
        /// ⭐ <c>CE-15053</c> — a car in the outer lane of a four-lane road, its goal on the same road ahead, is never sent to the centre line and back: the route joins and leaves the road in the
        /// lane it drives, each way, and when it turns into another road. 📐 Live on demo-city-green a police car swung across the street. 🔴 Red-proof (compiling): the route joined at the entry's centre point (CE-18136's own line) ⇒ the first
        /// road point is on the centre line.
        /// </summary>
        [Theory]
        [InlineData(20f, 90f, -5.25f)]
        [InlineData(180f, 110f, 5.25f)]
        public void CE15053_ACarInItsLane_IsNotSentToTheCentreLineAndBack(float from, float to, float lane)
        {
            var road = Road(4);
            try
            {
                var planner = new RoutePlanner();
                Assert.NotNull(planner.Plan(new RouteQuery(new Vector3(from, lane, 0f), new Vector3(to, 0f, 0f), RoadUse.StronglyPrefer), road, null, null, out float distance));
                for (int i = 0; i < planner.Points.Count - 1; i++) Assert.Equal(lane, planner.Points[i].Y, 2);
                Assert.InRange(distance, 70f, 70f + 5.3f);                                      // straight ahead, then to the goal
                Assert.NotNull(planner.Plan(new RouteQuery(new Vector3(from, lane, 0f), new Vector3(to, 0f, 0f), RoadUse.Neutral), road, null, null, out _));
                Assert.Contains(planner.Points, p => MathF.Abs(p.Y) < 0.01f);                   // not asked to keep a lane: the centre line, as before
            }
            finally { road.Dispose(); }
        }
    }
}
