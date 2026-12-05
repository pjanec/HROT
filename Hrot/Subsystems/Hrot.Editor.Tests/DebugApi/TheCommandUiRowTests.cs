using System;
using Fdp.Presentation.WindowManager;
using Hrot.Editor.Director;
using Hrot.Editor.DebugApi;
using Hrot.Presentation.DebugApi;
using NodeEditor.Core.Action;
using Xunit;

namespace Hrot.Editor.Tests.DebugApi;

/// <summary>
/// ⭐ CE-4814 (task 22) — a scenario's <c>ui</c> <c>{"command": id}</c> row runs a registered SHELL command through the very method <c>POST /editor/commands/{id}/invoke</c> runs: an enabled one is invoked once; a DISABLED one answers with its
/// reason (the row's problem); an UNKNOWN id is refused with that id named — never silently ignored. 🔴 Mutation: <c>RunUiAction</c>'s <c>"command"</c> arm answering ok without invoking ⇒ the invoked-once row reds.
/// </summary>
public sealed class TheCommandUiRowTests
{
    private static (DebugApiService Svc, int[] Calls, ShellEditorCommands Shell) Make(bool enabled)
    {
        var shell = new ShellEditorCommands();
        var calls = new int[1];
        shell.Register(new EditorCommandDescriptor("scenario.close", "Close", "Scenario", null, null, null, () => enabled), _ => calls[0]++);
        var svc = new DebugApiService(new PerspectiveScopedDispatcher(new ISubsystemDebugProvider[] { new SubsystemDebugProvider("Editor", "Editor") }, currentPerspective: () => "Editor", acksPending: null));
        svc.AttachShellCommands(() => shell);
        return (svc, calls, shell);
    }

    private static UiAction Row(string id) => new() { Kind = "command", Value = id };

    [Fact]
    public void AnEnabledCommandRunsOnce_ADisabledOneSaysWhy_AndAnUnknownIdIsNamed()
    {
        var (svc, calls, _) = Make(true);
        Assert.Null(svc.RunUiAction(Row("scenario.close"), null));
        Assert.Equal(1, calls[0]);

        var unknown = svc.RunUiAction(Row("scenario.nope"), null);
        Assert.NotNull(unknown);
        Assert.Contains("scenario.nope", unknown);
        Assert.Equal(1, calls[0]);

        var (off, offCalls, _) = Make(false);
        var why = off.RunUiAction(Row("scenario.close"), null);
        Assert.NotNull(why);
        Assert.Contains("DISABLED", why);
        Assert.Equal(0, offCalls[0]);
    }
}
