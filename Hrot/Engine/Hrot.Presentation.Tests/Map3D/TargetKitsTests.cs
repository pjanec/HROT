using System.Numerics;
using Hrot.UI.Common.Map3D;
using Xunit;

namespace Hrot.Presentation.Tests.Map3D;

/// <summary>
/// ⭐ CE-4806 (DESIGN_Marksmanship_Training §5b U1-1) — the target STAND kit, without a GL context: the legs reach the ground, the frame and the paper are around / at the face, the paper's FRONT is local +X at Length / 2, the
/// paper is as large as the face (±1 mm), a second ask returns the SAME kit (0 B), and <see cref="VisualFamily.Target"/> was appended (never inserted: a byte others store).
/// 🔴 Red-proof (compiles): the paper's x centre moved to 0 (the front no longer at +X) ⇒ the front row goes red.
/// </summary>
public sealed class TargetKitsTests
{
    private static (Vector3 Min, Vector3 Max) Box(KitPart p, Vector3 size) => (p.Centre * size - p.Extent * size / 2f, p.Centre * size + p.Extent * size / 2f);

    [Fact]
    public void U1a_TheStand_HasLegsToTheGround_ThePaperFrontAtPlusX_AndThePaperTheSizeOfTheFace()
    {
        var kit = TargetKits.Stand(1.0f, 1.0f, 1.2f);
        var size = TargetKits.SizeOf(1.0f, 1.0f, 1.2f);
        var paper = Assert.Single(kit.Parts, p => p.Colour == ColourRole.Bone);
        var (pmin, pmax) = Box(paper, size);
        Assert.InRange(pmax.X, size.X / 2f - 0.001f, size.X / 2f + 0.001f);               // the front: local +X at Length / 2
        Assert.InRange(pmax.Y - pmin.Y, 0.999f, 1.001f); Assert.InRange(pmax.Z - pmin.Z, 0.999f, 1.001f);   // the paper = the face (±1 mm)
        Assert.InRange((pmin.Z + pmax.Z) / 2f, 1.199f, 1.201f);                            // centred at the face's height
        var wood = kit.Parts.Where(p => p.Colour == ColourRole.Wood).ToArray();
        Assert.Equal(6, wood.Length);                                                       // four frame bars + two legs
        var legs = wood.Where(p => Box(p, size).Min.Z < 0.001f).ToArray();
        Assert.Equal(2, legs.Length);                                                       // the legs reach down to z = 0
        foreach (var bar in wood.Except(legs))                                              // the four bars lie OUTSIDE the face rectangle
        {
            var (bmin, bmax) = Box(bar, size);
            Assert.True(bmin.Y >= pmax.Y - 0.001f || bmax.Y <= pmin.Y + 0.001f || bmin.Z >= pmax.Z - 0.001f || bmax.Z <= pmin.Z + 0.001f, "a frame bar sits around the face, not over it");
        }
    }

    [Fact]
    public void U1a_TheStand_IsCachedPerFace_And_TheFamilyWasAppended()
    {
        var first = TargetKits.Stand(0.8f, 1.1f, 0.9f);
        _ = TargetKits.Stand(0.8f, 1.1f, 0.9f);   // warm: the first hit pays the JIT of the generic lookup, not the lookup
        long before = GC.GetAllocatedBytesForCurrentThread();
        var again = TargetKits.Stand(0.8f, 1.1f, 0.9f);
        long delta = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Same(first, again); Assert.Equal(0L, delta);
        Assert.NotSame(first, TargetKits.Stand(0.8f, 1.1f, 1.0f));
        Assert.Equal((int)VisualFamily.Device + 1, (int)VisualFamily.Target);              // appended after the last family, never inserted
    }
}
