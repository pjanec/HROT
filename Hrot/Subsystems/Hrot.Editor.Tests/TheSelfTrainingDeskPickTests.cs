using Hrot.Training.Station;
using System.Collections.Generic;
using Hrot.Editor.Director;
using Hrot.Training.Contracts;
using Xunit;

namespace Hrot.Editor.Tests;

/// <summary>⭐ CE-4814 S-1 (§19a.5 ST-2) — which desk Self-training… binds: the self-training, non-cabin station on THIS editor's node, else the first one. 🔴 Mutation: the node match dropped ⇒ the second row reds; the cabin filter dropped ⇒ the cabin row reds.</summary>
public sealed class TheSelfTrainingDeskPickTests
{
    private static StationRow Row(string id, string node, bool active = true, string? kind = null, CheckInMode[]? modes = null)
        => new(id, id, node, active, modes ?? Both, null, null, null, null, new StationCheckInRow(true, null, 1), 1, kind);

    private static readonly CheckInMode[] Both = { CheckInMode.SelfTraining, CheckInMode.InstructorLed };

    [Fact]
    public void ItIsTheDeskOnThisNode_ElseTheFirstSelfTrainingOne_NeverACabinOrAnInstructorOnlyDesk()
    {
        var rows = new List<StationRow>
        {
            Row("cabin-1", "cabin-1", kind: "cabin", modes: Both),
            Row("lane-1", "lane-1", modes: new[] { CheckInMode.InstructorLed }),
            Row("desk-01", "desk-01", modes: Both),
            Row("desk-02", "desk-02", modes: Both),
        };
        Assert.Equal("desk-02", StationPick.Desk(rows, "desk-02")!.Id);     // this editor's own desk
        Assert.Equal("desk-01", StationPick.Desk(rows, "Editor-3")!.Id);    // no desk on this node: the first
        Assert.Equal("desk-01", StationPick.Desk(rows, null)!.Id);
        Assert.Equal("desk-01", StationPick.Desk(rows, "cabin-1")!.Id);     // a cabin on this node is not a desk
        Assert.Null(StationPick.Desk(new List<StationRow> { rows[0], rows[1] }, "cabin-1"));
        Assert.Null(StationPick.Desk(null, "x"));
    }
}
