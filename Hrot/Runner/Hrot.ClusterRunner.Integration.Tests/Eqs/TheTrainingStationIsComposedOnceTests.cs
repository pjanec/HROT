using Fdp.Presentation.Icons;
using Fdp.Presentation.WindowManager;
using Hrot.Editor;
using Fdp.Toolkit.Runner;
using Xunit;

namespace Hrot.ClusterRunner.Integration.Tests.Eqs;

/// <summary>
/// ⭐ CE-4815 C-2a (§19a.6 CF-2 / RV-1) — the trainee station is composed ONCE per host, on the CONSTRUCTED editor (the silent-default rule): its screens are a <c>TrainingStationBundle</c> over the editor's ONE non-UI
/// <c>TrainingStationCore</c>, and <c>EditorSubsystem</c> no longer constructs the seats, the session or the screens itself.
/// 🔴 Red-proof: <c>RegisterWindows</c> not composing the bundle ⇒ <c>TrainingStationBundleForTest</c> is null ⇒ red.
/// </summary>
[Collection("EqsIntegrationTests")]
public sealed class TheTrainingStationIsComposedOnceTests
{
    [Fact(Timeout = 60_000)]
    public void TheEditorComposesTheStationBundle_OverItsOneCore()
    {
        var editor = new EditorSubsystem();
        try
        {
            editor.Initialize(new SubsystemConfig { Headless = false });   // windowed: a headless host registers no windows, hence no screens (the station CORE is composed either way)
            editor.RegisterWindows(new WindowManager(new IconAtlas(System.IntPtr.Zero, 512, 512)));
            var bundle = editor.TrainingStationBundleForTest;
            Assert.NotNull(bundle);
            Assert.Same(editor.TrainingCore, bundle!.Core);          // the screens read the host's ONE core …
            Assert.NotNull(bundle.Screens);                           // … and registered their section
            Assert.Same(editor.TrainingCore.Seats, editor.TrainingSeats);   // the seats the routes and the verify run use are the core's
        }
        finally { editor.Shutdown(); }
    }
}
