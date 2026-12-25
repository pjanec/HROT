using System;
using System.Linq;
using System.Numerics;
using CarKinem.Road;
using DotRecast.Detour;
using Fdp.Core;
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

    private static TerrainWorld World() => World(30, 600, Road);

    /// <summary>A river of half-width <paramref name="half"/> from y −600 (the outer's edge) to <paramref name="top"/>, and one road of straight pieces.</summary>
    private static TerrainWorld World(int half, int top, Vector2[] line, OverlayBridge[]? bridges = null, string[]? structures = null, float level = -0.5f)
    {
        string ring = FormattableString.Invariant($"[[{-half},-600],[{half},-600],[{half},{top}],[{-half},{top}],[{-half},-600]]");
        var surfaces = TerrainWorldParser.Parse("{\"type\":\"FeatureCollection\",\"features\":[{\"type\":\"Feature\",\"properties\":{\"kind\":\"surface\",\"surface\":\"water\",\"water\":\"river\",\"level\":" + level.ToString(System.Globalization.CultureInfo.InvariantCulture) + ",\"label\":\"river 0\"},\"geometry\":{\"type\":\"Polygon\",\"coordinates\":[" + ring + "]}}]}", "river").Surfaces;
        var w = new TerrainWorld { Name = "crossing", Buildings = (structures ?? Array.Empty<string>()).Select(k => new TerrainBuilding { Label = k }).ToArray(), BoundsMin = new Vector2(600f), BoundsMax = new Vector2(610f), Surfaces = surfaces };
        w.AttachOuter(new OuterGround(new TerrainHeightGrid(new Vector2(-600f), 20f, 61, 61, new float[61 * 61])));
        var roads = new RoadNetworkBuilder();
        foreach (var p in line) roads.AddNode(p);
        for (int i = 0; i + 1 < line.Length; i++)
            roads.AddSegment(line[i], line[i + 1] - line[i], line[i + 1], line[i + 1] - line[i], 14f, 3.5f, 1, i, i + 1);
        var blob = roads.Build(50f, 40, 40);
        try { w.Outer!.AttachRoads(CrossingLinks.Chains(in blob), bridges ?? new[] { new OverlayBridge("deck", true, Enumerable.Range(0, line.Length - 1).ToArray(), Array.Empty<string>()) }); }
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
        var crossing = Assert.Single(CrossingLinks.For(w, w.Outer.Roads!, w.Outer.Bridges));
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

    /// <summary>
    /// ⭐⭐ A crossing is PRICED at its road: the road over this river dips 470 m south (≈ 1 km, its link's chord ≈ 320 m) while the river ends 140 m north
    /// (≈ 640 m round it on land). The planner takes the land — for every kind of mover's filter.
    /// 🔴 Red-proofs: the link priced by its chord; a filter copy dropping the prices (the jumper's, the tracked mover's).
    /// </summary>
    [Fact]
    public void CE5096_ACrossing_IsPricedByItsRoad_NotItsChord()
    {
        var line = new Vector2[] { new(-200, 0), new(-170, 0), new(0, -470), new(170, 0), new(200, 0) };
        var w = World(150, 140, line);
        var crossing = Assert.Single(CrossingLinks.For(w, w.Outer!.Roads!, w.Outer.Bridges));
        float chord = Vector3.Distance(crossing.Path[0], crossing.Path[^1]);
        Assert.True(crossing.Length > 750f && chord < 400f, $"road {crossing.Length:0} m, chord {chord:0} m");
        var nav = Bake(w);
        var from = new Vector3(-200f, 0f, 0f); var to = new Vector3(200f, 0f, 0f);
        var path = new NavWaypoint[128];
        uint man = (uint)NavLayerMask.Infantry, truck = (uint)NavLayerMask.Vehicle;
        foreach (uint mask in new[] { man, truck, man | NavLayerSelection.JumpModifier, man | NavLayerSelection.LadderModifier, truck | NavLayerSelection.TrackedModifier })
        {
            int n = nav.PlanPath(from, to, path, mask);
            Assert.True(n >= 2 && path.Take(n).Max(p => p.Position.Y) > 130f && path.Take(n).Min(p => p.Position.Y) > -20f, $"round the river's end, by land ({mask})");
            Assert.InRange(nav.PathCost(from, to, mask), 580f, 720f);
        }
    }

    /// <summary>
    /// ⭐⭐ B5 ⑤ — a crossing carries the bridges one of whose road segments its run is over (no geometry); its link is closed in a view where one of THOSE
    /// structures has collapsed — also in a world with no wall panel at all — and by no other collapse.
    /// 🔴 Red-proofs: every row attached to every crossing; the view table built only for a world with panels; the filter ignoring the collapse.
    /// </summary>
    [Fact]
    public void CE5096_ACrossing_IsClosedByItsOwnBridge_Only()
    {
        var rows = new[] { new OverlayBridge("here", true, new[] { 3 }, Array.Empty<string>()), new OverlayBridge("elsewhere", true, new[] { 0, 5 }, Array.Empty<string>()) };
        var w = World(30, 600, Road, rows, new[] { "here", "elsewhere" });
        Assert.Empty(w.Panels);
        Assert.Equal("here", Assert.Single(Assert.Single(CrossingLinks.For(w, w.Outer!.Roads!, w.Outer.Bridges)).Bridges));

        var nav = Bake(w);
        var from = new Vector3(-150f, 0f, 0f); var to = new Vector3(150f, 0f, 0f);
        const uint Man = (uint)NavLayerMask.Infantry;

        foreach (var (structure, open) in new[] { (1, true), (0, false) })
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<BuildingDamage>();
            var e = repo.CreateEntity();
            repo.AddComponent(e, new BuildingDamage { Building = structure, Collapsed = 1 });
            var doors = DoorStates.Of(repo, w);
            Assert.Equal(open, nav.PathExists(from, to, Man, doors));
        }
    }

    /// <summary>
    /// ⭐⭐ §16 "Fords" — a road through water with NO deck is a FORD link: gated, so no mask of any layer crosses it and no path is found; the one filter
    /// that fords (<c>WithFords</c>, D3's seam) passes it, every other rejects it. With a bridge row on the road it is a plain crossing.
    /// 🔴 Red-proofs: the ford flagged <c>Cross</c>; the ford's bit left out of the gated set.
    /// </summary>
    [Fact]
    public void CE5096_AWaterCrossingWithNoDeck_IsAGatedFord()
    {
        var w = World(30, 600, Road, Array.Empty<OverlayBridge>());
        var crossing = Assert.Single(CrossingLinks.For(w, w.Outer!.Roads!, w.Outer.Bridges));
        Assert.Equal(NavPolyFlags.Ford, crossing.Link.Flag);
        var bridged = World();
        Assert.Equal(NavPolyFlags.Cross, Assert.Single(CrossingLinks.For(bridged, bridged.Outer!.Roads!, bridged.Outer.Bridges)).Link.Flag);

        var nav = Bake(w);
        var from = new Vector3(-150f, 0f, 0f); var to = new Vector3(150f, 0f, 0f);
        foreach (uint mask in new[] { (uint)NavLayerMask.Infantry, (uint)NavLayerMask.Vehicle, (uint)NavLayerMask.Vehicle | NavLayerSelection.WaterModifier,
                                      (uint)NavLayerMask.Infantry | NavLayerSelection.JumpModifier | NavLayerSelection.LadderModifier, (uint)NavLayerMask.Vehicle | NavLayerSelection.TrackedModifier })
            Assert.False(nav.PathExists(from, to, mask), $"no way through the ford ({mask})");
        // ⭐ CE-3861 (backend) — a PERSON who may swim takes the ford, as he takes the fine mesh's water there (CE3861_*)
        Assert.True(nav.PathExists(from, to, (uint)NavLayerMask.Infantry | NavLayerSelection.WaterModifier));

        Assert.True(nav.Outer!.TryGetNavMesh(NavLayerMask.Vehicle, out var mesh));
        var filter = new DoorAwareQueryFilter(new System.Collections.Generic.Dictionary<long, int>(), null, canOpenDoors: false);
        int fords = 0;
        for (int t = 0; t < mesh.GetMaxTiles(); t++)
        {
            var tile = mesh.GetTile(t);
            if (tile?.data?.header == null) continue;
            for (int p = 0; p < tile.data.header.polyCount; p++)
            {
                var poly = tile.data.polys[p];
                if (poly.GetPolyType() != DtPolyTypes.DT_POLYTYPE_OFFMESH_CONNECTION) continue;
                fords++;
                long at = mesh.GetPolyRefBase(tile) | (long)p;
                Assert.Equal(NavPolyFlags.Ford, poly.flags);
                foreach (var f in new[] { filter, filter.WithWater(), filter.WithJump(), filter.WithClimb(), filter.WithFording(1), filter.WithFords() }) Assert.False(f.PassFilter(at, tile, poly));
                // ⭐ CE-3853 (backend, R-3134) — the ford opens to a filter that fords AND has the band its depth needs (here ≤ 0.3 m: band 1); WithFords alone carries no band
                Assert.True(filter.WithFording(1).WithFords().PassFilter(at, tile, poly));
            }
        }
        Assert.Equal(1, fords);
    }

    /// <summary>
    /// ⭐⭐ <c>CE-3853</c> (backend, R-3134, VW-13) — AN OUTER FORD LINK IS GATED BY ITS DEPTH: the same road through the river at level 1.0 m (the road on the 0 m ground) bakes a Ford link
    /// whose area is the 1.0 m band (RoadWater.DeepestAlong); a car (0.3 m) is refused it, ordered or not; a tank (1.2 m) takes it WITHOUT an order, as a road ford; a 0.76 m HMMWV is refused.
    /// 🔴 Red-proofs: the link's area left at 63 ⇒ the car is let through; the composed filter not opening Ford links ⇒ the tank is refused.
    /// </summary>
    [Fact]
    public void CE3853_AnOuterFordLink_IsGatedByItsDepth_TheTankTakesIt_TheCarDoesNot()
    {
        var w = World(30, 600, Road, Array.Empty<OverlayBridge>(), level: 1.0f);
        var crossing = Assert.Single(CrossingLinks.For(w, w.Outer!.Roads!, w.Outer.Bridges));
        Assert.Equal(NavPolyFlags.Ford, crossing.Link.Flag);
        Assert.Equal(WaterCrossing.Ford1Area + 3, crossing.Link.Area);   // ≤ 1.0 m
        var nav = Bake(w);
        var from = new Vector3(-150f, 0f, 0f); var to = new Vector3(150f, 0f, 0f);
        uint Vehicle(float depth, bool ordered) => (uint)NavLayerMask.Vehicle | NavLayerSelection.BandBits(WaterCrossing.BandOf(depth, false)) | (ordered ? NavLayerSelection.WaterModifier : 0u);
        Assert.False(nav.PathExists(from, to, Vehicle(0.3f, false)), "a car is refused the 1 m ford");
        Assert.False(nav.PathExists(from, to, Vehicle(0.3f, true)), "ordered too");
        Assert.False(nav.PathExists(from, to, Vehicle(0.76f, false)), "a HMMWV is refused");
        Assert.True(nav.PathExists(from, to, Vehicle(1.2f, false)), "a tank takes it without an order (a road ford)");
    }

    /// <summary>
    /// ⭐⭐ <c>CE-3863</c> / <c>CE-3865</c> — zones' D3 ACCEPTANCE ON THE OUTER MESH, a 0.6 m road ford: a 0.76 m HMMWV and a 0.7 m pickup take it without an order; a car (0.3 m) and
    /// a vehicle fording 0.5 m do not, ordered or not; a man wades it when ordered. 🔴 Red-proof: the link's area a band too shallow ⇒ the car is let through.
    /// </summary>
    [Fact]
    public void CE3863_APoint6mOuterFord_TheHmmwvThePickupAndTheOrderedManTakeIt_TheCarDoesNot()
    {
        var w = World(30, 600, Road, Array.Empty<OverlayBridge>(), level: 0.6f);
        var nav = Bake(w);
        var from = new Vector3(-150f, 0f, 0f); var to = new Vector3(150f, 0f, 0f);
        uint Vehicle(float depth) => (uint)NavLayerMask.Vehicle | NavLayerSelection.BandBits(WaterCrossing.BandOf(depth, false));
        uint man = (uint)NavLayerMask.Infantry | NavLayerSelection.LadderModifier;
        Assert.True(nav.PathExists(from, to, Vehicle(0.76f)), "the HMMWV");
        Assert.True(nav.PathExists(from, to, Vehicle(0.7f)), "the pickup");
        Assert.True(nav.PathExists(from, to, man | NavLayerSelection.WaterModifier), "the ordered man");
        foreach (float depth in new[] { 0.3f, 0.5f })
        {
            Assert.False(nav.PathExists(from, to, Vehicle(depth)), $"{depth} m");
            Assert.False(nav.PathExists(from, to, Vehicle(depth) | NavLayerSelection.WaterModifier), $"{depth} m ordered");
        }
        Assert.False(nav.PathExists(from, to, man), "a man without the order");
    }

    /// <summary>
    /// ⭐⭐ <c>CE-3861</c> — A MAN AT AN OUTER FORD LINK IS ANSWERED AS AT THE FINE MESH'S WATER (Swimmers R3): the 0.6 m ford and the 1.6 m one are closed to an unordered man and open to a
    /// move that MAY SWIM; the SAME river on a DENSE terrain's fine mesh (BandWater) answers the same at both depths. A vehicle with no water band stays refused, ordered or not.
    /// 🔴 Red-proofs: the man's branch of the Ford gate left closed (<c>_fordBand != 0 &amp;&amp; …</c>) ⇒ he has no way; the gate not asking <c>_water</c> ⇒ he wades unordered.
    /// </summary>
    [Theory]
    [InlineData(0.6f)]
    [InlineData(1.6f)]
    public void CE3861_AManTakesAnOuterFordLink_AsHeWouldTheFineWater(float depth)
    {
        var w = World(30, 600, Road, Array.Empty<OverlayBridge>(), level: depth);
        Assert.Equal(NavPolyFlags.Ford, Assert.Single(CrossingLinks.For(w, w.Outer!.Roads!, w.Outer.Bridges)).Link.Flag);
        var outer = Bake(w);
        var fine = new RecastNavmeshFactory
        {
            TileCache = null, Layers = NavLayerMask.Infantry, NavalDraughtM = 0f, ShipDraughtM = 0f, BandWater = true,
        }.Build(FineRiver(depth));
        uint man = (uint)NavLayerMask.Infantry | NavLayerSelection.LadderModifier, ordered = man | NavLayerSelection.WaterModifier;
        var from = new Vector3(-150f, 0f, 0f); var to = new Vector3(150f, 0f, 0f);
        foreach (var (mask, expected) in new[] { (man, false), (ordered, true) })
        {
            Assert.Equal(expected, fine.PathExists(new Vector3(-40f, 0f, 0f), new Vector3(40f, 0f, 0f), mask));
            Assert.Equal(expected, outer.PathExists(from, to, mask));
        }
        Assert.False(outer.PathExists(from, to, (uint)NavLayerMask.Vehicle | NavLayerSelection.WaterModifier), "no water band, no ford");
    }

    /// <summary>A 120 m square with a river across the whole of it, its bed carved <paramref name="depth"/> m below ground at 0 (sloping banks) — the fine mesh's answer (CE-3861).</summary>
    private static TerrainWorld FineRiver(float depth)
    {
        const int n = 121; var o = new Vector2(-60f);
        var z = new float[n * n];
        for (int r = 0; r < n; r++)
            for (int c = 0; c < n; c++)
            {
                float ax = MathF.Abs(o.X + c);
                if (ax < 30f) z[r * n + c] = ax <= 22f ? -depth : -depth * (30f - ax) / 8f;
            }
        var surfaces = TerrainWorldParser.Parse("{\"type\":\"FeatureCollection\",\"features\":[{\"type\":\"Feature\",\"properties\":{\"kind\":\"surface\",\"surface\":\"water\",\"water\":\"river\",\"level\":0,\"label\":\"river 0\"},"
            + "\"geometry\":{\"type\":\"Polygon\",\"coordinates\":[[[-30,-60],[30,-60],[30,60],[-30,60],[-30,-60]]]}}]}", "river").Surfaces;
        return new TerrainWorld { Name = "fine-river", BoundsMin = o, BoundsMax = o + new Vector2(n - 1), Height = new TerrainHeightGrid(o, 1f, n, n, z), Surfaces = surfaces };
    }

    /// <summary>
    /// ⭐ <c>CE-3853</c> — THE OUTER AND THE FINE MESH AGREE: a Ford link's gate (its area, <c>OpensRoadFordArea</c>) answers as the fine road graph's (<c>OpensRoadFord</c> on the same depth) for
    /// every depth 0…1.6 m and every band, ordered or not. 🔴 Red-proof: the area rounded to the band BELOW the depth ⇒ a 0.4 m ford opens to a 0.3 m car on the outer only.
    /// </summary>
    [Fact]
    public void CE3853_TheOuterFordGate_AgreesWithTheFineRoadFord_AtEveryDepth()
    {
        for (float d = 0f; d <= 1.6f; d += 0.05f)
        {
            int area = WaterCrossing.AreaOf(d, brook: false);
            for (int band = 0; band <= WaterCrossing.Floats; band++)
                foreach (bool ordered in new[] { false, true })
                    Assert.True(WaterCrossing.OpensRoadFord(d, band, ordered) == WaterCrossing.OpensRoadFordArea(area, band, ordered) || area == WaterCrossing.DeepWaterArea,
                                FormattableString.Invariant($"depth {d:0.00} band {band} ordered {ordered}"));
        }
    }
}
