using Xunit;
using Fdp.Core;
using Fdp.Toolkit.Perception.Components;
using System;

namespace Fdp.Tests
{
    public class ManagedComponentTableSyncTests
    {
        // ⭐ CE-16024 — the PRODUCTION managed record SensorConfigPayload (two init-only strings), not a
        //   fixture. Nothing here registers a world or a system: the tests drive ManagedComponentTable<T>
        //   directly, and only the FIRST field is ever asserted (the second was never read).
        //   ⚠ `Name` became `Kind`; the old record's int `Value` is carried as `Json` purely as a payload.

        [Fact]
        public void ShallowCopy_Works()
        {
             using var source = new ManagedComponentTable<SensorConfigPayload>();
             using var dest = new ManagedComponentTable<SensorConfigPayload>();
             
             var r1 = new SensorConfigPayload { Kind = "Ref1", Json = "1" };
             source.Set(0, r1, 10);
             
             dest.SyncDirtyChunks(source);
             
             var r2 = dest.GetRO(0);
             Assert.Same(r1, r2); // Reference verification
             Assert.Equal(10u, dest.GetChunkVersion(0));
        }

        [Fact]
        public void VersionTracking_Works()
        {
             using var source = new ManagedComponentTable<SensorConfigPayload>();
             using var dest = new ManagedComponentTable<SensorConfigPayload>();
             
             // Chunk 0: Dirty
             var r1 = new SensorConfigPayload { Kind = "Dirty", Json = "1" };
             source.Set(0, r1, 10);
             
             // Chunk 1: Clean (versions match)
             int chunk1Idx = source.ChunkCapacity;
             var r2 = new SensorConfigPayload { Kind = "Clean", Json = "2" };
             source.Set(chunk1Idx, r2, 5);
             dest.Set(chunk1Idx, r2, 5); // Already synced
             
             // Modify dest chunk 1 to something else but keep version same to test skip
             var r3 = new SensorConfigPayload { Kind = "ModifiedButCached", Json = "3" };
             dest.Set(chunk1Idx, r3, 5); 
             
             dest.SyncDirtyChunks(source);
             
             // Chunk 0 (Dirty) should be synced
             Assert.Same(r1, dest.GetRO(0));
             
             // Chunk 1 (Clean version match) should be SKIPPED (so dest keeps r3, effectively ignoring source)
             // This proves the optimization works (it didn't copy form source)
             Assert.Same(r3, dest.GetRO(chunk1Idx));
        }
        
        [Fact]
        public void SyncFrom_Interface_Works()
        {
             using var source = new ManagedComponentTable<SensorConfigPayload>();
             using var dest = new ManagedComponentTable<SensorConfigPayload>();
             
             ((ManagedComponentTable<SensorConfigPayload>)source).Set(0, new SensorConfigPayload { Kind = "A", Json = "1" }, 1);
             
             // Call via interface
             dest.SyncFrom((IComponentTable)source);
             
             Assert.NotNull(dest.GetRO(0));
             Assert.Equal("A", dest.GetRO(0)!.Kind);
        }
        
        [Fact]
        public void Clear_WhenSourceEmpty()
        {
            using var source = new ManagedComponentTable<SensorConfigPayload>();
            using var dest = new ManagedComponentTable<SensorConfigPayload>();
            
            // Dest has data
            dest.Set(0, new SensorConfigPayload { Kind = "Data", Json = "1" }, 1);
            Assert.NotNull(dest.GetRO(0));
            
            // Source is empty (chunk 0 is null/empty)
            // Need versions to differ to trigger check
            // Source version 0 (default). Dest version 1.
            
            dest.SyncDirtyChunks(source);
            
            // Dest chunk should be cleared (null ref in array, so GetRO returns null)
            Assert.Null(dest.GetRO(0));
        }

        /// <summary>
        /// ⭐ CE-2399 (R-2084) — a pooled snapshot's cycle (sync from the live table, Clear on release, sync again) reuses its chunk arrays:
        /// steady cycles allocate far less than one 16384-slot array (128 KB), and every sync still carries the live data, with no stale
        /// reference surviving a Clear. 🔴 Red-proof: Retire made a no-op ⇒ each cycle allocates a fresh array per chunk.
        /// </summary>
        [Fact]
        public void CE2399_AClearedTable_ReusesItsChunkArrays_AndHoldsNoStaleReferences()
        {
            using var live = new ManagedComponentTable<SensorConfigPayload>();
            using var snap = new ManagedComponentTable<SensorConfigPayload>();
            int cap = live.ChunkCapacity;
            for (int c = 0; c < 3; c++) live.Set(c * cap + 5, new SensorConfigPayload { Kind = "c" + c, Json = c.ToString(System.Globalization.CultureInfo.InvariantCulture) }, 1);
            uint v = 1;
            for (int w = 0; w < 3; w++) { snap.SyncDirtyChunks(live); snap.Clear(); }

            long a0 = GC.GetAllocatedBytesForCurrentThread();
            for (int w = 0; w < 10; w++) { live.Set(5, live.GetRO(5), ++v); snap.SyncDirtyChunks(live); snap.Clear(); }
            long perCycle = (GC.GetAllocatedBytesForCurrentThread() - a0) / 10;
            Assert.True(perCycle < 16 * 1024, $"a cleared snapshot re-allocated its chunks: {perCycle} B/cycle");

            Assert.Null(snap.GetRO(cap + 5));                                     // cleared: nothing survives
            for (int i = 0; i < cap; i += 997) Assert.Null(snap.GetRO(2 * cap + i));
            snap.SyncDirtyChunks(live);
            for (int c = 0; c < 3; c++) Assert.Equal("c" + c, snap.GetRO(c * cap + 5)!.Kind);
            Assert.Null(snap.GetRO(cap + 6));
        }

        [Fdp.Testing.FlakyFact("wall-clock 5 ms threshold")]
        [Trait("Category", "Flaky")]
        public void Performance_Benchmark()
        {
             using var source = new ManagedComponentTable<SensorConfigPayload>();
             using var dest = new ManagedComponentTable<SensorConfigPayload>();
             
             int totalChunks = source.TotalChunks;
             for(int i=0; i<totalChunks; i++)
             {
                 int entityId = i * source.ChunkCapacity;
                 if (i % 3 == 0)
                     source.Set(entityId, new SensorConfigPayload { Kind = "MakeDirty", Json = i.ToString(System.Globalization.CultureInfo.InvariantCulture) }, 2);
                 else
                     source.Set(entityId, new SensorConfigPayload { Kind = "Clean", Json = i.ToString(System.Globalization.CultureInfo.InvariantCulture) }, 1);
                     
                 dest.Set(entityId, new SensorConfigPayload { Kind = "Clean", Json = i.ToString(System.Globalization.CultureInfo.InvariantCulture) }, 1);
             }
             
             var sw = System.Diagnostics.Stopwatch.StartNew();
             dest.SyncDirtyChunks(source);
             sw.Stop();
             
             Assert.True(sw.ElapsedMilliseconds < 5, $"Time: {sw.ElapsedMilliseconds}ms");
        }
    }
}
