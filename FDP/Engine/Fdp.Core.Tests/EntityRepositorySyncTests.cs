using Xunit;
using Fdp.Core;
using System.Numerics;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Replication.Components;
using System;

namespace Fdp.Tests
{
    public class EntityRepositorySyncTests
    {
        // Define components
        // ⭐ CE-16024 — PRODUCTION components, not fixtures: SimTransform / SimVelocity, the managed
        //   record DeviceParams, and GhostStateTracker for the transient one (production declares IT
        //   [DataPolicy(Transient)], so the transient case is still tested with a real transient type).        
        /// <summary>
        /// ⭐ CE-1979 — a sync that brings a structural change (an entity destroyed or created in the source) moves the destination's
        /// <see cref="EntityRepository.StructuralChanges"/>, so a reader keyed on it (the gizmo match pass's ChangeGate) re-matches instead of
        /// handing a dead entity to a draw; a sync that brings none keeps it still. ✅ Red-proof: the sync without the clock step ⇒ the
        /// after-destroy assert fails.
        /// </summary>
        [Fact]
        public void CE1979_ASyncThatBringsADeath_MovesTheStructuralClock_AnUnchangedOneDoesNot()
        {
            using var source = new EntityRepository();
            using var dest = new EntityRepository();
            source.RegisterComponent<SimTransform>();
            dest.RegisterComponent<SimTransform>();
            var a = source.CreateEntity(); source.AddComponent(a, new SimTransform { Position = new WorldPoint(1, 0f, 0f) });
            var b = source.CreateEntity(); source.AddComponent(b, new SimTransform { Position = new WorldPoint(2, 0f, 0f) });
            dest.SyncFrom(source);
            long synced = dest.StructuralChanges;

            source.GetComponentRW<SimTransform>(a).Position.X = 5;                 // a value change only
            dest.SyncFrom(source);
            Assert.Equal(synced, dest.StructuralChanges);

            source.DestroyEntity(b);                              // a unit dies on the sim side
            dest.SyncFrom(source);
            Assert.NotEqual(synced, dest.StructuralChanges);
            Assert.False(dest.IsAlive(b));
        }

        [Fact]
        public void FullSync_CopiesAllDirtyChunks()
        {
             using var source = new EntityRepository();
             using var dest = new EntityRepository();
             
             source.RegisterComponent<SimTransform>();
             source.RegisterComponent<SimVelocity>();
             dest.RegisterComponent<SimTransform>();
             dest.RegisterComponent<SimVelocity>();
             
             var e = source.CreateEntity();
             source.AddComponent(e, new SimTransform { Position = new WorldPoint(1, 0f, 0f) });
             source.Tick(); // GlobalVersion++
             
             dest.SyncFrom(source);
             
             var destE = new Entity(e.Index, e.Generation);
             Assert.True(dest.IsAlive(destE));
             Assert.Equal(1f, dest.GetComponentRO<SimTransform>(destE).Position.X);
             Assert.Equal(source.GlobalVersion, dest.GlobalVersion);
        }

        [Fact]
         public void FilteredSync_CopiesOnlyMaskedComponents()
         {
             using var source = new EntityRepository();
             using var dest = new EntityRepository();
             
             source.RegisterComponent<SimTransform>();
             source.RegisterComponent<SimVelocity>();
             dest.RegisterComponent<SimTransform>();
             dest.RegisterComponent<SimVelocity>();
             
             var e = source.CreateEntity();
             source.AddComponent(e, new SimTransform { Position = new WorldPoint(10, 0f, 0f) });
             source.AddComponent(e, new SimVelocity { Linear = new Vector3(20, 0f, 0f) });
             
             // Create mask for SimTransform only
             var mask = new BitMask512();
             mask.SetBit(ComponentType<SimTransform>.ID);
             
             dest.SyncFrom(source, mask);
             
             var destE = new Entity(e.Index, e.Generation);
             Assert.True(dest.HasComponent<SimTransform>(destE));
             Assert.False(dest.HasComponent<SimVelocity>(destE)); 
         }
        
        [Fact]
        public void Tier2_ShallowCopy_Works()
        {
             using var source = new EntityRepository();
             using var dest = new EntityRepository();
             source.RegisterManagedComponent<DeviceParams>();
             dest.RegisterManagedComponent<DeviceParams>();
             
             var e = source.CreateEntity();
             var tag = new DeviceParams { Json = "Test" };
             source.AddComponent(e, tag);
             
             dest.SyncFrom(source);
             
             var destE = new Entity(e.Index, e.Generation);
             var destTag = dest.GetComponentRO<DeviceParams>(destE);
             
             Assert.Same(tag, destTag);
        }
        
        [Fact]
        public void EmptySource_ClearsDestination()
        {
            using var source = new EntityRepository();
            using var dest = new EntityRepository();
            source.RegisterComponent<SimTransform>();
            dest.RegisterComponent<SimTransform>();
            
            // Dest has data
            var e = dest.CreateEntity();
            dest.AddComponent(e, new SimTransform { Position = new WorldPoint(1, 0f, 0f) });
            
            // Source has no entities (we just key it clean)
            // But structural sync needs Empty source repository?
            // "Source" is empty by default (no entities).
            // But wait, SyncFrom syncs chunks.
            // If Source keys are empty, it syncs empty keys.
            // But if Dest keys are not empty, they should be cleared?
            // EntityIndex.SyncEmpty clears Dest.
            // SyncDirtyChunks on tables clears chunks.
            
            // Fresh source
            using var freshSource = new EntityRepository();
            freshSource.RegisterComponent<SimTransform>();
            
            dest.SyncFrom(freshSource);
            
            // Check
            Assert.Equal(0, dest.EntityCount);
            Assert.False(dest.IsAlive(e));
        }

        [Fdp.Testing.FlakyFact("wall-clock 50 ms threshold")]
        [Trait("Category", "Flaky")]
        public void Performance_MeetsTarget()
        {
             using var source = new EntityRepository();
             using var dest = new EntityRepository();
             // Register some components
             source.RegisterComponent<SimTransform>();
             dest.RegisterComponent<SimTransform>();
             
             // 100K entities
             int count = 100_000;
             for(int i=0; i<count; i++)
             {
                 var e = source.CreateEntity();
                 if (i % 2 == 0) source.AddComponent(e, new SimTransform { Position = new WorldPoint(i, 0f, 0f) });
             }
             
             var sw = System.Diagnostics.Stopwatch.StartNew();
             dest.SyncFrom(source);
             sw.Stop();
             
             // Allowing 50ms for cold start + full sync. 
             // Target is 2ms BUT for "30% dirty". This is 100% dirty.
             Assert.True(sw.ElapsedMilliseconds < 50, $"Time: {sw.ElapsedMilliseconds}");
        }
        // ⭐ CE-16024 — the PRODUCTION GhostStateTracker (production declares IT [DataPolicy(Transient)]).

        [Fact]
        public void SyncFrom_Default_ExcludesTransient()
        {
             using var source = new EntityRepository();
             using var dest = new EntityRepository();
             
             source.RegisterComponent<GhostStateTracker>(); // Marked as Transient via Attribute
             source.RegisterComponent<SimTransform>();
             
             var e = source.CreateEntity();
             source.AddComponent(e, new GhostStateTracker { FirstSeenFrame = (uint)(1) });
             source.AddComponent(e, new SimTransform { Position = new WorldPoint(2, 0f, 0f) });
             
             dest.SyncFrom(source);
             
             var destE = new Entity(e.Index, e.Generation);
             Assert.False(dest.HasComponent<GhostStateTracker>(destE));
             Assert.True(dest.HasComponent<SimTransform>(destE));
        }

        [Fact]
        public void SyncFrom_ExplicitMask_ExcludesTransient_UnlessOverridden()
        {
             using var source = new EntityRepository();
             using var dest = new EntityRepository();
             
             source.RegisterComponent<GhostStateTracker>();
             
             var e = source.CreateEntity();
             source.AddComponent(e, new GhostStateTracker { FirstSeenFrame = (uint)(1) });
             
             // Create mask matching GhostStateTracker
             var mask = new BitMask512();
             mask.SetBit(ComponentType<GhostStateTracker>.ID);
             
             // 1. Sync with mask (Should Exclude by default safety rule)
             dest.SyncFrom(source, mask: mask);
             var destE = new Entity(e.Index, e.Generation);
             Assert.False(dest.HasComponent<GhostStateTracker>(destE));
             
             // 2. Sync with mask AND includeTransient=true (Should Include)
             dest.SyncFrom(source, mask: mask, includeTransient: true);
             Assert.True(dest.HasComponent<GhostStateTracker>(destE));
        }

        [Fact]
        public void SyncFrom_IncludeTransient_IncludesTransient()
        {
             using var source = new EntityRepository();
             using var dest = new EntityRepository();
             
             source.RegisterComponent<GhostStateTracker>();
             
             var e = source.CreateEntity();
             source.AddComponent(e, new GhostStateTracker { FirstSeenFrame = (uint)(1) });
             
             // Sync with includeTransient=true (no mask)
             dest.SyncFrom(source, includeTransient: true);
             
             var destE = new Entity(e.Index, e.Generation);
             Assert.True(dest.HasComponent<GhostStateTracker>(destE));
        }

        [Fact]
        public void SyncFrom_ExcludeTypes_FiltersSpecificTypes()
        {
             using var source = new EntityRepository();
             using var dest = new EntityRepository();
             
             source.RegisterComponent<SimTransform>();
             
             var e = source.CreateEntity();
             source.AddComponent(e, new SimTransform { Position = new WorldPoint(2, 0f, 0f) });
             
             // Sync with excludeTypes
             dest.SyncFrom(source, excludeTypes: new Type[] { typeof(SimTransform) });
             
             var destE = new Entity(e.Index, e.Generation);
             Assert.False(dest.HasComponent<SimTransform>(destE));
        }
    }
}
