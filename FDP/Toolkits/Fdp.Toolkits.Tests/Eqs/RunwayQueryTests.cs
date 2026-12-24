using System;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Spatial.Eqs;
using Fdp.Toolkit.Terrain;
using Xunit;

namespace Fdp.Toolkit.Spatial.Tests.Eqs
{
    /// <summary>⭐ <c>CE-13134</c> (AF-17; DESIGN_Airfields_And_Runways §16b) — the runway and parking-spot queries: pairs in canonical order, nearest runway first, no spot near a building or a tree, a closed strip gone whole.</summary>
    public sealed class RunwayQueryTests
    {
        private static TerrainPrism Solid(float x, float y, float size, float top = 6f) => new()
        {
            Kind = TerrainPrismKind.Building, Footprint = new Vector2[] { new(x - size, y - size), new(x + size, y - size), new(x + size, y + size), new(x - size, y + size) },
            BaseZ = 0, TopZ = top, Triangles = new[] { 0, 1, 2, 0, 2, 3 }, Min = new(x - size, y - size), Max = new(x + size, y + size), Label = "s",
        };

        // runway "one" lies along y 0 from x 0 to 2000 (its pads south of it), "two" 3 km north
        private static readonly TerrainRunway One = new("one", new(0, 0, 0), new(2000, 0, 0), 45f), Two = new("two", new(0, 3000, 0), new(1600, 3000, 0), 45f);

        private static EntityRepository World(params TerrainPrism[] solids)
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.SetSingletonManaged(new TerrainWorld { BoundsMin = new(-500, -500), BoundsMax = new(3000, 3500), Prisms = solids, Runways = new[] { One, Two } });
            return repo;
        }

        private static EqsResult[] Ask(EntityRepository repo, EqsQueryTemplate t, Vector3 from, float radius, Vector3? runway = null)
        {
            var self = repo.CreateEntity();
            repo.AddComponent(self, new SimTransform { Position = from, Rotation = Quaternion.Identity });
            var sensor = new EqsSensor { SearchRadius = radius, ContextSlot0 = self };
            if (runway is { } r) { sensor.ContextPoint1 = r; sensor.ContextPointMask = EqsSensor.Point1Bit; }
            var c = new EqsResult[t.MaxCandidates];
            int n = t.Generator.Generate(self, ref sensor, repo, c);
            foreach (var test in (t.FilterCheap ?? Array.Empty<IEqsTest>()).Concat(t.FilterExpensive ?? Array.Empty<IEqsTest>())) test.ExecuteBatch(self, ref sensor, repo, c.AsSpan(0, n));
            return c.Take(n).Where(x => x.EntityId != -1L).OrderByDescending(x => x.Score).Take(16).ToArray();
        }

        [Fact]
        public void TheTemplateIds_AreTheCanonicalOnes()
        {
            Assert.Equal(EqsTemplateRegistry.BlueprintIdOf(Guid.Parse(FindRunways.AssetId)), FindRunways.BlueprintId);
            Assert.Equal(EqsTemplateRegistry.BlueprintIdOf(Guid.Parse(FindFightingPositionAtPoint.AssetId)), FindFightingPositionAtPoint.BlueprintId);   // ⭐ CE-6605
            Assert.Equal(EqsTemplateRegistry.BlueprintIdOf(Guid.Parse(FindParkingSpots.AssetId)), FindParkingSpots.BlueprintId);
        }

        /// <summary>Both thresholds of each runway, in canonical order, the nearest runway first; the length is the pair's distance. 🔴 Red-proof: emit B before A ⇒ red.</summary>
        [Fact]
        public void Runways_ComeAsPairs_NearestFirst()
        {
            using var repo = World();
            var a = Ask(repo, FindRunways.Build(null!), new(1900, 2500, 300), 20000f);
            Assert.Equal(4, a.Length);
            Assert.True(EqsRunway.TryReadPair(a, 0, out var p, out var q)); Assert.Equal((Two.A, Two.B), (p, q));
            Assert.True(EqsRunway.TryReadPair(a, 2, out p, out q)); Assert.Equal((One.A, One.B), (p, q));
            Assert.Equal(2000f, Vector3.Distance(p, q));
            Assert.False(EqsRunway.TryReadPair(a, 1, out _, out _));                                             // Two's far end and One's near end are not a runway
            Assert.False(EqsRunway.TryReadPair(new[] { a[0], a[3] }, 0, out _, out _));                          // nor are the halves of two runways left by a filter
            Assert.Equal(2, Ask(repo, FindRunways.Build(null!), new(1900, 2500, 300), 1000f).Length);             // One is out of reach
        }

        /// <summary>A house on the strip closes the runway: BOTH its thresholds go; the same house beside the strip, or a slab flush with it, closes nothing. 🔴 Red-proof: reject only the first match ⇒ red.</summary>
        [Fact]
        public void ASolidOnTheStrip_ClosesTheRunway()
        {
            using var closed = World(Solid(900, 15, 5));
            Assert.Equal(Two.A.Y, Assert.Single(Ask(closed, FindRunways.Build(null!), default, 20000f).Where(r => EqsRunway.Has(r, EqsRunway.First))).PositionY);
            Assert.Equal(2, Ask(closed, FindRunways.Build(null!), default, 20000f).Length);
            using var beside = World(Solid(900, 40, 5), Solid(900, 0, 5, top: 0.1f));
            Assert.Equal(4, Ask(beside, FindRunways.Build(null!), default, 20000f).Length);
        }

        /// <summary>The named runway's spots — first end's pad, then the second's — less those within 10 m of a building or a tree and the one another body stands on; the asker's own spot stays. 🔴 Red-proof: ClearMetres 0 ⇒ red.</summary>
        [Fact]
        public void Spots_AreTheNamedRunways_ClearOfSolidsAndBodies()
        {
            var shed = Solid(One.Spot(1, 2).X, One.Spot(1, 2).Y - 14f, 5);                                     // 9 m from that spot
            using var repo = World(shed);
            var all = Ask(repo, FindParkingSpots.Build(null!), One.Spot(0, 3), 500f, One.B);
            Assert.Equal(11, all.Length);
            Assert.DoesNotContain(all, s => s.PositionX == One.Spot(1, 2).X);
            Assert.Equal(6, all.Count(s => EqsRunway.Has(s, EqsRunway.SpotOfFirst)));
            Assert.Equal(One.Spot(0, 0).X, all[0].PositionX);
            Assert.All(all, s => Assert.False(OpenGroundTest.Cluttered(repo.GetSingletonManaged<TerrainWorld>()!, new(s.PositionX, s.PositionY), 8.9f)));
        }
    }
}
