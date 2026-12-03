using System.IO;
using Xunit;

namespace Hrot.Editor.Tests;

/// <summary>
/// ⭐ CE-4815 C-2a — a grep-style rail: <c>EditorSubsystem</c> no longer constructs the training seats, the station session or the station screens (the core and the bundle do). A second construction would be a second
/// owner of the same state. 🔴 Red-proof (compiles): a <c>new Hrot.Training.Station.TrainingSeats(</c> back in <c>EditorSubsystem.cs</c> ⇒ red.
/// </summary>
public sealed class TheEditorBuildsNoStationItselfTests
{
    [Fact]
    public void EditorSubsystem_ConstructsNeitherSeatsNorSessionNorScreens()
    {
        string src = File.ReadAllText(Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!, "Hrot/Subsystems/Hrot.Editor/EditorSubsystem.cs"));
        Assert.DoesNotContain("new Hrot.Training.Station.TrainingSeats(", src);
        Assert.DoesNotContain("new Hrot.Training.Station.StationSession(", src);
        Assert.DoesNotContain("TrainingStationScreens.Register(", src);
        Assert.Contains("new Hrot.Training.Station.TrainingStationBundle(", src);   // composed through the bundle …
        Assert.Contains("new Hrot.Training.Station.TrainingStationCore(", src);     // … over the core
    }
}
