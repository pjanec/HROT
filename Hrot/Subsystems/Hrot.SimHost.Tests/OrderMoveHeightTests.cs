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
        [InlineData(0f, 0f, true)]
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
            var flat = new CgfNodes.OrderMoveParams { X = 5f, Y = 5f, Z = 0f, Speed = 2f };
            CgfNodes.Action_WriteOrderMoveToChannel(ref flat, e2, repo);
            Assert.True(OnSurface(Issued(repo, e2)));

            var e3 = repo.CreateEntity();
            repo.AddComponent(e3, new LocomotionChannel());
            var blueprint = new CgfNodes.MoveToLocationParams { X = 5f, Y = 5f, Speed = 2f };
            CgfNodes.Action_WriteMoveToChannel(ref blueprint, e3, repo);
            var b = Issued(repo, e3);
            Assert.True(OnSurface(b));
            Assert.Equal(0f, b.Destination.Z);
        }
    }
}
