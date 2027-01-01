using System;
using System.Linq;
using Fdp.Toolkit.Runner;
using Hrot.Common;
using Hrot.Common.Infrastructure;
using Hrot.Editor;
using Hrot.Map.Common;
using Xunit;

namespace Hrot.ClusterRunner.Integration.Tests.CompositionSnapshots;

/// <summary>
/// ⭐⭐ <c>CE-3938</c> (📄 docs/DESIGN_Behaviour_Debugging.md §8c) — the editor and the CGF node register the SAME data-breakpoint systems, in the same order, on the
/// CONSTRUCTED hosts: the "changed" baseline and the staged-write drain (PreFrame, in that order), the rewind snapshot (BeforeSync), the check (PostSimulation).
/// 🔒 User: <i>"the editor and the CGF likely share the init code (or should to avoid duplication)"</i>.
/// 🔴 Red before: the CGF node had no <c>ChangeBaselineSystem</c> (its golden <c>cgf.json</c>), so a <c>Changed</c> breakpoint there compared with the after-Input copy.
/// </summary>
[Collection("EqsIntegrationTests")]   // one DDS participant at a time, as the other constructed-host rails
public sealed class TheBreakpointStackIsOneCompositionTests
{
    private static readonly string[] Stack =
    {
        "Hrot.Diagnostics.Breakpoints.ChangeBaselineSystem", "Fdp.ModuleHost.Time.ResumeAndDrainSystem",
        "Hrot.Diagnostics.Breakpoints.DebugSnapshotProvider", "Hrot.Diagnostics.Breakpoints.DataBreakpointSystem",
    };

    /// <summary>The breakpoint rows of a host's composition, as "phase type", in the host's own order.</summary>
    private static string[] BreakpointRows(string described)
        => described.Split('\n')
            .Select(l => l.Trim().Trim('"', ','))
            .Where(l => Stack.Any(t => l.Contains(" " + t + " ", StringComparison.Ordinal)))
            .Select(l => { var p = l.Split(' '); return p[0] + " " + p[2]; })
            .ToArray();

    [Fact(Timeout = 120_000)]
    public void CE3938_TheEditorAndTheCgfNode_RegisterTheSameBreakpointSystems()
    {
        string[] onEditor, onCgf;
        var editor = new EditorSubsystem();
        try
        {
            editor.Initialize(new SubsystemConfig { Headless = true });
            onEditor = BreakpointRows(CompositionSnapshot.Describe("editor", editor.NodeForTest!, CompositionSnapshot.FindField<SharedApplicationBootstrapper>(editor)));
        }
        finally { editor.Shutdown(); }

        using (var cgf = new CgfHarness())
            onCgf = BreakpointRows(CompositionSnapshot.Describe("cgf", cgf.CgfSvc.NodeForTest!, CompositionSnapshot.FindField<SharedApplicationBootstrapper>(cgf.CgfSvc)));

        var expected = new[]
        {
            "PreFrame " + Stack[0], "PreFrame " + Stack[1], "BeforeSync " + Stack[2], "PostSimulation " + Stack[3],
        };
        Assert.Equal(expected, onEditor);
        Assert.Equal(expected, onCgf);
    }
}
