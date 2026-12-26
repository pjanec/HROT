using System;
using System.Collections.Generic;
using Fdp.Core;
using Xunit;
using System.Numerics;
using A = Fdp.Core.SimTransform;      // ⭐ CE-16024 — production, not a fixture
using B = Fdp.Core.SimVelocity;
using C = Fdp.Toolkit.Combat.Components.Health;             // ⭐ CE-16024 — this test needs FIVE
using D = Fdp.Toolkit.Combat.Components.WeaponState;       //   DISTINCT component types, so A..E are
using E = Fdp.Toolkit.Motion.AirArena;                     //   five different production components

namespace Fdp.Tests
{
    /// <summary>
    /// ⭐ <c>CE-2418</c> — inside <see cref="EntityRepository.QueryIndexScope"/> a query walks only the entities of its rarest included type
    /// (a candidate index built from the masks in one pass). Every answer must be the plain walk's — the same entities in the same order:
    /// random worlds, every include / exclude mix, a component added or an entity destroyed / created INSIDE the scope, an enumerator nested
    /// in another, a mask written out of band (as ghost promotion and spawning do) in a later frame, a wholesale rewrite within one. 🔴 Red-proofs: the
    /// frame dropped from the freshness key ⇒ the out-of-band entity is missed; half the candidates dropped ⇒ the answers differ.
    /// </summary>
    public class QueryCandidateIndexTests
    {
        private static EntityRepository World(int seed, out Random rng)
        {
            var w = new EntityRepository();
            w.RegisterComponent<A>(); w.RegisterComponent<B>(); w.RegisterComponent<C>(); w.RegisterComponent<D>(); w.RegisterComponent<E>();
            rng = new Random(seed);
            for (int i = 0; i < 3000; i++)
            {
                var e = w.CreateEntity();
                if (rng.Next(2) == 0) w.AddComponent(e, new A { Position = new WorldPoint(i, 0f, 0f) });
                if (rng.Next(4) == 0) w.AddComponent(e, new B { Linear = new Vector3(i, 0f, 0f) });
                if (rng.Next(10) == 0) w.AddComponent(e, new C { Current = i });
                if (rng.Next(50) == 0) w.AddComponent(e, new D { Ammo = i });
                if (rng.Next(200) == 0) w.AddComponent(e, new E { Centre = new Vector3(i, 0f, 0f) });
            }
            for (int i = 0; i < 300; i++)
            {
                int idx = rng.Next(1, 3000);
                var e = new Entity(idx, w.GetEntityIndex().GetMetadata(idx).Generation);
                if (w.IsAlive(e)) w.DestroyEntity(e);
            }
            return w;
        }

        private static IEnumerable<EntityQuery> Queries(EntityRepository w)
        {
            yield return w.Query().With<A>().Build();
            yield return w.Query().With<E>().Build();
            yield return w.Query().With<A>().With<B>().Build();
            yield return w.Query().With<B>().With<D>().Without<C>().Build();
            yield return w.Query().With<C>().Without<A>().Build();
            yield return w.Query().With<A>().With<B>().With<C>().With<D>().Build();
            yield return w.Query().Without<A>().Build();   // nothing included: walks everything
        }

        private static List<int> Walk(EntityQuery q) { var l = new List<int>(); foreach (var e in q) l.Add(e.Index); return l; }

        private static void SameInsideAndOut(EntityRepository w, string when)
        {
            var plain = new List<List<int>>();
            foreach (var q in Queries(w)) plain.Add(Walk(q));
            using (w.QueryIndexScope())
            {
                int k = 0;
                foreach (var q in Queries(w)) { var got = Walk(q); Assert.True(System.Linq.Enumerable.SequenceEqual(plain[k++], got), $"{when}: query {k - 1}: {plain[k - 1].Count} vs {got.Count}"); }
            }
        }

        [Fact]
        public void CE2418_InsideTheScope_EveryQueryAnswersAsThePlainWalk()
        {
            using var w = World(2418, out var rng);
            SameInsideAndOut(w, "a fresh world");

            using (w.QueryIndexScope())
            {
                var before = Walk(w.Query().With<E>().Build());
                var late = w.CreateEntity();                       // a structural change INSIDE the scope
                w.AddComponent(late, new E { Centre = new Vector3(1, 0f, 0f) });
                var after = Walk(w.Query().With<E>().Build());
                Assert.Equal(before.Count + 1, after.Count);
                Assert.Contains(late.Index, after);

                var outer = new List<int>();                       // an enumerator nested in another
                foreach (var a in w.Query().With<D>().Build())
                {
                    outer.Add(a.Index);
                    _ = Walk(w.Query().With<C>().Build());
                }
                Assert.Equal(Walk(w.Query().With<D>().Build()), outer);
            }

            // a mask written OUT OF BAND between scopes (ghost promotion / playback set bits directly)
            //   on an EXISTING entity, with no structural change at all — the next FRAME's build catches it (those writers run outside the
            //   Export phase, before the frame's first egress scope)
            var withA = Walk(w.Query().With<A>().Without<E>().Build());
            int sneaky = withA[withA.Count / 2];
            using (w.QueryIndexScope()) Assert.DoesNotContain(sneaky, Walk(w.Query().With<E>().Build()));
            w.Tick();
            w.GetEntityIndex().GetComponentMaskUnsafe(sneaky).SetBit(ComponentType<E>.ID);   // no stamp, no counter moves
            using (w.QueryIndexScope()) Assert.Contains(sneaky, Walk(w.Query().With<E>().Build()));
            // a wholesale rewrite (a restore) within the SAME frame that ADDS a bit is caught by the mask epoch
            int other = withA[withA.Count / 3];
            using (w.QueryIndexScope()) Assert.DoesNotContain(other, Walk(w.Query().With<E>().Build()));
            w.GetEntityIndex().GetComponentMaskUnsafe(other).SetBit(ComponentType<E>.ID);
            w.GetEntityIndex().RebuildMetadata();
            using (w.QueryIndexScope()) Assert.Contains(other, Walk(w.Query().With<E>().Build()));
            w.GetEntityIndex().GetComponentMaskUnsafe(other).ClearBit(ComponentType<E>.ID);
            w.GetEntityIndex().GetComponentMaskUnsafe(sneaky).ClearBit(ComponentType<E>.ID);

            for (int round = 0; round < 3; round++)
            {
                for (int i = 0; i < 200; i++)
                {
                    var e = w.CreateEntity();
                    w.AddComponent(e, new B { Linear = new Vector3(i, 0f, 0f) });
                    if (rng.Next(3) == 0) w.AddComponent(e, new D { Ammo = i });
                }
                w.Tick();
                SameInsideAndOut(w, $"round {round}");
            }
        }

        /// <summary>
        /// ⭐⭐ CE-5050 — a query on ANOTHER thread while the tick's thread holds the scope never BUILDS the shared index. 📐 The scope is the repository's (a
        /// depth counter), so a debug-API read on the HTTP thread during the egress's scope rebuilt the one index under the egress: two builds clearing each
        /// other's counts ⇒ <c>IndexOutOfRangeException</c> in <c>Build</c> and a dead SimHost (5 of 8 split runs). The "tick" thread opens the scope, changes
        /// the structure (a component on and off ⇒ the index stale) and queries — it rebuilds every pass; a second thread queries the same repository
        /// without pause. ⭐ Then: no thread throws, and the tick's own answers stay the plain walk's.
        /// 🔴 Red-proof: the owner check in <c>TryQueryCandidates</c> removed ⇒ the second thread builds too ⇒ an exception (measured).
        /// </summary>
        [Fact]
        public void CE5050_AQueryOnAnotherThread_DuringTheScope_NeverBuildsTheSharedIndex()
        {
            var w = World(5050, out var rng);
            var toggled = new List<Entity>();
            foreach (var e in w.Query().With<B>().Without<E>().Build()) { toggled.Add(e); if (toggled.Count == 200) break; }
            var expected = Walk(w.Query().With<A>().With<B>().Build());
            var stop = new System.Threading.ManualResetEventSlim();
            Exception? other = null;
            var reader = new System.Threading.Thread(() =>
            {
                try { while (!stop.IsSet) foreach (var q in Queries(w)) foreach (var _ in q) { } }
                catch (Exception ex) { other = ex; }
            }) { IsBackground = true };
            reader.Start();
            var until = DateTime.UtcNow.AddSeconds(1.5);
            int passes = 0;
            try
            {
                while (DateTime.UtcNow < until && other == null)
                {
                    using (w.QueryIndexScope())
                    {
                        var e = toggled[passes++ % toggled.Count];
                        w.AddComponent(e, new E { Centre = new Vector3(1, 0f, 0f) });   // ⭐ the structure moves ⇒ the index is stale ⇒ the owner rebuilds it
                        Assert.Equal(expected, Walk(w.Query().With<A>().With<B>().Build()));
                        foreach (var q in Queries(w)) foreach (var _ in q) { }
                        w.RemoveComponent<E>(e);
                    }
                }
            }
            finally { stop.Set(); reader.Join(5000); }
            Assert.True(other == null, "the second thread's query threw: " + other);
            Assert.True(passes > 50, $"the tick ran only {passes} passes");
        }

        [Fact]
        public void CE2418_ASteadyScopeAllocatesNothing()
        {
            using var w = World(7, out _);
            var q = w.Query().With<B>().With<C>().Build();
            using (w.QueryIndexScope()) _ = Walk(q);   // grow once
            for (int i = 0; i < 3; i++)                 // and run the measured shape once, so first-use JIT work is outside the window
                using (w.QueryIndexScope())
                    foreach (var e in q) { }
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 20; i++)
                using (w.QueryIndexScope())
                    foreach (var e in q) { }
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        }
    }
}
