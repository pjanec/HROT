using Fdp.Core;
using Fdp.ModuleHost.Abstractions;

namespace Fdp.Toolkit.Time
{
    /// <summary>
    /// Entry point for reading simulation time: <c>SimClock.Of(view).IsAdvancing</c>.
    ///
    /// <para>Takes the world (or a view of it) rather than a time controller, deliberately. A
    /// controller's <c>GetCurrentState()</c> builds a state with a ZERO delta, so a caller that asked
    /// the controller would be told "halted" on every frame including the running ones. The delta is
    /// only meaningful on the instance the kernel pushed into the world this frame, which is what
    /// this reads.</para>
    /// </summary>
    public static class SimClock
    {
        /// <summary>
        /// Reads the clock of the world behind <paramref name="view"/>.
        ///
        /// <para>The cast to <see cref="EntityRepository"/> is the engine's own convention for
        /// escalating from a read-only view — <c>CarKinematicsSystem</c>,
        /// <c>InteractionDispatcherSystem</c> and <c>MissionAdapterSystem</c> all do exactly this.
        /// The alternative was widening <see cref="ISimulationView"/>, which carries no singleton
        /// accessor at all and has over a thousand references.</para>
        ///
        /// <para>A view with no repository behind it reports halted rather than throwing: a clock
        /// nobody is driving is not advancing, and that is the honest answer.</para>
        /// </summary>
        /// <para>⭐ <c>CE-3775</c> (R-2084) — returns the STRUCT clock: <c>SimClock.Of(view).TotalTime</c> is a plain call, no 24 B box (📐 CE-3772: every
        /// <c>WorldQuery.Of</c> paid one). A caller that keeps an <see cref="ISimClock"/> boxes once, where it stores it.</para>
        public static WorldSimClock Of(ISimulationView? view) => new WorldSimClock(view as EntityRepository);

        /// <summary>Reads the clock of <paramref name="world"/> directly.</summary>
        public static WorldSimClock Of(EntityRepository? world) => new WorldSimClock(world);   // ⭐ CE-3775 — the struct, no box

        /// <summary>
        /// ⭐ CE-4635 (a cross-lane edit, ui) — the world's <see cref="ISimClock.TotalTime"/> WITHOUT the 24 B box <see cref="Of(EntityRepository?)"/> costs (the struct clock is
        /// returned as an interface): what a per-frame reader (a renderer's draw pass, R-2084) asks. 0 with no repository or no <c>GlobalTime</c> yet — the same answer as
        /// the clock's. <see cref="WorldSimClock.TotalTime"/> reads through this, so there is one owner of the rule.
        /// </summary>
        public static double TotalTimeOf(EntityRepository? world)
            => world != null && world.HasSingletonUnmanaged<GlobalTime>() ? world.GetSingletonUnmanagedRO<GlobalTime>().TotalTime : 0.0;

        /// <summary>
        /// ⭐ <c>CE-4870</c> / <c>CE-2532</c> — the sim time of any VIEW: its <see cref="GlobalTime"/> (what a module's SNAPSHOT is given, CE-3267
        /// <c>CopyClockFrom</c>), else <see cref="ISimulationView.Time"/>. ⛔ Never <c>view.Time</c> alone on a snapshot: <c>SyncFrom</c> does not copy it,
        /// so it reads 0 for ever — 📌 measured: the EQS fire keep-out saw no fire (CE-4870) and the world survey's cadence never came due (CE-2532).
        /// </summary>
        public static double NowOf(ISimulationView view)
            => view is EntityRepository r && r.HasSingletonUnmanaged<GlobalTime>() ? r.GetSingletonUnmanagedRO<GlobalTime>().TotalTime : view.Time;
    }
}
