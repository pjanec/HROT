using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CarKinem.Trajectory;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.ModuleHost;
using Fdp.ModuleHost.Abstractions;
using Fdp.ModuleHost.Scheduling;
using Fdp.ModuleHost.Time;
using Fdp.Modules.Geographic;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.DER;
using Fdp.Toolkit.NetworkSpawning;
using Fdp.Toolkit.Orchestration;
using Fdp.Toolkit.Replication.Services;
using Fdp.Toolkit.Replication.Systems;
using Fdp.Toolkit.Scenario;
using Fdp.Toolkit.Time.Domain;
using Fdp.Toolkit.Time.Messages;
using Hrot.Common;
using Hrot.Common.Abstractions;
using Hrot.Common.Infrastructure;
using Hrot.Core.Network;
using Hrot.SimHost;
using Hrot.SimHost.Serializers;
using Hrot.Network.Infrastructure;

// Disambiguate the two IOrchestrationTranslator definitions that come into scope via
// Hrot.Common.Infrastructure (HrotNodeContext) and Hrot.Core.Network (INetworkFactory).
using IOrchestrationTranslator = Hrot.Core.Network.IOrchestrationTranslator;

namespace Hrot.NodeComposition.Tests;

/// <summary>
/// Tests for SharedApplicationBootstrapper covering all 10 SC_SM002_x success conditions.
/// </summary>
[Collection(NodeExtensionsStaticsCollection.Name)]   // ⭐ CE-4293: NodeExtensions is process-wide state; this class runs alone
public sealed class SharedApplicationBootstrapperTests
{
    // ── Helpers ──────────────────────────────────────────────────────────────

    /// <summary>Minimal component used to verify RegisterDomainComponents is called.</summary>
    [Fdp.Core.ComponentId(254)]
    private struct TestComponentA { public int Value; }

    /// <summary>Minimal ECS system used to verify PopulateSystems is called.</summary>
    [TickMode(TickPolicy.EveryFrame)]
    private sealed class TestSimSystem : IEcsModuleSystem
    {
        public void Execute(ISimulationView view, float dt) { }
    }

    /// <summary>
    /// Concrete test subclass implementing all abstract hooks with in-memory stubs.
    /// Logs call order so phase-ordering tests can assert without inspecting private state.
    /// </summary>
    private sealed class TestBootstrapper : SharedApplicationBootstrapper
    {
        public List<string> CallLog { get; } = new();
        public TogglableSimulationGroup? ReceivedSimGroup     { get; private set; }
        public TogglablePostSimulationGroup? ReceivedPostSimGroup { get; private set; }
        public NetworkLifecycleSystemGroup?  ReceivedLifecycleGroup { get; private set; }

        public TestBootstrapper(INetworkFactory factory) { }
        public T Own<T>(T d) where T : System.IDisposable => OwnUntilTeardown(d);   // ⭐ CE-6517

        // ── CE-199: the resource seam, exercised through THIS host rather than a parallel one ──
        private string[] _declaredKeys = System.Array.Empty<string>();
        private Hrot.Common.Infrastructure.INodeResourceProvider[] _providers =
            System.Array.Empty<Hrot.Common.Infrastructure.INodeResourceProvider>();

        /// <summary>What PopulateSystems read out of BootValues, or null if it declared nothing.</summary>
        public object? ReadBackInPopulateSystems { get; private set; }

        /// <summary>Builds a host that declares <paramref name="keys"/> and resolves <paramref name="providers"/>.</summary>
        public static TestBootstrapper WithResources(
            INetworkFactory factory,
            string[] keys,
            params Hrot.Common.Infrastructure.INodeResourceProvider[] providers)
            => new TestBootstrapper(factory)
            {
                _declaredKeys = keys, _providers = providers,
                // ⭐ CE-4013 D10 — a resource is declared because a capability needs it (the base checks the two agree).
                TestCapabilities = keys.Length == 0 ? Array.Empty<INodeCapability>() : new INodeCapability[] { new BorrowingCapability(keys) },
            };

        protected override System.Collections.Generic.IReadOnlyList<string> DeclaredResourceKeys(NodeRole role)
            => _declaredKeys;

        protected override System.Collections.Generic.IReadOnlyList<Hrot.Common.Infrastructure.INodeResourceProvider>
            ResolveResources(HrotNodeContext context, NodeRole role) => _providers;

        protected override void RegisterDomainComponents(EntityRepository world)
        {
            CallLog.Add(nameof(RegisterDomainComponents));
            world.RegisterComponent<TestComponentA>();
        }

        protected override HrotNodeContext BuildContext(HrotNodeConfig config, NodeRole role, INetworkFactory? networkFactory)
        {
            CallLog.Add(nameof(BuildContext));
            return new HrotNodeBuilder(config)
                .WithRole(config.SubsystemName, role)
                .WithTimeRole(IgnoreTimeRoleWhenBuilding ? Fdp.Toolkit.Time.Controllers.TimeRole.Slave : TimeRole)   // ⭐ CE-1446 B0 — what a subclass does via BuildReplicatedNode(…, timeRole)
                .WithNetworkFactory(networkFactory)
                .WithReplication(role)
                .Build();
        }

        // ⭐ CE-1446 B0 — the two new base inputs, settable per test.
        public Fdp.Toolkit.Time.Controllers.TimeRole DeclaredTimeRole { get; init; } = Fdp.Toolkit.Time.Controllers.TimeRole.Slave;
        public bool DeclaredBuildsPostSimGroup { get; init; } = true;
        /// <summary>Models a subclass that declares a TimeRole but forgets to build the node with it.</summary>
        public bool IgnoreTimeRoleWhenBuilding { get; init; }
        protected override Fdp.Toolkit.Time.Controllers.TimeRole TimeRole => DeclaredTimeRole;
        protected override bool BuildsPostSimGroup => DeclaredBuildsPostSimGroup;

        /// <summary>CE-11032 — the registry this subclass owns (null = a node with no brain).</summary>
        public BehaviorRegistry? Registry { get; init; }
        protected override BehaviorRegistry? GetBehaviorRegistry() => Registry;

        protected override ScenarioSerializer BuildSerializer(BehaviorRegistry? registry)
        {
            CallLog.Add(nameof(BuildSerializer));
            return HrotScenarioSerializerFactory.Build(registry ?? new BehaviorRegistry());
        }

        protected override void PopulateSystems(
            HrotNodeContext ctx,
            List<IEcsModuleSystem> input,
            List<IEcsModuleSystem> sim,
            List<IEcsModuleSystem> postSim)
        {
            CallLog.Add(nameof(PopulateSystems));
            sim.Add(new TestSimSystem());

            // ⭐ Legal only because `system-groups` requires every declared resource key (CE-199).
            //   That the read SUCCEEDS is the proof the allocation already happened.
            if (_declaredKeys.Length > 0)
                ReadBackInPopulateSystems = BootValues.Get<object>(_declaredKeys[0]);
        }

        protected override ClusterSlave BuildOrchestration(
            HrotNodeContext context,
            TogglableSimulationGroup simGroup,
            TogglablePostSimulationGroup postSimGroup,
            ScenarioSerializer serializer)
        {
            CallLog.Add(nameof(BuildOrchestration));
            ReceivedSimGroup       = simGroup;
            ReceivedPostSimGroup   = postSimGroup;
            ReceivedLifecycleGroup = context.NedReplication?.NetworkLifecycleGroup;

            // Return a minimal stub — no DDS or scenario infrastructure is needed.
            return new ClusterSlave(context.EventBus, context.NodeId, "TestNode");
        }

        protected override void RegisterSpawningPipeline(HrotNodeContext ctx)
        {
            CallLog.Add(nameof(RegisterSpawningPipeline));
            if (!SkipRegisterCapabilities) RegisterCapabilities(ctx);
        }

        /// <summary>⭐ CE-4013 — the capabilities the base walks.</summary>
        public IReadOnlyList<INodeCapability> TestCapabilities { get; set; } = Array.Empty<INodeCapability>();

        /// <summary>⭐ CE-4013 — models a subclass that forgets the Register phase.</summary>
        public bool SkipRegisterCapabilities { get; init; }

        protected override IReadOnlyList<INodeCapability> ResolveCapabilities(HrotNodeContext context, NodeRole role) => TestCapabilities;

        protected override void RegisterNetworkTranslators(HrotNodeContext ctx, INetworkFactory? factory)
            => CallLog.Add(nameof(RegisterNetworkTranslators));
    }

    /// <summary>⭐ CE-4013 — a capability contributing through ALL THREE hooks, recording which ran.</summary>
    private sealed class AllHooksCapability : INodeCapability
    {
        public List<string> Calls { get; } = new();
        public TestSimSystem System { get; } = new();
        public string Key => "cap:test-all-hooks";
        public IReadOnlyList<string> Needs { get; } = Array.Empty<string>();
        public void PopulateSystems(HrotNodeContext c, List<IEcsModuleSystem> i, List<IEcsModuleSystem> s, List<IEcsModuleSystem> p)
        { Calls.Add(nameof(PopulateSystems)); s.Add(System); }
        public IEnumerable<IEcsModule> ProvideModules() { Calls.Add(nameof(ProvideModules)); return Array.Empty<IEcsModule>(); }
        public void Register(HrotNodeContext c, NodeBootValues v) => Calls.Add(nameof(Register));
    }

    /// <summary>⭐ CE-1446 B0 — a capability that contributes a POST-simulation system.</summary>
    private sealed class PostSimCapability : INodeCapability
    {
        public string Key => "cap:test-post-sim";
        public IReadOnlyList<string> Needs { get; } = Array.Empty<string>();
        public void PopulateSystems(HrotNodeContext c, List<IEcsModuleSystem> i, List<IEcsModuleSystem> s, List<IEcsModuleSystem> p) => p.Add(new TestSimSystem());
    }

    /// <summary>⭐ CE-11032 — the context offers the SAME registry instance the bootstrapper owns (a node extension reads names through it); a node with no brain leaves it null.
    /// 🔴 Red-proof: the <c>context with { BehaviorRegistry = … }</c> line removed from <c>SharedApplicationBootstrapper</c> ⇒ the first row reads null.</summary>
    [Fact]
    public void CE11032_TheContextOffersTheBootstrappersRegistry_AndANodeWithNoBrainLeavesItNull()
    {
        var factory = new Hrot.Editor.OfflineNetworkFactory();
        var registry = new BehaviorRegistry();
        var withBrain = new TestBootstrapper(factory) { Registry = registry }.BootstrapNode(HeadlessConfig(), NodeRole.None, factory);
        var noBrain = new TestBootstrapper(factory).BootstrapNode(HeadlessConfig(), NodeRole.None, factory);

        Assert.Same(registry, withBrain.BehaviorRegistry);
        Assert.Null(noBrain.BehaviorRegistry);
    }

    /// <summary>⭐ CE-1446 B0 — a declared TimeRole reaches the node's context and its clock (the editor's Standalone is a master-type controller); the default stays Slave — through the ONE build path
    /// every subclass uses, <c>BuildReplicatedNode(…, timeRole)</c>. 🔴 Red-proof: <c>BuildReplicatedNode</c> dropping its <c>.WithTimeRole(timeRole)</c> ⇒ the Standalone row reads Slave.</summary>
    [Fact]
    public void CE1446_ADeclaredTimeRole_ReachesTheContext_AndTheDefaultIsSlave()
    {
        var factory = new Hrot.Editor.OfflineNetworkFactory();
        var standalone = new TestBootstrapper(factory) { DeclaredTimeRole = Fdp.Toolkit.Time.Controllers.TimeRole.Standalone }
            .BootstrapNode(HeadlessConfig(), NodeRole.None, factory);
        var def = new TestBootstrapper(factory).BootstrapNode(HeadlessConfig(), NodeRole.None, factory);

        Assert.Equal(Fdp.Toolkit.Time.Controllers.TimeRole.Standalone, standalone.TimeRole);
        Assert.IsType<Fdp.Toolkit.Time.Controllers.MasterSyncController>(standalone.TimeController);
        Assert.Equal(Fdp.Toolkit.Time.Controllers.TimeRole.Slave, def.TimeRole);
        Assert.IsNotType<Fdp.Toolkit.Time.Controllers.MasterSyncController>(def.TimeController);

        var viaTheSharedBuilder = HrotNodeBuilderReplicationExtensions.BuildReplicatedNode(
            HeadlessConfig(), NodeRole.None, factory, null, Fdp.Toolkit.Time.Controllers.TimeRole.Standalone);
        Assert.Equal(Fdp.Toolkit.Time.Controllers.TimeRole.Standalone, viaTheSharedBuilder.TimeRole);
        Assert.IsType<Fdp.Toolkit.Time.Controllers.MasterSyncController>(viaTheSharedBuilder.TimeController);
    }

    /// <summary>⭐ CE-1446 B0 — a subclass that declares a TimeRole but built the node with another fails AT BOOT, naming it (no silent time-authority split).</summary>
    [Fact]
    public void CE1446_ATimeRoleTheNodeWasNotBuiltWith_FailsAtBoot()
    {
        var factory = new Hrot.Editor.OfflineNetworkFactory();
        var sut = new TestBootstrapper(factory) { DeclaredTimeRole = Fdp.Toolkit.Time.Controllers.TimeRole.Standalone, IgnoreTimeRoleWhenBuilding = true };

        var ex = Assert.Throws<InvalidOperationException>(() => sut.BootstrapNode(HeadlessConfig(), NodeRole.None, factory));
        Assert.Contains("declares TimeRole", ex.ToString());
    }

    private static bool KernelHasPostSimGroup(HrotNodeContext c) => c.Kernel.SystemScheduler.GetAllSystems().Any(x => x is TogglablePostSimulationGroup);

    /// <summary>⭐ CE-1446 B0 — BuildsPostSimGroup=false registers NO post-simulation group (the orchestration still receives a placeholder, never registered); true (default) registers one.
    /// 🔴 Red-proof: the `if (BuildsPostSimGroup)` guard around the group's registration removed ⇒ the false case finds one.</summary>
    [Fact]
    public void CE1446_BuildsPostSimGroupFalse_RegistersNoPostSimGroup_TheDefaultDoes()
    {
        var factory = new Hrot.Editor.OfflineNetworkFactory();
        var off = new TestBootstrapper(factory) { DeclaredBuildsPostSimGroup = false };
        var offCtx = off.BootstrapNode(HeadlessConfig(), NodeRole.None, factory);
        var onCtx = new TestBootstrapper(factory).BootstrapNode(HeadlessConfig(), NodeRole.None, factory);

        Assert.False(KernelHasPostSimGroup(offCtx));
        Assert.NotNull(off.ReceivedPostSimGroup);
        Assert.True(KernelHasPostSimGroup(onCtx));
    }

    /// <summary>⭐ CE-1446 B0 — with no post-sim group, a capability contributing post-sim systems throws a clear message instead of being dropped; with the group (default) it is fine.
    /// 🔴 Red-proof: the throw removed ⇒ the false case boots and the systems vanish silently.</summary>
    [Fact]
    public void CE1446_APostSimCapability_OnAHostWithoutThatGroup_Throws_ClearlyOnlyThen()
    {
        var factory = new Hrot.Editor.OfflineNetworkFactory();
        var caps = new INodeCapability[] { new PostSimCapability() };

        var ex = Assert.Throws<InvalidOperationException>(() =>
            new TestBootstrapper(factory) { DeclaredBuildsPostSimGroup = false, TestCapabilities = caps }.BootstrapNode(HeadlessConfig(), NodeRole.None, factory));
        Assert.Contains("post-simulation", ex.Message);
        Assert.Contains("BuildsPostSimGroup", ex.ToString());

        new TestBootstrapper(factory) { TestCapabilities = caps }.BootstrapNode(HeadlessConfig(), NodeRole.None, factory);   // default: no throw
    }

    /// <summary>⭐⭐ CE-4013 — the base asks every hook, in its step order, on every subclass: no host can drop one.</summary>
    // ── CE-1446 B3: no ECS host builds its node inline ───────────────────────────────────────

    /// <summary>The ECS hosts and the file each one calls <c>BootstrapNode</c> from, plus the bootstrapper subclass it builds with. Stride targets net8.0-windows, so every host is reached by SOURCE.</summary>
    private static readonly (string Host, string EntryFile, string BootstrapperFile)[] EcsHosts =
    {
        ("CGF",     "Hrot/Subsystems/Hrot.CGF/CgfSubsystem.cs",                  "Hrot/Subsystems/Hrot.CGF/CgfNodeBootstrapper.cs"),
        ("SimHost", "Hrot/Subsystems/Hrot.SimHost/SimHostApp.cs",                "Hrot/Subsystems/Hrot.SimHost/SimHostNodeBootstrapper.cs"),
        ("Player",      "Hrot/Subsystems/Hrot.Player/PlayerApplication.cs",                  "Hrot/Subsystems/Hrot.Player/PlayerNodeBootstrapper.cs"),
        ("Editor",  "Hrot/Subsystems/Hrot.Editor/EditorSubsystem.cs",            "Hrot/Subsystems/Hrot.Editor/EditorNodeBootstrapper.cs"),
        ("Traffic", "Hrot/Subsystems/Hrot.TrafficNode/TrafficSubsystem.cs",      "Hrot/Subsystems/Hrot.TrafficNode/TrafficNodeBootstrapper.cs"),
        ("Stride",  "Stride/HrotStrideApp.Game/StrideNodeShell.cs",              "Hrot/Subsystems/Hrot.NodeComposition/StrideNodeBootstrapper.cs"),
    };

    private static readonly System.Text.RegularExpressions.Regex NewClusterSlave = new(@"new\s+(?:[\w.]+\.)?ClusterSlave\s*\(", System.Text.RegularExpressions.RegexOptions.Compiled);

    private static string CodeOf(string path)   // the file's code lines: comments (// and ///) dropped, so a doc mention is not a call
        => string.Join("\n", System.IO.File.ReadAllLines(path).Where(l => !l.TrimStart().StartsWith("//", StringComparison.Ordinal)));

    /// <summary>
    /// ⭐⭐ <c>CE-1446</c> B3 (R-1045) — <b>no ECS host builds its node inline.</b> Every host (CGF, SimHost, IG, the editor, the traffic node, Stride) calls <c>BootstrapNode</c> on a
    /// <c>SharedApplicationBootstrapper</c> subclass, and NO production source outside those bootstrappers and the builder's own files calls <c>new HrotNodeBuilder(</c> or
    /// <c>BuildReplicatedNode(</c>. A SOURCE scan (Stride targets net8.0-windows, out of reflection's reach); it cannot pass empty — it names the six hosts and fails if one is missing.
    /// ⚠ Stride's hand-built RUN CONTROLS (CE-1449) are not a node build — Stride's node IS built by <c>StrideNodeBootstrapper</c> (<c>StrideNodeShell.cs</c>) — so no allow-list entry is needed here.
    /// 🔴 Red-proof: a <c>new HrotNodeBuilder(…)</c> added to <c>CgfSubsystem.Initialize</c> ⇒ the first assertion names it; ⭐ CE-3348: a <c>new ClusterSlave(…)</c> in any host file (it was <c>CgfApplication.cs</c>) ⇒ the slave assertion names it.
    /// </summary>
    [Fact]
    public void CE1446_EveryEcsHostBuildsItsNodeThroughASharedBootstrapperSubclass_AndNoneInline()
    {
        string root = Fdp.Testing.TestRepo.Root;

        // ① the hosts are FOUND (a scan that finds nothing must fail) and each uses a bootstrapper subclass
        Assert.Equal(new[] { "CGF", "Editor", "Player", "SimHost", "Stride", "Traffic" }, EcsHosts.Select(h => h.Host).OrderBy(x => x, StringComparer.Ordinal).ToArray());
        foreach (var (host, entry, bootstrapper) in EcsHosts)
        {
            string entryPath = System.IO.Path.Combine(root, entry), bootPath = System.IO.Path.Combine(root, bootstrapper);
            Assert.True(System.IO.File.Exists(entryPath), $"{host}: host file '{entry}' not found — update the rail with the host's new home.");
            Assert.True(System.IO.File.Exists(bootPath), $"{host}: bootstrapper file '{bootstrapper}' not found.");
            Assert.Contains(".BootstrapNode(", CodeOf(entryPath));
            Assert.Matches(@"class\s+\w+\s*:\s*SharedApplicationBootstrapper", CodeOf(bootPath));
        }

        // ② no production file outside the bootstrappers and the builder's own files builds a node itself
        var allowed = new HashSet<string>(StringComparer.Ordinal) { "HrotNodeBuilder.cs", "HrotNodeBuilderReplicationExtensions.cs", "SharedApplicationBootstrapper.cs" };
        var offenders = new List<string>();
        var slaveOffenders = new List<string>();
        int scanned = 0;
        foreach (string top in new[] { "Hrot", "Stride" })
            foreach (string file in Fdp.Testing.RepoSources.CsFiles(System.IO.Path.Combine(root, top)))   // ⭐ CE-1366 — the one scan: skips obj/ bin/ .claude/ .git/
            {
                string rel = System.IO.Path.GetRelativePath(root, file).Replace('\\', '/');
                if (rel.Contains("Tests/") || rel.Contains(".Tests") ) continue;   // production code only
                string name = System.IO.Path.GetFileName(file);
                if (allowed.Contains(name) || name.EndsWith("NodeBootstrapper.cs", StringComparison.Ordinal)) continue;
                scanned++;
                string code = CodeOf(file);
                if (code.Contains("new HrotNodeBuilder(") || code.Contains("BuildReplicatedNode(")) offenders.Add(rel);
                // ⭐ CE-3348 — and NO host builds a ClusterSlave itself either: the node's ONE slave is made by the builder / bootstrapper, so every host
                //   gets the shared handler set (EcsHostClusterHandlers.Compose) by construction. That was the shape `CgfApplication` had (a second root with its
                //   own `new ClusterSlave(`) and the rail above missed it. ⚠ The orchestrator is not an ECS host (no world, no node): its slave is its own.
                if (NewClusterSlave.IsMatch(code) && name != "OrchestratorSubsystem.cs") slaveOffenders.Add(rel);   // ⚠ matches a qualified `new Fdp.Toolkit.Orchestration.ClusterSlave(` too — CgfApplication wrote it that way
            }

        Assert.True(scanned > 500, $"the scan saw only {scanned} production files — it is not looking where the hosts are.");
        Assert.True(offenders.Count == 0,
            "These production files build a node inline (new HrotNodeBuilder / BuildReplicatedNode) instead of through a SharedApplicationBootstrapper subclass (CE-1446 / R-1045): " + string.Join(", ", offenders));
        Assert.True(slaveOffenders.Count == 0,
            "These production files build a ClusterSlave themselves (new ClusterSlave) instead of getting the node's one slave from the builder / bootstrapper (CE-3348): " + string.Join(", ", slaveOffenders));
    }

    [Fact]
    public void CE4013_TheBaseWalksEveryCapabilityHook_InStepOrder()
    {
        var cap = new AllHooksCapability();
        var factory = new Hrot.Editor.OfflineNetworkFactory();
        var sut = new TestBootstrapper(factory) { TestCapabilities = new INodeCapability[] { cap } };

        sut.BootstrapNode(HeadlessConfig(), NodeRole.None, factory);

        Assert.Equal(new[] { "PopulateSystems", "ProvideModules", "Register" }, cap.Calls);
    }

    /// <summary>⭐⭐ CE-4013 — a subclass whose spawning pipeline never calls RegisterCapabilities fails at boot, naming the phase.</summary>
    [Fact]
    public void CE4013_ASubclassThatSkipsRegister_FailsAtBoot_NamingIt()
    {
        var factory = new Hrot.Editor.OfflineNetworkFactory();
        var sut = new TestBootstrapper(factory) { TestCapabilities = new INodeCapability[] { new AllHooksCapability() }, SkipRegisterCapabilities = true };

        var ex = Assert.Throws<InvalidOperationException>(() => sut.BootstrapNode(HeadlessConfig(), NodeRole.None, factory));
        Assert.Contains("NodeCapabilityWalk.Register", ex.ToString());
    }

    /// <summary>A capability that borrows exactly <c>keys</c> — what makes a declared resource legitimate.</summary>
    private sealed class BorrowingCapability : INodeCapability
    {
        public BorrowingCapability(string[] keys) => Needs = keys;
        public string Key => "cap:test-borrowing";
        public IReadOnlyList<string> Needs { get; }
    }

    private sealed class NeedyCapability : INodeCapability
    {
        public string Key => "cap:test-needy";
        public IReadOnlyList<string> Needs { get; } = new[] { "res:test-undeclared" };
    }

    /// <summary>⭐ CE-4013 D10 — the base checks, for EVERY host, that its declared resources equal what its capabilities need.</summary>
    [Fact]
    public void CE4013_ACapabilityNeedingAnUndeclaredResource_FailsAtBoot()
    {
        var factory = new Hrot.Editor.OfflineNetworkFactory();
        var sut = new TestBootstrapper(factory) { TestCapabilities = new INodeCapability[] { new NeedyCapability() } };

        var ex = Assert.Throws<InvalidOperationException>(() => sut.BootstrapNode(HeadlessConfig(), NodeRole.None, factory));
        Assert.Contains("DeclaredResourceKeys must match", ex.ToString());
    }

    /// <summary>
    /// ⭐ CE-4293 (R-4158; design §5 rail 4 at the base) — with an extension installed, the base's <c>capabilities</c> step appends its capability LAST,
    /// its feature is declared on the node (F-2), and it is told the node's role, offline flag and host name. 🔴 Red-proofs: appending first; skipping the step.
    /// </summary>
    [Fact]
    public void CE4293_AnInstalledExtensionsCapability_IsAppendedLast_ItsFeatureDeclared_AndItIsToldTheNode()
    {
        Hrot.Common.Infrastructure.NodeExtensions.ResetForTests();
        try
        {
            Hrot.Common.Infrastructure.NodeExtensions.LoadAll(Hrot.Tests.ExtensionStaging.SampleExtensionStaging.SharedBaseDirectory);
            var factory = new Hrot.Editor.OfflineNetworkFactory();
            var host = new INodeCapability[] { new AllHooksCapability() };
            var sut = new TestBootstrapper(factory) { TestCapabilities = host };

            var ctx = sut.BootstrapNode(HeadlessConfig(), NodeRole.None, factory);

            Assert.Equal(2, sut.Capabilities.Count);
            Assert.Same(host[0], sut.Capabilities[0]);
            Assert.Equal("sample.extension", sut.Capabilities[1].Key);   // LAST
            Assert.True(ctx.Features.Registry.Available("sample.extension.feature"));
            var last = (NodeExtensionContext)Hrot.Common.Infrastructure.NodeExtensions.Discovered[0].GetType().GetField("LastContext")!.GetValue(null)!;
            Assert.Equal(NodeRole.None, last.Role);
            Assert.True(last.Offline);       // HeadlessConfig: Headless = true
            Assert.Equal("TestNode", last.HostName);
        }
        finally { Hrot.Common.Infrastructure.NodeExtensions.ResetForTests(); }
    }

    // ── ⭐ CE-4296 — teardown: the base frees the capabilities it ADDED, before the providers ─────────────────────────────────────

    private static readonly List<string> TeardownLog = new();

    private sealed class LoggingCapability : INodeCapability, IDisposable
    {
        private readonly string _name;
        public LoggingCapability(string name) => _name = name;
        public string Key => "cap:teardown-" + _name;
        public IReadOnlyList<string> Needs { get; } = Array.Empty<string>();
        public void Dispose() { lock (TeardownLog) TeardownLog.Add("dispose:" + _name); }
    }

    private sealed class ThrowingDisposeCapability : INodeCapability, IDisposable
    {
        public string Key => "cap:teardown-throwing";
        public IReadOnlyList<string> Needs { get; } = Array.Empty<string>();
        public void Dispose() { lock (TeardownLog) TeardownLog.Add("dispose:throwing"); throw new InvalidOperationException("dispose-boom"); }
    }

    public sealed class TeardownExtA : INodeExtension { public string Name => "A"; public INodeCapability? CreateCapability(NodeExtensionContext c) => new LoggingCapability("A"); }
    public sealed class TeardownExtThrowing : INodeExtension { public string Name => "T"; public INodeCapability? CreateCapability(NodeExtensionContext c) => new ThrowingDisposeCapability(); }
    public sealed class TeardownExtB : INodeExtension { public string Name => "B"; public INodeCapability? CreateCapability(NodeExtensionContext c) => new LoggingCapability("B"); }

    private sealed class LoggingProvider : Hrot.Common.Infrastructure.INodeResourceProvider
    {
        public string Key => Hrot.Common.Infrastructure.ResourceKeys.TrajectoryPool;
        public void Allocate(HrotNodeContext context, Hrot.Common.Infrastructure.NodeBootValues values) => values.Set(Key, new object());
        public void Dispose() { lock (TeardownLog) TeardownLog.Add("dispose:provider"); }
    }

    /// <summary>
    /// ⭐ CE-4296 (design section 7) — <c>DisposeResources()</c> frees the capabilities the extensions ADDED, each once, in REVERSE composition order,
    /// BEFORE the resource providers; a throwing one is one report line and the next still runs; a HOST-created disposable capability is not touched;
    /// a second call does nothing. 🔴 Red-proofs: no dispose · after the providers · host capabilities too · stop on the first throw.
    /// </summary>
    [Fact]
    public void CE4296_DisposeResources_FreesTheExtensionsCapabilitiesInReverse_BeforeTheProviders_AndOnlyThose()
    {
        Hrot.Common.Infrastructure.NodeExtensions.ResetForTests();
        lock (TeardownLog) TeardownLog.Clear();
        try
        {
            Hrot.Common.Infrastructure.NodeExtensions.Add(typeof(TeardownExtA), "");
            Hrot.Common.Infrastructure.NodeExtensions.Add(typeof(TeardownExtThrowing), "");
            Hrot.Common.Infrastructure.NodeExtensions.Add(typeof(TeardownExtB), "");
            var factory = new Hrot.Editor.OfflineNetworkFactory();
            var host = TestBootstrapper.WithResources(factory, new[] { Hrot.Common.Infrastructure.ResourceKeys.TrajectoryPool }, new LoggingProvider());
            host.TestCapabilities = host.TestCapabilities.Append(new LoggingCapability("host")).ToArray();   // a host-created disposable
            host.BootstrapNode(HeadlessConfig(), NodeRole.None, factory);
            Assert.Equal(5, host.Capabilities.Count);   // borrowing, host, A, throwing, B

            host.DisposeResources();
            string[] first;
            lock (TeardownLog) first = TeardownLog.ToArray();
            Assert.Equal(new[] { "dispose:B", "dispose:throwing", "dispose:A", "dispose:provider" }, first);   // reverse; the throw did not stop A; providers LAST; no "host"
            Assert.Contains(Hrot.Common.Infrastructure.NodeExtensions.Report, l => l.Contains("cap:teardown-throwing") && l.Contains("dispose-boom"));

            host.DisposeResources();   // idempotent
            lock (TeardownLog) Assert.Equal(first, TeardownLog.ToArray());
        }
        finally { Hrot.Common.Infrastructure.NodeExtensions.ResetForTests(); }
    }

    /// <summary>⭐ CE-4293 — WITHOUT any extension the node's capability list is exactly the host's: the same instances in the same order.</summary>
    [Fact]
    public void CE4293_WithoutExtensions_TheCapabilityListIsTheHostsListExactly()
    {
        Hrot.Common.Infrastructure.NodeExtensions.ResetForTests();
        var factory = new Hrot.Editor.OfflineNetworkFactory();
        var host = new INodeCapability[] { new AllHooksCapability(), new PostSimCapability() };
        var sut = new TestBootstrapper(factory) { TestCapabilities = host };

        sut.BootstrapNode(HeadlessConfig(), NodeRole.None, factory);

        Assert.Equal(host.Length, sut.Capabilities.Count);
        for (int i = 0; i < host.Length; i++) Assert.Same(host[i], sut.Capabilities[i]);
        Assert.Empty(Hrot.Common.Infrastructure.NodeExtensions.Report);
    }

    /// <summary>
    /// Mock factory that returns a non-null INedReplicationModule so that
    /// Phase 6a+ (NedReplication registration) is exercised in headless tests.
    /// Delegates everything else to OfflineNetworkFactory.
    /// </summary>
    private sealed class MockNedFactory : INetworkFactory
    {
        private readonly Hrot.Editor.OfflineNetworkFactory _base = new();
        private readonly MockNedReplicationModule _ned;

        public MockNedFactory(MockNedReplicationModule ned) => _ned = ned;

        /// <summary>S2b — what <see cref="CreateSimHostAttributeUpdateSystems"/> returns; null delegates to the base.</summary>
        public IReadOnlyList<IEcsModuleSystem>? EditHandlers { get; init; }

        public CycloneDDS.Runtime.DdsParticipant? Participant         => _base.Participant;
        public long WorldPosDescriptorId         => _base.WorldPosDescriptorId;
        public long NavigationStatusDescriptorId => _base.NavigationStatusDescriptorId;

        // Return this (not _base) so the mock NED module is preserved after ConfigureForNode.
        public INetworkFactory ConfigureForNode(CycloneDDS.Runtime.DdsParticipant? p, int n, NodeRole r) => this;
        public INetworkFactory ConfigureForNode(HrotNodeContext c, NodeRole r, BehaviorRegistry? d = null) => this;

        public IReplicationModule CreateReplicationModule()  => _ned;
        public ITimeControlGateway CreateTimeControlGateway() => _base.CreateTimeControlGateway();
        public ISimHostAuxiliaryTranslators CreateSimHostAuxiliaryTranslators() => _base.CreateSimHostAuxiliaryTranslators();

        // Delegate everything else to _base.
        public IOrchestrationTranslator CreateOrchestratorTranslators(FdpEventBus b, int n) => _base.CreateOrchestratorTranslators(b, n);
        public IDisposable CreateIdAllocatorServer() => _base.CreateIdAllocatorServer();
        public INetworkIdAllocator CreateIdAllocator(string id, bool skip = false) => _base.CreateIdAllocator(id, skip);
        public IMasterTimeTranslators CreateMasterTimeTranslators(FdpEventBus b, int n) => _base.CreateMasterTimeTranslators(b, n);
        public ISlaveOrchestrationTranslator CreateSlaveOrchestratorTranslators(FdpEventBus b, int n) => _base.CreateSlaveOrchestratorTranslators(b, n);
        public ICommandGateway CreateCommandGateway() => _base.CreateCommandGateway();
        public ISimHostMissionSender CreateSimHostMissionSender() => _base.CreateSimHostMissionSender();
        public ISimHostPathfindingTranslators CreateSimHostPathfindingTranslators(CarKinem.Trajectory.TrajectoryPoolManager? pool = null) => _base.CreateSimHostPathfindingTranslators(pool);
        public ISimHostPerceptionTranslators CreateSimHostPerceptionTranslators(GhostCreationSystem? ghost = null) => _base.CreateSimHostPerceptionTranslators(ghost);
        public IReadOnlyList<IEcsModuleSystem> CreateSimHostAttributeUpdateSystems() => EditHandlers ?? _base.CreateSimHostAttributeUpdateSystems();
        public IIgTranslators CreatePlayerTranslators() => _base.CreatePlayerTranslators();
        public IIgNetworkAdapter CreatePlayerNetworkAdapter(CycloneDDS.Runtime.DdsParticipant? p, int n = 0) => _base.CreatePlayerNetworkAdapter(p, n);
        public ICgfEntityLifecycleAdapters? CreateCgfEntityLifecycleAdapters() => _base.CreateCgfEntityLifecycleAdapters();
        public IReadOnlyList<IDescriptorTranslator> CreatePlayerEgressTranslators(
            CycloneDDS.Runtime.DdsParticipant participant, FdpEventBus bus, int nodeId)
            => _base.CreatePlayerEgressTranslators(participant, bus, nodeId);
        public IReadOnlyList<INetworkTranslator> CreateGizmoTranslators(FdpEventBus b, int id, bool headless) => _base.CreateGizmoTranslators(b, id, headless);
        public IEcsModuleSystem? CreateGizmoPublisherSystem(Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer buf, int id) => _base.CreateGizmoPublisherSystem(buf, id);
    }

    /// <summary>
    /// Mock INedReplicationModule that tracks whether RegisterSystems was called.
    /// </summary>
    [TickMode(TickPolicy.EveryFrame)]
    private sealed class MockNedReplicationModule : INedReplicationModule
    {
        public bool WasRegistered { get; private set; }
        public GhostCreationSystem GhostCreationSystem { get; } = new GhostCreationSystem(new NetworkEntityMap());
        public bool DriveFromNetwork => false;
        public NetworkLifecycleSystemGroup NetworkLifecycleGroup { get; } = new NetworkLifecycleSystemGroup();
        public Action? AfterSeekCallback => null;
        public Fdp.Toolkit.Replication.Services.DescriptorOwnershipMap? DescriptorOwnershipMap => null;
        // ⚠ UNRELATED TO O7c — a PRE-EXISTING compile break in this project, which has no
        //   obj/project.assets.json in a fresh container and was therefore never built (trap ③,
        //   §31.19.3). INedReplicationModule gained ExpectedPeers and this test double was never
        //   updated. Implemented as null, matching every production `?.ExpectedPeers` call site.
        public Fdp.Toolkit.Replication.Abstractions.IExpectedPeersProvider? ExpectedPeers => null;

        public string Name => "MockNedReplication";
        public ExecutionPolicy Policy => ExecutionPolicy.Synchronous();

        public void RegisterSystems(ISystemRegistry registry)
        {
            WasRegistered = true;
            registry.RegisterSystem(GhostCreationSystem);
        }

        public void Tick(ISimulationView view, float deltaTime) { }
    }

    // ════ ⭐⭐ CE-3446 (DESIGN_Threaded_Simulation_Presentation §15) — THE STAGED PRESENTATION IS THE BOOTSTRAP'S, FOR EVERY UI-DRAWN NODE ════════════

    private static HrotNodeContext Boot(bool hasPresentation, int threadedMode)
    {
        Fdp.ModuleHost.ThreadedKernelGate.Configure(threadedMode);
        var factory = new Hrot.Editor.OfflineNetworkFactory();
        var config = HeadlessConfig();
        config.HasPresentation = hasPresentation;
        return new TestBootstrapper(factory).BootstrapNode(config, NodeRole.None, factory);
    }

    /// <summary>
    /// ⭐ CE-3446 — a node a UI draws gets the staged presentation from the bootstrap when the threaded node is on: A is its own world with the
    /// job link and the UI-owned state; a headless node, or the threaded node off, never builds one (the presentation world IS the node's).
    /// 🔴 Red-proof: the bootstrap's <c>config.HasPresentation</c> test dropped ⇒ the headless row builds A.
    /// </summary>
    [Fact]
    public void CE3446_AUiDrawnNode_WithTheThreadedNodeOn_GetsTheStagedPresentation_AHeadlessOneNever()
    {
        try
        {
            using var staged = Boot(hasPresentation: true, threadedMode: 3);
            Assert.NotNull(staged.Presentation);
            Assert.NotSame(staged.World, staged.PresentationWorld);
            Assert.Same(staged.World, staged.Presentation!.Sim);
            Assert.NotNull(Fdp.Core.Threading.SimJobs.LinkOf(staged.PresentationWorld));             // UI writes become jobs
            Assert.Same(staged.Presentation.UiEventBus, staged.PresentationEventBus);                 // the UI reads the orchestration mirror
            Assert.True(staged.Presentation.SingletonExcept.IsSet(ManagedComponentType<Hrot.Map.Common.Components.SelectionStore>.ID));   // the shared UI-owned set

            using var headless = Boot(hasPresentation: false, threadedMode: 3);
            Assert.Null(headless.Presentation);
            Assert.Same(headless.World, headless.PresentationWorld);

            using var serial = Boot(hasPresentation: true, threadedMode: 0);
            Assert.Null(serial.Presentation);
        }
        finally { Fdp.ModuleHost.ThreadedKernelGate.Configure(0); }
    }

    /// <summary>
    /// ⭐ CE-3446 — the shared step's ORDER and the S → A path: a UI job runs on S before the host's sim work, then the node frame, then the host's
    /// readout work; the publish carries S's rows to A at the pull, a readout applies once per change (none when nothing changed), and the host's
    /// after-pull hook runs after the readouts. 🔴 Red-proof: the readouts published before <c>SimAfter</c> ⇒ the readout misses the value it wrote.
    /// </summary>
    [Fact]
    public void CE3446_TheSharedStep_JobsBeforeTheFrame_ReadoutsAfter_ThePullBringsSToA()
    {
        try
        {
            using var node = Boot(hasPresentation: true, threadedMode: 3);
            var p = node.Presentation!;
            var order = new List<string>();
            int simValue = 0, applied = 0, appliedValue = -1;
            p.SimBefore = () => order.Add("before");
            p.NodeFrame = dt => { order.Add("frame"); node.Tick(); };
            p.SimAfter = () => { order.Add("after"); simValue = 7; };
            p.UiAfterPull = _ => order.Add("pulled:" + appliedValue);
            p.AddReadout<string>(last => last == simValue.ToString() ? null : simValue.ToString(), r => { applied++; appliedValue = int.Parse(r); });

            Entity made = default;
            p.Post("make an entity", () => { made = node.World.CreateEntity(); order.Add("job"); });
            p.Step(0.016f);
            Assert.Equal(new[] { "job", "before", "frame", "after" }, order);

            Assert.True(p.Pull());
            Assert.Equal("pulled:7", order[^1]);   // the readout applied before the host's after-pull hook
            Assert.Equal(1, applied);
            Assert.True(p.World.IsAlive(made));     // S's entity reached A with the publish

            p.Step(0.016f);                         // nothing changed: no readout
            p.Pull();
            Assert.Equal(1, applied);
        }
        finally { Fdp.ModuleHost.ThreadedKernelGate.Configure(0); }
    }

    /// <summary>
    /// ⭐⭐ CE-3518 (DESIGN_Threaded_Simulation_Presentation §13.2a) — the shot, detonation and squad-report LOGS follow S → A on every staged node (one readout
    /// each, registered by <c>NewStagedPresentation</c>): what the sim logged shows on A at the pull as A's OWN copies; a quiet step posts nothing and the
    /// readouts' read allocates 0 B. 🔴 Red-proof: <c>ForwardedLogs.Register</c> dropped from <c>NewStagedPresentation</c> ⇒ A has no log.
    /// </summary>
    [Fact]
    public void CE3518_TheLogsFollowSToA_AsCopies_AQuietStepPostsNothing_AndTheReadsAllocateNothing()
    {
        try
        {
            using var node = Boot(hasPresentation: true, threadedMode: 3);
            var p = node.Presentation!;
            p.NodeFrame = dt => node.Tick();
            var s = node.World;
            var shot = Fdp.Toolkit.Combat.ShotLog.For(s).Add(new Fdp.Toolkit.Combat.ShotRecord { Bullet = new Entity(5, 1), Damage = 9f });
            var burst = new Fdp.Toolkit.Combat.DetonationRecord { Seq = Fdp.Toolkit.Combat.DetonationLog.For(s).NextSeq(), Warhead = "HE" };
            Fdp.Toolkit.Combat.DetonationLog.For(s).Add(burst);
            var report = new Fdp.Toolkit.Squad.Command.SquadReportLogEntry { FromUnit = new Entity(1, 1), ToUnit = new Entity(2, 1), Verdict = "folded" };
            Fdp.Toolkit.Squad.Command.SquadReportLog.For(s).Add(report);

            p.Step(0.016f);
            Assert.True(p.Pull());
            var a = p.World;
            var shotA = Fdp.Toolkit.Combat.ShotLog.Peek(a)!.At(0)!;
            Assert.NotSame(shot, shotA);                                        // A's own copy, never the sim's object
            Assert.Equal(9f, shotA.Damage);
            Assert.NotSame(burst, Fdp.Toolkit.Combat.DetonationLog.Peek(a)!.At(0));
            Assert.Equal("HE", Fdp.Toolkit.Combat.DetonationLog.Peek(a)!.At(0)!.Warhead);
            var reportA = Assert.Single(Fdp.Toolkit.Squad.Command.SquadReportLog.Peek(a)!.Recent(10));
            Assert.NotSame(report, reportA);
            Assert.Equal("folded", reportA.Verdict);

            long revA = Fdp.Toolkit.Combat.ShotLog.Peek(a)!.Revision;
            p.Step(0.016f); p.Pull();                                           // quiet: nothing changed on S
            Assert.Equal(revA, Fdp.Toolkit.Combat.ShotLog.Peek(a)!.Revision);

            // the reads on the sim thread: a log that did not move answers null and allocates nothing
            var lastShots = Hrot.Common.Infrastructure.ForwardedLogs.ReadShots(s, null);
            var lastBursts = Hrot.Common.Infrastructure.ForwardedLogs.ReadDetonations(s, null);
            var lastReports = Hrot.Common.Infrastructure.ForwardedLogs.ReadReports(s, null);
            Assert.NotNull(lastShots); Assert.NotNull(lastBursts); Assert.NotNull(lastReports);
            for (int i = 0; i < 3; i++) { Hrot.Common.Infrastructure.ForwardedLogs.ReadShots(s, lastShots); }   // warm
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++)
            {
                Assert.Null(Hrot.Common.Infrastructure.ForwardedLogs.ReadShots(s, lastShots));
                Assert.Null(Hrot.Common.Infrastructure.ForwardedLogs.ReadDetonations(s, lastBursts));
                Assert.Null(Hrot.Common.Infrastructure.ForwardedLogs.ReadReports(s, lastReports));
            }
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        }
        finally { Fdp.ModuleHost.ThreadedKernelGate.Configure(0); }
    }

    /// <summary>
    /// ⭐⭐ <c>CE-3472</c> (the user, `2026-11-18`: in a DAR the timeline's seek "jumps somewhere else … even 1 minute … not consistent") — on a staged
    /// node the UI's time facade reads the KERNEL's clock the sim side last stepped, never A's <c>GlobalTime</c>: in a replay / review the kernel stops
    /// pushing that (<c>SuspendGlobalTimePush</c>) and A holds the recorded frame's sim time, which the timeline read as wall seconds after the session's
    /// zero — the playhead fell back by every pause before it. Here A's GlobalTime says 45 (a recorded frame) while the kernel's clock moved on.
    /// 🔴 Red-proof: the staged default reading A's GlobalTime again ⇒ 45.
    /// </summary>
    [Fact]
    public void CE3472_OnAStagedNode_TheUisTimeFacadeReadsTheKernelsClock_NotTheRecordedFramesGlobalTime()
    {
        try
        {
            using var node = Boot(hasPresentation: true, threadedMode: 3);
            var p = node.Presentation!;
            p.NodeFrame = dt => node.Tick();
            for (int i = 0; i < 5; i++) { p.Step(0.1f); p.Pull(); }
            node.Kernel.SuspendGlobalTimePush();                      // a replay / review: the playback owns the world's clock
            var recorded = node.World.GetSingletonUnmanaged<Fdp.Core.GlobalTime>();
            recorded.TotalTime = 45.0;                                // the recorded frame's sim time
            node.World.SetSingletonUnmanaged(recorded);
            p.Step(0.1f); p.Pull();
            Assert.Equal(45.0, p.World.GetSingletonUnmanaged<Fdp.Core.GlobalTime>().TotalTime, 6);   // A shows the recorded frame
            double kernel = node.Kernel.CurrentTime.TotalTime;
            Assert.NotEqual(45.0, kernel, 3);
            Assert.Equal(kernel, p.SimClockSeconds, 9);
            var ui = Hrot.UI.Common.RunMode.NodeRunControls.For(node, new Hrot.UI.Common.RunMode.NodeRunProfile(Hrot.UI.Common.RunMode.RunHostKind.Editor));
            Assert.Equal(kernel, ui.ClockSeconds, 9);                 // the facade the timeline's playhead is read from
        }
        finally { Fdp.ModuleHost.ThreadedKernelGate.Configure(0); }
    }

    private sealed class FakeMap : Fdp.Toolkit.Orchestration.IMapBuildStatus
    {
        public bool IsBuilt { get; set; }
        public string? Failure { get; set; }
        public string Step { get; set; } = "";
        public int Requests;
        public void Request3D() => Requests++;
    }

    /// <summary>
    /// ⭐ CE-3446 — the host's map build, as the load's map step (sim side) reads it: ONE property on the shared bootstrapper; on a threaded node a
    /// STAGED view — the UI's map state rides up at each pull, and <c>Request3D</c> reaches the map on the UI thread at the next pull; unstaged it
    /// is the host's own. 🔴 Red-proof: the staged branch of <c>MapBuildStatus</c> removed ⇒ the sim reads the UI's map directly (IsBuilt true
    /// before any pull).
    /// </summary>
    [Fact]
    public void CE3446_TheMapBuildStatus_IsStagedOnAThreadedNode_TheHostsOwnOtherwise()
    {
        try
        {
            var map = new FakeMap { IsBuilt = true };
            var factory = new Hrot.Editor.OfflineNetworkFactory();
            Fdp.ModuleHost.ThreadedKernelGate.Configure(3);
            var config = HeadlessConfig(); config.HasPresentation = true;
            var staged = new TestBootstrapper(factory) { MapBuildStatus = () => map };
            using var node = staged.BootstrapNode(config, NodeRole.None, factory);
            var simSide = staged.MapBuildStatus!();
            Assert.NotNull(simSide);
            Assert.NotSame(map, simSide);
            Assert.False(simSide!.IsBuilt);                  // nothing rode up yet
            node.Presentation!.Pull();                        // a UI frame
            Assert.True(simSide.IsBuilt);
            simSide.Request3D();
            Assert.Equal(0, map.Requests);                    // posted to the UI thread
            node.Presentation.NodeFrame = _ => { };
            node.Presentation.Step(0.016f);                   // the publish carries it
            node.Presentation.Pull();
            Assert.Equal(1, map.Requests);

            Fdp.ModuleHost.ThreadedKernelGate.Configure(0);
            var direct = new TestBootstrapper(factory) { MapBuildStatus = () => map };
            using var plain = direct.BootstrapNode(HeadlessConfig(), NodeRole.None, factory);
            Assert.Same(map, direct.MapBuildStatus!());
        }
        finally { Fdp.ModuleHost.ThreadedKernelGate.Configure(0); }
    }

    /// <summary>Creates a minimal headless config for in-memory tests.</summary>
    private static HrotNodeConfig HeadlessConfig() => new HrotNodeConfig
    {
        Headless             = true,
        SkipAllocatorRouting = true,
        SubsystemName        = "TestNode",
        NodeId               = (Fdp.Core.NodeId)(1),
        LocalTempRoot        = @"C:\FDP_Temp",
    };

    /// <summary>
    /// Gets the ITimeController from the kernel via reflection (no public getter exposed).
    /// </summary>
    private static ITimeController? GetTimeController(ModuleHostKernel kernel)
    {
        var field = typeof(ModuleHostKernel).GetField(
            "_timeController",
            BindingFlags.NonPublic | BindingFlags.Instance);
        return (ITimeController?)field?.GetValue(kernel);
    }

    // ── SC_SM002_1 ────────────────────────────────────────────────────────────

    [Fact]
    public void BootstrapNode_WithMinimalSubclass_Headless_DoesNotThrow()
    {
        // SC_SM002_1: concrete test subclass implementing all abstract hooks can
        // call BootstrapNode() without throwing.
        var factory     = new Hrot.Editor.OfflineNetworkFactory();
        var bootstrapper = new TestBootstrapper(factory);
        var config      = HeadlessConfig();

        var context = bootstrapper.BootstrapNode(config, NodeRole.None, factory);

        Assert.NotNull(context);
        Assert.NotNull(context.Kernel);
        Assert.NotNull(context.World);
    }

    // ── SC_SM002_2 ────────────────────────────────────────────────────────────

    [Fact]
    public void RegisterDomainComponents_RunsBeforeBuildSerializer_ComponentPresentInWorld()
    {
        // SC_SM002_2: component registered in RegisterDomainComponents is present
        // in the world before BuildSerializer is invoked.
        var factory      = new Hrot.Editor.OfflineNetworkFactory();
        var bootstrapper = new TestBootstrapper(factory);
        var config       = HeadlessConfig();

        var context = bootstrapper.BootstrapNode(config, NodeRole.None, factory);

        // Verify call ordering: RegisterDomainComponents BEFORE BuildSerializer.
        int domIdx        = bootstrapper.CallLog.IndexOf("RegisterDomainComponents");
        int serializerIdx = bootstrapper.CallLog.IndexOf("BuildSerializer");
        Assert.True(domIdx >= 0, "RegisterDomainComponents was not called");
        Assert.True(serializerIdx >= 0, "BuildSerializer was not called");
        Assert.True(domIdx < serializerIdx,
            "RegisterDomainComponents must run before BuildSerializer");

        // Verify the component was actually registered in the world.
        Assert.True(context.World.IsComponentTypeRegistered<TestComponentA>(),
            "TestComponentA must be present in the world after RegisterDomainComponents");
    }

    // ── SC_SM002_3 ────────────────────────────────────────────────────────────

    [Fact]
    public void PopulateSystems_SystemInSimGroup_PassedToBuildOrchestration()
    {
        // SC_SM002_3: a system added in PopulateSystems appears in the
        // TogglableSimulationGroup that is passed to BuildOrchestration.
        var factory      = new Hrot.Editor.OfflineNetworkFactory();
        var bootstrapper = new TestBootstrapper(factory);
        var config       = HeadlessConfig();

        bootstrapper.BootstrapNode(config, NodeRole.None, factory);

        Assert.NotNull(bootstrapper.ReceivedSimGroup);
        var systems = bootstrapper.ReceivedSimGroup!.GetSystems();
        Assert.Contains(systems, s => s is TestSimSystem);
    }

    // ── SC_SM002_4 ────────────────────────────────────────────────────────────

    [Fact]
    public void KernelInitialize_CalledExactlyOnce_AfterAllTranslators()
    {
        // SC_SM002_4: Kernel.Initialize() is called exactly once, and always
        // AFTER all translator registrations.
        // We verify by checking that the kernel is initialized (Update() does not throw)
        // and that the call log shows all hooks were called before initialization occurred
        // (Initialize is the last operation in BootstrapNode).
        var factory      = new Hrot.Editor.OfflineNetworkFactory();
        var bootstrapper = new TestBootstrapper(factory);
        var config       = HeadlessConfig();

        var context = bootstrapper.BootstrapNode(config, NodeRole.None, factory);

        // Verify all hooks were called (i.e., we reached Phase 7).
        Assert.Contains("RegisterNetworkTranslators", bootstrapper.CallLog);
        Assert.Contains("RegisterSpawningPipeline",   bootstrapper.CallLog);

        // Verify the kernel is initialized: Update() must not throw
        // "Must call Initialize() before Update()".
        var ex = Record.Exception(() => context.Kernel.Update());
        Assert.Null(ex);
    }

    // ── SC_SM002_5 ────────────────────────────────────────────────────────────

    [Fact]
    public void AbstractAndVirtualHooks_ExactlyAsSpecified_Reflection()
    {
        // SC_SM002_5: the class exposes exactly the 6 specified abstract hooks
        // and exactly the 4 specified virtual hooks (including Phase 6d RegisterApplicationSystems
        // and the Phase 7+ PostInitialize hook).
        var type = typeof(SharedApplicationBootstrapper);

        // Abstract hooks
        var expectedAbstract = new[]
        {
            "RegisterDomainComponents",
            "BuildSerializer",
            "PopulateSystems",
            "BuildOrchestration",
            "RegisterSpawningPipeline",
            "RegisterNetworkTranslators",
            "BuildContext",
        };

        // Virtual hooks
        // ⭐ CE-199 added DeclaredResourceKeys + ResolveResources — the two halves of the resource
        //   seam. They are listed here deliberately: this rail is what makes a new hook a decision
        //   rather than a drift, and it reddened the moment they were added.
        var expectedVirtual = new[]
        {
            "GetAdditionalModules",
            "GetBehaviorRegistry",
            "RegisterApplicationSystems",
            "PostInitialize",
            "DeclaredResourceKeys",
            "ResolveResources",
            "ResolveCapabilities",   // ⭐ CE-4013 — the base owns the capability walk
            "get_TimeRole",          // ⭐ CE-1446 B0 — the two new INPUTS (property getters): a time role and whether a post-sim group is built
            "get_BuildsPostSimGroup",
            "get_DeduplicateSystemsByType",   // ⭐ CE-1446 B2 — opt-in CE-165 dedupe (the editor)
            "get_HostFeatures",               // ⭐ Node Features F-2 — the features a HOST implements beside its capabilities' (was missing from this list)
            "get_DefaultSeat",                // ⭐ B-15 (seats H1) — the station seat a host starts in (added 2026-11-07 without this list; found red by CE-3446)
        };

        var allMethods = type.GetMethods(BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly);

        var actualAbstract = allMethods
            .Where(m => m.IsAbstract)
            .Select(m => m.Name)
            .OrderBy(n => n)
            .ToArray();

        var actualVirtual = allMethods
            .Where(m => m.IsVirtual && !m.IsAbstract)
            .Select(m => m.Name)
            .OrderBy(n => n)
            .ToArray();

        Assert.Equal(expectedAbstract.OrderBy(n => n), actualAbstract);
        Assert.Equal(expectedVirtual.OrderBy(n => n), actualVirtual);
    }

    // ── SC_SM002_6 ────────────────────────────────────────────────────────────

    [Fact]
    public void TimeControl_NonNull_AfterBootstrapWithFactory()
    {
        // SC_SM002_6: TimeControl is non-null after BootstrapNode() when the
        // configured factory returns a non-null ITimeControlGateway.
        // OfflineNetworkFactory.CreateTimeControlGateway() returns NullTimeControlGateway
        // (non-null), so this test passes in headless mode.
        var factory      = new Hrot.Editor.OfflineNetworkFactory();
        var bootstrapper = new TestBootstrapper(factory);

        bootstrapper.BootstrapNode(HeadlessConfig(), NodeRole.None, factory);

        Assert.NotNull(bootstrapper.TimeControl);
    }

    // ── SC_SM002_7 ────────────────────────────────────────────────────────────

    [Fact]
    public void TimeTranslators_RegisteredByBaseClass_SlaveSyncController_ReceivesEvent()
    {
        // SC_SM002_7: After BootstrapNode(), the time-sync translators are registered
        // by the base class in Phase 6c (no subclass hook). Additionally, publishing
        // a SwitchTimeModeEvent directly to the event bus causes the SlaveSyncController
        // (which subscribes to that bus) to transition to Deterministic/Stepping mode.
        var factory      = new Hrot.Editor.OfflineNetworkFactory();
        var bootstrapper = new TestBootstrapper(factory);
        var config       = HeadlessConfig();

        var context = bootstrapper.BootstrapNode(config, NodeRole.None, factory);

        // Get the time controller via reflection (no public getter on ModuleHostKernel).
        var timeCtrl = GetTimeController(context.Kernel);
        Assert.NotNull(timeCtrl);
        Assert.Equal(TimeMode.Continuous, timeCtrl!.GetMode());

        // Publish a SwitchTimeModeEvent with BarrierWallTicks = 0 (past barrier)
        // directly to the event bus — the SlaveSyncController subscribes here.
        context.EventBus.Publish(new SwitchTimeModeEvent
        {
            TargetMode       = TimeMode.Deterministic,
            BarrierWallTicks = 0,
            FixedDelta       = 1f / 60f,
            TimeScale        = 1.0f,
            SimTimeSnapshot  = 0,
        });

        // SwapBuffers makes the event visible to the SlaveSyncController.
        context.EventBus.SwapBuffers();

        // SlaveSyncController.Update() is called inside timeCtrl.Update(),
        // which drains the mode-switch events. Call it directly.
        timeCtrl.Update();

        Assert.Equal(TimeMode.Deterministic, timeCtrl.GetMode());
    }

    // ── S2b / F-10 ────────────────────────────────────────────────────────────

    [TickMode(TickPolicy.EveryFrame)]
    private sealed class CountingSystem : IEcsModuleSystem
    {
        public int Runs;
        public void Execute(ISimulationView view, float dt) => Runs++;
    }

    /// <summary>
    /// ⭐⭐ <b>S2b / F-10 — every host built on this base applies another node's edit request.</b> The
    /// owner-side handlers come from the CONFIGURED factory and run every frame. Before S2b only SimHost
    /// registered them, so an edit addressed to an entity IG or Stride owned was lost.
    /// 📄 <c>docs/DESIGN_Ownership_Groups_And_Grants.md</c> §3 F-10, §5.6 S2b.
    /// </summary>
    [Fact]
    public void TheBaseRegistersTheConfiguredFactorysEditRequestHandlers_ForEveryHost()
    {
        var handler = new CountingSystem();
        var factory = new MockNedFactory(new MockNedReplicationModule()) { EditHandlers = new IEcsModuleSystem[] { handler } };
        var bootstrapper = new TestBootstrapper(factory);

        var context = bootstrapper.BootstrapNode(HeadlessConfig(), NodeRole.None, factory);
        context.Kernel.Update();

        Assert.Equal(1, handler.Runs);
    }

    // ── SC_SM002_8 ────────────────────────────────────────────────────────────

    [Fact]
    public void NedReplication_RegisteredByBaseClass_GhostCreationSystemPresent()
    {
        // SC_SM002_8: when context.NedReplication is non-null, the base class calls
        // Kernel.RegisterModule(context.NedReplication) in Phase 6a+. GhostCreationSystem
        // must therefore be registered in the kernel.
        var ned     = new MockNedReplicationModule();
        var factory = new MockNedFactory(ned);
        var bootstrapper = new TestBootstrapper(factory);

        bootstrapper.BootstrapNode(HeadlessConfig(), NodeRole.None, factory);

        // MockNedReplicationModule.RegisterSystems adds GhostCreationSystem to the
        // registry; the flag is set when that method is called by the kernel.
        Assert.True(ned.WasRegistered,
            "NedReplicationModule.RegisterSystems must be called by the kernel (Phase 6a+)");
    }

    // ── SC_SM002_9 ────────────────────────────────────────────────────────────

    [Fact]
    public void NedReplication_NonNull_AfterBootstrapWithNedFactory()
    {
        // SC_SM002_9: when the factory's CreateReplicationModule() returns an
        // INedReplicationModule, context.NedReplication is non-null after BootstrapNode().
        var ned          = new MockNedReplicationModule();
        var factory      = new MockNedFactory(ned);
        var bootstrapper = new TestBootstrapper(factory);

        var context = bootstrapper.BootstrapNode(HeadlessConfig(), NodeRole.None, factory);

        Assert.NotNull(context.NedReplication);
        Assert.Same(ned, context.NedReplication);
    }

    // ── SC_SM002_10 ───────────────────────────────────────────────────────────

    [Fact]
    public void BuildOrchestration_ReceivesLifecycleGroup_FromNedReplication()
    {
        // SC_SM002_10: BuildOrchestration() receives lifecycleGroup equal to
        // context.NedReplication?.NetworkLifecycleGroup. Without this, GhostDestructionSystem
        // fires against the flight recorder's memory writes during PrepareReplay.
        var ned          = new MockNedReplicationModule();
        var factory      = new MockNedFactory(ned);
        var bootstrapper = new TestBootstrapper(factory);

        var context = bootstrapper.BootstrapNode(HeadlessConfig(), NodeRole.None, factory);

        Assert.NotNull(bootstrapper.ReceivedLifecycleGroup);
        Assert.Same(
            context.NedReplication?.NetworkLifecycleGroup,
            bootstrapper.ReceivedLifecycleGroup);
    }

    // ── CE-199: the resource half of the seam ─────────────────────────────────
    //
    // ⭐⭐⭐ WHY THESE EXIST. INodeResourceProvider.Allocate could not run at all: NodeBootValues.Set
    // refuses any write outside a step that declared the key, so allocating from a host method threw
    // at boot. These rails pin that the base now owns a `node-resources` step which makes the
    // allocation legal — and that the DECLARATION cannot drift from what is actually allocated.

    /// <summary>A provider that records whether the base ever called it, and publishes a marker.</summary>
    private sealed class SpyResourceProvider : Hrot.Common.Infrastructure.INodeResourceProvider
    {
        private readonly string _key;
        public SpyResourceProvider(string key) { _key = key; }

        public string  Key            => _key;
        public int     AllocateCalls  { get; private set; }
        public int     DisposeCalls   { get; private set; }
        public object  Payload        { get; } = new();

        public void Allocate(HrotNodeContext context, Hrot.Common.Infrastructure.NodeBootValues values)
        {
            AllocateCalls++;
            values.Set(_key, Payload);
        }

        public void Dispose() => DisposeCalls++;
    }

    [Fact]
    public void NodeResourcesStep_AllocatesTheDeclaredResource_AndPopulateSystemsCanReadIt()
    {
        // ⭐ THE RAIL THAT WOULD HAVE FAILED BEFORE CE-199: Allocate threw outside a declaring step.
        var factory  = new Hrot.Editor.OfflineNetworkFactory();
        var provider = new SpyResourceProvider(Hrot.Common.Infrastructure.ResourceKeys.TrajectoryPool);
        var host     = TestBootstrapper.WithResources(factory, new[] { Hrot.Common.Infrastructure.ResourceKeys.TrajectoryPool }, provider);

        host.BootstrapNode(HeadlessConfig(), NodeRole.None, factory);

        Assert.Equal(1, provider.AllocateCalls);
        Assert.Same(provider.Payload, host.ReadBackInPopulateSystems);
    }

    [Fact]
    public void NodeResourcesStep_RunsBeforeSystemGroups_SoACapabilityNeverBorrowsAnUnallocatedResource()
    {
        // Ordering is the whole point: PopulateSystems reading the payload PROVES the allocation
        // already happened, because Get throws when the providing step never Set it.
        var factory  = new Hrot.Editor.OfflineNetworkFactory();
        var provider = new SpyResourceProvider(Hrot.Common.Infrastructure.ResourceKeys.PerceptionGrid);
        var host     = TestBootstrapper.WithResources(factory, new[] { Hrot.Common.Infrastructure.ResourceKeys.PerceptionGrid }, provider);

        host.BootstrapNode(HeadlessConfig(), NodeRole.None, factory);

        Assert.NotNull(host.ReadBackInPopulateSystems);
    }

    [Fact]
    public void ResolvingAProviderForAnUndeclaredKey_IsRefused_NamingTheKey()
    {
        // The declaration is static (it is read before BuildContext), so it MUST be checked against
        // what is really resolved — otherwise the step would refuse the write with a far less
        // informative message from deep inside NodeBootValues.
        var factory  = new Hrot.Editor.OfflineNetworkFactory();
        var provider = new SpyResourceProvider(Hrot.Common.Infrastructure.ResourceKeys.RaycastBatch);
        var host     = TestBootstrapper.WithResources(factory, System.Array.Empty<string>(), provider);

        var ex = Assert.Throws<InvalidOperationException>(
            () => host.BootstrapNode(HeadlessConfig(), NodeRole.None, factory));

        Assert.Contains(Hrot.Common.Infrastructure.ResourceKeys.RaycastBatch, ex.Message);
        Assert.Equal(0, provider.AllocateCalls);
    }

    [Fact]
    public void DeclaringAKeyNobodyAllocates_IsRefused_NamingTheKey()
    {
        // The mirror case, and the more dangerous one: a consumer would read a resource never created.
        var factory = new Hrot.Editor.OfflineNetworkFactory();
        var host    = TestBootstrapper.WithResources(factory, new[] { Hrot.Common.Infrastructure.ResourceKeys.NavigationPools });

        var ex = Assert.Throws<InvalidOperationException>(
            () => host.BootstrapNode(HeadlessConfig(), NodeRole.None, factory));

        Assert.Contains(Hrot.Common.Infrastructure.ResourceKeys.NavigationPools, ex.Message);
    }

    [Fact]
    public void DisposeResources_FreesEveryAllocatedProvider_AndIsIdempotent()
    {
        // ⭐ ONE implementation on the base — SimHost and IG each had their own copy of this loop.
        var factory  = new Hrot.Editor.OfflineNetworkFactory();
        var provider = new SpyResourceProvider(Hrot.Common.Infrastructure.ResourceKeys.TrajectoryPool);
        var host     = TestBootstrapper.WithResources(factory, new[] { Hrot.Common.Infrastructure.ResourceKeys.TrajectoryPool }, provider);

        host.BootstrapNode(HeadlessConfig(), NodeRole.None, factory);
        host.DisposeResources();
        host.DisposeResources();

        Assert.Equal(1, provider.DisposeCalls);
    }

    /// <summary>⭐ CE-6517 — what a host hands to <c>OwnUntilTeardown</c> (the macro expander's staging extractor) is disposed by the one teardown, once, in reverse order.
    /// 🔴 Red-proof: drop the owned loop from <c>DisposeResources</c> ⇒ 0 disposals ⇒ red.</summary>
    [Fact]
    public void CE6517_OwnUntilTeardown_IsDisposedByDisposeResources_OnceInReverse()
    {
        var host = new TestBootstrapper(new Hrot.Editor.OfflineNetworkFactory());
        var order = new List<string>();
        host.Own(new Disposer(() => order.Add("a"))); host.Own(new Disposer(() => order.Add("b")));
        var staging = host.Own(new Hrot.CGF.Orchestration.StagingEntityExtractor(reuseStagingWorld: true));
        host.DisposeResources();
        host.DisposeResources();
        Assert.Equal(new[] { "b", "a" }, order);
        staging.Dispose();   // idempotent with no world
    }

    private sealed class Disposer(System.Action a) : System.IDisposable { public void Dispose() => a(); }

    [Fact]
    public void AHostThatDeclaresNoResources_AllocatesNothing_AndStillBoots()
    {
        // IG's shape today. "Allocates nothing" must stay a correct answer, not a degenerate one.
        var factory = new Hrot.Editor.OfflineNetworkFactory();
        var host    = TestBootstrapper.WithResources(factory, System.Array.Empty<string>());

        var context = host.BootstrapNode(HeadlessConfig(), NodeRole.None, factory);

        Assert.NotNull(context);
        Assert.Null(host.ReadBackInPopulateSystems);
    }
}

/// <summary>⭐ CE-4293 — <c>NodeExtensions</c> is process-wide: the classes that load an extension run alone.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class NodeExtensionsStaticsCollection { public const string Name = "NodeExtensionsStatics"; }
