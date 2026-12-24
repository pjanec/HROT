using System;
using System.IO;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Core.FlightRecorder;
using MessagePack;
using Xunit;

namespace Fdp.Tests
{
    /// <summary>
    /// Tests to verify ComponentMask synchronization during Flight Recorder replay.
    /// This tests for the critical bug where managed component data is restored but 
    /// the EntityHeader.ComponentMask is not updated to reflect the component presence.
    /// </summary>
    public class ComponentMaskSynchronizationTests : IDisposable
    {
        private readonly string _testFilePath;
        
        // Test managed component
        // ⭐ CE-16024 — PRODUCTION components, not fixtures. The managed one is SopStartRecord
        //   (BehaviorName / JsonParams / InstanceId; NoPreview|NoScenario ⇒ RECORDED, which these
        //   replay tests need); the unmanaged one is SimTransform. Every read here is read-only
        //   (GetComponentRW is used, but nothing is mutated), so an immutable record is a faithful
        //   substitute. ⚠ Name → BehaviorName, Value → InstanceId, X/Y/Z → Position.X/Y/Z.
        
        public ComponentMaskSynchronizationTests()
        {
            _testFilePath = Path.GetTempFileName();
        }
        
        public void Dispose()
        {
            try
            {
                if (File.Exists(_testFilePath))
                    File.Delete(_testFilePath);
            }
            catch { /* Best effort cleanup */ }
        }
        
        [Fact]
        public void ComponentMask_ManagedComponentReplay_BugReproduction()
        {
            // This test reproduces the bug where managed component data is restored
            // but ComponentMask is not updated, causing EntityQuery to miss the entity
            
            // === RECORD PHASE ===
            using var recordRepo = new EntityRepository();
            recordRepo.RegisterComponent<SopStartRecord>();
            recordRepo.RegisterComponent<SimTransform>();
            
            var entity = recordRepo.CreateEntity();
            
            // Add both managed and unmanaged components
            recordRepo.AddManagedComponent(entity, new SopStartRecord { BehaviorName = "TestEntity", JsonParams = "", InstanceId = 42 });
            recordRepo.AddComponent(entity, new SimTransform { Position = new WorldPoint(10f, 20f, 30f) });
            
            // Record
            using (var recorder = new AsyncRecorder(_testFilePath))
            {
                recordRepo.Tick();
                recorder.CaptureKeyframe(recordRepo, DateTime.UtcNow.Ticks);
            }
            
            // === REPLAY PHASE ===
            using var replayRepo = new EntityRepository();
            replayRepo.RegisterComponent<SopStartRecord>();
            replayRepo.RegisterComponent<SimTransform>();
            
            using (var reader = new RecordingReader(_testFilePath))
            {
                reader.ReadNextFrame(replayRepo);
            }
            
            // === VERIFICATION PHASE ===
            
            // Check that entity was restored
            Assert.Equal(1, replayRepo.EntityCount);
            
            // Verify ComponentMask is correct - this is the core of the bug
            ref var compCMST = ref replayRepo.GetComponentMask(0);
            var managedTypeId = ManagedComponentType<SopStartRecord>.ID;
            var unmanagedTable = replayRepo.GetComponentTable<SimTransform>();
            var unmanagedTypeId = unmanagedTable.ComponentTypeId;
            
            Assert.True(compCMST.IsSet(unmanagedTypeId), 
                "Unmanaged component mask bit should be set after replay");
            Assert.True(compCMST.IsSet(managedTypeId), 
                "Managed component mask bit should be set after replay");
        }
        
        [Fact]
        public void ComponentMask_QueryAfterReplay_BugImpactDemonstration()
        {
            // This test demonstrates the impact of the ComponentMask sync bug:
            // EntityQuery fails to find entities with managed components after replay
            
            // === RECORD PHASE ===
            using var recordRepo = new EntityRepository();
            recordRepo.RegisterComponent<SopStartRecord>();
            
            var entity = recordRepo.CreateEntity();
            recordRepo.AddManagedComponent(entity, new SopStartRecord { BehaviorName = "QueryTest", JsonParams = "", InstanceId = 123 });
            
            using (var recorder = new AsyncRecorder(_testFilePath))
            {
                recordRepo.Tick();
                recorder.CaptureKeyframe(recordRepo, DateTime.UtcNow.Ticks);
            }
            
            // === REPLAY PHASE ===
            using var replayRepo = new EntityRepository();
            replayRepo.RegisterComponent<SopStartRecord>();
            
            using (var reader = new RecordingReader(_testFilePath))
            {
                reader.ReadNextFrame(replayRepo);
            }
            
            // === BUG DEMONSTRATION: EntityQuery fails ===
            
            // Data exists but ComponentMask is wrong - this is the core issue
            var restoredEntity = new Entity(0, 1);
            var comp = replayRepo.GetComponentRW<SopStartRecord>(restoredEntity);
            Assert.NotNull(comp);
            Assert.Equal("QueryTest", comp.BehaviorName);
            Assert.Equal(123u, comp.InstanceId);
            
            // The ComponentMask should reflect that the entity has the managed component
            ref var compCMST = ref replayRepo.GetComponentMask(0);
            var managedTypeId = ManagedComponentType<SopStartRecord>.ID;
            
            // This will FAIL with current bug - managed component mask not updated
            Assert.True(compCMST.IsSet(managedTypeId), 
                "Managed component mask should be set after replay");
        }
        
        [Fact]
        public void ComponentMask_DeltaFrame_ManagedComponentAddition()
        {
            // This test checks ComponentMask sync for managed components added in delta frames
            
            // === INITIAL RECORD PHASE ===
            using var recordRepo = new EntityRepository();
            recordRepo.RegisterComponent<SopStartRecord>();
            recordRepo.RegisterComponent<SimTransform>();
            
            var entity = recordRepo.CreateEntity();
            // Start with only unmanaged component
            recordRepo.AddComponent(entity, new SimTransform { Position = new WorldPoint(1f, 2f, 3f) });
            
            using (var recorder = new AsyncRecorder(_testFilePath))
            {
                recordRepo.Tick();
                recorder.CaptureKeyframe(recordRepo, DateTime.UtcNow.Ticks); // Keyframe with only unmanaged
                
                recordRepo.Tick();
                // Add managed component in next frame
                recordRepo.AddManagedComponent(entity, new SopStartRecord { BehaviorName = "DeltaAdded", JsonParams = "", InstanceId = 999 });
                
                recorder.CaptureFrame(recordRepo, recordRepo.GlobalVersion - 1, DateTime.UtcNow.Ticks, blocking: true); // Delta frame
            }
            
            // === REPLAY PHASE ===
            using var replayRepo = new EntityRepository();
            replayRepo.RegisterComponent<SopStartRecord>();
            replayRepo.RegisterComponent<SimTransform>();
            
            using (var reader = new RecordingReader(_testFilePath))
            {
                reader.ReadNextFrame(replayRepo); // Keyframe
                reader.ReadNextFrame(replayRepo); // Delta
            }
            
            // === VERIFICATION ===
            var restoredEntity = new Entity(0, 1);
            Assert.True(replayRepo.IsAlive(restoredEntity));
            
            // Component data should be correct
            var managedComp = replayRepo.GetComponentRW<SopStartRecord>(restoredEntity);
            Assert.NotNull(managedComp);
            Assert.Equal("DeltaAdded", managedComp.BehaviorName);
            Assert.Equal(999u, managedComp.InstanceId);
            
            // ComponentMask should have both bits set
            ref var compCMST = ref replayRepo.GetComponentMask(0);
            var managedTypeId = ManagedComponentType<SopStartRecord>.ID;
            var unmanagedTable = replayRepo.GetComponentTable<SimTransform>();
            var unmanagedTypeId = unmanagedTable.ComponentTypeId;
            
            Assert.True(compCMST.IsSet(unmanagedTypeId), 
                "Unmanaged component mask should remain set");
            Assert.True(compCMST.IsSet(managedTypeId), 
                "Managed component mask should be set after delta replay");
                
            // Unmanaged query should work
            var query = replayRepo.Query().With<SimTransform>().Build();
            int count = 0;
            foreach (var e in query)
            {
                count++;
            }
            Assert.Equal(1, count);
        }
        
        [Fact]
        public void ComponentMask_UnmanagedComponents_WorksCorrectly()
        {
            // Control test: verify unmanaged components work correctly (they should)
            
            using var recordRepo = new EntityRepository();
            recordRepo.RegisterComponent<SimTransform>();
            
            var entity = recordRepo.CreateEntity();
            recordRepo.AddComponent(entity, new SimTransform { Position = new WorldPoint(5f, 10f, 15f) });
            
            using (var recorder = new AsyncRecorder(_testFilePath))
            {
                recordRepo.Tick();
                recorder.CaptureKeyframe(recordRepo, DateTime.UtcNow.Ticks);
            }
            
            using var replayRepo = new EntityRepository();
            replayRepo.RegisterComponent<SimTransform>();
            
            using (var reader = new RecordingReader(_testFilePath))
            {
                reader.ReadNextFrame(replayRepo);
            }
            
            // Verify everything works for unmanaged
            var restoredEntity = new Entity(0, 1);
            Assert.True(replayRepo.IsAlive(restoredEntity));
            
            var comp = replayRepo.GetComponentRW<SimTransform>(restoredEntity);
            Assert.Equal(5f, comp.Position.X);
            Assert.Equal(10f, comp.Position.Y);
            Assert.Equal(15f, comp.Position.Z);
            
            // ComponentMask should be correct
            ref var compCMST = ref replayRepo.GetComponentMask(0);
            var unmanagedTable = replayRepo.GetComponentTable<SimTransform>();
            var typeId = unmanagedTable.ComponentTypeId;
            Assert.True(compCMST.IsSet(typeId));
            
            // Query should work
            var query = replayRepo.Query().With<SimTransform>().Build();
            int count = 0;
            foreach (var e in query)
            {
                count++;
            }
            Assert.Equal(1, count);
        }
        
        [Fact]
        public void ComponentMask_MixedComponents_PartialBugReproduction()
        {
            // Test that shows unmanaged masks work but managed masks fail
            
            using var recordRepo = new EntityRepository();
            recordRepo.RegisterComponent<SopStartRecord>();
            recordRepo.RegisterComponent<SimTransform>();
            
            var entity = recordRepo.CreateEntity();
            recordRepo.AddManagedComponent(entity, new SopStartRecord { BehaviorName = "Mixed", JsonParams = "", InstanceId = 50 });
            recordRepo.AddComponent(entity, new SimTransform { Position = new WorldPoint(1f, 2f, 3f) });
            
            using (var recorder = new AsyncRecorder(_testFilePath))
            {
                recordRepo.Tick();
                recorder.CaptureKeyframe(recordRepo, DateTime.UtcNow.Ticks);
            }
            
            using var replayRepo = new EntityRepository();
            replayRepo.RegisterComponent<SopStartRecord>();
            replayRepo.RegisterComponent<SimTransform>();
            
            using (var reader = new RecordingReader(_testFilePath))
            {
                reader.ReadNextFrame(replayRepo);
            }
            
            // Both component data should be restored
            var restoredEntity = new Entity(0, 1);
            var managedComp = replayRepo.GetComponentRW<SopStartRecord>(restoredEntity);
            var unmanagedComp = replayRepo.GetComponentRW<SimTransform>(restoredEntity);
            
            Assert.NotNull(managedComp);
            Assert.Equal("Mixed", managedComp.BehaviorName);
            Assert.Equal(1f, unmanagedComp.Position.X);
            
            // Unmanaged query works
            var unmanagedQuery = replayRepo.Query().With<SimTransform>().Build();
            int unmanagedCount = 0;
            foreach (var e in unmanagedQuery)
            {
                unmanagedCount++;
            }
            Assert.Equal(1, unmanagedCount);
            
            // Managed component should exist in data but mask should be wrong
            // (using same variables as above)
            Assert.NotNull(managedComp);
            Assert.Equal("Mixed", managedComp.BehaviorName);
            
            // ComponentMask should have managed bit set but currently doesn't (the bug)
            ref var compCMST = ref replayRepo.GetComponentMask(0);
            var managedTypeId = ManagedComponentType<SopStartRecord>.ID;
            Assert.True(compCMST.IsSet(managedTypeId), 
                "Managed component mask should be set after replay - this will FAIL due to bug");
        }
    }
}