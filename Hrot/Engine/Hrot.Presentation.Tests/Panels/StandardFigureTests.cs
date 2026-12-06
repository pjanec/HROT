using System;
using System.Numerics;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Physics.BodyParts;
using Hrot.UI.Common.Panels;
using Xunit;

namespace Hrot.Presentation.Tests.Panels;

/// <summary>
/// ⭐ CE-4817 D-1 (DESIGN_Marksmanship_Training §9a E9-1 / E9-2) — <see cref="StandardFigure"/>, the standing figure drawn FROM the hit tables, in pure geometry (no GL): a torso-front mark at the part's middle lands at the torso rectangle's
/// centre; a Rear mark lands in the BACK view, mirrored (x sign flipped against the front); every part's rectangle lies inside the figure's bounds in both views; and a mark → pixels → metres round trip through the fit transform is exact
/// to half a pixel. 🔴 Red-proof (compiles): <c>Project</c> taking x = +Y in the front view ⇒ the mirror row goes red.
/// </summary>
public sealed class StandardFigureTests
{
    private static Vector2 Centre(StandardFigure.PartRect r) => (r.Min + r.Max) * 0.5f;

    [Fact]
    public void ATorsoFrontMark_AtTheMiddle_LandsAtTheTorsoRectanglesCentre()
    {
        var (back, p) = StandardFigure.Place(PersonPart.Torso, Vector3.Zero, Facing.Front);
        Assert.False(back);
        var c = Centre(StandardFigure.Front[PersonPart.Torso]);
        Assert.InRange(MathF.Abs(p.X - c.X), 0f, 1e-4f); Assert.InRange(MathF.Abs(p.Y - c.Y), 0f, 1e-4f);
        // and every part's middle lands inside that part's own rectangle (a mark can only land on the part that recorded it)
        for (byte part = 0; part < PersonPart.Count; part++)
        {
            var (_, q) = StandardFigure.Place(part, Vector3.Zero, Facing.Front); var r = StandardFigure.Front[part];
            Assert.True(q.X >= r.Min.X - 1e-4f && q.X <= r.Max.X + 1e-4f && q.Y >= r.Min.Y - 1e-4f && q.Y <= r.Max.Y + 1e-4f, $"part {part} middle {q} not in {r}");
        }
    }

    [Fact]
    public void TheViewsAreSeenAsAPersonSeesHim_HisLeftArmOnTheViewersRightFromTheFront_HisRightArmOnTheViewersRightFromBehind()
    {
        // ⭐ CE-4817 review: the body frame is X forward · Y LEFT · Z up. Facing him, his left (+Y) is on our right; behind him, his right (−Y) is.
        Assert.True(StandardFigure.Place(PersonPart.UpperArmL, Vector3.Zero, Facing.Front).PointM.X > 0.1f, "front: his LEFT upper arm on the viewer's right");
        Assert.True(StandardFigure.Place(PersonPart.UpperArmR, Vector3.Zero, Facing.Rear).PointM.X > 0.1f, "back: his RIGHT upper arm on the viewer's right");
    }

    [Fact]
    public void ARearMark_LandsInTheBackView_MirroredAgainstTheFront()
    {
        var local = new Vector3(0f, 0.25f, 0.1f);   // his LEFT of the torso, a little above its middle
        var (fb, f) = StandardFigure.Place(PersonPart.Torso, local, Facing.Front);
        var (bb, b) = StandardFigure.Place(PersonPart.Torso, local, Facing.Rear);
        Assert.False(fb); Assert.True(bb);
        Assert.Equal(f.Y, b.Y, 4);                       // the same height
        Assert.Equal(-f.X, b.X, 4); Assert.True(MathF.Abs(f.X) > 0.05f);   // the x sign flipped between the views
        // every other face is the front view
        foreach (var face in new[] { Facing.Front, Facing.Side, Facing.Top, Facing.Bottom }) Assert.False(StandardFigure.Place(PersonPart.Head, Vector3.Zero, face).Back, face.ToString());
    }

    [Fact]
    public void EveryPartsRectangle_IsInsideTheFigureBounds_InBothViews()
    {
        Assert.Equal(PersonPart.Count, StandardFigure.Front.Length); Assert.Equal(PersonPart.Count, StandardFigure.Back.Length);
        foreach (var view in new[] { StandardFigure.Front, StandardFigure.Back })
            for (int i = 0; i < view.Length; i++)
            {
                var r = view[i];
                Assert.True(r.Max.X > r.Min.X && r.Max.Y > r.Min.Y, $"part {i} has an extent");
                Assert.True(r.Min.X >= StandardFigure.BoundsMin.X - 1e-4f && r.Max.X <= StandardFigure.BoundsMax.X + 1e-4f && r.Min.Y >= StandardFigure.BoundsMin.Y - 1e-4f && r.Max.Y <= StandardFigure.BoundsMax.Y + 1e-4f, $"part {i} {r} outside the bounds");
            }
        Assert.InRange(StandardFigure.Height, 1.6f, 1.9f);   // a standing man
        // the back view is the front mirrored about the figure's middle line x = 0
        for (int i = 0; i < PersonPart.Count; i++)
        {
            Assert.Equal(-StandardFigure.Front[i].Min.X, StandardFigure.Back[i].Max.X, 4); Assert.Equal(StandardFigure.Front[i].Min.Y, StandardFigure.Back[i].Min.Y, 4);
        }
    }

    [Fact]
    public void PlaceThroughTheFitTransform_RoundTripsWithinHalfAPixel_AndLandsOnItsPartInPixels()
    {
        var map = StandardFigure.Fit(new Vector2(100f, 50f), new Vector2(200f, 207f));
        Assert.InRange(map.Scale, 85f, 100f);   // ~157 px for 1.7 m
        var rnd = new Random(7);
        for (int n = 0; n < 200; n++)
        {
            byte part = (byte)rnd.Next(PersonPart.Count);
            var local = new Vector3((float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() - 0.5f);
            var face = (Facing)rnd.Next(5);
            var (back, pt) = StandardFigure.Place(part, local, face);
            var px = map.ToPx(pt);
            var m = new Vector2((px.X - map.Origin.X) / map.Scale, (map.Origin.Y - px.Y) / map.Scale);   // pixels back to metres
            Assert.InRange(Vector2.Distance(m, pt) * map.Scale, 0f, 0.5f);
            // the mark's pixel is inside its part's drawn pixel rectangle (± half a pixel)
            var r = (back ? StandardFigure.Back : StandardFigure.Front)[part];
            var lo = map.ToPx(new Vector2(r.Min.X, r.Max.Y)); var hi = map.ToPx(new Vector2(r.Max.X, r.Min.Y));
            Assert.True(px.X >= lo.X - 0.5f && px.X <= hi.X + 0.5f && px.Y >= lo.Y - 0.5f && px.Y <= hi.Y + 0.5f, $"part {part} {local}: {px} not in {lo}…{hi}");
        }
        // the figure fills the box's height and is centred in it
        var top = map.ToPx(new Vector2(0f, StandardFigure.BoundsMax.Y)); var bottom = map.ToPx(new Vector2(0f, StandardFigure.BoundsMin.Y));
        Assert.InRange(top.Y, 49.5f, 50.5f); Assert.InRange(bottom.Y, 206.5f, 207.5f);
    }
}
