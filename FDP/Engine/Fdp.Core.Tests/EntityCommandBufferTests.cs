using System;
using System.Numerics;
using Xunit;
using Fdp.Core;

namespace Fdp.Tests
{
    public class EntityCommandBufferTests
    {
        /// <summary>⭐ CE-3467 — a unit's memory block (a 4096- or 16384-byte component) deferred by the parallel brain phase plays back byte-identical
        /// (the buffer's old 1024-byte limit threw, so the process died).</summary>
        [ComponentId(500)] public unsafe struct Block4096 { public fixed byte Bytes[4096]; }
        [ComponentId(501)] public unsafe struct Block16384 { public fixed byte Bytes[16384]; }

        [Fact]
        public unsafe void CE3467_ALargeComponent_DeferredByAnEntity_PlaysBackByteIdentical()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<Block4096>();
            repo.RegisterComponent<Block16384>();
            using var ecb = new EntityCommandBuffer();
            var e = repo.CreateEntity();
            var big = new Block4096();
            var huge = new Block16384();
            for (int i = 0; i < 4096; i++) big.Bytes[i] = (byte)(i * 7 + 3);
            for (int i = 0; i < 16384; i++) huge.Bytes[i] = (byte)(i * 13 + 1);
            ecb.AddComponent(e, big);
            ecb.AddComponent(e, huge);
            ecb.Playback(repo);
            var a = repo.GetComponentRO<Block4096>(e);
            var b = repo.GetComponentRO<Block16384>(e);
            for (int i = 0; i < 4096; i++) Assert.Equal((byte)(i * 7 + 3), a.Bytes[i]);
            for (int i = 0; i < 16384; i++) Assert.Equal((byte)(i * 13 + 1), b.Bytes[i]);
        }

        [Fact]
        public void CreateEntity_RecordsAndPlaysback()
        {
            using var repo = new EntityRepository();
            using var ecb = new EntityCommandBuffer();
            
            // Record creation
            ecb.CreateEntity();
            ecb.CreateEntity();
            
            Assert.Equal(0, repo.Query().Build().Count()); // No entities yet
            
            // Playback
            ecb.Playback(repo);
            
            Assert.Equal(2, repo.Query().Build().Count()); // 2 entities created
        }
        
        [Fact]
        public void DestroyEntity_RecordsAndPlaysback()
        {
            using var repo = new EntityRepository();
            using var ecb = new EntityCommandBuffer();
            
            var entity = repo.CreateEntity();
            
            // Record destruction
            ecb.DestroyEntity(entity);
            
            Assert.True(repo.IsAlive(entity)); // Still alive
            
            // Playback
            ecb.Playback(repo);
            
            Assert.False(repo.IsAlive(entity)); // Now destroyed
        }
        
        [Fact]
        public void AddComponent_RecordsAndPlaysback()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            
            using var ecb = new EntityCommandBuffer();
            
            var entity = repo.CreateEntity();
            
            // Record add
            ecb.AddComponent(entity, new SimTransform { Position = new WorldPoint(10f, 20f, 30f) });
            
            Assert.False(repo.HasUnmanagedComponent<SimTransform>(entity)); // Not added yet
            
            // Playback
            ecb.Playback(repo);
            
            Assert.True(repo.HasUnmanagedComponent<SimTransform>(entity)); // Now added
            ref readonly var pos = ref repo.GetComponentRO<SimTransform>(entity);
            Assert.Equal(10f, pos.Position.X);
            Assert.Equal(20f, pos.Position.Y);
            Assert.Equal(30f, pos.Position.Z);
        }
        
        [Fact]
        public void SetComponent_RecordsAndPlaysback()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            
            using var ecb = new EntityCommandBuffer();
            
            var entity = repo.CreateEntity();
            repo.AddComponent(entity, new SimTransform { Position = new WorldPoint(1f, 2f, 3f) });
            
            // Record set
            ecb.SetComponent(entity, new SimTransform { Position = new WorldPoint(100f, 200f, 300f) });
            
            ref readonly var oldPos = ref repo.GetComponentRO<SimTransform>(entity);
            Assert.Equal(1f, oldPos.Position.X); // Still old value
            
            // Playback
            ecb.Playback(repo);
            
            ref readonly var newPos = ref repo.GetComponentRO<SimTransform>(entity);
            Assert.Equal(100f, newPos.Position.X);
            Assert.Equal(200f, newPos.Position.Y);
            Assert.Equal(300f, newPos.Position.Z);
        }
        
        [Fact]
        public void RemoveComponent_RecordsAndPlaysback()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            
            using var ecb = new EntityCommandBuffer();
            
            var entity = repo.CreateEntity();
            repo.AddComponent(entity, new SimTransform { Position = new WorldPoint(10f, 20f, 30f) });
            
            // Record remove
            ecb.RemoveComponent<SimTransform>(entity);
            
            Assert.True(repo.HasUnmanagedComponent<SimTransform>(entity)); // Still has it
            
            // Playback
            ecb.Playback(repo);
            
            Assert.False(repo.HasUnmanagedComponent<SimTransform>(entity)); // Now removed
        }
        
        [Fact]
        public void MultipleOperations_PlaybackInOrder()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SimVelocity>();
            
            using var ecb = new EntityCommandBuffer();
            
            // Record complex sequence
            var e1 = repo.CreateEntity();
            ecb.AddComponent(e1, new SimTransform { Position = new WorldPoint(1f, 2f, 3f) });
            ecb.AddComponent(e1, new SimVelocity { Linear = new Vector3(10f, 20f, 30f) });
            
            var e2 = repo.CreateEntity();
            ecb.AddComponent(e2, new SimTransform { Position = new WorldPoint(100f, 200f, 300f) });
            ecb.DestroyEntity(e2);
            
            // Playback
            ecb.Playback(repo);
            
            // E1 should have both components
            Assert.True(repo.HasUnmanagedComponent<SimTransform>(e1));
            Assert.True(repo.HasUnmanagedComponent<SimVelocity>(e1));
            
            // E2 should be destroyed
            Assert.False(repo.IsAlive(e2));
        }
        
        [Fact]
        public void Playback_ClearsBuffer()
        {
            using var repo = new EntityRepository();
            using var ecb = new EntityCommandBuffer();
            
            ecb.CreateEntity();
            
            Assert.False(ecb.IsEmpty);
            
            ecb.Playback(repo);
            
            Assert.True(ecb.IsEmpty); // Buffer cleared
            Assert.Equal(0, ecb.Size);
        }
        
        [Fact]
        public void Clear_EmptiesBuffer()
        {
            using var repo = new EntityRepository();
            using var ecb = new EntityCommandBuffer();
            
            ecb.CreateEntity();
            ecb.CreateEntity();
            
            Assert.False(ecb.IsEmpty);
            
            ecb.Clear();
            
            Assert.True(ecb.IsEmpty);
            Assert.Equal(0, ecb.Size);
            
            // Playback should do nothing
            ecb.Playback(repo);
            Assert.Equal(0, repo.Query().Build().Count());
        }
        
        [Fact]
        public void CreateEntity_WithPlaceholder_RemapsOnPlayback()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            
            using var ecb = new EntityCommandBuffer();
            
            // Create entity via ECB (returns placeholder)
            Entity placeholder = ecb.CreateEntity();
            ecb.AddComponent(placeholder, new SimTransform { Position = new WorldPoint(42f, 0f, 0f) });
            
            // Placeholder has negative index
            Assert.True(placeholder.Index < 0);
            
            // Playback
            ecb.Playback(repo);
            
            // A real entity should be created with the component
            var realEntity = repo.Query().With<SimTransform>().Build().FirstOrNull();
            Assert.False(realEntity.IsNull);
            
            ref readonly var pos = ref repo.GetComponentRO<SimTransform>(realEntity);
            Assert.Equal(42f, pos.Position.X);
        }
        
        [Fact]
        public async System.Threading.Tasks.Task ECB_ThreadSafeRecording_NotThreadSafePlayback()
        {
            // This test documents the threading model:
            // Recording can be done from multiple threads if each has its own ECB
            // Playback MUST be done on the main thread
            
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            
            using var ecb1 = new EntityCommandBuffer();
            using var ecb2 = new EntityCommandBuffer();
            
            // Simulate parallel recording (each thread has its own buffer)
            await System.Threading.Tasks.Task.Run(() =>
            {
                ecb1.CreateEntity();
                ecb1.CreateEntity();
            });
            
            await System.Threading.Tasks.Task.Run(() =>
            {
                ecb2.CreateEntity();
            });
            
            // Playback on main thread (one at a time)
            ecb1.Playback(repo);
            ecb2.Playback(repo);
            
            Assert.Equal(3, repo.Query().Build().Count());
        }
        
        [Fact]
        public void LargeBuffer_HandlesResize()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            
            using var ecb = new EntityCommandBuffer(initialCapacity: 64); // Start small
            
            // Record many operations to force resize
            for (int i = 0; i < 1000; i++)
            {
                var e = new Entity(i, 1); // Fake entity
                ecb.AddComponent(e, new SimTransform { Position = new WorldPoint(i, (float)(i * 2), (float)(i * 3)) });
            }
            
            Assert.True(ecb.Size > 64); // Buffer resized
        }
    }
}
