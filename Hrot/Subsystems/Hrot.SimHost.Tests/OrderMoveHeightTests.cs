using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Terrain;
using Hrot.AI.Behaviors.Brains;
using Hrot.AI.Behaviors.Orders;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-3710</c> (📄 docs/DESIGN_World_Query_Seam.md WQ-H — "a destination is a 3-D point from its source") — an ORDER's move keeps the order's
    /// HEIGHT: a man in the underground post's hut ordered into the room under it goes down to that room, not to the ground over it (📐 ug-underground-post:
    /// the move dropped z, the motion side put him on the surface nearest his own level, and he walked out of the door). z = 0 stays the order layer's
    /// "height not given" (CE-3713): the 2-D destination on the surface nearest the mover, exactly as before.
    /// </summary>
    public sealed class OrderMoveHeightTests
    {
        /// <summary>Flat ground at 0 and a DECK 5 m up over x 0…10, y 0…10 — two surfaces at (5, 5).</summary>
        private const string DeckOverGround = """
            {"type":"FeatureCollection","features":[{"type":"Feature","properties":{"kind":"slab","material":"concrete","label":"deck"},
             "geometry":{"type":"Polygon","coordinates":[[[0,0,5],[10,0,5],[10,10,5],[0,10,5],[0,0,5]]]}}]}
            """;

        private static EntityRepository WorldWithDeck()
        {
            var repo = new EntityRepository();
            repo.RegisterManagedComponent<TerrainWorld>();
            repo.SetSingletonManaged(TerrainWorldParser.Parse(DeckOverGround));
            repo.RegisterComponent<LocomotionChannel>();
            return repo;
        }

        private static unsafe MoveToParams Issued(EntityRepository repo, Entity e)
        {
            var ch = repo.GetComponent<LocomotionChannel>(e);
            return *(MoveToParams*)ch.Params;
        }

        private static bool OnSurface(MoveToParams p) => (p.Flags & NavigationConstants.FlagDestinationOnSurface) != 0;

        /// <summary>⭐ the resolver keeps the order's z (it used to copy x, y only). 🔴 Red-proof: <c>Z = at.Z</c> dropped ⇒ 0.</summary>
        [Fact]
        public void CE3710_TheOrdersResolver_KeepsItsHeight()
        {
            var order = new MoveOrder { Location = new Vector3(628f, 60f, -3.8f), Speed = 2f };
            var block = ClassMoveOrders.From(in order, new EntityRepository());
            Assert.Equal(628f, block.X); Assert.Equal(60f, block.Y); Assert.Equal(-3.8f, block.Z);
        }

        /// <summary>⭐ a GIVEN height picks the surface nearest it where surfaces stack — the deck for 4.8, the ground for 0.4 — and goes as a real 3-D point;
        /// z = 0 stays a 2-D destination for the motion side. 🔴 Red-proof: the order resolved on the surface (the old rule) ⇒ the deck order is flagged 2-D.</summary>
        [Theory]
        [InlineData(4.8f, 5f, false)]
        [InlineData(0.4f, 0f, false)]
        [InlineData(0f, 0f, false)]                         // ⭐ CE-3713 (R-3150) — 0 is a REAL height: the ground, as a 3-D point
        [InlineData(WorldPoint.HeightNotGiven, 0f, true)]   // ⭐ CE-3713 — the sentinel is "not given": 2-D, on the surface nearest the mover
        public void CE3710_AGivenHeight_PicksTheSurfaceNearestIt_ZeroStays2D(float orderZ, float expectedZ, bool onSurface)
        {
            var repo = WorldWithDeck();
            var (dest, flag) = CgfNodes.OrderDestination(repo, 5f, 5f, orderZ);
            Assert.Equal(onSurface, flag);
            Assert.Equal(expectedZ, dest.Z, 2);
        }

        /// <summary>⭐ the order move ISSUES that: the channel's destination carries the surface's height and no 2-D flag; a z = 0 order issues the 2-D flag as
        /// before; and the blueprint MoveTo node is unchanged (2-D). 🔴 Red-proof: <c>OrderDestination</c> always 2-D (the old rule) ⇒ the deck order is flagged 2-D at height 0.</summary>
        [Fact]
        public void CE3710_TheOrderMove_IssuesTheHeight_TheBlueprintMoveToStays2D()
        {
            var repo = WorldWithDeck();
            var e = repo.CreateEntity();
            repo.AddComponent(e, new LocomotionChannel());
            var deck = new CgfNodes.OrderMoveParams { X = 5f, Y = 5f, Z = 4.8f, Speed = 2f, ArrivalRadius = 0.5f };
            Assert.Equal(Fbt.NodeStatus.Running, CgfNodes.Action_WriteOrderMoveToChannel(ref deck, e, repo));
            var issued = Issued(repo, e);
            Assert.False(OnSurface(issued));
            Assert.Equal(5f, issued.Destination.Z, 2);

            var e2 = repo.CreateEntity();
            repo.AddComponent(e2, new LocomotionChannel());
            var flat = new CgfNodes.OrderMoveParams { X = 5f, Y = 5f, Z = WorldPoint.HeightNotGiven, Speed = 2f };   // ⭐ CE-3713 — "not given" is the sentinel
            CgfNodes.Action_WriteOrderMoveToChannel(ref flat, e2, repo);
            Assert.True(OnSurface(Issued(repo, e2)));

            var e4 = repo.CreateEntity();
            repo.AddComponent(e4, new LocomotionChannel());
            var ground = new CgfNodes.OrderMoveParams { X = 5f, Y = 5f, Z = 0f, Speed = 2f };   // ⭐ CE-3713 (R-3150) — 0 is a REAL height: the ground under the deck
            CgfNodes.Action_WriteOrderMoveToChannel(ref ground, e4, repo);
            var g = Issued(repo, e4);
            Assert.False(OnSurface(g));
            Assert.Equal(0f, g.Destination.Z, 2);

            var e3 = repo.CreateEntity();
            repo.AddComponent(e3, new LocomotionChannel());
            var blueprint = new CgfNodes.MoveToLocationParams { X = 5f, Y = 5f, Speed = 2f };
            CgfNodes.Action_WriteMoveToChannel(ref blueprint, e3, repo);
            var b = Issued(repo, e3);
            Assert.True(OnSurface(b));
            Assert.Equal(0f, b.Destination.Z);
        }


        /// <summary>
        /// ⭐⭐ <c>CE-15016</c> — an aircraft's <i>Move</i> flies at the height the order gives; "not given", a point on the ground and one lower than 30 m over the surface are the cruise height over it. Over water the surface is the
        /// WATER: a point at sea level over a deep bed is no height (📐 the bed is 35 m down on the sea terrains), and cruise is counted from the water. 🔴 Red-proofs (compiling): the resolver dropping Z ⇒ 120 for every row · the
        /// surface taken as the ground alone ⇒ the lake rows red.
        /// </summary>
        [Theory]
        [InlineData(400f, 400f, 400f)]                          // the order's height
        [InlineData(0f, 120f, 170f)]                            // on the ground / the bed ⇒ cruise over the surface
        [InlineData(WorldPoint.HeightNotGiven, 120f, 170f)]     // a 2-D point
        [InlineData(20f, 120f, 170f)]                           // too low to be meant
        [InlineData(60f, 60f, 170f)]                            // 60 m over the ground; only 10 m over the lake (its level 50)
        public void CE15016_AnAircraftsMove_FliesAtTheOrdersHeight(float orderZ, float overLand, float overTheLake)
        {
            var repo = WorldWithDeck();
            float ground = Fdp.Toolkit.World.WorldQuery.Of(repo)!.GroundHeightAt(500f, 500f);
            foreach (var (x, want) in new[] { (500f, overLand == 120f ? ground + 120f : overLand), (1500f, overTheLake) })
            {
                if (x > 1000f)
                repo.SetSingletonManaged(TerrainWorldParser.Parse("""
                    {"type":"FeatureCollection","features":[{"type":"Feature","properties":{"kind":"surface","surface":"water","water":"lake","level":50,"label":"lake"},
                     "geometry":{"type":"Polygon","coordinates":[[[1000,1000],[2000,1000],[2000,2000],[1000,2000],[1000,1000]]]}}]}
                    """));
                var heli = repo.CreateEntity();
                repo.AddComponent(heli, new LocomotionChannel());
                var block = default(AirPlatformMoveBehavior.AirPlatformMoveBlackboard);
                AirPlatformMoveBehavior.Resolve(new MoveOrder { Location = new Vector3(x, x, orderZ), Speed = 40f }, ref block, repo, heli);
                Assert.Equal(Fbt.NodeStatus.Running, AirOrderNodes.FlyTo(ref block.Fly, heli, repo));
                Assert.Equal(want, Issued(repo, heli).Destination.Z, 1);
            }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-18071</c> — <i>Move to location</i> on a FIXED-WING flies at the order's height (given ≥ 30 m above the ground), else at the cruise height — never to
        /// the surface (📐 tut-52b: an F-16 sent home that way broke "never below 30 m"; MiGs at 2 100 m sank to 643 m). A HELICOPTER keeps landing by it (2-D, on the
        /// surface — nv-carrier-heli-land). 🔴 Red-proof: the fixed-wing branch removed ⇒ the plane's move is 2-D at height 0.
        /// </summary>
        [Theory]
        [InlineData(2100f, false)]                      // the order's height, kept
        [InlineData(WorldPoint.HeightNotGiven, true)]   // a 2-D point ⇒ cruise above the ground there
        [InlineData(10f, true)]                         // too low to be meant ⇒ cruise, never the ground
        public void CE18071_MoveToLocation_FlysAFixedWingAtItsHeight_AHelicopterStillLands(float orderZ, bool cruise)
        {
            var repo = WorldWithDeck();
            repo.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
            var plane = repo.CreateEntity();
            repo.AddComponent(plane, new LocomotionChannel());
            repo.AddComponent(plane, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.FixedWing });
            var go = new CgfNodes.MoveToLocationParams { X = 500f, Y = 500f, Z = orderZ, Speed = 200f, ArrivalRadius = 100f };
            Assert.Equal(Fbt.NodeStatus.Running, CgfNodes.Action_WriteMoveToChannel(ref go, plane, repo));
            var issued = Issued(repo, plane);
            Assert.False(OnSurface(issued));
            float ground = Fdp.Toolkit.World.WorldQuery.Of(repo)!.GroundHeightAt(500f, 500f);
            Assert.Equal(cruise ? ground + AirOrderNodes.DefaultCruiseHeightAgl : orderZ, issued.Destination.Z, 1);

            var heli = repo.CreateEntity();
            repo.AddComponent(heli, new LocomotionChannel());
            repo.AddComponent(heli, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft });
            var land = new CgfNodes.MoveToLocationParams { X = 500f, Y = 500f, Z = orderZ, Speed = 30f, ArrivalRadius = 5f };
            CgfNodes.Action_WriteMoveToChannel(ref land, heli, repo);
            Assert.True(OnSurface(Issued(repo, heli)));
        }
    
        /// <summary>
        /// ⭐⭐ <c>CE-3713</c> (R-3150 — "zero height is a real height") — the SAFETY NET for the "height not given" sentinel. A 2-D point
        /// (<c>[x, y]</c>) reaches every order as <see cref="WorldPoint.HeightNotGiven"/>, and each order type resolves it its own way (user,
        /// <c>2026-12-20</c>: <i>"the order needs to resolve the missing height information on its own, as the interpretation might depend on the
        /// type of the order"</i>). ⛔ What must never happen is the sentinel surviving into the running params, where a behaviour would read it as a
        /// point 10 000 km down. ⇒ every registered behaviour is handed every point field as <c>[x, y]</c>; a params block that still holds the
        /// sentinel's bit pattern is named. ⭐ The ONE behaviour that may keep it is the move family, whose <see cref="CgfNodes.OrderDestination"/>
        /// reads "not given" as "the surface nearest the mover" — listed in <c>MayCarry</c>.
        /// </summary>
        [Fact]
        public unsafe void CE3713_A2DPoint_NeverReachesABehaviourAsTheSentinel_ExceptWhereTheOrderResolvesItLater()
        {
            var registry = new Fdp.Toolkit.Behavior.BehaviorRegistry();
            Hrot.CGF.Configuration.CgfBehaviorSetup.LoadFromAiAssembly(registry);
            int sentinelBits = System.BitConverter.SingleToInt32Bits(WorldPoint.HeightNotGiven);

            var carrying = new System.Collections.Generic.List<string>();
            var threw = new System.Collections.Generic.List<string>();
            int probed = 0;
            foreach (var name in registry.GetRegisteredNames())
            {
                if (!registry.TryGetId(name, out int id) || !registry.TryGetDefinition(id, out var def) || def?.ParseParams == null) continue;
                var dto = def.JsonParamsDtoType;
                if (dto == null) continue;
                var keys = new System.Collections.Generic.List<string>();
                foreach (var f in dto.GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
                {
                    if (f.FieldType == typeof(Fdp.Toolkit.Replication.PointLink)) keys.Add($"\"{f.Name}\":[20,20]");
                    else if (f.FieldType == typeof(Fdp.Toolkit.Replication.PointLink[])
                          || f.FieldType == typeof(System.Collections.Generic.List<Fdp.Toolkit.Replication.PointLink>))
                        keys.Add($"\"{f.Name}\":[[20,20],[22,20]]");
                }
                if (keys.Count == 0) continue;
                probed++;

                using var repo = WorldWithDeck();
                repo.RegisterComponent<SimTransform>();
                var self = repo.CreateEntity();
                repo.AddComponent(self, new SimTransform { Position = new WorldPoint(15f, 15f, 0f) });
                var block = new byte[16384];
                try
                {
                    fixed (byte* p = block) def.ParseParams("{" + string.Join(",", keys) + "}", p, block.Length, repo, self);
                }
                catch (System.Exception ex) { threw.Add($"{name}: {ex.GetType().Name} {ex.Message}"); continue; }
                for (int i = 0; i + 4 <= block.Length; i += 4)
                    if (System.BitConverter.ToInt32(block, i) == sentinelBits) { if (!MayCarry.Contains(name)) carrying.Add($"{name} (+{i})"); break; }
            }

            Assert.True(probed > 10, $"only {probed} behaviours take a point — the loader or the field scan is broken");
            Assert.True(carrying.Count == 0,
                $"{carrying.Count} behaviour(s) still hold the 'height not given' sentinel after parsing a 2-D point — resolve it in the order " +
                $"(Fdp.Toolkit.World.WorldQuery.HeightOr) or, if the order resolves it later, list it in MayCarry:\n  " + string.Join("\n  ", carrying)
                + (threw.Count > 0 ? "\n(threw, not probed:\n  " + string.Join("\n  ", threw) + ")" : ""));
        }

        /// <summary>Flat ground at 0 and a ROOM FLOOR 20 m down over x 0…10, y 0…10 (📄 the resume's "a terrain whose ground is −20 m").</summary>
        private const string RoomUnderGround = """
            {"type":"FeatureCollection","features":[{"type":"Feature","properties":{"kind":"slab","material":"concrete","label":"room"},
             "geometry":{"type":"Polygon","coordinates":[[[0,0,-20],[10,0,-20],[10,10,-20],[0,10,-20],[0,0,-20]]]}}]}
            """;

        /// <summary>
        /// ⭐⭐ <c>CE-3713</c> (R-3150) — the point's wire form: <c>[x, y]</c> is "height not given" and is written back as <c>[x, y]</c>; <c>[x, y, 0]</c> is a
        /// REAL height 0 and stays one. ⛔ Before: both read as z = 0, so a man 20 m down given <c>[x, y, 0]</c> went up to the ground and one given
        /// <c>[x, y]</c> went… to z = 0 too.
        /// <para>✅ Red-proof: <c>Links.ReadLocal</c> giving 0 for two numbers ⇒ the first assert fails.</para>
        /// </summary>
        [Fact]
        public void CE3713_APointsHeight_NotGivenAndZero_AreDifferent_OnTheWire()
        {
            var flat = System.Text.Json.JsonSerializer.Deserialize<Fdp.Toolkit.Replication.PointLink>("[3,4]");
            Assert.False(flat.Local.HasHeight);
            Assert.Equal("[3,4]", System.Text.Json.JsonSerializer.Serialize(flat).Replace(" ", ""));

            var zero = System.Text.Json.JsonSerializer.Deserialize<Fdp.Toolkit.Replication.PointLink>("[3,4,0]");
            Assert.True(zero.Local.HasHeight);
            Assert.Equal(0f, zero.Local.Z);
            Assert.Equal("[3,4,0]", System.Text.Json.JsonSerializer.Serialize(zero).Replace(" ", ""));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3713</c> (R-3150) — the shared default (<see cref="Fdp.Toolkit.World.OrderPointHeights"/>): a 2-D point becomes the surface nearest
        /// the ordered unit — the room floor (−20) for a man in the room, the ground (0) for a man on it; a GIVEN height, 0 included, is kept.
        /// <para>✅ Red-proof: <c>OrderPointHeights.Settle</c> writing 0 for a not-given height ⇒ the room case fails (0, not −20).</para>
        /// </summary>
        [Theory]
        [InlineData(-20f, -20f)]   // a man in the room: the room's floor
        [InlineData(0f, 0f)]       // a man on the ground: the ground
        public void CE3713_A2DPoint_LandsOnTheSurfaceNearestTheUnit_AGivenZeroStaysZero(float unitZ, float expectedZ)
        {
            var repo = new EntityRepository();
            repo.RegisterManagedComponent<TerrainWorld>();
            repo.SetSingletonManaged(TerrainWorldParser.Parse(RoomUnderGround));
            repo.RegisterComponent<SimTransform>();
            var self = repo.CreateEntity();
            repo.AddComponent(self, new SimTransform { Position = new WorldPoint(6f, 6f, unitZ) });

            var twoD = Fdp.Toolkit.World.OrderPointHeights.Settle(
                System.Text.Json.JsonSerializer.Deserialize<Fdp.Toolkit.Replication.PointLink>("[5,5]"), repo, self);
            Assert.Equal(expectedZ, twoD.Local.Z, 2);

            var zero = Fdp.Toolkit.World.OrderPointHeights.Settle(
                System.Text.Json.JsonSerializer.Deserialize<Fdp.Toolkit.Replication.PointLink>("[5,5,0]"), repo, self);
            Assert.Equal(0f, zero.Local.Z);   // ⭐ R-3150 — 0 is the ground, even for the man 20 m below it
        }

        /// <summary>The behaviours whose params may keep "not given" because a later step resolves it (the move's <see cref="CgfNodes.OrderDestination"/>).</summary>
        private static readonly System.Collections.Generic.HashSet<string> MayCarry = new();
}
}
