using System;
using System.IO;
using Xunit;

namespace Hrot.Editor.Tests;

/// <summary>
/// <b>The AI-debug API gets the dependencies the composition root already holds.</b>
///
/// <para><b>Why a TEXT rail.</b> <c>EditorSubsystem</c> cannot be constructed headless, so no
/// behavioural rail can see this class of defect: every other rail builds its own composition root
/// and therefore cannot observe what the real one forgot. Reading the file is weaker than running it
/// and honest about that — it is also the only thing that can fail when a dependency stops being
/// passed. (Same shape, and same reasoning, as
/// <c>TheBlueprintLiveWriteLandsTests.TheCompositionRootHandsBlueprintALiveWriter</c>.)</para>
///
/// <para><b>What it caught.</b> MX1 (Group O — variable addressing) shipped and answered "No
/// blueprint debug session is available in this editor" for every call: the editor built the session
/// ~400 lines earlier, handed BTree's and HSM's sessions to <c>DebugApiService</c>, and did not hand
/// it Blueprint's. A held dependency that is not passed is the silent-default defect — the parameter
/// is optional so tests and lightweight hosts need not supply it, which is exactly what makes the
/// omission invisible in a running editor.</para>
/// </summary>
public sealed class DebugApiCompositionTests
{
    [Theory]
    // Group O reads and stages variables through the blueprint debug session's resolver. Without it
    // every /entities/{id}/variable* call refuses.
    [InlineData("blueprintSession:", "Group O (variables) answers 'no blueprint debug session' for every call")]
    // BlueprintTierSummary needs the registry to turn a blackboard slot's int id into the asset Guid
    // the session addresses variables by. Without it no entity resolves to an asset at all.
    [InlineData("blueprintRegistry:", "an entity's attached blueprints cannot be resolved to an asset")]
    // MX4a: GET /behaviors emits each behaviour's param schema from BehaviorDefinition.JsonParamsDtoType
    // (CE-235: the AUTHORED JSON contract; BlackboardLayoutType is engine-internal and never published).
    [InlineData("behaviorRegistry:", "GET /behaviors cannot report any behaviour's parameter schema")]
    // The staged-write queue is also what the pending (yellow) flag is read from.
    [InlineData("bpManager:", "breakpoints and the pending-write flag are both unavailable")]
    // HN-029: the editor's own one-node ClusterMaster sits on _orchestrationBus, so the editor CAN
    // request a cluster transition. Without the hand-off POST /scenario/load/live answers
    // NOT_SUPPORTED_HERE(scenario.load) in the EDITOR — the mode that has always been able to load.
    // R-3052…R-3055: and every other master intent (save, preview, checkpoint, replay, seek, cancel, dump) on the same bus.
    [InlineData("master:", "every route that drives the cluster refuses in the editor (load, save, preview, checkpoint, replay, seek, cancel)")]
    // CE-4002: the editor runs the ONE OrchestratorCore in-process, so it holds the master's roster. Without the hand-off
    // GET /cluster/roster refuses in the editor.
    [InlineData("clusterRoster:", "GET /cluster/roster refuses in the editor, which hosts the master")]
    // CE-4087: the same core holds the master's LOAD GATE; without the hand-off GET /cluster/roster cannot say why a load waits or was refused.
    [InlineData("clusterLoadNotice:", "GET /cluster/roster shows no load.notice in the editor, which hosts the master")]
    // R-3055: the core's ClusterUiCache holds what can be replayed and the replay's length.
    [InlineData("exercises:", "GET /exercises and POST /replay with no exerciseId refuse in the editor, which hosts the master")]
    [InlineData("replayDuration:", "GET /replay/status cannot say how long the replay is in the editor")]
    public void TheDebugApiServiceIsHandedItsDependencies(string argument, string consequence)
    {
        var call = DebugApiServiceConstruction();

        Assert.True(
            call.Contains(argument, StringComparison.Ordinal),
            $"EditorSubsystem builds DebugApiService without {argument} — {consequence}. "
          + "The editor holds the dependency at this point, so this is a missing hand-off, not a "
          + "deliberate default.");
    }

    /// <summary>
    /// <b>The CLUSTER composition root gets them too — <c>CE-169</c>.</b>
    ///
    /// <para>The theory above rails <c>EditorSubsystem</c> only, and that gate hole is exactly where the
    /// defect landed: <c>Program.cs</c> built the cluster's <c>DebugApiService</c> with a dispatcher and
    /// log sinks and <b>no behaviour registry</b>, so <c>GET /behaviors</c> answered "Behavior registry
    /// not available." and <c>GET /entities/{id}/state</c> omitted the behaviour NAME on every cluster
    /// node — while that same node was resolving the hash to RUN the behaviour. An instrument that
    /// cannot distinguish "absent" from "unwired" reads as evidence of absence.</para>
    ///
    /// <para>⚠ <b>Note the Func.</b> The cluster cannot pass a value: <c>Program.cs</c> constructs the
    /// service ~240 lines before <c>orchestrator.Run()</c>, so CGF's registry does not exist yet and a
    /// captured value would be null forever. The rail therefore asserts the hand-off is present, and
    /// the separate assertion below pins the laziness that makes it work.</para>
    /// </summary>
    [Theory]
    [InlineData("behaviorRegistry:", "GET /behaviors answers 'registry not available' and /entities/{id}/state omits the behaviour name on every cluster node")]
    [InlineData("logSinks:", "GET /logs answers [] on every cluster-limited node (MD-001)")]
    public void TheClusterDebugApiServiceIsHandedItsDependencies(string argument, string consequence)
    {
        var call = ClusterDebugApiServiceConstruction();

        Assert.True(
            call.Contains(argument, StringComparison.Ordinal),
            $"Program.cs builds the cluster DebugApiService without {argument} — {consequence}. "
          + "The runner holds the dependency at this point (via `subsystems`), so this is a missing "
          + "hand-off, not a deliberate default.");
    }

    /// <summary>
    /// <c>CE-169</c> — the hand-off must be LAZY. A value captured at construction time is null
    /// forever, because CGF populates its registry during subsystem boot, long after this line runs.
    /// Passing a value here would look correct in review and restore nothing.
    /// </summary>
    [Fact]
    public void TheClusterBehaviorRegistryHandOffIsLazy()
    {
        // ⭐ CE-476: the getter is composed ONCE, in ClusterDebugApiComposition (Program.Main and the cluster rails share
        //   it) — so the rail checks both halves: Program.cs takes the shared getter, and the getter is a deferred lambda.
        var text        = File.ReadAllText(RepoFile("Hrot/Runner/Hrot.ClusterRunner/Program.cs"));
        var composition = File.ReadAllText(RepoFile("Hrot/Runner/Hrot.ClusterRunner/ClusterDebugApiComposition.cs"));

        Assert.True(
            text.Contains("var behaviorRegistryGetter = ClusterDebugApiComposition.BehaviorRegistry(subsystems)", StringComparison.Ordinal)
         && composition.Contains("=> () => subsystems.OfType<Hrot.CGF.CgfSubsystem>()", StringComparison.Ordinal),
            "Program.cs no longer resolves the behaviour registry LAZILY from the subsystem list. "
          + "The DebugApiService is constructed before orchestrator.Run(), so CGF's registry does not "
          + "exist yet: a captured value would be null for the life of the process and every "
          + "behaviour-facing route would silently report the node as having no behaviours.");
    }

    /// <summary>
    /// ⭐ CE-3525 (DESIGN_Scenario_Regression §11.6) — the silent-default pattern: the runner HOLDS the service it composes, so it must hand it the live verify driver (the SAME one-entry-point
    /// <c>LiveVerifyDriver.Attach</c> the editor uses) AND tick it where the API's jobs drain — a driver nobody ticks judges nothing. 🔴 Found by the first split-cluster run: the driver was wired
    /// only in the editor, and the CGF brain answered "this host has no live verify driver".
    /// Red-proofs (compile): the Attach line removed from Program.cs ⇒ red; one of the three drain sites losing its Tick ⇒ red.
    /// </summary>
    [Fact]
    public void TheClusterHostsGetTheLiveVerifyDriver_ByTheOneEntryPoint_AndTickIt()
    {
        var program = File.ReadAllText(RepoFile("Hrot/Runner/Hrot.ClusterRunner/Program.cs"));
        var editor  = File.ReadAllText(RepoFile("Hrot/Subsystems/Hrot.Editor/EditorSubsystem.cs"));
        Assert.Contains("LiveVerifyDriver.Attach(clusterApiService", program, StringComparison.Ordinal);
        Assert.Contains("LiveVerifyDriver.Attach(debugService", editor, StringComparison.Ordinal);
        Assert.Contains("_liveVerify?.Tick()", editor, StringComparison.Ordinal);
        // one behaviour by construction: BOTH hosts hand the driver their own feature reader, so pause-on-end is held off for a run on either (the editor steps past it, a cluster cannot)
        int ei = editor.IndexOf("LiveVerifyDriver.Attach(debugService", StringComparison.Ordinal), pi = program.IndexOf("LiveVerifyDriver.Attach(clusterApiService", StringComparison.Ordinal);
        Assert.Contains("features:", editor.Substring(ei, 2200), StringComparison.Ordinal);
        Assert.Contains("features:", program.Substring(pi, 2200), StringComparison.Ordinal);
        // the three places the runner drains the API's jobs: the sim worker, the windowed loop, the headless loop
        int ticks = System.Text.RegularExpressions.Regex.Matches(program, @"liveVerify\?\.Tick\(\)").Count;
        Assert.True(ticks >= 3, $"Program.cs ticks the live verify driver at {ticks} of the 3 places the API's jobs drain (sim worker, windowed loop, headless loop).");
    }

    /// <summary>The text of the <c>new DebugApiService(…)</c> call in the cluster's composition root.</summary>
    private static string ClusterDebugApiServiceConstruction()
    {
        var text = File.ReadAllText(RepoFile("Hrot/Runner/Hrot.ClusterRunner/Program.cs"));

        int start = text.IndexOf("new Hrot.Editor.DebugApi.DebugApiService(", StringComparison.Ordinal);
        Assert.True(start > 0,
            "Program.cs no longer constructs DebugApiService — a cluster node has no AI-debug service "
          + "at all, and every capability endpoint answers 503.");

        int end = text.IndexOf(");", start, StringComparison.Ordinal);
        Assert.True(end > start, "Could not find the end of the cluster DebugApiService construction.");
        return text[start..end];
    }

    /// <summary>The text of the <c>new DebugApiService(…)</c> call in the editor's composition root.</summary>
    private static string DebugApiServiceConstruction()
    {
        var text = File.ReadAllText(RepoFile("Hrot/Subsystems/Hrot.Editor/EditorSubsystem.cs"));

        int start = text.IndexOf("new Hrot.Editor.DebugApi.DebugApiService(", StringComparison.Ordinal);
        Assert.True(start > 0,
            "EditorSubsystem no longer constructs DebugApiService — the AI-debug API has no service "
          + "at all, and every capability endpoint answers 503.");

        // Up to this call's closing ");" — never into whatever follows it.
        int end = text.IndexOf(");", start, StringComparison.Ordinal);
        Assert.True(end > start, "Could not find the end of the DebugApiService construction.");
        return text[start..end];
    }

    private static string RepoFile(string relative)
    {
        var dir = AppContext.BaseDirectory;
        for (int i = 0; i < 12 && dir != null; i++)
        {
            var candidate = Path.Combine(dir, relative);
            if (File.Exists(candidate)) return candidate;
            dir = Directory.GetParent(dir)?.FullName;
        }
        throw new FileNotFoundException($"Could not locate '{relative}' above {AppContext.BaseDirectory}.");
    }
}
