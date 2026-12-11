using System;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;

namespace Fdp.Toolkit.World
{
    /// <summary>
    /// ⭐ <c>CE-4870</c> / <c>CE-4871</c> — an <see cref="EntityQuery"/> held PER THREAD per repository, for code the EQS solver runs on several workers at
    /// once. ⛔ <c>Query()</c> there allocates: a caller that finds the repository's one pooled builder busy gets a fresh one (~300 B) — 📌 measured by
    /// <c>EqsModuleTests.P1</c> (304 / 608 B on a warm parallel solve). The built query itself is immutable and the repository hands the same one out per
    /// filter, so a few slots per thread (a module's snapshots come from a pool) make the steady state allocation-free. <typeparamref name="TTag"/> names
    /// the query (one closed type ⇒ its own per-thread slots); <paramref name="build"/> must be a STATIC lambda (no capture ⇒ no allocation per call).
    /// </summary>
    public static class PerThreadQuery<TTag>
    {
        private const int Slots = 4;
        [ThreadStatic] private static EntityRepository?[]? _repos;
        [ThreadStatic] private static EntityQuery?[]? _queries;
        [ThreadStatic] private static int _next;

        /// <summary>The query <paramref name="build"/> makes on <paramref name="view"/>, cached for this thread (a view that is no repository builds each time).</summary>
        public static EntityQuery On(ISimulationView view, Func<ISimulationView, EntityQuery> build)
        {
            if (view is not EntityRepository repo) return build(view);
            var repos = _repos ??= new EntityRepository?[Slots];
            var queries = _queries ??= new EntityQuery?[Slots];
            for (int i = 0; i < Slots; i++)
                if (ReferenceEquals(repos[i], repo)) return queries[i]!;
            var q = build(repo);
            int slot = _next; _next = (slot + 1) % Slots;
            repos[slot] = repo; queries[slot] = q;
            return q;
        }
    }
}
