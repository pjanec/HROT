using Hrot.Editor;
using Hrot.UI.Common.Facades;
using Xunit;

namespace Hrot.Editor.Tests;

/// <summary>⭐ CE-13289 (tutorial T113) — in the editor a Live run is a running sim, so <i>Jump</i> and the live values are offered there.
/// 🔴 Red-proof (compiles): <c>SimIsUp</c> answering only for a preview ⇒ the Live row red.</summary>
public sealed class TheSimIsUpInALiveRunTests
{
    [Theory]
    [InlineData(false, TransportMode.Live, true)]
    [InlineData(true, TransportMode.Preview, true)]
    [InlineData(false, TransportMode.Review, false)]
    public void APreviewOrALiveRun_IsAnUpSim(bool inPreview, TransportMode mode, bool up)
        => Assert.Equal(up, EditorSubsystem.SimIsUp(inPreview, mode));
}
