using System;
using System.Linq;
using System.Numerics;
using CarKinem.Road;
using DotRecast.Detour;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Terrain;
using Xunit;

namespace Fdp.Toolkit.Navigation.Recast.Tests;

/// <summary>
/// ⭐⭐ <c>CE-5096</c> (sparse terrain B5 ③, DESIGN_Sparse_Terrain_Build §16 "Crossings") — the outer mesh's CROSSING links on a small world: a flat outer at 20 m,
/// a 60 m river north to south, and one road that crosses it with a DOG-LEG (60 m north in the middle of the river), so its straight chord is not the road.
/// </summary>
public sealed class CrossingLinksTests
{
    private static readonly Vector2[] Road = { new(-200, 0), new(-100, 0), new(-40, 0), new(0, 60), new(40, 0), new(100, 0), new(200, 0) };

    private static TerrainWorld World()
    {
        var surfaces = TerrainWorldParser.Parse("""{"type":"FeatureCollection","features":[{"type":"Feature","properties":{"kind":"surface","surface":"water","water":"river","level":-0.5,"label":"river 0"},"geometry":{"type":"Polygon","coordinates":[[[-30,-500],[30,-500],[30,500],[-30,500],[-30,-500]]]}}]}""", "river").Surfaces;
        var w = new TerrainWorld { Name = "crossing", BoundsMin = new Vector2(600f), BoundsMax = new Vector2(610f), Surfaces = surfaces };
        w.AttachOuter(new OuterGround(new TerrainHeightGrid(new Vector2(-400f), 20f, 41, 41, new float[41 * 41])));
        var roads = new RoadNetworkBuilder();
        foreach (var p in Road) roads.AddNode(p);
        for (int i = 0; i + 1 < Road.Length; i++)
            roads.AddSegment(Road[i], Road[i + 1] - Road[i], Road[i + 1], Road[i + 1] - Road[i], 14f, 3.5f, 1, i, i + 1);
        var blob = roads.Build(50f, 40, 40);
        try { w.Outer!.AttachRoads(CrossingLinks.Chains(in blob)); }
        finally { blob.Dispose(); }
        return w;
    }

    private static DomainNavmeshProvider Bake(TerrainWorld w, bool links = true)
        => Assert.IsType<DomainNavmeshProvider>(new RecastNavmeshFactory
        {
            TileCache = null, Layers = NavLayerMask.Infantry | NavLayerMask.Vehicle, NavalDraughtM = 0f, ShipDraughtM = 0f, BandWater = false, CrossingLinkBake = links,
        }.Build(w));

    /// <summary>
    /// The road is ONE chain through its shape points and gets one crossing over the river; with it a path crosses, DRIVEN ALONG THE ROAD (round the dog-leg),
    /// every corner walked, its cost the road's; without it there is no way over.
    /// 🔴 Red-proofs: the chains cut at every node; the links not handed to the baker; the road's points not put into the path; the cost taking the chord.
    /// </summary>
    [Fact]
    public void CE5096_APathOverACrossing_IsDrivenAlongTheRoad()
    {
        var w = World();
        var chain = Assert.Single(w.Outer!.Roads!);
        var crossing = Assert.Single(CrossingLinks.For(w, w.Outer.Roads!));
        Assert.True(crossing.Path[0].X < -30f && crossing.Path[^1].X > 30f, "from bank to bank");
        Assert.True(crossing.Length > Vector3.Distance(crossing.Path[0], crossing.Path[^1]) + 30f, "the road is longer than the chord");

        var nav = Bake(w);
        var from = new Vector3(-150f, 0f, 0f); var to = new Vector3(150f, 0f, 0f);
        var path = new NavWaypoint[128];
        foreach (uint mask in new[] { (uint)NavLayerMask.Infantry, (uint)NavLayerMask.Vehicle })
        {
            foreach (var (a, b) in new[] { (from, to), (to, from) })
            {
                Assert.True(nav.PathExists(a, b, mask));
                int n = nav.PlanPath(a, b, path, mask);
                Assert.All(path.Take(n), p => Assert.Equal(TraversalKind.Walk, p.Traversal));
                Assert.Contains(path.Take(n), p => Vector2.Distance(new(p.Position.X, p.Position.Y), new(0f, 60f)) < 6f);   // round the dog-leg
                Assert.True(Vector2.Distance(new(path[n - 1].Position.X, path[n - 1].Position.Y), new(b.X, b.Y)) < 2f, "it arrives");
                for (int i = 1; i < n; i++) Assert.True(Vector3.Distance(path[i - 1].Position, path[i].Position) < 160f, "no 100 m straight hop over the water");
            }
            float road = 2f * MathF.Sqrt(40f * 40f + 60f * 60f) + 220f;   // 150 → 40, the two legs of the dog-leg, −40 → −150
            Assert.InRange(nav.PathCost(from, to, mask), road - 8f, road + 8f);
            var costs = new float[1];
            nav.PathCosts(from, new[] { to }, costs, 1000f, mask, null);
            Assert.InRange(costs[0], road - 8f, road + 8f);
        }

        // ⭐ driving the road allocates nothing (R-2084)
        void Ask() { nav.PlanPath(from, to, path, (uint)NavLayerMask.Vehicle); nav.PathCost(from, to, (uint)NavLayerMask.Vehicle); }
        Ask(); Ask();
        long b0 = GC.GetAllocatedBytesForCurrentThread();
        Ask();
        Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - b0);

        var none = Bake(w, links: false);
        Assert.False(none.PathExists(from, to, (uint)NavLayerMask.Infantry));
    }

    /// <summary>⭐ A crossing link is open to EVERY filter — no door, woods or vehicle rule may lose a bridge — and is walked, never jumped.
    /// 🔴 Red-proof: <c>NavPolyFlags.Cross</c> added to the filter's gated link families.</summary>
    [Fact]
    public void CE5096_ACrossingLink_PassesEveryFilter()
    {
        var nav = Bake(World());
        Assert.True(nav.Outer!.TryGetNavMesh(NavLayerMask.Vehicle, out var mesh));
        var none = new System.Collections.Generic.Dictionary<long, int>();
        var filters = new[]
        {
            new DoorAwareQueryFilter(none, null, canOpenDoors: false), new DoorAwareQueryFilter(none, null, canOpenDoors: true),
            new DoorAwareQueryFilter(none, null, canOpenDoors: false, woodsCost: 0f), new DoorAwareQueryFilter(none, null, canOpenDoors: true).WithJump().WithWater(),
        };
        int links = 0;
        for (int t = 0; t < mesh!.GetMaxTiles(); t++)
        {
            var tile = mesh.GetTile(t);
            if (tile?.data?.header == null) continue;
            for (int p = 0; p < tile.data.header.polyCount; p++)
            {
                var poly = tile.data.polys[p];
                if (poly.GetPolyType() != DtPolyTypes.DT_POLYTYPE_OFFMESH_CONNECTION) continue;
                links++;
                Assert.Equal(NavPolyFlags.Cross, poly.flags);
                foreach (var f in filters) Assert.True(f.PassFilter(mesh.GetPolyRefBase(tile) | (long)p, tile, poly));
            }
        }
        Assert.Equal(1, links);
    }
}
