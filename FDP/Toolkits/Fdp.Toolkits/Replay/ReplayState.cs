using Fdp.Core;
using Fdp.ModuleHost.Abstractions;

namespace Fdp.Toolkit.Replay
{
    /// <summary>
    /// ⭐⭐⭐ <b>CE-3329 P2 — "is this world a replay?", one flag IN the world.</b> 📄 docs/DESIGN_Replay_Time_Axis_And_Review.md §12l.
    /// </summary>
    /// <remarks>
    /// <para>⭐ Every system that WRITES world state — that would simulate, spawn, destroy or move what the recording already holds —
    /// opens with <c>if (ReplayState.IsActive(view)) return;</c>. Egress, playback, the recorder, presentation and diagnostics never
    /// read it. 🔒 User, `2026-10-26`: <i>"Cannot every system simply check if there is a replay or not and behave according to that?"</i>
    /// — approved: <i>"P2 using the replay flag approved."</i></para>
    /// <para>⭐ Set by whatever installs a replay (<c>EcsRecordReplayController</c> on every ECS host, the Replay Browser for its own
    /// world), so no host wires a predicate into a system. ⛔ SUPERSEDED: an injected <c>Func&lt;bool&gt;? IsReplayActive</c> per
    /// system (six of them, wired in five host roots) — a host that forgot the wiring left the system writing during a replay, silently.</para>
    /// <para>⭐ A Transient world singleton (the <c>EgressHold</c> / <c>WorldEpoch</c> pattern): a keyframe never carries it, so a
    /// seek or a review's return cannot flip it. Created once by <see cref="Ensure"/> on the frame thread; afterwards only its
    /// volatile flag changes, so the async prepare that installs a replay never writes a singleton off the frame thread.</para>
    /// </remarks>
    [ComponentId(GlobalComponentIds.ReplayState)]
    [DataPolicy(DataPolicy.Transient)]
    public sealed class ReplayState
    {
        private volatile bool _active;
        private volatile bool _listening;
        // ⭐ CE-3907 — a review's return: the live point the clock is coming back to, and how many returns there have been
        private double _returnSim;
        private volatile int _returns;

        /// <summary>Creates the world's flag (off) if it has none. Call where the world is built or the controller is composed.</summary>
        public static ReplayState Ensure(EntityRepository world)
        {
            var s = world.HasSingletonManaged<ReplayState>() ? world.GetSingletonManaged<ReplayState>() : null;
            if (s == null) { s = new ReplayState(); world.SetSingletonManaged(s); }
            return s;
        }

        /// <summary>The world shows a recording from now on.</summary>
        public static void Enter(EntityRepository world) => Ensure(world)._active = true;

        /// <summary>The world is live again (no-op when it never replayed).</summary>
        public static void Leave(EntityRepository world)
        {
            if (world.HasSingletonManaged<ReplayState>() && world.GetSingletonManaged<ReplayState>() is { } s) { s._active = false; s._listening = false; }
        }

        /// <summary>⭐ CE-3907 — a review is about to END and this world's clock will come back to <paramref name="liveSimSeconds"/> only some frames after the
        /// flag clears (the put-back, then the master's snap). Whoever runs on world time and must not see it go backwards (the device clock) holds until it has
        /// (<see cref="LivePointGate"/>). Call BEFORE the replay is torn down.</summary>
        public static void ExpectReturn(EntityRepository world, double liveSimSeconds)
        {
            var s = Ensure(world);
            System.Threading.Volatile.Write(ref s._returnSim, liveSimSeconds);
            s._returns++;
        }

        /// <summary>⭐ CE-3907 — the latest return (<paramref name="number"/> counts them, 0 = never) and its live point.</summary>
        public static bool LastReturn(ISimulationView view, out int number, out double liveSimSeconds)
        {
            var s = view is EntityRepository repo && repo.HasSingletonManaged<ReplayState>() ? repo.GetSingletonManaged<ReplayState>() : null;
            number = s?._returns ?? 0;
            liveSimSeconds = s == null ? 0 : System.Threading.Volatile.Read(ref s._returnSim);
            return number != 0;
        }

        /// <summary>⭐ R-4012 — the replay's moment is outside this node's recording: the world is the owners' flood from the wire
        /// (ghosts only), not a restore. Set by <c>PlaybackTickSystem</c> whenever its span state changes.</summary>
        public static void SetListening(EntityRepository world, bool listening) => Ensure(world)._listening = listening;

        // ⭐ CE-3935 — the debugger's per-frame check (data breakpoints), so a replay that applies several recorded frames in one tick checks each.
        //   📐 Keyed by the WORLD OBJECT, ⛔ not held in this singleton: a scenario load / replay open clears the world's singletons, and a check
        //   installed once at construction was silently gone (measured: advance-frames ran 5000 frames past a breakpoint). Weak: a world is not kept alive.
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<EntityRepository, IReplayFrameCheck> FrameChecks = new();

        /// <summary>⭐ CE-3935 — install the check every replayed frame of this world goes through (one per world; the last wins; null removes it).</summary>
        public static void SetFrameCheck(EntityRepository world, IReplayFrameCheck? check)
        {
            FrameChecks.Remove(world);
            if (check != null) FrameChecks.Add(world, check);
        }

        /// <summary>⭐ CE-3935 — the installed per-frame check, or <see langword="null"/>.</summary>
        public static IReplayFrameCheck? FrameCheckOf(EntityRepository world) => FrameChecks.TryGetValue(world, out var c) ? c : null;

        /// <summary>⭐ A replay that RESTORES this node's own recording: every pose is the recording's. A LISTENING replay builds its
        /// world from the wire, so the ghost smoothers (dead reckoning, geodetic smoothing) still run there — they read this, not
        /// <see cref="IsActive"/>.</summary>
        public static bool IsRestoring(ISimulationView view)
            => view is EntityRepository repo && repo.HasSingletonManaged<ReplayState>()
               && repo.GetSingletonManaged<ReplayState>() is { _active: true, _listening: false };

        /// <summary>⭐ Is this world showing a recording? A world with no flag is live.</summary>
        public static bool IsActive(ISimulationView view)
            => view is EntityRepository repo && repo.HasSingletonManaged<ReplayState>() && repo.GetSingletonManaged<ReplayState>()?._active == true;
    }
}
