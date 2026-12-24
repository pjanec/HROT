using Xunit;
using System.Numerics;
using Fdp.Core;
using System;

namespace Fdp.Tests
{
    public class FdpConfigTests
    {
        [Fact]
        public void Constants_AreCorrect()
        {
            Assert.Equal(1_000_000, FdpConfig.MAX_ENTITIES);
            Assert.Equal(65536, FdpConfig.CHUNK_SIZE_BYTES);
            Assert.Equal(512, FdpConfig.MAX_COMPONENT_TYPES);
        }
        
        [Fact]
        public void GetChunkCapacity_SmallStruct_ReturnsCorrectValue()
        {
            int capacity = FdpConfig.GetChunkCapacity<int>();
            Assert.Equal(16384, capacity);
        }
        
        [Fact]
        public void GetRequiredChunks_CalculatesCorrectly()
        {
            int chunks = FdpConfig.GetRequiredChunks<int>();
            Assert.Equal(62, chunks);
        }
    }
    
    public unsafe class NativeChunkTableTests
    {
        [Fact]
        public void Constructor_InitializesCorrectly()
        {
            using var table = new NativeChunkTable<int>();
            
            Assert.Equal(16384, table.ChunkCapacity);
            Assert.Equal(62, table.TotalChunks);
        }
        
        [Fact]
        public void Indexer_ReadWrite_WorksCorrectly()
        {
            using var table = new NativeChunkTable<int>();
            
            table[0] = 111;
            table[100] = 222;
            table[999999] = 333;
            
            Assert.Equal(111, table[0]);
            Assert.Equal(222, table[100]);
            Assert.Equal(333, table[999999]);
        }
        
        [Fact]
        public void PopulationTracking_Works()
        {
            using var table = new NativeChunkTable<int>();
            
            table[0] = 1;
            
            Assert.Equal(0, table.GetPopulationCount(0));
            
            table.IncrementPopulation(0);
            Assert.Equal(1, table.GetPopulationCount(0));
            
            table.DecrementPopulation(0);
            Assert.Equal(0, table.GetPopulationCount(0));
        }
        
        [Fact]
        public void GetChunk_ReturnsCorrectChunk()
        {
            using var table = new NativeChunkTable<int>();
            
            table[0] = 123;
            
            var chunk = table.GetChunk(0);
            Assert.False(chunk.IsNull);
            Assert.Equal(16384, chunk.Capacity);
            Assert.Equal(123, chunk[0]);
        }
        
        [Fact]
        public void TryDecommitChunk_EmptyChunk_Succeeds()
        {
            using var table = new NativeChunkTable<int>();
            
            table[0] = 1;
            Assert.True(table.IsChunkCommitted(0));
            
            bool decommitted = table.TryDecommitChunk(0);
            Assert.True(decommitted);
            Assert.False(table.IsChunkCommitted(0));
        }
        
        [Fact]
        public void ThreadSafe_ConcurrentAllocation_Works()
        {
            using var table = new NativeChunkTable<int>();
            
            System.Threading.Tasks.Parallel.For(0, 10, i =>
            {
                int entityId = i * 16384;
                table[entityId] = i * 100;
            });
            
            var stats = table.GetMemoryStats();
            Assert.Equal(10, stats.CommittedChunks);
            
            for (int i = 0; i < 10; i++)
            {
                Assert.Equal(i * 100, table[i * 16384]);
            }
        }
        
        #region Flight Recorder Primitives
        
        [Fact]
        public void SanitizeChunk_DeadSlots_ZeroesMemory()
        {
            // Arrange
            using var table = new NativeChunkTable<SimTransform>();
            
            // Write data to slots 0, 1, 2
            table[0] = new SimTransform { Position = new WorldPoint(1f, 2f, 3f) };
            table[1] = new SimTransform { Position = new WorldPoint(4f, 5f, 6f) };
            table[2] = new SimTransform { Position = new WorldPoint(7f, 8f, 9f) };
            
            // Create liveness mask: slot 0 alive, slot 1 dead, slot 2 alive
            int capacity = table.ChunkCapacity;
            Span<bool> liveness = stackalloc bool[capacity];
            liveness[0] = true;  // Alive
            liveness[1] = false; // Dead - should be zeroed
            liveness[2] = true;  // Alive
            
            // Act
            table.SanitizeChunk(0, liveness);
            
            // Assert
            ref readonly var pos0 = ref table.GetRefRO(0);
            Assert.Equal(1f, pos0.Position.X); // Alive - should be unchanged
            Assert.Equal(2f, pos0.Position.Y);
            Assert.Equal(3f, pos0.Position.Z);
            
            ref readonly var pos1 = ref table.GetRefRO(1);
            Assert.Equal(0f, pos1.Position.X); // Dead - should be zeroed
            Assert.Equal(0f, pos1.Position.Y);
            Assert.Equal(0f, pos1.Position.Z);
            
            ref readonly var pos2 = ref table.GetRefRO(2);
            Assert.Equal(7f, pos2.Position.X); // Alive - should be unchanged
            Assert.Equal(8f, pos2.Position.Y);
            Assert.Equal(9f, pos2.Position.Z);
        }
        
        [Fact]
        public void SanitizeChunk_AllDead_ZeroesEntireChunk()
        {
            // Arrange
            using var table = new NativeChunkTable<SimTransform>();
            
            // Fill first few slots with data
            for (int i = 0; i < 10; i++)
            {
                table[i] = new SimTransform { Position = new WorldPoint((float)(i * 10), (float)(i * 20), (float)(i * 30)) };
            }
            
            // Create liveness mask with all false (all dead)
            int capacity = table.ChunkCapacity;
            Span<bool> liveness = stackalloc bool[capacity];
            // All default to false
            
            // Act
            table.SanitizeChunk(0, liveness);
            
            // Assert - all slots should be zeroed
            for (int i = 0; i < 10; i++)
            {
                ref readonly var pos = ref table.GetRefRO(i);
                Assert.Equal(0f, pos.Position.X);
                Assert.Equal(0f, pos.Position.Y);
                Assert.Equal(0f, pos.Position.Z);
            }
        }
        
        [Fact]
        public void SanitizeChunk_AllAlive_PreservesAllData()
        {
            // Arrange
            using var table = new NativeChunkTable<SimTransform>();
            
            // Fill first few slots
            for (int i = 0; i < 10; i++)
            {
                table[i] = new SimTransform { Position = new WorldPoint((float)(i * 10), (float)(i * 20), (float)(i * 30)) };
            }
            
            // Create liveness mask with all true (all alive)
            int capacity = table.ChunkCapacity;
            Span<bool> liveness = stackalloc bool[capacity];
            for (int i = 0; i < capacity; i++)
            {
                liveness[i] = true;
            }
            
            // Act
            table.SanitizeChunk(0, liveness);
            
            // Assert - all data should be preserved
            for (int i = 0; i < 10; i++)
            {
                ref readonly var pos = ref table.GetRefRO(i);
                Assert.Equal(i * 10f, pos.Position.X);
                Assert.Equal(i * 20f, pos.Position.Y);
                Assert.Equal(i * 30f, pos.Position.Z);
            }
        }
        
        [Fact]
        public void CopyChunkToBuffer_ReturnsCorrectSize()
        {
            // Arrange
            using var table = new NativeChunkTable<SimTransform>();
            table[0] = new SimTransform { Position = new WorldPoint(1f, 2f, 3f) };
            
            byte[] buffer = new byte[FdpConfig.CHUNK_SIZE_BYTES];
            
            // Act
            int bytesCopied = table.CopyChunkToBuffer(0, buffer);
            
            // Assert
            Assert.Equal(FdpConfig.CHUNK_SIZE_BYTES, bytesCopied);
        }
        
        [Fact]
        public void CopyChunkToBuffer_UncommittedChunk_ReturnsZero()
        {
            // Arrange
            using var table = new NativeChunkTable<SimTransform>();
            byte[] buffer = new byte[FdpConfig.CHUNK_SIZE_BYTES];
            
            // Act - try to copy chunk 10 which was never allocated
            int bytesCopied = table.CopyChunkToBuffer(10, buffer);
            
            // Assert
            Assert.Equal(0, bytesCopied);
        }
        
        [Fact]
        public void CopyChunkToBuffer_CopiesActualData()
        {
            // Arrange
            using var table = new NativeChunkTable<SimTransform>();
            
            // Write known data
            table[0] = new SimTransform { Position = new WorldPoint(123f, 456f, 789f) };
            table[1] = new SimTransform { Position = new WorldPoint(111f, 222f, 333f) };
            
            byte[] buffer = new byte[FdpConfig.CHUNK_SIZE_BYTES];
            
            // Act
            int bytesCopied = table.CopyChunkToBuffer(0, buffer);
            
            // Assert - verify data was actually copied
            Assert.True(bytesCopied > 0);
            
            // Read back the first SimTransform from buffer
            unsafe
            {
                fixed (byte* ptr = buffer)
                {
                    SimTransform* positions = (SimTransform*)ptr;
                    Assert.Equal(123f, positions[0].Position.X);
                    Assert.Equal(456f, positions[0].Position.Y);
                    Assert.Equal(789f, positions[0].Position.Z);
                    
                    Assert.Equal(111f, positions[1].Position.X);
                    Assert.Equal(222f, positions[1].Position.Y);
                    Assert.Equal(333f, positions[1].Position.Z);
                }
            }
        }
        
        [Fact]
        public void RestoreChunkFromBuffer_RestoresData()
        {
            // Arrange
            using var table = new NativeChunkTable<SimTransform>();
            
            // Create source data
            byte[] buffer = new byte[FdpConfig.CHUNK_SIZE_BYTES];
            unsafe
            {
                fixed (byte* ptr = buffer)
                {
                    SimTransform* positions = (SimTransform*)ptr;
                    positions[0] = new SimTransform { Position = new WorldPoint(10f, 20f, 30f) };
                    positions[1] = new SimTransform { Position = new WorldPoint(40f, 50f, 60f) };
                    positions[2] = new SimTransform { Position = new WorldPoint(70f, 80f, 90f) };
                }
            }
            
            // Act
            table.RestoreChunkFromBuffer(0, buffer);
            
            // Assert - data should be restored
            ref readonly var pos0 = ref table.GetRefRO(0);
            Assert.Equal(10f, pos0.Position.X);
            Assert.Equal(20f, pos0.Position.Y);
            Assert.Equal(30f, pos0.Position.Z);
            
            ref readonly var pos1 = ref table.GetRefRO(1);
            Assert.Equal(40f, pos1.Position.X);
            Assert.Equal(50f, pos1.Position.Y);
            Assert.Equal(60f, pos1.Position.Z);
            
            ref readonly var pos2 = ref table.GetRefRO(2);
            Assert.Equal(70f, pos2.Position.X);
            Assert.Equal(80f, pos2.Position.Y);
            Assert.Equal(90f, pos2.Position.Z);
        }
        
        [Fact]
        public void CopyAndRestore_RoundTrip_PreservesData()
        {
            // Arrange
            using var sourceTable = new NativeChunkTable<SimTransform>();
            using var targetTable = new NativeChunkTable<SimTransform>();
            
            // Write test data to source
            for (int i = 0; i < 100; i++)
            {
                sourceTable[i] = new SimTransform { Position = new WorldPoint(i * 1.1f, i * 2.2f, i * 3.3f) };
            }
            
            byte[] buffer = new byte[FdpConfig.CHUNK_SIZE_BYTES];
            
            // Act - Copy from source
            int bytesCopied = sourceTable.CopyChunkToBuffer(0, buffer);
            Assert.True(bytesCopied > 0);
            
            // Restore to target
            targetTable.RestoreChunkFromBuffer(0, buffer);
            
            // Assert - target should match source
            for (int i = 0; i < 100; i++)
            {
                ref readonly var source = ref sourceTable.GetRefRO(i);
                ref readonly var target = ref targetTable.GetRefRO(i);
                
                Assert.Equal(source.Position.X, target.Position.X);
                Assert.Equal(source.Position.Y, target.Position.Y);
                Assert.Equal(source.Position.Z, target.Position.Z);
            }
        }
        
        [Fact]
        public void SanitizeAndCopy_ProducesCleanSnapshot()
        {
            // Arrange
            using var table = new NativeChunkTable<SimTransform>();
            
            // Write data with gaps (simulating destroyed entities)
            table[0] = new SimTransform { Position = new WorldPoint(1f, 2f, 3f) };
            table[1] = new SimTransform { Position = new WorldPoint(999f, 999f, 999f) }; // This will be marked dead
            table[2] = new SimTransform { Position = new WorldPoint(4f, 5f, 6f) };
            
            // Liveness: 0=alive, 1=dead, 2=alive
            int capacity = table.ChunkCapacity;
            Span<bool> liveness = stackalloc bool[capacity];
            liveness[0] = true;
            liveness[1] = false; // Dead slot
            liveness[2] = true;
            
            // Act - Sanitize then copy
            table.SanitizeChunk(0, liveness);
            
            byte[] buffer = new byte[FdpConfig.CHUNK_SIZE_BYTES];
            table.CopyChunkToBuffer(0, buffer);
            
            // Assert - Verify the buffer has clean data
            unsafe
            {
                fixed (byte* ptr = buffer)
                {
                    SimTransform* positions = (SimTransform*)ptr;
                    
                    // Slot 0 should have data
                    Assert.Equal(1f, positions[0].Position.X);
                    
                    // Slot 1 should be zeroed
                    Assert.Equal(0f, positions[1].Position.X);
                    Assert.Equal(0f, positions[1].Position.Y);
                    Assert.Equal(0f, positions[1].Position.Z);
                    
                    // Slot 2 should have data
                    Assert.Equal(4f, positions[2].Position.X);
                }
            }
        }
        
        [Fact]
        public void RestoreChunkFromBuffer_OverwritesPreviousData()
        {
            // Arrange
            using var table = new NativeChunkTable<SimTransform>();
            
            // Write initial data
            table[0] = new SimTransform { Position = new WorldPoint(100f, 200f, 300f) };
            
            // Create new buffer with different data
            byte[] buffer = new byte[FdpConfig.CHUNK_SIZE_BYTES];
            unsafe
            {
                fixed (byte* ptr = buffer)
                {
                    SimTransform* positions = (SimTransform*)ptr;
                    positions[0] = new SimTransform { Position = new WorldPoint(1f, 2f, 3f) };
                }
            }
            
            // Act - Restore overwrites
            table.RestoreChunkFromBuffer(0, buffer);
            
            // Assert - Old data should be completely replaced
            ref readonly var pos = ref table.GetRefRO(0);
            Assert.Equal(1f, pos.Position.X);
            Assert.Equal(2f, pos.Position.Y);
            Assert.Equal(3f, pos.Position.Z);
        }
        
        #endregion
    }
}
