using Fdp.Toolkit.Terrain;
using Xunit;

namespace Hrot.Terrain.Import.Tests;

/// <summary>
/// ⭐ <c>CE-5095</c> (sparse terrain B4 step 2, 📄 docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §12) — the carve stages work on a <see cref="PostGrid"/>:
/// a coordinate is never taken for a post index, so an inset's grid (its own origin, its own cell) is carved where its features really are.
/// </summary>
public sealed class PostGridTests : IDisposable
{
    private readonly Env _env = new();
    public void Dispose() => _env.Dispose();

    private static float[] Slope(int cols, int rows)
        => Enumerable.Range(0, cols * rows).Select(i => 10f + 0.1f * (i % cols) + 0.05f * (i / cols)).ToArray();

    /// <summary>Corridors → pads → water on a 101 × 101 m grid whose post (0, 0) stands at (<paramref name="ox"/>, <paramref name="oy"/>), every feature moved by as much.</summary>
    private float[] Carve(double ox, double oy)
    {
        var posts = new PostGrid(Slope(101, 101), 101, 101, ox, oy);
        var rep = new ImportReport();
        string net = Path.Combine(_env.Root, "road.net.xml");
        File.WriteAllText(net, "<net><edge id=\"e\" from=\"a\" to=\"b\"><lane id=\"e_0\" width=\"3.2\" shape=\"10,50 90,50\"/></edge>"
                             + "<junction id=\"a\" x=\"10\" y=\"50\" shape=\"6,46 14,46 14,54 6,54\"/><junction id=\"b\" x=\"90\" y=\"50\"/></net>");
        (double X, double Y) At(double x, double y) => (x + ox, y + oy);
        var house = new BuiltBuilding { Id = "h", Ring = new[] { At(30, 60), At(40, 60), At(40, 72), At(30, 72) }, BaseZ = 12 };
        var roadLock = Corridors.Apply(posts, net, -ox, -oy, new[] { house }, rep);   // terrain-local = net − anchor
        Pads.Apply(posts, new[] { house }, rep, roadLock);
        var river = new WorldWater(new[] { At(60, 5), At(80, 5), At(80, 95), At(60, 95) }, WaterBed.River, float.NaN, float.NaN, float.NaN);
        WaterBedCarver.Carve(posts, new[] { river }, roadLock, rep);
        Assert.True(rep.RoadPostsLevelled > 0 && rep.PadPostsCut > 0 && rep.WaterPostsCarved > 0,
                    $"every stage cut something: road {rep.RoadPostsLevelled}, pad {rep.PadPostsCut}, water {rep.WaterPostsCarved}");
        return posts.Z;
    }

    /// <summary>🔴 Red-proof: the origin dropped from <see cref="PostGrid.ColumnOf"/> / <c>RowOf</c> ⇒ the features fall off the shifted grid ⇒ red.</summary>
    [Fact]
    public void CE5095_AGridAwayFromTheOrigin_IsCarvedAsTheSameGridAtTheOrigin()
        => Assert.Equal(Carve(0, 0), Carve(128, -256));

    /// <summary>
    /// A 2 m grid at (10, 20): the pad and the river cut the posts that stand at their coordinates, and the bed's depth is measured in metres, not posts.
    /// 🔴 Red-proof: the chamfer's steps left at 1 (post counts) ⇒ the river's middle half as deep ⇒ red.
    /// </summary>
    [Fact]
    public void CE5095_ATwoMetreGrid_IsCutWhereThePadAndTheWaterAre()
    {
        var z = Enumerable.Repeat(10f, 51 * 51).ToArray();
        var posts = new PostGrid(z, 51, 51, 10, 20, 2);                 // x 10 … 110, y 20 … 120
        float At(int x, int y) => z[posts.Index((x - 10) / 2, (y - 20) / 2)];
        var rep = new ImportReport();
        var house = new BuiltBuilding { Id = "h", Ring = new (double, double)[] { (80, 90), (90, 90), (90, 100), (80, 100) }, BaseZ = 9 };
        Pads.Apply(posts, new[] { house }, rep);
        Assert.Equal(9f, At(84, 94));                                   // inside the house
        Assert.Equal(10f, At(100, 60));                                 // far from it
        var river = new WorldWater(new (double, double)[] { (30, 30), (52, 30), (52, 110), (30, 110) }, WaterBed.River, 9.5f, 10f, 0.25f);
        WaterBedCarver.Carve(posts, new[] { river }, null, rep);
        // the middle post (x 40): the land starts at the post at x 28 — 12 m, so 1 : 4 is 3 m of water
        Assert.Equal(9.5f - WaterBed.DepthAt(WaterBed.River, 10f, 0.25f, 12f), At(40, 70), 4);
        Assert.Equal(10f, At(24, 70));                                  // outside the river
        Assert.Equal(10f, At(64, 70));
    }
}
