using System;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Blueprints;
using Fdp.Toolkit.ReplayBrowser.Search;
using StructEdit.Core;

namespace Hrot.Diagnostics.Breakpoints;

/// <summary>What <see cref="DataBreakpointComposition.Compose"/> built for a host: the pieces it keeps, and the two mirror worlds it must dispose.</summary>
public sealed record DataBreakpointStack(
    PredicateCompiler Predicates,
    EventScannerCompiler Events,
    DebugSnapshotProvider Snapshots,
    DataBreakpointManager Manager,
    DataBreakpointSystem System,
    EntityRepository PreTick,
    EntityRepository ChangeBaseline);

/// <summary>
/// ⭐⭐ <c>CE-3938</c> (📄 docs/DESIGN_Behaviour_Debugging.md §8c) — THE data-breakpoint stack, composed ONCE for every host that has one (the editor and the CGF node).
/// 🔒 User: <i>"the editor and the CGF likely share the init code (or should to avoid duplication)"</i>. 📌 The two hosts built it line for line and had drifted:
/// only the editor registered DBG-8's <see cref="ChangeBaselineSystem"/>, so a <c>Changed</c> breakpoint on a CGF node compared with the after-Input copy.
/// <para>It builds the compilers, the rewind snapshot, the manager and its check, and REGISTERS the four systems in one order: the change baseline and the staged-write
/// drain (PreFrame, in that order), the rewind snapshot (BeforeSync), the check (PostSimulation). What a host differs in is passed: the recipe of a world that mirrors
/// its own, its debug time controller, its edit service, its registries.</para>
/// </summary>
public static class DataBreakpointComposition
{
    /// <param name="world">The SIMULATED world a breakpoint watches (POC 3 C-1: the node's).</param>
    /// <param name="mirrorWorld">The host's recipe for a world with its own component set — called twice: the rewind snapshot and the change baseline.</param>
    /// <param name="time">The host's debug time controller (the editor's adapter; a CGF node's cluster controller).</param>
    /// <param name="editService">The edit service the predicates are compiled with.</param>
    /// <param name="behaviours">Required for behaviour predicates.</param>
    /// <param name="blueprints">Required for blueprint-variable predicates (BP-29: without it they never fire).</param>
    /// <param name="register">The host kernel's global registration.</param>
    /// <param name="isPublishing">The host kernel's <c>IsPublishingGlobalTime</c>: the drain skips while a replay prepares (Staged Live Write §8).</param>
    public static DataBreakpointStack Compose(
        EntityRepository world, Func<EntityRepository> mirrorWorld, IEngineDebugTimeController time, IComponentEditService editService,
        BehaviorRegistry? behaviours, BlueprintRegistry? blueprints, Action<IEcsModuleSystem> register, Func<bool> isPublishing)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(mirrorWorld);
        ArgumentNullException.ThrowIfNull(register);
        ArgumentNullException.ThrowIfNull(isPublishing);
        var predicates = new PredicateCompiler(editService, behaviours, blueprints);
        var events     = new EventScannerCompiler(editService);
        var preTick    = mirrorWorld();
        var snapshots  = new DebugSnapshotProvider(preTick);
        var manager    = new DataBreakpointManager(world, preTick, snapshots, time, predicates, events);
        var system     = new DataBreakpointSystem(manager, world.Bus);
        var baseline   = mirrorWorld();

        // ⭐ DBG-8 (CE-1284) — the "changed" baseline BEFORE Input, then the staged-write drain (W3/W5): the editor's order, now every host's
        register(new ChangeBaselineSystem(manager, baseline));
        register(new Fdp.ModuleHost.Time.ResumeAndDrainSystem(manager, isPublishing));
        register(snapshots);
        register(system);
        return new DataBreakpointStack(predicates, events, snapshots, manager, system, preTick, baseline);
    }
}
