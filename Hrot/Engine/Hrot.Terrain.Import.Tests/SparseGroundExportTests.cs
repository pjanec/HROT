using System.Numerics;
using System.Text.Json.Nodes;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Terrain;
using Xunit;
using Hrot.Terrain.InputSet;

namespace Hrot.Terrain.Import.Tests;

/// <summary>
/// ⭐ <c>CE-5094</c> (sparse terrain §13, the IG export half) — the ground export of a terrain with insets, ground.json schemaVersion 2: judged from the WRITTEN files, as
/// the image generator reads them, on <c>sparse-land-mini</c> (two 1 m insets in a 20 m outer) and <c>sparse-sea-mini</c> (one in a 50 m outer).
/// </summary>
public sealed class SparseGroundExportTests : IDisposable
{
    private readonly Env _env = new();
    public void Dispose() => _env.Dispose();

    private sealed record Read(string Name, string Kind, Vector2 Origin, float Cell, int Cols, int Rows, string? Over, double[]? Collar, TerrainHeightGrid Grid);

    private async Task<(TerrainWorld World, List<Read> Parts, string Folder)> Export(string set)
    {
        var committed = Path.Combine(Netconvert.RepoRoot()!, "assets", "terrain-input", set);
        var folder = await new TerrainImporter(_env.Terrains, _env.Scenarios).ImportAsync(committed, set, false, null, default);
        var def = Path.Combine(folder, "terrain.json");
        var definition = TerrainFolderWorld.ReadDefinition(def);
        var world = TerrainFolderWorld.ReadWorld(def, definition, set)!;
        var outDir = Path.Combine(_env.Terrains, "export-" + set);
        Directory.CreateDirectory(outDir);
        var parts = GroundExport.Parts(world, world.Outer!.Grid.CellSize, 4000f);
        foreach (var p in parts)
        {
            using var fs = File.Create(Path.Combine(outDir, p.File));
            p.Write(fs);
        }
        var manifest = JsonNode.Parse(GroundExport.PartsManifest(world, parts, "test"))!;
        Assert.Equal(2, (int)manifest["schemaVersion"]!);
        var read = new List<Read>();
        foreach (var p in manifest["parts"]!.AsArray())
        {
            using var fs = File.OpenRead(Path.Combine(outDir, (string)p!["file"]!));
            var tiles = TerrainHeightTiles.Read(fs, "part", out var origin, out float cell);
            Assert.Equal((double)p["origin"]![0]!, origin.X);
            Assert.Equal((double)p["origin"]![1]!, origin.Y);
            Assert.Equal((double)p["cell"]!, cell);
            Assert.Equal((int)p["cols"]!, tiles.Cols);
            Assert.Equal((int)p["rows"]!, tiles.Rows);
            read.Add(new Read((string)p["name"]!, (string)p["kind"]!, origin, cell, tiles.Cols, tiles.Rows, (string?)p["over"],
                p["collar"]?.AsArray().Select(v => (double)v!).ToArray(), new TerrainHeightGrid(origin, cell, tiles)));
        }
        return (world, read, folder);
    }

    private static bool OnLattice(double value, double origin, double cell) => Math.Abs((value - origin) / cell - Math.Round((value - origin) / cell)) < 1e-6;

    /// <summary>
    /// The parts and their frame; every collar on both lattices; no crack along any collar line (the part grown to its collar with the over part's surface, as the reader grows
    /// it, meets that surface everywhere along the line); and no step where an inset's edge lies on an outer post — the two written files agree there.
    /// 🔴 Red-proof: an inset's origin written one cell off ⇒ the edge posts disagree; the band at 40 m over a 50 m outer is refused.
    /// </summary>
    [Theory]
    [InlineData("sparse-land-mini", new[] { "village", "farm", "outer", "band" })]
    [InlineData("sparse-sea-mini", new[] { "harbour", "outer", "band" })]
    public async Task CE5094_TheParts_LieOnTheirLattices_AndMeetWithNoStep(string set, string[] names)
    {
        var (world, parts, _) = await Export(set);
        Assert.Equal(names, parts.Select(p => p.Name));
        var outer = parts.Single(p => p.Kind == "outer");
        var byName = parts.ToDictionary(p => p.Name);

        foreach (var p in parts.Where(p => p.Kind == "inset"))
        {
            // the compiled terrain's frame: the inset's posts are its rect's, inside the bounds
            var inset = world.Insets.Single(i => i.Name == p.Name);
            Assert.Equal(inset.Min, p.Origin);
            Assert.Equal(inset.Max, p.Grid.Max);
            Assert.True(p.Origin.X >= world.BoundsMin.X && p.Grid.Max.X <= world.BoundsMax.X);
        }

        foreach (var p in parts.Where(p => p.Over != null))
        {
            var under = byName[p.Over!];
            var k = p.Collar!;
            foreach (var (x, y) in new[] { (k[0], k[1]), (k[2], k[3]) })
            {
                Assert.True(OnLattice(x, under.Origin.X, under.Cell) && OnLattice(y, under.Origin.Y, under.Cell), $"{p.Name}'s collar is off {under.Name}'s lattice");
                Assert.True(OnLattice(x, p.Origin.X, p.Cell) && OnLattice(y, p.Origin.Y, p.Cell), $"{p.Name}'s collar is off its own lattice");
            }
            Assert.True(k[0] <= p.Origin.X - 20 && k[1] <= p.Origin.Y - 20 && k[2] >= p.Grid.Max.X + 20 && k[3] >= p.Grid.Max.Y + 20);
            // the part's edge posts on the collar line take the under surface; between them the part is linear, and must still meet it
            double worst = 0;
            for (double x = k[0]; x + p.Cell <= k[2] + 1e-6; x += p.Cell)
                foreach (double y in new[] { k[1], k[3] })
                {
                    float a = under.Grid.Sample((float)x, (float)y), b = under.Grid.Sample((float)(x + p.Cell), (float)y);
                    foreach (float t in new[] { 0.25f, 0.5f, 0.75f })
                        worst = Math.Max(worst, Math.Abs((a + (b - a) * t) - under.Grid.Sample((float)(x + t * p.Cell), (float)y)));
                }
            Assert.True(worst < 0.001, $"a crack of {worst:0.000} m along {p.Name}'s collar");
        }

        // where an inset's edge crosses outer posts, the two files agree (the importer gives those posts the fine ground)
        foreach (var p in parts.Where(p => p.Kind == "inset"))
        {
            int posts = 0; double worst = 0;
            var max = p.Grid.Max;
            for (int r = 0; r < outer.Rows; r++)
                for (int c = 0; c < outer.Cols; c++)
                {
                    float x = outer.Origin.X + c * outer.Cell, y = outer.Origin.Y + r * outer.Cell;
                    bool onEdge = x >= p.Origin.X && x <= max.X && y >= p.Origin.Y && y <= max.Y && (x == p.Origin.X || x == max.X || y == p.Origin.Y || y == max.Y);
                    if (!onEdge) continue;
                    posts++;
                    worst = Math.Max(worst, Math.Abs(p.Grid.Sample(x, y) - outer.Grid.Sample(x, y)));
                }
            Assert.True(posts >= 20, $"{p.Name}: only {posts} outer posts on its edge");
            Assert.True(worst < 0.01, $"{p.Name}: a step of {worst:0.000} m at its edge");
        }

        // the band's posts on the outer's collar line are HROT's own ground there
        var band = parts.Single(p => p.Kind == "band");
        var collar = outer.Collar!;
        for (double x = collar[0]; x <= collar[2]; x += band.Cell)
            Assert.Equal(world.GroundHeightAt((float)x, (float)collar[1]), band.Grid.Sample((float)x, (float)collar[1]), 0.001f);

        Assert.Throws<InvalidOperationException>(() => GroundExport.Parts(world, outer.Cell * 0.8f, 4000f));
    }

    /// <summary>
    /// A road HROT levelled lies on the exported ground: along every road of the compiled terrain inside an inset, the inset file's height is <see cref="TerrainWorld.GroundHeightAt"/>
    /// within 5 cm. 🔴 Red-proof: the inset file sampled one cell off (a wrong origin) ⇒ over the limit.
    /// </summary>
    [Theory]
    [InlineData("sparse-land-mini")]
    [InlineData("sparse-sea-mini")]
    public async Task CE5094_ARoadInAnInset_LiesOnTheExportedGround(string set)
    {
        var (world, parts, folder) = await Export(set);
        var definition = TerrainFolderWorld.ReadDefinition(Path.Combine(folder, "terrain.json"));
        var blob = CarKinem.Road.RoadNetworkLoader.LoadFromJson(Path.Combine(folder, definition.RoadNetworks[0]));
        var chains = CrossingLinks.Chains(in blob);
        blob.Dispose();
        var insets = parts.Where(p => p.Kind == "inset").ToArray();
        int checkedPoints = 0; double worst = 0;
        foreach (var chain in chains)
            for (int i = 0; i + 1 < chain.Line.Length; i++)
            {
                var a = chain.Line[i]; var b = chain.Line[i + 1];
                int steps = Math.Max(1, (int)((b - a).Length() / 3f));
                for (int s = 0; s <= steps; s++)
                {
                    var q = Vector2.Lerp(a, b, s / (float)steps);
                    foreach (var p in insets)
                    {
                        if (q.X < p.Origin.X || q.Y < p.Origin.Y || q.X > p.Grid.Max.X || q.Y > p.Grid.Max.Y) continue;
                        checkedPoints++;
                        worst = Math.Max(worst, Math.Abs(p.Grid.Sample(q.X, q.Y) - world.GroundHeightAt(q.X, q.Y)));
                    }
                }
            }
        Assert.True(checkedPoints > 100, $"only {checkedPoints} road points inside an inset");
        Assert.True(worst <= 0.05, $"a road sits {worst:0.000} m off the exported ground");
    }
}
