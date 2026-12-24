using Xunit;
using System.Numerics;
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
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SimVelocity>();
            var a = repo.CreateEntity(); repo.AddComponent(a, new SimTransform());
            var b = repo.CreateEntity(); repo.AddComponent(b, new SimTransform()); repo.AddComponent(b, new SimVelocity());

            var q1 = repo.Query().With<SimTransform>().Without<SimVelocity>().Build();
            var q2 = repo.Query().With<SimTransform>().Without<SimVelocity>().Build();
            Assert.Same(q1, q2);
            var all = repo.Query().With<SimTransform>().Build();
            Assert.NotSame(q1, all);
            Assert.NotSame(all, repo.Query().With<SimTransform>().IncludeAll().Build());

            var outer = repo.Query().With<SimTransform>();
            var inner = repo.Query().With<SimVelocity>().Build();                 // started while `outer` is unbuilt
            var outerQ = outer.Without<SimVelocity>().Build();
            Assert.Same(q1, outerQ);
            var hits = new List<Entity>(); foreach (var e in inner) hits.Add(e);
            Assert.Equal(new[] { b }, hits);
            hits.Clear(); foreach (var e in q1) hits.Add(e);
            Assert.Equal(new[] { a }, hits);

            using var other = new EntityRepository();
            other.RegisterComponent<SimTransform>();
            Assert.NotSame(q1, other.Query().With<SimTransform>().Without<SimVelocity>().Build());

            long a0 = GC.GetAllocatedBytesForCurrentThread();
            for (int f = 0; f < 100; f++) { var q = repo.Query().With<SimTransform>().Without<SimVelocity>().Build(); foreach (var _ in q) { } }
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - a0);
        }

        [Fact]
        public void QueryBuilder_With_SingleComponent()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            
            var query = repo.Query().With<SimTransform>().Build();
            
            Assert.NotNull(query);
            Assert.True(query.IncludeMask.IsSet(ComponentType<SimTransform>.ID));
        }
        
        [Fact]
        public void QueryBuilder_With_MultipleComponents()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SimVelocity>();
            
            var query = repo.Query()
                .With<SimTransform>()
                .With<SimVelocity>()
                .Build();
            
            Assert.True(query.IncludeMask.IsSet(ComponentType<SimTransform>.ID));
            Assert.True(query.IncludeMask.IsSet(ComponentType<SimVelocity>.ID));
        }
        
        [Fact]
        public void QueryBuilder_Without_SingleComponent()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SimVelocity>();
            
            var query = repo.Query()
                .With<SimTransform>()
                .Without<SimVelocity>()
                .Build();
            
            Assert.True(query.IncludeMask.IsSet(ComponentType<SimTransform>.ID));
            Assert.True(query.ExcludeMask.IsSet(ComponentType<SimVelocity>.ID));
        }
        
        [Fact]
        public void QueryBuilder_FluentAPI_Chains()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SimVelocity>();
            repo.RegisterComponent<Health>();
            
            var query = repo.Query()
                .With<SimTransform>()
                .With<SimVelocity>()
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
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SimVelocity>();
            
            // Entity with SimTransform only
            var e1 = repo.CreateEntity();
            repo.AddComponent(e1, new SimTransform { Position = new WorldPoint(1f, 1f, 1f) });
            
            // Entity with SimTransform + SimVelocity
            var e2 = repo.CreateEntity();
            repo.AddComponent(e2, new SimTransform { Position = new WorldPoint(2f, 2f, 2f) });
            repo.AddComponent(e2, new SimVelocity { Linear = new Vector3(1f, 1f, 1f) });
            
            // Entity with SimVelocity only
            var e3 = repo.CreateEntity();
            repo.AddComponent(e3, new SimVelocity { Linear = new Vector3(3f, 3f, 3f) });
            
            // Query for SimTransform
            var query = repo.Query().With<SimTransform>().Build();
            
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
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SimVelocity>();
            repo.RegisterComponent<Health>();
            
            var e1 = repo.CreateEntity();
            repo.AddComponent(e1, new SimTransform { Position = new WorldPoint(1f, 1f, 1f) });
            
            var e2 = repo.CreateEntity();
            repo.AddComponent(e2, new SimTransform { Position = new WorldPoint(2f, 2f, 2f) });
            repo.AddComponent(e2, new SimVelocity { Linear = new Vector3(1f, 1f, 1f) });
            
            var e3 = repo.CreateEntity();
            repo.AddComponent(e3, new SimTransform { Position = new WorldPoint(3f, 3f, 3f) });
            repo.AddComponent(e3, new SimVelocity { Linear = new Vector3(1f, 1f, 1f) });
            repo.AddComponent(e3, new Health { Current = 100 });
            
            // Query for SimTransform AND SimVelocity
            var query = repo.Query()
                .With<SimTransform>()
                .With<SimVelocity>()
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
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SimVelocity>();
            
            var e1 = repo.CreateEntity();
            repo.AddComponent(e1, new SimTransform { Position = new WorldPoint(1f, 1f, 1f) });
            
            var e2 = repo.CreateEntity();
            repo.AddComponent(e2, new SimTransform { Position = new WorldPoint(2f, 2f, 2f) });
            repo.AddComponent(e2, new SimVelocity { Linear = new Vector3(1f, 1f, 1f) });
            
            // Query for SimTransform WITHOUT SimVelocity
            var query = repo.Query()
                .With<SimTransform>()
                .Without<SimVelocity>()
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
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SimVelocity>();
            
            for (int i = 0; i < 100; i++)
            {
                var e = repo.CreateEntity();
                repo.AddComponent(e, new SimTransform { Position = new WorldPoint(i, i, i) });
                
                if (i % 2 == 0)
                {
                    repo.AddComponent(e, new SimVelocity { Linear = new Vector3(1f, 1f, 1f) });
                }
            }
            
            var query = repo.Query().With<SimTransform>().Build();
            Assert.Equal(100, query.Count());
            
            var queryWithVel = repo.Query()
                .With<SimTransform>()
                .With<SimVelocity>()
                .Build();
            Assert.Equal(50, queryWithVel.Count());
        }
        
        [Fact]
        public void Query_Any_ReturnsTrue_WhenMatches()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            
            var e = repo.CreateEntity();
            repo.AddComponent(e, new SimTransform { Position = new WorldPoint(1f, 1f, 1f) });
            
            var query = repo.Query().With<SimTransform>().Build();
            
            Assert.True(query.Any());
        }
        
        [Fact]
        public void Query_Any_ReturnsFalse_WhenNoMatches()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SimVelocity>();
            
            var e = repo.CreateEntity();
            repo.AddComponent(e, new SimTransform { Position = new WorldPoint(1f, 1f, 1f) });
            
            var query = repo.Query().With<SimVelocity>().Build();
            
            Assert.False(query.Any());
        }
        
        [Fact]
        public void Query_FirstOrNull_ReturnsFirst()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            
            var e1 = repo.CreateEntity();
            repo.AddComponent(e1, new SimTransform { Position = new WorldPoint(1f, 1f, 1f) });
            
            var e2 = repo.CreateEntity();
            repo.AddComponent(e2, new SimTransform { Position = new WorldPoint(2f, 2f, 2f) });
            
            var query = repo.Query().With<SimTransform>().Build();
            var first = query.FirstOrNull();
            
            Assert.Equal(e1, first);
        }
        
        [Fact]
        public void Query_FirstOrNull_ReturnsNull_WhenNoMatches()
        {
            using var repo = new EntityRepository();
            
            var query = repo.Query().With<SimTransform>().Build();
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
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SimVelocity>();
            
            for (int i = 0; i < 10; i++)
            {
                var e = repo.CreateEntity();
                repo.AddComponent(e, new SimTransform { Position = new WorldPoint(i, i, i) });
                repo.AddComponent(e, new SimVelocity { Linear = new Vector3(1f, 1f, 1f) });
            }
            
            var query = repo.Query()
                .With<SimTransform>()
                .With<SimVelocity>()
                .Build();
            
            // Update positions based on velocity
            foreach (var e in query)
            {
                ref var loopPos = ref repo.GetComponentRW<SimTransform>(e);
                ref var loopVel = ref repo.GetComponentRW<SimVelocity>(e);
                
                loopPos.Position.X += loopVel.Linear.X;
                loopPos.Position.Y += loopVel.Linear.Y;
                loopPos.Position.Z += loopVel.Linear.Z;
            }
            
            // Verify updates
            var firstEntity = query.FirstOrNull();
            var pos = repo.GetComponentRW<SimTransform>(firstEntity);
            Assert.Equal(1, pos.Position.X); // 0 + 1
        }
        
        // ================================================
        // EDGE CASE TESTS
        // ================================================
        
        [Fact]
        public void Query_EmptyRepository_ReturnsNoMatches()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            
            var query = repo.Query().With<SimTransform>().Build();
            
            Assert.Equal(0, query.Count());
            Assert.False(query.Any());
            Assert.Equal(Entity.Null, query.FirstOrNull());
        }
        
        [Fact]
        public void Query_DestroyedEntity_NotReturned()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            
            var e1 = repo.CreateEntity();
            repo.AddComponent(e1, new SimTransform { Position = new WorldPoint(1f, 1f, 1f) });
            
            var e2 = repo.CreateEntity();
            repo.AddComponent(e2, new SimTransform { Position = new WorldPoint(2f, 2f, 2f) });
            
            var query = repo.Query().With<SimTransform>().Build();
            Assert.Equal(2, query.Count());
            
            repo.DestroyEntity(e1);
            
            Assert.Equal(1, query.Count());
        }
        
        [Fact]
        public void Query_ComponentRemoved_NotReturned()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SimVelocity>();
            
            var e = repo.CreateEntity();
            repo.AddComponent(e, new SimTransform { Position = new WorldPoint(1f, 1f, 1f) });
            repo.AddComponent(e, new SimVelocity { Linear = new Vector3(1f, 1f, 1f) });
            
            var query = repo.Query().With<SimVelocity>().Build();
            Assert.Equal(1, query.Count());
            
            repo.RemoveUnmanagedComponent<SimVelocity>(e);
            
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
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SimVelocity>();
            
            // Create 10K entities
            for (int i = 0; i < 10_000; i++)
            {
                var e = repo.CreateEntity();
                repo.AddComponent(e, new SimTransform { Position = new WorldPoint(i, i, i) });
                
                if (i % 2 == 0)
                {
                    repo.AddComponent(e, new SimVelocity { Linear = new Vector3(1f, 1f, 1f) });
                }
            }
            
            var query = repo.Query()
                .With<SimTransform>()
                .With<SimVelocity>()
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
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SimVelocity>();
            
            var e1 = repo.CreateEntity();
            repo.AddComponent(e1, new SimTransform { Position = new WorldPoint(1f, 1f, 1f) });
            
            var e2 = repo.CreateEntity();
            repo.AddComponent(e2, new SimVelocity { Linear = new Vector3(1f, 1f, 1f) });
            
            var e3 = repo.CreateEntity();
            repo.AddComponent(e3, new SimTransform { Position = new WorldPoint(2f, 2f, 2f) });
            repo.AddComponent(e3, new SimVelocity { Linear = new Vector3(1f, 1f, 1f) });
            
            var queryPos = repo.Query().With<SimTransform>().Build();
            var queryVel = repo.Query().With<SimVelocity>().Build();
            var queryBoth = repo.Query()
                .With<SimTransform>()
                .With<SimVelocity>()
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
