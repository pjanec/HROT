using System;
using System.Collections.Generic;
using Fdp.Toolkit.Combat.Components;
using System.Linq;
using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.Toolkit.Diagnostics;
using Fdp.Toolkit.Replication.Components;
using Xunit;

namespace Fdp.Toolkit.Diagnostics.Tests
{
    /// <summary>
    /// Unit tests for <see cref="EntityStateExtractionService"/> (DD-P2-T04).
    /// </summary>
    public sealed class EntityStateExtractionServiceTests : IDisposable
    {
        // ⭐ CE-16024 — PRODUCTION components, not fixtures: SimTransform and Health. ⚠ 220 / 221 were
        //   GlobalComponentIds.AnimationChannel / LookAtChannel — LIVE production ids this suite was
        //   squatting on ("IDs 220-221 reserved for this test class" was no longer true). ⭐ The
        //   assertions use nameof(), so they follow the type, and production Health keeps `Max`.

        // ── Fixture ───────────────────────────────────────────────────────────

        private readonly EntityRepository _repo;

        public EntityStateExtractionServiceTests()
        {
            ComponentTypeRegistry.Clear();
            _repo = new EntityRepository();
            _repo.RegisterComponent<NetworkIdentity>();
            _repo.RegisterComponent<SimTransform>();
            _repo.RegisterComponent<Health>();
        }

        public void Dispose() => _repo.Dispose();

        // ── Helpers ───────────────────────────────────────────────────────────

        private Entity CreateLiveEntity(
            int?         networkId = null,
            SimTransform? pos       = null,
            Health?   hp        = null)
        {
            var e = _repo.CreateEntity();
            if (networkId.HasValue)
                _repo.AddComponent(e, new NetworkIdentity(networkId.Value));
            if (pos.HasValue)
                _repo.AddComponent(e, pos.Value);
            if (hp.HasValue)
                _repo.AddComponent(e, hp.Value);
            return e;
        }

        // ── Tests ─────────────────────────────────────────────────────────────

        /// <summary>A translator that throws for ONE entity — as a real one did on a component an undo had stripped ("missing MissionPlanQueue").</summary>
        private sealed class ThrowsFor : Fdp.Toolkit.Scenario.IEntityScenarioTranslator
        {
            private readonly Entity _broken;
            public ThrowsFor(Entity broken) => _broken = broken;
            public BitMask512 GetConsumedComponentsMask() => default;
            public bool CanTranslate(EntityRepository repo, Entity entity) => entity == _broken;
            public Dictionary<string, object> Extract(EntityRepository repo, Entity entity, Fdp.Toolkit.Scenario.IGuidResolver guidResolver)
                => throw new InvalidOperationException($"{entity} missing MissionPlanQueue");
            public void Inject(EntityRepository repo, Entity entity, Dictionary<string, object> data, Fdp.Toolkit.Scenario.IGuidResolver guidResolver) { }
        }

        /// <summary>⭐ <c>CE-4966</c> (LC-40) — ONE entity whose translator path throws is listed WITH its error (and what reflection reads); the others are listed
        /// as usual — ⛔ never the whole list failed (measured: <c>GET /entities</c> threw on every call after CE-4963's undo). 🔴 Red-proof: the per-entity catch
        /// removed ⇒ the call throws.</summary>
        [Fact]
        public void CE4966_ABrokenEntity_IsListedWithItsError_TheRestAsUsual()
        {
            CreateLiveEntity(networkId: 1, pos: new SimTransform { Position = new WorldPoint(1f, 0, 0f) });
            var broken = CreateLiveEntity(networkId: 2, pos: new SimTransform { Position = new WorldPoint(2f, 0, 0f) });
            var serializer = new Fdp.Toolkit.Scenario.ScenarioSerializerBuilder("test").RegisterTranslator(new ThrowsFor(broken)).Build();
            var svc = new EntityStateExtractionService(_repo, serializer: serializer);

            var result = svc.ExtractEntities();

            Assert.Equal(2, result.Count);
            var bad = result.Single(d => d.NetworkId == 2);
            Assert.Contains("missing MissionPlanQueue", bad.Error);
            Assert.True(bad.Components.ContainsKey(nameof(SimTransform)));   // what reflection could read
            Assert.Null(result.Single(d => d.NetworkId == 1).Error);
        }

        [Fact]
        public void Constructor_NullRepo_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new EntityStateExtractionService(null!));
        }

        [Fact]
        public void ExtractEntities_EmptyRepo_ReturnsEmpty()
        {
            var svc = new EntityStateExtractionService(_repo);
            Assert.Empty(svc.ExtractEntities());
        }

        [Fact]
        public void ExtractEntities_NoFilter_ReturnsAllAliveEntities()
        {
            CreateLiveEntity(networkId: 1);
            CreateLiveEntity(networkId: 2);
            var svc = new EntityStateExtractionService(_repo);
            Assert.Equal(2, svc.ExtractEntities().Count);
        }

        [Fact]
        public void ExtractEntities_DeadEntityExcluded()
        {
            var alive = CreateLiveEntity(networkId: 100);
            var dead  = CreateLiveEntity(networkId: 200);
            _repo.DestroyEntity(dead);

            var svc    = new EntityStateExtractionService(_repo);
            var result = svc.ExtractEntities();

            Assert.Single(result);
            Assert.Equal(100L, result[0].NetworkId);
        }

        [Fact]
        public void ExtractEntities_NetworkIdFilter_OnlyReturnsMatching()
        {
            CreateLiveEntity(networkId: 1);
            CreateLiveEntity(networkId: 2);
            CreateLiveEntity(networkId: 3);

            var svc    = new EntityStateExtractionService(_repo);
            var result = svc.ExtractEntities(new[] { 1L, 3L });

            Assert.Equal(2, result.Count);
            var ids = result.Select(r => r.NetworkId).ToHashSet();
            Assert.Contains(1, ids);
            Assert.Contains(3, ids);
        }

        [Fact]
        public void ExtractEntities_EntityWithComponents_PopulatesComponentDict()
        {
            CreateLiveEntity(
                networkId: 42,
                pos: new SimTransform { Position = new WorldPoint(1, 2, 0f) },
                hp:  new Health { Max = 100 });

            var svc    = new EntityStateExtractionService(_repo);
            var result = svc.ExtractEntities();

            Assert.Single(result);
            var dto = result[0];
            Assert.Equal(42L, dto.NetworkId);
            Assert.True(dto.Components.ContainsKey(nameof(SimTransform)), "SimTransform should be in Components");
            Assert.True(dto.Components.ContainsKey(nameof(Health)),   "Health should be in Components");
        }

        [Fact]
        public void ExtractEntities_EntityIdPopulated()
        {
            var e      = CreateLiveEntity(networkId: 7);
            var svc    = new EntityStateExtractionService(_repo);
            var result = svc.ExtractEntities();

            Assert.Single(result);
            Assert.Equal(e.Index,      result[0].EntityId[0]);
            Assert.Equal(e.Generation, result[0].EntityId[1]);
        }

        [Fact]
        public void ExtractEntities_EmptyNetworkIdFilter_ReturnsAll()
        {
            CreateLiveEntity(networkId: 1);
            CreateLiveEntity(networkId: 2);
            var svc = new EntityStateExtractionService(_repo);

            // Passing an empty list is treated as "no filter" — all entities returned.
            var result = svc.ExtractEntities(new List<long>());
            Assert.Equal(2, result.Count);
        }
    }
}
