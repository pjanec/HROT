using System;
using System.Linq;
using System.Numerics;
using DotRecast.Core.Numerics;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Terrain;
using Xunit;

namespace Fdp.Toolkit.Navigation.Recast.Tests;

/// <summary>
/// ⭐⭐ <c>CE-5096</c> (sparse terrain B5 ④, DESIGN_Sparse_Terrain_Build §16 "Areas") — woods, built-up areas and streets on the OUTER mesh (10 m cells), on a flat
/// 1.2 km outer: a wood 500 m long or a built-up block, with and without a road through it along y 0.
/// </summary>
public sealed class OuterAreasTests
{
    private const uint Man = (uint)NavLayerMask.Infantry, Truck = (uint)NavLayerMask.Vehicle;

    private static DomainNavmeshProvider Bake(Vector2[]? wood, Vector2[]? builtUp, bool road)
    {
        string feature = wood == null ? "" : "{\"type\":\"Feature\",\"properties\":{\"kind\":\"surface\",\"surface\":\"forest\"},\"geometry\":{\"type\":\"Polygon\",\"coordinates\":[["
            + string.Join(",", wood.Append(wood[0]).Select(p => FormattableString.Invariant($"[{p.X},{p.Y}]"))) + "]]}}";
        var surfaces = TerrainWorldParser.Parse("{\"type\":\"FeatureCollection\",\"features\":[" + feature + "]}", "areas").Surfaces;
        var w = new TerrainWorld { Name = "areas", BoundsMin = new Vector2(700f), BoundsMax = new Vector2(710f), Surfaces = surfaces };
        var outer = new OuterGround(new TerrainHeightGrid(new Vector2(-600f), 20f, 61, 61, new float[61 * 61]));
        if (builtUp != null) outer.AttachBuiltUp(new[] { builtUp });
        if (road) outer.AttachRoads(new[] { new CrossingLinks.RoadChain(new Vector2[] { new(-400, 0), new(-200, 0), new(0, 0), new(200, 0), new(400, 0) }, new int[5]) });
        w.AttachOuter(outer);
        return Assert.IsType<DomainNavmeshProvider>(new RecastNavmeshFactory
        {
            TileCache = null, Layers = NavLayerMask.Infantry | NavLayerMask.Vehicle, NavalDraughtM = 0f, ShipDraughtM = 0f, BandWater = false,
        }.Build(w));
    }

    private static Vector2[] Rect(float x, float y) => new Vector2[] { new(-x, -y), new(x, -y), new(x, y), new(-x, y) };

    /// <summary>How far off the y 0 line the path from <paramref name="from"/> to <paramref name="to"/> swings (−1: no path).</summary>
    private static float Swing(DomainNavmeshProvider nav, float from, float to, uint mask)
    {
        var path = new NavWaypoint[128];
        var a = new Vector3(from, 0f, 0f); var b = new Vector3(to, 0f, 0f);
        if (!nav.PathExists(a, b, mask)) return -1f;
        int n = nav.PlanPath(a, b, path, mask);
        return path.Take(n).Max(p => MathF.Abs(p.Position.Y));
    }

    /// <summary>What an infantry filter charges for 100 m across the outer mesh's first polygon of <paramref name="area"/>.</summary>
    private static float Charge(DomainNavmeshProvider nav, int area)
    {
        Assert.True(nav.Outer!.TryGetNavMesh(NavLayerMask.Infantry, out var mesh));
        var filter = new DoorAwareQueryFilter(new System.Collections.Generic.Dictionary<long, int>(), null, canOpenDoors: true);
        for (int t = 0; t < mesh!.GetMaxTiles(); t++)
        {
            var tile = mesh.GetTile(t);
            if (tile?.data?.header == null) continue;
            for (int p = 0; p < tile.data.header.polyCount; p++)
            {
                var poly = tile.data.polys[p];
                if (poly.GetArea() != area) continue;
                long r = mesh.GetPolyRefBase(tile) | (long)p;
                return filter.GetCost(new RcVec3f(0f, 0f, 0f), new RcVec3f(100f, 0f, 0f), 0, null, null, r, tile, poly, 0, null, null);
            }
        }
        return -1f;
    }

    /// <summary>
    /// A wood 500 m long: a wheeled vehicle may not enter it, a tracked one pays 4× and goes round, a man pays 1.5× and may cross; a road through it is plain
    /// ground, taken straight by all. ⚠ A man's 1.5× does not turn him round on open ground: Detour prices a leg between polygon-edge midpoints, and the coarse
    /// mesh's open polygons are hundreds of metres across (📐 the detour was 1 % longer than the crossing, the price 20 % dearer).
    /// 🔴 Red-proofs: the woods left out of the outer's areas ⇒ straight through; the street not stamped ⇒ round again.
    /// </summary>
    [Fact]
    public void CE5096_AWoodOnTheOuter_IsPriced_AndARoadThroughItIsNot()
    {
        const uint Tracked = (uint)NavLayerMask.Vehicle | NavLayerSelection.TrackedModifier;
        var open = Bake(null, null, road: false);
        Assert.InRange(Swing(open, -300f, 300f, Tracked), 0f, 15f);
        var wooded = Bake(Rect(250, 100), null, road: false);
        foreach (uint mask in new[] { Truck, Tracked }) Assert.True(Swing(wooded, -300f, 300f, mask) > 90f, $"round the wood ({mask}): {Swing(wooded, -300f, 300f, mask)}");
        Assert.False(wooded.IsWalkable(Vector3.Zero, Truck), "no wheels in the wood");
        Assert.True(wooded.IsWalkable(Vector3.Zero, Man) && wooded.PathExists(new Vector3(-150f, 0f, 0f), new Vector3(150f, 0f, 0f), Man));
        Assert.Equal(150f, Charge(wooded, NavDoorways.WoodsArea), 2);
        var through = Bake(Rect(250, 100), null, road: true);
        foreach (uint mask in new[] { Man, Truck, Tracked }) Assert.InRange(Swing(through, -300f, 300f, mask), 0f, 15f);
    }

    /// <summary>
    /// A built-up block is closed to a wheeled vehicle off the street and open along it; a man crosses the block.
    /// 🔴 Red-proofs: built-up open to wheels; the streets stamped BEFORE the built-up area (Recast keeps the last volume) ⇒ the street is closed too.
    /// </summary>
    [Fact]
    public void CE5096_ABuiltUpBlock_ClosesToWheelsOffTheStreet()
    {
        var town = Bake(null, Rect(100, 100), road: true);
        Vector3 street = new(0f, 0f, 0f), block = new(0f, 60f, 0f);
        Assert.True(town.IsWalkable(street, Truck), "the street is open to the vehicle");
        Assert.False(town.IsWalkable(block, Truck), "the block is not");
        Assert.True(town.IsWalkable(block, Man) && town.PathExists(new Vector3(-300f, 60f, 0f), block, Man), "a man goes into the block");
        Assert.InRange(Swing(town, -300f, 300f, Truck), 0f, 15f);

        var walled = Bake(null, Rect(100, 100), road: false);
        Assert.True(Swing(walled, -300f, 300f, Truck) > 90f, "without the street a vehicle goes round the town");
        Assert.True(walled.PathExists(new Vector3(-150f, 0f, 0f), new Vector3(150f, 0f, 0f), Man));
        Assert.Equal(150f, Charge(walled, NavDoorways.BuiltUpArea), 2);
    }

    /// <summary>A flat outer with a 200 m block of 30° cells round the origin and a 60 m strip of 60° cells at x 200…260 (both y ±100), with or without a road along y 0.</summary>
    private static (TerrainWorld World, DomainNavmeshProvider Nav) Steep(bool road)
    {
        var degrees = new byte[60 * 60];
        for (int r = 25; r < 35; r++)
        {
            for (int c = 25; c < 35; c++) degrees[r * 60 + c] = 30;
            for (int c = 40; c < 43; c++) degrees[r * 60 + c] = 60;
        }
        var w = new TerrainWorld { Name = "steep", BoundsMin = new Vector2(700f), BoundsMax = new Vector2(710f) };
        var outer = new OuterGround(new TerrainHeightGrid(new Vector2(-600f), 20f, 61, 61, new float[61 * 61]));
        outer.AttachSteep(new TerrainSteepGrid(new Vector2(-600f), 20f, 60, 60, degrees));
        if (road)
        {
            var roads = new global::CarKinem.Road.RoadNetworkBuilder();
            Vector2 a = new(-400, 0), b = new(400, 0);
            roads.AddNode(a); roads.AddNode(b);
            roads.AddSegment(a, b - a, b, b - a, 14f, 3.5f, 1, 0, 1);
            var blob = roads.Build(50f, 40, 40);
            try { outer.AttachRoads(CrossingLinks.Chains(in blob)); }
            finally { blob.Dispose(); }
        }
        w.AttachOuter(outer);
        return (w, Assert.IsType<DomainNavmeshProvider>(new RecastNavmeshFactory
        {
            TileCache = null, Layers = NavLayerMask.Infantry | NavLayerMask.Vehicle, NavalDraughtM = 0f, ShipDraughtM = 0f, BandWater = false,
        }.Build(w)));
    }

    /// <summary>
    /// ⭐⭐ <c>CE-5095</c> / <c>CE-5096</c> — the steep store on the outer mesh, over FLAT posts (the store alone decides): a 20–46° cell is closed to vehicles and
    /// plain ground to a man; a cell over 46° is cut for all; a road over either keeps them open ALONG it (the crossing link).
    /// 🔴 Red-proofs: the band volumes left out; SteepArea open to vehicles; the cut ignoring the store; no crossing over the steep band.
    /// </summary>
    [Fact]
    public void CE5095_SteepCells_CloseTheOuter_AndTheRoadKeepsThemOpen()
    {
        var (_, open) = Steep(road: false);
        Vector3 band = new(0f, 60f, 0f), cliff = new(230f, 60f, 0f);
        Assert.False(open.IsWalkable(band, Truck), "no vehicle on the flank");
        Assert.True(open.IsWalkable(band, Man), "a man walks it");
        Assert.False(open.IsWalkable(cliff, Man) || open.IsWalkable(cliff, Truck), "the cliff is cut");
        Assert.True(Swing(open, -300f, 150f, Truck) > 90f, "a vehicle goes round the band");
        Assert.InRange(Swing(open, -300f, 150f, Man), 0f, 15f);
        Assert.True(Swing(open, 150f, 300f, Man) > 90f, "a man goes round the cliff");

        var (w, nav) = Steep(road: true);
        Assert.Equal(2, CrossingLinks.For(w, w.Outer!.Roads!, null).Count);   // the band's run and the cliff's
        Assert.False(nav.IsWalkable(band, Truck));
        foreach (uint mask in new[] { Man, Truck }) Assert.InRange(Swing(nav, -300f, 350f, mask), 0f, 15f);
    }
}
