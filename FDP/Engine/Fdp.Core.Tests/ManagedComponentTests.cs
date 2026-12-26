using System;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Behavior.Components;
using System.Numerics;
using Xunit;
using Fdp.Core;

namespace Fdp.Tests
{
    // Test managed components (Tier 2)
    public class ManagedComponentTests
    {
        // ⭐ CE-16024 — PRODUCTION managed records, not fixtures. 192 / 193 were
        //   GlobalComponentIds.BpGenListDemo / ProneLie.
        //     SopStartRecord    -> SopStartRecord (BehaviorName + uint InstanceId). Its own comment reads
        //                      "a record: immutable, changed only by a new value + Set" — and this
        //                      suite only READS through GetComponentRW (asserts, never mutates), so
        //                      init-only substitutes cleanly.
        //     DeviceParams -> DeviceParams. It was only ever REGISTERED here, never populated: it is
        //                      the "register a second managed type" arm, so any managed type serves.
        
        [Fact]
        public void RegisterComponent_Succeeds()
        {
            using var repo = new EntityRepository();
            
            // Should not throw
            repo.RegisterComponent<SopStartRecord>();
            repo.RegisterComponent<DeviceParams>();
        }
        
        [Fact]
        public void AddManagedComponent_StoresValue()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SopStartRecord>();
            
            var entity = repo.CreateEntity();
            var name = new SopStartRecord { BehaviorName = "Hero", JsonParams = "", InstanceId = 5 };
            
            repo.AddManagedComponent(entity, name);
            
            Assert.True(repo.HasManagedComponent<SopStartRecord>(entity));
            
            var retrieved = repo.GetComponentRW<SopStartRecord>(entity);
            Assert.NotNull(retrieved);
            Assert.Equal("Hero", retrieved.BehaviorName);
            Assert.Equal(5, (int)retrieved.InstanceId);
        }
        
        [Fact]
        public void RemoveManagedComponent_ClearsValue()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SopStartRecord>();
            
            var entity = repo.CreateEntity();
            repo.AddManagedComponent(entity, new SopStartRecord { BehaviorName = "Test", JsonParams = "", InstanceId = 0 });
            
            Assert.True(repo.HasManagedComponent<SopStartRecord>(entity));
            
            repo.RemoveManagedComponent<SopStartRecord>(entity);
            
            Assert.False(repo.HasManagedComponent<SopStartRecord>(entity));
        }
        
        [Fact]
        public void MixedTier1And2_WorkTogether()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SopStartRecord>();
            
            var entity = repo.CreateEntity();
            
            // Tier 1
            repo.AddComponent(entity, new SimTransform { Position = new WorldPoint(10f, 20f, 30f) });
            
            // Tier 2
            repo.AddManagedComponent(entity, new SopStartRecord { BehaviorName = "Hero", JsonParams = "", InstanceId = 99 });
            
            // Assert both work
            Assert.True(repo.HasUnmanagedComponent<SimTransform>(entity));
            Assert.True(repo.HasManagedComponent<SopStartRecord>(entity));
            
            ref readonly var pos = ref repo.GetComponentRO<SimTransform>(entity);
            Assert.Equal(10f, pos.Position.X);
            
            var name = repo.GetComponentRW<SopStartRecord>(entity);
            Assert.Equal("Hero", name?.BehaviorName);
        }
    }
}
