using Xunit;
using System.Numerics;
using Fdp.Toolkit.Combat.Components;
using Fdp.Core;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Fdp.Tests
{
    [Collection("ComponentTests")]
    public class ChunkIterationTests
    {
        public ChunkIterationTests()
        {
            ComponentTypeRegistry.Clear();
        }
        
        // ================================================
        // CHUNK ITERATION TESTS
        // ================================================
        
        [Fact]
        public void ForEachChunked_MatchesSameAsForEach()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SimVelocity>();
            
            // Create entities across multiple chunks
            for (int i = 0; i < 1000; i++)
            {
                var e = repo.CreateEntity();
                repo.AddComponent(e, new SimTransform { Position = new WorldPoint(i, i, i) });
                
                if (i % 2 == 0)
                {
                    repo.AddComponent(e, new SimVelocity { Linear = new Vector3(1f, 1f, 1f) });
                }
            }
            
            var query = repo.Query().With<SimTransform>().With<SimVelocity>().Build();
            
            // Collect with ForEach
            var resultsForEach = new List<Entity>();
            foreach (var e in query)
            {
                resultsForEach.Add(e);
            }
            
            // Collect with ForEachChunked
            var resultsChunked = new List<Entity>();
            query.ForEachChunked(e => resultsChunked.Add(e));
            
            // Should be same entities
            Assert.Equal(resultsForEach.Count, resultsChunked.Count);
            Assert.Equal(500, resultsForEach.Count);
            
            // Sort for comparison (order might differ)
            var sorted1 = resultsForEach.OrderBy(e => e.Index).ToList();
            var sorted2 = resultsChunked.OrderBy(e => e.Index).ToList();
            
            for (int i = 0; i < sorted1.Count; i++)
            {
                Assert.Equal(sorted1[i], sorted2[i]);
            }
        }
        
        [Fact]
        public void ForEachChunked_SkipsEmptyChunks()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            
            // Create entities only in specific chunks
            // Chunk 0: entities 0-16383
            var e1 = repo.CreateEntity();  // Index 0
            repo.AddComponent(e1, new SimTransform { Position = new WorldPoint(1f, 1f, 1f) });
            
            // Skip many indices to go to a different chunk
            // Force allocation at high index to create gap
            for (int i = 0; i < 100000; i += 20000)
            {
                var e = repo.CreateEntity();
                repo.AddComponent(e, new SimTransform { Position = new WorldPoint(i, i, i) });
            }
            
            var query = repo.Query().With<SimTransform>().Build();
            
            int count = 0;
            query.ForEachChunked(e => count++);
            
            Assert.True(count >= 6); // Should find all placed entities
        }
        
        [Fact]
        public void ForEachParallel_ProcessesAllEntities()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            
            // Create 1000 entities
            for (int i = 0; i < 1000; i++)
            {
                var e = repo.CreateEntity();
                repo.AddComponent(e, new SimTransform { Position = new WorldPoint(i, i, i) });
            }
            
            var query = repo.Query().With<SimTransform>().Build();
            
            // Collect with parallel (thread-safe collection)
            var results = new System.Collections.Concurrent.ConcurrentBag<Entity>();
            query.ForEachParallel(e => results.Add(e));
            
            Assert.Equal(1000, results.Count);
        }
        
        [Fact]
        public void ForEachParallel_MatchesSequentialResults()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SimVelocity>();
            
            for (int i = 0; i < 500; i++)
            {
                var e = repo.CreateEntity();
                repo.AddComponent(e, new SimTransform { Position = new WorldPoint(i, i, i) });
                repo.AddComponent(e, new SimVelocity { Linear = new Vector3(1f, 1f, 1f) });
            }
            
            var query = repo.Query().With<SimTransform>().With<SimVelocity>().Build();
            
            // Sequential
            var seqResults = new List<Entity>();
            foreach (var e in query)
            {
                seqResults.Add(e);
            }
            
            // Parallel
            var parResults = new System.Collections.Concurrent.ConcurrentBag<Entity>();
            query.ForEachParallel(e => parResults.Add(e));
            
            Assert.Equal(seqResults.Count, parResults.Count);
            
            // Verify all entities present
            var seqSet = new HashSet<Entity>(seqResults);
            foreach (var e in parResults)
            {
                Assert.Contains(e, seqSet);
            }
        }
        
        [Fact]
        public void ForEachParallel_CanModifyComponentsIndependently()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<Health>();
            
            // Create entities
            for (int i = 0; i < 1000; i++)
            {
                var e = repo.CreateEntity();
                repo.AddComponent(e, new SimTransform { Position = new WorldPoint(0f, 0f, 0f) });
                repo.AddComponent(e, new Health { Current = 100 });
            }
            
            var query = repo.Query().With<SimTransform>().With<Health>().Build();
            
            // Parallel update (each entity independent)
            query.ForEachParallel(e =>
            {
                ref var pos = ref repo.GetComponentRW<SimTransform>(e);
                ref var hp = ref repo.GetComponentRW<Health>(e);
                
                pos.Position.X = e.Index;
                hp.Current = e.Index * 10;
            });
            
            // Verify all updates
            foreach (var e in query)
            {
                ref var pos = ref repo.GetComponentRW<SimTransform>(e);
                ref var hp = ref repo.GetComponentRW<Health>(e);
                
                Assert.Equal(e.Index, pos.Position.X);
                Assert.Equal((float)(e.Index * 10), hp.Current);
            }
        }
        
        // ================================================
        // PERFORMANCE COMPARISON TESTS
        // ================================================
        
        [Fact]
        public void Performance_ChunkedVsRegular_10KEntities()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SimVelocity>();
            
            // Create 10K entities
            for (int i = 0; i < 10_000; i++)
            {
                var e = repo.CreateEntity();
                repo.AddComponent(e, new SimTransform { Position = new WorldPoint(i, i, i) });
                repo.AddComponent(e, new SimVelocity { Linear = new Vector3(1f, 1f, 1f) });
            }
            
            var query = repo.Query().With<SimTransform>().With<SimVelocity>().Build();
            
            // Both should process same number of entities
            int countRegular = 0;
            foreach (var e in query)
            {
                countRegular++;
            }
            
            int countChunked = 0;
            query.ForEachChunked(e => countChunked++);
            
            Assert.Equal(countRegular, countChunked);
            Assert.Equal(10_000, countRegular);
        }
        
        [Fact]
        public void ChunkedIteration_WithSparseData()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<Health>();
            
            // Create sparse entities (only 10% match)
            for (int i = 0; i < 1000; i++)
            {
                var e = repo.CreateEntity();
                repo.AddComponent(e, new SimTransform { Position = new WorldPoint(i, i, i) });
                
                if (i % 10 == 0)
                {
                    repo.AddComponent(e, new Health { Current = 100 });
                }
            }
            
            // Query for rare combination
            var query = repo.Query()
                .With<SimTransform>()
                .With<Health>()
                .Build();
            
            int count = 0;
            query.ForEachChunked(e => count++);
            
            Assert.Equal(100, count);
        }
        
        [Fact]
        public void ChunkedIteration_EmptyQuery_NoErrors()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SimVelocity>();
            
            // Create entities that don't match
            for (int i = 0; i < 100; i++)
            {
                var e = repo.CreateEntity();
                repo.AddComponent(e, new SimTransform { Position = new WorldPoint(i, i, i) });
            }
            
            // Query for component that doesn't exist
            var query = repo.Query().With<SimVelocity>().Build();
            
            int count = 0;
            query.ForEachChunked(e => count++);
            
            Assert.Equal(0, count);
        }
        
        [Fact]
        public void ParallelIteration_ThreadSafety_NoDataRaces()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            
            // Create entities
            var entities = new Entity[1000];
            for (int i = 0; i < 1000; i++)
            {
                entities[i] = repo.CreateEntity();
                repo.AddComponent(entities[i], new SimTransform { Position = new WorldPoint(0f, 0f, 0f) });
            }
            
            var query = repo.Query().With<SimTransform>().Build();
            
            // Each entity gets unique value
            query.ForEachParallel(e =>
            {
                ref var pos = ref repo.GetComponentRW<SimTransform>(e);
                pos.Position.X = e.Index;
                pos.Position.Y = e.Index * 2;
                pos.Position.Z = e.Index * 3;
            });
            
            // Verify no corruption
            for (int i = 0; i < 1000; i++)
            {
                ref var pos = ref repo.GetComponentRW<SimTransform>(entities[i]);
                Assert.Equal(i, pos.Position.X);
                Assert.Equal(i * 2, pos.Position.Y);
                Assert.Equal(i * 3, pos.Position.Z);
            }
        }
        
        [Fact]
        public void ChunkedIteration_WithDestroyedEntities()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            
            var entities = new List<Entity>();
            for (int i = 0; i < 100; i++)
            {
                var e = repo.CreateEntity();
                repo.AddComponent(e, new SimTransform { Position = new WorldPoint(i, i, i) });
                entities.Add(e);
            }
            
            // Destroy every other entity
            for (int i = 0; i < entities.Count; i += 2)
            {
                repo.DestroyEntity(entities[i]);
            }
            
            var query = repo.Query().With<SimTransform>().Build();
            
            int count = 0;
            query.ForEachChunked(e => count++);
            
            Assert.Equal(50, count);
        }

        /// <summary>⭐ POC 4 J-2 — <see cref="EntityQuery.ForEachParallel"/> runs on THE worker pool (FdpWorkerPool): every entity once, on worker
        /// threads, and 0 B per call once warm (the action is the caller's cached delegate). 🔴 Red-proof: the work object not reused
        /// (<c>Rent</c> always allocates) ⇒ the call allocates.</summary>
        [Fact]
        public void J2_ForEachParallel_RunsOnThePool_EveryEntityOnce_AndAllocatesNothingWhenWarm()
        {
            Fdp.Core.Jobs.FdpWorkerPool.Resize(4);
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            for (int i = 0; i < 20000; i++) { var e = repo.CreateEntity(); repo.AddComponent(e, new SimTransform { Position = new WorldPoint(i, 0f, 0f) }); }
            var query = repo.Query().With<SimTransform>().Build();

            var seen = new int[20000];
            long workersBefore = Fdp.Core.Jobs.FdpWorkerPool.Shared.FrameBatchesOnWorkers;
            Action<Entity> mark = e => System.Threading.Interlocked.Increment(ref seen[e.Index]);
            query.ForEachParallel(mark);
            Assert.All(seen, n => Assert.Equal(1, n));
            Assert.True(Fdp.Core.Jobs.FdpWorkerPool.Shared.FrameBatchesOnWorkers > workersBefore, "no batch ran on a pool worker");

            long sum = 0;
            Action<Entity> add = e => System.Threading.Interlocked.Add(ref sum, 1);
            for (int w = 0; w < 30; w++) query.ForEachParallel(add);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int r = 0; r < 20; r++) query.ForEachParallel(add);
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
            Assert.Equal(50L * 20000, System.Threading.Interlocked.Read(ref sum));
        }
    }
}
