using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Fdp.Toolkit.Navigation;
using Xunit;

namespace Fdp.Toolkits.Tests.Navigation
{
    /// <summary>
    /// ⭐⭐ <c>CE-3879</c> (fixes CE-4697; DESIGN_Bridge_Laying §12f row 13) — a vehicle path over a deck is laid along the deck's AXIS with a straight approach before the near ramp
    /// and an exit after the far one, so a hull is in line before it climbs. The deck here is the laid span of <c>bl-tank-crosses-laid-span</c>: its axis x = 80, the near ramp from
    /// y 46.2 up to 51, the far ramp from 81 down to 85.8, 4 m wide. 🔴 Red-proof: <see cref="DeckApproach.Apply"/> returning its input ⇒ the diagonal path stays diagonal.
    /// </summary>
    public class DeckApproachTests
    {
        private static readonly List<DeckApproach.Ramp> Span = new()
        {
            new(7, new Vector3(80f, 46.2f, 0f), new Vector3(80f, 51f, 1.2f), 2f),
            new(7, new Vector3(80f, 85.8f, 0f), new Vector3(80f, 81f, 1.2f), 2f),
        };

        [Fact]
        public void CE3879_ADiagonalPathOverADeck_RunsAlongItsAxis_FromAnApproachShortOfTheNearRamp()
        {
            var path = new List<Vector3> { new(104f, 24f, 0f), new(81f, 50f, 1f), new(79f, 84f, 0.5f), new(80f, 110f, 0f) };
            var pts = new List<Vector3>(); var trav = new List<byte>();
            Assert.Equal(1, DeckApproach.Apply(path, null, Span, 12f, null, pts, trav));
            Assert.Equal(new Vector3(104f, 24f, 0f), pts[0]);
            Assert.Equal(new Vector2(80f, 46.2f - DeckApproach.MinApproachM), new Vector2(pts[1].X, pts[1].Y));   // the approach: on the axis (12 asked, the minimum given)
            Assert.Equal(new Vector2(80f, 46.2f - DeckApproach.LineUpM), new Vector2(pts[2].X, pts[2].Y));        // the line-up point: the last 10 m before the ramp on the axis
            for (int i = 1; i < pts.Count - 1; i++) Assert.Equal(80f, pts[i].X, 3);            // every point from the approach to the exit is on the axis
            Assert.Equal(new Vector2(80f, 85.8f + DeckApproach.MinApproachM), new Vector2(pts[^2].X, pts[^2].Y));  // the exit, past the far foot
            Assert.Equal(new Vector3(80f, 110f, 0f), pts[^1]);
            Assert.Equal(pts.Count, trav.Count);
        }

        /// <summary>⭐ CE-3879 — a path that runs along the near bank right up to the ramp's side (📐 T32: the tank turned onto the ramp 2 m short of its foot) has its vertices
        /// close in front of the ramp dropped, so the approach and the line-up are still on the axis. 🔴 Red-proof: the drop removed ⇒ no approach (the last vertex is 2 m behind the foot).</summary>
        [Fact]
        public void CE3879_APathAlongTheBankUpToTheRampsSide_StillLinesUpOnTheAxis()
        {
            var path = new List<Vector3> { new(20f, 44f, 0f), new(76f, 44.5f, 0f), new(79.5f, 47.5f, 0.2f), new(80f, 60f, 1.2f), new(80f, 110f, 0f) };
            var pts = new List<Vector3>(); var trav = new List<byte>();
            Assert.Equal(1, DeckApproach.Apply(path, null, Span, 12f, null, pts, trav));
            Assert.Equal(new Vector3(20f, 44f, 0f), pts[0]);
            Assert.Equal(new Vector2(80f, 46.2f - DeckApproach.MinApproachM), new Vector2(pts[1].X, pts[1].Y));
            Assert.Equal(new Vector2(80f, 46.2f - DeckApproach.LineUpM), new Vector2(pts[2].X, pts[2].Y));
        }

        [Fact]
        public void CE3879_APathThatMissesTheDeck_OrComesAlongItsAxis_IsLeftAsItIs_AndAClosedApproachIsLeftOut()
        {
            var pts = new List<Vector3>(); var trav = new List<byte>();
            var away = new List<Vector3> { new(10f, 10f, 0f), new(30f, 30f, 0f) };
            Assert.Equal(0, DeckApproach.Apply(away, null, Span, 12f, null, pts, trav));
            Assert.Equal(away, pts);

            var onAxis = new List<Vector3> { new(80f, 20f, 0f), new(80f, 110f, 0f) };
            Assert.Equal(1, DeckApproach.Apply(onAxis, null, Span, 12f, null, pts, trav));
            Assert.Equal(new Vector2(80f, 46.2f), new Vector2(pts[1].X, pts[1].Y));   // already in line: no approach point, straight to the foot

            var diagonal = new List<Vector3> { new(104f, 24f, 0f), new(81f, 50f, 1f), new(79f, 84f, 0.5f), new(80f, 110f, 0f) };
            Assert.Equal(1, DeckApproach.Apply(diagonal, null, Span, 12f, _ => false, pts, trav));
            Assert.Equal(new Vector2(80f, 46.2f), new Vector2(pts[1].X, pts[1].Y));   // the approach is not drivable: left out
        }
    }
}
