using System;
using System.Threading;
using System.Linq;
using Xunit;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat.Components;
using Fdp.ModuleHost.Providers;
using Fdp.ModuleHost.Abstractions;

namespace Fdp.ModuleHost.Tests
{
    public class SharedSnapshotProviderTests
    {
        // ⭐ CE-16024 — PRODUCTION components, not fixtures. ⚠ This test needs THREE distinct types and
        //   already used SimTransform as the third (the one that must NOT sync), so the other two became
        //   SimVelocity and Health rather than SimTransform/SimVelocity. The criterion is the TEST, not
        //   the name (design §4a). SimVelocity.X/.Y → Linear.X/.Y; Health.X/.Y → Current/Max.

        private EntityRepository _liveWorld;
        private EventAccumulator _eventAccum;
        private BitMask512 _unionMask;
        private SnapshotPool _pool;

        public SharedSnapshotProviderTests()
        {
            _liveWorld = new EntityRepository();
            _eventAccum = new EventAccumulator();
            _unionMask = new BitMask512();
            
            // Setup default mask with SimVelocity
            _liveWorld.RegisterComponent<SimVelocity>();
            _liveWorld.RegisterComponent<Health>();
            _liveWorld.RegisterComponent<SimTransform>();
            
            _unionMask.SetBit(ComponentType<SimVelocity>.ID);
            
            _pool = new SnapshotPool(SetupSchema);
        }

        private void SetupSchema(EntityRepository repo)
        {
            repo.RegisterComponent<SimVelocity>();
            repo.RegisterComponent<Health>();
            repo.RegisterComponent<SimTransform>();
        }

        private SharedSnapshotProvider CreateProvider(SnapshotPool? pool = null)
        {
            return new SharedSnapshotProvider(_liveWorld, _eventAccum, _unionMask, pool ?? _pool);
        }

        [Fact]
        public void SharedSnapshotProvider_FirstAcquire_CreatesSnapshot()
        {
            using var provider = CreateProvider();
            var view = provider.AcquireView();
            Assert.NotNull(view);
            Assert.NotSame(_liveWorld, view);
        }

        [Fact]
        public void SharedSnapshotProvider_MultipleAcquires_SameSnapshot()
        {
            using var provider = CreateProvider();
            
            var view1 = provider.AcquireView();
            var view2 = provider.AcquireView();
            var view3 = provider.AcquireView();
            
            Assert.Same(view1, view2);
            Assert.Same(view2, view3);
        }

        [Fact]
        public void SharedSnapshotProvider_RefCount_IncrementsCorrectly()
        {
            // We can't access internal state directly, but we can infer behavior via release
            using var provider = CreateProvider();
            
            var view1 = provider.AcquireView();
            var view2 = provider.AcquireView();
            
            // If ref count was not working, Release(view1) might return it to pool prematurely
            provider.ReleaseView(view1);
            
            // If it was returned, view2 might be invalid or next acquire would be same/diff?
            // A better test is via pool count if we inject a monitored pool
            
            var view3 = provider.AcquireView();
            Assert.Same(view2, view3); // Still same snapshot because view2 is holding it
        }

        [Fact]
        public void SharedSnapshotProvider_OnlyPoolsWhenAllReleased()
        {
            var pool = new SnapshotPool(SetupSchema, warmupCount: 0);
            using var provider = CreateProvider(pool);
            
            var view1 = provider.AcquireView();
            var view2 = provider.AcquireView();
            
            provider.ReleaseView(view1); // count = 1
            Assert.Equal(0, pool.PooledCount); // Not returned yet
            
            provider.ReleaseView(view2); // count = 0
            Assert.Equal(1, pool.PooledCount); // Now returned
        }

        [Fact]
        public void SharedSnapshotProvider_UnionMask_SyncsAllComponents()
        {
            // Setup: Create union mask with SimVelocity + Health
            var mask = new BitMask512();
            mask.SetBit(ComponentType<SimVelocity>.ID);
            mask.SetBit(ComponentType<Health>.ID);
            
            // Live world has entities with both components
            var e = _liveWorld.CreateEntity();
            _liveWorld.AddComponent(e, new SimVelocity { Linear = new Vector3(1, 2, 0f) });
            _liveWorld.AddComponent(e, new Health { Current = 3, Max = 4 });
            _liveWorld.AddComponent(e, new SimTransform { Position = new WorldPoint(99f, 0f, 0f) }); // Should NOT sync if not in mask
            
            using var provider = new SharedSnapshotProvider(_liveWorld, _eventAccum, mask, _pool);
            var view = provider.AcquireView() as EntityRepository;
            
            // Assert: Both components synced
            Assert.True(view.HasComponent<SimVelocity>(e));
            Assert.True(view.HasComponent<Health>(e));
            
            // SimTransform validation: if mask excludes it, it should not be there?
            // Actually EntityRepository.SyncFrom only syncs what is in mask?
            // Assuming SyncFrom implementation obeys mask.
            Assert.False(view.HasComponent<SimTransform>(e));
        }

        [Fact]
        public void SharedSnapshotProvider_TooManyReleases_Throws()
        {
            using var provider = CreateProvider();
            var view = provider.AcquireView();
            
            provider.ReleaseView(view);
            Assert.Throws<InvalidOperationException>(() => provider.ReleaseView(view));
        }

        [Fact]
        public void SharedSnapshotProvider_ViewValidAcrossFrames()
        {
            using var provider = CreateProvider();
            var view = provider.AcquireView();
            
            // Simulate time passing in live world (ticks)
            for (int i = 0; i < 10; i++)
            {
                _liveWorld.Tick();
            }
            
            // View should still be readable and valid
            Assert.NotNull(view);
            // Access property
            // view is EntityRepository or ISimulationView
            Assert.Equal(1u, ((EntityRepository)view).GlobalVersion); // It captured version 1 (initially)
        }
    }
}

