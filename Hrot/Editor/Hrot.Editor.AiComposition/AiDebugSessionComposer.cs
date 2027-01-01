using Hrot.Diagnostics.Breakpoints;
using Hrot.Editor.AiShared.Debug;

namespace Hrot.Editor.AiComposition;

/// <summary>
/// ⭐ The three objects a host needs to debug BTree and HSM behaviours: one tracer coordinator and
/// the two sessions that share it.
/// </summary>
/// <param name="Coordinator">The shared, time-controlling <see cref="AiTracerCoordinator"/>.</param>
/// <param name="BTree">The BTree debug session, already holding the coordinator.</param>
/// <param name="Hsm">The HSM debug session, already holding the coordinator.</param>
public sealed record AiDebugSessions(
    AiTracerCoordinator Coordinator,
    Hrot.BTree.Editor.Debug.BTreeDebugSession BTree,
    Hrot.Hsm.Editor.Debug.HsmDebugSession Hsm);

/// <summary>
/// ⭐⭐⭐ <b><c>CE-349</c> — ONE CONSTRUCTION OF THE AI DEBUG SESSIONS, CALLED BY BOTH HOSTS.</b>
/// 📄 <c>DESIGN_Occurrence_Scoped_Storage.md</c> §32.24.
///
/// <para>📐 What was duplicated: three <c>new</c>s in each host, and they had DRIFTED — the editor
/// passed a coordinator, CGF passed none, so <c>BTreeDebugSession.Pause/Step/Continue</c> were live
/// on one host and silent no-ops on the other. ⚠ That drift is exactly what a shared composer makes
/// impossible to reintroduce.</para>
///
/// <para>⛔⛔ <b>It REFUSES a null controller, and that refusal is the point.</b> The defect this
/// programme keeps meeting is a capability that is built, registered and inert — <c>T4d</c> found it
/// here once already, when production constructed the bare <see cref="AiTracerCoordinator"/> and a
/// BTree tracer asking the simulation to stop did nothing at all, with no error and no log.
/// 🔒 *"A production caller that HAS a dependency must PASS it."* ⇒ a host that reaches this method
/// without a time controller fails LOUDLY at startup instead of shipping dead buttons.</para>
/// </summary>
/// <summary>
/// ⭐ <b>A node's AI debug surface</b> — the sessions and the blueprint registry the debug API's trace and variables
/// routes read, bound to ONE world. 📄 <c>docs/blueprints/DESIGN_Cluster_Ai_Debug_Surface.md</c> §2 D1–D2 (<c>CE-476</c>).
/// </summary>
/// <remarks>
/// ⭐ A host builds it from what it already composed and hands it over; the cluster's debug API resolves it against the
/// ACTIVE perspective's world (<see cref="World"/>), so it can never answer with another node's sessions.
/// ⛔ Building sessions here would be a second composition for one world — <see cref="AiDebugSessionComposer"/> is the one.
/// </remarks>
public sealed record AiDebugSurface(
    Fdp.Core.EntityRepository World,
    Hrot.BTree.Editor.Debug.BTreeDebugSession? BTree,
    Hrot.Hsm.Editor.Debug.HsmDebugSession? Hsm,
    Hrot.Blueprints.Core.Debug.BlueprintDebugSession? Blueprint,
    Fdp.Toolkit.Blueprints.BlueprintRegistry? Blueprints,
    // ⭐⭐ CE-13431 (G9, docs/DESIGN_Replay_Browser_Debug_Http.md §8) — the node's data-breakpoint manager (built by DataBreakpointComposition, CE-3938), so
    //   POST /breakpoints and journal/break reach it on a cluster node; null ⇒ the routes answer NOT_SUPPORTED_HERE as before
    Hrot.Diagnostics.Breakpoints.IDataBreakpointManager? Breakpoints = null);

public static class AiDebugSessionComposer
{
    /// <summary>
    /// ⭐ Builds the coordinator and both sessions over <paramref name="timeController"/>.
    /// </summary>
    /// <exception cref="ArgumentNullException">
    /// ⛔ <paramref name="timeController"/> is null — see the class remarks.
    /// </exception>
    public static AiDebugSessions Compose(
        IEngineDebugTimeController timeController, Fdp.Toolkit.Behavior.BehaviorRegistry? behaviors)
    {
        if (timeController is null) throw new ArgumentNullException(nameof(timeController));

        var coordinator = new AiTracerCoordinator(timeController);
        return new AiDebugSessions(
            coordinator,
            // ⭐ CE-476: the registry whose interpreters run the trees — the BTree session names an entity's nodes
            //   from the blob it actually executes. Required, not defaulted: both hosts hold it (silent-default rule).
            new Hrot.BTree.Editor.Debug.BTreeDebugSession(coordinator, behaviors),
            // ⭐ CE-1253: the HSM session names the running machine from the same registry.
            new Hrot.Hsm.Editor.Debug.HsmDebugSession(coordinator, behaviors));
    }

    /// <summary>
    /// ⭐ <c>CE-476</c> — <b>the ONE Blueprint debug-session composition</b>, for the editor and CGF alike. Both hosts
    /// wrote this sequence out by hand (construct · breakpoint manager · live repository · attach) and each new
    /// dependency had to be added twice — the behaviour registry was. ⛔ Not defaulted: every argument is one both hosts
    /// hold (silent-default rule).
    /// </summary>
    /// <remarks><see cref="Hrot.Blueprints.Core.Debug.BlueprintDebugSession.Attach"/> makes the session the process
    /// <c>DebugProbe.Sink</c>.</remarks>
    public static Hrot.Blueprints.Core.Debug.BlueprintDebugSession ComposeBlueprint(
        Fdp.Toolkit.Blueprints.BlueprintRegistry registry,
        Fdp.Core.EntityRepository world,
        IEngineDebugTimeController timeController,
        IDataBreakpointManager? breakpoints,
        Fdp.Toolkit.Behavior.BehaviorRegistry? behaviors)
    {
        var session = new Hrot.Blueprints.Core.Debug.BlueprintDebugSession(registry, world, timeController);
        session.SetDataBreakpointManager(breakpoints);
        session.SetLiveRepository(world);   // NGS-2.0: sub-tick recording
        session.SetBehaviorRegistry(behaviors);
        session.Attach();
        return session;
    }
}
