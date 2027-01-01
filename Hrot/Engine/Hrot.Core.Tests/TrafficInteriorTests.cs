using System;
using System.IO;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.Core.Tkb;
using Hrot.Map.Common;
using Xunit;

namespace Hrot.Core.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-3756</c> (📄 docs/designs/naval/DESIGN_Vehicles_With_Decks.md §3b, §5j) — the traffic bus and box truck carry their layout; the bus has twelve seats
    /// inside it. 🔴 Red-proof: a seat moved into a doorway ⇒ the doorway row.
    /// </summary>
    public class TrafficInteriorTests
    {
        private static TerrainAssets Assets() => TerrainAssets.ForFolder(Path.Combine(
            Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "bt-range"));

        private static TkbTemplate Type(ITkbDatabase tkb, long type)
        {
            Assert.True(tkb.TryGetByType(type, out var t));
            return t;
        }

        [Theory]
        [InlineData(TkbEntityTypes.Urban_TrafficBus, "bus-saloon")]
        [InlineData(TkbEntityTypes.Urban_TrafficTruck, "box-truck-cargo")]
        public void CE3756_TheTypeSpawnsWithItsLayout(long type, string template)
        {
            var tkb = HrotEnvironment.CreateTkb();
            using var repo = new EntityRepository();
            repo.RegisterComponent<FramedBuilding>();
            repo.RegisterComponent<PassengerBuffer>();
            repo.RegisterComponent<CarrierSeats>();
            var e = repo.CreateEntity();
            foreach (var t in TkbTranslatorSet.Base()) t.Inject(repo, e, Type(tkb, type));
            Assert.Equal(template, repo.GetComponentRO<FramedBuilding>(e).Template.ToString());
            Assert.Equal(type == TkbEntityTypes.Urban_TrafficBus ? PassengerBuffer.Capacity : 2, (int)repo.GetComponentRO<CarrierSeats>(e).SeatCount);   // ⭐ CE-13419 — the truck's two are its cab's
        }

        [Fact]
        public void CE3756_TheBusHasTwelveSeats_InsideItsShell_ClearOfTheDoorsAndTheAisle()
        {
            var seats = Type(HrotEnvironment.CreateTkb(), TkbEntityTypes.Urban_TrafficBus).GetDescriptor<CarrierDefDto>()!.Seats;
            Assert.Equal(PassengerBuffer.Capacity, seats.Count);
            Assert.Equal(SeatRole.Driver, seats[0].Role);
            Assert.All(seats.Skip(1), s => Assert.Equal(SeatRole.Passenger, s.Role));
            var shell = FramePieces.Of(Assets(), "bus-saloon").Local;
            var doors = shell.Doors;
            Assert.Equal(2, doors.Count);
            foreach (var s in seats)
            {
                Assert.InRange(s.X, -5.3f, 5.3f);
                if (s.X > -4.5f) Assert.InRange(MathF.Abs(s.Y), 0.3f, 1.0f);       // beside the aisle, inside the sides (the rear bench spans it)
                Assert.InRange(s.Z, 0.82f, 0.92f);                                  // the floor 0.37 + a sitting pelvis
                foreach (var d in doors)
                    Assert.False(MathF.Sign(s.Y) == MathF.Sign(d.Center.Y) && MathF.Abs(s.X - d.Center.X) < shell.Panels[d.Panel].Openings[d.Opening].Width * 0.5f + 0.25f, $"seat at {s.X},{s.Y} stands in door {d.Key}");
            }
            for (int i = 0; i < seats.Count; i++)
                for (int k = i + 1; k < seats.Count; k++)
                    Assert.True(Vector2.Distance(new(seats[i].X, seats[i].Y), new(seats[k].X, seats[k].Y)) >= 0.55f, $"seats {i} and {k} overlap");
            // ⭐ the seats beside a window are firing seats (an arc out of their side); the two opposite the middle door and the rear bench are not
            var firing = Fdp.Toolkit.Behavior.Translators.CarrierTkbTranslator.Stations(Type(HrotEnvironment.CreateTkb(), TkbEntityTypes.Urban_TrafficBus).GetDescriptor<CarrierDefDto>()!, layout: true)!.Value;
            Assert.Equal(new[] { 1, 2, 3, 4, 7, 8 }, Enumerable.Range(0, seats.Count).Where(firing.IsFiringSeat).ToArray());
        }

        /// <summary>⭐ <c>CE-16006</c> — the box truck as the image generator draws it (NOTE_UnrealIg_To_Ship_Box_Truck_Model): the cargo box inside the type's own size, its floor 1.08 m up, and one door across the
        /// rear, 2.0 m wide, which is the vehicle's opening 0. 🔴 Red-proof: the type back to 8.0 m ⇒ the box sticks out of it.</summary>
        [Fact]
        public void CE16006_TheBoxTruck_CarriesItsCargoBox_WithItsRearDoorAsItsOpening()
        {
            var truck = Type(HrotEnvironment.CreateTkb(), TkbEntityTypes.Urban_TrafficTruck);
            float length = truck.GetDescriptor<VehicleParametersDto>()!.Length;
            var box = FramePieces.Of(Assets(), "box-truck-cargo");
            Assert.True(box.Min.X >= -length * 0.5f - 0.05f && box.Max.X <= length * 0.5f, $"box {box.Min.X}..{box.Max.X} in a truck {length} m long");
            var door = Assert.Single(box.Local.Doors);
            Assert.Equal(0, door.VehicleOpening);
            Assert.Equal(new byte[] { 0, 1, 2 }, Fdp.Toolkit.Behavior.VehicleOpeningsCatalog.Of(truck).Select(o => o.Id).ToArray());   // ⭐ CE-13419 — 1 and 2: its cab's doors
            Assert.InRange(door.Center.X, -5.85f, -5.7f);
            Assert.Equal(1.08f, door.SillZ, 2);
            Assert.Equal(2f, box.Local.Panels[door.Panel].Openings[door.Opening].Width, 2);
        }

        /// <summary>⭐ <c>CE-3757</c> — the bus's two doors are openings 0 (front, driver and passengers) and 1 (middle), and the template's doors name them.</summary>
        [Fact]
        public void CE3757_TheBusDoors_AreItsOpenings_NamedByTheTemplate()
        {
            var bus = Type(HrotEnvironment.CreateTkb(), TkbEntityTypes.Urban_TrafficBus);
            var openings = Fdp.Toolkit.Behavior.VehicleOpeningsCatalog.Of(bus);
            Assert.Equal(new byte[] { 0, 1 }, openings.Select(o => o.Id).ToArray());
            var doors = FramePieces.Of(Assets(), "bus-saloon").Local.Doors.OrderByDescending(d => d.Center.X).Select(d => d.VehicleOpening).ToArray();
            Assert.Equal(new[] { 0, 1 }, doors);
        }
    }
}
