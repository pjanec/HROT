using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Spatial.Eqs;
using Xunit;

namespace Fdp.Toolkit.Spatial.Eqs.Tests
{
    /// <summary>
    /// Unit tests for <see cref="FactionFilterTest"/> and <see cref="DistanceScoreTest"/>
    /// (TASK-EQS-010).
    /// </summary>
    public class EqsFilterAndScoreTests : System.IDisposable
    {
        private readonly EntityRepository _repo;

        public EqsFilterAndScoreTests()
        {
            _repo = new EntityRepository();
            _repo.RegisterComponent<EntityInfo>();
            _repo.RegisterComponent<SimTransform>();
        }

        public void Dispose() => _repo.Dispose();

        // ── FactionFilterTest ─────────────────────────────────────────────────────

        // T-F1: FactionFilter rejects wrong factions; positional candidate untouched.
        [Fact]
        public void FactionFilter_RejectsWrongFactions_KeepsHostileAndPositional()
        {
            // Create entities with each ForceId.
            var friendEnt = _repo.CreateEntity();
            _repo.AddComponent(friendEnt, new EntityInfo { ForceId = ForceId.Friend });

            var hostileEnt = _repo.CreateEntity();
            _repo.AddComponent(hostileEnt, new EntityInfo { ForceId = ForceId.Hostile });

            var neutralEnt = _repo.CreateEntity();
            _repo.AddComponent(neutralEnt, new EntityInfo { ForceId = ForceId.Neutral });

            var candidates = new EqsResult[]
            {
                new EqsResult { EntityId = (long)friendEnt.PackedValue },
                new EqsResult { EntityId = (long)hostileEnt.PackedValue },
                new EqsResult { EntityId = (long)neutralEnt.PackedValue },
                new EqsResult { EntityId = 0 }, // positional
            };

            // FactionFilter = 0b100 = 4 => only Hostile (bit 2) accepted.
            var sensor  = new EqsSensor { FactionFilter = 4u };
            var filter  = new FactionFilterTest();
            var span    = candidates.AsSpan();

            filter.ExecuteBatch(Entity.Null, ref sensor, _repo, span);

            Assert.Equal(-1L, span[0].EntityId); // Friend rejected
            Assert.Equal((long)hostileEnt.PackedValue, span[1].EntityId); // Hostile kept
            Assert.Equal(-1L, span[2].EntityId); // Neutral rejected
            Assert.Equal(0L,  span[3].EntityId); // positional untouched
        }

        // T-F2: FactionFilter skips candidates that are already rejected (-1L).
        [Fact]
        public void FactionFilter_SkipsAlreadyRejected_NoException()
        {
            var candidates = new EqsResult[]
            {
                new EqsResult { EntityId = -1 },
            };

            var sensor = new EqsSensor { FactionFilter = 4u };
            var filter = new FactionFilterTest();
            var span   = candidates.AsSpan();

            // Must not throw even though no entity with PackedValue=-1 exists.
            filter.ExecuteBatch(Entity.Null, ref sensor, _repo, span);

            Assert.Equal(-1L, span[0].EntityId);
        }

        // ── DistanceScoreTest ─────────────────────────────────────────────────────

        // T-F3: DistanceScore skips rejected candidates; scores positional candidates.
        [Fact]
        public void DistanceScore_SkipsRejected_ScoresPositional()
        {
            var observer = _repo.CreateEntity();
            _repo.AddComponent(observer, new SimTransform
            {
                Position = Vector3.Zero,
                Rotation = System.Numerics.Quaternion.Identity,
            });

            var candidates = new EqsResult[]
            {
                new EqsResult { EntityId = -1, Score = 0f, PositionX = 0f, PositionY = 0f }, // rejected
                new EqsResult { EntityId = 0,  Score = 0f, PositionX = 5f, PositionY = 0f }, // positional at (5,0)
            };

            var sensor = new EqsSensor { SearchRadius = 10f };
            var scorer = new DistanceScoreTest();
            var span   = candidates.AsSpan();

            scorer.ExecuteBatch(observer, ref sensor, _repo, span);

            Assert.Equal(0f, span[0].Score); // rejected: score untouched
            Assert.True(span[1].Score > 0f); // positional at distance 5: score > 0
        }

        // T-F4: DistanceScore gives higher score to the closer candidate.
        [Fact]
        public void DistanceScore_CloserCandidateHigherScore()
        {
            var observer = _repo.CreateEntity();
            _repo.AddComponent(observer, new SimTransform
            {
                Position = Vector3.Zero,
                Rotation = System.Numerics.Quaternion.Identity,
            });

            var candidates = new EqsResult[]
            {
                new EqsResult { EntityId = 1, Score = 0f, PositionX = 2f, PositionY = 0f }, // distance 2
                new EqsResult { EntityId = 2, Score = 0f, PositionX = 8f, PositionY = 0f }, // distance 8
            };

            var sensor = new EqsSensor { SearchRadius = 10f };
            var scorer = new DistanceScoreTest();
            var span   = candidates.AsSpan();

            scorer.ExecuteBatch(observer, ref sensor, _repo, span);

            // Closer candidate (distance 2) should have higher score than distant (distance 8).
            Assert.True(span[0].Score > span[1].Score);
        }

        // ── CE-4870: no query sends a man into a fire ─────────────────────────────

        /// <summary>
        /// ⭐ CE-4870 — the shared filter pipeline (<see cref="EqsFilters.Run"/>) rejects every POSITIONAL candidate inside a burning spot (plus
        /// <see cref="Fdp.Toolkit.Combat.FireZones.KeepOutM"/>), whatever the template — even one that keeps all when filtered out; a place
        /// clear of the fire, an entity candidate (a burning enemy is still a target) and a spot that has gone out are untouched.
        /// 📌 fl-timber-house: the Hut Flamer's cover reaction chose the wall of the house he had lit (spot (304, 303) r 5; he stood at 5.1 m).
        /// </summary>
        [Fact]
        public void CE4870_APlaceInAFire_IsNeverAnAnswer_ForAnyPositionalQuery()
        {
            _repo.RegisterComponent<Fdp.Toolkit.Perception.Signatures.FireState>();
            // ⭐ the solver's SNAPSHOT shape: the clock is the GlobalTime singleton (CopyClockFrom); view.Time stays 0 (SyncFrom never copies it)
            _repo.SetSingletonUnmanaged(new GlobalTime { TotalTime = 10.0 });
            var house = _repo.CreateEntity();
            _repo.AddComponent(house, new SimTransform { Position = new Vector3(300, 300, 0), Rotation = Quaternion.Identity });
            var fire = new Fdp.Toolkit.Perception.Signatures.FireState();
            fire.TryAdd(new Fdp.Toolkit.Perception.Signatures.FireSpot(4f, 3f, 1f, 5f, (Fdp.Core.SimInstant)2.0, 600f, 1f), 2.0);
            _repo.AddComponent(house, fire);
            var wreck = _repo.CreateEntity();   // burned out at 8 s: no longer a fire
            _repo.AddComponent(wreck, new SimTransform { Position = new Vector3(400, 300, 0), Rotation = Quaternion.Identity });
            var cold = new Fdp.Toolkit.Perception.Signatures.FireState();
            cold.TryAdd(new Fdp.Toolkit.Perception.Signatures.FireSpot(0f, 0f, 1f, 5f, (Fdp.Core.SimInstant)2.0, 6f, 1f), 2.0);
            _repo.AddComponent(wreck, cold);
            var enemy = _repo.CreateEntity();

            var candidates = new EqsResult[]
            {
                new EqsResult { EntityId = 0, PositionX = 299.27f, PositionY = 301.13f },   // the flamer's live pick: 5.1 m from the centre
                new EqsResult { EntityId = 0, PositionX = 304f,    PositionY = 303f },      // the heart of the fire
                new EqsResult { EntityId = 0, PositionX = 285f,    PositionY = 300.8f },    // where he fired from: 19 m out
                new EqsResult { EntityId = 0, PositionX = 400f,    PositionY = 300f },      // in a fire that has gone out
                new EqsResult { EntityId = (long)enemy.PackedValue },                         // an entity — never a place
            };
            var template = new EqsQueryTemplate { KeepAllWhenFilteredOut = true };
            var sensor = new EqsSensor();
            EqsFilters.Run(in template, Entity.Null, ref sensor, _repo, candidates.AsSpan());

            Assert.Equal(-1L, candidates[0].EntityId);
            Assert.Equal(-1L, candidates[1].EntityId);
            Assert.Equal(0L, candidates[2].EntityId);
            Assert.Equal(0L, candidates[3].EntityId);
            Assert.Equal((long)enemy.PackedValue, candidates[4].EntityId);
        }
    }
}
