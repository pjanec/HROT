using System;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Spatial.Eqs;
using Fdp.Toolkit.Terrain;
using Xunit;

namespace Fdp.Toolkits.Tests.Eqs
{
    /// <summary>⭐ <c>CE-13406</c> (City Pattern Of Life §11) — <c>FindBenchSeats</c>: the terrain's bench seats as (seat, front) pairs, nearest first.</summary>
    public sealed class BenchSeatsGeneratorTests
    {
        private static EntityRepository World(params (float X, float Y)[] benches)
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterManagedComponent<TerrainWorld>();
            string pois = string.Join(",", benches.Select(b => System.FormattableString.Invariant(
                $"{{\"type\":\"Feature\",\"properties\":{{\"kind\":\"poi\",\"poiKind\":\"DwellSpot\",\"tag\":\"amenity=bench\",\"facing\":[0,1],\"capacity\":2}},\"geometry\":{{\"type\":\"Point\",\"coordinates\":[{b.X},{b.Y}]}}}}")));
            repo.SetSingletonManaged(TerrainWorldParser.Parse("""{"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-80,-80,80,80],"groundZ":0},"features":[""" + pois + "]}", "b"));
            return repo;
        }

        private static EqsResult[] Ask(EntityRepository repo, Vector3 from, float radius)
        {
            var self = repo.CreateEntity();
            repo.AddComponent(self, new SimTransform { Position = from, Rotation = Quaternion.Identity });
            var sensor = new EqsSensor { SearchRadius = radius, ContextSlot0 = self };
            var t = FindBenchSeats.Build(null!);
            var c = new EqsResult[t.MaxCandidates];
            int n = t.Generator.Generate(self, ref sensor, repo, c);
            return c.Take(n).OrderByDescending(x => x.Score).ToArray();
        }

        /// <summary>🔴 Red-proofs: not nearest first · the radius ignored · the front emitted first.</summary>
        [Fact]
        public void CE13406_TheSeats_ComeAsPairs_NearestFirst_WithinTheRadius()
        {
            using var repo = World((20f, 0f), (5f, 0f), (70f, 0f));
            var answer = Ask(repo, Vector3.Zero, 40f);
            Assert.Equal(8, answer.Length);   // two benches of two places; the third is out of reach
            var seats = new System.Collections.Generic.List<Vector3>();
            for (int i = 0; i + 1 < answer.Length; i += 2)
            {
                Assert.True(EqsBench.TryReadSeat(answer, i, out var seat, out var front));
                Assert.Equal(BenchSeats.FrontM, front.Y - seat.Y, 3);
                seats.Add(seat);
            }
            var distances = seats.Select(s => s.Length()).ToArray();
            Assert.Equal(distances.OrderBy(d => d).ToArray(), distances);
            Assert.True(distances[0] < 6f && distances[^1] < 21f);
        }

        /// <summary>A half on its own is no seat; no bench, no answer. 🔴 Red-proof: the pair's own check dropped.</summary>
        [Fact]
        public void CE13406_ASplitPair_IsNoSeat_AndNoBenchAnswersNothing()
        {
            using var repo = World((5f, 0f), (9f, 0f));
            var answer = Ask(repo, Vector3.Zero, 40f);
            var split = answer.Where((_, i) => i != 1).ToArray();   // the first seat lost its front
            Assert.False(EqsBench.TryReadSeat(split, 0, out _, out _));
            var mixed = new[] { answer[0], answer[3] };              // a seat and another seat's front
            Assert.False(EqsBench.TryReadSeat(mixed, 0, out _, out _));
            using var empty = World();
            Assert.Empty(Ask(empty, Vector3.Zero, 40f));
        }

        [Fact]
        public void CE13406_TheTemplateId_IsTheCanonicalOne()
            => Assert.Equal(EqsTemplateRegistry.BlueprintIdOf(Guid.Parse(FindBenchSeats.AssetId)), FindBenchSeats.BlueprintId);
    }
}
