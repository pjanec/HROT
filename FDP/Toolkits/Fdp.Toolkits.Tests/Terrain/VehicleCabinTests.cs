using System.IO;
using System.Numerics;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Orchestration;
using Xunit;

namespace Fdp.Toolkit.Terrain.Tests
{
    /// <summary>
    /// ⭐ <c>CE-3759</c> (📄 docs/designs/naval/DESIGN_Fighting_Aboard.md §11e C) — what a behaviour knows of a bus: its two doors, each with a place inside and a place outside it, and the one away from the
    /// fire. 🔴 Red-proofs: the outward side not taken from the cabin's middle ⇒ the places swap; the fire ignored ⇒ the left-hand row.
    /// </summary>
    public class VehicleCabinTests
    {
        private static FramePieces Of(string name) => FramePieces.Of(TerrainAssets.ForFolder(Path.Combine(ContentLayout.TerrainAssets(ContentLayout.TryFindSourceTree()!), "bt-range")), name);

        [Fact]
        public void CE3759_TheBusHasTwoDoorsOnItsRight_EachWithAPlaceInsideAndOutside()
        {
            var bus = Of("bus-saloon");
            var doors = VehicleCabins.DoorsOf(bus);
            Assert.Equal(2, doors.Length);
            Assert.NotEqual(doors[0].Opening, doors[1].Opening);
            foreach (var d in doors)
            {
                Assert.InRange(d.Inside.Y, -1.25f + 0.5f, 0f);      // in the saloon, clear of the wall
                Assert.InRange(d.Outside.Y, -2.6f, -1.25f - 0.5f);   // on the kerb
                Assert.Equal(d.Inside.X, d.Outside.X, 3);
            }
            Assert.Same(doors, VehicleCabins.DoorsOf(bus));   // built once per type

            Assert.True(VehicleCabins.NearestDoor(bus, new Vector3(4f, 0f, 0.4f), Vector2.Zero, out var front));
            Assert.True(front.Inside.X > 3f);
            Assert.True(VehicleCabins.NearestDoor(bus, new Vector3(-4f, 0f, 0.4f), Vector2.Zero, out var middle));
            Assert.True(middle.Inside.X < 0f);
            Assert.True(VehicleCabins.NearestDoor(bus, new Vector3(-4f, 0f, 0.4f), new Vector2(0f, -100f), out var only), "fire on the door side: still a door, there is no other side");
            Assert.Equal(middle, only);
            Assert.Empty(VehicleCabins.DoorsOf(Of("swift-deck")));   // a deck: the pilot house has no door of the vehicle's
        }

        /// <summary>
        /// ⭐⭐ <c>mb-c130-board</c> (CE-13159's para doors) — a cabin door whose vehicle opening serves no seat role is not a way in or out: the C-130's two para doors
        /// leave it with none (men use the ramp), a bus keeps its two. 🔴 Red-proof: the role test dropped ⇒ the loadmaster's doors are the para doors again.
        /// </summary>
        [Fact]
        public void CE13159_ARolelessCabinDoorIsNoWayInOrOut()
        {
            using var repo = new Fdp.Core.EntityRepository();
            repo.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            Fdp.Core.Entity Typed(int type, params Fdp.Toolkit.Behavior.Components.SeatRole[] roles)
            {
                var t = new Fdp.Interfaces.TkbTemplate("t" + type, type);
                var dto = new Fdp.Toolkit.Tkb.Domain.VehicleOpeningsDto();
                foreach (int id in new[] { 0, 1, 2, 3 })
                {
                    var o = new Fdp.Toolkit.Tkb.Domain.OpeningDto { Id = (byte)id, Kind = Fdp.Toolkit.Tkb.Domain.OpeningKind.Door };
                    foreach (var r in roles) o.Roles.Add(r);
                    dto.Openings.Add(o);
                }
                t.AddDescriptor(dto);
                db.Register(t);
                var e = repo.CreateEntity();
                repo.AddComponent(e, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)type });
                return e;
            }
            var bus = Typed(9001, Fdp.Toolkit.Behavior.Components.SeatRole.Passenger);
            var hercules = Typed(9002);   // no role on any door
            repo.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);

            Assert.Equal(2, VehicleCabins.DoorsOf(repo, bus, Of("bus-saloon")).Length);
            Assert.Equal(2, VehicleCabins.DoorsOf(Of("c130-hold")).Length);   // the layout has them
            Assert.Empty(VehicleCabins.DoorsOf(repo, hercules, Of("c130-hold")));
        }
    }
}
