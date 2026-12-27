using Fdp.Toolkit.Terrain;
using Hrot.Terrain.InputSet;
using Xunit;

namespace Hrot.Terrain.Import.Tests;

/// <summary>⭐ <c>CE-5503</c> / <c>CE-5502</c> — a set's sand and scrub areas become surfaces of the compiled world.</summary>
public sealed class SurfaceAreaImportTests : IDisposable
{
    private readonly Env _env = new();
    public void Dispose() => _env.Dispose();

    /// <summary>🔴 Red-proof: the importer not passing <c>sand</c> / <c>scrub</c> to the world writer ⇒ the point reads Open.</summary>
    [Fact]
    public async Task CE5503_SandAndScrubAreas_AreSurfacesOfTheCompiledWorld()
    {
        static List<AreaFeature> Square(double x, double y, string kind) => new() { new(new List<(double X, double Y)> { (x, y), (x + 10, y), (x + 10, y + 10), (x, y + 10), (x, y) }, kind) };
        var mini = new MiniSet { Sand = Square(-30, -30, "sand"), Scrub = Square(20, 20, "scrub") };
        var set = mini.Write(Path.Combine(_env.Terrains, "set"));
        var folder = await new TerrainImporter(_env.Terrains, _env.Scenarios).ImportAsync(set, "surfaces", false, null, default);
        var def = Path.Combine(folder, "terrain.json");
        var world = TerrainFolderWorld.ReadWorld(def, TerrainFolderWorld.ReadDefinition(def), "surfaces")!;
        var min = InputSetReader.Open(set).Manifest;
        TerrainSurfaceType At(double x, double y) => world.SurfaceTypeAt((float)(x - min.MinX), (float)(y - min.MinY));
        Assert.Equal(TerrainSurfaceType.Sand, At(-25, -25));
        Assert.Equal(TerrainSurfaceType.Scrub, At(25, 25));
    }
}
