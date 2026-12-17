using System.Numerics;
using Fdp.Interfaces;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.Core.Tkb;
using Hrot.UI.Common.AddEntity;
using Hrot.UI.Common.Map3D;
using Raylib_cs;
using Xunit;
using Hrot.Map.Common;

namespace Hrot.Presentation.Tests.Map3D;

/// <summary>
/// ⭐ CE-4806 (DESIGN_Marksmanship_Training §5b U-1b) — the face-READING half, without a GL context: the six scoring-face types (the archery 2015 and the five of B-2) are the <see cref="VisualFamily.Target"/> family by THE face reader's own
/// rule (<c>TargetScoring.FaceOf</c>, and no type outside the catalogue's six is one), their look is the stand sized from the FACE, they are in the Add Entity <b>Targets</b> group, and the face picture is drawn from the zones:
/// the centre pixel in the innermost zone's tint, the ring edges on an outline at the ring's radius, the image Width × px/m wide.
/// 🔴 Red-proof (compiles): the zones drawn inner-first (the outer covers the inner) ⇒ the centre-pixel row goes red.
/// </summary>
public sealed class TargetFamilyTests
{
    private static readonly int[] Six = { (int)TkbEntityTypes.Urban_ArcheryTarget, (int)TkbEntityTypes.Urban_RoundTenRing, (int)TkbEntityTypes.Urban_FullSilhouette, (int)TkbEntityTypes.Urban_HalfSilhouette,
                                          (int)TkbEntityTypes.Urban_HeadTarget, (int)TkbEntityTypes.Urban_NoShootSilhouette };

    [Fact]
    public void U1b_TheSixTargetTypes_AreTheTargetFamily_FromTheFaceReadersOwnRule()
    {
        var db = Map3DTests.BuiltIn();
        foreach (int type in Six)
        {
            var t = db.GetByType(type);
            Assert.Equal(VisualFamily.Target, VisualFamilies.Of(t));
            Assert.NotNull(TargetScoring.FaceOf(t, out _));
        }
        // the agreement: no other catalogue type is a Target, and every type the face reader reads IS one
        foreach (var t in db.GetAll())
            Assert.Equal(TargetScoring.FaceOf(t, out _) != null, VisualFamilies.Of(t) == VisualFamily.Target);
        Assert.Equal(Six.Length, db.GetAll().Count(t => VisualFamilies.Of(t) == VisualFamily.Target));
    }

    [Fact]
    public void U1b_ATargetsLook_IsTheStandSizedFromItsFace()
    {
        var db = Map3DTests.BuiltIn();
        foreach (int type in Six)
        {
            var t = db.GetByType(type);
            var look = EntityBodyLayer3D.Resolve(t);
            var face = TargetScoring.FaceOf(t, out float plane)!;
            Assert.Equal(VisualFamily.Target, look.Family);
            Assert.Same(face, look.Face); Assert.Equal(plane, look.FacePlane);
            Assert.Equal(TargetKits.SizeOf(face.Width, face.Height, face.FaceCentreZ), look.Size);
            Assert.Same(TargetKits.Stand(face.Width, face.Height, face.FaceCentreZ), EntityBodyLayer3D.KitOf(look));
        }
    }

    [Fact]
    public void U1b_TheSixAreInTheTargetsGroup_AndPlaceable()
    {
        var db = Map3DTests.BuiltIn();
        var groups = GalleryGroups.Parse("""{ "groups": [ { "name": "Props", "masks": [ "5" ] }, { "name": "Targets", "targets": true } ] }""");
        Assert.Equal("Targets", groups.TargetsName);
        var gallery = new GalleryData(groups, ThumbnailMap.Empty("."));
        var entries = EntityTypeCatalog.Build(db, gallery: gallery).Where(e => Six.Contains((int)e.TkbType)).ToList();
        Assert.Equal(6, entries.Count);                                                      // HideFromPalette lifted on all six
        Assert.All(entries, e => Assert.Equal("Targets", e.Group));
        Assert.DoesNotContain(EntityTypeCatalog.Build(db, gallery: gallery), e => e.Group == "Targets" && !Six.Contains((int)e.TkbType));
    }

    [Fact]
    public void U1b_ThePictureOfTheTenRing_IsDrawnFromItsZones()
    {
        var db = Map3DTests.BuiltIn();
        int type = (int)TkbEntityTypes.Urban_RoundTenRing;
        var face = TargetScoring.FaceOf(db.GetByType(type), out _)!;
        var img = TargetFacePictures.PictureOf(type, face);
        Assert.Equal((int)(face.Width * TargetFacePictures.PixelsPerMetre), img.Width); Assert.Equal((int)(face.Height * TargetFacePictures.PixelsPerMetre), img.Height);
        var centre = Raylib.GetImageColor(img, img.Width / 2, img.Height / 2);
        var tint = TargetFacePictures.TintOf(0, face.Zones.Count, false);
        Assert.Equal((tint.R, tint.G, tint.B), (centre.R, centre.G, centre.B));              // the innermost zone's tint at the centre
        // ring 5 (radius 0.25 m): the pixel just inside its edge is an outline, a pixel well between the edges is a tint
        int onEdge = (int)(0.25f * TargetFacePictures.PixelsPerMetre);
        var edge = Raylib.GetImageColor(img, img.Width / 2 + onEdge - 1, img.Height / 2 + 3);
        Assert.True(edge.R < 80 && edge.G < 80 && edge.B < 80, $"the ring's edge is an outline: {edge.R},{edge.G},{edge.B}");
        var between = Raylib.GetImageColor(img, img.Width / 2 + onEdge - 10, img.Height / 2 + 3);
        Assert.True(between.R > 150, "between the outlines it is a light tint");
    }
}
