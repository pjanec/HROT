using System;
using System.Numerics;
using Fdp.Toolkit.Terrain;
using Hrot.UI.Common.Map2D;
using Xunit;

namespace Hrot.Presentation.Tests.Map2D;

/// <summary>
/// ⭐ CE-6515 S-1 (docs/DESIGN_Map2D_Relief_Background.md RB-3, RB-4) — the relief's pure parts: the height grid as an R32 array (row 0 = south, as the grid), a flat terrain,
/// the box decimation of a side over 2048 posts, and the contour interval by zoom. 🔴 Red-proof (compile): <c>ReliefStyle.MidBelowZoom</c> 1.5 → 3 ⇒ the tier test goes red.
/// </summary>
public sealed class ReliefSourceTests
{
    private static TerrainHeightGrid Ramp(int cols, int rows, float cell = 10f, Vector2 origin = default)
    {
        var z = new float[cols * rows];
        for (int r = 0; r < rows; r++) for (int c = 0; c < cols; c++) z[r * cols + c] = c + 1000f * r;
        return new TerrainHeightGrid(origin, cell, cols, rows, z);
    }

    [Fact]
    public void ARelief_IsTheGridsPostsInOrder_RowZeroIsSouth()
    {
        var g = Ramp(5, 4, 20f, new Vector2(100f, 200f));
        var s = ReliefSource.From(g);
        Assert.False(s.IsFlat);
        Assert.Equal((5, 4, 1, 20f), (s.Cols, s.Rows, s.Decimation, s.CellSize));
        Assert.Equal(new Vector2(100f, 200f), s.Origin);
        Assert.Equal(20, s.Heights.Length);
        for (int r = 0; r < 4; r++) for (int c = 0; c < 5; c++) Assert.Equal(g[c, r], s.Heights[r * 5 + c]);
        Assert.Equal(g.MinZ, s.MinZ); Assert.Equal(g.MaxZ, s.MaxZ);
        Assert.Equal(0f, s.Heights[0]);                       // the south-west post first
        Assert.Equal(3004f, s.Heights[^1]);                   // the north-east post last
    }

    [Fact]
    public void ATerrainWithNoGrid_IsFlat()
    {
        var s = ReliefSource.From(null);
        Assert.True(s.IsFlat);
        Assert.Same(ReliefSource.Flat, s);
        Assert.Empty(s.Heights);
    }

    [Fact]
    public void ASideOver2048Posts_IsBoxDecimatedByAWholeFactor_EachPostTheMeanOfItsBlock()
    {
        var g = Ramp(4100, 6, 10f, new Vector2(10f, 20f));   // 4100 posts a side ⇒ factor 3 (4100 / 2048 → 3); 10 m posts, at the map's MinCellMetres
        var s = ReliefSource.From(g);
        Assert.Equal(3, s.Decimation);
        Assert.Equal((4100 + 2) / 3, s.Cols);               // a partial last block still gets a post
        Assert.True(s.Cols <= ReliefSource.MaxSide);
        Assert.Equal(2, s.Rows);
        Assert.Equal(30f, s.CellSize);
        // block (0,0) = posts c 0..2, r 0..2: mean of c (0,1,2) = 1, mean of 1000 r (0,1,2) = 1000
        Assert.Equal(1001f, s.Heights[0], 3);
        // the post stands at its block's centre: origin + (f-1)/2 cells
        Assert.Equal(new Vector2(20f, 30f), s.Origin);
        // the partial last block (cols 4098..4099, two posts): mean 4098.5
        Assert.Equal(4098.5f + 1000f, s.Heights[s.Cols - 1], 2);
    }

    [Fact]
    public void ASideOfExactly2048_IsNotDecimated()
    {
        var s = ReliefSource.From(Ramp(2048, 3, 10f));
        Assert.Equal(1, s.Decimation); Assert.Equal(2048, s.Cols);
    }

    [Fact]
    public void AGridFinerThanTheMapsCell_IsAveragedUpToIt_SoHousePadsDoNotShade()
    {
        // ⭐ CE-6515 — a 1 m imported grid carries every house pad; the map shades posts at least MinCellMetres (10 m) apart
        var s = ReliefSource.From(Ramp(100, 100, 1f));
        Assert.Equal((int)MathF.Ceiling(ReliefSource.MinCellMetres), s.Decimation);
        Assert.True(s.CellSize >= ReliefSource.MinCellMetres - 1e-3f);
    }

    [Theory]
    [InlineData(0.05f, 50f)] [InlineData(0.29f, 50f)] [InlineData(0.3f, 20f)] [InlineData(1.49f, 20f)] [InlineData(1.5f, 10f)] [InlineData(8f, 10f)]
    public void TheContourInterval_FollowsTheZoomTier_NeverFinerThan10(float zoom, float interval)
        => Assert.Equal(interval, ReliefStyle.IntervalFor(zoom));

    // ⭐ CE-5103 (sparse terrain B3 step 5, ui — DESIGN_Map2D_Relief_Background §12) — a one-grid terrain is ONE part over its ground (unchanged); a sparse one draws its
    //   OUTER first, then each inset over its own rectangle; a label of the outer under an inset is not drawn (the inset is drawn over it).
    //   🔴 Red-proof (compiles): ReliefParts.Of returning only the first inset for a sparse terrain ⇒ 1 part ⇒ red.
    [Fact]
    public void CE5103_ASparseTerrain_DrawsTheOuterThenEachInset_AOneGridTerrainIsOnePart()
    {
        var one = new TerrainWorld { Name = "one", BoundsMin = new Vector2(0, 0), BoundsMax = new Vector2(200, 200), Height = Ramp(101, 101, 2f) };
        var p1 = ReliefParts.Of(one);
        Assert.Single(p1);
        Assert.Same(one.Insets[0].Height, p1[0].Grid);

        TerrainInset Inset(string name, float x0) => new() { Name = name, Min = new Vector2(x0, 0), Max = new Vector2(x0 + 200, 200), Height = Ramp(101, 101, 2f, new Vector2(x0, 0)) };
        var sparse = new TerrainWorld { Name = "two", BoundsMin = new Vector2(-1000, -1000), BoundsMax = new Vector2(2200, 1200), Insets = new[] { Inset("village", 0), Inset("farm", 1000) } };
        var outerGrid = Ramp(161, 111, 20f, new Vector2(-1000, -1000));
        sparse.AttachOuter(new OuterGround(outerGrid));
        var p = ReliefParts.Of(sparse);
        Assert.Equal(3, p.Length);
        Assert.Same(outerGrid, p[0].Grid);                                  // the outer first …
        Assert.Equal(new Vector2(0, 0), p[1].Min);                          // … then the village …
        Assert.Equal(new Vector2(1000, 0), p[2].Min);                       // … then the farm
        Assert.False(ReliefParts.LabelVisible(p, 0, new Vector2(100, 100)), "the outer's label under the village is covered");
        Assert.True(ReliefParts.LabelVisible(p, 0, new Vector2(600, 100)), "the outer's label between the insets is drawn");
        Assert.True(ReliefParts.LabelVisible(p, 1, new Vector2(100, 100)), "the village's own label is drawn");
    }
}
