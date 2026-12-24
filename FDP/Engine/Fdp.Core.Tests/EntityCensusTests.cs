using System;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using Fdp.Core;
using Xunit;
using A = Fdp.Core.SimTransform;      // ⭐ CE-16024 — production, not a fixture
using B = Fdp.Core.SimVelocity;

namespace Fdp.Tests
{
    /// <summary>
    /// ⭐ N-1 (the cross-entity access census; docs/DESIGN_Parallel_Simulation.md §18) — <see cref="EntityCensus"/> classifies every access against the
    /// entity the thread is PROCESSING (the outermost <see cref="EntityQuery"/> walk): own / other-scan (an inner walk's entity) / other / none (no walk).
    /// The ON rail runs only with <c>HROT_ENTITY_CENSUS=1</c> (the switch is read once per process):
    /// <c>HROT_ENTITY_CENSUS=1 dotnet test FDP/Engine/Fdp.Core.Tests --no-build --filter FullyQualifiedName~EntityCensusTests</c>.
    /// 🔴 Red-proof (run): <c>Classify</c> comparing against the INNERMOST slot instead of the outermost ⇒ the neighbour read inside the inner walk
    /// counts as own and the "other-scan" row vanishes.
    /// </summary>
    public class EntityCensusTests
    {
        /// <summary>A part's metadata as the census reads it: <see cref="GlobalComponentIds.PartMetadata"/>, its parent first.</summary>
        [ComponentId(GlobalComponentIds.PartMetadata)] public struct CensusPart { public Entity ParentEntity; public int InstanceId; }

        [Fact]
        public void TheCensusIsOffByDefault_AndAWalkPushesNothing()
        {
            if (EntityCensus.On) return;   // someone is running the census on purpose
            using var w = new EntityRepository();
            w.RegisterComponent<A>();
            for (int i = 0; i < 3; i++) w.AddComponent(w.CreateEntity(), new A { Position = new WorldPoint(i, 0f, 0f) });
            var q = w.Query().With<A>().Build();
            foreach (var e in q) { }                         // warm
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int r = 0; r < 100; r++) foreach (var e in q) w.GetComponentRW<A>(e).Position.X++;
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
            Assert.Equal(EntityCensus.Rel.None, EntityCensus.Classify(0));
        }

        [SkippableFact]
        public void OwnOtherScanOtherAndNone_AreClassifiedExactly()
        {
            Skip.IfNot(EntityCensus.On, "run with HROT_ENTITY_CENSUS=1");
            string reader = "system:CensusRail-" + Guid.NewGuid().ToString("N");
            using var w = new EntityRepository();
            w.RegisterComponent<A>(); w.RegisterComponent<B>();
            var e0 = w.CreateEntity(); var e1 = w.CreateEntity(); var e2 = w.CreateEntity();
            foreach (var e in new[] { e0, e1, e2 }) { w.AddComponent(e, new A { Position = new WorldPoint(1f, 0f, 0f) }); w.AddComponent(e, new B { Linear = new Vector3(1f, 0f, 0f) }); }
            w.RegisterComponent<CensusPart>();
            var part = w.CreateEntity();                                // e0's part (a child sensor)
            w.AddComponent(part, new CensusPart { ParentEntity = e0 }); w.AddComponent(part, new B { Linear = Vector3.Zero });
            var q = w.Query().With<A>().Build();
            EntityCensus.ResetThread();
            using (AccessTrace.Scope(reader, TraceContext.Tick))
            {
                foreach (var e in q)                                   // processing e
                {
                    _ = w.GetComponentRO<A>(e);                         // own read
                    w.GetComponentRW<A>(e).Position.X++;                 // own write
                    if (e.Index == e0.Index) w.GetComponentRW<B>(part).Linear.X++;   // own-part write (the part's parent is e0)
                    var next = e.Index == e0.Index ? e1 : e0;
                    _ = w.GetComponentRO<B>(next);                      // other read (a looked-up neighbour)
                    w.GetComponentRW<B>(next).Linear.X++;                      // other write
                    foreach (var f in q)                                // an inner scan
                        if (f.Index != e.Index) _ = w.GetComponentRO<A>(f);   // other-scan read
                }
                w.GetComponentRW<A>(e2).Position.X++;                            // no walk open: none
            }
            EntityCensus.Dump();
            var path = EntityCensus.OutputPath;
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            // ⭐ CE-16024 — the census writes the component's FULL type name. The old fixtures were NESTED
            //   ("…RecorderDeltaLogicTests+Position"), so this matched "+Name"; a production component is a
            //   top-level type ("Fdp.Core.SimTransform"), so the match is on the last segment after EITHER
            //   separator. ⛔ Keeping "+" + type here would have made every row below read 0, silently —
            //   and this fact is Skippable (HROT_ENTITY_CENSUS=1), so no default run would have shown it.
            static bool TypeIs(string full, string name)
            {
                int cut = full.LastIndexOfAny(new[] { '.', '+' });
                return (cut < 0 ? full : full[(cut + 1)..]) == name;
            }
            long N(string kind, string type, string rel) => doc.RootElement.GetProperty("rows").EnumerateArray()
                .Where(r => r.GetProperty("reader").GetString() == reader && r.GetProperty("kind").GetString() == kind
                            && TypeIs(r.GetProperty("type").GetString()!, type) && r.GetProperty("rel").GetString() == rel)
                .Sum(r => r.GetProperty("n").GetInt64());
            // ⭐ CE-16024 — the census records the component's FULL type name. A fixture was NESTED
            //   (…RecorderDeltaLogicTests+Position); the production component is not, so the match is
            //   on the last segment after either separator, never on "+Name" alone.
            Assert.Equal(3, N("Read", "SimTransform", "Own"));
            Assert.Equal(3, N("Write", "SimTransform", "Own"));
            Assert.Equal(3, N("Read", "SimVelocity", "Other"));
            Assert.Equal(3, N("Write", "SimVelocity", "Other"));
            Assert.Equal(6, N("Read", "SimTransform", "OtherScan"));       // 3 entities × the 2 others each
            Assert.Equal(1, N("Write", "SimTransform", "None"));
            Assert.Equal(0, N("Read", "SimTransform", "Other"));
            Assert.Equal(0, N("Write", "SimVelocity", "Own"));
            Assert.Equal(1, N("Write", "SimVelocity", "OwnPart"));
        }
    }
}
