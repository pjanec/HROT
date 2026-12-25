using Xunit;
using System.Numerics;
using Fdp.Toolkit.Combat.Components;
using Fdp.Core;
using System;

namespace Fdp.Tests
{
    // Reuse component types from ComponentTests
    // SimTransform, SimVelocity, Health, Tag are already defined
    
    [Collection("ComponentTests")] // Share collection to avoid registry conflicts
    public class EntityRepositoryTests
    {
        public EntityRepositoryTests()
        {
            ComponentTypeRegistry.Clear();
        }
        
        // ================================================
        // ENTITY LIFECYCLE TESTS
        // ================================================
        
        [Fact]
        public void CreateEntity_ReturnsValidEntity()
        {
            using var repo = new EntityRepository();
            
            var entity = repo.CreateEntity();
            
            Assert.False(entity.IsNull);
            Assert.True(repo.IsAlive(entity));
            Assert.Equal(1, repo.EntityCount);
        }
        
        [Fact]
        public void CreateEntity_MultipleEntities()
        {
            using var repo = new EntityRepository();
            
            var e1 = repo.CreateEntity();
            var e2 = repo.CreateEntity();
            var e3 = repo.CreateEntity();
            
            Assert.Equal(3, repo.EntityCount);
            Assert.True(repo.IsAlive(e1));
            Assert.True(repo.IsAlive(e2));
            Assert.True(repo.IsAlive(e3));
        }
        
        [Fact]
        public void DestroyEntity_MarksNotAlive()
        {
            using var repo = new EntityRepository();
            
            var entity = repo.CreateEntity();
            Assert.True(repo.IsAlive(entity));
            
            repo.DestroyEntity(entity);
            
            Assert.False(repo.IsAlive(entity));
            Assert.Equal(0, repo.EntityCount);
        }
        
        [Fact]
        public void DestroyEntity_ClearsComponentMask()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            
            var entity = repo.CreateEntity();
            repo.AddComponent(entity, new SimTransform { Position = new WorldPoint(1f, 2f, 3f) });
            
            Assert.True(repo.HasComponent<SimTransform>(entity));
            
            repo.DestroyEntity(entity);
            
            // Create new entity at same index
            var entity2 = repo.CreateEntity();
            Assert.False(repo.HasComponent<SimTransform>(entity2)); // Mask should be cleared
        }
        
        // ================================================
        // COMPONENT MANAGEMENT TESTS
        // ================================================
        
        [Fact]
        public void AddComponent_AddsComponent()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            
            var entity = repo.CreateEntity();
            var pos = new SimTransform { Position = new WorldPoint(1f, 2f, 3f) };
            
            repo.AddComponent(entity, pos);
            
            Assert.True(repo.HasComponent<SimTransform>(entity));
        }
        
        [Fact]
        public void AddComponent_SetsComponentMask()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            
            var entity = repo.CreateEntity();
            repo.AddComponent(entity, new SimTransform { Position = new WorldPoint(1f, 2f, 3f) });
            
            ref var compERT1 = ref repo.GetComponentMask(entity.Index);
            Assert.True(compERT1.IsSet(ComponentType<SimTransform>.ID));
        }
        
        [Fact]
        public void GetComponent_ReturnsCorrectValue()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            
            var entity = repo.CreateEntity();
            repo.AddComponent(entity, new SimTransform { Position = new WorldPoint(10f, 20f, 30f) });
            
            ref var pos = ref repo.GetComponentRW<SimTransform>(entity);
            
            Assert.Equal(10, pos.Position.X);
            Assert.Equal(20, pos.Position.Y);
            Assert.Equal(30, pos.Position.Z);
        }
        
        [Fact]
        public void GetComponent_ReturnsReference_CanModify()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            
            var entity = repo.CreateEntity();
            repo.AddComponent(entity, new SimTransform { Position = new WorldPoint(1f, 2f, 3f) });
            
            ref var pos = ref repo.GetComponentRW<SimTransform>(entity);
            pos.Position.X = 100;
            
            Assert.Equal(100, repo.GetComponentRW<SimTransform>(entity).Position.X);
        }
        
        [Fact]
        public void RemoveComponent_RemovesComponent()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            
            var entity = repo.CreateEntity();
            repo.AddComponent(entity, new SimTransform { Position = new WorldPoint(1f, 2f, 3f) });
            
            Assert.True(repo.HasComponent<SimTransform>(entity));
            
            repo.RemoveComponent<SimTransform>(entity);
            
            Assert.False(repo.HasComponent<SimTransform>(entity));
        }
        
        [Fact]
        public void RemoveComponent_ClearsComponentMask()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            
            var entity = repo.CreateEntity();
            repo.AddComponent(entity, new SimTransform { Position = new WorldPoint(1f, 2f, 3f) });
            
            ref var compERT2 = ref repo.GetComponentMask(entity.Index);
            Assert.True(compERT2.IsSet(ComponentType<SimTransform>.ID));
            
            repo.RemoveComponent<SimTransform>(entity);
            
            Assert.False(compERT2.IsSet(ComponentType<SimTransform>.ID));
        }
        
        [Fact]
        public void SetComponent_AddsIfNotPresent()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            
            var entity = repo.CreateEntity();
            
            repo.AddComponent(entity, new SimTransform { Position = new WorldPoint(1f, 2f, 3f) });
            
            Assert.True(repo.HasComponent<SimTransform>(entity));
            Assert.Equal(1, repo.GetComponentRW<SimTransform>(entity).Position.X);
        }
        
        [Fact]
        public void SetComponent_UpdatesIfPresent()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            
            var entity = repo.CreateEntity();
            repo.AddComponent(entity, new SimTransform { Position = new WorldPoint(1f, 2f, 3f) });
            
            repo.AddComponent(entity, new SimTransform { Position = new WorldPoint(10f, 20f, 30f) });
            
            Assert.Equal(10, repo.GetComponentRW<SimTransform>(entity).Position.X);
        }
        
        [Fact]
        public void TryGetComponent_ReturnsTrue_WhenPresent()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            
            var entity = repo.CreateEntity();
            repo.AddComponent(entity, new SimTransform { Position = new WorldPoint(5f, 10f, 15f) });
            
            bool success = repo.TryGetComponent<SimTransform>(entity, out var pos);
            
            Assert.True(success);
            Assert.Equal(5, pos.Position.X);
            Assert.Equal(10, pos.Position.Y);
            Assert.Equal(15, pos.Position.Z);
        }
        
        [Fact]
        public void TryGetComponent_ReturnsFalse_WhenNotPresent()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            
            var entity = repo.CreateEntity();
            
            bool success = repo.TryGetComponent<SimTransform>(entity, out var pos);
            
            Assert.False(success);
            Assert.Equal(default, pos);
        }
        
        [Fact]
        public void TryGetComponent_ReturnsFalse_ForDeadEntity()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            
            var entity = repo.CreateEntity();
            repo.AddComponent(entity, new SimTransform { Position = new WorldPoint(1f, 2f, 3f) });
            repo.DestroyEntity(entity);
            
            bool success = repo.TryGetComponent<SimTransform>(entity, out var pos);
            
            Assert.False(success);
        }
        
        // ================================================
        // MULTIPLE COMPONENTS TESTS
        // ================================================
        
        [Fact]
        public void Entity_CanHaveMultipleComponents()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SimVelocity>();
            repo.RegisterComponent<Health>();
            
            var entity = repo.CreateEntity();
            repo.AddComponent(entity, new SimTransform { Position = new WorldPoint(1f, 2f, 3f) });
            repo.AddComponent(entity, new SimVelocity { Linear = new Vector3(0.1f, 0.2f, 0.3f) });
            repo.AddComponent(entity, new Health { Current = 100 });
            
            Assert.True(repo.HasComponent<SimTransform>(entity));
            Assert.True(repo.HasComponent<SimVelocity>(entity));
            Assert.True(repo.HasComponent<Health>(entity));
        }
        
        [Fact]
        public void Entity_DifferentComponentTypes_IndependentData()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SimVelocity>();
            
            var entity = repo.CreateEntity();
            repo.AddComponent(entity, new SimTransform { Position = new WorldPoint(10f, 20f, 30f) });
            repo.AddComponent(entity, new SimVelocity { Linear = new Vector3(1f, 2f, 3f) });
            
            Assert.Equal(10, repo.GetComponentRW<SimTransform>(entity).Position.X);
            Assert.Equal(1, repo.GetComponentRW<SimVelocity>(entity).Linear.X);
        }
        
        [Fact]
        public void MultipleEntities_SameComponentType()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            
            var e1 = repo.CreateEntity();
            var e2 = repo.CreateEntity();
            var e3 = repo.CreateEntity();
            
            repo.AddComponent(e1, new SimTransform { Position = new WorldPoint(1f, 1f, 1f) });
            repo.AddComponent(e2, new SimTransform { Position = new WorldPoint(2f, 2f, 2f) });
            repo.AddComponent(e3, new SimTransform { Position = new WorldPoint(3f, 3f, 3f) });
            
            Assert.Equal(1, repo.GetComponentRW<SimTransform>(e1).Position.X);
            Assert.Equal(2, repo.GetComponentRW<SimTransform>(e2).Position.X);
            Assert.Equal(3, repo.GetComponentRW<SimTransform>(e3).Position.X);
        }
        
        // ================================================
        // COMPONENT TABLE ACCESS TESTS
        // ================================================
        
        [Fact]
        public void GetComponentTable_ReturnsValidTable()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            
            var entity = repo.CreateEntity();
            repo.AddComponent(entity, new SimTransform { Position = new WorldPoint(1f, 2f, 3f) });
            
            var table = repo.GetComponentTable<SimTransform>();
            
            Assert.NotNull(table);
            Assert.Equal(1, table.Get(entity.Index).Position.X);
        }
        
        [Fact]
        public void GetComponentTable_Throws_IfNotRegistered()
        {
            using var repo = new EntityRepository();
            
            // Should throw because not registered
            Assert.Throws<InvalidOperationException>(() => 
            {
                repo.GetComponentTable<SimTransform>();
            });
        }
        
        // ================================================
        // INTEGRATION TESTS
        // ================================================
        
        [Fact]
        public void IntegrationTest_FullLifecycle()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SimVelocity>();
            
            // Create entity
            var entity = repo.CreateEntity();
            Assert.True(repo.IsAlive(entity));
            Assert.Equal(1, repo.EntityCount);
            
            // Add components
            repo.AddComponent(entity, new SimTransform { Position = new WorldPoint(100f, 200f, 300f) });
            repo.AddComponent(entity, new SimVelocity { Linear = new Vector3(1f, 2f, 3f) });
            
            Assert.True(repo.HasComponent<SimTransform>(entity));
            Assert.True(repo.HasComponent<SimVelocity>(entity));
            
            // Modify component
            ref var pos = ref repo.GetComponentRW<SimTransform>(entity);
            pos.Position.X = 999;
            
            Assert.Equal(999, repo.GetComponentRW<SimTransform>(entity).Position.X);
            
            // Remove component
            repo.RemoveComponent<SimVelocity>(entity);
            Assert.False(repo.HasComponent<SimVelocity>(entity));
            Assert.True(repo.HasComponent<SimTransform>(entity)); // SimTransform still there
            
            // Destroy entity
            repo.DestroyEntity(entity);
            Assert.False(repo.IsAlive(entity));
            Assert.Equal(0, repo.EntityCount);
        }
        
        [Fact]
        public void StressTest_ManyEntitiesWithComponents()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<Health>();
            
            const int entityCount = 1000;
            var entities = new Entity[entityCount];
            
            // Create entities and add components
            for (int i = 0; i < entityCount; i++)
            {
                entities[i] = repo.CreateEntity();
                repo.AddComponent(entities[i], new SimTransform { Position = new WorldPoint(i, (float)(i * 2), (float)(i * 3)) });
                repo.AddComponent(entities[i], new Health { Current = i });
            }
            
            Assert.Equal(entityCount, repo.EntityCount);
            
            // Verify all data
            for (int i = 0; i < entityCount; i++)
            {
                Assert.True(repo.IsAlive(entities[i]));
                Assert.Equal(i, repo.GetComponentRW<SimTransform>(entities[i]).Position.X);
                Assert.Equal(i, repo.GetComponentRW<Health>(entities[i]).Current);
            }
            
            // Destroy half
            for (int i = 0; i < entityCount / 2; i++)
            {
                repo.DestroyEntity(entities[i]);
            }
            
            Assert.Equal(entityCount / 2, repo.EntityCount);
        }
        
        [Fact]
        public void ThreadSafe_ConcurrentEntityCreation()
        {
            using var repo = new EntityRepository();
            
            const int entityCount = 1000;
            var entities = new Entity[entityCount];
            
            System.Threading.Tasks.Parallel.For(0, entityCount, i =>
            {
                entities[i] = repo.CreateEntity();
            });
            
            Assert.Equal(entityCount, repo.EntityCount);
            
            // Verify all entities are alive and unique
            for (int i = 0; i < entityCount; i++)
            {
                Assert.True(repo.IsAlive(entities[i]));
            }
        }
        
        #if FDP_PARANOID_MODE
        [Fact]
        public void AddComponent_DeadEntity_Throws()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            
            var entity = repo.CreateEntity();
            repo.DestroyEntity(entity);
            
            Assert.Throws<InvalidOperationException>(() =>
            {
                repo.AddComponent(entity, new SimTransform { Position = new WorldPoint(1f, 2f, 3f) });
            });
        }
        
        [Fact]
        public void GetComponent_NotPresent_Throws()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            
            var entity = repo.CreateEntity();
            
            Assert.Throws<InvalidOperationException>(() =>
            {
                ref var pos = ref repo.GetComponentRW<SimTransform>(entity);
            });
        }
        
        [Fact]
        public void RemoveComponent_NotPresent_Throws()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            
            var entity = repo.CreateEntity();
            
            Assert.Throws<InvalidOperationException>(() =>
            {
                repo.RemoveComponent<SimTransform>(entity);
            });
        }
        
        [Fact]
        public void DestroyEntity_AlreadyDestroyed_Throws()
        {
            using var repo = new EntityRepository();
            
            var entity = repo.CreateEntity();
            repo.DestroyEntity(entity);
            
            Assert.Throws<InvalidOperationException>(() =>
            {
                repo.DestroyEntity(entity);
            });
        }
        #endif

        // ================================================
        // TASK-E007: BitMask512 hot-mask integration tests
        // ================================================

        // ⭐⭐ CE-16024 — the fixture here WAS [ComponentId(350)] CoverClaim, and 350 is
        //   GlobalComponentIds.CoverClaim — a live production component. ⚠ These two rails want a
        //   component whose id is specifically 350 (they assert the hot-mask bit at that index, which
        //   is BitMask512 word 5), so §4j's "the id value is the subject" applies — but the right
        //   answer is not an exception here: PRODUCTION ALREADY HAS A COMPONENT AT 350. Borrowing
        //   CoverClaim keeps the bit index the rails are about AND removes the squat.
        //   ⭐ R-16000 — the literal 350 is gone from the assertions too; the bit is read from the type.

        [Fact]
        public void AddComponent_SetsHotMaskBit_ForAHighComponentId()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<CoverClaim>();

            var entity = repo.CreateEntity();
            repo.AddComponent(entity, new CoverClaim());

            int bit = ComponentType<CoverClaim>.ID;
            var mask = repo.GetEntityIndex().GetComponentMask(entity.Index);
            Assert.True(mask.IsSet(bit), $"the hot-mask bit for CoverClaim (id {bit}) must be set");
        }

        [Fact]
        public void RemoveComponent_ClearsHotMaskBit_ForAHighComponentId()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<CoverClaim>();

            var entity = repo.CreateEntity();
            repo.AddComponent(entity, new CoverClaim());

            // Confirm bit is set
            int bit = ComponentType<CoverClaim>.ID;
            Assert.True(repo.GetEntityIndex().GetComponentMask(entity.Index).IsSet(bit));

            repo.RemoveComponent<CoverClaim>(entity);

            // Bit must be cleared after removal
            Assert.False(repo.GetEntityIndex().GetComponentMask(entity.Index).IsSet(bit));
        }

        [Fact]
        public void GetRecordableMask_ReturnsBitMask512_WithRegisteredBit()
        {
            using var repo = new EntityRepository();

            // Register the production WeaponState with the default policy, which is recordable.
            repo.RegisterComponent<WeaponState>();

            var mask = repo.GetRecordableMask();

            // ⭐ R-16000 — the bit is the component's id, taken from the registry, NEVER a literal.
            //   (This assertion used to hard-code 164 — the id of the IntComponent fixture that used to
            //   stand here — so it broke the moment the fixture was replaced. A magic number is what
            //   R-16000 forbids; the fix is the registry lookup, not a new literal.)
            int bit = ComponentType<WeaponState>.ID;
            Assert.True(mask.IsSet(bit), $"Recordable component bit {bit} must be set in the recordable mask");
            // The mask is BitMask512 — also confirm it is not empty.
            Assert.False(mask.IsEmpty());
        }
    }
}
