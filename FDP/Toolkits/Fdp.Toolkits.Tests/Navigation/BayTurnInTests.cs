using System.Collections.Generic;
using System.Numerics;
using Fdp.Toolkit.Navigation;
using Xunit;

namespace Fdp.Toolkits.Tests.Navigation
{
    /// <summary>
    /// ⭐ <c>CE-13446</c> B-7 (📄 docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md §8.5 G4; STEER B-7) — the turn-in curve into a straight bay: the lead along the aisle,
    /// ONE quarter arc of radius r (every point r from one centre), leaving the aisle in its direction and entering the bay along its axis, ending at the bay's centre.
    /// </summary>
    public class BayTurnInTests
    {
        private static readonly Vector2 Centre = new(10f, 0f), Axis = new(0f, -1f);   // a bay whose nose points south; the aisle runs east–west north of it
        private const float Depth = 5f, R = 4f;

        [Fact]
        public void CE13446_TheTurnIn_IsALead_OneQuarterArc_ThenStraightIn()
        {
            var pts = new List<Vector3>();
            int n = BayTurnIn.Plan(new Vector2(1f, 0.1f), Centre, Axis, Depth, R, 0f, pts);   // coming east along the aisle
            Assert.Equal(BayTurnIn.ArcSteps + 3, n);
            var mouth = Centre - Axis * (Depth * 0.5f);
            var o = mouth - new Vector2(1f, 0f) * R;                                          // the arc's centre: r upstream of the mouth
            for (int k = 1; k <= BayTurnIn.ArcSteps + 1; k++)                                 // the arc: every point r from its centre
                Assert.InRange(Vector2.Distance(new Vector2(pts[k].X, pts[k].Y), o), R - 1e-3f, R + 1e-3f);
            var leave = Vector2.Normalize(new Vector2(pts[2].X - pts[1].X, pts[2].Y - pts[1].Y));
            Assert.True(Vector2.Dot(leave, new Vector2(1f, 0f)) > 0.95f, $"the arc leaves along the aisle (east), was {leave}");
            var enter = Vector2.Normalize(new Vector2(pts[^1].X - pts[^2].X, pts[^1].Y - pts[^2].Y));
            Assert.True(Vector2.Dot(enter, Axis) > 0.999f, $"the last leg runs along the bay's axis, was {enter}");
            Assert.Equal(Centre, new Vector2(pts[^1].X, pts[^1].Y));
            Assert.True(pts[0].X < pts[1].X - 2f * R, "the lead lies 2r + set-up upstream along the aisle");
            Assert.Equal(0, BayTurnIn.Plan(-Axis, Centre, Axis, Depth, R, 0f, new List<Vector3>()));   // straight down the axis: nothing to turn
        }

        [Fact]
        public void CE13446_APathIntoABay_KeepsItsFarPart_AndTheArcIsWiderOnlyAsTheAisleAllows()
        {
            var path = new List<Vector3> { new(-30f, 30f, 0f), new(-20f, 5f, 0f), new(8f, 4f, 0f), new(Centre, 0f) };
            var into = new List<Vector3>();
            Assert.True(BayTurnIn.Apply(path, Centre, Axis, Depth, R, null, into, aisle: 6f) > 0);
            Assert.Equal(path[0], into[0]);
            Assert.Equal(path[1], into[1]);                                                   // the far part kept; the near point (8, 4) replaced
            Assert.DoesNotContain(path[2], into);
            var mouth = Centre - Axis * (Depth * 0.5f);
            float r = Vector2.Distance(new Vector2(into[3].X, into[3].Y), mouth - new Vector2(1f, 0f) * 5f);
            Assert.InRange(r, 5f - 1e-3f, 5f + 1e-3f);                                        // 1.25 × 4 = 5, inside 6 − 1
            Assert.True(BayTurnIn.Apply(path, Centre, Axis, Depth, R, null, into, aisle: 4.5f) > 0);
            Assert.InRange(Vector2.Distance(new Vector2(into[3].X, into[3].Y), mouth - new Vector2(1f, 0f) * R), R - 1e-3f, R + 1e-3f);   // never tighter than the hull's own
            Assert.Equal(0, BayTurnIn.Apply(path, Centre, Axis, Depth, R, _ => false, into));  // the set-up not open ⇒ the path stays as it was
        }
    }
}
