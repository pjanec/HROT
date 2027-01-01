using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Navigation.Recast;
using Xunit;

namespace Fdp.Toolkit.Terrain.Tests
{
    /// <summary>
    /// ⭐ <c>CE-13303</c> (Living City S1, R-4453; 📄 docs/designs/city-life/DESIGN_Living_Town.md §1, §2, §4) — the S1 building templates (written by
    /// <c>scripts/gen-living-city-buildings.py</c>) expand on flat ground, their Garage doors are D-6 doors, and the VEHICLE navmesh covers the car park's deck
    /// (up the ramp) and every bay floor; the <c>underground-garage</c> ground feature buries its deck and a vehicle drives down its ramp.
    /// </summary>
    public sealed class LivingCityTemplatesTests
    {
        private readonly Xunit.Abstractions.ITestOutputHelper _out;
        public LivingCityTemplatesTests(Xunit.Abstractions.ITestOutputHelper output) => _out = output;

        private const float At = 10f;   // every template's south-west corner in the flat test world

        private static TerrainWorld Place(string template)
        {
            string doc = "{ \"type\": \"FeatureCollection\", \"hrot\": { \"schemaVersion\": 1, \"bounds\": [0, 0, 70, 70], \"groundZ\": 0 }, \"features\": [" +
                         "{ \"type\": \"Feature\", \"properties\": { \"kind\": \"building\", \"label\": \"b\", \"template\": \"" + template + "\" }, " +
                         "\"geometry\": { \"type\": \"Point\", \"coordinates\": [" + At.ToString(CultureInfo.InvariantCulture) + ", " + At.ToString(CultureInfo.InvariantCulture) + "] } } ] }";
            return TerrainWorldParser.Parse(doc, "lc", BuriedTestWorld.Assets());
        }

        private static DotRecastNavmeshProvider Vehicle(TerrainWorld w)
            => Assert.IsType<DotRecastNavmeshProvider>(new RecastNavmeshFactory { Layers = NavLayerMask.Vehicle, TileCache = null }.Build(w));

        private static readonly uint VehicleMask = (uint)NavLayerMask.Vehicle;

        /// <summary>A COMPLETE vehicle route whose last point is at <paramref name="to"/>'s height — ⛔ a path cost alone is vacuous: the goal is snapped up to 4 m
        /// vertically, so a deck with no mesh would be "reached" on the ground above or below it.</summary>
        private static void DrivesTo(DotRecastNavmeshProvider nav, Vector3 from, Vector3 to, float maxCost, string what)
        {
            float cost = nav.PathCost(from, to, VehicleMask);
            Assert.True(cost < maxCost, $"{what}: cost {cost}");
            var path = new NavWaypoint[256];
            int n = nav.PlanPath(from, to, path, VehicleMask);
            var end = path[n - 1].Position;
            Assert.True(Vector3.Distance(end, to) < 1.5f, $"{what}: the route ends at {end}, not at {to}");
        }

        private static IEnumerable<(TerrainDoorDef Door, TerrainOpening Opening)> Garages(TerrainWorld w)
            => w.Doors.Where(d => w.Panels[d.Panel].Openings[d.Opening].DoorKind == TerrainDoorKind.Garage).Select(d => (d, w.Panels[d.Panel].Openings[d.Opening]));

        /// <summary>Each of the seven expands on flat ground and each Garage door is D-6's: 4.8 m wide, a head of at least 2.4 m. 🔴 Red-proof: a template with no Garage door.</summary>
        [Theory]
        [InlineData("car-park", 0)]
        [InlineData("house-garage", 1)]
        [InlineData("hospital", 1)]
        [InlineData("fire-station", 2)]
        [InlineData("police-station", 1)]
        [InlineData("news-station", 1)]
        [InlineData("taxi-station", 1)]
        [InlineData("underground-garage", 0)]
        public void CE13303_EveryTemplate_Expands_AndItsGarageDoorsAreD6(string template, int garages)
        {
            var w = Place(template);
            Assert.NotEmpty(w.Panels);
            var found = Garages(w).ToList();
            Assert.Equal(garages, found.Count);
            foreach (var (_, o) in found)
            {
                Assert.Equal(4.8f, o.Width, 3);
                Assert.True(o.HeadZ - o.SillZ >= 2.4f - 1e-3f, $"head {o.HeadZ - o.SillZ}");
            }
        }

        /// <summary>A vehicle drives from outside the car park's south gap onto deck 1, up the ramp. 🔴 Red-proof: no vehicle ramp.</summary>
        [Fact]
        public void CE13303_AVehicle_DrivesUpTheCarPark()
        {
            var w = Place("car-park");
            var nav = Vehicle(w);
            var from = new Vector3(At + 7f, At - 5f, 0f);
            var to = new Vector3(At + 16f, At + 20f, 3f);
            DrivesTo(nav, from, to, 200f, "a vehicle route from the street to deck 1");
        }

        /// <summary>Every bay's floor is on the vehicle mesh (a route INTO it through the closed door is behaviors' CE-13292). 🔴 Red-proof: no vehicle layer.</summary>
        [Theory]
        [InlineData("house-garage")]
        [InlineData("hospital")]
        [InlineData("fire-station")]
        [InlineData("police-station")]
        [InlineData("news-station")]
        [InlineData("taxi-station")]
        public void CE13303_EveryBayFloor_IsOnTheVehicleMesh(string template)
        {
            var w = Place(template);
            var nav = Vehicle(w);
            var doors = Garages(w).Select(g => g.Door).ToList();
            Assert.NotEmpty(doors);
            foreach (var d in doors)
            {
                var bay = new Vector3(d.Center.X, d.Center.Y + 4f, 0f);   // every Garage door is in the south wall
                Assert.True(nav.ProjectNear(bay, 0.3f, out var snapped, VehicleMask), $"{template}: no vehicle mesh at ({bay.X}, {bay.Y})");
                Assert.True(Vector2.Distance(new Vector2(snapped.X, snapped.Y), new Vector2(bay.X, bay.Y)) <= 0.3f && MathF.Abs(snapped.Z) <= 0.3f, $"{template}: snapped to {snapped}");
            }
        }

        private static (TerrainWorld Merged, TerrainWorld Flat) UndergroundGarage(float heading)
        {
            int n = 101; var h = new float[n * n];
            var flat = new TerrainWorld { Name = "ug", BoundsMin = new Vector2(-50f), BoundsMax = new Vector2(50f), Height = new TerrainHeightGrid(new Vector2(-50f), 1f, n, n, h) };
            var assets = BuriedTestWorld.Assets();
            var parts = FeatureExpander.OfKind(TerrainFeature.Ground, "ug", FeatureExpander.UndergroundGarageTemplate, heading, 0f, 1, Vector2.Zero, new[] { Vector2.Zero }, flat, assets, Array.Empty<string?>());
            string doc = OverlayExpansion.WorldDocument(flat, parts).ToJsonString();
            var overlay = TerrainWorldParser.Parse(doc, flat.Name, assets, flat);
            overlay.AttachOverlayJson(doc);
            return (TerrainWorldMerge.Merge(flat, overlay), flat);
        }

        /// <summary>⭐ <c>CE-13445</c> Q5 — the open lots are FOUND from the map: living-town's <c>amenity=parking</c> surfaces across the road from shop-b are two lots of 4 bays, each wholly in it, nose
        /// in from the aisle; a deeper lot gets a second row facing the other way across the same aisle. 🔴 Red-proofs (compiling): the tag not read ⇒ no lot · the inside test dropped ⇒ a bay sticking out.</summary>
        [Fact]
        public void CE13445_AnOsmParkingSurface_IsAnOpenLot_WithItsBaysDerived()
        {
            string root = Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!;
            string def = Path.Combine(root, "assets", "terrain", "living-town", "terrain.json");
            var w = TerrainFolderWorld.ReadWorld(def, TerrainFolderWorld.ReadDefinition(def), "living-town")!;
            Assert.Equal(new[] { "Shop lot", "Corner lot" }, OpenLots.Of(w).Select(l => l.Label).ToArray());   // ⭐ two: a full one sends a car on to the next (pl-lot-full ⑥)
            Assert.Equal(4, OpenLots.Of(w)[1].Bays.Length);
            var lot = OpenLots.Of(w)[0];
            Assert.Equal(4, lot.Bays.Length);
            var poly = w.Surfaces[lot.Surface].Polygon;
            foreach (var b in lot.Bays)
            {
                Assert.True(PolygonMath.Contains(poly, b.Centre));
                Assert.True(PolygonMath.Contains(poly, b.Approach), $"the approach {b.Approach} is in the lot's aisle");
                Assert.Equal(OpenLots.BayDepth * 0.5f + OpenLots.AisleWidth * 0.5f, Vector2.Distance(b.Centre, b.Approach), 3);
                Assert.True(Vector2.Dot(b.Centre - b.Approach, b.Axis) > 0f, "nose in: the axis points from the aisle into the bay");
            }
            Assert.Same(OpenLots.Of(w), OpenLots.Of(w));   // derived once per world

            var deep = new[] { new Vector2(0, 0), new Vector2(20, 0), new Vector2(20, 16), new Vector2(0, 16) };   // bay 5 · aisle 6 · bay 5
            var bays = OpenLots.BaysOf(deep);
            Assert.Equal(16, bays.Length);
            Assert.Equal(8, bays.Count(b => b.Axis.Y < 0f));
            Assert.Equal(8, bays.Count(b => b.Axis.Y > 0f));
            Assert.All(bays, b => Assert.Equal(8f, b.Approach.Y, 3));   // both rows come in from the one aisle
        }

        /// <summary>⭐ <c>CE-13445</c> G2 — a trip to the underground garage's deck ends at its ramp's GROUND foot (the ramp is its own building, the shaft), not at the road nearest the deck.
        /// 🔴 Red-proof (compiling): the other-building fallback dropped ⇒ the deck itself.</summary>
        [Fact]
        public void CE13445_ATripToTheUndergroundDeck_EndsAtItsRampFoot()
        {
            var (w, _) = UndergroundGarage(90f);   // the entrance to the east: the ramp's top past x 33.7
            var foot = Fdp.Toolkit.Spatial.Eqs.VehicleEntrances.Of(w, new Vector3(0f, 0f, -4f));
            Assert.True(MathF.Abs(foot.Z - w.GroundHeightAt(foot.X, foot.Y)) < Fdp.Toolkit.Spatial.Eqs.VehicleEntrances.FootToleranceM, $"on the ground: {foot}");
            Assert.InRange(foot.X, 28f, 40f);
        }

        /// <summary>The <c>underground-garage</c> feature: a buried deck (and its open ramp shaft) under untouched ground, and a vehicle route from the ground at the ramp's top
        /// down to the deck. 🔴 Red-proofs: no vehicle ramp; the shaft not open.</summary>
        [Fact]
        public void CE13303_TheUndergroundGarage_AVehicleDrivesDownItsRamp()
        {
            var (w, flat) = UndergroundGarage(90f);   // the entrance to the east
            var deck = Assert.Single(w.Buried, v => v.Label == "ug/garage");
            Assert.Equal(-4f, deck.FloorZ, 2);
            Assert.Single(w.Buried, v => v.Label == "ug/ramp");
            Assert.Equal(2, w.Buried.Count);
            Assert.Equal(0f, w.GroundHeightAt(0f, 0f), 3);   // the ground over the deck: untouched
            var nav = Vehicle(w);
            var top = new Vector3(40f, 0f, 0f);              // past the ramp's top (10 + 1 + 22.7 = 33.7)
            DrivesTo(nav, top, new Vector3(0f, 0f, deck.FloorZ), 120f, "a vehicle route down into the underground garage");
        }

        /// <summary>⭐ <c>CE-13302</c> (§3, D-14) — the <c>living-town</c> terrain loads as a node loads it (world + every navmesh layer) in seconds, and a vehicle drives from
        /// the square to the apron 8 m in front of every station's bay. 🔴 Red-proof: the stations' placements moved off the streets / no vehicle layer.</summary>
        [Fact]
        public void CE13302_LivingTown_Loads_AndAVehicleReachesEveryStationsApron()
        {
            string root = Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!;
            string def = Path.Combine(root, "assets", "terrain", "living-town", "terrain.json");
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var w = TerrainFolderWorld.ReadWorld(def, TerrainFolderWorld.ReadDefinition(def), "living-town")!;
            double read = sw.Elapsed.TotalSeconds;
            var all = new RecastNavmeshFactory { TileCache = null }.Build(w);
            double load = sw.Elapsed.TotalSeconds;
            Assert.NotNull(all);
            _out.WriteLine(string.Create(CultureInfo.InvariantCulture, $"living-town: world read {read:0.00} s, with every navmesh layer {load:0.00} s"));
            Assert.True(load < 30, $"living-town loads in {load} s");

            var nav = Assert.IsType<DotRecastNavmeshProvider>(all);
            var square = new Vector3(150f, 150f, 0f);
            foreach (var station in new[] { "hospital", "fire-station", "police-station", "news-station" })
            {
                var bays = w.Doors.Where(d => w.Panels[d.Panel].Openings[d.Opening].DoorKind == TerrainDoorKind.Garage && d.Key.Contains("/" + station + "/", StringComparison.Ordinal)).ToList();
                Assert.NotEmpty(bays);
                foreach (var bay in bays)
                    DrivesTo(nav, square, new Vector3(bay.Center.X, bay.Center.Y - 8f, 0f), 400f, $"a vehicle route from the square to {station}'s apron");
            }
        }
    }
}
