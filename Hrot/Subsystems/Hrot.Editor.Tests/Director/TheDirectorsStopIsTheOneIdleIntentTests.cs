using System;
using System.Collections.Generic;
using Fdp.Toolkit.Orchestration;
using Hrot.Editor.Director;
using Xunit;

namespace Hrot.Editor.Tests.Director;

/// <summary>
/// ⭐⭐ <c>CE-4101</c> (AQ108 §2.11a, the OUT door) — the film director's stop of its LIVE run publishes the ONE Idle intent (<see cref="ScenarioLoadSequence.UnloadIntent"/>), not a hand-built copy of it: equal apart from the
/// TransactionId, sent through the master control. (A live run holds no scenario being edited, so the door has no question for it.)
/// 🔴 Mutation: <c>StopLive</c> building <c>new TransitionStateIntent { TargetState = Idle, TimeMode = "x" }</c> ⇒ the equality fails.
/// </summary>
public sealed class TheDirectorsStopIsTheOneIdleIntentTests
{
    private sealed class Master : Hrot.Presentation.DebugApi.IClusterMasterControl
    {
        public readonly System.Collections.Generic.List<TransitionStateIntent> Transitions = new();
        public void Transition(TransitionStateIntent intent) => Transitions.Add(intent);
        public readonly System.Collections.Generic.List<SeekReplayIntent> Seeks = new();
        public void SeekReplay(SeekReplayIntent intent) => Seeks.Add(intent);
        public void SetReplayAxis(SetReplayAxisIntent intent) { }
        public void SetReplayLoop(SetReplayLoopIntent intent) { }
        public void Storage(ExecuteStorageOpIntent intent) { }
        public void TakeCheckpoint(TakeCheckpointIntent intent) { }
        public void RestoreCheckpoint(RestoreCheckpointIntent intent) { }
        public void SetRunSettings(SetRunSettingsIntent intent) { }
        public void CheckUnsaved(CheckUnsavedIntent intent) { }
        public void Cancel(CancelOperationIntent intent) { }
        public void Dump(ExecuteDiagnosticDumpIntent intent) { }
        public void ManageEpisode(ManageEpisodeIntent intent) { }
    }

    [Fact]
    public void StopLive_PublishesTheOneIdleIntent()
    {
        var master = new Master();
        var host = new EditorDirectorHost(
            world: () => null, load: _ => { }, operatingEdit: () => false, inPreview: () => false, enterPreview: _ => { }, exitPreview: () => { },
            paused: () => true, pause: () => { }, stepBy: _ => { }, behaviourName: _ => null, takes: null!, slotRunInFlight: () => false,
            writeCheckpoint: (_, _) => { }, restoreCheckpoint: _ => 0d, loadLive: (_, _) => null, master: master, state: () => ClusterState.OperatingLive,
            recordingPath: () => null, openRecording: _ => throw new NotSupportedException());

        host.StopLive();

        var sent = Assert.Single(master.Transitions);
        var one = ScenarioLoadSequence.UnloadIntent();
        one.TransactionId = sent.TransactionId;
        Assert.Equal(one, sent);
        Assert.Equal(ClusterState.Idle, sent.TargetState);
    }

    private static EditorDirectorHost Host(Func<string?> loaded) => new(
        world: () => null, load: _ => { }, operatingEdit: () => true, inPreview: () => false, enterPreview: _ => { }, exitPreview: () => { },
        paused: () => true, pause: () => { }, stepBy: _ => { }, behaviourName: _ => null, takes: null!, slotRunInFlight: () => false,
        writeCheckpoint: (_, _) => { }, restoreCheckpoint: _ => 0d, loadLive: (_, _) => null, master: new Master(), state: () => ClusterState.OperatingEdit,
        recordingPath: () => null, openRecording: _ => throw new NotSupportedException(), loadedScenario: loaded);

    private static Hrot.UI.Common.RunMode.DoorQuestion Q(Hrot.UI.Common.RunMode.DoorQuestionKind kind, Action? discard = null) =>
        new(kind, "t", "This scenario has unsaved changes.", new[] { new Hrot.UI.Common.RunMode.RunModeConfirmation.Button("Discard", discard) }, Run: "a dry run");

    /// <summary>
    /// ⭐ CE-4267 — the director's own answers to the door. A run in progress (measured: the previous take's preview still LEAVING) and a closed gate are
    /// WAITS — asked again, the reason kept for the cap; unsaved edits of the director's OWN previous take are discarded; the user's own are refused with the reason.
    /// 🔴 Red-proof (compiles): StopAndLoad without <c>LoadMayRetry = true</c> ⇒ every take after a played one failed "a run is in progress (a dry run)" (5 of 11 on the reel).
    /// </summary>
    [Fact]
    public void CE4267_TheDirectorsAsker_WaitsOnARun_DiscardsItsOwnTake_RefusesTheUsersWork()
    {
        string? loaded = "s-a";
        var host = Host(() => loaded);
        var asker = new EditorDirectorHost.DirectorAsker(host);

        asker.Ask(Q(Hrot.UI.Common.RunMode.DoorQuestionKind.StopAndLoad));
        Assert.True(host.LoadMayRetry);
        Assert.Contains("a run is in progress (a dry run)", host.LoadRefusal);

        host.LoadScenario("s-a");                                          // no door: the director's own load of s-a
        bool discarded = false;
        asker.Ask(Q(Hrot.UI.Common.RunMode.DoorQuestionKind.Unsaved, () => discarded = true));
        Assert.True(discarded);                                            // its own previous take's edits

        loaded = "users-own";
        discarded = false;
        host.LoadScenario("s-b");                                          // resets the outcome; the editor now shows the user's scenario
        loaded = "users-own";
        asker.Ask(Q(Hrot.UI.Common.RunMode.DoorQuestionKind.Unsaved, () => discarded = true));
        Assert.False(discarded);                                           // ⛔ never the user's work
        Assert.False(host.LoadMayRetry);
        Assert.Contains("save or discard it in the editor", host.LoadRefusal);
    }

    /// <summary>
    /// ⭐⭐ CE-11090 (ST-4) — the editor's director host seeks exactly when the event timeline's cursor does (<c>canSeek</c>: Review / Replay): a LIVE run stays false (R-3034); in a review it is
    /// true, <c>Seek</c> publishes the ONE seek intent every facade seek builds (the sim target) and is pending until the world shows it, and the recording on screen IS the world — loading the
    /// scenario would LEAVE the review, so it loads nothing (the door and the editor's load are never touched), the review reads as the edit/preview the runner waits for, and there is no entity
    /// count to watch. While a verify run holds the director it is false again (its look-back enters review itself).
    /// 🔴 Mutations: <c>CanSeek</c> ignoring the cursor ⇒ the live row; <c>Seek</c> not calling <c>SeekReview</c> ⇒ no intent; <c>LoadScenario</c> not short-cutting in review ⇒ the editor's load runs and the review is left.
    /// </summary>
    [Fact]
    public void CE11090_TheEditorsHost_SeeksInAReviewOrReplay_AndNotLive()
    {
        bool cursorSeeks = false, verifying = false;
        var master = new Master();
        var loads = new List<string>();
        var state = ClusterState.OperatingLive;
        var host = new EditorDirectorHost(
            world: () => null, load: loads.Add, operatingEdit: () => false, inPreview: () => false, enterPreview: _ => { }, exitPreview: () => { },
            paused: () => true, pause: () => { }, stepBy: _ => { }, behaviourName: _ => null, takes: null!, slotRunInFlight: () => false,
            writeCheckpoint: (_, _) => { }, restoreCheckpoint: _ => 0d, loadLive: (_, _) => null, master: master, state: () => state,
            recordingPath: () => null, openRecording: _ => throw new NotSupportedException(),
            canSeek: () => cursorSeeks, verifyRunning: () => verifying);
        Hrot.UI.Common.Map3D.Director.IDirectorHost director = host;

        Assert.False(director.CanSeek);                                       // live: a run cannot jump (R-3034)
        Assert.Throws<NotSupportedException>(() => director.Seek(5d));
        Assert.Empty(master.Seeks);
        Assert.False(director.IsOperatingEdit);
        Assert.False(director.InPreview);

        cursorSeeks = true; state = ClusterState.OperatingReview;
        Assert.True(director.CanSeek);                                        // a review: the cursor's own
        Assert.True(director.IsOperatingEdit);                                // the review is the world the director works on
        Assert.True(director.InPreview);
        Assert.Null(director.EntityCount);
        director.LoadScenario("s-a");                                         // loads NOTHING: it would leave the review
        Assert.Empty(loads);
        Assert.True(host.LoadWent);
        Assert.False(director.SeekPending);
        director.Seek(42.5);
        var seek = Assert.Single(master.Seeks);
        Assert.Equal(42.5, seek.TargetSimSeconds);                            // the sim target wins (ReplaySessionIntents.Seek)
        Assert.True(director.SeekPending);                                    // the master lands it a few frames later: a still waits
        director.Seek(0d);
        Assert.False(director.SeekPending);                                   // already there (the world shows sim 0)

        verifying = true;                                                     // a verify run holds the director
        Assert.False(director.CanSeek);
    }

    /// <summary>The raw verbs a door calls (the editor's scenario session), recorded.</summary>
    private sealed class RawSession : Hrot.UI.Common.RunMode.IRunScenarioControl
    {
        public readonly List<string> Calls = new();
        public string? LoadedScenarioName => null;
        public void LoadForLive(string scenarioName) => Calls.Add("LoadForLive");
        public void OpenForEdit(string scenarioName) => Calls.Add("OpenForEdit");
        public void OpenRecording(Guid exerciseId) => Calls.Add($"OpenRecording {exerciseId}");
        public void OpenRecording(Guid exerciseId, double? atSimSeconds) => Calls.Add($"OpenRecording {exerciseId} at {atSimSeconds?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "-"}");
        public void SaveCurrent() { }
        public void TakeCheckpoint() { }
    }

    /// <summary>
    /// ⭐ CE-11023 — the editor's director opens a recording through the start screen's DOOR: by its exercise id, or by its files (their
    /// <c>.meta.json</c> names the exercise); the open is Opening until the cluster operates the replay of THAT exercise, then the recording is Shown;
    /// a nameless open is refused with the reason; the cluster's error state fails it.
    /// 🔴 Mutation: Opening ignoring which exercise is replayed ⇒ a replay of another recording reads as ready.
    /// </summary>
    [Fact]
    public void CE11023_TheEditorsOpener_GoesThroughTheDoor_AndIsReadyOnlyWhenThatExerciseIsReplayed()
    {
        var raw = new RawSession();
        var door = new Hrot.UI.Common.RunMode.ScenarioDoor(raw, () => Hrot.UI.Common.Facades.TransportMode.Idle);
        var state = ClusterState.Idle;
        Guid replayed = Guid.Empty;
        Hrot.UI.Common.RunMode.RunGate? gate = null;
        var host = new EditorDirectorHost(
            world: () => null, load: _ => { }, operatingEdit: () => false, inPreview: () => false, enterPreview: _ => { }, exitPreview: () => { },
            paused: () => true, pause: () => { }, stepBy: _ => { }, behaviourName: _ => null, takes: null!, slotRunInFlight: () => false,
            writeCheckpoint: (_, _) => { }, restoreCheckpoint: _ => 0d, loadLive: (_, _) => null, master: new Master(), state: () => state,
            recordingPath: () => null, openRecording: _ => throw new NotSupportedException(),
            door: () => door, gate: () => gate, replayExercise: () => replayed);
        Hrot.Presentation.DebugApi.IRecordingOpener opener = host;

        var id = Guid.NewGuid();
        Assert.Null(opener.Open(Hrot.Presentation.DebugApi.RecordingName.Exercise(id), 0d));
        Assert.Equal(new[] { $"OpenRecording {id}" }, raw.Calls);
        Assert.True(opener.Opening);                          // went, but the cluster has not operated it yet
        state = ClusterState.OperatingReplay; replayed = Guid.NewGuid();
        Assert.True(opener.Opening);                          // another recording is replayed
        replayed = id;
        Assert.False(opener.Opening);
        Assert.Null(opener.OpenFailure);
        Assert.True(Hrot.Presentation.DebugApi.RecordingName.Exercise(id).Same(opener.Shown));

        // by its files: the .meta.json names the exercise
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ce11023-" + Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(dir);
        try
        {
            var other = Guid.NewGuid();
            string file = System.IO.Path.Combine(dir, "node1.fdp");
            System.IO.File.WriteAllText(file + ".meta.json", Fdp.Core.FlightRecorder.Metadata.MetadataSerializer.Serialize(
                new Fdp.Core.FlightRecorder.Metadata.RecordingMetadata { ExerciseId = (Fdp.Core.ExerciseId)other }));
            Assert.Null(opener.Open(Hrot.Presentation.DebugApi.RecordingName.Files(new[] { file }), 12.5));
            Assert.Equal($"OpenRecording {other} at 12.5", raw.Calls[^1]);
            gate = new Hrot.UI.Common.RunMode.RunGate(false, "lost", false, "", true, "Brain (CGF, node 3) lost", true);
            Assert.Contains("the cluster is in error — Brain (CGF, node 3) lost", opener.OpenFailure);
        }
        finally { System.IO.Directory.Delete(dir, true); }

        Assert.Contains("exercise id", opener.Open(Hrot.Presentation.DebugApi.RecordingName.Exercise(Guid.Empty), 0d));
    }

    /// <summary>
    /// ⭐ CE-11092 — a master whose seek lands ON the recording's frame grid (1/18 s, on or before the target, clamped to the last frame) <see cref="Delay"/> frames after it is asked, then
    /// "publishes" the round's completion (the outcome the host reads by request id). The world shows only those recorded frames.
    /// </summary>
    private sealed class GridMaster : Hrot.Presentation.DebugApi.IClusterMasterControl
    {
        public const double Grid = 1d / 18d;
        public readonly Fdp.Core.EntityRepository World = new();
        public readonly Dictionary<Guid, (OrchestrationStatusCode, string?)> Outcomes = new();
        public double Last = 10d;
        public int Delay = 3;
        public bool Reject;
        public int Seeks;
        private (Guid Id, double Target, int Wait)? _inFlight;
        public GridMaster() { World.RegisterComponent<Fdp.Core.GlobalTime>(); World.SetSingletonUnmanaged(new Fdp.Core.GlobalTime { TotalTime = 0d, TimeScale = 1f }); }
        public double WorldTime => Fdp.Toolkit.Time.SimClock.Of(World).TotalTime;
        public void SeekReplay(SeekReplayIntent intent) { Seeks++; _inFlight = (intent.RequestId, intent.TargetSimSeconds ?? 0d, Delay); }
        /// <summary>One frame: the round in flight lands when its wait is over.</summary>
        public void Tick()
        {
            if (_inFlight is not { } f) return;
            if (f.Wait-- > 0) { _inFlight = f; return; }
            _inFlight = null;
            if (Reject) { Outcomes[f.Id] = (OrchestrationStatusCode.Rejected, "refused"); return; }
            double land = Math.Min(Math.Floor(f.Target / Grid + 1e-9) * Grid, Math.Floor(Last / Grid) * Grid);
            World.SetSingletonUnmanaged(new Fdp.Core.GlobalTime { TotalTime = land, TimeScale = 1f });
            Outcomes[f.Id] = (OrchestrationStatusCode.Success, null);
        }
        public void Transition(TransitionStateIntent intent) { }
        public void SetReplayAxis(SetReplayAxisIntent intent) { }
        public void SetReplayLoop(SetReplayLoopIntent intent) { }
        public void Storage(ExecuteStorageOpIntent intent) { }
        public void TakeCheckpoint(TakeCheckpointIntent intent) { }
        public void RestoreCheckpoint(RestoreCheckpointIntent intent) { }
        public void SetRunSettings(SetRunSettingsIntent intent) { }
        public void CheckUnsaved(CheckUnsavedIntent intent) { }
        public void Cancel(CancelOperationIntent intent) { }
        public void Dump(ExecuteDiagnosticDumpIntent intent) { }
        public void ManageEpisode(ManageEpisodeIntent intent) { }
    }

    private static EditorDirectorHost GridHost(GridMaster m, Func<bool> canSeek, Action<float>? stepBy = null)
        => new(world: () => m.World, load: _ => { }, operatingEdit: () => false, inPreview: () => false, enterPreview: _ => { }, exitPreview: () => { },
               paused: () => true, pause: () => { }, stepBy: stepBy ?? (_ => { }), behaviourName: _ => null, takes: null!, slotRunInFlight: () => false,
               writeCheckpoint: (_, _) => { }, restoreCheckpoint: _ => 0d, loadLive: (_, _) => null, master: m, state: () => ClusterState.OperatingReview,
               recordingPath: () => null, openRecording: _ => throw new NotSupportedException(),
               canSeek: canSeek, seekOutcome: id => m.Outcomes.TryGetValue(id, out var o) ? o : null);

    private static void Land(GridMaster m, Hrot.UI.Common.Map3D.Director.IDirectorHost d)
    {
        for (int f = 0; f < 50 && d.SeekPending; f++) m.Tick();
        Assert.False(d.SeekPending);
    }

    /// <summary>
    /// ⭐⭐ CE-11092 — in a review the host's SimTime is a PLAYHEAD: 60 consecutive 1/60 steps each wait for the master's round to COMPLETE (a seek landing on the 1/18 s recorded-frame grid, N frames
    /// late) and each moves SimTime by exactly 1/60 — from the playhead, never from the world's landed time (which a step does not move). 🔴 Mutations: <c>StepBy</c> from the world's time ⇒ the first
    /// step lands on the same frame, SimTime does not move; <c>SeekPending</c> by a time tolerance ⇒ a step is "landed" before it is sent (the pending row).
    /// </summary>
    [Fact]
    public void CE11092_AReviewsSteps_MoveThePlayheadByExactlyOneStepEach_EachWaitingForTheMastersRound()
    {
        foreach (int delay in new[] { 0, 2, 5 })
        {
            var m = new GridMaster { Delay = delay };
            Hrot.UI.Common.Map3D.Director.IDirectorHost d = GridHost(m, () => true);
            d.Seek(2.0);
            Land(m, d);
            Assert.Equal(2.0, d.SimTime, 9);
            for (int i = 1; i <= 60; i++)
            {
                d.StepBy(1f / 60f);
                Assert.True(d.SeekPending, $"delay {delay}, step {i}: a step is pending until the master's round completes");
                Land(m, d);
                Assert.True(Math.Abs(d.SimTime - (2.0 + i / 60d)) < 1e-6, $"delay {delay}, step {i}: SimTime {d.SimTime:0.#######}");
            }
            Assert.Equal(61, m.Seeks);
            Assert.True(m.WorldTime <= d.SimTime + 1e-9 && d.SimTime - m.WorldTime < GridMaster.Grid + 1e-9);   // the world is the recorded frame under the playhead
        }
    }

    /// <summary>⭐ CE-11092 — a seek past the recording's end: the master clamps to the last frame, and once the playhead is more than <c>EndGapSeconds</c> past it SimTime is the WORLD's (the runner then judges "the source ends"); a refused seek leaves SimTime the world's.</summary>
    [Fact]
    public void CE11092_ASeekPastTheEnd_StopsAtTheLastFrame_AndARefusedSeekMovesNothing()
    {
        var m = new GridMaster { Last = 3d };
        Hrot.UI.Common.Map3D.Director.IDirectorHost d = GridHost(m, () => true);
        d.Seek(2.9);
        Land(m, d);
        double last = Math.Floor(3d / GridMaster.Grid) * GridMaster.Grid;
        double seen = 0d;
        bool ended = false;
        for (int i = 0; i < 60 && !ended; i++)
        {
            d.StepBy(1f / 60f);
            Land(m, d);
            seen = d.SimTime;
            ended = Math.Abs(seen - last) < 1e-9 && i > 3;
        }
        Assert.True(ended, $"SimTime never fell back to the last frame ({seen:0.###})");
        Assert.Equal(last, m.WorldTime, 9);
        Assert.True(seen <= last + 1e-9);                                                  // never reported past the end

        var r = new GridMaster { Reject = true };
        Hrot.UI.Common.Map3D.Director.IDirectorHost d2 = GridHost(r, () => true);
        d2.Seek(5d);
        Land(r, d2);
        Assert.Equal(r.WorldTime, d2.SimTime);                                             // refused: the runner sees an unmoved source
    }

    /// <summary>
    /// ⭐ CE-11094 — <c>LandedSeeks</c> counts a seek round ONCE when it completes with Success (each round = one epoch the gateway turns into a jump), also when <c>SeekPending</c> is never polled
    /// after it, and a seek superseding a completed one still counts that one; a refused round is not counted; not in review it is null. 🔴 Mutations: count at ask time (the refused one shows);
    /// count only inside SeekPending (the unpolled rounds are lost); count a round twice (a second read adds).
    /// </summary>
    [Fact]
    public void CE11094_LandedSeeks_CountsEachSuccessfulRoundExactlyOnce_NeverARefusedOne()
    {
        bool review = true;
        var m = new GridMaster { Delay = 1 };
        Hrot.UI.Common.Map3D.Director.IDirectorHost d = GridHost(m, () => review);
        Assert.Equal(0L, d.LandedSeeks);
        d.Seek(1d);
        Assert.Equal(0L, d.LandedSeeks);                                                  // asked, not completed
        for (int f = 0; f < 10; f++) m.Tick();                                            // completed; SeekPending was never polled
        Assert.Equal(1L, d.LandedSeeks);
        Assert.Equal(1L, d.LandedSeeks);                                                  // read twice: still one
        Assert.False(d.SeekPending);
        d.Seek(2d);
        for (int f = 0; f < 10; f++) m.Tick();
        d.Seek(3d);                                                                       // supersedes a completed, unpolled round: that one is counted
        Land(m, d);
        Assert.Equal(3L, d.LandedSeeks);
        m.Reject = true;
        d.Seek(4d);
        Land(m, d);
        Assert.Equal(3L, d.LandedSeeks);                                                  // refused: no epoch moved
        review = false;
        Assert.Null(d.LandedSeeks);
    }

    /// <summary>⭐ CE-11092 — not in review: the step is the editor's own, SimTime the world's, no seek is sent, and a playhead left from an earlier review is dropped.</summary>
    [Fact]
    public void CE11092_NotInReview_TheOldBehaviourStands()
    {
        bool review = true;
        var m = new GridMaster();
        float stepped = 0f;
        Hrot.UI.Common.Map3D.Director.IDirectorHost d = GridHost(m, () => review, s => stepped += s);
        d.Seek(4d);
        Land(m, d);
        review = false;
        d.StepBy(0.25f);
        Assert.Equal(0.25f, stepped);
        Assert.Equal(1, m.Seeks);
        Assert.Equal(m.WorldTime, d.SimTime);
        Assert.False(d.SeekPending);
        review = true;
        Assert.Equal(m.WorldTime, d.SimTime);                                              // the old playhead did not survive leaving the review
    }
}
