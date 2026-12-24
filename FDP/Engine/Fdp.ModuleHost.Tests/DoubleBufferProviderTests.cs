using System;
using Xunit;
using Fdp.Core;
using Fdp.Toolkit.Replication.Components;
using Fdp.ModuleHost.Abstractions;
using Fdp.ModuleHost.Providers;

namespace Fdp.ModuleHost.Tests
{
    public class DoubleBufferProviderTests
    {
        // ⭐ CE-16024 — PRODUCTION components, not fixtures (SimTransform / GhostStateTracker).
        //   The transient one is GhostStateTracker, which production declares [DataPolicy(Transient)]:
        //   the test needs a component that IS transient, and production HAS one — so this is not the
        //   irreducible 'the attribute is the subject' case (design §4j).
[EventId(4201)]
        public struct TestEvent { public int Value; }


        [Fact]
        public void Constructor_CreatesReplica()
        {
            using var live = new EntityRepository();
            var acc = new EventAccumulator();
            using var provider = new DoubleBufferProvider(live, acc);

            ISimulationView view = provider.AcquireView();
            Assert.NotNull(view);
            Assert.NotSame(live, view); // Should be a replica, not live
        }

        [Fact]
        public void Update_SyncsReplicaFromLive()
        {
            using var live = new EntityRepository();
            live.RegisterComponent<SimTransform>();
            
            var acc = new EventAccumulator();
            using var provider = new DoubleBufferProvider(live, acc);
            
            // Register component on replica (manually for now, as provider TODO says)
            // Ideally provider would have mechanism to sync schema, but SyncFrom usually copies data.
            // EntityRepository.SyncFrom requires target table to exist.
            var replica = (EntityRepository)provider.AcquireView();
            replica.RegisterComponent<SimTransform>();

            // Setup live data
            var e = live.CreateEntity();
            live.AddComponent(e, new SimTransform { Position = new WorldPoint(42, 0f, 0f) });
            live.Tick(); // Advance tick

            // Act
            provider.Update();

            // Assert
            var replicaC = replica.GetComponentRO<SimTransform>(e);
            Assert.Equal(42f, replicaC.Position.X);
            // GlobalVersion starts at 1. Tick() increments to 2. SyncFrom should copy it.
            Assert.Equal(2u, replica.GlobalVersion);
        }

        [Fact]
        public void Update_FlushesEventHistory()
        {
            using var live = new EntityRepository();
            var acc = new EventAccumulator(maxHistoryFrames: 10);
            using var provider = new DoubleBufferProvider(live, acc);
            
            // Publish event on live
            live.Tick();
            live.Bus.Publish(new TestEvent { Value = 123 });
            live.Bus.SwapBuffers(); // Make available for capture
            
            // Capture
            acc.CaptureFrame(live.Bus, 1);
            
            // Act: Update should flush to replica
            provider.Update();
            
            // Verify replica received event
            var replica = (EntityRepository)provider.AcquireView();
            var events = replica.Bus.Read<TestEvent>();
            
            Assert.Equal(1, events.Length);
            Assert.Equal(123, events[0].Value);
        }

        [Fact]
        public void AcquireView_ReturnsReplica()
        {
            using var live = new EntityRepository();
            var acc = new EventAccumulator();
            using var provider = new DoubleBufferProvider(live, acc);
            
            var view = provider.AcquireView();
            Assert.True(view is EntityRepository);
        }

        [Fact]
        public void AcquireView_ZeroCopy()
        {
            using var live = new EntityRepository();
            var acc = new EventAccumulator();
            using var provider = new DoubleBufferProvider(live, acc);
            
            var view1 = provider.AcquireView();
            var view2 = provider.AcquireView();
            
            Assert.Same(view1, view2);
        }

        [Fact]
        public void ReleaseView_NoOp()
        {
            using var live = new EntityRepository();
            var acc = new EventAccumulator();
            using var provider = new DoubleBufferProvider(live, acc);
            
            var view = provider.AcquireView();
            provider.ReleaseView(view);
            
            // Should still be valid/alive
            var view2 = provider.AcquireView();
            Assert.Same(view, view2);
            Assert.True(view.Tick > 0); // Should be accessible and valid
        }
        
        [Fact]
        public void Update_ExcludesTransientComponents()
        {
             using var live = new EntityRepository();
             live.RegisterComponent<GhostStateTracker>();
             live.RegisterComponent<SimTransform>();
             
             var acc = new EventAccumulator();
             // Default constructor = null mask = Auto Filter Transient
             using var provider = new DoubleBufferProvider(live, acc);
             
             var e = live.CreateEntity();
             live.AddComponent(e, new GhostStateTracker { FirstSeenFrame = 1u });
             live.AddComponent(e, new SimTransform { Position = new WorldPoint(2, 0f, 0f) });
             live.Tick();
             
             provider.Update();
             
             var replica = (EntityRepository)provider.AcquireView();
             
             // GhostStateTracker should be missing
             // Note: SyncFrom automatically registers components on destination if missing
             Assert.False(replica.HasComponent<GhostStateTracker>(e));
             // SimTransform should be present
             Assert.True(replica.HasComponent<SimTransform>(e));
        }
    }
}

