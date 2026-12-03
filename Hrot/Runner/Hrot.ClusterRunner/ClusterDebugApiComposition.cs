namespace Hrot.Runner;

/// <summary>
/// ⭐ <b>The cluster debug API's composition, ONCE</b>: <c>Program.Main</c> and the rails that boot a real cluster
/// (<c>TheClusterAiDebugSurfaceAnswersTests</c>) both call it, so a rail cannot pass against a hand copy that has
/// drifted from what the node actually wires. 📄 <c>docs/blueprints/DESIGN_Cluster_Ai_Debug_Surface.md</c> §2 D1.
/// </summary>
/// <remarks>Every dependency is a <c>Func</c> for the boot-order reason <c>CE-169</c> recorded: CGF builds its registry
/// and its AI debug surface during <c>Initialize</c>, after the debug API is constructed.</remarks>
internal static class ClusterDebugApiComposition
{
    /// <summary>
    /// The perspective-scoped dispatcher over every subsystem that contributes a debug surface (Q54-2), with the
    /// cluster-wide ack-gate read through the orchestrator when this node has one (<c>HN-028</c>).
    /// </summary>
    /// <remarks>⚠ Build AFTER the subsystems' <c>Initialize</c>: a provider carries its subsystem's world and time
    /// adapter. ⚠ The ack-gate is read through a lambda — the master is built in <c>Initialize</c> and disposed in
    /// <c>Shutdown</c>, so a latched value would answer for a controller that no longer exists.</remarks>
    public static Hrot.Presentation.DebugApi.PerspectiveScopedDispatcher Dispatcher(
        IEnumerable<object> subsystems, Func<string> currentPerspective, Func<string?>? rememberedPerspective = null)
    {
        var list = subsystems.ToList();
        var providers = list
            .OfType<Hrot.Presentation.DebugApi.IProvidesDebugSurface>()
            .Select(p => p.CreateDebugProvider())
            .Where(p => p != null)
            .Select(p => p!)
            .ToList();

        var orchestrator = list.OfType<Hrot.Orchestrator.OrchestratorSubsystem>().FirstOrDefault();
        return new Hrot.Presentation.DebugApi.PerspectiveScopedDispatcher(
            providers,
            currentPerspective: currentPerspective,
            acksPending: orchestrator is null ? null : () => orchestrator.IsAwaitingStepAcks,
            // ⭐⭐ CE-4094 — the window manager's remembered perspective, so reads route there while `Start` shows (AQ108 M7).
            rememberedPerspective: rememberedPerspective);
    }

    /// <summary>
    /// ⭐ <c>CE-4815</c> C-2b (CF-3) — the trainee station of the subsystem that hosts one (the CGF brain node), so the cluster API serves <c>/training/*</c> from it; null when no subsystem has one (the routes then answer "not hosted here").
    /// A Func: the node boots after the debug API is constructed.
    /// </summary>
    public static Func<Hrot.Training.Station.ITrainingStationHost?> TrainingStation(IEnumerable<object> subsystems)
        => () => subsystems.OfType<Hrot.Training.Station.IProvidesTrainingStation>().Select(s => s.TrainingStation).FirstOrDefault(h => h is not null);

    /// <summary>⭐ <c>CE-1303</c> P3 — the film director of the subsystem that owns one (the Replay Browser), or null.</summary>
    public static Hrot.UI.Common.Map3D.Director.DirectorPack? Director(IEnumerable<object> subsystems)
        => subsystems.OfType<Hrot.UI.Common.Map3D.Director.IProvidesDirector>().Select(s => s.Director).FirstOrDefault(d => d is not null);

    /// <summary>
    /// ⭐ <c>CE-169</c> — the node's behaviour registry. A node with no CGF genuinely has none, and the routes say so
    /// rather than fabricating an empty one.
    /// </summary>
    public static Func<Fdp.Toolkit.Behavior.BehaviorRegistry?> BehaviorRegistry(IEnumerable<object> subsystems)
        => () => subsystems.OfType<Hrot.CGF.CgfSubsystem>()
                           .Select(s => s.BehaviorRegistry)
                           .FirstOrDefault(r => r is not null);

    /// <summary>
    /// ⭐ <c>CE-476</c> — the AI debug surface of the subsystem that OWNS <c>world</c> (the active perspective's), so a
    /// SimHost or IG perspective gets <c>null</c> and the routes say "not available" rather than borrowing CGF's.
    /// </summary>
    public static Func<Fdp.Core.EntityRepository, Hrot.Editor.AiComposition.AiDebugSurface?> AiDebugSurface(
        IEnumerable<object> subsystems)
        => world => subsystems.OfType<Hrot.CGF.CgfSubsystem>()
                              .Select(s => s.AiDebugSurface)
                              .FirstOrDefault(a => a is not null && ReferenceEquals(a.World, world));

    /// <summary>
    /// ⭐⭐ <c>CE-515</c> — the entity-creation pack of the subsystem that OWNS <c>world</c> (the active perspective's), on
    /// EVERY node that builds one. Replaces an IG-only lookup, which made "SimHost creates" and "CGF creates" impossible
    /// to drive over HTTP (<c>docs/DESIGN_Ownership_Groups_And_Grants.md</c> §5.7).
    /// </summary>
    public static Func<Fdp.Core.EntityRepository, Hrot.Common.EntityCreation.EntityCreation?> EntityCreation(
        IEnumerable<object> subsystems)
        => world => subsystems.OfType<Hrot.Common.EntityCreation.IEntityCreationHost>()
                              .Select(s => s.EntityCreation)
                              .FirstOrDefault(c => c is not null && ReferenceEquals(c.World, world));
}
