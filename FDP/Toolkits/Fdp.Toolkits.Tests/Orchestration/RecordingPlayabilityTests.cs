using System;
using Fdp.Core;
using Fdp.Toolkit.Orchestration;
using Xunit;

namespace Fdp.Toolkit.Orchestration.Tests;

/// <summary>
/// ⭐⭐ CE-3561 (docs/DESIGN_Recording_Storage.md §10) — <see cref="RecordingPlayability"/>, the ONE rule: an exercise can be played when SOME node holds it or the NAS has ANY copy; otherwise the reason is the master's own words.
/// A station sees only its own node's holdings, so <c>held</c> may be unknown — then nothing is judged. And the replay a node asked for and the master REFUSED is remembered by the <see cref="ClusterView"/> so every surface reads it.
/// </summary>
public sealed class RecordingPlayabilityTests
{
    private static readonly Guid Ex = Guid.Parse("0a1b2c3d-0000-0000-0000-000000000001");

    [Theory]
    [InlineData(true,  ArchiveNasState.None,       true)]    // held by a node
    [InlineData(false, ArchiveNasState.Complete,   true)]    // NAS-only: it can be imported
    [InlineData(false, ArchiveNasState.Incomplete, true)]    // a cut archive can still be imported
    [InlineData(true,  ArchiveNasState.Complete,   true)]
    public void HeldOrOnTheNas_IsPlayable_WithNoReason(bool held, ArchiveNasState nas, bool playable)
    {
        Assert.Equal(playable, RecordingPlayability.KnownPlayable(nas, held));
        Assert.Null(RecordingPlayability.Reason(Ex, nas, held));
    }

    [Fact]
    public void NeitherHeldNorOnTheNas_IsUnplayable_WithTheMastersOwnWords()
    {
        Assert.False(RecordingPlayability.KnownPlayable(ArchiveNasState.None, false));
        string? why = RecordingPlayability.Reason(Ex, ArchiveNasState.None, false);
        Assert.Equal(RecordingPlayability.NoRecordingReason(Ex), why);   // the ONE wording the master refuses with
        Assert.Contains(Ex.ToString(), why);
        Assert.Contains("no node holds a recording", why);
    }

    [Fact]
    public void WhenTheHoldingsAreNotKnownHere_NothingIsJudged()
    {
        Assert.False(RecordingPlayability.KnownPlayable(ArchiveNasState.None, null));   // not known playable …
        Assert.Null(RecordingPlayability.Reason(Ex, ArchiveNasState.None, null));        // … and not judged unplayable either
    }

    private static (FdpEventBus Bus, ClusterView View) Rig()
    {
        var bus = new FdpEventBus();
        OrchestrationEventRegistry.RegisterAll(bus);
        return (bus, new ClusterView(bus));
    }

    private static void Hear<T>(FdpEventBus bus, ClusterView view, T ev) where T : struct { bus.PublishManaged(ev); bus.SwapBuffers(); view.Update(); }

    /// <summary>
    /// ⭐ A replay this node asked for and the master REFUSED: its reason is read as THAT exercise's (<see cref="ClusterView.ReplayRefusal"/>) and handed out once for the surface that was clicked
    /// (<see cref="ClusterView.TakeReplayRefusals"/>); it is forgotten after <see cref="ClusterView.RefusalMemoryMs"/> and as soon as the NAS shows a copy; another request's answer, a success and a user's cancel are none of it.
    /// 🔴 Red-proof: <c>DrainOpOutcomes</c> not reading the ask ⇒ no refusal ⇒ red.
    /// </summary>
    [Fact]
    public void AReplayTheMasterRefused_IsRememberedForItsExercise_ShownOnce_AndAgesOut()
    {
        var (bus, view) = Rig();
        long now = 1000; view.NowMs = () => now;
        var req = Guid.NewGuid();
        string why = RecordingPlayability.NoRecordingReason(Ex);
        view.NoteReplayAsk(req, Ex);
        Assert.Null(view.ReplayRefusal(Ex));

        Hear(bus, view, new ClusterOpCompletedEvent { RequestId = Guid.NewGuid(), StatusCode = OrchestrationStatusCode.Rejected, ResultPayload = "someone else's" });
        Assert.Null(view.ReplayRefusal(Ex));                                  // another request's answer

        Hear(bus, view, new ClusterOpCompletedEvent { RequestId = req, StatusCode = OrchestrationStatusCode.Rejected, ResultPayload = why });
        Assert.Equal(why, view.ReplayRefusal(Ex));
        var shown = Assert.Single(view.TakeReplayRefusals());
        Assert.Equal((Ex, why), shown);
        Assert.Empty(view.TakeReplayRefusals());                              // each once

        now += ClusterView.RefusalMemoryMs + 1;                               // a holder may have come back: ask again
        Assert.Null(view.ReplayRefusal(Ex));

        // a success is no refusal; a cancel is said by nobody
        var ok = Guid.NewGuid(); view.NoteReplayAsk(ok, Ex);
        Hear(bus, view, new ClusterOpCompletedEvent { RequestId = ok, StatusCode = OrchestrationStatusCode.Success });
        var cancelled = Guid.NewGuid(); view.NoteReplayAsk(cancelled, Ex);
        Hear(bus, view, new ClusterOpCompletedEvent { RequestId = cancelled, StatusCode = OrchestrationStatusCode.Cancelled });
        Assert.Null(view.ReplayRefusal(Ex));
        Assert.Empty(view.TakeReplayRefusals());

        // once the NAS shows any copy of it the refusal no longer stands
        now = 5000;
        var again = Guid.NewGuid(); view.NoteReplayAsk(again, Ex);
        Hear(bus, view, new ClusterOpCompletedEvent { RequestId = again, StatusCode = OrchestrationStatusCode.Rejected, ResultPayload = why });
        Assert.Equal(why, view.ReplayRefusal(Ex));
        Hear(bus, view, new AssetInventoryUpdateEvent { ArchivedExercises = new[] { new ExerciseInventoryItem((ExerciseId)Ex, DateTime.UtcNow, TimeSpan.Zero, "s", NasState: ArchiveNasState.Incomplete) } });
        Assert.Null(view.ReplayRefusal(Ex));
    }
}
