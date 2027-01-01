using System;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Spatial.Eqs;
using Fdp.Toolkit.Terrain;
using FDP.Eqs;
using Xunit;

namespace Fdp.Toolkit.Spatial.Eqs.Tests
{
    /// <summary>⭐⭐ <c>CE-13444</c> S-2 (📄 docs/designs/city-life/DESIGN_Taxi_Service.md §9.3) — where a car is made and put away in a garage, on the SHIPPED small town: a house's garage and a station's.</summary>
    public sealed class GarageEndsTests
    {
        private static readonly TerrainWorld Town = Load();

        private static TerrainWorld Load()
        {
            var folder = System.IO.Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "living-town");
            return TerrainWorldParser.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(folder, "living-town.world.geojson")), "living-town", TerrainAssets.ForFolder(folder));
        }

        /// <summary>A 5.3 m car stands WHOLLY inside behind the door and wholly outside before it, both straight before the door's middle; named from the bay or from the street, the same garage.
        /// 🔴 Red-proofs: the way out turned round · the car's length left out.</summary>
        [Theory]
        [InlineData("house-garage-1")]
        [InlineData("police-station")]
        public void CE13444_TheCarFitsInside_AndOutside_StraightBeforeTheDoor(string building)
        {
            int b = Enumerable.Range(0, Town.Buildings.Count).Single(i => Town.Buildings[i].Label == building);
            int d = Enumerable.Range(0, Town.Doors.Count).First(i => Town.DoorKindOf(i) == TerrainDoorKind.Garage && Town.Panels[Town.Doors[i].Panel].Building == b);
            var at = Town.Doors[d].Center;
            const float Length = 5.3f;
            Assert.True(GarageEnds.TryFind(Town, at, Length, out var end));
            Assert.Equal(d, end.Door);
            var across = new Vector2(-end.Out.Y, end.Out.X);
            foreach (var p in new[] { end.Inside, end.Outside }) Assert.True(MathF.Abs(Vector2.Dot(p - at, across)) < 0.01f);
            foreach (float s in new[] { -0.5f, 0f, 0.5f })
            {
                Assert.True(PolygonMath.Contains(Town.Buildings[b].Footprint, end.Inside + end.Out * (Length * s)), $"{s}: the car inside sticks out of the building");
                Assert.False(PolygonMath.Contains(Town.Buildings[b].Footprint, end.Outside + end.Out * (Length * s)), $"{s}: the car outside is still in the building");
            }
            Assert.True(GarageEnds.DepthInside(end.DoorAt, end.Out, end.Inside, Length) > 0.5f);
            Assert.True(GarageEnds.DepthInside(end.DoorAt, end.Out, end.DoorAt, Length) < 0f);
            Assert.True(GarageEnds.TryFind(Town, end.Inside, Length, out var again));
            Assert.Equal(end, again);
        }

        /// <summary>No garage there ⇒ no answer; named at the house's FRONT door, it is still the Garage door that answers. 🔴 Red-proof: the door's kind not asked.</summary>
        [Fact]
        public void CE13444_NoGarageThere_NoAnswer_AndAFrontDoorIsNone()
        {
            Assert.False(GarageEnds.TryFind(Town, new Vector2(-500, -500), 5f, out _));
            int house = Enumerable.Range(0, Town.Buildings.Count).Single(i => Town.Buildings[i].Label == "house-garage-1");
            int front = Enumerable.Range(0, Town.Doors.Count).First(i => Town.Panels[Town.Doors[i].Panel].Building == house && Town.DoorKindOf(i) != TerrainDoorKind.Garage);
            Assert.True(GarageEnds.TryFind(Town, Town.Doors[front].Center, 5f, out var end));
            Assert.Equal(TerrainDoorKind.Garage, Town.DoorKindOf(end.Door));
        }

        [Fact]
        public void CE13444_ThroughEqs_TheDoorIsAnEntity()
        {
            Assert.Equal(EqsTemplateRegistry.BlueprintIdOf(Guid.Parse(FindGarageEnd.AssetId)), FindGarageEnd.BlueprintId);
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterManagedComponent<TerrainObjectKey>();
            repo.SetSingletonManaged(Town);
            int d = Enumerable.Range(0, Town.Doors.Count).First(i => Town.DoorKindOf(i) == TerrainDoorKind.Garage);
            var car = repo.CreateEntity();
            repo.AddComponent(car, new SimTransform { Position = new Vector3(Town.Doors[d].Center, 0f), Rotation = Quaternion.Identity });
            var door = repo.CreateEntity();
            repo.AddComponent(door, new TerrainObjectKey { Key = Town.Doors[d].Key });
            var sensor = new EqsSensor { ContextSlot0 = car, ContextPoint1 = new Vector3(Town.Doors[d].Center, 0f), ContextPointMask = EqsSensor.Point1Bit };
            var t = FindGarageEnd.Build(null!);
            var c = new EqsResult[t.MaxCandidates];
            Assert.Equal(3, t.Generator.Generate(car, ref sensor, repo, c));
            Assert.True(GarageEndGenerator.TryRead(c, out var got, out _, out var inside, out var outside));
            Assert.Equal(door, got);
            Assert.True(Vector3.Distance(inside, outside) > 5f);
        }

        /// <summary>⭐ <c>CE-13445</c> G2 — where a car comes in from the road: a point IN a house garage ⇒ the apron before its door; a bay on the car park's upper deck and a bay on the underground
        /// garage's lower deck (`LivingCityTemplatesTests.CE13445_…`) ⇒ their ramp's ground foot; a street point ⇒ itself. 🔴 Red-proofs (compiling): the building test dropped ⇒ the street point before the door answers the apron · the foot's
        /// ground test dropped ⇒ the deck end of the ramp.</summary>
        [Fact]
        public void CE13445_ATripToAGarageOrADeck_EndsAtItsEntrance()
        {
            int b = Enumerable.Range(0, Town.Buildings.Count).Single(i => Town.Buildings[i].Label == "house-garage-1");
            int d = Enumerable.Range(0, Town.Doors.Count).First(i => Town.DoorKindOf(i) == TerrainDoorKind.Garage && Town.Panels[Town.Doors[i].Panel].Building == b);
            Assert.True(GarageEnds.TryFind(Town, Town.Doors[d].Center, 0f, out var end));
            var bay = end.DoorAt - end.Out * 4f;
            float G(Vector2 p) => Town.GroundHeightAt(p.X, p.Y);
            var got = VehicleEntrances.Of(Town, new Vector3(bay, G(bay)));
            Assert.True(Vector2.Distance(new Vector2(got.X, got.Y), end.Outside) < 0.01f, $"the garage's apron: {got}");

            var street = end.DoorAt + end.Out * 6f;   // before the door, in the street: not in the garage
            Assert.Equal(new Vector3(street, G(street)), VehicleEntrances.Of(Town, new Vector3(street, G(street))));

            var deck = new Vector2(72f, 262f);   // lc-carpark-ramp: the upper deck, 3 m up; the ramp along the east wall (x 91)
            var up = VehicleEntrances.Of(Town, new Vector3(deck, G(deck) + 3f));
            Assert.True(MathF.Abs(up.Z - G(new Vector2(up.X, up.Y))) < VehicleEntrances.FootToleranceM, $"the car park's ramp foot is on the ground: {up}");
            Assert.InRange(up.X, 85f, 97f);
        }

        /// <summary>⭐ <c>CE-13445</c> ③ — the HIDDEN places a car may be made or removed in: the car park's covered upper deck and a point below the ground are; the street, the car park's open roof and
        /// a garage with no world to read its door from are not. The template id is pinned. 🔴 Red-proofs (compiling): the roof test dropped ⇒ the open roof reads hidden.</summary>
        [Fact]
        public void CE13445_AHiddenPlace_IsUnderTheGround_OrOnACoveredDeck_NeverOnTheRoofOrTheStreet()
        {
            Assert.Equal(EqsTemplateRegistry.BlueprintIdOf(Guid.Parse(IsHiddenPlace.AssetId)), IsHiddenPlace.BlueprintId);
            float G(float x, float y) => Town.GroundHeightAt(x, y);
            Assert.True(HiddenPlaces.IsHidden(null, Town, new Vector3(72f, 276.5f, G(72f, 276.5f) + 3f)), "the car park's upper deck, under its roof");
            Assert.False(HiddenPlaces.IsHidden(null, Town, new Vector3(72f, 276.5f, G(72f, 276.5f) + 6f)), "the car park's roof is seen");
            Assert.False(HiddenPlaces.IsHidden(null, Town, new Vector3(150f, 245f, G(150f, 245f))), "the street");
            Assert.True(HiddenPlaces.IsHidden(null, Town, new Vector3(265f, 82f, G(265f, 82f) - 4f)), "below the ground");
            Assert.False(HiddenPlaces.IsHidden(null, Town, new Vector3(192.8f, 261.5f, G(192.8f, 261.5f))), "a garage whose door nobody can read");
        }
    }
}
