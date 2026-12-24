// File: ModuleHost.Tests/Integration/ProviderIntegrationTests.cs
using System;
using Xunit;
using Fdp.Core;
using System.Numerics;
using Fdp.ModuleHost.Abstractions;
using Fdp.ModuleHost.Providers;

namespace Fdp.ModuleHost.Tests.Integration
{
    public class ProviderIntegrationTests
    {
        // ⭐ CE-16024 — PRODUCTION components, not fixtures (SimTransform / SimVelocity).

        [Fact]
        public void AllProviders_WorkWithModules()
        {
            using var live = new EntityRepository();
            var accumulator = new EventAccumulator();
            
            // Register components on Live
            live.RegisterComponent<SimTransform>();
            live.RegisterComponent<SimVelocity>();
            
            // Define Schema Setup for Replicas/Snapshots
            Action<EntityRepository> schemaSetup = repo => {
                repo.RegisterComponent<SimTransform>();
                repo.RegisterComponent<SimVelocity>();
            };
            
            // Create test entities
            for (int i = 0; i < 100; i++)
            {
                var e = live.CreateEntity();
                live.AddComponent(e, new SimTransform { Position = new WorldPoint(i, 0f, 0f) });
                live.AddComponent(e, new SimVelocity { Linear = new Vector3(1, 0f, 0f) });
            }
            live.Tick(); // Needed for SyncFrom to pick up latest version
            
            // Test GDB Provider
            // GDB usually takes schemaSetup too now, though manually tested before.
            using var gdbProvider = new DoubleBufferProvider(live, accumulator, schemaSetup);
            gdbProvider.Update(); // Sync replica
            
            var gdbView = gdbProvider.AcquireView();
            Assert.Equal(100, CountEntities(gdbView));
            // Verify component data
            bool gdbHasData = false;
            gdbView.Query().Build().ForEach(e => {
                 var p = gdbView.GetComponentRO<SimTransform>(e);
                 if (p.Position.X >= 0) gdbHasData = true;
            });
            Assert.True(gdbHasData);
            gdbProvider.ReleaseView(gdbView);
            
            // Test SoD Provider
            var mask = new BitMask512();
            mask.SetBit(ComponentType<SimTransform>.ID);
            
            using var sodProvider = new OnDemandProvider(live, accumulator, mask, schemaSetup);
            var sodView = sodProvider.AcquireView();
            
            Assert.Equal(100, CountEntities(sodView));
            
            // Verify filtering (has SimTransform, not SimVelocity)
            bool sodHasPos = false;
            
            sodView.Query().Build().ForEach(e => {
                 var p = sodView.GetComponentRO<SimTransform>(e);
                 if (p.Position.X >= 0) sodHasPos = true;
            });
            Assert.True(sodHasPos);
            
            // Check SimVelocity missing (table exists via schemaSetup, but component wasn't synced)
             var oneEntity = sodView.Query().Build().FirstOrNull();
             Assert.True(oneEntity.Index >= 0);
             
             // Depending on ECS implementation, either HasComponent is false or we just test what is accurate.
             Assert.False(sodView.HasComponent<SimVelocity>(oneEntity));
            
            sodProvider.ReleaseView(sodView);
            
            // Test Shared Provider (UPDATED FOR BATCH 3)
            var pool = new SnapshotPool(schemaSetup);
            using var sharedProvider = new SharedSnapshotProvider(live, accumulator, mask, pool);
            var shared1 = sharedProvider.AcquireView();
            var shared2 = sharedProvider.AcquireView();
            Assert.Same(shared1, shared2); // Same snapshot
            
            Assert.Equal(100, CountEntities(shared1));
            
            sharedProvider.ReleaseView(shared1);
            sharedProvider.ReleaseView(shared2);
        }

        private int CountEntities(ISimulationView view)
        {
            return view.Query().Build().Count();
        }
    }
}

