using System;
using Fdp.Toolkit.Spatial.Eqs;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Perception.Signatures;
using System.Collections.Generic;
using Fdp.Core;
using Fdp.Core.Jobs;
using Xunit;
using Xunit.Abstractions;

namespace Fdp.Core.Tests;

/// <summary>
/// ⭐⭐ N-10 (CE-4472; R-4214 ④⑤, docs/DESIGN_Parallel_Simulation.md §18) — the per-entity rule IN THE REPOSITORY, one rail per path:
/// <list type="bullet">
/// <item>a read of ANOTHER entity's declared type during a phase is served from the LAST-TICK view (never a value written this phase) ⇒ the result
/// is the same at 1 / 2 / 4 / 8 threads and equals the serial "everyone reads last tick" answer;</item>
/// <item>a bus publish on the phase's world goes into the batch's buffer and lands in BATCH order (F-2);</item>
/// <item>a component ADD, a REMOVE, a DESTROY and a CREATE in the phase are deferred and merged in batch order (F-6 / F-8);</item>
/// <item>a steady run with the rule in place allocates nothing on the calling thread (R-2084).</item>
/// </list>
/// 🔴 Red-proofs: the cross read served live (no last-tick view) ⇒ the ring result depends on the thread count; a publish not deferred ⇒ the event
/// order follows the threads.
/// </summary>
[Collection("FdpWorkerPool")]
public sealed class PerEntityRuleTests
{
    private readonly ITestOutputHelper _out;
    public PerEntityRuleTests(ITestOutputHelper output) => _out = output;

    // ⭐ CE-16024 — PRODUCTION components, not fixtures: AcousticCursor (long LastPlace — the long
    //   matters, the determinism string appends it), WeaponState (int Ammo, negatives included) and
    //   EqsContextPoints (int Count). ⭐⭐ These three ids were genuinely TEST-ONLY, so converting them
    //   RETURNS 508 / 509 / 510 to the space — the lever CE-16028 names, not just a collision removed.
    //   ⛔ Blob (479) below STAYS: its `fixed byte[2048]` SIZE is the subject.
    [EventId(9511)] private struct Ping { public int From; }
    [EventId(9512)] private struct Unregistered { public int From; }

    /// <summary>Each entity reads its LEFT neighbour's <see cref="AcousticCursor"/> (another entity, declared) and writes its own = neighbour + own index.
    /// Read live, a neighbour in an earlier slot of the same batch has already moved on ⇒ the answer would depend on the batching.</summary>
    private struct RingJob : IEntityBatchJob
    {
        public EntityRepository Repo;
        public Entity[] Ring;
        public int N;
        public void Execute(Entity e, int index, BatchContext ctx)
        {
            var left = Ring[(index + N - 1) % N];
            long l = Repo.GetComponentRO<AcousticCursor>(left).LastPlace;
            for (int k = 0; k < 50; k++) l = unchecked(l * 31 + k);   // some work, so batches overlap
            Repo.GetComponentRW<AcousticCursor>(e).LastPlace = l + index;
        }
        public void ApplyDeferred(EntityRepository repo, in Deferred d) { }
    }

    /// <summary>Plain repository calls inside the phase — publish, add, remove, destroy, create — all deferred into the batch.</summary>
    private struct StructuralJob : IEntityBatchJob
    {
        public EntityRepository Repo;
        public void Execute(Entity e, int index, BatchContext ctx)
        {
            Repo.Bus.Publish(new Ping { From = e.Index });
            if (index % 3 == 0) Repo.AddComponent(e, new WeaponState { Ammo = index });      // own, absent ⇒ a structural add: deferred
            if (index % 5 == 0) Repo.RemoveComponent<EqsContextPoints>(e);                      // deferred
            if (index % 7 == 0) { var made = Repo.CreateEntity(); Repo.AddComponent(made, new WeaponState { Ammo = -index }); }   // placeholder + its add
            if (index == 1) Repo.DestroyEntity(e);                                     // deferred
            if (Repo.HasComponent<WeaponState>(e)) throw new InvalidOperationException("the add was applied inside the phase");
        }
        public void ApplyDeferred(EntityRepository repo, in Deferred d) { }
    }

    /// <summary>⭐ CE-4568 (X-6) — the shape of <c>ObjectiveHost.Enter</c>: add an own component, then take its authority, in one call.</summary>
    private struct AddWithAuthorityJob : IEntityBatchJob
    {
        public EntityRepository Repo;
        public void Execute(Entity e, int index, BatchContext ctx)
        {
            if (!Repo.HasComponent<WeaponState>(e)) { Repo.AddComponent(e, new WeaponState { Ammo = index }); Repo.SetAuthority<WeaponState>(e, true); }
        }
        public void ApplyDeferred(EntityRepository repo, in Deferred d) { }
    }

    /// <summary>
    /// ⭐ CE-4568 (X-6) — in a phase, the authority on a component the job just ADDED rides the batch right after the add: after the phase the
    /// component is there and owned. 📐 It threw "component is not present" (the add was deferred, the authority write was not), so a trigger
    /// created at run time — the instructor's End, a game-master rule — faulted every tick and never ran. 🔴 Red-proof: no deferral in
    /// <c>SetAuthority</c> ⇒ the phase throws.
    /// </summary>
    [Fact]
    public void X6_AnAddThenItsAuthority_InAPhase_LandTogether()
    {
        FdpWorkerPool.Resize(4);
        using var w = World(300, out var list);
        ParallelEntities.Run(w, list, list.Length, new AddWithAuthorityJob { Repo = w });
        for (int i = 0; i < list.Length; i++)
        {
            Assert.True(w.HasComponent<WeaponState>(list[i]));
            Assert.True(w.HasAuthority<WeaponState>(list[i]));
        }
    }

    private static EntityRepository World(int n, out Entity[] list)
    {
        var w = new EntityRepository();
        w.RegisterComponent<AcousticCursor>(); w.RegisterComponent<WeaponState>(); w.RegisterComponent<EqsContextPoints>();
        w.Bus.Register<Ping>();
        list = new Entity[n];
        for (int i = 0; i < n; i++)
        {
            var e = w.CreateEntity();
            w.AddComponent(e, new AcousticCursor { LastPlace = i * 7 + 1 });
            w.AddComponent(e, new EqsContextPoints { Count = i });
            list[i] = e;
        }
        return w;
    }

    private static string RingAt(int threads, int n = 2000)
    {
        FdpWorkerPool.Resize(threads);
        using var w = World(n, out var list);
        ParallelReadCheck.DeclareUnmanaged<AcousticCursor>();
        w.CaptureLastTick();   // the kernel takes it before the Simulation phase; here the test does
        ParallelEntities.Run(w, list, n, new RingJob { Repo = w, Ring = list, N = n });
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < n; i++) sb.Append(w.GetComponentRO<AcousticCursor>(list[i]).LastPlace).Append(',');
        return sb.ToString();
    }

    [Fact]
    public void N10_ACrossRead_IsTheLastTick_TheSameAt1_2_4_8Threads_AndEqualToTheSerialAnswer()
    {
        try
        {
            var one = RingAt(1);
            // the serial answer, computed from the PRE-run values
            const int n = 2000;
            var expect = new System.Text.StringBuilder();
            for (int i = 0; i < n; i++)
            {
                long l = ((i + n - 1) % n) * 7 + 1;
                for (int k = 0; k < 50; k++) l = unchecked(l * 31 + k);
                expect.Append(l + i).Append(',');
            }
            Assert.Equal(expect.ToString(), one);
            foreach (int t in new[] { 2, 4, 8 }) Assert.Equal(one, RingAt(t));
        }
        finally { FdpWorkerPool.Resize(FdpWorkerPool.Budget()); ParallelReadCheck.ClearDeclarations(); }
    }

    private static (string Events, string State) StructuralAt(int threads, int n = 1500)
    {
        FdpWorkerPool.Resize(threads);
        using var w = World(n, out var list);
        ParallelEntities.Run(w, list, n, new StructuralJob { Repo = w });
        w.Bus.SwapBuffers();
        var ev = new System.Text.StringBuilder();
        foreach (var p in w.Bus.Read<Ping>()) ev.Append(p.From).Append(',');
        var st = new System.Text.StringBuilder();
        foreach (var e in w.Query().With<WeaponState>().Build()) st.Append(e.Index).Append('=').Append(w.GetComponentRO<WeaponState>(e).Ammo).Append(',');
        st.Append('|');
        for (int i = 0; i < n; i++) st.Append(w.IsAlive(list[i]) ? (w.HasComponent<EqsContextPoints>(list[i]) ? 'D' : 'r') : 'x');
        return (ev.ToString(), st.ToString());
    }

    [Fact]
    public void N10_PublishAddRemoveCreateDestroy_InAPhase_AreDeferred_AndLandInBatchOrder()
    {
        try
        {
            var one = StructuralAt(1);
            // every entity published once, in entity (= batch) order
            var expectEvents = new System.Text.StringBuilder();
            using (var probe = World(1500, out var l0)) for (int i = 0; i < 1500; i++) expectEvents.Append(l0[i].Index).Append(',');
            Assert.Equal(expectEvents.ToString(), one.Events);
            Assert.Contains("=-7,", one.State);       // a created entity got its component
            Assert.Equal('x', one.State[one.State.IndexOf('|') + 2]);   // entity 1 destroyed
            Assert.Equal('r', one.State[one.State.IndexOf('|') + 1]);   // entity 0: EqsContextPoints removed (0 % 5 == 0)
            foreach (int t in new[] { 2, 4, 8 }) Assert.Equal(one, StructuralAt(t));
        }
        finally { FdpWorkerPool.Resize(FdpWorkerPool.Budget()); }
    }

    /// <summary>Reads its left neighbour's <see cref="EqsContextPoints"/> (nobody writes it in the phase) — declared STABLE by the job (N-11, D-6).</summary>
    private struct StableJob : IEntityBatchJob, IStableReads
    {
        public EntityRepository Repo; public Entity[] Ring; public int N;
        public void DeclareStableReads(PhaseReadSet reads) => reads.Unmanaged<EqsContextPoints>();
        public void Execute(Entity e, int index, BatchContext ctx)
            => Repo.GetComponentRW<AcousticCursor>(e).LastPlace = Repo.GetComponentRO<EqsContextPoints>(Ring[(index + N - 1) % N]).Count;
        public void ApplyDeferred(EntityRepository repo, in Deferred d) { }
    }

    /// <summary>The same read with no declaration.</summary>
    private struct UndeclaredJob : IEntityBatchJob
    {
        public EntityRepository Repo; public Entity[] Ring; public int N;
        public void Execute(Entity e, int index, BatchContext ctx)
            => Repo.GetComponentRW<AcousticCursor>(e).LastPlace = Repo.GetComponentRO<EqsContextPoints>(Ring[(index + N - 1) % N]).Count;
        public void ApplyDeferred(EntityRepository repo, in Deferred d) { }
    }

    /// <summary>⭐ N-11 (D-6) — with the checks on (<c>HROT_READ_CHECK=1</c>): a cross read of a type the JOB declares stable is served live
    /// (no throw, the neighbour's value); the same read undeclared throws. 🔴 Red-proof: the stable test removed from the read path ⇒ the
    /// declared job throws too.</summary>
    [SkippableFact]
    public void N11_AJobsStableRead_IsServedLive_AnUndeclaredOneThrows_ChecksOn()
    {
        Skip.IfNot(ParallelReadCheck.Compiled && !ParallelReadCheck.Survey, "run with HROT_READ_CHECK=1");
        try
        {
            FdpWorkerPool.Resize(2);
            using var w = World(256, out var list);
            ParallelEntities.Run(w, list, list.Length, new StableJob { Repo = w, Ring = list, N = list.Length });
            Assert.Equal((long)(list.Length - 1), w.GetComponentRO<AcousticCursor>(list[0]).LastPlace);   // the left neighbour of 0 is the last: X = its index
            Assert.ThrowsAny<Exception>(() => ParallelEntities.Run(w, list, list.Length, new UndeclaredJob { Repo = w, Ring = list, N = list.Length }));
        }
        finally { FdpWorkerPool.Resize(FdpWorkerPool.Budget()); }
    }

    /// <summary>A "squad" job: every 4th entity leads the next three — it owns them (F-11), writes each one's <see cref="AcousticCursor"/> through the
    /// upsert a squad's step uses (<c>AddComponent</c> on a present component) and reads it back.</summary>
    private struct SquadLikeJob : IEntityBatchJob
    {
        public EntityRepository Repo; public Entity[] All; public bool Own;
        public void Execute(Entity e, int index, BatchContext ctx)
        {
            int at = index * 4;
            if (Own) for (int k = 1; k <= 3; k++) ParallelReadCheck.OwnAlso(All[at + k]);
            long seen = 0;
            for (int k = 1; k <= 3; k++)
            {
                Repo.AddComponent(All[at + k], new AcousticCursor { LastPlace = index * 10 + k });   // an upsert of a member's present component
                seen += Repo.GetComponentRO<AcousticCursor>(All[at + k]).LastPlace;                 // owned ⇒ the write is already there
            }
            Repo.GetComponentRW<AcousticCursor>(e).LastPlace = seen;
        }
        public void ApplyDeferred(EntityRepository repo, in Deferred d) { }
    }

    private static string SquadLikeAt(int threads, bool own)
    {
        FdpWorkerPool.Resize(threads);
        using var w = World(1600, out var all);
        var leaders = new Entity[all.Length / 4];
        for (int i = 0; i < leaders.Length; i++) leaders[i] = all[i * 4];
        ParallelEntities.Run(w, leaders, leaders.Length, new SquadLikeJob { Repo = w, All = all, Own = own });
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < all.Length; i++) sb.Append(w.GetComponentRO<AcousticCursor>(all[i]).LastPlace).Append(',');
        return sb.ToString();
    }

    /// <summary>⭐ F-11 (CE-4474; R-4212 ③) — a job that OWNS other entities (<see cref="ParallelReadCheck.OwnAlso"/>: a squad's members) reads and
    /// writes them directly — its own write is visible to it in the same Execute — and the result is the same at 1 / 2 / 4 / 8 threads; the
    /// ownership ends with the entity (the next leader's members are not the previous one's). 🔴 Red-proof: <c>Own = false</c> (or the
    /// <c>OwnsAlso</c> test removed from <c>IsOwnPartOfCurrent</c>) ⇒ the upsert is deferred as a command ⇒ the read-back sees the old value.</summary>
    [Fact]
    public void F11_AJobOwnsItsMembers_ReadsAndWritesThemDirectly_TheSameAtAnyThreadCount()
    {
        try
        {
            var one = SquadLikeAt(1, own: true);
            var first = one.Split(',');
            Assert.Equal((0 * 10 + 1) + (0 * 10 + 2) + (0 * 10 + 3), long.Parse(first[0]));   // leader 0 saw its three writes
            Assert.Equal(7 * 10 + 2, long.Parse(first[7 * 4 + 2]));                          // leader 7's second member holds its write
            foreach (int t in new[] { 2, 4, 8 }) Assert.Equal(one, SquadLikeAt(t, own: true));
        }
        finally { FdpWorkerPool.Resize(FdpWorkerPool.Budget()); }
    }

    /// <summary>⭐ M-7 (CE-4486) — a phase publishing an event its world never REGISTERED behaves as a serial publish: the stream is made at the
    /// publish and the event arrives (in batch order). 📐 Measured: the squad phase's publish threw at the batch's playback ("not registered … Cannot
    /// playback command") where the serial publish worked. 🔴 Red-proof: the stream not made on the deferred path ⇒ the playback throws.</summary>
    [Fact]
    public void M7_APhasePublishesAnUnregisteredEvent_LikeASerialPublish()
    {
        try
        {
            FdpWorkerPool.Resize(2);
            using var w = World(100, out var list);
            ParallelEntities.Run(w, list, list.Length, new PublishUnregisteredJob { Repo = w });
            w.Bus.SwapBuffers();
            var got = w.Bus.Read<Unregistered>();
            Assert.Equal(list.Length, got.Length);
            for (int i = 0; i < got.Length; i++) Assert.Equal(i, got[i].From);   // batch order = entity order
        }
        finally { FdpWorkerPool.Resize(FdpWorkerPool.Budget()); }
    }

    private struct PublishUnregisteredJob : IEntityBatchJob
    {
        public EntityRepository Repo;
        public void Execute(Entity e, int index, BatchContext ctx) => Repo.Bus.Publish(new Unregistered { From = index });
        public void ApplyDeferred(EntityRepository repo, in Deferred d) { }
    }

    /// <summary>⭐ M-7 (CE-4486) — a type declared AFTER this tick's view was taken is still served from the tick start: the phase takes the view
    /// again (the declaration epoch moved). 📐 Measured (the read-check survey): movement declares its neighbour reads just before its first run,
    /// so on the first frame they were read LIVE. On one thread the batches run in order, so a live read sees the left neighbour's NEW value.
    /// 🔴 Red-proof: the epoch test dropped from <c>EnsureLastTickView</c> ⇒ entity i reads i−1's in-phase write.</summary>
    [Fact]
    public void M7_ATypeDeclaredAfterTheViewWasTaken_IsReadFromTheTickStart()
    {
        try
        {
            FdpWorkerPool.Resize(1);
            ParallelReadCheck.ClearDeclarations();
            using var w = World(64, out var list);
            for (int i = 0; i < list.Length; i++) w.AddComponent(list[i], new WeaponState { Ammo = i });
            ParallelReadCheck.DeclareUnmanaged<AcousticCursor>();
            w.CaptureLastTick();                                          // this tick's view — without WeaponState
            ParallelReadCheck.DeclareUnmanaged<WeaponState>();                    // declared after it (as movement does on its first frame)
            ParallelEntities.Run(w, list, list.Length, new LeftTagJob { Repo = w, List = list });
            for (int i = 1; i < list.Length; i++) Assert.Equal(i - 1, w.GetComponentRO<AcousticCursor>(list[i]).LastPlace);   // the left one's tick-start WeaponState
        }
        finally { FdpWorkerPool.Resize(FdpWorkerPool.Budget()); ParallelReadCheck.ClearDeclarations(); }
    }

    /// <summary>⭐⭐ CE-3468 — a chunk a SERIAL system stamped this version before the view was taken, and the phase then wrote again in the same
    /// version, is copied at the NEXT tick's capture: the next phase reads the phase's write, not the pre-phase rows. 📐 Measured live: a Points
    /// root read its children's statuses frozen at their first tick (root 0) while each child read 42 — the view's copy skips a chunk whose stamp
    /// equals the one it stored, and both writes carried one stamp. 🔴 Red-proof: drop the <c>InvalidateChunksStampedSince</c> line from
    /// <c>CaptureLastTick</c> ⇒ tick 2 reads the pre-phase 1, not 1000 + (i − 1).</summary>
    [Fact]
    public void CE3468_APhaseWriteInTheVersionOfAPrePhaseWrite_IsSeenByTheNextTicksView()
    {
        try
        {
            FdpWorkerPool.Resize(1);
            ParallelReadCheck.ClearDeclarations();
            using var w = World(64, out var list);
            for (int i = 0; i < list.Length; i++) w.AddComponent(list[i], new WeaponState { Ammo = 0 });
            ParallelReadCheck.DeclareUnmanaged<AcousticCursor>();
            ParallelReadCheck.DeclareUnmanaged<WeaponState>();

            w.Tick();
            for (int i = 0; i < list.Length; i++) w.GetComponentRW<WeaponState>(list[i]).Ammo = 1;   // a serial system ahead of the phase — this version
            w.CaptureLastTick();                                                            // the kernel's capture
            ParallelEntities.Run(w, list, list.Length, new LeftTagJob { Repo = w, List = list });   // writes WeaponState = 1000 + i — the same version
            for (int i = 1; i < list.Length; i++) Assert.Equal(1, w.GetComponentRO<AcousticCursor>(list[i]).LastPlace);

            w.Tick();
            w.CaptureLastTick();
            ParallelEntities.Run(w, list, list.Length, new LeftTagJob { Repo = w, List = list });
            for (int i = 1; i < list.Length; i++) Assert.Equal(1000 + i - 1, w.GetComponentRO<AcousticCursor>(list[i]).LastPlace);   // last tick's phase write
        }
        finally { FdpWorkerPool.Resize(FdpWorkerPool.Budget()); ParallelReadCheck.ClearDeclarations(); }
    }

    private struct LeftTagJob : IEntityBatchJob
    {
        public EntityRepository Repo; public Entity[] List;
        public void Execute(Entity e, int index, BatchContext ctx)
        {
            Repo.GetComponentRW<WeaponState>(e).Ammo = 1000 + index;                                   // its own: written in the phase
            if (index > 0) Repo.GetComponentRW<AcousticCursor>(e).LastPlace = Repo.GetComponentRO<WeaponState>(List[index - 1]).Ammo;   // the left one's
        }
        public void ApplyDeferred(EntityRepository repo, in Deferred d) { }
    }

    /// <summary>⭐ M-6 (CE-4485) — owning an entity owns its PARTS: a job that claims another entity (<see cref="ParallelReadCheck.OwnAlso"/>: a weapon
    /// system the unit controls) writes that entity's part (its turret) directly — visible in the same Execute — the same at 1 / 2 / 4 / 8 threads.
    /// 🔴 Red-proof: the owner test dropped from <c>IsOwnPartOfCurrent</c> ⇒ the part's write is deferred ⇒ the read-back sees the old value.</summary>
    [Fact]
    public void M6_AJobOwnsThePartsOfWhatItClaims_AndWritesThemDirectly()
    {
        try
        {
            string one = ClaimedPartsAt(1);
            Assert.StartsWith("7,", one);                                         // owner 0 read back its write to the claimed entity's part
            foreach (int t in new[] { 2, 4, 8 }) Assert.Equal(one, ClaimedPartsAt(t));
        }
        finally { FdpWorkerPool.Resize(FdpWorkerPool.Budget()); }
    }

    private static string ClaimedPartsAt(int threads)
    {
        FdpWorkerPool.Resize(threads);
        using var w = World(300, out var owners);
        w.RegisterComponent<Fdp.Tests.EntityCensusTests.CensusPart>();
        var claimed = new Entity[owners.Length];
        var parts = new Entity[owners.Length];
        for (int i = 0; i < owners.Length; i++)
        {
            claimed[i] = w.CreateEntity();                                        // the weapon system the owner controls
            parts[i] = w.CreateEntity();                                          // … and its turret part
            w.AddComponent(parts[i], new Fdp.Tests.EntityCensusTests.CensusPart { ParentEntity = claimed[i] });
            w.AddComponent(parts[i], new AcousticCursor { LastPlace = -1 });
        }
        ParallelEntities.Run(w, owners, owners.Length, new ClaimedPartJob { Repo = w, Claimed = claimed, Parts = parts });
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < owners.Length; i++) sb.Append(w.GetComponentRO<AcousticCursor>(owners[i]).LastPlace).Append(',');
        return sb.ToString();
    }

    private struct ClaimedPartJob : IEntityBatchJob
    {
        public EntityRepository Repo; public Entity[] Claimed, Parts;
        public void Execute(Entity e, int index, BatchContext ctx)
        {
            ParallelReadCheck.OwnAlso(Claimed[index]);
            Repo.AddComponent(Parts[index], new AcousticCursor { LastPlace = index + 7 });          // an upsert of the claimed entity's part
            Repo.GetComponentRW<AcousticCursor>(e).LastPlace = Repo.GetComponentRO<AcousticCursor>(Parts[index]).LastPlace;   // owned ⇒ already there
        }
        public void ApplyDeferred(EntityRepository repo, in Deferred d) { }
    }

    /// <summary>⭐⭐ E-3 (CE-4509) — "own entity: direct access" holds for a managed component a job ADDS to its own entity: the add is
    /// deferred to the merge (structural), and the job reads its own pending value until then — a read-modify-write three times in one Execute
    /// counts three, at 1 / 2 / 4 / 8 threads. 📐 Measured before: SubordinateOrders.Record on a commander that held none kept only the
    /// LAST order of the tick (the squad drills under parallel brains re-sent the others). 🔴 Red-proof: drop the own-pending read
    /// (EntityRepository.OwnPendingManaged / HasManagedCore) ⇒ every owner counts 1.</summary>
    [Fact]
    public void E3_AJobReadsItsOwnPendingManagedAdd_AReadModifyWriteKeepsEveryStep()
    {
        try
        {
            foreach (int t in new[] { 1, 2, 4, 8 }) Assert.Equal(300 * 3, OwnPendingCountAt(t));
        }
        finally { FdpWorkerPool.Resize(FdpWorkerPool.Budget()); }
    }

    [ComponentId(502)] public sealed class Tally { public int N; }   // a test-local id (502: free in production and in this project)

    /// <summary>⭐ E-3 (CE-4509) — the unmanaged twin: an "add if absent, else build on the pending add" helper (ReportQueue.Enqueue's shape)
    /// called three times in one Execute keeps all three, at 1 / 2 / 4 / 8 threads. 🔴 Red-proof: TryGetOwnPendingAdd always false ⇒ 1.</summary>
    [Fact]
    public void E3_AnAddIfAbsentHelper_BuildsOnItsOwnPendingAdd()
    {
        try
        {
            foreach (int t in new[] { 1, 2, 4, 8 })
            {
                FdpWorkerPool.Resize(t);
                using var w = World(300, out var owners);
                ParallelEntities.Run(w, owners, owners.Length, new PendingAddJob { Repo = w });
                long sum = 0;
                foreach (var e in owners) sum += w.HasComponent<WeaponState>(e) ? w.GetComponentRO<WeaponState>(e).Ammo : 0;
                Assert.Equal(300L * 3, sum);
            }
        }
        finally { FdpWorkerPool.Resize(FdpWorkerPool.Budget()); }
    }

    private struct PendingAddJob : IEntityBatchJob
    {
        public EntityRepository Repo;
        public void Execute(Entity e, int index, BatchContext ctx)
        {
            for (int k = 0; k < 3; k++)
            {
                if (Repo.HasComponent<WeaponState>(e)) { Repo.GetComponentRW<WeaponState>(e).Ammo++; continue; }
                var fresh = Repo.TryGetOwnPendingAdd<WeaponState>(e, out var pending) ? pending : default;
                fresh.Ammo++;
                Repo.AddComponent(e, fresh);                                     // deferred: the pending add the next call builds on
            }
        }
        public void ApplyDeferred(EntityRepository repo, in Deferred d) { }
    }   // a test-local id (502: free in production and in this project)

    private static int OwnPendingCountAt(int threads)
    {
        FdpWorkerPool.Resize(threads);
        using var w = World(300, out var owners);
        w.RegisterManagedComponent<Tally>();
        ParallelEntities.Run(w, owners, owners.Length, new TallyJob { Repo = w });
        int sum = 0;
        foreach (var e in owners) sum += w.HasManagedComponent<Tally>(e) ? ((Fdp.ModuleHost.Abstractions.ISimulationView)w).GetManagedComponentRO<Tally>(e).N : 0;
        return sum;
    }

    private struct TallyJob : IEntityBatchJob
    {
        public EntityRepository Repo;
        public void Execute(Entity e, int index, BatchContext ctx)
        {
            for (int k = 0; k < 3; k++)
            {
                int n = Repo.HasManagedComponent<Tally>(e) ? ((Fdp.ModuleHost.Abstractions.ISimulationView)Repo).GetManagedComponentRO<Tally>(e).N : 0;
                Repo.SetManagedComponent(e, new Tally { N = n + 1 });          // the first is an ADD: deferred to the merge
            }
        }
        public void ApplyDeferred(EntityRepository repo, in Deferred d) { }
    }

    /// <summary>⭐ N-15 (CE-4477) — a phase reads THIS tick's view even on a world no kernel captures: a view taken last tick, then the world ticks
    /// and its rows change, then a phase runs with no capture of its own ⇒ the cross reads see the NEW rows (the phase takes the view — once a tick).
    /// 📌 Measured: the editor's preview world kept its FIRST view; entities spawned later were missing and read live ⇒ a thread-count-dependent hash.
    /// 🔴 Red-proof: drop <c>EnsureLastTickView</c> from <c>ParallelEntities.Run</c> ⇒ the ring reads last tick's stale values ⇒ red.</summary>
    [Fact]
    public void N15_APhaseReadsThisTicksView_EvenWhenNoKernelTookIt()
    {
        try
        {
            FdpWorkerPool.Resize(2);
            using var w = World(256, out var list);
            ParallelReadCheck.DeclareUnmanaged<AcousticCursor>();
            w.CaptureLastTick();                                                    // last tick's view
            w.Tick();                                                               // a new tick …
            for (int i = 0; i < list.Length; i++) w.GetComponentRW<AcousticCursor>(list[i]).LastPlace = 1000 + i;   // … whose rows changed before the phase
            ParallelEntities.Run(w, list, list.Length, new RingJob { Repo = w, Ring = list, N = list.Length });
            long l = 1000 + (list.Length - 1);                                     // entity 0 reads its left neighbour (the last) at the NEW value
            for (int k = 0; k < 50; k++) l = unchecked(l * 31 + k);
            Assert.Equal(l + 0, w.GetComponentRO<AcousticCursor>(list[0]).LastPlace);
        }
        finally { FdpWorkerPool.Resize(FdpWorkerPool.Budget()); }
    }

    [Fact]
    public void N10_ASteadyRun_WithTheRuleInPlace_AllocatesNothing()
    {
        try
        {
            FdpWorkerPool.Resize(4);
            using var w = World(3000, out var list);
            ParallelReadCheck.DeclareUnmanaged<AcousticCursor>();
            var job = new RingJob { Repo = w, Ring = list, N = list.Length };
            for (int i = 0; i < 30; i++) { w.CaptureLastTick(); ParallelEntities.Run(w, list, list.Length, job); }
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 20; i++) { w.CaptureLastTick(); ParallelEntities.Run(w, list, list.Length, job); }
            long after = GC.GetAllocatedBytesForCurrentThread();
            _out.WriteLine($"20 ticks (last-tick capture + phase) over 3000 entities: {after - before} B");
            Assert.Equal(0, after - before);
        }
        finally { FdpWorkerPool.Resize(FdpWorkerPool.Budget()); ParallelReadCheck.ClearDeclarations(); }
    }

    // ── ⭐⭐ CE-9013 (DESIGN_Occurrence_Scoped_Storage §34.7) — an own component ADDED in the phase and WRITTEN before the merge ─────────────

    [ComponentId(479)] private unsafe struct Blob { public fixed byte B[2048]; }

    private unsafe struct OwnRawJob : IEntityBatchJob
    {
        public EntityRepository Repo;
        public void Execute(Entity e, int index, BatchContext ctx)
        {
            if (index % 3 != 0) return;
            byte* p = ctx.AllocateOwnRaw(e, ComponentType<Blob>.ID, sizeof(Blob));
            for (int k = 0; k < sizeof(Blob); k++) if (p[k] != 0) throw new InvalidOperationException("not zeroed");
            p[0] = (byte)index; p[2047] = (byte)(index >> 8);
            if (ctx.OwnRaw(e.Index, ComponentType<Blob>.ID) != p) throw new InvalidOperationException("not found by address");
            if (Repo.HasComponent<Blob>(e)) throw new InvalidOperationException("added inside the phase");
            if (index % 9 == 0) Repo.DestroyEntity(e);   // a pending add on an entity destroyed in the same tick is dropped
        }
        public void ApplyDeferred(EntityRepository repo, in Deferred d) { }
    }

    private static unsafe string OwnRawAt(int threads, int n = 1200)
    {
        FdpWorkerPool.Resize(threads);
        using var w = World(n, out var list);
        w.RegisterComponent<Blob>();
        ParallelEntities.Run(w, list, n, new OwnRawJob { Repo = w });
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < n; i++)
        {
            if (!w.IsAlive(list[i])) { sb.Append('x'); continue; }
            if (!w.HasComponent<Blob>(list[i])) { sb.Append('-'); continue; }
            var b = w.GetComponentRO<Blob>(list[i]);
            sb.Append(b.B[0]).Append(':').Append(b.B[2047]).Append(',');
        }
        sb.Append('|');
        foreach (var e in w.Query().With<Blob>().Build()) sb.Append(e.Index).Append(',');   // the per-type add order the merge left
        return sb.ToString();
    }

    /// <summary>
    /// ⭐⭐ CE-9013 — <c>BatchContext.AllocateOwnRaw</c>: zeroed bytes the job writes and finds again by address; NOT a component during the
    /// phase; at the merge it IS one, with the bytes the job wrote, the same at 1 / 2 / 4 / 8 threads; an entity destroyed in the same tick gets
    /// nothing. 🔴 Red-proofs: <c>PlayOwnRaw</c> not called at the merge ⇒ no entity has the component; played after <c>Commands.Playback</c>
    /// ⇒ unchanged here (the destroy wins either way), so the order rail is the 1 / 2 / 4 / 8 sameness.
    /// </summary>
    [Fact]
    public void CE9013_AnOwnRawAdd_IsWritableInThePhase_AndLandsAtTheMerge_TheSameAt1_2_4_8Threads()
    {
        try
        {
            var one = OwnRawAt(1);
            Assert.Contains("3:0,", one);                     // entity index 3 wrote (3, 0)
            Assert.StartsWith("x", one);                      // index 0: destroyed in the tick (0 % 9 == 0) ⇒ no add
            foreach (int t in new[] { 2, 4, 8 }) Assert.Equal(one, OwnRawAt(t));
        }
        finally { FdpWorkerPool.Resize(FdpWorkerPool.Budget()); }
    }

    private unsafe struct OtherRawJob : IEntityBatchJob
    {
        public Entity Other;
        public void Execute(Entity e, int index, BatchContext ctx) => ctx.AllocateOwnRaw(Other, ComponentType<Blob>.ID, sizeof(Blob));
        public void ApplyDeferred(EntityRepository repo, in Deferred d) { }
    }

    /// <summary>⭐ CE-9013 — only the entity the job is processing: another entity's raw add throws (that one goes through the command buffer).</summary>
    [Fact]
    public void CE9013_AnOwnRawAdd_ForAnotherEntity_Throws()
    {
        try
        {
            FdpWorkerPool.Resize(2);
            using var w = World(4, out var list);
            w.RegisterComponent<Blob>();
            Assert.ThrowsAny<Exception>(() => ParallelEntities.Run(w, new[] { list[0] }, 1, new OtherRawJob { Other = list[1] }));
            Assert.False(w.HasComponent<Blob>(list[1]));
        }
        finally { FdpWorkerPool.Resize(FdpWorkerPool.Budget()); }
    }
    // ── ⭐ CE-13176 / R-4435 (DESIGN_Parallel_Simulation.md §18.2d) — EXISTENCE answers from the same world as the VALUE ──
    //    🔒 User: "has component simply must not return something else than what get component is accessing."
    //    📐 The defect: HasComponent<T>(other) asked the LIVE world while GetComponentRO<T>(other) took the LAST-TICK copy, so a
    //    component another entity gained mid-tick passed the guard and the read then threw. 8 of the 10 civilian demos aborted on it.

    /// <summary>The classic guard-then-read on ANOTHER entity. If the two disagree the read throws (checks on).</summary>
    private struct GuardThenReadJob : IEntityBatchJob
    {
        public EntityRepository Repo; public Entity[] Ring; public int N;
        public void Execute(Entity e, int index, BatchContext ctx)
        {
            var other = Ring[(index + N - 1) % N];
            Repo.GetComponentRW<AcousticCursor>(e).LastPlace = Repo.HasComponent<WeaponState>(other) ? Repo.GetComponentRO<WeaponState>(other).Ammo : -1L;
        }
        public void ApplyDeferred(EntityRepository repo, in Deferred d) { }
    }

    /// <summary>The same guard, with <see cref="WeaponState"/> declared STABLE by the job ⇒ both halves are served LIVE (N-11).</summary>
    private struct StableGuardJob : IEntityBatchJob, IStableReads
    {
        public EntityRepository Repo; public Entity[] Ring; public int N;
        public void DeclareStableReads(PhaseReadSet reads) => reads.Unmanaged<WeaponState>();
        public void Execute(Entity e, int index, BatchContext ctx)
        {
            var other = Ring[(index + N - 1) % N];
            Repo.GetComponentRW<AcousticCursor>(e).LastPlace = Repo.HasComponent<WeaponState>(other) ? Repo.GetComponentRO<WeaponState>(other).Ammo : -1L;
        }
        public void ApplyDeferred(EntityRepository repo, in Deferred d) { }
    }

    /// <summary>An existence check on another entity for a type NOTHING declares.</summary>
    private struct UndeclaredHasJob : IEntityBatchJob
    {
        public EntityRepository Repo; public Entity[] Ring; public int N;
        public void Execute(Entity e, int index, BatchContext ctx)
            => Repo.GetComponentRW<AcousticCursor>(e).LastPlace = Repo.HasComponent<WeaponState>(Ring[(index + N - 1) % N]) ? 1L : 0L;
        public void ApplyDeferred(EntityRepository repo, in Deferred d) { }
    }

    /// <summary>The managed twin of <see cref="GuardThenReadJob"/>.</summary>
    private struct ManagedGuardThenReadJob : IEntityBatchJob
    {
        public EntityRepository Repo; public Entity[] Ring; public int N;
        public void Execute(Entity e, int index, BatchContext ctx)
        {
            var other = Ring[(index + N - 1) % N];
            Repo.GetComponentRW<AcousticCursor>(e).LastPlace = Repo.HasComponent<Tally>(other) ? 1L : -1L;   // the GUARD is what the routing changed
        }
        public void ApplyDeferred(EntityRepository repo, in Deferred d) { }
    }

    /// <summary>⭐ CE-13176 — ROUTING CASE "declared, served from the LAST-TICK world": a component another entity GAINED during this tick
    /// (added serially after the capture) reads as ABSENT, so the guarded read is never made. 🔴 Red-proof: drop the routing from
    /// <c>HasUnmanagedComponent</c> and the guard says TRUE while <c>GetComponentRO</c> takes the last tick ⇒ this throws "undeclared/last-tick"
    /// exactly as the civilian demos did.</summary>
    [SkippableFact]
    public void CE13176_AComponentGainedThisTick_IsAbsentToAnotherEntitysGuard_AndTheReadIsNeverMade()
    {
        Skip.IfNot(ParallelReadCheck.Compiled && !ParallelReadCheck.Survey, "run with HROT_READ_CHECK=1");
        try
        {
            ParallelReadCheck.ClearDeclarations();
            FdpWorkerPool.Resize(4);
            const int n = 64;
            using var w = World(n, out var list);
            ParallelReadCheck.DeclareUnmanaged<WeaponState>();
            w.CaptureLastTick();                                                     // nobody has WeaponState at the tick start
            for (int i = 0; i < n; i++) w.AddComponent(list[i], new WeaponState { Ammo = i });   // gained DURING the tick, serially

            ParallelEntities.Run(w, list, n, new GuardThenReadJob { Repo = w, Ring = list, N = n });   // must not throw

            for (int i = 0; i < n; i++) Assert.Equal(-1L, w.GetComponentRO<AcousticCursor>(list[i]).LastPlace);
        }
        finally { ParallelReadCheck.ClearDeclarations(); FdpWorkerPool.Resize(FdpWorkerPool.Budget()); }
    }

    /// <summary>⭐ CE-13176 — ROUTING CASE "declared STABLE by the job": both halves are served LIVE, so the guard sees the component the
    /// other entity gained this tick and the read returns its live value — the two still agree.</summary>
    [SkippableFact]
    public void CE13176_AStableDeclaredExistenceCheck_IsServedLive_LikeItsRead()
    {
        Skip.IfNot(ParallelReadCheck.Compiled && !ParallelReadCheck.Survey, "run with HROT_READ_CHECK=1");
        try
        {
            ParallelReadCheck.ClearDeclarations();
            FdpWorkerPool.Resize(4);
            const int n = 64;
            using var w = World(n, out var list);
            w.CaptureLastTick();
            for (int i = 0; i < n; i++) w.AddComponent(list[i], new WeaponState { Ammo = i });

            ParallelEntities.Run(w, list, n, new StableGuardJob { Repo = w, Ring = list, N = n });

            for (int i = 0; i < n; i++)
                Assert.Equal((long)((i + n - 1) % n), w.GetComponentRO<AcousticCursor>(list[i]).LastPlace);   // the LIVE value of the left neighbour
        }
        finally { ParallelReadCheck.ClearDeclarations(); FdpWorkerPool.Resize(FdpWorkerPool.Budget()); }
    }

    /// <summary>⭐ CE-13176 — ROUTING CASE "undeclared, checks on": the existence check throws exactly as the READ of the same type does,
    /// so an undeclared guard is found by the survey instead of silently crossing threads.</summary>
    [SkippableFact]
    public void CE13176_AnUndeclaredExistenceCheck_Throws_LikeAnUndeclaredRead()
    {
        Skip.IfNot(ParallelReadCheck.Compiled && !ParallelReadCheck.Survey, "run with HROT_READ_CHECK=1");
        try
        {
            ParallelReadCheck.ClearDeclarations();
            FdpWorkerPool.Resize(4);
            const int n = 32;
            using var w = World(n, out var list);
            w.CaptureLastTick();
            for (int i = 0; i < n; i++) w.AddComponent(list[i], new WeaponState { Ammo = i });

            Assert.ThrowsAny<Exception>(() =>
                ParallelEntities.Run(w, list, n, new UndeclaredHasJob { Repo = w, Ring = list, N = n }));
        }
        finally { ParallelReadCheck.ClearDeclarations(); FdpWorkerPool.Resize(FdpWorkerPool.Budget()); }
    }

    /// <summary>⭐ CE-13176 — the MANAGED twin of the headline case.</summary>
    [SkippableFact]
    public void CE13176_AManagedComponentGainedThisTick_IsAbsentToAnotherEntitysGuard()
    {
        Skip.IfNot(ParallelReadCheck.Compiled && !ParallelReadCheck.Survey, "run with HROT_READ_CHECK=1");
        try
        {
            ParallelReadCheck.ClearDeclarations();
            FdpWorkerPool.Resize(4);
            const int n = 48;
            using var w = World(n, out var list);
            w.RegisterManagedComponent<Tally>();
            ParallelReadCheck.DeclareManaged<Tally>();
            w.CaptureLastTick();
            for (int i = 0; i < n; i++) w.AddManagedComponent(list[i], new Tally { N = i });

            ParallelEntities.Run(w, list, n, new ManagedGuardThenReadJob { Repo = w, Ring = list, N = n });

            for (int i = 0; i < n; i++) Assert.Equal(-1L, w.GetComponentRO<AcousticCursor>(list[i]).LastPlace);
        }
        finally { ParallelReadCheck.ClearDeclarations(); FdpWorkerPool.Resize(FdpWorkerPool.Budget()); }
    }

    /// <summary>⭐ CE-13176 (R-2084) — the routed existence check allocates NOTHING on a steady run.</summary>
    [SkippableFact]
    public void CE13176_TheRoutedExistenceCheck_AllocatesNothing_InASteadyRun()
    {
        Skip.IfNot(ParallelReadCheck.Compiled && !ParallelReadCheck.Survey, "run with HROT_READ_CHECK=1");
        try
        {
            ParallelReadCheck.ClearDeclarations();
            FdpWorkerPool.Resize(4);
            const int n = 256;
            using var w = World(n, out var list);
            ParallelReadCheck.DeclareUnmanaged<WeaponState>();
            w.CaptureLastTick();
            for (int i = 0; i < n; i++) w.AddComponent(list[i], new WeaponState { Ammo = i });

            var job = new GuardThenReadJob { Repo = w, Ring = list, N = n };
            for (int warm = 0; warm < 3; warm++) ParallelEntities.Run(w, list, n, job);   // warm the pools

            long before = GC.GetAllocatedBytesForCurrentThread();
            ParallelEntities.Run(w, list, n, job);
            long after = GC.GetAllocatedBytesForCurrentThread();

            Assert.Equal(0, after - before);
        }
        finally { ParallelReadCheck.ClearDeclarations(); FdpWorkerPool.Resize(FdpWorkerPool.Budget()); }
    }

}
