using System.Numerics;
using Fdp.Toolkit.Spatial.Eqs;
using Fdp.Toolkit.Terrain;
using Hrot.Tools.TerrainSynth;
using Xunit;

namespace Hrot.Terrain.Import.Tests;

/// <summary>
/// ⭐⭐ <c>CE-13132</c> (📄 docs/designs/air-attack/DESIGN_Airfields_And_Runways.md §14) — the AIRFIELD TEST TERRAIN has what the airfield scenarios stand on, measured through the REAL importer: 8 × 4 km, level ground under runway 1 and its
/// approaches, ground too steep for a strip under runway 2, a shed and a tree among runway 1's east parking spots. (The committed <c>assets/terrain-input/airfield</c> is this generator's output.)
/// 🔴 Red-proof: <c>AirfieldSynth.Slope</c> 0.01 ⇒ runway 2 needs no grading ⇒ red.
/// </summary>
public sealed class AirfieldTerrainTests : IDisposable
{
    private readonly Env _env = new();
    public void Dispose() => _env.Dispose();

    private static Vector2 L((double X, double Y) p) => new((float)(p.X - AirfieldSynth.MinX), (float)(p.Y - AirfieldSynth.MinY));

    [Fact]
    public async Task CE13132_TheAirfield_HasALevelStripASlopedStripAndBlockedSpots()
    {
        string set = Path.Combine(_env.Root, "airfield-set");
        Assert.Empty(AirfieldSynth.Write(set, TextWriter.Null));
        string folder = await new TerrainImporter(_env.Terrains, _env.Scenarios).ImportAsync(set, "airfield", false, null, default);
        string def = Path.Combine(folder, "terrain.json");
        var w = TerrainFolderWorld.ReadWorld(def, TerrainFolderWorld.ReadDefinition(def), "airfield")!;
        Assert.Equal(new Vector2(8000, 4000), w.BoundsMax - w.BoundsMin);

        var one = TerrainRunway.Fit("one", L(AirfieldSynth.Runway1West), L(AirfieldSynth.Runway1East), 45f, w.GroundHeightAt);
        var two = TerrainRunway.Fit("two", L(AirfieldSynth.Runway2West), L(AirfieldSynth.Runway2East), 45f, w.GroundHeightAt);
        Assert.InRange(MathF.Abs(one.B.Z - one.A.Z) / one.Length, 0f, 0.002f);
        for (float x = 0; x <= 8000; x += 50) Assert.InRange(w.GroundHeightAt(x, one.A.Y), one.A.Z - 3f, one.A.Z + 3f);   // both approaches level to the edge
        Assert.Equal(TerrainRunway.MaxGradient, MathF.Abs(two.B.Z - two.A.Z) / two.Length, 4);                          // the natural ground is steeper: it is graded
        Assert.True(MathF.Abs(w.GroundHeightAt(two.B.X, two.B.Y) - w.GroundHeightAt(two.A.X, two.A.Y)) / two.Length > 0.018f);

        // the shed and the tree stand within 10 m of some of the east pad's spots, on none of the west's, and on neither strip
        bool Blocked(Vector3 s)
        {
            foreach (var p in w.Prisms)
                if (Vector2.Distance(Vector2.Clamp(new(s.X, s.Y), p.Min, p.Max), new(s.X, s.Y)) <= 10f) return true;
            return false;
        }
        int east = 0;
        for (int k = 0; k < one.SpotsPerPad; k++) { Assert.False(Blocked(one.Spot(0, k))); if (Blocked(one.Spot(1, k))) east++; }
        Assert.InRange(east, 1, one.SpotsPerPad - 1);
        Assert.True(RunwayUsableTest.Usable(w, one)); Assert.True(RunwayUsableTest.Usable(w, two));
    }
}
