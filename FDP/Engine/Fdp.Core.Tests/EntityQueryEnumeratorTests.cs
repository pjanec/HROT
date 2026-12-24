using System;
using Xunit;
using Fdp.Core;

namespace Fdp.Tests
{
    public class EntityQueryEnumeratorTests
    {
        // ⭐ CE-16024 — PRODUCTION components, not fixtures: SimTransform / SimVelocity / EpisodeTag.
        //   A bare `new EntityRepository()` registers no systems, so nothing can act on them, and this
        //   test needs only three DISTINCT types to combine in queries (DESIGN_Tests_Use_Production_Components §4a).

        [Fact]
        public void Enumerator_IteratesAllMatches()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            
            // Create 100 entities
            for (int i = 0; i < 100; i++)
            {
                var e = repo.CreateEntity();
                
                // 50 match (even indices)
                if (i % 2 == 0)
                {
                    repo.AddComponent(e, new SimTransform { Position = new WorldPoint(i, 0f, 0f) });
                }
            }
            
            var query = repo.Query().With<SimTransform>().Build();
            
            int count = 0;
            foreach (var e in query)
            {
                Assert.True(repo.HasComponent<SimTransform>(e));
                count++;
            }
            
            Assert.Equal(50, count);
        }

        [Fact]
        public void Enumerator_SkipsNonMatches()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SimVelocity>();
            
            // 1. With SimTransform (Should match)
            repo.AddComponent(repo.CreateEntity(), new SimTransform());
            
            // 2. With SimVelocity (Should NOT match)
            repo.AddComponent(repo.CreateEntity(), new SimVelocity());
            
            // 3. With SimTransform + SimVelocity (Should match)
            var e3 = repo.CreateEntity();
            repo.AddComponent(e3, new SimTransform());
            repo.AddComponent(e3, new SimVelocity());
            
            // 4. Empty (Should NOT match)
            repo.CreateEntity();
            
            var query = repo.Query().With<SimTransform>().Build();
            
            int count = 0;
            foreach (var e in query)
            {
                Assert.True(repo.HasComponent<SimTransform>(e));
                count++;
            }
            
            Assert.Equal(2, count);
        }

        [Fact]
        public void Enumerator_EmptyQuery_ReturnsFalseImmediately()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            
            var query = repo.Query().With<SimTransform>().Build();
            
            foreach (var e in query)
            {
                Assert.Fail("Should not iterate");
            }
        }

        [Fact]
        public void Enumerator_HandlesGaps()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            
            // Create 10 entities
            var entities = new Entity[10];
            for (int i = 0; i < 10; i++)
            {
                entities[i] = repo.CreateEntity();
                repo.AddComponent(entities[i], new SimTransform { Position = new WorldPoint(i, 0f, 0f) });
            }
            
            // Destroy indices 2, 5, 8
            repo.DestroyEntity(entities[2]);
            repo.DestroyEntity(entities[5]);
            repo.DestroyEntity(entities[8]);
            
            var query = repo.Query().With<SimTransform>().Build();
            
            int count = 0;
            foreach (var e in query)
            {
                Assert.True(repo.IsAlive(e));
                Assert.True(repo.HasComponent<SimTransform>(e));
                
                // Ensure destroyed ones are skipped
                int index = e.Index;
                Assert.NotEqual(2, index);
                Assert.NotEqual(5, index);
                Assert.NotEqual(8, index);
                
                count++;
            }
            
            Assert.Equal(7, count);
        }
    }
}
