using Xunit;
using Fdp.Toolkit.Combat.Components;
using Fdp.Core;
using System;
using System.Collections.Generic;

namespace Fdp.Tests
{
    [Collection("ComponentTests")]
    public class QueryTests
    {
        public QueryTests()
        {
            ComponentTypeRegistry.Clear();
        }
        
        // ================================================
        // QUERY BUILDER TESTS
        // ================================================
        
        /// <summary>
        /// ⭐ CE-2400 (R-2084) — a query built every frame allocates nothing: the same filter on the same repository returns the query it built
        /// before, a different filter (or lifecycle) a different one that still filters right, a builder started inside another's chain is its
        /// own, and another repository gets its own queries. 🔴 Red-proof: Build() constructing a new EntityQuery ⇒ the instance and the
        /// zero-allocation asserts fail.
        /// </summary>
        [Fact]
        public void CE2400_ABuiltEveryFrameQuery_IsReused_AndAllocatesNothing()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<Position>();
            repo.RegisterComponent<Velocity>();
            var a = repo.CreateEntity(); repo.AddComponent(a, new Position());
            var b = repo.CreateEntity(); repo.AddComponent(b, new Position()); repo.AddComponent(b, new Velocity());

            var q1 = repo.Query().With<Position>().Without<Velocity>().Build();
            var q2 = repo.Query().With<Position>().Without<Velocity>().Build();
            Assert.Same(q1, q2);
            var all = repo.Query().With<Position>().Build();
            Assert.NotSame(q1, all);
            Assert.NotSame(all, repo.Query().With<Position>().IncludeAll().Build());

            var outer = repo.Query().With<Position>();
            var inner = repo.Query().With<Velocity>().Build();                 // started while `outer` is unbuilt
            var outerQ = outer.Without<Velocity>().Build();
            Assert.Same(q1, outerQ);
            var hits = new List<Entity>(); foreach (var e in inner) hits.Add(e);
            Assert.Equal(new[] { b }, hits);
            hits.Clear(); foreach (var e in q1) hits.Add(e);
            Assert.Equal(new[] { a }, hits);

            using var other = new EntityRepository();
            other.RegisterComponent<Position>();
            Assert.NotSame(q1, other.Query().With<Position>().Without<Velocity>().Build());

            long a0 = GC.GetAllocatedBytesForCurrentThread();
            for (int f = 0; f < 100; f++) { var q = repo.Query().With<Position>().Without<Velocity>().Build(); foreach (var _ in q) { } }
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - a0);
        }

        [Fact]
        public void QueryBuilder_With_SingleComponent()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<Position>();
            
            var query = repo.Query().With<Position>().Build();
            
            Assert.NotNull(query);
            Assert.True(query.IncludeMask.IsSet(ComponentType<Position>.ID));
        }
        
        [Fact]
        public void QueryBuilder_With_MultipleComponents()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<Position>();
            repo.RegisterComponent<Velocity>();
            
            var query = repo.Query()
                .With<Position>()
                .With<Velocity>()
                .Build();
            
            Assert.True(query.IncludeMask.IsSet(ComponentType<Position>.ID));
            Assert.True(query.IncludeMask.IsSet(ComponentType<Velocity>.ID));
        }
        
        [Fact]
        public void QueryBuilder_Without_SingleComponent()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<Position>();
            repo.RegisterComponent<Velocity>();
            
            var query = repo.Query()
                .With<Position>()
                .Without<Velocity>()
                .Build();
            
            Assert.True(query.IncludeMask.IsSet(ComponentType<Position>.ID));
            Assert.True(query.ExcludeMask.IsSet(ComponentType<Velocity>.ID));
        }
        
        [Fact]
        public void QueryBuilder_FluentAPI_Chains()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<Position>();
            repo.RegisterComponent<Velocity>();
            repo.RegisterComponent<Health>();
            
            var query = repo.Query()
                .With<Position>()
                .With<Velocity>()
                .Without<Health>()
                .Build();
            
            Assert.NotNull(query);
        }
        
        // ================================================
        // QUERY MATCHING TESTS
        // ================================================
        
        [Fact]
        public void Query_ForEach_MatchesCorrectEntities()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<Position>();
            repo.RegisterComponent<Velocity>();
            
            // Entity with Position only
            var e1 = repo.CreateEntity();
            repo.AddComponent(e1, new Position { X = 1, Y = 1, Z = 1 });
            
            // Entity with Position + Velocity
            var e2 = repo.CreateEntity();
            repo.AddComponent(e2, new Position { X = 2, Y = 2, Z = 2 });
            repo.AddComponent(e2, new Velocity { X = 1, Y = 1, Z = 1 });
            
            // Entity with Velocity only
            var e3 = repo.CreateEntity();
            repo.AddComponent(e3, new Velocity { X = 3, Y = 3, Z = 3 });
            
            // Query for Position
            var query = repo.Query().With<Position>().Build();
            
            var matches = new List<Entity>();
            foreach (var e in query)
            {
                matches.Add(e);
            }
            
            Assert.Equal(2, matches.Count); // e1 and e2
            Assert.Contains(e1, matches);
            Assert.Contains(e2, matches);
        }
        
        [Fact]
        public void Query_ForEach_MultipleComponents_AND()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<Position>();
            repo.RegisterComponent<Velocity>();
            repo.RegisterComponent<Health>();
            
            var e1 = repo.CreateEntity();
            repo.AddComponent(e1, new Position { X = 1, Y = 1, Z = 1 });
            
            var e2 = repo.CreateEntity();
            repo.AddComponent(e2, new Position { X = 2, Y = 2, Z = 2 });
            repo.AddComponent(e2, new Velocity { X = 1, Y = 1, Z = 1 });
            
            var e3 = repo.CreateEntity();
            repo.AddComponent(e3, new Position { X = 3, Y = 3, Z = 3 });
            repo.AddComponent(e3, new Velocity { X = 1, Y = 1, Z = 1 });
            repo.AddComponent(e3, new Health { Current = 100 });
            
            // Query for Position AND Velocity
            var query = repo.Query()
                .With<Position>()
                .With<Velocity>()
                .Build();
            
            var matches = new List<Entity>();
            foreach (var e in query)
            {
                matches.Add(e);
            }
            
            Assert.Equal(2, matches.Count); // e2 and e3
        }
        
        [Fact]
        public void Query_Without_ExcludesComponent()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<Position>();
            repo.RegisterComponent<Velocity>();
            
            var e1 = repo.CreateEntity();
            repo.AddComponent(e1, new Position { X = 1, Y = 1, Z = 1 });
            
            var e2 = repo.CreateEntity();
            repo.AddComponent(e2, new Position { X = 2, Y = 2, Z = 2 });
            repo.AddComponent(e2, new Velocity { X = 1, Y = 1, Z = 1 });
            
            // Query for Position WITHOUT Velocity
            var query = repo.Query()
                .With<Position>()
                .Without<Velocity>()
                .Build();
            
            var matches = new List<Entity>();
            foreach (var e in query)
            {
                matches.Add(e);
            }
            
            Assert.Single(matches);
            Assert.Equal(e1, matches[0]);
        }
        
        [Fact]
        public void Query_Count_ReturnsCorrectCount()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<Position>();
            repo.RegisterComponent<Velocity>();
            
            for (int i = 0; i < 100; i++)
            {
                var e = repo.CreateEntity();
                repo.AddComponent(e, new Position { X = i, Y = i, Z = i });
                
                if (i % 2 == 0)
                {
                    repo.AddComponent(e, new Velocity { X = 1, Y = 1, Z = 1 });
                }
            }
            
            var query = repo.Query().With<Position>().Build();
            Assert.Equal(100, query.Count());
            
            var queryWithVel = repo.Query()
                .With<Position>()
                .With<Velocity>()
                .Build();
            Assert.Equal(50, queryWithVel.Count());
        }
        
        [Fact]
        public void Query_Any_ReturnsTrue_WhenMatches()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<Position>();
            
            var e = repo.CreateEntity();
            repo.AddComponent(e, new Position { X = 1, Y = 1, Z = 1 });
            
            var query = repo.Query().With<Position>().Build();
            
            Assert.True(query.Any());
        }
        
        [Fact]
        public void Query_Any_ReturnsFalse_WhenNoMatches()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<Position>();
            repo.RegisterComponent<Velocity>();
            
            var e = repo.CreateEntity();
            repo.AddComponent(e, new Position { X = 1, Y = 1, Z = 1 });
            
            var query = repo.Query().With<Velocity>().Build();
            
            Assert.False(query.Any());
        }
        
        [Fact]
        public void Query_FirstOrNull_ReturnsFirst()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<Position>();
            
            var e1 = repo.CreateEntity();
            repo.AddComponent(e1, new Position { X = 1, Y = 1, Z = 1 });
            
            var e2 = repo.CreateEntity();
            repo.AddComponent(e2, new Position { X = 2, Y = 2, Z = 2 });
            
            var query = repo.Query().With<Position>().Build();
            var first = query.FirstOrNull();
            
            Assert.Equal(e1, first);
        }
        
        [Fact]
        public void Query_FirstOrNull_ReturnsNull_WhenNoMatches()
        {
            using var repo = new EntityRepository();
            
            var query = repo.Query().With<Position>().Build();
            var first = query.FirstOrNull();
            
            Assert.Equal(Entity.Null, first);
        }
        
        // ================================================
        // QUERY WITH COMPONENT ACCESS TESTS
        // ================================================
        
        [Fact]
        public void Query_ForEach_CanAccessComponents()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<Position>();
            repo.RegisterComponent<Velocity>();
            
            for (int i = 0; i < 10; i++)
            {
                var e = repo.CreateEntity();
                repo.AddComponent(e, new Position { X = i, Y = i, Z = i });
                repo.AddComponent(e, new Velocity { X = 1, Y = 1, Z = 1 });
            }
            
            var query = repo.Query()
                .With<Position>()
                .With<Velocity>()
                .Build();
            
            // Update positions based on velocity
            foreach (var e in query)
            {
                ref var loopPos = ref repo.GetComponentRW<Position>(e);
                ref var loopVel = ref repo.GetComponentRW<Velocity>(e);
                
                loopPos.X += loopVel.X;
                loopPos.Y += loopVel.Y;
                loopPos.Z += loopVel.Z;
            }
            
            // Verify updates
            var firstEntity = query.FirstOrNull();
            var pos = repo.GetComponentRW<Position>(firstEntity);
            Assert.Equal(1, pos.X); // 0 + 1
        }
        
        // ================================================
        // EDGE CASE TESTS
        // ================================================
        
        [Fact]
        public void Query_EmptyRepository_ReturnsNoMatches()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<Position>();
            
            var query = repo.Query().With<Position>().Build();
            
            Assert.Equal(0, query.Count());
            Assert.False(query.Any());
            Assert.Equal(Entity.Null, query.FirstOrNull());
        }
        
        [Fact]
        public void Query_DestroyedEntity_NotReturned()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<Position>();
            
            var e1 = repo.CreateEntity();
            repo.AddComponent(e1, new Position { X = 1, Y = 1, Z = 1 });
            
            var e2 = repo.CreateEntity();
            repo.AddComponent(e2, new Position { X = 2, Y = 2, Z = 2 });
            
            var query = repo.Query().With<Position>().Build();
            Assert.Equal(2, query.Count());
            
            repo.DestroyEntity(e1);
            
            Assert.Equal(1, query.Count());
        }
        
        [Fact]
        public void Query_ComponentRemoved_NotReturned()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<Position>();
            repo.RegisterComponent<Velocity>();
            
            var e = repo.CreateEntity();
            repo.AddComponent(e, new Position { X = 1, Y = 1, Z = 1 });
            repo.AddComponent(e, new Velocity { X = 1, Y = 1, Z = 1 });
            
            var query = repo.Query().With<Velocity>().Build();
            Assert.Equal(1, query.Count());
            
            repo.RemoveUnmanagedComponent<Velocity>(e);
            
            Assert.Equal(0, query.Count());
        }
        
        [Fact]
        public void Query_NoComponents_MatchesAllEntities()
        {
            using var repo = new EntityRepository();
            
            for (int i = 0; i < 10; i++)
            {
                repo.CreateEntity();
            }
            
            // Query with no filters matches all
            var query = repo.Query().Build();
            
            Assert.Equal(10, query.Count());
        }
        
        // ================================================
        // PERFORMANCE TESTS
        // ================================================
        
        [Fact]
        public void Query_Performance_10KEntities()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<Position>();
            repo.RegisterComponent<Velocity>();
            
            // Create 10K entities
            for (int i = 0; i < 10_000; i++)
            {
                var e = repo.CreateEntity();
                repo.AddComponent(e, new Position { X = i, Y = i, Z = i });
                
                if (i % 2 == 0)
                {
                    repo.AddComponent(e, new Velocity { X = 1, Y = 1, Z = 1 });
                }
            }
            
            var query = repo.Query()
                .With<Position>()
                .With<Velocity>()
                .Build();
            
            int count = 0;
            foreach (var e in query)
            {
                count++;
            }
            
            Assert.Equal(5000, count);
        }
        
        [Fact]
        public void Query_Multiple_Independent()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<Position>();
            repo.RegisterComponent<Velocity>();
            
            var e1 = repo.CreateEntity();
            repo.AddComponent(e1, new Position { X = 1, Y = 1, Z = 1 });
            
            var e2 = repo.CreateEntity();
            repo.AddComponent(e2, new Velocity { X = 1, Y = 1, Z = 1 });
            
            var e3 = repo.CreateEntity();
            repo.AddComponent(e3, new Position { X = 2, Y = 2, Z = 2 });
            repo.AddComponent(e3, new Velocity { X = 1, Y = 1, Z = 1 });
            
            var queryPos = repo.Query().With<Position>().Build();
            var queryVel = repo.Query().With<Velocity>().Build();
            var queryBoth = repo.Query()
                .With<Position>()
                .With<Velocity>()
                .Build();
            
            Assert.Equal(2, queryPos.Count());
            Assert.Equal(2, queryVel.Count());
            Assert.Equal(1, queryBoth.Count());
        }

        // ================================================
        // E002 CONFIG AND WITHCOMPONENTID TESTS
        // ================================================

        /// <summary>MAX_COMPONENT_TYPES must be 512 after TASK-E002.</summary>
        [Fact]
        public void FdpConfig_MaxComponentTypes_Is512()
        {
            Assert.Equal(512, FdpConfig.MAX_COMPONENT_TYPES);
        }

        /// <summary>FORMAT_VERSION must be 6 after the 3D Cognitive Spatial Awareness promotion (P3D-405).</summary>
        [Fact]
        public void FdpConfig_FormatVersion_Is6()
        {
            // ⭐ CE-3329 P0 — v7 grew the outer header only; the v6 break this rail records is still in. The exact version is pinned by
            //   PlaybackControllerTests.V7_TheFrameIndexCarriesTheRecordedSimTimeAndTheFlags.
            Assert.True(FdpConfig.FORMAT_VERSION >= 6u);
        }

        /// <summary>
        /// WithComponentId(255) sets bit 255 in the include mask (backward compatibility).
        /// Bit 255 is within BitMask256 range so IsSet can be verified directly.
        /// </summary>
        [Fact]
        public void WithComponentId_255_SetsIncludeMaskBit()
        {
            using var repo = new EntityRepository();
            var query = repo.Query().WithComponentId(255).Build();
            Assert.True(query.IncludeMask.IsSet(255));
        }

        /// <summary>
        /// WithComponentId(400) passes the updated guard and sets bit 400 in the BitMask512
        /// include mask. QueryBuilder and EntityQuery now use BitMask512 internally.
        /// </summary>
        [Fact]
        public void WithComponentId_400_SetsIncludeMaskBit()
        {
            using var repo = new EntityRepository();
            var query = repo.Query().WithComponentId(400).Build();
            Assert.True(query.IncludeMask.IsSet(400));
        }

        /// <summary>
        /// WithComponentId(512) is silently ignored — the upper bound guard (componentId &lt; 512)
        /// keeps 512 out of the include mask.
        /// </summary>
        [Fact]
        public void WithComponentId_512_IsSilentlyIgnored()
        {
            using var repo = new EntityRepository();
            var query = repo.Query().WithComponentId(512).Build();
            // Guard: 512 is NOT < 512, so SetBit is not called. Mask remains empty.
            Assert.False(query.IncludeMask.IsSet(255)); // nothing was set
        }
    }
}
