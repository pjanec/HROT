using System;
using Fdp.Toolkit.Runner;
using Hrot.Editor.DebugApi;
using Xunit;

namespace Hrot.Editor.Tests;

/// <summary>⭐ CE-4778 — the threaded-kernel gate is process-wide state the editor reads when it initialises: these facts flip it, so the class runs ALONE (xUnit runs a <c>DisableParallelization</c> collection with nothing beside it).</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class TheComposedWorldsGateCollection { public const string Name = "The composed-worlds gate"; }

/// <summary>
/// ⭐ CE-4778 (TI-1, DESIGN_Simulated_User_Input §8; R-4305) — where TEST input enters. 🔴 Red-proofs: <c>InputWorld</c> pointed back at S ⇒ the composed fact is red (it needs no environment variable: it composes the node itself).
/// </summary>
[Collection(TheComposedWorldsGateCollection.Name)]
public sealed class TheTestInputWorldTests
{
    private static int CurrentMode() =>
        Fdp.ModuleHost.ThreadedKernelGate.ComposedWorlds ? 3 : Fdp.ModuleHost.ThreadedKernelGate.TwoWorlds ? 2 : Fdp.ModuleHost.ThreadedKernelGate.Engaged ? 1 : 0;

    private static DebugApiService BootService(out EditorSubsystem editor)
    {
        editor = new EditorSubsystem();
        string? before = Environment.GetEnvironmentVariable("HROT_DEBUG_API_PORT");
        Environment.SetEnvironmentVariable("HROT_DEBUG_API_PORT", DebugApiTestHost.FreePort().ToString());
        try { new SubsystemOrchestrator(new ISubsystem[] { editor }, new RunnerOptions { Headless = true }).Initialize(); }
        finally { Environment.SetEnvironmentVariable("HROT_DEBUG_API_PORT", before); }
        return editor.DebugApiServiceForTest ?? throw new InvalidOperationException("no debug service");
    }

    /// <summary>On a COMPOSED node (the threaded editor) test input enters the PRESENTATION world A, as a person's does: <c>InputWorld</c> and the scripted stations' world are A, not S, and A's bus knows
    /// <c>DeviceInputEvent</c> (CE-1993) — so a scripted press can only reach S through the A→S hop.</summary>
    [Fact(Timeout = 120_000)]
    public void Composed_TestInputEntersA_NotS()
    {
        int prior = CurrentMode();
        Fdp.ModuleHost.ThreadedKernelGate.Configure(3);
        EditorSubsystem? editor = null;
        try
        {
            var svc = BootService(out editor);
            Assert.NotNull(svc.PresentationWorld);
            Assert.Same(svc.PresentationWorld, svc.InputWorld);
            Assert.Same(svc.PresentationWorld, svc.ScriptedWorldForTest);
            Assert.NotSame(editor!.NodeForTest!.World, svc.InputWorld);
            Assert.True(svc.InputWorld!.Bus.IsRegistered<Fdp.Toolkit.Behavior.Devices.DeviceInputEvent>(), "A's bus must know DeviceInputEvent (CE-1993)");
        }
        finally { editor?.Shutdown(); Fdp.ModuleHost.ThreadedKernelGate.Configure(prior); }
    }

    /// <summary>On a SINGLE-world node there is no A: test input enters the node's one world, as before.</summary>
    [Fact(Timeout = 120_000)]
    public void SingleWorld_TestInputEntersTheNodesWorld()
    {
        int prior = CurrentMode();
        Fdp.ModuleHost.ThreadedKernelGate.Configure(0);
        EditorSubsystem? editor = null;
        try
        {
            var svc = BootService(out editor);
            Assert.Null(svc.PresentationWorld);
            Assert.Same(editor!.NodeForTest!.World, svc.InputWorld);
            Assert.Same(editor!.NodeForTest!.World, svc.ScriptedWorldForTest);
        }
        finally { editor?.Shutdown(); Fdp.ModuleHost.ThreadedKernelGate.Configure(prior); }
    }
}
