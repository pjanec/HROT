using System;
using System.Numerics;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Navigation.Recast;
using Fdp.Toolkit.Terrain;
using Xunit;

namespace Fdp.Toolkits.Tests.Navigation.Recast
{
    /// <summary>
    /// ⭐⭐ <c>CE-13092</c> (NV-8, 📄 docs/designs/naval/DESIGN_Water_And_Boats.md §3a) — the BOATS' layer is baked from the water's surface where it is deep enough for
    /// the draught (<see cref="RecastNavmeshFactory.NavalDraughtM"/>, 1 m): a boat plans along a 2 m deep river; a 0.5 m pond and dry land carry no Naval mesh; the
    /// walkers' layers are as before. Flat ground at 0; the water's levels are stored in the world file (the importer's way).
    /// 🔴 Red-proof: the Naval pass removed from the factory ⇒ no Naval mesh ⇒ red.
    /// </summary>
    public sealed class NavalLayerTests
    {
        private const string World = """
            {"type":"FeatureCollection","features":[
             {"type":"Feature","properties":{"kind":"surface","surface":"water","water":"river","level":2,"label":"river 0"},
              "geometry":{"type":"Polygon","coordinates":[[[0,0],[30,0],[30,300],[0,300],[0,0]]]}},
             {"type":"Feature","properties":{"kind":"surface","surface":"water","water":"pond","level":0.5,"label":"pond 1"},
              "geometry":{"type":"Polygon","coordinates":[[[100,100],[140,100],[140,140],[100,140],[100,100]]]}},
             {"type":"Feature","properties":{"kind":"surface","surface":"open","label":"field"},
              "geometry":{"type":"Polygon","coordinates":[[[-50,-50],[250,-50],[250,350],[-50,350],[-50,-50]]]}}]}
            """;

        private static DotRecastNavmeshProvider Bake()
        {
            var world = TerrainWorldParser.Parse(World);
            var provider = new RecastNavmeshFactory { TileCache = null }.Build(world);
            return Assert.IsType<DotRecastNavmeshProvider>(provider);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-5098</c> (sparse terrain B7 ①) — on a sparse terrain the boats' layers lie over the insets (⊕ 50 m: their ring, at least a water-grid cell) only, even where a sea polygon
        /// covers the whole outer (as <c>sparse-sea-mini</c>'s does): out there a boat plans on the open-water route.
        /// 🔴 Red-proof: the regions dropped ⇒ the layer covers the outer sea.
        /// </summary>
        [Fact]
        public void CE5098_TheBoatsLayers_LieOnTheInsetsOnly()
        {
            var world = Fdp.Toolkits.Tests.Terrain.WaterSurfaceTests.SparseSea(
                "{\"type\":\"Feature\",\"properties\":{\"kind\":\"surface\",\"surface\":\"water\",\"water\":\"sea\",\"level\":0},"
              + "\"geometry\":{\"type\":\"Polygon\",\"coordinates\":[[[-600,-600],[600,-600],[600,0],[-600,0],[-600,-600]]]}}");
            var source = new WaterTileTriangles(world, 4f);
            var region = Assert.Single(source.Regions!);
            Assert.Equal((-150f, -150f, 150f, 150f), region);
            Assert.True(source.TryGetBounds(out var min, out var max));
            Assert.True(min.X >= -150f && min.Z >= -150f && max.X <= 150f && max.Z <= 150f, $"bounds {min} … {max}");
            var v = new System.Collections.Generic.List<float>(); var idx = new System.Collections.Generic.List<int>();
            source.Gather(-600f, -600f, 600f, 600f, v, idx);
            Assert.NotEmpty(v);
            for (int k = 0; k < v.Count; k += 3) Assert.True(MathF.Abs(v[k]) <= 150f && MathF.Abs(v[k + 2]) <= 150f, $"wet cell outside the inset at {v[k]}, {v[k + 2]}");

            var factory = new RecastNavmeshFactory { TileCache = null, Layers = NavLayerMask.Naval | NavLayerMask.Ship };
            var nav = Assert.IsType<DomainNavmeshProvider>(factory.Build(world));
            Assert.True(nav.IsWalkable(new Vector3(-50f, -50f, 0f), (uint)NavLayerMask.Naval), "the inset's water carries the boats' mesh");
            Assert.True(nav.IsWalkable(new Vector3(-50f, -50f, 0f), (uint)NavLayerMask.Ship));
            Assert.False(nav.IsWalkable(new Vector3(-400f, -400f, 0f), (uint)NavLayerMask.Naval), "no layer out on the outer sea");
        }

        /// <summary>⭐ <c>CE-5100</c> — the water inputs of a bake say how far they are (the director's stall clock compares the load step's TEXT).
        /// 🔴 Red-proof: a plain <c>Report()</c> in <c>BandWater</c>'s rows ⇒ no text.</summary>
        [Fact]
        public void CE5100_TheBandWaterStage_ReportsItsRows()
        {
            var progress = Fdp.Core.LoadProgress.For(new object());
            var was = Fdp.Core.LoadProgress.Current;
            Fdp.Core.LoadProgress.Current = progress;
            try
            {
                using var active = progress.Active("nav");
                BandWater.Volumes(TerrainWorldParser.Parse(World));
                Assert.StartsWith("navmesh band water ", progress.Detail);
            }
            finally { Fdp.Core.LoadProgress.Current = was; }
        }

        [Fact]
        public void CE13092_ABoat_PlansAlongADeepRiver_NotIntoAShallowPondOrOntoLand()
        {
            var nav = Bake();
            uint naval = (uint)NavLayerMask.Naval;
            Assert.True(nav.IsWalkable(new Vector3(15, 150, 2), naval), "the river (2 m deep) carries the boats' mesh");
            Assert.False(nav.IsWalkable(new Vector3(120, 120, 0.5f), naval), "the pond (0.5 m) is shallower than the 1 m draught");
            Assert.False(nav.IsWalkable(new Vector3(200, 200, 0), naval), "dry land carries no boats' mesh");

            Span<NavWaypoint> wp = stackalloc NavWaypoint[256];
            int n = nav.PlanPath(new Vector3(15, 10, 2), new Vector3(15, 290, 2), wp, naval);
            Assert.True(n > 0, "a boat plans the 280 m up the river");
            Assert.True(Vector2.Distance(new Vector2(wp[n - 1].Position.X, wp[n - 1].Position.Y), new Vector2(15, 290)) < 2f, "… to its end");
            for (int i = 0; i < n; i++) Assert.InRange(wp[i].Position.X, 0f, 30f);   // never over the bank

            Assert.True(nav.IsWalkable(new Vector3(200, 200, 0), (uint)NavLayerMask.Infantry), "the walkers' layer is as before");
        }
    
        /// <summary>A 2 m river (x 0…30) running north into a 5 m lake (x −100…130, y 300…500); flat ground at 0.</summary>
        private const string RiverAndLake = """
            {"type":"FeatureCollection","features":[
             {"type":"Feature","properties":{"kind":"surface","surface":"water","water":"river","level":2,"label":"river 0"},
              "geometry":{"type":"Polygon","coordinates":[[[0,0],[30,0],[30,300],[0,300],[0,0]]]}},
             {"type":"Feature","properties":{"kind":"surface","surface":"water","water":"lake","level":5,"label":"lake 1"},
              "geometry":{"type":"Polygon","coordinates":[[[-100,300],[130,300],[130,500],[-100,500],[-100,300]]]}}]}
            """;

        /// <summary>
        /// ⭐⭐ <c>CE-13128</c> (SR-6, §9g NB-3 / NB-4) — TWO draught classes: the small craft's layer (<see cref="NavLayerMask.Naval"/>, water ≥ 1.5 m) carries the 2 m
        /// river and the lake; the ships' (<see cref="NavLayerMask.Ship"/>, ≥ 4 m) the lake only — a ship cannot be ordered up the river; and a hull takes the
        /// shallowest class its draught fits (the landing craft's 1.45 m the small one, a 3 m ship the ships').
        /// 🔴 Red-proof: the Ship pass dropped from the factory ⇒ no ships' layer on the lake ⇒ red.
        /// </summary>
        [Fact]
        public void CE13128_TwoDraughtClasses_TheShipsLayerOnlyWhereItIsDeepEnough()
        {
            var nav = Assert.IsType<DotRecastNavmeshProvider>(new RecastNavmeshFactory { TileCache = null, Layers = NavLayerMask.Naval | NavLayerMask.Ship }.Build(TerrainWorldParser.Parse(RiverAndLake)));   // ⭐ CE-3823 — both asked for (the ships' layer is no longer baked unasked)
            uint small = (uint)NavLayerMask.Naval, ship = (uint)NavLayerMask.Ship;
            Assert.True(nav.IsWalkable(new Vector3(15, 150, 2), small), "the 2 m river carries the small craft");
            Assert.False(nav.IsWalkable(new Vector3(15, 150, 2), ship), "the 2 m river carries no ship");
            Assert.True(nav.IsWalkable(new Vector3(15, 400, 5), ship), "the 5 m lake carries a ship");
            Assert.True(nav.IsWalkable(new Vector3(15, 400, 5), small), "… and a small craft");
            Assert.Equal(NavLayerMask.Naval, NavalClasses.LayerFor(1.45f));
            Assert.Equal(NavLayerMask.Naval, NavalClasses.LayerFor(0.4f));
            Assert.Equal(NavLayerMask.Ship, NavalClasses.LayerFor(3f));
        }
    
        /// <summary>A 40 m river (x 0…40, y 0…300, 3 m deep) under a bridge with two concrete piers (blades 4.8 × 1.4 m at x 13 and 27, y 150) — prisms from the bed up.</summary>
        private const string RiverWithPiers = """
            {"type":"FeatureCollection","features":[
             {"type":"Feature","properties":{"kind":"surface","surface":"water","water":"river","level":3,"label":"river 0"},
              "geometry":{"type":"Polygon","coordinates":[[[0,0],[40,0],[40,300],[0,300],[0,0]]]}},
             {"type":"Feature","properties":{"kind":"prism","material":"concrete","height":11,"baseZ":-1,"label":"bridge/pier/0"},
              "geometry":{"type":"Polygon","coordinates":[[[10.6,149.3],[15.4,149.3],[15.4,150.7],[10.6,150.7],[10.6,149.3]]]}},
             {"type":"Feature","properties":{"kind":"prism","material":"concrete","height":11,"baseZ":-1,"label":"bridge/pier/1"},
              "geometry":{"type":"Polygon","coordinates":[[[24.6,149.3],[29.4,149.3],[29.4,150.7],[24.6,150.7],[24.6,149.3]]]}}]}
            """;

        /// <summary>
        /// ⭐⭐ <c>CE-5071</c> (DESIGN_Terrain_OSM_Bridges §9 P-5) — a SOLID standing in the water (a bridge's pier) is no water for a boat: the layer has a hole there, the
        /// river stays ONE water round it, and a boat's path runs between the piers, never through one.
        /// 🔴 Red-proof: <c>UnderSolid</c> ⇒ false ⇒ the layer covers the piers ⇒ red.
        /// </summary>
        [Fact]
        public void CE5071_APierInTheRiver_IsNoWaterForABoat_TheRiverStaysOne()
        {
            var nav = Assert.IsType<DotRecastNavmeshProvider>(new RecastNavmeshFactory { TileCache = null, Layers = NavLayerMask.Naval }.Build(TerrainWorldParser.Parse(RiverWithPiers)));
            uint m = (uint)NavLayerMask.Naval;
            Assert.False(nav.ProjectNear(new Vector3(13, 150, 3), 0.5f, out var q0, m) && Vector2.Distance(new Vector2(q0.X, q0.Y), new Vector2(13, 150)) < 0.6f, "no layer on the first pier");
            Assert.False(nav.ProjectNear(new Vector3(27, 150, 3), 0.5f, out var q1, m) && Vector2.Distance(new Vector2(q1.X, q1.Y), new Vector2(27, 150)) < 0.6f, "no layer on the second pier");
            Span<NavWaypoint> wp = stackalloc NavWaypoint[256];
            int n = nav.PlanPath(new Vector3(20, 10, 3), new Vector3(20, 290, 3), wp, m);
            Assert.True(n >= 2 && Vector2.Distance(new Vector2(wp[n - 1].Position.X, wp[n - 1].Position.Y), new Vector2(20, 290)) < 2f, "the river is still one water past the bridge");
            for (int i = 0; i + 1 < n; i++)
                for (float t = 0; t <= 1f; t += 0.02f)
                {
                    var p = Vector3.Lerp(wp[i].Position, wp[i + 1].Position, t);
                    bool inPier = MathF.Abs(p.Y - 150f) < 0.7f && (MathF.Abs(p.X - 13f) < 2.4f || MathF.Abs(p.X - 27f) < 2.4f);
                    Assert.False(inPier, $"the path runs through a pier at ({p.X:0.0}, {p.Y:0.0})");
                }
        }
    
        // ── ⭐⭐ CE-3824 (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §1 R1 / R1a / R3, §5 S-1) — the shore band's water in the INFANTRY mesh ──────────────────────

        /// <summary>
        /// A 30 m river (x −15…15) from y −120 north past the map's top edge (y 200), its bed carved: −2 m for |x| ≤ 8, rising to the bank (0) at |x| = 15 — so the water is shallow
        /// at the banks, wading further in, swimming in the middle; its level −0.15 (the bank − 0.15). An islet in it (x −3…3, y 50…56) stands 0.3 m ABOVE the level. South of the river's
        /// end (y &lt; −120) the land goes round it (the "bridge" an unordered move takes). Flat ground at 0 elsewhere, 1 m cells; bounds ±200.
        /// </summary>
        internal static TerrainWorld RiverWithBed(float riverEndY = -120f)
        {
            const int N = 401; const float Cell = 1f; var o = new Vector2(-200f);
            var z = new float[N * N];
            for (int r = 0; r < N; r++)
                for (int c = 0; c < N; c++)
                {
                    float x = o.X + c * Cell, y = o.Y + r * Cell, ax = MathF.Abs(x), h = 0f;
                    if (y >= riverEndY && ax < 15f) h = ax <= 8f ? -2f : -2f * (15f - ax) / 7f;
                    if (x >= -3f && x <= 3f && y >= 50f && y <= 56f) h = 0.3f;   // the islet: a bed ABOVE the level
                    z[r * N + c] = h;
                }
            var parsed = TerrainWorldParser.Parse("{\"type\":\"FeatureCollection\",\"features\":[{\"type\":\"Feature\",\"properties\":{\"kind\":\"surface\",\"surface\":\"water\",\"water\":\"river\",\"level\":-0.15,\"label\":\"river 0\"},"
                + "\"geometry\":{\"type\":\"Polygon\",\"coordinates\":[[[-15," + riverEndY.ToString(System.Globalization.CultureInfo.InvariantCulture) + "],[15," + riverEndY.ToString(System.Globalization.CultureInfo.InvariantCulture) + "],[15,200],[-15,200],[-15," + riverEndY.ToString(System.Globalization.CultureInfo.InvariantCulture) + "]]]}}]}", "river");
            return new TerrainWorld { Name = "river", BoundsMin = o, BoundsMax = o + new Vector2((N - 1) * Cell), Height = new TerrainHeightGrid(o, Cell, N, N, z), Surfaces = parsed.Surfaces };
        }

        internal static DotRecastNavmeshProvider BakeRiver(TerrainWorld world, bool band = true)
            => Assert.IsType<DotRecastNavmeshProvider>(new RecastNavmeshFactory { TileCache = null, Layers = NavLayerMask.Infantry | NavLayerMask.Vehicle, NavalDraughtM = 0f, ShipDraughtM = 0f, BandWater = band }.Build(world));

        private const uint Man = (uint)NavLayerMask.Infantry | NavLayerSelection.LadderModifier;
        private const uint Swimmer = Man | NavLayerSelection.WaterModifier;

        /// <summary>The Recast area of the infantry polygon under <paramref name="p"/> (engine x, y, z) — its nearest point within 0.3 m across and <paramref name="maxDz"/> up/down — with no filter; −1 when none.</summary>
        internal static int AreaAt(DotRecastNavmeshProvider nav, Vector3 p, NavLayerMask layer = NavLayerMask.Infantry, float maxDz = 2f)
        {
            Assert.True(nav.TryGetNavMesh(layer, out var mesh));
            var q = new DotRecast.Detour.DtNavMeshQuery(mesh!);
            q.FindNearestPoly(new DotRecast.Core.Numerics.RcVec3f(p.X, p.Z, p.Y), new DotRecast.Core.Numerics.RcVec3f(0.5f, maxDz, 0.5f), new DotRecast.Detour.DtQueryDefaultFilter(), out long r, out var pt, out _);
            if (r == 0 || MathF.Abs(pt.X - p.X) > 0.3f || MathF.Abs(pt.Z - p.Y) > 0.3f || MathF.Abs(pt.Y - p.Z) > maxDz) return -1;
            mesh!.GetTileAndPolyByRefUnsafe(r, out _, out var poly);
            return poly.GetArea();
        }

        private static TerrainWorld? _river;
        private static DotRecastNavmeshProvider? _riverNav;
        private static readonly object RiverGate = new();
        internal static (TerrainWorld World, DotRecastNavmeshProvider Nav) River()
        {
            lock (RiverGate)
            {
                _river ??= RiverWithBed();
                _riverNav ??= BakeRiver(_river);
                return (_river, _riverNav);
            }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3824</c> (R1, R1a) — THE BAND'S WATER IS IN THE INFANTRY MESH, BY DEPTH: the river's middle (1.85 m) is <see cref="NavDoorways.SwimArea"/>, x 11.5 (0.85 m) wading, x 13.5
        /// (0.28 m) shallow; walkable only with the water OPEN (<see cref="NavLayerSelection.WaterModifier"/>), closed to every other infantry mask; priced ×2.1 / ×1.5 / ×1.
        /// 🔴 Red-proofs: the band source dropped from the factory ⇒ no water polygon; the filter's water test dropped ⇒ open to every mask.
        /// </summary>
        [Fact]
        public void CE3824_TheBandsWater_IsInTheInfantryMesh_ByDepth_ClosedUnlessTheMoveMaySwim()
        {
            var (_, nav) = River();
            var mid = new Vector3(0.5f, 0.5f, -0.15f); var wade = new Vector3(11.5f, 0.5f, -0.15f); var shallow = new Vector3(13.5f, 0.5f, -0.15f);   // the 1 m cells' centres
            Assert.Equal(NavDoorways.SwimArea, AreaAt(nav, mid));
            Assert.Equal(NavDoorways.WadeArea, AreaAt(nav, wade));
            Assert.Equal(NavDoorways.ShallowArea, AreaAt(nav, shallow));
            Assert.False(nav.IsWalkable(mid, Man), "the water is closed to a move that may not swim");
            Assert.True(nav.IsWalkable(mid, Swimmer), "… open to one that may");
            Assert.True(nav.IsWalkable(new Vector3(60f, 0f, 0f), Man), "the land as before");
            Assert.Equal(1f, NavDoorways.WaterCostFactor(NavDoorways.ShallowArea));
            Assert.Equal(1.5f, NavDoorways.WaterCostFactor(NavDoorways.WadeArea));
            Assert.Equal(2.1f, NavDoorways.WaterCostFactor(NavDoorways.SwimArea));
            Assert.Equal(1f, NavDoorways.WaterCostFactor(NavDoorways.GroundArea));
        }

        /// <summary>⭐⭐ <c>CE-3824</c> (R1) — the infantry band's water SURFACE never reaches the vehicle layer: no vehicle polygon at the water's level in the river. ⭐ <c>CE-3844</c> (DESIGN_Vehicles_In_Water VW-2,
        /// SUPERSEDES "the vehicle layer has no water"): the vehicle layer holds the BED (2 m down here — deep water, area 22), CLOSED to a vehicle's mask with or without the order (only a floater's band opens it).
        /// 🔴 Red-proof: the band's surface handed to every layer ⇒ a vehicle polygon at the level.</summary>
        [Fact]
        public void CE3824_TheVehicleLayer_HasNoWaterSurface_ItsBedIsClosed()
        {
            var (_, nav) = River();
            Assert.Equal(-1, AreaAt(nav, new Vector3(0f, 0f, -0.15f), NavLayerMask.Vehicle, maxDz: 0.5f));
            Assert.Equal(WaterCrossing.DeepWaterArea, AreaAt(nav, new Vector3(0.5f, 0f, -2f), NavLayerMask.Vehicle, maxDz: 0.5f));
            Assert.False(nav.PathExists(new Vector3(-40f, 0f, 0f), new Vector3(0.5f, 0f, -2f), (uint)NavLayerMask.Vehicle | NavLayerSelection.WaterModifier | NavLayerSelection.BandBits(6)), "deep water: no ford band opens it");
            Assert.True(nav.IsWalkable(new Vector3(80f, 0f, 0f), (uint)NavLayerMask.Vehicle), "the land as before");
        }

        /// <summary>⭐⭐ <c>CE-3824</c> (R1, §7 N13; TerrainWater.DepthAt) — A BED ABOVE THE LEVEL IS GROUND, NEVER A WATER SURFACE: the islet (0.3 m over the level, inside the water polygon of a
        /// carved river) is baked at its OWN height (no flat water surface beneath it — a phantom floor), stamped <see cref="NavDoorways.ShallowArea"/>: closed to a man who may not swim (as every
        /// cell under a water polygon was before), open to one who may (a ford reaches the bank across such a rim); and water drawn on FLAT ground (no carved bed anywhere) stays cut, as before.
        /// 🔴 Red-proofs: the rim baked as water at the level ⇒ a polygon under the islet; the carved test dropped ⇒ the flat river is walkable.</summary>
        [Fact]
        public void CE3824_ABedAboveTheLevel_IsGround_NeverWater()
        {
            var (world, nav) = River();
            var islet = new Vector2(0.5f, 53.5f);
            Assert.Equal(0f, TerrainWater.Of(world).DepthAt(world, islet));
            Assert.Equal(NavDoorways.ShallowArea, AreaAt(nav, new Vector3(islet, 0.3f), maxDz: 0.35f));   // AT the bed's height (a voxel of it), walked as the shallows
            Assert.False(nav.IsWalkable(new Vector3(islet, 0.3f), Man), "closed to a man who may not swim, as before the band");
            Assert.True(nav.IsWalkable(new Vector3(islet, 0.3f), Swimmer), "open to one who may");
            Assert.Equal(-1, AreaAt(nav, new Vector3(islet, -0.15f), maxDz: 0.2f));              // nothing at the level under it
            Assert.Equal(NavDoorways.SwimArea, AreaAt(nav, new Vector3(0.5f, 40.5f, -0.15f)));   // the water round it is
            var flat = TerrainWorldParser.Parse("{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[0,0,60,60],\"groundZ\":0},\"features\":[{\"type\":\"Feature\",\"properties\":{\"kind\":\"surface\",\"surface\":\"water\"},\"geometry\":{\"type\":\"Polygon\",\"coordinates\":[[[0,20],[60,20],[60,40],[0,40],[0,20]]]}}]}", "flat");
            var flatNav = BakeRiver(flat);
            Assert.False(flatNav.IsWalkable(new Vector3(30f, 30f, 0f), Man) || flatNav.IsWalkable(new Vector3(30f, 30f, 0f), Swimmer), "water on flat ground (no bed) stays cut");
        }

        /// <summary>⭐ <c>CE-3824</c> (R1) — THE BAND IS 300 m FROM A SHORE THAT IS LAND, never the map's edge: a 1 km sea running off three map edges has band water near its one land shore
        /// and none 400 m out. 🔴 Red-proof: the map's outside counted as land ⇒ the far corner is in the band.</summary>
        [Fact]
        public void CE3824_TheBand_Is300mFromLand_NeverTheMapEdge()
        {
            var parsed = TerrainWorldParser.Parse("""{"type":"FeatureCollection","features":[{"type":"Feature","properties":{"kind":"surface","surface":"water","water":"sea","level":-0.15,"label":"sea 0"},"geometry":{"type":"Polygon","coordinates":[[[-600,-600],[600,-600],[600,500],[-600,500],[-600,-600]]]}}]}""", "sea");
            var world = new TerrainWorld { Name = "sea", BoundsMin = new Vector2(-600f), BoundsMax = new Vector2(600f), Surfaces = parsed.Surfaces };
            var band = ShoreBand.Of(world);
            Assert.True(band.Contains(new Vector2(0f, 300f)), "200 m from the land shore (y 500)");
            Assert.False(band.Contains(new Vector2(0f, 100f)), "400 m from the land shore");
            Assert.False(band.Contains(new Vector2(-590f, -590f)), "beside the map's edge — the edge is no shore");
        }

        /// <summary>⭐ The oracle of <c>CE-5118</c>: the band as it was computed before the tiles — ONE dense exact distance transform over the whole field
        /// (every cell tested against the water). Kept here only.</summary>
        private static (bool[] In, int Nx, int Ny, bool Empty) DenseBand(TerrainWorld world, Vector2 lo, Vector2 hi)
        {
            var water = TerrainWater.Of(world);
            int nx = Math.Max(1, (int)MathF.Ceiling((hi.X - lo.X) / ShoreBand.FieldCellM)), ny = Math.Max(1, (int)MathF.Ceiling((hi.Y - lo.Y) / ShoreBand.FieldCellM));
            const float Far = 1e12f;
            var f = new float[nx * ny];
            bool anyLand = false;
            for (int y = 0; y < ny; y++)
                for (int x = 0; x < nx; x++)
                {
                    var c = new Vector2(lo.X + (x + 0.5f) * ShoreBand.FieldCellM, lo.Y + (y + 0.5f) * ShoreBand.FieldCellM);
                    bool land = c.X <= world.BoundsMax.X && c.Y <= world.BoundsMax.Y && !water.Contains(c);
                    f[y * nx + x] = land ? 0f : Far;
                    anyLand |= land;
                }
            if (!anyLand) return (Array.Empty<bool>(), nx, ny, true);
            // the band is 75 cells: a brute two-pass — per column the distance to land, then the rows within the band
            const int R = (int)(ShoreBand.BandM / ShoreBand.FieldCellM);
            var col = new int[nx * ny];
            for (int x = 0; x < nx; x++)
            {
                int d = 10_000;
                for (int y = 0; y < ny; y++) { d = f[y * nx + x] == 0f ? 0 : Math.Min(10_000, d + 1); col[y * nx + x] = d; }
                d = 10_000;
                for (int y = ny - 1; y >= 0; y--) { d = f[y * nx + x] == 0f ? 0 : Math.Min(10_000, d + 1); col[y * nx + x] = Math.Min(col[y * nx + x], d); }
            }
            var inBand = new bool[nx * ny];
            for (int y = 0; y < ny; y++)
                for (int x = 0; x < nx; x++)
                {
                    bool near = col[y * nx + x] <= R;
                    for (int dx = 1; dx <= R && !near; dx++)
                    {
                        int left = x - dx >= 0 ? col[y * nx + x - dx] : 10_000, right = x + dx < nx ? col[y * nx + x + dx] : 10_000;
                        int c = Math.Min(left, right);
                        near = c <= R && dx * dx + c * c <= R * R;
                    }
                    inBand[y * nx + x] = near;
                }
            return (inBand, nx, ny, false);
        }

        /// <summary>A 3 km sea off a land shore with a 40 m islet far out: whole tiles of land, of water and of both, and a band that only a neighbouring tile's land reaches.</summary>
        private static TerrainWorld SeaWithAnIslet()
        {
            var parsed = TerrainWorldParser.Parse("""{"type":"FeatureCollection","features":[{"type":"Feature","properties":{"kind":"surface","surface":"water","water":"sea","level":0},"geometry":{"type":"Polygon","coordinates":[[[-1500,-1500],[1500,-1500],[1500,900],[37,700],[-1500,900],[-1500,-1500]]]}},{"type":"Feature","properties":{"kind":"surface","surface":"water","water":"river","level":0},"geometry":{"type":"Polygon","coordinates":[[[-1500,1100],[-200,1100],[-200,1130],[-1500,1130],[-1500,1100]]]}}]}""", "islet");
            var islet = TerrainWorldParser.Parse("""{"type":"FeatureCollection","features":[{"type":"Feature","properties":{"kind":"surface","surface":"water","water":"sea","level":0},"geometry":{"type":"Polygon","coordinates":[[[-1500,-1500],[1500,-1500],[1500,900],[37,700],[-1500,900],[-1500,-500],[-300,-500],[-300,-460],[-260,-460],[-260,-500],[-300,-500],[-1500,-501],[-1500,-1500]]]}}]}""", "islet");
            return new TerrainWorld { Name = "islet", BoundsMin = new Vector2(-1500f), BoundsMax = new Vector2(1500f), Surfaces = new[] { islet.Surfaces[0], parsed.Surfaces[1] } };
        }

        /// <summary>
        /// ⭐⭐ <c>CE-5118</c> (Sparse Terrain §20) — the TILED narrow band answers exactly what the dense field answered, on every cell of the field: a sea with an
        /// islet, and the committed terrains with water. 🔴 Red-proof: the apron one tile short ⇒ a cell near another tile's land is missed.
        /// </summary>
        [Theory]
        [InlineData("islet")]
        [InlineData("coast")]
        [InlineData("test-town")]
        [InlineData("vltava-reach")]
        [InlineData("te-osm-bridge")]
        [InlineData("city-battle")]
        [InlineData("sparse-sea-mini")]
        public void CE5118_TheTiledBand_IsTheDenseBand_CellForCell(string terrain)
        {
            TerrainWorld world;
            if (terrain == "islet") world = SeaWithAnIslet();
            else
            {
                var folder = System.IO.Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), terrain);
                var file = System.IO.Directory.GetFiles(folder, "*.world.geojson")[0];
                world = TerrainWorldParser.Parse(System.IO.File.ReadAllText(file), terrain, TerrainAssets.ForFolder(folder));
            }
            var band = ShoreBand.Of(world);
            if (!TerrainWater.Of(world).Any) { Assert.True(band.Empty); return; }
            var (inBand, nx, ny, empty) = DenseBand(world, band.Min, band.Max);
            Assert.Equal(empty, band.Empty);
            if (empty) return;
            int wrong = 0, yes = 0; string first = "";
            for (int y = 0; y < ny; y++)
                for (int x = 0; x < nx; x++)
                {
                    var c = new Vector2(band.Min.X + (x + 0.5f) * ShoreBand.FieldCellM, band.Min.Y + (y + 0.5f) * ShoreBand.FieldCellM);
                    bool was = inBand[y * nx + x];
                    if (was) yes++;
                    if (band.Contains(c) == was) continue;
                    if (wrong++ == 0) first = $"({c.X}, {c.Y}) dense {was}";
                }
            Assert.True(wrong == 0, $"{wrong} of {nx * ny} cells differ, the first {first}");
            Assert.InRange(yes, 1, nx * ny);
            Assert.False(band.Contains(band.Min - new Vector2(1f)));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3824</c> (R3) — EQS, PLACEMENT AND COVER NEVER RETURN A POINT IN THE WATER: each asks the mesh with the man's own mask (no <see cref="NavLayerSelection.WaterModifier"/>) —
        /// the EQS reachability test (<c>NavmeshReachableTest</c>: <c>PathExists</c>), a placement (<c>PlacementSolverSystem</c>: <c>ProjectToNavmesh</c>), cover sampling
        /// (<c>SampleNavmeshPoints</c>) — and none of them gives a point in the river. 🔴 Red-proof: the filter's water test dropped ⇒ each finds the river.
        /// </summary>
        [Fact]
        public void CE3824_EqsPlacementAndCover_NeverReturnAPointInTheWater()
        {
            var (world, nav) = River();
            var water = TerrainWater.Of(world);
            var bank = new Vector3(-30f, 0.5f, 0f); var mid = new Vector3(0.5f, 0.5f, -0.15f);
            Assert.False(nav.PathExists(bank, mid, Man), "EQS: a point in the river is not reachable");
            Assert.True(nav.PathExists(bank, mid, Swimmer), "… it is for a move that may swim (the mesh holds it)");
            foreach (var x in new[] { -10.5f, 0.5f, 10.5f })
                if (nav.ProjectToNavmesh(new Vector3(x, 0.5f, -0.15f), out var placed, (uint)NavLayerMask.Infantry))
                    Assert.False(water.DepthAt(world, new Vector2(placed.X, placed.Y)) > 0f, $"placement put a man in the water at ({placed.X:0.0}, {placed.Y:0.0})");
            Span<Vector3> pts = stackalloc Vector3[64];
            int n = nav.SampleNavmeshPoints(new Vector3(-20f, 0.5f, 0f), 25f, pts, Man);   // round a man on the west bank, 25 m — the river is within reach
            Assert.True(n > 0, "cover sampling finds the banks");
            for (int i = 0; i < n; i++) Assert.False(water.DepthAt(world, new Vector2(pts[i].X, pts[i].Y)) > 0f, $"a cover sample in the water at ({pts[i].X:0.0}, {pts[i].Y:0.0})");
        }
        /// <summary>
        /// ⭐ <c>CE-3824</c> (§4 ③) — THE 600 m CROSSING AGAINST THE A* CAP: a 600 m wide channel (the band's whole width from both banks, 3 m deep) is crossed in ONE search by a move that may
        /// swim, its expansions under <see cref="DotRecastNavmeshProvider.MaxSearchIterations"/> (the number is written out — §4 ③ records it); a move that may not finds no way over.
        /// </summary>
        [Fact]
        public void CE3824_The600mCrossing_IsOneSearch_UnderTheExpansionCap()
        {
            const int N = 451; const float Cell = 2f; var o = new Vector2(-450f);
            var z = new float[N * N];
            for (int r = 0; r < N; r++)
                for (int c = 0; c < N; c++)
                {
                    float x = MathF.Abs(o.X + c * Cell);
                    z[r * N + c] = x < 300f ? (x <= 290f ? -3f : -3f * (300f - x) / 10f) : 0f;
                }
            var parsed = TerrainWorldParser.Parse("""{"type":"FeatureCollection","features":[{"type":"Feature","properties":{"kind":"surface","surface":"water","water":"lake","level":-0.15,"label":"channel 0"},"geometry":{"type":"Polygon","coordinates":[[[-300,-450],[300,-450],[300,450],[-300,450],[-300,-450]]]}}]}""", "channel");
            var world = new TerrainWorld { Name = "channel", BoundsMin = o, BoundsMax = o + new Vector2((N - 1) * Cell), Height = new TerrainHeightGrid(o, Cell, N, N, z), Surfaces = parsed.Surfaces };
            var nav = Assert.IsType<DotRecastNavmeshProvider>(new RecastNavmeshFactory { TileCache = null, Layers = NavLayerMask.Infantry, NavalDraughtM = 0f, ShipDraughtM = 0f }.Build(world));
            Span<NavWaypoint> wp = stackalloc NavWaypoint[128];
            int n = nav.PlanPath(new Vector3(-340f, 1f, 0f), new Vector3(340f, 1f, 0f), wp, Swimmer);
            int expansions = DotRecastNavmeshProvider.LastSearchIterations;
            _out?.WriteLine($"CE-3824 600 m crossing: {expansions} expansions of the {DotRecastNavmeshProvider.MaxSearchIterations} cap, {n} waypoints");
            Assert.True(n >= 2 && Vector2.Distance(new Vector2(wp[n - 1].Position.X, wp[n - 1].Position.Y), new Vector2(340f, 1f)) < 2f, "the swimmer's path reaches the far bank");
            Assert.True(expansions > 0 && expansions < DotRecastNavmeshProvider.MaxSearchIterations, $"{expansions} expansions");
            int dry = nav.PlanPath(new Vector3(-340f, 1f, 0f), new Vector3(340f, 1f, 0f), wp, Man);
            Assert.False(dry >= 2 && Vector2.Distance(new Vector2(wp[dry - 1].Position.X, wp[dry - 1].Position.Y), new Vector2(340f, 1f)) < 2f, "a move that may not swim finds no way over");
        }

        private readonly Xunit.Abstractions.ITestOutputHelper? _out;
        public NavalLayerTests(Xunit.Abstractions.ITestOutputHelper output) => _out = output;

        // ── ⭐⭐ CE-3826 (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §1 R2, §5 S-2) — the SHORE LINKS on the band's steep edges ───────────────────────────────────────

        /// <summary>The <see cref="RiverWithBed"/> river with a QUAY for its east bank: the land east of x 15 stands 1.5 m (1.65 m above the water's level −0.15); the west bank stays gentle (0.15 m).</summary>
        internal static TerrainWorld RiverWithQuay()
        {
            const int N = 401; const float Cell = 1f; var o = new Vector2(-200f);
            var z = new float[N * N];
            for (int r = 0; r < N; r++)
                for (int c = 0; c < N; c++)
                {
                    float x = o.X + c * Cell, y = o.Y + r * Cell, ax = MathF.Abs(x), h = x >= 15f ? 1.5f : 0f;
                    if (y >= -120f && ax < 15f) h = ax <= 8f ? -2f : -2f * (15f - ax) / 7f;
                    z[r * N + c] = h;
                }
            var river = RiverWithBed();
            return new TerrainWorld { Name = "quay", BoundsMin = o, BoundsMax = o + new Vector2((N - 1) * Cell), Height = new TerrainHeightGrid(o, Cell, N, N, z), Surfaces = river.Surfaces };
        }

        private static TerrainWorld? _quay;
        private static DotRecastNavmeshProvider? _quayNav;
        internal static (TerrainWorld World, DotRecastNavmeshProvider Nav) Quay()
        {
            lock (RiverGate)
            {
                _quay ??= RiverWithQuay();
                _quayNav ??= BakeRiver(_quay);
                return (_quay, _quayNav);
            }
        }

        private static bool Crosses(Span<NavWaypoint> wp, int n, bool up)
        {
            for (int i = 0; i + 1 < n; i++)
                if (wp[i].Traversal == TraversalKind.OverSide && (up ? wp[i + 1].Position.Z > wp[i].Position.Z + 1f : wp[i + 1].Position.Z < wp[i].Position.Z - 1f)) return true;
            return false;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3826</c> (R2) — A SWIMMER CLIMBS OUT ONTO A QUAY, AN ORDERED MAN DROPS IN OFF IT, AN UNORDERED MAN USES NEITHER: on the river with a 1.65 m quay for its east bank, a
        /// move that may swim from mid-river to the quay top is planned through a shore link marked <see cref="TraversalKind.OverSide"/> going UP; the reverse goes DOWN one; a move that may not
        /// swim never takes one. 🔴 Red-proofs: no shore links baked ⇒ the swimmer has no way up; the filter opening Shore without the water ⇒ the unordered man drops in.
        /// </summary>
        [Fact]
        public void CE3826_ASwimmerClimbsOutOntoAQuay_AnOrderedManDropsIn_AnUnorderedOneUsesNeither()
        {
            var (_, nav) = Quay();
            Span<NavWaypoint> wp = stackalloc NavWaypoint[128];
            var mid = new Vector3(0.5f, 0.5f, -0.15f); var top = new Vector3(30.5f, 0.5f, 1.5f);
            int n = nav.PlanPath(mid, top, wp, Swimmer);
            Assert.True(n >= 2 && Vector2.Distance(new Vector2(wp[n - 1].Position.X, wp[n - 1].Position.Y), new Vector2(top.X, top.Y)) < 1f, "the swimmer reaches the quay top");
            Assert.True(Crosses(wp, n, up: true), "… by climbing out over a shore link");
            n = nav.PlanPath(top, mid, wp, Swimmer);
            Assert.True(n >= 2 && Vector2.Distance(new Vector2(wp[n - 1].Position.X, wp[n - 1].Position.Y), new Vector2(mid.X, mid.Y)) < 1f, "the ordered man reaches the water");
            Assert.True(Crosses(wp, n, up: false), "… by dropping in off the quay");
            n = nav.PlanPath(top, new Vector3(-30.5f, 0.5f, 0f), wp, Man);
            for (int i = 0; i < n; i++) Assert.NotEqual(TraversalKind.OverSide, wp[i].Traversal);
            Assert.False(n >= 2 && wp[n - 1].Position.X < -29f, "an unordered man finds no way over (the quay cliff runs the map's length)");
        }

        /// <summary>
        /// ⭐ <c>CE-3826</c> (R2) — NO SHORE LINK WHERE THE BANK IS WALKED: the gentle river (banks 0.15 m above the water) and a 1 : 25 beach (0.4 m at its edge) have none; the quay river has them on its steep east edge only, a pair every
        /// <see cref="ShoreLinks.SpacingM"/> (out up, in down). 🔴 Red-proof: the step test dropped ⇒ the gentle banks get links.
        /// </summary>
        [Fact]
        public void CE3826_NoShoreLinks_OnAGentleBank_PairsOnTheQuay()
        {
            Assert.Empty(ShoreLinks.For(River().World));   // ⚠ its islet is inside the polygon (the carved bed's rim): no polygon edge, no link — see design §1a (S-2)
            // a BEACH as coast's: the land 0.4 m over the sea at its edge, rising 1 : 25 inland; the sea's bed 1 : 40 — walked out of, no link
            const int N = 161; var o = new Vector2(-80f); var z = new float[N * N];
            for (int r = 0; r < N; r++) for (int c = 0; c < N; c++) { float x = o.X + c; z[r * N + c] = x < 0f ? x / 40f : 0.4f + x / 25f; }
            var sea = TerrainWorldParser.Parse("{\"type\":\"FeatureCollection\",\"features\":[{\"type\":\"Feature\",\"properties\":{\"kind\":\"surface\",\"surface\":\"water\",\"water\":\"sea\",\"level\":0,\"label\":\"sea 0\"},\"geometry\":{\"type\":\"Polygon\",\"coordinates\":[[[-80,-80],[0,-80],[0,80],[-80,80],[-80,-80]]]}}]}", "beach");
            var beach = new TerrainWorld { Name = "beach", BoundsMin = o, BoundsMax = o + new Vector2(N - 1), Height = new TerrainHeightGrid(o, 1f, N, N, z), Surfaces = sea.Surfaces };
            Assert.Empty(ShoreLinks.For(beach));
            var links = ShoreLinks.For(Quay().World);
            Assert.NotEmpty(links);
            Assert.True(links.Count % 2 == 0, "pairs");
            foreach (var l in links)
            {
                Assert.Equal(NavPolyFlags.Shore, l.Flag);
                Assert.True(l.OneWay);
                Assert.True(MathF.Max(l.X0, l.X1) > 15f, $"a link off the quay edge at x {l.X0:0.0}");
            }
            _out?.WriteLine($"CE-3826 quay river: {links.Count} shore links");
        }

        // ── ⭐⭐ CE-3823 (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §4 ① "where the 3.7 s goes") — the boats' layers: asked for, and reused like the infantry's ──────────

        /// <summary>⭐⭐ <c>CE-3823</c> — A FACTORY ASKED FOR INFANTRY BAKES NO BOAT LAYER: on the river world a factory with <c>Layers = Infantry</c> has no Naval and no Ship mesh and baked no water
        /// layer; the default factory (all four layers, every production host) still bakes both. 🔴 Red-proof: the water loop's <c>Layers</c> test dropped ⇒ the infantry factory bakes boats.</summary>
        [Fact]
        public void CE3823_AFactoryAskedForInfantry_BakesNoBoatLayer()
        {
            var world = TerrainWorldParser.Parse(RiverAndLake);
            var infantry = new RecastNavmeshFactory { TileCache = null, Layers = NavLayerMask.Infantry };
            var nav = Assert.IsType<DotRecastNavmeshProvider>(infantry.Build(world));
            Assert.False(nav.TryGetNavMesh(NavLayerMask.Naval, out _), "no small craft's layer");
            Assert.False(nav.TryGetNavMesh(NavLayerMask.Ship, out _), "no ships' layer");
            Assert.Empty(infantry.LastWaterStats);
            var all = Assert.IsType<DotRecastNavmeshProvider>(new RecastNavmeshFactory { TileCache = null }.Build(world));
            Assert.True(all.TryGetNavMesh(NavLayerMask.Naval, out _) && all.TryGetNavMesh(NavLayerMask.Ship, out _), "the default factory bakes both");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3823</c> — A DIRTY REBUILD RE-BAKES ONLY THE TOUCHED WATER TILES, AND ITS KEYS ARE A FULL BAKE'S: rebuilt with one 10 m dirty rectangle in the lake, the Naval and Ship bakers take
        /// every tile outside its reach by its previous key (<c>Reused</c>), and every layer's tile-key map equals a fresh factory's full bake of the same world. 🔴 Red-proof: the water bakers built
        /// without <c>Previous</c> / <c>Dirty</c> ⇒ nothing reused.
        /// </summary>
        [Fact]
        public void CE3823_ADirtyRebuild_ReBakesOnlyTheTouchedWaterTiles_ItsKeysAFullBakes()
        {
            var world = TerrainWorldParser.Parse(RiverAndLake);
            var cache = new NavTileCache();
            var factory = new RecastNavmeshFactory { TileCache = cache };
            factory.Build(world);
            factory.Build(world, new[] { (new Vector2(10f, 400f), new Vector2(20f, 410f)) });
            foreach (var layer in new[] { NavLayerMask.Naval, NavLayerMask.Ship })
            {
                var st = factory.LastWaterStats[layer];
                _out?.WriteLine($"CE-3823 {layer}: {st.Tiles} tiles, {st.Reused} reused, {st.Baked} baked, {st.FromCache} from the cache");
                Assert.True(st.Reused > 0 && st.Reused >= st.Tiles - 16, $"{layer}: only the touched tiles re-made ({st.Reused} of {st.Tiles} reused)");
            }
            var fresh = new RecastNavmeshFactory { TileCache = new NavTileCache() };
            fresh.Build(world);
            Assert.Equal(fresh.LastKeys.Count, factory.LastKeys.Count);
            foreach (var (k, v) in fresh.LastKeys) Assert.Equal(v, factory.LastKeys[k]);
        }

        // ── ⭐⭐ CE-3829 (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §1 R5, §4 ①) — THE HULL CARVE ──────────────────────────────────────────────────────────

        /// <summary>A landing craft's shell in the river: 16 m long (y), 6 m wide (x), centred at <paramref name="c"/> — the port and starboard walls and the stern; the BOW (north) open,
        /// as a template's shell is (its ramp is an opening, not a piece).</summary>
        private static HullCut[] Lcm(Vector2 c, int hull = 7) => new[]
        {
            Piece(hull, c.X - 3f, c.Y - 8f, c.X - 2.6f, c.Y + 8f),   // port
            Piece(hull, c.X + 2.6f, c.Y - 8f, c.X + 3f, c.Y + 8f),   // starboard
            Piece(hull, c.X - 3f, c.Y - 8f, c.X + 3f, c.Y - 7.6f),   // stern
        };

        private static HullCut Piece(int hull, float x0, float y0, float x1, float y1)
            => new(hull, new[] { new Vector2(x0, y0), new Vector2(x1, y0), new Vector2(x1, y1), new Vector2(x0, y1) }, -3f, 2f);

        private static RecastNavmeshFactory Carver() => new() { TileCache = null, Layers = NavLayerMask.Infantry | NavLayerMask.Vehicle, NavalDraughtM = 0f, ShipDraughtM = 0f };

        // does the path cross a piece (its own box: the mesh keeps him the pad from it, to a cell)?
        private static bool ThroughAPiece(Span<NavWaypoint> wp, int n, HullCut[] pieces, float grow = 0f)
        {
            for (int i = 0; i + 1 < n; i++)
                foreach (var p in pieces)
                {
                    var mn = new Vector2(float.MaxValue); var mx = new Vector2(float.MinValue);
                    foreach (var v in p.Footprint) { mn = Vector2.Min(mn, v); mx = Vector2.Max(mx, v); }
                    if (SegmentHitsBox(new Vector2(wp[i].Position.X, wp[i].Position.Y), new Vector2(wp[i + 1].Position.X, wp[i + 1].Position.Y), mn - new Vector2(grow), mx + new Vector2(grow))) return true;
                }
            return false;
        }

        private static bool SegmentHitsBox(Vector2 a, Vector2 b, Vector2 mn, Vector2 mx)
        {
            float t0 = 0f, t1 = 1f; var d = b - a;
            for (int ax = 0; ax < 2; ax++)
            {
                float o = ax == 0 ? a.X : a.Y, dd = ax == 0 ? d.X : d.Y, lo = ax == 0 ? mn.X : mn.Y, hi = ax == 0 ? mx.X : mx.Y;
                if (MathF.Abs(dd) < 1e-9f) { if (o < lo || o > hi) return false; continue; }
                float ta = (lo - o) / dd, tb = (hi - o) / dd;
                t0 = MathF.Max(t0, MathF.Min(ta, tb)); t1 = MathF.Min(t1, MathF.Max(ta, tb));
                if (t0 > t1) return false;
            }
            return true;
        }

        // every byte a query reads or AddTile writes, of every tile of the infantry mesh
        private static ulong MeshHash(DotRecastNavmeshProvider nav)
        {
            Assert.True(nav.TryGetNavMesh(NavLayerMask.Infantry, out var mesh));
            ulong h = 1469598103934665603UL;
            void Mix(long v) { h ^= (ulong)v; h *= 1099511628211UL; }
            for (int t = 0; t < mesh!.GetMaxTiles(); t++)
            {
                var tile = mesh.GetTile(t);
                if (tile?.data?.header == null) continue;
                var d = tile.data;
                Mix(d.header.x); Mix(d.header.y); Mix(d.header.polyCount); Mix(d.header.vertCount); Mix(d.header.offMeshConCount); Mix(d.header.maxLinkCount);
                Mix(BitConverter.SingleToInt32Bits(d.header.bmin.X)); Mix(BitConverter.SingleToInt32Bits(d.header.bmax.Y));
                foreach (float f in d.verts) Mix(BitConverter.SingleToInt32Bits(f));
                foreach (var p in d.polys) { Mix(p.firstLink); Mix(p.flags); Mix(p.areaAndtype); Mix(p.vertCount); foreach (int v in p.verts) Mix(v); foreach (int v in p.neis) Mix(v); }
                if (d.offMeshCons != null) foreach (var c in d.offMeshCons) { Mix(c.poly); Mix(c.flags); Mix(c.side); Mix(c.userId); Mix(BitConverter.SingleToInt32Bits(c.rad)); }
                if (d.offMeshCons != null) foreach (var c in d.offMeshCons) foreach (var q in c.pos) { Mix(BitConverter.SingleToInt32Bits(q.X)); Mix(BitConverter.SingleToInt32Bits(q.Y)); Mix(BitConverter.SingleToInt32Bits(q.Z)); }
                if (tile.links != null) foreach (var l in tile.links) if (l != null) { Mix(l.refs); Mix(l.next); Mix(l.edge); Mix(l.side); }
            }
            return h;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3829</c> (R5) — A SWIMMER GOES ROUND A CARVED LANDING CRAFT TO ITS RAMP, AND ABOARD: behind the stern, sent into the craft's well (in by the open bow), he is planned
        /// straight through the stern on the uncut mesh; on the carved one his path crosses no piece and ends in the well. Sent to a point ON the starboard wall (a ladder), the query boards
        /// THAT hull (its cut opens for it alone) and arrives, still never through the stern or the port wall. The carve touches only the infantry layer (the vehicle mesh is the same object).
        /// 🔴 Red-proofs: the hull volumes not handed to the bake ⇒ straight through; the boarding probe dropped from the provider ⇒ the wall goal unreachable.
        /// </summary>
        [Fact]
        public void CE3829_ASwimmerGoesRoundACarvedLcm_ToItsRamp_AndAboard()
        {
            var (world, nav) = River();
            var lcm = Lcm(new Vector2(0f, 100f));
            var from = new Vector3(0f, 85f, -0.15f); var well = new Vector3(0f, 100f, -0.15f);
            Span<NavWaypoint> wp = stackalloc NavWaypoint[64];
            int n0 = nav.PlanPath(from, well, wp, Swimmer);
            Assert.True(n0 >= 2 && ThroughAPiece(wp, n0, lcm), "uncut, he is planned through the stern");

            var carved = Assert.IsType<DotRecastNavmeshProvider>(Carver().Carve(nav, world, lcm, Array.Empty<HullCut>(), out var st));
            _out?.WriteLine($"CE-3829 river: rebaked {st.TilesRebaked}, copied {st.TilesCopied}, {st.TotalMs} ms; hull polys {carved.HullPolyCount(NavLayerMask.Infantry)}");
            Assert.True(carved.HullPolyCount(NavLayerMask.Infantry) > 0, "the pieces are hull polygons");
            int n = carved.PlanPath(from, well, wp, Swimmer);
            Assert.True(n >= 2, "a way into the well");
            Assert.False(ThroughAPiece(wp, n, lcm), "round the hull, in by the open bow — never through a wall");
            Assert.True(Vector2.Distance(new Vector2(wp[n - 1].Position.X, wp[n - 1].Position.Y), new Vector2(well.X, well.Y)) < 1f, "he arrives in the well");
            float north = float.MinValue; for (int i = 0; i < n; i++) north = MathF.Max(north, wp[i].Position.Y);
            Assert.True(north > 107.5f, $"by the bow (furthest north {north:0.0})");

            var ladder = new Vector3(2.8f, 100f, -0.15f);
            int nl = carved.PlanPath(from, ladder, wp, Swimmer);
            Assert.True(nl >= 2 && Vector2.Distance(new Vector2(wp[nl - 1].Position.X, wp[nl - 1].Position.Y), new Vector2(ladder.X, ladder.Y)) < 0.2f,
                "a goal ON the hull is reached itself (the query boards it) — not the water beside it");
            Assert.False(ThroughAPiece(wp, nl, new[] { lcm[0], lcm[2] }), "… never through the stern or the far wall");

            Assert.True(nav.TryGetNavMesh(NavLayerMask.Vehicle, out var vBefore));
            Assert.True(carved.TryGetNavMesh(NavLayerMask.Vehicle, out var vAfter));
            Assert.Same(vBefore, vAfter);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3829</c> (R5) — THE CARVE FOLLOWS A SLOW SHIP, ITS OLD CUT RELEASED: carved at y 100, then carved again at y −40 from that carve (the old pieces as <c>previous</c>): the old stern
        /// is swimming water again, the new stern a hull. 🔴 Red-proof: the previous pieces left out of the touched tiles ⇒ the old stern stays cut.
        /// </summary>
        [Fact]
        public void CE3829_TheCarveFollowsASlowShip_ItsOldCutReleased()
        {
            var (world, nav) = River();
            var carver = Carver();
            var at100 = Lcm(new Vector2(0f, 100f)); var atM40 = Lcm(new Vector2(0f, -40f));   // 140 m apart: beyond every tile the new cut re-bakes
            var first = Assert.IsType<DotRecastNavmeshProvider>(carver.Carve(nav, world, at100, Array.Empty<HullCut>(), out _));
            var second = Assert.IsType<DotRecastNavmeshProvider>(carver.Carve(first, world, atM40, at100, out _));
            var oldStern = new Vector3(0f, 92.2f, -0.15f); var newStern = new Vector3(0f, -47.8f, -0.15f);
            Assert.Equal(NavDoorways.HullArea, AreaAt(first, oldStern));
            Assert.Equal(NavDoorways.SwimArea, AreaAt(second, oldStern));
            Assert.Equal(NavDoorways.HullArea, AreaAt(second, newStern));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3829</c> (§4 ①, R-218) — THE OLD SNAPSHOT IS UNCHANGED BY A CARVE: every byte of the base provider's infantry mesh (vertices, polygons and their <c>firstLink</c>, off-mesh
        /// ends, links) is the same after two carves copied their tiles from it, and it still answers as before. 🔴 Red-proof: an untouched tile added to the new mesh AS IS (not copied) ⇒
        /// the second mesh's <c>AddTile</c> rewrites the base's polygons ⇒ red.
        /// </summary>
        [Fact]
        public void CE3829_TheOldSnapshot_IsUnchangedByACarve()
        {
            var world = RiverWithBed();
            var nav = BakeRiver(world);
            ulong before = MeshHash(nav);
            var carver = Carver();
            var first = Assert.IsType<DotRecastNavmeshProvider>(carver.Carve(nav, world, Lcm(new Vector2(0f, 100f)), Array.Empty<HullCut>(), out _));
            carver.Carve(first, world, Lcm(new Vector2(0f, 60f)), Lcm(new Vector2(0f, 100f)), out _);
            Assert.Equal(before, MeshHash(nav));
            Assert.Equal(NavDoorways.SwimArea, AreaAt(nav, new Vector3(0f, 92.2f, -0.15f)));   // the base still answers as it did
            // ⭐⭐ CE-3830 — STRUCTURAL: the new mesh holds NO object Detour writes that the base holds — no DtMeshData, header, DtPoly, vertex array or off-mesh connection array
            //   (AddTile's ConnectIntLinks sets every firstLink to −1 and rebuilds it link by link, so a shared tile would be torn for a query reading the base meanwhile, whatever
            //   its final values); the detail mesh and the BV tree (read-only to Detour) are the only references the two meshes share
            Assert.True(nav.TryGetNavMesh(NavLayerMask.Infantry, out var baseMesh)); Assert.True(first.TryGetNavMesh(NavLayerMask.Infantry, out var newMesh));
            var writable = new System.Collections.Generic.HashSet<object>(ReferenceEqualityComparer.Instance);
            var readOnly = new System.Collections.Generic.HashSet<object>(ReferenceEqualityComparer.Instance);
            for (int t = 0; t < baseMesh!.GetMaxTiles(); t++)
                if (baseMesh.GetTile(t)?.data is { header: not null } d)
                {
                    writable.Add(d); writable.Add(d.header); writable.Add(d.verts); if (d.offMeshCons != null) { writable.Add(d.offMeshCons); foreach (var c in d.offMeshCons) writable.Add(c); }
                    foreach (var p in d.polys) { writable.Add(p); writable.Add(p.verts); writable.Add(p.neis); }
                    if (d.detailMeshes != null) readOnly.Add(d.detailMeshes);
                    if (d.bvTree != null) readOnly.Add(d.bvTree);
                }
            int shared = 0, sharedReadOnly = 0;
            for (int t = 0; t < newMesh!.GetMaxTiles(); t++)
                if (newMesh.GetTile(t)?.data is { header: not null } d)
                {
                    if (writable.Contains(d) || writable.Contains(d.header) || writable.Contains(d.verts) || (d.offMeshCons != null && writable.Contains(d.offMeshCons))) shared++;
                    if (d.offMeshCons != null) foreach (var c in d.offMeshCons) if (writable.Contains(c)) shared++;
                    foreach (var p in d.polys) if (writable.Contains(p) || writable.Contains(p.verts) || writable.Contains(p.neis)) shared++;
                    if (d.detailMeshes != null && readOnly.Contains(d.detailMeshes)) sharedReadOnly++;
                }
            Assert.Equal(0, shared);
            Assert.True(sharedReadOnly > 0, "the untouched tiles' detail meshes are shared (read-only), so the copy is the cheap one");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3829</c> (R5, §9 T4) — TWO NODES CUT ALIKE: two nodes' own bakes of the same world, carved with the same pieces, hold byte-identical infantry meshes (the copy keeps every
        /// tile in its order, the re-baked tiles come from the same inputs, the pieces are marked in an order of their geometry, never of a node-local id). 🔴 Red-proof: the hull volumes
        /// marked in the order of their hull id with two hulls numbered differently per node ⇒ a different mesh.
        /// </summary>
        [Fact]
        public void CE3829_TwoNodes_CutAlike()
        {
            var world = RiverWithBed();
            var a = Carver().Carve(BakeRiver(world), world, [.. Lcm(new Vector2(0f, 100f), hull: 3), .. Lcm(new Vector2(0f, 60f), hull: 9)], Array.Empty<HullCut>(), out _);
            var b = Carver().Carve(BakeRiver(world), world, [.. Lcm(new Vector2(0f, 100f), hull: 41), .. Lcm(new Vector2(0f, 60f), hull: 12)], Array.Empty<HullCut>(), out _);
            Assert.Equal(MeshHash(Assert.IsType<DotRecastNavmeshProvider>(a)), MeshHash(Assert.IsType<DotRecastNavmeshProvider>(b)));
        }

        /// <summary>
        /// ⭐ <c>CE-5096</c> (sparse terrain B5 ②, §11.2 neighbours) — a world with an OUTER ground: its two meshes are versioned and re-baked apart (a dirty
        /// rebuild keeps the outer mesh, a full one bakes it again; either mesh replaced moves the version) and a hull carve cuts the fine mesh and keeps the outer.
        /// 🔴 Red-proofs: the outer baked on every dirty rebuild; the version of the fine mesh alone; the carve refusing the domain provider.
        /// </summary>
        [Fact]
        public void CE5096_TheFineAndTheOuterMesh_AreRebakedAndCarvedApart()
        {
            var world = RiverWithBed();
            world.AttachOuter(new OuterGround(new TerrainHeightGrid(new Vector2(-1200f), 20f, 121, 121, new float[121 * 121])));
            var factory = new RecastNavmeshFactory { TileCache = new NavTileCache(), Layers = NavLayerMask.Infantry | NavLayerMask.Vehicle, NavalDraughtM = 0f, ShipDraughtM = 0f };
            var nav = Assert.IsType<DomainNavmeshProvider>(factory.Build(world));
            Assert.True(nav.Outer!.TryGetNavMesh(NavLayerMask.Infantry, out var coarse));

            var dirtied = Assert.IsType<DomainNavmeshProvider>(factory.Build(world, new[] { (new Vector2(-10f), new Vector2(10f)) }));
            Assert.True(dirtied.Outer!.TryGetNavMesh(NavLayerMask.Infantry, out var kept));
            Assert.Same(coarse, kept);
            var full = Assert.IsType<DomainNavmeshProvider>(factory.Build(world));
            Assert.True(full.Outer!.TryGetNavMesh(NavLayerMask.Infantry, out var again));
            Assert.NotSame(coarse, again);
            Assert.NotEmpty(factory.LastOuterKeys);

            uint v0 = nav.QueryVersion();
            Assert.True(factory.Rebake(nav.Fine!, world));
            uint v1 = nav.QueryVersion();
            Assert.NotEqual(v0, v1);
            nav.Outer.Rebake(new System.Collections.Generic.Dictionary<NavLayerMask, DotRecast.Detour.DtNavMesh> { [NavLayerMask.Infantry] = coarse! });
            Assert.NotEqual(v1, nav.QueryVersion());

            // ⭐ the routing adds no allocation: a warm path, batch of costs and projection out on the outer and in the inset (R-2084)
            var far = new Vector3(600f, 600f, 0f); var farther = new Vector3(900f, 700f, 0f); var near = new Vector3(60f, 0f, 0f); var nearer = new Vector3(100f, 40f, 0f);
            var path = new NavWaypoint[64]; var to = new[] { farther, near }; var costs = new float[2];
            Assert.True(full.PlanPath(far, farther, path) > 0 && full.PlanPath(near, nearer, path) > 0, "both meshes answer");
            void Ask() { full.PlanPath(far, farther, path); full.PlanPath(near, nearer, path); full.PathCosts(far, to, costs, 2000f, 0xFFFFFFFF, null); full.ProjectToNavmesh(far, out _); full.IsWalkable(near); }
            Ask(); Ask();
            long b0 = GC.GetAllocatedBytesForCurrentThread();
            Ask();
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - b0);

            var carved = Assert.IsType<DomainNavmeshProvider>(factory.Carve(full, world, Lcm(new Vector2(0f, 100f)), Array.Empty<HullCut>(), out var st));
            Assert.True(st.TilesRebaked > 0 && carved.Fine!.HullPolyCount(NavLayerMask.Infantry) > 0, "the fine mesh is cut");
            Assert.Same(full.Outer, carved.Outer);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3829</c> (R-2084) — A CARVED MESH PLANS WITH NO ALLOCATION: on a query thread, a warm swimmer's path round the hull and a boarding one (a goal on its wall) allocate 0 B.
        /// 🔴 Red-proof: the boarding filter made per query (a fresh working copy) ⇒ bytes allocated.
        /// </summary>
        [Fact]
        public void CE3829_ACarvedMesh_PlansWithNoAllocation()
        {
            var (world, nav) = River();
            var carved = Carver().Carve(nav, world, Lcm(new Vector2(0f, 100f)), Array.Empty<HullCut>(), out _)!;
            var from = new Vector3(0f, 85f, -0.15f); var well = new Vector3(0f, 100f, -0.15f); var ladder = new Vector3(2.8f, 100f, -0.15f);
            var wp = new NavWaypoint[64];
            carved.PlanPath(from, well, wp, Swimmer); carved.PlanPath(from, ladder, wp, Swimmer);   // warm
            long b0 = GC.GetAllocatedBytesForCurrentThread();
            carved.PlanPath(from, well, wp, Swimmer); carved.PlanPath(from, ladder, wp, Swimmer);
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - b0);
        }

        /// <summary>
        /// ⭐ <c>CE-3829</c> (R5) — THE CARVE TOUCHES ONLY THE NAVMESH: the terrain world it reads (sight, cover and the drawn ground are built from it) holds the same pieces after a carve,
        /// and the cover built from it is the same. 🔴 Red-proof: the carve laying its pieces into the world (as the obstacle pipeline's prisms) ⇒ red.
        /// </summary>
        [Fact]
        public void CE3829_TheCarve_TouchesOnlyTheNavmesh_SightAndCoverUnchanged()
        {
            var world = RiverWithBed();
            var nav = BakeRiver(world);
            var prisms = world.Prisms; int coverBefore = Fdp.Toolkit.Spatial.Eqs.TerrainCoverProvider.Build(world).Points.Count;
            Carver().Carve(nav, world, Lcm(new Vector2(0f, 100f)), Array.Empty<HullCut>(), out _);
            Assert.Same(prisms, world.Prisms);
            Assert.Equal(coverBefore, Fdp.Toolkit.Spatial.Eqs.TerrainCoverProvider.Build(world).Points.Count);
        }
}
}
