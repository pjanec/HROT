using Fdp.Presentation.Icons;
using Fdp.Toolkit.Runner;
using Hrot.Editor.UiFrameRail;
using Xunit;
using WM = Fdp.Presentation.WindowManager.WindowManager;

namespace Hrot.Editor.Tests.Windows;

/// <summary>⭐ <c>CE-6668</c> — the real editor registers the save warning (its session, world and behaviour registry all passed).
/// 🔴 Red-proof: the registration in <c>EditorSubsystem.RegisterWindows</c> removed ⇒ red.</summary>
[Collection(PanelSnapshotTestCollection.Name)]
public sealed class TheSaveWarningOnTheRealEditorTests
{
    [SkippableFact]
    public void CE6668_TheRealEditor_RegistersTheSaveWarning()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var editor = new EditorSubsystem();
        editor.Initialize(new SubsystemConfig { Headless = true });
        using var frame = UiFrameHarness.Begin();
        try
        {
            editor.RegisterWindows(new WM(new IconAtlas(nint.Zero, 1, 1, 16f)));
            Assert.NotNull(editor.SaveWarning);
        }
        finally { editor.Shutdown(); }
    }
}
