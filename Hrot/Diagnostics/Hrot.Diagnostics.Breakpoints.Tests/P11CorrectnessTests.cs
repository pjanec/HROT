using System.Numerics;
using Fdp.Toolkit.Combat.Components;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.ReplayBrowser.Search;
using Hrot.Blueprints.Core.Debug;
using Hrot.Diagnostics.Breakpoints;
using StructEdit.Reflection;
using Xunit;

namespace Hrot.Diagnostics.Breakpoints.Tests;

// ---- Test-only components (file-scoped to avoid ID conflicts) ---------------

// ⭐ CE-16024 — the fixture here was [ComponentId(260)] SimTransform, and 260 is
//   GlobalComponentIds.NavigationPathDetailsBuffer — a LIVE production component. It is now
//   production SimTransform. ⚠ The watched paths move WITH the field: "X"/"Y" become
//   "Position.X"/"Position.Y". BOTH path compilers resolve a nested path by splitting on '.':
//   PredicateCompiler.Measure.cs (FieldAccess) and PredicateCompiler.Level.cs:55
//   (BuildSpatialReader, which is the one THIS file exercises) — so nested paths are first-class
//   watch targets on the spatial arm too.
//   ⚠ EVERY path site must move with the field: this file has THREE, and one is written on a
//   single line, so a whitespace-shaped replace silently misses it and the compiler cannot see it
//   (the path is a STRING). It fails at run time as
//   "'X' is not a member of type 'Fdp.Core.SimTransform'" — rewrite each site from its
//   PositionComponentType, never by blanket text replace.

// =============================================================================
// Class 1: StageMutationSizeTests (P11T8)
// =============================================================================

/// <summary>
/// Tests that <see cref="DataBreakpointManager.StageMutation"/> stores the CLR managed size
/// (Unsafe.SizeOf&lt;T&gt;()) rather than the interop layout size (Marshal.SizeOf&lt;T&gt;()).
/// </summary>
[Collection("ComponentRegistry")]
public sealed class StageMutationSizeTests
{
    /// <summary>
    /// Verifies that the staged size equals Unsafe.SizeOf&lt;Health&gt;().
    /// </summary>
    [Fact]
    public void StageMutation_SimpleStruct_SizeMatchesUnsafeSizeOf()
    {
        ComponentTypeRegistry.Clear();
        var (manager, liveRepo, _, _) = ManagerFactory.Create();
        liveRepo.RegisterComponent<Health>();

        var entity = liveRepo.CreateEntity();
        var value  = new Health { Current = 42 };
        manager.StageMutation(entity, typeof(Health), value);

        var mutation = manager.PendingMutationsQueue.Peek();
        int expected = System.Runtime.CompilerServices.Unsafe.SizeOf<Health>();
        Assert.Equal(expected, mutation.SizeBytes);
    }

    /// <summary>
    /// Documents the contract: the stored size must equal Unsafe.SizeOf&lt;T&gt;() (CLR managed /
    /// chunk stride), NOT Marshal.SizeOf&lt;T&gt;() (interop layout -- may differ for fixed-buffer
    /// components).
    /// </summary>
    [Fact]
    public void StageMutation_StagedSize_EqualsManagedSize_NotInteropSize()
    {
        ComponentTypeRegistry.Clear();
        var (manager, liveRepo, _, _) = ManagerFactory.Create();
        liveRepo.RegisterComponent<Health>();

        var entity = liveRepo.CreateEntity();
        manager.StageMutation(entity, typeof(Health), new Health { Current = 10 });

        var mutation = manager.PendingMutationsQueue.Peek();
        // The stored size must equal Unsafe.SizeOf<T>() (CLR managed / chunk stride),
        // NOT Marshal.SizeOf<T>() (interop layout -- may differ for fixed-buffer components).
        int clrSize = System.Runtime.CompilerServices.Unsafe.SizeOf<Health>();
        Assert.Equal(clrSize, mutation.SizeBytes);
        // For Health (simple int field), both sizes happen to be equal.
        // For fixed-buffer components like BTreeTraceWorkingMemory1024, they would differ.
    }
}

// =============================================================================
// Class 2: SpatialPositionAccessorTests (P11T10)
// =============================================================================

/// <summary>
/// Tests that the compiled spatial-position accessor built at mount time correctly
/// reads positions from unmanaged position components.
/// </summary>
[Collection("ComponentRegistry")]
public sealed class SpatialPositionAccessorTests
{
    private static DataBreakpointManager CreateManager(EntityRepository liveRepo)
    {
        var preTick  = new EntityRepository();
        var tc       = new MockDebugTimeController();
        var provider = new DebugSnapshotProvider(preTick);
        return new DataBreakpointManager(liveRepo, preTick, provider, tc, new PredicateCompiler(new ComponentEditServiceBuilder().Build()));
    }

    /// <summary>
    /// Verifies that the compiled accessor returns the correct position and the spatial
    /// breakpoint fires when the entity is inside the bounds.
    /// </summary>
    [Fact]
    public void SpatialTracker_CompiledAccessor_ReturnsCorrectPosition()
    {
        ComponentTypeRegistry.Clear();
        var liveRepo = new EntityRepository();
        var manager  = CreateManager(liveRepo);

        liveRepo.RegisterComponent<SimTransform>();

        var entity = liveRepo.CreateEntity();
        liveRepo.AddComponent(entity, new SimTransform { Position = new WorldPoint(3.0f, 7.5f, 0f) });

        manager.AddBreakpoint(new SpatialBoundingPredicateDto
        {
            PositionComponentType = typeof(SimTransform),
            PositionXPath         = "Position.X",
            PositionYPath         = "Position.Y",
            TriggerEvent          = BoundaryEvent.EntryOrExit,
            Bounds                = AreaBoxes.FromBox(new BoundingBox2D
            {
                Min = new Vector2(0f, 0f),
                Max = new Vector2(10f, 10f)
            })
        });

        // Entity at (3, 7.5) is inside [0-10, 0-10] bounds -- should fire on first evaluation.
        manager.EvaluateStatefulBreakpoints(liveRepo);

        Assert.True(manager.IsPaused, "Entity at (3, 7.5) should be inside [0-10, 0-10] bounds");
    }

    /// <summary>
    /// Verifies that the spatial breakpoint does not fire when the entity is outside the bounds.
    /// </summary>
    [Fact]
    public void SpatialTracker_CompiledAccessor_DoesNotFireOutsideBounds()
    {
        ComponentTypeRegistry.Clear();
        var liveRepo = new EntityRepository();
        var manager  = CreateManager(liveRepo);

        liveRepo.RegisterComponent<SimTransform>();

        var entity = liveRepo.CreateEntity();
        liveRepo.AddComponent(entity, new SimTransform { Position = new WorldPoint(50.0f, 50.0f, 0f) }); // outside

        manager.AddBreakpoint(new SpatialBoundingPredicateDto
        {
            PositionComponentType = typeof(SimTransform),
            PositionXPath         = "Position.X",
            PositionYPath         = "Position.Y",
            TriggerEvent          = BoundaryEvent.EntryOrExit,
            Bounds                = AreaBoxes.FromBox(new BoundingBox2D
            {
                Min = new Vector2(0f, 0f),
                Max = new Vector2(10f, 10f)
            })
        });

        manager.EvaluateStatefulBreakpoints(liveRepo);

        Assert.False(manager.IsPaused, "Entity at (50, 50) should be outside [0-10, 0-10] bounds");
    }

    /// <summary>
    /// ⭐ <c>CE-4205</c> — the ROUTE: the breakpoint's "is inside" IS the compiler's level arm. A spatial breakpoint (entry) fires
    /// exactly when <c>CompileLevelPredicate</c> on the same dto says inside, for an inside, an outside and a boundary-straddling position.
    /// </summary>
    [Theory]
    [InlineData(3.0f, 7.5f)]
    [InlineData(50.0f, 50.0f)]
    [InlineData(-2.0f, 4.0f)]
    public void SpatialTracker_AgreesWithTheCompilersLevelArm(float x, float y)
    {
        ComponentTypeRegistry.Clear();
        var liveRepo = new EntityRepository();
        var compiler = new PredicateCompiler(new ComponentEditServiceBuilder().Build());
        var preTick  = new EntityRepository();
        var manager  = new DataBreakpointManager(liveRepo, preTick, new DebugSnapshotProvider(preTick), new MockDebugTimeController(), compiler);
        liveRepo.RegisterComponent<SimTransform>();
        var entity = liveRepo.CreateEntity();
        liveRepo.AddComponent(entity, new SimTransform { Position = new WorldPoint(x, y, 0f) });

        var dto = new SpatialBoundingPredicateDto
        {
            PositionComponentType = typeof(SimTransform), PositionXPath = "Position.X", PositionYPath = "Position.Y",
            TriggerEvent = BoundaryEvent.Entry,
            Bounds = AreaBoxes.FromBox(new BoundingBox2D { Min = new Vector2(0f, 0f), Max = new Vector2(10f, 10f) }),
        };
        bool level = compiler.CompileLevelPredicate(dto)(liveRepo, entity);
        manager.AddBreakpoint(dto);
        manager.EvaluateStatefulBreakpoints(liveRepo);

        bool expected = x >= 0f && x <= 10f && y >= 0f && y <= 10f;   // the box, stated independently of any arm
        Assert.Equal(expected, level);
        Assert.Equal(level, manager.IsPaused);
    }
}

// =============================================================================
// Class 3: LifecycleNetworkIdTests (P11T13)
// =============================================================================

/// <summary>
/// ⭐⭐⭐ <b><c>BP-512</c> — <c>MatchesLifecycleCriteria</c>'s <c>NetworkId</c> arm ANSWERS.</b>
///
/// <para>⚠⚠ <b>INVERTED, not deleted.</b> This class asserted that the arm <b>threw
/// <c>NotSupportedException</c></b> *(P11, "rather than silently returning false")*. ⭐ That was the right
/// call while there was no way to resolve the id — a silent <c>false</c> would have made an unsupported
/// breakpoint look like a working one that never fires. ⛔ <b>But it threw from inside
/// <c>EvaluateLifecycleTrackers</c>, i.e. inside the TICK LOOP</b>, so authoring one did not merely fail
/// to work — it took the frame down *(cf. <c>FINDINGS_Empty_Breakpoint_Bricks_The_Editor.md</c>)</b>.</para>
///
/// <para>⭐⭐ <b><c>94g</c> made it resolvable, so the claim MOVES rather than disappearing:</b> the same
/// DTO now MATCHES the entity carrying that id, and an unmatchable target answers <c>false</c> — which is
/// no longer "silent", because the supported case works. 📌 The programme's rule: <i>a test asserting the
/// old behaviour is CORRECTED to the measured set, not deleted</i>.</para>
///
/// <para>📄 The full behaviour — decoys, malformed targets, entities without the component — is
/// <c>TheNetworkIdPredicateAnswersTests</c>. ⭐ This class keeps the ORIGINAL P11 setup so the inversion
/// is visible in one diff.</para>
/// </summary>
[Collection("ComponentRegistry")]
public sealed class LifecycleNetworkIdTests
{
    private static DataBreakpointManager CreateManager(EntityRepository liveRepo)
    {
        var preTick  = new EntityRepository();
        var tc       = new MockDebugTimeController();
        var provider = new DebugSnapshotProvider(preTick);
        return new DataBreakpointManager(liveRepo, preTick, provider, tc, new PredicateCompiler(new ComponentEditServiceBuilder().Build()));
    }

    /// <summary>
    /// ⭐⭐⭐ <b>The inverted claim:</b> evaluating a lifecycle breakpoint with a <c>NetworkId</c>
    /// identifier no longer throws, and it FIRES for the entity carrying that id.
    /// </summary>
    [Fact]
    public void Lifecycle_NetworkId_ResolvesTheEntity_InsteadOfThrowing()
    {
        ComponentTypeRegistry.Clear();
        var liveRepo = new EntityRepository();
        var manager  = CreateManager(liveRepo);

        liveRepo.RegisterComponent<Health>();
        liveRepo.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();

        var entity = liveRepo.CreateEntity();
        liveRepo.AddComponent(entity, new Health { Current = 10 });
        liveRepo.AddComponent(entity, new Fdp.Toolkit.Replication.Components.NetworkIdentity(42));

        int hits = 0;
        manager.OnBreakpointHit += (_, _) => hits++;

        manager.AddBreakpoint(new LifecyclePredicateDto
        {
            IdentifierType = EntityIdentifierType.NetworkId,
            TargetValue    = "42",
        });

        manager.EvaluateStatefulBreakpoints(liveRepo);   // ⛔ used to throw from inside the tick loop

        Assert.Equal(1, hits);
    }

    /// <summary>
    /// ⚠ <b>The other half of the original claim, kept:</b> an entity that does NOT carry the id is not a
    /// match. ⭐ "Answers false" is only acceptable BECAUSE the supported case above works — ⛔ a
    /// blanket <c>false</c> was what P11 rightly refused.
    /// </summary>
    [Fact]
    public void Lifecycle_NetworkId_DoesNotFireForAnEntityWithoutThatId()
    {
        ComponentTypeRegistry.Clear();
        var liveRepo = new EntityRepository();
        var manager  = CreateManager(liveRepo);

        liveRepo.RegisterComponent<Health>();
        liveRepo.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();

        var entity = liveRepo.CreateEntity();
        liveRepo.AddComponent(entity, new Health { Current = 10 });
        liveRepo.AddComponent(entity, new Fdp.Toolkit.Replication.Components.NetworkIdentity(7));

        int hits = 0;
        manager.OnBreakpointHit += (_, _) => hits++;

        manager.AddBreakpoint(new LifecyclePredicateDto
        {
            IdentifierType = EntityIdentifierType.NetworkId,
            TargetValue    = "42",
        });

        manager.EvaluateStatefulBreakpoints(liveRepo);

        Assert.Equal(0, hits);
    }
}
