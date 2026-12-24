using Fdp.Core;
using Fdp.Core.Jobs;
using Xunit;

namespace Fdp.Core.Tests;

/// <summary>
/// ⭐ POC 3 T-5 — <see cref="EntityRepository.ParallelSync"/>: a replica synced with the per-table copies on the worker pool holds the same
/// data and the same chunk versions as one synced serially, at 1 / 2 / 4 / 8 threads, across frames of writes; a steady parallel sync allocates
/// no more than the serial one. 🔴 Red-proof: a batch that skips its table ⇒ the replicas differ.
/// </summary>
[Collection("FdpWorkerPool")]
public sealed class ParallelSyncTests
{
    // ⭐ CE-16024 — PRODUCTION components (SimTransform / SimVelocity / EpisodeTag), not fixtures:
    //   a bare `new EntityRepository()`, no systems, and this test needs three DISTINCT types whose
    //   per-entity values it can write and read back (DESIGN_Tests_Use_Production_Components §4a).

    private static EntityRepository World(out Entity[] es)
    {
        var w = new EntityRepository();
        w.RegisterComponent<SimTransform>(); w.RegisterComponent<SimVelocity>(); w.RegisterComponent<EpisodeTag>();
        es = new Entity[3000];
        for (int i = 0; i < es.Length; i++)
        {
            es[i] = w.CreateEntity();
            w.AddComponent(es[i], new SimTransform { Position = new WorldPoint(i, 0f, 0f) });
            if (i % 2 == 0) w.AddComponent(es[i], new SimVelocity { Linear = new System.Numerics.Vector3(i * 7, i, 0f) });
            if (i % 3 == 0) w.AddComponent(es[i], new EpisodeTag());
        }
        return w;
    }

    private static string Dump(EntityRepository r, Entity[] es)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var e in es)
        {
            sb.Append(r.HasComponent<SimTransform>(e) ? (long)r.GetComponentRO<SimTransform>(e).Position.X : -1).Append(',');
            sb.Append(r.HasComponent<SimVelocity>(e) ? (long)r.GetComponentRO<SimVelocity>(e).Linear.X : -1).Append(',');
            sb.Append(r.HasComponent<EpisodeTag>(e) ? 1 : -1).Append(';');
        }
        foreach (var t in new[] { (IComponentTable)r.GetComponentTable<SimTransform>(), r.GetComponentTable<SimVelocity>(), r.GetComponentTable<EpisodeTag>() })
            sb.Append(t.GetVersionForEntity(0)).Append('/').Append(t.GetVersionForEntity(2999)).Append(' ');
        return sb.ToString();
    }

    [Fact]
    public void AReplicaSyncedInParallel_IsTheReplicaSyncedSerially_AtEveryThreadCount()
    {
        bool was = EntityRepository.ParallelSync;
        try
        {
            foreach (int threads in new[] { 1, 2, 4, 8 })
            {
                FdpWorkerPool.Resize(threads);
                using var live = World(out var es);
                using var serial = new EntityRepository();
                using var parallel = new EntityRepository();
                for (int f = 0; f < 4; f++)
                {
                    live.Tick();
                    for (int i = f; i < es.Length; i += 5) live.GetComponentRW<SimTransform>(es[i]).Position.X += f + 1;
                    if (f == 2) for (int i = 0; i < es.Length; i += 4) if (live.HasComponent<SimVelocity>(es[i])) live.GetComponentRW<SimVelocity>(es[i]).Linear.Y = -f;
                    EntityRepository.ParallelSync = false; serial.SyncFrom(live);
                    EntityRepository.ParallelSync = true; parallel.SyncFrom(live);
                    Assert.Equal(Dump(serial, es), Dump(parallel, es));
                }
                // the parallel path adds no garbage of its own (the serial sync's own, if any, is the baseline)
                EntityRepository.ParallelSync = false;
                for (int k = 0; k < 3; k++) { live.Tick(); serial.SyncFrom(live); }
                long s0 = GC.GetAllocatedBytesForCurrentThread();
                for (int k = 0; k < 10; k++) { live.Tick(); serial.SyncFrom(live); }
                long serialBytes = GC.GetAllocatedBytesForCurrentThread() - s0;
                EntityRepository.ParallelSync = true;
                for (int k = 0; k < 3; k++) { live.Tick(); parallel.SyncFrom(live); }   // warm
                long before = GC.GetAllocatedBytesForCurrentThread();
                for (int k = 0; k < 10; k++) { live.Tick(); parallel.SyncFrom(live); }
                Assert.True(GC.GetAllocatedBytesForCurrentThread() - before <= serialBytes, $"parallel sync allocated more than the serial {serialBytes} B");
            }
        }
        finally
        {
            EntityRepository.ParallelSync = was;
            FdpWorkerPool.Resize(FdpWorkerPool.Budget());
        }
    }
}
