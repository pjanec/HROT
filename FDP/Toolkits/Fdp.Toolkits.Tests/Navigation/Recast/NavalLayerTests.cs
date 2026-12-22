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
            var nav = Assert.IsType<DotRecastNavmeshProvider>(new RecastNavmeshFactory { TileCache = null, Layers = NavLayerMask.Naval }.Build(TerrainWorldParser.Parse(RiverAndLake)));
            uint small = (uint)NavLayerMask.Naval, ship = (uint)NavLayerMask.Ship;
            Assert.True(nav.IsWalkable(new Vector3(15, 150, 2), small), "the 2 m river carries the small craft");
            Assert.False(nav.IsWalkable(new Vector3(15, 150, 2), ship), "the 2 m river carries no ship");
            Assert.True(nav.IsWalkable(new Vector3(15, 400, 5), ship), "the 5 m lake carries a ship");
            Assert.True(nav.IsWalkable(new Vector3(15, 400, 5), small), "… and a small craft");
            Assert.Equal(NavLayerMask.Naval, NavalClasses.LayerFor(1.45f));
            Assert.Equal(NavLayerMask.Naval, NavalClasses.LayerFor(0.4f));
            Assert.Equal(NavLayerMask.Ship, NavalClasses.LayerFor(3f));
        }
    }
}
